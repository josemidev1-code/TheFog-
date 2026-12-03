using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheFog.Sonido
{
    /// <summary>
    /// Hilo sonido y silencio: la música del menú principal (regla 9: solo el menú y el cierre de la demo). Una nota grave
    /// sostenida, muy baja: el bucle de Audio/Sint/dron_bucle (graves desafinados que baten) con un paso bajo que le quita el
    /// aire y el parcial agudo. No hay archivo nuevo: se reutiliza lo que ya hay (ver silencio.json → menuClip, menuVolumen,
    /// menuCorte). Se pone sola al cargar la escena del menú (nombre «Menu», el de GestorGuardado.EscenaMenu, o una escena con
    /// un componente MenuPrincipal) y se va con ella. No toca nada del hilo menú.
    /// </summary>
    public class MusicaMenu : MonoBehaviour
    {
        /// <summary>El nombre de la escena del menú (GestorGuardado.EscenaMenu, repetido para no depender del hilo menú).</summary>
        public const string EscenaMenu = "Menu";

        AudioSource fuente;
        float objetivo, fundido = 4f;

        // Hilo menú 2: la música de verdad del menú (la hace Josemi) y lo que pide el menú del escritorio. Lo ponen
        // MenuPrincipal (en Awake, antes de este Start) y el menú al empezar partida; sin menú, todo como estaba.
        /// <summary>Hilo menú 2: Resources/Audio/Menu/musica_menu (.ogg o .wav). Si existe, suena esta en vez de la nota.</summary>
        public static string RecursoMusica = "Audio/Menu/musica_menu";
        /// <summary>Hilo menú 2: volumen de musica_menu (la nota sigue con el de silencio.json).</summary>
        public static float VolumenMusica = 0.22f;
        /// <summary>Hilo menú 2: true mientras la secuencia de logos (silencio casi total: no suena nada).</summary>
        public static bool EnEspera;
        static float fundidoPedido = -1f;
        static bool saliendo;

        /// <summary>Hilo menú 2: empieza (o vuelve) a sonar con un fundido de entrada de «segundos».</summary>
        public static void Entrar(float segundos) { EnEspera = false; saliendo = false; fundidoPedido = Mathf.Max(0.1f, segundos); }
        /// <summary>Hilo menú 2: se va con un fundido de salida de «segundos» (al empezar o continuar partida).</summary>
        public static void Salir(float segundos) { saliendo = true; fundidoPedido = Mathf.Max(0.05f, segundos); }
        bool esMusica;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AlArrancar()
        {
            SceneManager.sceneLoaded -= AlCargar;
            SceneManager.sceneLoaded += AlCargar;
            Comprobar(SceneManager.GetActiveScene());
        }

        static void AlCargar(Scene e, LoadSceneMode m) { if (m == LoadSceneMode.Single) Comprobar(e); }

        static void Comprobar(Scene e)
        {
            try
            {
                if (!EsMenu(e)) return;
                if (UnityEngine.Object.FindAnyObjectByType<MusicaMenu>() != null) return;
                new GameObject("MÚSICA DEL MENÚ").AddComponent<MusicaMenu>();
            }
            catch (System.Exception x) { Debug.LogWarning("[Silencio] Música del menú: " + x.Message); }
        }

        static bool EsMenu(Scene e)
        {
            if (e.name == EscenaMenu) return true;
            // Por si la escena se llama de otra manera: ¿hay un MenuPrincipal? (por nombre de tipo, sin depender del hilo menú)
            var todos = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < todos.Length; i++)
                if (todos[i] != null && todos[i].GetType().Name == "MenuPrincipal") return true;
            return false;
        }

        void Start()
        {
            var cfg = DirectorSilencio.Datos;
            AudioClip c = null;
            // Hilo menú 2: primero la música del menú, si Josemi la ha puesto; si no, la nota de siempre.
            try { c = string.IsNullOrEmpty(RecursoMusica) ? null : Resources.Load<AudioClip>(RecursoMusica); } catch (System.Exception) { c = null; }
            esMusica = c != null;
            if (esMusica) Debug.Log("[Silencio] Música del menú: Resources/" + RecursoMusica);
            if (c == null) { try { c = Resources.Load<AudioClip>(cfg.menuClip); } catch (System.Exception) { c = null; } }
            if (c == null) { Debug.LogWarning("[Silencio] Falta Resources/" + cfg.menuClip + ": el menú queda en silencio."); enabled = false; return; }
            fuente = gameObject.AddComponent<AudioSource>();
            fuente.clip = c;
            fuente.loop = true;
            fuente.playOnAwake = false;
            fuente.spatialBlend = 0f;
            fuente.bypassReverbZones = true;
            fuente.priority = 32;
            fuente.volume = 0f;
            if (!esMusica)      // Hilo menú 2: el paso bajo es para la nota; la música va tal cual
            {
                var lp = gameObject.AddComponent<AudioLowPassFilter>();
                lp.cutoffFrequency = Mathf.Clamp(cfg.menuCorte, 60f, 22000f);
            }
            objetivo = Mathf.Clamp01(esMusica ? VolumenMusica : cfg.menuVolumen);
            fundido = Mathf.Max(0.1f, cfg.menuFundido);
            fuente.Play();
        }

        void Update()
        {
            if (fuente == null) return;
            // Tiempo real: el menú puede tener el juego en pausa (timeScale 0).
            // Hilo menú 2: callada durante los logos, fundido de entrada tras ellos y de salida al empezar partida.
            if (fundidoPedido > 0f) { fundido = fundidoPedido; fundidoPedido = -1f; }
            float meta = EnEspera || saliendo ? 0f : objetivo;
            if (EnEspera) { fuente.volume = 0f; return; }
            fuente.volume = Mathf.MoveTowards(fuente.volume, meta, Mathf.Max(objetivo, 0.001f) / fundido * Time.unscaledDeltaTime);
        }
    }
}
