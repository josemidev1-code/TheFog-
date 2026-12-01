using System.Collections;
using System.Collections.Generic;
using TheFog.Muerte;
using UnityEngine;

namespace TheFog.Menu
{
    /// <summary>
    /// Hilo menú: el menú principal (escena Menu, la genera THE FOG → Compilar → Construir escena del menú). La imagen es
    /// la escena 3D de detrás (la torre en la niebla); aquí solo va la letra: Continuar (si hay partida), Nueva partida
    /// (pregunta si hay partida y enseña el aviso de contenido), Ajustes, «Si lo necesitas» (tarjeta 024 / 112) y Salir.
    /// Si el guardado está dañado o es de otra versión, lo avisa al entrar y ofrece empezar de nuevo.
    /// F8: semilla fija para depurar (ajuste oculto).
    /// </summary>
    public class MenuPrincipal : MonoBehaviour
    {
        PantallasMenu menu;
        LecturaGuardado guardado;
        float negro = 1f, tInicio;
        bool saliendo;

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
            tInicio = Time.unscaledTime;
            Rehacer();
            if (guardado.estado == EstadoArchivo.Corrupto || guardado.estado == EstadoArchivo.OtraVersion)
            {
                Debug.LogWarning("[Menú] Guardado no válido: " + guardado.error);
                menu.Avisar(menu.Datos.T(guardado.estado == EstadoArchivo.Corrupto ? "guardado_corrupto" : "guardado_version"),
                            string.IsNullOrEmpty(guardado.error) ? null : menu.Datos.T("guardado_detalle", guardado.error), null);
            }
        }

        void Rehacer()
        {
            guardado = GestorGuardado.Leer();
            var d = menu.Datos;
            var l = new List<PantallasMenu.Opcion>();
            if (guardado.HayPartida)
                l.Add(new PantallasMenu.Opcion { texto = d.T("continuar"), detalle = guardado.Actual.resumen, accion = Continuar });
            l.Add(new PantallasMenu.Opcion { texto = d.T("nueva"), accion = Nueva });
            l.Add(new PantallasMenu.Opcion { texto = d.T("ajustes"), accion = () => menu.AbrirAjustes() });
            l.Add(new PantallasMenu.Opcion { texto = d.T("ayuda"), accion = PantallasMenu.Ayuda });
            l.Add(new PantallasMenu.Opcion { texto = d.T("salir"), accion = () => menu.Preguntar(d.T("pregunta_salir_menu"), d.T("si_salir"), Salir) });
            menu.PonerLista(l, 0);
        }

        void Continuar()
        {
            menu.Ocupado = true;
            StartCoroutine(AFundido(() => { if (!GestorGuardado.Continuar()) { menu.Ocupado = false; negro = 0f; Rehacer(); } }));
        }

        void Nueva()
        {
            var d = menu.Datos;
            if (guardado.HayPartida) menu.Preguntar(d.T("pregunta_nueva"), d.T("si_nueva"), EmpezarNueva);
            else EmpezarNueva();
        }

        void EmpezarNueva()
        {
            menu.Ocupado = true;
            // El aviso de contenido antes de cada partida nueva (canon: decisión del umbral). Texto en finales.json.
            StartCoroutine(AFundido(() => PantallaAviso.Mostrar("aviso_contenido", () => GestorGuardado.NuevaPartida(AjustesJuego.SemillaFija))));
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

        IEnumerator AFundido(System.Action luego)
        {
            for (float t = negro; t < 1f; t += Time.unscaledDeltaTime / 0.9f) { negro = t; yield return null; }
            negro = 1f;
            if (luego != null) luego();
        }

        void Update()
        {
            if (saliendo) return;
            if (!menu.Ocupado && negro > 0f) negro = Mathf.Max(0f, 1f - (Time.unscaledTime - tInicio) / 2.5f);
            menu.Actualizar();
        }

        void OnGUI()
        {
            GUI.depth = -100;
            PintorMenu.Preparar();
            // La letra sobre la escena; abajo a la izquierda, un poco más oscuro para que se lea.
            PintorMenu.Velo(0.18f, Color.black);
            menu.Dibujar(menu.Datos.titulo, true, 1f - negro * 0.9f);
            PintorMenu.Grano(0.10f);
            PintorMenu.Velo(negro, Color.black);
        }
    }
}
