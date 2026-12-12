using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Menu
{
    /// <summary>
    /// Hilo menú 2: la letra de la pantalla del monitor del escritorio. Título en Special Elite espaciada y algo cursiva
    /// (como «T H E   F O G» de la referencia); el resto en VT323, la letra de pantalla, en mayúsculas espaciadas. La
    /// opción marcada, dentro de un recuadro fino con un triángulo delante (dibujado: las fuentes no tienen ▶). La letra
    /// tiene un halo de fósforo muy leve, sin brillo de programa moderno. Medidas en proporción a la pantalla del monitor.
    /// </summary>
    public static class PintorMonitor
    {
        /// <summary>Color del fósforo: hueso un poco frío, como el de la referencia.</summary>
        public static readonly Color Fosforo = new Color(0.80f, 0.765f, 0.70f);
        public static readonly Color FosforoTenue = new Color(0.60f, 0.58f, 0.54f);
        public static readonly Color Aviso = new Color(0.72f, 0.33f, 0.26f);

        public static GUIStyle sTitulo, sOpcion, sCabecera, sTexto, sPequeno;
        static float altoHecho = -1f;
        static Texture2D triangulo;
        static readonly Dictionary<GUIStyle, Dictionary<char, float>> anchos = new Dictionary<GUIStyle, Dictionary<char, float>>();
        static readonly GUIContent contenido = new GUIContent();

        /// <summary>Alto de la imagen del escritorio en pantalla (en píxeles): todo se mide con él.</summary>
        public static float H { get; private set; }

        public static void Preparar(float altoLienzo)
        {
            if (sOpcion != null && Mathf.Abs(altoLienzo - altoHecho) < 0.5f) return;
            altoHecho = altoLienzo;
            H = Mathf.Max(200f, altoLienzo);
            anchos.Clear();
            Font maquina = Resources.Load<Font>("Fuentes/SpecialElite-Regular");
            Font pantalla = Resources.Load<Font>("Fuentes/VT323-Regular");
            if (pantalla == null) pantalla = Resources.Load<Font>("Fuentes/BarlowCondensed-Medium");
            sTitulo = Estilo(maquina != null ? maquina : pantalla, Mathf.RoundToInt(H * 0.064f));
            sCabecera = Estilo(pantalla, Mathf.RoundToInt(H * 0.040f));
            sOpcion = Estilo(pantalla, Mathf.RoundToInt(H * 0.036f));
            sTexto = Estilo(pantalla, Mathf.RoundToInt(H * 0.031f));
            sTexto.wordWrap = true;
            sPequeno = Estilo(pantalla, Mathf.Max(10, Mathf.RoundToInt(H * 0.025f)));
        }

        static GUIStyle Estilo(Font f, int tam)
        {
            var s = new GUIStyle(GUI.skin.label) { font = f, fontSize = Mathf.Max(9, tam), richText = false, wordWrap = false, alignment = TextAnchor.MiddleLeft };
            s.normal.textColor = Color.white;
            s.padding = new RectOffset(0, 0, 0, 0);
            s.margin = new RectOffset(0, 0, 0, 0);
            s.clipping = TextClipping.Overflow;
            return s;
        }

        public static float Alto(GUIStyle s) { contenido.text = "ÁgÉ"; return s.CalcHeight(contenido, 4000f); }

        static float AnchoLetra(GUIStyle s, char c)
        {
            Dictionary<char, float> tabla;
            if (!anchos.TryGetValue(s, out tabla)) { tabla = new Dictionary<char, float>(); anchos[s] = tabla; }
            float w;
            if (tabla.TryGetValue(c, out w)) return w;
            // El espacio solo no lo mide bien IMGUI: se mide entre dos letras.
            if (c == ' ') { contenido.text = "I I"; float a = s.CalcSize(contenido).x; contenido.text = "II"; w = a - s.CalcSize(contenido).x; }
            else { contenido.text = c.ToString(); w = s.CalcSize(contenido).x; }
            tabla[c] = w;
            return w;
        }

        /// <summary>Ancho de un texto pintado letra a letra con «sep» píxeles entre letras.</summary>
        public static float AnchoEspaciado(GUIStyle s, string t, float sep)
        {
            if (string.IsNullOrEmpty(t)) return 0f;
            float w = 0f;
            for (int i = 0; i < t.Length; i++) w += AnchoLetra(s, t[i]) + (i < t.Length - 1 ? sep : 0f);
            return w;
        }

        /// <summary>
        /// Texto con las letras separadas, pintado letra a letra. ancla: izquierda, centro o derecha (siempre centrado en
        /// vertical). inclinacion: cursiva fingida (0 = recta), desplazando lo alto hacia la derecha.
        /// </summary>
        public static void TextoEspaciado(Rect r, string t, GUIStyle s, float sep, Color c, float a, TextAnchor ancla, float inclinacion)
        {
            if (string.IsNullOrEmpty(t) || a <= 0.002f || Event.current.type != EventType.Repaint) return;
            float w = AnchoEspaciado(s, t, sep);
            float x = ancla == TextAnchor.MiddleCenter || ancla == TextAnchor.UpperCenter || ancla == TextAnchor.LowerCenter ? r.x + (r.width - w) * 0.5f
                    : ancla == TextAnchor.MiddleRight || ancla == TextAnchor.UpperRight || ancla == TextAnchor.LowerRight ? r.x + r.width - w : r.x;
            x = Mathf.Round(x);
            var antesM = GUI.matrix;
            if (Mathf.Abs(inclinacion) > 0.0001f)
            {
                // x' = x + k·(centro − y): lo alto se va a la derecha, la línea base queda en su sitio.
                float pivote = r.y + r.height * 0.5f;
                var m = Matrix4x4.identity;
                m.m01 = -inclinacion;
                m.m03 = inclinacion * pivote;
                GUI.matrix = antesM * m;
            }
            var previo = GUI.color;
            var al = s.alignment;
            s.alignment = TextAnchor.MiddleLeft;
            GUI.color = new Color(c.r, c.g, c.b, c.a * a);
            for (int i = 0; i < t.Length; i++)
            {
                float lw = AnchoLetra(s, t[i]);
                if (t[i] != ' ') GUI.Label(new Rect(x, r.y, lw + 4f, r.height), t[i].ToString(), s);
                x += lw + sep;
            }
            s.alignment = al;
            GUI.color = previo;
            GUI.matrix = antesM;
        }

        /// <summary>Texto de la pantalla: un halo de fósforo muy tenue (dos copias corridas) y la letra encima.</summary>
        public static void TextoPantalla(Rect r, string t, GUIStyle s, float sep, Color c, float a, TextAnchor ancla, float inclinacion = 0f)
        {
            float o = Mathf.Max(1f, H * 0.0014f);
            TextoEspaciado(new Rect(r.x - o, r.y, r.width, r.height), t, s, sep, c, a * 0.10f, ancla, inclinacion);
            TextoEspaciado(new Rect(r.x + o, r.y, r.width, r.height), t, s, sep, c, a * 0.10f, ancla, inclinacion);
            TextoEspaciado(r, t, s, sep, c, a, ancla, inclinacion);
        }

        /// <summary>Texto con saltos de línea automáticos (avisos y preguntas), sin espaciar, centrado.</summary>
        public static float Parrafo(Rect r, string t, GUIStyle s, Color c, float a)
        {
            if (string.IsNullOrEmpty(t)) return 0f;
            contenido.text = t;
            bool envolver = s.wordWrap; var al = s.alignment;
            s.wordWrap = true; s.alignment = TextAnchor.UpperCenter;
            float alto = s.CalcHeight(contenido, r.width);
            if (Event.current.type == EventType.Repaint && a > 0.002f)
            {
                var previo = GUI.color;
                float o = Mathf.Max(1f, H * 0.0014f);
                GUI.color = new Color(c.r, c.g, c.b, c.a * a * 0.10f);
                GUI.Label(new Rect(r.x - o, r.y, r.width, alto), t, s);
                GUI.Label(new Rect(r.x + o, r.y, r.width, alto), t, s);
                GUI.color = new Color(c.r, c.g, c.b, c.a * a);
                GUI.Label(new Rect(r.x, r.y, r.width, alto), t, s);
                GUI.color = previo;
            }
            s.wordWrap = envolver; s.alignment = al;
            return alto;
        }

        public static float AltoParrafo(string t, GUIStyle s, float ancho)
        {
            if (string.IsNullOrEmpty(t)) return 0f;
            contenido.text = t;
            bool envolver = s.wordWrap; s.wordWrap = true;
            float alto = s.CalcHeight(contenido, ancho);
            s.wordWrap = envolver;
            return alto;
        }

        /// <summary>El recuadro fino de la opción marcada.</summary>
        public static void Recuadro(Rect r, Color c, float a)
        {
            if (Event.current.type != EventType.Repaint || a <= 0.002f) return;
            float g = Mathf.Max(1f, Mathf.Round(H * 0.0026f));
            var previo = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * a);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, g), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x, r.yMax - g, r.width, g), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x, r.y, g, r.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.xMax - g, r.y, g, r.height), Texture2D.whiteTexture);
            GUI.color = previo;
        }

        /// <summary>El triángulo ▶ de delante de la opción marcada, con su centro en «centro» y «alto» de alto.</summary>
        public static void Triangulo(Vector2 centro, float alto, Color c, float a)
        {
            if (Event.current.type != EventType.Repaint || a <= 0.002f) return;
            if (triangulo == null) triangulo = HacerTriangulo();
            float ancho = alto * 0.92f;
            var previo = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * a);
            GUI.DrawTexture(new Rect(Mathf.Round(centro.x - ancho * 0.5f), Mathf.Round(centro.y - alto * 0.5f), ancho, alto), triangulo, ScaleMode.StretchToFill, true);
            GUI.color = previo;
        }

        static Texture2D HacerTriangulo()
        {
            const int n = 32;
            var t = RuidoMenu.Nueva(n, n, "Triángulo del menú", TextureWrapMode.Clamp);
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    // Punta a la derecha: el borde de arriba y el de abajo se juntan en (n, n/2).
                    float fx = (x + 0.5f) / n, fy = (y + 0.5f) / n;
                    float mitad = (1f - fx) * 0.5f;
                    float dentro = Mathf.Clamp01((mitad - Mathf.Abs(fy - 0.5f)) * n * 0.9f + 0.5f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(dentro * 255f));
                }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        /// <summary>Una imagen (logo) con su recorte, sin cambiarle los colores.</summary>
        public static void Imagen(Rect r, Texture2D tex, float[] recorte, float a)
        {
            if (tex == null || Event.current.type != EventType.Repaint || a <= 0.002f) return;
            var previo = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.DrawTextureWithTexCoords(r, tex, RuidoMenu.UV(recorte), true);
            GUI.color = previo;
        }
    }
}
