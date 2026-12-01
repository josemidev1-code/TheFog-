using System;
using System.Collections;
using System.IO;
using TheFog.Cabana;
using TheFog.Entorno;
using TheFog.Partida;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheFog.Menu
{
    /// <summary>Archivos en Application.persistentDataPath con escritura segura (temporal y sustitución).</summary>
    public class AlmacenDisco : IAlmacenGuardado
    {
        public bool Existe(string ruta) { return File.Exists(ruta); }
        public string Leer(string ruta) { return File.ReadAllText(ruta); }
        public void Borrar(string ruta) { File.Delete(ruta); }
        public void Mover(string desde, string hasta) { File.Move(desde, hasta); }

        public void Escribir(string ruta, string texto)
        {
            string tmp = ruta + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(tmp, texto);
                if (File.Exists(ruta)) File.Replace(tmp, ruta, null);
                else File.Move(tmp, ruta);
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }
    }

    /// <summary>
    /// Hilo menú: la partida guardada vista desde el juego. Se instala solo (un objeto que no se destruye al cambiar de
    /// escena) y hace cuatro cosas:
    ///   1. Cada vez que ArranquePartida guarda, escribe además el guardado completo (escena, posición, hora, momento de la
    ///      cabaña, memoria del bosque y foto del estado) en thefog_&lt;ranura&gt;_completa.json. El anterior a la última
    ///      decisión se conserva en el mismo archivo.
    ///   2. Continuar: carga la escena guardada (Bosque o Valdara) y deja la partida donde estaba. En el bosque lo restaura
    ///      BosqueJuego.ReanudarGuardado (Assets/Scripts/Menu/ReanudarBosque.cs); en Valdara, esto mismo.
    ///   3. Muerte: al cazar a Daniel (o al salir la pantalla de muerte) se bloquea el guardado, el archivo vuelve al punto
    ///      de antes de la decisión que lo mata y, al pulsar continuar en la pantalla de muerte, se carga ese punto.
    ///   4. Nueva partida: borra la ranura y arranca el bosque con una semilla nueva (o la fijada para depurar).
    /// </summary>
    public class GestorGuardado : MonoBehaviour
    {
        public const string EscenaBosque = "Bosque";
        public const string EscenaValdara = "Valdara";
        public const string EscenaMenu = "Menu";
        /// <summary>Segundos: una pantalla de muerte que sale tan poco después de un guardado se toma por causada por esa decisión.</summary>
        public const float VentanaDecision = 8f;

        public static GestorGuardado Instancia { get; private set; }
        static readonly CargadorPartida.SerializadorUnity json = new CargadorPartida.SerializadorUnity();

        /// <summary>Lo que tiene que restaurar la escena que se está cargando (lo toma y lo vacía quien lo use).</summary>
        static GuardadoCompleto pendiente;
        /// <summary>Semilla para la partida nueva que se está cargando (0 = ninguna pedida).</summary>
        static int semillaPedida;
        static float tUltimoGuardado = -999f;
        static bool muriendo;
        static GuardadoCompleto puntoVuelta;

        /// <summary>Se está cargando una partida (escena o motor): nadie debe guardar ni morir mientras.</summary>
        public static bool Cargando { get; private set; }
        public static string UltimoError { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Instalar()
        {
            if (Instancia != null) return;
            var go = new GameObject("MENU · PARTIDA GUARDADA");
            DontDestroyOnLoad(go);
            Instancia = go.AddComponent<GestorGuardado>();
        }

        void OnEnable()
        {
            ArranquePartida.Guardada += AlGuardar;
            TheFog.Infectados.DirectorCazadores.DanielAlcanzado += AlSerAlcanzado;
            TheFog.Muerte.PantallaMuerte.AlMostrar += AlMostrarMuerte;
            TheFog.Muerte.PantallaMuerte.AlContinuar += AlContinuarMuerte;
        }

        void OnDisable()
        {
            ArranquePartida.Guardada -= AlGuardar;
            TheFog.Infectados.DirectorCazadores.DanielAlcanzado -= AlSerAlcanzado;
            TheFog.Muerte.PantallaMuerte.AlMostrar -= AlMostrarMuerte;
            TheFog.Muerte.PantallaMuerte.AlContinuar -= AlContinuarMuerte;
        }

        // ------------------------------------------------------------ Ranura

        public static string NombreRanura
        {
            get
            {
                var a = ArranquePartida.Instancia;
                return a != null && !string.IsNullOrEmpty(a.ranura) ? a.ranura : CargadorPartida.RanuraPorDefecto;
            }
        }

        public static RanuraGuardado Ranura(string ranura = null)
        {
            if (string.IsNullOrEmpty(ranura)) ranura = NombreRanura;
            return new RanuraGuardado(new AlmacenDisco(), json,
                Path.Combine(Application.persistentDataPath, "thefog_" + ranura + "_completa.json"),
                CargadorPartida.RutaGuardado(ranura));
        }

        /// <summary>Lo que hay guardado en la ranura por defecto (para el menú).</summary>
        public static LecturaGuardado Leer() { return Ranura(CargadorPartida.RanuraPorDefecto).Leer(); }

        // ------------------------------------------------------------ 1. Guardar

        void AlGuardar(ArranquePartida a)
        {
            if (muriendo || Cargando || a == null) return;
            var motor = ArranquePartida.Motor;
            if (motor == null || !motor.Empezada) return;
            try
            {
                var g = new GuardadoCompleto();
                g.guardadoEn = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                g.escena = SceneManager.GetActiveScene().name;
                g.motor = motor.Guardado();
                g.ahora = PartidaGuardada.Desde(motor.Estado);
                g.hayAhora = true;
                g.resumen = LogicaGuardado.Resumen(a.Catalogo, g.ahora);
                var bosque = UnityEngine.Object.FindFirstObjectByType<BosqueJuego>();
                if (bosque != null) bosque.RellenarGuardado(g);
                else
                {
                    BosqueJuego.MemoriaParaGuardar(g.bosque);
                    var w = UnityEngine.Object.FindFirstObjectByType<EntornoWalker>();
                    if (w != null) Posicion(g, w.transform.position, w.cam != null ? w.cam.transform.forward : w.transform.forward);
                }
                string error;
                if (Ranura(a.ranura).Guardar(g, out error)) tUltimoGuardado = Time.unscaledTime;
                else Debug.LogWarning("[Menú] No se pudo escribir el guardado completo: " + error);
            }
            catch (Exception ex) { Debug.LogWarning("[Menú] Guardado completo: " + ex); }
        }

        public static void Posicion(GuardadoCompleto g, Vector3 p, Vector3 f)
        {
            g.hayPosicion = true;
            g.px = p.x; g.py = p.y; g.pz = p.z;
            g.fx = f.x; g.fy = f.y; g.fz = f.z;
        }

        public static Vector3 Sitio(GuardadoCompleto g) { return new Vector3(g.px, g.py, g.pz); }
        public static Vector3 Mirada(GuardadoCompleto g)
        {
            var f = new Vector3(g.fx, g.fy, g.fz);
            return f.sqrMagnitude < 0.0001f ? Vector3.forward : f.normalized;
        }

        // ------------------------------------------------------------ 2. Continuar y partida nueva

        /// <summary>Hay una partida que se puede continuar en la ranura por defecto.</summary>
        public static bool HayPartida { get { return Leer().HayPartida; } }

        /// <summary>Continúa la partida guardada. false si no hay o no vale (el menú ya lo habrá avisado).</summary>
        public static bool Continuar()
        {
            var l = Leer();
            if (!l.HayPartida) { UltimoError = l.error; return false; }
            Instalar();
            Instancia.StartCoroutine(Instancia.CargarPartida(l.Actual));
            return true;
        }

        /// <summary>
        /// Carga el último guardado (lo usa la pantalla de muerte: tras morir, el último guardado ya es el de antes de la
        /// decisión que mató a Daniel). Si no hay ninguno, vuelve a cargar la escena en curso.
        /// </summary>
        public static void CargarUltimoGuardado()
        {
            Instalar();
            var l = Ranura().Leer();
            if (l.HayPartida) { Instancia.StartCoroutine(Instancia.CargarPartida(l.Actual)); return; }
            Debug.LogWarning("[Menú] No hay guardado al que volver (" + l.error + "): se vuelve a empezar la escena.");
            Desbloquear();
            var escena = SceneManager.GetActiveScene();
            if (escena.buildIndex >= 0) SceneManager.LoadScene(escena.buildIndex);
        }

        /// <summary>Partida nueva: borra la ranura y carga el bosque. semilla 0 = nueva (del reloj).</summary>
        public static void NuevaPartida(int semillaFija)
        {
            Instalar();
            Ranura(CargadorPartida.RanuraPorDefecto).Borrar(true);
            semillaPedida = semillaFija != 0 ? semillaFija : SemillaPartida.Nueva(DateTime.Now.Ticks);
            Debug.Log("[Menú] Partida nueva, semilla " + semillaPedida + (semillaFija != 0 ? " (fijada)" : ""));
            Instancia.StartCoroutine(Instancia.CargarEscena(EscenaBosque, null));
        }

        /// <summary>Vuelve al menú principal (desde la pausa). La partida ya está guardada tras la última decisión.</summary>
        public static void IrAlMenu()
        {
            Instalar();
            Instancia.StartCoroutine(Instancia.CargarEscena(EscenaMenu, null));
        }

        /// <summary>La semilla pedida para la partida nueva que arranca (y la olvida). 0 = ninguna.</summary>
        public static int TomarSemillaPedida()
        {
            int s = semillaPedida;
            semillaPedida = 0;
            return s;
        }

        /// <summary>El guardado que tiene que restaurar la escena «escena» (y lo olvida). null = nada que restaurar.</summary>
        public static GuardadoCompleto TomarPendiente(string escena)
        {
            if (pendiente == null || pendiente.escena != escena) return null;
            var g = pendiente;
            pendiente = null;
            return g;
        }

        IEnumerator CargarPartida(GuardadoCompleto g)
        {
            string escena = g.escena == EscenaValdara && Application.CanStreamedLevelBeLoaded(EscenaValdara) ? EscenaValdara : EscenaBosque;
            if (escena != g.escena) Debug.LogWarning("[Menú] La escena «" + g.escena + "» no está en la compilación: se continúa en el bosque.");
            g.escena = escena;
            if (escena == EscenaBosque) { yield return CargarEscena(EscenaBosque, g); yield break; }
            yield return CargarValdara(g);
        }

        /// <summary>Quita lo que viaja entre escenas (motor, viaje), devuelve el tiempo y carga la escena.</summary>
        IEnumerator CargarEscena(string escena, GuardadoCompleto g)
        {
            Cargando = true;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Limpiar();
            yield return null;               // Destroy se completa al final del fotograma
            pendiente = g;
            var op = SceneManager.LoadSceneAsync(escena, LoadSceneMode.Single);
            while (op != null && !op.isDone) yield return null;
            yield return null;
            Cargando = false;
            Desbloquear();
        }

        /// <summary>Continuar en el pueblo: el motor se carga antes de la escena (el director del pueblo lo lee al empezar).</summary>
        IEnumerator CargarValdara(GuardadoCompleto g)
        {
            Cargando = true;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Limpiar();
            yield return null;
            var go = new GameObject("MotorPartida");
            DontDestroyOnLoad(go);
            var a = go.AddComponent<ArranquePartida>();       // Awake: cartas, vecinos y una partida que se sustituye ahora
            a.empezarAlArrancar = false;
            a.cargarGuardadoAlArrancar = false;
            string error;
            if (!LogicaGuardado.CargarEnMotor(ArranquePartida.Motor, g, out error))
            {
                Debug.LogWarning("[Menú] No se pudo cargar la partida en el motor: " + error + ". Se continúa en el bosque.");
                Destroy(go);
                yield return null;
                g.escena = EscenaBosque;
                yield return CargarEscena(EscenaBosque, g);
                yield break;
            }
            ServicioPartida.Estado = ArranquePartida.Motor.Estado;
            BosqueJuego.PrepararMemoriaDesde(g.bosque);          // para que la vuelta en furgoneta encuentre el bosque como estaba
            var op = SceneManager.LoadSceneAsync(EscenaValdara, LoadSceneMode.Single);
            while (op != null && !op.isDone) yield return null;
            yield return null;
            EstanciaValdara.AlLlegar();
            yield return null;
            if (g.hayPosicion)
            {
                var w = UnityEngine.Object.FindFirstObjectByType<EntornoWalker>();
                if (w != null) { w.Teleport(Sitio(g)); w.LookAtPoint(Sitio(g) + Mirada(g) * 5f); }
            }
            Cargando = false;
            Desbloquear();
            Debug.Log("[Menú] Partida continuada en Valdara: " + g.resumen);
        }

        /// <summary>Quita el motor y el viaje que sobreviven a los cambios de escena (los vuelve a crear quien los necesite).</summary>
        static void Limpiar()
        {
            if (ArranquePartida.Instancia != null) Destroy(ArranquePartida.Instancia.gameObject);
            if (ViajeFurgoneta.Instancia != null) Destroy(ViajeFurgoneta.Instancia.gameObject);
            ServicioPartida.Estado = null;
        }

        // ------------------------------------------------------------ 3. Muerte

        /// <summary>Un cazador ha alcanzado a Daniel. Llega antes de que se guarde la decisión que lo mata (si la hay).</summary>
        void AlSerAlcanzado(string id, string contexto) { EmpiezaMuerte(false); }

        void AlMostrarMuerte(string id)
        {
            if (muriendo) return;
            // Nadie avisó antes: si se acaba de guardar, se entiende que ese guardado ya lleva la decisión que mata.
            EmpiezaMuerte(Time.unscaledTime - tUltimoGuardado < VentanaDecision);
        }

        void EmpiezaMuerte(bool ultimaTraeLaDecision)
        {
            if (muriendo || Cargando) return;
            var motor = ArranquePartida.Motor;
            if (motor != null && motor.Repitiendo) return;     // es la repetición de un guardado, no una muerte nueva
            muriendo = true;
            ArranquePartida.GuardarBloqueado = true;
            try { puntoVuelta = Ranura().Muerte(ultimaTraeLaDecision); }
            catch (Exception ex) { puntoVuelta = null; Debug.LogWarning("[Menú] Muerte: " + ex.Message); }
            Debug.Log("[Menú] Daniel muere. Se volverá a: " + (puntoVuelta != null ? puntoVuelta.resumen + " (" + puntoVuelta.guardadoEn + ")" : "la escena desde el principio"));
        }

        void AlContinuarMuerte(string id)
        {
            if (!muriendo) EmpiezaMuerte(Time.unscaledTime - tUltimoGuardado < VentanaDecision);
            CargarUltimoGuardado();
        }

        static void Desbloquear()
        {
            muriendo = false;
            puntoVuelta = null;
            ArranquePartida.GuardarBloqueado = false;
        }
    }
}
