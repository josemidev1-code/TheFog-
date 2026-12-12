using System.Collections;
using TheFog.Dialogo;   // Hilo diálogos: DialogoResultado en Final
using UnityEngine;

namespace TheFog.Entorno
{
    /// <summary>
    /// Las secuencias de BosqueJuego, en el orden de la noche: entrada, informativo, dormir, apagón, salida, vuelta de la luz,
    /// llamada, cámaras, vuelta al cuartel, llegada de Fred y final. Norma de todas: dentro de una corrutina, lo que toca objetos de la escena va en un método sin yield
    /// llamado con Seguro(...), y los cambios de estado van en sentencias propias, antes del efecto que los acompaña.
    /// Una excepción dentro de una corrutina la mata en silencio: es el peor fallo posible.
    /// </summary>
    public partial class BosqueJuego
    {
        static WaitForSeconds Espera(float segundos) { return new WaitForSeconds(segundos); }

        // ---- Josemi, 2/12/2026: con otra pantalla abierta (la ventana, el diario, una hoja), el informativo se para donde
        // iba —vídeo, voz y subtítulos— y sigue al cerrarla. Así no se pisa con lo que piensa Daniel y no se pierde la
        // historia. Mirar la tele en su vista no la para.
        float teleReanudada = -10f;
        bool teleParada;

        static bool TeleEnPausa()
        {
            return TheFog.Vistas.VistaFog.VisibleSinTele || TheFog.Cabana.HojaCabana.AlgunaAbierta;
        }

        void PausarTele(bool parar)
        {
            if (parar == teleParada) return;
            teleParada = parar;
            if (video != null)
            {
                if (parar) VideoHueco.Pausar(video);
                else { VideoHueco.Reproducir(video); teleReanudada = Time.unscaledTime; }
            }
            else sonido.EmisorVolumen("tele", parar ? 0f : 0.45f, 0.25f);
        }

        /// <summary>Como Espera, pero el tiempo no corre mientras haya otra pantalla abierta. alSeguir recibe lo que quedaba.</summary>
        IEnumerator EsperaTele(float segundos, System.Action<float> alSeguir)
        {
            float t = 0f;
            while (t < segundos)
            {
                if (!hayCorriente) { PausarTele(false); yield break; }
                bool parar = TeleEnPausa();
                if (parar != teleParada)
                {
                    PausarTele(parar);
                    if (!parar && alSeguir != null) alSeguir(segundos - t);
                }
                if (!parar) t += Time.deltaTime;
                yield return null;
            }
            if (teleParada) PausarTele(false);
        }

        IEnumerator Fundido(float desde, float hasta, float segundos)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.05f, segundos))
            {
                ui.negro = Mathf.Lerp(desde, hasta, t);
                yield return null;
            }
            ui.negro = hasta;
        }

        /// <summary>Una línea con voz de radio. alcance 0 = sin posición (el walkie).</summary>
        IEnumerator PorRadio(BosqueGuion.Linea l, string origen, Vector3 donde, float alcance, float volumen)
        {
            ui.Subtitulo(l.hablante, l.texto, l.segundos, origen);
            sonido.Emisor("voz", BosqueSonido.Bucle.VozRadio, donde, volumen, alcance, 0.05f);
            if (l.corte)
            {
                yield return Espera(l.segundos * 0.45f);
                sonido.EmisorVolumen("voz", 0f, 0.05f);
                yield return Espera(0.4f);
                sonido.EmisorVolumen("voz", volumen, 0.05f);
                yield return Espera(Mathf.Max(0.1f, l.segundos * 0.55f - 0.4f));
            }
            else yield return Espera(l.segundos);
            sonido.EmisorVolumen("voz", 0f, 0.1f);
            yield return Espera(0.35f);
        }

        // ------------------------------------------------------------ INICIO

        partial void ReanudarGuardado(ref bool reanudado);   // Hilo menú: la implementa Assets/Scripts/Menu/ReanudarBosque.cs (sin ella, nada)

        IEnumerator Start()
        {
            bloqueado = true;
            Seguro(PrepararPartida);   // Hilo integración: el motor de partida, antes de que la conversación con Fred aplique efectos
            if (ReanudarTrasViaje()) yield break;   // Hilo cabaña: Daniel vuelve del pueblo en la furgoneta; el prólogo ya pasó
            bool reanudado = false; ReanudarGuardado(ref reanudado); if (reanudado) yield break;   // Hilo menú: «Continuar» o vuelta tras una muerte (Menu/ReanudarBosque.cs)
            tAyuda = Time.unscaledTime + 16f;
            proximaRama = Time.time + 25f;
            Seguro(() => Corriente(true, false));
            Seguro(() => Ambientar(false));
            sonido.Escena(BosqueSonido.Momento.Tarde, 0f);
            if (casa != null)
            {
                sonido.Emisor("reloj", BosqueSonido.Bucle.Reloj, posMesilla, 0.45f, 7f);
                sonido.Emisor("brasas", BosqueSonido.Bucle.Brasas, posBrasas, 0.30f, 7f);
                sonido.Emisor("zumbido", BosqueSonido.Bucle.ZumbidoElectrico, posBombilla, 0.06f, 5f);
            }
            if (tele != null)
            {
                sonido.Emisor("tele", BosqueSonido.Bucle.TeleVoz, posTele, 0.22f, 11f);
                sonido.Emisor("tele_z", BosqueSonido.Bucle.TeleZumbido, posTele, 0.15f, 6f);
                ui.teleCabecera = BosqueGuion.TeleCadena;      // hay programa
            }

            yield return Espera(0.8f);
            ui.Tarjeta(BosqueGuion.InicioTitulo, BosqueGuion.InicioCuerpo, null);
            yield return Espera(3.5f);
            ui.QuitarTarjeta();
            yield return Espera(0.7f);
            sonido.Musica(BosqueSonido.Pista.Calma, 0.30f, 6f);
            yield return Fundido(1f, 0f, 3f);
            bloqueado = false;
            tInicio = Time.time;
            yield return Espera(1f);
            if (fase == Fase.Inicio) Decir(BosqueGuion.Inicio1, 4f);
            yield return Espera(4.4f);
            if (fase == Fase.Inicio)       // nunca se pisa una fase más avanzada
            {
                Decir(BosqueGuion.Inicio2, 4f);
                fase = Fase.Diario;
                Mision(Accionable_("diario") != null ? BosqueGuion.MDiario : BosqueGuion.MDiarioTecla);
            }
        }

        // ------------------------------------------------------------ NOTICIA

        void PrepararVideo()
        {
            video = null;
            if (tele == null || !VideoHueco.Existe) return;
            if (rtVideo == null) rtVideo = new RenderTexture(320, 240, 0) { filterMode = FilterMode.Point, name = "Tele" };
            if (altavozTele == null)
            {
                var go = new GameObject("Altavoz tele");
                go.transform.position = posTele;
                altavozTele = go.AddComponent<AudioSource>();
                altavozTele.spatialBlend = 1f; altavozTele.rolloffMode = AudioRolloffMode.Linear;
                altavozTele.minDistance = 1.5f; altavozTele.maxDistance = 11f; altavozTele.playOnAwake = false;
            }
            altavozTele.volume = 0.45f * BosqueSonido.VolumenVoces;
            video = VideoHueco.Crear(tele.gameObject, rtVideo, altavozTele);
        }

        bool CercaDeLaTele() { return Vector3.Distance(transform.position, posTele) < 10f; }

        /// <summary>El informativo de la tele. No depende del jugador; Dormir lo para siempre.</summary>
        IEnumerator Informativo()
        {
            Mision(BosqueGuion.MInformativo);
            yield return Espera(1.5f);

            // El relevo, por el walkie.
            sonido.Sonar(BosqueSonido.Efecto.WalkieAbrir, 0.7f);
            foreach (var l in BosqueGuion.WalkieRelevo)
                yield return PorRadio(l, BosqueGuion.OrigenWalkie3, Vector3.zero, 0f, 0.5f);
            sonido.Apagar("voz", 0.1f);
            sonido.Sonar(BosqueSonido.Efecto.WalkiePitido, 0.6f);
            ui.Pista(BosqueGuion.WalkieMapaTeclas, 7f);
            yield return Espera(2f);

            if (tele == null)
            {
                Debug.LogWarning("[Bosque] No hay televisor en la escena: se salta el informativo. Reconstruye la escena (menú 2).");
                puedeDormir = true; noticiaAcabada = true;
                if (fase == Fase.Noticia)
                {
                    fase = Fase.Acostarse;
                    Mision(cama != null ? BosqueGuion.MAcostarse : BosqueGuion.MAcostarseTecla);
                }
                yield break;
            }

            ui.teleSubcabecera = BosqueGuion.TelePrograma;
            Seguro(PrepararVideo);
            if (video != null)
            {
                VideoHueco.Preparar(video);
                for (float t = 0f; t < 3f && !VideoHueco.Preparado(video); t += Time.deltaTime) yield return null;
                if (!VideoHueco.Preparado(video)) video = null;     // se sigue sin vídeo
            }
            bool habiaVideo = video != null;
            if (habiaVideo) { VideoHueco.Reproducir(video); sonido.Apagar("tele", 0.3f); }
            else sonido.SonarEn(BosqueSonido.Efecto.Sintonia, posTele, 0.8f, 12f);
            yield return EsperaTele(3.6f, null);
            if (!habiaVideo) sonido.EmisorVolumen("tele", 0.45f, 0.5f);

            for (int i = 0; i < BosqueGuion.Noticia.Length; i++)
            {
                if (!hayCorriente) yield break;
                var l = BosqueGuion.Noticia[i];
                if (habiaVideo && Time.unscaledTime - teleReanudada > 1f && !VideoHueco.Reproduciendo(video))
                {
                    // El vídeo ha fallado en marcha: vuelve la voz de respaldo. La tele nunca se queda muda.
                    habiaVideo = false; video = null;
                    sonido.Emisor("tele", BosqueSonido.Bucle.TeleVoz, posTele, 0.45f, 11f);
                }
                if (i == BosqueGuion.NoticiaTiempo)
                {
                    puedeDormir = true;
                    if (fase == Fase.Noticia) Mision(cama != null ? BosqueGuion.MAcostarse : BosqueGuion.MAcostarseTecla);
                }
                ui.telePie = i < BosqueGuion.TeleRotulos.Length ? BosqueGuion.TeleRotulos[i] : null;
                bool cerca = CercaDeLaTele();
                if (cerca) ui.Subtitulo(l.hablante, l.texto, l.segundos, BosqueGuion.OrigenTele);
                // Al volver de otra pantalla, la frase que se quedó a medias vuelve a salir con lo que le quedaba.
                yield return EsperaTele(l.segundos + 0.35f, quedan =>
                {
                    if (CercaDeLaTele() && quedan > 0.6f) ui.Subtitulo(l.hablante, l.texto, quedan, BosqueGuion.OrigenTele);
                });
                if (i == BosqueGuion.NoticiaValdara)
                {
                    sabeExplosion = true;     // la explosión de la mina: ya ha ocurrido cuando sale la noticia
                    if (cerca && !durmiendo) Decir(BosqueGuion.PiensaValdara, 4f);
                }
            }

            if (!hayCorriente) yield break;
            ui.telePie = BosqueGuion.TeleFin;
            VideoHueco.Parar(video);
            sonido.Emisor("tele", BosqueSonido.Bucle.TeleNieve, posTele, 0.28f, 10f, 0.3f);
            yield return EsperaTele(2f, null);
            ui.teleCabecera = null;         // nieve
            teleNieve = true;
            noticiaAcabada = true;
            if (fase == Fase.Noticia)
            {
                Decir(BosqueGuion.FinEmision, 3.5f);
                fase = Fase.Acostarse;
                Mision(cama != null ? BosqueGuion.MAcostarse : BosqueGuion.MAcostarseTecla);
            }
        }

        // ------------------------------------------------------------ DURMIENDO

        /// <summary>Con cama: si pasa mucho rato sin acostarse, se le cierran los ojos.</summary>
        IEnumerator Adormecer()
        {
            if (!durmiendo) Decir(BosqueGuion.CamaSueno, 3f);
            yield return Espera(2f);
            if (!durmiendo && fase < Fase.Durmiendo) yield return Dormir();
        }

        IEnumerator Dormir()
        {
            if (durmiendo || fase >= Fase.Durmiendo) yield break;
            durmiendo = true;
            fase = Fase.Durmiendo;
            bloqueado = true;
            if (monitor != null) CerrarMonitor();
            if (ui.Abierto != BosqueInterfaz.Modal.Ninguno) ui.Cerrar();
            QuitarMision();
            Decir(tele != null ? BosqueGuion.CamaDormir : BosqueGuion.CamaDormirSinTele, 4f);
            yield return Espera(1.5f);
            yield return Fundido(0f, 1f, 2.5f);
            Seguro(() => { if (linterna != null) linterna.enabled = false; });
            sonido.Musica(BosqueSonido.Pista.Ninguna, 0f, 3f);

            // El informativo se sigue oyendo y subtitulando sobre negro hasta que acaba (o 30 s).
            for (float t = 0f; t < 30f && !noticiaAcabada; t += Time.deltaTime) yield return null;

            // Se para el informativo pase lo que pase.
            if (informativo != null) StopCoroutine(informativo);
            informativo = null;
            noticiaAcabada = true; puedeDormir = true;
            sabeExplosion = true;           // lo oyó, despierto o ya medio dormido
            Seguro(() => VideoHueco.Parar(video));
            sonido.Apagar("voz", 0.2f);
            ui.QuitarSubtitulo();
            ui.teleCabecera = null; ui.telePie = null;
            teleNieve = true;
            if (tele != null) sonido.Emisor("tele", BosqueSonido.Bucle.TeleNieve, posTele, 0.28f, 10f, 0.3f);
            yield return Espera(4f);        // nieve de tele y tic-tac

            sonido.Escena(BosqueSonido.Momento.Silencio, 3f);
            sonido.EmisorVolumen("tele", 0.12f, 3f);
            sonido.EmisorVolumen("brasas", 0.1f, 3f);
            yield return Espera(4f);
            // Sobre las cuatro se va la luz. Nada lo anuncia: la tele se calla de golpe y eso es lo que le despierta.
            // (La explosión de la mina fue por la tarde; si tiene que ver con el apagón se investiga más adelante.)
            hayCorriente = false;
            Seguro(() => Corriente(false, true));
            yield return Espera(4.5f);      // solo queda el despertador

            Seguro(() => Ambientar(true));
            sonido.Escena(BosqueSonido.Momento.Madrugada, 5f);
            Seguro(Despertar);
            ui.Tarjeta(BosqueGuion.MadrugadaTitulo, BosqueGuion.MadrugadaCuerpo, null);
            yield return Espera(3.5f);
            ui.QuitarTarjeta();
            yield return Espera(0.7f);
            // Abre los ojos.
            yield return Fundido(1f, 0.35f, 1.2f);
            yield return Fundido(0.35f, 0.8f, 0.5f);
            yield return Fundido(0.8f, 0f, 2.5f);
            tMadrugada = Time.time;
            fase = Fase.Madrugada;
            bloqueado = false;
            Decir(BosqueGuion.Despertar1, 3f);
            yield return Espera(3.3f);
            Decir(tele != null ? BosqueGuion.Despertar2 : BosqueGuion.Despertar2SinTele, 4f);
        }

        void Despertar()   // sin yield; cada línea con su guarda
        {
            if (puertaCasa != null) puertaCasa.Poner(false);          // cerrada ya, sin verla moverse ni oírla
            if (tele != null) tele.rotulo = BosqueGuion.RotTeleEncender;
            if (radioCasa != null) radioCasa.rotulo = BosqueGuion.RotRadioEncender;
            if (walker != null && casa != null) { walker.Teleport(casa.TransformPoint(MundoBosque.LocalDespertar)); walker.LookAtPoint(posPuerta); }
            if (nieblaPista != null) nieblaPista.SetActive(true);     // de madrugada la niebla ya cruza la pista de la mina
        }

        // ------------------------------------------------------------ MADRUGADA

        IEnumerator ConcluirApagon()
        {
            if (concluyendo || fase != Fase.Madrugada) yield break;
            concluyendo = true; tConcluir = Time.time;
            yield return Espera(1.2f);
            Decir(BosqueGuion.Apagon1, 4.5f);
            yield return Espera(4.8f);
            Decir(BosqueGuion.Apagon2, 4f);
            comprobado = true;
            NuevaEntrada(BosqueGuion.DiarioApagon);
            if (!arrancando) sonido.Musica(BosqueSonido.Pista.Tension, 0.34f, 8f);
        }

        /// <summary>La primera vez que sale de la cabaña de madrugada.</summary>
        IEnumerator Salida()
        {
            if (!comprobado)
            {
                if (!concluyendo) StartCoroutine(ConcluirApagon());
                for (float t = 0f; t < 15f && !comprobado; t += Time.deltaTime) yield return null;
                comprobado = true;
            }
            if (!Tiene("linterna") && HayRecogible("linterna"))
            {
                Decir(BosqueGuion.SinLinterna, 4f);
                yield return Espera(4.3f);
            }
            Decir(BosqueGuion.Salir1, 3.5f);
            yield return Espera(4f);
            Decir(BosqueGuion.Salir2, 4f);
        }

        // ------------------------------------------------------------ VUELVE LA LUZ

        void VuelveLaCasa()   // sin yield
        {
            Cristales(true, casa);                            // solo los de la casa; los de la torre, después
            if (tele != null)
            {
                teleNieve = true;
                if (luzTele != null) luzTele.enabled = true;  // en modo nieve
                ui.teleCabecera = null;
                sonido.Emisor("tele", BosqueSonido.Bucle.TeleNieve, posTele, 0.28f, 10f);
                tele.rotulo = BosqueGuion.RotTeleMirar;
            }
            if (radioCasa != null) radioCasa.rotulo = BosqueGuion.RotRadioEscuchar;
        }

        /// <summary>Arranca el generador y las luces vuelven de una en una. No bloquea al jugador. g puede ser null y no se usa.</summary>
        IEnumerator VuelveLaLuz(GeneradorBosque g)
        {
            // 1. El motor.
            hayCorriente = true;
            // El motor se oye hasta 45 m; desde dentro de la casa llega apagado por la pared (lo hace BosqueSonido).
            sonido.Emisor("generador", BosqueSonido.Bucle.Generador, posGenerador, 0f, 45f, 0f);
            Decir(BosqueGuion.Arranca, 2.5f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 2.5f)
            {
                sonido.EmisorVolumen("generador", 0.55f * t, 0f);
                sonido.EmisorTono("generador", Mathf.Lerp(0.55f, 1f, t));
                yield return null;
            }
            sonido.EmisorVolumen("generador", 0.55f, 0f);
            sonido.EmisorTono("generador", 1f);
            sonido.Musica(BosqueSonido.Pista.Ninguna, 0f, 2f);

            // 2. Las luces, en orden, temblando.
            bool hayPorche = false, casaVuelta = false;
            Seguro(() => hayPorche = LuzPorNombre("Luz porche") != null);
            int encendidas = 0;
            int total = luces.Count;
            for (int n = 0; n < total; n++)
            {
                Light l = n < luces.Count ? luces[n] : null;
                if (l == null) continue;
                string nombre = ""; Vector3 donde = transform.position;
                Seguro(() => { if (l != null) { nombre = l.name; donde = l.transform.position; } });
                for (int i = 0; i < 4; i++)
                {
                    Seguro(() => AlternarLuz(l));
                    yield return Espera(Random.Range(0.04f, 0.16f));
                }
                Seguro(() => EncenderLuz(l, true));
                sonido.SonarEn(BosqueSonido.Efecto.LuzEnciende, donde, 0.6f, 45f);
                encendidas++;
                if (!casaVuelta && (nombre == "Luz porche" || (!hayPorche && encendidas >= 3)))
                {
                    casaVuelta = true;
                    Seguro(VuelveLaCasa);
                    if (casa != null) sonido.Emisor("zumbido", BosqueSonido.Bucle.ZumbidoElectrico, posBombilla, 0.06f, 5f);
                }
                // Hilo sendero, 9/12/2026: ya no hay luces de poste. Tras la casa hay una pausa (la corriente tiene que
                // llegar a la torre por el cable enterrado) y Daniel lo dice al encenderse el pie de la torre.
                if (nombre == "Luz poste 1" || nombre == "Luz pie de torre") Decir(BosqueGuion.Luces1, 5f);
                yield return Espera(nombre.StartsWith("Luz poste") ? 0.9f : nombre == "Luz porche" ? 1.6f : 0.45f);
            }
            if (!casaVuelta)
            {
                Seguro(VuelveLaCasa);
                if (casa != null) sonido.Emisor("zumbido", BosqueSonido.Bucle.ZumbidoElectrico, posBombilla, 0.06f, 5f);
            }

            // 3. La torre vuelve a zumbar.
            Seguro(() => Cristales(true));
            sonido.Emisor("emisora", BosqueSonido.Bucle.EstaticaRadio, posEmisora, 0.18f, 16f);
            sonido.Emisor("subsuelo", BosqueSonido.Bucle.Subsuelo, posPieTorre + Vector3.down * 0.5f, 0.55f, 22f);
            yield return Espera(2f);
            Decir(BosqueGuion.Luces2, 4f);
            yield return Espera(4.5f);

            // 4. Algo responde desde el bosque, tapado por el motor: un perro, lejos (solo si existe la grabación; antes
            //    era una voz sintetizada, que Josemi no quiere).
            Vector3 lejos = posGenerador - transform.position; lejos.y = 0f;
            lejos = lejos.sqrMagnitude > 0.01f ? lejos.normalized : Vector3.forward;
            sonido.SonarEn(BosqueSonido.Efecto.PerroLejano, posGenerador + lejos * 30f + Vector3.up * 2f, 0.8f, 70f);
            yield return Espera(2.5f);

            // 5. La llamada, rota, por el walkie.
            sonido.Sonar(BosqueSonido.Efecto.WalkieAbrir, 0.7f);
            foreach (var l in BosqueGuion.WalkieCabo)
                yield return PorRadio(l, BosqueGuion.OrigenWalkie5, Vector3.zero, 0f, 0.5f);
            sonido.Apagar("voz", 0.1f);
            sonido.Sonar(BosqueSonido.Efecto.WalkiePitido, 0.6f);
            ui.Pista(BosqueGuion.WalkieAviso, 7f);
            Decir(BosqueGuion.WalkieLlamando, 4.5f);
            yield return Espera(5f);
            NuevaEntrada(BosqueGuion.DiarioGenerador);

            // 6. Ya se puede ir a la torre (la misión pasa sola a MTorre).
            if (!lucesHechas)
            {
                tLuces = Time.time; tRecordatorio = Time.time;
                lucesHechas = true;
                sonido.Musica(BosqueSonido.Pista.Tension, 0.36f, 6f);
                Seguro(() => { if (figuraSendero != null) figuraSendero.SetActive(true); });
            }
        }

        /// <summary>Si anda perdido, el cabo insiste por el walkie cada dos minutos. El mapa marca la torre.</summary>
        IEnumerator Recordatorio()
        {
            if (llamando) yield break;
            sonido.Sonar(BosqueSonido.Efecto.WalkieAbrir, 0.7f);
            yield return PorRadio(BosqueGuion.WalkieCabo[1], BosqueGuion.OrigenWalkie5, Vector3.zero, 0f, 0.5f);
            if (llamando) yield break;      // la emisora ya tiene la voz: no se le quita
            sonido.Apagar("voz", 0.1f);
            sonido.Sonar(BosqueSonido.Efecto.WalkiePitido, 0.6f);
            ui.Pista(BosqueGuion.WalkieMapaTeclas, 7f);
        }

        // ------------------------------------------------------------ LLAMADA

        IEnumerator Llamada()
        {
            if (llamando) yield break;
            llamando = true; tLlamada = Time.time;
            fase = Fase.Llamada;
            cabina = true;
            if (monitor != null) CerrarMonitor();
            if (ui.Abierto != BosqueInterfaz.Modal.Ninguno) ui.Cerrar();
            QuitarMision();
            if (walker != null) walker.sinMover = true;     // puede mirar, no andar
            sonido.Apagar("llamada", 0.2f);
            sonido.EmisorVolumen("emisora", 0.35f, 0.5f);
            sonido.SonarEn(BosqueSonido.Efecto.WalkieAbrir, posEmisora, 0.8f, 14f);
            yield return Espera(0.6f);

            Light luzCabina = null;
            Seguro(() => luzCabina = LuzPorNombre("Luz cabina"));
            for (int i = 0; i < BosqueGuion.Llamada.Length; i++)
            {
                var l = BosqueGuion.Llamada[i];
                // La niebla espesa durante la llamada, pero menos que antes: hay que volver andando al cuartel por las luces.
                if (i == BosqueGuion.LlamadaNiebla) StartCoroutine(Niebla(d0 * 2.3f, 40f));
                if (l.hablante == BosqueGuion.Daniel)
                {
                    // Daniel no tiene voz: solo subtítulo.
                    sonido.Sonar(BosqueSonido.Efecto.WalkieAbrir, 0.3f);
                    ui.Subtitulo(BosqueGuion.Daniel, l.texto, l.segundos, null);
                    yield return Espera(l.segundos);
                    sonido.Sonar(BosqueSonido.Efecto.WalkiePitido, 0.3f);
                    yield return Espera(0.35f);
                }
                else
                {
                    // El cabo («MUNICIPAL» hasta que dice su nombre), por la emisora.
                    yield return PorRadio(l, BosqueGuion.OrigenEmisora, posEmisora, 14f, 0.7f);
                    sonido.SonarEn(BosqueSonido.Efecto.WalkiePitido, posEmisora, 0.4f, 14f);
                    // La llamada no se despide: la señal se cae a media frase y la luz de la cabina tiembla un momento.
                    // (Aquí entraba una voz desconocida en el canal; Josemi la quitó el 27/11.)
                    if (i == BosqueGuion.Llamada.Length - 2 && l.corte)
                    {
                        for (int k = 0; k < 4; k++)
                        {
                            Seguro(() => AlternarLuz(luzCabina));
                            yield return Espera(0.1f);
                        }
                        Seguro(() => EncenderLuz(luzCabina, true));
                    }
                }
            }

            yield return Espera(3f);        // estática sola
            TrasLaLlamada();                // si la red por tiempo ya lo hizo, no repite nada
        }

        /// <summary>Fin de la llamada: Daniel recupera el paso y le queda el encargo del cabo. Sin yield; solo cuenta la primera vez.</summary>
        void TrasLaLlamada()
        {
            if (walker != null) walker.sinMover = false;
            if (llamadaHecha) return;
            tLlamadaHecha = Time.time;
            llamadaHecha = true;
            fase = Fase.Vigilancia;
            tVigilancia = 0f;
            ui.QuitarSubtitulo();
            sonido.Apagar("voz", 0.1f);
            sonido.EmisorVolumen("emisora", 0.12f, 2f);
            Seguro(() => { if (radioTorre != null) radioTorre.rotulo = BosqueGuion.RotEmisoraUsar; });
            Decir(BosqueGuion.TrasLlamada, 4.5f);
            Mision(BosqueGuion.MCamaras);
            NuevaEntrada(BosqueGuion.DiarioLlamada);
        }

        // ------------------------------------------------------------ CÁMARAS Y VUELTA

        /// <summary>Deja el monitor con el camino de Valdara ya visto: toca volver al cuartel.</summary>
        IEnumerator TrasLasCamaras()
        {
            if (pasandoAVuelta || fase != Fase.Vigilancia) yield break;
            pasandoAVuelta = true;
            fase = Fase.Vuelta;
            Mision(BosqueGuion.MVolver);
            yield return Espera(1.2f);
            Decir(observoPista ? BosqueGuion.TrasCamarasFigura : BosqueGuion.TrasCamaras, 4.5f);
            NuevaEntrada(new[]
            {
                BosqueGuion.DiarioCamaras[0],
                BosqueGuion.DiarioCamaras[1] + (observoPista ? BosqueGuion.DiarioCamarasFigura : "") + BosqueGuion.DiarioCamarasFin
            });
        }

        void CerrarPorDentro()   // sin yield
        {
            if (puertaCasa == null) return;
            puertaCasa.Cerrar();                // la madera suena sola cuando la hoja encaja
            puertaCasa.bloqueada = true;
            StartCoroutine(EcharCerrojo());
        }

        /// <summary>El cerrojo suena cuando la hoja ya está en el marco.</summary>
        IEnumerator EcharCerrojo()
        {
            for (float t = 0f; t < 3f && puertaCasa != null && puertaCasa.EnMovimiento; t += Time.deltaTime) yield return null;
            yield return Espera(0.25f);
            if (fase != Fase.Fin) sonido.SonarEn(BosqueSonido.Efecto.Cerrojo, posPuerta, 0.5f, 12f);
        }

        // ------------------------------------------------------------ FRED

        /// <summary>
        /// Daniel ha vuelto al cuartel. Cierra por dentro y, al poco, Fred llega por el sendero, se para ante la puerta,
        /// da dos golpes y espera. La llegada se lanza una sola vez; lo que Daniel oye lo ponen los eventos de FredLlegada.
        /// </summary>
        IEnumerator LlegaFred()
        {
            // 1. La puerta no se cierra con Daniel en el vano: se espera a que esté un par de pasos dentro.
            for (float t = 0f; t < 900f && !MundoBosque.BienDentroDeCasa(casa, transform.position); t += Time.deltaTime) yield return null;
            fase = Fase.Fred;
            tFred = Time.time;
            Seguro(CerrarPorDentro);
            QuitarMision();
            Decir(BosqueGuion.VueltaCerrar, 4f);
            yield return Espera(6f);
            Decir(BosqueGuion.VueltaEspera, 4f);
            yield return Espera(5f);

            // 2. Fred, andando desde el inicio del sendero.
            bool viene = false;
            Seguro(() => viene = fred != null && fred.Llegar());
            if (viene) yield break;

            // Escena sin Fred (sin reconstruir): los dos golpes suenan igual en la hoja.
            yield return Espera(7f);
            TheFog.Sonido.Silencio.HuecoAntes(3f, "fred");     // Hilo sonido: el hueco antes de los dos golpes
            yield return Espera(3f);
            sonido.SonarEn(BosqueSonido.Efecto.GolpePuerta, posPuerta, 1f, 40f);
            yield return Espera(0.45f);
            sonido.SonarEn(BosqueSonido.Efecto.GolpePuerta, posPuerta, 1f, 40f);
            yield return Espera(0.8f);
            AlLlamarFred();
        }

        /// <summary>Fred ya ha dado los dos golpes y espera.</summary>
        IEnumerator TrasLosGolpes()
        {
            yield return Espera(0.9f);
            if (finalizando) yield break;
            Decir(BosqueGuion.FredGolpes, 4f);
            Mision(BosqueGuion.MPuerta);
            yield return Espera(10f);
            if (!finalizando && !conversando && decisionFred == DecisionFred.Pendiente) Decir(BosqueGuion.FredSigue, 4f);
        }

        // ------------------------------------------------------------ LA CONVERSACIÓN CON FRED
        // Con la puerta cerrada, por subtítulos (nadie tiene voz). La apertura es fija; después, una lista con las preguntas
        // que queden y las tres decisiones. Lo que cada opción deja apuntado (pregunta hecha, decisión) se escribe al
        // elegirla. No usa «bloqueado»: a los 90 s el guardián de cinemáticas acabaría la partida. Daniel mira y no anda.

        /// <summary>Espera «segundos», o hasta que el jugador pulse E (como poco, 0,35 s).</summary>
        IEnumerator EsperaSaltable(float segundos)
        {
            saltar = false;
            for (float t = 0f; t < segundos; t += Time.deltaTime)
            {
                if (saltar && t > 0.35f) break;
                yield return null;
            }
            saltar = false;
        }

        /// <summary>
        /// Unas frases seguidas. «origen» va sobre la caja en las que no son de Daniel (null: cara a cara).
        /// Antes de la frase «piensaAntesDe», Daniel piensa «piensa».
        /// </summary>
        IEnumerator Frases(BosqueGuion.Linea[] frases, string origen, int piensaAntesDe = -1, string piensa = null)
        {
            for (int i = 0; i < frases.Length; i++)
            {
                var l = frases[i];
                tConversa = Time.time;
                if (i == piensaAntesDe && !string.IsNullOrEmpty(piensa))
                {
                    ui.QuitarSubtitulo();
                    Decir(piensa, 4.2f);
                    yield return EsperaSaltable(3.4f);
                    tConversa = Time.time;
                }
                ui.Subtitulo(l.hablante, l.texto, l.segundos + 0.4f, l.hablante == BosqueGuion.Daniel ? null : origen);
                yield return EsperaSaltable(l.segundos);
            }
            ui.QuitarSubtitulo();
            yield return Espera(0.3f);
        }

        /// <summary>Enseña la lista de «opciones» y espera a que ActualizarConversacion fije la elegida (queda en opcionElegida).</summary>
        IEnumerator Elegir()
        {
            var textos = new string[opciones.Count];
            for (int i = 0; i < textos.Length; i++) textos[i] = BosqueGuion.FredOpciones[opciones[i]];
            opcion = 0; opcionElegida = -1;
            frameOpciones = Time.frameCount;
            eligiendo = true;
            ui.Opciones(textos, 0, BosqueGuion.FredPie);
            while (opcionElegida < 0) { tConversa = Time.time; yield return null; }
            eligiendo = false;
            ui.QuitarOpciones();
            sonido.Sonar(BosqueSonido.Efecto.Clic, 0.5f);
        }

        IEnumerator ConversacionFred()
        {
            if (conversando || finalizando || decisionFred != DecisionFred.Pendiente) yield break;
            conversando = true; tConversa = Time.time;
            if (walker != null) walker.sinMover = true;
            QuitarMision();
            yield return Frases(BosqueGuion.FredApertura, BosqueGuion.OrigenPuerta, BosqueGuion.FredAperturaRecuerdo, BosqueGuion.FredRecuerdo);
            hablado = true;

            while (decisionFred == DecisionFred.Pendiente)
            {
                opciones.Clear();
                if (!preguntoDeDonde) opciones.Add(BosqueGuion.OpDeDonde);
                if (observoPista && !preguntoPista) opciones.Add(BosqueGuion.OpLaPista);       // solo si reportó a la figura con la tablet
                opciones.Add(BosqueGuion.OpAbrir); opciones.Add(BosqueGuion.OpManta); opciones.Add(BosqueGuion.OpNoAbrir);
                yield return Elegir();
                switch (opcionElegida)
                {
                    case BosqueGuion.OpDeDonde:
                        preguntoDeDonde = true;
                        yield return Frases(BosqueGuion.FredDeDonde, BosqueGuion.OrigenPuerta);
                        break;
                    case BosqueGuion.OpLaPista:
                        preguntoPista = true;
                        yield return Frases(BosqueGuion.FredLaPista, BosqueGuion.OrigenPuerta);
                        Decir(BosqueGuion.FredLaPistaPiensa, 3.6f);
                        yield return EsperaSaltable(2.6f);
                        break;
                    case BosqueGuion.OpAbrir: decisionFred = DecisionFred.Acogido; break;
                    case BosqueGuion.OpManta: decisionFred = DecisionFred.Manta; break;
                    default: decisionFred = DecisionFred.Rechazado; break;
                }
            }

            if (decisionFred == DecisionFred.Acogido) yield return FredEntra();
            else if (decisionFred == DecisionFred.Manta) yield return FredRecibeLaManta();
            else yield return FredNoEntra();
        }

        /// <summary>Gira la vista de Daniel hacia un punto, sin saltos.</summary>
        IEnumerator MirarHacia(System.Func<Vector3> donde, float segundos)
        {
            if (walker == null || walker.head == null) yield break;
            Vector3 desde = walker.head.forward;
            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.1f, segundos))
            {
                Vector3 hacia = donde() - walker.head.position;
                if (hacia.sqrMagnitude < 0.01f) yield break;
                Vector3 d = Vector3.Slerp(desde, hacia.normalized, Mathf.SmoothStep(0f, 1f, t));
                walker.LookAtPoint(walker.head.position + d * 5f);
                yield return null;
            }
        }

        Vector3 CaraDeFred() { return fred != null ? fred.transform.position + Vector3.up * 1.58f : posPuerta + Vector3.up * 0.4f; }

        void AbrirPuertaCasa()   // sin yield
        {
            if (puertaCasa == null) return;
            puertaCasa.bloqueada = false;
            puertaCasa.Abrir();
        }

        void MeterAFred()   // sin yield
        {
            if (puertaCasa != null) { puertaCasa.Poner(false); puertaCasa.bloqueada = true; }
            if (fred == null) return;
            fred.PonerDentro();
            // Que Daniel no quede encima de él: si está a menos de un paso, se le deja junto a la puerta.
            if (fred.dentro != null && walker != null && casa != null)
            {
                Vector3 d = transform.position - fred.dentro.position; d.y = 0f;
                if (d.magnitude < 0.9f) walker.Teleport(casa.TransformPoint(new Vector3(1.05f, 0.15f, -0.3f)));
            }
        }

        /// <summary>Espera a que Fred deje de verse, como mucho «tope» segundos.</summary>
        IEnumerator HastaQueSeVaya(float tope)
        {
            for (float t = 0f; t < tope && fred != null && fred.estado != FredLlegada.Estado.Oculto; t += Time.deltaTime)
            {
                tConversa = Time.time;
                yield return null;
            }
        }

        /// <summary>Dos golpes más en la hoja. Sin Fred en la escena (sin reconstruir), suenan igual.</summary>
        IEnumerator DosGolpesMas()
        {
            bool llama = false;
            Seguro(() => llama = fred != null && fred.LlamarOtraVez());
            if (llama) yield break;
            sonido.SonarEn(BosqueSonido.Efecto.GolpePuerta, posPuerta, 1f, 40f);
            yield return Espera(0.45f);
            sonido.SonarEn(BosqueSonido.Efecto.GolpePuerta, posPuerta, 1f, 40f);
        }

        /// <summary>
        /// Decisión A, abrir. Fred da unos pasos atrás (la hoja abre hacia fuera y él está delante), la puerta se abre y se
        /// le ve; tras un fundido corto está dentro, de pie junto a la estufa, con la puerta otra vez cerrada.
        /// </summary>
        IEnumerator FredEntra()
        {
            yield return Frases(new[] { BosqueGuion.FredAbrirFuera[0] }, BosqueGuion.OrigenPuerta);
            for (float t = 0f; t < 4f && fred != null && fred.estado == FredLlegada.Estado.Llamando; t += Time.deltaTime) yield return null;
            tConversa = Time.time;
            sonido.SonarEn(BosqueSonido.Efecto.Cerrojo, posPuerta, 0.5f, 12f);
            Seguro(() => { if (fred != null) fred.Apartarse(0.95f); });
            yield return Espera(1.7f);
            Seguro(AbrirPuertaCasa);
            yield return Espera(0.9f);
            yield return MirarHacia(CaraDeFred, 0.8f);
            yield return Frases(new[] { BosqueGuion.FredAbrirFuera[1] }, null);

            yield return Fundido(0f, 1f, 0.5f);
            tConversa = Time.time;
            Seguro(MeterAFred);
            sonido.SonarEn(BosqueSonido.Efecto.PuertaCerrar, posPuerta, 0.6f, 22f);
            yield return Espera(0.9f);
            Seguro(() => { if (walker != null) walker.LookAtPoint(CaraDeFred()); });
            yield return Fundido(1f, 0f, 0.7f);

            yield return Frases(BosqueGuion.FredAbrirDentro, null, BosqueGuion.FredAbrirMapa, BosqueGuion.FredMiraElMapa);
            mapaAtajo = true;
            sonido.Sonar(BosqueSonido.Efecto.Papel, 0.5f);
            ui.Pista(BosqueGuion.FredAtajoPista, 6f);
            yield return CierreDeLaPuerta();
        }

        /// <summary>
        /// Decisión B, la manta sin abrir. No hay modelo de manta ni por dónde pasarla con la hoja cerrada: va por la
        /// ventana, con un fundido corto y su sonido. Después Fred tarda en irse y se le oye alejarse.
        /// </summary>
        IEnumerator FredRecibeLaManta()
        {
            yield return Frases(BosqueGuion.FredMantaAntes, BosqueGuion.OrigenPuerta);
            yield return Fundido(0f, 1f, 0.5f);
            tConversa = Time.time;
            sonido.SonarEn(BosqueSonido.Efecto.PuertaAbrir, posPuerta, 0.5f, 14f);      // el pestillo de la ventana
            yield return Espera(1.4f);
            sonido.SonarEn(BosqueSonido.Efecto.PuertaCerrar, posPuerta, 0.45f, 14f);
            yield return Espera(0.6f);
            yield return Fundido(1f, 0f, 0.6f);
            yield return Frases(BosqueGuion.FredMantaDespues, BosqueGuion.OrigenPuerta);
            yield return Espera(4.5f);                                                  // tarda en irse
            tConversa = Time.time;
            Seguro(() => { if (fred != null) fred.Marcharse(); });
            Decir(BosqueGuion.FredMantaPiensa, 5.5f);
            yield return HastaQueSeVaya(16f);
            yield return CierreDeLaPuerta();
        }

        /// <summary>
        /// Decisión C, no abrir. Fred vuelve a llamar una vez. Daniel ya puede andar: mientras prueba la radio (o pasado un
        /// rato), Fred se marcha; al volver, el porche está vacío.
        /// </summary>
        IEnumerator FredNoEntra()
        {
            yield return Frases(BosqueGuion.FredNoAbrir, BosqueGuion.OrigenPuerta);
            conversando = false;
            if (walker != null) walker.sinMover = false;
            yield return Espera(3.5f);
            yield return DosGolpesMas();
            yield return Espera(3.2f);
            Decir(BosqueGuion.FredOtraVez, 5f);
            Mision(BosqueGuion.MRadio);

            float t0 = Time.time; bool yendose = false;
            while (Time.time - t0 < 45f)
            {
                bool lejos = Vector3.Distance(transform.position, posPuerta) > 2.6f;
                if (!yendose && (lejos || radioProbada || Time.time - t0 > 14f))
                {
                    yendose = true;
                    Seguro(() => { if (fred != null) fred.Marcharse(); });
                }
                bool ido = fred == null || fred.estado == FredLlegada.Estado.Oculto;
                if (yendose && ido && (radioProbada || Time.time - t0 > 28f)) break;
                yield return null;
            }
            yield return Espera(2f);
            Decir(BosqueGuion.FredPorcheVacio, 5f);
            yield return CierreDeLaPuerta();
        }

        /// <summary>Daniel no ha ido a la puerta: a los 40 s Fred vuelve a dar dos golpes.</summary>
        IEnumerator FredInsiste()
        {
            yield return DosGolpesMas();
            yield return Espera(3f);
            if (!conversando && !finalizando && decisionFred == DecisionFred.Pendiente) Decir(BosqueGuion.FredSinContestar1, 4f);
        }

        /// <summary>Y a los 80 s se marcha: cuenta como no abrir, sin haber sabido quién era.</summary>
        IEnumerator FredSeVaSinRespuesta()
        {
            if (fredSeMarcha || conversando || finalizando) yield break;
            fredSeMarcha = true; sinContestar = true;
            decisionFred = DecisionFred.Rechazado;
            Seguro(() => { if (fred != null) fred.Marcharse(); });
            yield return Espera(2f);
            Decir(BosqueGuion.FredSinContestar2, 4f);
            yield return HastaQueSeVaya(32f);
            yield return Espera(1.5f);
            Decir(BosqueGuion.FredPorcheVacio, 5f);
            yield return CierreDeLaPuerta();
        }

        /// <summary>Lo que Daniel apunta de la puerta, según lo que haya pasado.</summary>
        string DiarioDeLaPuerta()
        {
            if (sinContestar || !hablado) return BosqueGuion.DiarioPuertaSinContestar;
            string t = BosqueGuion.DiarioPuertaInicio;
            if (preguntoDeDonde) t += BosqueGuion.DiarioPuertaDeDonde;
            if (preguntoPista) t += BosqueGuion.DiarioPuertaPista;
            if (decisionFred == DecisionFred.Acogido) t += BosqueGuion.DiarioPuertaAbrir;
            else if (decisionFred == DecisionFred.Manta) t += BosqueGuion.DiarioPuertaManta;
            else t += BosqueGuion.DiarioPuertaNoAbrir;
            return t;
        }

        /// <summary>Tras la decisión: Daniel lo apunta en el diario y la entrega acaba con la tarjeta que le toca.</summary>
        IEnumerator CierreDeLaPuerta()
        {
            conversando = false; eligiendo = false;
            if (walker != null) walker.sinMover = false;
            QuitarMision();
            yield return Espera(2.5f);
            NuevaEntrada(new[] { BosqueGuion.DiarioPuertaFecha, DiarioDeLaPuerta() });
            // Tiempo para leerla: si abre el diario se le espera (hasta cuatro minutos); si no, la entrega acaba sola.
            for (float t = 0f; t < 12f || (ui.Abierto != BosqueInterfaz.Modal.Ninguno && t < 240f); t += Time.deltaTime) yield return null;
            yield return Espera(1.5f);
            StartCoroutine(Final());
        }

        // ------------------------------------------------------------ FINAL

        /// <summary>
        /// Fin de la primera entrega. Con lo de Fred ya decidido, la imagen se va a negro despacio y la tarjeta dice lo
        /// que pasó; sin decidir (solo llega aquí una red por tiempo), el corte seco de antes.
        /// </summary>
        IEnumerator Final(DialogoResultado rama = null)
        {
            if (finalizando) yield break;
            finalizando = true;
            bloqueado = true;
            conversando = false; eligiendo = false;
            ui.QuitarOpciones();
            if (walker != null) walker.sinMover = false;
            if (monitor != null) CerrarMonitor();
            if (ui.Abierto != BosqueInterfaz.Modal.Ninguno) ui.Cerrar();
            string hora = HoraTexto();
            bool decidido = decisionFred != DecisionFred.Pendiente || rama != null;
            if (decidido) yield return Fundido(ui.negro, 1f, 2.2f);
            else
            {
                sonido.Sonar(BosqueSonido.Efecto.Cerrojo, 0.5f);        // la mano en el cerrojo
                yield return Espera(0.4f);
            }

            fase = Fase.Fin;
            ui.negro = 1f;
            // Hilo sonido: aquí sonaba un estampido musical (Susto2). El corte seco a negro, en silencio, pesa más.
            ui.aviso = null; ui.accesos = false; ui.hora = null;
            ultimaMision = null; ultimoDetalle = null;
            ui.Mision(null, null);
            ui.QuitarSubtitulo();
            sonido.ApagarTodo(1.5f);
            sonido.Escena(BosqueSonido.Momento.Silencio, 2f);
            yield return Espera(2.5f);
            sonido.Musica(BosqueSonido.Pista.Torre, 0.50f, 4f);
            string cuerpo = decisionFred == DecisionFred.Acogido ? BosqueGuion.FinAcogido
                          : decisionFred == DecisionFred.Manta ? BosqueGuion.FinManta
                          : decisionFred == DecisionFred.Rechazado ? BosqueGuion.FinRechazado : BosqueGuion.FinCuerpo;
            ui.Tarjeta(TituloFinal(rama), rama == null ? string.Format(cuerpo, hora) : CuerpoFinal(rama, hora),
                PieSiSigue() ?? PieFinal(rama));
            if (rama != null) SeguirConLosDias(rama.final, DialogoFred);
            else
            {
                string salida = decisionFred == DecisionFred.Acogido ? "abrir"
                              : decisionFred == DecisionFred.Manta ? "manta"
                              : decisionFred == DecisionFred.Rechazado && !sinContestar ? "rechazado" : null;
                SeguirConLosDias(salida, "fred_porche_escena");
            }
        }
    }
}
