// Visor de interfaz (hilo interfaces 2, 9/12/2026): un UnityEngine mínimo que FUNCIONA, hecho sobre SkiaSharp.
// No es un esbozo para comprobar tipos (eso lo hacen tools/menu, tools/dialogos_2…): aquí GUI.DrawTexture, GUI.Label,
// GUI.matrix, GUIStyle.CalcHeight, Texture2D.LoadImage, Resources.Load… hacen de verdad su trabajo sobre un lienzo, para
// poder ejecutar el OnGUI del juego fuera de Unity y guardar la pantalla en un PNG.
// Lo que NO es igual que Unity: el ajuste de línea y el alto de renglón son los de Skia/FreeType (muy parecidos, no
// idénticos), no hay sombreadores (Graphics.DrawTexture pinta la textura sin material) y no hay escena ni físicas.
using System;
using System.Collections.Generic;
using System.IO;
using SkiaSharp;

namespace UnityEngine
{
    // ------------------------------------------------------------------ Matemáticas
    public static class Mathf
    {
        public const float PI = 3.14159265f, Deg2Rad = PI / 180f, Rad2Deg = 180f / PI, Infinity = float.PositiveInfinity, Epsilon = 1.401298E-45f;
        public static float Abs(float v) => Math.Abs(v);
        public static int Abs(int v) => Math.Abs(v);
        public static float Min(float a, float b) => a < b ? a : b;
        public static float Min(float a, float b, float c) => Min(a, Min(b, c));
        public static int Min(int a, int b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static float Max(float a, float b, float c) => Max(a, Max(b, c));
        public static int Max(int a, int b) => a > b ? a : b;
        public static int Max(int a, int b, int c) => Max(a, Max(b, c));
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t;
        public static float InverseLerp(float a, float b, float v) => a != b ? Clamp01((v - a) / (b - a)) : 0f;
        public static float Round(float v) => (float)Math.Round(v, MidpointRounding.ToEven);
        public static int RoundToInt(float v) => (int)Math.Round(v, MidpointRounding.ToEven);
        public static float Floor(float v) => (float)Math.Floor(v);
        public static int FloorToInt(float v) => (int)Math.Floor(v);
        public static float Ceil(float v) => (float)Math.Ceiling(v);
        public static int CeilToInt(float v) => (int)Math.Ceiling(v);
        public static float Sqrt(float v) => (float)Math.Sqrt(v);
        public static float Sin(float v) => (float)Math.Sin(v);
        public static float Cos(float v) => (float)Math.Cos(v);
        public static float Tan(float v) => (float)Math.Tan(v);
        public static float Atan2(float y, float x) => (float)Math.Atan2(y, x);
        public static float Acos(float v) => (float)Math.Acos(v);
        public static float Asin(float v) => (float)Math.Asin(v);
        public static float Pow(float a, float b) => (float)Math.Pow(a, b);
        public static float Exp(float a) => (float)Math.Exp(a);
        public static float Log(float a) => (float)Math.Log(a);
        public static float Sign(float v) => v >= 0f ? 1f : -1f;
        public static float Repeat(float t, float len) => Clamp(t - Floor(t / len) * len, 0f, len);
        public static float PingPong(float t, float len) { t = Repeat(t, len * 2f); return len - Abs(t - len); }
        public static float MoveTowards(float a, float b, float d) => Abs(b - a) <= d ? b : a + Sign(b - a) * d;
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = -2f * t * t * t + 3f * t * t; return b * t + a * (1f - t); }
        public static float DeltaAngle(float a, float b) { float d = Repeat(b - a, 360f); if (d > 180f) d -= 360f; return d; }
        public static bool Approximately(float a, float b) => Abs(b - a) < Max(1E-06f * Max(Abs(a), Abs(b)), Epsilon * 8f);
        public static float PerlinNoise(float x, float y)
        {
            int x0 = FloorToInt(x), y0 = FloorToInt(y);
            float tx = x - x0, ty = y - y0;
            tx = tx * tx * (3f - 2f * tx); ty = ty * ty * (3f - 2f * ty);
            float a = H(x0, y0), b = H(x0 + 1, y0), c = H(x0, y0 + 1), d = H(x0 + 1, y0 + 1);
            return LerpUnclamped(LerpUnclamped(a, b, tx), LerpUnclamped(c, d, tx), ty);
        }
        static float H(int x, int y) { uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return (h & 0xFFFF) / 65535f; }
    }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0);
        public static Vector2 one => new Vector2(1, 1);
        public static Vector2 up => new Vector2(0, 1);
        public static Vector2 right => new Vector2(1, 0);
        public float magnitude => Mathf.Sqrt(x * x + y * y);
        public float sqrMagnitude => x * x + y * y;
        public Vector2 normalized { get { float m = magnitude; return m > 1e-6f ? new Vector2(x / m, y / m) : zero; } }
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator -(Vector2 a) => new Vector2(-a.x, -a.y);
        public static Vector2 operator *(Vector2 a, float k) => new Vector2(a.x * k, a.y * k);
        public static Vector2 operator *(float k, Vector2 a) => new Vector2(a.x * k, a.y * k);
        public static Vector2 operator /(Vector2 a, float k) => new Vector2(a.x / k, a.y / k);
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) { t = Mathf.Clamp01(t); return new Vector2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t); }
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y);
        public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0f);
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public Vector3(float x, float y) { this.x = x; this.y = y; this.z = 0; }
        public static Vector3 zero => new Vector3(0, 0, 0);
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 forward => new Vector3(0, 0, 1);
        public static Vector3 right => new Vector3(1, 0, 0);
        public float magnitude => Mathf.Sqrt(x * x + y * y + z * z);
        public float sqrMagnitude => x * x + y * y + z * z;
        public Vector3 normalized { get { float m = magnitude; return m > 1e-6f ? new Vector3(x / m, y / m, z / m) : zero; } }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float k) => new Vector3(a.x * k, a.y * k, a.z * k);
        public static Vector3 operator *(float k, Vector3 a) => new Vector3(a.x * k, a.y * k, a.z * k);
        public static Vector3 operator /(Vector3 a, float k) => new Vector3(a.x / k, a.y / k, a.z / k);
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { t = Mathf.Clamp01(t); return a + (b - a) * t; }
    }

    public struct Vector4 { public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } }

    public struct Quaternion
    {
        public float x, y, z, w;
        public static Quaternion identity => new Quaternion { w = 1f };
        public static Quaternion Euler(float x, float y, float z) => new Quaternion { x = x, y = y, z = z, w = 1f };
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1, 1);
        public static Color black => new Color(0, 0, 0, 1);
        public static Color clear => new Color(0, 0, 0, 0);
        public static Color red => new Color(1, 0, 0, 1);
        public static Color green => new Color(0, 1, 0, 1);
        public static Color blue => new Color(0, 0, 1, 1);
        public static Color gray => new Color(0.5f, 0.5f, 0.5f, 1);
        public static Color grey => gray;
        public static Color yellow => new Color(1f, 0.92f, 0.016f, 1f);
        public float grayscale => 0.299f * r + 0.587f * g + 0.114f * b;
        public static Color Lerp(Color a, Color b, float t) { t = Mathf.Clamp01(t); return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t); }
        public static Color operator *(Color a, Color b) => new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a);
        public static Color operator *(Color a, float k) => new Color(a.r * k, a.g * k, a.b * k, a.a * k);
        public static Color operator *(float k, Color a) => a * k;
        public static Color operator +(Color a, Color b) => new Color(a.r + b.r, a.g + b.g, a.b + b.b, a.a + b.a);
        public static Color operator -(Color a, Color b) => new Color(a.r - b.r, a.g - b.g, a.b - b.b, a.a - b.a);
        public static bool operator ==(Color a, Color b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;
        public static bool operator !=(Color a, Color b) => !(a == b);
        public override bool Equals(object o) => o is Color c && c == this;
        public override int GetHashCode() => (r, g, b, a).GetHashCode();
        public static implicit operator Color32(Color c) => new Color32(B(c.r), B(c.g), B(c.b), B(c.a));
        public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
        static byte B(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);
        internal SKColor Sk => new SKColor(B(r), B(g), B(b), B(a));
    }

    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color32 Lerp(Color32 a, Color32 b, float t) { return (Color32)Color.Lerp(a, b, t); }
    }

    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; }
        public Rect(Vector2 pos, Vector2 size) { x = pos.x; y = pos.y; width = size.x; height = size.y; }
        public float xMin { get => x; set { width += x - value; x = value; } }
        public float yMin { get => y; set { height += y - value; y = value; } }
        public float xMax { get => x + width; set => width = value - x; }
        public float yMax { get => y + height; set => height = value - y; }
        public Vector2 center { get => new Vector2(x + width * 0.5f, y + height * 0.5f); set { x = value.x - width * 0.5f; y = value.y - height * 0.5f; } }
        public Vector2 position { get => new Vector2(x, y); set { x = value.x; y = value.y; } }
        public Vector2 size { get => new Vector2(width, height); set { width = value.x; height = value.y; } }
        public Vector2 min => new Vector2(x, y);
        public Vector2 max => new Vector2(xMax, yMax);
        public bool Contains(Vector2 p) => p.x >= x && p.x < xMax && p.y >= y && p.y < yMax;
        public bool Contains(Vector3 p) => p.x >= x && p.x < xMax && p.y >= y && p.y < yMax;
        public bool Overlaps(Rect o) => o.xMax > x && o.x < xMax && o.yMax > y && o.y < yMax;
        public static Rect MinMaxRect(float x0, float y0, float x1, float y1) => new Rect(x0, y0, x1 - x0, y1 - y0);
        public static Rect zero => new Rect(0, 0, 0, 0);
        internal SKRect Sk => new SKRect(x, y, x + width, y + height);
        public override string ToString() => $"({x}, {y}, {width}, {height})";
    }

    public class RectOffset
    {
        public int left, right, top, bottom;
        public RectOffset() { }
        public RectOffset(int left, int right, int top, int bottom) { this.left = left; this.right = right; this.top = top; this.bottom = bottom; }
        public int horizontal => left + right;
        public int vertical => top + bottom;
    }

    /// <summary>Solo lo que usa IMGUI: una transformación afín 2D.</summary>
    public struct Matrix4x4
    {
        internal SKMatrix m;
        internal bool puesta;
        internal SKMatrix Sk => puesta ? m : SKMatrix.Identity;
        public static Matrix4x4 identity => new Matrix4x4 { m = SKMatrix.Identity, puesta = true };
        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) => new Matrix4x4 { m = SKMatrix.Concat(a.Sk, b.Sk), puesta = true };
        public static Matrix4x4 TRS(Vector3 t, Quaternion q, Vector3 s)
        {
            var r = SKMatrix.CreateScale(s.x, s.y);
            r = SKMatrix.Concat(SKMatrix.CreateRotationDegrees(q.z), r);
            r = SKMatrix.Concat(SKMatrix.CreateTranslation(t.x, t.y), r);
            return new Matrix4x4 { m = r, puesta = true };
        }
        public static Matrix4x4 Translate(Vector3 t) => new Matrix4x4 { m = SKMatrix.CreateTranslation(t.x, t.y), puesta = true };
        public static Matrix4x4 Scale(Vector3 s) => new Matrix4x4 { m = SKMatrix.CreateScale(s.x, s.y), puesta = true };
        public Vector3 MultiplyPoint3x4(Vector3 p) { var q = Sk.MapPoint(p.x, p.y); return new Vector3(q.X, q.Y, p.z); }
        public Vector3 MultiplyPoint(Vector3 p) => MultiplyPoint3x4(p);
    }

    // ------------------------------------------------------------------ Motor
    public static class Time
    {
        public static float time, unscaledTime, deltaTime = 1f / 60f, unscaledDeltaTime = 1f / 60f, timeScale = 1f, realtimeSinceStartup;
        public static int frameCount;
        /// <summary>Visor: avanza el reloj.</summary>
        public static void Avanza(float s) { time += s; unscaledTime += s; realtimeSinceStartup += s; frameCount++; }
    }

    public static class Screen
    {
        public static int width = 1920, height = 1080;
        public static bool fullScreen;
        public static float dpi = 96f;
    }

    public static class Application
    {
        public static bool isPlaying = true, isEditor = false, runInBackground;
        public static string persistentDataPath = "/tmp", dataPath = "/tmp", streamingAssetsPath = "/tmp";
        public static void Quit() { }
    }

    public static class Debug
    {
        public static bool Silencio;
        public static void Log(object o) { if (!Silencio) Console.WriteLine("[log] " + o); }
        public static void LogWarning(object o) { Console.WriteLine("[aviso] " + o); }
        public static void LogError(object o) { Console.WriteLine("[ERROR] " + o); }
        public static void LogException(Exception e) { Console.WriteLine("[EXCEPCIÓN] " + e); }
    }

    [Flags] public enum HideFlags { None = 0, HideInHierarchy = 1, HideInInspector = 2, DontSaveInEditor = 4, NotEditable = 8, DontSaveInBuild = 16, DontUnloadUnusedAsset = 32, DontSave = 52, HideAndDontSave = 61 }

    public class Object
    {
        public string name = "";
        public HideFlags hideFlags;
        public static void Destroy(Object o) { }
        public static void Destroy(Object o, float t) { }
        public static void DestroyImmediate(Object o) { }
        public static void DontDestroyOnLoad(Object o) { }
        public static T FindFirstObjectByType<T>() where T : Object => null;
        public static T FindAnyObjectByType<T>() where T : Object => null;
        public static T FindObjectOfType<T>() where T : Object => null;
        public static implicit operator bool(Object o) => o != null;
        public int GetInstanceID() => GetHashCode();
    }

    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject != null ? gameObject.transform : null;
        public T GetComponent<T>() where T : class => gameObject != null ? gameObject.GetComponent<T>() : null;
        public T GetComponentInChildren<T>() where T : class => GetComponent<T>();
        public T GetComponentInParent<T>() where T : class => GetComponent<T>();
    }

    public class Behaviour : Component { public bool enabled = true; public bool isActiveAndEnabled => enabled; }

    public class MonoBehaviour : Behaviour
    {
        public void Invoke(string m, float t) { }
        public Coroutine StartCoroutine(System.Collections.IEnumerator e) => null;
        public void StopAllCoroutines() { }
    }
    public class Coroutine { }
    public class ScriptableObject : Object { }

    public class Transform : Component
    {
        public Vector3 position, eulerAngles, localPosition, localScale = Vector3.one, localEulerAngles;
        public Quaternion rotation = Quaternion.identity, localRotation = Quaternion.identity;
        public Transform parent;
        public Vector3 forward => new Vector3(Mathf.Sin(eulerAngles.y * Mathf.Deg2Rad), 0f, Mathf.Cos(eulerAngles.y * Mathf.Deg2Rad));
        public void SetParent(Transform p, bool mundo = true) { parent = p; }
    }

    public class GameObject : Object
    {
        readonly List<Component> componentes = new List<Component>();
        public Transform transform;
        public bool activeSelf = true, activeInHierarchy = true;
        public GameObject(string nombre = "GameObject") { name = nombre; transform = new Transform { gameObject = this }; }
        public GameObject(string nombre, params Type[] tipos) : this(nombre) { }
        public T GetComponent<T>() where T : class { foreach (var c in componentes) if (c is T t) return t; return null; }
        public T AddComponent<T>() where T : Component, new() { var c = new T { gameObject = this }; componentes.Add(c); return c; }
        public void SetActive(bool v) { activeSelf = v; activeInHierarchy = v; }
        public static GameObject Find(string n) => null;
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class HideInInspector : Attribute { }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class TooltipAttribute : Attribute { public TooltipAttribute(string t) { } }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class HeaderAttribute : Attribute { public HeaderAttribute(string t) { } }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class TextAreaAttribute : Attribute { public TextAreaAttribute() { } public TextAreaAttribute(int a, int b) { } }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class DisallowMultipleComponent : Attribute { }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int o) { } }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class RequireComponent : Attribute { public RequireComponent(Type t) { } }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute() { } public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad, AfterAssembliesLoaded, BeforeSplashScreen, SubsystemRegistration }

    /// <summary>Visor: JsonUtility sobre System.Text.Json (campos públicos, como en Unity).</summary>
    public static class JsonUtility
    {
        static readonly System.Text.Json.JsonSerializerOptions op = new System.Text.Json.JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = false };
        public static T FromJson<T>(string json) { return System.Text.Json.JsonSerializer.Deserialize<T>(json, op); }
        public static string ToJson(object o) { return System.Text.Json.JsonSerializer.Serialize(o, o.GetType(), op); }
        public static string ToJson(object o, bool bonito) { return ToJson(o); }
    }

    public static class PlayerPrefs
    {
        static readonly Dictionary<string, object> d = new Dictionary<string, object>();
        public static int GetInt(string k, int def = 0) => d.TryGetValue(k, out var v) ? (int)v : def;
        public static void SetInt(string k, int v) { d[k] = v; }
        public static float GetFloat(string k, float def = 0) => d.TryGetValue(k, out var v) ? (float)v : def;
        public static void SetFloat(string k, float v) { d[k] = v; }
        public static string GetString(string k, string def = "") => d.TryGetValue(k, out var v) ? (string)v : def;
        public static void SetString(string k, string v) { d[k] = v; }
        public static bool HasKey(string k) => d.ContainsKey(k);
        public static void Save() { }
    }

    // ------------------------------------------------------------------ Recursos
    public class TextAsset : Object
    {
        public byte[] bytes;
        public string text => System.Text.Encoding.UTF8.GetString(bytes ?? new byte[0]);
    }

    public class Shader : Object { public bool isSupported => false; public static Shader Find(string n) => null; }
    public class Material : Object
    {
        public Material(Shader s) { }
        public Color color = Color.white;
        public Texture mainTexture;
        public void SetFloat(string n, float v) { }
        public void SetColor(string n, Color v) { }
        public void SetTexture(string n, Texture v) { }
        public void SetVector(string n, Vector4 v) { }
    }
    public class AudioClip : Object { public float length; }

    public static class Resources
    {
        /// <summary>Visor: la carpeta Assets/Resources del proyecto.</summary>
        public static string Raiz = "Assets/Resources";
        static readonly Dictionary<string, Object> cache = new Dictionary<string, Object>();

        public static T Load<T>(string ruta) where T : Object
        {
            string clave = typeof(T).Name + ":" + ruta;
            if (cache.TryGetValue(clave, out var o)) return o as T;
            Object r = Carga(typeof(T), ruta);
            cache[clave] = r;
            return r as T;
        }
        public static Object Load(string ruta) => Load<TextAsset>(ruta);
        public static T[] LoadAll<T>(string ruta) where T : Object => new T[0];
        public static void UnloadUnusedAssets() { }

        static string Busca(string ruta, params string[] ext)
        {
            foreach (var e in ext) { string p = Path.Combine(Raiz, ruta + e); if (File.Exists(p)) return p; }
            return null;
        }

        static Object Carga(Type t, string ruta)
        {
            if (t == typeof(TextAsset))
            {
                string p = Busca(ruta, ".bytes", ".json", ".txt");
                return p == null ? null : new TextAsset { bytes = File.ReadAllBytes(p), name = Path.GetFileName(ruta) };
            }
            if (t == typeof(Font))
            {
                string p = Busca(ruta, ".ttf", ".otf");
                return p == null ? null : Font.DeArchivo(p);
            }
            if (t == typeof(Texture2D) || t == typeof(Texture))
            {
                string p = Busca(ruta, ".png", ".jpg", ".jpeg");
                if (p == null) return null;
                var tx = new Texture2D(2, 2);
                tx.LoadImage(File.ReadAllBytes(p));
                tx.filterMode = FilterMode.Bilinear;
                tx.name = Path.GetFileName(ruta);
                return tx;
            }
            return null;
        }
    }

    // ------------------------------------------------------------------ Texturas
    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum TextureWrapMode { Repeat, Clamp, Mirror, MirrorOnce }
    public enum TextureFormat { RGBA32, ARGB32, RGB24, Alpha8, R8 }
    public enum ScaleMode { StretchToFill, ScaleAndCrop, ScaleToFit }

    public class Texture : Object
    {
        public virtual int width { get; protected set; }
        public virtual int height { get; protected set; }
        public FilterMode filterMode = FilterMode.Bilinear;
        public TextureWrapMode wrapMode = TextureWrapMode.Clamp;
        public int anisoLevel;
        internal virtual SKImage Imagen() => null;
    }

    public class Texture2D : Texture
    {
        Color32[] px;          // de arriba abajo (fila 0 = la de arriba), sin premultiplicar
        SKImage imagen;
        bool sucia = true;
        static Texture2D blanca, negra;
        public static Texture2D whiteTexture { get { if (blanca == null) { blanca = new Texture2D(1, 1); blanca.SetPixels32(new[] { new Color32(255, 255, 255, 255) }); } return blanca; } }
        public static Texture2D blackTexture { get { if (negra == null) { negra = new Texture2D(1, 1); negra.SetPixels32(new[] { new Color32(0, 0, 0, 255) }); } return negra; } }

        public Texture2D(int w, int h) : this(w, h, TextureFormat.RGBA32, false) { }
        public Texture2D(int w, int h, TextureFormat f, bool mip) { Tam(w, h); }
        public Texture2D(int w, int h, TextureFormat f, bool mip, bool lineal) { Tam(w, h); }
        void Tam(int w, int h) { width = w; height = h; px = new Color32[w * h]; sucia = true; }
        public bool isReadable => true;

        public void SetPixels32(Color32[] c)
        {
            for (int y = 0; y < height; y++) Array.Copy(c, (height - 1 - y) * width, px, y * width, width);   // Unity: de abajo arriba
            sucia = true;
        }
        public Color32[] GetPixels32()
        {
            var c = new Color32[width * height];
            for (int y = 0; y < height; y++) Array.Copy(px, y * width, c, (height - 1 - y) * width, width);
            return c;
        }
        public void SetPixels(Color[] c) { var d = new Color32[c.Length]; for (int i = 0; i < c.Length; i++) d[i] = c[i]; SetPixels32(d); }
        public Color[] GetPixels() { var s = GetPixels32(); var d = new Color[s.Length]; for (int i = 0; i < s.Length; i++) d[i] = s[i]; return d; }
        public void SetPixel(int x, int y, Color c) { if (x < 0 || y < 0 || x >= width || y >= height) return; px[(height - 1 - y) * width + x] = c; sucia = true; }
        public Color GetPixel(int x, int y) { x = Mathf.Clamp(x, 0, width - 1); y = Mathf.Clamp(y, 0, height - 1); return px[(height - 1 - y) * width + x]; }
        public Color GetPixelBilinear(float u, float v) => GetPixel(Mathf.RoundToInt(u * (width - 1)), Mathf.RoundToInt(v * (height - 1)));
        public void Apply() { sucia = true; }
        public void Apply(bool mip) { sucia = true; }
        public void Apply(bool mip, bool noLegible) { sucia = true; }
        public bool Reinitialize(int w, int h) { Tam(w, h); return true; }

        public bool LoadImage(byte[] datos)
        {
            using var b = SKBitmap.Decode(datos);
            if (b == null) return false;
            using var u = new SKBitmap(new SKImageInfo(b.Width, b.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul));
            using (var im = SKImage.FromBitmap(b)) im.ReadPixels(u.Info, u.GetPixels(), u.RowBytes, 0, 0);
            Tam(u.Width, u.Height);
            var bytes = u.Bytes;
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(bytes[i * 4], bytes[i * 4 + 1], bytes[i * 4 + 2], bytes[i * 4 + 3]);
            return true;
        }

        internal override SKImage Imagen()
        {
            if (!sucia && imagen != null) return imagen;
            imagen?.Dispose();
            var bytes = new byte[width * height * 4];
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                bytes[i * 4] = (byte)(c.r * c.a / 255); bytes[i * 4 + 1] = (byte)(c.g * c.a / 255); bytes[i * 4 + 2] = (byte)(c.b * c.a / 255); bytes[i * 4 + 3] = c.a;
            }
            var info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
            using var datos = SKData.CreateCopy(bytes);
            imagen = SKImage.FromPixels(info, datos, width * 4);
            sucia = false;
            return imagen;
        }
    }

    public class RenderTexture : Texture
    {
        public RenderTexture(int w, int h, int d) { width = w; height = h; }
        public static RenderTexture active;
        public static RenderTexture GetTemporary(int w, int h, int d = 0) => new RenderTexture(w, h, d);
        public static void ReleaseTemporary(RenderTexture r) { }
        public bool IsCreated() => true;
        public void Release() { }
    }

    public static class Graphics
    {
        public static void DrawTexture(Rect r, Texture t, Material m) { GUI.DrawTexture(r, t, ScaleMode.StretchToFill, false); }
        public static void DrawTexture(Rect r, Texture t) { GUI.DrawTexture(r, t, ScaleMode.StretchToFill, false); }
        public static void Blit(Texture a, RenderTexture b) { }
        public static void Blit(Texture a, RenderTexture b, Material m) { }
    }

    // ------------------------------------------------------------------ Letra
    public enum FontStyle { Normal, Bold, Italic, BoldAndItalic }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum TextClipping { Overflow, Clip }

    public class Font : Object
    {
        internal SKTypeface cara;
        public int fontSize = 16;
        public int lineHeight = 18;
        public bool dynamic = true;
        static Font deSerie;
        /// <summary>Visor: carpetas con .ttf que hacen de «fuentes del sistema» (por nombre de archivo o de familia).</summary>
        public static readonly List<string> CarpetasSistema = new List<string>();
        /// <summary>Visor: si es false, CreateDynamicFontFromOSFont no encuentra nada (como un equipo sin esas fuentes).</summary>
        public static bool HaySistema = true;

        internal static Font DeArchivo(string p)
        {
            var c = SKTypeface.FromFile(p);
            return c == null ? null : new Font { cara = c, name = Path.GetFileNameWithoutExtension(p) };
        }
        internal static Font DeSerie
        {
            get
            {
                if (deSerie == null) deSerie = new Font { cara = SKTypeface.FromFamilyName("Liberation Sans") ?? SKTypeface.Default, name = "Arial" };
                return deSerie;
            }
        }
        public static string[] GetOSInstalledFontNames() => HaySistema ? new[] { "Georgia", "Times New Roman", "DejaVu Serif", "Liberation Serif" } : new string[0];
        public static Font CreateDynamicFontFromOSFont(string nombre, int tam) => CreateDynamicFontFromOSFont(new[] { nombre }, tam);
        public static Font CreateDynamicFontFromOSFont(string[] nombres, int tam)
        {
            if (!HaySistema || nombres == null) return null;
            foreach (var n in nombres)
            {
                foreach (var dir in CarpetasSistema)
                {
                    if (!Directory.Exists(dir)) continue;
                    foreach (var f in Directory.GetFiles(dir, "*.ttf"))
                        if (Path.GetFileNameWithoutExtension(f).Replace(" ", "").StartsWith(n.Replace(" ", ""), StringComparison.OrdinalIgnoreCase)) return DeArchivo(f);
                }
                var c = SKTypeface.FromFamilyName(n);
                if (c != null && string.Equals(c.FamilyName, n, StringComparison.OrdinalIgnoreCase)) return new Font { cara = c, name = n };
            }
            return null;
        }
    }

    public class GUIContent
    {
        public string text; public Texture image; public string tooltip;
        public static readonly GUIContent none = new GUIContent();
        public GUIContent() { }
        public GUIContent(string t) { text = t; }
        public GUIContent(Texture i) { image = i; }
    }

    public class GUIStyleState { public Color textColor = Color.white; public Texture2D background; }

    public class GUIStyle
    {
        public Font font;
        public int fontSize;
        public FontStyle fontStyle;
        public bool richText, wordWrap, stretchWidth, stretchHeight;
        public TextClipping clipping;
        public TextAnchor alignment;
        public RectOffset padding = new RectOffset(), margin = new RectOffset(), border = new RectOffset(), overflow = new RectOffset();
        public GUIStyleState normal = new GUIStyleState(), hover = new GUIStyleState(), active = new GUIStyleState(), focused = new GUIStyleState();
        public float fixedWidth, fixedHeight;
        public Vector2 contentOffset;
        public string name = "";
        public static GUIStyle none => new GUIStyle();

        public GUIStyle() { }
        public GUIStyle(GUIStyle o)
        {
            if (o == null) return;
            font = o.font; fontSize = o.fontSize; fontStyle = o.fontStyle; richText = o.richText; wordWrap = o.wordWrap; clipping = o.clipping; alignment = o.alignment;
            padding = new RectOffset(o.padding.left, o.padding.right, o.padding.top, o.padding.bottom);
            margin = new RectOffset(o.margin.left, o.margin.right, o.margin.top, o.margin.bottom);
            border = new RectOffset(o.border.left, o.border.right, o.border.top, o.border.bottom);
            normal = new GUIStyleState { textColor = o.normal.textColor, background = o.normal.background };
        }

        internal int Tam => fontSize > 0 ? fontSize : 13;
        internal SKPaint Pincel()
        {
            var f = font ?? Font.DeSerie;
            var p = new SKPaint { Typeface = f.cara, TextSize = Tam, IsAntialias = true, SubpixelText = true, HintingLevel = SKPaintHinting.Normal };
            if (fontStyle == FontStyle.Italic || fontStyle == FontStyle.BoldAndItalic) p.TextSkewX = -0.22f;
            if (fontStyle == FontStyle.Bold || fontStyle == FontStyle.BoldAndItalic) p.FakeBoldText = true;
            return p;
        }
        public float lineHeight { get { using var p = Pincel(); var m = p.FontMetrics; return Mathf.Round(-m.Ascent + m.Descent + m.Leading); } }

        internal List<string> Lineas(string t, float ancho, SKPaint p)
        {
            var res = new List<string>();
            if (t == null) return res;
            foreach (var parrafo in t.Replace("\r", "").Split('\n'))
            {
                if (!wordWrap || ancho <= 0f) { res.Add(parrafo); continue; }
                var palabras = parrafo.Split(' ');
                string linea = "";
                foreach (var w in palabras)
                {
                    string prueba = linea.Length == 0 ? w : linea + " " + w;
                    if (linea.Length > 0 && p.MeasureText(prueba) > ancho) { res.Add(linea); linea = w; }
                    else linea = prueba;
                }
                res.Add(linea);
            }
            return res;
        }

        public float CalcHeight(GUIContent c, float ancho)
        {
            using var p = Pincel();
            int n = Lineas(c.text ?? "", ancho - padding.horizontal, p).Count;
            return Mathf.Max(1, n) * lineHeight + padding.vertical;
        }
        public Vector2 CalcSize(GUIContent c)
        {
            using var p = Pincel();
            bool antes = wordWrap; wordWrap = false;
            var ls = Lineas(c.text ?? "", 0f, p);
            wordWrap = antes;
            float w = 0f; foreach (var l in ls) w = Mathf.Max(w, p.MeasureText(l));
            return new Vector2(Mathf.Ceil(w) + padding.horizontal, Mathf.Max(1, ls.Count) * lineHeight + padding.vertical);
        }
        public void CalcMinMaxWidth(GUIContent c, out float min, out float max) { max = CalcSize(c).x; min = max; }
    }

    public class GUISkin
    {
        public GUIStyle label = new GUIStyle { fontSize = 13, wordWrap = false }, box = new GUIStyle(), button = new GUIStyle();
        public Font font;
    }

    public enum EventType { Repaint, Layout, KeyDown, KeyUp, MouseDown, MouseUp, MouseMove, MouseDrag, ScrollWheel, Used, Ignore }
    public enum KeyCode { None, Escape, Return, Space, E, W, A, S, D, UpArrow, DownArrow, LeftArrow, RightArrow, Mouse0, F8 }
    public class Event
    {
        public static Event current = new Event();
        public EventType type = EventType.Repaint;
        public Vector2 mousePosition;
        public KeyCode keyCode;
        public int button;
        public void Use() { }
    }

    public static class GUIUtility
    {
        public static void RotateAroundPivot(float grados, Vector2 pivote)
        {
            var m = SKMatrix.CreateRotationDegrees(grados, pivote.x, pivote.y);
            GUI.matrix = new Matrix4x4 { m = SKMatrix.Concat(GUI.matrix.Sk, m), puesta = true };
        }
        public static void ScaleAroundPivot(Vector2 escala, Vector2 pivote)
        {
            var m = SKMatrix.CreateScale(escala.x, escala.y, pivote.x, pivote.y);
            GUI.matrix = new Matrix4x4 { m = SKMatrix.Concat(GUI.matrix.Sk, m), puesta = true };
        }
        public static Vector2 ScreenToGUIPoint(Vector2 p) => p;
        public static Vector2 GUIToScreenPoint(Vector2 p) => p;
    }

    public static class GUI
    {
        /// <summary>Visor: el lienzo donde se pinta.</summary>
        public static SKCanvas Lienzo;
        public static Color color = Color.white, contentColor = Color.white, backgroundColor = Color.white;
        public static Matrix4x4 matrix = Matrix4x4.identity;
        public static int depth;
        public static bool enabled = true;
        public static GUISkin skin = new GUISkin();

        static SKFilterQuality Calidad(Texture t) => t.filterMode == FilterMode.Point ? SKFilterQuality.None : SKFilterQuality.Medium;

        public static void DrawTexture(Rect r, Texture t) { DrawTexture(r, t, ScaleMode.StretchToFill, true); }
        public static void DrawTexture(Rect r, Texture t, ScaleMode modo) { DrawTexture(r, t, modo, true); }
        public static void DrawTexture(Rect r, Texture t, ScaleMode modo, bool alfa) { DrawTexture(r, t, modo, alfa, 0f); }
        public static void DrawTexture(Rect r, Texture t, ScaleMode modo, bool alfa, float aspecto)
        {
            if (Lienzo == null || t == null || r.width <= 0f || r.height <= 0f) return;
            var img = t.Imagen();
            if (img == null) return;
            Rect destino = r; SKRect origen = new SKRect(0, 0, t.width, t.height);
            float asp = aspecto > 0f ? aspecto : (float)t.width / t.height;
            if (modo == ScaleMode.ScaleToFit)
            {
                float ar = r.width / r.height;
                if (ar > asp) { float w = r.height * asp; destino = new Rect(r.x + (r.width - w) * 0.5f, r.y, w, r.height); }
                else { float h = r.width / asp; destino = new Rect(r.x, r.y + (r.height - h) * 0.5f, r.width, h); }
            }
            else if (modo == ScaleMode.ScaleAndCrop)
            {
                float ar = r.width / r.height;
                if (ar > asp) { float h = t.width / ar; origen = new SKRect(0, (t.height - h) * 0.5f, t.width, (t.height + h) * 0.5f); }
                else { float w = t.height * ar; origen = new SKRect((t.width - w) * 0.5f, 0, (t.width + w) * 0.5f, t.height); }
            }
            Lienzo.Save();
            Lienzo.SetMatrix(matrix.Sk);
            using var p = new SKPaint { FilterQuality = Calidad(t), IsAntialias = false };
            if (color != Color.white) p.ColorFilter = SKColorFilter.CreateBlendMode(color.Sk, SKBlendMode.Modulate);
            if (!alfa) p.BlendMode = SKBlendMode.Src;
            Lienzo.DrawImage(img, origen, destino.Sk, p);
            Lienzo.Restore();
        }

        public static void DrawTextureWithTexCoords(Rect r, Texture t, Rect uv) { DrawTextureWithTexCoords(r, t, uv, true); }
        public static void DrawTextureWithTexCoords(Rect r, Texture t, Rect uv, bool alfa)
        {
            if (Lienzo == null || t == null || r.width <= 0f || r.height <= 0f) return;
            var img = t.Imagen();
            if (img == null) return;
            // uv con el origen abajo a la izquierda; la imagen, con el origen arriba.
            float u0 = uv.x * t.width, u1 = (uv.x + uv.width) * t.width;
            float v0 = (1f - (uv.y + uv.height)) * t.height, v1 = (1f - uv.y) * t.height;
            Lienzo.Save();
            Lienzo.SetMatrix(matrix.Sk);
            var modo = t.wrapMode == TextureWrapMode.Repeat ? SKShaderTileMode.Repeat : SKShaderTileMode.Clamp;
            var local = SKMatrix.CreateScale(r.width / (u1 - u0), r.height / (v1 - v0));
            local = SKMatrix.Concat(SKMatrix.CreateTranslation(r.x - u0 * r.width / (u1 - u0), r.y - v0 * r.height / (v1 - v0)), local);
            using var sh = SKShader.CreateImage(img, modo, modo, local);
            using var p = new SKPaint { Shader = sh, FilterQuality = Calidad(t), IsAntialias = false };
            if (color != Color.white) p.ColorFilter = SKColorFilter.CreateBlendMode(color.Sk, SKBlendMode.Modulate);
            Lienzo.DrawRect(r.Sk, p);
            Lienzo.Restore();
        }

        public static void Label(Rect r, string t) { Label(r, t, skin.label); }
        public static void Label(Rect r, GUIContent c, GUIStyle s) { Label(r, c != null ? c.text : null, s); }
        public static void Label(Rect r, string t, GUIStyle s)
        {
            if (Lienzo == null || string.IsNullOrEmpty(t) || s == null) return;
            using var p = s.Pincel();
            Color c = s.normal.textColor * color * contentColor;
            if (c.a <= 0.002f) return;
            p.Color = c.Sk;
            var m = p.FontMetrics;
            float alto = s.lineHeight;
            float x0 = r.x + s.padding.left, y0 = r.y + s.padding.top, w = r.width - s.padding.horizontal, h = r.height - s.padding.vertical;
            var lineas = s.Lineas(t, w, p);
            float total = lineas.Count * alto;
            int fila = (int)s.alignment / 3, col = (int)s.alignment % 3;
            float y = fila == 0 ? y0 : fila == 1 ? y0 + (h - total) * 0.5f : y0 + h - total;
            Lienzo.Save();
            Lienzo.SetMatrix(matrix.Sk);
            if (s.clipping == TextClipping.Clip) Lienzo.ClipRect(r.Sk);
            foreach (var l in lineas)
            {
                float lw = p.MeasureText(l);
                float x = col == 0 ? x0 : col == 1 ? x0 + (w - lw) * 0.5f : x0 + w - lw;
                Lienzo.DrawText(l, Mathf.Round(x), Mathf.Round(y - m.Ascent + m.Leading * 0.5f), p);
                y += alto;
            }
            Lienzo.Restore();
        }

        public static void Box(Rect r, string t) { }
        public static void Box(Rect r, GUIContent c, GUIStyle s)
        {
            if (s == null || s.normal.background == null) return;
            var t = s.normal.background; var b = s.border;
            float[] xs = { 0, b.left, t.width - b.right, t.width }, ys = { 0, b.top, t.height - b.bottom, t.height };
            float[] dx = { r.x, r.x + b.left, r.xMax - b.right, r.xMax }, dy = { r.y, r.y + b.top, r.yMax - b.bottom, r.yMax };
            var img = t.Imagen();
            Lienzo.Save();
            Lienzo.SetMatrix(matrix.Sk);
            using var p = new SKPaint { FilterQuality = Calidad(t) };
            if (color != Color.white) p.ColorFilter = SKColorFilter.CreateBlendMode(color.Sk, SKBlendMode.Modulate);
            for (int j = 0; j < 3; j++)
                for (int i = 0; i < 3; i++)
                {
                    if (xs[i + 1] <= xs[i] || ys[j + 1] <= ys[j] || dx[i + 1] <= dx[i] || dy[j + 1] <= dy[j]) continue;
                    Lienzo.DrawImage(img, new SKRect(xs[i], ys[j], xs[i + 1], ys[j + 1]), new SKRect(dx[i], dy[j], dx[i + 1], dy[j + 1]), p);
                }
            Lienzo.Restore();
            if (c != null && !string.IsNullOrEmpty(c.text)) Label(r, c.text, s);
        }

        public static void BeginGroup(Rect r) { Lienzo?.Save(); Lienzo?.ClipRect(r.Sk); Lienzo?.Translate(r.x, r.y); }
        public static void EndGroup() { Lienzo?.Restore(); }
        public static bool Button(Rect r, string t) => false;
        public static bool Button(Rect r, string t, GUIStyle s) => false;
        public static bool Button(Rect r, GUIContent t, GUIStyle s) => false;
    }
}

namespace UnityEngine.InputSystem
{
    public class Tecla { public bool wasPressedThisFrame, isPressed, wasReleasedThisFrame; }
    public class Keyboard
    {
        public static Keyboard current = null;
        public Tecla aKey = new Tecla(), dKey = new Tecla(), wKey = new Tecla(), sKey = new Tecla(), jKey = new Tecla(), mKey = new Tecla(), tKey = new Tecla(), cKey = new Tecla(),
                     eKey = new Tecla(), qKey = new Tecla(), fKey = new Tecla(), leftArrowKey = new Tecla(), rightArrowKey = new Tecla(), upArrowKey = new Tecla(), downArrowKey = new Tecla(),
                     escapeKey = new Tecla(), enterKey = new Tecla(), spaceKey = new Tecla(), tabKey = new Tecla(), anyKey = new Tecla();
    }
    public class Mouse { public static Mouse current = null; }
    public class Gamepad { public static Gamepad current = null; }
}
