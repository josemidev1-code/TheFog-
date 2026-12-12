using UnityEngine;

namespace TheFog.Vistas
{
    /// <summary>
    /// Hilo vistas 2: el bidón del generador pintado por código (VISTAS_E_INTERFAZ.md 2.4) mientras no haya imágenes
    /// bidon_* en Resources/Retratos/: la boca del bidón vista desde arriba, a la luz de la linterna, con la gasolina dentro
    /// a la altura real (recurso del motor) y la varilla de madera mojada hasta donde llega. 320 × 180, el píxel del juego.
    /// </summary>
    public static class PintorBidon
    {
        /// <summary>nivel de 0 (vacío) a 1 (lleno). noche = luz de linterna; de día, luz gris de fuera.</summary>
        public static Texture2D Pintar(float nivel, bool noche)
        {
            const int W = 320, H = 180;
            nivel = Mathf.Clamp01(nivel);
            var l = new Lienzo(W, H, new Color(0.06f, 0.06f, 0.05f));
            var azar = new System.Random(41);

            // La tapa del bidón: chapa pintada de rojo, comida por el óxido, con los aros de refuerzo.
            float cx = W * 0.47f, cy = H * 0.52f;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x - cx) / (W * 0.62f), dy = (y - cy) / (H * 0.9f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float oxido = Lienzo.Fractal(x * 0.05f, y * 0.05f, 13, 4);
                    Color pintura = new Color(0.42f, 0.11f, 0.08f), herrumbre = new Color(0.33f, 0.2f, 0.11f);
                    Color c = Color.Lerp(pintura, herrumbre, Mathf.Clamp01((oxido - 0.45f) * 2.5f));
                    float aro = Mathf.Abs(Mathf.Sin(d * 22f));
                    c *= 0.75f + aro * 0.3f;
                    c.a = 1f;
                    l.Escribir(x, y, c);
                }
            // La boca: un aro de chapa más clara, el hueco oscuro y, dentro, la gasolina a su altura.
            float bx = cx, by = cy, rx = 46f, ry = 30f;
            l.Elipse(bx, by, rx + 7, ry + 5, new Color(0.25f, 0.24f, 0.22f), 1f, 1f);
            l.Elipse(bx, by - 1, rx + 5, ry + 3, new Color(0.5f, 0.49f, 0.45f), 0.8f, 1f);
            l.Elipse(bx, by, rx, ry, new Color(0.02f, 0.02f, 0.02f), 1f, 1f);
            if (nivel > 0.02f)
            {
                // Cuanto menos queda, más hondo y más pequeño se ve el espejo de gasolina.
                float hondo = 1f - nivel;
                float lrx = rx * (0.92f - hondo * 0.35f), lry = ry * (0.9f - hondo * 0.35f);
                float ly = by + hondo * 9f;
                l.Elipse(bx, ly, lrx, lry, new Color(0.12f, 0.1f, 0.05f), 1f, 1.5f);
                // Irisado de gasolina y el reflejo de la luz.
                for (int i = 0; i < 3; i++)
                    l.Anillo(bx - 6 + i * 4, ly - 2 + i, lrx * (0.35f + i * 0.15f), 1f, i == 1 ? new Color(0.3f, 0.35f, 0.5f) : new Color(0.45f, 0.38f, 0.2f), 0.18f);
                l.Elipse(bx - lrx * 0.3f, ly - lry * 0.35f, lrx * 0.25f, lry * 0.12f, noche ? new Color(1f, 0.9f, 0.6f) : new Color(0.75f, 0.78f, 0.8f), 0.55f, 2f);
            }
            else
            {
                // Vacío: el fondo de chapa, con un charco que no llega a nada.
                l.Elipse(bx + 4, by + 10, rx * 0.35f, ry * 0.18f, new Color(0.1f, 0.09f, 0.06f), 0.8f, 1.5f);
            }

            // La varilla de madera, apoyada en la boca, mojada (más oscura y con brillo) hasta la marca del nivel.
            float x0 = bx + 16, y0 = by - 6, x1 = W * 0.9f, y1 = H * 0.06f;
            l.Linea(x0 + 2, y0 + 3, x1 + 2, y1 + 3, Color.black, 0.45f, 6f);          // su sombra
            l.Linea(x0, y0, x1, y1, new Color(0.62f, 0.5f, 0.33f), 1f, 5f);
            float mojado = 0.12f + nivel * 0.55f;
            float xm = Mathf.Lerp(x0, x1, mojado), ym = Mathf.Lerp(y0, y1, mojado);
            if (nivel > 0.02f)
            {
                l.Linea(x0, y0, xm, ym, new Color(0.3f, 0.22f, 0.13f), 1f, 5f);
                l.Linea(x0 - 1, y0 - 1.5f, xm - 1, ym - 1.5f, new Color(0.75f, 0.7f, 0.55f), 0.35f, 1f);
                for (int i = 0; i < 3; i++) l.Disco(x0 + 3 + i * 2, y0 + 6 + i * 5, 1.2f, new Color(0.2f, 0.16f, 0.08f), 0.8f);   // gotas
            }
            // Muescas de la varilla, a navaja.
            for (int i = 1; i <= 4; i++)
            {
                float t = 0.12f + i * 0.1375f;
                float mx = Mathf.Lerp(x0, x1, t), my = Mathf.Lerp(y0, y1, t);
                l.Linea(mx - 2, my - 2, mx + 2, my + 2, new Color(0.15f, 0.1f, 0.06f), 0.85f, 1f);
            }

            // La luz: linterna (círculo cálido) de noche, gris de fuera de día.
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x - bx) / (W * 0.45f), dy = (y - by) / (H * 0.55f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (noche)
                    {
                        float luz = Mathf.Clamp01(1.15f - d);
                        l.Multiplicar(x, y, Color.Lerp(new Color(0.08f, 0.08f, 0.1f), new Color(1.2f, 1.05f, 0.8f), luz), 1f);
                    }
                    else l.Multiplicar(x, y, new Color(0.85f, 0.88f, 0.92f), 1f);
                }
            l.Vineta(noche ? 0.8f : 0.5f, 0.55f);
            l.Grano(azar, 0.05f);
            return l.Textura("Vistas · bidón");
        }
    }
}
