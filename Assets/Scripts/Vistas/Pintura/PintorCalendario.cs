using UnityEngine;

namespace TheFog.Vistas
{
    /// <summary>
    /// Hilo vistas 2: el calendario de la caja de ahorros pintado por código, como un objeto fotografiado (guion
    /// VISTAS_E_INTERFAZ.md 2.2): la hoja de noviembre de 1987 colgada de un clavo en la pared de troncos, algo torcida, con
    /// su sombra y la luz cálida de la bombilla por la izquierda. Tres texturas:
    ///
    /// · pared: los troncos, la sombra de la hoja y la luz (320 × 180, el píxel del juego);
    /// · hoja: el papel con lo impreso (cabecera, grabado, rejilla, números; domingos y Todos los Santos en rojo), sin nada
    ///   escrito: lo de Daniel lo pone VistaFog encima con su letra, en las casillas de la rejilla de calendario.json;
    /// · luz: lo que cae encima de todo (la penumbra del lado derecho y el polvo).
    ///
    /// La hoja ocupa el encuadre como la imagen pintada que pedía el hilo vistas (16:9), así las anotaciones caen en su
    /// sitio. Si existe Resources/Retratos/calendario.png, se usa esa y esto no se pinta.
    /// Los rótulos impresos («CAJA DE AHORROS PROVINCIAL»…) los inventa este hilo: no hay ninguna entidad real.
    /// </summary>
    public static class PintorCalendario
    {
        /// <summary>Tamaño, giro (grados) y desvío de la hoja dentro del encuadre (fracción del encuadre).</summary>
        public const float Escala = 0.86f, Giro = -1.4f, DesvioX = 0.012f, DesvioY = 0.02f;

        static Texture2D pared, hoja, luz;
        static string hecho;

        public static Texture2D Pared { get { return pared; } }
        public static Texture2D Hoja { get { return hoja; } }
        public static Texture2D Luz { get { return luz; } }

        /// <summary>Pinta las tres texturas (una vez; la rejilla es la de calendario.json).</summary>
        public static void Preparar(RejillaCalendario rj)
        {
            if (rj == null) rj = new RejillaCalendario();
            string clave = rj.x + "|" + rj.y + "|" + rj.ancho + "|" + rj.alto + "|" + rj.primerHueco;
            if (hecho == clave && pared != null && hoja != null && luz != null) return;
            hecho = clave;
            Lienzo.Soltar(pared); Lienzo.Soltar(hoja); Lienzo.Soltar(luz);
            hoja = PintarHoja(rj).Textura("Vistas · calendario (hoja)");
            pared = PintarPared().Textura("Vistas · calendario (pared)");
            luz = PintarLuz().Textura("Vistas · calendario (luz)");
        }

        // ------------------------------------------------------------ La hoja

        static readonly Color cPapel = new Color(0.86f, 0.82f, 0.71f), cTinta = new Color(0.17f, 0.15f, 0.13f),
                              cRojo = new Color(0.62f, 0.17f, 0.14f), cSepia = new Color(0.34f, 0.24f, 0.16f),
                              cRejilla = new Color(0.36f, 0.31f, 0.26f);

        static readonly string[] Semana = { "LUNES", "MARTES", "MIERCOLES", "JUEVES", "VIERNES", "SABADO", "DOMINGO" };

        static Lienzo PintarHoja(RejillaCalendario rj)
        {
            const int W = 768, H = 432;
            var l = new Lienzo(W, H, cPapel);
            var azar = new System.Random(1987);

            // El papel: fibras, amarilleo hacia los cantos, motas de óxido y el canto algo más oscuro.
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float fibra = Lienzo.Fractal(x * 0.09f, y * 0.35f, 7, 3) - 0.5f;
                    float mancha = Lienzo.Fractal(x * 0.012f, y * 0.012f, 21, 3);
                    float bx = Mathf.Min(x, W - 1 - x) / (float)W, by = Mathf.Min(y, H - 1 - y) / (float)H;
                    float canto = Mathf.Clamp01(1f - Mathf.Min(bx * 9f, by * 7f));
                    Color c = cPapel;
                    c = new Color(c.r + fibra * 0.05f, c.g + fibra * 0.05f, c.b + fibra * 0.045f, 1f);
                    float amarillo = canto * 0.55f + Mathf.Clamp01((mancha - 0.55f) * 3f) * 0.35f;
                    c = Color.Lerp(c, new Color(0.74f, 0.63f, 0.45f, 1f), amarillo * 0.6f);
                    l.Escribir(x, y, c);
                }
            for (int i = 0; i < 60; i++)
            {
                float mx = (float)azar.NextDouble() * W, my = (float)azar.NextDouble() * H;
                l.Disco(mx, my, 0.6f + (float)azar.NextDouble() * 1.6f, new Color(0.52f, 0.36f, 0.22f), 0.15f + (float)azar.NextDouble() * 0.3f, 1.5f);
            }
            // Un pliegue suave en diagonal, de cuando llegó doblada en el buzón.
            for (int y = 0; y < H; y++)
            {
                float xp = W * 0.63f + (y - H * 0.5f) * 0.28f;
                for (int dx = -3; dx <= 3; dx++)
                {
                    float k = 1f - Mathf.Abs(dx) / 4f;
                    l.Multiplicar(Mathf.RoundToInt(xp) + dx, y, dx < 0 ? new Color(0.93f, 0.92f, 0.9f) : new Color(1.04f, 1.03f, 1.02f), k * 0.6f);
                }
            }

            // La tira de lata de arriba, con el agujero del clavo.
            l.Rect(0, 0, W, 9, new Color(0.47f, 0.46f, 0.43f));
            for (int x = 0; x < W; x++)
            {
                l.Poner(x, 1, new Color(0.72f, 0.71f, 0.66f), 0.7f);
                l.Poner(x, 8, new Color(0.18f, 0.17f, 0.15f), 0.6f);
                if (Lienzo.Hash(x, 3, 5) > 0.93f) l.Disco(x, 2 + Lienzo.Hash(x, 1, 3) * 6f, 1.2f, new Color(0.45f, 0.27f, 0.14f), 0.55f);
            }
            l.Disco(W * 0.5f, 5f, 3.2f, new Color(0.08f, 0.07f, 0.06f), 1f, 0.8f);
            l.Disco(W * 0.5f, 5f, 2.2f, new Color(0.30f, 0.29f, 0.27f), 1f, 0.6f);      // la cabeza del clavo
            l.Disco(W * 0.5f - 0.8f, 4.2f, 0.9f, new Color(0.75f, 0.72f, 0.64f), 0.8f, 0.6f);

            // El grabado: el valle con la iglesia y el castillete de la mina, a plumilla en sepia, enmarcado con doble filete.
            Grabado(l, Mathf.RoundToInt(W * 0.08f), Mathf.RoundToInt(H * 0.035f), Mathf.RoundToInt(W * 0.54f), Mathf.RoundToInt(H * 0.10f), azar);

            // La cabecera impresa.
            l.Texto("CAJA DE AHORROS PROVINCIAL · OFICINA DE VALDARA", W * 0.08f, H * 0.147f, 1, cTinta, 0.9f, azar, 0.25f);
            int x0 = Mathf.RoundToInt(W * rj.x), x1 = Mathf.RoundToInt(W * (rj.x + rj.ancho));
            l.Texto("NOVIEMBRE", x0, H * 0.175f, 3, cRojo, 0.95f, azar, 0.2f);
            l.Texto("1987", x1 - Lienzo.AnchoTexto("1987", 3), H * 0.175f, 3, cTinta, 0.95f, azar, 0.2f);

            // La rejilla: lunes primero; los días de la semana encima; el domingo en rojo.
            float gx = W * rj.x, gy = H * rj.y, gw = W * rj.ancho, gh = H * rj.alto;
            float cw = gw / rj.columnas, ch = gh / rj.filas;
            for (int c = 0; c < rj.columnas && c < Semana.Length; c++)
            {
                string d = Semana[c];
                float tx = gx + c * cw + (cw - Lienzo.AnchoTexto(d, 1)) * 0.5f;
                l.Texto(d, tx, gy - 11f, 1, c == 6 ? cRojo : cTinta, 0.85f, azar, 0.25f);
            }
            for (int f = 0; f <= rj.filas; f++) l.Rect(gx, gy + f * ch, gw, f == 0 || f == rj.filas ? 2 : 1, cRejilla, 0.8f);
            for (int c = 0; c <= rj.columnas; c++) l.Rect(gx + c * cw, gy, c == 0 || c == rj.columnas ? 2 : 1, gh, cRejilla, 0.8f);
            for (int dia = 1; dia <= 30; dia++)
            {
                int i = rj.primerHueco + dia - 1;
                int col = i % rj.columnas, fila = i / rj.columnas;
                bool rojo = col == 6 || dia == 1;              // domingos y Todos los Santos
                string n = dia.ToString();
                l.Texto(n, gx + col * cw + 4f, gy + fila * ch + 3f, 2, rojo ? cRojo : cTinta, 0.92f, azar, 0.18f);
            }
            // Las casillas vacías del principio y del final, con una trama finísima (como el papel sin imprimir no queda).
            int ultimo = rj.primerHueco + 30;
            for (int i = 0; i < rj.columnas * rj.filas; i++)
            {
                if (i >= rj.primerHueco && i < ultimo) continue;
                int col = i % rj.columnas, fila = i / rj.columnas;
                float cx = gx + col * cw, cy = gy + fila * ch;
                for (float t = 4; t < cw + ch; t += 5)
                    l.Linea(cx + Mathf.Max(0, t - ch), cy + Mathf.Min(t, ch) - 1, cx + Mathf.Min(t, cw) - 1, cy + Mathf.Max(0, t - cw), cRejilla, 0.12f, 1f);
            }
            // Pie impreso, chiquito: las fiestas del mes.
            l.Texto("1 TODOS LOS SANTOS   ·   11 SAN MARTIN", W * 0.08f, H * 0.955f, 1, cTinta, 0.55f, azar, 0.3f);

            // La luz de la bombilla, por la izquierda; el papel se curva un poco abajo (sombra en el borde inferior).
            l.LuzLateral(new Color(1f, 0.9f, 0.72f), 0.55f, true, 0.18f);
            for (int y = H - 18; y < H; y++)
                for (int x = 0; x < W; x++) l.Multiplicar(x, y, new Color(0.82f, 0.8f, 0.78f), (y - (H - 18)) / 18f * 0.7f);
            l.Grano(azar, 0.035f);
            return l;
        }

        /// <summary>El grabado de la cabecera: monte, iglesia y castillete, con sombreado de rayas (a plumilla).</summary>
        static void Grabado(Lienzo l, int x, int y, int w, int h, System.Random azar)
        {
            Color fondo = new Color(0.88f, 0.84f, 0.73f);
            l.Rect(x, y, w, h, fondo, 0.5f);
            // El cielo: rayas horizontales finas, más juntas arriba.
            for (int yy = 0; yy < h * 0.55f; yy += (yy < h * 0.25f ? 2 : 3)) l.Rect(x + 2, y + yy, w - 4, 1, cSepia, 0.22f);
            // Dos sierras: la del fondo más clara.
            for (int capa = 0; capa < 2; capa++)
            {
                float alturaBase = capa == 0 ? 0.42f : 0.62f;
                float amp = capa == 0 ? 0.28f : 0.22f;
                for (int xx = 0; xx < w; xx++)
                {
                    float n = Lienzo.Fractal(xx * 0.025f, capa * 9.1f, 40 + capa, 4);
                    int cresta = Mathf.RoundToInt(h * (alturaBase - (n - 0.5f) * 2f * amp));
                    for (int yy = Mathf.Max(0, cresta); yy < h; yy++)
                    {
                        bool raya = capa == 0 ? (yy % 3 == 0) : ((xx + yy) % 3 == 0 || yy % 2 == 0);
                        float a = capa == 0 ? 0.32f : 0.55f;
                        if (yy == cresta) a = 0.95f;
                        else if (!raya) a = 0.03f;
                        l.Poner(x + xx, y + yy, cSepia, a);
                    }
                }
            }
            // La iglesia con su espadaña, a la izquierda, y el castillete de la mina en el cerro de la derecha.
            int ix = x + Mathf.RoundToInt(w * 0.24f), base0 = y + Mathf.RoundToInt(h * 0.74f);
            l.Rect(ix, base0 - 9, 16, 9, cSepia, 0.85f);
            l.Rect(ix + 11, base0 - 19, 6, 19, cSepia, 0.9f);
            l.Rect(ix + 12, base0 - 16, 4, 3, fondo, 0.9f);              // el hueco de la campana
            l.Linea(ix + 14, base0 - 23, ix + 14, base0 - 19, cSepia, 0.9f, 1f);
            l.Linea(ix + 12.5f, base0 - 21.5f, ix + 15.5f, base0 - 21.5f, cSepia, 0.9f, 1f);
            for (int k = 0; k < 4; k++) l.Rect(ix - 14 + k * 5, base0 - 5 - (k % 2), 4, 5, cSepia, 0.7f);   // casas
            int mx = x + Mathf.RoundToInt(w * 0.72f), mb = y + Mathf.RoundToInt(h * 0.56f);
            l.Linea(mx - 6, mb, mx, mb - 20, cSepia, 0.9f, 1f);
            l.Linea(mx + 6, mb, mx, mb - 20, cSepia, 0.9f, 1f);
            l.Linea(mx - 4, mb - 7, mx + 4, mb - 7, cSepia, 0.9f, 1f);
            l.Linea(mx - 2, mb - 14, mx + 2, mb - 14, cSepia, 0.9f, 1f);
            l.Anillo(mx, mb - 21, 2.5f, 1f, cSepia, 0.95f);              // la rueda de la polea
            l.Rect(mx + 5, mb - 4, 9, 4, cSepia, 0.8f);
            // Doble filete.
            l.Marco(x - 3, y - 3, w + 6, h + 6, cSepia, 0.8f);
            l.Marco(x - 1, y - 1, w + 2, h + 2, cSepia, 0.6f);
        }

        // ------------------------------------------------------------ La pared

        static Lienzo PintarPared()
        {
            const int W = 320, H = 180;
            var l = new Lienzo(W, H, new Color(0.2f, 0.14f, 0.09f));
            var azar = new System.Random(11);
            const float alto = 27f;
            float desfase = 6f;
            for (int y = 0; y < H; y++)
            {
                float v = ((y + desfase) % alto) / alto;                 // 0–1 dentro del tronco
                float redondo = Mathf.Sin(v * Mathf.PI);                 // luz arriba-centro del tronco
                int tronco = Mathf.FloorToInt((y + desfase) / alto);
                for (int x = 0; x < W; x++)
                {
                    float veta = Lienzo.Fractal(x * 0.03f, y * 0.6f + tronco * 13f, 70 + tronco, 3);
                    float nudo = Lienzo.Ruido(x * 0.05f, tronco * 3.3f, 90);
                    Color c = Color.Lerp(new Color(0.16f, 0.105f, 0.065f), new Color(0.42f, 0.30f, 0.19f), redondo * 0.85f + (veta - 0.5f) * 0.35f);
                    if (nudo > 0.86f) c *= 0.75f;
                    if (v < 0.08f || v > 0.94f) c = Color.Lerp(c, new Color(0.08f, 0.07f, 0.06f), 0.75f);   // la juntura de barro
                    c.a = 1f;
                    l.Escribir(x, y, c);
                }
            }
            // La sombra de la hoja: el mismo rectángulo, girado, corrido abajo a la derecha y desenfocado.
            var sombra = new Lienzo(W, H, new Color(0, 0, 0, 0));
            float hw = W * Escala * 0.5f, hh = H * Escala * 0.5f;
            float cx = W * (0.5f + DesvioX) + 4f, cy = H * (0.5f + DesvioY) + 5f;
            float ang = Giro * Mathf.Deg2Rad, co = Mathf.Cos(ang), si = Mathf.Sin(ang);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = x - cx, dy = y - cy;
                    float rx = dx * co + dy * si, ry = -dx * si + dy * co;
                    if (Mathf.Abs(rx) <= hw && Mathf.Abs(ry) <= hh) sombra.Escribir(x, y, new Color(0, 0, 0, 1));
                }
            sombra.Desenfocar(3);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float a = sombra.Leer(x, y).a;
                    if (a > 0f) l.Multiplicar(x, y, new Color(0.25f, 0.22f, 0.2f), a * 0.85f);
                }
            l.LuzLateral(new Color(1f, 0.82f, 0.55f), 0.9f, true, 0.55f);
            l.Vineta(0.6f, 0.55f);
            l.Grano(azar, 0.04f);
            return l;
        }

        // ------------------------------------------------------------ La luz de encima

        static Lienzo PintarLuz()
        {
            const int W = 160, H = 90;
            var l = new Lienzo(W, H);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float t = x / (float)(W - 1);
                    float sombra = Mathf.Clamp01((t - 0.45f) / 0.55f);
                    float calida = Mathf.Clamp01(1f - t * 2.4f) * Mathf.Clamp01(1f - Mathf.Abs(y / (float)H - 0.4f) * 1.6f);
                    if (sombra > 0f) l.Poner(x, y, new Color(0.03f, 0.02f, 0.015f), sombra * sombra * 0.42f);
                    if (calida > 0f) l.Poner(x, y, new Color(1f, 0.78f, 0.45f), calida * 0.07f);
                }
            return l;
        }
    }
}
