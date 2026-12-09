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
    /// bidón, generador, luces del sendero, torre, la llamada del cabo por la emisora, la primera vigilancia con la
    /// tablet de cámaras (reportar el camino de Valdara), la vuelta al cuartel, la llegada de Fred, que llama dos veces
    /// y espera en el porche, y la conversación con él en la puerta: dos preguntas y tres decisiones (abrir, pasarle
    /// una manta sin abrir, no abrir).
    /// Lleva las fases, las misiones, la interacción (E), la linterna (F) y las teclas del diario (J), el mapa (M), el
    /// walkie (T) y la tablet (C). Va en Daniel.
    /// La pantalla la dibuja BosqueInterfaz y el sonido lo pone BosqueSonido: aquí solo se decide qué pasa.
    /// El mundo (luces, niebla, pasos, sucesos) está en BosqueJuegoMundo.cs y las secuencias en BosqueJuegoFases.cs.
    /// </summary>
    public partial class BosqueJuego : MonoBehaviour
    {
        public enum Sonido { Clic, Puerta, Liquido, Tiron, Rama, Papel, Paso, PuertaAbrir, PuertaCerrar, Portazo, Cerrojo }
        public enum Fase { Inicio, Diario, Noticia, Acostarse, Durmiendo, Madrugada, Llamada, Vigilancia, Vuelta, Fred, Fin, Dias }
        /// <summary>Lo que Daniel decide con Fred en la puerta (los mismos valores que $fred en Twine). No contestar es Rechazado.</summary>
        public enum DecisionFred { Pendiente, Acogido, Manta, Rechazado }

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
        /// <summary>El encargo del cabo: ¿ha dado ya parte del camino de Valdara (reportar en su cámara)?</summary>
        public bool CaminoComprobado { get { return caminoComprobado; } }
        /// <summary>¿Reportó a quien estaba parado en la pista de la mina? Abre una pregunta en la conversación con Fred.</summary>
        public bool ObservoLaPista { get { return observoPista; } }
        /// <summary>Daniel lleva la tablet de cámaras (se coge en el banco de la cabina tras la llamada del cabo).</summary>
        public bool TieneTablet { get { return Tiene("tablet"); } }
        /// <summary>Pilas de la tablet, de 0 a 1.</summary>
        public float Pilas { get { return pilas; } }
        /// <summary>Lo anotado en la pestaña Avisos, el más nuevo primero.</summary>
        public IList<AvisoTablet> AvisosTablet { get { return avisos; } }
        /// <summary>Cámara que se está viendo en la tablet; -1 con la tablet guardada.</summary>
        public int CamaraActual { get { return monitor != null ? camActual : -1; } }
        /// <summary>Partes dados donde no había nada que anotar.</summary>
        public int PartesEnFalso { get { return partesEnFalso; } }
        /// <summary>Fred ya ha llamado y espera en el porche.</summary>
        public bool FredEspera { get { return fredLlamo; } }
        public FredLlegada Fred { get { return fred; } }
        /// <summary>Lo decidido con Fred en la puerta.</summary>
        public DecisionFred Decision { get { return decisionFred; } }
        /// <summary>Daniel está hablando con Fred: mira, pero no anda ni usa nada.</summary>
        public bool Conversando { get { return conversando; } }
        /// <summary>Las opciones que hay ahora en pantalla (índices de BosqueGuion.FredOpciones); null si no se está eligiendo.</summary>
        public IList<int> OpcionesDeFred { get { return eligiendo ? opciones : null; } }
        /// <summary>Cuál de ellas está marcada (posición en la lista).</summary>
        public int OpcionMarcada { get { return opcion; } }
        public IList<EntradaDiario> EntradasDelDiario { get { return diario; } }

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
        bool sabeExplosion, caminoComprobado, observoPista, pasandoAVuelta;
        bool fredLanzado, fredLlamo, pasosDichos, esperaDicha;
        float tInicio, tVigilancia, tJuntoACasa, tFred, tFredLlamo;
        readonly HashSet<string> indicadas = new HashSet<string>();

        // ---- La conversación con Fred
        DecisionFred decisionFred;
        bool conversando, eligiendo, saltar;              // saltar: el jugador ha pulsado E para pasar la frase
        bool hablado, preguntoDeDonde, preguntoPista;     // lo que se ha dicho (para el diario)
        bool fredInsistio, fredSeMarcha, sinContestar, radioProbada, mapaAtajo;
        readonly List<int> opciones = new List<int>();    // índices de BosqueGuion.FredOpciones que hay en pantalla
        int opcion, opcionElegida = -1, frameOpciones;
        float tConversa;
        Coroutine conversacion;

        // ---- Pausa y confirmación de salida: 0 = nada, 1 = menú de pausa, 2 = «¿Salir del juego?»
        int pausa, pausaMarcada;
        bool salidaDesdeElFinal;                          // la pregunta se abrió en la tarjeta final: no hay partida que parar

        // ---- Diario
        readonly List<EntradaDiario> diario = new List<EntradaDiario>();
        readonly List<bool> vista = new List<bool>();

        // ---- Tablet de cámaras: se coge en el banco de la cabina y desde entonces se abre con C en cualquier sitio
        MonitorCamaras monitor;                           // el puesto del que salen las cámaras; solo con la tablet abierta
        RenderTexture rtMonitor;
        int camActual, pestana;                           // pestana: 0 = Cámaras, 1 = Avisos
        float pilas = 0.94f;
        readonly List<AvisoTablet> avisos = new List<AvisoTablet>();
        int avisosSinVer, avisosNuevos;                   // sin ver (número junto a la pestaña) y recién llegados (en ámbar)
        float tReporte = -1f, tZumbido;                   // tReporte: cuándo se resuelve el parte en curso (-1 = ninguno)
        int camReporte, partesEnFalso;
        bool movimientoAvisado, teclaTabletDicha;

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
            sonido.BajoTecho = EstaBajoTecho;       // lo que suena al otro lado de una pared se oye apagado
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
            if (TheFog.Vistas.VistaFog.Decir(texto)) return;     // Hilo vistas 2: con una vista abierta, lo piensa dentro de ella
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
                // Las puertas no chirrían: el pestillo al abrir, la madera al encajar y el portazo de la que se cierra sola.
                case Sonido.PuertaAbrir: sonido.SonarEn(BosqueSonido.Efecto.PuertaAbrir, donde, volumen, 14f); break;
                case Sonido.Puerta:
                case Sonido.PuertaCerrar: sonido.SonarEn(BosqueSonido.Efecto.PuertaCerrar, donde, volumen, 22f); break;
                case Sonido.Portazo: sonido.SonarEn(BosqueSonido.Efecto.PuertaSola, donde, volumen, 40f); break;
                case Sonido.Cerrojo: sonido.SonarEn(BosqueSonido.Efecto.Cerrojo, donde, volumen, 12f); break;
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
            if (bloqueado || fase == Fase.Fin || conversando) return;
            if (fase == Fase.Dias) { PuertaDias(); return; }
            if (finalizando) return;
            // Con Fred esperando en el porche, ir a la puerta es contestar: empieza la conversación, con la hoja cerrada.
            if (fredLlamo && decisionFred == DecisionFred.Pendiente && !fredSeMarcha) conversacion = StartCoroutine(ConversacionFred());
            else if (fredLlamo) Decir(BosqueGuion.PuertaYaEsta, 3.5f);
            else Decir(BosqueGuion.PuertaAun, 4f);
        }

        /// <summary>
        /// Las teclas de la conversación (la interfaz solo dibuja). Mientras hablan, E pasa a la frase siguiente. Con la
        /// lista en pantalla: W/S (o flechas, o la cruceta) marcan, E o Intro deciden y 1-5 eligen directamente.
        /// </summary>
        void ActualizarConversacion()
        {
            var k = Keyboard.current;
            var g = Gamepad.current;
            if (!eligiendo)
            {
                if (PInput.Interact) saltar = true;
                return;
            }
            int n = opciones.Count;
            if (n == 0 || Time.frameCount == frameOpciones) return;       // la E que pasó la última frase no elige
            bool arriba = (k != null && (k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame)) || (g != null && g.dpad.up.wasPressedThisFrame);
            bool abajo = (k != null && (k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame)) || (g != null && g.dpad.down.wasPressedThisFrame);
            if (arriba != abajo)
            {
                opcion = (opcion + (abajo ? 1 : n - 1)) % n;
                sonido.Sonar(BosqueSonido.Efecto.Clic, 0.4f);
                ui.OpcionMarcada(opcion);
                return;
            }
            int directa = -1;
            if (k != null)
            {
                if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) directa = 0;
                else if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) directa = 1;
                else if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) directa = 2;
                else if (k.digit4Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame) directa = 3;
                else if (k.digit5Key.wasPressedThisFrame || k.numpad5Key.wasPressedThisFrame) directa = 4;
            }
            if (directa >= 0 && directa < n) { opcion = directa; ui.OpcionMarcada(opcion); opcionElegida = opciones[opcion]; return; }
            bool decide = PInput.Interact || (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame));
            if (decide) opcionElegida = opciones[Mathf.Clamp(opcion, 0, n - 1)];
        }

        /// <summary>
        /// Cada nudillo de Fred. Suena un palmo por dentro de la hoja: la puerta es lo que vibra, así que desde dentro se
        /// oye claro y fuerte (es el momento más alto de la entrega), no apagado como lo que pasa en el porche.
        /// </summary>
        void AlGolpeDeFred(Vector3 donde)
        {
            if (casa != null)
            {
                Vector3 adentro = casa.position - donde; adentro.y = 0f;
                if (adentro.sqrMagnitude > 0.01f) donde += adentro.normalized * 0.3f;
            }
            sonido.SonarEn(BosqueSonido.Efecto.GolpePuerta, donde, 1f, 40f);
        }

        void AlPasoDeFred(Vector3 donde, bool tablas)
        {
            // Con Daniel dentro llegan apagados por la pared (BosqueSonido.BajoTecho): primero la grava, luego las tablas.
            sonido.PasoEn(tablas ? BosqueSonido.Superficie.Madera : BosqueSonido.Superficie.Grava, donde, tablas ? 0.8f : 0.55f, tablas ? 26f : 20f);
            // Hilo sonido: el hueco antes. Al pisar el porche, el ambiente empieza a irse; los dos golpes llegan en el casi nada.
            if (tablas && !fredLlamo && fase == Fase.Fred) TheFog.Sonido.Silencio.HuecoAntes(3f, "fred");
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
                else
                {
                    Decir(BosqueGuion.RadioVuelve, 3.5f);
                    if (decisionFred == DecisionFred.Rechazado) radioProbada = true;     // «cuando regresas de la radio, el porche está vacío»
                }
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
            if (mapaAtajo) notas |= BosqueInterfaz.NotaMapa.Atajo;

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
                else if (m == BosqueGuion.MTorre[0] || m == BosqueGuion.MEmisora[0] || (m == BosqueGuion.MCamaras[0] && !Tiene("tablet")))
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

        // ------------------------------------------------------------ Tablet de cámaras

        /// <summary>
        /// El puesto de cámaras del banco de la cabina (E). La primera vez Daniel se lleva la tablet; después, la abre.
        /// No se la lleva hasta que el cabo le hace el encargo: así las cámaras entran en la partida en su momento.
        /// </summary>
        public void AbrirMonitor(MonitorCamaras m)
        {
            if (m == null || bloqueado || fase == Fase.Fin || (llamando && !llamadaHecha)) return;
            if (!Tiene("tablet"))
            {
                if (!hayCorriente) { Decir(BosqueGuion.MonitorSinLuz, 4f); return; }
                if (fase < Fase.Durmiendo) { Decir(BosqueGuion.TabletTarde, 4f); return; }
                if (!llamadaHecha) { Decir(BosqueGuion.TabletAntes, 4f); return; }
                inventario.Add("tablet");
                m.rotulo = BosqueGuion.RotTabletMirar;
                if (m.seLleva) m.gameObject.SetActive(false);       // el modelo de la tablet deja el banco
            }
            AbrirTablet(m);
        }

        /// <summary>Abre la tablet (tecla C, o E en el puesto). m = null: las cámaras del primer puesto de la escena.</summary>
        void AbrirTablet(MonitorCamaras m)
        {
            if (bloqueado || fase == Fase.Fin || (llamando && !llamadaHecha) || !Tiene("tablet")) return;
            if (m == null)
                foreach (var x in monitores) if (x != null && x.camaras != null && x.camaras.Length > 0) { m = x; break; }
            if (m == null || m.camaras == null || m.camaras.Length == 0) return;
            int primera = -1;
            for (int i = 0; i < m.camaras.Length; i++) if (m.camaras[i] != null) { primera = i; break; }
            if (primera < 0) return;
            monitor = m;
            // Se abre en la última cámara que se miró.
            if (camActual < 0 || camActual >= m.camaras.Length || m.camaras[camActual] == null) camActual = primera;
            pestana = 0; tReporte = -1f; avisosNuevos = 0;
            // 392 × 220: en la pantalla de la tablet cada punto de la cámara mide lo mismo que uno del mundo (540 líneas).
            if (rtMonitor == null) rtMonitor = new RenderTexture(392, 220, 16) { filterMode = FilterMode.Point, name = "Tablet" };
            foreach (var c in m.camaras) if (c != null) { c.targetTexture = rtMonitor; c.enabled = false; }
            m.camaras[camActual].enabled = hayCorriente;
            sonido.Sonar(BosqueSonido.Efecto.Clic, 0.8f);
            var nombres = new string[m.camaras.Length];
            for (int i = 0; i < nombres.Length; i++) nombres[i] = NombreCamara(m, i);
            ui.AbrirMonitor(rtMonitor, nombres, camActual);
            ui.TabletAvisos(avisos, 0);
            GuiaDeLaTablet();
        }

        string NombreCamara(MonitorCamaras m, int i)
        {
            string[] n = BosqueGuion.CamarasNombres;
            if (i >= 0 && i < n.Length && (m == null || m.camaras == null || m.camaras.Length == n.Length)) return n[i];
            if (m != null && m.nombres != null && i >= 0 && i < m.nombres.Length && !string.IsNullOrEmpty(m.nombres[i])) return m.nombres[i];
            return BosqueGuion.MonitorCamara + " " + (i + 1);
        }

        /// <summary>La indicación de encima de la tablet y el botón encendido: solo durante la primera vigilancia.</summary>
        void GuiaDeLaTablet()
        {
            bool vigilancia = fase == Fase.Vigilancia;
            ui.tabletGuia = vigilancia ? (caminoComprobado ? BosqueGuion.TabletGuiaHecho : BosqueGuion.TabletGuia) : null;
            ui.tabletResalta = vigilancia && !caminoComprobado;
        }

        void CerrarMonitor()
        {
            if (monitor == null) return;
            var m = monitor;
            monitor = null; tReporte = -1f;
            if (ui.Abierto == BosqueInterfaz.Modal.Monitor) ui.Cerrar();
            Seguro(() => { if (m.camaras != null) foreach (var c in m.camaras) if (c != null) c.enabled = false; });
            if (bloqueado || fase == Fase.Fin) return;
            sonido.Sonar(BosqueSonido.Efecto.Clic, 0.5f);
            if (!teclaTabletDicha) { teclaTabletDicha = true; ui.Pista(BosqueGuion.TabletTecla, 7f); }
            if (fase == Fase.Vigilancia)
            {
                if (caminoComprobado) StartCoroutine(TrasLasCamaras());
                else Decir(BosqueGuion.CamSinMirar, 4f);
            }
        }

        /// <summary>
        /// Las teclas de la tablet: W/S (o flechas) cambian de cámara, A/D de pestaña, Espacio reporta lo que se ve en la
        /// cámara elegida y Esc o C la guardan. Con mando: cruceta, gatillos de arriba, X y B.
        /// </summary>
        void ActualizarMonitor()
        {
            if (monitor == null) return;
            var k = Keyboard.current;
            var g = Gamepad.current;
            bool cerrar = PInput.Pause || (k != null && k.cKey.wasPressedThisFrame) || (g != null && g.buttonEast.wasPressedThisFrame);
            if (cerrar || monitor.camaras == null || monitor.camaras.Length == 0) { CerrarMonitor(); return; }
            int n = monitor.camaras.Length;
            if (camActual < 0 || camActual >= n) camActual = 0;

            // Pilas: bajan despacio con la pantalla encendida (un 1 % cada 24 s). En el prólogo no llegan a agotarse.
            pilas = Mathf.Max(0.05f, pilas - Time.deltaTime / 2400f);
            if (monitor.camaras[camActual] != null) monitor.camaras[camActual].enabled = hayCorriente;

            // Mientras se anota un parte no se cambia de cámara ni de pestaña.
            if (tReporte >= 0f)
            {
                if (Time.time >= tReporte) ResolverReporte();
                return;
            }

            bool izq = (k != null && (k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame)) || (g != null && g.leftShoulder.wasPressedThisFrame);
            bool der = (k != null && (k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame)) || (g != null && g.rightShoulder.wasPressedThisFrame);
            bool arriba = (k != null && (k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame)) || (g != null && g.dpad.up.wasPressedThisFrame);
            bool abajo = (k != null && (k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame)) || (g != null && g.dpad.down.wasPressedThisFrame);
            bool reportar = (k != null && k.spaceKey.wasPressedThisFrame) || (g != null && g.buttonWest.wasPressedThisFrame);

            int destino = der ? 1 : izq ? 0 : pestana;
            if (destino != pestana)
            {
                pestana = destino;
                sonido.Sonar(BosqueSonido.Efecto.Clic, 0.5f);
                ui.TabletPestana(pestana);
                // Al mirar los avisos dejan de contar como sin ver; los que lo eran se quedan resaltados mientras se miran.
                if (pestana == 1) { avisosNuevos = avisosSinVer; avisosSinVer = 0; ui.TabletAvisos(avisos, avisosNuevos); }
                else avisosNuevos = 0;
                return;
            }
            if (pestana != 0) return;

            if (reportar) { Reportar(); return; }
            int paso = abajo ? 1 : arriba ? -1 : 0;
            if (paso == 0) return;
            if (monitor.camaras[camActual] != null) monitor.camaras[camActual].enabled = false;
            for (int i = 0; i < n; i++)   // salta los huecos de la lista
            {
                camActual = (camActual + paso + n) % n;
                if (monitor.camaras[camActual] != null) break;
            }
            if (monitor.camaras[camActual] != null) monitor.camaras[camActual].enabled = hayCorriente;
            sonido.Sonar(BosqueSonido.Efecto.Clic, 0.6f);
            ui.TabletCamara(camActual);
        }

        /// <summary>«Reportar anomalía» en la cámara elegida: tarda un momento en anotarse y entonces se sabe si había algo.</summary>
        void Reportar()
        {
            if (!hayCorriente)
            {
                sonido.Sonar(BosqueSonido.Efecto.TabletError, 0.6f);
                ui.TabletEstado(BosqueGuion.TabletSinSenal, true, 2f);
                return;
            }
            camReporte = camActual;
            tReporte = Time.time + 1.1f;
            sonido.Sonar(BosqueSonido.Efecto.Boton, 0.6f);
            ui.TabletEstado(BosqueGuion.TabletAnotando, false, 1.1f, true);
        }

        /// <summary>
        /// Lo que había en la cámara reportada. El camino de Valdara, cerrado por la niebla: es el encargo del cabo. Alguien
        /// parado en la pista de la mina: queda anotado y Daniel podrá preguntárselo a Fred. En cualquier otro caso, un
        /// parte en falso («sin confirmar»), que se anota igual con su hora.
        /// </summary>
        void ResolverReporte()
        {
            tReporte = -1f;
            if (monitor == null) return;
            int i = camReporte;
            bool esCamino = i == monitor.camValdara || monitor.camValdara < 0;
            bool esPista = i == monitor.camMina && monitor.camMina != monitor.camValdara;
            bool alguien = fred != null && fred.estado == FredLlegada.Estado.EnCamara;
            if (esPista && (alguien || observoPista))
            {
                if (observoPista) YaAnotado();
                else
                {
                    observoPista = true;
                    Aviso(BosqueGuion.TabletPartePista, true);
                    ui.TabletEstado(BosqueGuion.TabletAnotado, false, 3f);
                }
            }
            else if (esCamino && fase >= Fase.Vigilancia)
            {
                if (caminoComprobado) YaAnotado();
                else
                {
                    caminoComprobado = true;
                    Aviso(BosqueGuion.TabletParteCamino, false);
                    sonido.Sonar(BosqueSonido.Efecto.MisionHecha, 0.5f);
                    ui.TabletEstado(BosqueGuion.TabletAnotado, false, 3f);
                }
            }
            else
            {
                partesEnFalso++;
                Aviso(string.Format(BosqueGuion.TabletParteNada, NombreCamara(monitor, i)), false, false);
                sonido.Sonar(BosqueSonido.Efecto.TabletError, 0.6f);
                ui.TabletEstado(BosqueGuion.TabletSinConfirmar, true, 3f);
            }
            GuiaDeLaTablet();
        }

        void YaAnotado()
        {
            sonido.Sonar(BosqueSonido.Efecto.Clic, 0.5f);
            ui.TabletEstado(BosqueGuion.TabletYaAnotado, false, 2.5f);
        }

        /// <summary>
        /// Anota un aviso en la tablet con la hora de la partida (el más nuevo, el primero). Con la tablet en la mano
        /// vibra y suena; guardada, zumba en el bolsillo y sale la pista de la tecla. suena = false: sin sonido propio.
        /// </summary>
        void Aviso(string texto, bool alerta, bool suena = true)
        {
            avisos.Insert(0, new AvisoTablet(HoraTexto(), texto, alerta));
            while (avisos.Count > 12) avisos.RemoveAt(avisos.Count - 1);
            if (monitor != null)
            {
                if (pestana == 1) { avisosNuevos++; ui.TabletAvisos(avisos, avisosNuevos); }
                else avisosSinVer++;
                if (suena) { ui.TabletVibra(); sonido.Sonar(BosqueSonido.Efecto.TabletAviso, 0.6f); }
            }
            else
            {
                avisosSinVer++;
                if (suena && Tiene("tablet"))
                {
                    sonido.Sonar(BosqueSonido.Efecto.TabletZumbido, 0.7f);
                    ui.Pista(BosqueGuion.TabletAvisoNuevo, 6f);
                }
            }
        }

        /// <summary>La tablet zumba en el banco de la cabina mientras Daniel no se la lleva: se oye desde donde está.</summary>
        void ZumbidoEnElBanco()
        {
            tZumbido = Time.time;
            foreach (var m in monitores)
                if (m != null) { sonido.SonarEn(BosqueSonido.Efecto.TabletZumbido, m.transform.position, 0.9f, 14f); break; }
        }

        /// <summary>
        /// Primera vigilancia: desde que la tablet avisa de un cambio hay alguien parado en la pista de la mina, hasta
        /// que Daniel deja las cámaras con el parte dado. Está en el mundo, no en la pantalla; pero si Daniel se acerca a
        /// la pista ya no está: solo se le llega a ver por la cámara.
        /// </summary>
        void FredEnLaPista()
        {
            if (fred == null || fred.LlegadaIniciada || fred.enCamara == null) return;
            bool esta = fred.estado == FredLlegada.Estado.EnCamara;
            bool debe = fase == Fase.Vigilancia && movimientoAvisado;
            if (debe)
            {
                Vector3 d = fred.enCamara.position - transform.position; d.y = 0f;
                float lejos = esta ? 16f : 20f;         // con margen; con la niebla de después de la llamada, a 15 m ya no se le distingue
                debe = d.sqrMagnitude > lejos * lejos;
            }
            if (debe != esta) Seguro(() => fred.MostrarEnCamara(debe));
        }

        // ------------------------------------------------------------ Bucle

        /// <summary>¿Está la partida en pausa (o preguntando si se sale)?</summary>
        public bool EnPausa { get { return pausa != 0; } }

        /// <summary>Esc sin ninguna pantalla abierta: menú de pausa sobre la vista congelada. Reanudar queda marcado.</summary>
        // Hilo menú: el menú de pausa del juego (Assets/Scripts/Menu/MenuPausa.cs: ajustes, ayuda, volver al menú) sustituye
        // al de la guía cuando está. Sin él, la pausa de siempre. pausa = 3 mientras está abierto.
        public static System.Func<bool> AbrirPausaExterna, PausaExternaAbierta;

        void AbrirPausa()
        {
            if (AbrirPausaExterna != null && AbrirPausaExterna()) { pausa = 3; return; }   // Hilo menú
            pausa = 1; pausaMarcada = 0; salidaDesdeElFinal = false;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            ui.Pausa(1, 0);
        }

        /// <summary>«¿Salir del juego?», con Cancelar marcado. desdeElFinal: se abre sobre la tarjeta final, sin pasar por la pausa.</summary>
        void PreguntarSalida(bool desdeElFinal)
        {
            salidaDesdeElFinal = desdeElFinal;
            pausa = 2; pausaMarcada = 0;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            ui.Pausa(2, 0);
        }

        void Reanudar()
        {
            pausa = 0;
            ui.Pausa(0, 0);
            if (salidaDesdeElFinal) return;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }

        void SalirDelJuego()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnDestroy()
        {
            if (flujo != null) flujo.Soltar();
            // Salir de la partida con la pausa puesta no puede dejar el tiempo ni el sonido parados.
            if (pausa != 0 && !salidaDesdeElFinal) { Time.timeScale = 1f; AudioListener.pause = false; }
        }

        /// <summary>Las teclas de la pausa: W/S (o flechas) marcan, E o Intro aceptan y Esc vuelve atrás.</summary>
        void ActualizarPausa()
        {
            if (pausa == 3) { if (PausaExternaAbierta == null || !PausaExternaAbierta()) pausa = 0; return; }   // Hilo menú: la lleva MenuPausa
            var k = Keyboard.current;
            var g = Gamepad.current;
            bool mueve = (k != null && (k.wKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame
                              || k.upArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame))
                      || (g != null && (g.dpad.up.wasPressedThisFrame || g.dpad.down.wasPressedThisFrame || g.dpad.left.wasPressedThisFrame || g.dpad.right.wasPressedThisFrame));
            bool acepta = PInput.Interact || (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame));
            bool vuelve = PInput.Pause || (g != null && g.buttonEast.wasPressedThisFrame);
            if (pausa == 1)
            {
                if (vuelve) Reanudar();
                else if (mueve) { pausaMarcada = 1 - pausaMarcada; ui.Pausa(1, pausaMarcada); }
                else if (acepta)
                {
                    if (pausaMarcada == 0) Reanudar();
                    else PreguntarSalida(false);
                }
            }
            else
            {
                bool cancela = vuelve || (acepta && pausaMarcada == 0);
                if (cancela)
                {
                    if (salidaDesdeElFinal) Reanudar();
                    else { pausa = 1; pausaMarcada = 1; ui.Pausa(1, 1); }      // de vuelta al menú, con «Salir» marcado
                }
                else if (mueve) { pausaMarcada = 1 - pausaMarcada; ui.Pausa(2, pausaMarcada); }
                else if (acepta) SalirDelJuego();
            }
        }

        void Update()
        {
            // 0. En pausa el tiempo está parado: solo se atienden sus teclas.
            if (pausa != 0)
            {
                if (walker != null) walker.congelado = true;        // que un clic no vuelva a girar la vista con la pausa puesta
                ActualizarPausa();
                return;
            }

            LuzDinamica();      // la luz sigue al reloj (BosqueJuegoLuz)
            AltavozTele();      // con la vista de la tele y su voz, el vídeo del salón se calla (BosqueJuegoLuz)
            // Hilo sendero: a oscuras bajo los árboles Daniel anda a tientas y la linterna flojea (BosqueJuegoSendero).
            SenderoOscuro(fase != Fase.Fin && !bloqueado && !conversando && !conversandoPorDatos && !PantallaDiasAbierta && monitor == null
                          && ui.Abierto == BosqueInterfaz.Modal.Ninguno && !(llamando && !llamadaHecha));

            // 1. Fin: solo queda salir, y se pregunta antes.
            if (fase == Fase.Fin)
            {
                if (walker != null) walker.congelado = true;
                if (PInput.Pause && AbrirPausaExterna != null && AbrirPausaExterna()) { pausa = 3; return; }   // Hilo menú: volver al menú desde el final
                if (PInput.Pause || PInput.Quit) PreguntarSalida(true);
                return;
            }

            // Un puesto de cámaras destruido con la tablet abierta dejaría la partida parada: se cierra.
            if (monitor == null && ui.Abierto == BosqueInterfaz.Modal.Monitor) ui.Cerrar();

            // 2. Con pantalla abierta o en una cinemática, Daniel ni anda ni mira.
            // Hilo integración: y con una carta, la puerta o la madrugada en pantalla.
            if (walker != null) walker.congelado = bloqueado || conversandoPorDatos || PantallaDiasAbierta || monitor != null || ui.Abierto != BosqueInterfaz.Modal.Ninguno;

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
            ui.tablet = Tiene("tablet");
            ui.tabletAviso = avisosSinVer > 0;
            ui.tabletSinVer = avisosSinVer;
            ui.tabletPilas = pilas;
            ui.tabletSenal = hayCorriente;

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

            // 5. Tablet de cámaras: lleva sus propias teclas.
            if (monitor != null) { Redes(); ActualizarMonitor(); return; }
            // 6. Pantalla abierta: la interfaz atiende sus teclas y se corta el frame.
            if (ui.ProcesarEntrada()) { ui.aviso = null; Redes(); return; }
            // 6b. Esc sin ninguna pantalla abierta: pausa (también en mitad de una secuencia o de la conversación).
            if (PInput.Pause) { AbrirPausa(); return; }
            if (conversandoPorDatos) { mirando = null; ui.aviso = null; VigilarConversacion(); return; }
            if (ActualizarDias()) { mirando = null; ui.aviso = null; return; }
            // 7. Cinemática.
            if (bloqueado) { ui.aviso = null; return; }

            // 7b. Hablando con Fred: Daniel mira pero no anda ni usa nada, y las teclas son de la conversación.
            if (conversando) { mirando = null; ui.aviso = null; ActualizarConversacion(); Sucesos(); Redes(); return; }

            // 8. Durante la llamada Daniel tiene el micrófono en la mano: no usa ni abre nada.
            if (llamando && !llamadaHecha) { mirando = null; ui.aviso = null; }
            else
            {
                // 9. Qué tiene delante.
                mirando = Delante();
                // Hilo cabaña: durante los días, la furgoneta, la puerta, la tele, el generador, la estufa y las cosas de
                // Daniel pueden tener su propio rótulo y su propio uso (EngancheCabana.cs); si no, lo de siempre.
                ui.aviso = mirando != null ? (RotuloCabana(mirando) ?? RotuloVistas(mirando) ?? mirando.Rotulo) : null;     // Hilo vistas: RotuloVistas
                // 10. Teclas: solo una por frame.
                if (PInput.Interact) { if (mirando != null && !UsarCabana(mirando) && !UsarVistas(mirando)) mirando.Usar(this); }     // Hilo vistas: UsarVistas
                else if (k != null && !PantallaUnica.Ocupada)     // coordinador, 2/12/2026: una sola pantalla a la vez
                {
                    if (k.jKey.wasPressedThisFrame) AbrirDiario();
                    else if (k.mKey.wasPressedThisFrame) AbrirMapa();
                    else if (k.tKey.wasPressedThisFrame) AbrirWalkie();
                    else if (k.cKey.wasPressedThisFrame) AbrirTablet(null);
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

            // ---- Primera vigilancia: el camino de Valdara, con la tablet de las cámaras
            if (fase == Fase.Vigilancia)
            {
                Mision(Tiene("tablet") ? BosqueGuion.MCamarasTablet : BosqueGuion.MCamaras);
                tVigilancia += Time.deltaTime;
                // Al poco de cortarse la llamada, la tablet avisa de que algo ha cambiado en una cámara (hay alguien en
                // la pista de la mina). Si sigue en el banco, zumba allí cada veinte segundos hasta que Daniel la coge.
                if (!movimientoAvisado && Time.time - tLlamadaHecha > 4f)
                {
                    movimientoAvisado = true;
                    Aviso(BosqueGuion.TabletMovimiento, true);
                    if (!Tiene("tablet")) ZumbidoEnElBanco();
                }
                else if (movimientoAvisado && !Tiene("tablet") && Time.time - tZumbido > 20f) ZumbidoEnElBanco();
                // Red: sin cámaras en la escena, o tras ocho minutos sin dar el parte, el camino se da por visto.
                if (!pasandoAVuelta && ((monitores.Length == 0 && tVigilancia > 12f) || tVigilancia > 480f))
                {
                    if (!caminoComprobado) Debug.LogWarning("[Bosque] No se ha dado parte del camino de Valdara con la tablet: se da por visto.");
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
            // ---- Fred espera en el porche. Si Daniel no va a la puerta, vuelve a llamar a los 40 s y, 40 s después, se
            // marcha: no contestar también es decidir (en Twine, «Fred se marcha»).
            else if (fase == Fase.Fred)
            {
                if (fredLlamo && !finalizando && !conversando && decisionFred == DecisionFred.Pendiente && !fredSeMarcha)
                {
                    float t = Time.time - tFredLlamo;
                    if (!fredInsistio && t > 40f) { fredInsistio = true; StartCoroutine(FredInsiste()); }
                    else if (fredInsistio && t > 80f) StartCoroutine(FredSeVaSinRespuesta());
                }
            }
        }

        /// <summary>Redes por tiempo, por si una corrutina muere: se miran también con una pantalla abierta.</summary>
        void Redes()
        {
            FredEnLaPista();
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
            if (conversando && !eligiendo && !finalizando && Time.time - tConversa > 60f)   // ninguna frase ni espera dura tanto
            {
                Debug.LogWarning("[Bosque] La conversación con Fred se ha quedado parada: se cierra sin abrir.");
                if (conversacion != null) StopCoroutine(conversacion);
                ui.QuitarOpciones(); ui.QuitarSubtitulo(); ui.negro = 0f;
                if (decisionFred == DecisionFred.Pendiente) decisionFred = DecisionFred.Rechazado;
                conversacion = StartCoroutine(CierreDeLaPuerta());
            }
        }

        /// <summary>
        /// Atajos de prueba, solo en el editor: F8 a la cabina con la llamada hecha (el encargo de las cámaras), F9 dormir,
        /// F10 al generador con todo, F11 a la cabina, F12 ante el cuartel con el encargo hecho.
        /// </summary>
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
            else if (k.f8Key.wasPressedThisFrame && fase >= Fase.Madrugada && fase < Fase.Vigilancia && !llamando)
            {
                // Como si ya hubiera arrancado el generador y hablado con el cabo: en la cabina, junto al banco, con el
                // encargo de las cámaras recién hecho y la niebla como queda tras la llamada.
                comprobado = true; concluyendo = true; salio = true; arrancando = true;
                hayCorriente = true;
                Seguro(() => TodasLasLuces(true));
                Seguro(VuelveLaCasa);
                lucesHechas = true; sonando = true; cabina = true; cabinaDicha = true; pieTorreDicho = true; llamando = true;
                inventario.Add("linterna");
                if (walker != null && torre != null) walker.Teleport(torre.TransformPoint(new Vector3(0.2f, 18.0f, -1.6f)));
                StartCoroutine(Niebla(d0 * 2.3f, 2f));
                TrasLaLlamada();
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
                inventario.Add("linterna"); inventario.Add("tablet");
                fase = Fase.Vuelta;
                if (walker != null && casa != null) walker.Teleport(casa.TransformPoint(new Vector3(7f, 0.6f, 0f)));
            }
        }
    }
}
