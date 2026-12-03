using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Menu
{
    /// <summary>
    /// Hilo menú 2: las pantallas del menú principal pintadas dentro del monitor del escritorio (la lista, OPCIONES, las
    /// preguntas, los avisos, la semilla, y para MenuPrincipal los créditos y los avisos largos de finales.json). Mismo
    /// estilo en todas: VT323 en mayúsculas espaciadas, recuadro fino y ▶ en lo marcado, deslizadores como barras de
    /// terminal y conmutadores como [X] / [ ]. La entrada (teclado, ratón, mando) es la de siempre de PantallasMenu: aquí
    /// solo se pinta y se apuntan los rectángulos del ratón en el mismo orden que el dibujo de la libreta.
    /// Solo se usa si Monitor tiene valor (el menú principal); la pausa sigue con su dibujo.
    /// </summary>
    public partial class PantallasMenu
    {
        /// <summary>Hilo menú 2: el cristal del monitor en pantalla. Con valor, Dibujar pinta ahí y con este estilo.</summary>
        public Rect? Monitor;

        /// <summary>Hilo menú 2: para que el menú sepa cuándo cambia de pantalla (corte de tubo) o de opción (tecla).</summary>
        public int ClavePantalla { get { return (int)pantalla; } }
        public int Marcada { get { return marcada; } }
        public EntradaMenu Entrada { get { return entrada; } }
        /// <summary>Hilo menú 2: un valor de OPCIONES ha cambiado este fotograma (para la tecla).</summary>
        public bool RatonSobreAlgo
        {
            get
            {
                for (int i = 0; i < rects.Count; i++) if (rects[i].Contains(entrada.raton)) return true;
                return false;
            }
        }

        // Medidas en proporción a la pantalla del monitor (sacadas de menu_referencia.png).
        const float YTitulo = 0.2336f, YPrimera = 0.423f, YLimite = 0.87f, AnchoRecuadro = 0.531f;

        static float Hl(Rect r) { return r.height / 0.5505f; }      // alto de la imagen entera

        void DibujarMonitor(Rect r, string titulo, float alfa)
        {
            float H = Hl(r);
            PintorMonitor.Preparar(H);
            float a = alfa;
            rects.Clear(); flechasIzq.Clear(); flechasDer.Clear();
            switch (pantalla)
            {
                case Pantalla.Lista:
                    TituloMonitor(r, titulo, a);
                    ListaMonitor(r, a);
                    break;
                case Pantalla.Semilla:
                    TituloMonitor(r, titulo, a * 0.5f);
                    SemillaMonitor(r, a);
                    break;
                case Pantalla.Ajustes: AjustesMonitor(r, a); break;
                case Pantalla.Pregunta: PreguntaMonitor(r, pregunta, null, new[] { d.T("no"), siTexto }, a); break;
                case Pantalla.Aviso: PreguntaMonitor(r, avisoTexto, avisoDetalle, new[] { d.T("entendido") }, a); break;
            }
            if (modo == Modo.Principal && AjustesJuego.SemillaFija > 0 && pantalla != Pantalla.Semilla)
            {
                float hp = PintorMonitor.Alto(PintorMonitor.sPequeno);
                PintorMonitor.TextoEspaciado(new Rect(r.x, r.y + r.height * 0.885f - hp * 0.5f, r.width * 0.9f, hp), d.T("semilla_fijada", AjustesJuego.SemillaFija),
                    PintorMonitor.sPequeno, 1f, PintorMonitor.Aviso, a * 0.7f, TextAnchor.MiddleRight, 0f);
            }
        }

        static void TituloMonitor(Rect r, string titulo, float a)
        {
            float H = Hl(r), ht = PintorMonitor.Alto(PintorMonitor.sTitulo);
            PintorMonitor.TextoPantalla(new Rect(r.x, r.y + r.height * YTitulo - ht * 0.5f, r.width, ht), (titulo ?? "").Replace(" ", "  "),
                PintorMonitor.sTitulo, H * 0.022f, PintorMonitor.Fosforo, a, TextAnchor.MiddleCenter, 0.18f);
        }

        static void CabeceraMonitor(Rect r, string texto, float a)
        {
            float H = Hl(r), ht = PintorMonitor.Alto(PintorMonitor.sCabecera);
            PintorMonitor.TextoPantalla(new Rect(r.x, r.y + r.height * 0.20f - ht * 0.5f, r.width, ht), texto,
                PintorMonitor.sCabecera, H * 0.010f, PintorMonitor.Fosforo, a, TextAnchor.MiddleCenter);
        }

        /// <summary>Una opción centrada; si va marcada, dentro del recuadro con el triángulo. Devuelve su rectángulo.</summary>
        static Rect OpcionMonitor(Rect r, float yCentro, float anchoCaja, string texto, GUIStyle s, bool marcada, bool libre, float a)
        {
            float H = Hl(r);
            float ho = PintorMonitor.Alto(s);
            float sep = H * 0.0045f;
            float wt = PintorMonitor.AnchoEspaciado(s, texto, sep);
            float wc = Mathf.Max(anchoCaja, wt + H * 0.11f);
            float hc = H * 0.052f;
            var caja = new Rect(Mathf.Round(r.center.x - wc * 0.5f), Mathf.Round(yCentro - hc * 0.5f), Mathf.Round(wc), Mathf.Round(hc));
            float ao = !libre ? 0.32f : marcada ? 1f : 0.82f;
            PintorMonitor.TextoPantalla(new Rect(r.x, yCentro - ho * 0.5f, r.width, ho), texto, s, sep, PintorMonitor.Fosforo, a * ao, TextAnchor.MiddleCenter);
            if (marcada)
            {
                PintorMonitor.Recuadro(caja, PintorMonitor.Fosforo, a * 0.9f);
                PintorMonitor.Triangulo(new Vector2(caja.x + H * 0.026f, yCentro), H * 0.022f, PintorMonitor.Fosforo, a);
            }
            return caja;
        }

        void ListaMonitor(Rect r, float a)
        {
            float H = Hl(r);
            int detalles = 0;
            for (int i = 0; i < lista.Count; i++) if (!string.IsNullOrEmpty(lista[i].detalle)) detalles++;
            float huecos = Mathf.Max(1f, lista.Count - 1 + detalles * 0.75f);
            float paso = Mathf.Min(r.height * 0.089f, (r.height * (YLimite - YPrimera)) / huecos);
            float y = r.y + r.height * YPrimera;
            float hd = PintorMonitor.Alto(PintorMonitor.sPequeno);
            for (int i = 0; i < lista.Count; i++)
            {
                var o = lista[i];
                bool m = i == marcada;
                var caja = OpcionMonitor(r, y, r.width * AnchoRecuadro, o.texto, PintorMonitor.sOpcion, m, o.libre, a);
                var zona = caja;
                if (!string.IsNullOrEmpty(o.detalle))
                {
                    float yd = y + PintorMonitor.Alto(PintorMonitor.sOpcion) * 0.5f + hd * 0.55f;
                    PintorMonitor.TextoEspaciado(new Rect(r.x, yd - hd * 0.5f, r.width, hd), o.detalle, PintorMonitor.sPequeno, H * 0.0015f,
                        PintorMonitor.FosforoTenue, a * (m ? 0.9f : 0.6f), TextAnchor.MiddleCenter, 0f);
                    zona = Rect.MinMaxRect(caja.xMin, caja.yMin, caja.xMax, yd + hd * 0.5f);
                    y += paso * 0.75f;
                }
                rects.Add(zona);
                y += paso;
            }
        }

        // ---- OPCIONES: 0 volumen, 1 sensibilidad, 2 pantalla completa, 3 resolución, 4 brillo, 5 subtítulos, 6 volver

        void AjustesMonitor(Rect r, float a)
        {
            float H = Hl(r);
            string cab = d.T("opciones_titulo");
            CabeceraMonitor(r, cab == "opciones_titulo" ? d.T("ajustes_titulo") : cab, a);
            var s = PintorMonitor.sTexto;
            float ho = PintorMonitor.Alto(s), sep = H * 0.0035f;
            float x0 = r.x + r.width * 0.09f, x1 = r.xMax - r.width * 0.08f;
            float xv = r.x + r.width * 0.51f;
            float paso = r.height * 0.071f;
            float y = r.y + r.height * 0.33f;
            for (int i = 0; i < FilasAjustes; i++)
            {
                bool m = i == marcada;
                float am = m ? 1f : 0.8f;
                if (i == FilasAjustes - 1) y += paso * 0.3f;
                var fila = new Rect(x0 - H * 0.045f, y - H * 0.024f, (x1 - x0) + H * 0.06f, H * 0.048f);
                if (i == FilasAjustes - 1)
                {
                    var caja = OpcionMonitor(r, y, r.width * 0.3f, d.T(ClavesAjustes[i]), s, m, true, a);
                    rects.Add(caja);
                    break;
                }
                rects.Add(fila);
                PintorMonitor.TextoPantalla(new Rect(x0, y - ho * 0.5f, xv - x0, ho), d.T(ClavesAjustes[i]), s, sep, PintorMonitor.Fosforo, a * am, TextAnchor.MiddleLeft);
                Rect izq, der;
                ValorMonitor(i, new Rect(xv, y - ho * 0.5f, x1 - xv, ho), s, a * am, out izq, out der);
                flechasIzq.Add(izq); flechasDer.Add(der);
                if (m)
                {
                    PintorMonitor.Recuadro(fila, PintorMonitor.Fosforo, a * 0.85f);
                    PintorMonitor.Triangulo(new Vector2(fila.x + H * 0.022f, y), H * 0.019f, PintorMonitor.Fosforo, a);
                }
                y += paso;
            }
            string pie = d.T(entrada.usaMando ? "pie_mando" : "pie_teclado");
            float hp = PintorMonitor.Alto(PintorMonitor.sPequeno);
            PintorMonitor.TextoEspaciado(new Rect(r.x, r.y + r.height * 0.87f - hp * 0.5f, r.width, hp), pie, PintorMonitor.sPequeno, 0f,
                PintorMonitor.FosforoTenue, a * 0.6f, TextAnchor.MiddleCenter, 0f);
        }

        /// <summary>El valor de una fila de OPCIONES: barra de terminal, conmutador o «‹ valor ›». Devuelve las zonas del ratón.</summary>
        void ValorMonitor(int fila, Rect r, GUIStyle s, float a, out Rect izq, out Rect der)
        {
            float H = PintorMonitor.H, sep = H * 0.0035f;
            var c = PintorMonitor.Fosforo;
            switch (fila)
            {
                case 0: Barra(r, s, Mathf.RoundToInt(AjustesJuego.Volumen * 10f), Valor(0).Replace(" ", ""), a, out izq, out der); return;
                case 1:
                {
                    int n = Mathf.RoundToInt((AjustesJuego.Sensibilidad - AjustesJuego.SensMin) / 0.02f) + 1;
                    Barra(r, s, Mathf.Clamp(n, 0, 10), Valor(1), a, out izq, out der);
                    return;
                }
                case 2:
                {
                    string t = AjustesJuego.PantallaCompleta ? "[X]" : "[ ]";
                    PintorMonitor.TextoPantalla(r, t, s, sep, c, a, TextAnchor.MiddleLeft);
                    izq = new Rect(r.x, r.y, r.width * 0.5f, r.height); der = new Rect(r.x + r.width * 0.5f, r.y, r.width * 0.5f, r.height);
                    return;
                }
                case 4:
                {
                    int b = Mathf.RoundToInt(AjustesJuego.Brillo * 10f);
                    Barra(r, s, b + 5, Valor(4), a, out izq, out der);
                    return;
                }
                default:
                {
                    // Resolución y subtítulos: «< valor >».
                    float wf = PintorMonitor.AnchoEspaciado(s, "<", 0f);
                    float wv = PintorMonitor.AnchoEspaciado(s, Valor(fila), sep);
                    float ancho = Mathf.Max(r.width * 0.85f, wv + wf * 2f + H * 0.04f);
                    izq = new Rect(r.x - H * 0.01f, r.y, wf + H * 0.03f, r.height);
                    der = new Rect(r.x + ancho - wf - H * 0.02f, r.y, wf + H * 0.03f, r.height);
                    PintorMonitor.TextoPantalla(new Rect(r.x, r.y, wf, r.height), "<", s, 0f, c, a * 0.85f, TextAnchor.MiddleLeft);
                    PintorMonitor.TextoPantalla(new Rect(r.x, r.y, ancho, r.height), Valor(fila), s, sep, c, a, TextAnchor.MiddleCenter);
                    PintorMonitor.TextoPantalla(new Rect(r.x + ancho - wf, r.y, wf, r.height), ">", s, 0f, c, a * 0.85f, TextAnchor.MiddleLeft);
                    return;
                }
            }
        }

        /// <summary>«[■■■■■■□□□□] 60%»: los cuadros se dibujan (las fuentes no tienen ■ ni □).</summary>
        static void Barra(Rect r, GUIStyle s, int llenos, string valor, float a, out Rect izq, out Rect der)
        {
            float H = PintorMonitor.H;
            var c = PintorMonitor.Fosforo;
            float wc = PintorMonitor.AnchoEspaciado(s, "[", 0f);
            float lado = Mathf.Round(H * 0.0115f), hueco = Mathf.Max(1f, Mathf.Round(H * 0.0035f));
            float x = r.x;
            PintorMonitor.TextoPantalla(new Rect(x, r.y, wc + 2f, r.height), "[", s, 0f, c, a, TextAnchor.MiddleLeft);
            x += wc + hueco;
            float xb = x;
            float yc = Mathf.Round(r.center.y - lado * 0.5f);
            float g = Mathf.Max(1f, Mathf.Round(H * 0.0018f));
            if (Event.current.type == EventType.Repaint)
            {
                var previo = GUI.color;
                for (int i = 0; i < 10; i++)
                {
                    var q = new Rect(Mathf.Round(x), yc, lado, lado);
                    if (i < llenos) { GUI.color = new Color(c.r, c.g, c.b, a); GUI.DrawTexture(q, Texture2D.whiteTexture); }
                    else
                    {
                        GUI.color = new Color(c.r, c.g, c.b, a * 0.55f);
                        GUI.DrawTexture(new Rect(q.x, q.y, q.width, g), Texture2D.whiteTexture);
                        GUI.DrawTexture(new Rect(q.x, q.yMax - g, q.width, g), Texture2D.whiteTexture);
                        GUI.DrawTexture(new Rect(q.x, q.y, g, q.height), Texture2D.whiteTexture);
                        GUI.DrawTexture(new Rect(q.xMax - g, q.y, g, q.height), Texture2D.whiteTexture);
                    }
                    x += lado + hueco;
                }
                GUI.color = previo;
            }
            else x += 10f * (lado + hueco);
            float xe = x;
            PintorMonitor.TextoPantalla(new Rect(x, r.y, wc + 2f, r.height), "]", s, 0f, c, a, TextAnchor.MiddleLeft);
            x += wc + H * 0.012f;
            PintorMonitor.TextoPantalla(new Rect(x, r.y, r.xMax - x + H * 0.05f, r.height), valor, s, H * 0.002f, c, a, TextAnchor.MiddleLeft);
            float mitad = (xb + xe) * 0.5f;
            izq = Rect.MinMaxRect(r.x - H * 0.01f, r.y, mitad, r.yMax);
            der = Rect.MinMaxRect(mitad, r.y, xe + wc + H * 0.01f, r.yMax);
        }

        /// <summary>Una pregunta o un aviso: el texto centrado y, debajo, las opciones en fila (la marcada, con recuadro).</summary>
        void PreguntaMonitor(Rect r, string texto, string detalle, string[] opciones, float a)
        {
            float H = Hl(r);
            float ancho = r.width * 0.78f, x = r.center.x - ancho * 0.5f;
            var s = PintorMonitor.sTexto;
            float ht = PintorMonitor.AltoParrafo(texto, s, ancho);
            float hd = PintorMonitor.AltoParrafo(detalle, PintorMonitor.sPequeno, ancho);
            float ho = H * 0.052f;
            float total = ht + (hd > 0f ? hd + H * 0.012f : 0f) + H * 0.05f + ho;
            float y = r.y + Mathf.Max(r.height * 0.14f, (r.height - total) * 0.5f);
            PintorMonitor.Parrafo(new Rect(x, y, ancho, ht), texto, s, PintorMonitor.Fosforo, a);
            y += ht;
            if (hd > 0f) { y += H * 0.012f; PintorMonitor.Parrafo(new Rect(x, y, ancho, hd), detalle, PintorMonitor.sPequeno, PintorMonitor.FosforoTenue, a * 0.85f); y += hd; }
            y += H * 0.05f + ho * 0.5f;
            FilaOpciones(r, y, opciones, a);
        }

        void FilaOpciones(Rect r, float yCentro, string[] opciones, float a)
        {
            float H = Hl(r);
            var s = PintorMonitor.sOpcion;
            float sep = H * 0.0045f, margen = H * 0.11f, entre = H * 0.03f;
            float total = 0f;
            var anchos = new float[opciones.Length];
            for (int i = 0; i < opciones.Length; i++) { anchos[i] = PintorMonitor.AnchoEspaciado(s, opciones[i], sep) + margen; total += anchos[i] + (i > 0 ? entre : 0f); }
            float x = r.center.x - total * 0.5f;
            float ho = PintorMonitor.Alto(s), hc = H * 0.052f;
            for (int i = 0; i < opciones.Length; i++)
            {
                var caja = new Rect(Mathf.Round(x), Mathf.Round(yCentro - hc * 0.5f), Mathf.Round(anchos[i]), Mathf.Round(hc));
                bool m = i == marcada;
                PintorMonitor.TextoPantalla(new Rect(caja.x + margen * 0.5f, yCentro - ho * 0.5f, anchos[i] - margen, ho), opciones[i], s, sep,
                    PintorMonitor.Fosforo, a * (m ? 1f : 0.75f), TextAnchor.MiddleCenter);
                if (m)
                {
                    PintorMonitor.Recuadro(caja, PintorMonitor.Fosforo, a * 0.9f);
                    PintorMonitor.Triangulo(new Vector2(caja.x + H * 0.026f, yCentro), H * 0.022f, PintorMonitor.Fosforo, a);
                }
                rects.Add(caja);
                x += anchos[i] + entre;
            }
        }

        void SemillaMonitor(Rect r, float a)
        {
            float H = Hl(r), ho = PintorMonitor.Alto(PintorMonitor.sOpcion), hp = PintorMonitor.Alto(PintorMonitor.sPequeno);
            float y = r.y + r.height * 0.45f;
            PintorMonitor.TextoPantalla(new Rect(r.x, y - ho * 0.5f, r.width, ho), d.T("semilla_titulo"), PintorMonitor.sOpcion, H * 0.003f, PintorMonitor.Aviso, a * 0.9f, TextAnchor.MiddleCenter);
            bool cursor = Mathf.Repeat(Time.unscaledTime, 1f) < 0.55f;
            y += ho * 1.4f;
            PintorMonitor.TextoPantalla(new Rect(r.x, y - ho * 0.5f, r.width, ho), "> " + semillaEscrita + (cursor ? "_" : " "), PintorMonitor.sOpcion, H * 0.0045f, PintorMonitor.Fosforo, a, TextAnchor.MiddleCenter);
            y += ho * 1.4f;
            PintorMonitor.Parrafo(new Rect(r.x + r.width * 0.1f, y - hp * 0.5f, r.width * 0.8f, hp * 3f), d.T("semilla_ayuda"), PintorMonitor.sPequeno, PintorMonitor.FosforoTenue, a * 0.75f);
        }

        // ------------------------------------------------------------ Para MenuPrincipal: créditos y avisos largos

        /// <summary>Hilo menú 2: los créditos en el monitor. Devuelve el rectángulo de VOLVER (para el ratón).</summary>
        public Rect DibujarCreditos(Rect r, List<LineaCredito> lineas, float a)
        {
            float H = Hl(r);
            PintorMonitor.Preparar(H);
            // Se mide primero; si no cabe, se encoge todo (letra incluida) alrededor del centro de arriba.
            float alto = 0f;
            foreach (var l in lineas) alto += AltoLinea(l, r);
            float hv = H * 0.052f;
            float disponible = r.height * 0.84f - hv - H * 0.02f;
            float k = alto > disponible ? disponible / Mathf.Max(1f, alto) : 1f;
            float y0 = r.y + r.height * 0.07f + Mathf.Max(0f, (disponible - alto * k) * 0.5f);
            var antes = GUI.matrix;
            if (k < 0.999f) GUIUtility.ScaleAroundPivot(new Vector2(k, k), new Vector2(r.center.x, y0));
            float y = y0;
            foreach (var l in lineas)
            {
                float h = AltoLinea(l, r);
                LineaCreditoMonitor(l, new Rect(r.x, y, r.width, h), H, a);
                y += h;
            }
            GUI.matrix = antes;
            return OpcionMonitor(r, r.y + r.height * 0.86f, r.width * 0.3f, d.T("volver"), PintorMonitor.sOpcion, true, true, a);
        }

        static float AltoLinea(LineaCredito l, Rect r)
        {
            float H = Hl(r);
            switch (l.tipo)
            {
                case "titulo": return PintorMonitor.Alto(PintorMonitor.sCabecera) * 1.35f;
                case "seccion": return PintorMonitor.Alto(PintorMonitor.sPequeno) * 1.5f;
                case "logo": return r.height * Mathf.Clamp(l.alto, 0.01f, 0.6f) + H * 0.012f;
                case "hueco": return H * 0.015f;
                default: return PintorMonitor.Alto(PintorMonitor.sPequeno) * 1.12f;
            }
        }

        readonly Dictionary<string, Texture2D> logos = new Dictionary<string, Texture2D>();

        void LineaCreditoMonitor(LineaCredito l, Rect r, float H, float a)
        {
            switch (l.tipo)
            {
                case "titulo":
                    PintorMonitor.TextoPantalla(r, l.texto, PintorMonitor.sCabecera, H * 0.010f, PintorMonitor.Fosforo, a, TextAnchor.MiddleCenter);
                    break;
                case "seccion":
                    PintorMonitor.TextoPantalla(r, l.texto, PintorMonitor.sPequeno, H * 0.006f, PintorMonitor.Fosforo, a * 0.9f, TextAnchor.LowerCenter);
                    break;
                case "logo":
                {
                    Texture2D tex;
                    if (!logos.TryGetValue(l.logo ?? "", out tex)) { tex = string.IsNullOrEmpty(l.logo) ? null : Resources.Load<Texture2D>(l.logo); logos[l.logo ?? ""] = tex; }
                    if (tex == null) break;
                    var uv = RuidoMenu.UV(l.recorte);
                    float h = r.height - H * 0.012f;
                    float w = h * (uv.width * tex.width) / Mathf.Max(1f, uv.height * tex.height);
                    PintorMonitor.Imagen(new Rect(Mathf.Round(r.center.x - w * 0.5f), Mathf.Round(r.y), Mathf.Round(w), Mathf.Round(h)), tex, l.recorte, a);
                    break;
                }
                case "hueco": break;
                case "texto":
                    PintorMonitor.TextoPantalla(r, l.texto, PintorMonitor.sPequeno, H * 0.002f, PintorMonitor.FosforoTenue, a, TextAnchor.MiddleCenter);
                    break;
                default:
                    PintorMonitor.TextoPantalla(r, l.texto, PintorMonitor.sPequeno, H * 0.0012f, PintorMonitor.FosforoTenue, a * 0.95f, TextAnchor.MiddleCenter);
                    break;
            }
        }

        /// <summary>
        /// Hilo menú 2: un aviso largo de finales.json (aviso de contenido, tarjeta del 024) en el monitor. El pie sale a
        /// partir de «listo». Devuelve el rectángulo del pie (para el ratón).
        /// </summary>
        public Rect DibujarAvisoLargo(Rect r, string titulo, string texto, string pie, bool listo, float a)
        {
            float H = Hl(r);
            PintorMonitor.Preparar(H);
            float ancho = r.width * 0.80f, x = r.center.x - ancho * 0.5f;
            var s = PintorMonitor.sTexto;
            float ht = PintorMonitor.AltoParrafo(texto, s, ancho);
            if (ht > r.height * 0.62f) { s = PintorMonitor.sPequeno; ht = PintorMonitor.AltoParrafo(texto, s, ancho); }
            float hc = string.IsNullOrEmpty(titulo) ? 0f : PintorMonitor.Alto(PintorMonitor.sCabecera);
            float hp = PintorMonitor.Alto(PintorMonitor.sPequeno);
            float total = hc + (hc > 0f ? H * 0.025f : 0f) + ht + H * 0.035f + hp;
            float y = r.y + Mathf.Max(r.height * 0.07f, (r.height - total) * 0.5f);
            if (hc > 0f)
            {
                PintorMonitor.TextoPantalla(new Rect(r.x, y, r.width, hc), titulo.ToUpperInvariant(), PintorMonitor.sCabecera, H * 0.008f, PintorMonitor.Fosforo, a, TextAnchor.MiddleCenter);
                y += hc + H * 0.025f;
            }
            PintorMonitor.Parrafo(new Rect(x, y, ancho, ht), texto, s, PintorMonitor.Fosforo, a);
            y += ht + H * 0.035f;
            var zona = new Rect(r.x + r.width * 0.1f, y - hp * 0.2f, r.width * 0.8f, hp * 1.4f);
            if (listo && !string.IsNullOrEmpty(pie))
            {
                bool cursor = Mathf.Repeat(Time.unscaledTime, 1.1f) < 0.6f;
                PintorMonitor.TextoEspaciado(new Rect(r.x, y, r.width, hp), pie + (cursor ? " _" : "  "), PintorMonitor.sPequeno, H * 0.0012f,
                    PintorMonitor.FosforoTenue, a * 0.8f, TextAnchor.MiddleCenter, 0f);
            }
            return zona;
        }
    }
}
