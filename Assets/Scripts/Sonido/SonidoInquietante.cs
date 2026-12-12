using System.Collections.Generic;
using UnityEngine;
using TheFog.Entorno;
using TheFog.Partida;

namespace TheFog.Sonido
{
    /// <summary>
    /// Hilo sonido: la capa que hace que los pasos y el sitio den mal rollo. Va al lado de BosqueSonido (mismo objeto
    /// «SONIDO») o sola en escenas sin él (Valdara). Hace cinco cosas:
    ///  1. Reverberación por espacio: UNA AudioReverbZone que sigue al oyente y cuyos valores se funden hacia el preset del sitio
    ///     (cuartel, cabina, escalera de la torre, exterior con o sin niebla, calles de Valdara). Así no se pisan zonas solapadas.
    ///  2. Capas por pisada (la llama BosqueSonido.Paso): golpe pesado con cola según superficie, roce de ropa (húmeda con niebla
    ///     o exposición) y, de vez en cuando y nunca seguidos, un crujido de la estructura que suena en un punto de la sala.
    ///  3. «Pasos que no coinciden»: muy de tarde en tarde, una pisada de más con retraso o desde detrás. Más probable con niebla o
    ///     exposición altas. Nunca dos en menos de <see cref="falsosIntervaloMin"/> segundos. Desactivable.
    ///  4. Silencio dinámico: los grillos se callan cuando algo se acerca (Fred, siluetas, presencias registradas), en cajas
    ///     marcadas o cuando alguien llama a <see cref="SilenciarAmbiente"/>.
    ///  5. Voces 3D para los ids de ambiente (<see cref="SonidoAmbiente"/>) y los puntos con nombre del mapa.
    /// Nunca lanza excepción: si algo falla avisa una vez y sigue sin ese sonido. UnityEngine.Random solo en juego.
    /// </summary>
    public class SonidoInquietante : MonoBehaviour
    {
        public static SonidoInquietante Instancia { get; private set; }

        [Header("Reverberación por espacio")]
        public bool reverbActiva = true;
        [Tooltip("Segundos (constante de tiempo) que tarda en fundirse la sala al cambiar de espacio.")]
        public float fundidoEspacio = 0.8f;

        [Header("Capas por pisada")]
        public bool capasActivas = true;
        [Tooltip("Volumen del golpe pesado con cola, relativo al de la pisada grabada.")]
        [Range(0f, 1f)] public float mezclaPesada = 0.45f;
        [Range(0f, 1f)] public float probRopa = 0.55f;
        [Range(0f, 1f)] public float volRopa = 0.16f;
        [Tooltip("Segundos mínimos entre dos crujidos de estructura provocados por los pasos.")]
        public float crujidoIntervaloMin = 30f;     // Hilo sonido y silencio: antes 7 (sonaba todo el rato)
        [Range(0f, 1f)] public float probCrujido = 0.08f;   // antes 0,16
        [Range(0f, 1f)] public float volCrujido = 0.32f;

        [Header("Pasos que no coinciden")]
        public bool pasosFalsosActivos = true;
        [Tooltip("Nunca dos pasos falsos en menos de esto (segundos). Por defecto, 4 minutos.")]
        public float falsosIntervaloMin = 240f;
        [Tooltip("Segundos de partida antes de poder oír el primero.")]
        public float falsosEsperaInicial = 150f;
        [Tooltip("Probabilidad por pisada sin niebla ni exposición (0,003 ≈ uno cada 3 min de andar, una vez pasada la espera).")]
        public float falsosProbBase = 0.003f;
        [Tooltip("Probabilidad, al pararse tras andar, de oír UNA pisada más detrás (se multiplica igual por niebla y exposición).")]
        public float falsosProbParada = 0.03f;
        public int falsosNieblaN = 3;          // niebla>=3 (de 0 a 5)
        public float falsosMultNiebla = 2f;
        public int falsosExposicionN = 5;      // medida:exposicion>=5 (de 0 a 10; a partir de 5 el motor marca daniel_no_fiable)
        public float falsosMultExposicion = 2.5f;
        [Tooltip("Día de partida a partir del cual puede haber pasos falsos (dia>=N). Sin motor de partida no se mira.")]
        public int falsosDiaMinimo = 1;

        [Header("Silencio dinámico")]
        [Tooltip("Si algo (Fred, una silueta, una presencia registrada) está más cerca que esto, los grillos callan.")]
        public float radioPresencia = 26f;
        public float segundosCallar = 0.6f, segundosVolver = 9f;

        // ================================================================== API pública

        /// <summary>La llama BosqueSonido al prepararse. Devuelve la capa (nunca null).</summary>
        public static SonidoInquietante Enganchar(BosqueSonido bosque)
        {
            if (bosque == null) return Asegurar();
            var s = bosque.GetComponent<SonidoInquietante>();
            if (s == null) s = bosque.gameObject.AddComponent<SonidoInquietante>();
            s.bosque = bosque;
            return s;
        }

        /// <summary>La capa de la escena; si no hay, la crea sola (sigue al AudioListener). Nunca null.</summary>
        public static SonidoInquietante Asegurar()
        {
            if (Instancia != null) return Instancia;
            var s = UnityEngine.Object.FindAnyObjectByType<SonidoInquietante>();
            if (s != null) return s;
            var go = new GameObject("SONIDO INQUIETANTE");
            return go.AddComponent<SonidoInquietante>();
        }

        /// <summary>Calla grillos (y baja un poco el viento) durante unos segundos. profundo = el viento también casi se va.</summary>
        public void SilenciarAmbiente(float segundos, bool profundo = false)
        {
            if (float.IsNaN(segundos) || segundos <= 0f) return;
            silencioHasta = Mathf.Max(silencioHasta, Time.time + segundos);
            if (profundo) silencioProfundoHasta = Mathf.Max(silencioProfundoHasta, Time.time + segundos);
        }

        /// <summary>Algo que hace callar a los grillos cuando está cerca (un infectado, una silueta). Se quita sola si se destruye.</summary>
        public static void RegistrarPresencia(Transform t) { if (t != null && !presencias.Contains(t)) presencias.Add(t); }
        public static void QuitarPresencia(Transform t) { presencias.Remove(t); }

        /// <summary>Multiplicador de cada lecho de BosqueSonido (0 viento, 1 viento interior, 2 grillos, 3 dron).</summary>
        public float FactorLecho(int i)
        {
            // Hilo sonido y silencio: encima, lo que diga el director (hora, niebla, el hueco antes).
            float d = TheFog.Sonido.Silencio.FactorLecho(i);
            if (i == 2) return nivelGrillos * d;
            if (i == 0 || i == 1) return nivelViento * d;
            return d;
        }

        /// <summary>Espacio en el que está el oyente ahora (para depurar y para otros hilos).</summary>
        public EspacioAcustico Espacio { get { return espacio; } }
        /// <summary>Niebla de 0 a 1 (partida o, sin motor, la densidad de la niebla de la escena).</summary>
        public float Niebla { get { return niebla; } }

        /// <summary>Capas de una pisada de Daniel. La llama BosqueSonido.Paso después de su propia pisada.</summary>
        public void AlPisar(BosqueSonido.Superficie s, float volumen)
        {
            try
            {
                Preparar();
                pasosSeguidos++;
                ultimoPaso = Time.time;
                ultimaSuperficie = s;
                if (capasActivas) Capas(s, volumen);
                // Hilo sonido y silencio: el paso que no coincide es un inquietante: pasa por el presupuesto del director.
                if (PuedeFalso() && Random.value < ProbFalso(falsosProbBase) && TheFog.Sonido.Silencio.Pedir("paso", "paso_falso")) ProgramarFalso(s, volumen, false);
            }
            catch (System.Exception x) { Fallo("AlPisar", x); }
        }

        /// <summary>Para probar en el editor: fuerza ya un paso que no coincide (salta la espera).</summary>
        [ContextMenu("Probar: paso que no coincide")]
        public void ForzarPasoFalso() { Preparar(); ProgramarFalso(ultimaSuperficie, 0.5f, false); }

        [ContextMenu("Probar: silenciar ambiente 10 s")]
        void ProbarSilencio() { SilenciarAmbiente(10f); }

        // ================================================================== voces 3D (las usa SonidoAmbiente)

        /// <summary>Un clip en un punto del mundo, con paso bajo según distancia y niebla. demora en segundos.</summary>
        public void Tocar3D(AudioClip clip, Vector3 donde, float volumen, float tono = 1f, float alcance = 20f, float demora = 0f, float mezclaReverb = 1f)
        {
            if (clip == null) return;
            if (demora > 0f) { Pendiente(demora, () => Tocar3D(clip, donde, volumen, tono, alcance, 0f, mezclaReverb)); return; }
            try
            {
                Preparar();
                int k = -1;
                for (int i = 0; i < voces.Length; i++)
                {
                    if (voces[i] == null) voces[i] = NuevaVoz("Voz 3D " + i, false);
                    if (!voces[i].isPlaying) { k = i; break; }
                    if (k < 0 || vozInicio[i] < vozInicio[k]) k = i;
                }
                if (k < 0) return;
                var f = voces[k];
                // Hilo mezcla: si las diez voces están ocupadas (fauna, director de silencio, pueblo) se roba la más antigua,
                // pero se funde en 80 ms en vez de cortarla a media llamada.
                Mezcla.Soltar(f, Mezcla.Efecto);
                f.transform.position = donde;
                f.maxDistance = Mathf.Max(alcance, 2f);
                f.pitch = Mathf.Clamp(tono, 0.3f, 2f);
                f.volume = Mathf.Clamp01(volumen);
                f.reverbZoneMix = Mathf.Clamp(mezclaReverb, 0f, 1.1f);
                f.clip = clip;
                Apagar(f);
                f.Play();
                vozInicio[k] = Time.time;
            }
            catch (System.Exception x) { Fallo("Tocar3D", x); }
        }

        /// <summary>Bucle con nombre en un punto. Si ya existe, lo mueve y cambia volumen. segundos ≤ 0 = sin límite.</summary>
        public void Bucle(string clave, AudioClip clip, Vector3 donde, float volumen, float alcance, float segundos = 0f)
        {
            if (string.IsNullOrEmpty(clave) || clip == null) return;
            try
            {
                Preparar();
                BucleVivo b;
                if (!bucles.TryGetValue(clave, out b) || b == null || b.fuente == null)
                {
                    b = new BucleVivo();
                    b.fuente = NuevaVoz("Bucle " + clave, true);
                    b.fuente.clip = clip;
                    b.fuente.volume = 0f;
                    b.fuente.timeSamples = clip.samples > 1 ? Random.Range(0, clip.samples - 1) : 0;
                    b.fuente.Play();
                    bucles[clave] = b;
                }
                b.fuente.transform.position = donde;
                b.fuente.maxDistance = Mathf.Max(alcance, 2f);
                b.objetivo = Mathf.Clamp01(volumen);
                b.hasta = segundos > 0f ? Time.time + segundos : float.MaxValue;
                if (!b.fuente.isPlaying) b.fuente.Play();
            }
            catch (System.Exception x) { Fallo("Bucle", x); }
        }

        /// <summary>Apaga un bucle con fundido.</summary>
        public void PararBucle(string clave)
        {
            BucleVivo b;
            if (!string.IsNullOrEmpty(clave) && bucles.TryGetValue(clave, out b) && b != null) b.hasta = Time.time;
        }

        /// <summary>Una pisada (grabada si hay BosqueSonido; si no, el golpe pesado) en un punto del mundo.</summary>
        public void PisadaEn(BosqueSonido.Superficie s, Vector3 donde, float volumen, float alcance = 20f, float demora = 0f)
        {
            if (demora > 0f) { Pendiente(demora, () => PisadaEn(s, donde, volumen, alcance, 0f)); return; }
            if (bosque != null) bosque.PasoEn(s, donde, volumen, alcance);
            Tocar3D(banco.Uno(CarpetaPasos, PrefijoPesado(s)), donde, volumen * (bosque != null ? mezclaPesada : 0.9f), Random.Range(0.88f, 1.0f), alcance, 0f, 1.1f);
        }

        /// <summary>Pasos de alguien que cojea (el pie malo se arrastra), de «desde» hacia «direccion».</summary>
        public void PasosCojos(Vector3 desde, Vector3 direccion, int pares = 4, BosqueSonido.Superficie s = BosqueSonido.Superficie.Madera)
        {
            direccion.y = 0f;
            if (direccion.sqrMagnitude < 0.01f) direccion = Vector3.forward;
            direccion.Normalize();
            float t = 0f;
            for (int i = 0; i < pares; i++)
            {
                Vector3 p = desde + direccion * (0.55f * i);
                PisadaEn(s, p, 0.55f, 18f, t);
                Tocar3D(banco.Uno(CarpetaPasos, "arrastre"), p + direccion * 0.25f, 0.45f, Random.Range(0.92f, 1.04f), 14f, t + Random.Range(0.32f, 0.42f));
                t += Random.Range(1.05f, 1.35f);             // ritmo roto: paso, arrastre largo, silencio
            }
        }

        public BancoInquietante Banco { get { return banco; } }
        public BosqueSonido Bosque { get { return bosque; } }

        /// <summary>Dónde están los pies del jugador (o, sin cuerpo conocido, bajo el oyente).</summary>
        public Vector3 Pies()
        {
            if (cuerpo != null) return cuerpo.position;
            var o = Oyente();
            return o != null ? o.position - Vector3.up * 1.5f : Vector3.zero;
        }

        public Transform Oyente()
        {
            if (oyente == null || !oyente.gameObject.activeInHierarchy)
            {
                var l = UnityEngine.Object.FindAnyObjectByType<AudioListener>();
                oyente = l != null ? l.transform : null;
            }
            return oyente;
        }

        // ================================================================== privado

        public const string CarpetaPasos = "Audio/Inquietante/Pasos";
        public const string CarpetaRopa = "Audio/Inquietante/Ropa";
        public const string CarpetaCrujidos = "Audio/Inquietante/Crujidos";

        class BucleVivo
        {
            public AudioSource fuente;
            public float objetivo, hasta, nivel;            // nivel: el volumen propio, antes del director
        }

        class Tarea
        {
            public float t;
            public System.Action accion;
        }

        static readonly List<Transform> presencias = new List<Transform>();

        BosqueSonido bosque;
        readonly BancoInquietante banco = new BancoInquietante();
        bool preparado;
        Transform oyente, cuerpo, raizMundo;
        AudioReverbZone zona;
        AudioSource capa2D, ropa2D;
        readonly AudioSource[] voces = new AudioSource[10];
        readonly float[] vozInicio = new float[10];
        readonly Dictionary<string, BucleVivo> bucles = new Dictionary<string, BucleVivo>();
        readonly List<string> sobran = new List<string>();
        readonly List<Tarea> tareas = new List<Tarea>();
        readonly List<Tarea> tocaAhora = new List<Tarea>();
        readonly HashSet<string> avisados = new HashSet<string>();

        // Espacio y niebla.
        EspacioAcustico espacio = EspacioAcustico.ExteriorDespejado;
        PresetReverb actual = PresetReverb.ExteriorDespejado, objetivo = PresetReverb.ExteriorDespejado;
        float niebla, tEspacio, tNiebla, tBuscar, tAplicar;
        bool exposicionAlta, exposicionMuyAlta, cajaSilencia;
        Transform casa, torre, pueblo, fred;
        readonly List<Transform> siluetas = new List<Transform>();

        // Pasos.
        int pasosSeguidos;
        float ultimoPaso = -10f, ultimoCrujido = -100f, tInicio, proximoFalso;
        bool paradaEvaluada = true;
        BosqueSonido.Superficie ultimaSuperficie = BosqueSonido.Superficie.Madera;

        // Silencio.
        float silencioHasta, silencioProfundoHasta, nivelGrillos = 1f, nivelViento = 1f;

        void Awake()
        {
            // Si ya había una capa suelta (sin BosqueSonido) y llega la del jugador, manda la del jugador: una sola sala.
            if (Instancia != null && Instancia != this && Instancia.bosque == null && GetComponent<BosqueSonido>() != null)
            {
                Destroy(Instancia.gameObject);
                Instancia = null;
            }
            if (Instancia == null) Instancia = this;
            try { Preparar(); } catch (System.Exception x) { Fallo("Awake", x); }
        }

        void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
            if (raizMundo != null) Destroy(raizMundo.gameObject);
        }

        void Preparar()
        {
            if (preparado) return;
            preparado = true;
            tInicio = Time.time;
            proximoFalso = 0f;
            if (bosque == null) bosque = GetComponent<BosqueSonido>();
            cuerpo = bosque != null ? bosque.transform.parent : null;

            var go = new GameObject("Reverb dinámica");
            go.transform.SetParent(transform, false);
            zona = go.AddComponent<AudioReverbZone>();
            zona.minDistance = 60f;                          // el oyente siempre está dentro: la sala es «la del oyente»
            zona.maxDistance = 70f;
            actual.Aplicar(zona);
            zona.enabled = reverbActiva;

            var r = new GameObject("SONIDO INQUIETANTE MUNDO");
            r.transform.position = Vector3.zero;
            raizMundo = r.transform;

            capa2D = Plana("Capa pisada");
            ropa2D = Plana("Capa ropa");
            capa2D.priority = ropa2D.priority = Mezcla.Prioridad.Detalle;   // Hilo mezcla: lo primero que se pierde si faltan voces
            ropa2D.reverbZoneMix = 0.5f;                     // la ropa está pegada al cuerpo: poca sala

            try { DirectorSilencio.Asegurar(this); }         // Hilo sonido y silencio: el director, al lado de la capa
            catch (System.Exception x) { Fallo("Director de silencio", x); }
        }

        AudioSource Plana(string nombre)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(transform, false);
            var f = go.AddComponent<AudioSource>();
            f.playOnAwake = false; f.loop = false; f.spatialBlend = 0f; f.dopplerLevel = 0f;
            return f;
        }

        AudioSource NuevaVoz(string nombre, bool enBucle)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(raizMundo, false);
            var f = go.AddComponent<AudioSource>();
            f.playOnAwake = false; f.loop = enBucle; f.spatialBlend = 1f; f.dopplerLevel = 0f; f.spread = 0f;
            f.rolloffMode = AudioRolloffMode.Linear; f.minDistance = 1.5f; f.maxDistance = 20f;
            f.priority = enBucle ? Mezcla.Prioridad.Lecho : Mezcla.Prioridad.Efecto3D;   // Hilo mezcla
            go.AddComponent<AudioLowPassFilter>().cutoffFrequency = 22000f;
            return f;
        }

        /// <summary>Paso bajo según la distancia al oyente y el espacio: lejos y con niebla, apagado.</summary>
        void Apagar(AudioSource f)
        {
            if (f == null) return;
            var lp = f.GetComponent<AudioLowPassFilter>();
            var o = Oyente();
            if (lp == null || o == null) return;
            float d = Vector3.Distance(o.position, f.transform.position);
            lp.cutoffFrequency = Mathf.Lerp(22000f, actual.corteLejano, Mathf.Clamp01((d - 2f) / 14f));
        }

        void Update()
        {
            if (!preparado) return;
            try
            {
                if (Time.time >= tBuscar) { tBuscar = Time.time + 4f; Buscar(); }
                if (Time.time >= tNiebla) { tNiebla = Time.time + 1f; LeerPartida(); }
                if (Time.time >= tEspacio) { tEspacio = Time.time + 0.25f; Detectar(); }
                Reverb();
                Silencio();
                Parada();
                Tareas();
                Bucles();
            }
            catch (System.Exception x) { Fallo("Update", x); }
        }

        void LateUpdate()
        {
            // Sin BosqueSonido la zona no cuelga de Daniel: se lleva al oyente.
            if (zona != null && bosque == null)
            {
                var o = Oyente();
                if (o != null) zona.transform.position = o.position;
            }
        }

        // ------------------------------------------------------------------ escena y partida

        void Buscar()
        {
            if (casa == null) { var c = GameObject.Find("CASA DE DANIEL"); if (c != null) casa = c.transform; }
            if (torre == null) { var t = GameObject.Find("TORRE DE DANIEL"); if (t != null) torre = t.transform; }
            if (pueblo == null) { var p = GameObject.Find("PUEBLO DE VALDARA"); if (p != null) pueblo = p.transform; }
            if (fred == null) { var f = GameObject.Find("FRED"); if (f != null) fred = f.transform; }
            if (siluetas.Count == 0)
                for (int i = 1; i <= 5; i++) { var s = GameObject.Find("Silueta " + i); if (s != null) siluetas.Add(s.transform); }
        }

        void LeerPartida()
        {
            float deEscena = RenderSettings.fog ? Mathf.InverseLerp(0.012f, 0.045f, RenderSettings.fogDensity) : 0f;
            float dePartida = 0f;
            exposicionAlta = exposicionMuyAlta = false;
            // ServicioPartida.Cumple devuelve true si no hay motor: por eso se mira antes Estado.
            if (ServicioPartida.Estado != null)
            {
                int n = 0;
                for (int k = 1; k <= 5; k++) if (ServicioPartida.Cumple("niebla>=" + k)) n = k;
                dePartida = n / 5f;
                exposicionAlta = ServicioPartida.Cumple("medida:exposicion>=" + falsosExposicionN) || ServicioPartida.Cumple("bandera:daniel_no_fiable");
                exposicionMuyAlta = ServicioPartida.Cumple("medida:exposicion>=" + (falsosExposicionN + 2));
            }
            niebla = Mathf.Max(deEscena, dePartida);
        }

        bool NieblaAlta()
        {
            if (ServicioPartida.Estado != null) return ServicioPartida.Cumple("niebla>=" + falsosNieblaN);
            return niebla >= falsosNieblaN / 5f;
        }

        void Detectar()
        {
            Vector3 p = Pies() + Vector3.up * 0.9f;
            cajaSilencia = false;
            var caja = EspacioSonoro.En(p);
            EspacioAcustico e;
            if (caja != null) { e = caja.espacio; cajaSilencia = caja.silenciaAmbiente; }
            else if (casa != null && MundoBosque.DentroDeCasa(casa, p)) e = EspacioAcustico.Cuartel;
            else if (torre != null && MundoBosque.EnCabina(torre, p)) e = EspacioAcustico.CabinaTorre;
            else if (torre != null && EnEscalera(p)) e = EspacioAcustico.EscaleraTorre;
            else if (pueblo != null) e = EspacioAcustico.CallesValdara;
            else e = niebla > 0.5f ? EspacioAcustico.ExteriorNiebla : EspacioAcustico.ExteriorDespejado;
            espacio = e;

            // Los exteriores se mezclan con la niebla poco a poco; los interiores no la notan.
            if (e == EspacioAcustico.ExteriorDespejado || e == EspacioAcustico.ExteriorNiebla)
                objetivo = PresetReverb.Mezcla(PresetReverb.ExteriorDespejado, PresetReverb.ExteriorNiebla, niebla);
            else if (e == EspacioAcustico.CallesValdara)
                objetivo = PresetReverb.Mezcla(PresetReverb.CallesValdara, PresetReverb.ExteriorNiebla, niebla * 0.6f);
            else objetivo = PresetReverb.De(e);
        }

        bool EnEscalera(Vector3 p)
        {
            Vector3 l = torre.InverseTransformPoint(p);
            // Alrededor del fuste (escalera y pasarela), por encima del primer peldaño y fuera de la cabina.
            return Mathf.Abs(l.x) < 7f && Mathf.Abs(l.z) < 7f && l.y > 1.6f && l.y < 23f;
        }

        void Reverb()
        {
            if (zona == null) return;
            if (zona.enabled != reverbActiva) zona.enabled = reverbActiva;
            float k = 1f - Mathf.Exp(-Time.deltaTime / Mathf.Max(0.05f, fundidoEspacio));
            actual = PresetReverb.Mezcla(actual, objetivo, k);
            if (Time.time >= tAplicar) { tAplicar = Time.time + 0.1f; actual.Aplicar(zona); }
        }

        // ------------------------------------------------------------------ silencio dinámico

        void Silencio()
        {
            bool callar = Time.time < silencioHasta || cajaSilencia || AlgoCerca();
            bool profundo = Time.time < silencioProfundoHasta;
            float dt = Time.deltaTime;
            float g = callar ? 0f : 1f;
            nivelGrillos = Mathf.MoveTowards(nivelGrillos, g, dt / Mathf.Max(0.05f, g < nivelGrillos ? segundosCallar : segundosVolver));
            float v = profundo ? 0.35f : callar ? 0.8f : 1f;
            nivelViento = Mathf.MoveTowards(nivelViento, v, dt / (v < nivelViento ? 1.5f : 6f));
        }

        bool AlgoCerca()
        {
            Vector3 p = Pies();
            float r2 = radioPresencia * radioPresencia;
            if (Visible(fred) && (fred.position - p).sqrMagnitude < r2) return true;
            for (int i = 0; i < siluetas.Count; i++)
                if (Visible(siluetas[i]) && (siluetas[i].position - p).sqrMagnitude < r2) return true;
            for (int i = presencias.Count - 1; i >= 0; i--)
            {
                if (presencias[i] == null) { presencias.RemoveAt(i); continue; }
                if (presencias[i].gameObject.activeInHierarchy && (presencias[i].position - p).sqrMagnitude < r2) return true;
            }
            return false;
        }

        static bool Visible(Transform t)
        {
            if (t == null || !t.gameObject.activeInHierarchy) return false;
            var rs = t.GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < rs.Length; i++) if (rs[i] != null && rs[i].enabled) return true;
            return false;
        }

        // ------------------------------------------------------------------ capas por pisada

        public static string PrefijoPesado(BosqueSonido.Superficie s)
        {
            switch (s)
            {
                case BosqueSonido.Superficie.Metal: return "metal_pesada";
                case BosqueSonido.Superficie.Grava: return "grava_pesada";
                case BosqueSonido.Superficie.Hojas: return "hojas_pesada";
                case BosqueSonido.Superficie.Hormigon: return "hormigon_pesada";
                default: return "madera_pesada";
            }
        }

        void Capas(BosqueSonido.Superficie s, float volumen)
        {
            // 1) Peso y cola: el golpe sintetizado bajo la pisada grabada. Tono propio, nunca el mismo dos veces.
            var pesada = banco.Uno(CarpetaPasos, PrefijoPesado(s));
            if (pesada != null && capa2D != null && Mezcla.Cabe("capa_pesada", 2, Mezcla.Duracion(pesada)))   // Hilo mezcla: al correr no se amontonan
            {
                capa2D.pitch = Random.Range(0.9f, 1.03f);
                capa2D.PlayOneShot(pesada, Mathf.Clamp01(volumen * mezclaPesada * Random.Range(0.8f, 1.1f)));
            }

            // 2) Ropa: no en todos los pasos y con retraso variable (el brazo no va clavado al pie). Húmeda con niebla o exposición.
            if (ropa2D != null && Random.value < probRopa)
            {
                bool humeda = niebla > 0.6f || exposicionAlta;
                var c = banco.Uno(CarpetaRopa, humeda ? "ropa_humeda" : "roce");
                float vol = volRopa * Random.Range(0.55f, 1f) * (humeda ? 1.2f : 1f);
                float tono = Random.Range(0.88f, 1.12f);
                if (c != null && Mezcla.Cabe("ropa", 2, Mezcla.Duracion(c, tono))) Pendiente(Random.Range(0.02f, 0.12f), () => { if (ropa2D != null) { ropa2D.pitch = tono; ropa2D.PlayOneShot(c, Mathf.Clamp01(vol)); } });
            }

            // 3) Crujido de la estructura: solo en tablas o chapa, espaciado, en un punto de la sala (no en los pies).
            bool estructura = s == BosqueSonido.Superficie.Madera || s == BosqueSonido.Superficie.Metal
                              || espacio == EspacioAcustico.Cuartel || espacio == EspacioAcustico.CabinaTorre || espacio == EspacioAcustico.EscaleraTorre;
            if (estructura && TheFog.Sonido.Silencio.FactorHueco > 0.95f       // Hilo sonido y silencio: nada en el hueco antes
                && Time.time - ultimoCrujido > crujidoIntervaloMin * Random.Range(1f, 1.8f) && Random.value < probCrujido)
            {
                ultimoCrujido = Time.time;
                bool metal = espacio == EspacioAcustico.CabinaTorre || espacio == EspacioAcustico.EscaleraTorre || (s == BosqueSonido.Superficie.Metal && espacio != EspacioAcustico.Cuartel);
                Vector3 p = Pies() + Horizontal(Random.Range(1.5f, 3.5f)) + Vector3.up * (metal ? Random.Range(-2f, 2.5f) : (Random.value < 0.5f ? 0.05f : 2.3f));
                Tocar3D(banco.Uno(CarpetaCrujidos, metal ? "metal" : "madera"), p, volCrujido * Random.Range(0.6f, 1f), Random.Range(0.85f, 1.1f), 16f, Random.Range(0.08f, 0.4f));
            }
        }

        static Vector3 Horizontal(float distancia)
        {
            float a = Random.Range(0f, Mathf.PI * 2f);
            return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * distancia;
        }

        // ------------------------------------------------------------------ pasos que no coinciden

        bool PuedeFalso()
        {
            if (!pasosFalsosActivos || Time.time < proximoFalso || Time.time - tInicio < falsosEsperaInicial) return false;
            // El juego avanza por días: con motor, solo desde el día pedido (ServicioPartida.Cumple da true sin motor).
            return falsosDiaMinimo <= 1 || ServicioPartida.Estado == null || ServicioPartida.Cumple("dia>=" + falsosDiaMinimo);
        }

        float ProbFalso(float baseP)
        {
            float p = baseP;
            if (NieblaAlta()) p *= falsosMultNiebla;
            if (exposicionAlta) p *= falsosMultExposicion;
            if (exposicionMuyAlta) p *= 1.6f;
            return Mathf.Clamp01(p);
        }

        /// <summary>parada = el jugador se acaba de parar (una sola pisada detrás). Si no, eco retrasado o dos pisadas desde detrás.</summary>
        void ProgramarFalso(BosqueSonido.Superficie s, float volumen, bool parada)
        {
            proximoFalso = Time.time + falsosIntervaloMin * Random.Range(1f, 1.6f);
            var o = Oyente();
            Vector3 atras = o != null ? -o.forward : -Vector3.forward;
            atras.y = 0f;
            if (atras.sqrMagnitude < 0.01f) atras = Vector3.back;
            atras.Normalize();
            Vector3 lado = Vector3.Cross(Vector3.up, atras);
            float vol = Mathf.Clamp(volumen, 0.35f, 0.6f);
            SilenciarAmbiente(7f);                           // los grillos se callan con él

            if (parada)
            {
                Vector3 p = Pies() + atras * Random.Range(2.5f, 4f) + lado * Random.Range(-0.8f, 0.8f);
                PisadaEn(s, p, vol * 0.85f, 18f, Random.Range(0.5f, 0.9f));
                return;
            }
            if (Random.value < 0.5f)
            {
                // Eco que no es eco: la misma pisada, un poco tarde, desde un lado y más atrás.
                Vector3 p = Pies() + atras * Random.Range(1.2f, 2.2f) + lado * Random.Range(-1.2f, 1.2f);
                PisadaEn(s, p, vol * 0.75f, 16f, Random.Range(0.22f, 0.38f));
            }
            else
            {
                // Alguien detrás que lleva tu paso, casi.
                float t = Random.Range(0.12f, 0.2f);
                for (int i = 0; i < 2; i++)
                {
                    Vector3 p = Pies() + atras * Random.Range(3f, 6f) + lado * Random.Range(-1f, 1f);
                    PisadaEn(s, p, vol * 0.7f, 20f, t);
                    t += Random.Range(0.48f, 0.56f);
                }
            }
        }

        void Parada()
        {
            if (Time.time - ultimoPaso < 0.8f) { paradaEvaluada = false; return; }
            if (paradaEvaluada) return;
            paradaEvaluada = true;
            int dados = pasosSeguidos;
            pasosSeguidos = 0;
            if (dados >= 6 && PuedeFalso() && Random.value < ProbFalso(falsosProbParada) && TheFog.Sonido.Silencio.Pedir("paso", "paso_falso"))   // Hilo sonido y silencio
                ProgramarFalso(ultimaSuperficie, 0.5f, true);
        }

        // ------------------------------------------------------------------ tareas con retraso y bucles

        void Pendiente(float segundos, System.Action a)
        {
            if (a == null) return;
            var t = new Tarea();
            t.t = Time.time + Mathf.Max(0f, segundos);
            t.accion = a;
            tareas.Add(t);
        }

        void Tareas()
        {
            if (tareas.Count == 0) return;
            tocaAhora.Clear();
            for (int i = tareas.Count - 1; i >= 0; i--)
                if (tareas[i].t <= Time.time) { tocaAhora.Add(tareas[i]); tareas.RemoveAt(i); }
            for (int i = tocaAhora.Count - 1; i >= 0; i--)
            {
                try { tocaAhora[i].accion(); }
                catch (System.Exception x) { Fallo("Tarea", x); }
            }
        }

        void Bucles()
        {
            if (bucles.Count == 0) return;
            sobran.Clear();
            float dt = Time.deltaTime;
            foreach (var par in bucles)
            {
                var b = par.Value;
                if (b == null || b.fuente == null) { sobran.Add(par.Key); continue; }
                float o = Time.time >= b.hasta ? 0f : b.objetivo;
                b.nivel = Mathf.MoveTowards(b.nivel, o, dt / 1.5f);
                b.fuente.volume = b.nivel * TheFog.Sonido.Silencio.FactorBucle(par.Key);   // Hilo sonido y silencio: más bajos y con el hueco
                if (o <= 0f && b.nivel <= 0.0001f) b.fuente.volume = 0f;
                Apagar(b.fuente);
                if (o <= 0f && b.nivel <= 0.0001f)
                {
                    Destroy(b.fuente.gameObject);
                    sobran.Add(par.Key);
                }
            }
            for (int i = 0; i < sobran.Count; i++) bucles.Remove(sobran[i]);
        }

        void Fallo(string sitio, System.Exception x)
        {
            if (avisados.Add(sitio))
                Debug.LogWarning("[Sonido] Algo ha salido mal en " + sitio + " (" + (x != null ? x.Message : "?") + "). Se sigue sin ese sonido.");
        }
    }
}
