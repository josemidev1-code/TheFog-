using UnityEngine;
using UnityEngine.SceneManagement;
using TheFog.Cabana;
using TheFog.Dialogo;
using TheFog.Entorno;
using TheFog.Valdara;
using TheFog.Vistas;

namespace TheFog.Sonido
{
    /// <summary>
    /// Hilo música: las canciones dentro del mundo (BANDA_SONORA.md, apartado 2). PREPARADAS, SIN ARCHIVOS: Josemi solo tiene
    /// cinco descargas de Suno y no se cuenta con ellas (2/12/2026); si algún día aparecen los archivos, suenan solas. Sin
    /// ellos, cada aparato calla y no hay errores. Suenan por un aparato y con su filtro de
    /// altavoz pequeño (paso banda, algo de saturación, estática):
    ///   · la radio de la furgoneta, en el negro del viaje (ViajeFurgoneta): el jueves «radio_cancion_1»; el viernes
    ///     «radio_cancion_3», que la estática se come a mitad;
    ///   · el transistor del bar de Valdara (el ancla «bar» del pueblo), en 3D: el jueves «radio_cancion_2»;
    ///   · el radiocasete de la casa del abuelo, cuando el diálogo enseña su cocina: «radio_copla», de grabación vieja;
    ///   · la tele, en su vista: la canción del programa (concurso, dibujos, película, fin de emisión), que pide EngancheVistas.
    ///   · EL TRUCO: desde el viernes, a veces, la canción alegre del jueves suena más lenta y con la estática comiéndose la voz.
    /// Qué suena lo decide EleccionRadio (probada fuera de Unity); todo está en musica.json. Un aparato a la vez. Mientras
    /// suena algo audible, la música de juego desaparece (MusicaMundo.Suena). Si falta el archivo, el aparato calla.
    /// Vive en un objeto que no se destruye al cambiar de escena (el viaje en furgoneta cruza escenas).
    /// </summary>
    public class MusicaMundo : MonoBehaviour
    {
        public static MusicaMundo Instancia { get; private set; }

        /// <summary>¿Se oye ahora una canción dentro del mundo? (la música de juego se aparta)</summary>
        public static bool Suena { get { return Instancia != null && Instancia.audible; } }

        /// <summary>Lo que se multiplica la voz de fondo de la tele cuando suena la canción del programa.</summary>
        public static float FactorVozTele { get { return DirectorMusica.Datos.teleVozFactor; } }

        public static MusicaMundo Asegurar()
        {
            if (Instancia != null) return Instancia;
            var go = new GameObject("MÚSICA DEL MUNDO");
            DontDestroyOnLoad(go);
            Instancia = go.AddComponent<MusicaMundo>();
            return Instancia;
        }

        /// <summary>
        /// La tele: el programa que se ve (id de tele.json; null = apagada, nieve o vista cerrada). Devuelve true si suena su
        /// canción (entonces quien llama baja la voz de fondo del programa con FactorVozTele).
        /// </summary>
        public static bool Tele(string programa)
        {
            try
            {
                var m = Asegurar();
                var k = DirectorMusica.Datos;
                ProgramaTele p = null;
                if (!string.IsNullOrEmpty(programa) && k.tele != null)
                    foreach (var x in k.tele) if (x != null && x.programa == programa) { p = x; break; }
                if (p == null || DirectorMusica.Clip(p.pista) == null)
                {
                    if (m.aparato == "tele") m.Parar(0.3f);
                    return false;
                }
                if (m.aparato == "tele" && m.plan != null && m.plan.pista == p.pista) return true;
                m.Empezar(new PlanRadio { aparato = "tele", pista = p.pista, volumen = p.volumen, estatica = 0f }, false);
                return true;
            }
            catch (System.Exception x) { Debug.LogWarning("[Música] Tele: " + x.Message); return false; }
        }

        // ================================================================== estado

        AudioSource cancion, estatica;
        AudioHighPassFilter graves, gravesE;
        AudioLowPassFilter agudos, agudosE;
        AudioDistortionFilter saturacion;
        string aparato;                     // furgoneta, bar, abuelo, tele; null = nada
        PlanRadio plan;
        float nivel, objetivo, vel;         // fundido del aparato
        bool cortada, audible;
        bool viajeVisto;                    // ya se decidió la radio de este viaje
        bool barVisto;                      // ya se decidió el transistor en esta escena
        bool abueloSonando;
        float tBuscar;
        readonly System.Random azar = new System.Random(System.Environment.TickCount);

        void Awake()
        {
            if (Instancia != null && Instancia != this) { Destroy(this); return; }
            Instancia = this;
            cancion = Fuente("Canción");
            graves = cancion.gameObject.AddComponent<AudioHighPassFilter>();
            agudos = cancion.gameObject.AddComponent<AudioLowPassFilter>();
            saturacion = cancion.gameObject.AddComponent<AudioDistortionFilter>();
            estatica = Fuente("Estática");
            gravesE = estatica.gameObject.AddComponent<AudioHighPassFilter>();
            agudosE = estatica.gameObject.AddComponent<AudioLowPassFilter>();
            SceneManager.sceneLoaded += AlCargarEscena;
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= AlCargarEscena;
            if (Instancia == this) Instancia = null;
        }

        AudioSource Fuente(string nombre)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(transform, false);
            var f = go.AddComponent<AudioSource>();
            f.playOnAwake = false;
            f.loop = true;
            f.spatialBlend = 0f;
            f.dopplerLevel = 0f;
            f.priority = 30;
            f.volume = 0f;
            f.rolloffMode = AudioRolloffMode.Linear;
            f.minDistance = 1.5f;
            return f;
        }

        void AlCargarEscena(Scene s, LoadSceneMode m)
        {
            barVisto = false;
            // Lo que suena en una escena (el bar, la casa) se queda en ella; la radio de la furgoneta sigue el viaje.
            if (aparato == "bar" || aparato == "abuelo" || aparato == "tele") Parar(0f);
        }

        // ================================================================== empezar y parar

        void Empezar(PlanRadio p, bool espacial)
        {
            var k = DirectorMusica.Datos;
            var c = DirectorMusica.Clip(p.pista);
            if (c == null) return;
            plan = p;
            aparato = p.aparato;
            cortada = false;
            bool furgo = aparato == "furgoneta";
            bool vieja = aparato == "abuelo";
            foreach (var f in new[] { cancion, estatica })
            {
                Mezcla.Soltar(f, Mezcla.Efecto);     // Hilo mezcla: otra emisora u otro aparato: lo de antes se funde, sin clic
                f.spatialBlend = espacial ? 1f : 0f;
                f.maxDistance = Mathf.Max(2f, k.barAlcance);
                f.panStereo = furgo ? k.furgonetaPaneo : 0f;
                // La furgoneta suena en el negro del viaje, que baja el oyente entero: ella no.
                f.ignoreListenerVolume = furgo;
                f.ignoreListenerPause = furgo;
                f.bypassReverbZones = furgo || !espacial;
                f.reverbZoneMix = espacial ? 0.6f : 0f;
            }
            graves.cutoffFrequency = k.radioGraves; gravesE.cutoffFrequency = k.radioGraves;
            agudos.cutoffFrequency = (vieja ? k.radioViejaAgudos : k.radioAgudos) * (p.truco ? 0.7f : 1f);
            agudosE.cutoffFrequency = k.radioAgudos;
            saturacion.distortionLevel = Mathf.Clamp01(vieja ? k.radioViejaSaturacion : k.radioSaturacion) * (p.truco ? 1.3f : 1f);
            cancion.clip = c;
            cancion.loop = p.corte < 0f;
            cancion.pitch = Mathf.Clamp(p.tono, 0.5f, 1.5f);
            float largo = c.length;
            float desde;
            if (p.corte >= 0f) desde = Mathf.Max(0f, p.corte * largo - (furgo ? k.furgonetaAntesDelCorte : k.barAntesDelCorte));
            else if (p.inicioFraccion >= 0f) desde = p.inicioFraccion * largo;
            else desde = (float)(azar.NextDouble() * Mathf.Max(0f, largo - 20f));
            cancion.time = Mathf.Clamp(desde, 0f, Mathf.Max(0f, largo - 0.1f));
            cancion.volume = 0f;
            cancion.Play();
            var e = Resources.Load<AudioClip>(k.estaticaClip);
            estatica.clip = e;
            estatica.volume = 0f;
            if (e != null && (p.estatica > 0f || p.corte >= 0f)) { estatica.time = (float)(azar.NextDouble() * Mathf.Max(0f, e.length - 0.1f)); estatica.Play(); }
            nivel = 0f; objetivo = 1f; vel = 1f / 0.25f;     // la radio se enciende: casi en seco
            Debug.Log("[Música] Dentro del mundo: " + p);
        }

        void Parar(float segundos)
        {
            if (aparato == null) return;
            objetivo = 0f;
            vel = segundos <= 0f ? 1000f : 1f / segundos;
            if (segundos <= 0f) { nivel = 0f; Callar(); }
        }

        void Callar()
        {
            Mezcla.Soltar(cancion, Mezcla.Efecto); Mezcla.Soltar(estatica, Mezcla.Efecto);   // Hilo mezcla
            cancion.volume = 0f; estatica.volume = 0f;
            aparato = null; plan = null; audible = false; abueloSonando = false;
        }

        // ================================================================== cada fotograma

        void Update()
        {
            try
            {
                Decidir();
                Sonar();
            }
            catch (System.Exception x)
            {
                if (!fallado) { fallado = true; Debug.LogWarning("[Música] Música del mundo: " + x.Message); }
            }
        }
        bool fallado;

        /// <summary>Qué aparato toca ahora: furgoneta (en el viaje) > tele (la pide su vista) > abuelo > bar.</summary>
        void Decidir()
        {
            var k = DirectorMusica.Datos;
            int dia = DirectorMusica.DiaDePartida();

            // La radio de la furgoneta, una decisión por viaje.
            if (ViajeFurgoneta.EnCurso)
            {
                if (!viajeVisto)
                {
                    viajeVisto = true;
                    var p = EleccionRadio.Elegir(k, "furgoneta", dia, ViajeFurgoneta.Sentido, azar.NextDouble, Existe);
                    if (p != null) Empezar(p, false);
                    else if (aparato != null) Parar(0.3f);
                }
                return;
            }
            viajeVisto = false;
            if (aparato == "furgoneta") Parar(0.4f);

            // La tele: solo mientras su vista está abierta (la pide EngancheVistas).
            if (aparato == "tele" && !VistaFog.Abierta) Parar(0.3f);

            if (Time.unscaledTime < tBuscar) return;
            tBuscar = Time.unscaledTime + 0.25f;

            // El radiocasete del abuelo: empieza al ver su cocina y sigue mientras se esté en su casa.
            string img = null;
            bool enCasa = false;
            foreach (var r in UnityEngine.Object.FindObjectsByType<DialogoReproductor>(FindObjectsSortMode.None))
            {
                if (r == null || !r.Activo || string.IsNullOrEmpty(r.ImagenActual)) continue;
                img = r.ImagenActual;
                if (!string.IsNullOrEmpty(k.abueloImagen) && img.StartsWith(k.abueloImagen)) enCasa = true;
            }
            if (aparato != "tele")
            {
                if (!abueloSonando && img != null && img == k.abueloRadioImagen && Existe(k.abueloPista))
                {
                    Empezar(new PlanRadio { aparato = "abuelo", pista = k.abueloPista, volumen = k.abueloVolumen, estatica = k.estaticaVolumen * 0.6f }, false);
                    abueloSonando = true;
                }
                else if (abueloSonando && !enCasa && aparato == "abuelo") Parar(1.5f);
            }

            // El transistor del bar, una decisión por visita a Valdara.
            if (!barVisto && aparato == null && EstanciaValdara.Instancia != null)
            {
                var ancla = AnclaGuion.Buscar(k.barAncla);
                if (ancla != null)
                {
                    barVisto = true;
                    var p = EleccionRadio.Elegir(k, "bar", dia, null, azar.NextDouble, Existe);
                    if (p != null)
                    {
                        transform.position = ancla.transform.position + Vector3.up * 1.2f;
                        Empezar(p, true);
                    }
                }
            }
        }

        static bool Existe(string pista) { return DirectorMusica.Clip(pista) != null; }

        void Sonar()
        {
            if (aparato == null || plan == null) { audible = false; return; }
            var k = DirectorMusica.Datos;
            nivel = Mathf.MoveTowards(nivel, objetivo, vel * Time.unscaledDeltaTime);
            if (nivel <= 0.0001f && objetivo <= 0f) { Callar(); return; }

            float fc = 1f, fe = plan.estatica > 0f ? 1f : 0f;
            if (plan.truco)
            {
                EleccionRadio.Comida(Time.unscaledTime, plan.comeVoz, out fc, out fe);
            }
            else if (plan.corte >= 0f && cancion.clip != null)
            {
                float ce, ee;
                EleccionRadio.Corte(cancion.time, cancion.clip.length, plan.corte, out ce, out ee);
                fc = ce;
                fe = Mathf.Max(fe * 0.4f, ee);
                if (ce <= 0f && !cortada) { cortada = true; cancion.Stop(); }
                if (cortada) fc = 0f;
            }
            float marco = 1f;
            if (aparato == "furgoneta") marco = ViajeFurgoneta.Negro;     // suena en el negro y se va con él
            float ganancia = Mathf.Clamp01(BosqueSonido.VolumenAmbiente);
            cancion.volume = Mathf.Clamp01(plan.volumen * fc * nivel * marco * ganancia);
            float baseEstatica = plan.truco ? plan.estatica : Mathf.Max(plan.estatica, k.estaticaVolumen);
            estatica.volume = Mathf.Clamp01(baseEstatica * fe * nivel * marco * ganancia * (plan.corte >= 0f && !plan.truco ? 4f : 1f));

            // ¿Se oye? (para que la música de juego se aparte)
            bool oye = nivel > 0.05f && marco > 0.05f;
            if (oye && aparato == "bar")
            {
                var cam = Camera.main;
                oye = cam != null && Vector3.Distance(cam.transform.position, transform.position) < k.barAlcance * 0.9f;
            }
            audible = oye;
        }
    }
}
