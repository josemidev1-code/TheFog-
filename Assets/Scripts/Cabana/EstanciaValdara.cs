using System.Collections;
using System.Collections.Generic;
using TheFog.Entorno;
using TheFog.Integracion;
using TheFog.Partida;
using TheFog.Puesto;
using TheFog.Valdara;
using UnityEngine;

namespace TheFog.Cabana
{
    /// <summary>
    /// Hilo cabaña: lo que el día necesita mientras Daniel está en Valdara (GUION_MAESTRO §1, DIAS.md, EVENTOS.md grupo E).
    /// La escena del pueblo la genera ValdaraBuilder y no tiene director de partida; esto es lo mínimo para que el día siga:
    ///
    /// · El reloj de la luz (DiaValdara): cada parada baja un escalón la luz del sol y la ambiente; a la tercera, la campana
    ///   (tarde_campana; el sábado, el silencio) y, si se puede, «una más» (tarde_ultima_parada). Pasados los dos minutos,
    ///   o con la cuarta parada, es de noche y queda noche_fuera para el sistema de infectados.
    /// · Las paradas las apunta quien las hace (cuenta:paradas_hoy+1 en sus cartas y diálogos: hilo valdara-degrada).
    ///   Mientras ese hilo no exista, con «paradaAlLlamar» (cabana.json) cuenta como parada cada puerta distinta a la que
    ///   Daniel llama. Quien enganche los diálogos del pueblo tiene que ponerla a false para no contar dos veces.
    /// · La furgoneta (el objeto «Furgoneta» que pone el constructor): E dos veces, subir y arrancar, y ViajeFurgoneta
    ///   lleva a Daniel de vuelta al bosque. «A la furgoneta» en tarde_ultima_parada arranca la vuelta sin más.
    ///
    /// Las cartas del motor no se reparten en el pueblo (cartasDelMotorEnPueblo queda para cuando haya director en Valdara):
    /// lo que el motor tenga para la fase «día» lo enseña la cabaña a la vuelta.
    /// Lo crea AlLlegar, que ViajeFurgoneta llama con la escena ya activa y la pantalla aún en negro.
    /// </summary>
    public class EstanciaValdara : MonoBehaviour
    {
        public static EstanciaValdara Instancia { get; private set; }

        /// <summary>Lo llama ViajeFurgoneta al llegar a Valdara.</summary>
        public static void AlLlegar()
        {
            if (Instancia != null) return;
            var go = new GameObject("ESTANCIA EN VALDARA");
            Instancia = go.AddComponent<EstanciaValdara>();
        }

        const float AlcanceFurgoneta = 3.2f;

        CartasCabana cartas;
        DiaValdara dia;
        PantallaPartida pantalla;
        EntornoWalker walker;
        Camera cam;
        Transform furgoneta;
        Light sol;
        float solBase = 1f, ambienteBase = 1f;
        bool ocupado, yendose, empezado;
        float tConfirma = -1f;
        string mision, rotulo;
        string frase; float tFrase;
        readonly HashSet<string> puertas = new HashSet<string>();
        GUIStyle sMision, sRotulo, sFrase;

        // ---- Lo que leen las pruebas
        public bool Ocupada { get { return ocupado; } }
        public DiaValdara Dia { get { return dia; } }

        void Awake()
        {
            cartas = CargadorCabana.Cartas;
            pantalla = PantallaPartida.Crear(gameObject);
        }

        void OnEnable() { PuertaLlamable.AlLlamar += AlLlamarPuerta; }
        void OnDisable() { PuertaLlamable.AlLlamar -= AlLlamarPuerta; }
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        IEnumerator Start()
        {
            if (cartas == null) { Debug.LogWarning("[Cabaña] En Valdara sin motor ni datos de la cabaña: no hay reloj de luz ni vuelta en furgoneta."); yield break; }
            dia = new DiaValdara(cartas);
            walker = UnityEngine.Object.FindFirstObjectByType<EntornoWalker>();
            if (walker != null) cam = walker.GetComponentInChildren<Camera>();
            if (cam == null) cam = Camera.main;
            var go = GameObject.Find("Furgoneta");
            if (go == null) go = GameObject.Find("Coche");
            furgoneta = go != null ? go.transform : null;
            if (furgoneta == null) Debug.LogWarning("[Cabaña] No encuentro la furgoneta en Valdara: no se podrá volver al cuartel. Reconstruye Valdara (THE FOG → Valdara → 1).");
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional && (sol == null || l.intensity > sol.intensity)) sol = l;
            if (sol != null) solBase = sol.intensity;
            ambienteBase = RenderSettings.ambientIntensity;
            // Daniel no se mueve mientras dura el negro del viaje.
            if (walker != null) walker.congelado = true;
            while (ViajeFurgoneta.EnCurso) yield return null;
            if (walker != null) walker.congelado = false;
            empezado = true;
            mision = cartas.NocheFuera ? cartas.datos.T("mision_pueblo_noche") : cartas.datos.T("mision_pueblo_detalle");
            Luz();
        }

        void AlLlamarPuerta(PuertaLlamable p)
        {
            if (!empezado || cartas == null || !cartas.datos.paradaAlLlamar || p == null) return;
            string id = string.IsNullOrEmpty(p.id) ? p.casa : p.id;
            if (string.IsNullOrEmpty(id) || !puertas.Add(id)) return;
            cartas.Parada();
        }

        void Update()
        {
            if (!empezado || cartas == null || yendose) return;
            if (pantalla.Abierta) { pantalla.LeerEntrada(); return; }
            if (!ocupado)
            {
                foreach (var s in dia.Avanzar(Time.deltaTime))
                {
                    if (s == SucesoValdara.Campana) StartCoroutine(LaCampana());
                    else if (s == SucesoValdara.NocheFuera) DeNoche();
                }
                Luz();
            }
            rotulo = null;
            if (ocupado || furgoneta == null || walker == null) return;
            if (!CercaDeLaFurgoneta()) { tConfirma = -1f; return; }
            rotulo = cartas.datos.T("rotulo_furgoneta_volver");
            if (!PInput.Interact) return;
            if (Time.time > tConfirma)
            {
                // Primera vez: se sube. Arrancar es otra pulsación, para que nadie se vaya sin querer.
                tConfirma = Time.time + Mathf.Max(2f, cartas.datos.confirmarSegundos);
                Decir(cartas.datos.T("furgo_confirmar_vuelta"), 4f);
                return;
            }
            Volver();
        }

        bool CercaDeLaFurgoneta()
        {
            Vector3 d = furgoneta.position - walker.transform.position; d.y = 0f;
            float alcance = AlcanceFurgoneta;
            var r = furgoneta.GetComponentInChildren<Renderer>();
            if (r != null)
            {
                Vector3 c = r.bounds.center - walker.transform.position; c.y = 0f;
                d = c;
                alcance += Mathf.Max(r.bounds.extents.x, r.bounds.extents.z);
            }
            if (d.magnitude > alcance) return false;
            if (cam == null) return true;
            Vector3 mira = cam.transform.forward; mira.y = 0f;
            return Vector3.Dot(mira.normalized, d.normalized) > 0.5f;      // de cara a ella, no de espaldas
        }

        /// <summary>La luz del sol y la ambiente siguen a las paradas; de noche, lo poco que quede de la escena.</summary>
        void Luz()
        {
            float luz = Mathf.Clamp01(dia.Luz);
            float f = Mathf.Lerp(0.12f, 1f, luz);
            if (sol != null) sol.intensity = solBase * f;
            RenderSettings.ambientIntensity = ambienteBase * Mathf.Lerp(0.35f, 1f, luz);
        }

        void DeNoche()
        {
            mision = cartas.datos.T("mision_pueblo_noche");
            Decir(cartas.datos.T("pueblo_noche"), 5f);
            Guardar();
        }

        IEnumerator LaCampana()
        {
            ocupado = true;
            // El sonido de la campana no existe todavía (apuntado en docs/hilos/cabana-furgoneta.md): solo la carta.
            foreach (var f in cartas.Automaticos("pueblo", "campana")) yield return Evento(f);
            bool antes = cartas.NocheFuera;
            foreach (var f in cartas.Automaticos("pueblo", "tras_campana")) yield return Evento(f);
            ocupado = false;
            bool unaMas = cartas.NocheFuera && !antes;
            if (unaMas) { mision = cartas.datos.T("mision_pueblo_noche"); yield break; }
            // «A la furgoneta»: vuelta normal. Si no salió la carta (no quedaba nada por ver), Daniel vuelve andando.
            if (cartas.Estado.CartaVista("tarde_ultima_parada") && cartas.VistaHoy("tarde_ultima_parada") && !cartas.NocheFuera) Volver();
        }

        /// <summary>Un evento del guion en el pueblo: pensamiento (se dice y sigue) o carta con opciones.</summary>
        IEnumerator Evento(FamiliaCabana f)
        {
            var c = cartas.Variante(f);
            for (int vueltas = 0; c != null && vueltas < 6; vueltas++)
            {
                string texto = cartas.TextoDe(c);
                ResultadoCarta r;
                if (f.EsPensamiento(c.id))
                {
                    foreach (string parrafo in texto.Split(new[] { "\n\n" }, System.StringSplitOptions.RemoveEmptyEntries))
                    {
                        float dura = Mathf.Clamp(3f + parrafo.Length * 0.05f, 3.5f, 8f);
                        Decir(parrafo.Trim(), dura);
                        yield return new WaitForSeconds(dura * 0.8f);
                    }
                    int primera = 0;
                    for (int i = 0; i < c.opciones.Count; i++) if (cartas.Disponible(c, i)) { primera = i; break; }
                    r = cartas.Resolver(f, c, primera, "pueblo", true);
                }
                else
                {
                    if (walker != null) walker.congelado = true;
                    var textos = new List<string>();
                    var libres = new List<bool>();
                    for (int i = 0; i < c.opciones.Count; i++) { textos.Add(c.opciones[i].texto); libres.Add(cartas.Disponible(c, i)); }
                    pantalla.PapelDeCarta(c.id, c.papel);     // Hilo interfaz: el papel según el origen de la carta
                    pantalla.MostrarCarta(f.origen, c.titulo, texto, textos, libres, cartas.datos.T("pie_opciones"), c.alucinacion, c.imagen);     // Hilo diálogos 2: imagen de la carta
                    if (c.presionSegundos > 0f) pantalla.Tiempo(1f);
                    float t0 = Time.time;
                    int elegido = -1;
                    bool forzar = false;
                    while (elegido < 0)
                    {
                        int i = pantalla.TomarEleccion();
                        if (i >= 0 && i < c.opciones.Count) elegido = i;
                        else if (c.presionSegundos > 0f)
                        {
                            float queda = 1f - (Time.time - t0) / c.presionSegundos;
                            pantalla.Tiempo(Mathf.Clamp01(queda));
                            if (queda <= 0f) { elegido = Mathf.Clamp(c.opcionPorDefecto, 0, c.opciones.Count - 1); forzar = true; }
                        }
                        if (elegido < 0) yield return null;
                    }
                    r = cartas.Resolver(f, c, elegido, "pueblo", forzar);
                    if (r != null && !string.IsNullOrEmpty(r.texto))
                    {
                        pantalla.MostrarResultado(r.texto, cartas.datos.T("pie_seguir"));
                        while (pantalla.Abierta && !pantalla.TomarSeguir()) yield return null;
                    }
                    if (r == null || r.continuacion == null) pantalla.Cerrar();
                    if (walker != null) walker.congelado = false;
                }
                if (r == null) yield break;
                Guardar();
                foreach (string fr in r.frases) Decir(fr, 5.5f);
                if (r.continuacion != null) { c = r.continuacion; continue; }
                if (r.familiaSiguiente != null) { f = r.familiaSiguiente; c = cartas.Variante(f); continue; }
                yield break;
            }
        }

        void Volver()
        {
            if (yendose) return;
            yendose = true;
            rotulo = null;
            Guardar();
            bool sale = false;
            try { sale = ViajeFurgoneta.Empezar(cartas.datos.escenaCabana, "vuelta", null); }
            catch (System.Exception ex) { Debug.LogException(ex); }
            if (!sale) { Debug.LogWarning("[Cabaña] No se pudo empezar el viaje de vuelta."); yendose = false; }
        }

        void Guardar()
        {
            try { if (ArranquePartida.Instancia != null) ArranquePartida.Instancia.GuardarPartida(); }
            catch (System.Exception ex) { Debug.LogException(ex); }
        }

        void Decir(string texto, float segundos)
        {
            if (string.IsNullOrEmpty(texto)) return;
            frase = texto;
            tFrase = Time.time + segundos;
        }

        // ------------------------------------------------------------ Pantalla (lo mínimo: misión, rótulo, lo que piensa)

        void OnGUI()
        {
            if (!empezado || yendose || ViajeFurgoneta.EnCurso) return;
            float h = Screen.height;
            if (sMision == null)
            {
                var hud = UiFog.Fuente(null, "BarlowCondensed-Medium");
                var nota = UiFog.Fuente(null, "SpecialElite-Regular");
                sMision = new GUIStyle(GUI.skin.label) { font = hud, fontSize = Mathf.Max(14, Mathf.RoundToInt(h / 42f)) };
                sMision.normal.textColor = new Color(0.83f, 0.81f, 0.75f, 0.85f);
                sRotulo = new GUIStyle(sMision) { alignment = TextAnchor.MiddleCenter };
                sRotulo.normal.textColor = new Color(0.91f, 0.71f, 0.40f, 1f);
                sFrase = new GUIStyle(GUI.skin.label) { font = nota, fontSize = Mathf.Max(15, Mathf.RoundToInt(h / 36f)), alignment = TextAnchor.MiddleCenter, wordWrap = true };
                sFrase.normal.textColor = new Color(0.83f, 0.81f, 0.75f, 1f);
            }
            if (pantalla.Abierta) return;
            if (!string.IsNullOrEmpty(mision))
                GUI.Label(new Rect(h * 0.04f, h * 0.04f, Screen.width * 0.5f, h * 0.06f), mision, sMision);
            if (!string.IsNullOrEmpty(rotulo))
                GUI.Label(new Rect(0f, h * 0.56f, Screen.width, h * 0.05f), "[E] " + rotulo, sRotulo);
            if (frase != null && Time.time < tFrase)
                GUI.Label(new Rect(Screen.width * 0.15f, h * 0.80f, Screen.width * 0.7f, h * 0.12f), frase, sFrase);
        }
    }
}
