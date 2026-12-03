using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheFog.Vistas
{
    /// <summary>
    /// Hilo vistas: el negro con sonido de todas las transiciones (VISTAS_E_INTERFAZ.md, apartado 1). Cada vez que Daniel
    /// cambia de sitio o pasa el tiempo, la pantalla se queda en negro y solo se oye lo que hace: la mano en el picaporte,
    /// la puerta que roza, los pasos, el cerrojo. Ni animación, ni texto, ni icono de carga.
    ///
    /// · Qué suena lo compone GuionNegro con Resources/Vistas/transiciones.json (variantes por noche, niebla y ánimo; una de
    ///   cada diez, por semilla, con algo que no encaja). Es el mismo modo de hacer que ViajeFurgoneta (hilo cabaña), que
    ///   sigue siendo el de la furgoneta: aquí van las transiciones cortas.
    /// · Dura lo que la acción (1,5 a 4 s). Si quien llama dice que aún no está listo (una escena cargando), el negro dura
    ///   más y se rellena con su respiración o con el sitio, nunca con silencio absoluto.
    /// · No se salta mientras carga. Después, sí, con cualquier tecla, salvo la primera vez de cada transición en la partida.
    /// · Mientras dura, lo demás calla (AudioListener.volume); sus fuentes lo ignoran.
    /// · Vive en un objeto propio que no se destruye al cambiar de escena (también sirve en Valdara).
    /// Nunca deja a nadie en negro: si algo falla, el negro se va y se llama a lo que estuviera esperando.
    /// </summary>
    public class TransicionNegro : MonoBehaviour
    {
        public const string Recurso = "Vistas/transiciones";

        static TransicionNegro instancia;
        static DatosTransiciones datos;
        static bool datosLeidos;
        static readonly Dictionary<string, int> vecesHoy = new Dictionary<string, int>();
        static readonly HashSet<string> vistasSesion = new HashSet<string>();

        public static bool EnCurso { get { return instancia != null && instancia.enCurso; } }
        /// <summary>Firma del último plan (para las pruebas y el registro).</summary>
        public static string UltimaFirma { get; private set; }

        public static DatosTransiciones Datos
        {
            get
            {
                if (datosLeidos) return datos;
                datosLeidos = true;
                try
                {
                    var ta = Resources.Load<TextAsset>(Recurso);
                    if (ta != null) datos = JsonUtility.FromJson<DatosTransiciones>(ta.text);
                    if (datos == null) Debug.LogWarning("[Vistas] Falta Resources/" + Recurso + ".json: las transiciones serán un negro corto y mudo.");
                    else foreach (string e in datos.Validar()) Debug.LogWarning("[Vistas] transiciones.json: " + e);
                }
                catch (Exception ex) { Debug.LogWarning("[Vistas] No se pudo leer transiciones.json: " + ex.Message); }
                return datos;
            }
        }

        /// <summary>¿Existe esa transición en los datos?</summary>
        public static bool Hay(string id) { return Datos != null && Datos.Buscar(id) != null; }

        /// <summary>
        /// Empieza una transición. enNegro se llama con la pantalla ya negra (mover a Daniel, cambiar la escena); alFinal,
        /// también en negro, justo antes de que vuelva la imagen. listo = ¿se puede volver ya? (null = sí). yaEnNegro = la
        /// pantalla ya está negra (el fundido de una fase): no hay fundido de entrada. extras = claves «contexto:» del momento.
        /// Devuelve false (y no hace nada, ni llama a nadie) si ya hay una en curso o no existe la transición.
        /// </summary>
        public static bool Empezar(string id, Action enNegro = null, Action alFinal = null, Func<bool> listo = null,
                                   bool yaEnNegro = false, params string[] extras)
        {
            if (EnCurso || !Hay(id)) return false;
            if (instancia == null)
            {
                var go = new GameObject("TRANSICIÓN EN NEGRO");
                DontDestroyOnLoad(go);
                instancia = go.AddComponent<TransicionNegro>();
            }
            var ctx = ContextoJuego.Ahora();
            if (extras != null) foreach (string x in extras) if (!string.IsNullOrEmpty(x)) ctx.claves.Add(x);
            string clave = ctx.dia + ":" + id;
            int vez;
            vecesHoy.TryGetValue(clave, out vez);
            vecesHoy[clave] = vez + 1;
            bool primera = !YaVista(id);
            if (primera) ctx.claves.Add("primera");
            var plan = GuionNegro.Componer(Datos, id, ctx, vez);
            UltimaFirma = plan.Firma();
            Debug.Log("[Vistas] Negro «" + id + "» (" + plan.variante + (plan.raro != null ? ", y algo que no encaja: " + plan.raro : "") + "): "
                      + plan.duracion.ToString("0.0") + " s.");
            instancia.StartCoroutine(instancia.Hacer(plan, primera, enNegro, alFinal, listo, yaEnNegro));
            MarcarVista(id);
            return true;
        }

        /// <summary>Para las corrutinas: empieza y espera a que acabe. Si no se pudo empezar, llama a enNegro y alFinal igual.</summary>
        public static IEnumerator Esperar(string id, Action enNegro = null, Action alFinal = null, Func<bool> listo = null,
                                          bool yaEnNegro = false, params string[] extras)
        {
            if (!Empezar(id, enNegro, alFinal, listo, yaEnNegro, extras))
            {
                Llamar(enNegro, id); Llamar(alFinal, id);
                yield break;
            }
            for (float t = 0f; EnCurso && t < 120f; t += Time.unscaledDeltaTime) yield return null;
        }

        /// <summary>
        /// Un diálogo pasa a una imagen: si los datos dicen que esa imagen es otro sitio (el sótano del abuelo), negro con su
        /// sonido. Solo la primera vez que entra esa imagen en el día (volver a ella dentro del diálogo no es bajar otra vez).
        /// </summary>
        public static void PorImagen(string imagen)
        {
            try
            {
                var d = Datos;
                string id = d != null ? d.PorImagen(imagen) : null;
                if (string.IsNullOrEmpty(id)) return;
                var ctx = ContextoJuego.Ahora();
                if (!imagenesHoy.Add(ctx.dia + ":" + imagen)) return;
                Empezar(id);
            }
            catch (Exception ex) { Debug.LogWarning("[Vistas] Transición por imagen «" + imagen + "»: " + ex.Message); }
        }

        static readonly HashSet<string> imagenesHoy = new HashSet<string>();

        static bool YaVista(string id)
        {
            var e = ContextoJuego.Estado;
            if (e != null) return e.Bandera("negro_" + id);
            return vistasSesion.Contains(id);
        }

        static void MarcarVista(string id)
        {
            vistasSesion.Add(id);
            var e = ContextoJuego.Estado;
            // Directo al conjunto de banderas: no es un efecto de la historia (no va al diario de la partida) pero viaja con el guardado.
            if (e != null) e.banderas.Add("negro_" + id);
        }

        static void Llamar(Action a, string id)
        {
            if (a == null) return;
            try { a(); } catch (Exception ex) { Debug.LogWarning("[Vistas] Transición «" + id + "»: " + ex); }
        }

        // ------------------------------------------------------------ Estado

        const int Voces = 10;
        bool enCurso;
        float negro;
        int latido;
        Action pendienteNegro, pendienteFinal;
        string idActual;
        float volumenOyente = 1f;

        class Voz { public AudioSource fuente; public GolpeNegro golpe; }
        readonly List<Voz> voces = new List<Voz>();
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly HashSet<string> avisados = new HashSet<string>();

        void Awake()
        {
            for (int i = 0; i < Voces; i++)
            {
                var go = new GameObject("Voz del negro " + i);
                go.transform.SetParent(transform, false);
                var f = go.AddComponent<AudioSource>();
                f.playOnAwake = false;
                f.spatialBlend = 0f;
                f.dopplerLevel = 0f;
                f.bypassReverbZones = true;
                f.ignoreListenerPause = true;
                f.ignoreListenerVolume = true;
                f.priority = 20;
                voces.Add(new Voz { fuente = f });
            }
        }

        void OnDestroy() { if (instancia == this) instancia = null; }

        IEnumerator Hacer(PlanNegro plan, bool primera, Action enNegro, Action alFinal, Func<bool> listo, bool yaEnNegro)
        {
            enCurso = true;
            idActual = plan.transicion;
            pendienteNegro = enNegro; pendienteFinal = alFinal;
            latido = Time.frameCount;
            var d = Datos;
            float maestro = Mathf.Clamp01(d != null && d.volumen > 0f ? d.volumen : 1f);
            volumenOyente = AudioListener.volume;
            maestro *= volumenOyente;

            // 1. A negro (lo demás se va callando a la vez).
            float fe = yaEnNegro ? 0f : Mathf.Max(0.05f, d != null ? d.fundidoEntrada : 0.35f);
            for (float k = 0f; k < fe; k += Time.unscaledDeltaTime)
            {
                negro = Mathf.Clamp01(k / fe);
                AudioListener.volume = volumenOyente * (1f - negro);
                latido = Time.frameCount;
                yield return null;
            }
            negro = 1f;
            AudioListener.volume = 0f;
            pendienteNegro = null;
            Llamar(enNegro, idActual);

            // 2. Lo que se oye. El reloj corre en tiempo real (la pausa del juego no lo para: es un negro, no una escena).
            var empezados = new HashSet<GolpeNegro>();
            float t = 0f;
            bool saltado = false, rellenando = false;
            float saltar = d != null ? d.saltarDesde : 1f;
            while (true)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                t += dt;
                bool cargado = listo == null || Seguro(listo);
                foreach (var g in plan.golpes)
                {
                    if (empezados.Contains(g) || t < g.inicio) continue;
                    empezados.Add(g);
                    if (!saltado) Tocar(g, maestro);
                }
                // Si la carga tarda, el relleno: su respiración o el sitio. Nunca silencio absoluto.
                if (t >= plan.duracion && !cargado && !rellenando && plan.relleno != null)
                {
                    rellenando = true;
                    var r = plan.relleno;
                    r.inicio = t; r.fin = t + 3600f;
                    Tocar(r, maestro);
                }
                Envolventes(t, maestro);
                if (cargado && !primera && !saltado && t >= saltar && t < plan.duracion - 0.2f && Tecla())
                {
                    saltado = true;
                    break;
                }
                if (t >= plan.duracion && cargado) break;
                latido = Time.frameCount;
                yield return null;
            }

            // 3. Vuelve la imagen: lo de quien llama, primero (aún en negro).
            pendienteFinal = null;
            Llamar(alFinal, idActual);
            float fs = Mathf.Max(0.05f, d != null ? d.fundidoSalida : 0.9f);
            for (float k = 0f; k < 1f; k += Time.unscaledDeltaTime / fs)
            {
                negro = 1f - k;
                AudioListener.volume = volumenOyente * k;
                foreach (var v in voces) if (v.golpe != null && v.fuente.isPlaying) v.fuente.volume *= saltado ? 0.85f : 0.97f;
                latido = Time.frameCount;
                yield return null;
            }
            Terminar();
        }

        void Terminar()
        {
            negro = 0f;
            AudioListener.volume = volumenOyente;
            foreach (var v in voces) { TheFog.Sonido.Mezcla.Soltar(v.fuente, TheFog.Sonido.Mezcla.Bucle); v.golpe = null; }   // Hilo mezcla: lo que quedaba se funde
            enCurso = false;
        }

        static bool Seguro(Func<bool> f) { try { return f(); } catch (Exception) { return true; } }

        static bool Tecla()
        {
            var k = Keyboard.current;
            if (k != null && k.anyKey.wasPressedThisFrame) return true;
            var g = Gamepad.current;
            return g != null && (g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame);
        }

        void Tocar(GolpeNegro g, float maestro)
        {
            var clip = Clip(g.clip, g.opcional);
            if (clip == null) return;
            Voz libre = null;
            foreach (var v in voces) if (!v.fuente.isPlaying) { libre = v; break; }
            if (libre == null) return;
            var f = libre.fuente;
            f.Stop();
            f.clip = clip;
            f.loop = g.bucle;
            f.pitch = Mathf.Clamp(g.tono, 0.1f, 3f);
            f.panStereo = Mathf.Clamp(g.paneo, -1f, 1f);
            f.volume = g.bucle ? 0f : Mathf.Clamp01(g.volumen * maestro);
            f.timeSamples = 0;
            f.Play();
            libre.golpe = g;
        }

        /// <summary>Volumen de los bucles: entran y salen con su fundido; al pasar su fin se callan.</summary>
        void Envolventes(float t, float maestro)
        {
            foreach (var v in voces)
            {
                var g = v.golpe;
                if (g == null) continue;
                if (!g.bucle) { if (!v.fuente.isPlaying) v.golpe = null; continue; }
                if (t >= g.fin) { TheFog.Sonido.Mezcla.Soltar(v.fuente, TheFog.Sonido.Mezcla.Efecto); v.golpe = null; continue; }   // Hilo mezcla: sin clic al llegar a su fin
                float entra = g.entra > 0f ? Mathf.Clamp01((t - g.inicio) / g.entra) : 1f;
                float sale = g.sale > 0f ? Mathf.Clamp01((g.fin - t) / g.sale) : 1f;
                v.fuente.volume = Mathf.Clamp01(g.volumen * entra * sale * maestro);
            }
        }

        AudioClip Clip(string ruta, bool opcional)
        {
            if (string.IsNullOrEmpty(ruta)) return null;
            AudioClip c;
            if (clips.TryGetValue(ruta, out c)) return c;
            try { c = Resources.Load<AudioClip>(ruta); } catch (Exception) { c = null; }
            if (c == null && !opcional && avisados.Add(ruta)) Debug.LogWarning("[Vistas] Falta el sonido Resources/" + ruta + ": no sonará en el negro.");
            clips[ruta] = c;
            return c;
        }

        void Update()
        {
            // Red: si la corrutina muere (una excepción la mata en silencio), se nota porque deja de latir.
            if (enCurso && Time.frameCount - latido > 30)
            {
                Debug.LogWarning("[Vistas] La transición «" + idActual + "» se ha quedado parada: se da por terminada.");
                StopAllCoroutines();
                var a = pendienteNegro; var b = pendienteFinal;
                pendienteNegro = null; pendienteFinal = null;
                Llamar(a, idActual); Llamar(b, idActual);
                Terminar();
            }
        }

        void OnGUI()
        {
            if (negro <= 0.001f) return;
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            GUI.depth = -1001;                 // encima de todo, también del viaje en furgoneta (-1000)
            GUI.color = new Color(0f, 0f, 0f, Mathf.Clamp01(negro));
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        /// <summary>Al empezar un día nuevo de la partida no hace falta borrar nada: las claves llevan el día.</summary>
        public static void OlvidarSesion() { vecesHoy.Clear(); vistasSesion.Clear(); }
    }
}
