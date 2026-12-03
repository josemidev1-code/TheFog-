using UnityEngine;

namespace TheFog.Menu
{
    /// <summary>
    /// Hilo menú 2: ruido y texturas generadas para el menú del escritorio y la secuencia de arranque. Todo con semilla
    /// fija (System.Random), sin recursos externos: el mismo dibujo en cada arranque.
    /// </summary>
    public static class RuidoMenu
    {
        /// <summary>Ruido de valor en mosaico (se repite cada «celdas» celdas), varias octavas, de 0 a 1.</summary>
        public static float[] Campo(int ancho, int alto, int celdas, int octavas, int semilla)
        {
            var r = new System.Random(semilla);
            var res = new float[ancho * alto];
            float total = 0f, amp = 1f;
            for (int o = 0; o < octavas; o++)
            {
                int c = celdas << o;
                var rejilla = new float[c * c];
                for (int i = 0; i < rejilla.Length; i++) rejilla[i] = (float)r.NextDouble();
                for (int y = 0; y < alto; y++)
                {
                    float fy = (float)y / alto * c;
                    int y0 = (int)fy; float ty = Suave(fy - y0);
                    int y1 = (y0 + 1) % c; y0 %= c;
                    for (int x = 0; x < ancho; x++)
                    {
                        float fx = (float)x / ancho * c;
                        int x0 = (int)fx; float tx = Suave(fx - x0);
                        int x1 = (x0 + 1) % c; x0 %= c;
                        float a = Mathf.Lerp(rejilla[y0 * c + x0], rejilla[y0 * c + x1], tx);
                        float b = Mathf.Lerp(rejilla[y1 * c + x0], rejilla[y1 * c + x1], tx);
                        res[y * ancho + x] += Mathf.Lerp(a, b, ty) * amp;
                    }
                }
                total += amp;
                amp *= 0.5f;
            }
            for (int i = 0; i < res.Length; i++) res[i] /= total;
            return res;
        }

        static float Suave(float t) { return t * t * (3f - 2f * t); }

        public static Texture2D Nueva(int w, int h, string nombre, TextureWrapMode envolver)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = nombre, hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = envolver
            };
        }

        /// <summary>
        /// Una nube de niebla: blanca, con la opacidad hecha de ruido y apagada hacia los bordes (se tiñe al pintarla).
        /// Sin bordes duros ni brillo: niebla sucia, no humo de programa.
        /// </summary>
        public static Texture2D Nube(int lado, int semilla, float estiramiento)
        {
            var t = Nueva(lado, lado, "Nube de niebla " + semilla, TextureWrapMode.Clamp);
            var f = Campo(lado, lado, 4, 4, semilla);
            var px = new Color32[lado * lado];
            for (int y = 0; y < lado; y++)
                for (int x = 0; x < lado; x++)
                {
                    float dx = ((x + 0.5f) / lado * 2f - 1f) / Mathf.Max(0.2f, estiramiento), dy = (y + 0.5f) / lado * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float caida = Mathf.Clamp01(1f - d);
                    caida = caida * caida * (3f - 2f * caida);
                    float n = Mathf.Clamp01((f[y * lado + x] - 0.32f) / 0.55f);
                    float a = caida * n;
                    px[y * lado + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        /// <summary>
        /// Los píxeles de una textura (RGBA32, la fila 0 abajo, como Unity). Si la textura se puede leer (el importador del
        /// menú lo deja así) se leen directamente; si no, se copian a través de una RenderTexture. Null si no se puede.
        /// </summary>
        public static Color32[] Pixeles(Texture2D tex, int ancho, int alto)
        {
            if (tex == null) return null;
            try
            {
                if (tex.isReadable && tex.width == ancho && tex.height == alto) return tex.GetPixels32();
                var rt = RenderTexture.GetTemporary(ancho, alto, 0);
                if (rt == null) return null;
                var antes = RenderTexture.active;
                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;
                var copia = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
                copia.ReadPixels(new Rect(0, 0, ancho, alto), 0, 0);
                copia.Apply();
                RenderTexture.active = antes;
                RenderTexture.ReleaseTemporary(rt);
                var px = copia.GetPixels32();
                UnityEngine.Object.Destroy(copia);
                return px != null && px.Length == ancho * alto ? px : null;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[Menú] No se pueden leer los píxeles de " + tex.name + ": " + ex.Message);
                return null;
            }
        }

        /// <summary>Rect de coordenadas de textura (origen abajo) para un recorte dado con el origen arriba.</summary>
        public static Rect UV(float[] recorte)
        {
            if (recorte == null || recorte.Length < 4) return new Rect(0f, 0f, 1f, 1f);
            return new Rect(recorte[0], 1f - recorte[3], recorte[2] - recorte[0], recorte[3] - recorte[1]);
        }
    }
}
