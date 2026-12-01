// Hilo degradación: esbozos de Unity que no trae tools/integracion/ComprobarUnity (Esbozos*.cs).
// Solo firmas: lo justo para que el compilador compruebe nombres y tipos. Si Unity se queja de algo que aquí compila,
// el esbozo está mal: se corrige el esbozo, no el juego.
namespace UnityEngine.Events
{
    public class UnityEvent
    {
        public void Invoke() { }
        public void AddListener(System.Action a) { }
        public void RemoveListener(System.Action a) { }
    }
}

namespace UnityEditor
{
    public enum MessageType { None, Info, Warning, Error }

    public class EditorWindow : UnityEngine.Object
    {
        public static T GetWindow<T>(string titulo) where T : EditorWindow { return null; }
        public void Repaint() { }
    }

    public static class EditorStyles
    {
        public static UnityEngine.GUIStyle wordWrappedLabel, boldLabel;
    }

    public static class EditorGUILayout
    {
        public static void HelpBox(string texto, MessageType tipo) { }
        public static int IntField(string rotulo, int valor) { return valor; }
        public static int IntSlider(string rotulo, int valor, int min, int max) { return valor; }
        public static string TextField(string rotulo, string valor) { return valor; }
        public static void LabelField(string texto, UnityEngine.GUIStyle estilo) { }
        public static UnityEngine.Vector2 BeginScrollView(UnityEngine.Vector2 p) { return p; }
        public static void EndScrollView() { }
    }

    public class SceneView
    {
        public static void RepaintAll() { }
    }
}

namespace UnityEngine
{
    public static class Gizmos
    {
        public static Color color;
        public static void DrawLine(Vector3 a, Vector3 b) { }
        public static void DrawWireSphere(Vector3 c, float r) { }
    }
}

namespace UnityEditor
{
    public static class PrefabUtility
    {
        public static UnityEngine.Object InstantiatePrefab(UnityEngine.Object prefab, UnityEngine.Transform padre) { return null; }
    }
}
