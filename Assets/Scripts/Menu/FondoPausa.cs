using System.Collections;
using TheFog.Vistas;
using UnityEngine;

namespace TheFog.Menu
{
    /// <summary>
    /// Hilo vistas 2: lo que hay detrás de la pausa. El último fotograma del juego (la imagen de PixelArtCamera, sin la
    /// interfaz encima), congelado, a la mitad de resolución y desenfocado, más oscuro y algo más frío, con viñeta. Entra
    /// en un cuarto de segundo sobre el juego parado. Sin PixelArtCamera, una foto con la cámara del jugador.
    /// </summary>
    public static class FondoPausa
    {
        static Texture2D tex;
        static float tEntra;

        public static bool Hay { get { return tex != null; } }

        /// <summary>Congela lo que se ve ahora. false si hay que hacer una foto (Foto(), en una corrutina).</summary>
        public static bool Capturar()
        {
            Soltar();
            tEntra = Time.unscaledTime;
            try
            {
                var pixel = UnityEngine.Object.FindAnyObjectByType<TheFog.Pixel.PixelArtCamera>();
                var src = pixel != null && pixel.isActiveAndEnabled ? pixel.Imagen : null;
                if (src == null) return false;
                var antes = RenderTexture.active;
                RenderTexture.active = src;
                var leida = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
                leida.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
                leida.Apply(false, false);
                RenderTexture.active = antes;
                var l = Lienzo.DePixeles(leida.GetPixels(), src.width, src.height);
                Lienzo.Soltar(leida);
                tex = Tratar(l);
                return true;
            }
            catch (System.Exception ex) { Debug.LogWarning("[Menú] No se pudo congelar la imagen de la pausa: " + ex.Message); return false; }
        }

        /// <summary>Sin PixelArtCamera: una foto con la cámara del jugador, por la misma paleta.</summary>
        public static IEnumerator Foto()
        {
            var cam = Camera.main;
            if (cam == null) yield break;
            yield return FotoEscena.Tomar(cam.transform.position, cam.transform.rotation, cam.fieldOfView, 0, (float)Screen.width / Mathf.Max(1, Screen.height),
                                          (l, c) => { if (l != null) { Soltar(); tex = Tratar(l); tEntra = Time.unscaledTime; } });
        }

        static Texture2D Tratar(Lienzo l)
        {
            // A la mitad: cada píxel del juego se hace más gordo, y luego se emborrona un poco.
            int w = Mathf.Max(16, l.w / 2), h = Mathf.Max(9, l.h / 2);
            var m = new Lienzo(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color c = (l.Leer(x * 2, y * 2) + l.Leer(x * 2 + 1, y * 2) + l.Leer(x * 2, y * 2 + 1) + l.Leer(x * 2 + 1, y * 2 + 1)) * 0.25f;
                    c.a = 1f;
                    m.Escribir(x, y, c);
                }
            m.Desenfocar(1);
            m.Gris(0.45f);
            m.Tono(0.85f, 0.4f, new Color(0.9f, 0.95f, 1f));
            m.Vineta(0.75f, 0.45f);
            return m.Textura("Menú · fondo de la pausa");
        }

        public static void Dibujar(float alfa)
        {
            float w = Screen.width, h = Screen.height;
            var previo = GUI.color;
            float a = Mathf.Clamp01((Time.unscaledTime - tEntra) / 0.25f);
            if (tex != null)
            {
                GUI.color = new Color(1f, 1f, 1f, alfa * a);
                GUI.DrawTexture(new Rect(0, 0, w, h), tex, ScaleMode.ScaleAndCrop, false);
                // Debajo, mientras entra, el juego parado se va apagando.
                GUI.color = new Color(0f, 0f, 0f, alfa * (1f - a) * 0.5f);
                GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            }
            else
            {
                GUI.color = new Color(0.02f, 0.022f, 0.02f, alfa * 0.78f);
                GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            }
            GUI.color = previo;
        }

        public static void Soltar()
        {
            if (tex != null) Lienzo.Soltar(tex);
            tex = null;
        }
    }
}
