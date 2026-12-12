// Hilo fauna: lo que les falta a los esbozos de UnityEngine (los del hilo menú) para compilar Assets/Scripts/Fauna.
// Solo firmas reales de Unity 6, vacías. Como métodos de extensión para no tocar los esbozos de otros hilos.
using System.Collections.Generic;

namespace UnityEngine
{
    public static class EsbozosFaunaExtension
    {
        public static void SetTexture(this MaterialPropertyBlock b, string nombre, Texture t) { }
        public static void SetOverrideTag(this Material m, string etiqueta, string valor) { }
        public static void SetUVs(this Mesh m, int canal, List<Vector2> uvs) { }
        public static void SetColors(this Mesh m, List<Color> colores) { }
    }
}

namespace UnityEngine.Rendering
{
    public enum BlendMode { Zero = 0, One = 1, DstColor = 2, SrcColor = 3, OneMinusDstColor = 4, SrcAlpha = 5, OneMinusSrcColor = 6, DstAlpha = 7, OneMinusDstAlpha = 8, SrcAlphaSaturate = 9, OneMinusSrcAlpha = 10 }
    public enum RenderQueue { Background = 1000, Geometry = 2000, AlphaTest = 2450, GeometryLast = 2500, Transparent = 3000, Overlay = 4000 }
}
