using UnityEngine;

namespace TheFog.Partida
{
    /// <summary>
    /// Arranca el motor de partida: carga cartas y vecinos, crea el estado (partida nueva con semilla, o la guardada) y lo
    /// registra en ServicioPartida.Estado para que los diálogos apliquen efectos y consulten condiciones.
    /// Va en un objeto vacío de la escena (menú THE FOG → Partida → Añadir motor de partida a la escena).
    /// No dibuja nada: la interfaz escucha los eventos de Motor (DepuracionPartida es la mínima, para probar).
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class ArranquePartida : MonoBehaviour
    {
        public static ArranquePartida Instancia { get; private set; }
        public static MotorPartida Motor { get { return Instancia != null ? Instancia.motor : null; } }

        [Tooltip("0 = semilla nueva cada partida. Otro valor = siempre la misma partida (para probar).")]
        public int semilla = 0;
        [Tooltip("Si hay partida guardada, cargarla en vez de empezar una nueva.")]
        public bool cargarGuardadoAlArrancar = false;
        [Tooltip("Llamar a Motor.Empezar() en Start. Desmarcar si otra capa decide cuándo empieza.")]
        public bool empezarAlArrancar = true;
        public bool noDestruirAlCambiarEscena = false;
        public string ranura = CargadorPartida.RanuraPorDefecto;
        [Tooltip("Guardar tras cada decisión (CALIDAD.md: no hay vuelta atrás).")]
        public bool guardarTrasCadaDecision = true;

        // Hilo menú: el guardado completo (escena, posición, foto del estado y copia de antes de cada decisión) escucha aquí.
        /// <summary>Tras cada guardado correcto (el archivo del motor ya está escrito).</summary>
        public static event System.Action<ArranquePartida> Guardada;
        /// <summary>Hilo menú: mientras es true no se guarda nada (Daniel está muriendo: la decisión que lo mata no se
        /// escribe y al continuar se vuelve a antes de ella).</summary>
        public static bool GuardarBloqueado;

        MotorPartida motor;
        public CatalogoPartida Catalogo { get; private set; }
        public string UltimoError { get; private set; }

        void Awake()
        {
            if (Instancia != null && Instancia != this)
            {
                Debug.LogWarning("[Partida] Ya hay un ArranquePartida en la escena; se desactiva este.");
                enabled = false;
                return;
            }
            Instancia = this;
            if (noDestruirAlCambiarEscena) DontDestroyOnLoad(gameObject);
            EstadoPartida.Aviso = Debug.LogWarning;

            Catalogo = CargadorPartida.CargarCatalogo();
            var errores = Catalogo.Validar();
            foreach (string e in errores) Debug.LogWarning("[Partida] Datos: " + e);
            Debug.Log("[Partida] " + Catalogo.cartas.Count + " cartas, " + Catalogo.vecinos.Count + " vecinos, " + errores.Count + " avisos de datos.");

            NuevaPartida(semilla, false);
            if (cargarGuardadoAlArrancar && CargadorPartida.ExisteGuardado(ranura)) CargarPartida(false);
        }

        void Start()
        {
            if (empezarAlArrancar && motor != null && !motor.Empezada) motor.Empezar();
        }

        void OnDestroy()
        {
            if (Instancia != this) return;
            if (motor != null && ServicioPartida.Estado == motor.Estado) ServicioPartida.Estado = null;
            Instancia = null;
        }

        /// <summary>Partida nueva. semillaFija 0 = semilla del reloj.</summary>
        public void NuevaPartida(int semillaFija, bool empezar = true)
        {
            int s = semillaFija != 0 ? semillaFija : AzarPartida.SemillaNueva();
            var estado = EstadoPartida.Nueva(Catalogo.Reglas, Catalogo.vecinos, s);
            motor = new MotorPartida(Catalogo, estado);
            motor.DecisionTomada += AlDecidir;
            ServicioPartida.Estado = estado;
            Debug.Log("[Partida] Partida nueva, semilla " + s);
            if (empezar) motor.Empezar();
        }

        void AlDecidir()
        {
            if (guardarTrasCadaDecision) GuardarPartida();
        }

        public bool GuardarPartida()
        {
            if (GuardarBloqueado) { Debug.Log("[Partida] Guardado bloqueado (pantalla de muerte): no se escribe."); return false; }   // Hilo menú
            string error;
            bool ok = CargadorPartida.Guardar(motor.Guardado(), ranura, out error);
            UltimoError = error;
            if (ok)
            {
                Debug.Log("[Partida] Guardada en " + CargadorPartida.RutaGuardado(ranura));
                if (Guardada != null) { try { Guardada(this); } catch (System.Exception ex) { Debug.LogWarning("[Partida] Tras guardar: " + ex); } }   // Hilo menú
            }
            else Debug.LogWarning("[Partida] No se pudo guardar: " + error);
            return ok;
        }

        /// <summary>Carga la partida guardada y vuelve a entrar en su fase (salen las mismas cartas: el azar se repite).</summary>
        public bool CargarPartida(bool empezar = true)
        {
            string error;
            var g = CargadorPartida.Leer(ranura, out error);
            bool ok = g != null && motor.Cargar(g, out error, empezar);
            UltimoError = error;
            if (!ok) { Debug.LogWarning("[Partida] No se pudo cargar: " + error); return false; }
            ServicioPartida.Estado = motor.Estado;
            Debug.Log("[Partida] Cargada: día " + motor.Estado.dia + ", " + motor.Estado.fase);
            return true;
        }
    }
}
