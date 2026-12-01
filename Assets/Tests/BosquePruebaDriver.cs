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
    /// generador, sendero hasta la torre, escalera, emisora, cámaras, vuelta al cuartel y llegada de Fred.
    /// No pulsa F9, F10, F11 ni F12 y no teletransporta. Deja capturas en docs/capturas/primera_entrega/ y un informe en
    /// docs/entorno/primera_entrega_prueba.json (pasos, subtítulos vistos, medidas de la llegada de Fred, fallos y avisos).
    /// Lanzar con el editor CON ventana (sin -batchmode):
    ///   Unity.exe -projectPath . -executeMethod TheFog.EditorTools.BosquePrueba.Ejecutar
    /// Variante corta para repetir solo el final (usa el atajo F12 y lo dice en el informe):
    ///   Unity.exe -projectPath . -executeMethod TheFog.EditorTools.BosquePrueba.EjecutarFinal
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
                new GameObject("Prueba automatica del bosque").AddComponent<BosquePruebaDriver>().soloFinal = SessionState.GetBool(Marca + ".final", false);
            };
        }

        [MenuItem("THE FOG/Bosque/4. Prueba automática sin atajos (Play, ~11 min)")]
        public static void Ejecutar() { Lanzar(false); }

        [MenuItem("THE FOG/Bosque/5. Prueba solo del final, con atajo F12 (Play, ~3 min)")]
        public static void EjecutarFinal() { Lanzar(true); }

        static void Lanzar(bool final)
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Bosque.unity");
            SessionState.SetBool(Marca, true);
            SessionState.SetBool(Marca + ".final", final);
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

        public bool soloFinal;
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
            informe.modo = soloFinal ? "solo el final (con atajo F12)" : "partida entera sin atajos";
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
        string Reloj() { return "[" + Time.realtimeSinceStartup.ToString("000") + " s" + (juego != null ? " · " + juego.HoraTexto() + " · " + juego.FaseActual : "") + "]"; }

        void Update()
        {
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
            fredHorneada = new Mesh();
            if (puerta == null) return;
            // La hoja ocupa, en coordenadas de la casa, esta caja; la puerta mira hacia +x local.
            bool primero = true;
            foreach (var r in puerta.GetComponentsInChildren<Renderer>())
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

            // ---------------- Noche del 11: diario, mapa, walkie, informativo, cama
            // Los accesos de abajo no salen mientras dura la ayuda inicial de controles (16 s): se espera a que acabe.
            yield return Hasta(() => ui.accesos, 25f, "termina la ayuda inicial y salen los accesos de mapa, diario y walkie");
            yield return Foto("01_inicio_hud");
            Comprobar(!string.IsNullOrEmpty(ui.hora) && ui.accesos, "el HUD lleva brújula, hora (" + ui.hora + ") y los accesos de mapa, diario y walkie", "el HUD no tiene hora o accesos");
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
            yield return IrA(EnCasa(-1.5f, -0.5f), "delante de la tele");
            yield return Usar(Unico<Accionable>(a => a.clave == "tele"), "la tele", BosqueGuion.RotTeleMirar);
            yield return Esperar(3f);
            yield return Foto("06_tele");
            yield return Pulsar(Key.E); yield return Esperar(0.6f);
            yield return Hasta(() => informe.subtitulos.Any(s => s.Contains("explosión en la mina de Valdara")), 150f, "el informativo da la explosión de la mina (antes de dormir)");
            yield return Esperar(1.2f);     // que el subtítulo acabe de entrar
            yield return Foto("07_noticia_explosion");
            yield return Hasta(() => informe.subtitulos.Any(s => s.Contains("cerrada temporalmente")), 40f, "el informativo dice que la mina queda cerrada temporalmente");
            yield return Hasta(() => Campo<bool>(juego, "puedeDormir"), 60f, "ya se puede acostar");
            yield return Ruta("ir a la cama", false, EnCasa(-1.6f, -0.72f), EnCasa(-5.0f, -0.72f), EnCasa(-5.6f, 1.05f));
            yield return Foto("08_rincon_de_dormir");
            yield return Usar(Unico<Accionable>(a => a.clave == "cama"), "la cama", BosqueGuion.RotCama);
            yield return Hasta(() => juego.FaseActual >= BosqueJuego.Fase.Madrugada && !Campo<bool>(juego, "bloqueado"), 120f, "se duerme y despierta de madrugada");
            Comprobar(!informe.subtitulos.Any(s => s.Contains("temblores")), "el informativo no habla de temblores", "el informativo sigue hablando de temblores");

            // ---------------- Madrugada del 12: el apagón
            var gen = FindAnyObjectByType<GeneradorBosque>();
            Comprobar(!juego.HayCorriente && gen != null && gen.luces.All(l => l == null || !l.enabled), "al despertar no hay corriente: las 10 luces están apagadas (hora " + juego.HoraTexto() + ")", "al despertar queda alguna luz encendida");
            yield return Esperar(4f);
            yield return Foto("09_despertar_apagon");
            yield return Ruta("ir al interruptor", false, EnCasa(-4.9f, -0.72f), EnCasa(0.1f, -0.72f), EnCasa(0.7f, 0.55f));
            yield return Usar(Unico<Accionable>(a => a.clave == "interruptor"), "el interruptor", BosqueGuion.RotInterruptor);
            yield return Esperar(1.5f);
            yield return Foto("10_interruptor");
            yield return IrA(EnCasa(-1.15f, 0.85f), "delante de la ventana");
            yield return Usar(Unico<Accionable>(a => a.clave == "ventana"), "la ventana", BosqueGuion.RotVentana);
            yield return Hasta(() => Campo<bool>(juego, "comprobado"), 30f, "Daniel da el apagón por comprobado (interruptor y ventana)");
            yield return Ruta("ir a la mesilla", false, EnCasa(-1.6f, -0.72f), EnCasa(-5.0f, -0.72f), EnCasa(-5.35f, 1.35f));
            yield return Usar(Unico<Recogible>(r => r.clave == "linterna"), "la linterna", BosqueGuion.RotLinterna);
            yield return Esperar(0.5f);
            Comprobar(juego.Tiene("linterna"), "lleva la linterna", "no ha cogido la linterna");
            yield return Ruta("ir a la puerta", false, EnCasa(-5.0f, -0.72f), EnCasa(0.1f, -0.72f), EnCasa(0.9f, 0.06f));
            var puerta = casa.GetComponentInChildren<PuertaAbatible>();
            if (puerta != null && !puerta.abierta) { yield return Usar(puerta, "la puerta del cuartel", "abrir"); yield return Esperar(1.3f); }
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
                yield return Hasta(() => Campo<bool>(juego, "lucesHechas"), 100f, "vuelve la luz, poste a poste, y entra el aviso del cabo por el walkie");
                int enc = gen.luces.Count(l => l != null && l.enabled);
                Comprobar(enc == gen.luces.Length, "el generador alimenta " + enc + " de " + gen.luces.Length + " luces: " + string.Join(", ", gen.luces.Select(l => l.name)),
                    "solo se encienden " + enc + " de " + gen.luces.Length + " luces");
                yield return Foto("13_vuelve_la_luz");
            }

            // ---------------- El sendero hasta la torre grande, a pie
            float tSendero = Time.time; Vector3 p0 = juego.transform.position;
            yield return Ruta("volver al cruce", true, EnCasa(6.8f, 2.2f), Suelo(0f, 0f));
            yield return Foto("14_cruce_luces_del_sendero");
            yield return Ruta("el sendero del tendido", true, Suelo(-22f, 5f), Suelo(-45f, 10f));
            yield return Foto("15_sendero_medio");
            yield return Ruta("el sendero del tendido", true, Suelo(-68f, 2.3f), Suelo(-90f, -5f));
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
            yield return Esperar(5f);
            var monitor = FindAnyObjectByType<MonitorCamaras>();
            yield return Usar(monitor, "el monitor de cámaras");
            yield return Esperar(1.5f);
            Comprobar(ui.Abierto == BosqueInterfaz.Modal.Monitor, "el monitor se abre (hay corriente)", "el monitor no se abre");
            yield return Foto("19_cam01_sendero");
            yield return Pulsar(Key.D); yield return Esperar(4f);
            yield return Foto("20_cam02_camino_de_valdara");
            Comprobar(juego.CaminoComprobado, "mirando la cámara 02 el camino de Valdara queda comprobado", "la cámara del camino de Valdara no cumple el encargo");
            yield return Pulsar(Key.D); yield return Esperar(3f);
            yield return Foto("21_cam03_pista_de_la_mina");
            yield return Esperar(6f);
            yield return Foto("22_cam03_alguien_en_la_pista");
            Comprobar(juego.ObservoLaPista, "aguantando en la cámara 03 Daniel distingue a alguien que descarga el peso de una pierna", "en la cámara de la pista de la mina no se distingue a nadie");
            yield return Pulsar(Key.D); yield return Esperar(2f);
            yield return Foto("23_cam04_cuartel");
            yield return Pulsar(Key.Escape); yield return Esperar(2.5f);
            Comprobar(juego.FaseActual == BosqueJuego.Fase.Vuelta, "al dejar el monitor toca volver al cuartel", "tras las cámaras la partida no pasa a la vuelta (fase " + juego.FaseActual + ")");
            Comprobar(fred == null || fred.estado == FredLlegada.Estado.Oculto, "al dejar el monitor ya no hay nadie en la pista", "Fred sigue a la vista tras cerrar el monitor");

            // ---------------- Vuelta al cuartel, a pie
            float tVuelta = Time.time;
            yield return BajarDeLaTorre();
            if (juego.transform.position.y - torre.position.y > 1.5f)
            {
                yield return Foto("fallo_bajada_de_la_torre");
                Fallo("Daniel no puede bajar de la torre: se deja la prueba aquí (el resto del recorrido no se ha probado en esta pasada)");
                yield break;
            }
            yield return Ruta("el sendero de vuelta", true, Suelo(-90f, -5f), Suelo(-68f, 2.3f), Suelo(-45f, 10f));
            yield return Foto("24_vuelta_luces_y_niebla");
            yield return Ruta("el sendero de vuelta", true, Suelo(-22f, 5f), Suelo(0f, 0f), EnCasa(6.8f, 0.06f));
            yield return Foto("25_cuartel_desde_el_cruce");
            Paso("de la cabina a la puerta del cuartel: " + (Time.time - tVuelta).ToString("0") + " s");
            yield return EntrarYEsperarAFred(puerta);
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
                Comprobar(manoMasDentro > -0.015f, "la mano no atraviesa la hoja (lo más que se arrima: " + Mm(manoMasDentro) + ")", "la mano de Fred atraviesa la hoja: " + Mm(manoMasDentro));
                Comprobar(cuerpoMasDentro > -0.015f, "ni el brazo ni el cuerpo de Fred se meten en la hoja (lo más: " + Mm(cuerpoMasDentro) + ")", "alguna parte de Fred se mete en la hoja: " + Mm(cuerpoMasDentro));
                Comprobar(pieMin > -0.03f && pieMax < 0.04f, "esperando, Fred pisa las tablas (su punto más bajo, entre " + (pieMin * 100f).ToString("0.0") + " y " + (pieMax * 100f).ToString("0.0") + " cm)",
                    "esperando, Fred flota o se hunde: su punto más bajo queda entre " + (pieMin * 100f).ToString("0.0") + " y " + (pieMax * 100f).ToString("0.0") + " cm sobre lo que pisa");
            }

            // Fin de la entrega: Daniel va a la puerta.
            yield return IrA(EnCasa(0.9f, 0.06f), "la puerta, por dentro");
            yield return Usar(puerta, "la puerta, con Fred esperando", "abrir");
            // Hilo diálogos: ir a abrir arranca la conversación con Fred. Se elige siempre la primera opción (pregunta y
            // luego «abrir»); las líneas pasan solas. Al final se cierra con E la página del diario de la rama.
            yield return Hasta(() => juego.Conversando, 5f, "al ir a abrir empieza la conversación con Fred");
            Comprobar(walker.congelado, "durante la conversación Daniel no se mueve", "durante la conversación Daniel puede moverse");
            bool fotoOpciones = false;
            for (float t0 = Time.time; juego.FaseActual != BosqueJuego.Fase.Fin && Time.time - t0 < 240f; )
            {
                if (juego.Dialogo != null && juego.Dialogo.EsperandoEleccion)
                {
                    yield return Esperar(0.6f);
                    if (!fotoOpciones) { fotoOpciones = true; yield return Foto("29b_conversacion_opciones"); }
                    yield return Pulsar(Key.Digit1);
                }
                else if (ui.Abierto == BosqueInterfaz.Modal.Diario) { yield return Esperar(1f); yield return Pulsar(Key.E); }
                else yield return null;
            }
            Comprobar(juego.RamaFred == "abrir", "la conversación con Fred acaba en la rama «abrir»", "la conversación con Fred no acaba en «abrir» (rama: " + (juego.RamaFred ?? "ninguna") + ")");
            yield return Hasta(() => juego.FaseActual == BosqueJuego.Fase.Fin, 15f, "la entrega acaba con Fred esperando en el porche");
            yield return Esperar(6f);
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
            var estado = TheFog.Partida.ServicioPartida.Estado;
            Comprobar(estado != null && estado.Cumple("bandera:fred_dentro"), "la conversación con Fred deja sus efectos en el estado de partida (bandera fred_dentro)",
                "la conversación con Fred no ha llegado al estado de partida (falta fred_dentro)");
            yield return Pulsar(Key.E);
            yield return Hasta(() => juego.EnDias, 25f, "tras la tarjeta de Fred empieza la partida por días");
            var motor = TheFog.Partida.ArranquePartida.Motor;
            if (motor == null) { Fallo("no hay motor de partida en la escena"); yield break; }
            Comprobar(motor.Estado.Vecino("fred") != null && motor.Estado.Vecino("fred").Dentro, "el puente mete a Fred en el cuartel (rama abrir)", "tras abrir, Fred no está en el cuartel para el motor");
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
                    yield return Ruta("ir a la puerta, llaman", false, EnCasa(-5.0f, -0.72f), EnCasa(0.1f, -0.72f), EnCasa(0.9f, 0.06f));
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
            File.WriteAllText(soloFinal ? Salida.Replace(".json", "_final.json") : Salida, JsonUtility.ToJson(informe, true));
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
