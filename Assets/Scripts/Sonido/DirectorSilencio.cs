using System.Collections.Generic;
using UnityEngine;
using TheFog.Entorno;
using TheFog.Partida;

namespace TheFog.Sonido
{
    /// <summary>
    /// Hilo sonido y silencio: el director de silencio (SONIDO_Y_SILENCIO.md). Uno por escena de juego, al lado de
    /// SonidoInquietante (lo crea ella al prepararse). La lógica (qué y cuándo) es NucleoSilencio; aquí se lee el momento del
    /// juego y se hace sonar en el mundo lo que el núcleo decide:
    ///   · Base casi muda: los lechos y los bucles de siempre pasan por sus factores (FactorLecho, FactorEmisor, FactorBucle).
    ///   · Un inquietante cada 90–180 s como mucho, pequeño, cercano y con fuente (Resources/Sonido/silencio.json).
    ///   · El hueco antes (Silencio.HuecoAntes), que lo llaman la puerta, la mirilla, los infectados y los negros.
    ///   · La respiración de Daniel, que sube con el miedo.
    ///   · La música calla en el juego (Silencio.MusicaPermitida); solo el cierre de la demo la abre (MusicaCierre).
    /// Todo ajustable en el JSON. Nunca lanza excepción: si algo falla, avisa una vez y el juego sigue como antes.
    /// </summary>
    public class DirectorSilencio : MonoBehaviour
    {
        public const string Recurso = "Sonido/silencio";

        public static DirectorSilencio Instancia { get; private set; }

        [Tooltip("Escribe en la consola cada cosa que decide el director (suena, hueco, salta).")]
        public bool registrarEnConsola = true;

        // ================================================================== arranque

        /// <summary>Lo llama SonidoInquietante al prepararse. Devuelve el director de la escena (nunca null).</summary>
        public static DirectorSilencio Asegurar(SonidoInquietante capa)
        {
            if (Instancia != null && Instancia.capa == capa) return Instancia;
            if (capa == null) return Instancia;
            var d = capa.GetComponent<DirectorSilencio>();
            if (d == null) d = capa.gameObject.AddComponent<DirectorSilencio>();
            d.capa = capa;
            return d;
        }

        /// <summary>Los datos del JSON (o los de por defecto si falta). Se leen una vez por sesión.</summary>
        public static ConfigSilencio Datos
        {
            get
            {
                if (datosLeidos) return datos;
                datosLeidos = true;
                try
                {
                    var ta = Resources.Load<TextAsset>(Recurso);
                    if (ta != null) datos = JsonUtility.FromJson<ConfigSilencio>(ta.text);
                    if (datos == null)
                    {
                        Debug.LogWarning("[Silencio] Falta Resources/" + Recurso + ".json: se usan los valores por defecto (sin catálogo de inquietantes).");
                        datos = new ConfigSilencio();
                    }
                    foreach (string e in datos.Validar()) Debug.LogWarning("[Silencio] silencio.json: " + e);
                }
                catch (System.Exception x)
                {
                    Debug.LogWarning("[Silencio] No se pudo leer silencio.json (" + x.Message + "): valores por defecto.");
                    datos = new ConfigSilencio();
                }
                return datos;
            }
        }

        static ConfigSilencio datos;
        static bool datosLeidos;

        /// <summary>
        /// El cierre de la demo: la única música del juego (además del menú). Abre el permiso y pone la pista de la torre baja.
        /// La llama el cierre (CierreDemoBosque) justo antes de «Continuará», y la tarjeta final de siempre si no hay cierre.
        /// </summary>
        public static void MusicaCierre(BosqueSonido sonido)
        {
            try
            {
                Silencio.PermitirMusica(true);
                if (DirectorMusica.PedirCierreDemo(true)) return;     // Hilo música: «cierre_demo» sustituye a la pista de la torre si existe
                if (sonido != null) sonido.Musica(BosqueSonido.Pista.Torre, Datos.cierreVolumen, 5f);
            }
            catch (System.Exception x) { Debug.LogWarning("[Silencio] Música del cierre: " + x.Message); }
        }

        // ================================================================== estado

        SonidoInquietante capa;
        NucleoSilencio nucleo;
        readonly ContextoSilencio ctx = new ContextoSilencio();
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly HashSet<string> avisados = new HashSet<string>();
        AudioSource respiracion;
        float volRespiracion, tContexto, tBuscar;
        BosqueJuego juego;
        Transform casa;

        /// <summary>Lugar de la puerta por fuera, en coordenadas de «CASA DE DANIEL» (las de DirectorCazadores).</summary>
        static readonly Vector3 LocalFueraPuerta = new Vector3(2.6f, 0.45f, 0.06f);

        void Awake()
        {
            // Uno por escena: el último que llega manda (la capa del jugador sustituye a una capa suelta).
            if (Instancia != null && Instancia != this) { var viejo = Instancia; Instancia = null; viejo.nucleo = null; Destroy(viejo); }
            Instancia = this;
            Silencio.PermitirMusica(false);           // en el juego no hay música; el cierre la abre
            try
            {
                var cfg = Datos;
                Depurar(cfg);
                nucleo = new NucleoSilencio(cfg, System.Environment.TickCount);
                nucleo.AlRegistrar = r =>
                {
                    if (!registrarEnConsola || r.que == "niega") return;
                    Debug.Log("[Silencio] " + r);
                };
                Silencio.Instalar(nucleo, () => Time.time);
                DirectorMusica.Asegurar(gameObject);     // Hilo música: el director de música vive al lado del de silencio
            }
            catch (System.Exception x) { Fallo("Awake", x); nucleo = null; }
        }

        void OnDestroy()
        {
            if (Instancia != this) return;
            Instancia = null;
            if (Silencio.Nucleo == nucleo) Silencio.Instalar(null, null);
        }

        /// <summary>Quita del catálogo los clips que no existen (y las entradas que se quedan sin ninguno), avisando una vez.</summary>
        void Depurar(ConfigSilencio cfg)
        {
            if (cfg.inquietantes == null) return;
            for (int i = cfg.inquietantes.Count - 1; i >= 0; i--)
            {
                var e = cfg.inquietantes[i];
                if (e == null || e.clips == null) { cfg.inquietantes.RemoveAt(i); continue; }
                for (int k = e.clips.Count - 1; k >= 0; k--)
                    if (Clip(e.clips[k]) == null) e.clips.RemoveAt(k);
                if (e.clips.Count == 0)
                {
                    Debug.LogWarning("[Silencio] «" + e.id + "» no tiene ningún clip que exista: no sonará.");
                    cfg.inquietantes.RemoveAt(i);
                }
            }
        }

        AudioClip Clip(string ruta)
        {
            if (string.IsNullOrEmpty(ruta)) return null;
            AudioClip c;
            if (clips.TryGetValue(ruta, out c)) return c;
            try { c = Resources.Load<AudioClip>(ruta); } catch (System.Exception) { c = null; }
            if (c == null && avisados.Add(ruta)) Debug.LogWarning("[Silencio] Falta el sonido Resources/" + ruta + ".");
            clips[ruta] = c;
            return c;
        }

        // ================================================================== cada fotograma

        void Update()
        {
            if (nucleo == null) return;
            try
            {
                if (capa == null) { capa = GetComponent<SonidoInquietante>(); if (capa == null) capa = SonidoInquietante.Instancia; }
                if (Time.time >= tBuscar) { tBuscar = Time.time + 5f; Buscar(); }
                if (Time.time >= tContexto) { tContexto = Time.time + 0.5f; LeerContexto(); }
                // El negro se mira cada fotograma: TransicionNegro calla el oyente entero mientras dura.
                ctx.enNegro = AudioListener.pause || AudioListener.volume < 0.02f;
                nucleo.Actualizar(Time.time, ctx);
                var e = nucleo.Turno(Time.time);
                if (e != null) Tocar(e);
                Respirar();
            }
            catch (System.Exception x) { Fallo("Update", x); }
        }

        void Buscar()
        {
            if (juego == null) juego = UnityEngine.Object.FindAnyObjectByType<BosqueJuego>();
            if (casa == null) { var c = GameObject.Find("CASA DE DANIEL"); if (c != null) casa = c.transform; }
        }

        /// <summary>La hora, el sitio, la niebla, el día y el ánimo, de donde se puedan saber.</summary>
        void LeerContexto()
        {
            bool prologo = juego != null && !juego.EnDias;
            if (ServicioPartida.Estado != null && !prologo)
            {
                ctx.momento = "tarde";
                if (ServicioPartida.Cumple("fase:manana") || ServicioPartida.Cumple("fase:dia")) ctx.momento = "dia";
                else if (ServicioPartida.Cumple("fase:noche")) ctx.momento = "noche";
                else if (ServicioPartida.Cumple("fase:madrugada")) ctx.momento = "madrugada";
                int d = 0;
                for (int k = 1; k <= 12; k++) { if (ServicioPartida.Cumple("dia>=" + k)) d = k; else break; }
                ctx.dia = d;
                ctx.animo = -1;
                for (int k = 0; k <= 10; k++) if (ServicioPartida.Cumple("medida:animo<=" + k)) { ctx.animo = k; break; }
            }
            else
            {
                // El prólogo (la noche del 11) o una escena sin motor: la hora la marca el lecho de BosqueSonido.
                var b = capa != null ? capa.Bosque : null;
                var m = b != null ? b.MomentoActual : BosqueSonido.Momento.Tarde;
                ctx.momento = m == BosqueSonido.Momento.Madrugada ? "madrugada" : m == BosqueSonido.Momento.Silencio ? "noche" : "tarde";
                ctx.dia = 0;
                ctx.animo = -1;
            }
            float n = capa != null ? capa.Niebla : 0f;
            ctx.niebla = Mathf.Clamp(Mathf.FloorToInt(n * 5f + 0.01f), 0, 5);
            var esp = capa != null ? capa.Espacio : EspacioAcustico.ExteriorDespejado;
            switch (esp)
            {
                case EspacioAcustico.Cuartel: ctx.lugar = "interior"; break;
                case EspacioAcustico.CabinaTorre:
                case EspacioAcustico.EscaleraTorre: ctx.lugar = "torre"; break;
                case EspacioAcustico.CallesValdara: ctx.lugar = "pueblo"; break;
                default: ctx.lugar = "exterior"; break;
            }
        }

        // ================================================================== hacer sonar un inquietante

        void Tocar(EntradaInquietante e)
        {
            if (capa == null || e.clips == null || e.clips.Count == 0) return;
            int veces = e.vecesMin + (int)(nucleo.Azar() * (Mathf.Max(e.vecesMin, e.vecesMax) - e.vecesMin + 1));
            veces = Mathf.Clamp(veces, 1, 6);
            Vector3 p = Donde(e);
            Vector3 paso = Horizontal(0.55f);
            float demora = 0f, vol = e.volumen.En(nucleo.Azar());
            for (int i = 0; i < veces; i++)
            {
                var c = Clip(e.clips[(int)(nucleo.Azar() * e.clips.Count) % e.clips.Count]);
                float v = Mathf.Clamp01(vol * (i == 0 ? 1f : 0.85f + 0.2f * (float)nucleo.Azar()) * Mathf.Clamp01(BosqueSonido.VolumenEfectos));
                capa.Tocar3D(c, p + paso * i, v, e.tono.En(nucleo.Azar()), e.alcance, demora, e.sala);
                demora += e.cada.En(nucleo.Azar());
            }
        }

        Vector3 Donde(EntradaInquietante e)
        {
            Vector3 pies = capa.Pies();
            float d = e.distancia.En(nucleo.Azar()), h = e.altura.En(nucleo.Azar());
            switch (e.donde)
            {
                case "detras":
                {
                    var o = capa.Oyente();
                    Vector3 atras = o != null ? -o.forward : Vector3.back;
                    atras.y = 0f;
                    if (atras.sqrMagnitude < 0.01f) atras = Vector3.back;
                    atras.Normalize();
                    Vector3 lado = Vector3.Cross(Vector3.up, atras) * ((float)nucleo.Azar() - 0.5f) * 0.6f;
                    return pies + atras * d + lado + Vector3.up * h;
                }
                case "porche":
                    if (casa != null)
                        return casa.TransformPoint(LocalFueraPuerta + new Vector3(d * 0.4f, h - LocalFueraPuerta.y, ((float)nucleo.Azar() - 0.5f) * d * 1.6f));
                    return pies + Horizontal(3.5f) + Vector3.up * h;
                default:                               // pared, fuera_pared, techo, lejos, cerca
                    return pies + Horizontal(d) + Vector3.up * h;
            }
        }

        Vector3 Horizontal(float distancia)
        {
            float a = (float)(nucleo.Azar() * Mathf.PI * 2.0);
            return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * distancia;
        }

        // ================================================================== la respiración de Daniel

        void Respirar()
        {
            var cfg = nucleo.Config;
            float objetivo = nucleo.VolumenRespiracion(Time.time);
            if (objetivo <= 0f && respiracion == null) return;
            if (respiracion == null)
            {
                var c = Clip(cfg.respiracionClip);
                if (c == null) return;
                var go = new GameObject("Respiración de Daniel");
                go.transform.SetParent(transform, false);
                respiracion = go.AddComponent<AudioSource>();
                respiracion.playOnAwake = false;
                respiracion.loop = true;
                respiracion.spatialBlend = 0f;
                respiracion.dopplerLevel = 0f;
                respiracion.reverbZoneMix = 0.3f;     // pegada al cuerpo: poca sala
                respiracion.clip = c;
                respiracion.volume = 0f;
                respiracion.timeSamples = c.samples > 1 ? Random.Range(0, c.samples - 1) : 0;
            }
            float vel = objetivo > volRespiracion ? cfg.respiracionMax / Mathf.Max(0.1f, cfg.respiracionSubida)
                                                  : cfg.respiracionMax / Mathf.Max(0.1f, cfg.respiracionBajada);
            volRespiracion = Mathf.MoveTowards(volRespiracion, objetivo, vel * Time.deltaTime);
            respiracion.volume = volRespiracion * Mathf.Clamp01(BosqueSonido.VolumenEfectos);
            if (volRespiracion > 0.0005f) { if (!respiracion.isPlaying) respiracion.Play(); }
            else if (respiracion.isPlaying) respiracion.Pause();
        }

        // ================================================================== pruebas en el editor

        [ContextMenu("Probar: hueco antes (3 s)")]
        void ProbarHueco() { Silencio.HuecoAntes(3f, "prueba"); }

        [ContextMenu("Probar: un inquietante ya (salta el presupuesto)")]
        void ProbarInquietante()
        {
            if (nucleo == null) return;
            var l = nucleo.Candidatos(Time.time);
            if (l.Count == 0) { Debug.Log("[Silencio] Nada encaja aquí ahora (" + ctx.momento + ", " + ctx.lugar + ", niebla " + ctx.niebla + ")."); return; }
            var e = l[(int)(nucleo.Azar() * l.Count) % l.Count];
            Debug.Log("[Silencio] Prueba: " + e.id + " [" + e.tipo + "]");
            Tocar(e);
        }

        [ContextMenu("Probar: miedo alto 10 s")]
        void ProbarMiedo() { Silencio.AvisarMiedo(1f); }

        void Fallo(string sitio, System.Exception x)
        {
            if (avisados.Add("fallo:" + sitio))
                Debug.LogWarning("[Silencio] Algo ha salido mal en " + sitio + " (" + (x != null ? x.Message : "?") + "). Se sigue sin el director.");
        }
    }
}
