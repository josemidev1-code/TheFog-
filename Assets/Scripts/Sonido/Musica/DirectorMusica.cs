using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TheFog.Cabana;
using TheFog.Dialogo;
using TheFog.Entorno;
using TheFog.Partida;
using TheFog.Vistas;

namespace TheFog.Sonido
{
    /// <summary>
    /// Hilo música: el director de la música de juego adaptativa (BANDA_SONORA.md, apartado 4, con los cambios de Josemi del
    /// 2/12/2026). Uno por escena de juego, en el mismo objeto que el director de silencio (lo crea DirectorSilencio al
    /// prepararse, en el bosque y en Valdara). La lógica es NucleoMusica (probada fuera de Unity con tools/musica); aquí se lee
    /// el momento del juego y se hacen sonar las tres pistas (juego_dia, juego_noche, juego_peligro):
    ///   · Dos voces (para los fundidos cruzados), 2D, en bucle, cada una con su paso bajo (general, niebla, ánimo, día), su
    ///     eco (ánimo bajo) y su tono (inestable el sábado).
    ///   · Suena siempre, muy de fondo. Baja a casi nada en los diálogos, desaparece bajo la radio, la tele, las vistas y las
    ///     canciones del mundo, baja mucho en el hueco del director de silencio y 3 dB medio segundo con un inquietante.
    ///   · Los momentos contados (cierre de la demo, final_bueno / final_malo, créditos) los piden PedirCierreDemo, PedirFinal y PedirCreditos:
    ///     suenan en un objeto propio que sobrevive al cambio de escena, y mientras tanto la música de juego calla.
    /// Si no hay ninguna de las tres pistas de juego, no hace nada (ni avisa más de una vez). Nunca lanza excepción.
    /// </summary>
    public class DirectorMusica : MonoBehaviour
    {
        public const string Recurso = "Sonido/musica";

        public static DirectorMusica Instancia { get; private set; }

        [Tooltip("Escribe en la consola cada cambio de tema.")]
        public bool registrarEnConsola = true;

        // ================================================================== arranque y datos

        /// <summary>Lo llama DirectorSilencio al prepararse: pone el director de música en el mismo objeto (y la música del mundo).</summary>
        public static DirectorMusica Asegurar(GameObject anfitrion)
        {
            try
            {
                MusicaMundo.Asegurar();
                if (anfitrion == null) return Instancia;
                var d = anfitrion.GetComponent<DirectorMusica>();
                if (d == null) d = anfitrion.AddComponent<DirectorMusica>();
                return d;
            }
            catch (System.Exception x) { Debug.LogWarning("[Música] No se pudo crear el director: " + x.Message); return null; }
        }

        /// <summary>Los datos de musica.json (o los de por defecto). Se leen una vez por sesión.</summary>
        public static ConfigMusica Datos
        {
            get
            {
                if (datosLeidos) return datos;
                datosLeidos = true;
                try
                {
                    var ta = Resources.Load<TextAsset>(Recurso);
                    if (ta != null) datos = JsonUtility.FromJson<ConfigMusica>(ta.text);
                    if (datos == null)
                    {
                        Debug.LogWarning("[Música] Falta Resources/" + Recurso + ".json: se usan los valores por defecto (sin temas).");
                        datos = new ConfigMusica();
                    }
                    foreach (string e in datos.Validar()) Debug.LogWarning("[Música] musica.json: " + e);
                }
                catch (System.Exception x)
                {
                    Debug.LogWarning("[Música] No se pudo leer musica.json (" + x.Message + "): valores por defecto.");
                    datos = new ConfigMusica();
                }
                return datos;
            }
        }

        static ConfigMusica datos;
        static bool datosLeidos;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        /// <summary>Un clip de la carpeta de música, o de cualquier ruta de Resources si lleva «/» (null si no existe; se recuerda).</summary>
        public static AudioClip Clip(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            string ruta = id.Contains("/") ? id : Datos.carpeta + id;
            AudioClip c;
            if (clips.TryGetValue(ruta, out c)) return c;
            try { c = Resources.Load<AudioClip>(ruta); } catch (System.Exception) { c = null; }
            clips[ruta] = c;
            return c;
        }

        /// <summary>El día de partida (0 = prólogo o sin motor; 1 jueves, 2 viernes, 3 sábado…).</summary>
        public static int DiaDePartida()
        {
            if (ServicioPartida.Estado == null) return 0;
            int d = 0;
            for (int k = 1; k <= 12; k++) { if (ServicioPartida.Cumple("dia>=" + k)) d = k; else break; }
            return d;
        }

        // ================================================================== momentos contados

        static AudioSource contada;
        static string contadaId;
        static float contadaNivel, contadaObjetivo, contadaVel, contadaBase;
        static bool contadaCruzaEscenas;

        /// <summary>¿Suena ahora un momento contado (cierre, final, créditos)?</summary>
        public static bool HayContada { get { return contada != null && contadaId != null; } }
        public static string ContadaActual { get { return contadaId; } }

        static bool enCierre;

        /// <summary>
        /// El cierre de la demo: la primera de «cierrePistas» que exista (cierre_demo si algún día la hay; si no, la del menú,
        /// Audio/Menu/musica_menu), bajo la tarjeta y la voz de Varela (se aparta bajo la voz) y sube con «Continuará».
        /// Llamarlo al empezar el cierre y otra vez en «Continuará» (la segunda vez solo sube). false si no existe ninguna:
        /// entonces sigue lo de antes (la pista de la torre del hilo de sonido).
        /// </summary>
        public static bool PedirCierreDemo(bool continuara = false)
        {
            var k = Datos;
            float vol = continuara ? k.cierreVolumen : k.cierreVolumenTarjeta;
            if (enCierre && HayContada) { SubirContada(vol, 3f); return true; }
            string pista = Primera(k.cierrePistas);
            if (pista == null) return false;
            enCierre = PedirMomento(pista, vol, k.contadosFundido, false);
            return enCierre;
        }

        /// <summary>
        /// Un final: «final_bueno» o «final_malo» (o «bueno» / «malo»). Qué final lleva cuál está en los datos
        /// (Resources/Finales/finales.json → musica de cada desenlace; CatalogoFinales.MusicaDe da la del final elegido).
        /// null o vacío = sin música (la perdición). false si no hay archivo.
        /// </summary>
        public static bool PedirFinal(string pista)
        {
            if (string.IsNullOrEmpty(pista)) return false;
            if (!pista.StartsWith("final_") && !pista.Contains("/")) pista = "final_" + pista;
            return PedirMomento(pista, Datos.finalVolumen, Datos.contadosFundido, true);
        }

        /// <summary>Los créditos: la primera de «creditosPistas» que exista. Siguen aunque se cambie de escena. false si no hay ninguna.</summary>
        public static bool PedirCreditos()
        {
            string pista = Primera(Datos.creditosPistas);
            return pista != null && PedirMomento(pista, Datos.creditosVolumen, Datos.contadosFundido, true);
        }

        static string Primera(List<string> pistas)
        {
            if (pistas != null) foreach (string p in pistas) if (Clip(p) != null) return p;
            return null;
        }

        /// <summary>
        /// Cualquier pista contada de Audio/Musica/ por su id, una vez (sin bucle), a un volumen, con fundido de entrada.
        /// cruzaEscenas = sigue al cargar otra escena (si no, se apaga en 2 s al cambiar). false si no existe el archivo.
        /// </summary>
        public static bool PedirMomento(string id, float volumen, float fundido, bool cruzaEscenas)
        {
            try
            {
                var c = Clip(id);
                if (c == null) { Debug.Log("[Música] No hay «" + id + "» en Resources/" + Datos.carpeta + ": el momento sigue sin esa pista."); return false; }
                PrepararContada();
                Mezcla.Soltar(contada, Mezcla.Musica);     // Hilo mezcla: si sonaba otro momento contado, se funde
                contada.clip = c;
                contada.loop = false;
                contada.volume = 0f;
                contada.Play();
                contadaId = id;
                enCierre = false;
                contadaNivel = 0f;
                contadaBase = Mathf.Clamp01(volumen);
                contadaObjetivo = 1f;
                contadaVel = 1f / Mathf.Max(0.1f, fundido);
                contadaCruzaEscenas = cruzaEscenas;
                Debug.Log("[Música] Momento contado: " + id + ".");
                return true;
            }
            catch (System.Exception x) { Debug.LogWarning("[Música] Al pedir «" + id + "»: " + x.Message); return false; }
        }

        /// <summary>Lleva la pista contada a otro volumen.</summary>
        public static void SubirContada(float volumen, float segundos)
        {
            if (!HayContada) return;
            float nivelAbs = contadaNivel * contadaBase;
            contadaBase = Mathf.Clamp01(volumen);
            contadaNivel = contadaBase > 0f ? Mathf.Clamp01(nivelAbs / contadaBase) : 0f;
            contadaObjetivo = 1f;
            contadaVel = 1f / Mathf.Max(0.1f, segundos);
        }

        /// <summary>Apaga la pista contada con fundido.</summary>
        public static void PararContada(float segundos = 3f)
        {
            if (!HayContada) return;
            contadaObjetivo = 0f;
            contadaVel = 1f / Mathf.Max(0.1f, segundos);
        }

        static void PrepararContada()
        {
            if (contada != null) return;
            var go = new GameObject("MÚSICA CONTADA");
            DontDestroyOnLoad(go);
            contada = go.AddComponent<AudioSource>();
            contada.playOnAwake = false;
            contada.spatialBlend = 0f;
            contada.bypassReverbZones = true;
            contada.reverbZoneMix = 0f;
            contada.priority = 20;
            go.AddComponent<LatidoContada>();
            SceneManager.sceneLoaded += AlCargarEscena;
        }

        static void AlCargarEscena(Scene s, LoadSceneMode m)
        {
            if (HayContada && !contadaCruzaEscenas) PararContada(2f);
        }

        /// <summary>Lleva el volumen de la pista contada (vive en su objeto, que no se destruye al cambiar de escena).</summary>
        class LatidoContada : MonoBehaviour
        {
            void Update()
            {
                try
                {
                    if (contada == null || contadaId == null) return;
                    contadaNivel = Mathf.MoveTowards(contadaNivel, contadaObjetivo, contadaVel * Time.unscaledDeltaTime);
                    // Bajo la voz de la radio del cierre (Varela), la pista se aparta.
                    float voz = 1f;
                    var s = SonidoInquietante.Instancia != null ? SonidoInquietante.Instancia.Bosque : null;
                    if (s != null && s.NivelEmisor("cierre_voz", Oyente()) > 0.01f) voz = Datos.cierreBajoVoz;
                    contada.volume = Mathf.Clamp01(contadaNivel * contadaBase * voz * Mathf.Clamp01(BosqueSonido.VolumenMusica));
                    if ((contadaNivel <= 0.0001f && contadaObjetivo <= 0f) || !contada.isPlaying)
                    {
                        contada.Stop();
                        contadaId = null;
                    }
                }
                catch (System.Exception) { }
            }
        }

        static Vector3 Oyente()
        {
            var cam = Camera.main;
            if (cam != null) return cam.transform.position;
            var l = UnityEngine.Object.FindAnyObjectByType<AudioListener>();
            return l != null ? l.transform.position : Vector3.zero;
        }

        // ================================================================== estado

        NucleoMusica nucleo;
        readonly ContextoMusica ctx = new ContextoMusica();
        readonly AudioSource[] fuentes = new AudioSource[2];
        readonly AudioLowPassFilter[] filtros = new AudioLowPassFilter[2];
        readonly AudioReverbFilter[] ecos = new AudioReverbFilter[2];
        bool listo, sinMusica;
        float tContexto, tBuscar;
        double ultimoInquietante = double.NegativeInfinity;
        BosqueJuego juego;
        // Los cazadores se buscan por nombre de tipo: así este archivo no depende de Infectados (ni de Muerte) y compila en
        // todas las comprobaciones sin Unity.
        const string TipoCazador = "TheFog.Infectados.CazadorInfectado";
        readonly List<MonoBehaviour> cazadores = new List<MonoBehaviour>();
        float tCazadores;
        static System.Reflection.PropertyInfo muerteActiva;
        static bool muerteBuscada;
        readonly List<DialogoReproductor> dialogos = new List<DialogoReproductor>();
        static bool avisadoSinMusica;

        void Awake()
        {
            if (Instancia != null && Instancia != this) { var viejo = Instancia; Instancia = null; Destroy(viejo); }
            Instancia = this;
            try
            {
                var k = Datos;
                nucleo = new NucleoMusica(k, System.Environment.TickCount, Duracion);
                if (!nucleo.HayMusica)
                {
                    sinMusica = true;
                    if (!avisadoSinMusica) { avisadoSinMusica = true; Debug.Log("[Música] No hay pistas de juego en Resources/" + k.carpeta + " (juego_dia, juego_noche, juego_peligro): la música de juego calla."); }
                    return;
                }
                nucleo.AlRegistrar = r => { if (registrarEnConsola && (r.que == "entra" || r.que == "cambia")) Debug.Log("[Música] " + r); };
                Preparar();
                Debug.Log("[Música] Pistas de juego con archivo: " + string.Join(", ", new List<string>(nucleo.TemasConArchivo).ToArray()) + ".");
            }
            catch (System.Exception x) { Fallo("Awake", x); nucleo = null; }
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; }

        static float Duracion(string id)
        {
            var c = Clip(id);
            return c != null ? Mathf.Max(0.01f, c.length) : 0f;
        }

        void Preparar()
        {
            for (int v = 0; v < 2; v++)
            {
                var go = new GameObject("Música " + (v == 0 ? "A" : "B"));
                go.transform.SetParent(transform, false);
                var f = go.AddComponent<AudioSource>();
                f.playOnAwake = false;
                f.loop = true;
                f.spatialBlend = 0f;
                f.dopplerLevel = 0f;
                f.reverbZoneMix = 0f;
                f.bypassReverbZones = true;            // la sala de la cabaña no moja la música
                f.priority = 40;
                f.volume = 0f;
                fuentes[v] = f;
                var lp = go.AddComponent<AudioLowPassFilter>();
                lp.cutoffFrequency = Datos.corteGeneral;
                lp.lowpassResonanceQ = 1f;
                filtros[v] = lp;
                var e = go.AddComponent<AudioReverbFilter>();
                e.reverbPreset = AudioReverbPreset.User;
                e.dryLevel = 0f;
                e.room = -10000f;
                e.reverbLevel = -10000f;
                e.decayTime = 3.5f;
                ecos[v] = e;
            }
            listo = true;
        }

        // ================================================================== cada fotograma

        void Update()
        {
            if (nucleo == null || sinMusica || !listo) return;
            try
            {
                if (Time.unscaledTime >= tBuscar) { tBuscar = Time.unscaledTime + 1f; Buscar(); }
                if (Time.unscaledTime >= tContexto) { tContexto = Time.unscaledTime + 0.25f; LeerContexto(); }
                LeerRapido();
                nucleo.Actualizar(Time.unscaledTime, ctx);
                ctx.inquietante = false;
                foreach (var o in nucleo.Ordenes) Arrancar(o);
                Aplicar();
            }
            catch (System.Exception x) { Fallo("Update", x); }
        }

        void Buscar()
        {
            if (juego == null) juego = UnityEngine.Object.FindAnyObjectByType<BosqueJuego>();
            if (Time.unscaledTime >= tCazadores)
            {
                tCazadores = Time.unscaledTime + 2f;
                cazadores.Clear();
                foreach (var m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                    if (m != null && m.GetType().FullName == TipoCazador) cazadores.Add(m);
            }
            dialogos.Clear();
            dialogos.AddRange(UnityEngine.Object.FindObjectsByType<DialogoReproductor>(FindObjectsSortMode.None));
        }

        /// <summary>Lo que cambia despacio: la hora, el sitio, el día, la niebla, el ánimo, el visitante y el cazador.</summary>
        void LeerContexto()
        {
            var capa = SonidoInquietante.Instancia;
            bool enValdara = EstanciaValdara.Instancia != null || SceneManager.GetActiveScene().name == "Valdara";
            ctx.prologo = !enValdara && juego != null && !juego.EnDias;
            ctx.lugar = enValdara ? "pueblo" : "cabana";
            ctx.dia = DiaDePartida();
            ctx.animo = -1;
            ctx.fase = "tarde";
            if (ctx.prologo || ServicioPartida.Estado == null)
            {
                var b = capa != null ? capa.Bosque : null;
                var m = b != null ? b.MomentoActual : BosqueSonido.Momento.Tarde;
                ctx.fase = m == BosqueSonido.Momento.Madrugada ? "madrugada" : m == BosqueSonido.Momento.Silencio ? "noche" : "tarde";
            }
            else
            {
                if (ServicioPartida.Cumple("fase:manana")) ctx.fase = "manana";
                else if (ServicioPartida.Cumple("fase:dia")) ctx.fase = "dia";
                else if (ServicioPartida.Cumple("fase:noche")) ctx.fase = "noche";
                else if (ServicioPartida.Cumple("fase:madrugada")) ctx.fase = "madrugada";
                for (int k = 0; k <= 10; k++) if (ServicioPartida.Cumple("medida:animo<=" + k)) { ctx.animo = k; break; }
            }
            if (enValdara)
            {
                var est = EstanciaValdara.Instancia;
                var dv = est != null ? est.Dia : null;
                ctx.fase = dv == null ? "dia" : dv.EsDeNoche ? "noche" : dv.CampanaSonada ? "tarde" : "dia";
            }
            float n = capa != null ? capa.Niebla : 0f;
            ctx.niebla = Mathf.Clamp(Mathf.FloorToInt(n * 5f + 0.01f), 0, 5);
            var motor = ArranquePartida.Motor;
            ctx.visitante = motor != null && motor.VisitanteActual != null;

            // El cazador más cerca y el peligro.
            Vector3 o = Oyente();
            float d = float.PositiveInfinity;
            foreach (var c in cazadores)
                if (c != null && c.isActiveAndEnabled) d = Mathf.Min(d, Vector3.Distance(c.transform.position, o));
            ctx.cazadorDistancia = d;
            float pc = float.IsInfinity(d) ? 0f : Mathf.Clamp01(1f - d / Mathf.Max(1f, Datos.cazaDistancia));
            ctx.peligro = Mathf.Max(pc, ctx.visitante ? 0.4f : 0f);
        }

        /// <summary>Lo que cambia de un fotograma a otro: diálogo, mundo, hueco, inquietante, negro.</summary>
        void LeerRapido()
        {
            var k = Datos;
            bool conversacion = juego != null && juego.Conversando;
            bool abuelo = false;
            foreach (var r in dialogos)
            {
                if (r == null || !r.Activo) continue;
                conversacion = true;
                string img = r.ImagenActual;
                if (!string.IsNullOrEmpty(img) && !string.IsNullOrEmpty(k.abueloImagen) && img.StartsWith(k.abueloImagen)) abuelo = true;
            }
            ctx.conversacion = conversacion;
            ctx.abuelo = abuelo || (ctx.abuelo && conversacion);      // la casa sigue mientras dura la conversación

            bool mundo = VistaFog.Abierta || MusicaMundo.Suena || ViajeFurgoneta.EnCurso;
            var s = SonidoInquietante.Instancia != null ? SonidoInquietante.Instancia.Bosque : null;
            if (!mundo && s != null && k.emisoresMundo != null)
            {
                Vector3 o = Oyente();
                foreach (string id in k.emisoresMundo) if (s.NivelEmisor(id, o) > 0.02f) { mundo = true; break; }
            }
            ctx.mundo = mundo;

            var ns = Silencio.Nucleo;
            ctx.hueco = ns != null && ns.EnHueco(Time.time);
            if (ns != null && ns.UltimoInquietante > ultimoInquietante + 0.01)
            {
                if (!double.IsNegativeInfinity(ultimoInquietante) || Time.time - ns.UltimoInquietante < 1.0) ctx.inquietante = true;
                ultimoInquietante = ns.UltimoInquietante;
            }
            ctx.apagado = HayContada || ViajeFurgoneta.EnCurso || MuerteEnPantalla()
                          || EnCierre();
        }

        static System.Reflection.PropertyInfo propCierre;
        /// <summary>¿Está el cierre de la demo? (BosqueJuego.EnCierreDeLaDemo, del hilo menú: por reflexión, para compilar sin Menu)</summary>
        bool EnCierre()
        {
            if (juego == null) return false;
            if (propCierre == null) propCierre = juego.GetType().GetProperty("EnCierreDeLaDemo");
            if (propCierre == null) return false;
            try { return (bool)propCierre.GetValue(juego, null); } catch (System.Exception) { return false; }
        }

        /// <summary>¿Está la pantalla de muerte? (PantallaMuerte.Activa, leída por reflexión: la perdición no lleva música)</summary>
        static bool MuerteEnPantalla()
        {
            if (!muerteBuscada)
            {
                muerteBuscada = true;
                foreach (var a in System.AppDomain.CurrentDomain.GetAssemblies())
                {
                    var t = a.GetType("TheFog.Muerte.PantallaMuerte");
                    if (t != null) { muerteActiva = t.GetProperty("Activa"); break; }
                }
            }
            if (muerteActiva == null) return false;
            try { return (bool)muerteActiva.GetValue(null, null); } catch (System.Exception) { return false; }
        }

        // ================================================================== hacer sonar

        void Arrancar(OrdenMusica o)
        {
            var f = fuentes[o.voz];
            Mezcla.Soltar(f, Mezcla.Musica);     // Hilo mezcla: el tema anterior de esta voz se funde
            f.volume = 0f;
            f.pitch = 1f;
            var c = Clip(o.tema);
            f.clip = c;
            if (c == null) return;
            float desde = c.length > 0.1f ? o.desde % c.length : 0f;
            f.time = Mathf.Clamp(desde, 0f, Mathf.Max(0f, c.length - 0.05f));
            f.Play();
        }

        void Aplicar()
        {
            float vm = Mathf.Clamp01(BosqueSonido.VolumenMusica);
            for (int v = 0; v < 2; v++)
            {
                var voz = nucleo.Voces[v];
                var f = fuentes[v];
                if (f == null) continue;
                if (voz.tema == null) { if (f.isPlaying) Mezcla.Soltar(f, Mezcla.Bucle); f.volume = 0f; continue; }   // Hilo mezcla
                f.volume = Mathf.Clamp01(voz.volumen * vm);
                f.pitch = Mathf.Clamp(voz.tono, 0.8f, 1.2f);
                filtros[v].cutoffFrequency = Mathf.Clamp(voz.corte, 100f, 22000f);
                var e = ecos[v];
                if (e != null)
                {
                    // Eco del ánimo bajo: de nada (−10000 mB) a bastante (−600 mB).
                    float eco = Mathf.Clamp01(voz.eco);
                    e.reverbLevel = eco <= 0.01f ? -10000f : Mathf.Lerp(-2500f, -600f, eco);
                    e.room = eco <= 0.01f ? -10000f : Mathf.Lerp(-2000f, -400f, eco);
                }
            }
        }

        // ================================================================== pruebas en el editor

        [ContextMenu("Probar: hueco antes (3 s)")]
        void ProbarHueco() { Silencio.HuecoAntes(3f, "prueba música"); }

        [ContextMenu("Probar: cierre de la demo")]
        void ProbarCierre() { PedirCierreDemo(true); }

        [ContextMenu("Probar: créditos")]
        void ProbarCreditos() { PedirCreditos(); }

        [ContextMenu("Probar: parar la pista contada")]
        void ProbarParar() { PararContada(2f); }

        readonly HashSet<string> avisados = new HashSet<string>();
        void Fallo(string sitio, System.Exception x)
        {
            if (avisados.Add(sitio))
                Debug.LogWarning("[Música] Algo ha salido mal en " + sitio + " (" + (x != null ? x.Message : "?") + "). La música de juego sigue como pueda.");
        }
    }
}
