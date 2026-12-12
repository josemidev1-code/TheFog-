using System;
using System.Collections;
using System.Collections.Generic;
using TheFog.Partida;
using UnityEngine;

namespace TheFog.Infectados
{
    /// <summary>
    /// El sistema de infectados en la escena. Se instala solo al arrancar el juego (no hay que colocarlo ni tocar la
    /// escena) y sobrevive a los cambios de escena. Hace cuatro cosas:
    ///
    /// 1. Conecta EngancheMotorInfectados al motor de partida (ArranquePartida.Motor) para que las cartas de la noche
    ///    sepan si hay un cazador en la puerta, lo que gruñe el perro, quién se quedó fuera…
    /// 2. «noche_fuera» (la pone el hilo cabaña si la noche pilla a Daniel en Valdara): tira el cruce con los infectados
    ///    que decide el motor y, si sale, suelta cazadores a media distancia, en la niebla, a su espalda, después de un
    ///    silencio. Formas de librarse: meterse en la furgoneta o en la iglesia (RefugioInfectados) o quedarse en una
    ///    luz cálida (LuzCalida). Cuando Daniel se encierra (se quita noche_fuera), se retiran.
    /// 3. Si un cazador alcanza a Daniel: bandera alcanzado_cazador (+ _&lt;contexto&gt;), evento DanielAlcanzado y la
    ///    pantalla de muerte (TheFog.Muerte.PantallaMuerte) con la primera muerte de muertes.json cuyas condiciones se
    ///    cumplan (infectados.json → muertesCandidatas). Lo mismo cuando el alcance lo decide una carta.
    /// 4. Sonido de las cartas de la noche en la cabaña de Daniel: la respiración a la altura de la rodilla tras la puerta,
    ///    el golpe, los cuatro apoyos en el tejado. Se oye; no se ve.
    ///
    /// Sin modelo de infectado no se coloca nada visible (CLAUDE.md, norma 1). Para verlos, asignar modeloCazador (o
    /// dejar un prefab en Resources/Infectados/infectado).
    /// </summary>
    [DefaultExecutionOrder(-450)]
    public class DirectorCazadores : MonoBehaviour
    {
        public static DirectorCazadores Instancia { get; private set; }
        /// <summary>Un cazador ha alcanzado a Daniel: (id del vecino o "", contexto: fuera, luz_baja, dentro…).</summary>
        public static event Action<string, string> DanielAlcanzado;
        /// <summary>Daniel se ha librado de un cazador: furgoneta, iglesia, cabana, luz u otro.</summary>
        public static event Action<string> DanielSeLibro;

        [Header("Modelo (sin modelo, solo se oye)")]
        [Tooltip("Prefab del infectado. Si está vacío se busca Resources/Infectados/infectado. Sin ninguno, no se ve nada.")]
        public GameObject modeloCazador;

        [Header("Comportamiento")]
        public bool cazadoresSiNocheFuera = true;
        [Tooltip("Segundos entre tiradas de cruce mientras Daniel siga fuera de noche.")]
        public float segundosEntreTiradas = 75f;
        public bool mostrarPantallaMuerte = true;
        [Tooltip("Segundos (tiempo real) entre que una carta decide el alcance y la pantalla de muerte, para leer el resultado.")]
        public float esperaMuerteCarta = 2.5f;
        public bool sonidosDeLasCartas = true;

        ReglasInfectados r;
        EngancheMotorInfectados enganche;
        MotorPartida motorConectado;
        readonly List<CazadorInfectado> sueltos = new List<CazadorInfectado>();
        readonly List<KeyValuePair<CazadorPlaneado, float>> porSoltar = new List<KeyValuePair<CazadorPlaneado, float>>();
        readonly Dictionary<CazadorInfectado, bool> interiores = new Dictionary<CazadorInfectado, bool>();
        bool nocheFueraAntes, alcanzado;
        float relojTirada, relojRefugios;
        int vezFuera;
        string libradoHoy = "";
        AudioSource fuenteCasa;
        Coroutine secuenciaCasa;

        // ------------------------------------------------------------ Instalación

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Instalar()
        {
            if (Instancia != null) return;
            var go = new GameObject("Director de cazadores");
            DontDestroyOnLoad(go);
            go.AddComponent<DirectorCazadores>();
        }

        /// <summary>Hasta cuándo (tiempo real) no se hace caso de un alcance decidido por una carta: al cargar una partida el
        /// motor repite las acciones, y si la última fue la que mató a Daniel volvería a matarle (ver el informe).</summary>

        void Awake()
        {
            if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
            Instancia = this;
            r = CargaInfectados.Reglas;
            enganche = new EngancheMotorInfectados(r);
            enganche.Alcanzado += AlAlcanzarPorCarta;
            enganche.CazadorLlegaAPuerta += AlLlegarCazadorAPuerta;
            enganche.CruceDecidido += AlDecidirCruce;
            ConectarMotor();   // antes de que el motor empiece, si ya existe (así cargar una partida repite lo mismo)
        }

        void OnDestroy()
        {
            if (Instancia != this) return;
            if (enganche != null) enganche.Desconectar();
            DesuscribirCartas();
            Instancia = null;
        }

        void ConectarMotor()
        {
            var m = ArranquePartida.Motor;
            if (m == motorConectado) { if (m != null) enganche.Conectar(m); return; }
            DesuscribirCartas();
            motorConectado = m;
            enganche.Conectar(m);
            if (m != null)
            {
                m.CartaMostrada += AlMostrarCarta;
                m.CartaResuelta += AlResolverCarta;
                m.FaseEmpezada += AlEmpezarFase;
            }
        }

        void DesuscribirCartas()
        {
            if (motorConectado == null) return;
            motorConectado.CartaMostrada -= AlMostrarCarta;
            motorConectado.CartaResuelta -= AlResolverCarta;
            motorConectado.FaseEmpezada -= AlEmpezarFase;
        }

        static EstadoPartida Estado { get { return ServicioPartida.Estado as EstadoPartida; } }

        // Hilo fauna: la vida del lugar (FAUNA.md) se calla cuando un cazador caza cerca. Solo lee; no cambia nada.
        /// <summary>¿Hay un cazador cazando cerca de este punto? Uno suelto a menos de «radio», uno a punto de soltarse
        /// (el silencio de antes) o uno en la puerta de la cabaña esta noche.</summary>
        public static bool CazaCerca(Vector3 punto, float radio)
        {
            var d = Instancia;
            if (d == null) return false;
            if (d.porSoltar.Count > 0) return true;
            float r2 = radio * radio;
            foreach (var c in d.sueltos)
                if (c != null && (c.transform.position - punto).sqrMagnitude < r2) return true;
            var e = Estado;
            return e != null && e.Bandera(EngancheMotorInfectados.CazadorEnPuerta);
        }

        // ------------------------------------------------------------ Cada fotograma

        void Update()
        {
            ConectarMotor();
            sueltos.RemoveAll(c => c == null);
            var cam = Camera.main;
            var e = Estado;

            relojRefugios -= Time.unscaledDeltaTime;
            if (relojRefugios <= 0f)
            {
                relojRefugios = 3f;
                RefugioInfectados.Asegurar("Furgoneta", TipoRefugio.Furgoneta, 1.8f);
                RefugioInfectados.Asegurar("Iglesia", TipoRefugio.Iglesia, 0f);
            }
            if (cam == null || alcanzado) return;

            // 2. La noche ha pillado a Daniel fuera.
            bool nocheFuera = cazadoresSiNocheFuera && e != null && e.Bandera(BanderasInfectados.NocheFuera);
            if (nocheFuera && !nocheFueraAntes) { vezFuera = 0; relojTirada = 0f; }
            if (!nocheFuera && nocheFueraAntes) RetirarTodos(false);
            nocheFueraAntes = nocheFuera;
            if (nocheFuera)
            {
                relojTirada -= Time.deltaTime;
                if (relojTirada <= 0f)
                {
                    relojTirada = segundosEntreTiradas;
                    Vector3 pies = cam.transform.position - Vector3.up * 1.6f;
                    PedirCruce(Ocasion.NocheFuera, Situacion.NocheFuera(LuzCalida.En(pies, r.radioLuzCalida)));
                }
            }

            // Los que esperan su momento (el silencio de antes).
            for (int i = porSoltar.Count - 1; i >= 0; i--)
            {
                if (Time.time < porSoltar[i].Value) continue;
                var plan = porSoltar[i].Key;
                porSoltar.RemoveAt(i);
                if (!nocheFuera) continue;
                Vector3 sitio;
                if (BuscarSitio(cam.transform, plan, out sitio)) Soltar(plan, sitio, false);
            }

            Librarse(cam.transform);
        }

        // ------------------------------------------------------------ Cruces y cazadores

        /// <summary>
        /// Tira un cruce para esta ocasión con los infectados que decide el motor y programa los cazadores que salgan.
        /// Lo usa noche_fuera; otros hilos pueden llamarlo (un sótano, una casa a oscuras: Situacion.Interior(...)).
        /// </summary>
        public PlanCruce PedirCruce(string ocasion, Situacion s)
        {
            var e = Estado;
            var cand = e != null ? CandidatosMotor.Fuera(e) : new List<CandidatoCruce>();
            foreach (var c in sueltos) if (c != null) cand.RemoveAll(x => x.id == c.idVecino && x.id != "");
            foreach (var p in porSoltar) cand.RemoveAll(x => x.id == p.Key.id && x.id != "");
            int semilla = e != null ? CandidatosMotor.Semilla(e) : 0;
            int dia = e != null ? e.dia : 1, niebla = e != null ? e.niebla : 0;
            var plan = CruceInfectados.Decidir(r, semilla, dia, niebla, ocasion, vezFuera++, s, cand, sueltos.Count + porSoltar.Count);
            foreach (var c in plan.cazadores) porSoltar.Add(new KeyValuePair<CazadorPlaneado, float>(c, Time.time + c.retraso));
            if (plan.HayCruce && e != null) ServicioPartida.Aplicar("bandera:" + BanderasInfectados.Cruce + "_d" + dia);
            Debug.Log("[Infectados] Cruce " + plan);
            return plan;
        }

        /// <summary>Suelta un cazador ya decidido en un sitio. interior: caza bajo techo (etapa 2 a oscuras incluida).</summary>
        public CazadorInfectado Soltar(CazadorPlaneado plan, Vector3 sitio, bool interior)
        {
            var cam = Camera.main;
            if (cam == null) return null;
            var go = new GameObject("Cazador " + (string.IsNullOrEmpty(plan.id) ? "sin nombre" : plan.id));
            go.transform.position = sitio;
            Vector3 hacia = cam.transform.position - sitio; hacia.y = 0f;
            if (hacia.sqrMagnitude > 0.01f) go.transform.rotation = Quaternion.LookRotation(-hacia.normalized);   // de espaldas a Daniel, a lo suyo
            var c = go.AddComponent<CazadorInfectado>();
            int etapa = plan.etapa;
            bool dentro = interior;
            c.Preparar(plan, r, cam.transform, () => PuedeCazar(etapa, dentro, c), Niebla01, Modelo());
            c.AlAlcanzar += AlAlcanzarEnEscena;
            sueltos.Add(c);
            interiores[c] = interior;
            return c;
        }

        bool PuedeCazar(int etapa, bool interior, CazadorInfectado c)
        {
            var e = Estado;
            bool deNoche = e == null || CandidatosMotor.DeNoche(e);
            bool oscuro = interior && c != null && !LuzCalida.AlgunaLuzEn(c.transform.position);
            // La luz cálida la mira la percepción (Daniel y el propio cazador): aquí solo la etapa, el sitio y la hora.
            return EtapasCaza.PuedeCazar(etapa, new Situacion { deNoche = deNoche, interior = interior, oscuridadTotal = oscuro }, r);
        }

        static float Niebla01()
        {
            var e = Estado;
            return e != null ? Mathf.Clamp01(e.niebla / 5f) : 0.4f;
        }

        GameObject Modelo()
        {
            if (modeloCazador != null) return modeloCazador;
            return Resources.Load<GameObject>("Infectados/infectado");
        }

        /// <summary>Media distancia, a la espalda de Daniel (fuera de su vista), en el suelo, lejos de luces cálidas y refugios.</summary>
        bool BuscarSitio(Transform cam, CazadorPlaneado plan, out Vector3 sitio)
        {
            Vector3 delante = cam.forward; delante.y = 0f;
            if (delante.sqrMagnitude < 0.01f) delante = Vector3.forward;
            delante.Normalize();
            float distancia = Mathf.Lerp(r.distanciaAparicionMin, r.distanciaAparicionMax, plan.distancia01);
            float margen = 180f - r.anguloFueraDeVista;
            float[] lados = { plan.lado, -plan.lado, plan.lado * 0.5f, 0f };
            foreach (float lado in lados)
            {
                Vector3 dir = Quaternion.Euler(0f, 180f + lado * margen, 0f) * delante;
                Vector3 p = cam.position - Vector3.up * 1.6f + dir * distancia;
                RaycastHit h;
                if (!Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out h, 60f)) continue;
                if (h.normal.y < 0.6f || Mathf.Abs(h.point.y - (cam.position.y - 1.6f)) > 6f) continue;   // ni tejados, ni copas, ni cortados
                p = h.point;
                if (LuzCalida.En(p, r.radioLuzCalida) || RefugioInfectados.En(p) != null) continue;
                sitio = p;
                return true;
            }
            sitio = Vector3.zero;
            return false;
        }

        void RetirarTodos(bool alInstante)
        {
            porSoltar.Clear();
            foreach (var c in sueltos)
                if (c != null && (alInstante || !interiores.ContainsKey(c) || !interiores[c])) Destroy(c.gameObject);
            sueltos.RemoveAll(c => c == null);
        }

        /// <summary>Daniel se ha metido en un refugio o en una luz cálida con un cazador detrás: se anota cómo se libró.</summary>
        void Librarse(Transform cam)
        {
            bool perseguido = false;
            foreach (var c in sueltos)
                if (c != null && c.Maquina != null && (c.Maquina.Estado == EstadoCazador.Mirada || c.Maquina.Estado == EstadoCazador.Carrera || c.Maquina.Estado == EstadoCazador.Retrocede))
                    perseguido = true;
            if (!perseguido) return;
            Vector3 pies = cam.position - Vector3.up * 1.6f;
            var refugio = RefugioInfectados.En(pies);
            string modo = refugio != null ? refugio.tipo.ToString().ToLowerInvariant() : (LuzCalida.En(pies, r.radioLuzCalida) ? "luz" : null);
            if (modo == null) return;
            var e = Estado;
            string clave = (e != null ? e.dia : 0) + ":" + modo;
            if (clave == libradoHoy) return;
            libradoHoy = clave;
            ServicioPartida.Aplicar("bandera:" + BanderasInfectados.Librado + "_" + modo);
            if (DanielSeLibro != null) DanielSeLibro(modo);
        }

        // ------------------------------------------------------------ Alcanzado

        void AlAlcanzarEnEscena(CazadorInfectado c)
        {
            if (alcanzado) return;
            alcanzado = true;
            string contexto = interiores.ContainsKey(c) && interiores[c] ? "dentro" : "fuera";
            if (!string.IsNullOrEmpty(r.banderaAlcanzado))
            {
                ServicioPartida.Aplicar("bandera:" + r.banderaAlcanzado);
                ServicioPartida.Aplicar("bandera:" + r.banderaAlcanzado + "_" + contexto);
            }
            foreach (var x in sueltos) if (x != null && x.Sonido != null) x.Sonido.enabled = false;   // silencio
            Avisar(c.idVecino, contexto);
            StartCoroutine(Muerte(contexto, 0.4f, false));
        }

        /// <summary>El alcance lo ha decidido una carta (EngancheMotorInfectados ya dejó la bandera).</summary>
        void AlAlcanzarPorCarta(string id, string contexto)
        {
            if (alcanzado) return;
            // Hilo menú: sustituye la tregua de 3 s. Al morir, el guardado vuelve a antes de la decisión que mata
            // (TheFog.Menu.GestorGuardado), así que cargar ya no la repite; si aun así se repite (un guardado antiguo),
            // el motor lo dice: lo que pasa mientras repite ya pasó una vez.
            if (motorConectado != null && motorConectado.Repitiendo) { Debug.Log("[Infectados] Alcance repetido al cargar la partida: no se repite la muerte."); return; }
            alcanzado = true;
            Avisar(id, contexto);
            StartCoroutine(Muerte(contexto, esperaMuerteCarta, true));
        }

        static void Avisar(string id, string contexto)
        {
            Debug.Log("[Infectados] Alcanzado por " + (string.IsNullOrEmpty(id) ? "uno sin nombre" : id) + " (" + contexto + ")");
            if (DanielAlcanzado != null) DanielAlcanzado(id ?? "", contexto);
        }

        IEnumerator Muerte(string contexto, float espera, bool esperarCarta)
        {
            if (esperarCarta)
                while (motorConectado != null && motorConectado.Esperando) yield return null;
            yield return new WaitForSecondsRealtime(espera);
            if (mostrarPantallaMuerte) TheFog.Muerte.PantallaMuerte.Mostrar(ElegirMuerte(contexto));
            RetirarTodos(true);
            // Tras la pantalla, el motor carga el último guardado (PantallaMuerte.AlContinuar); se puede volver a cazar.
            yield return new WaitForSecondsRealtime(1f);
            while (TheFog.Muerte.PantallaMuerte.Activa) yield return null;   // Hilo menú: sin tregua de 3 s (ver AlAlcanzarPorCarta)
            alcanzado = false;
        }

        /// <summary>La primera muerte candidata que exista en muertes.json y cuyas condiciones se cumplan; si no, la de reserva.</summary>
        string ElegirMuerte(string contexto)
        {
            bool dentro = contexto == "dentro";
            var lista = dentro ? r.muertesDentro : r.muertesCandidatas;
            var cat = TheFog.Muerte.CargaDatos.Muertes;
            if (cat != null && lista != null)
                foreach (string id in lista)
                {
                    var d = cat.Buscar(id);
                    if (d == null) continue;
                    bool vale = true;
                    if (d.condiciones != null)
                        foreach (string c in d.condiciones) if (!ServicioPartida.Cumple(c)) { vale = false; break; }
                    if (vale) return id;
                }
            return dentro ? r.muerteDentroPorDefecto : r.muertePorDefecto;
        }

        // ------------------------------------------------------------ Sonido de las cartas de la noche (cabaña de Daniel)

        /// <summary>Puntos de la cabaña (coordenadas locales de «CASA DE DANIEL», las de MundoBosque.LocalPuerta, por fuera).</summary>
        static readonly Vector3 LocalFueraPuerta = new Vector3(2.6f, 0.45f, 0.06f);
        // Hilo cabaña, 9/12/2026: el tejado y la trasera dependen de qué casa haya en la escena; salen de MundoBosque.
        static Vector3 LocalTejadoChimenea { get { return TheFog.Entorno.MundoBosque.LocalTejadoChimenea; } }
        static Vector3 LocalTejadoAlero { get { return TheFog.Entorno.MundoBosque.LocalTejadoAlero; } }

        Transform Casa()
        {
            var c = GameObject.Find("CASA DE DANIEL");
            return c != null ? c.transform : null;
        }

        AudioSource FuenteCasa()
        {
            if (fuenteCasa != null) return fuenteCasa;
            var go = new GameObject("Sonido de cazador (cabaña)");
            DontDestroyOnLoad(go);
            fuenteCasa = go.AddComponent<AudioSource>();
            fuenteCasa.playOnAwake = false;
            fuenteCasa.spatialBlend = 1f;
            fuenteCasa.rolloffMode = AudioRolloffMode.Linear;
            fuenteCasa.minDistance = 1.5f;
            fuenteCasa.maxDistance = 25f;
            fuenteCasa.dopplerLevel = 0f;
            go.AddComponent<AudioLowPassFilter>().cutoffFrequency = 2200f;   // a través de la madera
            return fuenteCasa;
        }

        void Secuencia(IEnumerator s)
        {
            if (secuenciaCasa != null) StopCoroutine(secuenciaCasa);
            if (fuenteCasa != null) TheFog.Sonido.Mezcla.Soltar(fuenteCasa, TheFog.Sonido.Mezcla.Efecto);   // Hilo mezcla: sin clic
            secuenciaCasa = s != null && sonidosDeLasCartas ? StartCoroutine(s) : null;
        }

        void AlEmpezarFase(int dia, string fase) { Secuencia(null); }

        void AlLlegarCazadorAPuerta(string id)
        {
            // Antes de la carta: la respiración ya está ahí, muy baja. Si Daniel no se acerca a la puerta, apenas se oye.
            var casa = Casa();
            if (casa != null) Secuencia(Respirar(casa.TransformPoint(LocalFueraPuerta), 0.35f, false, 3));   // Hilo sonido: tres y se calla
        }

        void AlDecidirCruce(PlanCruce plan)
        {
            // noche_generador: si hay algo fuera, se oye alejarse por detrás de la leñera. Nada más.
            if (plan == null || !plan.HayCruce || plan.ocasion != Ocasion.Generador) return;
            var casa = Casa();
            if (casa != null) Secuencia(Apoyos(casa.TransformPoint(TheFog.Entorno.MundoBosque.LocalTrasCasa), casa.TransformPoint(TheFog.Entorno.MundoBosque.LocalMonteDetras), 3, 0.6f));
        }

        void AlMostrarCarta(CartaDatos c)
        {
            var casa = Casa();
            if (c == null || casa == null) return;
            switch (c.id)
            {
                case "noche_mirilla": Secuencia(Respirar(casa.TransformPoint(LocalFueraPuerta), 0.8f, true, 5)); break;
                case "noche_mirilla_golpe": Secuencia(Golpe(casa.TransformPoint(LocalFueraPuerta))); break;
                case "noche_tejado": Secuencia(TrasHueco(2.5f, "tejado", Apoyos(casa.TransformPoint(LocalTejadoChimenea), casa.TransformPoint(LocalTejadoAlero), 4, 0.9f))); break;
            }
        }

        void AlResolverCarta(CartaDatos c, OpcionCarta o, string resultado)
        {
            if (c == null) return;
            if (c.id == "noche_mirilla" || c.id == "noche_mirilla_golpe" || c.id == "noche_tejado")
            {
                var casa = Casa();
                bool luz = o != null && o.efectos != null && o.efectos.Contains("bandera:luz_porche");
                if (luz && casa != null) Secuencia(Retroceso(casa.TransformPoint(LocalFueraPuerta)));
                else Secuencia(null);
            }
        }

        /// <summary>
        /// Hilo sonido y silencio: antes respiraba cada 3,5–6 s sin fin. Ahora primero se va el ambiente (el hueco antes), y
        /// luego unas pocas respiraciones («veces») cada vez más espaciadas. Después, nada: el jugador ya sabe que está ahí.
        /// </summary>
        IEnumerator Respirar(Vector3 donde, float volumen, bool unas, int veces)
        {
            var f = FuenteCasa();
            f.transform.position = donde;
            var resp = CargaInfectados.Clips(CargaInfectados.Sonidos.respiracion);
            var u = CargaInfectados.Clips(CargaInfectados.Sonidos.unas);
            var azar = new System.Random(Time.frameCount);
            float reloj = 0f, proxUnas = 9f + (float)azar.NextDouble() * 4f;
            TheFog.Sonido.Silencio.HuecoAntes(3f, "respiracion_puerta");
            yield return new WaitForSeconds(3f);
            for (int n = 0; n < Mathf.Max(1, veces); n++)
            {
                if (resp.Length > 0) f.PlayOneShot(resp[azar.Next(resp.Length)], volumen);
                TheFog.Sonido.Silencio.AvisarMiedo(0.55f);
                float espera = 6f + n * 2.5f + (float)azar.NextDouble() * 4f;
                yield return new WaitForSeconds(espera);
                reloj += espera;
                if (unas && reloj >= proxUnas && u.Length > 0) { f.PlayOneShot(u[azar.Next(u.Length)], volumen * 0.8f); proxUnas = reloj + 18f + (float)azar.NextDouble() * 10f; }
            }
            TheFog.Sonido.Silencio.SoltarHueco();
        }

        /// <summary>Hilo sonido y silencio: el ambiente se va durante «segundos» y después lo que tenga que sonar.</summary>
        IEnumerator TrasHueco(float segundos, string motivo, IEnumerator despues)
        {
            TheFog.Sonido.Silencio.HuecoAntes(segundos, motivo);
            yield return new WaitForSeconds(segundos);
            yield return despues;
            TheFog.Sonido.Silencio.SoltarHueco();
        }

        IEnumerator Golpe(Vector3 donde)
        {
            var f = FuenteCasa();
            f.transform.position = donde;
            TheFog.Sonido.Silencio.HuecoAntes(2f, "mirilla_golpe");     // Hilo sonido: el ambiente se va con el ojo
            TheFog.Sonido.Silencio.AvisarMiedo(0.8f);
            yield return new WaitForSeconds(2f);   // los dos segundos del ojo, en silencio
            var g = CargaInfectados.Clips(CargaInfectados.Sonidos.golpePuerta);
            if (g.Length > 0) f.PlayOneShot(g[0], 1f);
            yield return new WaitForSeconds(1.5f);
            TheFog.Sonido.Silencio.SoltarHueco();
        }

        IEnumerator Retroceso(Vector3 donde)
        {
            var f = FuenteCasa();
            f.transform.position = donde;
            var rr = CargaInfectados.Clips(CargaInfectados.Sonidos.retroceso);
            if (rr.Length > 0) f.PlayOneShot(rr[0], 0.7f);
            yield return Apoyos(donde, donde + new Vector3(8f, 0f, 6f), 2, 0.5f);
        }

        /// <summary>Grupos de cuatro apoyos desiguales que van de un punto a otro.</summary>
        IEnumerator Apoyos(Vector3 desde, Vector3 hasta, int grupos, float volumen)
        {
            var f = FuenteCasa();
            var a = CargaInfectados.Clips(CargaInfectados.Sonidos.apoyos);
            if (a.Length == 0) yield break;
            var azar = new System.Random(Time.frameCount);
            float[] huecos = { 0.09f, 0.15f, 0.07f, 0.55f };
            for (int g = 0; g < grupos; g++)
                for (int i = 0; i < 4; i++)
                {
                    f.transform.position = Vector3.Lerp(desde, hasta, (g * 4 + i) / (float)Mathf.Max(1, grupos * 4 - 1));
                    f.pitch = 1f + (float)azar.NextDouble() * 0.12f;
                    f.PlayOneShot(a[azar.Next(a.Length)], volumen);
                    yield return new WaitForSeconds(huecos[i] * 2.2f);
                }
            f.pitch = 1f;
        }
    }
}
