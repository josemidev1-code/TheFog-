// Hilo cabaña: esbozos que faltaban en tools/integracion/ComprobarUnity/Esbozos*.cs para compilar Valdara y Cabana.
// Solo firmas: nada de esto se ejecuta.
using System;

namespace UnityEngine.Events
{
    public class UnityEvent
    {
        public void Invoke() { }
        public void AddListener(Action a) { }
        public void RemoveListener(Action a) { }
        public void RemoveAllListeners() { }
    }
    public class UnityEvent<T>
    {
        public void Invoke(T a) { }
        public void AddListener(Action<T> a) { }
        public void RemoveListener(Action<T> a) { }
    }
}

namespace UnityEngine
{
    public static class Gizmos
    {
        public static Color color; public static Matrix4x4 matrix;
        public static void DrawWireSphere(Vector3 c, float r) { }
        public static void DrawSphere(Vector3 c, float r) { }
        public static void DrawLine(Vector3 a, Vector3 b) { }
        public static void DrawWireCube(Vector3 c, Vector3 s) { }
        public static void DrawCube(Vector3 c, Vector3 s) { }
    }
    public static class Graphics
    {
        public static void Blit(Texture a, RenderTexture b) { }
        public static void Blit(Texture a, RenderTexture b, Material m) { }
        public static void DrawTexture(Rect r, Texture t) { }
        public static void DrawTexture(Rect r, Texture t, Material m) { }
        public static void DrawTexture(Rect r, Texture t, Rect src, int l, int rr, int tt, int b, Color c, Material m) { }
    }
}

// Hilo menú 2: el importador de las imágenes del menú.
namespace UnityEditor
{
    public class AssetImporter : UnityEngine.Object { public string assetPath; }
    public enum TextureImporterType { Default, NormalMap, Sprite }
    public enum TextureImporterNPOTScale { None, ToNearest, ToLarger, ToSmaller }
    public enum TextureImporterCompression { Uncompressed, Compressed, CompressedHQ, CompressedLQ }
    public class TextureImporter : AssetImporter
    {
        public TextureImporterType textureType; public bool mipmapEnabled, isReadable, alphaIsTransparency, sRGBTexture;
        public TextureImporterNPOTScale npotScale; public TextureImporterCompression textureCompression;
        public UnityEngine.TextureWrapMode wrapMode; public UnityEngine.FilterMode filterMode; public int maxTextureSize;
    }
    public class AssetPostprocessor { public string assetPath; public AssetImporter assetImporter; }
}
