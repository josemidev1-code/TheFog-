using System;
using System.Collections.Generic;
using TheFog.Partida;

namespace TheFog.Menu
{
    /// <summary>Una entrada del diario del bosque (J), como se guarda.</summary>
    [Serializable]
    public class EntradaGuardada
    {
        public string fecha;
        public string texto;
        public bool vista;
    }

    /// <summary>Un aviso de la tablet de cámaras, como se guarda.</summary>
    [Serializable]
    public class AvisoGuardado
    {
        public string hora;
        public string texto;
        public bool alerta;
    }

    /// <summary>
    /// Lo que el bosque recuerda de Daniel y no está en el estado del motor: el diario, lo que lleva encima, la tablet y lo
    /// decidido con Fred. Es lo mismo que el hilo cabaña guarda en memoria al subir a la furgoneta (MemoriaCabana).
    /// </summary>
    [Serializable]
    public class MemoriaBosqueGuardada
    {
        public bool activa;
        public List<EntradaGuardada> diario = new List<EntradaGuardada>();
        public List<string> inventario = new List<string>();
        public List<AvisoGuardado> avisos = new List<AvisoGuardado>();
        public float pilas = 0.94f;
        public bool observoPista;
        public bool caminoComprobado;
        /// <summary>Pendiente, Acogido, Manta o Rechazado (BosqueJuego.DecisionFred).</summary>
        public string decisionFred = "Pendiente";
    }

    /// <summary>
    /// Hilo menú: una partida guardada entera. Además de lo que guarda el motor (foto del inicio de la fase + acciones, que
    /// al repetirse dejan la misma carta o el mismo visitante en pantalla), lleva:
    ///   · «ahora»: la foto completa del estado en el momento de guardar (lo que cambiaron diálogos, cabaña y Valdara sin
    ///     pasar por el motor);
    ///   · la escena (Bosque o Valdara), la hora del reloj, la posición y la mirada de Daniel;
    ///   · el momento del día en la cabaña (mañana esperando la furgoneta, de vuelta del pueblo…);
    ///   · la memoria del bosque (diario, inventario, tablet, Fred).
    /// Sin diccionarios ni null: lo escriben JsonUtility (Unity) y System.Text.Json (pruebas de tools/menu).
    /// </summary>
    [Serializable]
    public class GuardadoCompleto
    {
        /// <summary>Sube cuando cambia este formato. Un archivo de otra versión no se carga: se avisa y se ofrece empezar.</summary>
        public const int VersionActual = 1;
        public const string Juego = "THE FOG";

        public int version = VersionActual;
        public string juego = Juego;
        public string guardadoEn = "";
        /// <summary>Nombre de la escena: «Bosque» o «Valdara».</summary>
        public string escena = "";
        /// <summary>Lo que se enseña en el menú («Jueves, 12 de noviembre de 1987 · Tarde»).</summary>
        public string resumen = "";

        // ---- El día en la cabaña (hilo cabaña: EngancheCabana)
        /// <summary>"", "manana" o "tarde".</summary>
        public string momentoCabana = "";
        /// <summary>La mañana espera a que Daniel suba a la furgoneta.</summary>
        public bool esperaFurgoneta;
        /// <summary>Hoy ya bajó al pueblo.</summary>
        public bool bajoHoy;
        /// <summary>Lo automático de la mañana (el informativo) aún no ha salido.</summary>
        public bool autoManana;
        /// <summary>De vuelta del pueblo: la tarde empieza al entrar en la cabaña.</summary>
        public bool esperaEntrar;

        // ---- Hora y sitio
        /// <summary>Hora del reloj de arriba al guardar («17:40»). Vacío = la de la fase.</summary>
        public string hora = "";
        public bool hayPosicion;
        public float px, py, pz;
        /// <summary>Hacia dónde miraba (vector de la cámara).</summary>
        public float fx, fy, fz;

        // ---- Partida
        /// <summary>Lo que guarda el motor: foto del inicio de la fase y acciones (se repiten al cargar).</summary>
        public PartidaGuardada motor = new PartidaGuardada();
        public bool hayAhora;
        /// <summary>Foto completa del estado al guardar (acciones vacías).</summary>
        public PartidaGuardada ahora = new PartidaGuardada();
        public MemoriaBosqueGuardada bosque = new MemoriaBosqueGuardada();
    }

    /// <summary>
    /// El archivo de la ranura: el último guardado y el anterior a la última decisión (para volver tras una muerte).
    /// </summary>
    [Serializable]
    public class ArchivoGuardado
    {
        public int version = GuardadoCompleto.VersionActual;
        public string juego = GuardadoCompleto.Juego;
        public GuardadoCompleto actual = new GuardadoCompleto();
        public bool hayAnterior;
        public GuardadoCompleto anterior = new GuardadoCompleto();
        /// <summary>Daniel murió y «actual» ya es el punto al que se vuelve.</summary>
        public bool trasMuerte;
    }
}
