using System.Collections;
using System.Collections.Generic;
using TheFog.Muerte;
using UnityEngine;

namespace TheFog.Menu
{
    /// <summary>
    /// Hilo menú: el menú principal (escena Menu, la genera THE FOG → Compilar → Construir escena del menú).
    /// Hilo menú 2: ahora es el escritorio a oscuras de la imagen de Josemi (EscritorioMenu), con todo lo del menú pintado
    /// en la pantalla del monitor (PantallasMenuMonitor). Al abrir el juego, antes, la secuencia de logos (ArranqueLogos),
    /// en silencio; después, el tubo se enciende, entra la música (Sonido/MusicaMenu) y el fondo del ordenador.
    /// Opciones: CONTINUAR (si hay partida), NUEVO JUEGO (pregunta si hay partida y enseña el aviso de contenido), OPCIONES,
    /// SI LO NECESITAS (la tarjeta del 024 y el 112), CRÉDITOS y SALIR. Si el guardado está dañado o es de otra versión, lo
    /// avisa al entrar y ofrece empezar de nuevo. F8: semilla fija para depurar (ajuste oculto).
    /// </summary>
    public class MenuPrincipal : MonoBehaviour
    {
        PantallasMenu menu;
        LecturaGuardado guardado;
        float negro = 1f, tInicio;
        bool saliendo;
        // Coordinador, 2/12/2026: al empezar partida, el monitor arranca el programa mientras lee la disquetera.
        bool cargando;
        float tCarga;
        const float FundidoPartida = 2.1f;

        // Hilo menú 2
        enum Extra { Ninguna, Creditos, AvisoLargo }
        static bool arranqueHecho;              // la secuencia de logos, una vez por sesión
        DatosEscritorio datos;
        ArranqueLogos arranque;
        EscritorioMenu escritorio;
        SonidoEscritorio sonido;
        readonly EntradaMenu entradaExtra = new EntradaMenu();
        Extra extra = Extra.Ninguna;
        Aviso avisoLargo;
        System.Action alAceptarAviso;
        float tExtra;
        Rect zonaExtra;
        bool ratonEnExtra;
        int claveAntes = -1;

        void Awake()
        {
            // Hilo menú 2: antes del Start de la música del menú (que la pone el hilo sonido al cargar la escena).
            datos = DatosMenu.Cargar().escritorio ?? new DatosEscritorio();
            TheFog.Sonido.MusicaMenu.RecursoMusica = datos.musica.recurso;
            TheFog.Sonido.MusicaMenu.VolumenMusica = datos.musica.volumen;
            TheFog.Sonido.MusicaMenu.EnEspera = !arranqueHecho;
        }

        void Start()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            // Lo que pudiera quedar de una partida (volver al menú desde la pausa): fuera.
            if (TheFog.Partida.ArranquePartida.Instancia != null) Destroy(TheFog.Partida.ArranquePartida.Instancia.gameObject);
            if (TheFog.Cabana.ViajeFurgoneta.Instancia != null) Destroy(TheFog.Cabana.ViajeFurgoneta.Instancia.gameObject);
            TheFog.Partida.ServicioPartida.Estado = null;
            menu = new PantallasMenu(PantallasMenu.Modo.Principal);
            sonido = new SonidoEscritorio(gameObject, datos.sonidos, datos.ambiente);
            escritorio = new EscritorioMenu(datos, sonido);
            if (!arranqueHecho) arranque = new ArranqueLogos(datos.arranque);
            else Encender();
            Rehacer();
            if (guardado.estado == EstadoArchivo.Corrupto || guardado.estado == EstadoArchivo.OtraVersion)
            {
                Debug.LogWarning("[Menú] Guardado no válido: " + guardado.error);
                menu.Avisar(menu.Datos.T(guardado.estado == EstadoArchivo.Corrupto ? "guardado_corrupto" : "guardado_version"),
                            string.IsNullOrEmpty(guardado.error) ? null : menu.Datos.T("guardado_detalle", guardado.error), null);
            }
        }

        /// <summary>Hilo menú 2: después de los logos (o al volver al menú): el tubo se enciende y entra la música.</summary>
        void Encender()
        {
            arranqueHecho = true;
            arranque = null;
            tInicio = Time.unscaledTime;
            negro = 1f;
            escritorio.Encender();
            sonido.Encender();
            TheFog.Sonido.MusicaMenu.Entrar(datos.musica.fundidoEntrada);
            claveAntes = -1;
        }

        void Rehacer()
        {
            guardado = GestorGuardado.Leer();
            var d = menu.Datos;
            var l = new List<PantallasMenu.Opcion>();
            if (guardado.HayPartida)
                l.Add(new PantallasMenu.Opcion { texto = d.T("continuar"), detalle = guardado.Actual.resumen, accion = Continuar });
            // Hilo menú 2: los nombres de la referencia de Josemi (NUEVO JUEGO, OPCIONES) y CRÉDITOS.
            l.Add(new PantallasMenu.Opcion { texto = d.T("menu_nueva"), accion = Nueva });
            l.Add(new PantallasMenu.Opcion { texto = d.T("menu_opciones"), accion = () => menu.AbrirAjustes() });
            l.Add(new PantallasMenu.Opcion { texto = d.T("ayuda"), accion = () => AbrirAviso("ayuda_024", null) });
            l.Add(new PantallasMenu.Opcion { texto = d.T("creditos"), accion = () => AbrirExtra(Extra.Creditos) });
            l.Add(new PantallasMenu.Opcion { texto = d.T("salir"), accion = () => menu.Preguntar(d.T("pregunta_salir_menu"), d.T("si_salir"), Salir) });
            menu.PonerLista(l, 0);
        }

        void Continuar()
        {
            menu.Ocupado = true;
            Irse();
            StartCoroutine(AFundido(() =>
            {
                if (!GestorGuardado.Continuar())
                {
                    cargando = false;
                    menu.Ocupado = false; negro = 0f; Rehacer();
                    TheFog.Sonido.MusicaMenu.Entrar(1.5f); sonido.Encender();
                }
            }, FundidoPartida));
        }

        void Nueva()
        {
            var d = menu.Datos;
            if (guardado.HayPartida) menu.Preguntar(d.T("pregunta_nueva"), d.T("si_nueva"), EmpezarNueva);
            else EmpezarNueva();
        }

        void EmpezarNueva()
        {
            // El aviso de contenido antes de cada partida nueva (canon: decisión del umbral). Texto en finales.json.
            // Hilo menú 2: en el monitor; con [ESC] se vuelve al menú sin empezar.
            AbrirAviso("aviso_contenido", () =>
            {
                menu.Ocupado = true;
                Irse();
                StartCoroutine(AFundido(() => GestorGuardado.NuevaPartida(AjustesJuego.SemillaFija), FundidoPartida));
            });
        }

        /// <summary>Coordinador, 2/12/2026: de dónde viene la acción, para que suene la tecla o el ratón.</summary>
        static SonidoEscritorio.Origen Origen(EntradaMenu e, bool conRaton)
        {
            if (conRaton) return SonidoEscritorio.Origen.Raton;
            return e != null && e.usaMando ? SonidoEscritorio.Origen.Mando : SonidoEscritorio.Origen.Teclado;
        }

        /// <summary>Hilo menú 2: al empezar o continuar partida, la música y el ordenador se van con el fundido.
        /// Coordinador, 2/12/2026: la disquetera lee y en el monitor sale el programa arrancando (A:\&gt;THEFOG).</summary>
        void Irse()
        {
            sonido.Cargando();
            cargando = true; tCarga = Time.unscaledTime;
            TheFog.Sonido.MusicaMenu.Salir(datos.musica.fundidoSalida);
            sonido.Apagar();
        }

        void Salir()
        {
            saliendo = true;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        IEnumerator AFundido(System.Action luego, float segundos = 0.9f)
        {
            // Al empezar partida, el negro tarda en llegar: primero se ve el programa arrancar (casi la mitad del tiempo).
            float espera = segundos > 1.5f ? segundos * 0.45f : 0f;
            for (float t = 0f; t < espera; t += Time.unscaledDeltaTime) yield return null;
            for (float t = negro; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.1f, segundos - espera)) { negro = t; yield return null; }
            negro = 1f;
            if (luego != null) luego();
        }

        /// <summary>
        /// Coordinador, 2/12/2026: el monitor al empezar partida, como un PC de 1987: la pantalla se borra, sale el
        /// indicador de la disquetera y se escribe la orden letra a letra; luego, «CARGANDO» con el cursor parpadeando.
        /// </summary>
        void DibujarCarga(Rect r, float a)
        {
            float H = r.height / 0.5505f;
            PintorMonitor.Preparar(H);
            var s = PintorMonitor.sOpcion;
            float t = Time.unscaledTime - tCarga;
            float ho = PintorMonitor.Alto(s);
            float x = r.x + r.width * 0.16f, y = r.y + r.height * 0.30f, sep = H * 0.0045f;
            const string orden = "THEFOG";
            int letras = Mathf.Clamp(Mathf.FloorToInt((t - 0.25f) / 0.09f), 0, orden.Length);
            bool cursor = Mathf.Repeat(t, 0.53f) < 0.3f;
            string l1 = "A:\\>" + orden.Substring(0, letras) + (letras < orden.Length && cursor ? "_" : "");
            PintorMonitor.TextoPantalla(new Rect(x, y, r.width * 0.7f, ho), l1, s, sep, PintorMonitor.Fosforo, a, TextAnchor.MiddleLeft);
            if (t > 0.25f + orden.Length * 0.09f + 0.25f)
            {
                string l2 = "CARGANDO" + (cursor ? "_" : "");
                PintorMonitor.TextoPantalla(new Rect(x, y + ho * 1.6f, r.width * 0.7f, ho), l2, s, sep, PintorMonitor.FosforoTenue, a, TextAnchor.MiddleLeft);
            }
        }

        // ------------------------------------------------------------ Hilo menú 2: créditos y avisos largos en el monitor

        void AbrirExtra(Extra e)
        {
            extra = e;
            ratonEnExtra = true;      // si el ratón ya está encima al abrir, no suena
            tExtra = Time.unscaledTime;
        }

        void AbrirAviso(string id, System.Action alAceptar)
        {
            var cat = CargaDatos.Finales;
            var a = cat != null ? cat.BuscarAviso(id) : null;
            if (a == null)
            {
                Debug.LogWarning("[Menú] No hay ningún aviso «" + id + "» en finales.json.");
                if (alAceptar != null) alAceptar();
                return;
            }
            avisoLargo = a;
            alAceptarAviso = alAceptar;
            AbrirExtra(Extra.AvisoLargo);
        }

        void CerrarExtra(bool aceptado)
        {
            var accion = extra == Extra.AvisoLargo && aceptado ? alAceptarAviso : null;
            extra = Extra.Ninguna;
            avisoLargo = null; alAceptarAviso = null;
            var o = Origen(entradaExtra, entradaExtra.clic);
            if (aceptado) sonido.Aceptar(o); else sonido.Volver(o);
            if (accion != null) accion();
        }

        void ActualizarExtra()
        {
            entradaExtra.Leer(false);
            if (Time.unscaledTime - tExtra < 0.15f) return;
            var k = UnityEngine.InputSystem.Keyboard.current;
            bool clic = entradaExtra.clic && zonaExtra.Contains(entradaExtra.raton);
            // El ratón que entra en VOLVER (créditos) o en el pie (avisos): el mismo «blip» que en el resto del menú.
            bool dentro = zonaExtra.Contains(entradaExtra.raton);
            if (dentro && !ratonEnExtra && entradaExtra.ratonMovido) sonido.Mover(SonidoEscritorio.Origen.Raton);
            ratonEnExtra = dentro;
            if (extra == Extra.Creditos)
            {
                if (entradaExtra.volver) CerrarExtra(false);
                else if (entradaExtra.aceptar || clic) CerrarExtra(true);
                return;
            }
            // Aviso largo: no se puede aceptar antes de sus segundos mínimos (como PantallaAviso); [ESC] vuelve atrás.
            bool listo = Time.unscaledTime - tExtra >= Mathf.Max(1f, avisoLargo.segundosMinimos);
            if (entradaExtra.volver) { CerrarExtra(false); return; }
            if (listo && (entradaExtra.aceptar || clic || (k != null && k.enterKey.wasPressedThisFrame))) CerrarExtra(true);
        }

        // ------------------------------------------------------------ Bucle

        void Update()
        {
            if (saliendo) return;
            if (arranque != null)
            {
                arranque.Actualizar();
                if (arranque.Terminado) Encender();
                return;
            }
            escritorio.Actualizar();
            if (!menu.Ocupado && negro > 0f) negro = Mathf.Max(0f, 1f - (Time.unscaledTime - tInicio) / 2.5f);

            if (extra != Extra.Ninguna) { if (!menu.Ocupado) ActualizarExtra(); }
            else
            {
                // Las teclas del ordenador: se mira qué ha cambiado con la entrada de este fotograma.
                int clave = menu.ClavePantalla, marcada = menu.Marcada;
                float valores = AjustesJuego.Volumen + AjustesJuego.Sensibilidad * 7f + (AjustesJuego.PantallaCompleta ? 3f : 0f) + AjustesJuego.AnchoPantalla * 0.001f
                              + AjustesJuego.AltoPantalla * 0.0001f + AjustesJuego.Brillo * 11f + AjustesJuego.Subtitulos * 13f;
                bool sobre = menu.RatonSobreAlgo;
                bool ocupadoAntes = menu.Ocupado;
                menu.Actualizar();
                var e = menu.Entrada;
#if UNITY_EDITOR
                if (e.arriba || e.abajo || e.izquierda || e.derecha || e.aceptar || e.volver || e.clic) Debug.Log("[Menú] entrada: " + e.origen);
#endif
                if (!ocupadoAntes)
                {
                    float valoresDespues = AjustesJuego.Volumen + AjustesJuego.Sensibilidad * 7f + (AjustesJuego.PantallaCompleta ? 3f : 0f) + AjustesJuego.AnchoPantalla * 0.001f
                                         + AjustesJuego.AltoPantalla * 0.0001f + AjustesJuego.Brillo * 11f + AjustesJuego.Subtitulos * 13f;
                    if (e.aceptar || (e.clic && sobre)) sonido.Aceptar(Origen(e, e.clic && sobre && !e.aceptar));
                    else if (e.volver && menu.ClavePantalla != clave) sonido.Volver(Origen(e, false));
                    else if (menu.Marcada != marcada || Mathf.Abs(valoresDespues - valores) > 0.00001f)
                    {
                        if (e.clic) sonido.Aceptar(SonidoEscritorio.Origen.Raton);     // un clic que cambia un ajuste: el botón
                        else sonido.Mover(Origen(e, e.ratonMovido && !(e.arriba || e.abajo || e.izquierda || e.derecha)));
                    }
                }
            }
            // El corte de tubo al cambiar de pantalla en el monitor.
            int ahora = (int)extra * 10 + menu.ClavePantalla;
            if (claveAntes >= 0 && ahora != claveAntes) escritorio.Corte();
            claveAntes = ahora;
        }

        void OnGUI()
        {
            EntradaMenu.ApuntarRatonGUI();
            GUI.depth = -100;
            if (arranque != null) { arranque.Dibujar(); return; }
            escritorio.Medir();
            escritorio.DibujarEscritorio();

            // Lo del monitor, encogido en vertical durante el corte de tubo.
            var pantalla = escritorio.Pantalla;
            float a = 1f - escritorio.Parpadeo();
            var antes = GUI.matrix;
            float k = escritorio.EscalaCorte;
            if (k < 0.999f) GUIUtility.ScaleAroundPivot(new Vector2(1f, k), pantalla.center);
            switch (extra)
            {
                case Extra.Creditos: zonaExtra = menu.DibujarCreditos(pantalla, datos.creditos, a); break;
                case Extra.AvisoLargo:
                    if (avisoLargo != null)
                        zonaExtra = menu.DibujarAvisoLargo(pantalla, avisoLargo.titulo, avisoLargo.texto, avisoLargo.pie,
                            Time.unscaledTime - tExtra >= Mathf.Max(1f, avisoLargo.segundosMinimos), a);
                    break;
                default:
                    menu.Monitor = pantalla;
                    if (cargando) DibujarCarga(pantalla, a);
                    else menu.Dibujar(menu.Datos.titulo, true, a);
                    break;
            }
            GUI.matrix = antes;
            escritorio.DibujarCristal();

            PintorMenu.Preparar();
            PintorMenu.Grano(0.05f);
            PintorMenu.Velo(negro, Color.black);
        }
    }
}
