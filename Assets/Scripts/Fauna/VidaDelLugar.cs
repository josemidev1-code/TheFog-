using System.Collections.Generic;
using TheFog.Entorno;
using TheFog.Infectados;
using TheFog.Partida;
using TheFog.Sonido;
using TheFog.Vistas;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheFog.Fauna
{
    /// <summary>
    /// Hilo fauna (FAUNA.md): la vida del lugar. Se instala sola al arrancar (no hay que colocarla ni tocar la escena) y
    /// sobrevive a los cambios de escena; solo hace algo donde hay sonido de juego (SonidoInquietante: el bosque, Valdara).
    ///
    /// 1. Paisaje sonoro (apartado 1): según dónde esté Daniel (cabaña y claro, bosque y sendero, torre, Valdara), la hora y
    ///    la niebla, suena un sonido de vida en posición 3D real a distancia variable, nunca dos iguales seguidos. No gasta el
    ///    presupuesto de inquietantes del director de silencio, pero calla con su hueco, con niebla 3 o más y cuando un
    ///    cazador caza cerca (DirectorCazadores.CazaCerca); y tarda en volver. La música de juego no la condiciona nunca.
    /// 2. Sombras de animales (apartado 2): SiluetaAnimal, a más de 25 m, dentro de la niebla, de espaldas a la luz.
    /// 3. La ventana (apartado 3): CapaFaunaVentana, enganchada en GanchosVentana.Animales.
    /// Todo en Resources/Fauna/fauna.json ("activo": false lo apaga). Nunca lanza: si algo falla, avisa una vez y calla.
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public class VidaDelLugar : MonoBehaviour
    {
        public const string Recurso = "Fauna/fauna";
        public static VidaDelLugar Instancia { get; private set; }

        // ================================================================== datos

        static ConfigFauna datos;
        static bool datosLeidos;

        public static ConfigFauna Datos
        {
            get
            {
                if (datosLeidos) return datos;
                datosLeidos = true;
                try
                {
                    var ta = Resources.Load<TextAsset>(Recurso);
                    if (ta != null) datos = JsonUtility.FromJson<ConfigFauna>(ta.text);
                    if (datos == null) { Debug.LogWarning("[Fauna] Falta Resources/" + Recurso + ".json: la vida del lugar no suena."); datos = new ConfigFauna { activo = false }; }
                    foreach (string e in datos.Validar()) Debug.LogWarning("[Fauna] fauna.json: " + e);
                }
                catch (System.Exception x)
                {
                    Debug.LogWarning("[Fauna] No se pudo leer fauna.json (" + x.Message + "): la vida del lugar no suena.");
                    datos = new ConfigFauna { activo = false };
                }
                return datos;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Instalar()
        {
            if (Instancia != null) return;
            var go = new GameObject("Vida del lugar (fauna)");
            DontDestroyOnLoad(go);
            go.AddComponent<VidaDelLugar>();
        }

        // ================================================================== estado

        ConfigFauna cfg;
        NucleoVida vida;
        PlanSiluetas plan;
        CapaFaunaVentana ventana;
        readonly ContextoVida ctx = new ContextoVida();
        readonly ContextoSiluetas cs = new ContextoSiluetas();
        readonly Dictionary<string, List<AudioClip>> clips = new Dictionary<string, List<AudioClip>>();
        readonly HashSet<string> avisados = new HashSet<string>();
        readonly HashSet<string> unaVezSinMotor = new HashSet<string>();
        readonly List<SiluetaAnimal> vivas = new List<SiluetaAnimal>();
        AudioClip ultimoClip;
        SonidoInquietante capa;
        BosqueJuego juego;
        Transform casa;
        NucleoSilencio silencioCedido;
        float tContexto, tBuscar;
        Vector3 ojoAntes;
        float velocidad;

        void Awake()
        {
            if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
            Instancia = this;
            cfg = Datos;
            if (cfg == null || !cfg.activo) { enabled = false; return; }
            try
            {
                vida = new NucleoVida(cfg.sonido, System.Environment.TickCount)
                {
                    TieneClips = s => Clips(s).Count > 0,
                    UnaVezHecha = UnaVezHecha,
                    ApuntarUnaVez = ApuntarUnaVez,
                };
                plan = new PlanSiluetas(cfg.siluetas) { UnaVezHecha = UnaVezHecha, ApuntarUnaVez = ApuntarUnaVez };
                if (cfg.registrarEnConsola)
                {
                    vida.AlRegistrar = r => Debug.Log("[Fauna] " + r);
                    plan.AlRegistrar = r => Debug.Log("[Fauna] " + r);
                }
                ventana = new CapaFaunaVentana(cfg);
                GanchosVentana.Animales = ventana;
                if (cfg.sonido.cederPuntos != null) foreach (string id in cfg.sonido.cederPuntos) PuntosAmbiente.Cedidos.Add(id);
            }
            catch (System.Exception x) { Fallo("Awake", x); enabled = false; }
        }

        void OnDestroy()
        {
            if (Instancia != this) return;
            Instancia = null;
            if (GanchosVentana.Animales == ventana) GanchosVentana.Animales = null;
            if (cfg != null && cfg.sonido.cederPuntos != null) foreach (string id in cfg.sonido.cederPuntos) PuntosAmbiente.Cedidos.Remove(id);
        }

        // ================================================================== una vez por partida

        bool UnaVezHecha(string id)
        {
            if (ServicioPartida.Estado != null) return ServicioPartida.Cumple("bandera:fauna_" + id);
            return unaVezSinMotor.Contains(id);
        }

        void ApuntarUnaVez(string id)
        {
            unaVezSinMotor.Add(id);
            // Una bandera del motor (gramática del contrato, sin cambiarlo): así se guarda con la partida.
            if (ServicioPartida.Estado != null) ServicioPartida.Aplicar("bandera:fauna_" + id);
        }

        // ================================================================== clips

        /// <summary>Los clips que existen de un sonido de vida (cada ruta, tal cual y con _1 … _9). Avisa una vez de lo que falta.</summary>
        List<AudioClip> Clips(SonidoVida s)
        {
            List<AudioClip> l;
            if (clips.TryGetValue(s.id, out l)) return l;
            l = new List<AudioClip>();
            foreach (string ruta in s.clips)
            {
                if (string.IsNullOrEmpty(ruta)) continue;
                int antes = l.Count;
                var c = Resources.Load<AudioClip>(ruta);
                if (c != null) l.Add(c);
                for (int i = 1; i <= 9; i++) { c = Resources.Load<AudioClip>(ruta + "_" + i); if (c != null) l.Add(c); }
                if (l.Count == antes && avisados.Add(ruta)) Debug.LogWarning("[Fauna] Falta el sonido Resources/" + ruta + "_1… (" + s.id + "): no sonará hasta que exista.");
            }
            clips[s.id] = l;
            return l;
        }

        AudioClip UnClip(SonidoVida s, double u)
        {
            var l = Clips(s);
            if (l.Count == 0) return null;
            int i = (int)(u * l.Count) % l.Count;
            if (l.Count > 1 && l[i] == ultimoClip) i = (i + 1) % l.Count;   // nunca el mismo clip dos veces seguidas
            ultimoClip = l[i];
            return l[i];
        }

        // ================================================================== cada fotograma

        void Update()
        {
            if (vida == null) return;
            try
            {
                if (capa == null) capa = SonidoInquietante.Instancia;
                if (capa == null) { Callar(); return; }                         // menú o escena sin sonido de juego
                if (Time.time >= tBuscar) { tBuscar = Time.time + 5f; Buscar(); }
                CederAlSilencio();
                var cam = Camera.main;
                if (cam != null)
                {
                    Vector3 o = cam.transform.position;
                    float dt = Mathf.Max(0.0001f, Time.deltaTime);
                    Vector3 dv = o - ojoAntes; dv.y = 0f;
                    velocidad = Mathf.Lerp(velocidad, Mathf.Min(12f, dv.magnitude / dt), 0.1f);
                    ojoAntes = o;
                }
                if (Time.time >= tContexto) { tContexto = Time.time + 0.5f; LeerContexto(); }
                ctx.enHueco = Silencio.FactorHueco < cfg.sonido.umbralHueco;
                ctx.enNegro = AudioListener.pause || AudioListener.volume < 0.02f;
                var e = vida.Actualizar(Time.time, ctx);
                if (e != null) Tocar(e);
                Sombras();
            }
            catch (System.Exception x) { Fallo("Update", x); }
        }

        void Callar()
        {
            for (int i = vivas.Count - 1; i >= 0; i--) if (vivas[i] != null) Destroy(vivas[i].gameObject);
            vivas.Clear();
        }

        void Buscar()
        {
            if (juego == null) juego = UnityEngine.Object.FindAnyObjectByType<BosqueJuego>();
            if (casa == null) { var c = GameObject.Find("CASA DE DANIEL"); if (c != null) casa = c.transform; }
        }

        /// <summary>
        /// Los inquietantes del director de silencio que en realidad son vida del lugar (el perro lejano, el árbol, la racha,
        /// la chapa de la torre) se quedan con peso 0: ahora suenan aquí, por lugar y hora, y no dos veces.
        /// </summary>
        void CederAlSilencio()
        {
            var n = Silencio.Nucleo;
            if (n == null || n == silencioCedido) return;
            silencioCedido = n;
            if (n.Config == null || n.Config.inquietantes == null || cfg.sonido.cederDelSilencio == null) return;
            foreach (var e in n.Config.inquietantes)
                if (e != null && cfg.sonido.cederDelSilencio.Contains(e.id)) e.peso = 0f;
        }

        // ================================================================== el momento

        void LeerContexto()
        {
            var est = ContextoJuego.Estado;
            bool prologo = juego != null && !juego.EnDias;
            if (est != null && !prologo)
            {
                ctx.hora = string.IsNullOrEmpty(est.fase) ? "manana" : est.fase;
                ctx.dia = est.dia;
            }
            else
            {
                // El prólogo (la noche del miércoles 11) o una escena sin motor: la hora la marca el lecho de BosqueSonido.
                var b = capa.Bosque;
                var m = b != null ? b.MomentoActual : BosqueSonido.Momento.Tarde;
                ctx.hora = m == BosqueSonido.Momento.Madrugada ? "madrugada" : m == BosqueSonido.Momento.Silencio ? "noche" : "tarde";
                ctx.dia = 0;
            }
            ctx.niebla = Mathf.Clamp(Mathf.FloorToInt(capa.Niebla * 5f + 0.01f), 0, 5);
            var esp = capa.Espacio;
            Vector3 pies = capa.Pies();
            ctx.lugar = Lugar(pies, esp);
            ctx.dentro = esp == EspacioAcustico.Cuartel || esp == EspacioAcustico.CabinaTorre;
            ctx.cazaCerca = DirectorCazadores.CazaCerca(pies, cfg.sonido.radioCazador);

            cs.lugar = ctx.lugar; cs.hora = ctx.hora; cs.niebla = ctx.niebla; cs.dia = ctx.dia;
            cs.fuera = !ctx.dentro && !(casa != null && MundoBosque.DentroDeCasa(casa, pies));
            cs.andando = velocidad > 0.8f;
            cs.cazaCerca = ctx.cazaCerca;
            cs.semilla = est != null && est.Azar != null ? est.Azar.Semilla : 1987;
        }

        /// <summary>cabana (el claro), bosque (sendero y monte), torre, valdara; vacío si no es ninguno.</summary>
        string Lugar(Vector3 pies, EspacioAcustico esp)
        {
            if (esp == EspacioAcustico.CallesValdara) return "valdara";
            if (esp == EspacioAcustico.CabinaTorre || esp == EspacioAcustico.EscaleraTorre) return "torre";
            string escena = SceneManager.GetActiveScene().name ?? "";
            if (escena.Contains("Valdara") || escena.Contains("TorreDaniel")) return "valdara";
            if (casa == null && juego == null) return "";
            Vector2 xz = new Vector2(pies.x, pies.z);
            if (Vector2.Distance(xz, MundoBosque.Torre) < 16f) return "torre";
            Vector2 c = casa != null ? new Vector2(casa.position.x, casa.position.z) : MundoBosque.Casa;
            if (Vector2.Distance(xz, c) < 32f) return "cabana";
            return "bosque";
        }

        // ================================================================== hacer sonar

        void Tocar(SonidoElegido e)
        {
            var s = e.sonido;
            Vector3 pies = capa.Pies();
            Vector3 dir = new Vector3(Mathf.Cos(e.angulo), 0f, Mathf.Sin(e.angulo));
            Vector3 rumbo = new Vector3(Mathf.Cos(e.rumbo), 0f, Mathf.Sin(e.rumbo));
            Vector3 p0 = pies + dir * e.distancia;
            float vol = e.volumen * Mathf.Clamp01(BosqueSonido.VolumenAmbiente) * (ctx.dentro ? cfg.sonido.multVolumenDentro : 1f);
            for (int i = 0; i < e.veces; i++)
            {
                Vector3 p = p0 + rumbo * (e.paso * i);
                p.y = SueloEn(p) + e.altura;
                var c = UnClip(s, vida.Azar());
                if (c == null) continue;
                float v = vol * (i == 0 ? 1f : 0.85f + 0.2f * (float)vida.Azar());
                capa.Tocar3D(c, p, v, e.tono * (0.97f + 0.06f * (float)vida.Azar()), s.alcance, e.demoras[i], 1f);
            }
        }

        /// <summary>El sonido de un animal visto (el corzo que ladra al saltar, el jabalí que hoza): calla igual que el resto.</summary>
        public void SonarAnimal(string id, Vector3 donde)
        {
            if (string.IsNullOrEmpty(id) || capa == null || vida == null || vida.Callada == "hueco" || vida.Callada == "cazador") return;
            var s = cfg.sonido.sonidos.Find(x => x != null && x.id == id);
            if (s == null) return;
            var c = UnClip(s, vida.Azar());
            if (c == null) return;
            float vol = s.volumen.En(vida.Azar()) * 1.15f * Mathf.Clamp01(BosqueSonido.VolumenAmbiente);
            capa.Tocar3D(c, donde, Mathf.Clamp01(vol), s.tono.En(vida.Azar()), Mathf.Max(s.alcance, 80f), 0f, 1f);
        }

        /// <summary>¿Hay algo entre a y b? (troncos, la cabaña, el terreno). Sin contar los disparadores.</summary>
        public static bool Tapado(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            float l = d.magnitude;
            if (l < 0.01f) return false;
            return Physics.Raycast(a, d / l, l, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        /// <summary>La altura del suelo bajo un punto: el terreno del bosque o, si no hay, lo que haya debajo.</summary>
        public static float SueloEn(Vector3 p)
        {
            if (Terrain.activeTerrain != null) return MundoBosque.Altura(new Vector2(p.x, p.z));
            return FotoEscena.Suelo(p).y;
        }

        // ================================================================== las sombras

        void Sombras()
        {
            vivas.RemoveAll(v => v == null);
            cs.enHueco = ctx.enHueco;
            cs.enNegro = ctx.enNegro;
            // Lo que calla la vida también se lleva a los animales que se ven (salvo la ambigua: el hueco es suyo).
            if (ctx.cazaCerca || ctx.enHueco || !cs.fuera)
                foreach (var v in vivas) if (!v.Ambigua) v.Irse();
            var ap = plan.Actualizar(Time.time, cs);
            if (ap != null) Soltar(ap);
        }

        /// <summary>Coloca una aparición en la escena: lejos, en la niebla, de espaldas a la luz y donde Daniel pueda verla.</summary>
        public void Soltar(AparicionPlaneada ap)
        {
            var cam = Camera.main;
            if (cam == null || ap == null || ap.animal == null) return;
            var a = ap.animal;
            var r = new System.Random(ap.semilla);
            Vector3 ojo = cam.transform.position;
            Vector3 frente = cam.transform.forward; frente.y = 0f;
            if (frente.sqrMagnitude < 0.01f) frente = Vector3.forward;
            frente.Normalize();
            // De espaldas a la luz: la sombra entre Daniel y la luz (el sol o la luna, o el resplandor del cielo).
            Vector3 haciaLuz = frente;
            var sol = RenderSettings.sun;
            if (sol != null) { haciaLuz = -sol.transform.forward; haciaLuz.y = 0f; if (haciaLuz.sqrMagnitude < 0.01f) haciaLuz = frente; haciaLuz.Normalize(); }

            float alturaFija = float.NaN, alturaInicial = 0f;
            Vector3 sitio;
            if (a.comportamiento == "rama")
            {
                if (!Poste(ojo, frente, ap.distancia, out sitio)) { SonarAnimal(a.sonido, ojo + frente * ap.distancia + Vector3.up * 6f); return; }
                alturaFija = sitio.y;
            }
            else if (!Sitio(ojo, frente, haciaLuz, ap, r, out sitio)) { if (cfg.registrarEnConsola) Debug.Log("[Fauna] No hay sitio para «" + a.id + "» a la vista ahora."); return; }
            if (a.comportamiento == "bandada") alturaInicial = 6f + (float)r.NextDouble() * 4f;

            for (int i = 0; i < Mathf.Max(1, ap.cuantos); i++)
            {
                Vector3 p = sitio;
                float escala = 1f;
                if (i > 0)
                {
                    float ang = (float)(r.NextDouble() * Mathf.PI * 2.0);
                    float rad = a.comportamiento == "bandada" ? 1.5f + (float)r.NextDouble() * 4f : 1.2f + (float)r.NextDouble() * 2.5f;
                    p += new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * rad;
                    if (a.id == "jabali" && i >= 1) escala = 0.55f + 0.1f * (float)r.NextDouble();     // los rayones
                    if (a.comportamiento == "bandada") escala = 0.85f + 0.3f * (float)r.NextDouble();
                }
                if (!float.IsNaN(alturaFija)) p.y = alturaFija; else p.y = SueloEn(p);
                var go = new GameObject("FAUNA · " + (ap.ambigua ? "¿" + a.id + "?" : a.id));
                go.hideFlags = HideFlags.DontSave;
                var s = go.AddComponent<SiluetaAnimal>();
                s.Preparar(a, ap.ambigua, cfg.siluetas, p, ap.semilla + i * 101, escala, alturaFija,
                           alturaInicial + (a.comportamiento == "bandada" ? (float)r.NextDouble() * 3f : 0f));
                vivas.Add(s);
            }
        }

        /// <summary>
        /// Un sitio a «distancia» de Daniel, en su campo de visión (±55°), lo más de espaldas a la luz posible, sin nada
        /// delante, fuera de la cabaña; en el claro si el animal es del claro; el zorro, junto a la furgoneta si se puede;
        /// el lobo, en lo más alto (una loma).
        /// </summary>
        bool Sitio(Vector3 ojo, Vector3 frente, Vector3 haciaLuz, AparicionPlaneada ap, System.Random r, out Vector3 mejor)
        {
            mejor = Vector3.zero;
            var a = ap.animal;
            float dmin = cfg.siluetas.distanciaMinima + 3f;
            Vector3 casaPos = casa != null ? casa.position : new Vector3(MundoBosque.Casa.x, 0f, MundoBosque.Casa.y);
            if (a.comportamiento == "cruza")
            {
                var furgo = GameObject.Find("Coche");
                Vector3 f = furgo != null ? furgo.transform.position : new Vector3(MundoBosque.Furgoneta.x, 0f, MundoBosque.Furgoneta.y);
                Vector3 junto = f + new Vector3((float)r.NextDouble() * 4f - 2f, 0f, (float)r.NextDouble() * 4f - 2f);
                Vector3 h = junto - ojo; h.y = 0f;
                if (h.magnitude >= dmin && Vector3.Angle(frente, h) < 70f) { junto.y = SueloEn(junto); mejor = junto; return true; }
            }
            float mejorNota = float.MinValue;
            for (int k = 0; k < 14; k++)
            {
                float ang = ((float)r.NextDouble() * 2f - 1f) * 55f;
                Vector3 dir = Quaternion.Euler(0f, ang, 0f) * frente;
                float d = Mathf.Max(dmin, ap.distancia * (0.9f + 0.2f * (float)r.NextDouble()));
                Vector3 p = ojo + dir * d;
                p.y = SueloEn(p);
                if (casa != null && MundoBosque.DentroDeCasa(casa, p + Vector3.up)) continue;
                float aCasa = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(casaPos.x, casaPos.z));
                if (ctx.lugar == "cabana" && (aCasa < 12f || aCasa > 48f)) continue;   // el claro y su linde
                float nota = Vector3.Dot(dir, haciaLuz) + (float)r.NextDouble() * 0.4f;
                if (a.comportamiento == "loma") nota += (p.y - (ojo.y - 1.6f)) * 0.25f;
                if (Tapado(ojo, p + Vector3.up * (a.alto * 0.6f))) nota -= 2f;
                if (nota > mejorNota) { mejorNota = nota; mejor = p; }
            }
            return mejorNota > -1.5f;
        }

        /// <summary>Lo alto de un poste del tendido a la vista y lejos (el búho). Los postes son los de MundoBosque.</summary>
        bool Poste(Vector3 ojo, Vector3 frente, float distancia, out Vector3 sitio)
        {
            sitio = Vector3.zero;
            float mejor = float.MaxValue;
            for (int i = 0; i < MundoBosque.Postes.Length; i++)
            {
                var luz = GameObject.Find("Luz poste " + i);
                Vector2 q = MundoBosque.Postes[i];
                Vector3 p = luz != null ? luz.transform.position + Vector3.up * 0.35f : new Vector3(q.x, MundoBosque.Altura(q) + 7.4f, q.y);
                Vector3 h = p - ojo; h.y = 0f;
                float d = h.magnitude;
                if (d < cfg.siluetas.distanciaMinima + 3f || d > 65f) continue;
                float ang = Vector3.Angle(frente, h);
                if (ang > 60f) continue;
                float nota = Mathf.Abs(d - distancia) + ang * 0.3f;
                if (nota < mejor) { mejor = nota; sitio = p; }
            }
            // Hilo sendero (9/12/2026): los postes con luz ya no existen. El búho se posa en lo alto de los postes
            // apagados de la línea del Collado o en los árboles secos del sendero.
            var posaderos = MundoBosque.Posaderos;
            for (int i = 0; i < posaderos.Length; i++)
            {
                Vector2 q = new Vector2(posaderos[i].x, posaderos[i].z);
                Vector3 p = new Vector3(q.x, MundoBosque.Altura(q) + posaderos[i].y, q.y);
                Vector3 h = p - ojo; h.y = 0f;
                float d = h.magnitude;
                if (d < cfg.siluetas.distanciaMinima + 3f || d > 65f) continue;
                float ang = Vector3.Angle(frente, h);
                if (ang > 60f) continue;
                float nota = Mathf.Abs(d - distancia) + ang * 0.3f;
                if (nota < mejor) { mejor = nota; sitio = p; }
            }
            return mejor < float.MaxValue;
        }

        // ================================================================== pruebas en el editor

        [ContextMenu("Probar: un sonido de vida ya")]
        void ProbarSonido() { if (vida != null) vida.Adelantar(Time.time); }

        [ContextMenu("Probar: una sombra ya (si puede salir aquí)")]
        void ProbarSombra() { if (plan != null) plan.Adelantar(Time.time); }

        [ContextMenu("Probar: la sombra ambigua ya")]
        void ProbarAmbigua()
        {
            var corzo = cfg.siluetas.animales.Find(a => a != null && a.comportamiento == "mira_y_salta");
            if (corzo != null) Soltar(new AparicionPlaneada { animal = corzo, ambigua = true, cuantos = 1, distancia = 38f, semilla = System.Environment.TickCount });
        }

        [ContextMenu("Probar: cada animal, uno tras otro")]
        void ProbarTodos()
        {
            int k = 0;
            foreach (var a in cfg.siluetas.animales)
                Soltar(new AparicionPlaneada { animal = a, cuantos = (int)a.cuantos.max, distancia = 34f + 4f * k++, semilla = k * 7 });
        }

        [ContextMenu("Escribir el momento en la consola")]
        void Momento()
        {
            Debug.Log("[Fauna] lugar «" + ctx.lugar + "», " + ctx.hora + ", niebla " + ctx.niebla + ", día " + ctx.dia + (ctx.dentro ? ", dentro" : "")
                      + (ctx.cazaCerca ? ", cazador cerca" : "") + (ctx.enHueco ? ", hueco" : "") + " · calla: " + (vida != null ? vida.Callada ?? "no" : "?")
                      + " · candidatos: " + (vida != null ? string.Join(", ", vida.Candidatos(ctx, Time.time).ConvertAll(s => s.id).ToArray()) : "")
                      + " · sombras vivas: " + vivas.Count);
        }

        void Fallo(string sitio, System.Exception x)
        {
            if (avisados.Add("fallo:" + sitio))
                Debug.LogWarning("[Fauna] Algo ha salido mal en " + sitio + " (" + (x != null ? x.Message : "?") + "). La vida del lugar sigue sin eso.");
        }
    }
}
