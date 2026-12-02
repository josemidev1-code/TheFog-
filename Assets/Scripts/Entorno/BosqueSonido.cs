using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Entorno
{
    /// <summary>
    /// Todo el sonido del bosque: efectos sueltos, pasos por superficie, bucles colocados en el mundo («emisores»),
    /// ambiente de interior/exterior y música. Carga los clips de Assets/Resources/Audio/ y, si falta alguno,
    /// usa la síntesis de SintesisBosque o se queda en silencio. Nunca lanza una excepción.
    ///
    /// Mezcla del 27/11 (medida con tools/mide_audio.py, porque una IA no oye):
    ///   · Las grabaciones de verdad van en Resources/Audio/Real/ y sustituyen solas a la síntesis (ver «Real»).
    ///   · Cada sonido antiguo lleva una corrección de nivel (Ganancia): la nieve de la tele, la estática de la radio y
    ///     el tono de llamada eran ruido casi blanco a -16/-13 dBFS de media.
    ///   · Lo que suena al otro lado de una pared se oye apagado (BajoTecho + filtro paso bajo), no igual de nítido.
    /// </summary>
    public class BosqueSonido : MonoBehaviour
    {
        public enum Efecto
        {
            Clic, Boton, Interruptor, Papel, PuertaAbrir, PuertaChirrido, PuertaSola, Liquido, Tiron, Rama,
            Apagon, Explosion, LuzEnciende, WalkieAbrir, WalkiePitido, MisionNueva, MisionHecha,
            Susto1, Susto2, Racha, Sintonia, VozLejana, GolpePuerta,
            PuertaCerrar, Cerrojo,
            // Ambiente de la noche: solo suenan si existe su grabación en Audio/Real (no tienen síntesis).
            Buho, PerroLejano, CrujidoCasa, Hojarasca, CrujidoArbol,
            // La tablet de cámaras.
            TabletZumbido, TabletAviso, TabletError
        }
        public enum Bucle
        {
            Generador, TeleVoz, TeleNieve, TeleZumbido, EstaticaRadio, VozRadio, VozIntrusa,
            LlamadaEmisora, ZumbidoElectrico, Dron, Subsuelo, Reloj, Brasas
        }
        public enum Superficie { Madera, Grava, Hojas, Metal, Hormigon }
        public enum Pista { Ninguna, Calma, Tension, Torre }
        public enum Momento { Silencio, Tarde, Madrugada }

        /// <summary>Multiplicadores globales (1 = normal, 0 = mudo). VolumenVoces afecta a TeleVoz, VozRadio y VozIntrusa.</summary>
        /// <summary>Lo que se sube la música sobre el volumen que pide cada fase. Con 1 apenas se oía bajo el viento (Josemi, 26/11).</summary>
        public static float GananciaMusica = 1.8f;
        public static float VolumenVoces = 0f, VolumenMusica = 1f;   // voces de fondo apagadas: a Josemi no le gustan (20/11)
        /// <summary>Volumen por familia (1 = como está mezclado), para el menú de opciones.</summary>
        public static float VolumenAmbiente = 1f, VolumenEfectos = 1f, VolumenPasos = 1f;

        /// <summary>
        /// ¿Ese punto del mundo está bajo techo? Lo pone BosqueJuego. Con ello, lo que suena al otro lado de una pared
        /// (el generador desde dentro, los pasos de Fred en el porche, la tele desde fuera) se oye apagado.
        /// </summary>
        public System.Func<Vector3, bool> BajoTecho;

        /// <summary>
        /// Crea (o devuelve, si ya existe) el gestor como hijo «SONIDO» del oyente (Daniel). Nunca devuelve null.
        /// De «SONIDO» cuelgan solo las fuentes sin posición. Las fuentes 3D de SonarEn y los emisores con alcance mayor que 0
        /// van bajo un objeto raíz «SONIDO MUNDO» (sin padre, en el origen), para que no se muevan ni giren con Daniel.
        /// </summary>
        public static BosqueSonido Crear(Transform oyente)
        {
            var t = oyente != null ? oyente.Find("SONIDO") : null;
            var go = t != null ? t.gameObject : new GameObject("SONIDO");
            if (t == null && oyente != null) go.transform.SetParent(oyente, false);
            var s = go.GetComponent<BosqueSonido>();
            return s != null ? s : go.AddComponent<BosqueSonido>();
        }

        /// <summary>Efecto sin posición (interfaz, cosas que Daniel lleva encima). volumen = volumen del AudioSource (0-1).</summary>
        public void Sonar(Efecto e, float volumen = 1f)
        {
            try
            {
                Preparar();
                float tono, nivel;
                var clip = ClipDe(e, out tono, out nivel);
                if (clip == null) return;
                // Los efectos con tono propio (Boton) van por otra fuente para no desafinar lo que ya esté sonando.
                var f = Mathf.Approximately(tono, 1f) ? efectos : efectosTono;
                if (f == null) return;
                // Hilo mezcla: el mismo efecto pedido dos veces a la vez suena una; como mucho tres del mismo encima.
                if (!TheFog.Sonido.Mezcla.Cabe("efecto:" + clip.name, 3, TheFog.Sonido.Mezcla.Duracion(clip, tono))) return;
                f.pitch = tono;
                f.PlayOneShot(clip, Mathf.Clamp01(volumen * nivel * VolumenEfectos));
            }
            catch (System.Exception x) { Fallo("Sonar", x); }
        }

        /// <summary>Una pisada de otro (Fred) en un punto del mundo: misma tabla de superficies que las de Daniel.</summary>
        public void PasoEn(Superficie s, Vector3 donde, float volumen = 1f, float alcance = 22f)
        {
            try
            {
                Preparar();
                bool real;
                var clip = ClipPaso(s, out real);
                TocarEn(clip, Random.Range(0.9f, 1.02f), donde, volumen * VolumenPasos, alcance, !real && s == Superficie.Hojas ? CorteHojas : 22000f);
            }
            catch (System.Exception x) { Fallo("PasoEn", x); }
        }

        /// <summary>Efecto en un punto del mundo, con caída lineal hasta «alcance» metros.</summary>
        public void SonarEn(Efecto e, Vector3 donde, float volumen = 1f, float alcance = 25f)
        {
            try
            {
                Preparar();
                float tono, nivel;
                var clip = ClipDe(e, out tono, out nivel);
                TocarEn(clip, tono, donde, volumen * nivel * VolumenEfectos, alcance, 22000f);
            }
            catch (System.Exception x) { Fallo("SonarEn", x); }
        }

        /// <summary>
        /// 0 = el sonido y Daniel están al mismo lado de la pared (los dos dentro o los dos fuera); 1 = uno dentro y otro fuera.
        /// </summary>
        float Tapado(Vector3 donde)
        {
            if (BajoTecho == null) return 0f;
            bool dentro;
            try { dentro = BajoTecho(donde); }
            catch (System.Exception) { return 0f; }
            return Mathf.Abs(techo - (dentro ? 1f : 0f));
        }

        /// <summary>Frecuencia de corte del paso bajo según lo tapado que esté (22 kHz al aire, 1,1 kHz tras la pared).</summary>
        static float Corte(float tapado, float abierto = 22000f)
        {
            return abierto * Mathf.Pow(CorteTrasPared / abierto, Mathf.Clamp01(tapado));
        }

        void TocarEn(AudioClip clip, float tono, Vector3 donde, float volumen, float alcance, float corte)
        {
            try
            {
                if (clip == null) return;
                // La que no esté sonando; si suenan las ocho, la más antigua.
                int k = -1;
                for (int i = 0; i < puntuales.Length; i++)
                {
                    if (puntuales[i] == null) Puntual(i);
                    if (!puntuales[i].isPlaying) { k = i; break; }
                    if (k < 0 || puntualInicio[i] < puntualInicio[k]) k = i;
                }
                if (k < 0) return;
                var f = puntuales[k];
                float tapado = Tapado(donde);
                TheFog.Sonido.Mezcla.Soltar(f, TheFog.Sonido.Mezcla.Efecto);   // Hilo mezcla: el anterior se funde, no se corta
                f.transform.position = donde;
                f.maxDistance = Mathf.Max(alcance, MinDistancia + 0.1f);
                f.pitch = tono;
                f.clip = clip;
                f.volume = Mathf.Clamp01(volumen * Mathf.Lerp(1f, VolumenTrasPared, tapado));
                if (puntualFiltro[k] != null) puntualFiltro[k].cutoffFrequency = Corte(tapado, corte);
                f.Play();
                puntualInicio[k] = Time.unscaledTime;
            }
            catch (System.Exception x) { Fallo("SonarEn", x); }
        }

        /// <summary>
        /// Una pisada de Daniel: variante al azar de la superficie, sin repetir la anterior, tono 0,94-1,06. Sin posición.
        /// Tres fuentes por turnos: cada pisada suena entera y con su tono, sin torcer la anterior.
        /// </summary>
        public void Paso(Superficie s, float volumen = 1f)
        {
            try
            {
                Preparar();
                bool real;
                var clip = ClipPaso(s, out real);
                if (clip == null) return;
                turnoPaso = (turnoPaso + 1) % fuentesPasos.Length;
                var f = fuentesPasos[turnoPaso];
                if (f == null) return;
                TheFog.Sonido.Mezcla.Soltar(f, TheFog.Sonido.Mezcla.Efecto);   // Hilo mezcla: la cola de la pisada de hace tres se funde
                f.pitch = Random.Range(0.94f, 1.06f);
                f.clip = clip;
                f.volume = Mathf.Clamp01(volumen * VolumenPasos);
                // Las pisadas sobre hojas del pack antiguo son un soplo de ruido blanco: sin los agudos suenan a suelo.
                if (filtrosPasos[turnoPaso] != null) filtrosPasos[turnoPaso].cutoffFrequency = !real && s == Superficie.Hojas ? CorteHojas : 22000f;
                f.Play();
                if (inquietante != null) inquietante.AlPisar(s, volumen);   // Hilo sonido: peso, ropa, crujidos y pasos que no coinciden
            }
            catch (System.Exception x) { Fallo("Paso", x); }
        }

        /// <summary>Clip de una pisada: la grabación real de esa superficie si existe; si no, la del pack antiguo.</summary>
        AudioClip ClipPaso(Superficie s, out bool real)
        {
            int k = (int)s;
            var clip = k >= 0 && k < RealPaso.Length ? Real(RealPaso[k]) : null;
            real = clip != null;
            if (real) return clip;
            CargarPasos();
            if (k >= 0 && k < pisadas.Length && pisadas[k].Count > 0)
            {
                var lista = pisadas[k];
                int i = Random.Range(0, lista.Count);
                if (lista.Count > 1 && i == ultimaPisada[k]) i = (i + 1 + Random.Range(0, lista.Count - 1)) % lista.Count;
                ultimaPisada[k] = i;
                clip = lista[i];
            }
            return clip != null ? clip : Sintetico("pa_paso");
        }

        /// <summary>
        /// Enciende o actualiza un bucle con nombre («tele», «generador», «voz»…). alcance menor o igual que 0 = sin posición (2D);
        /// si no, 3D con caída lineal (minDistance 1,5; maxDistance = alcance). Si el emisor no existe se crea con volumen 0,
        /// tono 1 y empieza a sonar en un punto al azar del clip. Si existe se mueve a «donde» y, si el bucle es otro, cambia de clip
        /// en el acto. En los dos casos el volumen va al valor pedido en «segundos» (0 = inmediato).
        /// Reutilizar un id que se está apagando cancela su destrucción pendiente. Sobre un id que ya existe se actualizan siempre
        /// la posición, el modo (2D si alcance es 0 o menos, 3D si no: spatialBlend y padre) y maxDistance.
        /// </summary>
        public void Emisor(string id, Bucle b, Vector3 donde, float volumen, float alcance, float segundos = 0.4f)
        {
            if (string.IsNullOrEmpty(id)) return;
            try
            {
                Preparar();
                Canal c;
                bool nuevo = !canales.TryGetValue(id, out c) || c == null || c.objeto == null || c.fuente == null;
                if (nuevo)
                {
                    c = new Canal();
                    c.id = id;                           // Hilo sonido: el director ajusta cada emisor por su id
                    c.objeto = new GameObject("Emisor " + id);
                    c.fuente = c.objeto.AddComponent<AudioSource>();
                    Basica(c.fuente, true);
                    c.fuente.volume = 0f;
                    c.fuente.pitch = 1f;
                    c.nivel = 0f;
                    canales[id] = c;
                }
                c.muriendo = false;                      // reutilizar un id cancela su destrucción pendiente
                Colocar(c, donde, alcance);              // siempre: posición, modo, padre y maxDistance
                if (nuevo || c.bucle != b)
                {
                    c.bucle = b;
                    c.voz = b == Bucle.TeleVoz || b == Bucle.VozRadio || b == Bucle.VozIntrusa;
                    c.fuente.priority = c.voz ? TheFog.Sonido.Mezcla.Prioridad.Voz : TheFog.Sonido.Mezcla.Prioridad.Lecho;   // Hilo mezcla
                    float nivel;
                    var clip = ClipDe(b, out nivel);
                    c.ganancia = nivel;
                    // Hilo mezcla: el bucle anterior se funde en un cuarto de segundo en vez de cortarse a media onda.
                    if (nuevo) c.fuente.Stop(); else TheFog.Sonido.Mezcla.Soltar(c.fuente, TheFog.Sonido.Mezcla.Bucle);
                    c.fuente.clip = clip;
                    if (clip != null)
                    {
                        // Uno nuevo empieza en un punto al azar; un cambio de bucle, desde el principio (las voces empiezan en pausa).
                        c.fuente.timeSamples = nuevo && clip.samples > 1 ? Random.Range(0, clip.samples - 1) : 0;
                        c.fuente.Play();
                    }
                }
                else if (c.fuente.clip != null && !c.fuente.isPlaying) c.fuente.Play();
                Destino(c, volumen, segundos);
            }
            catch (System.Exception x) { Fallo("Emisor", x); }
        }

        /// <summary>Lleva el volumen de un emisor a otro valor (a 0 calla pero no lo destruye). No hace nada si no existe.</summary>
        public void EmisorVolumen(string id, float volumen, float segundos = 0.4f)
        {
            Canal c;
            if (string.IsNullOrEmpty(id) || !canales.TryGetValue(id, out c) || c == null || c.muriendo) return;
            Destino(c, volumen, segundos);
        }

        /// <summary>Tono (pitch) inmediato de un emisor. No hace nada si no existe.</summary>
        public void EmisorTono(string id, float tono)
        {
            Canal c;
            if (string.IsNullOrEmpty(id) || !canales.TryGetValue(id, out c) || c == null || c.fuente == null) return;
            if (float.IsNaN(tono)) return;
            c.fuente.pitch = Mathf.Clamp(tono, 0.05f, 3f);
        }

        /// <summary>Apaga un emisor con fundido y lo destruye al llegar a 0. No hace nada si no existe.</summary>
        public void Apagar(string id, float segundos = 0.4f)
        {
            Canal c;
            if (string.IsNullOrEmpty(id) || !canales.TryGetValue(id, out c)) return;
            if (c == null || c.objeto == null) { canales.Remove(id); return; }
            c.muriendo = true;
            Destino(c, 0f, segundos);
            if (c.nivel <= Minimo)
            {
                Destroy(c.objeto);
                canales.Remove(id);
            }
        }

        /// <summary>
        /// Hilo música: cuánto se oye un emisor desde «oyente» (0 si no existe, está callado o queda fuera de su alcance). Las
        /// voces cuentan con VolumenVoces. Lo usa el director de música para apartarse de la tele y de las voces por radio.
        /// </summary>
        public float NivelEmisor(string id, Vector3 oyente)
        {
            Canal c;
            if (string.IsNullOrEmpty(id) || !canales.TryGetValue(id, out c) || c == null || c.fuente == null || c.muriendo) return 0f;
            float n = c.nivel * (c.voz ? Limpio(VolumenVoces) : 1f);
            if (n <= 0f || !c.fuente.isPlaying) return 0f;
            if (c.espacial && c.objeto != null)
            {
                float d = Vector3.Distance(c.objeto.transform.position, oyente), max = Mathf.Max(0.1f, c.fuente.maxDistance);
                if (d >= max) return 0f;
                n *= 1f - d / max;
            }
            return n;
        }

        /// <summary>Apaga todos los emisores.</summary>
        public void ApagarTodo(float segundos = 0.4f)
        {
            var ids = new List<string>(canales.Keys);
            for (int i = 0; i < ids.Count; i++) Apagar(ids[i], segundos);
        }

        /// <summary>Cambia de música con fundido cruzado. Pista.Ninguna la quita. Si falta el archivo, no suena nada.</summary>
        public void Musica(Pista p, float volumen = 0.25f, float segundos = 4f)
        {
            try
            {
                Preparar();
                if (musica[0] == null || musica[1] == null) return;
                // Hilo sonido: en el juego no hay música de fondo (SONIDO_Y_SILENCIO.md, regla 9). Solo el cierre de la demo la abre.
                if (p != Pista.Ninguna && !TheFog.Sonido.Silencio.MusicaPermitida) p = Pista.Ninguna;
                volumen = Limpio(volumen * GananciaMusica);
                if (p == pistaActual)
                {
                    if (p != Pista.Ninguna && musicaSuena) DestinoMusica(musicaActiva, volumen, segundos);
                    return;
                }
                DestinoMusica(musicaActiva, 0f, segundos);     // la que hubiera se va
                pistaActual = p;
                musicaSuena = false;
                if (p == Pista.Ninguna) return;
                string ruta = p == Pista.Calma ? "Audio/Musica/calma_pantano" : p == Pista.Tension ? "Audio/Musica/tension" : "Audio/Musica/calma_torre";
                var clip = Cargar(ruta, false);
                if (clip == null) return;
                int otra = 1 - musicaActiva;
                TheFog.Sonido.Mezcla.Soltar(musica[otra], TheFog.Sonido.Mezcla.Musica);   // Hilo mezcla: si aún sonaba, se funde
                musica[otra].clip = clip;
                musica[otra].volume = 0f;
                musicaNivel[otra] = 0f;
                musica[otra].Play();
                musicaActiva = otra;
                musicaSuena = true;
                DestinoMusica(otra, volumen, segundos);
            }
            catch (System.Exception x) { Fallo("Musica", x); }
        }

        /// <summary>
        /// Lecho de ambiente. Tarde: grillos y viento flojo. Madrugada: sin grillos, más viento, rachas sueltas y un dron grave.
        /// Silencio: todo el lecho a 0. Los emisores y la música no cambian.
        /// </summary>
        public void Escena(Momento m, float segundos = 3f)
        {
            try
            {
                Preparar();
                if (m == Momento.Madrugada && momento != Momento.Madrugada) esperaRacha = Random.Range(35f, 80f);
                momento = m;
                for (int i = 0; i < NLechos; i++)
                {
                    float v = NivelLecho(m, i);
                    lechoObjetivo[i] = v;
                    if (segundos <= 0f) { lechoNivel[i] = v; lechoVel[i] = 0f; }
                    else lechoVel[i] = Mathf.Abs(v - lechoNivel[i]) / segundos;
                    if (v > 0f) ArrancarLecho(i);
                }
            }
            catch (System.Exception x) { Fallo("Escena", x); }
        }

        /// <summary>Hilo sonido: el lecho que está puesto (Tarde, Madrugada o Silencio). Lo lee el director de silencio en el prólogo.</summary>
        public Momento MomentoActual { get { return momento; } }

        /// <summary>0 = al aire libre, 1 = bajo techo. Se llama cada frame; el gestor suaviza el cambio (0,6 s).</summary>
        public void Interior(float cuanto)
        {
            techoObjetivo = Limpio(cuanto);
        }

        // ================================================================== de aquí abajo, todo privado

        const float MinDistancia = 1.5f, Minimo = 0.0001f;
        const int NLechos = 5;                              // 0 viento exterior, 1 viento interior, 2 grillos, 3 dron, 4 la noche en el monte
        // Tras una pared: lo que queda de volumen y hasta dónde se cortan los agudos. Los lechos de fuera, oídos desde
        // dentro, se quedan en un rumor. CorteHojas: las pisadas sobre hojas del pack antiguo, sin su siseo.
        const float VolumenTrasPared = 0.6f, CorteTrasPared = 1100f, CorteLechoDentro = 700f, CorteHojas = 2600f;

        static readonly string[] RutaLecho =
        {
            "Audio/Ambiente/viento_bucle", "Audio/Ambiente/viento_interior_bucle", "Audio/Ambiente/grillos_bucle", "Audio/Sint/dron_bucle", null
        };
        /// <summary>Grabación real que sustituye a cada lecho (Audio/Real), si existe.</summary>
        static readonly string[] RealLecho = { "viento_bosque_bucle", "viento_interior_bucle", null, null, "noche_bosque_bucle" };
        /// <summary>Grabación real de las pisadas de cada Superficie (Madera, Grava, Hojas, Metal, Hormigon).</summary>
        static readonly string[] RealPaso = { "paso_madera", "paso_grava", "paso_tierra", "paso_metal", "paso_hormigon" };
        static readonly string[] RutasChirrido = { "Audio/Puertas/chirrido_corto_1", "Audio/Puertas/chirrido_corto_2" };
        static readonly string[] RutasRama = { "Audio/Sint/rama_1", "Audio/Sint/rama_2" };
        static readonly string[] RutasRacha = { "Audio/Ambiente/racha_1", "Audio/Ambiente/racha_2", "Audio/Ambiente/aullido_tonal" };

        /// <summary>Un bucle con nombre: su objeto, su fuente y hacia dónde va su volumen.</summary>
        class Canal
        {
            public GameObject objeto;
            public AudioSource fuente;
            public string id;                               // Hilo sonido
            public Bucle bucle;
            public bool voz, muriendo;
            public float nivel, objetivo, vel;              // vel en unidades de volumen por segundo
            public float ganancia = 1f;                     // corrección de nivel del clip (ver Ganancia)
            public bool espacial, dentro;                   // 3D, y si su sitio está bajo techo
            public AudioLowPassFilter filtro;               // para oírlo apagado al otro lado de una pared
            public float factor = -1f;                      // Hilo mezcla: factor del director de silencio y de la vista, suavizado
        }

        bool preparado;
        Transform mundo;                                    // «SONIDO MUNDO»: raíz, en el origen, no se mueve con Daniel
        AudioSource efectos, efectosTono;                   // 2D, hijas de «SONIDO»
        readonly AudioSource[] fuentesPasos = new AudioSource[3];
        readonly AudioLowPassFilter[] filtrosPasos = new AudioLowPassFilter[3];
        int turnoPaso;
        readonly AudioSource[] musica = new AudioSource[2];
        readonly float[] musicaNivel = new float[2], musicaObjetivo = new float[2], musicaVel = new float[2];
        int musicaActiva;
        bool musicaSuena;
        Pista pistaActual = Pista.Ninguna;

        readonly AudioSource[] lechos = new AudioSource[NLechos];
        readonly float[] lechoNivel = new float[NLechos], lechoObjetivo = new float[NLechos], lechoVel = new float[NLechos];
        // Hilo mezcla: factor externo de cada lecho (director de silencio, vista abierta) suavizado: un umbral de niebla o un
        // cambio de hora ya no quita el viento de un fotograma a otro. -1 = sin empezar (toma el valor en el acto).
        readonly float[] lechoFactor = { -1f, -1f, -1f, -1f, -1f };
        /// <summary>Hilo mezcla: lo más rápido que puede cambiar un factor externo (unidades por segundo): 0→1 en 0,35 s.</summary>
        const float VelFactor = 1f / 0.35f;
        readonly bool[] lechoCargado = new bool[NLechos];
        readonly AudioLowPassFilter[] lechoFiltro = new AudioLowPassFilter[NLechos];   // solo los lechos de fuera
        Momento momento = Momento.Silencio;
        float techo, techoObjetivo, esperaRacha = 60f;

        readonly AudioSource[] puntuales = new AudioSource[8];   // 3D, hijas de «SONIDO MUNDO»
        readonly AudioLowPassFilter[] puntualFiltro = new AudioLowPassFilter[8];
        readonly float[] puntualInicio = new float[8];

        // Grabaciones reales (Audio/Real), agrupadas por nombre sin el número final.
        readonly Dictionary<string, List<AudioClip>> reales = new Dictionary<string, List<AudioClip>>();
        readonly Dictionary<string, int> ultimaReal = new Dictionary<string, int>();
        bool realesCargadas;

        readonly Dictionary<string, Canal> canales = new Dictionary<string, Canal>();
        readonly List<string> sobran = new List<string>();

        readonly Dictionary<string, AudioClip> cargados = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, AudioClip> sinteticos = new Dictionary<string, AudioClip>();
        readonly HashSet<string> avisados = new HashSet<string>();

        readonly List<AudioClip>[] pisadas =
        {
            new List<AudioClip>(), new List<AudioClip>(), new List<AudioClip>(), new List<AudioClip>(), new List<AudioClip>()
        };
        readonly int[] ultimaPisada = { -1, -1, -1, -1, -1 };
        bool pasosCargados;
        TheFog.Sonido.SonidoInquietante inquietante;        // Hilo sonido: reverberación por espacio, capas de pisada y silencio dinámico

        void Awake()
        {
            try { Preparar(); }
            catch (System.Exception x) { Fallo("Awake", x); }
        }

        void OnDestroy()
        {
            if (mundo != null) Destroy(mundo.gameObject);
        }

        /// <summary>Crea las fuentes una sola vez. Se llama desde Awake y, por si acaso, desde cada método público.</summary>
        void Preparar()
        {
            if (preparado) return;
            preparado = true;
            efectos = Plana("Efectos", false);
            efectosTono = Plana("Efectos con tono", false);
            efectos.priority = efectosTono.priority = TheFog.Sonido.Mezcla.Prioridad.Interfaz;   // Hilo mezcla
            for (int i = 0; i < fuentesPasos.Length; i++)
            {
                fuentesPasos[i] = Plana("Pasos " + i, false);
                filtrosPasos[i] = fuentesPasos[i].gameObject.AddComponent<AudioLowPassFilter>();
                filtrosPasos[i].cutoffFrequency = 22000f;
                fuentesPasos[i].priority = TheFog.Sonido.Mezcla.Prioridad.Pasos;   // Hilo mezcla
            }
            musica[0] = Plana("Música A", true);
            musica[1] = Plana("Música B", true);
            musica[0].priority = musica[1].priority = TheFog.Sonido.Mezcla.Prioridad.Musica;   // Hilo mezcla: tabla común
            lechos[0] = Plana("Lecho viento", true);
            lechos[1] = Plana("Lecho viento interior", true);
            lechos[2] = Plana("Lecho grillos", true);
            lechos[3] = Plana("Lecho dron", true);
            lechos[4] = Plana("Lecho noche", true);
            for (int i = 0; i < NLechos; i++)
            {
                lechos[i].volume = 0f;
                lechos[i].priority = TheFog.Sonido.Mezcla.Prioridad.Lecho;   // Hilo mezcla
                if (i == 1 || i == 3) continue;             // el viento interior y el dron no pasan por ninguna pared
                lechoFiltro[i] = lechos[i].gameObject.AddComponent<AudioLowPassFilter>();
                lechoFiltro[i].cutoffFrequency = 22000f;
            }
            musica[0].volume = 0f; musica[1].volume = 0f;
            Mundo();
            for (int i = 0; i < puntuales.Length; i++) Puntual(i);
            CargarReales();
            // Hilo sonido: la sala (AudioReverbZone que sigue al oyente) no debe mojar la música, los lechos ni la interfaz.
            musica[0].reverbZoneMix = 0f; musica[1].reverbZoneMix = 0f;
            for (int i = 0; i < NLechos; i++) lechos[i].reverbZoneMix = 0f;
            efectos.reverbZoneMix = 0f; efectosTono.reverbZoneMix = 0f;
            try { inquietante = TheFog.Sonido.SonidoInquietante.Enganchar(this); }   // Hilo sonido
            catch (System.Exception x) { inquietante = null; Fallo("Hilo sonido", x); }
        }

        /// <summary>El objeto raíz del que cuelga todo lo que suena en un punto del mundo. Se rehace si alguien lo destruye.</summary>
        Transform Mundo()
        {
            if (mundo == null)
            {
                var go = new GameObject("SONIDO MUNDO");
                go.transform.SetParent(null, false);
                go.transform.position = Vector3.zero;
                go.transform.rotation = Quaternion.identity;
                mundo = go.transform;
            }
            return mundo;
        }

        /// <summary>Fuente sin posición, hija de «SONIDO».</summary>
        AudioSource Plana(string nombre, bool enBucle)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(transform, false);
            var f = go.AddComponent<AudioSource>();
            Basica(f, enBucle);
            f.spatialBlend = 0f;
            return f;
        }

        /// <summary>Fuente 3D reutilizable de SonarEn, hija de «SONIDO MUNDO».</summary>
        void Puntual(int i)
        {
            var go = new GameObject("Efecto 3D " + i);
            go.transform.SetParent(Mundo(), false);
            var f = go.AddComponent<AudioSource>();
            Basica(f, false);
            f.spatialBlend = 1f;
            f.priority = TheFog.Sonido.Mezcla.Prioridad.Efecto3D;   // Hilo mezcla
            puntuales[i] = f;
            puntualFiltro[i] = go.AddComponent<AudioLowPassFilter>();
            puntualFiltro[i].cutoffFrequency = 22000f;
            puntualInicio[i] = -1f;
        }

        static void Basica(AudioSource f, bool enBucle)
        {
            f.playOnAwake = false;
            f.loop = enBucle;
            f.rolloffMode = AudioRolloffMode.Linear;
            f.minDistance = MinDistancia;
            f.maxDistance = 25f;
            f.dopplerLevel = 0f;
        }

        /// <summary>Posición, modo (2D o 3D), padre y alcance de un emisor.</summary>
        void Colocar(Canal c, Vector3 donde, float alcance)
        {
            bool espacial = alcance > 0f;
            Transform padre = espacial ? Mundo() : transform;
            if (c.objeto.transform.parent != padre) c.objeto.transform.SetParent(padre, false);
            if (espacial) c.objeto.transform.position = donde;
            else c.objeto.transform.localPosition = Vector3.zero;
            c.fuente.spatialBlend = espacial ? 1f : 0f;
            c.fuente.maxDistance = espacial ? Mathf.Max(alcance, MinDistancia + 0.1f) : 500f;
            c.espacial = espacial;
            c.dentro = false;
            if (espacial)
            {
                if (c.filtro == null) c.filtro = c.objeto.AddComponent<AudioLowPassFilter>();
                if (BajoTecho != null)
                {
                    try { c.dentro = BajoTecho(donde); }
                    catch (System.Exception) { c.dentro = false; }
                }
            }
            else if (c.filtro != null) c.filtro.cutoffFrequency = 22000f;
        }

        /// <summary>Volumen real de un emisor: su nivel, la corrección del clip, su familia y lo que le quita la pared.</summary>
        float VolumenDe(Canal c, float dt)
        {
            float tapado = c.espacial ? Mathf.Abs(techo - (c.dentro ? 1f : 0f)) : 0f;
            if (c.filtro != null) c.filtro.cutoffFrequency = Corte(tapado);
            // Hilo sonido: base casi muda y el hueco antes. Hilo mezcla: la tele del mundo calla mientras su vista 2D está
            // abierta (allí suena la de la vista), y el factor se suaviza para que no salte de un fotograma a otro.
            float fx = TheFog.Sonido.Silencio.FactorEmisor(c.id, c.voz) * (EsTele(c.id) ? TheFog.Sonido.Mezcla.ObjetivoTeleMundo : 1f);
            c.factor = c.factor < 0f ? fx : Mathf.MoveTowards(c.factor, fx, VelFactor * dt);
            return Mathf.Clamp01(c.nivel * c.ganancia * (c.voz ? Limpio(VolumenVoces) : Limpio(VolumenEfectos)) * Mathf.Lerp(1f, VolumenTrasPared, tapado)
                                 * c.factor);
        }

        static bool EsTele(string id) { return id == "tele" || id == "tele_z"; }

        static float Limpio(float v) { return float.IsNaN(v) ? 0f : Mathf.Clamp01(v); }

        void Destino(Canal c, float volumen, float segundos)
        {
            c.objetivo = Limpio(volumen);
            if (segundos <= 0f)
            {
                c.nivel = c.objetivo; c.vel = 0f;
                if (c.fuente != null) c.fuente.volume = VolumenDe(c, 0f);
            }
            else c.vel = Mathf.Abs(c.objetivo - c.nivel) / segundos;
        }

        void DestinoMusica(int i, float volumen, float segundos)
        {
            musicaObjetivo[i] = Limpio(volumen);
            if (segundos <= 0f) { musicaNivel[i] = musicaObjetivo[i]; musicaVel[i] = 0f; }
            else musicaVel[i] = Mathf.Abs(musicaObjetivo[i] - musicaNivel[i]) / segundos;
        }

        static float Hacia(float nivel, float objetivo, float vel, float dt)
        {
            if (nivel == objetivo) return nivel;
            return vel <= 0f ? objetivo : Mathf.MoveTowards(nivel, objetivo, vel * dt);
        }

        // ------------------------------------------------------------------ mezcla (7.4)

        /// <summary>
        /// Nivel de cada lecho. Los archivos están a -24 dBFS de media (los grillos, a -27 y muy agudos): con estos
        /// valores el viento queda entre -37 y -32 dBFS, por debajo de todo lo demás. Antes iba a -30 con los pasos a -10.
        /// </summary>
        static float NivelLecho(Momento m, int i)
        {
            if (m == Momento.Tarde) return i == 0 ? 0.22f : i == 1 ? 0.16f : i == 2 ? 0.07f : i == 3 ? 0f : 0.16f;
            if (m == Momento.Madrugada) return i == 0 ? 0.40f : i == 1 ? 0.20f : i == 2 ? 0f : i == 3 ? 0.10f : 0.22f;
            return 0f;
        }

        static float FactorTecho(int i, float c)
        {
            if (i == 1) return c;                           // el viento interior solo se oye bajo techo
            if (i == 3) return 1f - 0.4f * c;               // el dron pasa casi entero
            return 1f - 0.7f * c;                           // viento exterior, grillos y noche: dentro, un rumor
        }

        void ArrancarLecho(int i)
        {
            var f = lechos[i];
            if (f == null) return;
            if (!lechoCargado[i])
            {
                lechoCargado[i] = true;
                var clip = RealLecho[i] != null ? Real(RealLecho[i]) : null;
                if (clip == null && RutaLecho[i] != null) clip = Cargar(RutaLecho[i], i == 0);
                f.clip = clip ?? (i == 0 ? Sintetico("viento") : null);
            }
            if (f.clip != null && !f.isPlaying)
            {
                f.timeSamples = f.clip.samples > 1 ? Random.Range(0, f.clip.samples - 1) : 0;
                f.Play();
            }
        }

        void Update()
        {
            if (!preparado) return;
            try { Mezclar(); }
            catch (System.Exception x) { Fallo("Update", x); }
        }

        void Mezclar()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);    // un tirón de carga no se come un fundido entero

            techo = Mathf.MoveTowards(techo, techoObjetivo, dt / 0.6f);

            // Lechos.
            float va = Limpio(VolumenAmbiente);
            for (int i = 0; i < NLechos; i++)
            {
                var f = lechos[i];
                if (f == null) continue;
                lechoNivel[i] = Hacia(lechoNivel[i], lechoObjetivo[i], lechoVel[i], dt);
                // Hilo mezcla: si la vista abierta ya suena con este mismo bucle (viento interior en la ventana o el diario), aquí calla.
                float fx = (inquietante != null ? inquietante.FactorLecho(i) : 1f) * (TheFog.Sonido.Mezcla.TapaClip(f.clip) ? 0f : 1f);
                lechoFactor[i] = lechoFactor[i] < 0f ? fx : Mathf.MoveTowards(lechoFactor[i], fx, VelFactor * dt);
                f.volume = lechoNivel[i] * FactorTecho(i, techo) * va * lechoFactor[i];
                // Lo de fuera, oído desde dentro, pierde los agudos: queda el rumor.
                if (lechoFiltro[i] != null) lechoFiltro[i].cutoffFrequency = 22000f * Mathf.Pow(CorteLechoDentro / 22000f, techo);
                if (lechoNivel[i] <= Minimo && lechoObjetivo[i] <= Minimo && f.isPlaying) f.Stop();
            }

            // Rachas sueltas: solo de madrugada. Hilo sonido: ahora las reparte el director de silencio (silencio.json, «racha»),
            // dentro del presupuesto; este temporizador solo suena si no hay director.
            if (momento == Momento.Madrugada && !TheFog.Sonido.Silencio.Activo)
            {
                esperaRacha -= Time.deltaTime;
                if (esperaRacha <= 0f)
                {
                    esperaRacha = Random.Range(35f, 80f);
                    Sonar(Efecto.Racha, 0.25f * (1f - 0.75f * techo) * va);
                }
            }

            // Música.
            float vm = Limpio(VolumenMusica);
            for (int i = 0; i < 2; i++)
            {
                var f = musica[i];
                if (f == null) continue;
                musicaNivel[i] = Hacia(musicaNivel[i], musicaObjetivo[i], musicaVel[i], dt);
                f.volume = musicaNivel[i] * vm;
                if (musicaNivel[i] <= Minimo && musicaObjetivo[i] <= Minimo && f.isPlaying) f.Stop();
            }

            // Emisores.
            sobran.Clear();
            foreach (var par in canales)
            {
                var c = par.Value;
                if (c == null || c.objeto == null || c.fuente == null) { sobran.Add(par.Key); continue; }
                c.nivel = Hacia(c.nivel, c.objetivo, c.vel, dt);
                c.fuente.volume = VolumenDe(c, dt);
                if (c.muriendo && c.nivel <= Minimo)
                {
                    Destroy(c.objeto);
                    sobran.Add(par.Key);
                }
            }
            for (int i = 0; i < sobran.Count; i++) canales.Remove(sobran[i]);
        }

        // ------------------------------------------------------------------ clips: carga perezosa con caché y respaldo

        /// <summary>Clip de Resources (ruta sin extensión) o null. Avisa una sola vez por ruta que falte.</summary>
        AudioClip Cargar(string ruta, bool hayRespaldo)
        {
            AudioClip clip;
            if (cargados.TryGetValue(ruta, out clip)) return clip != null ? clip : null;
            try { clip = Resources.Load<AudioClip>(ruta); }
            catch (System.Exception) { clip = null; }
            if (clip == null)
            {
                clip = null;
                if (avisados.Add(ruta))
                    Debug.LogWarning("[Bosque] Falta el sonido Resources/" + ruta + (hayRespaldo ? ": se usa el respaldo sintetizado." : ": no sonará."));
            }
            cargados[ruta] = clip;
            return clip;
        }

        /// <summary>Uno al azar de varias rutas; si el elegido falta, el siguiente que exista.</summary>
        AudioClip AlAzar(string[] rutas, bool hayRespaldo)
        {
            int k = Random.Range(0, rutas.Length);
            for (int i = 0; i < rutas.Length; i++)
            {
                var clip = Cargar(rutas[(k + i) % rutas.Length], hayRespaldo);
                if (clip != null) return clip;
            }
            return null;
        }

        /// <summary>Respaldos sintetizados, hechos la primera vez que hacen falta. Clave vacía = silencio.</summary>
        AudioClip Sintetico(string clave)
        {
            if (string.IsNullOrEmpty(clave)) return null;
            AudioClip clip;
            if (sinteticos.TryGetValue(clave, out clip) && clip != null) return clip;
            clip = null;
            try
            {
                switch (clave)
                {
                    case "clic": clip = SintesisBosque.Golpe("clic", 0.05f, 1800f, 0.6f); break;
                    case "papel": clip = SintesisBosque.Golpe("papel", 0.3f, 3000f, 0.3f); break;
                    case "puerta": clip = SintesisBosque.Golpe("puerta", 0.5f, 140f, 0.9f); break;
                    case "liquido": clip = SintesisBosque.Golpe("liquido", 1.6f, 420f, 0.35f); break;
                    case "tiron": clip = SintesisBosque.Golpe("tiron", 0.7f, 90f, 1f); break;
                    case "rama": clip = SintesisBosque.Golpe("rama", 0.28f, 900f, 1f); break;
                    case "mision": clip = SintesisBosque.Golpe("mision", 0.5f, 180f, 0.2f); break;
                    case "motor": clip = SintesisBosque.Bucle("motor", 2f, SintesisBosque.Motor); break;
                    case "estatica": clip = SintesisBosque.Bucle("estatica", 4f, SintesisBosque.Estatica); break;
                    case "viento": clip = SintesisBosque.Bucle("viento", 9f, SintesisBosque.Viento); break;
                    case "voz": clip = SintesisBosque.Voz(); break;
                    case "pa_clic": clip = TheFog.Puesto.ProcAudio.Click; break;
                    case "pa_golpe": clip = TheFog.Puesto.ProcAudio.Sting; break;
                    case "pa_pitido": clip = TheFog.Puesto.ProcAudio.Beep; break;
                    case "pa_zumbido": clip = TheFog.Puesto.ProcAudio.Hum; break;
                    case "pa_paso": clip = TheFog.Puesto.ProcAudio.Step; break;
                }
            }
            catch (System.Exception x) { clip = null; Fallo("Sintetico " + clave, x); }
            sinteticos[clave] = clip;
            return clip;
        }

        AudioClip Con(string ruta, string respaldo)
        {
            var clip = Cargar(ruta, !string.IsNullOrEmpty(respaldo));
            return clip != null ? clip : Sintetico(respaldo);
        }

        // ------------------------------------------------------------------ grabaciones reales (Audio/Real)

        /// <summary>
        /// Las grabaciones de verdad viven en Resources/Audio/Real/ (las prepara tools/prepara_audio_real.py, que las deja
        /// todas al mismo nivel). Se agrupan por nombre sin el número final: «puerta_cerrar_1» y «puerta_cerrar_2» son
        /// variantes de «puerta_cerrar». La que existe sustituye a la síntesis; la que falta deja sonar lo de siempre.
        /// </summary>
        void CargarReales()
        {
            if (realesCargadas) return;
            realesCargadas = true;
            AudioClip[] todos = null;
            try { todos = Resources.LoadAll<AudioClip>("Audio/Real"); }
            catch (System.Exception) { todos = null; }
            if (todos == null) return;
            for (int i = 0; i < todos.Length; i++)
            {
                var clip = todos[i];
                if (clip == null || string.IsNullOrEmpty(clip.name)) continue;
                string n = clip.name.ToLowerInvariant();
                int raya = n.LastIndexOf('_'), numero;
                string clave = raya > 0 && int.TryParse(n.Substring(raya + 1), out numero) ? n.Substring(0, raya) : n;
                List<AudioClip> lista;
                if (!reales.TryGetValue(clave, out lista)) { lista = new List<AudioClip>(); reales[clave] = lista; }
                lista.Add(clip);
            }
        }

        /// <summary>Una variante al azar de una grabación real (sin repetir la anterior), o null si no hay ninguna.</summary>
        AudioClip Real(string clave)
        {
            if (string.IsNullOrEmpty(clave)) return null;
            CargarReales();
            List<AudioClip> lista;
            if (!reales.TryGetValue(clave, out lista) || lista.Count == 0) return null;
            int i = Random.Range(0, lista.Count), ultima;
            if (lista.Count > 1 && ultimaReal.TryGetValue(clave, out ultima) && i == ultima) i = (i + 1 + Random.Range(0, lista.Count - 1)) % lista.Count;
            ultimaReal[clave] = i;
            return lista[i];
        }

        /// <summary>¿Hay grabación real de esto? (Para lo que solo tiene sentido con grabación.)</summary>
        public bool HayReal(string clave)
        {
            CargarReales();
            List<AudioClip> lista;
            return !string.IsNullOrEmpty(clave) && reales.TryGetValue(clave, out lista) && lista.Count > 0;
        }

        /// <summary>
        /// Tabla Efecto → clip. «tono» es el pitch con el que debe sonar y «nivel» la corrección de volumen del archivo:
        /// 1 en las grabaciones reales (ya vienen niveladas) y la medida con tools/mide_audio.py en los sonidos antiguos.
        /// </summary>
        AudioClip ClipDe(Efecto e, out float tono, out float nivel)
        {
            tono = 1f; nivel = 1f;
            AudioClip r;
            switch (e)
            {
                case Efecto.Clic: return Real("clic") ?? Con("Audio/Sint/boton_clic", "clic");
                case Efecto.Boton: r = Real("boton"); if (r != null) return r; tono = 0.9f; return Con("Audio/Sint/boton_clic", "clic");
                case Efecto.Interruptor: return Real("interruptor") ?? Con("Audio/Sint/interruptor_clic", "clic");
                case Efecto.Papel: return Real("papel") ?? Con("Audio/Sint/papel", "papel");
                // Las puertas no chirrían (Josemi, 26 y 27/11). Tres sonidos distintos: el pestillo al abrir, la madera al
                // encajar y el portazo; los nudillos de Fred tienen el suyo. Sin grabación, salen del clic y del golpe sordo.
                case Efecto.PuertaAbrir: r = Real("puerta_pestillo"); if (r != null) return r; tono = 1.25f; nivel = 0.7f; return Con("Audio/Sint/interruptor_clic", "clic");
                case Efecto.PuertaCerrar: r = Real("puerta_cerrar"); if (r != null) return r; tono = 0.62f; nivel = 0.6f; return Con("Audio/Sint/golpe_puerta", "puerta");
                case Efecto.PuertaChirrido: return AlAzar(RutasChirrido, false);
                case Efecto.PuertaSola: r = Real("portazo"); if (r != null) return r; tono = 0.5f; return Con("Audio/Sint/golpe_puerta", "puerta");
                case Efecto.Cerrojo: r = Real("cerrojo"); if (r != null) return r; tono = 0.7f; return Con("Audio/Sint/interruptor_clic", "clic");
                case Efecto.Liquido: return Real("gasolina") ?? Con("Audio/Sint/gasolina", "liquido");
                case Efecto.Tiron: r = Real("generador_tiron"); if (r != null) return r; nivel = 0.7f; return Con("Audio/Sint/generador_tiron", "tiron");
                case Efecto.Rama:
                {
                    tono = Random.Range(0.88f, 1.08f);      // la misma rama no cruje dos veces igual
                    r = Real("rama"); if (r != null) return r;
                    var c = AlAzar(RutasRama, true); return c != null ? c : Sintetico("rama");
                }
                case Efecto.Apagon: return Con("Audio/Sint/apagon", "pa_clic");
                case Efecto.Explosion: return Con("Audio/Sint/explosion_lejana", "pa_golpe");
                case Efecto.LuzEnciende: return Con("Audio/Sint/luz_enciende", "pa_clic");
                case Efecto.WalkieAbrir: return Con("Audio/Sint/walkie_abrir", "pa_clic");
                case Efecto.WalkiePitido: nivel = 0.5f; return Con("Audio/Sint/walkie_pitido", "pa_pitido");   // -15,5 dBFS de media: tapaba todo
                case Efecto.MisionNueva: return Con("Audio/Sint/mision_nueva", "mision");
                case Efecto.MisionHecha: return Con("Audio/Sint/mision_hecha", null);
                case Efecto.Susto1: return Con("Audio/Sustos/golpe_1", "pa_golpe");
                case Efecto.Susto2: return Con("Audio/Sustos/golpe_2", "pa_golpe");
                case Efecto.Racha: r = Real("racha"); if (r != null) return r; nivel = 0.65f; return AlAzar(RutasRacha, false);
                case Efecto.Sintonia: nivel = 0.55f; return Con("Audio/Sint/sintonia_informativo", null);
                case Efecto.VozLejana: return null;         // era una voz sintetizada a lo lejos: fuera (Josemi, 27/11)
                case Efecto.GolpePuerta: return Real("nudillos") ?? Con("Audio/Sint/golpe_puerta", "puerta");
                case Efecto.Buho: return Real("buho");
                case Efecto.PerroLejano: return Real("perro_lejano");
                case Efecto.CrujidoCasa: tono = Random.Range(0.9f, 1.06f); return Real("madera_cruje");
                case Efecto.Hojarasca: tono = Random.Range(0.92f, 1.06f); return Real("hojarasca");
                case Efecto.CrujidoArbol: tono = Random.Range(0.9f, 1.05f); return Real("arbol_cruje");
                case Efecto.TabletZumbido: r = Real("tablet_zumbido"); if (r != null) return r; r = Cargar("Audio/Sint/tablet_zumbido", true); if (r != null) return r; nivel = 0.5f; return Sintetico("pa_zumbido");
                case Efecto.TabletAviso: r = Real("tablet_aviso"); if (r != null) return r; r = Cargar("Audio/Sint/tablet_aviso", true); if (r != null) return r; tono = 1.3f; nivel = 0.35f; return Con("Audio/Sint/walkie_pitido", "pa_pitido");
                case Efecto.TabletError: r = Real("tablet_error"); if (r != null) return r; r = Cargar("Audio/Sint/tablet_error", true); if (r != null) return r; tono = 0.6f; return Con("Audio/Sint/boton_clic", "clic");
            }
            return null;
        }

        /// <summary>Tabla Bucle → clip, con la misma corrección de nivel que los efectos.</summary>
        AudioClip ClipDe(Bucle b, out float nivel)
        {
            nivel = 1f;
            AudioClip r;
            switch (b)
            {
                case Bucle.Generador: r = Real("generador_bucle"); if (r != null) return r; nivel = 0.6f; return Con("Audio/Sint/generador_bucle", "motor");
                case Bucle.TeleVoz: return Con("Audio/Sint/voz_tele_bucle", "voz");
                // Ruido casi blanco a -16 dBFS de media: era lo más fuerte de la casa. Ahora es un siseo de fondo.
                case Bucle.TeleNieve: nivel = 0.22f; return Con("Audio/Sint/tele_nieve_bucle", "estatica");
                case Bucle.TeleZumbido: nivel = 0.6f; return Con("Audio/Sint/tele_zumbido_bucle", "pa_zumbido");
                case Bucle.EstaticaRadio: r = Real("estatica_radio_bucle"); if (r != null) return r; nivel = 0.3f; return Con("Audio/Sint/estatica_radio_bucle", "estatica");
                case Bucle.VozRadio: return Con("Audio/Sint/voz_radio_bucle", "voz");
                case Bucle.VozIntrusa: return Con("Audio/Sint/voz_intrusa_bucle", "voz");
                case Bucle.LlamadaEmisora: nivel = 0.3f; return Con("Audio/Sint/emisora_llamada_bucle", "estatica");   // -13,5 dBFS de media
                case Bucle.ZumbidoElectrico: return Con("Audio/Sint/zumbido_electrico_bucle", "pa_zumbido");
                case Bucle.Dron: return Con("Audio/Sint/dron_bucle", null);
                case Bucle.Subsuelo: return Con("Audio/Sint/subsuelo_bucle", "pa_zumbido");
                case Bucle.Reloj: r = Real("reloj_bucle"); if (r != null) return r; return Con("Audio/Sint/reloj_bucle", null);
                case Bucle.Brasas: r = Real("brasas_bucle"); if (r != null) return r; nivel = 1.8f; return Con("Audio/Sint/brasas_bucle", null);   // a -35 dBFS no se oían
            }
            return null;
        }

        // ------------------------------------------------------------------ pasos

        /// <summary>Carga de una vez Audio/Pasos y agrupa por prefijo («madera_3» y «madera_b_2» son Madera).</summary>
        void CargarPasos()
        {
            if (pasosCargados) return;
            pasosCargados = true;
            AudioClip[] todos = null;
            try { todos = Resources.LoadAll<AudioClip>("Audio/Pasos"); }
            catch (System.Exception) { todos = null; }
            if (todos != null)
            {
                for (int i = 0; i < todos.Length; i++)
                {
                    var clip = todos[i];
                    if (clip == null || string.IsNullOrEmpty(clip.name)) continue;
                    string n = clip.name.ToLowerInvariant();
                    int raya = n.LastIndexOf('_');
                    string prefijo = raya > 0 ? n.Substring(0, raya) : n;
                    int k = -1;
                    switch (prefijo)
                    {
                        case "madera": case "madera_b": k = (int)Superficie.Madera; break;
                        case "grava": k = (int)Superficie.Grava; break;
                        case "hojas": k = (int)Superficie.Hojas; break;
                        case "metal": case "metal_b": k = (int)Superficie.Metal; break;
                        case "hormigon": k = (int)Superficie.Hormigon; break;
                    }
                    if (k >= 0) pisadas[k].Add(clip);
                }
            }
            string faltan = "";
            for (int k = 0; k < pisadas.Length; k++)
                if (pisadas[k].Count == 0) faltan += (faltan.Length > 0 ? ", " : "") + ((Superficie)k);
            if (faltan.Length > 0 && avisados.Add("Audio/Pasos"))
                Debug.LogWarning("[Bosque] Faltan pisadas en Resources/Audio/Pasos (" + faltan + "): se usa la pisada sintetizada.");
        }

        // ------------------------------------------------------------------ avisos

        /// <summary>Un único aviso por sitio si algo inesperado sale mal: el juego sigue sin ese sonido.</summary>
        void Fallo(string sitio, System.Exception x)
        {
            if (avisados.Add("fallo:" + sitio))
                Debug.LogWarning("[Bosque] Sonido: algo ha salido mal en " + sitio + " (" + (x != null ? x.Message : "?") + "). Se sigue sin ese sonido.");
        }
    }
}
