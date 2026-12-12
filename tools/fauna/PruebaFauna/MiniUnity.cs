// Hilo fauna: lo mínimo de UnityEngine para dibujar las siluetas fuera de Unity (Lienzo + DibujoSiluetas) y que el
// dibujo salga de verdad (no son esbozos vacíos: Mathf y Color calculan). Texturas: solo lo que Lienzo nombra.
using System;

namespace UnityEngine
{
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color operator +(Color x, Color y) { return new Color(x.r + y.r, x.g + y.g, x.b + y.b, x.a + y.a); }
        public static Color operator -(Color x, Color y) { return new Color(x.r - y.r, x.g - y.g, x.b - y.b, x.a - y.a); }
        public static Color operator *(Color x, float k) { return new Color(x.r * k, x.g * k, x.b * k, x.a * k); }
        public static Color operator *(Color x, Color y) { return new Color(x.r * y.r, x.g * y.g, x.b * y.b, x.a * y.a); }
        public static Color operator /(Color x, float k) { return new Color(x.r / k, x.g / k, x.b / k, x.a / k); }
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return x + (y - x) * t; }
        public static Color white { get { return new Color(1, 1, 1, 1); } }
        public static Color black { get { return new Color(0, 0, 0, 1); } }
    }

    public static class Mathf
    {
        public const float PI = (float)Math.PI;
        public static float Max(float a, float b) { return a > b ? a : b; }
        public static int Max(int a, int b) { return a > b ? a : b; }
        public static float Max(params float[] v) { float m = v[0]; foreach (var x in v) if (x > m) m = x; return m; }
        public static float Min(float a, float b) { return a < b ? a : b; }
        public static int Min(int a, int b) { return a < b ? a : b; }
        public static float Clamp(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
        public static int Clamp(int v, int a, int b) { return v < a ? a : v > b ? b : v; }
        public static float Clamp01(float v) { return v < 0f ? 0f : v > 1f ? 1f : v; }
        public static float Abs(float v) { return Math.Abs(v); }
        public static int Abs(int v) { return Math.Abs(v); }
        public static float Sqrt(float v) { return (float)Math.Sqrt(v); }
        public static float Sin(float v) { return (float)Math.Sin(v); }
        public static float Cos(float v) { return (float)Math.Cos(v); }
        public static float Pow(float a, float b) { return (float)Math.Pow(a, b); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * Clamp01(t); }
        public static int FloorToInt(float v) { return (int)Math.Floor(v); }
        public static int CeilToInt(float v) { return (int)Math.Ceiling(v); }
        public static int RoundToInt(float v) { return (int)Math.Round(v); }
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3f - 2f * t); return a + (b - a) * t; }
    }

    public enum TextureFormat { RGBA32 }
    public enum FilterMode { Point, Bilinear }
    public enum TextureWrapMode { Clamp }
    [Flags] public enum HideFlags { None = 0, HideAndDontSave = 61, DontSave = 52 }
    public class Object { public string name; public HideFlags hideFlags; public static void Destroy(Object o) { } public static void DestroyImmediate(Object o) { } }
    public class Texture : Object { public FilterMode filterMode; public TextureWrapMode wrapMode; }
    public class Texture2D : Texture
    {
        public Texture2D(int w, int h, TextureFormat f, bool mip) { }
        public void SetPixels(Color[] c) { }
        public void Apply(bool a, bool b) { }
    }
    public class RenderTexture : Texture { public void Release() { } }
    public static class Application { public static bool isPlaying { get { return false; } } }
}
