using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Sonido
{
    /// <summary>
    /// Hilo mezcla: la solución común para que los sonidos no se corten en seco ni se amontonen.
    ///
    ///   · Soltar(fuente): en vez de Stop(). Lo que estaba sonando pasa a una «cola» (una fuente de reserva con el mismo
    ///     clip, posición, tono, filtro y volumen) que se apaga en unos milisegundos; la fuente original queda libre en el
    ///     acto para lo siguiente. Así, reutilizar una fuente (Stop → clip → Play) ya no da un chasquido ni corta la cola
    ///     del sonido anterior: se funde.
    ///   · Cabe(categoría, máximo, duración): limitador de voces para los PlayOneShot que se disparan a menudo (capas de
    ///     pisada, ropa, pasos del cazador…). Si ya suenan «máximo» de esa categoría, o el mismo disparo llega dos veces en
    ///     el mismo instante, no suena.
    ///   · Prioridades: una tabla única (Prioridad.*) para que, si Unity se queda sin voces reales, lo primero que se calle
    ///     sea el detalle y nunca una voz, un susto o la base del ambiente.
    ///   · Vista 2D: mientras una vista (tele, ventana, diario) tiene su propio bucle, el mundo baja el mismo sonido para que
    ///     no suene dos veces (EnVista / FactorVistaTele / TapaLecho).
    ///
    /// Los silencios a propósito (el hueco antes de un susto, el silencio del cazador al mirar) se respetan: Soltar con
    /// fundidos de 40–60 ms sigue siendo silencio de golpe al oído, pero sin el clic de cortar la onda a medias.
    /// </summary>
    public class Mezcla : MonoBehaviour
    {
        // ------------------------------------------------------------------ tiempos de fundido (segundos)

        /// <summary>Cortar algo de golpe a propósito (silencio del cazador, cambio de canal): sin clic.</summary>
        public const float Seco = 0.04f;
        /// <summary>Reutilizar una fuente de efecto (pisadas, efectos 3D, golpes): la cola del anterior se va enseguida.</summary>
        public const float Efecto = 0.08f;
        /// <summary>Cambio de bucle o de canción.</summary>
        public const float Bucle = 0.25f;
        /// <summary>Música que se va porque llega otra.</summary>
        public const float Musica = 0.6f;

        // ------------------------------------------------------------------ prioridades (0 = la última en callarse)

        /// <summary>Tabla única de prioridades de AudioSource (Unity: 0 la más importante, 256 la primera en perderse).</summary>
        public static class Prioridad
        {
            public const int Voz = 16;          // diálogo, tele, radio, voces intrusas
            public const int Susto = 24;        // golpes del guion, cazadores, negros
            public const int Interfaz = 40;     // efectos sin posición de Daniel
            public const int Lecho = 56;        // viento, noche: si se pierde se nota el hueco
            public const int Musica = 72;       // muy al fondo, pero entera
            public const int Pasos = 96;
            public const int Efecto3D = 112;
            public const int Detalle = 160;     // ropa, crujidos, capas de peso, colas
        }

        // ------------------------------------------------------------------ colas

        const int MaxColas = 16;

        class Cola
        {
            public AudioSource fuente;
            public AudioLowPassFilter paso;
            public float vel;           // volumen por segundo
            public bool viva;
        }

        static Mezcla instancia;
        readonly List<Cola> colas = new List<Cola>();

        static Mezcla Asegurar()
        {
            if (instancia != null) return instancia;
            var go = new GameObject("MEZCLA (colas de sonido)");
            DontDestroyOnLoad(go);
            instancia = go.AddComponent<Mezcla>();
            return instancia;
        }

        void OnDestroy() { if (instancia == this) instancia = null; }

        /// <summary>
        /// En vez de f.Stop(): lo que suena en «f» sigue un momento en una cola que se apaga en «segundos», y «f» queda
        /// parada y libre en el acto. Si no sonaba (o no se oía) es un Stop() normal. Nunca lanza excepciones.
        /// </summary>
        public static void Soltar(AudioSource f, float segundos = Efecto)
        {
            if (f == null) return;
            try
            {
                if (!f.isPlaying || f.clip == null || f.volume <= 0.002f || segundos <= 0f || !Application.isPlaying) { f.Stop(); return; }
                var m = Asegurar();
                var c = m.Libre();
                if (c == null) { f.Stop(); return; }
                Copiar(f, c);
                int muestra = f.timeSamples;
                f.Stop();
                c.fuente.timeSamples = Mathf.Clamp(muestra, 0, Mathf.Max(0, c.fuente.clip.samples - 1));
                c.fuente.Play();
                c.vel = c.fuente.volume / Mathf.Max(0.01f, segundos);
                c.viva = true;
            }
            catch (System.Exception) { try { f.Stop(); } catch (System.Exception) { } }
        }

        Cola Libre()
        {
            for (int i = 0; i < colas.Count; i++)
                if (!colas[i].viva && colas[i].fuente != null) return colas[i];
            if (colas.Count >= MaxColas)
            {
                // Todas ocupadas: la más baja se corta (ya casi no se oye).
                Cola baja = null;
                for (int i = 0; i < colas.Count; i++)
                    if (colas[i].fuente != null && (baja == null || colas[i].fuente.volume < baja.fuente.volume)) baja = colas[i];
                if (baja != null) { baja.fuente.Stop(); baja.viva = false; }
                return baja;
            }
            var go = new GameObject("Cola " + colas.Count);
            go.transform.SetParent(transform, false);
            var c = new Cola();
            c.fuente = go.AddComponent<AudioSource>();
            c.fuente.playOnAwake = false;
            c.paso = go.AddComponent<AudioLowPassFilter>();
            c.paso.cutoffFrequency = 22000f;
            colas.Add(c);
            return c;
        }

        static void Copiar(AudioSource f, Cola c)
        {
            var d = c.fuente;
            d.transform.position = f.transform.position;
            d.clip = f.clip;
            d.loop = false;
            d.volume = f.volume;
            d.pitch = f.pitch;
            d.panStereo = f.panStereo;
            d.spatialBlend = f.spatialBlend;
            d.rolloffMode = f.rolloffMode;
            d.minDistance = f.minDistance;
            d.maxDistance = f.maxDistance;
            d.spread = f.spread;
            d.dopplerLevel = 0f;
            d.reverbZoneMix = f.reverbZoneMix;
            d.bypassReverbZones = f.bypassReverbZones;
            d.bypassEffects = f.bypassEffects;
            d.ignoreListenerVolume = f.ignoreListenerVolume;
            d.ignoreListenerPause = f.ignoreListenerPause;
            d.outputAudioMixerGroup = f.outputAudioMixerGroup;
            d.priority = Prioridad.Detalle;
            var lp = f.GetComponent<AudioLowPassFilter>();
            c.paso.cutoffFrequency = lp != null ? lp.cutoffFrequency : 22000f;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            for (int i = 0; i < colas.Count; i++)
            {
                var c = colas[i];
                if (!c.viva || c.fuente == null) continue;
                c.fuente.volume = Mathf.MoveTowards(c.fuente.volume, 0f, c.vel * dt);
                if (c.fuente.volume <= 0.0005f || !c.fuente.isPlaying) { c.fuente.Stop(); c.viva = false; }
            }
        }

        // ------------------------------------------------------------------ limitador de voces de PlayOneShot

        static readonly Dictionary<string, List<float>> sonando = new Dictionary<string, List<float>>();

        /// <summary>
        /// ¿Cabe otra voz de esta categoría? Apunta la voz si cabe. «duracion» = lo que va a sonar (clip.length / tono);
        /// «separacion» = dos disparos más juntos que esto cuentan como el mismo (doble llamada en el mismo fotograma).
        /// </summary>
        public static bool Cabe(string categoria, int maximo, float duracion, float separacion = 0.03f)
        {
            if (string.IsNullOrEmpty(categoria) || maximo <= 0) return true;
            float ahora = Time.unscaledTime;
            List<float> l;
            if (!sonando.TryGetValue(categoria, out l)) { l = new List<float>(); sonando[categoria] = l; }
            // l guarda pares (inicio, fin).
            for (int i = l.Count - 2; i >= 0; i -= 2)
                if (l[i + 1] <= ahora) l.RemoveRange(i, 2);
            for (int i = 0; i < l.Count; i += 2)
                if (ahora - l[i] < separacion) return false;
            if (l.Count / 2 >= maximo) return false;
            l.Add(ahora);
            l.Add(ahora + Mathf.Clamp(duracion, 0.05f, 30f));
            return true;
        }

        /// <summary>Lo que dura un clip a ese tono (para Cabe).</summary>
        public static float Duracion(AudioClip c, float tono = 1f)
        {
            if (c == null) return 0.1f;
            return c.length / Mathf.Max(0.1f, Mathf.Abs(tono));
        }

        // ------------------------------------------------------------------ vista 2D abierta

        static string bucleVista;
        static bool teleVista;

        /// <summary>Lo llama VistaFog al abrir o cambiar de vista: su bucle propio y si es la tele.</summary>
        public static void EnVista(string bucle, bool tele)
        {
            bucleVista = string.IsNullOrEmpty(bucle) ? null : NombreDe(bucle);
            teleVista = tele && bucleVista != null;     // la tele sin sonido propio en la vista (nieve, apagada) deja sonar la del mundo
        }

        /// <summary>Lo llama VistaFog al cerrar.</summary>
        public static void FueraDeVista() { bucleVista = null; teleVista = false; }

        /// <summary>
        /// Objetivo (0 o 1) de los emisores de la tele del mundo: con la vista de la tele abierta suena la de la vista, no las dos.
        /// </summary>
        public static float ObjetivoTeleMundo { get { return teleVista ? 0f : 1f; } }

        /// <summary>¿La vista abierta ya hace sonar este clip? (el viento interior de la ventana y del diario).</summary>
        public static bool TapaClip(AudioClip c)
        {
            return c != null && bucleVista != null && string.Equals(c.name, bucleVista, System.StringComparison.OrdinalIgnoreCase);
        }

        static string NombreDe(string ruta)
        {
            int k = ruta.LastIndexOf('/');
            return k >= 0 ? ruta.Substring(k + 1) : ruta;
        }
    }
}
