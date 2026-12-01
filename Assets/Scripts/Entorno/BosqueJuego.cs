using System.Collections;
using System.Collections.Generic;
using TheFog.Puesto;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheFog.Entorno
{
    /// <summary>
    /// Director del prólogo, «la noche del incidente»: Daniel en el cuartel al caer la noche, el diario, el informativo
    /// (la explosión de la mina ya ha ocurrido), se acuesta, despierta con el apagón, comprueba que no hay luz, linterna,
    /// bidón, generador, luces del sendero, torre, la llamada del cabo por la emisora, la primera vigilancia por las
    /// cámaras (el camino de Valdara), la vuelta al cuartel y la llegada de Fred, que llama dos veces y espera en el porche.
    /// Lleva las fases, las misiones, la interacción (E), la linterna (F) y las teclas del diario (J), el mapa (M) y el
    /// walkie (T). Va en Daniel.
    /// La pantalla la dibuja BosqueInterfaz y el sonido lo pone BosqueSonido: aquí solo se decide qué pasa.
    /// El mundo (luces, niebla, pasos, sucesos) está en BosqueJuegoMundo.cs y las secuencias en BosqueJuegoFases.cs.
    /// </summary>
    public partial class BosqueJuego : MonoBehaviour
    {
        public enum Sonido { Clic, Puerta, Liquido, Tiron, Rama, Papel, Paso }
        // Hilo integración: Dias = la partida por días tras la tarjeta de Fred (EnganchePartida.cs); va después de Fin.
        public enum Fase { Inicio, Diario, Noticia, Acostarse, Durmiendo, Madrugada, Llamada, Vigilancia, Vuelta, Fred, Fin, Dias }

        public Font fuenteHud, fuenteNota, fuenteMonitor;
        public float alcance = 2.6f;
        public GameObject figuraSendero;      // la silueta entre los árboles
        public Vector3 zonaSilueta;           // sigue sin usarse
        public RadioBosque radioCasa, radioTorre;
        public Transform generador;

        public Fase FaseActual { get { return fase; } }
        /// <summary>Tarde = true (red del pueblo), madrugada = false, tras arrancar el generador = true.</summary>
        public bool HayCorriente { get { return hayCorriente; } }
        /// <summary>Escena sin reconstruir: la garrafa sigue dentro de la cabaña.</summary>
        public bool BidonEnCasa { get { return bidonEnCasa; } }
        /// <summary>El encargo del cabo: ¿ha mirado ya la cámara del camino de Valdara?</summary>
        public bool CaminoComprobado { get { return caminoComprobado; } }
        /// <summary>¿Se fijó en quien estaba parado en la pista de la mina? Abre una pregunta en la conversación con Fred.</summary>
        public bool ObservoLaPista { get { return observoPista; } }
        /// <summary>Fred ya ha llamado y espera en el porche.</summary>
        public bool FredEspera { get { return fredLlamo; } }
        public FredLlegada Fred { get { return fred; } }

        EntornoWalker walker;
        Camera cam;
        CharacterController cuerpo;
        Light linterna;
        BosqueSonido sonido;
        BosqueInterfaz ui;
        Interactuable mirando;

        // ---- Estado
        Fase fase;
        bool bloqueado;                                   // cinemática (fundidos, dormir, final)
        bool hayCorriente = true;
        readonly HashSet<string> inventario = new HashSet<string>();
        readonly HashSet<string> comprobaciones = new HashSet<string>();
        bool diarioAbierto, leidoTodo, puedeDormir, noticiaAcabada, durmiendo;
        bool comprobado, concluyendo, salio, arrancando, lucesHechas, sonando, cabina, llamando, llamadaHecha, finalizando;
        bool bidonEnCasa, generadorEnTorre, bajoTecho;
        bool adormecido, salir3Dicho, pieTorreDicho, cabinaDicha, walkieSinLuzDicho, walkieNoOyeDicho, avisoSinGenerador;
        Coroutine informativo;                            // para poder pararla al dormir
        float tBloqueo, tAyuda, tMadrugada, tArranque, tLuces, tEnCabina, tRecordatorio, tLlamada;
        float tDiario, tNoticia, tSueno, tFuera, tSalio, tConcluir, tLlamadaHecha;
        int pistasDiario;
        bool bidonPerdido;                                // último recurso: el bidón no aparece y se reposta con la lata de reserva
        string ultimaMision, ultimoDetalle;

        // ---- Tras la llamada: cámaras, vuelta y Fred
        bool sabeExplosion, caminoComprobado, pistaDicha, observoPista, pasandoAVuelta;
        bool fredLanzado, fredLlamo, pasosDichos, esperaDicha;
        float tInicio, tCamValdara, tCamMina, tVigilancia, tJuntoACasa, tFred, tFredLlamo;
        readonly HashSet<string> indicadas = new HashSet<string>();

        // ---- Diario
        readonly List<EntradaDiario> diario = new List<EntradaDiario>();
        readonly List<bool> vista = new List<bool>();

        // ---- Monitor de cámaras
        MonitorCamaras monitor;
        RenderTexture rtMonitor;
        int camActual;

        // ---- Vídeo de la tele (hueco: normalmente no hay)
        Component video;
        RenderTexture rtVideo;
        AudioSource altavozTele;

        void Awake()
        {
            walker = GetComponent<EntornoWalker>();
            cam = walker != null && walker.cam != null ? walker.cam : GetComponentInChildren<Camera>();
            cuerpo = GetComponent<CharacterController>();
            ultimaPos = transform.position;
            Seguro(CrearLinterna);

            sonido = BosqueSonido.Crear(transform);
            ui = BosqueInterfaz.Crear(gameObject);
            ui.fuenteHud = fuenteHud; ui.fuenteNota = fuenteNota; ui.fuenteMonitor = fuenteMonitor;
            ui.jugador = transform; ui.negro = 1f;

            // Cada búsqueda por separado: que falte una cosa no deja sin cablear las demás.
            Seguro(BuscarEdificios);
            Seguro(BuscarRadios);
            Seguro(BuscarGenerador);
            Seguro(BuscarAccionables);
            Seguro(BuscarResto);
            Seguro(CalcularPuntos);
            // El constructor deja la figura activa: si no se apaga aquí, está plantada en el sendero desde la tarde.
            if (figuraSendero != null) figuraSendero.SetActive(false);
            Seguro(GuardarAmbiente);
            Seguro(PrepararLuces);
            Seguro(CrearLuzTele);
            Seguro(PrepararCristales);
            Seguro(PonerAyuda);

            foreach (var e in BosqueGuion.Diario) { diario.Add(new EntradaDiario(e[0], e[1])); vista.Add(true); }

            Debug.Log("[Bosque] Primera versión: casa=" + (casa != null) + ", torre=" + (torre != null) + ", tele=" + (tele != null)
                + ", cama=" + (cama != null) + ", generador=" + (generadorB != null) + ", luces=" + luces.Count
                + ", vídeo=" + VideoHueco.Existe);
        }

        // ------------------------------------------------------------ API para los objetos

        public bool Tiene(string clave) { return inventario.Contains(clave); }

        /// <summary>¿Queda en la escena un Recogible con esa clave?</summary>
        public bool HayRecogible(string clave)
        {
            if (clave == "garrafa" && bidonPerdido) return false;
            foreach (var r in recogibles) if (r != null && r.clave == clave && r.gameObject.activeInHierarchy) return true;
            return false;
        }

        /// <summary>Quita el bidón del inventario (lo llama GeneradorBosque al repostar).</summary>
        public void GastarBidon() { inventario.Remove("garrafa"); }

        public void Decir(string texto, float segundos)
        {
            if (string.IsNullOrEmpty(texto)) return;
            ui.Pensar(texto, segundos);
        }

        public void Objetivo(string texto)
        {
            ultimaMision = texto; ultimoDetalle = "";
            ui.Mision(texto, "");
        }

        public void Leer(string titulo, string texto)
        {
            if (bloqueado || fase == Fase.Fin || (llamando && !llamadaHecha)) return;
            sonido.Sonar(BosqueSonido.Efecto.Papel, 0.5f);
            ui.AbrirNota(titulo, texto, null);
        }

        public void Recoger(string clave)
        {
            if (string.IsNullOrEmpty(clave)) return;
            inventario.Add(clave);
            sonido.Sonar(BosqueSonido.Efecto.Clic, 0.7f);
            if (clave == "linterna")
            {
                Decir(BosqueGuion.Linterna, 4f);
                ui.Pista(BosqueGuion.LinternaTecla, 6f);
                if (linterna != null) linterna.enabled = true;
            }
            else if (clave == "garrafa")
            {
                Decir(BosqueGuion.Bidon, 4f);
                if (fase == Fase.Madrugada && tPuerta < 0f) tPuerta = Time.time + 2.5f;   // la puerta, que se cierra sola
            }
        }

        public void Sonar(Sonido s, Vector3 donde, float volumen)
        {
            switch (s)
            {
                case Sonido.Clic: sonido.SonarEn(BosqueSonido.Efecto.Clic, donde, volumen, 25f); break;
                case Sonido.Puerta:
                    sonido.SonarEn(BosqueSonido.Efecto.PuertaAbrir, donde, volumen, 25f);   // sin chirrido de bisagra
                    break;
                case Sonido.Liquido: sonido.SonarEn(BosqueSonido.Efecto.Liquido, donde, volumen, 25f); break;
                case Sonido.Tiron: sonido.SonarEn(BosqueSonido.Efecto.Tiron, donde, volumen, 25f); break;
                case Sonido.Rama: sonido.SonarEn(BosqueSonido.Efecto.Rama, donde, volumen, 40f); break;
                case Sonido.Papel: sonido.Sonar(BosqueSonido.Efecto.Papel, volumen); break;
                case Sonido.Paso: break;   // los pasos los lleva Pasos()
            }
        }

        public void GeneradorEnMarcha(GeneradorBosque g)
        {
            if (arrancando) return;
            arrancando = true; tArranque = Time.time;
            QuitarMision();
            StartCoroutine(VuelveLaLuz(g));
        }

        /// <summary>Lo que hace cada objeto «accionable» según el momento de la partida. a puede ser null (tecla).</summary>
        public void Accion(string clave, Accionable a)
        {
            if (string.IsNullOrEmpty(clave) || bloqueado || fase == Fase.Fin || (llamando && !llamadaHecha)) return;
            bool tarde = fase < Fase.Durmiendo;
            bool apagon = fase == Fase.Madrugada && !hayCorriente;
            Vector3 punto = a != null ? a.transform.position : transform.position;
            switch (clave)
            {
                case "tele":
                    if (tarde) ui.AbrirTele(VideoHueco.Reproduciendo(video) ? rtVideo : null, null);
                    else if (apagon) Comprobar("tele", BosqueSonido.Efecto.Boton, tele != null ? posTele : punto, BosqueGuion.TeleMuerta);
                    else Decir(BosqueGuion.TeleVuelve, 4f);
                    break;
                case "cama":
                    if (!tarde) Decir(BosqueGuion.CamaDespierto, 3f);
                    else if (fase <= Fase.Diario) Decir(BosqueGuion.CamaPronto, 3f);
                    else if (!puedeDormir) Decir(BosqueGuion.CamaInformativo, 3f);
                    else StartCoroutine(Dormir());
                    break;
                case "ventana":
                    if (tarde) Decir(BosqueGuion.VentanaNoche, 4f);
                    else if (apagon) { comprobaciones.Add("ventana"); Decir(BosqueGuion.VentanaApagon, 4.5f); }
                    else Decir(BosqueGuion.VentanaLuz, 4f);
                    break;
                case "interruptor":
                    if (apagon)
                    {
                        bool primera = !comprobaciones.Contains("interruptor");
                        Comprobar("interruptor", BosqueSonido.Efecto.Interruptor, punto, primera ? BosqueGuion.Interruptor1 : BosqueGuion.Interruptor2);
                    }
                    else
                    {
                        sonido.SonarEn(BosqueSonido.Efecto.Interruptor, punto, 0.7f, 10f);
                        if (hayCorriente)
                        {
                            var l = LuzPorNombre("Luz interior");
                            if (l != null) l.enabled = !l.enabled;
                        }
                    }
                    break;
                case "cuadro":
                    if (apagon) Comprobar("cuadro", BosqueSonido.Efecto.Interruptor, punto, BosqueGuion.CuadroBien);
                    else Decir(BosqueGuion.CuadroLuz, 3f);
                    break;
                case "diario": AbrirDiario(); break;
                case "mapa": AbrirMapa(); break;
                case "walkie": AbrirWalkie(); break;
            }
        }

        /// <summary>Una de las comprobaciones del apagón: cuenta una vez, suena en el objeto y Daniel dice lo que ve.</summary>
        void Comprobar(string clave, BosqueSonido.Efecto e, Vector3 punto, string texto)
        {
            comprobaciones.Add(clave);
            sonido.SonarEn(e, punto, 0.7f, 10f);
            Decir(texto, 3.5f);
        }

        /// <summary>Indicación breve, arriba a la derecha. Cada una sale una sola vez en la partida.</summary>
        void Indicar(string texto)
        {
            if (string.IsNullOrEmpty(texto) || !indicadas.Add(texto)) return;
            ui.Pista(texto, 8f);
        }

        /// <summary>La puerta del cuartel está cerrada por dentro (PuertaAbatible.bloqueada) y Daniel intenta abrirla.</summary>
        public void PuertaBloqueada(PuertaAbatible p)
        {
            if (bloqueado || fase == Fase.Fin) return;
            if (fase == Fase.Dias) { PuertaDias(); return; }   // Hilo integración: la puerta de noche la lleva el motor
            // Hilo diálogos: con Fred esperando, ir a abrir arranca la conversación (fred_porche.json); la tarjeta va al final
            // de la conversación. Sin el JSON, la entrega acaba aquí como antes.
            if (fredLlamo) { if (!finalizando && !conversando && !HablarConFred()) StartCoroutine(Final()); }
            else Decir(BosqueGuion.PuertaAun, 4f);
        }

        void AlGolpeDeFred(Vector3 donde) { sonido.SonarEn(BosqueSonido.Efecto.GolpePuerta, donde, 1f, 40f); }

        void AlPasoDeFred(Vector3 donde, bool tablas)
        {
            sonido.PasoEn(tablas ? BosqueSonido.Superficie.Madera : BosqueSonido.Superficie.Grava, donde, tablas ? 0.95f : 0.7f, tablas ? 26f : 18f);
            if (tablas && !pasosDichos && fase == Fase.Fred && bajoTecho) { pasosDichos = true; Decir(BosqueGuion.FredPasos, 3.5f); }
        }

        /// <summary>Fin del gesto de llamar (lo avisa FredLlegada; sin Fred en la escena, LlegaFred). Solo cuenta la primera vez.</summary>
        void AlLlamarFred()
        {
            if (fredLlamo) return;
            fredLlamo = true; tFredLlamo = Time.time;
            StartCoroutine(TrasLosGolpes());
        }

        /// <summary>La hora de la partida: 22:31 al empezar (6 min de juego por minuto real) y 04:17 al despertar (4 por minuto).</summary>
        public string HoraTexto()
        {
            if (fase == Fase.Dias) return HoraDias();   // Hilo integración: la hora de la fase del motor
            float minutos = fase < Fase.Madrugada
                ? 22f * 60f + 31f + Mathf.Min(86f, Mathf.Max(0f, Time.time - tInicio) * 0.1f)
                : 4f * 60f + 17f + Mathf.Min(160f, Mathf.Max(0f, Time.time - tMadrugada) / 15f);
            int m = Mathf.FloorToInt(minutos) % 1440;
            return (m / 60).ToString("00") + ":" + (m % 60).ToString("00");
        }

        public void UsarRadio(RadioBosque r)
        {
            if (r == null || bloqueado || fase == Fase.Fin || (llamando && !llamadaHecha)) return;
            if (!r.deTorre)
            {
                if (fase < Fase.Durmiendo) Decir(BosqueGuion.RadioNoche, 4.5f);
                else if (fase == Fase.Madrugada && !hayCorriente) Comprobar("radio", BosqueSonido.Efecto.Boton, r.transform.position, BosqueGuion.RadioMuerta);
                else Decir(BosqueGuion.RadioVuelve, 3.5f);
                return;
            }
            if (!hayCorriente) { Decir(BosqueGuion.EmisoraSinLuz, 4.5f); return; }
            if (fase < Fase.Durmiendo) { Decir(BosqueGuion.EmisoraCalla, 4f); return; }
            if (llamadaHecha) { Decir(BosqueGuion.EmisoraRuido, 4f); return; }
            if (!lucesHechas) { Decir(BosqueGuion.EmisoraCalla, 4f); return; }
            if (!llamando) StartCoroutine(Llamada());
        }

        // ------------------------------------------------------------ Misiones y diario

        void Mision(string[] m)
        {
            if (m == null || m.Length < 2) return;
            if (m[0] != ultimaMision)
            {
                ultimaMision = m[0]; ultimoDetalle = m[1];
                ui.Mision(m[0], m[1]);
                sonido.Sonar(BosqueSonido.Efecto.MisionNueva, 0.5f);
            }
            else if (m[1] != ultimoDetalle)
            {
                ultimoDetalle = m[1];
                ui.Mision(m[0], m[1]);
            }
        }

        /// <summary>Único camino (con Final) por el que se retira la misión de la pantalla.</summary>
        void QuitarMision()
        {
            if (ultimaMision != null)
            {
                ultimaMision = null; ultimoDetalle = null;
                ui.Mision(null, null);
                sonido.Sonar(BosqueSonido.Efecto.MisionHecha, 0.5f);
            }
        }

        void NuevaEntrada(string[] e)
        {
            if (e == null || e.Length < 2) return;
            foreach (var d in diario) if (d.fecha == e[0]) return;
            diario.Add(new EntradaDiario(e[0], e[1]));
            vista.Add(false);
            ui.Pista(BosqueGuion.DiarioNueva, 6f);
        }

        void AbrirDiario()
        {
            if (bloqueado || fase == Fase.Fin || (llamando && !llamadaHecha)) return;
            diarioAbierto = true;
            if (fase == Fase.Inicio) fase = Fase.Diario;      // lo abre antes de que acabe la entrada: vale igual
            if (fase == Fase.Diario) Mision(BosqueGuion.MLeer);
            int pagina = 0;
            for (int i = 0; i < vista.Count; i++) if (!vista[i]) { pagina = i; break; }
            ui.AbrirDiario(diario, pagina, AlPasarPagina, AlCerrarDiario);
        }

        void AlPasarPagina(int i)
        {
            sonido.Sonar(BosqueSonido.Efecto.Papel, 0.4f);
            if (i >= 0 && i < vista.Count) vista[i] = true;
            if (i >= 3) leidoTodo = true;
        }

        void AlCerrarDiario()
        {
            if (fase != Fase.Diario) return;
            Decir(leidoTodo ? BosqueGuion.DiarioCerrado : BosqueGuion.DiarioSinLeer, 3f);
            PasarANoticia();
        }

        void PasarANoticia()
        {
            fase = Fase.Noticia; tNoticia = 0f;
            if (informativo == null) informativo = StartCoroutine(Informativo());
        }

        // ------------------------------------------------------------ Mapa y walkie

        void AbrirMapa()
        {
            if (bloqueado || fase == Fase.Fin || (llamando && !llamadaHecha)) return;
            var notas = BosqueInterfaz.NotaMapa.Nada;
            if (fase >= Fase.Madrugada && !hayCorriente) notas |= BosqueInterfaz.NotaMapa.SinLuz;
            if (lucesHechas) notas |= BosqueInterfaz.NotaMapa.LucesFuncionan;
            if (sabeExplosion) notas |= BosqueInterfaz.NotaMapa.Explosion;
            if (llamadaHecha) notas |= BosqueInterfaz.NotaMapa.ValdaraSinLuz;
            if (caminoComprobado) notas |= BosqueInterfaz.NotaMapa.CaminoCerrado;

            bool hay = false; Vector3 objetivo = Vector3.zero;
            string m = ultimaMision;
            if (m != null)
            {
                if (m == BosqueGuion.MBidon[0] || m == BosqueGuion.MBidonDentro[0])
                {
                    hay = true;
                    objetivo = new Vector3(MundoBosque.Bidon.x, 0f, MundoBosque.Bidon.y);
                    foreach (var r in recogibles) if (r != null && r.clave == "garrafa") { objetivo = r.transform.position; break; }
                }
                else if (m == BosqueGuion.MRepostar[0] || m == BosqueGuion.MRepostarLejos[0] || m == BosqueGuion.MArrancar[0])
                { hay = true; objetivo = posGenerador; }
                else if (m == BosqueGuion.MTorre[0] || m == BosqueGuion.MEmisora[0] || m == BosqueGuion.MCamaras[0])
                { hay = true; objetivo = posPieTorre; }
                else if (m == BosqueGuion.MVolver[0] || m == BosqueGuion.MPuerta[0])
                { hay = true; objetivo = posPuerta; }
            }
            sonido.Sonar(BosqueSonido.Efecto.Papel, 0.6f);
            ui.AbrirMapa(notas, hay, objetivo, AlCerrarMapa);
        }

        void AlCerrarMapa() { sonido.Sonar(BosqueSonido.Efecto.Papel, 0.4f); }

        void AbrirWalkie()
        {
            if (bloqueado || fase == Fase.Fin || (llamando && !llamadaHecha)) return;
            string[] n = BosqueGuion.WalkieCanales;
            CanalWalkie[] canales;
            int canal = 0; bool senal = true;
            if (fase < Fase.Durmiendo)
            {
                canales = new[]
                {
                    new CanalWalkie(n[0], BosqueGuion.WalkieSenal, BosqueGuion.WalkieTardePuesto),
                    new CanalWalkie(n[1], BosqueGuion.WalkieSenal, BosqueGuion.WalkieTardeValdara),
                    new CanalWalkie(n[2], BosqueGuion.WalkieSenal, BosqueGuion.WalkieTardeEmergencias),
                };
            }
            else if (llamadaHecha)
            {
                canales = new[]
                {
                    new CanalWalkie(n[0], BosqueGuion.WalkieSinSenal, BosqueGuion.WalkieMudo),
                    new CanalWalkie(n[1], BosqueGuion.WalkieSinSenal, BosqueGuion.WalkiePortadora, true),
                    new CanalWalkie(n[2], BosqueGuion.WalkieSinSenal, BosqueGuion.WalkieMudo),
                };
                canal = 1; senal = false;
            }
            else if (hayCorriente)
            {
                canales = new[]
                {
                    new CanalWalkie(n[0], BosqueGuion.WalkieSenal, BosqueGuion.WalkieNadie),
                    new CanalWalkie(n[1], BosqueGuion.WalkieLlamada, BosqueGuion.WalkieConteste, true),
                    new CanalWalkie(n[2], BosqueGuion.WalkieSenal, BosqueGuion.WalkieNadie),
                };
                canal = 1;
                if (!walkieNoOyeDicho) { walkieNoOyeDicho = true; Decir(BosqueGuion.WalkieNoOye, 4.5f); }
            }
            else
            {
                canales = new[]
                {
                    new CanalWalkie(n[0], BosqueGuion.WalkieSinRepetidor, BosqueGuion.WalkieMudo, true),
                    new CanalWalkie(n[1], BosqueGuion.WalkieSinRepetidor, BosqueGuion.WalkieMudo, true),
                    new CanalWalkie(n[2], BosqueGuion.WalkieSinRepetidor, BosqueGuion.WalkieMudo, true),
                };
                senal = false;
                if (!walkieSinLuzDicho) { walkieSinLuzDicho = true; Decir(BosqueGuion.WalkieSinCorriente, 5f); }
            }
            sonido.Sonar(BosqueSonido.Efecto.WalkieAbrir, 0.6f);
            sonido.Emisor("walkie", BosqueSonido.Bucle.EstaticaRadio, Vector3.zero, senal ? 0.06f : 0.2f, 0f);
            ui.AbrirWalkie(canales, canal, AlSintonizar, AlCerrarWalkie);
        }

        void AlSintonizar(int canal) { sonido.Sonar(BosqueSonido.Efecto.Boton, 0.5f); }

        void AlCerrarWalkie()
        {
            sonido.Apagar("walkie", 0.2f);
            sonido.Sonar(BosqueSonido.Efecto.WalkiePitido, 0.4f);
        }

        // ------------------------------------------------------------ Monitor de cámaras

        public void AbrirMonitor(MonitorCamaras m)
        {
            if (m == null || m.camaras == null || m.camaras.Length == 0) return;
            if (bloqueado || fase == Fase.Fin || (llamando && !llamadaHecha)) return;
            if (!hayCorriente) { Decir(BosqueGuion.MonitorSinLuz, 4f); return; }
            int primera = -1;
            for (int i = 0; i < m.camaras.Length; i++) if (m.camaras[i] != null) { primera = i; break; }
            if (primera < 0) return;
            monitor = m; camActual = primera;
            // Durante la primera vigilancia hay alguien parado en la pista de la mina. Solo se le ve por la cámara.
            if (fase == Fase.Vigilancia) Seguro(() => { if (fred != null) fred.MostrarEnCamara(true); });
            if (rtMonitor == null) rtMonitor = new RenderTexture(320, 180, 16) { filterMode = FilterMode.Point, name = "Monitor" };
            foreach (var c in m.camaras) if (c != null) { c.targetTexture = rtMonitor; c.enabled = false; }
            m.camaras[primera].enabled = true;
            sonido.Sonar(BosqueSonido.Efecto.Clic, 0.8f);
            ui.AbrirMonitor(rtMonitor, NombreCamara());
        }

        string NombreCamara()
        {
            if (monitor != null && monitor.nombres != null && camActual >= 0 && camActual < monitor.nombres.Length) return monitor.nombres[camActual];
            return BosqueGuion.MonitorCamara + " " + (camActual + 1);
        }

        void CerrarMonitor()
        {
            if (monitor == null) return;
            var m = monitor;
            monitor = null;
            if (ui.Abierto == BosqueInterfaz.Modal.Monitor) ui.Cerrar();
            Seguro(() => { if (m.camaras != null) foreach (var c in m.camaras) if (c != null) c.enabled = false; });
            Seguro(() => { if (fred != null) fred.MostrarEnCamara(false); });
            if (fase == Fase.Vigilancia && !bloqueado)
            {
                if (caminoComprobado) StartCoroutine(TrasLasCamaras());
                else Decir(BosqueGuion.CamSinMirar, 4f);
            }
        }

        void ActualizarMonitor()
        {
            if (monitor == null) return;
            if (PInput.Pause || PInput.Quit || monitor.camaras == null || monitor.camaras.Length == 0) { CerrarMonitor(); return; }
            int n = monitor.camaras.Length;
            if (camActual < 0 || camActual >= n) camActual = 0;
            int paso = 0;
            var k = Keyboard.current;
            if (PInput.Interact || (k != null && (k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame))) paso = 1;
            else if (k != null && (k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame)) paso = -1;
            // La primera vigilancia: el encargo se cumple mirando un rato la cámara del camino de Valdara. Quien se
            // detenga en la de la pista de la mina ve la niebla cruzarla y, si aguanta, a alguien parado.
            if (fase == Fase.Vigilancia)
            {
                if (camActual == monitor.camValdara || monitor.camValdara < 0)
                {
                    tCamValdara += Time.deltaTime;
                    if (!caminoComprobado && tCamValdara > (monitor.camValdara < 0 ? 6f : 2.5f))
                    {
                        caminoComprobado = true;
                        Decir(BosqueGuion.CamValdara, 5f);
                        sonido.Sonar(BosqueSonido.Efecto.MisionHecha, 0.5f);
                    }
                }
                else if (camActual == monitor.camMina)
                {
                    tCamMina += Time.deltaTime;
                    if (!pistaDicha && tCamMina > 2f) { pistaDicha = true; Decir(BosqueGuion.CamMina1, 4.5f); }
                    if (!observoPista && tCamMina > 7f && fred != null && fred.estado == FredLlegada.Estado.EnCamara)
                    { observoPista = true; Decir(BosqueGuion.CamMina2, 5f); }
                }
            }
            if (paso == 0) return;
            if (monitor.camaras[camActual] != null) monitor.camaras[camActual].enabled = false;
            for (int i = 0; i < n; i++)   // salta los huecos de la lista
            {
                camActual = (camActual + paso + n) % n;
                if (monitor.camaras[camActual] != null) break;
            }
            if (monitor.camaras[camActual] != null) monitor.camaras[camActual].enabled = true;
            sonido.Sonar(BosqueSonido.Efecto.Clic, 0.6f);
            ui.MonitorNombre(NombreCamara());
        }

        // ------------------------------------------------------------ Bucle

        void Update()
        {
            // 1. Fin: solo queda soltar el ratón o salir.
            if (fase == Fase.Fin)
            {
                if (walker != null) walker.congelado = true;
                if (PInput.Pause) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
                if (PInput.Quit) Application.Quit();
                return;
            }

            // Un monitor destruido con su pantalla abierta dejaría la partida parada: se cierra.
            if (monitor == null && ui.Abierto == BosqueInterfaz.Modal.Monitor) ui.Cerrar();

            // 2. Con pantalla abierta o en una cinemática, Daniel ni anda ni mira.
            // Hilo diálogos: también mientras dura una conversación.
            // Hilo integración: y con una carta, la puerta o la madrugada en pantalla.
            if (walker != null) walker.congelado = bloqueado || conversando || PantallaDiasAbierta || monitor != null || ui.Abierto != BosqueInterfaz.Modal.Ninguno;

            // 3. Mundo que se mueve solo y línea de teclas.
            TeleLuz();
            Ambiente();
            var k = Keyboard.current;
            if (k != null && k.f1Key.wasPressedThisFrame) tAyuda = Time.unscaledTime + 16f;
            // Brújula y hora arriba; accesos de mapa, diario y walkie abajo (se quitan mientras se ve la ayuda de F1).
            ui.rumbo = transform.eulerAngles.y;
            ui.hora = fase == Fase.Durmiendo ? null : HoraTexto();
            ui.accesos = Time.unscaledTime > tAyuda;
            bool sinLeer = false;
            for (int i = 0; i < vista.Count; i++) if (!vista[i]) { sinLeer = true; break; }
            ui.diarioNuevo = sinLeer;
            ui.walkieLlama = lucesHechas && !llamando && !llamadaHecha;

            // 4. Guardián de cinemáticas: ninguna dura más de 60 s.
            if (bloqueado) tBloqueo += Time.deltaTime; else tBloqueo = 0f;
            if (tBloqueo > 90f)
            {
                tBloqueo = 0f;
                Debug.LogWarning("[Bosque] Cinemática atascada: se libera al jugador.");
                if (llamadaHecha && fase != Fase.Dias)   // Hilo integración: en los días solo se libera al jugador
                {
                    string hora = HoraTexto();
                    fase = Fase.Fin;
                    finalizando = true;
                    ui.negro = 1f; ui.aviso = null; ui.accesos = false; ui.hora = null;
                    ui.Tarjeta(BosqueGuion.FinTitulo, string.Format(BosqueGuion.FinCuerpo, hora), BosqueGuion.FinPie);
                    return;
                }
                bool despierta = durmiendo && fase < Fase.Madrugada;
                if (fase == Fase.Inicio)
                {
                    fase = Fase.Diario;
                    Mision(Accionable_("diario") != null ? BosqueGuion.MDiario : BosqueGuion.MDiarioTecla);
                }
                if (despierta) { hayCorriente = false; tMadrugada = Time.time; fase = Fase.Madrugada; }
                ui.negro = 0f; ui.QuitarTarjeta();
                bloqueado = false;
                if (despierta) { Seguro(() => Corriente(false, false)); Seguro(() => Ambientar(true)); Seguro(Despertar); }
            }

            // 5. Monitor de cámaras: lleva sus propias teclas.
            if (monitor != null) { Redes(); ActualizarMonitor(); return; }
            // 6. Pantalla abierta: la interfaz atiende sus teclas y se corta el frame.
            if (ui.ProcesarEntrada()) { ui.aviso = null; Redes(); return; }
            // Hilo diálogos: en conversación las teclas son del DialogoReproductor; aquí no se usa ni se abre nada.
            if (conversando) { mirando = null; ui.aviso = null; VigilarConversacion(); return; }
            // Hilo integración: la partida por días (cartas, puerta, madrugada); con su pantalla abierta no se usa nada más.
            if (ActualizarDias()) { mirando = null; ui.aviso = null; return; }
            // 7. Cinemática.
            if (bloqueado) { ui.aviso = null; return; }

            // 8. Durante la llamada Daniel tiene el micrófono en la mano: no usa ni abre nada.
            if (llamando && !llamadaHecha) { mirando = null; ui.aviso = null; }
            else
            {
                // 9. Qué tiene delante.
                mirando = Delante();
                ui.aviso = mirando != null ? mirando.Rotulo : null;
                // 10. Teclas: solo una por frame.
                if (PInput.Interact) { if (mirando != null) mirando.Usar(this); }
                else if (k != null)
                {
                    if (k.jKey.wasPressedThisFrame) AbrirDiario();
                    else if (k.mKey.wasPressedThisFrame) AbrirMapa();
                    else if (k.tKey.wasPressedThisFrame) AbrirWalkie();
                    else if ((k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)
                             && puedeDormir && fase < Fase.Durmiendo && (cama == null || camaEnganchada)) StartCoroutine(Dormir());
                }
            }

            // 11. Linterna.
            if (PInput.Flashlight && Tiene("linterna") && linterna != null)
            {
                linterna.enabled = !linterna.enabled;
                sonido.Sonar(BosqueSonido.Efecto.Clic, 0.6f);
            }

            // 12. Lo demás.
            Pasos();
            Sucesos();
            Vigilar();
            if (Application.isEditor) Depuracion();
        }

        /// <summary>Lo que avanza la partida sin que el jugador pulse nada: misiones derivadas del estado, respaldos por tiempo, la torre.</summary>
        void Vigilar()
        {
            Redes();
            Vector3 pos = transform.position;
            bool enCasa = MundoBosque.DentroDeCasa(casa, pos);

            // ---- Tarde-noche
            if (fase == Fase.Diario)
            {
                tDiario += Time.deltaTime;
                if (!diarioAbierto && ((pistasDiario == 0 && tDiario > 25f) || (pistasDiario == 1 && tDiario > 70f)))
                { pistasDiario++; ui.Pista(BosqueGuion.DiarioRecuerda, 5f); }
                if (tDiario > 180f) PasarANoticia();
            }
            else if (fase == Fase.Noticia)
            {
                // Red: el informativo dura unos 85 s. Si se ha quedado por el camino, se da por acabado.
                tNoticia += Time.deltaTime;
                if (tNoticia > 150f && !noticiaAcabada)
                {
                    Debug.LogWarning("[Bosque] El informativo no ha terminado a tiempo: se da por acabado.");
                    puedeDormir = true; noticiaAcabada = true;
                    fase = Fase.Acostarse;
                    Mision(cama != null ? BosqueGuion.MAcostarse : BosqueGuion.MAcostarseTecla);
                }
            }
            if (fase < Fase.Durmiendo && noticiaAcabada && !durmiendo)
            {
                if (fase == Fase.Noticia) fase = Fase.Acostarse;
                tSueno += Time.deltaTime;
                if (cama == null) { if (tSueno > 25f) StartCoroutine(Dormir()); }
                else if (!adormecido && ((tSueno > 240f && enCasa) || tSueno > 480f))
                { adormecido = true; StartCoroutine(Adormecer()); }
            }

            // ---- Madrugada: la misión sale del estado, no de un orden fijo.
            if (fase == Fase.Madrugada && !llamando)
            {
                int presentes = (tele != null ? 1 : 0) + (radioCasa != null ? 1 : 0) + (ventana != null ? 1 : 0)
                              + (Accionable_("interruptor") != null ? 1 : 0) + (Accionable_("cuadro") != null ? 1 : 0);
                int necesarias = Mathf.Min(2, presentes);
                if (!comprobado && !concluyendo && (comprobaciones.Count >= necesarias || Time.time - tMadrugada > 90f))
                    StartCoroutine(ConcluirApagon());
                if (concluyendo && !comprobado && Time.time - tConcluir > 20f) comprobado = true;   // red: ConcluirApagon dura 6 s

                if (!salio && !enCasa)
                {
                    salio = true; tSalio = Time.time;
                    StartCoroutine(Salida());
                }
                if (!enCasa)
                {
                    tFuera += Time.deltaTime;
                    if (!salir3Dicho && tFuera > 20f) { salir3Dicho = true; Decir(BosqueGuion.Salir3, 3.5f); }
                }

                // Sin generador en la escena: la luz vuelve sola al poco de salir.
                if (generadorB == null && salio && !arrancando && Time.time - tSalio > 25f)
                {
                    if (!avisoSinGenerador) { avisoSinGenerador = true; Debug.LogWarning("[Bosque] Sin generador: vuelve la luz sola."); }
                    GeneradorEnMarcha(null);
                }

                bool repostado = generadorB != null ? generadorB.Repostado : arrancando;
                // Último recurso: diez minutos de madrugada sin dar con el bidón (enterrado, fuera del mapa). Se deja repostar sin él.
                if (!bidonPerdido && !repostado && !Tiene("garrafa") && Time.time - tMadrugada > 600f)
                {
                    bidonPerdido = true;
                    Debug.LogWarning("[Bosque] El bidón no aparece: el generador se podrá repostar sin él.");
                }
                // Con cada misión del apagón, una indicación breve la primera vez (comprobar la luz, la gasolina, el generador).
                if (!comprobado)
                {
                    Mision(BosqueGuion.MComprobar);
                    if (Time.time - tMadrugada > 7f && Accionable_("interruptor") != null) Indicar(BosqueGuion.PistaLuz);
                }
                else if (!Tiene("linterna") && HayRecogible("linterna")) { Mision(BosqueGuion.MLinterna); Indicar(BosqueGuion.PistaLinterna); }
                else if (!repostado && !Tiene("garrafa") && HayRecogible("garrafa"))
                {
                    Mision(bidonEnCasa ? BosqueGuion.MBidonDentro : BosqueGuion.MBidon);
                    if (!bidonEnCasa && salio && Time.time - tSalio > 9f) Indicar(BosqueGuion.PistaGasolina);
                }
                else if (!repostado)
                {
                    Mision(generadorEnTorre ? BosqueGuion.MRepostarLejos : BosqueGuion.MRepostar);
                    if (!generadorEnTorre) Indicar(BosqueGuion.PistaGenerador);
                }
                else if (!arrancando) { Mision(BosqueGuion.MArrancar); Indicar(BosqueGuion.PistaArranque); }
                else if (!lucesHechas) { }   // la misión se retiró al arrancar; no hay ninguna mientras vuelven las luces
                else if (!cabina) Mision(BosqueGuion.MTorre);
                else Mision(BosqueGuion.MEmisora);
            }

            // ---- Camino a la torre
            if (lucesHechas && !llamando && fase == Fase.Madrugada)
            {
                Vector2 xz = new Vector2(pos.x, pos.z);
                float d = Vector2.Distance(xz, new Vector2(posPieTorre.x, posPieTorre.z));
                bool hayEmisora = radioTorre != null || torre != null;
                bool enEmisora = MundoBosque.EnCabina(torre, pos) || (hayEmisora && Vector3.Distance(pos, posEmisora) < 3.5f);

                if (!sonando && d < 32f)
                {
                    sonando = true;
                    sonido.Emisor("llamada", BosqueSonido.Bucle.LlamadaEmisora, posEmisora, 0.6f, 40f);
                    sonido.EmisorVolumen("emisora", 0.45f, 1f);
                    if (radioTorre != null) radioTorre.rotulo = BosqueGuion.RotEmisoraContestar;
                }
                if (!pieTorreDicho && d < 10f && pos.y - posPieTorre.y < 5f)
                {
                    pieTorreDicho = true;
                    Decir(generadorEnTorre ? BosqueGuion.PieTorreConMotor : BosqueGuion.PieTorre, 6f);
                    sonido.Musica(BosqueSonido.Pista.Torre, 0.40f, 5f);
                }
                if (enEmisora && !cabinaDicha)
                {
                    cabinaDicha = true; cabina = true;
                    Decir(BosqueGuion.Cabina, 5f);
                }
                if (!cabina && d > 32f && Time.time - tRecordatorio > 120f)
                {
                    tRecordatorio = Time.time;
                    StartCoroutine(Recordatorio());
                }
                // Sin bloqueo: si está junto a la emisora y no la usa, acaba cogiendo el micrófono él solo.
                if (enEmisora)
                {
                    tEnCabina += Time.deltaTime;
                    if (tEnCabina > (radioTorre != null ? 90f : 8f))
                    {
                        Decir(BosqueGuion.EmisoraCoges, 3f);
                        StartCoroutine(Llamada());
                    }
                }
                else if (!hayEmisora && Time.time - tLuces > 240f) StartCoroutine(Llamada());
                else if (Time.time - tLuces > 1200f)
                {
                    // Último recurso: veinte minutos con luz y sin llegar a la emisora (torre inaccesible). La llamada entra igual.
                    Debug.LogWarning("[Bosque] Veinte minutos sin llegar a la emisora: la llamada entra donde esté Daniel.");
                    StartCoroutine(Llamada());
                }
            }

            // ---- Primera vigilancia: el camino de Valdara, por las cámaras de la cabina
            if (fase == Fase.Vigilancia)
            {
                Mision(BosqueGuion.MCamaras);
                tVigilancia += Time.deltaTime;
                // Red: sin monitor en la escena, o tras ocho minutos sin dar con la cámara, el camino se da por visto.
                if (!pasandoAVuelta && ((monitores.Length == 0 && tVigilancia > 12f) || tVigilancia > 480f))
                {
                    if (!caminoComprobado) Debug.LogWarning("[Bosque] El camino de Valdara no se ha mirado por las cámaras: se da por visto.");
                    caminoComprobado = true;
                    StartCoroutine(TrasLasCamaras());
                }
            }
            // ---- Vuelta al cuartel: al entrar, Daniel cierra y Fred se pone en camino
            else if (fase == Fase.Vuelta)
            {
                Mision(BosqueGuion.MVolver);
                if (enCasa)
                {
                    if (!fredLanzado) { fredLanzado = true; StartCoroutine(LlegaFred()); }
                }
                else if (Vector2.Distance(new Vector2(pos.x, pos.z), MundoBosque.Casa) < 11f)
                {
                    tJuntoACasa += Time.deltaTime;
                    if (!esperaDicha && tJuntoACasa > 45f) { esperaDicha = true; Decir(BosqueGuion.EsperaDentro, 4.5f); }
                }
            }
            // ---- Fred espera en el porche: la entrega acaba al ir a abrir, o sola al cabo de un rato
            else if (fase == Fase.Fred)
            {
                if (fredLlamo && !finalizando && Time.time - tFredLlamo > 75f) StartCoroutine(Final());
            }
        }

        /// <summary>Redes por tiempo, por si una corrutina muere: se miran también con una pantalla abierta.</summary>
        void Redes()
        {
            if (arrancando && !lucesHechas && Time.time - tArranque > 75f)     // VuelveLaLuz dura unos 40 s
            {
                Debug.LogWarning("[Bosque] Las luces no han vuelto a tiempo: se encienden todas de golpe.");
                hayCorriente = true;
                tLuces = Time.time; tRecordatorio = Time.time;
                lucesHechas = true;
                Seguro(() => TodasLasLuces(true));
                Seguro(VuelveLaCasa);
                Seguro(() => { if (figuraSendero != null) figuraSendero.SetActive(true); });
            }
            if (llamando && !llamadaHecha && Time.time - tLlamada > 150f)      // la llamada dura unos 95 s
            {
                Debug.LogWarning("[Bosque] La llamada no ha terminado a tiempo: se pasa a las cámaras.");
                TrasLaLlamada();
            }
            if (fase == Fase.Fred && !fredLlamo && Time.time - tFred > 200f)   // de cerrar la puerta a los golpes pasan unos 60 s
            {
                Debug.LogWarning("[Bosque] Fred no ha llamado a tiempo: se da la llamada por hecha.");
                AlLlamarFred();
            }
        }

        /// <summary>Atajos de prueba, solo en el editor: F9 dormir, F10 al generador con todo, F11 a la cabina, F12 ante el cuartel con el encargo hecho.</summary>
        void Depuracion()
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (k.f9Key.wasPressedThisFrame && fase >= Fase.Diario && fase < Fase.Durmiendo)
            {
                noticiaAcabada = true; puedeDormir = true;
                StartCoroutine(Dormir());
            }
            else if (k.f10Key.wasPressedThisFrame && fase == Fase.Madrugada)
            {
                comprobado = true; concluyendo = true;
                inventario.Add("linterna"); inventario.Add("garrafa");
                if (walker != null) walker.Teleport(posGenerador + new Vector3(1.5f, 0.3f, 0f));
            }
            else if (k.f11Key.wasPressedThisFrame)
            {
                if (walker != null && torre != null) walker.Teleport(torre.TransformPoint(new Vector3(0.3f, 17.9f, 0.3f)));
            }
            else if (k.f12Key.wasPressedThisFrame && fase >= Fase.Madrugada && fase < Fase.Vuelta && !llamando)
            {
                // Como si ya hubiera arrancado el generador, hablado con el cabo y mirado las cámaras: delante del porche.
                comprobado = true; concluyendo = true; salio = true; arrancando = true;
                hayCorriente = true;
                Seguro(() => TodasLasLuces(true));
                Seguro(VuelveLaCasa);
                lucesHechas = true; sonando = true; cabina = true; llamando = true; llamadaHecha = true;
                caminoComprobado = true; pasandoAVuelta = true;
                inventario.Add("linterna");
                fase = Fase.Vuelta;
                if (walker != null && casa != null) walker.Teleport(casa.TransformPoint(new Vector3(7f, 0.6f, 0f)));
            }
        }
    }
}
