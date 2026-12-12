using UnityEngine;
using UnityEngine.InputSystem;

namespace TheFog.Menu
{
    /// <summary>
    /// Hilo menú 2: la secuencia de arranque, al abrir el juego (una vez por sesión), antes del menú del escritorio.
    /// Negro y silencio. Luego LDF: solo su imagen (ya lleva «GAME BY»), con un fundido lento de entrada y de salida.
    /// Luego Tronkstudios, que se forma en la niebla: unas nubes lentas de gris frío se juntan y se espesan donde va el
    /// logo; el logo asoma desde dentro, borroso y a trozos (una máscara de ruido que se va llenando), hasta quedar nítido
    /// con sus colores; la niebla se disipa alrededor, queda el logo limpio un instante y fundido a negro. «with the
    /// participation of» sale encima, pequeño, cuando el logo ya se lee. Todo generado aquí con semilla fija.
    /// Se puede saltar con cualquier tecla (o botón, o clic) solo si ya se ha visto entera una vez (PlayerPrefs).
    /// Tiempos y textos en menu.json (escritorio.arranque).
    /// </summary>
    public class ArranqueLogos
    {
        static readonly Color Hueso = new Color(0.91f, 0.886f, 0.83f);
        static readonly Color GrisFrio = new Color(0.56f, 0.59f, 0.61f);

        readonly DatosArranque d;
        readonly Texture2D ldf, tronk;
        readonly bool sePuedeSaltar;
        float t;
        float saltando = -1f;           // >= 0: se ha pedido saltar; fundido rápido a negro
        GUIStyle sTexto;
        int altoEstilo;

        // La niebla y la revelación del logo de Tronkstudios
        Texture2D[] nubes;
        Nube[] capaDetras, capaDelante;
        Color32[] pxLogo;
        float[] ruido;
        const int LadoRuido = 256;
        Texture2D revelado;
        Color32[] pxRevelado;
        float tRevelado = -1f;
        bool reveladoCompleto;

        struct Nube
        {
            public int textura;
            public Vector2 desde, hasta;     // en altos de pantalla, respecto al centro del logo
            public float ancho, alfa, fase;
        }

        public bool Terminado { get; private set; }

        public ArranqueLogos(DatosArranque datos)
        {
            d = datos ?? new DatosArranque();
            ldf = Resources.Load<Texture2D>(d.logoLdf);
            tronk = Resources.Load<Texture2D>(d.logoTronk);
            if (ldf == null) Debug.LogWarning("[Menú] Falta Resources/" + d.logoLdf + ".png: la secuencia de arranque se lo salta.");
            if (tronk == null) Debug.LogWarning("[Menú] Falta Resources/" + d.logoTronk + ".png: la secuencia de arranque se lo salta.");
            sePuedeSaltar = PlayerPrefs.GetInt(d.clavePlayerPrefs, 0) == 1;
            PrepararNiebla();
        }

        // ------------------------------------------------------------ Tiempos

        float InicioLdf { get { return d.negroInicial; } }
        float DuracionLdf { get { return ldf == null ? 0f : d.ldfEntrada + d.ldfQuieto + d.ldfSalida; } }
        float InicioTronk { get { return InicioLdf + DuracionLdf + (ldf == null ? 0f : d.entrePantallas); } }
        float FinRevela { get { return d.tronkRevelaDesde + d.tronkRevela; } }
        float FinNiebla { get { return FinRevela + d.tronkNieblaSale; } }
        float DuracionTronk { get { return tronk == null ? 0f : FinNiebla + d.tronkLimpio + d.tronkSalida; } }
        float Total { get { return InicioTronk + DuracionTronk + d.negroFinal; } }

        public void Actualizar()
        {
            if (Terminado) return;
            t += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (saltando < 0f && sePuedeSaltar && AlgoPulsado()) saltando = 0f;
            if (saltando >= 0f)
            {
                saltando += Time.unscaledDeltaTime;
                if (saltando >= 0.4f) Terminar(false);
                return;
            }
            if (t >= Total) Terminar(true);
        }

        void Terminar(bool entera)
        {
            Terminado = true;
            if (entera) { PlayerPrefs.SetInt(d.clavePlayerPrefs, 1); PlayerPrefs.Save(); }
            if (revelado != null) UnityEngine.Object.Destroy(revelado);
            if (nubes != null) foreach (var n in nubes) if (n != null) UnityEngine.Object.Destroy(n);
        }

        static bool AlgoPulsado()
        {
            var k = Keyboard.current; var g = Gamepad.current; var m = Mouse.current;
            if (k != null && k.anyKey != null && k.anyKey.wasPressedThisFrame) return true;
            if (g != null && (g.buttonSouth.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame || g.startButton.wasPressedThisFrame)) return true;
            if (m != null && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame)) return true;
            return false;
        }

        // ------------------------------------------------------------ Dibujo

        public void Dibujar()
        {
            float W = Screen.width, H = Screen.height;
            var previo = GUI.color;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
            GUI.color = previo;
            if (Terminado) return;
            float global = saltando >= 0f ? Mathf.Clamp01(1f - saltando / 0.4f) : 1f;
            if (global <= 0f) return;

            float tl = t - InicioLdf;
            if (ldf != null && tl >= 0f && tl < DuracionLdf) DibujarLdf(tl, global, W, H);
            float tt = t - InicioTronk;
            if (tronk != null && tt >= 0f && tt < DuracionTronk) DibujarTronk(tt, global, W, H);
        }

        static float Suave(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        void DibujarLdf(float tl, float global, float W, float H)
        {
            float a = tl < d.ldfEntrada ? Suave(tl / d.ldfEntrada)
                    : tl < d.ldfEntrada + d.ldfQuieto ? 1f
                    : 1f - Suave((tl - d.ldfEntrada - d.ldfQuieto) / d.ldfSalida);
            Rect uv = RuidoMenu.UV(d.recorteLdf);
            float alto = H * d.altoLdf;
            float ancho = alto * (uv.width * ldf.width) / Mathf.Max(1f, uv.height * ldf.height);
            var r = new Rect(Mathf.Round((W - ancho) * 0.5f), Mathf.Round((H - alto) * 0.5f), ancho, alto);
            var previo = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a * global);
            GUI.DrawTextureWithTexCoords(r, ldf, uv, true);
            GUI.color = previo;
        }

        void DibujarTronk(float tt, float global, float W, float H)
        {
            // Cuánta niebla hay (llega, se queda, se va) y cuánto se ha revelado el logo.
            float llega = Suave(tt / Mathf.Max(0.01f, d.tronkNieblaEntra));
            float sale = Suave((tt - FinRevela) / Mathf.Max(0.01f, d.tronkNieblaSale));
            float niebla = llega * (1f - sale);
            float p = Suave((tt - d.tronkRevelaDesde) / Mathf.Max(0.01f, d.tronkRevela));
            float fin = 1f - Suave((tt - FinNiebla - d.tronkLimpio) / Mathf.Max(0.01f, d.tronkSalida));
            float a = global * fin;

            float ancho = H * d.anchoTronk, alto = ancho * tronk.height / Mathf.Max(1f, tronk.width);
            var centro = new Vector2(W * 0.5f, H * 0.5f);
            var r = new Rect(Mathf.Round(centro.x - ancho * 0.5f), Mathf.Round(centro.y - alto * 0.5f), ancho, alto);

            DibujarNubes(capaDetras, centro, H, tt, llega, sale, niebla * a, 1f);
            DibujarLogoRevelado(r, p, a, tt, H);
            DibujarNubes(capaDelante, centro, H, tt, llega, sale, niebla * a * (1f - p * 0.7f), 0.65f);

            // «with the participation of», pequeño, encima, cuando el logo ya se lee.
            float pTexto = Suave((p - d.tronkTextoUmbral) / Mathf.Max(0.01f, 1f - d.tronkTextoUmbral) * 1.6f);
            if (pTexto > 0f && !string.IsNullOrEmpty(d.textoTronk))
            {
                PrepararEstilo(H);
                // En mayúsculas espaciadas, como el «GAME BY» del logo de LDF.
                string texto = d.textoTronk.ToUpperInvariant();
                float ht = sTexto.CalcHeight(new GUIContent("Ág"), 1000f);
                float sep = Mathf.Max(2f, H * 0.0062f);
                PintorMonitor.TextoEspaciado(new Rect(0f, r.y - ht - H * 0.045f, W, ht), texto, sTexto, sep, Hueso, a * pTexto * 0.82f, TextAnchor.MiddleCenter, 0f);
            }
        }

        void PrepararEstilo(float H)
        {
            if (sTexto != null && altoEstilo == Screen.height) return;
            altoEstilo = Screen.height;
            Font f = Resources.Load<Font>("Fuentes/BarlowCondensed-Medium");
            sTexto = new GUIStyle(GUI.skin.label) { font = f, fontSize = Mathf.Max(11, Mathf.RoundToInt(H * 0.024f)), alignment = TextAnchor.MiddleLeft, wordWrap = false, richText = false };
            sTexto.normal.textColor = Color.white;
            sTexto.padding = new RectOffset(0, 0, 0, 0);
        }

        // ------------------------------------------------------------ Niebla

        void PrepararNiebla()
        {
            if (tronk == null) return;
            var azar = new System.Random(d.semillaNiebla);
            nubes = new Texture2D[3];
            for (int i = 0; i < nubes.Length; i++) nubes[i] = RuidoMenu.Nube(128, d.semillaNiebla + 17 * (i + 1), 1.6f + 0.3f * i);
            capaDetras = HacerCapa(azar, 7, 0.30f);
            capaDelante = HacerCapa(azar, 4, 0.20f);
            pxLogo = RuidoMenu.Pixeles(tronk, tronk.width, tronk.height);
            if (pxLogo == null) Debug.LogWarning("[Menú] El logo de Tronkstudios no se puede leer: aparecerá con un fundido, sin la máscara de niebla.");
            else
            {
                ruido = RuidoMenu.Campo(LadoRuido, LadoRuido, 6, 4, d.semillaNiebla + 5);
                revelado = RuidoMenu.Nueva(tronk.width, tronk.height, "Tronkstudios revelado", TextureWrapMode.Clamp);
                pxRevelado = new Color32[pxLogo.Length];
            }
        }

        Nube[] HacerCapa(System.Random azar, int n, float alfa)
        {
            var capa = new Nube[n];
            for (int i = 0; i < n; i++)
            {
                double ang = azar.NextDouble() * System.Math.PI * 2.0;
                float lejos = 0.45f + (float)azar.NextDouble() * 0.35f;
                var dir = new Vector2((float)System.Math.Cos(ang), (float)System.Math.Sin(ang) * 0.55f);
                capa[i] = new Nube
                {
                    textura = azar.Next(3),
                    desde = dir * lejos * 1.4f,
                    hasta = new Vector2(((float)azar.NextDouble() - 0.5f) * d.anchoTronk * 0.9f, ((float)azar.NextDouble() - 0.5f) * 0.09f),
                    ancho = 0.30f + (float)azar.NextDouble() * 0.28f,
                    alfa = alfa * (0.7f + (float)azar.NextDouble() * 0.5f),
                    fase = (float)azar.NextDouble() * 10f,
                };
            }
            return capa;
        }

        void DibujarNubes(Nube[] capa, Vector2 centro, float H, float tt, float llega, float sale, float alfa, float escala)
        {
            if (capa == null || nubes == null || alfa <= 0.001f) return;
            var previo = GUI.color;
            for (int i = 0; i < capa.Length; i++)
            {
                var n = capa[i];
                // Llegan despacio hasta el logo; al irse, se abren hacia fuera y se deshacen.
                Vector2 p = Vector2.Lerp(n.desde, n.hasta, llega);
                Vector2 fuera = n.hasta.sqrMagnitude > 0.0001f ? n.hasta.normalized : new Vector2(1f, 0f);
                p += fuera * sale * 0.22f;
                p += new Vector2(Mathf.Sin(tt * 0.35f + n.fase) * 0.018f, Mathf.Sin(tt * 0.27f + n.fase * 1.7f) * 0.008f);
                float w = n.ancho * H * escala * (1f + sale * 0.45f + Mathf.Sin(tt * 0.3f + n.fase) * 0.03f);
                float h = w * 0.55f;
                var r = new Rect(centro.x + p.x * H - w * 0.5f, centro.y + p.y * H - h * 0.5f, w, h);
                GUI.color = new Color(GrisFrio.r, GrisFrio.g, GrisFrio.b, n.alfa * alfa);
                GUI.DrawTexture(r, nubes[n.textura], ScaleMode.StretchToFill, true);
            }
            GUI.color = previo;
        }

        // ------------------------------------------------------------ El logo, desde dentro de la niebla

        void DibujarLogoRevelado(Rect r, float p, float a, float tt, float H)
        {
            if (a <= 0.001f || p <= 0f) return;
            Texture tex = tronk;
            if (revelado != null && pxLogo != null)
            {
                ActualizarRevelado(p, tt);
                tex = revelado;
            }
            float alfaBase = revelado != null ? 1f : p;
            var previo = GUI.color;
            // Borroso al principio: unas copias corridas, cada vez más juntas, que desaparecen cuando el logo es nítido.
            float borroso = (1f - p) * (1f - p);
            if (borroso > 0.002f)
            {
                float off = borroso * H * 0.016f;
                GUI.color = new Color(1f, 1f, 1f, a * alfaBase * borroso * 0.28f);
                GUI.DrawTexture(new Rect(r.x - off, r.y, r.width, r.height), tex, ScaleMode.StretchToFill, true);
                GUI.DrawTexture(new Rect(r.x + off, r.y, r.width, r.height), tex, ScaleMode.StretchToFill, true);
                GUI.DrawTexture(new Rect(r.x, r.y - off * 0.6f, r.width, r.height), tex, ScaleMode.StretchToFill, true);
                GUI.DrawTexture(new Rect(r.x, r.y + off * 0.6f, r.width, r.height), tex, ScaleMode.StretchToFill, true);
            }
            GUI.color = new Color(1f, 1f, 1f, a * alfaBase * (1f - borroso * 0.55f));
            GUI.DrawTexture(r, tex, ScaleMode.StretchToFill, true);
            GUI.color = previo;
        }

        void ActualizarRevelado(float p, float tt)
        {
            if (reveladoCompleto) return;
            if (tRevelado >= 0f && tt - tRevelado < 1f / 30f && p < 1f) return;
            tRevelado = tt;
            int w = tronk.width, h = tronk.height;
            // La máscara: ruido que se desplaza despacio (la niebla sigue moviéndose); el umbral sube con el progreso. El ruido
            // de varias octavas se queda casi todo entre 0,25 y 0,8: el umbral recorre ese tramo para que se llene parejo.
            float k = 0.22f + p * 0.62f;
            float colorFiel = Suave(p * 1.25f);
            float du = tt * 0.035f, dv = tt * 0.012f;
            float escalaU = 2.6f / w, escalaV = 0.45f / h;
            Color32 gris = new Color32((byte)(GrisFrio.r * 255f), (byte)(GrisFrio.g * 255f), (byte)(GrisFrio.b * 255f), 255);
            for (int y = 0; y < h; y++)
            {
                int vy = (int)(((y * escalaV + dv) % 1f) * LadoRuido) % LadoRuido;
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    var o = pxLogo[i];
                    if (o.a == 0) { pxRevelado[i] = new Color32(0, 0, 0, 0); continue; }
                    int ux = (int)(((x * escalaU + du) % 1f) * LadoRuido) % LadoRuido;
                    float n = ruido[vy * LadoRuido + ux];
                    float m = p >= 1f ? 1f : Mathf.Clamp01((k - n) / 0.12f + 0.5f);
                    pxRevelado[i] = new Color32(
                        (byte)Mathf.Lerp(gris.r, o.r, colorFiel), (byte)Mathf.Lerp(gris.g, o.g, colorFiel), (byte)Mathf.Lerp(gris.b, o.b, colorFiel),
                        (byte)(o.a * m));
                }
            }
            revelado.SetPixels32(pxRevelado);
            revelado.Apply();
            if (p >= 1f) reveladoCompleto = true;
        }
    }
}
