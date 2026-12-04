// Hilo integración: esbozos MÍNIMOS de UnityEngine para comprobar tipos fuera de Unity. Solo firmas: no hacen nada.
// No copiar a Assets/. Si Unity no compila algo que aquí sí, el esbozo está mal.
using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine
{
    public class Object
    {
        public string name;
        public HideFlags hideFlags;
        public static T FindAnyObjectByType<T>() where T : Object { return null; }
        public static T FindFirstObjectByType<T>() where T : Object { return null; }
        public static T[] FindObjectsByType<T>(FindObjectsSortMode m) where T : Object { return new T[0]; }
        public static T[] FindObjectsByType<T>() where T : Object { return new T[0]; }   // Unity 6.6: sin orden (4/12/2026)
        public static T[] FindObjectsByType<T>(FindObjectsInactive i, FindObjectsSortMode m = FindObjectsSortMode.None) where T : Object { return new T[0]; }
        public static T FindObjectOfType<T>() where T : Object { return null; }
        public static void DontDestroyOnLoad(Object o) { }
        public static void Destroy(Object o) { }
        public static void Destroy(Object o, float t) { }
        public static void DestroyImmediate(Object o) { }
        public static T Instantiate<T>(T o) where T : Object { return o; }
        public static T Instantiate<T>(T o, Transform p) where T : Object { return o; }
        public static T Instantiate<T>(T o, Vector3 pos, Quaternion rot) where T : Object { return o; }
        public static implicit operator bool(Object o) { return !ReferenceEquals(o, null); }
        public int GetInstanceID() { return 0; }
    }
    public enum FindObjectsSortMode { None, InstanceID }
    public enum FindObjectsInactive { Exclude, Include }
    [Flags] public enum HideFlags { None = 0, HideAndDontSave = 61, DontSave = 52, HideInHierarchy = 1 }

    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform;
        public string tag;
        public T GetComponent<T>() { return default(T); }
        public Component GetComponent(Type t) { return null; }
        public T GetComponentInChildren<T>() { return default(T); }
        public T GetComponentInChildren<T>(bool inactivos) { return default(T); }
        public T GetComponentInParent<T>() { return default(T); }
        public T[] GetComponentsInChildren<T>() { return new T[0]; }
        public T[] GetComponentsInChildren<T>(bool inactivos) { return new T[0]; }
        public bool TryGetComponent<T>(out T c) { c = default(T); return false; }
        public bool CompareTag(string t) { return false; }
        public void SendMessage(string m) { }
    }
    public class Behaviour : Component { public bool enabled; public bool isActiveAndEnabled; }
    public class MonoBehaviour : Behaviour
    {
        public Coroutine StartCoroutine(IEnumerator e) { return null; }
        public void StopCoroutine(Coroutine c) { }
        public void StopCoroutine(IEnumerator c) { }
        public void StopAllCoroutines() { }
        public void Invoke(string m, float t) { }
        public static void print(object o) { }
    }
    public class Coroutine { }
    // Hilo cabaña: operación de carga asíncrona de escena.
    public class AsyncOperation : YieldInstruction { public bool isDone, allowSceneActivation; public float progress; public int priority; }
    public class YieldInstruction { }
    public class WaitForSeconds : YieldInstruction { public WaitForSeconds(float s) { } }
    public class WaitForSecondsRealtime : YieldInstruction { public WaitForSecondsRealtime(float s) { } }
    public class WaitForEndOfFrame : YieldInstruction { }
    public class WaitUntil : YieldInstruction { public WaitUntil(Func<bool> f) { } }

    public class GameObject : Object
    {
        public GameObject() { }
        public GameObject(string n) { }
        public GameObject(string n, params Type[] t) { }
        public Transform transform;
        public bool activeSelf, activeInHierarchy;
        public int layer;
        public string tag;
        public SceneManagement.Scene scene;
        public void SetActive(bool v) { }
        public T AddComponent<T>() where T : Component { return null; }
        public Component AddComponent(Type t) { return null; }
        public T GetComponent<T>() { return default(T); }
        public Component GetComponent(Type t) { return null; }
        public T GetComponentInChildren<T>() { return default(T); }
        public T GetComponentInChildren<T>(bool i) { return default(T); }
        public T[] GetComponentsInChildren<T>() { return new T[0]; }
        public T[] GetComponentsInChildren<T>(bool i) { return new T[0]; }
        public bool TryGetComponent<T>(out T c) { c = default(T); return false; }
        public static GameObject Find(string n) { return null; }
        public static GameObject CreatePrimitive(PrimitiveType t) { return null; }
    }
    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }

    public class Transform : Component, IEnumerable
    {
        public void RotateAround(Vector3 p, Vector3 eje, float a) { }
        public Vector3 position, localPosition, eulerAngles, localEulerAngles, localScale, lossyScale, forward, right, up;
        public Quaternion rotation, localRotation;
        public Transform parent, root;
        public int childCount;
        public Matrix4x4 localToWorldMatrix, worldToLocalMatrix;
        public Transform GetChild(int i) { return null; }
        public Transform Find(string n) { return null; }
        public void SetParent(Transform p) { }
        public void SetParent(Transform p, bool w) { }
        public void SetPositionAndRotation(Vector3 p, Quaternion r) { }
        public Vector3 TransformPoint(Vector3 p) { return p; }
        public Vector3 TransformPoint(float x, float y, float z) { return default(Vector3); }
        public Vector3 InverseTransformPoint(Vector3 p) { return p; }
        public Vector3 TransformDirection(Vector3 p) { return p; }
        public Vector3 InverseTransformDirection(Vector3 p) { return p; }
        public Vector3 TransformVector(Vector3 p) { return p; }
        public Vector3 InverseTransformVector(Vector3 p) { return p; }
        public void LookAt(Vector3 p) { }
        public void LookAt(Transform t) { }
        public void Rotate(Vector3 e) { }
        public void Rotate(float x, float y, float z) { }
        public void Translate(Vector3 v) { }
        public bool IsChildOf(Transform t) { return false; }
        public int GetSiblingIndex() { return 0; }
        public IEnumerator GetEnumerator() { yield break; }
    }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero, one, up, down, left, right;
        public float magnitude { get { return 0; } }
        public float sqrMagnitude { get { return 0; } }
        public Vector2 normalized { get { return this; } }
        public static float Distance(Vector2 a, Vector2 b) { return 0; }
        public static float Dot(Vector2 a, Vector2 b) { return 0; }
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) { return a; }
        public static Vector2 ClampMagnitude(Vector2 v, float m) { return v; }
        public static float Angle(Vector2 a, Vector2 b) { return 0; }
        public static float SignedAngle(Vector2 a, Vector2 b) { return 0; }
        public static Vector2 operator +(Vector2 a, Vector2 b) { return a; }
        public static Vector2 operator -(Vector2 a, Vector2 b) { return a; }
        public static Vector2 operator -(Vector2 a) { return a; }
        public static Vector2 operator *(Vector2 a, float b) { return a; }
        public static Vector2 operator *(float b, Vector2 a) { return a; }
        public static Vector2 operator /(Vector2 a, float b) { return a; }
        public static bool operator ==(Vector2 a, Vector2 b) { return true; }
        public static bool operator !=(Vector2 a, Vector2 b) { return false; }
        public static implicit operator Vector3(Vector2 v) { return default(Vector3); }
        public static implicit operator Vector2(Vector3 v) { return default(Vector2); }
        public override bool Equals(object o) { return false; }
        public override int GetHashCode() { return 0; }
        public override string ToString() { return ""; }
        public string ToString(string f) { return ""; }
    }
    public struct Vector2Int { public int x, y; public Vector2Int(int x, int y) { this.x = x; this.y = y; } }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public Vector3(float x, float y) { this.x = x; this.y = y; z = 0; }
        public static Vector3 zero, one, up, down, left, right, forward, back;
        public float magnitude { get { return 0; } }
        public float sqrMagnitude { get { return 0; } }
        public Vector3 normalized { get { return this; } }
        public float this[int i] { get { return 0; } set { } }
        public static float Distance(Vector3 a, Vector3 b) { return 0; }
        public static float Dot(Vector3 a, Vector3 b) { return 0; }
        public static Vector3 Cross(Vector3 a, Vector3 b) { return a; }
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { return a; }
        public static Vector3 LerpUnclamped(Vector3 a, Vector3 b, float t) { return a; }
        public static Vector3 Slerp(Vector3 a, Vector3 b, float t) { return a; }
        public static Vector3 MoveTowards(Vector3 a, Vector3 b, float t) { return a; }
        public static Vector3 SmoothDamp(Vector3 a, Vector3 b, ref Vector3 v, float t) { return a; }
        public static Vector3 ProjectOnPlane(Vector3 a, Vector3 n) { return a; }
        public static Vector3 Project(Vector3 a, Vector3 n) { return a; }
        public static Vector3 Scale(Vector3 a, Vector3 b) { return a; }
        public static Vector3 Min(Vector3 a, Vector3 b) { return a; }
        public static Vector3 Max(Vector3 a, Vector3 b) { return a; }
        public static Vector3 ClampMagnitude(Vector3 a, float m) { return a; }
        public static Vector3 Reflect(Vector3 a, Vector3 n) { return a; }
        public static float Angle(Vector3 a, Vector3 b) { return 0; }
        public static float SignedAngle(Vector3 a, Vector3 b, Vector3 ax) { return 0; }
        public static Vector3 Normalize(Vector3 a) { return a; }
        public void Normalize() { }
        public void Set(float x, float y, float z) { }
        public static Vector3 operator +(Vector3 a, Vector3 b) { return a; }
        public static Vector3 operator -(Vector3 a, Vector3 b) { return a; }
        public static Vector3 operator -(Vector3 a) { return a; }
        public static Vector3 operator *(Vector3 a, float b) { return a; }
        public static Vector3 operator *(float b, Vector3 a) { return a; }
        public static Vector3 operator /(Vector3 a, float b) { return a; }
        public static bool operator ==(Vector3 a, Vector3 b) { return true; }
        public static bool operator !=(Vector3 a, Vector3 b) { return false; }
        public override bool Equals(object o) { return false; }
        public override int GetHashCode() { return 0; }
        public override string ToString() { return ""; }
        public string ToString(string f) { return ""; }
    }
    public struct Vector4 { public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } public static implicit operator Vector4(Vector3 v) { return new Vector4(v.x, v.y, v.z, 0f); } }   // Hilo cabaña: conversión implícita desde Vector3
    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity;
        public Vector3 eulerAngles { get { return default(Vector3); } set { } }
        public static Quaternion Euler(float x, float y, float z) { return identity; }
        public static Quaternion Euler(Vector3 v) { return identity; }
        public static Quaternion LookRotation(Vector3 f) { return identity; }
        public static Quaternion LookRotation(Vector3 f, Vector3 u) { return identity; }
        public static Quaternion AngleAxis(float a, Vector3 ax) { return identity; }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) { return a; }
        public static Quaternion Lerp(Quaternion a, Quaternion b, float t) { return a; }
        public static Quaternion RotateTowards(Quaternion a, Quaternion b, float t) { return a; }
        public static Quaternion Inverse(Quaternion a) { return a; }
        public static Quaternion FromToRotation(Vector3 a, Vector3 b) { return identity; }
        public static float Angle(Quaternion a, Quaternion b) { return 0; }
        public static Quaternion operator *(Quaternion a, Quaternion b) { return a; }
        public static Vector3 operator *(Quaternion a, Vector3 b) { return b; }
    }
    public struct Matrix4x4
    {
        public static Matrix4x4 identity;
        public float m00, m01, m02, m03, m10, m11, m12, m13, m20, m21, m22, m23, m30, m31, m32, m33;   // Hilo menú 2
        public Vector3 MultiplyPoint3x4(Vector3 p) { return p; }
        public Vector3 MultiplyPoint(Vector3 p) { return p; }
        public Vector3 MultiplyVector(Vector3 p) { return p; }
        public static Matrix4x4 TRS(Vector3 p, Quaternion r, Vector3 s) { return identity; }
        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) { return a; }
    }
    public struct Rect
    {
        public float x, y, width, height, xMin, xMax, yMin, yMax;
        public Vector2 center, position, size, min, max;
        public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; xMin = x; yMin = y; xMax = x + w; yMax = y + h; center = default(Vector2); position = default(Vector2); size = default(Vector2); min = default(Vector2); max = default(Vector2); }
        public Rect(Vector2 p, Vector2 s) : this(0, 0, 0, 0) { }
        public bool Contains(Vector2 p) { return false; }
        public static Rect MinMaxRect(float a, float b, float c, float d) { return new Rect(a, b, c - a, d - b); }   // Hilo menú 2
        public bool Overlaps(Rect r) { return false; }
    }
    public struct RectInt { public int x, y, width, height; }
    public struct Bounds
    {
        public Vector3 center, size, extents, min, max;
        public Bounds(Vector3 c, Vector3 s) { center = c; size = s; extents = s; min = c; max = c; }
        public void Encapsulate(Vector3 p) { }
        public void Encapsulate(Bounds b) { }
        public bool Contains(Vector3 p) { return false; }
        public Vector3 ClosestPoint(Vector3 p) { return p; }
        public bool Intersects(Bounds b) { return false; }
        public void Expand(float f) { }
        public float SqrDistance(Vector3 p) { return 0; }
    }
    public struct Plane
    {
        public Vector3 normal; public float distance;
        public Plane(Vector3 n, Vector3 p) { normal = n; distance = 0; }
        public Plane(Vector3 a, Vector3 b, Vector3 c) { normal = a; distance = 0; }
        public float GetDistanceToPoint(Vector3 p) { return 0; }
        public bool Raycast(Ray r, out float d) { d = 0; return false; }
        public Vector3 ClosestPointOnPlane(Vector3 p) { return p; }
    }
    public struct Ray { public Vector3 origin, direction; public Ray(Vector3 o, Vector3 d) { origin = o; direction = d; } public Vector3 GetPoint(float d) { return origin; } }
    public struct RaycastHit { public Vector3 point, normal; public float distance; public Collider collider; public Transform transform; }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; a = 1; }
        public static Color white, black, clear, red, green, blue, yellow, gray, grey, cyan, magenta;
        public Color linear { get { return this; } }
        public Color gamma { get { return this; } }
        public float grayscale { get { return 0; } }
        public float maxColorComponent { get { return 0; } }
        public static Color Lerp(Color a, Color b, float t) { return a; }
        public static Color LerpUnclamped(Color a, Color b, float t) { return a; }
        public static Color HSVToRGB(float h, float s, float v) { return white; }
        public static void RGBToHSV(Color c, out float h, out float s, out float v) { h = s = v = 0; }
        public static Color operator *(Color a, float b) { return a; }
        public static Color operator *(float b, Color a) { return a; }
        public static Color operator *(Color a, Color b) { return a; }
        public static Color operator +(Color a, Color b) { return a; }
        public static Color operator -(Color a, Color b) { return a; }
        public static Color operator /(Color a, float b) { return a; }
        public static implicit operator Color(Color32 c) { return white; }
        public static implicit operator Color32(Color c) { return default(Color32); }
        public static implicit operator Vector4(Color c) { return default(Vector4); }
    }
    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color32 Lerp(Color32 a, Color32 b, float t) { return a; }
    }
    public static class ColorUtility
    {
        public static bool TryParseHtmlString(string s, out Color c) { c = Color.white; return false; }
        public static string ToHtmlStringRGB(Color c) { return ""; }
    }

    public static class Mathf
    {
        public const float PI = 3.14159265f, Infinity = float.PositiveInfinity, Deg2Rad = 0.0174533f, Rad2Deg = 57.29578f, Epsilon = 1e-45f;
        public static float Min(float a, float b) { return a; }
        public static float Min(params float[] a) { return 0; }
        public static int Min(int a, int b) { return a; }
        public static float Max(float a, float b) { return a; }
        public static float Max(params float[] a) { return 0; }
        public static int Max(int a, int b) { return a; }
        public static float Clamp(float v, float a, float b) { return v; }
        public static int Clamp(int v, int a, int b) { return v; }
        public static float Clamp01(float v) { return v; }
        public static float Abs(float v) { return v; }
        public static int Abs(int v) { return v; }
        public static float Sign(float v) { return v; }
        public static float Sqrt(float v) { return v; }
        public static float Pow(float a, float b) { return a; }
        public static float Exp(float a) { return a; }
        public static float Log(float a) { return a; }
        public static float Log10(float a) { return a; }
        public static float Sin(float v) { return v; }
        public static float Cos(float v) { return v; }
        public static float Tan(float v) { return v; }
        public static float Asin(float v) { return v; }
        public static float Acos(float v) { return v; }
        public static float Atan(float v) { return v; }
        public static float Atan2(float a, float b) { return a; }
        public static float Round(float v) { return v; }
        public static int RoundToInt(float v) { return 0; }
        public static float Floor(float v) { return v; }
        public static int FloorToInt(float v) { return 0; }
        public static float Ceil(float v) { return v; }
        public static int CeilToInt(float v) { return 0; }
        public static float Lerp(float a, float b, float t) { return a; }
        public static float LerpUnclamped(float a, float b, float t) { return a; }
        public static float LerpAngle(float a, float b, float t) { return a; }
        public static float InverseLerp(float a, float b, float t) { return a; }
        public static float MoveTowards(float a, float b, float t) { return a; }
        public static float MoveTowardsAngle(float a, float b, float t) { return a; }
        public static float SmoothStep(float a, float b, float t) { return a; }
        public static float SmoothDamp(float a, float b, ref float v, float t) { return a; }
        public static float SmoothDampAngle(float a, float b, ref float v, float t) { return a; }
        public static float DeltaAngle(float a, float b) { return a; }
        public static float Repeat(float a, float b) { return a; }
        public static float PingPong(float a, float b) { return a; }
        public static float PerlinNoise(float a, float b) { return a; }
        public static bool Approximately(float a, float b) { return true; }
        public static bool IsPowerOfTwo(int v) { return true; }
    }
    public static class Random
    {
        public static float value;
        public static Vector2 insideUnitCircle;
        public static Vector3 insideUnitSphere, onUnitSphere;
        public static float Range(float a, float b) { return a; }
        public static int Range(int a, int b) { return a; }
        public static void InitState(int s) { }
    }
    public static class Time
    {
        public static float time, deltaTime, unscaledTime, unscaledDeltaTime, timeScale, realtimeSinceStartup, fixedDeltaTime, timeSinceLevelLoad;
        public static int frameCount;
    }
    public enum FullScreenMode { ExclusiveFullScreen, FullScreenWindow, MaximizedWindow, Windowed }
    public struct Resolution { public int width, height; public RefreshRate refreshRateRatio; }
    public struct RefreshRate { public uint numerator, denominator; public double value; }
    public static class Screen
    {
        public static int width, height; public static bool fullScreen; public static FullScreenMode fullScreenMode;
        public static Resolution[] resolutions = new Resolution[0]; public static Resolution currentResolution;
        public static void SetResolution(int w, int h, FullScreenMode m) { } public static void SetResolution(int w, int h, bool f) { }
    }
    public enum CursorLockMode { None, Locked, Confined }
    public static class Cursor { public static CursorLockMode lockState; public static bool visible; }
    public enum LogType { Error, Assert, Warning, Log, Exception }
    public static class Debug
    {
        public static void Log(object o) { }
        public static void Log(object o, Object c) { }
        public static void LogWarning(object o) { }
        public static void LogWarning(object o, Object c) { }
        public static void LogError(object o) { }
        public static void LogError(object o, Object c) { }
        public static void LogException(Exception e) { }
        public static void DrawLine(Vector3 a, Vector3 b, Color c) { }
        public static void DrawRay(Vector3 a, Vector3 b, Color c) { }
    }
    public static class Application
    {
        public static string persistentDataPath = "", dataPath = "", unityVersion = "", streamingAssetsPath = "";
        public static bool isPlaying, isEditor, runInBackground, isFocused;
        public static int targetFrameRate;
        public static void Quit() { }
        public static string version = "", productName = "";
        public static string[] GetCommandLineArgs() { return new string[0]; }
        // Hilo cabaña: ¿está la escena en la compilación?
        public static bool CanStreamedLevelBeLoaded(string n) { return false; }
        public delegate void LogCallback(string condition, string stackTrace, LogType type);
        public static event LogCallback logMessageReceived;
    }
    public static class PlayerPrefs
    {
        public static float GetFloat(string k, float d) { return d; }
        public static void SetFloat(string k, float v) { }
        public static int GetInt(string k, int d) { return d; }
        public static void SetInt(string k, int v) { }
        public static void Save() { }
    }
    public static class Resources
    {
        public static void UnloadAsset(Object o) { }
        public static T Load<T>(string p) where T : Object { return null; }
        public static Object Load(string p) { return null; }
        public static T[] LoadAll<T>(string p) where T : Object { return new T[0]; }
        public static void UnloadUnusedAssets() { }
        public static T GetBuiltinResource<T>(string p) where T : Object { return null; }
    }
    public static class JsonUtility
    {
        public static T FromJson<T>(string j) { return default(T); }
        public static string ToJson(object o) { return ""; }
        public static string ToJson(object o, bool bonito) { return ""; }
        public static void FromJsonOverwrite(string j, object o) { }
    }
    public class TextAsset : Object { public string text; public byte[] bytes; }
    public static class RenderSettings
    {
        public static float fogDensity, fogStartDistance, fogEndDistance, ambientIntensity, reflectionIntensity;
        public static Color fogColor, ambientLight, ambientSkyColor, ambientEquatorColor, ambientGroundColor;
        public static bool fog;
        public static FogMode fogMode;
        public static Material skybox;
        public static Light sun;
        public static Rendering.AmbientMode ambientMode;
    }
    public enum FogMode { Linear = 1, Exponential, ExponentialSquared }
    public static class Physics
    {
        public static bool Raycast(Vector3 o, Vector3 d, out RaycastHit h, float m) { h = default(RaycastHit); return false; }
        public static bool Raycast(Vector3 o, Vector3 d, out RaycastHit h, float m, int mask) { h = default(RaycastHit); return false; }
        public static bool Raycast(Vector3 o, Vector3 d, out RaycastHit h, float m, int mask, QueryTriggerInteraction q) { h = default(RaycastHit); return false; }
        public static bool Raycast(Ray r, out RaycastHit h, float m) { h = default(RaycastHit); return false; }
        public static bool Raycast(Ray r, out RaycastHit h, float m, int mask, QueryTriggerInteraction q) { h = default(RaycastHit); return false; }
        public static bool Raycast(Vector3 o, Vector3 d, float m) { return false; }
        public static bool Raycast(Vector3 o, Vector3 d, float m, int mask, QueryTriggerInteraction q) { return false; }
        public static RaycastHit[] RaycastAll(Vector3 o, Vector3 d, float m) { return new RaycastHit[0]; }
        public static RaycastHit[] RaycastAll(Ray r, float m, int mask, QueryTriggerInteraction q) { return new RaycastHit[0]; }
        public static RaycastHit[] RaycastAll(Vector3 o, Vector3 d, float m, int mask, QueryTriggerInteraction q) { return new RaycastHit[0]; }
        public static bool SphereCast(Vector3 o, float r, Vector3 d, out RaycastHit h, float m) { h = default(RaycastHit); return false; }
        public static bool SphereCast(Vector3 o, float r, Vector3 d, out RaycastHit h, float m, int mask, QueryTriggerInteraction q) { h = default(RaycastHit); return false; }
        public static bool SphereCast(Ray ray, float r, out RaycastHit h, float m, int mask, QueryTriggerInteraction q) { h = default(RaycastHit); return false; }
        public static Collider[] OverlapSphere(Vector3 p, float r) { return new Collider[0]; }
        public static Collider[] OverlapSphere(Vector3 p, float r, int mask, QueryTriggerInteraction q) { return new Collider[0]; }
        public static bool CheckSphere(Vector3 p, float r) { return false; }
        public static bool Linecast(Vector3 a, Vector3 b) { return false; }
        public static bool Linecast(Vector3 a, Vector3 b, out RaycastHit h) { h = default(RaycastHit); return false; }
        public static int DefaultRaycastLayers = -5, AllLayers = -1;
        public static void SyncTransforms() { }
        public static RaycastHit[] SphereCastAll(Vector3 o, float r, Vector3 d, float m, int mask, QueryTriggerInteraction q) { return new RaycastHit[0]; }
        public static int RaycastNonAlloc(Vector3 o, Vector3 d, RaycastHit[] h, float m, int mask, QueryTriggerInteraction q) { return 0; }
    }
    public enum QueryTriggerInteraction { UseGlobal, Ignore, Collide }

    public class Collider : Component { public Bounds bounds; public bool isTrigger, enabled; public Vector3 ClosestPoint(Vector3 p) { return p; } public bool Raycast(Ray r, out RaycastHit h, float m) { h = default(RaycastHit); return false; } }
    public class BoxCollider : Collider { public Vector3 center, size; }
    public class SphereCollider : Collider { public Vector3 center; public float radius; }
    public class CapsuleCollider : Collider { public Vector3 center; public float radius, height; public int direction; }
    public class TerrainCollider : Collider { }
    public class MeshCollider : Collider { public Mesh sharedMesh; public bool convex; }
    public enum CollisionFlags { None = 0, Sides = 1, Above = 2, Below = 4 }
    public class CharacterController : Collider
    {
        public bool isGrounded; public float height, radius, stepOffset, slopeLimit, skinWidth; public Vector3 center, velocity;
        public CollisionFlags Move(Vector3 m) { return CollisionFlags.None; }
        public bool SimpleMove(Vector3 m) { return false; }
    }
    public class Rigidbody : Component { public bool isKinematic, useGravity; public Vector3 velocity; }

    public class Renderer : Component
    {
        public bool enabled; public Material material, sharedMaterial; public Material[] materials, sharedMaterials; public Bounds bounds;
        public Rendering.ShadowCastingMode shadowCastingMode; public Bounds localBounds; public bool receiveShadows; public bool isVisible;
        public bool isPartOfStaticBatch; public Rendering.LightProbeUsage lightProbeUsage; public Rendering.ReflectionProbeUsage reflectionProbeUsage;   // Hilo cabaña: esbozo completado para el main del 1/12 (tablet, contorno, Fred, sonido).
        public void SetPropertyBlock(MaterialPropertyBlock b) { }
        public void GetPropertyBlock(MaterialPropertyBlock b) { }
    }
    public class MeshRenderer : Renderer { }
    public class SkinnedMeshRenderer : Renderer { public void SetBlendShapeWeight(int i, float v) { } public float GetBlendShapeWeight(int i) { return 0f; } public Mesh sharedMesh; public Transform rootBone; public Transform[] bones; public void BakeMesh(Mesh m) { } public void BakeMesh(Mesh m, bool s) { } }
    public class LineRenderer : Renderer { public int positionCount; public float startWidth, endWidth; public void SetPosition(int i, Vector3 p) { } }
    public class MeshFilter : Component { public Mesh mesh, sharedMesh; }
    public class Mesh : Object
    {
        public Vector3[] vertices, normals; public int[] triangles; public Bounds bounds; public int vertexCount;
        public int subMeshCount, blendShapeCount; public string GetBlendShapeName(int i) { return ""; }   // Hilo cabaña: esbozo completado para el main del 1/12 (tablet, contorno, Fred, sonido).
        public void GetVertices(List<Vector3> l) { }
        public void RecalculateBounds() { }
        public void RecalculateNormals() { }
    }
    public class MaterialPropertyBlock { public void SetColor(string n, Color c) { } public void SetFloat(string n, float f) { } }
    public class Shader : Object { public bool isSupported; public static Shader Find(string n) { return null; } public static int PropertyToID(string n) { return 0; } }
    public class Material : Object
    {
        public Material(Shader s) { }
        public Material(Material m) { }
        public Color color; public Texture mainTexture; public Shader shader; public int renderQueue;
        public void SetColor(string n, Color c) { }
        public void SetColor(int n, Color c) { }
        public void SetVector(string n, Vector4 v) { } public void SetVector(int n, Vector4 v) { }   // Hilo cabaña: esbozo completado para el main del 1/12 (tablet, contorno, Fred, sonido).
        public Color GetColor(string n) { return Color.white; }
        public void SetFloat(string n, float f) { }
        public float GetFloat(string n) { return 0; }
        public void SetTexture(string n, Texture t) { }
        public Texture GetTexture(string n) { return null; }
        public bool HasProperty(string n) { return false; }
        public bool HasProperty(int n) { return false; }
        public void EnableKeyword(string k) { }
        public void DisableKeyword(string k) { }
        public void SetInt(string n, int v) { }
    }
    public class Texture : Object { public int width, height; public FilterMode filterMode; public TextureWrapMode wrapMode; }
    public enum TextureFormat { RGBA32, RGB24, ARGB32, Alpha8 }
    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum TextureWrapMode { Repeat, Clamp, Mirror }
    public class Texture2D : Texture
    {
        public bool isReadable;
        public Texture2D(int w, int h) { }
        public Texture2D(int w, int h, TextureFormat f, bool mip) { }
        public Texture2D(int w, int h, TextureFormat f, bool mip, bool lin) { }
        public static Texture2D whiteTexture, blackTexture;
        public void SetPixels32(Color32[] p) { }
        public void SetPixels(Color[] p) { }
        public void SetPixel(int x, int y, Color c) { }
        public Color GetPixel(int x, int y) { return Color.white; }
        public Color GetPixelBilinear(float x, float y) { return Color.white; }
        public Color32[] GetPixels32() { return new Color32[0]; }
        public Color[] GetPixels() { return new Color[0]; }
        public void Apply() { }
        public void Apply(bool m, bool n) { }
        public void ReadPixels(Rect r, int x, int y) { }
        public byte[] EncodeToPNG() { return new byte[0]; }
    }
    public static class ImageConversion
    {
        public static bool LoadImage(this Texture2D t, byte[] d) { return true; }
        public static byte[] EncodeToPNG(this Texture2D t) { return new byte[0]; }
    }
    public enum RenderTextureFormat { Default, ARGB32 }
    public class RenderTexture : Texture
    {
        public RenderTexture(int w, int h, int d) { }
        public RenderTexture(int w, int h, int d, RenderTextureFormat f) { }
        public static RenderTexture active;
        public bool Create() { return true; }
        public void Release() { }
        public static RenderTexture GetTemporary(int w, int h, int d) { return null; }
        public static void ReleaseTemporary(RenderTexture r) { }
    }
    public class Sprite : Object { }
    public class Font : Object { public static string[] GetOSInstalledFontNames() { return new string[0]; } /* Hilo interfaz */ public static Font CreateDynamicFontFromOSFont(string n, int t) { return null; } public static Font CreateDynamicFontFromOSFont(string[] n, int t) { return null; } }
    public class Camera : Behaviour
    {
        public void CopyFrom(Camera c) { }
        public static Camera main, current;
        public RenderTexture targetTexture; public Color backgroundColor; public float fieldOfView, nearClipPlane, farClipPlane, depth, orthographicSize, aspect;
        public CameraClearFlags clearFlags; public int cullingMask; public bool orthographic;
        public Rect rect, pixelRect;
        public void Render() { }
        public Vector3 WorldToScreenPoint(Vector3 p) { return p; }
        public Vector3 WorldToViewportPoint(Vector3 p) { return p; }
        public Vector3 ViewportToWorldPoint(Vector3 p) { return p; }
        public Ray ScreenPointToRay(Vector3 p) { return default(Ray); }
        public Ray ViewportPointToRay(Vector3 p) { return default(Ray); }
    }
    public enum CameraClearFlags { Skybox = 1, Color = 2, SolidColor = 2, Depth = 3, Nothing = 4 }
    public enum LightType { Spot, Directional, Point, Area }
    public enum LightShadows { None, Hard, Soft }
    public class Light : Behaviour
    {
        public LightType type; public Color color; public float intensity, range, spotAngle, innerSpotAngle, shadowStrength, bounceIntensity, shadowBias, shadowNormalBias;
        public LightShadows shadows; public LightRenderMode renderMode; public int cullingMask; public Texture cookie;
    }
    public enum LightRenderMode { Auto, ForcePixel, ForceVertex }
    public class ReflectionProbe : Behaviour { }
    public class AudioClip : Object
    {
        public float length; public int samples, channels, frequency;
        public static AudioClip Create(string n, int l, int c, int f, bool s) { return null; }
        public bool SetData(float[] d, int o) { return true; }
        public bool GetData(float[] d, int o) { return true; }
        public AudioDataLoadState loadState;
        public bool LoadAudioData() { return true; }
    }
    public enum AudioDataLoadState { Unloaded, Loading, Loaded, Failed }
    public enum AudioRolloffMode { Logarithmic, Linear, Custom }
    public class AudioSource : Behaviour
    {
        public AudioClip clip; public float volume, pitch, spatialBlend, minDistance, maxDistance, time, dopplerLevel, spread, reverbZoneMix, panStereo;
        public bool loop, playOnAwake, isPlaying, mute, bypassEffects, bypassReverbZones, ignoreListenerPause, ignoreListenerVolume;   // Hilo cabaña: ignoreListenerVolume
        public int timeSamples, priority; public AudioRolloffMode rolloffMode;
        public Audio.AudioMixerGroup outputAudioMixerGroup;
        public void Play() { }
        public void PlayDelayed(float d) { }
        public void PlayScheduled(double t) { }
        public void Stop() { }
        public void Pause() { }
        public void UnPause() { }
        public void PlayOneShot(AudioClip c) { }
        public void PlayOneShot(AudioClip c, float v) { }
        public static void PlayClipAtPoint(AudioClip c, Vector3 p, float v) { }
        public void SetCustomCurve(AudioSourceCurveType t, AnimationCurve c) { }
    }
    public enum AudioSourceCurveType { CustomRolloff, SpatialBlend, ReverbZoneMix, Spread }
    public class AudioListener : Behaviour { public static float volume; public static bool pause; }
    public class AudioLowPassFilter : Behaviour { public float cutoffFrequency, lowpassResonanceQ; }
    public class AudioHighPassFilter : Behaviour { public float cutoffFrequency; }
    public class AudioReverbFilter : Behaviour { public AudioReverbPreset reverbPreset; public float room, decayTime, reverbLevel, dryLevel; }
    public enum AudioReverbPreset { Off, Generic, Room, Forest, Hallway, Cave, Mountains, User }
    public class AudioReverbZone : Behaviour
    {
        public float minDistance, maxDistance; public AudioReverbPreset reverbPreset;
        public int room, roomHF, roomLF, reflections, reverb; public float decayTime, decayHFRatio, reflectionsDelay, reverbDelay, HFReference, LFReference, diffusion, density;   // Hilo cabaña: esbozo completado para el main del 1/12 (tablet, contorno, Fred, sonido).
    }
    public static class AudioSettings { public static int outputSampleRate; public static double dspTime; }
    public class AnimationCurve
    {
        public AnimationCurve() { }
        public AnimationCurve(params Keyframe[] k) { }
        public float Evaluate(float t) { return t; }
        public static AnimationCurve Linear(float a, float b, float c, float d) { return null; }
        public static AnimationCurve EaseInOut(float a, float b, float c, float d) { return null; }
    }
    public struct Keyframe { public Keyframe(float t, float v) { } }
    public class Animator : Behaviour
    {
        public RuntimeAnimatorController runtimeAnimatorController; public Avatar avatar; public float speed; public bool applyRootMotion; public AnimatorCullingMode cullingMode;
        public bool isHuman; public AnimatorUpdateMode updateMode;
        public AnimatorControllerParameter[] parameters = new AnimatorControllerParameter[0];   // Hilo infectados
        public void SetTrigger(string n) { }
        public void SetTrigger(int n) { }
        public void ResetTrigger(string n) { }
        public void SetBool(string n, bool v) { }
        public void SetBool(int n, bool v) { }
        public bool GetBool(string n) { return false; }
        public void SetFloat(string n, float v) { }
        public void SetFloat(int n, float v) { }
        public void SetFloat(string n, float v, float d, float t) { }
        public void SetInteger(string n, int v) { }
        public void Play(string n) { }
        public void Play(string n, int l, float t) { }
        public void Play(int n, int l, float t) { }
        public void CrossFade(string n, float t) { }
        public void CrossFadeInFixedTime(string n, float t) { }
        public void Update(float d) { }
        public void Rebind() { }
        public Transform GetBoneTransform(HumanBodyBones b) { return null; }
        public AnimatorStateInfo GetCurrentAnimatorStateInfo(int l) { return default(AnimatorStateInfo); }
        public AnimatorStateInfo GetNextAnimatorStateInfo(int l) { return default(AnimatorStateInfo); }
        public bool IsInTransition(int l) { return false; }
        public static int StringToHash(string s) { return 0; }
    }
    public class AnimatorControllerParameter { public string name; public int nameHash; }   // Hilo infectados
    public enum AnimatorCullingMode { AlwaysAnimate, CullUpdateTransforms, CullCompletely }
    public enum AnimatorUpdateMode { Normal, AnimatePhysics, UnscaledTime }
    public struct AnimatorStateInfo { public float normalizedTime, length; public int shortNameHash, fullPathHash; public bool IsName(string n) { return false; } public bool loop; }
    public enum HumanBodyBones { Hips, LeftHand, RightHand, Head, LeftFoot, RightFoot, LeftToes, RightToes, Spine, Chest, Neck, LeftLowerArm, RightLowerArm, LeftUpperArm, RightUpperArm, LastBone }
    public class RuntimeAnimatorController : Object { public AnimationClip[] animationClips; }
    public class AnimationClip : Object { public float length; public bool isLooping; public AnimationEvent[] events; public void SampleAnimation(GameObject g, float t) { } }
    public class AnimationEvent { public string functionName; public float time; public string stringParameter; public float floatParameter; public int intParameter; }
    public class Avatar : Object { public bool isValid, isHuman; }
    public class ParticleSystem : Component { }
    public class LODGroup : Component { }

    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum FontStyle { Normal, Bold, Italic, BoldAndItalic }
    public enum TextClipping { Overflow, Clip }
    public enum ScaleMode { StretchToFill, ScaleAndCrop, ScaleToFit }
    public enum EventType { MouseDown, MouseUp, MouseMove, MouseDrag, KeyDown, KeyUp, ScrollWheel, Repaint, Layout, Used }
    public enum KeyCode { None, Space, Return, Escape, Alpha0, Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9, A, D, E, F, G, J, L, M, Q, S, T, W, F1, F9, F10, F11, F12, UpArrow, DownArrow, LeftArrow, RightArrow }
    public class Event { public static Event current; public EventType type; public KeyCode keyCode; public Vector2 mousePosition; public void Use() { } }
    public class RectOffset
    {
        public int left, right, top, bottom, horizontal, vertical;
        public RectOffset() { }
        public RectOffset(int l, int r, int t, int b) { left = l; right = r; top = t; bottom = b; }
    }
    public class GUIStyleState { public Texture2D background; public Color textColor; }
    public class GUIStyle
    {
        public GUIStyle() { }
        public GUIStyle(GUIStyle o) { }
        public static GUIStyle none;
        public Font font; public int fontSize; public FontStyle fontStyle; public bool wordWrap, richText, stretchWidth, stretchHeight;
        public TextAnchor alignment; public TextClipping clipping; public RectOffset padding, margin, border, overflow;
        public GUIStyleState normal, hover, active, focused;
        public float lineHeight, fixedWidth, fixedHeight;
        public Vector2 contentOffset;
        public float CalcHeight(GUIContent c, float w) { return 0; }
        public Vector2 CalcSize(GUIContent c) { return default(Vector2); }
        public void Draw(Rect r, GUIContent c, bool a, bool b, bool c2, bool d) { }
    }
    public class GUIContent
    {
        public GUIContent() { }
        public GUIContent(string t) { text = t; }
        public GUIContent(Texture i) { }
        public static GUIContent none;
        public string text, tooltip; public Texture image;
    }
    public class GUISkin : Object { public GUIStyle label, box, button, textField, window; public Font font; }
    public class GUILayoutOption { }
    public static class GUI
    {
        public static GUISkin skin; public static Color color, backgroundColor, contentColor; public static bool enabled, changed; public static int depth;
        public static Matrix4x4 matrix;
        public static void Label(Rect r, string t) { }
        public static void Label(Rect r, string t, GUIStyle s) { }
        public static void Label(Rect r, GUIContent t, GUIStyle s) { }
        public static void Box(Rect r, string t) { }
        public static void Box(Rect r, GUIContent c, GUIStyle s) { }
        public static void Box(Rect r, string t, GUIStyle s) { }
        public static bool Button(Rect r, string t) { return false; }
        public static void DrawTexture(Rect r, Texture t) { }
        public static void DrawTexture(Rect r, Texture t, ScaleMode m) { }
        public static void DrawTexture(Rect r, Texture t, ScaleMode m, bool a) { }
        public static void DrawTexture(Rect r, Texture t, ScaleMode m, bool a, float asp) { }
        public static void DrawTextureWithTexCoords(Rect r, Texture t, Rect uv) { }
        public static void DrawTextureWithTexCoords(Rect r, Texture t, Rect uv, bool a) { }
        public static void BeginGroup(Rect r) { }
        public static void EndGroup() { }
    }
    public static class GUIUtility { public static void RotateAroundPivot(float a, Vector2 p) { } public static void ScaleAroundPivot(Vector2 s, Vector2 p) { } }
    public static class GUILayout
    {
        public static void BeginArea(Rect r) { }
        public static void BeginArea(Rect r, GUIStyle s) { }
        public static void EndArea() { }
        public static void Label(string t, GUIStyle s, params GUILayoutOption[] o) { }
        public static void Label(string t, params GUILayoutOption[] o) { }
        public static bool Button(string t, params GUILayoutOption[] o) { return false; }
        public static bool Toggle(bool v, string t, params GUILayoutOption[] o) { return v; }
        public static Vector2 BeginScrollView(Vector2 v, params GUILayoutOption[] o) { return v; }
        public static void EndScrollView() { }
        public static void BeginHorizontal(params GUILayoutOption[] o) { }
        public static void EndHorizontal() { }
        public static void BeginVertical(params GUILayoutOption[] o) { }
        public static void EndVertical() { }
        public static void Space(float f) { }
        public static void FlexibleSpace() { }
        public static GUILayoutOption Height(float f) { return null; }
        public static GUILayoutOption Width(float f) { return null; }
    }

    public class PropertyAttribute : Attribute { }
    public class TooltipAttribute : PropertyAttribute { public TooltipAttribute(string t) { } }
    public class HeaderAttribute : PropertyAttribute { public HeaderAttribute(string t) { } }
    public class SpaceAttribute : PropertyAttribute { public SpaceAttribute() { } public SpaceAttribute(float h) { } }
    public class RangeAttribute : PropertyAttribute { public RangeAttribute(float a, float b) { } }
    public class MinAttribute : PropertyAttribute { public MinAttribute(float a) { } }
    public class TextAreaAttribute : PropertyAttribute { public TextAreaAttribute() { } public TextAreaAttribute(int a, int b) { } }
    public class MultilineAttribute : PropertyAttribute { public MultilineAttribute() { } public MultilineAttribute(int a) { } }
    public class SerializeField : Attribute { }
    public class HideInInspector : Attribute { }
    public class ContextMenu : Attribute { public ContextMenu(string n) { } }
    public class ExecuteAlways : Attribute { }
    public class ExecuteInEditMode : Attribute { }
    public class DisallowMultipleComponent : Attribute { }
    public class SelectionBaseAttribute : Attribute { }
    public class AddComponentMenu : Attribute { public AddComponentMenu(string n) { } }
    public class RequireComponent : Attribute { public RequireComponent(Type t) { } public RequireComponent(Type t, Type t2) { } }
    public class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int o) { } }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad, AfterAssembliesLoaded, BeforeSplashScreen, SubsystemRegistration }
    public class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute() { } public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
    public static class LayerMask { public static int NameToLayer(string n) { return 0; } public static int GetMask(params string[] n) { return 0; } }
    public static class ScreenCapture { public static void CaptureScreenshot(string p) { } public static void CaptureScreenshot(string p, int s) { } public static Texture2D CaptureScreenshotAsTexture() { return null; } }
    public static class QualitySettings { public static int vSyncCount, antiAliasing; public static float shadowDistance; }
    public class TerrainLayer : Object { public Texture2D diffuseTexture, normalMapTexture; public Vector2 tileSize; public float smoothness, metallic; }
    public class TerrainData : Object { public Vector3 size; public int heightmapResolution, alphamapResolution, baseMapResolution; public TerrainLayer[] terrainLayers; public void SetHeights(int x, int y, float[,] h) { } public float GetHeight(int x, int y) { return 0; } public float GetInterpolatedHeight(float x, float y) { return 0; } }
    public class Terrain : Behaviour { public static GameObject CreateTerrainGameObject(TerrainData d) { return null; } public static Terrain activeTerrain; public TerrainData terrainData; public float SampleHeight(Vector3 p) { return 0; } public Vector3 GetPosition() { return default(Vector3); } }
    public class WindZone : Component { }
    public class Projector : Behaviour { }
    public class RectTransform : Transform { public Vector2 anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta, offsetMin, offsetMax; }
    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }
    public class Canvas : Behaviour { public RenderMode renderMode; public int sortingOrder; }
}
namespace UnityEngine.Audio { public class AudioMixerGroup : UnityEngine.Object { } }
namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly }
    public enum LightProbeUsage { Off, BlendProbes, UseProxyVolume, CustomProvided }   // Hilo cabaña: esbozo completado para el main del 1/12 (tablet, contorno, Fred, sonido).
    public enum ReflectionProbeUsage { Off, BlendProbes, BlendProbesAndSkybox, Simple }
    public enum AmbientMode { Skybox, Trilight, Flat, Custom }
    public class Volume : UnityEngine.Behaviour { public float weight, priority; public bool isGlobal; public VolumeProfile profile, sharedProfile; }
    public class VolumeProfile : UnityEngine.Object { public bool TryGet<T>(out T c) { c = default(T); return false; } }
}
namespace UnityEngine.SceneManagement
{
    public struct Scene { public string name, path; public bool isLoaded; public int buildIndex; public bool IsValid() { return true; } public UnityEngine.GameObject[] GetRootGameObjects() { return new UnityEngine.GameObject[0]; } }
    public static class SceneManager
    {
        public static Scene GetActiveScene() { return default(Scene); }
        public static void LoadScene(string n) { }
        public static void LoadScene(int i) { }
        // Hilo cabaña: carga asíncrona (el viaje en furgoneta carga Valdara con la pantalla en negro).
        public static UnityEngine.AsyncOperation LoadSceneAsync(string n) { return null; }
        public static UnityEngine.AsyncOperation LoadSceneAsync(string n, LoadSceneMode m) { return null; }
        public static int sceneCountInBuildSettings;
        public static event Action<Scene, LoadSceneMode> sceneLoaded;
    }
    public enum LoadSceneMode { Single, Additive }
}
namespace UnityEngine.Video
{
    public enum VideoRenderMode { CameraFarPlane, CameraNearPlane, RenderTexture, MaterialOverride, APIOnly }
    public enum VideoAudioOutputMode { None, AudioSource, Direct, APIOnly }
    public enum VideoSource { VideoClip, Url }
    public class VideoClip : UnityEngine.Object { public double length; }
    public class VideoPlayer : UnityEngine.Behaviour
    {
        public VideoClip clip; public string url; public VideoSource source; public VideoRenderMode renderMode; public UnityEngine.RenderTexture targetTexture;
        public VideoAudioOutputMode audioOutputMode; public bool isLooping, playOnAwake, isPlaying, isPrepared, waitForFirstFrame, skipOnDrop; public double time, length; public float playbackSpeed;
        public void Play() { } public void Stop() { } public void Pause() { } public void Prepare() { }
        public void SetTargetAudioSource(ushort t, UnityEngine.AudioSource s) { }
        public void EnableAudioTrack(ushort t, bool e) { }
        public ushort audioTrackCount; public ushort controlledAudioTrackCount;
        public delegate void EventHandler(VideoPlayer s);
        public delegate void ErrorEventHandler(VideoPlayer s, string m);
        public event EventHandler prepareCompleted, loopPointReached, started;
        public event ErrorEventHandler errorReceived;
    }
}
namespace UnityEngine.UI
{
    public class CanvasScaler : UnityEngine.Behaviour { public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize, ConstantPhysicalSize } public ScaleMode uiScaleMode; public UnityEngine.Vector2 referenceResolution; public float matchWidthOrHeight; }
    public class Graphic : UnityEngine.Behaviour { public UnityEngine.Color color; public bool raycastTarget; }
    public class Text : Graphic { public UnityEngine.RectTransform rectTransform; public string text; public UnityEngine.Font font; public int fontSize; public UnityEngine.TextAnchor alignment; }
    public class Image : Graphic { public UnityEngine.Sprite sprite; }
    public class RawImage : Graphic { public UnityEngine.Texture texture; public UnityEngine.RectTransform rectTransform; public UnityEngine.Material material; }
}
