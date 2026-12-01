// Stubs MÍNIMOS de UnityEngine/UnityEditor para comprobar tipos fuera de Unity. Solo firmas: no hacen nada.
// Solo incluye lo que usan los scripts de Assets/Scripts/Partida. No copiar a Assets/.
using System;
namespace UnityEngine
{
    public class Object
    {
        public string name;
        public static T FindAnyObjectByType<T>() where T : Object { return null; }
        public static void DontDestroyOnLoad(Object o) { }
    }
    public class Component : Object { public GameObject gameObject; }
    public class Behaviour : Component { public bool enabled; }
    public class MonoBehaviour : Behaviour { }
    public class GameObject : Object
    {
        public GameObject(string n) { }
        public T AddComponent<T>() where T : Component { return null; }
        public SceneManagement.Scene scene;
    }
    public class TextAsset : Object { public string text; }
    public static class Resources { public static T[] LoadAll<T>(string p) where T : Object { return new T[0]; } }
    public static class JsonUtility
    {
        public static T FromJson<T>(string j) { return default(T); }
        public static string ToJson(object o, bool bonito) { return ""; }
    }
    public static class Application { public static string persistentDataPath = ""; }
    public static class Debug { public static void Log(object o) { } public static void LogWarning(object o) { } }
    public static class Mathf { public static float Min(float a, float b) { return a; } public static float Max(float a, float b) { return a; } public static int Max(int a, int b) { return a; } }
    public static class Time { public static float unscaledTime; }
    public static class Screen { public static int width, height; }
    public enum CursorLockMode { None, Locked, Confined }
    public static class Cursor { public static CursorLockMode lockState; public static bool visible; }
    public enum KeyCode { None, Space, Alpha1, Alpha2, Alpha3, Alpha4, G, L, F9 }
    public enum EventType { KeyDown, Repaint }
    public class Event { public static Event current; public EventType type; public KeyCode keyCode; public void Use() { } }
    public struct Rect { public Rect(float x, float y, float w, float h) { } }
    public struct Vector2 { }
    public enum FontStyle { Normal, Bold }
    public class GUIStyle { public GUIStyle(GUIStyle o) { } public bool wordWrap, richText; public int fontSize; public FontStyle fontStyle; }
    public class GUISkin { public GUIStyle label, box; }
    public class GUILayoutOption { }
    public static class GUI { public static GUISkin skin; public static bool enabled; }
    public static class GUILayout
    {
        public static void BeginArea(Rect r, GUIStyle s) { }
        public static void EndArea() { }
        public static void Label(string t, GUIStyle s) { }
        public static void Label(string t, params GUILayoutOption[] o) { }
        public static bool Button(string t, params GUILayoutOption[] o) { return false; }
        public static bool Toggle(bool v, string t, params GUILayoutOption[] o) { return v; }
        public static Vector2 BeginScrollView(Vector2 v, params GUILayoutOption[] o) { return v; }
        public static void EndScrollView() { }
        public static void BeginHorizontal(params GUILayoutOption[] o) { }
        public static void EndHorizontal() { }
        public static void Space(float f) { }
        public static GUILayoutOption Height(float f) { return null; }
    }
    public class TooltipAttribute : Attribute { public TooltipAttribute(string t) { } }
    public class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int o) { } }
    namespace SceneManagement { public struct Scene { } }
}
namespace UnityEditor
{
    public class MenuItem : Attribute { public MenuItem(string r) { } }
    public static class Selection { public static UnityEngine.GameObject activeGameObject; }
    public static class Undo { public static void RegisterCreatedObjectUndo(UnityEngine.Object o, string n) { } }
}
namespace UnityEditor.SceneManagement
{
    public static class EditorSceneManager { public static bool MarkSceneDirty(UnityEngine.SceneManagement.Scene s) { return true; } }
}
