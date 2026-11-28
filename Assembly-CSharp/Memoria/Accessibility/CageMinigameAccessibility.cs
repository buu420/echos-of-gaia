using System;
using Memoria.Prime;
using Memoria.ScreenReader;
using UnityEngine;

namespace Memoria.Accessibility
{
    /// <summary>Reads the movement of the suspended cage in Alexandria's dungeon.</summary>
    public class CageMinigameAccessibility : PersistenSingleton<CageMinigameAccessibility>
    {
        private const int CageField = 1208;
        private const int PositionIndex = 34;
        private const int VelocityIndex = 40;
        private const int InputForceIndex = 43;
        private const int InputCooldownIndex = 45;
        private const int ControlsEnabledIndex = 48;
        private const int CageBreakPosition = 55000;
        private const int PositionUnitsPerPixel = 256;
        private const int TonePositionRange = 10000;

        private bool _isActive;
        private bool _instructionsAnnounced;
        private bool _skipRequested;
        private int _lastRenderedPosition;
        private int _lastSpokenDirection;
        private float _nextSpeechAttempt;
        private EventVariableMonitor _variableMonitor;
        private AudioCueManager _audioCueManager;

        public void Initialize()
        {
            if (_isActive || FF9StateSystem.Common.FF9.fldMapNo != CageField)
                return;
            int position = EventVariableMonitor.GetMapInt24(PositionIndex);
            if (position >= CageBreakPosition)
                return;

            _isActive = true;
            _instructionsAnnounced = false;
            _skipRequested = false;
            _lastRenderedPosition = position / PositionUnitsPerPixel;
            _lastSpokenDirection = 0;
            _nextSpeechAttempt = 0f;
            if (Configuration.Accessibility.CageMinigameUseTones && _audioCueManager == null)
            {
                GameObject audioObject = new GameObject("CageMinigameAudio");
                audioObject.transform.SetParent(transform);
                _audioCueManager = audioObject.AddComponent<AudioCueManager>();
            }
            if (Application.isEditor)
            {
                if (_variableMonitor == null)
                    _variableMonitor = new EventVariableMonitor();
                _variableMonitor.StartTracking();
                EventVariableMonitor.DumpAllMapVariables();
            }
        }

        public void Shutdown()
        {
            if (!_isActive)
                return;

            _isActive = false;
            if (_audioCueManager != null)
                _audioCueManager.StopContinuousTone();
            if (_variableMonitor != null && Application.isEditor)
                _variableMonitor.StopTrackingAndReport();
            Log.Message("[CageMinigameAccessibility] Shutdown complete");
        }

        private void Update()
        {
            if (!_isActive)
                return;
            if (FF9StateSystem.Common.FF9.fldMapNo != CageField || EventHUD.CurrentHUD != MinigameHUD.SwingACage)
            {
                Shutdown();
                return;
            }
            if (_skipRequested)
                return;

            UIManager ui = PersistenSingleton<UIManager>.Instance;
            if (ui.State != UIManager.UIState.FieldHUD || ui.IsPause || ui.IsLoading || !HonoInputManager.ApplicationIsActivated())
            {
                if (_audioCueManager != null)
                    _audioCueManager.StopContinuousTone();
                return;
            }

            int position = EventVariableMonitor.GetMapInt24(PositionIndex);
            if (position >= CageBreakPosition)
            {
                Log.Message("[CageMinigameAccessibility] Minigame ending - position threshold reached");
                ScreenReaderManager.Instance.Speak("The cage breaks.", false);
                if (_audioCueManager != null && Configuration.Accessibility.CageMinigameAudioFeedback)
                    _audioCueManager.PlaySuccess();
                Shutdown();
                return;
            }

            // The HUD appears during phase 13. Steiner enables Left and Right after his opening animation.
            if (EventVariableMonitor.GetMapByte(ControlsEnabledIndex) != 1)
                return;

            if (!_instructionsAnnounced)
            {
                _instructionsAnnounced = true;
                string instruction = "Swing the cage. Tap Left or Right on the D-pad, or use the arrow keys. Keep tapping in the direction the cage swings. Switch when it turns.";
                if (Configuration.Accessibility.CageMinigameSkipEnabled)
                    instruction += " The optional keyboard shortcut is Enter to skip.";
                ScreenReaderManager.Instance.Speak(instruction, false);
                Log.Message("[CageMinigame] Controls ready. Map: {0}, ScenarioCounter: {1}", CageField, FF9StateSystem.EventState.ScenarioCounter);
            }

            if (Configuration.Accessibility.CageMinigameSkipEnabled && Input.GetKeyDown(KeyCode.Return))
            {
                SkipMinigame();
                return;
            }
            if (_variableMonitor != null && Application.isEditor)
                _variableMonitor.Update();
            if (!Configuration.Accessibility.CageMinigameAudioFeedback)
                return;

            if (_audioCueManager != null && Configuration.Accessibility.CageMinigameUseTones)
            {
                _audioCueManager.StartContinuousTone();
                _audioCueManager.UpdatePositionTone((float)position / TonePositionRange);
            }
            AnnounceDirection(position);
        }

        private void AnnounceDirection(int position)
        {
            // Field 1208, code 7 offsets 105 and 126 use this X coordinate for the cage overlays.
            int renderedPosition = position / PositionUnitsPerPixel;
            int direction = Math.Sign(renderedPosition - _lastRenderedPosition);
            _lastRenderedPosition = renderedPosition;
            if (position == 0 && EventVariableMonitor.GetMapInt24(VelocityIndex) == 0 &&
                EventVariableMonitor.GetMapInt16(InputForceIndex) == 0)
            {
                _lastSpokenDirection = 0;
                return;
            }
            if (direction == 0 || direction == _lastSpokenDirection || Time.time < _nextSpeechAttempt)
                return;

            if (ScreenReaderManager.Instance.TrySpeak(direction < 0 ? "Swinging left" : "Swinging right", true))
                _lastSpokenDirection = direction;
            else
                _nextSpeechAttempt = Time.time + .1f;
        }

        private void SkipMinigame()
        {
            Log.Message("[CageMinigameAccessibility] Skip requested");
            _skipRequested = true;
            ScreenReaderManager.Instance.Speak("Skipping cage minigame", false);
            if (_audioCueManager != null)
                _audioCueManager.StopContinuousTone();

            // The pre-existing Return shortcut exits the loop. The native script performs the field handoff.
            EventVariableMonitor.SetMapInt24(PositionIndex, CageBreakPosition + 1);
        }

        public void DebugDumpVariables()
        {
            Log.Message("[CageMinigameAccessibility] Map position: {0}; velocity: {1}; input force: {2}; cooldown: {3}",
                EventVariableMonitor.GetMapInt24(PositionIndex), EventVariableMonitor.GetMapInt24(VelocityIndex),
                EventVariableMonitor.GetMapInt16(InputForceIndex), EventVariableMonitor.GetMapInt16(InputCooldownIndex));
        }

        private void OnDestroy()
        {
            Shutdown();
        }
    }
}
