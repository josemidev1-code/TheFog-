using System.Collections;
using System.Collections.Generic;
using TheFog.Entorno;
using TheFog.Partida;
using TheFog.Puesto;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TheFog.Cabana
{
    /// <summary>
    /// Hilo cabaña: el viaje en furgoneta. La pantalla se queda en negro y solo se oye: la puerta, el arranque, el motor,
    /// la carretera, algo en la niebla, el freno, la puerta. Es la carga de la escena de destino (Valdara a la ida, el
    /// bosque a la vuelta) y un momento de tensión: el jugador no sabe qué va a encontrar. Homenaje a las puertas de los
    /// primeros Resident Evil sin copiarlas: nada de animación, solo negro y sonido.
    ///
    /// · Qué suena y cuándo lo compone GuionViaje con el día, la niebla, el sentido y la semilla (Resources/Cabana/viaje.json).
    /// · Dura de 6 a 10 s. Si la escena tarda más en cargar, la carretera se alarga (el reloj del viaje se para al final
    ///   del tramo elástico); nunca se corta ni se llega antes de que esté cargada.
    /// · No se puede saltar antes de que la escena esté cargada; después, y pasado «saltarDesde», Intro o E llevan al freno.
    /// · Dentro del negro ocurren los eventos del grupo C del guion (furgo_voz, furgo_radio_sola, furgo_bulto,
    ///   furgo_control): texto sobre negro, opciones y tiempo límite. El reloj del viaje espera mientras tanto.
    /// · Mientras dura, lo demás calla: se baja AudioListener.volume y las fuentes del viaje lo ignoran.
    ///
    /// Vive en un objeto propio que no se destruye al cambiar de escena, igual que el motor de partida desde el primer viaje.
    /// </summary>
    public class ViajeFurgoneta : MonoBehaviour
    {
        public static ViajeFurgoneta Instancia { get; private set; }
        public static bool EnCurso { get { return Instancia != null && Instancia.enCurso; } }
        /// <summary>Escena a la que lleva el viaje en curso; null si no hay viaje.</summary>
        public static string Destino { get { return EnCurso ? Instancia.escena : null; } }
        /// <summary>«ida» o «vuelta» del viaje en curso; null si no hay viaje.</summary>
        public static string Sentido { get { return EnCurso ? Instancia.sentido : null; } }
        /// <summary>Hilo música: cuánto negro hay ahora (0 = se ve el juego, 1 = negro); la radio de la furgoneta suena con él.</summary>
        public static float Negro { get { return EnCurso ? Instancia.negro : 0f; } }     // Hilo música:
        /// <summary>Segundos reales que duró el último viaje (para las pruebas).</summary>
        public static float UltimaDuracion { get; private set; }

        /// <summary>¿Está la escena en la compilación? Si no, no hay viaje y el día sigue como antes.</summary>
        public static bool PuedeIr(string escena)
        {
            return !string.IsNullOrEmpty(escena) && Application.CanStreamedLevelBeLoaded(escena);
        }

        /// <summary>
        /// Empieza el viaje. alLlegar se llama con la escena de destino ya activa y la pantalla todavía en negro.
        /// Devuelve false (y no hace nada) si ya hay un viaje, faltan los datos o el motor, o la escena no se puede cargar.
        /// </summary>
        public static bool Empezar(string escena, string sentido, System.Action alLlegar)
        {
            if (EnCurso) return false;
            var cartas = CargadorCabana.Cartas;
            var datos = CargadorCabana.Viaje;
            if (cartas == null || datos == null) { Debug.LogWarning("[Cabaña] No hay viaje: faltan los datos o el motor de partida."); return false; }
            if (!PuedeIr(escena)) { Debug.LogWarning("[Cabaña] No hay viaje: la escena «" + escena + "» no está en la compilación (Build Settings)."); return false; }
            if (Instancia == null)
            {
                var go = new GameObject("VIAJE EN FURGONETA");
                DontDestroyOnLoad(go);
                Instancia = go.AddComponent<ViajeFurgoneta>();
            }
            // El motor de partida viaja con Daniel: desde ahora no se destruye al cambiar de escena.
            var arranque = ArranquePartida.Instancia;
            if (arranque != null)
            {
                arranque.transform.SetParent(null, true);
                DontDestroyOnLoad(arranque.gameObject);
            }
            Instancia.StartCoroutine(Instancia.Viajar(cartas, datos, escena, sentido == "vuelta" ? "vuelta" : "ida", alLlegar));
            return true;
        }

        // ------------------------------------------------------------ Estado

        const int Voces = 14;
        const float PausaTeclas = 0.35f;

        bool enCurso, escenaLista;
        string escena, sentido;
        // Red: si la corrutina del viaje muere (una excepción la mata en silencio), Update lo nota porque deja de latir,
        // deja pasar la escena y devuelve la imagen y el sonido. Nadie se queda en negro.
        int latido;
        AsyncOperation cargaEnCurso;
        System.Action llegadaPendiente;
        float negro;                       // 0 = se ve el juego, 1 = negro
        float t;                           // reloj del viaje (segundos del plan); se para en las esperas
        PlanViaje plan;
        DatosViaje datosViaje;
        CartasCabana cartas;
        float maestro = 1f, volumenOyente = 1f;

        class Voz
        {
            public AudioSource fuente;
            public SonidoPlan sonido;      // null = libre
            public bool suelto;            // una señal de evento: no sigue el reloj del plan
        }
        readonly List<Voz> voces = new List<Voz>();
        readonly HashSet<SonidoPlan> empezados = new HashSet<SonidoPlan>();
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly HashSet<string> avisados = new HashSet<string>();

        class Pendiente { public SonidoPlan sonido; public float cuando; }
        readonly List<Pendiente> senales = new List<Pendiente>();

        // ---- Evento en pantalla (texto sobre negro)
        string evTexto, evResultado, evPie;
        readonly List<string> evOpciones = new List<string>();
        readonly List<bool> evLibres = new List<bool>();
        int evMarcada;
        float evQueda = -1f, evAlfa;

        void Awake()
        {
            for (int i = 0; i < Voces; i++)
            {
                var go = new GameObject("Voz del viaje " + i);
                go.transform.SetParent(transform, false);
                var f = go.AddComponent<AudioSource>();
                f.playOnAwake = false;
                f.spatialBlend = 0f;
                f.dopplerLevel = 0f;
                f.bypassReverbZones = true;            // dentro de la furgoneta no suena a cuartel ni a calle
                f.ignoreListenerPause = true;
                f.ignoreListenerVolume = true;         // lo demás calla durante el viaje; esto, no
                f.priority = 16;
                voces.Add(new Voz { fuente = f });
            }
        }

        void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
        }

        // ------------------------------------------------------------ El viaje

        IEnumerator Viajar(CartasCabana servicio, DatosViaje datos, string destino, string haciaDonde, System.Action alLlegar)
        {
            enCurso = true; escenaLista = false;
            escena = destino; sentido = haciaDonde;
            cartas = servicio; datosViaje = datos;
            t = 0f;
            empezados.Clear(); senales.Clear();
            LimpiarEvento();
            float tReal0 = Time.realtimeSinceStartup;
            volumenOyente = AudioListener.volume;
            maestro = Mathf.Clamp01(datos.volumen <= 0f ? 1f : datos.volumen) * volumenOyente;

            plan = GuionViaje.Componer(datos, cartas.Cumple, cartas.Semilla, cartas.Dia, cartas.Niebla, sentido);
            var eventos = cartas.DelViaje(sentido);
            bool eventosHechos = eventos.Count == 0;
            Debug.Log("[Cabaña] Viaje de " + sentido + " a «" + escena + "»: " + plan.duracion.ToString("0.0") + " s, " + plan.sonidos.Count
                      + " sonidos, " + eventos.Count + " eventos en el negro (día " + cartas.Dia + ", niebla " + cartas.Niebla + ").");

            // 1. A negro, y lo demás se calla.
            float fe = Mathf.Max(0.05f, datos.fundidoEntrada);
            AsyncOperation carga = null;
            try { carga = SceneManager.LoadSceneAsync(escena, LoadSceneMode.Single); }
            catch (System.Exception ex) { Debug.LogWarning("[Cabaña] No se pudo cargar «" + escena + "»: " + ex.Message); }
            if (carga != null) carga.allowSceneActivation = false;      // la escena espera cargada hasta que el viaje la pida
            cargaEnCurso = carga;
            llegadaPendiente = alLlegar;
            latido = Time.frameCount;

            // 2. El reloj del viaje.
            bool activada = false, avisoLento = false, saltado = false;
            float tEsperando = 0f;
            while (t < plan.duracion)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);     // un tirón de carga no se come medio viaje
                float real = Time.realtimeSinceStartup - tReal0;
                negro = Mathf.Clamp01(real / fe);
                AudioListener.volume = volumenOyente * (1f - negro);
                bool cargada = carga == null || carga.progress >= 0.9f;

                // Los eventos del negro: el reloj espera mientras se resuelven.
                if (!eventosHechos && plan.tEventos >= 0f && t >= plan.tEventos)
                {
                    eventosHechos = true;
                    yield return Eventos(eventos);
                    continue;
                }

                // Saltar: solo con la escena ya cargada y pasado el mínimo; lleva al freno, no al final.
                if (!saltado && eventosHechos && cargada && !escenaLista && datos.saltarDesde > 0f && real >= datos.saltarDesde
                    && t < plan.tEspera - 0.05f && PInput.Confirm)
                {
                    saltado = true;
                    foreach (var s in plan.sonidos) if (!s.bucle && s.inicio < plan.tEspera) empezados.Add(s);     // lo que no ha sonado ya no suena
                    t = plan.tEspera;
                }

                bool parado = false;
                if (!escenaLista && t >= plan.tEspera)
                {
                    // Fin de la carretera: sin escena no se llega. El motor y la rodadura siguen sonando.
                    parado = true;
                    if (cargada && !activada)
                    {
                        activada = true;
                        if (carga != null) carga.allowSceneActivation = true;
                    }
                    if (carga == null || carga.isDone)
                    {
                        escenaLista = true;
                        parado = false;
                        llegadaPendiente = null;
                        try { if (alLlegar != null) alLlegar(); }
                        catch (System.Exception ex) { Debug.LogWarning("[Cabaña] Al llegar a «" + escena + "»: " + ex); }
                    }
                    else
                    {
                        tEsperando += dt;
                        if (!avisoLento && datos.avisoCargaLenta > 0f && tEsperando > datos.avisoCargaLenta)
                        {
                            avisoLento = true;
                            Debug.LogWarning("[Cabaña] «" + escena + "» lleva " + datos.avisoCargaLenta + " s cargando: el viaje sigue esperando.");
                        }
                    }
                }
                if (!parado) t += dt;
                Sonar(dt);
                yield return null;
            }

            // 3. Llegada: los bucles ya han acabado; vuelve la imagen y lo demás recupera su volumen.
            foreach (string v in new[] { "fred", "pilar", "matias", "elena" })
                if (cartas.Estado.Bandera("viaja_" + v)) cartas.Aplicar("bandera:!viaja_" + v);
            var arranque = ArranquePartida.Instancia;
            if (arranque != null) arranque.GuardarPartida();
            float fs = Mathf.Max(0.05f, datos.fundidoSalida);
            for (float k = 0f; k < 1f; k += Time.unscaledDeltaTime / fs)
            {
                negro = 1f - k;
                AudioListener.volume = volumenOyente * k;
                Sonar(Time.unscaledDeltaTime);
                yield return null;
            }
            negro = 0f;
            AudioListener.volume = volumenOyente;
            CallarTodo();
            UltimaDuracion = Time.realtimeSinceStartup - tReal0;
            Debug.Log("[Cabaña] Viaje terminado en " + UltimaDuracion.ToString("0.0") + " s reales" + (saltado ? " (saltado tras cargar)." : "."));
            plan = null;
            cargaEnCurso = null;
            enCurso = false;
        }

        // ------------------------------------------------------------ Sonido

        /// <summary>Arranca lo que toque según el reloj del viaje y lleva volumen, tono y paneo de lo que suena.</summary>
        void Sonar(float dt)
        {
            latido = Time.frameCount;
            if (plan != null)
                foreach (var s in plan.sonidos)
                {
                    if (empezados.Contains(s) || t < s.inicio) continue;
                    empezados.Add(s);
                    if (!s.bucle && t - s.inicio > 0.35f) continue;         // llega tarde (un salto): ya no pinta nada
                    if (s.bucle && t >= s.fin) continue;
                    Tocar(s, false);
                }
            float ahora = Time.realtimeSinceStartup;
            for (int i = senales.Count - 1; i >= 0; i--)
                if (ahora >= senales[i].cuando) { Tocar(senales[i].sonido, true); senales.RemoveAt(i); }

            float voz = Mathf.Clamp01(BosqueSonido.VolumenVoces);
            foreach (var v in voces)
            {
                var s = v.sonido;
                if (s == null) continue;
                if (!s.bucle || v.suelto)
                {
                    if (!v.fuente.isPlaying) v.sonido = null;
                    continue;
                }
                if (t >= s.fin) { TheFog.Sonido.Mezcla.Soltar(v.fuente, TheFog.Sonido.Mezcla.Efecto); v.sonido = null; continue; }   // Hilo mezcla: sin clic al llegar a su fin
                float vol, tono, pan;
                s.En(t, out vol, out tono, out pan);
                float entra = s.entra > 0f ? Mathf.Clamp01((t - s.inicio) / s.entra) : 1f;
                float sale = s.sale > 0f ? Mathf.Clamp01((s.fin - t) / s.sale) : 1f;
                v.fuente.volume = Mathf.Clamp01(vol * entra * sale * maestro * (s.voz ? voz : 1f));
                v.fuente.pitch = Mathf.Clamp(tono, 0.1f, 3f);
                v.fuente.panStereo = Mathf.Clamp(pan, -1f, 1f);
            }
        }

        void Tocar(SonidoPlan s, bool suelto)
        {
            var clip = Clip(s.clip, s.opcional);
            if (clip == null) return;
            Voz libre = null;
            foreach (var v in voces) if (v.sonido == null && !v.fuente.isPlaying) { libre = v; break; }
            if (libre == null) return;                                       // catorce cosas a la vez no pasan en este viaje
            float voz = s.voz ? Mathf.Clamp01(BosqueSonido.VolumenVoces) : 1f;
            var f = libre.fuente;
            f.Stop();
            f.clip = clip;
            f.loop = s.bucle && !suelto;
            f.pitch = Mathf.Clamp(s.tono, 0.1f, 3f);
            f.panStereo = Mathf.Clamp(s.paneo, -1f, 1f);
            f.volume = f.loop ? 0f : Mathf.Clamp01(s.volumen * maestro * voz);
            f.timeSamples = 0;
            f.Play();
            libre.sonido = s;
            libre.suelto = suelto;
        }

        void CallarTodo()
        {
            foreach (var v in voces) { TheFog.Sonido.Mezcla.Soltar(v.fuente, TheFog.Sonido.Mezcla.Bucle); v.sonido = null; }   // Hilo mezcla: lo que quedaba se funde
            senales.Clear();
        }

        /// <summary>Lo que suena al ocurrir un evento del negro (viaje.json → senales).</summary>
        void Senal(string id)
        {
            if (string.IsNullOrEmpty(id) || datosViaje == null) return;
            float ahora = Time.realtimeSinceStartup;
            foreach (var s in GuionViaje.Senal(datosViaje, id, cartas.Cumple, cartas.Semilla, cartas.Dia, cartas.Niebla, sentido))
                senales.Add(new Pendiente { sonido = s, cuando = ahora + s.inicio });
        }

        AudioClip Clip(string ruta, bool opcional)
        {
            if (string.IsNullOrEmpty(ruta)) return null;
            AudioClip c;
            if (clips.TryGetValue(ruta, out c)) return c;
            try { c = Resources.Load<AudioClip>(ruta); }
            catch (System.Exception) { c = null; }
            if (c == null && !opcional && avisados.Add(ruta)) Debug.LogWarning("[Cabaña] Falta el sonido Resources/" + ruta + ": no sonará en el viaje.");
            clips[ruta] = c;
            return c;
        }

        // ------------------------------------------------------------ Eventos en el negro

        IEnumerator Eventos(List<FamiliaCabana> lista)
        {
            foreach (var f in lista)
            {
                yield return Evento(f);
                yield return Espera(0.5f);
            }
            LimpiarEvento();
        }

        IEnumerator Espera(float segundos)
        {
            for (float k = 0f; k < segundos; k += Time.unscaledDeltaTime) { Sonar(Time.unscaledDeltaTime); yield return null; }
        }

        IEnumerator Evento(FamiliaCabana f)
        {
            var c = cartas.Variante(f);
            for (int vueltas = 0; c != null && vueltas < 6; vueltas++)
            {
                Senal(f.sonido);
                string texto = cartas.TextoDe(c);
                ResultadoCarta r;
                LimpiarEvento();
                evTexto = texto;
                if (f.EsPensamiento(c.id))
                {
                    // No es una decisión: una frase a oscuras, que se va sola.
                    yield return Espera(Mathf.Clamp(2.2f + texto.Length * 0.045f, 2.6f, 7.5f));
                    int primera = 0;
                    for (int i = 0; i < c.opciones.Count; i++) if (cartas.Disponible(c, i)) { primera = i; break; }
                    r = cartas.Resolver(f, c, primera, sentido, true);
                }
                else
                {
                    var indices = new List<int>();
                    for (int i = 0; i < c.opciones.Count; i++)
                    {
                        evOpciones.Add(c.opciones[i].texto ?? string.Empty);
                        evLibres.Add(cartas.Disponible(c, i));
                        indices.Add(i);
                    }
                    evMarcada = 0;
                    if (!Libre(evMarcada)) evMarcada = Proxima(evMarcada, 1);
                    evPie = cartas.datos.T("pie_opciones");
                    float t0 = Time.realtimeSinceStartup;
                    int elegido = -1;
                    bool forzar = false;
                    while (elegido < 0)
                    {
                        float pasado = Time.realtimeSinceStartup - t0;
                        if (pasado > PausaTeclas) elegido = LeerEleccion();
                        if (elegido < 0 && c.presionSegundos > 0f)
                        {
                            evQueda = Mathf.Clamp01(1f - pasado / c.presionSegundos);
                            if (evQueda <= 0f) { elegido = Mathf.Clamp(c.opcionPorDefecto, 0, c.opciones.Count - 1); forzar = true; }     // no elegir también es elegir
                        }
                        Sonar(Time.unscaledDeltaTime);
                        if (elegido < 0) yield return null;
                    }
                    r = cartas.Resolver(f, c, indices[elegido], sentido, forzar);
                    evQueda = -1f;
                    evOpciones.Clear(); evLibres.Clear();
                    if (r != null && !string.IsNullOrEmpty(r.texto))
                    {
                        evTexto = null;
                        evResultado = r.texto;
                        evPie = cartas.datos.T("pie_seguir");
                        float t1 = Time.realtimeSinceStartup;
                        while (true)
                        {
                            float pasado = Time.realtimeSinceStartup - t1;
                            if ((pasado > PausaTeclas && PInput.Confirm) || pasado > 20f) break;
                            Sonar(Time.unscaledDeltaTime);
                            yield return null;
                        }
                    }
                }
                LimpiarEvento();
                if (r == null) yield break;
                foreach (string frase in r.frases)
                {
                    evTexto = frase;
                    yield return Espera(Mathf.Clamp(2.2f + frase.Length * 0.045f, 2.6f, 6f));
                    LimpiarEvento();
                }
                if (r.continuacion != null) { c = r.continuacion; continue; }
                if (r.familiaSiguiente != null) { f = r.familiaSiguiente; c = cartas.Variante(f); yield return Espera(0.6f); continue; }
                yield break;
            }
        }

        void LimpiarEvento()
        {
            evTexto = null; evResultado = null; evPie = null; evQueda = -1f;
            evOpciones.Clear(); evLibres.Clear();
        }

        bool Libre(int i) { return i >= 0 && i < evLibres.Count && evLibres[i]; }

        int Proxima(int desde, int paso)
        {
            int n = evOpciones.Count;
            if (n == 0) return 0;
            for (int k = 1; k <= n; k++)
            {
                int i = ((desde + paso * k) % n + n) % n;
                if (Libre(i)) return i;
            }
            return Mathf.Clamp(desde, 0, n - 1);
        }

        /// <summary>Teclas como en las cartas: 1–4 eligen; W/S, flechas o cruceta mueven; E, Intro, Espacio o A confirman.</summary>
        int LeerEleccion()
        {
            int numero = PInput.NumberPressed();
            if (numero >= 0) return Libre(numero) ? numero : -1;
            int paso = PInput.AdjustY;
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.wKey.wasPressedThisFrame) paso += 1;
                if (k.sKey.wasPressedThisFrame) paso -= 1;
            }
            if (paso != 0) { evMarcada = Proxima(evMarcada, -paso); return -1; }
            return PInput.Confirm && Libre(evMarcada) ? evMarcada : -1;
        }

        // ------------------------------------------------------------ Pantalla

        static Color Hex(int rgb, float alfa = 1f)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alfa);
        }
        static readonly Color cTexto = Hex(0xD4CEC0), cApagado = Hex(0x6E6E72), cAmbar = Hex(0xE8B565), cRojo = Hex(0xD63929), cLapiz = Hex(0xB8A98A);

        GUIStyle sTexto, sOpcion, sPie;
        int altoHecho;
        readonly GUIContent medida = new GUIContent();

        void Estilos()
        {
            if (sTexto != null && altoHecho == Screen.height) return;
            altoHecho = Screen.height;
            float h = Screen.height;
            sTexto = Estilo(UiFog.Fuente(null, "SpecialElite-Regular"), Mathf.Max(17, Mathf.RoundToInt(h / 30f)));
            sOpcion = Estilo(UiFog.Fuente(null, "BarlowCondensed-Medium"), Mathf.Max(16, Mathf.RoundToInt(h / 32f)));
            sPie = Estilo(UiFog.Fuente(null, "BarlowCondensed-Medium"), Mathf.Max(12, Mathf.RoundToInt(h / 52f)));
        }

        static GUIStyle Estilo(Font fuente, int tam)
        {
            var s = new GUIStyle(GUI.skin.label);
            if (fuente != null) s.font = fuente;
            s.fontSize = tam;
            s.fontStyle = FontStyle.Normal;
            s.richText = false;
            s.wordWrap = true;
            s.clipping = TextClipping.Overflow;
            s.alignment = TextAnchor.UpperLeft;
            s.padding = new RectOffset(0, 0, 0, 0);
            s.margin = new RectOffset(0, 0, 0, 0);
            s.normal.background = null;
            return s;
        }

        float Alto(GUIStyle s, string texto, float ancho)
        {
            if (string.IsNullOrEmpty(texto)) return 0f;
            medida.text = texto;
            return Mathf.Ceil(s.CalcHeight(medida, ancho));
        }

        void Update()
        {
            bool hay = evTexto != null || evResultado != null;
            evAlfa = Mathf.MoveTowards(evAlfa, hay ? 1f : 0f, Time.unscaledDeltaTime / 0.35f);
            if (enCurso && Time.frameCount - latido > 30) Rescatar();
        }

        /// <summary>El viaje se ha quedado parado: se deja pasar la escena, se avisa de la llegada y vuelven imagen y sonido.</summary>
        void Rescatar()
        {
            if (cargaEnCurso != null && !cargaEnCurso.isDone)
            {
                cargaEnCurso.allowSceneActivation = true;
                latido = Time.frameCount;                // se vuelve a mirar cuando haya cargado
                return;
            }
            Debug.LogWarning("[Cabaña] El viaje se ha quedado parado: se da por terminado.");
            StopAllCoroutines();
            CallarTodo();
            LimpiarEvento();
            var llegada = llegadaPendiente;
            llegadaPendiente = null;
            try { if (llegada != null) llegada(); }
            catch (System.Exception ex) { Debug.LogWarning("[Cabaña] Al llegar a «" + escena + "»: " + ex); }
            negro = 0f;
            AudioListener.volume = volumenOyente;
            plan = null;
            cargaEnCurso = null;
            enCurso = false;
        }

        void OnGUI()
        {
            if (negro <= 0.001f) return;
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            GUI.depth = -1000;                 // encima de todo: interfaz del bosque (0), diálogos (-10) y cartas (-12)
            GUI.color = new Color(0f, 0f, 0f, Mathf.Clamp01(negro));
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            string cuerpo = evResultado ?? evTexto;
            if (cuerpo == null || evAlfa <= 0.01f) return;
            Estilos();
            float w = Screen.width, h = Screen.height;
            float ancho = Mathf.Min(w * 0.58f, h * 1.05f);
            float x = (w - ancho) * 0.5f;
            float altoTexto = Alto(sTexto, cuerpo, ancho);
            float renglon = Mathf.Ceil(sOpcion.lineHeight * 1.45f);
            float altoOpciones = evOpciones.Count > 0 ? renglon * evOpciones.Count + renglon * 0.8f : 0f;
            float y = Mathf.Max(h * 0.12f, (h - altoTexto - altoOpciones) * 0.46f);

            GUI.color = new Color(1f, 1f, 1f, evAlfa);
            sTexto.normal.textColor = evResultado != null ? cLapiz : cTexto;
            GUI.Label(new Rect(x, y, ancho, altoTexto + 4f), cuerpo, sTexto);
            y += altoTexto + renglon * 0.8f;

            for (int i = 0; i < evOpciones.Count; i++)
            {
                bool marcada = i == evMarcada, libre = Libre(i);
                sOpcion.normal.textColor = !libre ? cApagado : (marcada ? cAmbar : cTexto);
                if (marcada && libre)
                {
                    GUI.color = new Color(cRojo.r, cRojo.g, cRojo.b, evAlfa);
                    GUI.DrawTexture(new Rect(x - renglon * 0.55f, y + renglon * 0.34f, renglon * 0.22f, renglon * 0.22f), Texture2D.whiteTexture);
                    GUI.color = new Color(1f, 1f, 1f, evAlfa);
                }
                GUI.Label(new Rect(x, y, ancho, renglon), (i + 1) + "   " + evOpciones[i], sOpcion);
                y += renglon;
            }
            if (evQueda >= 0f && evOpciones.Count > 0)
            {
                // La raya de tiempo: se consume de derecha a izquierda. No avisa de nada más.
                GUI.color = new Color(cAmbar.r, cAmbar.g, cAmbar.b, 0.85f * evAlfa);
                GUI.DrawTexture(new Rect(x, y + renglon * 0.2f, ancho * Mathf.Clamp01(evQueda), Mathf.Max(2f, h / 360f)), Texture2D.whiteTexture);
                GUI.color = new Color(1f, 1f, 1f, evAlfa);
                y += renglon * 0.6f;
            }
            if (!string.IsNullOrEmpty(evPie))
            {
                sPie.normal.textColor = cApagado;
                GUI.Label(new Rect(x, Mathf.Min(h * 0.92f, y + renglon * 0.6f), ancho, renglon), evPie, sPie);
            }
            GUI.color = Color.white;
        }
    }
}
