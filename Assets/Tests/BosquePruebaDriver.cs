#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TheFog.Entorno;
using TheFog.Integracion;   // Hilo integración: TipoPaso
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace TheFog.EditorTools
{
    /// <summary>
    /// Prueba automática de la primera entrega del bosque, SIN ATAJOS: entra en Play y hace la partida entera como la
    /// haría un jugador, con un teclado simulado. Daniel anda con la W (el CharacterController choca con todo), gira la
    /// vista hacia donde va y usa las cosas con la E cuando el juego le ofrece el rótulo. Recorre: diario, mapa (M abre,
    /// cierra y devuelve el control), walkie, informativo, cama, apagón (interruptor y ventana), linterna, puerta, bidón,
    /// generador, sendero hasta la torre, escalera, emisora, tablet de cámaras, vuelta al cuartel, llegada de Fred y la
    /// conversación en la puerta. Por defecto Daniel le abre; con la variable de entorno BOSQUE_FRED se prueban las otras
    /// salidas: «manta», «no» (no abrir) y «nada» (no ir a la puerta). Para repetirlas sin la partida entera: EjecutarFinal.
    /// No pulsa F9, F10, F11 ni F12 y no teletransporta. Deja capturas en docs/capturas/primera_entrega/ y un informe en
    /// docs/entorno/primera_entrega_prueba.json (pasos, subtítulos vistos, medidas de la llegada de Fred, fallos y avisos).
    /// Lanzar con el editor CON ventana (sin -batchmode):
    ///   Unity.exe -projectPath . -executeMethod TheFog.EditorTools.BosquePrueba.Ejecutar
    /// Variante corta para repetir solo el final (usa el atajo F12 y lo dice en el informe):
    ///   Unity.exe -projectPath . -executeMethod TheFog.EditorTools.BosquePrueba.EjecutarFinal
    /// Variante corta para repetir solo la tablet de cámaras (atajos F9 y F8; unos 2 min; deja primera_entrega_prueba_camaras.json):
    ///   Unity.exe -projectPath . -executeMethod TheFog.EditorTools.BosquePrueba.EjecutarCamaras
    /// </summary>
    [InitializeOnLoad]
    public static class BosquePrueba
    {
        const string Marca = "TheFog.BosquePrueba";
        static BosquePrueba()
        {
            EditorApplication.playModeStateChanged += estado =>
            {
                // Al volver al modo edición tras la prueba lanzada por línea de órdenes, el editor se cierra con su código
                // (0 = superada). Se guarda en SessionState porque salir de Play recarga el dominio y pierde los delegados.
                if (estado == PlayModeStateChange.EnteredEditMode && SessionState.GetInt(Marca + ".codigo", -1) >= 0)
                {
                    int codigo = SessionState.GetInt(Marca + ".codigo", 0);
                    SessionState.EraseInt(Marca + ".codigo");
                    EditorApplication.Exit(codigo);
                    return;
                }
                if (estado != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Marca, false)) return;
                SessionState.SetBool(Marca, false);
                var driver = new GameObject("Prueba automatica del bosque").AddComponent<BosquePruebaDriver>();
                driver.soloFinal = SessionState.GetBool(Marca + ".final", false);
                driver.soloCamaras = SessionState.GetBool(Marca + ".camaras", false);
            };
        }

        [MenuItem("THE FOG/Bosque/4. Prueba automática sin atajos (Play, ~11 min)")]
        public static void Ejecutar() { Lanzar(false, false); }

        [MenuItem("THE FOG/Bosque/5. Prueba solo del final, con atajo F12 (Play, ~3 min)")]
        public static void EjecutarFinal() { Lanzar(true, false); }

        [MenuItem("THE FOG/Bosque/6. Prueba solo de la tablet de cámaras, con atajos F9 y F8 (Play, ~2 min)")]
        public static void EjecutarCamaras() { Lanzar(false, true); }

        static void Lanzar(bool final, bool camaras)
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Bosque.unity");
            SessionState.SetBool(Marca, true);
            SessionState.SetBool(Marca + ".final", final);
            SessionState.SetBool(Marca + ".camaras", camaras);
            SessionState.SetBool(Marca + ".salir", Environment.GetCommandLineArgs().Contains("-executeMethod"));
            EditorApplication.EnterPlaymode();
        }
    }

    public class BosquePruebaDriver : MonoBehaviour
    {
        [Serializable]
        public class Informe
        {
            public string unity, fecha, modo; public bool superada; public float segundos;
            public List<string> pasos = new List<string>(); public List<string> subtitulos = new List<string>();
            public List<string> pensamientos = new List<string>(); public List<string> fred = new List<string>();
            public List<string> fallos = new List<string>(); public List<string> avisos = new List<string>();
        }

        public bool soloFinal, soloCamaras;
        const string Carpeta = "docs/capturas/primera_entrega";
        const string Salida = "docs/entorno/primera_entrega_prueba.json";
        readonly Informe informe = new Informe();
        Keyboard teclado;
        readonly List<InputDevice> apagados = new List<InputDevice>();   // los de verdad, apagados mientras dura la prueba
        BosqueJuego juego;
        BosqueInterfaz ui;
        EntornoWalker walker;
        Transform casa, torre;
        string ultimoSub;
        int golpes; float tPrimerGolpe, tSegundoGolpe;
        float fredMasDentro = float.MaxValue;     // la x local de la casa más baja que alcanza Fred (la hoja está en 1,96)
        bool vigilarFred;

        // El personaje de Fred (cuando ya no es la silueta): su malla, fotograma a fotograma, contra la cara de fuera de la hoja.
        Animator fredAnim; Transform fredMano; SkinnedMeshRenderer[] fredPiel; Mesh fredHorneada;
        readonly List<Vector3> fredVerts = new List<Vector3>();
        Plane hojaFuera; Bounds hojaLocal; bool hayHoja;
        int golpePorMedir;
        // El puño en cada golpe: lo que la malla llevaba puesto al pintarse ese fotograma (se lee al empezar el siguiente,
        // antes de que el Animator vuelva a evaluar: así cuenta lo que se vio, lo ponga quien lo ponga).
        int punoPorLeer;
        readonly float[] punoEnGolpe = { float.NaN, float.NaN };
        readonly float[] manoEnGolpe = { float.NaN, float.NaN };
        readonly Vector3[] manoDondeGolpe = new Vector3[2];
        float manoMasDentro = float.MaxValue, cuerpoMasDentro = float.MaxValue, pieMin = float.MaxValue, pieMax = float.MinValue;
        readonly List<string> estadosFred = new List<string>();

        const BindingFlags Privado = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        void Awake()
        {
            DontDestroyOnLoad(gameObject);
            informe.unity = Application.unityVersion;
            informe.fecha = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            Directory.CreateDirectory(Carpeta);
            teclado = InputSystem.AddDevice<Keyboard>("TecladoPruebaBosque");
            // Mientras dura la prueba no cuentan el teclado, el ratón ni el mando de verdad: con ellos encendidos, usar
            // el ordenador a la vez gira la cámara, suelta la W o abre el mapa, y Daniel se pierde (26/11).
            foreach (var d in InputSystem.devices)
                if (d != teclado && d.enabled) { InputSystem.DisableDevice(d); apagados.Add(d); }
            Application.logMessageReceived += AlRegistrar;
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        void AlRegistrar(string mensaje, string pila, LogType tipo)
        {
            string m = mensaje.Length > 300 ? mensaje.Substring(0, 300) : mensaje;
            if (tipo == LogType.Exception || tipo == LogType.Assert || tipo == LogType.Error)
                informe.fallos.Add(m + " | " + (pila ?? "").Split('\n').FirstOrDefault());
            else if (tipo == LogType.Warning && m.Contains("[Bosque]")) informe.avisos.Add(m);
        }

        IEnumerator Start()
        {
            informe.modo = soloFinal ? "solo el final (con atajo F12)" : soloCamaras ? "solo la tablet de cámaras (con atajos F9 y F8)" : "partida entera sin atajos";
            yield return Recorrido();
            Terminar();
        }

        // ------------------------------------------------------------ Lo que lee de la partida

        T Campo<T>(object o, string nombre)
        {
            if (o == null) return default(T);
            var f = o.GetType().GetField(nombre, Privado);
            if (f == null) { Fallo("la prueba no encuentra el campo " + nombre); return default(T); }
            return (T)f.GetValue(o);
        }

        void Paso(string t) { informe.pasos.Add(Reloj() + " " + t); Debug.Log("[Prueba] " + t); }
        void Fallo(string t) { informe.fallos.Add(Reloj() + " " + t); Debug.LogWarning("[Prueba] FALLO: " + t); }
        void Comprobar(bool ok, string siBien, string siMal) { if (ok) Paso("OK  " + siBien); else Fallo(siMal); }

        /// <summary>Lo que ocupa en el mundo un objeto con todos sus hijos (por sus Renderer).</summary>
        static Bounds CajaMundo(Component c)
        {
            var b = new Bounds(c.transform.position, Vector3.zero);
            bool primero = true;
            foreach (var r in c.GetComponentsInChildren<Renderer>())
            {
                if (primero) { b = r.bounds; primero = false; } else b.Encapsulate(r.bounds);
            }
            return b;
        }
        string Reloj() { return "[" + Time.realtimeSinceStartup.ToString("000") + " s" + (juego != null ? " · " + juego.HoraTexto() + " · " + juego.FaseActual : "") + "]"; }

        void Update()
        {
            if (punoPorLeer > 0 && juego != null && juego.Fred != null)
            {
                punoEnGolpe[Mathf.Clamp(punoPorLeer - 1, 0, 1)] = juego.Fred.PunoEnLaMalla;
                punoPorLeer = 0;
            }
            if (ui == null) return;
            // Todo subtítulo y pensamiento que sale en pantalla, una vez cada uno, con la hora de la partida.
            string sub = Campo<string>(ui, "subTexto");
            if (!string.IsNullOrEmpty(sub) && sub != ultimoSub)
            {
                ultimoSub = sub;
                informe.subtitulos.Add(Reloj() + " " + Campo<string>(ui, "subHabla") + ": " + sub);
            }
            if (vigilarFred && juego.Fred != null && casa != null && juego.Fred.estado != FredLlegada.Estado.Oculto)
                fredMasDentro = Mathf.Min(fredMasDentro, casa.InverseTransformPoint(juego.Fred.transform.position).x);
        }

        // ------------------------------------------------------------ El personaje de Fred contra la hoja

        /// <summary>Prepara las medidas: el Animator y la malla de Fred, y la cara de fuera de la hoja con la puerta cerrada.</summary>
        void PrepararMedidasDeFred(FredLlegada fred, PuertaAbatible puerta)
        {
            if (fred == null || fred.cuerpo == null) return;
            fredAnim = fred.cuerpo.GetComponentInChildren<Animator>(true);
            if (fredAnim == null || fredAnim.runtimeAnimatorController == null || fredAnim.avatar == null || !fredAnim.avatar.isHuman)
            {
                fredAnim = null;
                Paso("Fred es la silueta provisional (sin Animator): no hay mano ni pies que medir");
                return;
            }
            fredPiel = fred.cuerpo.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            // (CajaMundo, más abajo, mide lo que ocupa en el mundo cualquier objeto con sus hijos.)
            fredHorneada = new Mesh();
            if (puerta == null) return;
            // La hoja ocupa, en coordenadas de la casa, esta caja; la puerta mira hacia +x local.
            bool primero = true;
            // La madera es la caja de la hoja (su BoxCollider). Lo que se pinta puede ser más grueso: la puerta de tablas
            // lleva manilla y pernios que sobresalen, y la mano de Fred llama en la madera, no en el aire delante de ella.
            var cajaHoja = puerta.GetComponentInChildren<BoxCollider>();
            if (cajaHoja != null)
            {
                for (int i = 0; i < 8; i++)
                {
                    Vector3 esquina = cajaHoja.center + Vector3.Scale(cajaHoja.size * 0.5f, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    Vector3 l = casa.InverseTransformPoint(cajaHoja.transform.TransformPoint(esquina));
                    if (primero) { hojaLocal = new Bounds(l, Vector3.zero); primero = false; } else hojaLocal.Encapsulate(l);
                }
            }
            else foreach (var r in puerta.GetComponentsInChildren<Renderer>())
            {
                var lb = r.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 esquina = lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    Vector3 l = casa.InverseTransformPoint(r.transform.TransformPoint(esquina));
                    if (primero) { hojaLocal = new Bounds(l, Vector3.zero); primero = false; } else hojaLocal.Encapsulate(l);
                }
            }
            hayHoja = !primero;
            if (!hayHoja) return;
            hojaFuera = new Plane(casa.right, casa.TransformPoint(new Vector3(hojaLocal.max.x, hojaLocal.center.y, hojaLocal.center.z)));
            var inv = Quaternion.Inverse(fred.espera.rotation);
            Vector3 c = inv * (fred.contacto.position - fred.espera.position), n = inv * casa.right;
            informe.fred.Add("la hoja, en la casa: x de " + hojaLocal.min.x.ToString("0.000") + " a " + hojaLocal.max.x.ToString("0.000") + " (cara de fuera), z de " + hojaLocal.min.z.ToString("0.00") + " a "
                             + hojaLocal.max.z.ToString("0.00") + ", y de " + hojaLocal.min.y.ToString("0.00") + " a " + hojaLocal.max.y.ToString("0.00") + ". Visto desde Fred en su sitio: el contacto acordado en "
                             + c.ToString("0.000") + " (a " + (hojaFuera.GetDistanceToPoint(fred.contacto.position) * 1000f).ToString("0") + " mm de la madera) y la madera mira a " + n.ToString("0.000"));
        }

        /// <summary>
        /// Con la malla de Fred tal como está en este fotograma: lo que le falta a la mano derecha para tocar la cara de fuera
        /// de la hoja (negativo: se mete en la madera) y con qué punto; lo mismo para todo lo suyo que queda delante de la
        /// hoja; y la altura de su punto más bajo sobre el suelo que pisa.
        /// </summary>
        bool MedirFred(FredLlegada fred, out float mano, out Vector3 punto, out float cuerpo, out float pie)
        {
            mano = cuerpo = pie = float.MaxValue; punto = Vector3.zero;
            if (fredMano == null || fredPiel == null) return false;
            Vector3 m = fredMano.position; float suelo = fred.transform.position.y;
            foreach (var r in fredPiel)
            {
                if (r == null || r.sharedMesh == null) continue;
                r.BakeMesh(fredHorneada, true);
                fredHorneada.GetVertices(fredVerts);
                var aMundo = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one);
                for (int i = 0; i < fredVerts.Count; i++)
                {
                    Vector3 w = aMundo.MultiplyPoint3x4(fredVerts[i]);
                    pie = Mathf.Min(pie, w.y - suelo);
                    Vector3 l = casa.InverseTransformPoint(w);
                    // Solo cuenta lo que queda delante de la hoja (no del marco ni de la pared).
                    if (l.y < hojaLocal.min.y || l.y > hojaLocal.max.y || l.z < hojaLocal.min.z || l.z > hojaLocal.max.z) continue;
                    float d = hojaFuera.GetDistanceToPoint(w);
                    if (d < cuerpo) cuerpo = d;
                    if ((w - m).sqrMagnitude < 0.2f * 0.2f && d < mano) { mano = d; punto = w; }
                }
            }
            return true;
        }

        void LateUpdate()
        {
            if (!vigilarFred || fredAnim == null || !hayHoja || juego == null || juego.Fred == null || !fredAnim.isActiveAndEnabled) return;
            var fred = juego.Fred;
            if (fredMano == null) fredMano = fredAnim.GetBoneTransform(HumanBodyBones.RightHand);
            var info = fredAnim.GetCurrentAnimatorStateInfo(0);
            foreach (var e in new[] { "Parado", "Andar", "Llamar", "Esperar" })
                if (info.IsName(e) && (estadosFred.Count == 0 || estadosFred[estadosFred.Count - 1] != e)) estadosFred.Add(e);
            bool llamando = fred.estado == FredLlegada.Estado.Llamando || golpePorMedir > 0;
            bool quieto = fred.estado == FredLlegada.Estado.Esperando;
            if (!llamando && !(quieto && Time.frameCount % 5 == 0)) return;
            float mano, cuerpo, pie; Vector3 punto;
            if (!MedirFred(fred, out mano, out punto, out cuerpo, out pie)) return;
            manoMasDentro = Mathf.Min(manoMasDentro, mano); cuerpoMasDentro = Mathf.Min(cuerpoMasDentro, cuerpo);
            if (quieto) { pieMin = Mathf.Min(pieMin, pie); pieMax = Mathf.Max(pieMax, pie); }
            if (golpePorMedir > 0)
            {
                int i = Mathf.Clamp(golpePorMedir - 1, 0, 1);
                manoEnGolpe[i] = mano; manoDondeGolpe[i] = punto;
                punoPorLeer = golpePorMedir;
                golpePorMedir = 0;
            }
        }

        static string Mm(float metros) { return metros > 1e6f ? "nada delante de la hoja" : (metros * 1000f).ToString("0") + " mm"; }

        // ------------------------------------------------------------ Teclado y movimiento

        IEnumerator Pulsar(Key tecla)
        {
            InputSystem.QueueStateEvent(teclado, new KeyboardState(tecla));
            yield return null; yield return null; yield return null;
            InputSystem.QueueStateEvent(teclado, new KeyboardState());
            yield return null; yield return null;
        }

        IEnumerator Esperar(float s) { yield return new WaitForSeconds(s); }

        IEnumerator Foto(string nombre)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Carpeta + "/" + nombre + ".png");
            yield return null; yield return null;
            Paso("captura " + nombre + " en " + juego.transform.position.ToString("0.0"));
        }

        Vector3 EnCasa(float x, float z) { return casa.TransformPoint(new Vector3(x, 0.2f, z)); }
        // Hilo cabaña, 9/12/2026: por dentro de la casa del guarda se anda con los sitios y recorridos de PlantaCasa.
        Vector3 EnCasa(Vector2 p) { return EnCasa(p.x, p.y); }
        Vector3[] PorCasa(Vector2[] recorrido, params Vector2[] luego)
        {
            var r = new Vector3[recorrido.Length + luego.Length];
            for (int i = 0; i < recorrido.Length; i++) r[i] = EnCasa(recorrido[i]);
            for (int i = 0; i < luego.Length; i++) r[recorrido.Length + i] = EnCasa(luego[i]);
            return r;
        }
        /// <summary>A la puerta de la calle, por dentro, desde el cuarto donde esté Daniel (de noche puede llamar alguien estando él en la cama).</summary>
        Vector3[] HastaLaEntrada()
        {
            var cuarto = PlantaCasa.CuartoDe(casa.InverseTransformPoint(juego.transform.position + Vector3.up * 0.5f));
            if (cuarto == PlantaCasa.Cuarto.Dormitorio) return PorCasa(PlantaCasa.DeLaCamaAlSalon, PlantaCasa.Entrada);
            if (cuarto == PlantaCasa.Cuarto.Pasillo) return PorCasa(new[] { PlantaCasa.Paso }, PlantaCasa.Entrada);
            return new[] { EnCasa(PlantaCasa.Entrada) };
        }
        Vector3 EnTorre(float x, float y, float z) { return torre.TransformPoint(new Vector3(x, y, z)); }

        /// <summary>Anda hasta un punto con la W, mirando hacia él. correr = con Mayús. Si no avanza en 5 s, lo apunta como fallo.</summary>
        IEnumerator IrA(Vector3 destino, string que, bool correr = false, float tolerancia = 0.35f, float limite = 60f)
        {
            float t0 = Time.time, tMarca = Time.time;
            Vector3 marca = juego.transform.position;
            bool llego = false;
            while (Time.time - t0 < limite)
            {
                Vector3 d = destino - juego.transform.position;
                float dy = d.y; d.y = 0f;
                if (d.magnitude < tolerancia && Mathf.Abs(dy) < 1.4f) { llego = true; break; }
                Vector3 ojos = walker.head != null ? walker.head.position : juego.transform.position + Vector3.up * 1.6f;
                walker.LookAtPoint(new Vector3(destino.x, ojos.y, destino.z));
                InputSystem.QueueStateEvent(teclado, correr ? new KeyboardState(Key.W, Key.LeftShift) : new KeyboardState(Key.W));
                yield return null;
                if (Time.time - tMarca > 5f)
                {
                    if (Vector3.Distance(marca, juego.transform.position) < 0.4f) break;      // atascado
                    marca = juego.transform.position; tMarca = Time.time;
                }
            }
            InputSystem.QueueStateEvent(teclado, new KeyboardState());
            yield return null;
            if (!llego) Fallo("no llega a «" + que + "»: se queda en " + juego.transform.position.ToString("0.00") + ", a "
                              + Vector3.Distance(juego.transform.position, destino).ToString("0.0") + " m del destino " + destino.ToString("0.00"));
        }

        IEnumerator Ruta(string que, bool correr, params Vector3[] puntos)
        {
            for (int i = 0; i < puntos.Length; i++) yield return IrA(puntos[i], que + " (punto " + (i + 1) + ")", correr);
        }

        /// <summary>Mira a un objeto, comprueba que el juego ofrece usarlo (rótulo [E]) y pulsa E.</summary>
        IEnumerator Usar(Component objeto, string que, string rotuloEsperado = null)
        {
            if (objeto == null) { Fallo("no existe en la escena: " + que); yield break; }
            Vector3 punto = objeto.transform.position;
            var col = objeto.GetComponentInChildren<Collider>();
            if (col != null) punto = col.bounds.center;
            for (int i = 0; i < 20; i++) { walker.LookAtPoint(punto); yield return null; }
            string aviso = ui.aviso;
            if (string.IsNullOrEmpty(aviso)) { Fallo("delante de «" + que + "» el juego no ofrece usar nada (a " + Vector3.Distance(juego.transform.position, punto).ToString("0.0") + " m)"); yield break; }
            if (rotuloEsperado != null && aviso != rotuloEsperado) Fallo("delante de «" + que + "» el rótulo es «" + aviso + "», no «" + rotuloEsperado + "»");
            yield return Pulsar(Key.E);
            Paso("usa «" + que + "» con [E] (rótulo «" + aviso + "»)");
        }

        /// <summary>Hilo vistas 2: cierra la vista abierta (la primera E completa el texto de Daniel; la siguiente, cierra).</summary>
        IEnumerator CerrarVista()
        {
            for (int i = 0; i < 4 && TheFog.Vistas.VistaFog.Abierta; i++) { yield return Pulsar(Key.E); yield return Esperar(0.6f); }
            Comprobar(!TheFog.Vistas.VistaFog.Abierta, "la vista se cierra con [E]", "la vista no se cierra con [E]");
        }

        IEnumerator Hasta(Func<bool> condicion, float limite, string que)
        {
            float t0 = Time.time;
            while (!condicion() && Time.time - t0 < limite) yield return null;
            Comprobar(condicion(), que + " (" + (Time.time - t0).ToString("0") + " s)", "no se cumple en " + limite.ToString("0") + " s: " + que);
        }

        T Unico<T>(Func<T, bool> cual) where T : Component
        {
            return FindObjectsByType<T>(FindObjectsInactive.Include).FirstOrDefault(cual);
        }

        // ------------------------------------------------------------ La partida

        IEnumerator Recorrido()
        {
            yield return new WaitForSecondsRealtime(1f);
            juego = FindAnyObjectByType<BosqueJuego>();
            if (juego == null) { informe.fallos.Add("No hay BosqueJuego en la escena"); yield break; }
            var arranque = TheFog.Partida.ArranquePartida.Instancia;
            if (arranque != null) arranque.ranura = "prueba_automatica_bosque";
            ui = juego.GetComponent<BosqueInterfaz>();
            walker = juego.GetComponent<EntornoWalker>();
            var c = GameObject.Find("CASA DE DANIEL"); var t = GameObject.Find("TORRE DE DANIEL");
            if (c == null || t == null || walker == null || ui == null) { informe.fallos.Add("Falta la casa, la torre, el EntornoWalker o la interfaz"); yield break; }
            casa = c.transform; torre = t.transform;
            Paso("escena: sin scripts perdidos = " + FindObjectsByType<Transform>(FindObjectsInactive.Include).All(x => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(x.gameObject) == 0)
                 + "; fondo del cuartel = " + MundoBosque.Fondo.ToString("0.0") + " m; Fred = " + (juego.Fred != null));
            var mando = Gamepad.current;
            Paso(mando == null ? "sin mando conectado" : "mando «" + mando.displayName + "» conectado (zona muerta " + TheFog.Puesto.PInput.ZonaMuerta + ")");
            var fred = juego.Fred;
            if (fred != null)
            {
                fred.AlGolpe += p =>
                {
                    golpes++;
                    golpePorMedir = golpes;
                    if (golpes == 1) tPrimerGolpe = Time.time; else if (golpes == 2) tSegundoGolpe = Time.time;
                    float d = Vector3.Distance(juego.transform.position, p);
                    informe.fred.Add(Reloj() + " golpe " + golpes + " en " + p.ToString("0.00") + ", a " + d.ToString("0.0") + " m de Daniel (dentro de casa: "
                                     + MundoBosque.DentroDeCasa(casa, juego.transform.position) + "); volumen que le llega ≈ " + Mathf.Clamp01(1f - (d - 1.5f) / 38.5f).ToString("0.00"));
                };
            }

            yield return Hasta(() => juego.FaseActual >= BosqueJuego.Fase.Diario && !Campo<bool>(juego, "bloqueado"), 40f, "la partida empieza y da el control");
            if (soloFinal) { yield return SoloElFinal(); yield break; }
            if (soloCamaras) { yield return SoloLasCamaras(); yield break; }

            // ---------------- Noche del 11: diario, mapa, walkie, informativo, cama
            // Los accesos de abajo no salen mientras dura la ayuda inicial de controles (16 s): se espera a que acabe.
            yield return Hasta(() => ui.accesos, 25f, "termina la ayuda inicial y salen los accesos de mapa, diario y walkie");
            yield return Foto("01_inicio_hud");
            Comprobar(!string.IsNullOrEmpty(ui.hora) && ui.accesos, "el HUD lleva brújula, hora (" + ui.hora + ") y los accesos de mapa, diario y walkie", "el HUD no tiene hora o accesos");

            // La pausa: Esc para el tiempo; «Salir del juego» pregunta antes, con Cancelar marcado; Esc devuelve la partida.
            // (Con el tiempo parado las esperas van por el reloj de verdad.)
            yield return Pulsar(Key.Escape); yield return new WaitForSecondsRealtime(0.6f);
            Comprobar(juego.EnPausa && ui.PausaAbierta == 1 && Time.timeScale == 0f, "[ESC] abre el menú de pausa y para el tiempo", "[ESC] no pausa (pantalla " + ui.PausaAbierta + ", tiempo " + Time.timeScale + ")");
            yield return Foto("01b_pausa");
            yield return Pulsar(Key.S); yield return new WaitForSecondsRealtime(0.3f);
            yield return Pulsar(Key.E); yield return new WaitForSecondsRealtime(0.5f);
            Comprobar(ui.PausaAbierta == 2, "«Salir del juego» pregunta antes de salir", "salir no pide confirmación (pantalla " + ui.PausaAbierta + ")");
            yield return Foto("01c_salir_del_juego");
            yield return Pulsar(Key.E); yield return new WaitForSecondsRealtime(0.4f);
            Comprobar(ui.PausaAbierta == 1, "Cancelar, que es lo marcado al abrir, vuelve al menú de pausa", "Cancelar no vuelve a la pausa (pantalla " + ui.PausaAbierta + ")");
            yield return Pulsar(Key.Escape); yield return new WaitForSecondsRealtime(0.4f);
            Comprobar(!juego.EnPausa && ui.PausaAbierta == 0 && Time.timeScale == 1f, "[ESC] reanuda la partida", "la partida no se reanuda (tiempo " + Time.timeScale + ")");
            yield return Pulsar(Key.J); yield return Esperar(1.2f);
            Comprobar(ui.Abierto == BosqueInterfaz.Modal.Diario, "[J] abre el diario", "[J] no abre el diario");
            yield return Foto("02_diario_p1");
            for (int i = 0; i < 3; i++) { yield return Pulsar(Key.D); yield return Esperar(0.6f); }
            yield return Foto("03_diario_p4_hoy");
            yield return Pulsar(Key.J); yield return Esperar(0.8f);
            Comprobar(ui.Abierto == BosqueInterfaz.Modal.Ninguno, "[J] cierra el diario", "el diario no se cierra con [J]");

            // El mapa: M abre, M cierra, y al cerrarlo Daniel vuelve a andar.
            yield return Pulsar(Key.M); yield return Esperar(1.2f);
            Comprobar(ui.Abierto == BosqueInterfaz.Modal.Mapa && walker.congelado, "[M] abre el mapa y Daniel queda quieto", "[M] no abre el mapa");
            yield return Foto("04_mapa");
            yield return Pulsar(Key.M); yield return Esperar(0.6f);
            Comprobar(ui.Abierto == BosqueInterfaz.Modal.Ninguno, "[M] cierra el mapa", "el mapa no se cierra con [M]");
            Vector3 antes = juego.transform.position;
            yield return IrA(EnCasa(-0.6f, -0.45f), "un paso tras cerrar el mapa");
            Comprobar(!walker.congelado && Vector3.Distance(antes, juego.transform.position) > 0.5f,
                "al cerrar el mapa el control vuelve a Daniel (anda " + Vector3.Distance(antes, juego.transform.position).ToString("0.0") + " m con la W)", "tras cerrar el mapa Daniel no se mueve");
            yield return Pulsar(Key.T); yield return Esperar(1.2f);
            Comprobar(ui.Abierto == BosqueInterfaz.Modal.Walkie, "[T] abre el walkie", "[T] no abre el walkie");
            yield return Foto("05_walkie");
            yield return Pulsar(Key.T); yield return Esperar(0.6f);

            // La tele: se mira con E y se deja de mirar con E. El informativo sigue de fondo.
            yield return IrA(EnCasa(PlantaCasa.AnteLaTele), "delante de la tele");
            yield return Usar(Unico<Accionable>(a => a.clave == "tele"), "la tele", BosqueGuion.RotTeleMirar);
            yield return Esperar(3f);
            yield return Foto("06_tele");
            yield return CerrarVista(); yield return Esperar(0.3f);     // Hilo vistas 2: la tele es una vista
            yield return Hasta(() => informe.subtitulos.Any(s => s.Contains("explosión en la mina de Valdara")), 150f, "el informativo da la explosión de la mina (antes de dormir)");
            yield return Esperar(1.2f);     // que el subtítulo acabe de entrar
            yield return Foto("07_noticia_explosion");
            yield return Hasta(() => informe.subtitulos.Any(s => s.Contains("cerrada temporalmente")), 40f, "el informativo dice que la mina queda cerrada temporalmente");
            yield return Hasta(() => Campo<bool>(juego, "puedeDormir"), 60f, "ya se puede acostar");
            yield return Ruta("ir a la cama", false, PorCasa(PlantaCasa.DelSalonALaCama));
            yield return Foto("08_rincon_de_dormir");
            yield return Usar(Unico<Accionable>(a => a.clave == "cama"), "la cama", BosqueGuion.RotCama);
            yield return Hasta(() => juego.FaseActual >= BosqueJuego.Fase.Madrugada && !Campo<bool>(juego, "bloqueado"), 120f, "se duerme y despierta de madrugada");
            Comprobar(!informe.subtitulos.Any(s => s.Contains("temblores")), "el informativo no habla de temblores", "el informativo sigue hablando de temblores");

            // ---------------- Madrugada del 12: el apagón
            var gen = FindAnyObjectByType<GeneradorBosque>();
            Comprobar(!juego.HayCorriente && gen != null && gen.luces.All(l => l == null || !l.enabled), "al despertar no hay corriente: las 10 luces están apagadas (hora " + juego.HoraTexto() + ")", "al despertar queda alguna luz encendida");
            yield return Esperar(4f);
            yield return Foto("09_despertar_apagon");
            yield return Ruta("ir al interruptor", false, PorCasa(PlantaCasa.DeLaCamaAlSalon, PlantaCasa.AnteElInterruptor));
            yield return Usar(Unico<Accionable>(a => a.clave == "interruptor"), "el interruptor", BosqueGuion.RotInterruptor);
            yield return Esperar(1.5f);
            yield return Foto("10_interruptor");
            yield return IrA(EnCasa(PlantaCasa.AnteLaVentana), "delante de la ventana");
            yield return Usar(Unico<Accionable>(a => a.clave == "ventana"), "la ventana", BosqueGuion.RotVentana);
            yield return Esperar(2.5f);
            yield return Foto("10b_ventana");
            yield return CerrarVista();     // Hilo vistas 2: la ventana es una vista; hasta cerrarla Daniel no anda
            yield return Hasta(() => Campo<bool>(juego, "comprobado"), 30f, "Daniel da el apagón por comprobado (interruptor y ventana)");
            yield return IrA(EnCasa(PlantaCasa.AnteLaTele), "rodear la mesa baja");
            yield return Ruta("ir a la mesilla", false, PorCasa(PlantaCasa.DelSalonALaCama));
            yield return IrA(EnCasa(PlantaCasa.AnteLaMesilla), "delante de la mesilla");
            yield return Usar(Unico<Recogible>(r => r.clave == "linterna"), "la linterna", BosqueGuion.RotLinterna);
            yield return Esperar(0.5f);
            Comprobar(juego.Tiene("linterna"), "lleva la linterna", "no ha cogido la linterna");
            yield return Ruta("ir a la puerta", false, PorCasa(PlantaCasa.DeLaCamaAlSalon, PlantaCasa.Entrada));
            var puerta = casa.GetComponentInChildren<PuertaAbatible>();
            if (puerta != null && !puerta.abierta)
            {
                // La hoja tiene que abrirse de lado, sobre una bisagra vertical: abierta mide de alto lo mismo que cerrada.
                // (Hasta el 27/11 giraba sobre el dintel y se levantaba como un portón; Daniel pasaba por debajo.)
                float altoCerrada = CajaMundo(puerta).size.y;
                yield return Usar(puerta, "la puerta del cuartel", "abrir");
                yield return Esperar(1.3f);
                var abiertaCaja = CajaMundo(puerta);
                Comprobar(puerta.Apertura > 0.99f && Mathf.Abs(abiertaCaja.size.y - altoCerrada) < 0.05f
                          && Vector3.Angle(puerta.transform.up, Vector3.up) < 1f,
                    "la puerta del cuartel se abre de lado, como una puerta (hoja de " + abiertaCaja.size.y.ToString("0.00") + " m de alto, abierta y cerrada)",
                    "la puerta no se abre como una puerta: la hoja mide " + altoCerrada.ToString("0.00") + " m de alto cerrada y " + abiertaCaja.size.y.ToString("0.00")
                    + " abierta, apertura " + puerta.Apertura.ToString("0.00") + ", bisagra inclinada " + Vector3.Angle(puerta.transform.up, Vector3.up).ToString("0") + " grados");
                yield return Foto("10b_puerta_abierta");
            }
            yield return Ruta("salir al porche", false, EnCasa(2.7f, 0.06f), EnCasa(4.6f, 0.06f), EnCasa(6.6f, 0.06f));
            Comprobar(!MundoBosque.DentroDeCasa(casa, juego.transform.position), "sale del cuartel por la puerta", "no consigue salir del cuartel");
            yield return Esperar(1f);
            yield return Foto("11_fuera_niebla");

            var bidon = Unico<Recogible>(r => r.clave == "garrafa");
            if (bidon == null) Fallo("no hay bidón de gasolina en la escena");
            else
            {
                yield return IrA(bidon.transform.position, "el bidón, junto a la furgoneta", false, 1.25f);
                yield return Usar(bidon, "el bidón de gasolina", BosqueGuion.RotBidon);
                yield return Esperar(0.5f);
                Comprobar(juego.Tiene("garrafa"), "lleva la gasolina", "no ha cogido el bidón");
            }
            if (gen == null) Fallo("no hay generador en la escena");
            else
            {
                yield return IrA(gen.transform.position, "el generador, en el costado del cuartel", false, 1.45f);
                yield return Foto("12_generador");
                yield return Usar(gen, "el generador (repostar)", BosqueGuion.RotGenRepostar);
                yield return Esperar(2.5f);
                Comprobar(gen.Repostado && !juego.Tiene("garrafa"), "el generador queda repostado y el bidón, gastado", "el generador no se ha repostado");
                for (int i = 0; i < 3 && !gen.enMarcha; i++) { yield return Usar(gen, "el generador (tirón " + (i + 1) + ")", BosqueGuion.RotGenArrancar); yield return Esperar(2.6f); }
                Comprobar(gen.enMarcha, "el generador arranca al tercer tirón", "el generador no arranca");
                yield return Hasta(() => Campo<bool>(juego, "lucesHechas"), 100f, "vuelve la luz a la casa y a la torre, y entra el aviso del cabo por el walkie");
                int enc = gen.luces.Count(l => l != null && l.enabled);
                Comprobar(enc == gen.luces.Length, "el generador alimenta " + enc + " de " + gen.luces.Length + " luces: " + string.Join(", ", gen.luces.Select(l => l.name)),
                    "solo se encienden " + enc + " de " + gen.luces.Length + " luces");
                yield return Foto("13_vuelve_la_luz");
            }

            // ---------------- El sendero hasta la torre grande, a pie
            float tSendero = Time.time; Vector3 p0 = juego.transform.position;
            yield return Ruta("volver al cruce", true, EnCasa(6.8f, 2.2f), Suelo(0f, 0f));
            yield return Foto("14_cruce_entrada_del_sendero");
            // Hilo sendero, 9/12/2026: el sendero nuevo, sin postes ni luces (los puntos son los de MundoBosque.SenderoTorre).
            var st = MundoBosque.SenderoTorre;
            Comprobar(juego.Tiene("linterna"), "lleva la linterna para el sendero", "va al sendero sin linterna");
            yield return Ruta("el sendero de la torre, primer tramo", true, Suelo(st[1].x, st[1].y));
            yield return Foto("15_sendero_primer_recodo");
            Comprobar(BosqueJuego.OscuridadDelBosque > 0.6f, "en el primer recodo el bosque está a oscuras (" + BosqueJuego.OscuridadDelBosque.ToString("0.00") + ")",
                "en el primer recodo el bosque no está a oscuras (" + BosqueJuego.OscuridadDelBosque.ToString("0.00") + ")");
            Comprobar(!BosqueJuego.ATientas, "con la linterna encendida Daniel no anda a tientas", "anda a tientas con la linterna encendida");
            yield return Ruta("el sendero de la torre, tramo del medio", true, Suelo((st[1].x + st[2].x) * 0.5f, (st[1].y + st[2].y) * 0.5f));
            yield return Foto("15b_sendero_medio_cercado");
            yield return Ruta("el sendero de la torre, segundo recodo", true, Suelo(st[2].x, st[2].y));
            yield return Foto("15c_sendero_segundo_recodo");
            yield return Ruta("el sendero de la torre, llegada", true, Suelo(st[3].x, st[3].y));
            Comprobar(BosqueJuego.OscuridadDelBosque < 0.2f, "en el claro de la torre vuelve a verse (" + BosqueJuego.OscuridadDelBosque.ToString("0.00") + ")",
                "el claro de la torre sigue a oscuras (" + BosqueJuego.OscuridadDelBosque.ToString("0.00") + ")");
            yield return Foto("16_torre_desde_el_sendero");
            Paso("del cuartel al pie de la torre: " + (Time.time - tSendero).ToString("0") + " s corriendo; " + Vector3.Distance(p0, juego.transform.position).ToString("0") + " m en línea recta");
            yield return SubirALaTorre();
            Comprobar(MundoBosque.EnCabina(torre, juego.transform.position), "Daniel está dentro de la cabina, a " + (juego.transform.position.y - torre.position.y).ToString("0.0") + " m sobre el pie de la torre", "no consigue entrar en la cabina de la torre");
            yield return Foto("17_cabina");

            // ---------------- La emisora y las cámaras
            yield return Usar(juego.radioTorre, "la emisora de la torre");
            yield return Hasta(() => juego.FaseActual >= BosqueJuego.Fase.Llamada, 20f, "empieza la llamada del cabo Salcedo");
            yield return Esperar(25f);
            yield return Foto("18_llamada");
            yield return Hasta(() => juego.FaseActual >= BosqueJuego.Fase.Vigilancia, 170f, "acaba la llamada y queda el encargo: comprobar el camino de Valdara");
            Comprobar(informe.subtitulos.Any(s => s.Contains("Mira si el camino de Valdara sigue abierto")), "el cabo pide comprobar el camino de Valdara", "el cabo no pide comprobar el camino");
            Comprobar(!informe.subtitulos.Any(s => s.Contains("De madrugada") || s.Contains("explosión en la mina. De")), "el cabo no presenta la explosión como algo de esta madrugada", "el cabo sigue situando la explosión de madrugada");
            yield return TramoDeLaTablet();

            // ---------------- Vuelta al cuartel, a pie
            float tVuelta = Time.time;
            yield return BajarDeLaTorre();
            if (juego.transform.position.y - torre.position.y > 1.5f)
            {
                yield return Foto("fallo_bajada_de_la_torre");
                Fallo("Daniel no puede bajar de la torre: se deja la prueba aquí (el resto del recorrido no se ha probado en esta pasada)");
                yield break;
            }
            var sv = MundoBosque.SenderoTorre;   // hilo sendero: la vuelta, por el sendero nuevo
            yield return Ruta("el sendero de vuelta", true, Suelo(sv[3].x, sv[3].y), Suelo(sv[2].x, sv[2].y));
            yield return Foto("24_vuelta_a_oscuras_y_niebla");
            yield return Ruta("el sendero de vuelta", true, Suelo(sv[1].x, sv[1].y), Suelo(0f, 0f), EnCasa(6.8f, 0.06f));
            yield return Foto("25_cuartel_desde_el_cruce");
            Paso("de la cabina a la puerta del cuartel: " + (Time.time - tVuelta).ToString("0") + " s");
            yield return EntrarYEsperarAFred(puerta);
        }

        /// <summary>
        /// La primera vigilancia con la tablet: el aviso de que algo ha cambiado, cogerla del banco, buscar la cámara
        /// del camino y reportar (el encargo del cabo), reportar a quien está parado en la pista, un parte en falso, la
        /// pestaña de avisos, las pilas, guardarla y volver a abrirla con C. Vuelca además lo que ve cada cámara, sin interfaz.
        /// </summary>
        IEnumerator TramoDeLaTablet()
        {
            var fred = juego.Fred;
            var puesto = FindAnyObjectByType<MonitorCamaras>();
            if (puesto == null || puesto.camaras == null) { Fallo("no hay puesto de cámaras en la escena"); yield break; }
            yield return Hasta(() => juego.AvisosTablet.Count > 0, 15f, "la tablet avisa de que algo ha cambiado en una cámara");
            yield return Esperar(0.5f);
            Comprobar(fred == null || fred.estado == FredLlegada.Estado.EnCamara, "con el aviso hay alguien parado en la pista de la mina",
                "tras el aviso no hay nadie en la pista de la mina (Fred está " + (fred != null ? fred.estado.ToString() : "ausente") + ")");
            Comprobar(!juego.TieneTablet, "la tablet sigue en el banco hasta que Daniel la coge", "Daniel lleva la tablet sin haberla cogido");
            yield return Usar(puesto, "la tablet de las cámaras, en el banco", BosqueGuion.RotTabletCoger);
            yield return Esperar(1.5f);
            Comprobar(juego.TieneTablet && ui.Abierto == BosqueInterfaz.Modal.Monitor, "Daniel se lleva la tablet y se abre en la pestaña de cámaras", "la tablet no se coge o no se abre");
            yield return Foto("19_tablet_sendero");
            yield return VolcarCamaras(puesto);

            // El encargo: buscar el camino de Valdara y reportar. Mirar no basta.
            yield return ElegirCamara(puesto, puesto.camValdara, "el camino de Valdara");
            yield return Esperar(4f);
            yield return Foto("20_tablet_camino_de_valdara");
            Comprobar(!juego.CaminoComprobado, "mirar la cámara del camino no basta: el encargo pide reportar", "el encargo se cumple solo con mirar la cámara");
            yield return Pulsar(Key.Space); yield return Esperar(0.4f);
            yield return Foto("20b_tablet_anotando");
            yield return Esperar(1.6f);
            Comprobar(juego.CaminoComprobado, "[ESPACIO] en la cámara del camino da el parte: encargo cumplido", "reportar en la cámara del camino no cumple el encargo");
            yield return Foto("20c_tablet_parte_anotado");

            // Quien está parado en la pista de la mina: tampoco se anota solo.
            yield return ElegirCamara(puesto, puesto.camMina, "la pista de la mina");
            yield return Esperar(2f);
            yield return Foto("21_tablet_pista_de_la_mina");
            Comprobar(!juego.ObservoLaPista, "ver a alguien en la pista no lo anota: hay que reportarlo", "la figura de la pista se anota sola");
            yield return Pulsar(Key.Space); yield return Esperar(2f);
            Comprobar(juego.ObservoLaPista, "[ESPACIO] con alguien en la pista de la mina lo deja anotado", "reportar con Fred en la pista no lo anota");
            yield return Foto("22_tablet_alguien_en_la_pista");

            // Un parte en falso, en una cámara donde no pasa nada.
            int otra = 0;
            while (otra < puesto.camaras.Length - 1 && (otra == puesto.camValdara || otra == puesto.camMina)) otra++;
            int enFalso = juego.PartesEnFalso;
            yield return ElegirCamara(puesto, otra, "una cámara sin novedad");
            yield return Pulsar(Key.Space); yield return Esperar(2f);
            Comprobar(juego.PartesEnFalso == enFalso + 1, "reportar donde no hay nada queda «sin confirmar»", "un parte en falso no se cuenta");
            yield return Foto("23_tablet_sin_confirmar");

            // La pestaña de avisos y las pilas.
            yield return Pulsar(Key.D); yield return Esperar(1f);
            yield return Foto("23b_tablet_avisos");
            var avisos = juego.AvisosTablet;
            Comprobar(avisos.Count >= 4 && avisos.All(a => !string.IsNullOrEmpty(a.hora)),
                "la pestaña Avisos guarda cada cosa con su hora: " + string.Join(" | ", avisos.Select(a => a.hora + " " + a.texto)), "faltan avisos en la tablet (hay " + avisos.Count + ")");
            Comprobar(juego.Pilas < 0.94f && juego.Pilas > 0.5f, "las pilas bajan despacio con la tablet abierta (quedan al " + (juego.Pilas * 100f).ToString("0.0") + " %)",
                "las pilas no bajan o se agotan (" + (juego.Pilas * 100f).ToString("0.0") + " %)");
            yield return Pulsar(Key.A); yield return Esperar(0.5f);

            // Guardarla con el parte dado: toca volver. Y ya no hay nadie en la pista.
            yield return Pulsar(Key.Escape); yield return Esperar(2.5f);
            Comprobar(ui.Abierto == BosqueInterfaz.Modal.Ninguno && juego.FaseActual == BosqueJuego.Fase.Vuelta, "al guardar la tablet con el parte dado toca volver al cuartel",
                "tras la tablet la partida no pasa a la vuelta (fase " + juego.FaseActual + ", pantalla " + ui.Abierto + ")");
            Comprobar(fred == null || fred.estado == FredLlegada.Estado.Oculto, "al dejar las cámaras ya no hay nadie en la pista", "Fred sigue a la vista tras guardar la tablet");
            yield return Foto("23c_hud_con_la_tablet");

            // Es portátil: se abre con C sin tocar el banco, y con C se guarda.
            yield return Pulsar(Key.C); yield return Esperar(1f);
            Comprobar(ui.Abierto == BosqueInterfaz.Modal.Monitor && walker.congelado, "[C] abre la tablet sin tocar el banco, y Daniel queda quieto", "[C] no abre la tablet");
            yield return Pulsar(Key.C); yield return Esperar(0.8f);
            Comprobar(ui.Abierto == BosqueInterfaz.Modal.Ninguno, "[C] la guarda", "la tablet no se guarda con [C]");
        }

        /// <summary>Baja por la lista de cámaras con la S hasta la que se pide.</summary>
        IEnumerator ElegirCamara(MonitorCamaras puesto, int objetivo, string que)
        {
            for (int i = 0; i < puesto.camaras.Length && juego.CamaraActual != objetivo; i++) { yield return Pulsar(Key.S); yield return Esperar(0.4f); }
            Comprobar(juego.CamaraActual == objetivo, "[S] lleva la lista hasta " + que, "con [S] no se llega a " + que + " (se queda en la cámara " + juego.CamaraActual + ")");
        }

        /// <summary>
        /// Lo que ve cada cámara de la tablet en este momento, a 960 × 540, sin interfaz y sin el aclarado de la pantalla
        /// (cam1_sendero.png, cam2_camino_de_valdara.png…): para revisar encuadres y lo que da la noche de verdad.
        /// </summary>
        IEnumerator VolcarCamaras(MonitorCamaras puesto)
        {
            yield return new WaitForEndOfFrame();
            var rt = new RenderTexture(960, 540, 24);
            var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            for (int i = 0; i < puesto.camaras.Length; i++)
            {
                var cam = puesto.camaras[i];
                if (cam == null) continue;
                var antes = cam.targetTexture; bool encendida = cam.enabled;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply();
                RenderTexture.active = null;
                cam.targetTexture = antes; cam.enabled = encendida;
                string nombre = "cam" + (i + 1) + "_" + (i < BosqueGuion.CamarasNombres.Length ? BosqueGuion.CamarasNombres[i] : cam.name).ToLowerInvariant().Replace(' ', '_');
                File.WriteAllBytes(Carpeta + "/" + nombre + ".png", tex.EncodeToPNG());
                Paso("cámara volcada sin interfaz: " + nombre + " (en " + cam.transform.position.ToString("0.0") + ")");
            }
            Destroy(tex); rt.Release(); Destroy(rt);
        }

        /// <summary>Variante corta: salta con F9 y F8 a la cabina con la llamada hecha. Solo para repetir el tramo de la tablet.</summary>
        IEnumerator SoloLasCamaras()
        {
            Paso("ATAJOS: F9 (dormir) y F8 (en la cabina con la llamada del cabo hecha). Esta variante no prueba el recorrido.");
            yield return Pulsar(Key.F9);
            yield return Hasta(() => juego.FaseActual >= BosqueJuego.Fase.Madrugada && !Campo<bool>(juego, "bloqueado"), 120f, "despierta de madrugada");
            yield return Esperar(2f);
            yield return Pulsar(Key.F8);
            yield return Esperar(3f);
            Comprobar(juego.FaseActual == BosqueJuego.Fase.Vigilancia && MundoBosque.EnCabina(torre, juego.transform.position),
                "F8 deja a Daniel en la cabina con el encargo de las cámaras", "F8 no ha funcionado (fase " + juego.FaseActual + ", en " + juego.transform.position.ToString("0.0") + ")");
            yield return Foto("17_cabina");
            yield return TramoDeLaTablet();
        }

        /// <summary>Variante corta: salta con F12 a la puerta del cuartel con el encargo hecho. Solo para repetir el final.</summary>
        IEnumerator SoloElFinal()
        {
            Paso("ATAJOS: F9 (dormir) y F12 (ante el cuartel con el encargo hecho). Esta variante no prueba el recorrido.");
            yield return Pulsar(Key.F9);
            yield return Hasta(() => juego.FaseActual >= BosqueJuego.Fase.Madrugada && !Campo<bool>(juego, "bloqueado"), 120f, "despierta de madrugada");
            yield return Esperar(2f);
            yield return Pulsar(Key.F12);
            yield return Esperar(2f);
            Comprobar(juego.FaseActual == BosqueJuego.Fase.Vuelta, "F12 deja la partida en la vuelta", "F12 no ha funcionado");
            yield return Foto("25_cuartel_desde_el_cruce");
            yield return EntrarYEsperarAFred(casa.GetComponentInChildren<PuertaAbatible>());
        }

        Vector3 Suelo(float x, float z) { return new Vector3(x, MundoBosque.Altura(new Vector2(x, z)) + 0.2f, z); }

        // La escalera de la torre, medida en la malla (peldaños de Cube_046), en coordenadas locales de la torre:
        // primer tramo en x = -5,1 subiendo hacia -z; descansillo; segundo tramo en z = -4,6 hacia +x; descansillo;
        // tercer tramo en x = +5 hacia +z; pasarela en z = 4,6 hasta la puerta de la cabina (x de -3,1 a -2).
        IEnumerator SubirALaTorre()
        {
            yield return Ruta("llegar al pie de la escalera", false, EnTorre(-7.6f, 0.3f, 3.9f), EnTorre(-5.1f, 0.3f, 3.3f));
            yield return Foto("16b_pie_de_la_escalera");
            yield return Ruta("subir el primer tramo", false, EnTorre(-5.05f, 4.6f, -3.9f), EnTorre(-4.95f, 4.9f, -4.65f));
            yield return Ruta("subir el segundo tramo", false, EnTorre(3.5f, 11.2f, -4.5f), EnTorre(4.95f, 12.0f, -4.45f));
            yield return Ruta("subir el tercer tramo", false, EnTorre(4.95f, 17.3f, 2.9f), EnTorre(4.9f, 18.0f, 4.6f));
            yield return Ruta("la pasarela hasta la puerta", false, EnTorre(-2.55f, 18.0f, 4.75f));
            var puertaCabina = torre.GetComponentInChildren<PuertaAbatible>();
            if (puertaCabina != null && !puertaCabina.abierta) { yield return Usar(puertaCabina, "la puerta de la cabina", "abrir"); yield return Esperar(1.3f); }
            yield return Ruta("entrar en la cabina hasta el banco", false, EnTorre(-2.55f, 18.0f, 2.8f), EnTorre(0.2f, 18.0f, -1.6f));
        }

        IEnumerator BajarDeLaTorre()
        {
            yield return Ruta("salir de la cabina", false, EnTorre(-2.55f, 18.0f, 2.8f), EnTorre(-2.55f, 18.0f, 4.75f), EnTorre(4.9f, 18.0f, 4.6f));
            yield return Ruta("bajar el tercer tramo", false, EnTorre(4.95f, 17.3f, 2.9f), EnTorre(4.95f, 12.0f, -4.45f));
            yield return Ruta("bajar el segundo tramo", false, EnTorre(3.5f, 11.2f, -4.5f), EnTorre(-4.95f, 4.9f, -4.65f));
            yield return Ruta("bajar el primer tramo", false, EnTorre(-5.05f, 4.6f, -3.9f), EnTorre(-5.1f, 0.3f, 3.3f), EnTorre(-7.6f, 0.3f, 3.9f));
            Comprobar(juego.transform.position.y - torre.position.y < 1.5f, "baja de la torre por la escalera", "no consigue bajar de la torre");
        }

        IEnumerator EntrarYEsperarAFred(PuertaAbatible puerta)
        {
            var fred = juego.Fred;
            yield return IrA(EnCasa(3.4f, 0.06f), "el porche, ante la puerta");
            if (puerta != null && !puerta.abierta) { yield return Usar(puerta, "la puerta del cuartel", "abrir"); yield return Esperar(1.3f); }
            vigilarFred = true;
            yield return Ruta("entrar en el cuartel", false, EnCasa(1.0f, 0.06f), EnCasa(-0.9f, -0.5f));
            yield return Hasta(() => juego.FaseActual == BosqueJuego.Fase.Fred, 15f, "al entrar, Daniel cierra por dentro");
            yield return Esperar(1.5f);
            Comprobar(puerta != null && !puerta.abierta && puerta.bloqueada, "la puerta del cuartel queda cerrada por dentro", "la puerta no ha quedado cerrada");
            PrepararMedidasDeFred(fred, puerta);
            for (int i = 0; i < 30; i++) { walker.LookAtPoint(casa.TransformPoint(MundoBosque.LocalPuerta)); yield return null; }
            yield return Foto("26_dentro_puerta_cerrada");
            yield return Hasta(() => fred == null || fred.LlegadaIniciada, 30f, "Fred se pone en camino");
            if (fred != null)
            {
                informe.fred.Add(Reloj() + " sale de " + fred.transform.position.ToString("0.0") + ", a " + Vector3.Distance(fred.transform.position, fred.espera.position).ToString("0") + " m de la puerta");
                yield return Esperar(12f);
                yield return FotoExterior("27_fred_por_el_sendero", fred.transform.position + Vector3.up * 1.1f, 9f);
            }
            {
                // Mientras llega y llama; al primer golpe, dos fotos de cerca desde fuera (una por cada lado).
                float t0 = Time.time; bool retratado = false;
                while (!juego.FredEspera && Time.time - t0 < 150f)
                {
                    if (!retratado && golpes >= 1 && fred != null)
                    {
                        retratado = true;
                        yield return FotoExterior("27b_fred_llama", fred.contacto.position + Vector3.down * 0.3f, 2.6f);
                        yield return FotoExterior("27c_fred_llama_del_otro_lado", fred.contacto.position + Vector3.down * 0.3f, 2.6f, -0.55f);
                    }
                    yield return null;
                }
                Comprobar(juego.FredEspera, "Fred llama y espera (" + (Time.time - t0).ToString("0") + " s)", "no se cumple en 150 s: Fred llama y espera");
            }
            yield return Esperar(1.5f);
            if (fred != null)
            {
                float d = Vector3.Distance(fred.transform.position, fred.espera.position);
                float brazo = Vector3.Distance(new Vector3(fred.transform.position.x, fred.contacto.position.y, fred.transform.position.z), fred.contacto.position);
                informe.fred.Add(Reloj() + " espera en " + fred.transform.position.ToString("0.00") + ", a " + d.ToString("0.00") + " m del punto acordado; la hoja le queda a " + brazo.ToString("0.00")
                                 + " m; lo más dentro que ha llegado: x local " + fredMasDentro.ToString("0.00") + " (la cara de fuera de la hoja está en 1,99)");
                Comprobar(golpes == 2, "Fred da exactamente dos golpes (separados " + (tSegundoGolpe - tPrimerGolpe).ToString("0.00") + " s)", "Fred ha dado " + golpes + " golpes, no dos");
                Comprobar(fred.Esperando && d < 0.15f, "Fred se queda esperando en su punto del porche", "Fred no está esperando en su punto (a " + d.ToString("0.00") + " m, estado " + fred.estado + ")");
                Comprobar(fredMasDentro > 2.2f, "Fred no atraviesa la puerta: no pasa de x local " + fredMasDentro.ToString("0.00"), "Fred se mete en la hoja o en la casa (x local " + fredMasDentro.ToString("0.00") + ")");
                Comprobar(!fred.Llegar(), "pedir la llegada otra vez no hace nada: Fred llega una sola vez", "la llegada de Fred se puede lanzar dos veces");
                yield return Esperar(1f);
                Comprobar(golpes == 2 && fred.Esperando, "tras el segundo intento sigue esperando, sin más golpes", "el segundo intento ha cambiado algo");
                yield return FotoExterior("28_fred_espera_en_el_porche", fred.transform.position + Vector3.up * 1.1f, 4.2f);
                yield return FotoExterior("28b_fred_espera_de_cerca", fred.transform.position + Vector3.up * 1.0f, 2.4f, -0.3f);
            }
            for (int i = 0; i < 30; i++) { walker.LookAtPoint(casa.TransformPoint(MundoBosque.LocalPuerta)); yield return null; }
            yield return Foto("29_dentro_llaman_a_la_puerta");
            yield return Esperar(8f);
            Comprobar(fred == null || fred.Esperando, "pasados unos segundos Fred sigue en el porche", "Fred ha dejado de esperar");
            if (fred != null && fredAnim != null && hayHoja)
            {
                // El personaje: que la mano llegue a la madera en los dos golpes y nada suyo la atraviese.
                float desvio = Vector3.Distance(Vector3.ProjectOnPlane(manoDondeGolpe[0] - fred.contacto.position, casa.right), Vector3.zero);
                informe.fred.Add("personaje: estados del Animator " + string.Join(" → ", estadosFred) + "; al dar cada golpe la mano queda a " + Mm(manoEnGolpe[0]) + " y " + Mm(manoEnGolpe[1])
                                 + " de la cara de fuera de la hoja (el primero, a " + (desvio * 100f).ToString("0.0") + " cm del punto acordado); lo más que se arrima la mano en la llamada y la espera: " + Mm(manoMasDentro)
                                 + "; lo más que se arrima cualquier parte del cuerpo: " + Mm(cuerpoMasDentro) + "; esperando, su punto más bajo queda entre " + (pieMin * 100f).ToString("0.0") + " y "
                                 + (pieMax * 100f).ToString("0.0") + " cm sobre lo que pisa");
                string orden = string.Join(">", estadosFred);
                Comprobar(orden.Contains("Andar") && orden.IndexOf("Andar") < orden.IndexOf("Llamar") && orden.IndexOf("Llamar") < orden.LastIndexOf("Esperar"),
                    "el Animator de Fred pasa por andar, llamar y esperar (" + string.Join(" → ", estadosFred) + ")", "el Animator de Fred no sigue el orden andar → llamar → esperar: " + string.Join(" → ", estadosFred));
                bool llega = !float.IsNaN(manoEnGolpe[0]) && !float.IsNaN(manoEnGolpe[1]) && manoEnGolpe[0] > -0.015f && manoEnGolpe[0] < 0.035f && manoEnGolpe[1] > -0.015f && manoEnGolpe[1] < 0.035f;
                Comprobar(llega, "la mano de Fred llega a la hoja en los dos golpes (queda a " + Mm(manoEnGolpe[0]) + " y " + Mm(manoEnGolpe[1]) + " de la madera)",
                    "la mano de Fred no da en la hoja al golpear: queda a " + Mm(manoEnGolpe[0]) + " y " + Mm(manoEnGolpe[1]) + " de la madera");
                if (fred.TienePuno)
                    Comprobar(punoEnGolpe[0] > 0.9f && punoEnGolpe[1] > 0.9f,
                        "Fred da los dos golpes con el puño cerrado (la forma «Puno» de su malla, al " + (punoEnGolpe[0] * 100f).ToString("0") + " % y al " + (punoEnGolpe[1] * 100f).ToString("0") + " %)",
                        "Fred llama con la mano abierta: en los golpes su malla lleva la forma «Puno» al " + (punoEnGolpe[0] * 100f).ToString("0") + " % y al " + (punoEnGolpe[1] * 100f).ToString("0")
                        + " % (algo la pisa después de FredLlegada.LateUpdate, o el puño no llega a tiempo)");
                else
                    Comprobar(false, "", "la malla de Fred no trae la forma «Puno»: llama con la mano abierta (tools/fred_puno.py, tools/fred_exportar.py y THE FOG → Fred → 1)");
                Comprobar(manoMasDentro > -0.015f, "la mano no atraviesa la hoja (lo más que se arrima: " + Mm(manoMasDentro) + ")", "la mano de Fred atraviesa la hoja: " + Mm(manoMasDentro));
                Comprobar(cuerpoMasDentro > -0.015f, "ni el brazo ni el cuerpo de Fred se meten en la hoja (lo más: " + Mm(cuerpoMasDentro) + ")", "alguna parte de Fred se mete en la hoja: " + Mm(cuerpoMasDentro));
                Comprobar(pieMin > -0.03f && pieMax < 0.04f, "esperando, Fred pisa las tablas (su punto más bajo, entre " + (pieMin * 100f).ToString("0.0") + " y " + (pieMax * 100f).ToString("0.0") + " cm)",
                    "esperando, Fred flota o se hunde: su punto más bajo queda entre " + (pieMin * 100f).ToString("0.0") + " y " + (pieMax * 100f).ToString("0.0") + " cm sobre lo que pisa");
            }

            yield return LaPuerta(fred, puerta);
        }

        /// <summary>
        /// La conversación con Fred y lo que Daniel decide. Por defecto le abre; con la variable de entorno BOSQUE_FRED se
        /// prueban las otras salidas: «manta», «no» (no abrir) y «nada» (no ir a la puerta).
        /// </summary>
        IEnumerator LaPuerta(FredLlegada fred, PuertaAbatible puerta)
        {
            string plan = (Environment.GetEnvironmentVariable("BOSQUE_FRED") ?? "abrir").Trim().ToLowerInvariant();
            Paso("lo que prueba esta pasada en la puerta: " + plan);
            if (plan == "nada")
            {
                yield return Hasta(() => golpes >= 4 || fred == null, 70f, "sin contestar, Fred vuelve a dar dos golpes");
                yield return Hasta(() => juego.Decision == BosqueJuego.DecisionFred.Rechazado, 70f, "y, si sigue sin respuesta, se marcha: cuenta como no abrir");
                yield return Hasta(() => fred == null || fred.estado == FredLlegada.Estado.Oculto, 70f, "Fred se va por el camino de Valdara y deja de verse");
            }
            else
            {
                yield return IrA(EnCasa(0.9f, 0.06f), "la puerta, por dentro");
                yield return Usar(puerta, "la puerta, con Fred esperando", "abrir");
                yield return Hasta(() => juego.Conversando, 3f, "al ir a la puerta empieza la conversación con Fred");
                Comprobar(puerta != null && !puerta.abierta && walker.sinMover && !walker.congelado, "hablando, la puerta sigue cerrada y Daniel mira pero no anda",
                    "al hablar la puerta se abre o Daniel no queda como debe (sinMover " + walker.sinMover + ", congelado " + walker.congelado + ")");
                yield return Hasta(() => juego.OpcionesDeFred != null, 45f, "tras la apertura sale la lista de opciones");
                Comprobar(informe.subtitulos.Any(s => s.Contains("corteza al pan")), "Fred se da a conocer con la frase del pan", "no ha salido la frase del pan");
                yield return Foto("29b_opciones");
                bool hayPista = juego.OpcionesDeFred != null && juego.OpcionesDeFred.Contains(BosqueGuion.OpLaPista);
                Comprobar(hayPista == juego.ObservoLaPista,
                    juego.ObservoLaPista ? "como Daniel reportó a la figura con la tablet, puede preguntarle a Fred por la pista de la mina" : "sin haber reportado a la figura, la pregunta de la pista no sale",
                    "la pregunta de la pista " + (hayPista ? "sale sin haber reportado a la figura" : "no sale aunque Daniel reportó a la figura"));
                yield return ElegirOpcion(BosqueGuion.OpDeDonde);
                yield return Hasta(() => juego.OpcionesDeFred != null, 45f, "tras la respuesta vuelve la lista");
                Comprobar(juego.OpcionesDeFred != null && !juego.OpcionesDeFred.Contains(BosqueGuion.OpDeDonde), "la pregunta hecha ya no está en la lista", "la pregunta hecha se puede repetir");
                if (hayPista)
                {
                    yield return ElegirOpcion(BosqueGuion.OpLaPista);
                    yield return Hasta(() => juego.OpcionesDeFred != null, 45f, "tras la pregunta de la pista vuelve la lista");
                }
                int op = plan == "manta" ? BosqueGuion.OpManta : plan == "no" ? BosqueGuion.OpNoAbrir : BosqueGuion.OpAbrir;
                var esperada = op == BosqueGuion.OpManta ? BosqueJuego.DecisionFred.Manta : op == BosqueGuion.OpNoAbrir ? BosqueJuego.DecisionFred.Rechazado : BosqueJuego.DecisionFred.Acogido;
                yield return Foto("29c_decisiones");
                yield return ElegirOpcion(op);
                yield return Hasta(() => juego.Decision == esperada, 5f, "queda decidido: " + esperada);
                if (op == BosqueGuion.OpAbrir)
                {
                    yield return Hasta(() => puerta != null && puerta.abierta, 15f, "Fred se aparta y la puerta se abre");
                    Comprobar(fred == null || fred.estado == FredLlegada.Estado.Apartado, "Fred ha dado unos pasos atrás: la hoja, que abre hacia fuera, no le da",
                        "Fred no se ha apartado de la hoja (está " + (fred != null ? fred.estado.ToString() : "") + ")");
                    yield return Esperar(2.2f);
                    yield return Foto("29d_puerta_abierta_fred_delante");
                    yield return Hasta(() => fred == null || fred.estado == FredLlegada.Estado.Dentro, 20f, "Fred entra");
                    yield return Esperar(2.5f);
                    Comprobar(puerta != null && !puerta.abierta && puerta.bloqueada, "con Fred dentro la puerta vuelve a quedar cerrada", "la puerta no ha quedado cerrada con Fred dentro");
                    if (fred != null)
                    {
                        float d = Vector3.Distance(fred.transform.position, juego.transform.position);
                        Comprobar(MundoBosque.DentroDeCasa(casa, fred.transform.position) && d > 0.6f, "Fred está dentro del cuartel, junto a la estufa, a " + d.ToString("0.0") + " m de Daniel",
                            "Fred no ha quedado bien dentro (en local " + casa.InverseTransformPoint(fred.transform.position).ToString("0.00") + ", a " + d.ToString("0.0") + " m de Daniel)");
                    }
                    yield return Foto("29e_fred_junto_a_la_estufa");
                }
                else if (op == BosqueGuion.OpManta)
                {
                    yield return Hasta(() => fred == null || fred.estado == FredLlegada.Estado.Marchando || fred.estado == FredLlegada.Estado.Oculto, 45f, "con la manta, Fred tarda un poco y se marcha");
                    if (fred != null && fred.estado == FredLlegada.Estado.Marchando) { yield return Esperar(4f); yield return FotoExterior("29d_fred_se_marcha", fred.transform.position + Vector3.up * 1.1f, 6f); }
                }
                else
                {
                    yield return Hasta(() => golpes >= 4 || fred == null, 25f, "Fred vuelve a llamar una vez");
                    yield return Ruta("la radio del escritorio", false, EnCasa(PlantaCasa.AnteElInterruptor), EnCasa(PlantaCasa.AnteElEscritorio));
                    yield return Usar(juego.radioCasa, "la radio de casa");
                    yield return Hasta(() => fred == null || fred.estado == FredLlegada.Estado.Oculto, 60f, "mientras Daniel prueba la radio, Fred se marcha");
                }
            }
            yield return Hasta(() => juego.EntradasDelDiario.Any(e => e.fecha == BosqueGuion.DiarioPuertaFecha), 150f, "Daniel apunta lo de la puerta en el diario");
            var entrada = juego.EntradasDelDiario.FirstOrDefault(e => e.fecha == BosqueGuion.DiarioPuertaFecha);
            Paso("diario, «" + BosqueGuion.DiarioPuertaFecha + "»: " + (entrada.texto ?? "").Replace("\n\n", " / "));
            yield return Hasta(() => juego.FaseActual == BosqueJuego.Fase.Fin, 60f, "la entrega acaba tras la decisión");
            yield return Esperar(7f);
            yield return Foto("30_final");
            yield return LosDias(puerta);   // Hilo integración: y sigue la partida por días hasta el final de la demo
        }

        // Hilo integración: tras la tarjeta de Fred, la partida por días (motor de partida) hasta el final de la demo.
        // En cada carta elige la primera opción que se pueda; en la puerta va andando, usa la puerta, mira por la mirilla y
        // abre si cabe (si no, no abre); las madrugadas las pasa con E. Comprueba el puente con la conversación de Fred, el
        // orden de días y fases y que se llega a la tarjeta final.
        IEnumerator LosDias(PuertaAbatible puerta)
        {
            if (!juego.PartidaLista) { Paso("sin motor de partida (falta integracion.json o las cartas): la entrega acaba en la tarjeta"); yield break; }
            BosqueJuego.CabanaSinViaje = true;   // Hilo cabaña: esta prueba no baja al pueblo; sin esto la mañana esperaría a la furgoneta
            yield return Pulsar(Key.E);
            yield return Hasta(() => juego.EnDias, 25f, "tras la tarjeta de Fred empieza la partida por días");
            var motor = TheFog.Partida.ArranquePartida.Motor;
            if (motor == null) { Fallo("no hay motor de partida en la escena"); yield break; }
            var fredMotor = motor.Estado.Vecino("fred");
            bool acogido = juego.Decision == BosqueJuego.DecisionFred.Acogido;
            Comprobar(fredMotor != null && fredMotor.Dentro == acogido, "el motor conserva si Fred entró al cuartel",
                "el estado de Fred dentro del cuartel no coincide con la decisión");
            if (juego.Decision == BosqueJuego.DecisionFred.Manta)
                Comprobar(motor.Estado.Cumple("bandera:fred_manta"), "el motor registra la manta", "el motor no registra la manta");
            Comprobar(motor.Estado.CartaVista("fred_porche"), "la carta fred_porche queda vista: no saldrá repetida", "la carta fred_porche no queda vista");
            var fases = new List<string>();
            var vistos = new HashSet<object>();
            int cartas = 0, puertas = 0, madrugadas = 0;
            bool fotoCarta = false, fotoPuerta = false, fotoMirilla = false, fotoMadrugada = false, fotoFase = false;
            for (float t0 = Time.time; !juego.FinDeLaDemo && Time.time - t0 < 1500f; )
            {
                var p = juego.PasoActual;
                var pan = juego.Pantalla;
                if (p != null && vistos.Add(p))
                {
                    if (p.tipo == TipoPaso.Fase) { fases.Add(p.dia + ":" + p.fase); Paso("fase del motor: día " + p.dia + ", " + p.fase); }
                    if (p.tipo == TipoPaso.Carta) { cartas++; Paso("carta: " + p.carta.id); if (p.carta.id == "fred_porche") Fallo("sale la carta fred_porche después de la conversación"); }
                    if (p.tipo == TipoPaso.Madrugada) madrugadas++;
                }
                if (!fotoFase && p != null && p.tipo == TipoPaso.Fase && ui.negro > 0.9f) { fotoFase = true; yield return Esperar(1f); yield return Foto("31_dias_titulo_fase"); }
                if (pan != null && pan.Abierta)
                {
                    yield return Esperar(0.8f);
                    if (pan.EsperandoEleccion)
                    {
                        int elegir = -1;
                        if (pan.ModoActual == TheFog.Integracion.PantallaPartida.Modo.Carta)
                        {
                            if (!fotoCarta) { fotoCarta = true; yield return Foto("32_dias_carta"); }
                            for (int i = 0; i < pan.Opciones && elegir < 0; i++) if (pan.Disponible(i)) elegir = i;
                        }
                        else if (pan.Mirilla == null) { if (!fotoPuerta) { fotoPuerta = true; yield return Foto("33_dias_puerta"); } elegir = 0; }   // mirar
                        else
                        {
                            if (!fotoMirilla) { fotoMirilla = true; yield return Foto("34_dias_mirilla"); }
                            elegir = pan.Disponible(pan.Opciones - 3) ? pan.Opciones - 3 : pan.Opciones - 1;    // abrir, o no abrir
                        }
                        if (elegir < 0) { Fallo("una pantalla del motor sin ninguna opción que se pueda elegir"); elegir = 0; }
                        yield return Pulsar((Key)((int)Key.Digit1 + elegir));
                    }
                    else
                    {
                        if (pan.ModoActual == TheFog.Integracion.PantallaPartida.Modo.Pagina && !fotoMadrugada) { fotoMadrugada = true; yield return Foto("35_dias_madrugada"); }
                        yield return Pulsar(Key.E);
                    }
                    yield return Esperar(0.4f);
                }
                else if (juego.LlamanALaPuerta && !juego.Pantalla.Abierta)
                {
                    puertas++;
                    Comprobar(walker != null && !walker.congelado, "llaman a la puerta y Daniel puede ir andando", "llaman a la puerta y Daniel no se puede mover");
                    yield return Ruta("ir a la puerta, llaman", false, HastaLaEntrada());
                    yield return Usar(puerta, "la puerta, llaman de noche", "abrir");
                    yield return Hasta(() => juego.Pantalla.Abierta || !juego.LlamanALaPuerta, 5f, "al usar la puerta se abre la pantalla de la puerta");
                }
                else yield return null;
            }
            Comprobar(juego.FinDeLaDemo, "la demo llega a su final (" + cartas + " cartas, " + puertas + " veces a la puerta, " + madrugadas + " madrugadas)",
                "la partida por días no llega al final en 25 minutos (se queda en " + juego.EstadoDiasTexto + ")");
            var esperadas = new List<string>();
            int dias = juego.Flujo != null ? juego.Flujo.DiaFin : 3;
            foreach (int d in Enumerable.Range(1, dias)) foreach (string f in TheFog.Partida.Gramatica.Fases) esperadas.Add(d + ":" + f);
            Comprobar(fases.SequenceEqual(esperadas), "las fases salen en orden: " + string.Join(" ", fases), "las fases no salen en orden: " + string.Join(" ", fases));
            Comprobar(madrugadas == dias, "una hoja de madrugada por día", "hojas de madrugada: " + madrugadas + " (esperadas " + dias + ")");
            yield return Esperar(7f);
            yield return Foto("40_fin_demo");
        }

        /// <summary>Baja por la lista de opciones con la S hasta la que se pide y la decide con la E.</summary>
        IEnumerator ElegirOpcion(int id)
        {
            var ops = juego.OpcionesDeFred;
            if (ops == null || !ops.Contains(id)) { Fallo("la opción «" + BosqueGuion.FredOpciones[id] + "» no está en la lista"); yield break; }
            for (int i = 0; i < ops.Count && ops[Mathf.Clamp(juego.OpcionMarcada, 0, ops.Count - 1)] != id; i++) { yield return Pulsar(Key.S); yield return Esperar(0.25f); }
            yield return Pulsar(Key.E);
            Paso("elige «" + BosqueGuion.FredOpciones[id] + "»");
            yield return Esperar(0.5f);
        }

        /// <summary>Una foto desde fuera, con una cámara aparte que no toca la partida: para ver a Fred en el porche.</summary>
        IEnumerator FotoExterior(string nombre, Vector3 objetivo, float distancia, float deLado = 0.55f)
        {
            yield return new WaitForEndOfFrame();
            Vector3 frente = casa.right;                                    // la puerta mira hacia +x local
            Vector3 lado = casa.forward;
            Vector3 pos = objetivo + frente * distancia * 0.8f + lado * distancia * deLado + Vector3.up * 0.6f;
            var go = new GameObject("Camara de la prueba");
            var cam = go.AddComponent<Camera>();
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(objetivo - pos));
            cam.fieldOfView = 55f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 80f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = RenderSettings.fogColor;
            var rt = new RenderTexture(960, 540, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Carpeta + "/" + nombre + ".png", tex.EncodeToPNG());
            cam.targetTexture = null;
            Destroy(tex); Destroy(go); rt.Release(); Destroy(rt);
            Paso("captura exterior " + nombre);
        }

        void EncenderLosDeVerdad()
        {
            foreach (var d in apagados) if (d != null && d.added && !d.enabled) InputSystem.EnableDevice(d);
            apagados.Clear();
        }

        void OnDestroy() { EncenderLosDeVerdad(); }   // por si la prueba se corta a medias

        void Terminar()
        {
            informe.segundos = Time.realtimeSinceStartup;
            informe.superada = informe.fallos.Count == 0;
            File.WriteAllText(soloFinal ? Salida.Replace(".json", "_final.json") : soloCamaras ? Salida.Replace(".json", "_camaras.json") : Salida, JsonUtility.ToJson(informe, true));
            Application.logMessageReceived -= AlRegistrar;
            if (teclado != null) InputSystem.RemoveDevice(teclado);
            EncenderLosDeVerdad();
            if (fredHorneada != null) Destroy(fredHorneada);
            if (SessionState.GetBool("TheFog.BosquePrueba.salir", false)) SessionState.SetInt("TheFog.BosquePrueba.codigo", informe.superada ? 0 : 1);
            EditorApplication.ExitPlaymode();
        }
    }
}
#endif
