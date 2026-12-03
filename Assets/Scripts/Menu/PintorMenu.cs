using TheFog.Entorno;
using TheFog.Interfaz;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheFog.Menu
{
    /// <summary>
    /// Hilo menú: cómo se pinta el menú (IMGUI, como el resto de la interfaz del juego). Nada de paneles ni botones de
    /// serie: letra sobre la imagen, con grano de película, viñeta y un poco de temblor de luz. Paleta de la pausa del
    /// bosque: hueso cálido para lo marcado, gris sucio para lo demás. El título, en serif cursiva del sistema.
    /// Hilo interfaz (VISTAS_E_INTERFAZ.md, apartado 4): las opciones van en hojas de la libreta de Daniel, a mano, con la
    /// marcada rodeada a lápiz; el título, a máquina (dos fuentes: máquina y manuscrita).
    /// </summary>
    public static class PintorMenu
    {
        public static readonly Color Calido = new Color(0.851f, 0.710f, 0.557f);     // D9B58E, el de la pausa del bosque
        public static readonly Color Hueso = new Color(0.80f, 0.77f, 0.70f);
        public static readonly Color Gris = new Color(0.56f, 0.56f, 0.53f);
        public static readonly Color Apagado = new Color(0.33f, 0.33f, 0.31f);
        public static readonly Color Rojo = new Color(0.62f, 0.20f, 0.16f);

        public static GUIStyle sTitulo, sOpcion, sDetalle, sPie, sTexto, sCabecera;
        /// <summary>Hilo interfaz: la letra de Daniel en las hojas del menú.</summary>
        public static GUIStyle sMano, sManoDetalle, sManoTexto;
        static int altoHecho;
        static Texture2D grano, vineta;
        static readonly System.Random azar = new System.Random(1987);
        static float granoU, granoV, tGrano;

        public static float Escala { get; private set; }

        public static void Preparar()
        {
            if (sOpcion != null && altoHecho == Screen.height) return;
            altoHecho = Screen.height;
            float h = Mathf.Max(360, Screen.height);
            Escala = h / 720f;
            Font barlow = Resources.Load<Font>("Fuentes/BarlowCondensed-Medium");
            Font barlowB = Resources.Load<Font>("Fuentes/BarlowCondensed-SemiBold");
            // Hilo interfaz: el título, a máquina (antes, serif cursiva del sistema).
            Font serif = PapelFog.Maquina;
            sTitulo = Estilo(serif != null ? serif : barlowB, Mathf.RoundToInt(h / 8.5f));
            sCabecera = Estilo(serif != null ? serif : barlowB, Mathf.RoundToInt(h / 17f));
            Font mano = PapelFog.Manuscrita;
            float k = PapelFog.Tam(Letra.Daniel);
            sMano = Estilo(mano, Mathf.Max(17, Mathf.RoundToInt(h / 24f * k)));
            sManoDetalle = Estilo(mano, Mathf.Max(13, Mathf.RoundToInt(h / 40f * k)));
            sManoTexto = Estilo(mano, Mathf.Max(16, Mathf.RoundToInt(h / 28f * k)));
            sManoTexto.wordWrap = true;
            sOpcion = Estilo(barlowB, Mathf.Max(16, Mathf.RoundToInt(h / 26f)));
            sDetalle = Estilo(barlow, Mathf.Max(13, Mathf.RoundToInt(h / 46f)));
            sPie = Estilo(barlow, Mathf.Max(12, Mathf.RoundToInt(h / 52f)));
            sTexto = Estilo(barlow, Mathf.Max(16, Mathf.RoundToInt(h / 30f)));
            sTexto.wordWrap = true;
        }

        static GUIStyle Estilo(Font f, int tam)
        {
            var s = new GUIStyle(GUI.skin.label) { font = f, fontSize = tam, richText = false, wordWrap = false, alignment = TextAnchor.MiddleLeft };
            s.normal.textColor = Color.white;
            s.padding = new RectOffset(0, 0, 0, 0);
            s.margin = new RectOffset(0, 0, 0, 0);
            return s;
        }

        public static float Alto(GUIStyle s) { return s.CalcHeight(new GUIContent("Ág"), 1000f); }
        public static float Ancho(GUIStyle s, string t) { return s.CalcSize(new GUIContent(t ?? "")).x; }

        /// <summary>Letras separadas (como la pausa del bosque): «A J U S T E S».</summary>
        public static string Espaciado(string t)
        {
            if (string.IsNullOrEmpty(t)) return t;
            var sb = new System.Text.StringBuilder(t.Length * 2);
            for (int i = 0; i < t.Length; i++) { if (i > 0) sb.Append(t[i] == ' ' || t[i - 1] == ' ' ? "" : " "); sb.Append(t[i]); }
            return sb.ToString();
        }

        public static void Texto(Rect r, string t, GUIStyle s, Color c, float a, TextAnchor ancla = TextAnchor.MiddleLeft)
        {
            var previo = GUI.color;
            var al = s.alignment;
            s.alignment = ancla;
            // Una sombra corrida un pixel: la letra no flota limpia sobre la imagen.
            GUI.color = new Color(0f, 0f, 0f, a * 0.7f);
            GUI.Label(new Rect(r.x + Mathf.Max(1f, Escala), r.y + Mathf.Max(1f, Escala), r.width, r.height), t, s);
            GUI.color = new Color(c.r, c.g, c.b, c.a * a);
            GUI.Label(r, t, s);
            s.alignment = al;
            GUI.color = previo;
        }

        public static void Velo(float a, Color c)
        {
            if (a <= 0.001f) return;
            var previo = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, a);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previo;
        }

        /// <summary>Hilo interfaz: una hoja de la libreta (cuadriculada, sin girar para que el ratón acierte), con su sombra.</summary>
        public static void Hoja(Rect r, float a, int semilla)
        {
            var antes = PapelFog.Hoja(r, TipoPapel.Libreta, semilla, 0f, a, Color.white);
            GUI.matrix = antes;
        }

        /// <summary>Hilo interfaz: escrito a lápiz en la hoja, sin sombra.</summary>
        public static void Mano(Rect r, string t, GUIStyle s, Color c, float a, TextAnchor ancla = TextAnchor.MiddleLeft)
        {
            var al = s.alignment; var envolver = s.wordWrap;
            PapelFog.Escribir(r, t, s, Letra.Daniel, c, a, ancla, envolver);
            s.alignment = al;
        }

        /// <summary>Una raya fina (la marca de la opción elegida, los separadores).</summary>
        public static void Raya(Rect r, Color c, float a)
        {
            var previo = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, a);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = previo;
        }

        /// <summary>Grano de película y viñeta por encima de todo lo del menú.</summary>
        public static void Grano(float fuerza)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (grano == null) grano = HacerGrano();
            if (vineta == null) vineta = HacerVineta();
            float w = Screen.width, h = Screen.height;
            var previo = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.85f);
            GUI.DrawTexture(new Rect(0, 0, w, h), vineta, ScaleMode.StretchToFill, true);
            if (Time.unscaledTime > tGrano)
            {
                tGrano = Time.unscaledTime + 1f / 24f;          // el grano va a 24 imágenes por segundo, como la película
                granoU = (float)azar.NextDouble(); granoV = (float)azar.NextDouble();
            }
            float t = 2f * Mathf.Max(1f, Escala) * 128f;
            GUI.color = new Color(1f, 1f, 1f, fuerza);
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, w, h), grano, new Rect(granoU, granoV, w / t, h / t));
            GUI.color = previo;
        }

        static Texture2D HacerGrano()
        {
            var t = new Texture2D(128, 128, TextureFormat.RGBA32, false) { name = "Grano menú", hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            var r = new System.Random(11);
            var px = new Color32[128 * 128];
            for (int i = 0; i < px.Length; i++)
            {
                byte v = (byte)r.Next(256);
                byte a = (byte)(r.NextDouble() < 0.5 ? 0 : 60 + r.Next(120));
                px[i] = new Color32(v, (byte)(v * 0.97f), (byte)(v * 0.9f), a);
            }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        static Texture2D HacerVineta()
        {
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Viñeta menú", hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy);
                    float a = Mathf.Clamp01((d - 0.45f) / 0.75f);
                    px[y * n + x] = new Color32(6, 7, 5, (byte)(a * a * 235f));
                }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        /// <summary>La luz tiembla un poco (una bombilla con poca corriente), nunca a golpes.</summary>
        public static float Temblor(float semilla)
        {
            float t = Time.unscaledTime;
            float n = Mathf.PerlinNoise(t * 0.9f, semilla) * 0.6f + Mathf.PerlinNoise(t * 7f, semilla + 3f) * 0.4f;
            return Mathf.Lerp(0.82f, 1f, n);
        }
    }

    /// <summary>Hilo menú: la entrada del menú con teclado, ratón y mando (Input System). Se lee en Update.</summary>
    public class EntradaMenu
    {
        public bool arriba, abajo, izquierda, derecha, aceptar, volver, f8;
        public bool clic, ratonMovido;
        public Vector2 raton;               // coordenadas de GUI (origen arriba a la izquierda)
        public bool usaMando;
        float tRepite;
        int dirPalanca;
        Vector2 ratonAntes;

        // Coordinador, 2/12/2026: la posición del ratón en coordenadas de GUI, tomada de Event.current en el OnGUI del
        // menú. Es el mismo espacio en el que se apuntan los rectángulos de las opciones; con Screen y Mouse.position no
        // coincidía en el editor (escala de la vista Game, pantallas con escalado de Windows) y el clic caía en la opción
        // de al lado.
        /// <summary>Qué control produjo la última acción (para la consola del editor).</summary>
        public string origen = "";
        public static Vector2 RatonGUI;
        public static int FotogramaGUI = -100;
        public static void ApuntarRatonGUI()
        {
            var ev = Event.current;
            if (ev == null) return;
            RatonGUI = ev.mousePosition;
            FotogramaGUI = Time.frameCount;
        }

        public void Leer(bool startVuelve)
        {
            var k = Keyboard.current; var g = Gamepad.current; var m = Mouse.current;
            arriba = abajo = izquierda = derecha = aceptar = volver = f8 = clic = ratonMovido = false;
            if (k != null)
            {
                arriba = k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame;
                abajo = k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame;
                izquierda = k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame;
                derecha = k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame;
                aceptar = k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame;
                volver = k.escapeKey.wasPressedThisFrame;
                f8 = k.f8Key.wasPressedThisFrame;
                if (arriba || abajo || izquierda || derecha || aceptar || volver) { usaMando = false; origen = "teclado " + k.displayName; }
            }
            if (g != null)
            {
                bool ga = g.dpad.up.wasPressedThisFrame, gb = g.dpad.down.wasPressedThisFrame, gi = g.dpad.left.wasPressedThisFrame, gd = g.dpad.right.wasPressedThisFrame;
                // La palanca izquierda, con repetición si se mantiene.
                Vector2 p = g.leftStick.ReadValue();
                int dir = p.y > 0.6f ? 1 : p.y < -0.6f ? 2 : p.x < -0.6f ? 3 : p.x > 0.6f ? 4 : 0;
                if (dir == 0) dirPalanca = 0;
                else if (dir != dirPalanca || Time.unscaledTime >= tRepite)
                {
                    tRepite = Time.unscaledTime + (dir != dirPalanca ? 0.38f : 0.12f);
                    dirPalanca = dir;
                    ga |= dir == 1; gb |= dir == 2; gi |= dir == 3; gd |= dir == 4;
                }
                bool gAcepta = g.buttonSouth.wasPressedThisFrame, gVuelve = g.buttonEast.wasPressedThisFrame || (startVuelve && g.startButton.wasPressedThisFrame);
                if (ga || gb || gi || gd || gAcepta || gVuelve)
                {
                    usaMando = true;
                    origen = "mando «" + g.displayName + "» " + (gAcepta ? "A" : gVuelve ? "B/start" : dir != 0 ? "palanca " + p : "cruceta");
                }
                arriba |= ga; abajo |= gb; izquierda |= gi; derecha |= gd; aceptar |= gAcepta; volver |= gVuelve;
            }
            if (m != null)
            {
                Vector2 pos = m.position.ReadValue();
                raton = Time.frameCount - FotogramaGUI <= 2 ? RatonGUI : new Vector2(pos.x, Screen.height - pos.y);
                ratonMovido = (raton - ratonAntes).sqrMagnitude > 4f;
                ratonAntes = raton;
                clic = m.leftButton.wasPressedThisFrame;
                if (clic) origen = "ratón " + m.displayName;
                if (ratonMovido || clic) usaMando = false;
            }
        }
    }
}
