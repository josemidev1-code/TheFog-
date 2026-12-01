using System;
using System.Collections.Generic;
using TheFog.Muerte;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheFog.Menu
{
    /// <summary>
    /// Hilo menú: las pantallas del menú, las mismas para el menú principal y para la pausa: la lista, los ajustes, una
    /// pregunta (sí / no), un aviso y, solo en el principal, la semilla fija (F8). Teclado, ratón y mando.
    /// Quien lo usa llama a Actualizar() en Update y a Dibujar() en OnGUI, y rellena las acciones.
    /// </summary>
    public class PantallasMenu
    {
        public enum Modo { Principal, Pausa }
        enum Pantalla { Lista, Ajustes, Pregunta, Aviso, Semilla }

        public class Opcion
        {
            public string texto;
            public string detalle;
            public bool libre = true;
            public Action accion;
        }

        readonly Modo modo;
        readonly DatosMenu d;
        readonly EntradaMenu entrada = new EntradaMenu();
        readonly List<Opcion> lista = new List<Opcion>();
        readonly List<Rect> rects = new List<Rect>();
        readonly List<Rect> flechasIzq = new List<Rect>(), flechasDer = new List<Rect>();
        Pantalla pantalla = Pantalla.Lista;
        int marcada, marcadaLista;
        float tEntra;

        // Pregunta y aviso
        string pregunta, siTexto;
        Action alSi, alCerrarAviso;
        string avisoTexto, avisoDetalle;

        // Ajustes
        List<Vector2Int> resoluciones;
        string semillaEscrita = "";

        /// <summary>Cargando una partida: no se atiende nada más.</summary>
        public bool Ocupado;

        public PantallasMenu(Modo modo)
        {
            this.modo = modo;
            d = DatosMenu.Cargar();
            AjustesJuego.Cargar();
            tEntra = Time.unscaledTime;
        }

        public DatosMenu Datos { get { return d; } }

        public void PonerLista(List<Opcion> opciones, int marcarPrimeraLibre = 0)
        {
            lista.Clear();
            lista.AddRange(opciones);
            marcadaLista = Mathf.Clamp(marcarPrimeraLibre, 0, Mathf.Max(0, lista.Count - 1));
            while (marcadaLista < lista.Count - 1 && !lista[marcadaLista].libre) marcadaLista++;
            if (pantalla == Pantalla.Lista) marcada = marcadaLista;
        }

        public bool EnLista { get { return pantalla == Pantalla.Lista; } }

        // ------------------------------------------------------------ Entradas desde fuera

        public void Preguntar(string texto, string si, Action siAccion)
        {
            if (pantalla == Pantalla.Lista) marcadaLista = marcada;
            pregunta = texto; siTexto = si; alSi = siAccion;
            pantalla = Pantalla.Pregunta;
            marcada = 0;                 // «No» marcado: nadie pierde una partida por pulsar dos veces
            tEntra = Time.unscaledTime;
        }

        public void Avisar(string texto, string detalle, Action alCerrar)
        {
            if (pantalla == Pantalla.Lista) marcadaLista = marcada;
            avisoTexto = texto; avisoDetalle = detalle; alCerrarAviso = alCerrar;
            pantalla = Pantalla.Aviso;
            marcada = 0;
            tEntra = Time.unscaledTime;
        }

        public void AbrirAjustes()
        {
            if (pantalla == Pantalla.Lista) marcadaLista = marcada;
            resoluciones = AjustesJuego.Resoluciones();
            pantalla = Pantalla.Ajustes;
            marcada = 0;
            tEntra = Time.unscaledTime;
        }

        public void VolverALista()
        {
            if (pantalla == Pantalla.Ajustes) AjustesJuego.Guardar();
            pantalla = Pantalla.Lista;
            marcada = marcadaLista;
            tEntra = Time.unscaledTime;
        }

        /// <summary>La tarjeta de ayuda (024, 112) de finales.json, con su pantalla sobria.</summary>
        public static void Ayuda() { PantallaAviso.Mostrar("ayuda_024", null); }

        // ------------------------------------------------------------ Actualizar

        /// <summary>Devuelve true si se pulsó «volver» en la lista (quien usa el menú decide: en la pausa, reanudar).</summary>
        public bool Actualizar()
        {
            if (Ocupado || PantallaAviso.Activa) return false;
            entrada.Leer(modo == Modo.Pausa);
            if (Time.unscaledTime - tEntra < 0.12f) return false;      // la tecla que abrió la pantalla no la usa también
            if (modo == Modo.Principal && entrada.f8 && (pantalla == Pantalla.Lista || pantalla == Pantalla.Semilla))
            {
                if (pantalla == Pantalla.Semilla) { pantalla = Pantalla.Lista; marcada = marcadaLista; }
                else { marcadaLista = marcada; semillaEscrita = AjustesJuego.SemillaFija > 0 ? AjustesJuego.SemillaFija.ToString() : ""; pantalla = Pantalla.Semilla; }
                tEntra = Time.unscaledTime;
                return false;
            }
            switch (pantalla)
            {
                case Pantalla.Lista: return ActualizarLista();
                case Pantalla.Ajustes: ActualizarAjustes(); break;
                case Pantalla.Pregunta: ActualizarPregunta(); break;
                case Pantalla.Aviso:
                    if (entrada.aceptar || entrada.volver || (entrada.clic && rects.Count > 0 && rects[0].Contains(entrada.raton))) CerrarAviso();
                    break;
                case Pantalla.Semilla: ActualizarSemilla(); break;
            }
            return false;
        }

        int Raton(int n)
        {
            for (int i = 0; i < rects.Count && i < n; i++) if (rects[i].Contains(entrada.raton)) return i;
            return -1;
        }

        bool ActualizarLista()
        {
            if (lista.Count == 0) return entrada.volver;
            if (entrada.arriba) Mover(-1);
            if (entrada.abajo) Mover(1);
            int r = Raton(lista.Count);
            if (r >= 0 && entrada.ratonMovido && lista[r].libre) marcada = r;
            if (entrada.clic && r >= 0 && lista[r].libre) { marcada = r; Elegir(); return false; }
            if (entrada.aceptar) { Elegir(); return false; }
            return entrada.volver;
        }

        void Mover(int paso)
        {
            for (int n = 0; n < lista.Count; n++)
            {
                marcada = (marcada + paso + lista.Count) % lista.Count;
                if (lista[marcada].libre) return;
            }
        }

        void Elegir()
        {
            if (marcada < 0 || marcada >= lista.Count || !lista[marcada].libre) return;
            marcadaLista = marcada;
            var a = lista[marcada].accion;
            if (a != null) a();
        }

        void ActualizarPregunta()
        {
            if (entrada.izquierda || entrada.derecha || entrada.arriba || entrada.abajo) marcada = 1 - marcada;
            int r = Raton(2);
            if (r >= 0 && entrada.ratonMovido) marcada = r;
            bool acepta = entrada.aceptar || (entrada.clic && r >= 0);
            if (entrada.clic && r >= 0) marcada = r;
            if (entrada.volver || (acepta && marcada == 0)) { VolverALista(); return; }
            if (acepta)
            {
                var si = alSi;
                VolverALista();
                if (si != null) si();
            }
        }

        void CerrarAviso()
        {
            var a = alCerrarAviso;
            VolverALista();
            if (a != null) a();
        }

        // ---- Ajustes: 0 volumen, 1 sensibilidad, 2 pantalla completa, 3 resolución, 4 brillo, 5 subtítulos, 6 volver
        const int FilasAjustes = 7;

        void ActualizarAjustes()
        {
            if (entrada.arriba) marcada = (marcada + FilasAjustes - 1) % FilasAjustes;
            if (entrada.abajo) marcada = (marcada + 1) % FilasAjustes;
            int r = Raton(FilasAjustes);
            if (r >= 0 && entrada.ratonMovido) marcada = r;
            int cambio = (entrada.derecha ? 1 : 0) - (entrada.izquierda ? 1 : 0);
            if (entrada.clic)
            {
                for (int i = 0; i < flechasIzq.Count; i++) if (flechasIzq[i].Contains(entrada.raton)) { marcada = i; cambio = -1; }
                for (int i = 0; i < flechasDer.Count; i++) if (flechasDer[i].Contains(entrada.raton)) { marcada = i; cambio = 1; }
                if (cambio == 0 && r >= 0) { marcada = r; cambio = r == 6 ? 0 : 1; if (r == 6) { VolverALista(); return; } }
            }
            if (entrada.aceptar) { if (marcada == 6) { VolverALista(); return; } cambio = 1; }
            if (entrada.volver) { VolverALista(); return; }
            if (cambio != 0) Cambiar(marcada, cambio);
        }

        void Cambiar(int fila, int paso)
        {
            switch (fila)
            {
                case 0: AjustesJuego.Volumen = Mathf.Clamp01(Mathf.Round(AjustesJuego.Volumen * 10f + paso) / 10f); AjustesJuego.Aplicar(false); break;
                case 1:
                    AjustesJuego.Sensibilidad = Mathf.Clamp(Mathf.Round((AjustesJuego.Sensibilidad + 0.02f * paso) * 100f) / 100f, AjustesJuego.SensMin, AjustesJuego.SensMax);
                    AjustesJuego.Aplicar(false);
                    break;
                case 2: AjustesJuego.PantallaCompleta = !AjustesJuego.PantallaCompleta; AjustesJuego.Aplicar(true); break;
                case 3:
                {
                    if (resoluciones == null || resoluciones.Count == 0) resoluciones = AjustesJuego.Resoluciones();
                    int i = resoluciones.IndexOf(new Vector2Int(AjustesJuego.AnchoPantalla, AjustesJuego.AltoPantalla));
                    i = ((i < 0 ? resoluciones.Count - 1 : i + paso) % resoluciones.Count + resoluciones.Count) % resoluciones.Count;
                    AjustesJuego.AnchoPantalla = resoluciones[i].x; AjustesJuego.AltoPantalla = resoluciones[i].y;
                    AjustesJuego.Aplicar(true);
                    break;
                }
                case 4: AjustesJuego.Brillo = Mathf.Clamp(Mathf.Round(AjustesJuego.Brillo * 10f + paso) / 10f, -0.5f, 0.5f); break;
                case 5: AjustesJuego.Subtitulos = (AjustesJuego.Subtitulos + paso + AjustesJuego.EscalasSubtitulos.Length) % AjustesJuego.EscalasSubtitulos.Length; AjustesJuego.Aplicar(false); break;
            }
        }

        string Valor(int fila)
        {
            switch (fila)
            {
                case 0: return Mathf.RoundToInt(AjustesJuego.Volumen * 100f) + " %";
                case 1: return (Mathf.RoundToInt((AjustesJuego.Sensibilidad - AjustesJuego.SensMin) / 0.02f) + 1).ToString();
                case 2: return d.T(AjustesJuego.PantallaCompleta ? "valor_si" : "valor_no");
                case 3: return AjustesJuego.AnchoPantalla + " × " + AjustesJuego.AltoPantalla;
                case 4: { int b = Mathf.RoundToInt(AjustesJuego.Brillo * 10f); return b > 0 ? "+" + b : b.ToString(); }
                case 5: return d.T("sub_" + AjustesJuego.Subtitulos);
                default: return "";
            }
        }

        static readonly string[] ClavesAjustes = { "volumen", "sensibilidad", "pantalla", "resolucion", "brillo", "subtitulos", "volver" };

        void ActualizarSemilla()
        {
            var k = Keyboard.current;
            if (k == null) return;
            var digitos = new[] { k.digit0Key, k.digit1Key, k.digit2Key, k.digit3Key, k.digit4Key, k.digit5Key, k.digit6Key, k.digit7Key, k.digit8Key, k.digit9Key };
            var teclado = new[] { k.numpad0Key, k.numpad1Key, k.numpad2Key, k.numpad3Key, k.numpad4Key, k.numpad5Key, k.numpad6Key, k.numpad7Key, k.numpad8Key, k.numpad9Key };
            for (int i = 0; i < 10; i++)
                if ((digitos[i] != null && digitos[i].wasPressedThisFrame) || (teclado[i] != null && teclado[i].wasPressedThisFrame))
                    if (semillaEscrita.Length < 10) semillaEscrita += i.ToString();
            if (k.backspaceKey.wasPressedThisFrame && semillaEscrita.Length > 0) semillaEscrita = semillaEscrita.Substring(0, semillaEscrita.Length - 1);
            if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)
            {
                int s;
                AjustesJuego.SemillaFija = SemillaPartida.Leer(semillaEscrita, out s) ? s : 0;
                AjustesJuego.Guardar();
                pantalla = Pantalla.Lista; marcada = marcadaLista; tEntra = Time.unscaledTime;
            }
            else if (k.escapeKey.wasPressedThisFrame) { pantalla = Pantalla.Lista; marcada = marcadaLista; tEntra = Time.unscaledTime; }
        }

        // ------------------------------------------------------------ Dibujar

        /// <summary>titulo: lo de arriba («THE FOG» o «PAUSA»). alfa: fundido de toda la pantalla.</summary>
        public void Dibujar(string titulo, bool tituloGrande, float alfa)
        {
            PintorMenu.Preparar();
            float W = Screen.width, H = Screen.height, e = PintorMenu.Escala;
            float x = Mathf.Round(W * 0.11f);
            float a = alfa * Mathf.Clamp01((Time.unscaledTime - tEntra) / 0.25f + 0.35f);
            rects.Clear(); flechasIzq.Clear(); flechasDer.Clear();

            // Título
            if (pantalla == Pantalla.Lista || pantalla == Pantalla.Semilla)
            {
                var st = tituloGrande ? PintorMenu.sTitulo : PintorMenu.sCabecera;
                float ht = PintorMenu.Alto(st);
                PintorMenu.Texto(new Rect(x - 4f * e, H * 0.30f - ht * 0.5f, W, ht), tituloGrande ? titulo : PintorMenu.Espaciado(titulo), st, PintorMenu.Hueso, alfa * PintorMenu.Temblor(1.7f));
            }

            switch (pantalla)
            {
                case Pantalla.Lista:
                case Pantalla.Semilla:
                    DibujarLista(x, H * 0.47f, a * (pantalla == Pantalla.Semilla ? 0.35f : 1f));
                    if (pantalla == Pantalla.Semilla) DibujarSemilla(x, a);
                    break;
                case Pantalla.Ajustes: DibujarAjustes(x, a); break;
                case Pantalla.Pregunta: DibujarPregunta(x, a); break;
                case Pantalla.Aviso: DibujarAviso(x, a); break;
            }

            // Pie: las teclas del aparato que se esté usando.
            string pie = d.T(entrada.usaMando ? "pie_mando" : "pie_teclado");
            float hp = PintorMenu.Alto(PintorMenu.sPie);
            PintorMenu.Texto(new Rect(x, H - 18f * e - hp, W - 2 * x, hp), pie, PintorMenu.sPie, PintorMenu.Gris, a * 0.75f);
            if (modo == Modo.Principal && AjustesJuego.SemillaFija > 0)
                PintorMenu.Texto(new Rect(x, H - 18f * e - hp, W - 2 * x, hp), d.T("semilla_fijada", AjustesJuego.SemillaFija), PintorMenu.sPie, PintorMenu.Rojo, a * 0.8f, TextAnchor.MiddleRight);
        }

        void DibujarLista(float x, float y, float a)
        {
            float e = PintorMenu.Escala, ho = PintorMenu.Alto(PintorMenu.sOpcion), hd = PintorMenu.Alto(PintorMenu.sDetalle);
            for (int i = 0; i < lista.Count; i++)
            {
                var o = lista[i];
                bool m = i == marcada && pantalla == Pantalla.Lista;
                string t = PintorMenu.Espaciado(o.texto);
                float w = PintorMenu.Ancho(PintorMenu.sOpcion, t);
                var r = new Rect(x, y, Mathf.Max(w, 220f * e), ho);
                rects.Add(new Rect(r.x - 10f * e, r.y, r.width + 20f * e, ho + (string.IsNullOrEmpty(o.detalle) ? 0f : hd)));
                Color c = !o.libre ? PintorMenu.Apagado : (m ? PintorMenu.Calido : PintorMenu.Gris);
                float am = m ? PintorMenu.Temblor(i * 3.1f) : 0.85f;
                if (m) PintorMenu.Raya(new Rect(x - 18f * e, y + ho * 0.5f - Mathf.Max(1f, e), 10f * e, Mathf.Max(1f, 2f * e)), PintorMenu.Calido, a * am);
                PintorMenu.Texto(r, t, PintorMenu.sOpcion, c, a * am);
                y += ho;
                if (!string.IsNullOrEmpty(o.detalle))
                {
                    PintorMenu.Texto(new Rect(x, y - 2f * e, Screen.width - x, hd), o.detalle, PintorMenu.sDetalle, m ? PintorMenu.Hueso : PintorMenu.Gris, a * (m ? 0.8f : 0.55f));
                    y += hd;
                }
                y += 6f * e;
            }
        }

        void DibujarAjustes(float x, float a)
        {
            float W = Screen.width, H = Screen.height, e = PintorMenu.Escala;
            float hc = PintorMenu.Alto(PintorMenu.sCabecera);
            PintorMenu.Texto(new Rect(x - 4f * e, H * 0.20f - hc * 0.5f, W, hc), PintorMenu.Espaciado(d.T("ajustes_titulo")), PintorMenu.sCabecera, PintorMenu.Hueso, a * PintorMenu.Temblor(5f));
            float ho = PintorMenu.Alto(PintorMenu.sOpcion), y = H * 0.33f, xv = x + Mathf.Max(260f * e, W * 0.30f);
            float wv = Mathf.Max(180f * e, W * 0.20f), wf = PintorMenu.Ancho(PintorMenu.sOpcion, "‹") + 14f * e;
            for (int i = 0; i < FilasAjustes; i++)
            {
                bool m = i == marcada;
                Color c = m ? PintorMenu.Calido : PintorMenu.Gris;
                float am = m ? PintorMenu.Temblor(i * 2.3f) : 0.85f;
                if (i == FilasAjustes - 1) y += ho * 0.5f;
                rects.Add(new Rect(x - 10f * e, y, (i == FilasAjustes - 1 ? PintorMenu.Ancho(PintorMenu.sOpcion, PintorMenu.Espaciado(d.T("volver"))) : xv + wv - x) + 20f * e, ho));
                if (m) PintorMenu.Raya(new Rect(x - 18f * e, y + ho * 0.5f - Mathf.Max(1f, e), 10f * e, Mathf.Max(1f, 2f * e)), PintorMenu.Calido, a * am);
                PintorMenu.Texto(new Rect(x, y, xv - x, ho), PintorMenu.Espaciado(d.T(ClavesAjustes[i])), PintorMenu.sOpcion, c, a * am);
                if (i < FilasAjustes - 1)
                {
                    var ri = new Rect(xv, y, wf, ho);
                    var rd = new Rect(xv + wv - wf, y, wf, ho);
                    flechasIzq.Add(ri); flechasDer.Add(rd);
                    PintorMenu.Texto(ri, "‹", PintorMenu.sOpcion, c, a * am * (m ? 1f : 0.5f), TextAnchor.MiddleCenter);
                    PintorMenu.Texto(new Rect(xv + wf, y, wv - 2 * wf, ho), Valor(i), PintorMenu.sOpcion, m ? PintorMenu.Hueso : PintorMenu.Gris, a * am, TextAnchor.MiddleCenter);
                    PintorMenu.Texto(rd, "›", PintorMenu.sOpcion, c, a * am * (m ? 1f : 0.5f), TextAnchor.MiddleCenter);
                }
                y += ho + 6f * e;
            }
        }

        void DibujarPregunta(float x, float a)
        {
            float W = Screen.width, H = Screen.height, e = PintorMenu.Escala;
            float ancho = Mathf.Min(W - 2 * x, 760f * e);
            float ht = PintorMenu.sTexto.CalcHeight(new GUIContent(pregunta), ancho);
            float y = H * 0.40f - ht * 0.5f;
            PintorMenu.Texto(new Rect(x, y, ancho, ht), pregunta, PintorMenu.sTexto, PintorMenu.Hueso, a, TextAnchor.UpperLeft);
            y += ht + 22f * e;
            float ho = PintorMenu.Alto(PintorMenu.sOpcion);
            string[] ops = { d.T("no"), siTexto };
            float xo = x;
            for (int i = 0; i < 2; i++)
            {
                string t = PintorMenu.Espaciado(ops[i]);
                float w = PintorMenu.Ancho(PintorMenu.sOpcion, t);
                var r = new Rect(xo, y, w, ho);
                rects.Add(new Rect(r.x - 10f * e, r.y, w + 20f * e, ho));
                bool m = i == marcada;
                if (m) PintorMenu.Raya(new Rect(xo, y + ho, w, Mathf.Max(1f, 2f * e)), PintorMenu.Calido, a * 0.8f);
                PintorMenu.Texto(r, t, PintorMenu.sOpcion, m ? PintorMenu.Calido : PintorMenu.Gris, a * (m ? PintorMenu.Temblor(4f + i) : 0.8f));
                xo += w + 60f * e;
            }
        }

        void DibujarAviso(float x, float a)
        {
            float W = Screen.width, H = Screen.height, e = PintorMenu.Escala;
            float ancho = Mathf.Min(W - 2 * x, 760f * e);
            float ht = PintorMenu.sTexto.CalcHeight(new GUIContent(avisoTexto), ancho);
            float hd = string.IsNullOrEmpty(avisoDetalle) ? 0f : PintorMenu.sDetalle.CalcHeight(new GUIContent(avisoDetalle), ancho);
            float y = H * 0.40f - (ht + hd) * 0.5f;
            PintorMenu.Texto(new Rect(x, y, ancho, ht), avisoTexto, PintorMenu.sTexto, PintorMenu.Hueso, a, TextAnchor.UpperLeft);
            y += ht + 6f * e;
            if (hd > 0f) { PintorMenu.sDetalle.wordWrap = true; PintorMenu.Texto(new Rect(x, y, ancho, hd), avisoDetalle, PintorMenu.sDetalle, PintorMenu.Gris, a * 0.7f, TextAnchor.UpperLeft); PintorMenu.sDetalle.wordWrap = false; y += hd; }
            y += 22f * e;
            float ho = PintorMenu.Alto(PintorMenu.sOpcion);
            string t = PintorMenu.Espaciado(d.T("entendido"));
            float w = PintorMenu.Ancho(PintorMenu.sOpcion, t);
            rects.Add(new Rect(x - 10f * e, y, w + 20f * e, ho));
            PintorMenu.Raya(new Rect(x, y + ho, w, Mathf.Max(1f, 2f * e)), PintorMenu.Calido, a * 0.8f);
            PintorMenu.Texto(new Rect(x, y, w, ho), t, PintorMenu.sOpcion, PintorMenu.Calido, a * PintorMenu.Temblor(6f));
        }

        void DibujarSemilla(float x, float a)
        {
            float H = Screen.height, e = PintorMenu.Escala, ho = PintorMenu.Alto(PintorMenu.sOpcion);
            float y = H * 0.78f;
            PintorMenu.Texto(new Rect(x, y, Screen.width, ho), d.T("semilla_titulo"), PintorMenu.sOpcion, PintorMenu.Rojo, a * 0.9f);
            bool cursor = Mathf.Repeat(Time.unscaledTime, 1f) < 0.55f;
            PintorMenu.Texto(new Rect(x, y + ho, Screen.width, ho), semillaEscrita + (cursor ? "_" : " "), PintorMenu.sOpcion, PintorMenu.Calido, a);
            PintorMenu.Texto(new Rect(x, y + 2 * ho, Screen.width, PintorMenu.Alto(PintorMenu.sDetalle)), d.T("semilla_ayuda"), PintorMenu.sDetalle, PintorMenu.Gris, a * 0.7f);
        }
    }
}
