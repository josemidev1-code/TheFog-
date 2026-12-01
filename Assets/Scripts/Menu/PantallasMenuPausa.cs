using TheFog.Interfaz;
using UnityEngine;

namespace TheFog.Menu
{
    /// <summary>
    /// Hilo vistas 2: cómo se pinta la pausa (Josemi: «el menú de pausa hecho de papel no me convence»). Sin papel ni
    /// recuadros: el juego se queda detrás, congelado, oscuro y desenfocado (FondoPausa, lo pone MenuPausa), y encima
    /// pocas palabras en blanco roto con la letra de máquina de escribir, alineadas a la izquierda. La opción marcada
    /// lleva delante un guion fino que entra deslizándose y se ve más clara; las demás, en gris. Al moverse, un clic
    /// mínimo. Los ajustes, la pregunta y el aviso, igual de sobrios. Las entradas y los rectángulos del ratón, como en el
    /// resto del menú (PantallasMenu). El menú principal sigue con su libreta (PintorMenu).
    /// </summary>
    public partial class PantallasMenu
    {
        static readonly Color pBlanco = new Color(0.847f, 0.824f, 0.769f);       // D8D2C4, el blanco roto de los subtítulos
        static readonly Color pGris = new Color(0.52f, 0.51f, 0.48f);
        static readonly Color pTenue = new Color(0.32f, 0.32f, 0.3f);

        static GUIStyle pTitulo, pOpcion, pTexto, pPie;
        static int pAlto;
        int pMarca = -1; Pantalla pPantalla; float pTMarca;

        static void EstilosPausa()
        {
            if (pOpcion != null && pAlto == Screen.height) return;
            pAlto = Screen.height;
            float h = Mathf.Max(360, Screen.height);
            Font maq = PapelFog.Maquina;
            pTitulo = PEstilo(maq, Mathf.Max(13, Mathf.RoundToInt(h / 44f)));
            pOpcion = PEstilo(maq, Mathf.Max(17, Mathf.RoundToInt(h / 25f)));
            pTexto = PEstilo(maq, Mathf.Max(16, Mathf.RoundToInt(h / 30f)));
            pTexto.wordWrap = true;
            pPie = PEstilo(maq, Mathf.Max(11, Mathf.RoundToInt(h / 56f)));
        }

        static GUIStyle PEstilo(Font f, int tam)
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = tam, richText = false, wordWrap = false, alignment = TextAnchor.MiddleLeft };
            if (f != null) s.font = f;
            s.padding = new RectOffset(0, 0, 0, 0); s.margin = new RectOffset(0, 0, 0, 0);
            s.normal.textColor = Color.white;
            return s;
        }

        /// <summary>«REANUDAR» → «Reanudar». Los textos de servicio vienen en mayúsculas; en la pausa van en minúscula.</summary>
        static string Frase(string t)
        {
            if (string.IsNullOrEmpty(t)) return t;
            string l = t.ToLowerInvariant();
            return char.ToUpperInvariant(l[0]) + l.Substring(1);
        }

        static void PTexto(Rect r, string t, GUIStyle s, Color c, float a, TextAnchor ancla = TextAnchor.MiddleLeft)
        {
            var previo = GUI.color;
            var al = s.alignment;
            s.alignment = ancla;
            float e = Mathf.Max(1f, Screen.height / 540f);
            GUI.color = new Color(0f, 0f, 0f, a * 0.6f);
            GUI.Label(new Rect(r.x + e, r.y + e, r.width, r.height), t, s);
            GUI.color = new Color(c.r, c.g, c.b, a);
            GUI.Label(r, t, s);
            s.alignment = al;
            GUI.color = previo;
        }

        static void PRaya(Rect r, Color c, float a)
        {
            var previo = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, a);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = previo;
        }

        /// <summary>De 0 a 1 en 0,14 s desde que cambió la marcada (el guion entra deslizándose). Al cambiar, el clic.</summary>
        float PMarca(int m)
        {
            if (m != pMarca || pantalla != pPantalla)
            {
                bool mismaPantalla = pantalla == pPantalla && pMarca >= 0;
                pMarca = m; pPantalla = pantalla; pTMarca = Time.unscaledTime;
                if (mismaPantalla) MenuPausa.Clic();
            }
            float t = Mathf.Clamp01((Time.unscaledTime - pTMarca) / 0.14f);
            return 1f - (1f - t) * (1f - t);
        }

        /// <summary>Una opción: el guion fino delante si está marcada, y la palabra.</summary>
        void POpcion(float x, float y, float ho, string t, bool marcada, bool libre, float progreso, float a, out Rect hueco)
        {
            float e = PintorMenu.Escala;
            float w = PintorMenu.Ancho(pOpcion, t);
            float guion = 18f * e;
            float desliza = marcada ? progreso : 0f;
            float xt = x + guion * 0.55f * desliza;
            if (marcada) PRaya(new Rect(x - guion * (1f - desliza) * 0.4f, y + ho * 0.54f, guion * 0.42f * desliza, Mathf.Max(1f, Mathf.Round(1.4f * e))), pBlanco, a * 0.9f);
            Color c = !libre ? pTenue : marcada ? pBlanco : pGris;
            PTexto(new Rect(xt, y, w + 4f, ho), t, pOpcion, c, a * (!libre ? 0.6f : 1f));
            hueco = new Rect(x - 12f * e, y, w + guion + 24f * e, ho);
        }

        void DibujarPausa(string titulo, float alfa)
        {
            PintorMenu.Preparar();
            EstilosPausa();
            float W = Screen.width, H = Screen.height, e = PintorMenu.Escala;
            float x = Mathf.Round(W * 0.1f);
            float a = alfa * Mathf.Clamp01((Time.unscaledTime - tEntra) / 0.2f + 0.25f);
            rects.Clear(); flechasIzq.Clear(); flechasDer.Clear();

            switch (pantalla)
            {
                case Pantalla.Lista:
                case Pantalla.Semilla:
                {
                    float ho = PintorMenu.Alto(pOpcion) * 1.35f;
                    float alto = lista.Count * ho;
                    float y = Mathf.Round(H * 0.5f - alto * 0.5f);
                    float hti = PintorMenu.Alto(pTitulo);
                    PTexto(new Rect(x, y - hti - 22f * e, W, hti), PintorMenu.Espaciado(Frase(titulo).ToLowerInvariant()), pTitulo, pGris, a * 0.8f);
                    float pm = PMarca(marcada);
                    for (int i = 0; i < lista.Count; i++)
                    {
                        Rect hueco;
                        POpcion(x, y, ho, Frase(lista[i].texto), i == marcada, lista[i].libre, pm, a, out hueco);
                        rects.Add(hueco);
                        y += ho;
                    }
                    break;
                }
                case Pantalla.Ajustes: DibujarAjustesPausa(x, a); break;
                case Pantalla.Pregunta: DibujarPreguntaPausa(x, a, pregunta, new[] { d.T("no"), siTexto }); break;
                case Pantalla.Aviso: DibujarPreguntaPausa(x, a, avisoTexto + (string.IsNullOrEmpty(avisoDetalle) ? "" : "\n" + avisoDetalle), new[] { d.T("entendido") }); break;
            }

            // El pie, muy tenue: solo para quien lo busque.
            string pie = d.T(entrada.usaMando ? "pie_mando" : "pie_teclado");
            float hp = PintorMenu.Alto(pPie);
            PTexto(new Rect(x, H - 22f * e - hp, W - 2 * x, hp), pie, pPie, pTenue, a * 0.85f);
        }

        void DibujarAjustesPausa(float x, float a)
        {
            float W = Screen.width, H = Screen.height, e = PintorMenu.Escala;
            float ho = PintorMenu.Alto(pOpcion) * 1.3f;
            float alto = FilasAjustes * ho + ho * 0.4f;
            float y = Mathf.Round(H * 0.5f - alto * 0.5f);
            float hti = PintorMenu.Alto(pTitulo);
            PTexto(new Rect(x, y - hti - 22f * e, W, hti), PintorMenu.Espaciado(Frase(d.T("ajustes_titulo")).ToLowerInvariant()), pTitulo, pGris, a * 0.8f);
            float xv = x + Mathf.Max(300f * e, W * 0.3f), wv = Mathf.Max(200f * e, W * 0.2f);
            float wf = PintorMenu.Ancho(pOpcion, "‹") + 16f * e;
            float pm = PMarca(marcada);
            for (int i = 0; i < FilasAjustes; i++)
            {
                bool m = i == marcada;
                if (i == FilasAjustes - 1) y += ho * 0.4f;
                Rect hueco;
                POpcion(x, y, ho, Frase(d.T(ClavesAjustes[i])), m, true, pm, a, out hueco);
                if (i < FilasAjustes - 1)
                {
                    rects.Add(new Rect(hueco.x, y, xv + wv - hueco.x + 12f * e, ho));
                    var ri = new Rect(xv, y, wf, ho);
                    var rd = new Rect(xv + wv - wf, y, wf, ho);
                    flechasIzq.Add(ri); flechasDer.Add(rd);
                    if (m)
                    {
                        PTexto(ri, "‹", pOpcion, pGris, a * 0.8f, TextAnchor.MiddleCenter);
                        PTexto(rd, "›", pOpcion, pGris, a * 0.8f, TextAnchor.MiddleCenter);
                    }
                    PTexto(new Rect(xv + wf, y, wv - 2 * wf, ho), Frase(Valor(i)), pOpcion, m ? pBlanco : pGris, a, TextAnchor.MiddleCenter);
                }
                else rects.Add(hueco);
                y += ho;
            }
        }

        void DibujarPreguntaPausa(float x, float a, string texto, string[] ops)
        {
            float W = Screen.width, H = Screen.height, e = PintorMenu.Escala;
            float ancho = Mathf.Min(W - 2 * x, 620f * e);
            float ht = pTexto.CalcHeight(new GUIContent(texto ?? ""), ancho);
            float ho = PintorMenu.Alto(pOpcion) * 1.3f;
            float y = Mathf.Round(H * 0.46f - (ht + ho) * 0.5f);
            PTexto(new Rect(x, y, ancho, ht), texto, pTexto, pBlanco, a * 0.95f, TextAnchor.UpperLeft);
            y += ht + 26f * e;
            float xo = x;
            float pm = PMarca(marcada);
            for (int i = 0; i < ops.Length; i++)
            {
                Rect hueco;
                string t = Frase(ops[i]);
                POpcion(xo, y, ho, t, i == marcada, true, pm, a, out hueco);
                rects.Add(hueco);
                xo += hueco.width + 40f * e;
            }
        }
    }
}
