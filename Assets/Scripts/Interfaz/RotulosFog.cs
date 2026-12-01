using UnityEngine;

namespace TheFog.Interfaz
{
    /// <summary>
    /// Hilo interfaz: los objetos de 1987 que sustituyen a los recuadros (VISTAS_E_INTERFAZ.md, apartado 4, tabla):
    /// el borde de la mirilla (lente sucia y algo deformada), el rótulo de telediario viejo para el día y la hora, el clip
    /// de papel y la esquina doblada de las notificaciones, y el «[E] acción» con la tecla de máquina y una línea fina.
    /// Todo generado por código con semilla fija, filtro Point, sin esquinas redondeadas.
    /// </summary>
    public static class RotulosFog
    {
        static Texture2D lente, barrido, clip;

        static Texture2D Nueva(int w, int h, Color32[] px, bool repetir = false)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.hideFlags = HideFlags.HideAndDontSave;
            t.filterMode = FilterMode.Point;
            t.wrapMode = repetir ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            t.SetPixels32(px);
            t.Apply(false, false);
            return t;
        }

        // ------------------------------------------------------------ Mirilla

        /// <summary>
        /// La lente de la mirilla (96 × 96): borde de latón oscuro, un anillo de refracción claro justo dentro (la imagen
        /// se dobla en el canto del cristal), polvo y grasa, una huella de dedo a un lado y un reflejo frío arriba.
        /// </summary>
        static Texture2D Lente()
        {
            if (lente != null) return lente;
            const int n = 96;
            var px = new Color32[n * n];
            var rnd = new System.Random(3311);
            float c = (n - 1) * 0.5f;
            var polvo = new float[n * n];
            for (int i = 0; i < 160; i++) { int x = rnd.Next(n), y = rnd.Next(n); polvo[y * n + x] = 0.25f + (float)rnd.NextDouble() * 0.4f; }
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - c) / c, dy = (y - c) / c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color col = new Color(0f, 0f, 0f, 0f);
                    if (d > 1.0f) { col = new Color(0f, 0f, 0f, 0f); }
                    else if (d > 0.95f) col = new Color(0.16f, 0.13f, 0.09f, 1f);                       // aro de latón
                    else if (d > 0.91f) col = new Color(0.06f, 0.05f, 0.04f, 0.85f);
                    else if (d > 0.87f) col = new Color(0.78f, 0.80f, 0.74f, 0.10f + 0.06f * Mathf.Sin(Mathf.Atan2(dy, dx) * 5f));   // refracción
                    else if (d > 0.70f) col = new Color(0.10f, 0.11f, 0.08f, (d - 0.70f) / 0.17f * 0.35f);  // el cristal oscurece hacia el canto
                    if (d <= 0.91f)
                    {
                        float p = polvo[y * n + x];
                        if (p > 0f) col = Color.Lerp(col, new Color(0.62f, 0.60f, 0.50f, 1f), p * 0.5f) * new Color(1f, 1f, 1f, Mathf.Max(col.a, p * 0.5f));
                        // Huella de dedo: arcos finos abajo a la derecha.
                        float hx = dx - 0.38f, hy = dy + 0.30f, hd = Mathf.Sqrt(hx * hx * 1.3f + hy * hy);
                        if (hd < 0.30f && Mathf.Repeat(hd * 60f, 1f) < 0.35f) col = new Color(0.55f, 0.55f, 0.48f, Mathf.Max(col.a, 0.10f * (1f - hd / 0.30f)));
                        // Reflejo frío arriba a la izquierda (y en la textura, arriba es y alta).
                        float rx = dx + 0.35f, ry = dy - 0.45f, rd = Mathf.Sqrt(rx * rx * 0.6f + ry * ry * 3f);
                        if (rd < 0.22f) col = Color.Lerp(col, new Color(0.80f, 0.86f, 0.90f, 1f), (1f - rd / 0.22f) * 0.25f) * new Color(1f, 1f, 1f, Mathf.Max(col.a, (1f - rd / 0.22f) * 0.14f));
                    }
                    px[y * n + x] = col;
                }
            lente = Nueva(n, n, px);
            return lente;
        }

        /// <summary>El borde de la mirilla encima de la imagen ya dibujada en «c» (cuadrado).</summary>
        public static void BordeMirilla(Rect c, float alfa)
        {
            if (alfa <= 0.003f) return;
            Color previo = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alfa);
            float m = Mathf.Round(c.width * 0.02f);
            GUI.DrawTexture(new Rect(c.x - m, c.y - m, c.width + 2 * m, c.height + 2 * m), Lente(), ScaleMode.StretchToFill, true);
            GUI.color = previo;
        }

        // ------------------------------------------------------------ Rótulo de telediario

        /// <summary>Línea de barrido del tubo: una banda clara de 3 texels que baja.</summary>
        static Texture2D Barrido()
        {
            if (barrido != null) return barrido;
            var px = new Color32[1 * 8];
            for (int i = 0; i < 8; i++) px[i] = new Color32(255, 255, 255, (byte)(i < 2 ? 0 : i < 4 ? 30 : i < 6 ? 60 : 18));
            barrido = Nueva(1, 8, px);
            barrido.filterMode = FilterMode.Bilinear;
            return barrido;
        }

        /// <summary>
        /// La tarjeta del día y la hora como el rótulo de un telediario viejo: fecha y hora en blanco sobre una franja negra,
        /// con líneas de exploración, la línea de barrido que baja y un pelo de temblor horizontal al entrar.
        /// titulo = el día («Jueves, 12 de noviembre de 1987»); cuerpo = fase y hora; pie = lo de abajo (teclas o créditos).
        /// </summary>
        public static void Telediario(float w, float h, string titulo, string cuerpo, string pie, float alfa, GUIStyle sTitulo, GUIStyle sCuerpo, GUIStyle sPie)
        {
            if (alfa <= 0.003f) return;
            int e = PapelFog.Escala;
            float hTit = string.IsNullOrEmpty(titulo) ? 0f : Mathf.Ceil(sTitulo.lineHeight);
            float hCue = 0f;
            float anchoTexto = Mathf.Min(w * 0.8f, 300 * e);
            if (!string.IsNullOrEmpty(cuerpo)) { sCuerpo.wordWrap = true; hCue = Mathf.Ceil(sCuerpo.CalcHeight(new GUIContent(cuerpo), anchoTexto)); }
            float alto = hTit + (hCue > 0f ? 3 * e + hCue : 0f) + 12 * e;
            float y0 = Mathf.Round(h * 0.34f - alto * 0.5f);
            // Al entrar, la franja tiembla un poco en horizontal (la sincronía del tubo).
            float temblor = alfa < 1f ? Mathf.Round(Mathf.Sin(Time.unscaledTime * 53f) * (1f - alfa) * 6f) * e : 0f;
            Rect franja = new Rect(0, y0, w, alto);
            PapelFog.Caja(franja, new Color(0.015f, 0.015f, 0.018f, 0.92f * alfa));
            // Filetes finos arriba y abajo, como los rótulos de la época.
            PapelFog.Caja(new Rect(w * 0.18f + temblor, y0 + 3 * e, w * 0.64f, e), new Color(0.85f, 0.83f, 0.78f, 0.55f * alfa));
            PapelFog.Caja(new Rect(w * 0.18f + temblor, franja.yMax - 4 * e, w * 0.64f, e), new Color(0.85f, 0.83f, 0.78f, 0.35f * alfa));
            float y = y0 + 6 * e;
            if (hTit > 0f)
            {
                Texto(new Rect(temblor, y, w, hTit), titulo.ToUpperInvariant(), sTitulo, PapelFog.Blanco, alfa, TextAnchor.UpperCenter, false);
                y += hTit + 3 * e;
            }
            if (hCue > 0f) Texto(new Rect((w - anchoTexto) * 0.5f + temblor, y, anchoTexto, hCue), cuerpo, sCuerpo, PapelFog.BlancoRoto, alfa * 0.9f, TextAnchor.UpperCenter, true);
            // Líneas de exploración: una de cada dos filas del kit, oscura.
            for (float yy = franja.y; yy < franja.yMax; yy += 2 * e) PapelFog.Caja(new Rect(0, yy, w, Mathf.Max(1f, e * 0.5f)), new Color(0f, 0f, 0f, 0.28f * alfa));
            // La línea de barrido baja por la franja cada 2 s.
            float fase = Mathf.Repeat(Time.unscaledTime * 0.5f, 1f);
            Color previo = GUI.color;
            GUI.color = new Color(0.9f, 0.92f, 0.95f, 0.45f * alfa);
            GUI.DrawTexture(new Rect(0, franja.y + fase * (franja.height + 8 * e) - 8 * e, w, 8 * e), Barrido(), ScaleMode.StretchToFill, true);
            GUI.color = previo;
            if (!string.IsNullOrEmpty(pie))
                PapelFog.Pie(new Rect(w * 0.05f, h * 0.80f, w * 0.9f, PapelFog.LadoTecla(sPie)), pie, sPie, PapelFog.GrafitoClaro * 1.6f, alfa, TextAnchor.MiddleCenter, true);
        }

        static void Texto(Rect r, string t, GUIStyle s, Color c, float alfa, TextAnchor ancla, bool envolver)
        {
            s.alignment = ancla; s.wordWrap = envolver;
            float d = Mathf.Max(1f, Mathf.Round(s.fontSize / 18f));
            s.normal.textColor = new Color(0f, 0f, 0f, 0.8f * alfa);
            GUI.Label(new Rect(r.x + d, r.y + d, r.width, r.height), t, s);
            s.normal.textColor = new Color(c.r, c.g, c.b, c.a * alfa);
            GUI.Label(r, t, s);
        }

        // ------------------------------------------------------------ Notificaciones

        /// <summary>Clip de papel de alambre (7 × 16 texels), gris acero con un brillo.</summary>
        static Texture2D Clip()
        {
            if (clip != null) return clip;
            string[] filas =
            {
                "..###..", ".#...#.", "#.....#", "#..#..#", "#..#..#", "#..#..#", "#..#..#", "#..#..#",
                "#..#..#", "#..#..#", "#..#..#", "#.###.#", "#.....#", "#.....#", ".#...#.", "..###..",
            };
            int w = 7, h = filas.Length;
            var px = new Color32[w * h];
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    bool lleno = filas[j][i] == '#';
                    byte v = (byte)(i < 3 ? 190 : 120);
                    px[(h - 1 - j) * w + i] = lleno ? new Color32(v, v, (byte)(v - 6), 255) : new Color32(0, 0, 0, 0);
                }
            clip = Nueva(w, h, px);
            return clip;
        }

        /// <summary>
        /// Notificación pequeña arriba a la derecha («Nueva entrada en el diario [J]»): la esquina de una cuartilla que asoma
        /// doblada por el borde de la pantalla, sujeta con un clip, con la palabra a lápiz. Las [X] van como teclas.
        /// Devuelve el alto ocupado.
        /// </summary>
        public static float Notificacion(float w, float y, string texto, GUIStyle s, float alfa)
        {
            if (string.IsNullOrEmpty(texto) || alfa <= 0.003f) return 0f;
            int e = PapelFog.Escala;
            float ancho = PapelFog.AnchoPie(texto, s) + 18 * e;
            float alto = Mathf.Max(PapelFog.LadoTecla(s), Mathf.Ceil(s.lineHeight)) + 8 * e;
            // Entra deslizándose desde el borde.
            float x = Mathf.Round(w - ancho + 4 * e + (1f - Mathf.Clamp01(alfa * 2f)) * ancho * 0.4f);
            Rect r = new Rect(x, y, ancho, alto);
            Matrix4x4 antes = PapelFog.Hoja(r, TipoPapel.Cuartilla, 4040, -1.2f, alfa, Color.white);
            // Esquina doblada abajo a la izquierda: un triángulo de papel más oscuro (escalones de un texel).
            int pliegue = 6;
            for (int k = 0; k < pliegue; k++)
            {
                PapelFog.Caja(new Rect(r.x, r.yMax - (pliegue - k) * e, (k + 1) * e, e), PapelFog.Hex(0xB2A47E, alfa));
                PapelFog.Caja(new Rect(r.x + (k + 1) * e, r.yMax - (pliegue - k) * e, e, e), PapelFog.Hex(0x0A0908, 0.35f * alfa));
            }
            PapelFog.Pie(new Rect(r.x + 9 * e, r.y, ancho - 12 * e, alto), texto, s, PapelFog.Grafito, alfa, TextAnchor.MiddleLeft, false);
            GUI.matrix = antes;
            // El clip, mordiendo el borde de arriba.
            Color previo = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.5f * alfa);
            GUI.DrawTexture(new Rect(r.x + 4 * e + e, r.y - 6 * e + e, 7 * e, 16 * e), Clip(), ScaleMode.StretchToFill, true);
            GUI.color = new Color(1f, 1f, 1f, alfa);
            GUI.DrawTexture(new Rect(r.x + 4 * e, r.y - 6 * e, 7 * e, 16 * e), Clip(), ScaleMode.StretchToFill, true);
            GUI.color = previo;
            return alto + 6 * e;
        }

        // ------------------------------------------------------------ [E] acción

        /// <summary>
        /// «[E] acción»: la tecla de máquina de escribir, la acción en minúscula a su lado, sin caja, y una línea fina debajo
        /// que se apaga hacia la derecha. «x, y» = esquina de arriba a la izquierda. Devuelve el ancho.
        /// </summary>
        public static float Accion(float x, float y, string tecla, string accion, GUIStyle s, float alfa)
        {
            if (alfa <= 0.003f) return 0f;
            int e = PapelFog.Escala;
            float lado = PapelFog.LadoTecla(s);
            PapelFog.Tecla(new Rect(x, y, lado, lado), tecla, s, alfa);
            string t = string.IsNullOrEmpty(accion) ? "" : accion.ToLower(System.Globalization.CultureInfo.GetCultureInfo("es-ES"));
            s.wordWrap = false;
            float tw = Mathf.Ceil(s.CalcSize(new GUIContent(t)).x);
            float th = Mathf.Ceil(s.lineHeight);
            Texto(new Rect(x + lado + 4 * e, y + (lado - th) * 0.5f, tw + 2 * e, th), t, s, PapelFog.Blanco, alfa, TextAnchor.UpperLeft, false);
            // La línea fina: de la tecla al final de la palabra, más tenue hacia la derecha.
            float yl = Mathf.Round(y + lado - e);
            float largo = tw + 4 * e;
            int tramos = 6;
            for (int k = 0; k < tramos; k++)
                PapelFog.Caja(new Rect(x + lado + 2 * e + largo * k / tramos, yl, largo / tramos + 1, Mathf.Max(1f, e * 0.5f)),
                              new Color(PapelFog.Blanco.r, PapelFog.Blanco.g, PapelFog.Blanco.b, alfa * 0.55f * (1f - k / (float)tramos)));
            return lado + 4 * e + tw;
        }

        /// <summary>Ancho de «[E] acción» con el estilo «s».</summary>
        public static float AnchoAccion(string accion, GUIStyle s)
        {
            int e = PapelFog.Escala;
            string t = string.IsNullOrEmpty(accion) ? "" : accion.ToLower(System.Globalization.CultureInfo.GetCultureInfo("es-ES"));
            s.wordWrap = false;
            return PapelFog.LadoTecla(s) + 4 * e + Mathf.Ceil(s.CalcSize(new GUIContent(t)).x);
        }
    }
}
