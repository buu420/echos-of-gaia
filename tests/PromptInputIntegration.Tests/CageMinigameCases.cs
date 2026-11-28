using System;
using System.Collections.Generic;
using System.Reflection;
using Memoria;
using Memoria.Accessibility;
using Memoria.ScreenReader;
using UnityEngine;

internal static class CageMinigameCases
{
    private static readonly MethodInfo Update = typeof(CageMinigameAccessibility).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);

    internal static void AddTests(Action<string, Action> test)
    {
        test("cage instructions wait for native input readiness and identify directional taps", () => {
            var cage = Open();
            Tick(cage);
            Require(ScreenReaderManager.Instance.Messages.Count == 0, "Instructions ran while the cage still ignored directions");
            EventVariableMonitor.Ready = true;
            Tick(cage);
            string instruction = ScreenReaderManager.Instance.Messages[0];
            Require(instruction.Contains("D-pad") && instruction.Contains("arrow keys") && instruction.Contains("Tap"), "Directions and fresh input were not explained");
            Tick(cage);
            Require(ScreenReaderManager.Instance.Messages.Count == 1, "Rest speech interrupted the directions");
        });

        test("cage feedback announces slow motion once and reports its first reversal", () => {
            var cage = Open();
            EventVariableMonitor.Ready = true;
            Tick(cage);
            ScreenReaderManager.Instance.Messages.Clear();

            Tick(cage, 268, 87);
            Require(ScreenReaderManager.Instance.Messages.Count == 1 && ScreenReaderManager.Instance.Messages[0].Contains("right", StringComparison.OrdinalIgnoreCase), "A small rightward swing was not reported");
            Tick(cage, 703, 110);
            Tick(cage, 30450, 121);
            Tick(cage, 30500, 0);
            Require(ScreenReaderManager.Instance.Messages.Count == 1, "Position changes or a stationary turn repeated or interrupted the movement cue");
            Tick(cage, 30200, -7);
            Require(ScreenReaderManager.Instance.Messages.Count == 2 && ScreenReaderManager.Instance.Messages[1].Contains("left", StringComparison.OrdinalIgnoreCase), "The first leftward movement after the turn was not reported");
            Require(EventVariableMonitor.Writes == 0, "Movement feedback changed the native cage state");
        });

        test("first left tap cannot announce nonexistent rightward movement", () => {
            var cage = Open();
            EventVariableMonitor.Ready = true;
            Tick(cage);
            ScreenReaderManager.Instance.Messages.Clear();

            Tick(cage, 0, 1);
            Tick(cage, 1, -45);
            Require(ScreenReaderManager.Instance.Messages.Count == 0, "Subpixel physics changes were reported as visible swings");
            Tick(cage, -280, -80);
            Require(ScreenReaderManager.Instance.Messages.Count == 1 && ScreenReaderManager.Instance.Messages[0].Contains("left", StringComparison.OrdinalIgnoreCase), "The first visible leftward swing was not reported");
        });

        test("configured cage shortcut remains keyboard-only and can be disabled", () => {
            var cage = Open();
            EventVariableMonitor.Ready = true;
            Configuration.Accessibility.CageMinigameSkipEnabled = false;
            UnityEngine.Input.Down.Add(KeyCode.Return);
            Tick(cage);
            Require(EventVariableMonitor.Writes == 0, "Disabled keyboard shortcut changed the cage state");

            Configuration.Accessibility.CageMinigameSkipEnabled = true;
            UnityEngine.Input.Down.Clear();
            var pad = PersistenSingleton<UnityXInput.XInputManager>.Instance;
            var raw = new XInputDotNetPure.GamePadState.RawState();
            pad.PreviousState = new XInputDotNetPure.GamePadState(true, raw, XInputDotNetPure.GamePadDeadZone.Circular);
            raw.Gamepad.wButtons = 0x1000;
            pad.CurrentState = new XInputDotNetPure.GamePadState(true, raw, XInputDotNetPure.GamePadDeadZone.Circular);
            Require(UnityXInput.Input.GetButtonDown("JoystickButton0"), "Fixture did not press native controller Confirm");
            Tick(cage);
            Require(EventVariableMonitor.Writes == 0, "Controller Confirm changed the cage state");

            UnityEngine.Input.Down.Add(KeyCode.Return);
            Tick(cage);
            Require(EventVariableMonitor.Writes == 1 && EventVariableMonitor.Position == 55001, "Configured Return did not request the existing skip");
        });
    }

    private static CageMinigameAccessibility Open()
    {
        FF9StateSystem.Common.FF9.fldMapNo = 1208;
        FF9StateSystem.EventState.ScenarioCounter = 5020;
        EventHUD.CurrentHUD = MinigameHUD.SwingACage;
        UIManager.Instance.State = UIManager.UIState.FieldHUD;
        EventVariableMonitor.Ready = false;
        EventVariableMonitor.Position = EventVariableMonitor.Velocity = EventVariableMonitor.Writes = 0;
        ScreenReaderManager.Instance.Messages.Clear();
        Configuration.Accessibility.CageMinigameAudioFeedback = true;
        Configuration.Accessibility.CageMinigameUseTones = false;
        Configuration.Accessibility.CageMinigameSkipEnabled = true;
        Time.time += 3f;
        var cage = new CageMinigameAccessibility();
        cage.Initialize();
        return cage;
    }

    private static void Tick(CageMinigameAccessibility cage, int position = 0, int velocity = 0)
    {
        Time.time += .25f;
        EventVariableMonitor.Position = position;
        EventVariableMonitor.Velocity = velocity;
        Update.Invoke(cage, null);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}

public enum MinigameHUD { None, SwingACage }
public static class EventHUD { public static MinigameHUD CurrentHUD; }

namespace UnityEngine
{
    public static class Application { public static bool isEditor; }
    public static class Time { public static float time; }
    public sealed class Transform { public void SetParent(Transform parent) { } }
    public sealed class GameObject
    {
        public readonly Transform transform = new Transform();
        public GameObject(string name) { }
        public T AddComponent<T>() where T : new() => new T();
    }
}

namespace Memoria.Prime
{
    public static class Log
    {
        public static void Message(string message, params object[] args) { }
        public static void Error(string message, params object[] args) { }
    }
}

namespace Memoria.ScreenReader
{
    public sealed class ScreenReaderManager
    {
        public static readonly ScreenReaderManager Instance = new ScreenReaderManager();
        public readonly List<string> Messages = new List<string>();
        public void Initialize() { }
        public void Speak(string message, bool interrupt) => Messages.Add(message);
        public bool TrySpeak(string message, bool interrupt) { Speak(message, interrupt); return true; }
    }
}

namespace Memoria.Accessibility
{
    public sealed class AudioCueManager
    {
        public void StartContinuousTone() { }
        public void StopContinuousTone() { }
        public void UpdatePositionTone(float position) { }
        public void PlaySuccess() { }
    }

    public sealed class EventVariableMonitor
    {
        public static bool Ready;
        public static int Position, Velocity, Writes;
        public static int GetMapByte(int index) => index == 48 && Ready ? 1 : 0;
        public static int GetMapInt24(int index) => index == 34 ? Position : index == 40 ? Velocity : 0;
        public static int GetMapInt16(int index) => 0;
        public static int GetGlobalInt24(int index) => 0;
        public static int GetGlobalInt16(int index) => 0;
        public static void SetMapInt24(int index, int value) { if (index == 34) Position = value; Writes++; }
        public void StartTracking() { }
        public static void DumpAllMapVariables() { }
        public void StopTrackingAndReport() { }
        public void Update() { }
    }
}
