using System.Collections;
using System.Collections.Generic;
using TheFog.Integracion;
using TheFog.Partida;
using TheFog.Puesto;
using UnityEngine;

namespace TheFog.Entorno
{
    /// <summary>
    /// Hilo integración: la partida por días en el bosque, del jueves 12 al final de la demo (sábado 14, configurable en
    /// Resources/Integracion/integracion.json → diaFinDemo).
    ///
    /// Quién manda: el MOTOR (TheFog.Partida.MotorPartida) decide fases, cartas, visitantes y madrugada; FlujoDias pone en
    /// cola lo que el motor anuncia y aquí solo se representa:
    ///   · Fase: fundido, tarjeta con el día y la fase, Daniel en el cuartel, luz, niebla y sonido de esa hora (y de la niebla
    ///     global de la partida), corriente según la torre (torre_sin_corriente apaga las luces y el generador).
    ///   · Carta: PantallaPartida (papel, opciones del kit). Cada tipo tiene su sonido; con prisa, la música se calla.
    ///   · Visitante: golpes en la puerta (cada vecino llama a su manera) que se repiten. Daniel va a la puerta y la usa:
    ///     mirilla (o no), comprobar señales, abrir / manta / no abrir. Si no va, «no hacer nada» también cuenta (NoAbrir).
    ///   · Madrugada: una hoja con lo que Daniel nota. Las entradas nuevas del diario del motor pasan al diario del bosque.
    /// Antes, al acabar la conversación con Fred, PuenteDialogos completa en el motor lo que la conversación no pone.
    /// Los efectos de la conversación ya fueron al estado por el contrato (ServicioPartida → IEstadoPartida) en su momento:
    /// por eso el motor se crea al empezar la escena (PrepararPartida), antes de que llegue Fred.
    /// Es parte de BosqueJuego (clase parcial), como EngancheFred.cs, para tocar lo mínimo de BosqueJuego*.cs.
    /// Sin el JSON de integración o sin cartas, todo sigue como antes: la entrega acaba en la tarjeta de Fred.
    /// </summary>
    public partial class BosqueJuego
    {
        public const string RecursoIntegracion = "Integracion/integracion";

        enum EstadoDias { Nada, Transicion, Pausa, Carta, ResultadoCarta, Llaman, Puerta, ResultadoPuerta, Pagina, Fin, Dialogo }     // Hilo diálogos 2: Dialogo

        DatosIntegracion datosInt;
        ArranquePartida arranque;
        FlujoDias flujo;
        PantallaPartida pantalla;
        bool partidaLista, diasEmpezados;

        EstadoDias estadoDias = EstadoDias.Nada;
        PasoDias pasoDias, pasoRetenido;
        TipoPaso ultimoTipo = TipoPaso.Fase;
        float tSiguienteDias, tEstadoDias, tFaseDias, tGolpes, tLlaman;
        int llamadas;
        string horaFase = "08:00";
        bool miroMirilla, golpeando;
        string decisionPuerta;
        readonly List<int> accionesPuerta = new List<int>();     // por opción: -1 mirar, -2 abrir, -3 manta, -4 no abrir, ≥0 comprobar señal

        // ---- Lo que leen las pruebas
        /// <summary>La partida por días está en marcha (después de Fred).</summary>
        public bool EnDias { get { return fase == Fase.Dias; } }
        /// <summary>El motor está preparado (se crea al empezar la escena para que la conversación con Fred aplique sus efectos).</summary>
        public bool PartidaLista { get { return partidaLista; } }
        public FlujoDias Flujo { get { return flujo; } }
        public PasoDias PasoActual { get { return pasoDias; } }
        public PantallaPartida Pantalla { get { return pantalla; } }
        /// <summary>Hay alguien llamando a la puerta y Daniel aún no ha ido.</summary>
        public bool LlamanALaPuerta { get { return estadoDias == EstadoDias.Llaman; } }
        public bool FinDeLaDemo { get { return estadoDias == EstadoDias.Fin; } }
        public string EstadoDiasTexto { get { return estadoDias.ToString(); } }

        bool PantallaDiasAbierta { get { return (pantalla != null && pantalla.Abierta) || Dialogos2Activo; } }     // Hilo diálogos 2: y una conversación suya

        // ------------------------------------------------------------ Al empezar la escena

        /// <summary>Crea el motor de partida (si no hay uno en la escena) sin empezarlo. Lo llama Start.</summary>
        void PrepararPartida()
        {
            partidaLista = false;
            var ta = Resources.Load<TextAsset>(RecursoIntegracion);
            if (ta == null) { Debug.LogWarning("[Integración] Falta Resources/" + RecursoIntegracion + ".json: la entrega acaba en la tarjeta de Fred."); return; }
            datosInt = JsonUtility.FromJson<DatosIntegracion>(ta.text);
            if (datosInt == null) { Debug.LogWarning("[Integración] integracion.json no se puede leer."); return; }

            arranque = ArranquePartida.Instancia;
            if (arranque == null)
            {
                var go = new GameObject("MotorPartida");
                // Awake corre aquí mismo (carga cartas y vecinos, crea el estado y lo pone en ServicioPartida.Estado);
                // Start aún no: da tiempo a decirle que no empiece solo.
                arranque = go.AddComponent<ArranquePartida>();
            }
            arranque.empezarAlArrancar = false;
            arranque.cargarGuardadoAlArrancar = false;
            if (ArranquePartida.Motor == null || arranque.Catalogo == null || arranque.Catalogo.cartas.Count == 0)
            {
                Debug.LogWarning("[Integración] El motor de partida no tiene cartas: la entrega acaba en la tarjeta de Fred.");
                return;
            }
            if (ArranquePartida.Motor.Empezada)
                Debug.LogWarning("[Integración] El motor ya estaba empezado: la foto del guardado de esta fase no llevará la conversación con Fred.");
            foreach (string e in datosInt.Validar(arranque.Catalogo)) Debug.LogWarning("[Integración] Datos: " + e);
            pantalla = PantallaPartida.Crear(gameObject);
            partidaLista = true;
            Debug.Log("[Integración] Motor preparado; la demo sigue tras Fred hasta el día " + datosInt.diaFinDemo + ".");
        }

        // ------------------------------------------------------------ De la tarjeta de Fred a los días

        /// <summary>Pie de la tarjeta de Fred cuando la partida sigue (null = el de siempre).</summary>
        string PieSiSigue() { return partidaLista && datosInt != null ? datosInt.T("pie_tras_fred") : null; }

        /// <summary>Lo llama Final() tras poner la tarjeta. rama = final de la conversación (null = no la hubo o se cortó).</summary>
        void SeguirConLosDias(string rama, string dialogo)
        {
            if (!partidaLista || diasEmpezados) return;
            diasEmpezados = true;
            StartCoroutine(ADias(rama, dialogo));
        }

        IEnumerator ADias(string rama, string dialogo)
        {
            // La tarjeta de la rama, hasta que pulse (o 16 s).
            yield return Espera(2.5f);
            for (float t = 0f; t < 13.5f && !PInput.Confirm; t += Time.deltaTime) yield return null;
            ui.QuitarTarjeta();
            yield return Espera(1.2f);
            // Fred ya no está en el porche (en la rama «abrir» está dentro, pero a los vecinos no se les pone en escena:
            // no hay modelos de ellos dentro del cuartel). Si no hubo conversación, seguía allí plantado.
            Seguro(() => { if (fred != null) fred.gameObject.SetActive(false); });

            bool ok = false;
            Seguro(() =>
            {
                var motor = ArranquePartida.Motor;
                var puente = datosInt.Puente(dialogo);
                if (puente != null)
                    foreach (string a in PuenteDialogos.Aplicar(puente, rama, motor.Estado, arranque.Catalogo)) Debug.LogWarning("[Integración] Puente: " + a);
                MarcarDialogosEscritos();         // Hilo diálogos 2: las cartas que sustituye un diálogo escrito ya no salen
                flujo = new FlujoDias(motor, datosInt.diaFinDemo);
                flujo.Empezar();
                arranque.GuardarPartida();        // la decisión con Fred ya no tiene vuelta atrás
                ok = true;
            });
            if (!ok) { Debug.LogWarning("[Integración] No se pudo empezar la partida por días: se queda la tarjeta final."); ui.Tarjeta(BosqueGuion.FinTitulo, null, BosqueGuion.FinPie); yield break; }

            // Desde aquí BosqueJuego.Update vuelve a correr entero: Daniel anda, la linterna, el diario (J), el mapa…
            ultimaMision = null; ultimoDetalle = null;
            fase = Fase.Dias;
            finalizando = true;           // el final de la primera entrega ya pasó: que nada lo vuelva a lanzar
            bloqueado = false;
            estadoDias = EstadoDias.Pausa;
            tSiguienteDias = Time.time;
            ultimoTipo = TipoPaso.Fase;
        }

        // ------------------------------------------------------------ Bucle (desde Update)

        /// <summary>
        /// Avanza la partida por días. Devuelve true si la pantalla de la partida tiene las teclas (Update corta ahí el frame).
        /// </summary>
        bool ActualizarDias()
        {
            if (fase != Fase.Dias || flujo == null) return false;
            // Si la pantalla estaba abierta al entrar, el frame es suyo aunque se cierre ahora: la E que la cierra no
            // debe usar también lo que Daniel tenga delante (la puerta, otra vez).
            bool abierta = PantallaDiasAbierta;
            if (abierta) pantalla.LeerEntrada();
            switch (estadoDias)
            {
                case EstadoDias.Pausa:
                    if (Time.time >= tSiguienteDias && !bloqueado && ui.Abierto == BosqueInterfaz.Modal.Ninguno && monitor == null) TomarSiguiente();
                    break;
                case EstadoDias.Carta: AtenderCarta(); break;
                case EstadoDias.Dialogo: AtenderDialogos2(); break;     // Hilo diálogos 2
                case EstadoDias.ResultadoCarta:
                case EstadoDias.Pagina:
                    if (pantalla.TomarSeguir()) { pantalla.Cerrar(); TrasUnPaso(); }
                    break;
                case EstadoDias.Llaman: AtenderLlamada(); break;
                case EstadoDias.Puerta: AtenderPuerta(); break;
                case EstadoDias.ResultadoPuerta:
                    if (pantalla.TomarSeguir()) { pantalla.Cerrar(); ReaccionPuerta(); TrasUnPaso(); }
                    break;
            }
            return abierta || PantallaDiasAbierta;
        }

        void TrasUnPaso()
        {
            Seguro(PasarDiario);
            estadoDias = EstadoDias.Pausa;
            tSiguienteDias = Time.time + datosInt.pausaEntrePasos;
        }

        void TomarSiguiente()
        {
            PasoDias p;
            if (pasoRetenido != null) { p = pasoRetenido; pasoRetenido = null; }
            else
            {
                p = flujo.Siguiente();
                // Antes de cambiar de fase, un respiro con el mundo a la vista.
                if (p.tipo == TipoPaso.Fase && ultimoTipo != TipoPaso.Fase && datosInt.respiroFinFase > 0f)
                {
                    pasoRetenido = p;
                    ultimoTipo = TipoPaso.Fase;
                    tSiguienteDias = Time.time + datosInt.respiroFinFase;
                    return;
                }
            }
            // Hilo cabaña: la mañana no se acaba sola (espera a la furgoneta) y lo del motor no pisa una carta de la cabaña.
            if (CabanaRetiene(p)) { pasoRetenido = p; tSiguienteDias = Time.time + 0.4f; return; }
            pasoDias = p;
            ultimoTipo = p.tipo;
            Seguro(PasarDiario);
            tEstadoDias = Time.time;
            switch (p.tipo)
            {
                case TipoPaso.Fase:
                    estadoDias = EstadoDias.Transicion;
                    StartCoroutine(TransicionFase(p));
                    break;
                case TipoPaso.Carta: EnsenarCarta(p); break;
                case TipoPaso.Visitante: EmpiezanALlamar(p); break;
                case TipoPaso.Madrugada: EnsenarMadrugada(p); break;
                default:
                    estadoDias = EstadoDias.Fin;
                    StartCoroutine(FinDias(p.tipo == TipoPaso.FinPartida));
                    break;
            }
        }

        // ------------------------------------------------------------ Fases

        IEnumerator TransicionFase(PasoDias p)
        {
            bloqueado = true;             // cinemática corta (< 10 s: el guardián de BosqueJuego salta a los 90)
            QuitarMision();
            yield return Fundido(Mathf.Clamp01(ui.negro), 1f, 1.2f);
            yield return NegroFaseVistas(p);     // Hilo vistas: dormir → despertar, en negro con sonido
            var amb = datosInt.Fase(p.fase);
            horaFase = amb != null && !string.IsNullOrEmpty(amb.hora) ? amb.hora : "00:00";
            tFaseDias = Time.time;
            Seguro(() => ColocarParaFase(amb));
            Seguro(() => AmbientarDias(amb));
            ui.Tarjeta(flujo.TituloDia(p.dia, p.fase), flujo.TituloFase(p.fase) + " · " + horaFase, null);
            yield return Espera(2.8f);
            ui.QuitarTarjeta();
            yield return Espera(0.6f);
            yield return Fundido(1f, 0f, 1.5f);
            bloqueado = false;
            estadoDias = EstadoDias.Pausa;
            tSiguienteDias = Time.time + datosInt.pausaInicioFase;
        }

        /// <summary>Daniel, de pie junto a la cama, mirando a la puerta. De noche, la puerta cerrada por dentro.</summary>
        void ColocarParaFase(FaseAmbiente amb)
        {
            if (monitor != null) CerrarMonitor();
            if (ui.Abierto != BosqueInterfaz.Modal.Ninguno) ui.Cerrar();
            if (walker != null && casa != null) { walker.Teleport(casa.TransformPoint(MundoBosque.LocalDespertar)); walker.LookAtPoint(posPuerta); }
            if (puertaCasa != null)
            {
                if (amb != null && amb.puertaCerrada) CerrarPorDentro();
                else puertaCasa.bloqueada = false;
            }
        }

        /// <summary>Luz, niebla, corriente y sonido de la fase. La niebla global del motor (0–5) la espesa y la ensucia.</summary>
        void AmbientarDias(FaseAmbiente f)
        {
            if (f == null || !ambienteGuardado) return;
            var e = flujo.Estado;
            float n = e.niebla;
            RenderSettings.fogDensity = d0 * f.niebla * (0.75f + 0.15f * n);
            Color c;
            if (string.IsNullOrEmpty(f.colorNiebla) || !ColorUtility.TryParseHtmlString(f.colorNiebla, out c)) c = c0 * Mathf.Clamp(f.luz, 0.3f, 1f);
            c = Color.Lerp(c, new Color(0.56f, 0.54f, 0.33f), 0.07f * n);     // gris amarillento, sucio, nunca blanco
            c.a = 1f;
            RenderSettings.fogColor = c;
            RenderSettings.ambientLight = Por(amb0, f.luz);
            RenderSettings.ambientSkyColor = Por(ambCielo0, f.luz);
            RenderSettings.ambientEquatorColor = Por(ambEcuador0, f.luz);
            RenderSettings.ambientGroundColor = Por(ambSuelo0, f.luz);
            if (luna != null) luna.intensity = lunaL0 * f.luna;
            if (cam != null) cam.backgroundColor = c;
            foreach (var m in monitores)
            {
                if (m == null || m.camaras == null) continue;
                foreach (var k in m.camaras) if (k != null) k.backgroundColor = c;
            }
            BaseDeLuz();      // la luz dinámica parte de aquí (BosqueJuegoLuz)

            // La torre: si el generador se quedó seco, no hay luz ni zumbido. Su ausencia es lo que asusta.
            bool corriente = !e.Bandera("torre_sin_corriente");
            if (corriente != hayCorriente) Corriente(corriente, !corriente);
            if (corriente) sonido.Emisor("generador", BosqueSonido.Bucle.Generador, posGenerador, bajoTecho ? 0.28f : 0.55f, 60f, 2f);
            else sonido.Apagar("generador", 2f);
            // La casa: el despertador siempre; las brasas, solo si queda leña (sin leña la estufa está fría y no suena).
            if (casa != null)
            {
                sonido.Emisor("reloj", BosqueSonido.Bucle.Reloj, posMesilla, 0.45f, 7f, 2f);
                if (e.Recurso("lena") > 0) sonido.Emisor("brasas", BosqueSonido.Bucle.Brasas, posBrasas, 0.30f, 7f, 2f);
                else sonido.Apagar("brasas", 2f);
            }

            BosqueSonido.Momento momento;
            if (!System.Enum.TryParse(f.sonido, out momento)) momento = BosqueSonido.Momento.Silencio;
            sonido.Escena(momento, 3f);
            BosqueSonido.Pista pista;
            if (!System.Enum.TryParse(f.musica, out pista)) pista = BosqueSonido.Pista.Ninguna;
            sonido.Musica(pista, f.volumenMusica, 4f);
        }

        /// <summary>La hora de arriba durante los días: la de la fase y, desde ahí, avanzando despacio.</summary>
        string HoraDias()
        {
            int h = 0, m = 0;
            string[] p = (horaFase ?? "00:00").Split(':');
            if (p.Length == 2) { int.TryParse(p[0], out h); int.TryParse(p[1], out m); }
            float mas = Mathf.Max(0f, Time.time - tFaseDias) * (datosInt != null ? datosInt.minutosPorSegundo : 0.5f);
            int total = (h * 60 + m + Mathf.FloorToInt(Mathf.Min(mas, 170f))) % 1440;
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }

        // ------------------------------------------------------------ Cartas

        void EnsenarCarta(PasoDias p)
        {
            var c = p.carta;
            if (JugarCartaComoDialogo(p)) return;     // Hilo diálogos 2: la carta es una conversación sobre su imagen
            var textos = new List<string>();
            var libres = new List<bool>();
            for (int i = 0; i < c.opciones.Count; i++) { textos.Add(c.opciones[i].texto); libres.Add(flujo.OpcionDisponible(i)); }
            string origen = datosInt.TieneTexto("origen_" + c.tipo) ? datosInt.T("origen_" + c.tipo) : null;
            pantalla.PapelDeCarta(c.id, c.papel);     // Hilo interfaz: el papel según el origen de la carta
            pantalla.MostrarCarta(origen, c.titulo, p.texto, textos, libres, datosInt.T("pie_opciones"), c.alucinacion, c.imagen);     // Hilo diálogos 2: imagen de la carta
            if (c.presionSegundos > 0f) pantalla.Tiempo(1f);
            Seguro(() => SonidoDeCarta(c));
            estadoDias = EstadoDias.Carta;
            tEstadoDias = Time.time;
        }

        /// <summary>Cada tipo de carta suena a su sitio. Con prisa, la música se calla: no avisa, se va.</summary>
        void SonidoDeCarta(CartaDatos c)
        {
            sonido.Sonar(BosqueSonido.Efecto.Papel, 0.35f);
            switch (c.tipo)
            {
                case "puerta": StartCoroutine(GolpesTrasHueco(datosInt.Golpes(""), 2.5f)); break;     // Hilo sonido: el hueco antes
                case "radio":
                    sonido.Emisor("radio_carta", BosqueSonido.Bucle.EstaticaRadio, radioCasa != null ? radioCasa.transform.position : transform.position, 0.12f, 12f, 0.3f);
                    StartCoroutine(ApagarLuego("radio_carta", 3.5f));
                    break;
                case "camaras": sonido.Sonar(BosqueSonido.Efecto.Clic, 0.6f); break;
                case "exterior": sonido.Sonar(BosqueSonido.Efecto.Racha, 0.5f); break;
            }
            if (c.presionSegundos > 0f) sonido.Musica(BosqueSonido.Pista.Ninguna, 0f, 1.5f);
        }

        /// <summary>Hilo sonido: el ambiente se va (2–4 s de casi nada) y luego los golpes. Lo que da miedo es el hueco.</summary>
        IEnumerator GolpesTrasHueco(GolpesVecino g, float hueco)
        {
            TheFog.Sonido.Silencio.HuecoAntes(hueco, "golpes_carta");
            yield return Espera(hueco);
            yield return Golpes(g);
            TheFog.Sonido.Silencio.SoltarHueco();
        }

        IEnumerator ApagarLuego(string id, float segundos)
        {
            yield return Espera(segundos);
            sonido.Apagar(id, 1f);
        }

        void AtenderCarta()
        {
            var c = pasoDias != null ? pasoDias.carta : null;
            if (c == null) { pantalla.Cerrar(); TrasUnPaso(); return; }
            string r = null;
            int i = pantalla.TomarEleccion();
            if (i >= 0) r = flujo.Elegir(i);
            else if (c.presionSegundos > 0f)
            {
                float queda = 1f - (Time.time - tEstadoDias) / c.presionSegundos;
                pantalla.Tiempo(Mathf.Clamp01(queda));
                if (queda <= 0f) r = flujo.AgotarTiempo();         // no elegir también es elegir
            }
            if (r == null) return;
            sonido.Sonar(BosqueSonido.Efecto.Papel, 0.4f);
            Seguro(() => NegroTrasCartaVistas(c.id, i));     // Hilo vistas: lo que sigue a la elección, en negro (salir a arrancar el generador)
            if (c.presionSegundos > 0f && datosInt.Fase(flujo.Estado.fase) != null)
            {
                var f = datosInt.Fase(flujo.Estado.fase);
                BosqueSonido.Pista pista;
                if (System.Enum.TryParse(f.musica, out pista)) sonido.Musica(pista, f.volumenMusica, 6f);
            }
            pantalla.MostrarResultado(r, datosInt.T("pie_seguir"));
            estadoDias = EstadoDias.ResultadoCarta;
        }

        // ------------------------------------------------------------ La puerta de noche

        void EmpiezanALlamar(PasoDias p)
        {
            estadoDias = EstadoDias.Llaman;
            tLlaman = Time.time;
            TheFog.Sonido.Silencio.HuecoAntes(3f, "puerta_noche");     // Hilo sonido: el viento para, la estufa se calla… y llaman
            tGolpes = Time.time + 3.2f;                                // Hilo sonido: antes 1,5 s
            llamadas = 0;
            miroMirilla = false;
            decisionPuerta = null;
            habloEnPuerta = false;                    // Hilo diálogos 2
        }

        void AtenderLlamada()
        {
            var v = pasoDias.visitante;
            if (Time.time >= tGolpes && llamadas < Mathf.Max(1, datosInt.golpesRepeticiones))
            {
                llamadas++;
                tGolpes = Time.time + datosInt.golpesCada;
                StartCoroutine(Golpes(datosInt.Golpes(v.datos.id)));
                Decir(datosInt.T("llaman_" + Mathf.Min(3, llamadas)), 3.5f);
                if (llamadas == 1) Mision(new[] { datosInt.T("mision_puerta_titulo"), datosInt.T("mision_puerta_detalle") });
            }
            if (Time.time - tLlaman > datosInt.puertaSinAtender)
            {
                // No ir también es decidir: para el motor, no abrir. Daniel no sabe ni quién era.
                string r = flujo.NoAbrir();
                QuitarMision();
                if (r != null) Decir(datosInt.T("puerta_no_atendida"), 6f);
                TrasUnPaso();
            }
        }

        IEnumerator Golpes(GolpesVecino g)
        {
            if (golpeando) yield break;
            golpeando = true;
            for (int k = 0; k < Mathf.Max(1, g.grupos); k++)
            {
                if (k > 0) yield return Espera(g.pausaGrupos);
                for (int i = 0; i < Mathf.Max(1, g.veces); i++)
                {
                    if (i > 0) yield return Espera(g.intervalo);
                    sonido.SonarEn(BosqueSonido.Efecto.GolpePuerta, posPuerta, g.volumen, 40f);
                }
            }
            golpeando = false;
        }

        /// <summary>Daniel usa la puerta cerrada durante los días (PuertaBloqueada).</summary>
        void PuertaDias()
        {
            if (estadoDias == EstadoDias.Llaman) { AbrirPantallaPuerta(); return; }
            if (!PantallaDiasAbierta) Decir(datosInt.T("puerta_nadie"), 3.5f);
        }

        void AbrirPantallaPuerta()
        {
            QuitarMision();
            estadoDias = EstadoDias.Puerta;
            tGolpes = Time.time + datosInt.golpesEnPuertaCada;
            sonido.Sonar(BosqueSonido.Efecto.Interruptor, 0.4f);     // la mano en el pestillo
            RefrescarPuerta();
        }

        /// <summary>Las opciones de la puerta según lo que ya se ha hecho (mirar, comprobar) y lo que se puede (sitio, mantas).</summary>
        void RefrescarPuerta()
        {
            var v = pasoDias.visitante;
            var textos = new List<string>();
            var libres = new List<bool>();
            accionesPuerta.Clear();
            if (!miroMirilla) { textos.Add(datosInt.T("op_mirar")); libres.Add(true); accionesPuerta.Add(-1); }
            else
                for (int s = 0; s < v.senales.Count; s++)
                {
                    if (v.comprobadas.Contains(s)) continue;
                    var c = v.senales[s].comprobar;
                    if (c == null || string.IsNullOrEmpty(c.metodo)) continue;
                    bool puede = flujo.PuedeComprobar(s);
                    if (!puede && !flujo.Estado.CumpleTodas(c.condiciones)) continue;    // lo que no tiene sentido ni se ofrece
                    textos.Add(c.metodo); libres.Add(puede); accionesPuerta.Add(s);
                }
            if (PuedeHablarEnLaPuerta(v)) { textos.Add(datosInt.T("op_hablar")); libres.Add(true); accionesPuerta.Add(-5); }     // Hilo diálogos 2
            bool abrir = flujo.PuedeAbrir(), manta = flujo.PuedeDarManta();
            textos.Add(datosInt.T(abrir ? "op_abrir" : "op_abrir_lleno")); libres.Add(abrir); accionesPuerta.Add(-2);
            textos.Add(datosInt.T(manta ? "op_manta" : "op_manta_sin")); libres.Add(manta); accionesPuerta.Add(-3);
            textos.Add(datosInt.T("op_no_abrir")); libres.Add(true); accionesPuerta.Add(-4);

            string titulo = miroMirilla ? v.datos.nombre : datosInt.T("puerta_alguien");
            string mirilla = null;
            if (miroMirilla)
            {
                var l = new List<string>();
                foreach (var s in v.senales) if (!string.IsNullOrEmpty(s.texto)) l.Add(s.texto);
                if (l.Count == 0 && !string.IsNullOrEmpty(v.datos.sinSenales)) l.Add(v.datos.sinSenales);
                foreach (string h in v.hallazgos) if (!string.IsNullOrEmpty(h)) l.Add("— " + h);
                mirilla = string.Join("\n\n", l.ToArray());
            }
            pantalla.MostrarPuerta(datosInt.T(miroMirilla ? "mirilla_cabecera" : "puerta_cabecera"), titulo, v.datos.llegada, mirilla, textos, libres, datosInt.T("pie_opciones"));
            pantalla.ImagenMirilla(miroMirilla ? ImagenMirillaDe(v) : null);     // Hilo diálogos 2: el visitante, en el círculo
        }

        void AtenderPuerta()
        {
            // La prisa sin echar a nadie: mientras Daniel duda, vuelven a llamar (los mismos golpes).
            if (Time.time >= tGolpes)
            {
                tGolpes = Time.time + datosInt.golpesEnPuertaCada;
                StartCoroutine(Golpes(datosInt.Golpes(pasoDias.visitante.datos.id)));
            }
            int i = pantalla.TomarEleccion();
            if (i < 0 || i >= accionesPuerta.Count) return;
            int a = accionesPuerta[i];
            string r = null;
            switch (a)
            {
                case -1:
                    miroMirilla = true;
                    TheFog.Sonido.Silencio.HuecoAntes(2.5f, "mirilla");     // Hilo sonido: al acercar el ojo, el ambiente se va
                    TheFog.Sonido.Silencio.AvisarMiedo(0.6f);
                    sonido.Sonar(BosqueSonido.Efecto.Clic, 0.3f);
                    RefrescarPuerta();
                    return;
                case -2: r = flujo.Abrir(); decisionPuerta = "abrir"; break;
                case -3: r = flujo.DarManta(); decisionPuerta = "manta"; break;
                case -4: r = flujo.NoAbrir(); decisionPuerta = "no_abrir"; break;
                case -5: HablarEnLaPuerta(); return;     // Hilo diálogos 2: D17, una pregunta antes de decidir
                default:
                    if (flujo.Comprobar(a) != null) sonido.Sonar(BosqueSonido.Efecto.Clic, 0.4f);
                    RefrescarPuerta();
                    return;
            }
            if (r == null) { RefrescarPuerta(); return; }
            TheFog.Sonido.Silencio.SoltarHueco();     // Hilo sonido: decidido; el ambiente vuelve despacio
            if (decisionPuerta == "abrir") Seguro(AbrirPuertaCasa);
            else if (decisionPuerta == "manta") Seguro(() => sonido.SonarEn(BosqueSonido.Efecto.PuertaAbrir, ventana != null ? ventana.transform.position : posPuerta, 0.4f, 15f));
            pantalla.MostrarResultado(r, datosInt.T("pie_seguir"));
            estadoDias = EstadoDias.ResultadoPuerta;
        }

        /// <summary>Lo que queda en la casa después de decidir (reacción el mismo momento; el eco lo pone el motor).</summary>
        void ReaccionPuerta()
        {
            if (decisionPuerta == "abrir")
            {
                Seguro(CerrarPorDentro);
                Decir(datosInt.T("reaccion_abrir"), 4.5f);
            }
            else if (decisionPuerta == "manta") Decir(datosInt.T("reaccion_manta"), 4f);
            else if (decisionPuerta == "no_abrir") Decir(datosInt.T("reaccion_no_abrir"), 4f);
            decisionPuerta = null;
        }

        // ------------------------------------------------------------ Madrugada y diario

        void EnsenarMadrugada(PasoDias p)
        {
            string cuerpo = p.lineas != null ? string.Join("\n\n", p.lineas.ToArray()) : string.Empty;
            pantalla.MostrarPagina(datosInt.T("madrugada_titulo"), flujo.TituloDia(p.dia, p.fase) + " · " + HoraDias(), cuerpo, datosInt.T("pie_seguir"));
            sonido.Sonar(BosqueSonido.Efecto.Papel, 0.5f);
            estadoDias = EstadoDias.Pagina;
        }

        /// <summary>Las entradas que el motor ha añadido a su diario pasan al diario del bosque (J), con su aviso.</summary>
        void PasarDiario()
        {
            if (flujo == null) return;
            foreach (string id in flujo.TomarDiarioNuevo())
            {
                var d = arranque.Catalogo.Diario(id);
                if (d == null) continue;
                NuevaEntrada(new[] { d.fecha ?? string.Empty, d.texto ?? string.Empty });
            }
        }

        // ------------------------------------------------------------ Final de la demo

        /// <summary>Hilo menú: lo implementa Assets/Scripts/Menu/CierreDemoBosque.cs (sin él, la tarjeta de siempre).</summary>
        partial void CierreDeLaDemo(bool partidaTerminada, ref IEnumerator secuencia);

        IEnumerator FinDias(bool partidaTerminada)
        {
            bloqueado = true;
            QuitarMision();
            if (ui.Abierto != BosqueInterfaz.Modal.Ninguno) ui.Cerrar();
            arranque.GuardarPartida();
            yield return Fundido(Mathf.Clamp01(ui.negro), 1f, 2f);
            // Hilo menú: el cierre de la demo del guion (demo_cierre: tarjeta, posdata, Varela y «Continuará»), si está.
            IEnumerator cierre = null;
            CierreDeLaDemo(partidaTerminada, ref cierre);
            if (cierre != null) { yield return cierre; yield break; }
            string hora = HoraDias();
            var l = new List<string>();
            l.Add(datosInt.T(partidaTerminada ? "fin_partida_cuerpo" : "fin_cuerpo", hora, flujo.TituloDia(pasoDias.dia, pasoDias.fase)));
            l.AddRange(datosInt.MaticesFin(flujo.Estado));
            fase = Fase.Fin;                  // desde aquí, Update solo atiende [ESC] y [Q]
            ui.aviso = null; ui.accesos = false; ui.hora = null;
            sonido.ApagarTodo(2f);
            sonido.Escena(BosqueSonido.Momento.Silencio, 3f);
            yield return Espera(2.5f);
            TheFog.Sonido.DirectorSilencio.MusicaCierre(sonido);     // Hilo sonido: la única música del juego, en el cierre
            ui.Tarjeta(datosInt.T("fin_titulo"), string.Join("\n\n", l.ToArray()), datosInt.T("fin_pie"));
        }
    }
}
