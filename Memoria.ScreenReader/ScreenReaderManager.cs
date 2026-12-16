using System;
namespace Memoria.ScreenReader
{
    public sealed class ScreenReaderManager : IDisposable
    {
        private static readonly ScreenReaderManager _instance = new ScreenReaderManager();
        private readonly object _sync = new object();
        private readonly Func<ISpeechBackend> _createBackend;
        private readonly Func<DateTime> _clock;
        private ISpeechBackend _backend;
        private DateTime _nextAttempt, _nextNvdaCheck;
        private bool _disposed, _enabled = true;
        private long _outputSerial;
        public static ScreenReaderManager Instance { get { return _instance; } }
        private ScreenReaderManager() : this(() => new PrismSpeechBackend(), () => DateTime.UtcNow) { }
        internal ScreenReaderManager(Func<ISpeechBackend> createBackend, Func<DateTime> clock) { _createBackend = createBackend; _clock = clock; }
        public string LastAnnouncement { get; private set; }
        public string BackendDiagnostic { get; private set; }
        public long SpeechGeneration { get; private set; }
        public long OutputSerial { get { lock (_sync) return _outputSerial; } }
        public string DiagnosticWriteFailure { get { return SpeechDiagnostics.LastWriteFailure; } }
        public string DiagnosticLogPath { get { return SpeechDiagnostics.LogPath; } }
        public bool Enabled { get { return _enabled; } set { _enabled = value; } }
        public bool IsInitialized { get { return _backend != null; } }
        public Func<bool> OutputAllowed { private get; set; }
        // Speech-only rewrite applied to every announcement (for example a saved name spoken in the current language).
        public Func<string, string> TextFilter { get; set; }

        private bool CanOutput()
        {
            return OutputAllowed == null || OutputAllowed();
        }
        public void Initialize()
        {
            lock (_sync) {
                if (_disposed || _backend != null || _clock() < _nextAttempt) return;
                _nextAttempt = _clock().AddSeconds(5);
                string failure;
                if (OpenBackend(out failure))
                    SetDiagnostic("Prism: " + _backend.Name);
                else
                    SetDiagnostic("Prism unavailable. " + failure);
            }
        }
        private bool OpenBackend(out string failure)
        {
            ISpeechBackend backend = null;
            try {
                backend = _createBackend();
                if (backend != null && backend.Initialize()) {
                    _backend = backend;
                    _nextNvdaCheck = _clock().AddSeconds(2);
                    SpeechGeneration++;
                    failure = null;
                    return true;
                }
                failure = "No active speech backend";
            }
            catch (Exception exception) { failure = exception.Message; }
            if (backend != null) try { backend.Dispose(); } catch (Exception exception) { failure += "; cleanup: " + exception.Message; }
            return false;
        }
        private void SetDiagnostic(string message) { BackendDiagnostic = message; SpeechDiagnostics.Write(message); }
        // Existing scene callers detach here. Only process quit owns native disposal.
        public void Shutdown() { }
        public void Speak(string text, bool interrupt = false)
        {
            TrySpeak(text,interrupt);
        }
        public bool TrySpeak(string text,bool interrupt=false)
        {
            bool rejectedText;
            return TrySpeakWithTextStatus(text, interrupt, out rejectedText);
        }

        public bool TrySpeakWithTextStatus(string text, bool interrupt, out bool rejectedText)
        {
            rejectedText = false;
            if (!_enabled) return false;
            text = ApplyTextFilter(PrepareText(text));
            if (string.IsNullOrEmpty(text) || text.Trim().Length == 0) {
                rejectedText = true;
                return false;
            }
            lock (_sync) {
                if (_disposed || !_enabled || !CanOutput()) return false;
                Initialize();
                if (_backend == null || !CanOutput()) return false;
                if (TryReturnToNvda(text, interrupt)) return true;
                if (!_enabled || !CanOutput()) return false;
                string failure;
                if (TryOutput(_backend, text, interrupt, out failure, out rejectedText)) {
                    if (BackendDiagnostic != null && BackendDiagnostic.StartsWith("Prism output failed: ", StringComparison.Ordinal))
                        SetDiagnostic("Prism: " + _backend.Name);
                    return true;
                }
                if (!rejectedText) {
                    if (!CanOutput()) return false;
                    DiscardBackend();
                    string reconnectFailure;
                    if (OpenBackend(out reconnectFailure)) {
                        if (!CanOutput()) return false;
                        if (TryOutput(_backend, text, interrupt, out reconnectFailure, out rejectedText)) {
                            SetDiagnostic("Prism: " + _backend.Name + " (reconnected)");
                            return true;
                        }
                        if (!rejectedText) DiscardBackend();
                    }
                    failure += "; reconnect: " + reconnectFailure;
                }
                SetDiagnostic("Prism output failed: " + failure);
                if (_backend == null) _nextAttempt = _clock().AddSeconds(1);
                return false;
            }
        }
        private string ApplyTextFilter(string text)
        {
            Func<string, string> filter = TextFilter;
            if (filter == null || string.IsNullOrEmpty(text)) return text;
            try {
                string filtered = filter(text);
                return string.IsNullOrEmpty(filtered) || filtered.Trim().Length == 0 ? text : filtered;
            } catch (Exception exception) { SetDiagnostic("Speech text filter failed: " + exception.Message); return text; }
        }
        private static string PrepareText(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            char[] corrected = null;
            // Unity's Mono encodes orphaned UTF-16 surrogates as invalid UTF-8.
            for (int i = 0; i < text.Length; i++) {
                char current = text[i];
                if (char.IsHighSurrogate(current) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1])) {
                    i++;
                } else if (current == '\0' || char.IsSurrogate(current)) {
                    if (corrected == null) corrected = text.ToCharArray();
                    corrected[i] = current == '\0' ? ' ' : '\uFFFD';
                }
            }
            return corrected == null ? text : new string(corrected).Trim();
        }
        private bool TryReturnToNvda(string text, bool interrupt)
        {
            var recovery = _backend as INvdaRecovery;
            if (recovery == null || !recovery.IsWindowsVoice)
                return false;
            DateTime now = _clock();
            if (now < _nextNvdaCheck) return false;
            _nextNvdaCheck = now.AddSeconds(2);

            // Keep the working voice until NVDA accepts this exact announcement.
            ISpeechBackend candidate;
            try { candidate = recovery.OpenNvda(); }
            catch (Exception e) { SpeechDiagnostics.Write("NVDA check failed: " + e.Message); return false; }
            if (candidate == null) return false;
            try {
                string failure;
                bool rejected;
                if (!_enabled || !CanOutput() || !TryOutput(candidate, text, interrupt, out failure, out rejected))
                    return false;
                DiscardBackend();
                _backend = candidate;
                SpeechGeneration++;
                SetDiagnostic("Prism: " + _backend.Name + " (restored)");
                return true;
            } finally {
                if (_backend != candidate)
                    try { candidate.Dispose(); } catch (Exception e) { SpeechDiagnostics.Write("NVDA cleanup: " + e.Message); }
            }
        }
        private bool TryOutput(ISpeechBackend backend, string text, bool interrupt, out string failure, out bool textRejected)
        {
            textRejected = false;
            try {
                if (backend.Output(text, interrupt)) { _outputSerial++; LastAnnouncement = text; SpeechDiagnostics.Write("Output " + backend.Name + ": " + text); failure = null; return true; }
                var prism = backend as PrismSpeechBackend;
                textRejected = prism != null && prism.LastError == 13; // PRISM_ERROR_INVALID_UTF8
                failure = backend.Name + (prism == null ? "" : " (Prism error " + prism.LastError + ")");
            } catch (Exception exception) { failure = backend.Name + ": " + exception.Message; }
            SpeechDiagnostics.Write("Speech output failed: " + failure);
            return false;
        }
        private void DiscardBackend()
        {
            try { _backend.Dispose(); } catch (Exception exception) { SpeechDiagnostics.Write("Speech cleanup: " + exception.Message); }
            _backend = null;
        }
        public void SpeakInterrupt(string text) { Speak(text, true); }
        public void Silence() { lock (_sync) if (_backend != null && CanOutput()) try { _backend.Stop(); } catch (Exception e) { SetDiagnostic("Speech stop failed: " + e.Message); } }
        public bool IsSpeaking() { lock (_sync) { if (_backend == null) return false; try { return _backend.IsSpeaking(); } catch (Exception e) { SetDiagnostic("Speech status unavailable: " + e.Message); return false; } } }
        public bool IsScreenReaderActive() { Initialize(); return _backend != null; }
        public string GetScreenReaderName() { return _backend == null ? null : _backend.Name; }
        public void Dispose()
        {
            lock (_sync) {
                if (_disposed) return; _disposed = true;
                if (_backend != null) try { _backend.Dispose(); } catch (Exception e) { SetDiagnostic("Speech final cleanup failed: " + e.Message); }
                _backend = null;
            }
        }
    }
}
