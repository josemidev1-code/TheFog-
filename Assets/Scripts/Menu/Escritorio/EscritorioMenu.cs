using UnityEngine;

namespace TheFog.Menu
{
    /// <summary>
    /// Hilo menú 2: el escritorio del menú principal (la imagen de Josemi, Resources/Menu/menu_fondo.png, sin el texto de
    /// la pantalla). Se pinta a pantalla completa conservando el 16:9, con bandas negras si hace falta. Encima:
    ///   · la luz del flexo, que falla de vez en cuando y oscurece de verdad lo que alumbra (por zonas: más cerca de la
    ///     lámpara, más se nota), sin tocar la pantalla del monitor ni el LED verde;
    ///   · un hilo fino de niebla, de vez en cuando, por el escritorio o subiendo junto al cigarro, sin tapar el texto;
    ///   · el cristal del monitor: líneas de barrido, una banda clara que baja muy despacio, un parpadeo casi imperceptible
    ///     y el corte de tubo al cambiar de pantalla (la imagen se encoge a una línea y vuelve).
    /// Las medidas de la imagen (dónde está la pantalla, la lámpara, el cigarro, el LED) están aquí, en proporción.
    /// </summary>
    public class EscritorioMenu
    {
        // Medidas de menu_fondo.png (1672 × 941), de 0 a 1 con el origen arriba a la izquierda.
        public static readonly Rect PantallaN = Rect.MinMaxRect(0.2978f, 0.1211f, 0.7452f, 0.6716f);   // el cristal entero
        public static readonly Rect EncuadreN = Rect.MinMaxRect(0.317f, 0.163f, 0.727f, 0.636f);      // las cuatro esquinas pintadas
        static readonly Vector2 LamparaN = new Vector2(0.160f, 0.349f);
        static readonly Vector2 CigarroN = new Vector2(0.127f, 0.832f);
        static readonly Vector2 LedN = new Vector2(0.7063f, 0.7258f);
        const float Aspecto = 1672f / 941f;

        static readonly Color ColorSombra = new Color(0.012f, 0.008f, 0.005f);
        static readonly Color ColorNiebla = new Color(0.60f, 0.62f, 0.58f);

        readonly DatosEscritorio d;
        readonly Texture2D fondo;
        Texture2D mapaLuz, barrido, banda, bocanada;
        readonly VidaEscritorio vida;
        readonly SonidoEscritorio sonido;
        float t;
        float tCorte = -10f;
        bool nieblaAntes;
        const float DuracionCorte = 0.24f;

        public Rect Lienzo { get; private set; }
        public Rect Pantalla { get; private set; }
        public Rect Encuadre { get; private set; }
        public bool HayFondo { get { return fondo != null; } }

        public EscritorioMenu(DatosEscritorio datos, SonidoEscritorio sonido)
        {
            d = datos ?? new DatosEscritorio();
            this.sonido = sonido;
            fondo = Resources.Load<Texture2D>(d.fondo);
            if (fondo == null) Debug.LogWarning("[Menú] Falta Resources/" + d.fondo + ".png: el menú se pinta sobre negro.");
            vida = new VidaEscritorio(d.vida, 1987 + System.Environment.TickCount % 1000);
            HacerTexturas();
            Medir();
        }

        // ------------------------------------------------------------ Medidas

        /// <summary>Recalcula dónde cae la imagen (16:9 con bandas) y la pantalla del monitor. Llamar al empezar OnGUI.</summary>
        public void Medir()
        {
            float W = Screen.width, H = Screen.height;
            float w = W, h = W / Aspecto;
            if (h > H) { h = H; w = H * Aspecto; }
            Lienzo = new Rect(Mathf.Round((W - w) * 0.5f), Mathf.Round((H - h) * 0.5f), Mathf.Round(w), Mathf.Round(h));
            Pantalla = EnLienzo(PantallaN);
            Encuadre = EnLienzo(EncuadreN);
        }

        Rect EnLienzo(Rect n)
        {
            var l = Lienzo;
            return Rect.MinMaxRect(l.x + n.xMin * l.width, l.y + n.yMin * l.height, l.x + n.xMax * l.width, l.y + n.yMax * l.height);
        }

        Vector2 Punto(Vector2 n) { return new Vector2(Lienzo.x + n.x * Lienzo.width, Lienzo.y + n.y * Lienzo.height); }

        // ------------------------------------------------------------ Tiempo

        public void Actualizar()
        {
            t += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            int chasquidos = vida.Actualizar(t);
            if (sonido == null) return;
            // La lámpara (chasquido, zumbido que se corta, «tink» al volver) y la niebla (soplo, crujido, el ambiente).
            sonido.Lampara(vida.Lampara(t), d.vida.chasquidoVolumen, chasquidos > 0);
            if (vida.NieblaActiva && !nieblaAntes) sonido.NieblaEmpieza(vida.DuracionNiebla, vida.Niebla == VidaEscritorio.TipoNiebla.Cigarro);
            nieblaAntes = vida.NieblaActiva;
            float deshecho;
            sonido.Niebla(vida.Envolvente(t, out deshecho), vida.NieblaActiva);
            sonido.Actualizar();
        }

        /// <summary>El corte de tubo al cambiar de pantalla en el monitor.</summary>
        public void Corte() { tCorte = t; }

        /// <summary>El tubo que se enciende: la imagen se abre desde una línea (solo la segunda mitad del corte).</summary>
        public void Encender() { tCorte = t - DuracionCorte * 0.5f; }

        /// <summary>Escala vertical del contenido del monitor durante el corte (1 = normal).</summary>
        public float EscalaCorte
        {
            get
            {
                float p = (t - tCorte) / DuracionCorte;
                if (p < 0f || p >= 1f) return 1f;
                // Se encoge a una línea en la primera mitad y se abre en la segunda.
                float k = p < 0.5f ? 1f - p * 2f : (p - 0.5f) * 2f;
                return Mathf.Max(0.01f, k * k);
            }
        }

        // ------------------------------------------------------------ Dibujo, por capas

        /// <summary>Capa 1: bandas negras, la imagen, la sombra de la lámpara y el hilo de niebla.</summary>
        public void DibujarEscritorio()
        {
            if (Event.current.type != EventType.Repaint) return;
            var previo = GUI.color;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            if (fondo != null) GUI.DrawTexture(Lienzo, fondo, ScaleMode.StretchToFill, false);

            // La lámpara: la sombra cae donde alumbraba el flexo (el mapa de luz), tanto más cuanto más se apaga.
            float luz = vida.Lampara(t);
            if (luz < 0.999f && mapaLuz != null)
            {
                float oscuro = (1f - luz) * Mathf.Clamp01(d.vida.oscuridadMaxima);
                GUI.color = new Color(ColorSombra.r, ColorSombra.g, ColorSombra.b, oscuro);
                GUI.DrawTexture(Lienzo, mapaLuz, ScaleMode.StretchToFill, true);
            }
            GUI.color = previo;
            DibujarNiebla();
        }

        /// <summary>Capa 3 (después del texto del monitor): el cristal. Devuelve el parpadeo para atenuar el texto.</summary>
        public void DibujarCristal()
        {
            if (Event.current.type != EventType.Repaint) return;
            var r = Pantalla;
            // Un poco hacia dentro: las esquinas del cristal son redondas y el barrido no debe pisar el marco.
            float m = r.height * 0.03f;
            var dentro = new Rect(r.x + m, r.y + m, r.width - 2f * m, r.height - 2f * m);
            var previo = GUI.color;
            float paso = Mathf.Max(3f, Mathf.Round(Lienzo.height / 300f) * 3f);
            GUI.color = new Color(0f, 0f, 0f, d.vida.barridoAlfa);
            GUI.DrawTextureWithTexCoords(dentro, barrido, new Rect(0f, 0f, 1f, dentro.height / paso), true);
            // La banda clara que baja despacio.
            float hb = dentro.height * 0.2f;
            float y = dentro.y - hb + Mathf.Repeat(t / Mathf.Max(1f, d.vida.bandaPeriodo), 1f) * (dentro.height + hb);
            float y0 = Mathf.Max(y, dentro.y), y1 = Mathf.Min(y + hb, dentro.yMax);
            if (y1 > y0)
            {
                GUI.color = new Color(0.85f, 0.85f, 0.8f, d.vida.bandaAlfa);
                GUI.DrawTextureWithTexCoords(new Rect(dentro.x, y0, dentro.width, y1 - y0), banda, new Rect(0f, 1f - (y1 - y) / hb, 1f, (y1 - y0) / hb), true);
            }
            // El parpadeo: casi nada, un velo que respira a la frecuencia de la red.
            float parpadeo = Parpadeo();
            if (parpadeo > 0.0005f)
            {
                GUI.color = new Color(0f, 0f, 0f, parpadeo);
                GUI.DrawTexture(dentro, Texture2D.whiteTexture);
            }
            // El corte de tubo: mientras se encoge, una línea clara en el centro.
            float k = EscalaCorte;
            if (k < 0.999f)
            {
                GUI.color = new Color(0.85f, 0.84f, 0.80f, (1f - k) * 0.55f);
                float g = Mathf.Max(1f, r.height * 0.004f);
                float ancho = dentro.width * (0.35f + 0.65f * k);
                GUI.DrawTexture(new Rect(dentro.center.x - ancho * 0.5f, dentro.center.y - g * 0.5f, ancho, g), Texture2D.whiteTexture);
            }
            GUI.color = previo;
        }

        public float Parpadeo()
        {
            return d.vida.parpadeoPantalla * (0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI * 7.3f)) * Mathf.PerlinNoise(t * 1.7f, 3.1f);
        }

        // ------------------------------------------------------------ El hilo de niebla

        void DibujarNiebla()
        {
            float deshecho;
            float env = vida.Envolvente(t, out deshecho);
            if (env <= 0.002f || bocanada == null) return;
            float L = Lienzo.height, Wl = Lienzo.width;
            float edad = t - vida.InicioNiebla;
            const int n = 26;
            var previo = GUI.color;
            for (int i = 0; i < n; i++)
            {
                // Las bocanadas fluyen a lo largo del hilo; las puntas son tenues para que no se vea dónde nacen.
                float s = Mathf.Repeat((float)i / n + edad * 0.035f, 1f);
                float punta = Mathf.Sin(s * Mathf.PI);
                Vector2 p; float tam, alfa;
                if (vida.Niebla == VidaEscritorio.TipoNiebla.Cigarro)
                {
                    var base0 = Punto(CigarroN);
                    float alto = L * (0.26f + vida.NieblaC * 0.12f);
                    float onda = Mathf.Sin(s * 6f - edad * 0.7f + vida.NieblaA * 6f) * L * 0.014f * (0.3f + s);
                    p = base0 + new Vector2(onda + s * L * 0.03f * (vida.NieblaB - 0.5f), -s * alto);
                    // Que no se acerque a la pantalla del monitor.
                    p.x = Mathf.Min(p.x, Lienzo.x + Wl * (PantallaN.xMin - 0.04f));
                    tam = L * (0.018f + 0.06f * s);
                    alfa = (1f - s * 0.45f) * Mathf.Sin(Mathf.Min(1f, s * 3f) * Mathf.PI * 0.5f);
                }
                else
                {
                    float y = Lienzo.y + L * (0.80f + vida.NieblaA * 0.10f);
                    float largo = Wl * (0.28f + vida.NieblaC * 0.17f);
                    float x0 = Lienzo.x + Wl * (0.05f + vida.NieblaB * 0.5f);
                    float sentido = vida.NieblaA < 0.5f ? 1f : -1f;
                    float deriva = edad * Wl * 0.010f * sentido;
                    p = new Vector2(x0 + (sentido > 0f ? s : 1f - s) * largo + deriva,
                                    y + Mathf.Sin(s * 5f + edad * 0.35f + vida.NieblaB * 6f) * L * 0.012f - s * L * 0.01f);
                    tam = L * 0.05f * (0.6f + 0.8f * punta);
                    alfa = punta;
                }
                tam *= 1f + deshecho * 0.7f;
                float a = Mathf.Clamp01(d.vida.nieblaAlfa) * alfa * env * (1f - deshecho * 0.3f);
                if (a <= 0.001f) continue;
                GUI.color = new Color(ColorNiebla.r, ColorNiebla.g, ColorNiebla.b, a);
                float w = tam * (vida.Niebla == VidaEscritorio.TipoNiebla.Cigarro ? 1.1f : 2f);
                GUI.DrawTexture(new Rect(p.x - w * 0.5f, p.y - tam * 0.5f, w, tam), bocanada, ScaleMode.StretchToFill, true);
            }
            GUI.color = previo;
        }

        // ------------------------------------------------------------ Texturas

        void HacerTexturas()
        {
            barrido = RuidoMenu.Nueva(1, 3, "Barrido", TextureWrapMode.Repeat);
            barrido.filterMode = FilterMode.Point;
            barrido.SetPixels32(new[] { new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 0), new Color32(255, 255, 255, 0) });
            barrido.Apply();

            banda = RuidoMenu.Nueva(1, 32, "Banda", TextureWrapMode.Clamp);
            var pb = new Color32[32];
            for (int i = 0; i < 32; i++) pb[i] = new Color32(255, 255, 255, (byte)(Mathf.Sin((i + 0.5f) / 32f * Mathf.PI) * 255f));
            banda.SetPixels32(pb);
            banda.Apply();

            bocanada = RuidoMenu.Nube(64, 41, 1f);
            mapaLuz = MapaLuz();
        }

        /// <summary>
        /// Lo que alumbra el flexo, a un cuarto del tamaño: se mira la imagen (lo cálido y claro) y la distancia a la lámpara.
        /// La pantalla del monitor y el LED quedan fuera. Si la imagen no se puede leer, solo la distancia.
        /// </summary>
        Texture2D MapaLuz()
        {
            const int w = 418, h = 235;
            var px = fondo != null ? RuidoMenu.Pixeles(fondo, w, h) : null;
            var t = RuidoMenu.Nueva(w, h, "Luz del flexo", TextureWrapMode.Clamp);
            var res = new Color32[w * h];
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    float x = (i + 0.5f) / w, y = 1f - (j + 0.5f) / h;      // fila 0 abajo
                    float peso;
                    if (PantallaN.Contains(new Vector2(x, y))) peso = 0f;
                    else
                    {
                        float dx = (x - LamparaN.x) * Aspecto, dy = y - LamparaN.y;
                        float cerca = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / 1.25f);
                        if (px != null)
                        {
                            var c = px[j * w + i];
                            float lum = (c.r + c.g + c.b) / (3f * 255f);
                            float calido = Mathf.Clamp01((c.r - c.b) / 255f * 1.6f);
                            peso = Mathf.Clamp01(lum * 2.4f) * (0.35f + 0.65f * calido) * (0.2f + 0.8f * cerca * cerca);
                        }
                        else peso = cerca * cerca * 0.8f;
                        float dl = Vector2.Distance(new Vector2(x * Aspecto, y), new Vector2(LedN.x * Aspecto, LedN.y));
                        if (dl < 0.022f) peso *= Mathf.Clamp01((dl - 0.012f) / 0.01f);
                    }
                    res[j * w + i] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(peso) * 255f));
                }
            t.SetPixels32(res);
            t.Apply();
            return t;
        }
    }
}
