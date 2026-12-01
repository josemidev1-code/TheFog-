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
            try { c = Resources.Load<AudioClip>(cfg.menuClip); } catch (System.Exception) { c = null; }
            if (c == null) { Debug.LogWarning("[Silencio] Falta Resources/" + cfg.menuClip + ": el menú queda en silencio."); enabled = false; return; }
            fuente = gameObject.AddComponent<AudioSource>();
            fuente.clip = c;
            fuente.loop = true;
            fuente.playOnAwake = false;
            fuente.spatialBlend = 0f;
            fuente.bypassReverbZones = true;
            fuente.priority = 32;
            fuente.volume = 0f;
            var lp = gameObject.AddComponent<AudioLowPassFilter>();
            lp.cutoffFrequency = Mathf.Clamp(cfg.menuCorte, 60f, 22000f);
            objetivo = Mathf.Clamp01(cfg.menuVolumen);
            fundido = Mathf.Max(0.1f, cfg.menuFundido);
            fuente.Play();
        }

        void Update()
        {
            if (fuente == null) return;
            // Tiempo real: el menú puede tener el juego en pausa (timeScale 0).
            fuente.volume = Mathf.MoveTowards(fuente.volume, objetivo, objetivo / fundido * Time.unscaledDeltaTime);
        }
    }
}
