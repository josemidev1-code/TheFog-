using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Vistas
{
    /// <summary>
    /// Hilo vistas 2: la tele del cuartel pintada por código (guion VISTAS_E_INTERFAZ.md 2.3), mientras no haya imágenes
    /// pintadas (tele_* en Resources/Retratos/). Un televisor de tubo de los de 1987: el mueble de chapa imitación madera,
    /// la pantalla abombada a la izquierda y, a la derecha, la ruleta, el botón y la rejilla del altavoz.
    ///
    /// Lo que sale en la pantalla (200 × 150, 4:3) se pinta según el programa: la carta de ajuste (barras, círculo y
    /// rejilla, sin copiar ninguna carta real ni llevar logotipos), la nieve (cuatro fotogramas que se turnan), el
    /// telediario (plató, locutor sin cara reconocible y una ventanilla con el monte y el castillete), el concurso, los
    /// dibujos, el curso de inglés, los deportes y, a partir de una foto de la escena, el documental, la película en
    /// blanco y negro y la tele apagada, que solo devuelve la cocina. Los rótulos con texto (la noticia, el canal) los pone
    /// VistaFog encima con la letra del juego.
    /// </summary>
    public static class PintorTele
    {
        public const int W = 200, H = 150;

        /// <summary>Dónde cae la pantalla dentro del encuadre del mueble (fracciones del encuadre 16:9).</summary>
        public static readonly Rect Pantalla = new Rect(0.07f, 0.1f, 0.6f, 0.8f);

        static Texture2D mueble, mascara;
        static Texture2D[] nieve;
        static readonly Dictionary<string, Texture2D> hechas = new Dictionary<string, Texture2D>();

        // ------------------------------------------------------------ El aparato

        /// <summary>El mueble con el hueco de la pantalla (transparente), a 320 × 180.</summary>
        public static Texture2D Mueble
        {
            get
            {
                if (mueble != null) return mueble;
                const int MW = 320, MH = 180;
                var l = new Lienzo(MW, MH, new Color(0.13f, 0.09f, 0.06f));
                var azar = new System.Random(27);
                // Chapa imitación nogal: vetas largas horizontales.
                for (int y = 0; y < MH; y++)
                    for (int x = 0; x < MW; x++)
                    {
                        float veta = Lienzo.Fractal(x * 0.012f, y * 0.22f, 33, 4);
                        Color c = Color.Lerp(new Color(0.12f, 0.075f, 0.045f), new Color(0.32f, 0.2f, 0.11f), veta);
                        c.a = 1f;
                        l.Escribir(x, y, c);
                    }
                Rect p = Pixeles(Pantalla, MW, MH);
                // El marco de plástico gris oscuro alrededor del tubo, con bisel.
                Rect marco = new Rect(p.x - 7, p.y - 7, p.width + 14, p.height + 14);
                RectRedondo(l, marco, 10f, new Color(0.11f, 0.11f, 0.105f), 1f);
                RectRedondo(l, new Rect(marco.x + 1, marco.y + 1, marco.width - 2, 2), 1f, new Color(0.3f, 0.3f, 0.28f), 0.7f);
                // El panel de la derecha: ruleta, botón, piloto y rejilla.
                float px0 = marco.xMax + 10, pw = MW - px0 - 12;
                RectRedondo(l, new Rect(px0, marco.y, pw, marco.height), 4f, new Color(0.17f, 0.165f, 0.155f), 1f);
                float kx = px0 + pw * 0.5f;
                Mando(l, kx, marco.y + 26, 13f);
                Mando(l, kx, marco.y + 62, 9f);
                l.Disco(kx - 14, marco.y + 84, 1.6f, new Color(0.65f, 0.12f, 0.08f), 0.9f);        // el piloto (apagado)
                for (int i = 0; i < 9; i++) l.Rect(px0 + 8, marco.y + 96 + i * 5, pw - 16, 2, new Color(0.05f, 0.05f, 0.05f), 0.9f);
                l.Rect(px0 + 10, marco.yMax - 12, pw - 20, 6, new Color(0.42f, 0.41f, 0.38f), 0.85f);    // la chapita sin marca
                // El hueco: transparente con las esquinas redondeadas del tubo.
                Hueco(l, p, 9f);
                l.LuzLateral(new Color(1f, 0.85f, 0.6f), 0.6f, true, 0.4f);
                l.Grano(azar, 0.03f);
                mueble = l.Textura("Vistas · tele (mueble)");
                return mueble;
            }
        }

        /// <summary>Lo que va encima de la pantalla: esquinas negras del tubo, viñeta, el brillo del cristal y un reflejo frío.</summary>
        public static Texture2D Mascara
        {
            get
            {
                if (mascara != null) return mascara;
                const int MW = 200, MH = 150;
                var l = new Lienzo(MW, MH);
                for (int y = 0; y < MH; y++)
                    for (int x = 0; x < MW; x++)
                    {
                        float nx = (x + 0.5f) / MW * 2f - 1f, ny = (y + 0.5f) / MH * 2f - 1f;
                        // Rectángulo de esquinas muy redondas (superelipse): fuera, negro.
                        float d = Mathf.Pow(Mathf.Pow(Mathf.Abs(nx), 5f) + Mathf.Pow(Mathf.Abs(ny), 5f), 1f / 5f);
                        float fuera = Mathf.Clamp01((d - 0.97f) / 0.03f);
                        float vin = Mathf.Clamp01((d - 0.55f) / 0.45f);
                        Color c = new Color(0f, 0f, 0f, Mathf.Max(fuera, vin * vin * 0.75f));
                        // El brillo del cristal abombado, arriba a la izquierda, y el reflejo de la bombilla.
                        float bx = nx + 0.45f, by = ny + 0.55f;
                        float brillo = Mathf.Clamp01(1f - Mathf.Sqrt(bx * bx * 1.6f + by * by * 5f)) * (1f - fuera);
                        if (brillo > 0f) c = Mezcla(c, new Color(0.85f, 0.88f, 0.9f, brillo * 0.16f));
                        l.Escribir(x, y, c);
                    }
                mascara = l.Textura("Vistas · tele (cristal)");
                return mascara;
            }
        }

        /// <summary>Un fotograma de nieve (los cuatro se turnan a unos 15 por segundo).</summary>
        public static Texture2D Nieve(float t)
        {
            if (nieve == null)
            {
                nieve = new Texture2D[4];
                for (int f = 0; f < nieve.Length; f++)
                {
                    var l = new Lienzo(W, H, Color.black);
                    var r = new System.Random(500 + f);
                    for (int y = 0; y < H; y++)
                    {
                        float banda = r.NextDouble() < 0.04 ? 0.55f : 1f;            // alguna raya más oscura
                        float antes = 0.5f;
                        for (int x = 0; x < W; x++)
                        {
                            float v = (float)r.NextDouble();
                            v = Mathf.Lerp(v, antes, 0.45f);                          // el ruido se arrastra en horizontal
                            antes = v;
                            float g = Mathf.Pow(v, 1.4f) * banda;
                            l.Escribir(x, y, new Color(g * 0.95f, g, g * 1.02f, 1f));
                        }
                    }
                    nieve[f] = l.Textura("Vistas · tele (nieve " + f + ")");
                }
            }
            int i = Mathf.Abs(Mathf.FloorToInt(t * 15f)) % nieve.Length;
            return nieve[i];
        }

        // ------------------------------------------------------------ Los programas

        /// <summary>La imagen de un programa por su id de imagen (tele_carta, tele_primera_telediario…). null = no se sabe pintar.</summary>
        public static Texture2D Programa(string id, string cabecera = null)
        {
            if (string.IsNullOrEmpty(id)) return null;
            string clave = id + "|" + cabecera;
            Texture2D t;
            if (hechas.TryGetValue(clave, out t) && t != null) return t;
            Lienzo l = null;
            if (id.StartsWith("tele_carta")) l = Carta(2);
            else if (id.StartsWith("tele_fin")) l = Fin(cabecera);
            else if (id.StartsWith("tele_primera_telediario")) l = Telediario(false, cabecera);
            else if (id.StartsWith("tele_primera_noche")) l = Telediario(true, cabecera);
            else if (id.StartsWith("tele_primera_deportes")) l = Deportes();
            else if (id.StartsWith("tele_primera_concurso")) l = Concurso();
            else if (id.StartsWith("tele_primera_dibujos")) l = Dibujos();
            else if (id.StartsWith("tele_segunda_ingles")) l = Ingles();
            if (l == null) return null;
            Tubo(l);
            t = l.Textura("Vistas · " + id);
            hechas[clave] = t;
            return t;
        }

        /// <summary>¿Este programa se hace con una foto de la escena? (documental, película, tele apagada).</summary>
        public static bool EsDeFoto(string id)
        {
            return !string.IsNullOrEmpty(id) && (id.StartsWith("tele_segunda_documental") || id.StartsWith("tele_segunda_pelicula") || id.StartsWith("tele_apagada"));
        }

        /// <summary>¿Es la nieve? (se anima en VistaFog).</summary>
        public static bool EsNieve(string id) { return !string.IsNullOrEmpty(id) && id.StartsWith("tele_nieve"); }

        static Lienzo Carta(int canal)
        {
            var l = new Lienzo(W, H, new Color(0.46f, 0.46f, 0.45f));
            // La rejilla blanca de fondo.
            for (int x = 4; x < W; x += 13) l.Rect(x, 0, 1, H, Color.white, 0.85f);
            for (int y = 3; y < H; y += 13) l.Rect(0, y, W, 1, Color.white, 0.85f);
            // Las almenas del borde.
            for (int x = 0; x < W; x += 8) { l.Rect(x, 0, 4, 3, Color.black); l.Rect(x + 4, H - 3, 4, 3, Color.black); }
            for (int y = 0; y < H; y += 8) { l.Rect(0, y, 3, 4, Color.black); l.Rect(W - 3, y + 4, 3, 4, Color.black); }
            float cx = W * 0.5f, cy = H * 0.5f, r = 58f;
            Color[] barras = { new Color(0.75f, 0.75f, 0.75f), new Color(0.75f, 0.75f, 0f), new Color(0f, 0.75f, 0.75f), new Color(0f, 0.75f, 0f),
                               new Color(0.75f, 0f, 0.75f), new Color(0.75f, 0f, 0f), new Color(0f, 0f, 0.75f), new Color(0.05f, 0.05f, 0.05f) };
            for (int y = Mathf.FloorToInt(cy - r); y <= Mathf.CeilToInt(cy + r); y++)
                for (int x = Mathf.FloorToInt(cx - r); x <= Mathf.CeilToInt(cx + r); x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    if (dx * dx + dy * dy > r * r) continue;
                    float v = (dy + r) / (2f * r);                       // 0 arriba, 1 abajo
                    float u = (dx + r) / (2f * r);
                    Color c;
                    if (v < 0.16f) c = (Mathf.FloorToInt(u * 10f) % 2 == 0) ? Color.white : Color.black;
                    else if (v < 0.24f) c = new Color(0.1f, 0.1f, 0.1f);
                    else if (v < 0.56f) c = barras[Mathf.Clamp(Mathf.FloorToInt(u * 8f), 0, 7)];
                    else if (v < 0.70f) { float g = Mathf.Floor(u * 6f) / 5f; c = new Color(g, g, g); }
                    else if (v < 0.84f)
                    {
                        float f = 2f + Mathf.Floor(u * 5f) * 1.6f;               // rayas cada vez más finas
                        c = Mathf.Sin(u * 2f * r * Mathf.PI / Mathf.Max(1.2f, 7f - f)) > 0f ? Color.white : Color.black;
                    }
                    else c = u < 0.5f ? Color.black : Color.white;
                    c.a = 1f;
                    l.Escribir(x, y, c);
                }
            l.Anillo(cx, cy, r, 1.6f, Color.white, 0.95f);
            l.Rect(cx - r, cy, 2 * r, 1, Color.white, 0.6f);
            l.Rect(cx, cy - r, 1, 2 * r, Color.white, 0.6f);
            // La cajita negra con el número del canal.
            string n = "· " + canal + " ·";
            int an = Lienzo.AnchoTexto(n, 1);
            l.Rect(cx - an * 0.5f - 4, cy - r * 0.6f - 2, an + 8, 11, Color.black);
            l.Texto(n, cx - an * 0.5f, cy - r * 0.6f, 1, Color.white);
            return l;
        }

        static Lienzo Fin(string texto)
        {
            var l = Carta(1);
            if (!string.IsNullOrEmpty(texto))
            {
                int an = Lienzo.AnchoTexto(texto, 1);
                l.Rect(0, H - 26, W, 14, new Color(0.02f, 0.03f, 0.08f), 0.92f);
                l.Texto(texto, (W - an) * 0.5f, H - 22, 1, new Color(0.92f, 0.9f, 0.84f));
            }
            return l;
        }

        static Lienzo Telediario(bool noche, string cabecera)
        {
            var l = new Lienzo(W, H, Color.black);
            // El fondo del plató: azul de cromo, con un globo de líneas sin mapa.
            l.DegradadoV(0, H * 0.75f, noche ? new Color(0.05f, 0.09f, 0.2f) : new Color(0.12f, 0.2f, 0.34f), noche ? new Color(0.02f, 0.04f, 0.1f) : new Color(0.06f, 0.1f, 0.2f));
            for (int i = 0; i < 6; i++) l.Anillo(W * 0.3f, H * 0.42f, 18 + i * 9, 1f, new Color(0.4f, 0.55f, 0.75f), 0.13f);
            for (int i = -3; i <= 3; i++) l.Linea(W * 0.3f + i * 12, H * 0.42f - 60, W * 0.3f + i * 12 * 0.6f, H * 0.42f + 60, new Color(0.4f, 0.55f, 0.75f), 0.08f);
            // La mesa.
            l.Rect(0, H * 0.74f, W, H * 0.26f, new Color(0.24f, 0.17f, 0.12f));
            l.Rect(0, H * 0.74f, W, 2, new Color(0.55f, 0.45f, 0.35f), 0.8f);
            // El locutor: chaqueta, camisa, corbata, la cara sin rasgos (a esta resolución, dos sombras por ojos).
            float lx = W * 0.32f, ly = H * 0.40f;
            l.Elipse(lx, H * 0.80f, 34, 26, new Color(0.13f, 0.14f, 0.18f));                 // hombros
            l.Linea(lx - 5, H * 0.58f, lx, H * 0.76f, new Color(0.85f, 0.85f, 0.82f), 1f, 4f);
            l.Linea(lx + 5, H * 0.58f, lx, H * 0.76f, new Color(0.85f, 0.85f, 0.82f), 1f, 4f);
            l.Linea(lx, H * 0.6f, lx, H * 0.74f, new Color(0.45f, 0.12f, 0.12f), 1f, 2.5f);
            l.Rect(lx - 4, ly + 10, 8, 9, new Color(0.62f, 0.46f, 0.38f));                    // cuello
            l.Elipse(lx, ly, 10, 13, new Color(0.72f, 0.55f, 0.45f));
            l.Elipse(lx, ly - 8, 11, 7, new Color(0.12f, 0.09f, 0.07f));                     // pelo
            l.Disco(lx - 4, ly - 1, 1.2f, new Color(0.3f, 0.2f, 0.17f), 0.8f);
            l.Disco(lx + 4, ly - 1, 1.2f, new Color(0.3f, 0.2f, 0.17f), 0.8f);
            l.Rect(lx - 4, ly + 6, 8, 1, new Color(0.45f, 0.3f, 0.26f), 0.6f);
            l.Rect(lx - 18, H * 0.76f, 20, 3, new Color(0.9f, 0.88f, 0.82f), 0.85f);          // los papeles
            // La ventanilla de la noticia: el monte y el castillete de la mina, en grises de archivo.
            Rect v = new Rect(W * 0.58f, H * 0.16f, W * 0.34f, H * 0.36f);
            l.Rect(v.x - 1, v.y - 1, v.width + 2, v.height + 2, new Color(0.8f, 0.8f, 0.78f));
            l.Rect(v.x, v.y, v.width, v.height, new Color(0.55f, 0.56f, 0.55f));
            for (int x = 0; x < v.width; x++)
            {
                float n = Lienzo.Fractal(x * 0.06f, 3f, 61, 3);
                int cresta = Mathf.RoundToInt(v.height * (0.45f - (n - 0.5f) * 0.6f));
                for (int y = cresta; y < v.height; y++) l.Poner(Mathf.RoundToInt(v.x) + x, Mathf.RoundToInt(v.y) + y, new Color(0.22f, 0.23f, 0.22f), 0.9f);
            }
            float mx = v.x + v.width * 0.62f, mb = v.y + v.height * 0.62f;
            l.Linea(mx - 6, mb, mx, mb - 18, new Color(0.08f, 0.08f, 0.08f), 1f, 1.5f);
            l.Linea(mx + 6, mb, mx, mb - 18, new Color(0.08f, 0.08f, 0.08f), 1f, 1.5f);
            l.Anillo(mx, mb - 19, 2.5f, 1.2f, new Color(0.08f, 0.08f, 0.08f));
            // La mosca del programa (texto de datos, si lo hay), arriba a la izquierda.
            if (!string.IsNullOrEmpty(cabecera))
            {
                int an = Mathf.Min(W - 8, Lienzo.AnchoTexto(cabecera, 1));
                l.Rect(4, 5, an + 6, 11, new Color(0.7f, 0.12f, 0.1f), 0.9f);
                l.Texto(cabecera, 7, 7, 1, new Color(0.96f, 0.94f, 0.9f));
            }
            else l.Rect(4, 5, 26, 9, new Color(0.7f, 0.12f, 0.1f), 0.9f);
            return l;
        }

        static Lienzo Concurso()
        {
            var l = new Lienzo(W, H, Color.black);
            l.DegradadoV(0, H, new Color(0.25f, 0.08f, 0.3f), new Color(0.06f, 0.02f, 0.1f));
            for (int i = 0; i < 22; i++)
            {
                float a = Mathf.PI * (0.08f + 0.84f * i / 21f);
                l.Disco(W * 0.5f - Mathf.Cos(a) * 86f, H * 0.62f - Mathf.Sin(a) * 58f, 1.8f, new Color(1f, 0.85f, 0.4f), i % 3 == 0 ? 0.5f : 1f);
            }
            l.Rect(W * 0.33f, H * 0.3f, W * 0.34f, H * 0.2f, new Color(0.03f, 0.03f, 0.03f));
            l.Texto("0250", W * 0.5f - Lienzo.AnchoTexto("0250", 2) * 0.5f, H * 0.34f, 2, new Color(1f, 0.6f, 0.15f));
            foreach (float px in new[] { 0.2f, 0.8f })
            {
                l.Rect(W * px - 16, H * 0.68f, 32, H * 0.32f, new Color(0.55f, 0.5f, 0.6f));
                l.Rect(W * px - 16, H * 0.68f, 32, 3, new Color(0.9f, 0.85f, 0.95f), 0.8f);
                l.Elipse(W * px, H * 0.58f, 6, 7, new Color(0.65f, 0.5f, 0.42f));
                l.Elipse(W * px, H * 0.66f, 12, 6, new Color(0.25f, 0.25f, 0.35f));
            }
            l.Rect(0, H * 0.9f, W, H * 0.1f, new Color(0.15f, 0.12f, 0.2f));
            return l;
        }

        static Lienzo Dibujos()
        {
            var l = new Lienzo(W, H, Color.black);
            l.DegradadoV(0, H * 0.65f, new Color(0.35f, 0.7f, 0.9f), new Color(0.6f, 0.85f, 0.95f));
            Color negro = new Color(0.05f, 0.05f, 0.05f);
            l.Disco(W * 0.82f, H * 0.2f, 15, negro); l.Disco(W * 0.82f, H * 0.2f, 13, new Color(1f, 0.85f, 0.2f));
            for (int x = 0; x < W; x++)
            {
                int c1 = Mathf.RoundToInt(H * 0.62f + Mathf.Sin(x * 0.035f) * 10f);
                int c2 = Mathf.RoundToInt(H * 0.75f + Mathf.Sin(x * 0.05f + 2f) * 7f);
                for (int y = c1; y < H; y++) l.Escribir(x, y, y <= c1 + 1 ? negro : new Color(0.3f, 0.7f, 0.25f));
                for (int y = c2; y < H; y++) l.Escribir(x, y, y <= c2 + 1 ? negro : new Color(0.45f, 0.8f, 0.3f));
            }
            // Un árbol redondo y un bicho redondo sin nadie reconocible: dos ojos y dos orejas.
            l.Rect(W * 0.2f - 3, H * 0.45f, 6, 30, negro); l.Rect(W * 0.2f - 2, H * 0.45f, 4, 30, new Color(0.5f, 0.3f, 0.15f));
            l.Disco(W * 0.2f, H * 0.38f, 19, negro); l.Disco(W * 0.2f, H * 0.38f, 17, new Color(0.2f, 0.55f, 0.2f));
            float bx = W * 0.55f, by = H * 0.68f;
            l.Disco(bx - 9, by - 15, 6, negro); l.Disco(bx + 9, by - 15, 6, negro);
            l.Disco(bx - 9, by - 15, 4.5f, new Color(0.95f, 0.45f, 0.3f)); l.Disco(bx + 9, by - 15, 4.5f, new Color(0.95f, 0.45f, 0.3f));
            l.Disco(bx, by, 16, negro); l.Disco(bx, by, 14.5f, new Color(0.95f, 0.45f, 0.3f));
            l.Disco(bx - 5, by - 3, 3, Color.white); l.Disco(bx + 5, by - 3, 3, Color.white);
            l.Disco(bx - 4, by - 3, 1.5f, negro); l.Disco(bx + 6, by - 3, 1.5f, negro);
            return l;
        }

        static Lienzo Ingles()
        {
            var l = new Lienzo(W, H, new Color(0.12f, 0.22f, 0.17f));
            var r = new System.Random(12);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++) l.Multiplicar(x, y, Color.white * (0.85f + Lienzo.Fractal(x * 0.05f, y * 0.05f, 4, 3) * 0.3f), 1f);
            Color tiza = new Color(0.88f, 0.9f, 0.86f);
            // Renglones de tiza que no se leen: el curso va por la lección doce.
            for (int fila = 0; fila < 5; fila++)
            {
                float y = 22 + fila * 17, x = 14;
                while (x < W * 0.62f)
                {
                    float largo = 6 + (float)r.NextDouble() * 18;
                    for (float t = 0; t < largo; t += 1f) l.Poner(Mathf.RoundToInt(x + t), Mathf.RoundToInt(y + Mathf.Sin((x + t) * 0.9f) * 2f), tiza, 0.55f + (float)r.NextDouble() * 0.3f);
                    x += largo + 5;
                }
            }
            l.Texto("12", W * 0.08f, 6, 2, tiza, 0.8f, r, 0.4f);
            // El profesor, de espaldas a la pizarra, a la derecha.
            float px = W * 0.8f;
            l.Elipse(px, H * 0.95f, 26, 34, new Color(0.35f, 0.3f, 0.26f));
            l.Elipse(px, H * 0.47f, 9, 11, new Color(0.7f, 0.55f, 0.45f));
            l.Elipse(px, H * 0.41f, 10, 6, new Color(0.45f, 0.42f, 0.4f));
            l.Rect(0, H - 8, W, 8, new Color(0.32f, 0.22f, 0.14f));
            return l;
        }

        static Lienzo Deportes()
        {
            var l = new Lienzo(W, H, new Color(0.18f, 0.42f, 0.18f));
            for (int x = 0; x < W; x += 20) l.Rect(x, 0, 10, H, new Color(0.22f, 0.48f, 0.2f));
            Color blanco = new Color(0.9f, 0.92f, 0.88f);
            l.Linea(W * 0.5f, 0, W * 0.5f, H, blanco, 0.8f);
            l.Anillo(W * 0.5f, H * 0.5f, 22, 1f, blanco, 0.8f);
            l.Linea(0, H * 0.12f, W, H * 0.12f, blanco, 0.8f);
            var r = new System.Random(3);
            for (int i = 0; i < 9; i++)
            {
                float x = 20 + (float)r.NextDouble() * (W - 40), y = 25 + (float)r.NextDouble() * (H - 40);
                l.Rect(x, y, 2, 4, i % 2 == 0 ? new Color(0.85f, 0.85f, 0.85f) : new Color(0.65f, 0.12f, 0.12f));
            }
            l.Rect(4, 4, 34, 11, new Color(0.02f, 0.02f, 0.05f), 0.85f);
            l.Texto("1-0", 9, 6, 1, blanco);
            return l;
        }

        // ------------------------------------------------------------ A partir de una foto

        /// <summary>Una foto de la escena tratada como imagen de tele: recorte 4:3, color corrido, líneas y algo de nieve.</summary>
        public static Texture2D DeFoto(Lienzo foto, bool blancoYNegro, int semilla)
        {
            var l = A43(foto);
            if (blancoYNegro) { l.Gris(1f); l.Tono(1.35f, 1.05f, new Color(1f, 0.98f, 0.94f)); Rayajos(l, semilla); }
            else { l.Gris(0.35f); l.Tono(1.1f, 1.08f, new Color(1.02f, 1f, 0.95f)); }
            ColorCorrido(l);
            Lineas(l);
            l.Grano(new System.Random(semilla), 0.08f);
            Tubo(l);
            return l.Textura("Vistas · tele (foto)");
        }

        /// <summary>La tele apagada: el cristal negro devuelve la cocina, del revés, oscura y verdosa.</summary>
        public static Texture2D Apagada(Lienzo foto)
        {
            var l = A43(foto);
            var espejo = new Lienzo(l.w, l.h);
            for (int y = 0; y < l.h; y++)
                for (int x = 0; x < l.w; x++) espejo.Escribir(x, y, l.Leer(l.w - 1 - x, y));
            espejo.Desenfocar(1);
            espejo.Gris(0.7f);
            espejo.Tono(0.8f, 0.32f, new Color(0.85f, 0.95f, 0.9f));
            espejo.Grano(new System.Random(9), 0.03f);
            Tubo(espejo);
            return espejo.Textura("Vistas · tele (apagada)");
        }

        static Lienzo A43(Lienzo foto)
        {
            var l = new Lienzo(W, H, Color.black);
            if (foto == null) return l;
            // Recorte centrado a 4:3 de la foto, escalado a la pantalla.
            float aspecto = (float)foto.w / Mathf.Max(1, foto.h);
            float sw = aspecto > 4f / 3f ? foto.h * 4f / 3f : foto.w, sh = aspecto > 4f / 3f ? foto.h : foto.w * 3f / 4f;
            float ox = (foto.w - sw) * 0.5f, oy = (foto.h - sh) * 0.5f;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    Color c = foto.Leer(Mathf.FloorToInt(ox + (x + 0.5f) / W * sw), Mathf.FloorToInt(oy + (y + 0.5f) / H * sh));
                    c.a = 1f;
                    l.Escribir(x, y, c);
                }
            return l;
        }

        static void ColorCorrido(Lienzo l)
        {
            var src = (Color[])l.px.Clone();
            for (int y = 0; y < l.h; y++)
                for (int x = 0; x < l.w; x++)
                {
                    Color c = l.Leer(x, y);
                    Color izq = src[(l.h - 1 - y) * l.w + Mathf.Max(0, x - 2)];
                    l.Escribir(x, y, new Color(Mathf.Lerp(c.r, izq.r, 0.6f), c.g, Mathf.Lerp(c.b, src[(l.h - 1 - y) * l.w + Mathf.Min(l.w - 1, x + 1)].b, 0.4f), 1f));
                }
        }

        static void Lineas(Lienzo l)
        {
            for (int y = 0; y < l.h; y += 2)
                for (int x = 0; x < l.w; x++) l.Multiplicar(x, y, new Color(0.82f, 0.82f, 0.82f), 1f);
        }

        static void Rayajos(Lienzo l, int semilla)
        {
            var r = new System.Random(semilla);
            for (int i = 0; i < 3; i++)
            {
                int x = r.Next(l.w);
                for (int y = 0; y < l.h; y++) if (r.NextDouble() > 0.2) l.Poner(x + (y / 40), y, Color.white, 0.25f);
            }
            for (int i = 0; i < 25; i++) l.Disco(r.Next(l.w), r.Next(l.h), 0.7f, r.NextDouble() < 0.5 ? Color.white : Color.black, 0.5f);
        }

        /// <summary>El cristal abombado: curva la imagen, viñeta y un poco de brillo en el centro.</summary>
        static void Tubo(Lienzo l)
        {
            l.Barril(0.1f);
            l.Vineta(0.55f, 0.6f);
        }

        // ------------------------------------------------------------ Ayudas

        public static Rect Pixeles(Rect fr, int w, int h)
        {
            return new Rect(Mathf.Round(fr.x * w), Mathf.Round(fr.y * h), Mathf.Round(fr.width * w), Mathf.Round(fr.height * h));
        }

        static Color Mezcla(Color abajo, Color arriba)
        {
            float a = arriba.a + abajo.a * (1f - arriba.a);
            if (a <= 0.0001f) return new Color(0, 0, 0, 0);
            return new Color((arriba.r * arriba.a + abajo.r * abajo.a * (1f - arriba.a)) / a, (arriba.g * arriba.a + abajo.g * abajo.a * (1f - arriba.a)) / a,
                             (arriba.b * arriba.a + abajo.b * abajo.a * (1f - arriba.a)) / a, a);
        }

        static void RectRedondo(Lienzo l, Rect r, float radio, Color c, float a)
        {
            for (int y = Mathf.FloorToInt(r.y); y < Mathf.CeilToInt(r.yMax); y++)
                for (int x = Mathf.FloorToInt(r.x); x < Mathf.CeilToInt(r.xMax); x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(r.x + radio - (x + 0.5f), (x + 0.5f) - (r.xMax - radio)));
                    float dy = Mathf.Max(0f, Mathf.Max(r.y + radio - (y + 0.5f), (y + 0.5f) - (r.yMax - radio)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy) - radio;
                    float k = Mathf.Clamp01(0.5f - d);
                    if (k > 0f) l.Poner(x, y, c, a * k);
                }
        }

        static void Hueco(Lienzo l, Rect r, float radio)
        {
            for (int y = Mathf.FloorToInt(r.y); y < Mathf.CeilToInt(r.yMax); y++)
                for (int x = Mathf.FloorToInt(r.x); x < Mathf.CeilToInt(r.xMax); x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(r.x + radio - (x + 0.5f), (x + 0.5f) - (r.xMax - radio)));
                    float dy = Mathf.Max(0f, Mathf.Max(r.y + radio - (y + 0.5f), (y + 0.5f) - (r.yMax - radio)));
                    if (Mathf.Sqrt(dx * dx + dy * dy) <= radio) l.Escribir(x, y, new Color(0, 0, 0, 0));
                }
        }

        static void Mando(Lienzo l, float x, float y, float r)
        {
            l.Disco(x + 1.5f, y + 2f, r, new Color(0f, 0f, 0f), 0.5f);
            l.Disco(x, y, r, new Color(0.07f, 0.07f, 0.07f));
            l.Disco(x, y, r - 2f, new Color(0.2f, 0.2f, 0.19f));
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                l.Linea(x + Mathf.Cos(a) * (r - 4), y + Mathf.Sin(a) * (r - 4), x + Mathf.Cos(a) * (r - 1.5f), y + Mathf.Sin(a) * (r - 1.5f), new Color(0.05f, 0.05f, 0.05f), 0.8f);
            }
            l.Linea(x, y, x, y - r + 3, new Color(0.75f, 0.73f, 0.68f), 0.9f, 1.5f);   // la raya del mando
            l.Disco(x - r * 0.35f, y - r * 0.4f, r * 0.25f, new Color(0.55f, 0.55f, 0.52f), 0.35f);
        }
    }
}
