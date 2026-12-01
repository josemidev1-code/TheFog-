// Hilo degradación: copia de tools/integracion/ComprobarUnity/Esbozos2.cs (hilo integración), con lo que le faltaba para este hilo
// marcado con «Hilo degradación». Se copia en vez de enlazarla para poder añadir miembros a sus clases.
// Hilo integración: esbozos del Input System, de UnityEditor y de TheFog.Puesto.PInput (copia de firmas de
// Assets/Scripts/Puesto/PuestoCore.cs, que no se compila aquí porque arrastra el resto del puesto).
using System;
using UnityEngine;

namespace UnityEngine.InputSystem
{
    public enum Key { None, Space, Enter, Tab, A, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
        Digit1, Digit2, Digit3, Digit4, Digit5, Digit6, Digit7, Digit8, Digit9, Digit0, LeftShift, RightShift, LeftArrow, RightArrow, UpArrow, DownArrow, Escape,
        F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12, Numpad1, Numpad2, Numpad3, Numpad4, Numpad5, Numpad6, Numpad7, Numpad8, Numpad9, Numpad0, NumpadEnter, Backspace }
    namespace Controls
    {
        public class InputControl { public string name; }
        public class ButtonControl : InputControl { public bool wasPressedThisFrame, wasReleasedThisFrame, isPressed; public float ReadValue() { return 0; } }
        public class KeyControl : ButtonControl { }
        public class Vector2Control : InputControl { public Vector2 ReadValue() { return default(Vector2); } }
        public class StickControl : Vector2Control { }
        public class DpadControl : Vector2Control { public ButtonControl up, down, left, right; }
    }
    public class InputDevice { public bool enabled, added; public string name, displayName; }
    public class Keyboard : InputDevice
    {
        public static Keyboard current;
        public Controls.KeyControl this[Key k] { get { return null; } }
        public Controls.KeyControl aKey, bKey, cKey, dKey, eKey, fKey, gKey, hKey, iKey, jKey, kKey, lKey, mKey, nKey, oKey, pKey, qKey, rKey, sKey, tKey, uKey, vKey, wKey, xKey, yKey, zKey,
            spaceKey, enterKey, numpadEnterKey, escapeKey, tabKey, leftShiftKey, rightShiftKey, upArrowKey, downArrowKey, leftArrowKey, rightArrowKey,
            digit1Key, digit2Key, digit3Key, digit4Key, digit5Key, digit6Key, digit7Key, digit8Key, digit9Key, digit0Key,
            numpad1Key, numpad2Key, numpad3Key, numpad4Key, numpad5Key, numpad6Key, numpad7Key, numpad8Key, numpad9Key, numpad0Key,
            f1Key, f2Key, f3Key, f4Key, f5Key, f6Key, f7Key, f8Key, f9Key, f10Key, f11Key, f12Key, backspaceKey;
        public Controls.ButtonControl anyKey;
    }
    public class Mouse : InputDevice
    {
        public static Mouse current;
        public Controls.ButtonControl leftButton, rightButton, middleButton;
        public Controls.Vector2Control delta, position, scroll;
    }
    public class Gamepad : InputDevice
    {
        public static Gamepad current;
        public Controls.ButtonControl buttonSouth, buttonNorth, buttonEast, buttonWest, startButton, selectButton, leftShoulder, rightShoulder, leftStickButton, rightStickButton, leftTrigger, rightTrigger;
        public Controls.StickControl leftStick, rightStick;
        public Controls.DpadControl dpad;
    }
    public class InputSettings
    {
        public enum BackgroundBehavior { ResetAndDisableNonBackgroundDevices, ResetAndDisableAllDevices, IgnoreFocus }
        public enum EditorInputBehaviorInPlayMode { PointersAndKeyboardsRespectGameViewFocus, AllDevicesRespectGameViewFocus, AllDeviceInputAlwaysGoesToGameView }
        public BackgroundBehavior backgroundBehavior;
        public EditorInputBehaviorInPlayMode editorInputBehaviorInPlayMode;
    }
    public static class InputSystem
    {
        public static System.Collections.ObjectModel.ReadOnlyCollection<InputDevice> devices;
        public static InputSettings settings;
        public static T AddDevice<T>(string n = null) where T : InputDevice { return null; }
        public static void RemoveDevice(InputDevice d) { }
        public static void EnableDevice(InputDevice d) { }
        public static void DisableDevice(InputDevice d) { }
        public static void QueueStateEvent<T>(InputDevice d, T s, double t = -1) where T : struct { }
        public static void Update() { }
    }
    namespace LowLevel
    {
        public struct KeyboardState { public KeyboardState(params Key[] k) { } }
        public struct MouseState { }
        public struct GamepadState { }
    }
}

namespace TheFog.Puesto
{
    public static class ProcAudio { public static AudioClip Hum, Wind, Static, Beep, Click, Knock, Step, Heart, Alarm, Sting; }
    public static class PInput
    {
        public static float MouseSensitivity = 0.09f;
        public const float ZonaMuerta = 0.3f;
        public static Vector2 Move() { return default(Vector2); }
        public static Vector2 Look() { return default(Vector2); }
        public static bool Interact => false;
        public static bool InteractHeld => false;
        public static bool Flashlight => false;
        public static bool Pause => false;
        public static bool Back => false;
        public static bool Report => false;
        public static bool NextCam => false;
        public static bool PrevCam => false;
        public static bool Restart => false;
        public static int AdjustX => 0;
        public static int AdjustY => 0;
        public static bool Quit => false;
        public static bool Confirm => false;
        public static bool Sprint => false;
        public static int NumberPressed() { return -1; }
    }
}

namespace UnityEditor
{
    public class MenuItem : Attribute { public MenuItem(string r) { } public MenuItem(string r, bool v) { } public MenuItem(string r, bool v, int p) { } }
    public class InitializeOnLoadAttribute : Attribute { }
    public class InitializeOnLoadMethodAttribute : Attribute { }
    public static class Selection { public static UnityEngine.GameObject activeGameObject; public static UnityEngine.Object activeObject; }
    public static class Undo { public static void RegisterCreatedObjectUndo(UnityEngine.Object o, string n) { } }
    public enum PlayModeStateChange { EnteredEditMode, ExitingEditMode, EnteredPlayMode, ExitingPlayMode }
    public static class EditorApplication
    {
        public static event Action<PlayModeStateChange> playModeStateChanged;
        public static Action update;
        public static bool isPlaying, isCompiling;
        public static void EnterPlaymode() { }
        public static void ExitPlaymode() { }
        public static void Exit(int c) { }
    }
    public static class SessionState
    {
        public static bool GetBool(string k, bool d) { return d; }
        public static void SetBool(string k, bool v) { }
        public static int GetInt(string k, int d) { return d; }
        public static void SetInt(string k, int v) { }
        public static void EraseInt(string k) { }
        public static void EraseBool(string k) { }
    }
    public static class GameObjectUtility { public static int GetMonoBehavioursWithMissingScriptCount(UnityEngine.GameObject g) { return 0; } }
    public static class AssetDatabase { public static void Refresh() { } public static T LoadAssetAtPath<T>(string p) where T : UnityEngine.Object { return null; } }
}
namespace UnityEditor.SceneManagement
{
    public enum OpenSceneMode { Single, Additive }
    public static class EditorSceneManager
    {
        public static bool MarkSceneDirty(UnityEngine.SceneManagement.Scene s) { return true; }
        public static UnityEngine.SceneManagement.Scene OpenScene(string p) { return default(UnityEngine.SceneManagement.Scene); }
        public static UnityEngine.SceneManagement.Scene OpenScene(string p, OpenSceneMode m) { return default(UnityEngine.SceneManagement.Scene); }
        public static bool SaveScene(UnityEngine.SceneManagement.Scene s) { return true; }
    }
}
