using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Dialogo
{
    /// <summary>
    /// Hilo diálogos 2: las imágenes 2D estáticas sobre las que ocurren los diálogos (guion maestro, apartado 6;
    /// docs/coordinacion/guion/IMAGENES.md). Las usan DialogoPantalla (conversaciones) y PantallaPartida (cartas y mirilla).
    ///
    /// · Cargar(id): Resources/Retratos/«id» como Texture2D (960 × 540, PNG) y, de ella, una copia a la resolución baja del
    ///   juego (la misma altura interna que PixelArtCamera, 180 px por defecto), con filtro Point. Así la imagen se pinta
    ///   gorda y sin suavizar, como el mundo 3D. Si falta el archivo, devuelve null (se recuerda: no se busca cada frame).
    /// · Lugar(id): nombre del sitio para la tarjeta oscura cuando falta la imagen (Retratos/lugares.json; si el id es una
    ///   variante, «tienda_remedios_infectada», se busca quitando trozos por detrás hasta dar con «tienda_remedios»).
    /// · Grano, viñeta y círculo de mirilla: las mismas texturas y el mismo dibujo que PantallaPartida, para que imagen,
    ///   cartas y mundo parezcan del mismo juego.
    /// No lanza nunca: lo que falle se queda en null y quien pinta usa su respaldo.
    /// </summary>
    public static class RetratosFog
    {
        public const string Carpeta = "Retratos/";
        public const string RecursoLugares = "Retratos/lugares";

        /// <summary>Altura interna en píxeles a la que se reduce cada imagen. 180 = la de PixelArtCamera por defecto
        /// (320 × 180). Subirla (270, 360) deja ver más detalle; 0 = la imagen tal cual, solo con filtro Point.</summary>
        public static int AlturaJuego = 180;

        class Entrada { public Texture2D original; public RenderTexture baja; }

        static readonly Dictionary<string, Entrada> cache = new Dictionary<string, Entrada>();
        static Dictionary<string, string> lugares;

        [Serializable] class LugarDatos { public string id; public string lugar; }
        [Serializable] class LugaresDatos { public LugarDatos[] lugares; }

        /// <summary>Un id que empieza por «mirilla_» se ve recortado en el círculo de la mirilla.</summary>
        public static bool EsMirilla(string id) { return !string.IsNullOrEmpty(id) && id.StartsWith("mirilla_", StringComparison.Ordinal); }

        /// <summary>La imagen lista para pintar (baja resolución, Point), o null si no existe.</summary>
        public static Texture Cargar(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            Entrada en;
            if (!cache.TryGetValue(id, out en))
            {
                en = new Entrada();
                try { en.original = Resources.Load<Texture2D>(Carpeta + id); }
                catch (Exception ex) { Debug.LogWarning("[Retratos] No se pudo leer «" + id + "»: " + ex.Message); }
                if (en.original == null) Debug.Log("[Retratos] Falta Resources/" + Carpeta + id + ".png: se usa la tarjeta oscura.");
                else en.original.filterMode = FilterMode.Point;
                cache[id] = en;
            }
            if (en.original == null) return null;
            if (AlturaJuego <= 0 || en.original.height <= AlturaJuego) return en.original;
            if (en.baja == null)
            {
                try
                {
                    int h = AlturaJuego;
                    int w = Mathf.Max(16, Mathf.RoundToInt(h * (float)en.original.width / Mathf.Max(1, en.original.height)));
                    var rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32);
                    rt.filterMode = FilterMode.Point;
                    rt.wrapMode = TextureWrapMode.Clamp;
                    rt.hideFlags = HideFlags.HideAndDontSave;
                    rt.Create();
                    Graphics.Blit(en.original, rt);
                    en.baja = rt;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[Retratos] No se pudo reducir «" + id + "» (se pinta tal cual): " + ex.Message);
                    return en.original;
                }
            }
            return en.baja;
        }

        /// <summary>Hay archivo para ese id (sin crear la copia reducida).</summary>
        public static bool Existe(string id) { Cargar(id); Entrada en; return id != null && cache.TryGetValue(id, out en) && en.original != null; }

        /// <summary>Nombre del sitio para la tarjeta oscura; vacío si no se sabe.</summary>
        public static string Lugar(string id)
        {
            if (string.IsNullOrEmpty(id)) return string.Empty;
            if (lugares == null)
            {
                lugares = new Dictionary<string, string>();
                try
                {
                    var ta = Resources.Load<TextAsset>(RecursoLugares);
                    var d = ta != null ? JsonUtility.FromJson<LugaresDatos>(ta.text) : null;
                    if (d != null && d.lugares != null)
                        foreach (var l in d.lugares)
                            if (l != null && !string.IsNullOrEmpty(l.id) && !lugares.ContainsKey(l.id)) lugares.Add(l.id, l.lugar ?? string.Empty);
                }
                catch (Exception ex) { Debug.LogWarning("[Retratos] No se pudo leer lugares.json: " + ex.Message); }
            }
            string clave = id;
            while (!string.IsNullOrEmpty(clave))
            {
                string l;
                if (lugares.TryGetValue(clave, out l)) return l;
                int i = clave.LastIndexOf('_');
                if (i <= 0) break;
                clave = clave.Substring(0, i);
            }
            return string.Empty;
        }

        /// <summary>Suelta las copias reducidas (al cambiar de escena no hace falta: se reaprovechan).</summary>
        public static void Vaciar()
        {
            foreach (var en in cache.Values)
                if (en.baja != null) { en.baja.Release(); Destruir(en.baja); }
            cache.Clear();
        }

        // ------------------------------------------------------------ Dibujo común

        /// <summary>Pinta t llenando r sin deformar: recorta lo que sobra por los lados o por arriba y abajo.</summary>
        public static void Cubrir(Rect r, Texture t, Color tinte)
        {
            if (t == null || r.width <= 0f || r.height <= 0f || tinte.a <= 0.003f) return;
            float ai = (float)t.width / Mathf.Max(1, t.height), ar = r.width / r.height;
            Rect uv = new Rect(0f, 0f, 1f, 1f);
            if (ai > ar) { uv.width = ar / ai; uv.x = (1f - uv.width) * 0.5f; }
            else if (ai < ar) { uv.height = ai / ar; uv.y = (1f - uv.height) * 0.5f; }
            Color antes = GUI.color;
            GUI.color = tinte;
            GUI.DrawTextureWithTexCoords(r, t, uv, false);
            GUI.color = antes;
        }

        static Texture2D grano, vineta, circulo;
        static float granoU, granoV, tGrano;
        static readonly System.Random azar = new System.Random(1114);

        /// <summary>Grano en escala de grises (Point, repetido), como el de PantallaPartida.</summary>
        public static Texture2D Grano
        {
            get
            {
                if (grano != null) return grano;
                const int lado = 96;
                var px = new Color32[lado * lado];
                for (int i = 0; i < px.Length; i++)
                {
                    byte v = (byte)azar.Next(0, 256);
                    px[i] = new Color32(v, v, (byte)Mathf.Max(0, v - 12), (byte)azar.Next(90, 256));
                }
                grano = Nueva(lado, px, FilterMode.Point, TextureWrapMode.Repeat);
                return grano;
            }
        }

        /// <summary>Viñeta: negro en los bordes, transparente en el centro.</summary>
        public static Texture2D Vineta { get { if (vineta == null) vineta = Radial(64, 0.35f, 1.05f, 0.8f, false); return vineta; } }

        /// <summary>El borde de la mirilla: transparente dentro del círculo, negro fuera, con el filo duro.</summary>
        public static Texture2D Circulo { get { if (circulo == null) circulo = Radial(128, 0.80f, 0.97f, 1f, true); return circulo; } }

        static Texture2D Radial(int lado, float dentro, float fuera, float maximo, bool hueco)
        {
            var px = new Color32[lado * lado];
            float c = (lado - 1) * 0.5f;
            for (int y = 0; y < lado; y++)
                for (int x = 0; x < lado; x++)
                {
                    float r = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = Mathf.Clamp01((r - dentro) / Mathf.Max(0.001f, fuera - dentro));
                    if (hueco) a = a * a * (3f - 2f * a);
                    px[y * lado + x] = new Color32(0, 0, 0, (byte)(255f * a * maximo));
                }
            return Nueva(lado, px, hueco ? FilterMode.Point : FilterMode.Bilinear, TextureWrapMode.Clamp);
        }

        static Texture2D Nueva(int lado, Color32[] px, FilterMode filtro, TextureWrapMode envolver)
        {
            var t = new Texture2D(lado, lado, TextureFormat.RGBA32, false);
            t.hideFlags = HideFlags.HideAndDontSave;
            t.filterMode = filtro;
            t.wrapMode = envolver;
            t.SetPixels32(px);
            t.Apply(false, false);
            return t;
        }

        /// <summary>Viñeta y grano que tiembla, encima de todo, como PantallaPartida. e = escala de píxel de la interfaz.</summary>
        public static void Sucio(float w, float h, int e, float alfa)
        {
            if (alfa <= 0.003f) return;
            Color antes = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alfa);
            GUI.DrawTexture(new Rect(0, 0, w, h), Vineta, ScaleMode.StretchToFill, true);
            if (Time.unscaledTime > tGrano) { tGrano = Time.unscaledTime + 0.07f; granoU = (float)azar.NextDouble(); granoV = (float)azar.NextDouble(); }
            var g = Grano;
            float lado = g.width * Mathf.Max(1, e);
            GUI.color = new Color(1f, 1f, 1f, 0.07f * alfa);
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, w, h), g, new Rect(granoU, granoV, w / lado, h / lado));
            GUI.color = antes;
        }

        /// <summary>
        /// La mirilla: negro alrededor, el cristal sucio y, dentro del círculo c, la imagen recortada (o nada si falta).
        /// oscuro = cuánto se apaga la imagen (0 = tal cual).
        /// </summary>
        public static void Mirilla(Rect c, Texture t, float alfa, float oscuro)
        {
            if (alfa <= 0.003f) return;
            Color antes = GUI.color;
            GUI.color = new Color(0.10f, 0.11f, 0.08f, 0.95f * alfa);
            GUI.DrawTexture(c, Texture2D.whiteTexture);
            float k = 1f - Mathf.Clamp01(oscuro);
            // El cristal de una mirilla barata: algo verdoso y sin brillo.
            if (t != null) Cubrir(c, t, new Color(0.86f * k, 0.90f * k, 0.80f * k, alfa));
            GUI.color = new Color(1f, 1f, 1f, alfa);
            GUI.DrawTexture(c, Circulo, ScaleMode.StretchToFill, true);
            GUI.color = antes;
        }

        static void Destruir(UnityEngine.Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o);
        }
    }
}
