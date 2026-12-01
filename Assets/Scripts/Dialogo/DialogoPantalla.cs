using System.Collections.Generic;
using TheFog.Entorno;
using UnityEngine;

namespace TheFog.Dialogo
{
    /// <summary>
    /// Vista de serie de las conversaciones, con el aspecto de la interfaz del bosque.
    /// Las líneas van por BosqueInterfaz (subtítulo con hablante y etiqueta de origen; pensamientos de Daniel sin caja),
    /// así salen igual que el resto del juego. Las opciones las dibuja este componente: un panel del kit («UI/fog/panel»)
    /// encima de la caja del subtítulo, con la marcada en ámbar y el puntero rojo, y el pie de teclas debajo.
    /// Sin BosqueInterfaz en el anfitrión (otra escena), dibuja también la línea, en una caja sencilla.
    /// No lee teclas: eso lo hace DialogoReproductor.
    /// </summary>
    public class DialogoPantalla : MonoBehaviour, IDialogoVista
    {
        public static DialogoPantalla Crear(GameObject anfitrion)
        {
            var p = anfitrion.GetComponent<DialogoPantalla>();
            return p != null ? p : anfitrion.AddComponent<DialogoPantalla>();
        }

        /// <summary>Altura (fracción de la pantalla) del borde inferior del panel de opciones.</summary>
        public float bordeInferior = 0.66f;

        BosqueInterfaz ui;
        bool uiBuscada;

        readonly List<string> opciones = new List<string>();
        int marcada;
        string pie;
        bool hayOpciones;
        float tOpciones;
        float queda = -1f;          // tiempo para elegir (1 → 0); negativo = sin tiempo

        // Línea propia (solo sin BosqueInterfaz).
        string lineaHabla, lineaTexto;
        float lineaSale;

        // Mismos colores que BosqueInterfaz.
        static Color Hex(int rgb, float alfa = 1f)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alfa);
        }
        static readonly Color cTexto = Hex(0xD4CEC0), cResaltado = Hex(0xE3DFD6), cApagado = Hex(0x92929A), cAmbar = Hex(0xE8B565),
                              cRojo = Hex(0xD63929), cSombra = Hex(0x0A0A09, 0.85f), cRespaldo = Hex(0x181810, 0.9f), cFilete = Hex(0xC6AD94);

        BosqueInterfaz Ui
        {
            get
            {
                if (!uiBuscada || ui == null) { ui = GetComponent<BosqueInterfaz>(); uiBuscada = true; }
                return ui;
            }
        }

        // ------------------------------------------------------------ IDialogoVista

        public void MostrarLinea(string hablante, string texto, string origen, bool pensamiento, float segundos)
        {
            var i = Ui;
            if (i != null)
            {
                if (pensamiento) i.Pensar(texto, segundos);
                else i.Subtitulo(hablante, texto, segundos, string.IsNullOrEmpty(origen) ? null : origen);
                return;
            }
            lineaHabla = pensamiento ? null : hablante;
            lineaTexto = texto;
            lineaSale = Time.time + Mathf.Max(0.3f, segundos);
        }

        public void QuitarLinea()
        {
            var i = Ui;
            if (i != null) i.QuitarSubtitulo();
            lineaTexto = null;
        }

        public void MostrarOpciones(IList<string> textos, int marcada, string pie)
        {
            opciones.Clear();
            if (textos != null) foreach (var t in textos) opciones.Add(t ?? string.Empty);
            if (!hayOpciones) tOpciones = Time.time;
            hayOpciones = opciones.Count > 0;
            this.marcada = Mathf.Clamp(marcada, 0, Mathf.Max(0, opciones.Count - 1));
            this.pie = pie;
        }

        public void QuitarOpciones()
        {
            hayOpciones = false;
            opciones.Clear();
            queda = -1f;
        }

        public void TiempoOpciones(float queda) { this.queda = queda; }

        // ------------------------------------------------------------ Estilos

        int e = 1;
        int anchoHecho, altoHecho;
        GUIStyle sOpcion, sNumero, sPie, sHabla;
        Font fuenteHud, fuenteTitulo;
        bool fuentesBuscadas;
        readonly GUIContent medida = new GUIContent();

        void Preparar()
        {
            if (sOpcion != null && anchoHecho == Screen.width && altoHecho == Screen.height) return;
            anchoHecho = Screen.width; altoHecho = Screen.height;
            float h = Screen.height;
            e = Mathf.Max(1, Mathf.FloorToInt(h / 240f));
            if (!fuentesBuscadas)
            {
                fuentesBuscadas = true;
                fuenteHud = UiFog.Fuente(null, "BarlowCondensed-Medium");
                fuenteTitulo = UiFog.Fuente(null, "BarlowCondensed-SemiBold");
            }
            sOpcion = Estilo(fuenteHud, Mathf.Max(16, Mathf.RoundToInt(h / 34f)));
            sNumero = Estilo(fuenteTitulo, Mathf.Max(16, Mathf.RoundToInt(h / 34f)));
            sPie = Estilo(fuenteHud, Mathf.Max(13, Mathf.RoundToInt(h / 50f)));
            sHabla = Estilo(fuenteTitulo, Mathf.Max(14, Mathf.RoundToInt(h / 40f)));
        }

        static GUIStyle Estilo(Font fuente, int tam)
        {
            var s = new GUIStyle(GUI.skin.label);
            if (fuente != null) s.font = fuente;
            s.fontSize = tam;
            s.fontStyle = FontStyle.Normal;
            s.richText = false;
            s.wordWrap = false;
            s.clipping = TextClipping.Overflow;
            s.alignment = TextAnchor.UpperLeft;
            s.padding = new RectOffset(0, 0, 0, 0);
            s.margin = new RectOffset(0, 0, 0, 0);
            s.border = new RectOffset(0, 0, 0, 0);
            s.normal.background = null;
            return s;
        }

        float Alto(GUIStyle s, string t, float ancho)
        {
            if (string.IsNullOrEmpty(t)) return 0f;
            s.wordWrap = true;
            medida.text = t;
            return Mathf.Ceil(s.CalcHeight(medida, ancho));
        }

        float Ancho(GUIStyle s, string t)
        {
            if (string.IsNullOrEmpty(t)) return 0f;
            s.wordWrap = false;
            medida.text = t;
            return Mathf.Ceil(s.CalcSize(medida).x);
        }

        static Rect R(float x, float y, float w, float h)
        {
            return new Rect(Mathf.Round(x), Mathf.Round(y), Mathf.Round(w), Mathf.Round(h));
        }

        // ------------------------------------------------------------ Dibujo

        void Caja(Rect r, Color c)
        {
            if (c.a <= 0.003f) return;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void Texto(Rect r, string t, GUIStyle s, Color c, float alfa, TextAnchor ancla, bool envolver)
        {
            if (string.IsNullOrEmpty(t) || alfa <= 0.003f || s == null) return;
            s.alignment = ancla;
            s.wordWrap = envolver;
            float d = Mathf.Clamp(Mathf.Round(s.fontSize / 18f), 1f, e);
            s.normal.textColor = new Color(cSombra.r, cSombra.g, cSombra.b, cSombra.a * alfa * alfa);
            GUI.Label(new Rect(r.x + d, r.y + d, r.width, r.height), t, s);
            s.normal.textColor = new Color(c.r, c.g, c.b, c.a * alfa);
            GUI.Label(r, t, s);
        }

        void Marco(string ruta, int borde, Rect r, float alfa)
        {
            var estilo = UiFog.Marco(ruta, borde, borde, borde, borde, e);
            if (estilo != null)
            {
                GUI.color = new Color(1f, 1f, 1f, alfa);
                GUI.Box(r, GUIContent.none, estilo);
                GUI.color = Color.white;
                return;
            }
            Caja(r, new Color(cRespaldo.r, cRespaldo.g, cRespaldo.b, cRespaldo.a * alfa));
            Color f = new Color(cFilete.r, cFilete.g, cFilete.b, alfa);
            Caja(new Rect(r.x, r.y, r.width, e), f);
            Caja(new Rect(r.x, r.yMax - e, r.width, e), f);
            Caja(new Rect(r.x, r.y, e, r.height), f);
            Caja(new Rect(r.xMax - e, r.y, e, r.height), f);
        }

        void OnGUI()
        {
            GUI.depth = -10;                  // por encima de BosqueInterfaz (que va a 0)
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            bool lineaPropia = Ui == null && lineaTexto != null && Time.time < lineaSale;
            if (!hayOpciones && !lineaPropia) return;
            Preparar();
            Color antes = GUI.color;
            GUI.color = Color.white;
            float w = Screen.width, h = Screen.height;
            if (lineaPropia) DibujaLinea(w, h);
            if (hayOpciones) DibujaOpciones(w, h);
            GUI.color = antes;
        }

        void DibujaOpciones(float w, float h)
        {
            float alfa = Mathf.Clamp01((Time.time - tOpciones) / 0.2f);
            float ancho = Mathf.Round(Mathf.Min(Mathf.Min(260 * e, 0.66f * w), w - 12 * e));
            float m = 6 * e;
            float hNum = Mathf.Ceil(sNumero.lineHeight);
            float anchoNum = Mathf.Max(Ancho(sNumero, "4"), hNum * 0.5f) + 4 * e;
            float x0 = m + 6 * e;                       // sangría del puntero
            float anchoTexto = ancho - x0 - anchoNum - m;

            float alto = m;
            var altos = new float[opciones.Count];
            for (int i = 0; i < opciones.Count; i++)
            {
                altos[i] = Mathf.Max(hNum, Alto(sOpcion, opciones[i], anchoTexto));
                alto += altos[i] + (i < opciones.Count - 1 ? 2 * e : 0f);
            }
            float hPie = string.IsNullOrEmpty(pie) ? 0f : Mathf.Ceil(sPie.lineHeight);
            if (hPie > 0f) alto += 3 * e + hPie;
            bool conTiempo = queda >= 0f;
            if (conTiempo) alto += 3 * e + e;
            alto += m;

            float y1 = Mathf.Min(h * bordeInferior, h - 4 * e);
            Rect r = R((w - ancho) * 0.5f, y1 - alto, ancho, alto);
            Caja(new Rect(r.x, r.y + e, r.width, r.height - 2 * e), new Color(0f, 0f, 0f, 0.45f * alfa));
            Marco("UI/fog/panel", 5, r, alfa);

            float y = r.y + m;
            int ep = Mathf.Max(1, (e + 1) / 2);
            for (int i = 0; i < opciones.Count; i++)
            {
                bool sel = i == marcada;
                if (sel)
                {
                    var puntero = UiFog.Textura("UI/fog/pointer");
                    Rect rp = R(r.x + m, y + (hNum - 11 * ep) * 0.5f, 6 * ep, 11 * ep);
                    if (puntero != null)
                    {
                        GUI.color = new Color(1f, 1f, 1f, alfa);
                        GUI.DrawTexture(rp, puntero, ScaleMode.StretchToFill, true);
                        GUI.color = Color.white;
                    }
                    else Caja(R(r.x + m, y + hNum * 0.5f - ep, 4 * ep, 2 * ep), new Color(cRojo.r, cRojo.g, cRojo.b, alfa));
                }
                Color c = sel ? cAmbar : cTexto;
                float a = sel ? alfa : alfa * 0.8f;
                Texto(R(r.x + x0, y, anchoNum, hNum), (i + 1).ToString(), sNumero, sel ? cAmbar : cApagado, a, TextAnchor.UpperLeft, false);
                Texto(R(r.x + x0 + anchoNum, y, anchoTexto, altos[i]), opciones[i], sOpcion, sel ? cResaltado : c, a, TextAnchor.UpperLeft, true);
                y += altos[i] + 2 * e;
            }
            if (hPie > 0f)
                Texto(R(r.x + m, r.yMax - m - hPie - (conTiempo ? 4 * e : 0f), r.width - 2 * m, hPie), pie, sPie, cApagado, alfa, TextAnchor.UpperCenter, false);
            if (conTiempo)
            {
                // La prisa: una raya que se consume desde los lados hacia el centro. Al final, roja.
                float total = r.width - 2 * m;
                float largo = Mathf.Round(total * Mathf.Clamp01(queda));
                Color c = queda < 0.3f ? cRojo : cApagado;
                Caja(R(r.x + m + (total - largo) * 0.5f, r.yMax - m - e, largo, e), new Color(c.r, c.g, c.b, alfa * 0.9f));
            }
        }

        /// <summary>Solo sin BosqueInterfaz: una caja sencilla abajo con el hablante y el texto.</summary>
        void DibujaLinea(float w, float h)
        {
            float ancho = Mathf.Round(Mathf.Min(300 * e, 0.72f * w));
            float m = 5 * e;
            float hHabla = string.IsNullOrEmpty(lineaHabla) ? 0f : Mathf.Ceil(sHabla.lineHeight);
            float hTexto = Alto(sOpcion, lineaTexto, ancho - 2 * m);
            float alto = m + hHabla + hTexto + m;
            Rect r = R((w - ancho) * 0.5f, h - 22 * e - alto, ancho, alto);
            Caja(new Rect(r.x, r.y + e, r.width, r.height - 2 * e), new Color(0f, 0f, 0f, 0.5f));
            Marco("UI/fog/panel", 5, r, 1f);
            if (hHabla > 0f) Texto(R(r.x + m, r.y + m, r.width - 2 * m, hHabla), lineaHabla, sHabla, cAmbar, 1f, TextAnchor.UpperCenter, false);
            Texto(R(r.x + m, r.y + m + hHabla, r.width - 2 * m, hTexto), lineaTexto, sOpcion, cResaltado, 1f, TextAnchor.UpperCenter, true);
        }
    }
}
