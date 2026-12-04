using System;
using Assets.Scripts.Common;
using Assets.Sources.Scripts.UI.Common;
using Memoria.Accessibility.Navigation;
using Memoria.Prime;
using Memoria.ScreenReader;
using UnityEngine;

namespace Memoria.Accessibility.AudioDescriptions
{
    internal static class NativeCidEscapeCue
    {
        private const int Field = 2204;
        private const int Scenario = 9812;
        private const int KeyFlagByte = 449;
        private const int KeyFlagMask = 128;
        private const string CidScript = "abcad0d61a989d9432899b631c2749601282b54708ee2a9c93a81202433077a7";
        private const string TurtleScript = "a025712ee0133e87b353dfb87bb0eaf5bf7dd1e18fc46f92ba6ec2c46d8356db";
        private const string WatchScript = "84d1d8a2ff3b7e98e2a89f4b825e24d387c0ab10610cf915e697eb23feb10526";

        private static readonly TimedTurtleCue Cue = new TimedTurtleCue();
        private static Actor _guard;
        private static int? _lastDirection;
        private static float _retryAt;
        private static AudioSource _audio;
        private static AudioClip _go, _stop;

        internal static bool IsKeySequence(EventEngine engine)
        {
            // PCs never instantiate the GetTheKey touch HUD. The stock script
            // starts the visible timer after the instruction has closed.
            return IsScene(engine) && TimerVisible() && !HasKey();
        }

        internal static bool IsInstruction(Dialog dialog)
        {
            return dialog.IsETbDialog && dialog.Id == 1 && dialog.TextId == 249 &&
                IsScene(PersistenSingleton<EventEngine>.Instance) && !HasKey();
        }

        internal static string InstructionHint()
        {
            return ToneVolume() > 0f
                ? "Tap while the guard looks away. Rising tone means go. Falling tone means stop."
                : "Tap while the guard looks away. Listen for Go and Stop.";
        }

        internal static void Tick(EventEngine engine)
        {
            int? direction = null;
            try
            {
                if (IsKeySequence(engine) && CanPresent() && EventInput.IsProcessingInput)
                {
                    var guard = engine.GetObjUID(3) as Actor;
                    var cid = engine.GetObjUID(2) as Actor;
                    var map = engine.GetMapVar();
                    if (!ReferenceEquals(_guard, guard))
                    {
                        Reset();
                        _guard = guard;
                    }

                    if (cid != null && Matches(cid, 2, CidScript) && guard != null && guard.model == 575 &&
                        Rendered(engine, guard) && Matches(guard, 3, TurtleScript) &&
                        Matches(engine.GetObjUID(4), 4, WatchScript) && map != null && map.Length > 27)
                    {
                        // The watcher calls Cid tag 33 on a caught button edge.
                        // Only guard tag 12 runs the usual visible turn cycle.
                        bool caught = cid.level == 2 && cid.ip >= 5524 && cid.ip < 6825 &&
                            ReferenceEquals(cid.currentByte, cid.ebData);
                        if (caught || guard.level == 6)
                            direction = TimedTurtleCue.ReadDirection(map[27], guard.anim, guard.animFrame, caught);
                    }
                }

                if (!direction.HasValue)
                {
                    Reset();
                    return;
                }

                if (direction != _lastDirection)
                {
                    _lastDirection = direction;
                    _retryAt = 0;
                    bool tone = PlayTone(engine, direction.Value == TimedTurtleCue.Away);
                    Log.Message("[FF9Access] Cid escape cue: {0}; tone={1}",
                        direction == TimedTurtleCue.Away ? "Go" : direction == TimedTurtleCue.Stop ? "Stop" : "Caught", tone);
                }

                Cue.Observe(direction, Speak);
            }
            catch (Exception)
            {
                Reset();
            }
        }

        internal static bool IsScaleChoice(Dialog dialog)
        {
            if (!dialog.IsETbDialog || dialog.Id != 1 || !dialog.HasChoices ||
                (dialog.TextId != 251 && dialog.TextId != 252 && dialog.TextId != 253 &&
                 dialog.TextId != 262 && dialog.TextId != 263))
                return false;
            return IsScene(PersistenSingleton<EventEngine>.Instance) && HasKey();
        }

        internal static bool IsWeightLabel(Dialog dialog)
        {
            if (!dialog.IsETbDialog || dialog.Id < 4 || dialog.Id > 7 ||
                (dialog.TextId != 264 + dialog.Id - 4 && dialog.TextId != 268 + dialog.Id - 4))
                return false;

            var engine = PersistenSingleton<EventEngine>.Instance;
            if (!IsScene(engine) || !HasKey() || !Matches(engine.GetObjUID(2), 2, CidScript))
                return false;

            var choices = Singleton<DialogManager>.Instance.GetDialogByWindowID(1);
            // These four callouts repeat the labels in the actionable choices.
            return choices != null && choices.HasChoices && (choices.TextId == 262 || choices.TextId == 263);
        }

        internal static string ScaleSummary(Dialog dialog)
        {
            if (!dialog.IsETbDialog || dialog.Id != 1 || dialog.TextId != 252)
                return String.Empty;

            var engine = PersistenSingleton<EventEngine>.Instance;
            if (!IsScene(engine) || !HasKey() || !Matches(engine.GetObjUID(2), 2, CidScript))
                return String.Empty;
            byte[] map = engine.GetMapVar();
            if (map == null || map.Length <= 28 || (map[28] & 2) == 0)
                return String.Empty;

            // The scale's own placement animations consume the three UIDs
            // at bytes 24–26. Scope the read to the settled choice dialog.
            bool examined = (map[28] & 1) != 0;
            var labels = new string[3];
            int seen = 0;
            for (int i = 0; i < labels.Length; i++)
            {
                int uid = map[24 + i];
                if (uid < 6 || uid > 9 || (seen & (1 << uid)) != 0)
                    return String.Empty;
                var weight = engine.GetObjUID(uid) as Actor;
                if (weight == null || weight.sid != uid || !Rendered(engine, weight))
                    return String.Empty;
                seen |= 1 << uid;
                string native = FF9TextTool.FieldText((examined ? 268 : 264) + uid - 6);
                if (String.IsNullOrEmpty(native))
                    return String.Empty;
                labels[i] = FF9TextTool.RemoveOpCode(native).Trim();
                if (labels[i].Length == 0)
                    return String.Empty;
            }
            return "On the scale: " + String.Join(", ", labels) + ".";
        }

        internal static bool CanReadTimer(EventEngine engine) =>
            IsScene(engine) && TimerVisible() && CanPresent();

        internal static bool ReadTimer()
        {
            if (!CanReadTimer(PersistenSingleton<EventEngine>.Instance))
                return false;

            int seconds = (int)TimerUI.Time;
            string time = seconds >= 60 ? (seconds / 60) + (seconds / 60 == 1 ? " minute, " : " minutes, ") : String.Empty;
            ScreenReaderManager.Instance.TrySpeak(time + seconds % 60 + " seconds remaining.", true);
            return true;
        }

        private static bool IsScene(EventEngine engine)
        {
            return engine != null && engine.gMode == 1 && FF9StateSystem.Common.FF9.fldMapNo == Field &&
                FF9StateSystem.EventState.ScenarioCounter == Scenario && FF9TextTool.FieldZoneId == 740;
        }

        private static bool TimerVisible() => TimerUI.Enable && TimerUI.GetDisplay() && TimerUI.Play && TimerUI.Time > 0f;

        private static bool HasKey()
        {
            byte[] globals = FF9StateSystem.EventState.gEventGlobal;
            return globals != null && globals.Length > KeyFlagByte && (globals[KeyFlagByte] & KeyFlagMask) != 0;
        }

        private static bool Matches(Obj owner, int uid, string fingerprint)
        {
            return owner != null && owner.uid == uid && owner.sid == uid && owner.ebData != null &&
                NativeFieldTargets.Fingerprint(owner.ebData) == fingerprint;
        }

        private static bool Rendered(EventEngine engine, Actor actor)
        {
            return actor.go != null && actor.go.activeInHierarchy && actor.frontCamera && engine.objIsVisible(actor);
        }

        private static bool CanPresent()
        {
            var ui = UIManager.Instance;
            return ui.State == UIManager.UIState.FieldHUD && !ui.IsPause && !ui.IsLoading &&
                HonoInputManager.ApplicationIsActivated() && ScreenReaderManager.Instance.Enabled &&
                !SceneDirector.IsScreenObscured && !SceneDirector.Instance.IsFading;
        }

        private static bool Speak(string text)
        {
            float now = Time.realtimeSinceStartup;
            if (now < _retryAt)
                return false;
            bool spoken = ScreenReaderManager.Instance.TrySpeak(text, true);
            if (!spoken)
                _retryAt = now + .1f;
            return spoken;
        }

        private static void Reset()
        {
            if (_lastDirection.HasValue && _audio != null)
                _audio.Stop();
            _guard = null;
            _lastDirection = null;
            _retryAt = 0;
            Cue.Observe(null, null);
        }

        private static float ToneVolume()
        {
            return SoundLib.SoundEffectIsMute || FF9Sfx.muteSfx ? 0f :
                .40f * Mathf.Clamp01(Configuration.Audio.SoundVolume / 100f);
        }

        private static bool PlayTone(EventEngine engine, bool go)
        {
            float volume = ToneVolume();
            if (volume <= 0f || engine.fieldmap == null)
                return false;
            if (_audio == null)
            {
                _audio = engine.fieldmap.gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0f;
            }
            if (_go == null)
                _go = CreateTone("Cid go", 560f, 910f);
            if (_stop == null)
                _stop = CreateTone("Cid stop", 1100f, 560f);

            _audio.Stop();
            _audio.clip = go ? _go : _stop;
            _audio.volume = volume;
            _audio.Play();
            return true;
        }

        private static AudioClip CreateTone(string name, float start, float end)
        {
            const int sampleRate = 24000;
            const int samples = 1920;
            var waveform = new float[samples];
            double phase = 0;
            for (int i = 0; i < samples; i++)
            {
                double progress = (double)i / samples;
                phase += 2 * Math.PI * (start + (end - start) * progress) / sampleRate;
                double envelope = Math.Min(1, Math.Min(i / 96d, (samples - 1 - i) / 192d));
                waveform[i] = (float)(Math.Sin(phase) * envelope);
            }
            var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(waveform, 0);
            return clip;
        }
    }
}
