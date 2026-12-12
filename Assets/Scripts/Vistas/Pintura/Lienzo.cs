using System;
using UnityEngine;

namespace TheFog.Vistas
{
    /// <summary>
    /// Hilo vistas 2: un lienzo de píxeles en memoria para pintar por código las imágenes de las vistas (el calendario, la
    /// tele, las capas del cristal de la ventana, el bidón) sin esperar a un artista. Coordenadas con (0,0) arriba a la
    /// izquierda, como la interfaz; al pasar a textura se da la vuelta. Todo con mezcla alfa y sin UnityEngine.Random: cada
    /// pintor lleva su System.Random con semilla fija, así la misma vista sale siempre igual.
    /// No lanza: lo que se sale del lienzo se ignora.
    /// </summary>
    public class Lienzo
    {
        public readonly int w, h;
        public readonly Color[] px;

        public Lienzo(int ancho, int alto) : this(ancho, alto, new Color(0f, 0f, 0f, 0f)) { }

        public Lienzo(int ancho, int alto, Color fondo)
        {
            w = Mathf.Max(1, ancho); h = Mathf.Max(1, alto);
            px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = fondo;
        }

        int I(int x, int y) { return (h - 1 - y) * w + x; }

        public bool Dentro(int x, int y) { return x >= 0 && y >= 0 && x < w && y < h; }

        public Color Leer(int x, int y)
        {
            x = Mathf.Clamp(x, 0, w - 1); y = Mathf.Clamp(y, 0, h - 1);
            return px[I(x, y)];
        }

        public void Escribir(int x, int y, Color c) { if (Dentro(x, y)) px[I(x, y)] = c; }

        /// <summary>Mezcla c encima del píxel con la opacidad a (y la propia de c).</summary>
        public void Poner(int x, int y, Color c, float a)
        {
            if (!Dentro(x, y)) return;
            a *= c.a;
            if (a <= 0f) return;
            if (a > 1f) a = 1f;
            int i = I(x, y);
            Color d = px[i];
            float oa = a + d.a * (1f - a);
            if (oa <= 0.0001f) { px[i] = new Color(0f, 0f, 0f, 0f); return; }
            px[i] = new Color((c.r * a + d.r * d.a * (1f - a)) / oa, (c.g * a + d.g * d.a * (1f - a)) / oa,
                              (c.b * a + d.b * d.a * (1f - a)) / oa, oa);
        }

        /// <summary>Multiplica el color del píxel (sombras, luz cálida). k = 1 no cambia nada.</summary>
        public void Multiplicar(int x, int y, Color k, float a)
        {
            if (!Dentro(x, y) || a <= 0f) return;
            int i = I(x, y);
            Color d = px[i];
            px[i] = new Color(Mathf.Lerp(d.r, d.r * k.r, a), Mathf.Lerp(d.g, d.g * k.g, a), Mathf.Lerp(d.b, d.b * k.b, a), d.a);
        }

        public void Rellenar(Color c) { for (int i = 0; i < px.Length; i++) px[i] = c; }

        public void Rect(float x, float y, float ancho, float alto, Color c, float a = 1f)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y), x1 = Mathf.CeilToInt(x + ancho), y1 = Mathf.CeilToInt(y + alto);
            for (int yy = Mathf.Max(0, y0); yy < Mathf.Min(h, y1); yy++)
                for (int xx = Mathf.Max(0, x0); xx < Mathf.Min(w, x1); xx++) Poner(xx, yy, c, a);
        }

        /// <summary>Marco de un píxel (o grosor) por dentro del rectángulo.</summary>
        public void Marco(float x, float y, float ancho, float alto, Color c, float a = 1f, int grosor = 1)
        {
            Rect(x, y, ancho, grosor, c, a);
            Rect(x, y + alto - grosor, ancho, grosor, c, a);
            Rect(x, y + grosor, grosor, alto - 2 * grosor, c, a);
            Rect(x + ancho - grosor, y + grosor, grosor, alto - 2 * grosor, c, a);
        }

        /// <summary>Línea con grosor (en píxeles) y borde suave.</summary>
        public void Linea(float x0, float y0, float x1, float y1, Color c, float a = 1f, float grosor = 1f)
        {
            float dx = x1 - x0, dy = y1 - y0;
            float largo = Mathf.Sqrt(dx * dx + dy * dy);
            float r = Mathf.Max(0.5f, grosor * 0.5f);
            int minX = Mathf.FloorToInt(Mathf.Min(x0, x1) - r - 1), maxX = Mathf.CeilToInt(Mathf.Max(x0, x1) + r + 1);
            int minY = Mathf.FloorToInt(Mathf.Min(y0, y1) - r - 1), maxY = Mathf.CeilToInt(Mathf.Max(y0, y1) + r + 1);
            for (int y = Mathf.Max(0, minY); y <= Mathf.Min(h - 1, maxY); y++)
                for (int x = Mathf.Max(0, minX); x <= Mathf.Min(w - 1, maxX); x++)
                {
                    float px0 = x + 0.5f - x0, py0 = y + 0.5f - y0;
                    float t = largo > 0.0001f ? Mathf.Clamp01((px0 * dx + py0 * dy) / (largo * largo)) : 0f;
                    float ex = px0 - t * dx, ey = py0 - t * dy;
                    float d = Mathf.Sqrt(ex * ex + ey * ey);
                    float k = Mathf.Clamp01(r + 0.5f - d);
                    if (k > 0f) Poner(x, y, c, a * k);
                }
        }

        /// <summary>Elipse llena con el borde suavizado (suave = píxeles de transición).</summary>
        public void Elipse(float cx, float cy, float rx, float ry, Color c, float a = 1f, float suave = 1f)
        {
            rx = Mathf.Max(0.3f, rx); ry = Mathf.Max(0.3f, ry);
            int x0 = Mathf.FloorToInt(cx - rx - suave - 1), x1 = Mathf.CeilToInt(cx + rx + suave + 1);
            int y0 = Mathf.FloorToInt(cy - ry - suave - 1), y1 = Mathf.CeilToInt(cy + ry + suave + 1);
            for (int y = Mathf.Max(0, y0); y <= Mathf.Min(h - 1, y1); y++)
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(w - 1, x1); x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float borde = (d - 1f) * Mathf.Min(rx, ry);
                    float k = Mathf.Clamp01(0.5f - borde / Mathf.Max(0.5f, suave));
                    if (k > 0f) Poner(x, y, c, a * k);
                }
        }

        public void Disco(float cx, float cy, float r, Color c, float a = 1f, float suave = 1f) { Elipse(cx, cy, r, r, c, a, suave); }

        /// <summary>Aro (circunferencia con grosor).</summary>
        public void Anillo(float cx, float cy, float r, float grosor, Color c, float a = 1f)
        {
            int x0 = Mathf.FloorToInt(cx - r - grosor - 1), x1 = Mathf.CeilToInt(cx + r + grosor + 1);
            int y0 = Mathf.FloorToInt(cy - r - grosor - 1), y1 = Mathf.CeilToInt(cy + r + grosor + 1);
            for (int y = Mathf.Max(0, y0); y <= Mathf.Min(h - 1, y1); y++)
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(w - 1, x1); x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    float d = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - r);
                    float k = Mathf.Clamp01(grosor * 0.5f + 0.5f - d);
                    if (k > 0f) Poner(x, y, c, a * k);
                }
        }

        /// <summary>Degradado vertical entre y0 e y1 (fuera de ese tramo, el color del extremo).</summary>
        public void DegradadoV(float y0, float y1, Color arriba, Color abajo, float a = 1f)
        {
            for (int y = 0; y < h; y++)
            {
                float t = y1 > y0 ? Mathf.Clamp01((y - y0) / (y1 - y0)) : 0f;
                Color c = Color.Lerp(arriba, abajo, t);
                for (int x = 0; x < w; x++) Poner(x, y, c, a);
            }
        }

        /// <summary>Luz que entra por un lado: cálida en ese borde y caída hacia el otro (multiplica).</summary>
        public void LuzLateral(Color calida, float fuerza, bool desdeIzquierda, float sombra)
        {
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float t = (float)x / Mathf.Max(1, w - 1);
                    if (!desdeIzquierda) t = 1f - t;
                    float vy = Mathf.Abs((float)y / Mathf.Max(1, h - 1) - 0.42f);
                    float luz = Mathf.Clamp01(1f - t * 1.15f - vy * 0.35f);
                    Color k = Color.Lerp(new Color(1f - sombra, 1f - sombra, 1f - sombra * 0.9f), new Color(calida.r * 1.12f, calida.g * 1.04f, calida.b * 0.9f), luz);
                    Multiplicar(x, y, k, fuerza);
                }
        }

        /// <summary>Oscurece los bordes (lente barata, tubo, foto vieja).</summary>
        public void Vineta(float fuerza, float radio = 0.75f)
        {
            float cx = (w - 1) * 0.5f, cy = (h - 1) * 0.5f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - cx) / cx, dy = (y - cy) / cy;
                    float d = Mathf.Sqrt(dx * dx * 0.85f + dy * dy);
                    float k = Mathf.Clamp01((d - radio) / (1.25f - radio));
                    if (k > 0f) Multiplicar(x, y, Color.black, k * k * fuerza);
                }
        }

        /// <summary>Grano de luminancia (con semilla).</summary>
        public void Grano(System.Random r, float fuerza)
        {
            for (int i = 0; i < px.Length; i++)
            {
                float n = ((float)r.NextDouble() - 0.5f) * fuerza;
                Color c = px[i];
                px[i] = new Color(Mathf.Clamp01(c.r + n), Mathf.Clamp01(c.g + n), Mathf.Clamp01(c.b + n * 0.9f), c.a);
            }
        }

        /// <summary>Desenfoque de caja (radio en píxeles), separable. Para la pausa y lo que está fuera de foco.</summary>
        public void Desenfocar(int radio)
        {
            if (radio <= 0) return;
            var tmp = new Color[px.Length];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color s = new Color(0, 0, 0, 0); int n = 0;
                    for (int k = -radio; k <= radio; k++) { int xx = Mathf.Clamp(x + k, 0, w - 1); s += px[I(xx, y)]; n++; }
                    tmp[I(x, y)] = s / n;
                }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color s = new Color(0, 0, 0, 0); int n = 0;
                    for (int k = -radio; k <= radio; k++) { int yy = Mathf.Clamp(y + k, 0, h - 1); s += tmp[I(x, yy)]; n++; }
                    px[I(x, y)] = s / n;
                }
        }

        /// <summary>Curva la imagen hacia fuera, como el cristal abombado de un tubo (k = 0,08–0,15). Lo de fuera, negro.</summary>
        public void Barril(float k)
        {
            var src = (Color[])px.Clone();
            float cx = (w - 1) * 0.5f, cy = (h - 1) * 0.5f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float nx = (x - cx) / cx, ny = (y - cy) / cy;
                    float r2 = nx * nx + ny * ny;
                    float f = 1f + k * r2;
                    float sx = nx * f * (1f - k * 0.5f), sy = ny * f * (1f - k * 0.5f);
                    int ix = Mathf.RoundToInt(sx * cx + cx), iy = Mathf.RoundToInt(sy * cy + cy);
                    px[I(x, y)] = ix < 0 || iy < 0 || ix >= w || iy >= h ? new Color(0f, 0f, 0f, 1f) : src[I(ix, iy)];
                }
        }

        /// <summary>Pega otro lienzo (con su alfa) en la posición dada, escalado al rectángulo destino (vecino más cercano).</summary>
        public void Pegar(Lienzo o, float dx, float dy, float dw, float dh, float a = 1f)
        {
            if (o == null || dw <= 0f || dh <= 0f) return;
            int x0 = Mathf.FloorToInt(dx), y0 = Mathf.FloorToInt(dy), x1 = Mathf.CeilToInt(dx + dw), y1 = Mathf.CeilToInt(dy + dh);
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(h, y1); y++)
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(w, x1); x++)
                {
                    int sx = Mathf.Clamp(Mathf.FloorToInt((x + 0.5f - dx) / dw * o.w), 0, o.w - 1);
                    int sy = Mathf.Clamp(Mathf.FloorToInt((y + 0.5f - dy) / dh * o.h), 0, o.h - 1);
                    Poner(x, y, o.px[o.I(sx, sy)], a);
                }
        }

        /// <summary>Copia los píxeles de una textura leída de la GPU (origen abajo a la izquierda, como Unity).</summary>
        public static Lienzo DePixeles(Color[] p, int ancho, int alto)
        {
            var l = new Lienzo(ancho, alto);
            if (p != null && p.Length == l.px.Length) Array.Copy(p, l.px, p.Length);
            return l;
        }

        public void Gris(float cuanto)
        {
            for (int i = 0; i < px.Length; i++)
            {
                Color c = px[i];
                float g = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                px[i] = new Color(Mathf.Lerp(c.r, g, cuanto), Mathf.Lerp(c.g, g, cuanto), Mathf.Lerp(c.b, g, cuanto), c.a);
            }
        }

        /// <summary>Contraste y brillo (alrededor de 0,5) y un tinte que multiplica.</summary>
        public void Tono(float contraste, float brillo, Color tinte)
        {
            for (int i = 0; i < px.Length; i++)
            {
                Color c = px[i];
                px[i] = new Color(Mathf.Clamp01(((c.r - 0.5f) * contraste + 0.5f) * brillo * tinte.r),
                                  Mathf.Clamp01(((c.g - 0.5f) * contraste + 0.5f) * brillo * tinte.g),
                                  Mathf.Clamp01(((c.b - 0.5f) * contraste + 0.5f) * brillo * tinte.b), c.a);
            }
        }

        // ------------------------------------------------------------ Letra impresa

        /// <summary>Texto con la letra de imprenta de 5 × 7 (LetraPixel), a la escala dada. tinta = irregularidad (0–1).</summary>
        public void Texto(string t, float x, float y, int escala, Color c, float a = 1f, System.Random tinta = null, float irregular = 0f)
        {
            if (string.IsNullOrEmpty(t)) return;
            escala = Mathf.Max(1, escala);
            float cx = x;
            foreach (char ch in t)
            {
                var g = LetraPixel.Glifo(ch);
                if (g != null)
                    for (int fy = 0; fy < LetraPixel.Alto; fy++)
                        for (int fx = 0; fx < LetraPixel.Ancho; fx++)
                        {
                            if (g[fy][fx] != '#') continue;
                            for (int sy = 0; sy < escala; sy++)
                                for (int sx = 0; sx < escala; sx++)
                                {
                                    float k = tinta != null ? 1f - (float)tinta.NextDouble() * irregular : 1f;
                                    Poner(Mathf.FloorToInt(cx) + fx * escala + sx, Mathf.FloorToInt(y) + fy * escala + sy, c, a * k);
                                }
                        }
                cx += (LetraPixel.Ancho + 1) * escala;
            }
        }

        public static int AnchoTexto(string t, int escala)
        {
            if (string.IsNullOrEmpty(t)) return 0;
            return t.Length * (LetraPixel.Ancho + 1) * Mathf.Max(1, escala) - Mathf.Max(1, escala);
        }

        // ------------------------------------------------------------ Ruido suave

        /// <summary>Ruido de valor suave y repetible (0–1), sin estado: el mismo (x, y, semilla) da siempre lo mismo.</summary>
        public static float Ruido(float x, float y, int semilla)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            float a = Hash(x0, y0, semilla), b = Hash(x0 + 1, y0, semilla), c = Hash(x0, y0 + 1, semilla), d = Hash(x0 + 1, y0 + 1, semilla);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        /// <summary>Ruido fractal (varias octavas), 0–1.</summary>
        public static float Fractal(float x, float y, int semilla, int octavas = 4)
        {
            float s = 0f, amp = 0.5f, tot = 0f;
            for (int o = 0; o < octavas; o++)
            {
                s += Ruido(x, y, semilla + o * 131) * amp;
                tot += amp; x *= 2.03f; y *= 2.03f; amp *= 0.5f;
            }
            return s / tot;
        }

        public static float Hash(int x, int y, int s)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + s * 2147483647);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }

        // ------------------------------------------------------------ A textura

        /// <summary>La textura lista para pintar: filtro Point (píxel gordo, como el mundo), sin mipmaps, que no se guarda.</summary>
        public Texture2D Textura(string nombre)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.name = nombre;
            t.hideFlags = HideFlags.HideAndDontSave;
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            t.SetPixels(px);
            t.Apply(false, false);
            return t;
        }

        public static void Soltar(Texture t)
        {
            if (t == null) return;
            var rt = t as RenderTexture;
            if (rt != null) rt.Release();
            if (Application.isPlaying) UnityEngine.Object.Destroy(t); else UnityEngine.Object.DestroyImmediate(t);
        }
    }
}
