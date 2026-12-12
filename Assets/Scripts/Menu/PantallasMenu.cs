using System;
using System.Collections.Generic;
using TheFog.Interfaz;
using TheFog.Muerte;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheFog.Menu
{
    /// <summary>
    /// Hilo menú: las pantallas del menú, las mismas para el menú principal y para la pausa: la lista, los ajustes, una
    /// pregunta (sí / no), un aviso y, solo en el principal, la semilla fija (F8). Teclado, ratón y mando.
    /// Quien lo usa llama a Actualizar() en Update y a Dibujar() en OnGUI, y rellena las acciones.
    /// Hilo interfaz: cada pantalla es una hoja de la libreta de Daniel, escrita a lápiz, con la opción marcada rodeada; las
    /// que no se pueden elegir, tachadas. Los rectángulos del ratón salen de lo que se pinta. Entradas, como estaban.
    /// </summary>
    // Hilo vistas 2: partial (la pausa sobria va en PantallasMenuPausa.cs).
    // Hilo menú 2: el dibujo en el monitor del escritorio está en Escritorio/PantallasMenuMonitor.cs.
    public partial class PantallasMenu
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
            if (modo == Modo.Pausa) { DibujarPausa(titulo, alfa); return; }     // Hilo vistas 2: la pausa, sin papel
            if (Monitor.HasValue) { DibujarMonitor(Monitor.Value, titulo, alfa); return; }   // Hilo menú 2: menú del escritorio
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
            // Hilo interfaz: las [X] del pie, como teclas de máquina de escribir.
            PapelFog.Pie(new Rect(x, H - 18f * e - hp, W - 2 * x, hp), pie, PintorMenu.sPie, PintorMenu.Gris, a * 0.75f, TextAnchor.MiddleLeft, true);
            if (modo == Modo.Principal && AjustesJuego.SemillaFija > 0)
                PintorMenu.Texto(new Rect(x, H - 18f * e - hp, W - 2 * x, hp), d.T("semilla_fijada", AjustesJuego.SemillaFija), PintorMenu.sPie, PintorMenu.Rojo, a * 0.8f, TextAnchor.MiddleRight);
        }

        // Hilo interfaz: tinta y marca de las hojas del menú.
        static readonly Color cTinta = PapelFog.Grafito, cTintaClara = PapelFog.GrafitoClaro;
        int marcaAntes = -1; Pantalla pantallaAntes; float tMarca;

        float ProgresoMarca(int m)
        {
            if (m != marcaAntes || pantalla != pantallaAntes) { marcaAntes = m; pantallaAntes = pantalla; tMarca = Time.unscaledTime; }
            return Mathf.Clamp01((Time.unscaledTime - tMarca) / 0.22f);
        }

        void DibujarLista(float x, float y, float a)
        {
            float e = PlanoE(), ho = PintorMenu.Alto(PintorMenu.sMano), hd = PintorMenu.Alto(PintorMenu.sManoDetalle);
            // La hoja: se mide antes la lista para que la abrace.
            float alto = 0f, ancho = 200f * e;
            for (int i = 0; i < lista.Count; i++)
            {
                alto += ho + (string.IsNullOrEmpty(lista[i].detalle) ? 0f : hd) + 4f * e;
                ancho = Mathf.Max(ancho, PintorMenu.Ancho(PintorMenu.sMano, lista[i].texto), PintorMenu.Ancho(PintorMenu.sManoDetalle, lista[i].detalle));
            }
            PintorMenu.Hoja(new Rect(x - 28f * e, y - 18f * e, ancho + 70f * e, alto + 34f * e), a, 2025);
            float pm = ProgresoMarca(marcada);
            for (int i = 0; i < lista.Count; i++)
            {
                var o = lista[i];
                bool m = i == marcada && pantalla == Pantalla.Lista;
                float w = PintorMenu.Ancho(PintorMenu.sMano, o.texto);
                var r = new Rect(x, y, Mathf.Max(w, 200f * e), ho);
                rects.Add(new Rect(r.x - 10f * e, r.y, r.width + 20f * e, ho + (string.IsNullOrEmpty(o.detalle) ? 0f : hd)));
                PintorMenu.Mano(r, o.texto, PintorMenu.sMano, cTinta, a * (!o.libre ? 0.35f : m ? 1f : 0.78f));
                if (!o.libre) PapelFog.Trazo(new Vector2(x - 2f * e, y + ho * 0.55f), new Vector2(x + w + 2f * e, y + ho * 0.5f), PapelFog.Grosor, cTinta, a * 0.45f);
                if (m) PapelFog.Circulo(new Rect(x - 2f * e, y + 2f * e, w + 4f * e, ho - 4f * e), cTinta, a * 0.85f, 31 + i, pm);
                y += ho;
                if (!string.IsNullOrEmpty(o.detalle))
                {
                    PintorMenu.Mano(new Rect(x + 6f * e, y - 3f * e, Screen.width - x, hd), o.detalle, PintorMenu.sManoDetalle, cTintaClara, a * (m ? 0.9f : 0.6f));
                    y += hd;
                }
                y += 4f * e;
            }
        }

        /// <summary>Escala de las medidas del menú (1 a 720 px), la misma que usa el resto de esta clase.</summary>
        static float PlanoE() { return PintorMenu.Escala; }

        void DibujarAjustes(float x, float a)
        {
            float W = Screen.width, H = Screen.height, e = PintorMenu.Escala;
            float hc = PintorMenu.Alto(PintorMenu.sCabecera);
            PintorMenu.Texto(new Rect(x - 4f * e, H * 0.20f - hc * 0.5f, W, hc), PintorMenu.Espaciado(d.T("ajustes_titulo")), PintorMenu.sCabecera, PintorMenu.Hueso, a * PintorMenu.Temblor(5f));
            float ho = PintorMenu.Alto(PintorMenu.sMano), y = H * 0.33f, xv = x + Mathf.Max(230f * e, W * 0.26f);
            float wv = Mathf.Max(170f * e, W * 0.19f), wf = PintorMenu.Ancho(PintorMenu.sMano, "‹") + 14f * e;
            // La hoja de los ajustes.
            PintorMenu.Hoja(new Rect(x - 28f * e, y - 16f * e, xv + wv - x + 56f * e, FilasAjustes * (ho + 5f * e) + ho * 0.5f + 30f * e), a, 2026);
            float pm = ProgresoMarca(marcada);
            for (int i = 0; i < FilasAjustes; i++)
            {
                bool m = i == marcada;
                float am = m ? 1f : 0.78f;
                if (i == FilasAjustes - 1) y += ho * 0.5f;
                string etiqueta = d.T(ClavesAjustes[i]);
                float we = PintorMenu.Ancho(PintorMenu.sMano, etiqueta);
                rects.Add(new Rect(x - 10f * e, y, (i == FilasAjustes - 1 ? we : xv + wv - x) + 20f * e, ho));
                PintorMenu.Mano(new Rect(x, y, xv - x, ho), etiqueta, PintorMenu.sMano, cTinta, a * am);
                if (m) PapelFog.Circulo(new Rect(x - 2f * e, y + 2f * e, we + 4f * e, ho - 4f * e), cTinta, a * 0.85f, 51 + i, pm);
                if (i < FilasAjustes - 1)
                {
                    var ri = new Rect(xv, y, wf, ho);
                    var rd = new Rect(xv + wv - wf, y, wf, ho);
                    flechasIzq.Add(ri); flechasDer.Add(rd);
                    PintorMenu.Mano(ri, "‹", PintorMenu.sMano, cTinta, a * am * (m ? 1f : 0.5f), TextAnchor.MiddleCenter);
                    PintorMenu.Mano(new Rect(xv + wf, y, wv - 2 * wf, ho), Valor(i), PintorMenu.sMano, m ? cTinta : cTintaClara, a * am, TextAnchor.MiddleCenter);
                    PintorMenu.Mano(rd, "›", PintorMenu.sMano, cTinta, a * am * (m ? 1f : 0.5f), TextAnchor.MiddleCenter);
                }
                y += ho + 5f * e;
            }
        }

        /// <summary>Hilo interfaz: el texto de una pregunta o un aviso y sus opciones, en una hoja; devuelve la y de las opciones.</summary>
        float HojaConTexto(float x, string texto, string detalle, float a, int semilla, out float ancho)
        {
            float W = Screen.width, H = Screen.height, e = PintorMenu.Escala;
            ancho = Mathf.Min(W - 2 * x, 640f * e);
            var st = PintorMenu.sManoTexto;
            st.wordWrap = true;
            float ht = st.CalcHeight(new GUIContent(texto), ancho);
            float hd = 0f;
            var sd = PintorMenu.sManoDetalle;
            if (!string.IsNullOrEmpty(detalle)) { sd.wordWrap = true; hd = sd.CalcHeight(new GUIContent(detalle), ancho); sd.wordWrap = false; }
            float ho = PintorMenu.Alto(PintorMenu.sMano);
            float y = H * 0.40f - (ht + hd) * 0.5f;
            PintorMenu.Hoja(new Rect(x - 28f * e, y - 22f * e, ancho + 56f * e, ht + hd + 6f * e + 22f * e + ho + 40f * e), a, semilla);
            PintorMenu.Mano(new Rect(x, y, ancho, ht), texto, st, cTinta, a, TextAnchor.UpperLeft);
            y += ht + 6f * e;
            if (hd > 0f) { sd.wordWrap = true; PintorMenu.Mano(new Rect(x, y, ancho, hd), detalle, sd, cTintaClara, a * 0.85f, TextAnchor.UpperLeft); sd.wordWrap = false; y += hd; }
            return y + 22f * e;
        }

        void DibujarPregunta(float x, float a)
        {
            float e = PintorMenu.Escala, ancho;
            float y = HojaConTexto(x, pregunta, null, a, 2027, out ancho);
            float ho = PintorMenu.Alto(PintorMenu.sMano);
            string[] ops = { d.T("no"), siTexto };
            float xo = x;
            float pm = ProgresoMarca(marcada);
            for (int i = 0; i < 2; i++)
            {
                string t = ops[i];
                float w = PintorMenu.Ancho(PintorMenu.sMano, t);
                var r = new Rect(xo, y, w, ho);
                rects.Add(new Rect(r.x - 10f * e, r.y, w + 20f * e, ho));
                bool m = i == marcada;
                PintorMenu.Mano(r, t, PintorMenu.sMano, cTinta, a * (m ? 1f : 0.75f));
                if (m) PapelFog.Circulo(new Rect(xo - 2f * e, y + 2f * e, w + 4f * e, ho - 4f * e), cTinta, a * 0.85f, 71 + i, pm);
                xo += w + 60f * e;
            }
        }

        void DibujarAviso(float x, float a)
        {
            float e = PintorMenu.Escala, ancho;
            float y = HojaConTexto(x, avisoTexto, avisoDetalle, a, 2028, out ancho);
            float ho = PintorMenu.Alto(PintorMenu.sMano);
            string t = d.T("entendido");
            float w = PintorMenu.Ancho(PintorMenu.sMano, t);
            rects.Add(new Rect(x - 10f * e, y, w + 20f * e, ho));
            PintorMenu.Mano(new Rect(x, y, w, ho), t, PintorMenu.sMano, cTinta, a);
            PapelFog.Circulo(new Rect(x - 2f * e, y + 2f * e, w + 4f * e, ho - 4f * e), cTinta, a * 0.85f, 91, ProgresoMarca(0));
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
