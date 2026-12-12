using System.Collections.Generic;
using TheFog.Entorno;
using TheFog.Puesto;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheFog.Menu
{
    /// <summary>
    /// Hilo menú: el menú de pausa del juego (Reanudar, Ajustes, «Si lo necesitas», Menú principal, Salir del juego), con
    /// la misma letra que el principal sobre la vista congelada. En el bosque lo abre BosqueJuego (su Esc llama a
    /// BosqueJuego.AbrirPausaExterna); en las demás escenas de juego (Valdara) lo abre esto mismo con Esc o Start.
    /// Para el tiempo y el sonido y suelta el ratón; al cerrar lo deja todo como estaba.
    /// </summary>
    public class MenuPausa : MonoBehaviour
    {
        public static MenuPausa Instancia { get; private set; }
        public static bool Abierto { get { return Instancia != null && Instancia.abierto; } }

        PantallasMenu menu;
        bool abierto, abiertoEsteFotograma;
        float escalaAntes = 1f;
        bool audioAntes;
        CursorLockMode cursorAntes;
        bool cursorVisibleAntes;
        EntornoWalker walker;
        bool walkerCongeladoAntes;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Instalar()
        {
            if (Instancia != null) return;
            var go = new GameObject("MENU · PAUSA Y AJUSTES");
            DontDestroyOnLoad(go);
            Instancia = go.AddComponent<MenuPausa>();
            go.AddComponent<CapaBrillo>();
            // El bosque pregunta por aquí (sin depender de este hilo: si no está, usa su pausa de siempre).
            BosqueJuego.AbrirPausaExterna = () => Instancia != null && Instancia.Abrir();
            BosqueJuego.PausaExternaAbierta = () => Abierto;
            AjustesJuego.Cargar();
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; }

        /// <summary>Abre la pausa. false si ahora no se puede (ya abierta, otra pantalla encima).</summary>
        public bool Abrir()
        {
            if (abierto || TheFog.Muerte.PantallaMuerte.Activa || TheFog.Muerte.PantallaAviso.Activa || GestorGuardado.Cargando) return false;
            if (menu == null) menu = new PantallasMenu(PantallasMenu.Modo.Pausa);
            var d = menu.Datos;
            var l = new List<PantallasMenu.Opcion>
            {
                new PantallasMenu.Opcion { texto = d.T("reanudar"), accion = Cerrar },
                new PantallasMenu.Opcion { texto = d.T("ajustes"), accion = () => menu.AbrirAjustes() },
                new PantallasMenu.Opcion { texto = d.T("ayuda"), accion = PantallasMenu.Ayuda },
                new PantallasMenu.Opcion { texto = d.T("ir_menu"), libre = Application.CanStreamedLevelBeLoaded(GestorGuardado.EscenaMenu),
                                           accion = () => menu.Preguntar(d.T("pregunta_menu"), d.T("si_menu"), IrAlMenu) },
                new PantallasMenu.Opcion { texto = d.T("salir_juego"), accion = () => menu.Preguntar(d.T("pregunta_salir"), d.T("si_salir"), Salir) },
            };
            menu.PonerLista(l, 0);
            menu.VolverALista();
            menu.Ocupado = false;
            abierto = true;
            abiertoEsteFotograma = true;
            escalaAntes = Time.timeScale > 0f ? Time.timeScale : 1f;
            audioAntes = AudioListener.pause;
            cursorAntes = Cursor.lockState; cursorVisibleAntes = Cursor.visible;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            // Hilo vistas 2: el juego se queda detrás, congelado, oscuro y desenfocado.
            if (!FondoPausa.Capturar()) StartCoroutine(FondoPausa.Foto());
            walker = UnityEngine.Object.FindAnyObjectByType<EntornoWalker>();
            if (walker != null) { walkerCongeladoAntes = walker.congelado; walker.congelado = true; }
            return true;
        }

        public void Cerrar()
        {
            if (!abierto) return;
            abierto = false;
            AjustesJuego.Guardar();
            Time.timeScale = escalaAntes;
            AudioListener.pause = audioAntes;
            Cursor.lockState = cursorAntes; Cursor.visible = cursorVisibleAntes;
            if (walker != null) walker.congelado = walkerCongeladoAntes;
            FondoPausa.Soltar();     // Hilo vistas 2
        }

        // Hilo vistas 2: el único sonido de la pausa, un clic mínimo al moverse (suena con el oyente en pausa).
        // Nada de ambiente: el director de silencio trata la pausa como negro.
        AudioSource fuenteClic;
        AudioClip clic;
        public static void Clic()
        {
            var i = Instancia;
            if (i == null) return;
            if (i.fuenteClic == null)
            {
                i.fuenteClic = i.gameObject.AddComponent<AudioSource>();
                i.fuenteClic.playOnAwake = false; i.fuenteClic.spatialBlend = 0f; i.fuenteClic.ignoreListenerPause = true;
                i.clic = Resources.Load<AudioClip>("Audio/Real/interruptor_1");
            }
            if (i.clic != null) i.fuenteClic.PlayOneShot(i.clic, 0.07f);
        }

        void IrAlMenu()
        {
            menu.Ocupado = true;
            abierto = false;
            AjustesJuego.Guardar();
            Time.timeScale = 1f;
            AudioListener.pause = false;
            GestorGuardado.IrAlMenu();
        }

        void Salir()
        {
            AjustesJuego.Guardar();
            Time.timeScale = 1f;
            AudioListener.pause = false;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Update()
        {
            if (abierto)
            {
                if (abiertoEsteFotograma) { abiertoEsteFotograma = false; return; }   // la tecla que la abrió no la cierra
                if (walker != null) walker.congelado = true;
                Time.timeScale = 0f;      // la tarjeta de ayuda, al cerrarse, devolvía el tiempo a 1 con la pausa aún abierta
                if (menu.Actualizar()) Cerrar();          // Esc o B en la lista: reanudar
                return;
            }
            // Fuera del bosque (que la abre él) y del menú, Esc abre la pausa.
            if (!PInput.Pause || GestorGuardado.Cargando) return;
            string escena = SceneManager.GetActiveScene().name;
            if (escena == GestorGuardado.EscenaMenu || UnityEngine.Object.FindAnyObjectByType<BosqueJuego>() != null) return;
            if (TheFog.Cabana.ViajeFurgoneta.EnCurso) return;
            Abrir();
        }

        void OnGUI()
        {
            if (!abierto || menu == null) return;
            // Con la tarjeta de ayuda encima no se pinta la pausa: la tapaba y el juego parecía colgado (partida del 7/12/2026).
            if (TheFog.Muerte.PantallaAviso.Activa) return;
            EntradaMenu.ApuntarRatonGUI();
            GUI.depth = -20000;
            PintorMenu.Preparar();
            FondoPausa.Dibujar(1f);                                  // Hilo vistas 2: sin papel, el juego detrás
            menu.Dibujar(menu.Datos.T("pausa_titulo"), false, 1f);
            PintorMenu.Grano(0.06f);
        }
    }
}
