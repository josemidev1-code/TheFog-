using System.Collections;
using System.Collections.Generic;
using TheFog.Cabana;
using TheFog.Integracion;
using TheFog.Partida;
using UnityEngine;

namespace TheFog.Entorno
{
    /// <summary>
    /// Hilo cabaña: el día en la cabaña (guion maestro, DIAS.md). Cada día empieza aquí; por la mañana Daniel puede hacer
    /// cosas antes de salir y, para ir al pueblo, sube a la furgoneta. Es parte de BosqueJuego (clase parcial), como
    /// EngancheFred.cs y EnganchePartida.cs, para tocar lo mínimo de los archivos compartidos.
    ///
    /// · Mañana: al empezar sale el informativo (tele_dia). Lo demás tiene su sitio: la puerta (manana_puerta: lo que hay en
    ///   el porche), el generador (tarea_generador) y la estufa (tarea_estufa). Se abren con E sobre el objeto; el porche
    ///   salta también al salir de casa, y el bidón, si no se ha mirado, al ir a subir a la furgoneta.
    /// · La mañana no se acaba sola: el paso de fase «día» del motor se retiene hasta que Daniel sube a la furgoneta
    ///   (E dos veces: subir y arrancar). Entonces ViajeFurgoneta pone la pantalla en negro y carga Valdara.
    /// · Vuelta: la escena del bosque arranca de nuevo; ReanudarTrasViaje se salta el prólogo, deja a Daniel junto a la
    ///   furgoneta con la luz de la hora y la tarde empieza cuando entra en la cabaña. De noche está encerrado: la puerta
    ///   es la del hilo de integración. Si llegó con noche_fuera, la bandera se quita al encerrarse.
    /// · Sin la escena de Valdara en la compilación, o con CabanaSinViaje, no se retiene nada: el día sigue en el cuartel
    ///   como antes y solo quedan los eventos de la cabaña.
    ///
    /// Las cartas las elige y las resuelve CartasCabana (núcleo puro); aquí solo se enseñan con la pantalla de cartas del
    /// hilo de integración. Los textos de servicio están en Resources/Cabana/cabana.json.
    /// </summary>
    public partial class BosqueJuego
    {
        /// <summary>true = sin furgoneta: la mañana no espera a nadie (la prueba automática del bosque y quien no tenga Valdara).</summary>
        public static bool CabanaSinViaje;

        CartasCabana cabCartas;
        string cabMomento = "";          // "", "manana" o "tarde": qué parte del día se vive en la cabaña
        bool cabOcupada;                 // una carta o una secuencia del hilo en marcha
        bool cabRetieneDia;              // la fase «día» del motor espera a la furgoneta
        bool cabAutoManana;              // falta lo que sale solo al empezar la mañana
        bool cabEsperaEntrar;            // de vuelta del pueblo: la tarde empieza cuando Daniel entra en la cabaña
        bool cabBajoHoy;
        float tCabConfirma = -1f, tCabEntrar, tCabRotulo;
        Interactuable cabFurgoneta;
        Coroutine cabVigia;
        string cabRotuloClave;           // caché del rótulo: mirar un objeto no evalúa condiciones cada frame
        string cabRotuloTexto;

        // ---- Lo que leen las pruebas
        /// <summary>La mañana está esperando a que Daniel suba a la furgoneta.</summary>
        public bool EsperaFurgoneta { get { return cabRetieneDia; } }
        /// <summary>"manana", "tarde" o vacío.</summary>
        public string MomentoCabana { get { return cabMomento; } }
        public bool CabanaOcupada { get { return cabOcupada; } }

        bool CabanaLista()
        {
            if (cabCartas == null) cabCartas = CargadorCabana.Cartas;
            return cabCartas != null && partidaLista;
        }

        string TCab(string clave) { return cabCartas != null ? cabCartas.datos.T(clave) : clave; }

        bool PuedeBajar()
        {
            return !CabanaSinViaje && cabCartas != null && ViajeFurgoneta.PuedeIr(cabCartas.datos.escenaPueblo);
        }

        // ------------------------------------------------------------ Enganches (los llama el código compartido)

        /// <summary>
        /// Lo llama EnganchePartida.TomarSiguiente con cada paso del motor antes de enseñarlo. true = «ahora no»: el paso
        /// se guarda y se vuelve a preguntar enseguida. Así la mañana espera a la furgoneta y lo del motor no pisa una
        /// carta de la cabaña.
        /// </summary>
        bool CabanaRetiene(PasoDias p)
        {
            if (p == null || !CabanaLista()) return false;
            if (cabOcupada) return true;
            if (cabEsperaEntrar)
            {
                bool dentro = MundoBosque.BienDentroDeCasa(casa, transform.position);
                if (!dentro && Time.time - tCabEntrar < 90f) return true;
                cabEsperaEntrar = false;
                if (ultimaMision == TCab("mision_vuelta_titulo")) QuitarMision();
            }
            bool esFase = p.tipo == TipoPaso.Fase;
            // Lo primero de la mañana, antes de lo que traiga el motor: lo que sale solo (el informativo).
            if (cabAutoManana && cabMomento == "manana" && !(esFase && p.fase == "manana"))
            {
                cabAutoManana = false;
                var l = cabCartas.Automaticos("manana", "inicio");
                if (l.Count > 0) { StartCoroutine(SecuenciaCabana(l, false)); return true; }
            }
            if (!esFase) return false;
            switch (p.fase)
            {
                case "manana":
                    EmpiezaLaManana();
                    return false;
                case "dia":
                    if (cabMomento == "manana" && PuedeBajar())
                    {
                        if (!cabRetieneDia)
                        {
                            cabRetieneDia = true;
                            Mision(new[] { TCab("mision_manana_titulo"), TCab("mision_manana_detalle") });
                        }
                        return true;                 // la mañana no se acaba sola: espera a la furgoneta
                    }
                    cabMomento = "";                 // sin viaje, el día sigue en el cuartel como antes
                    return false;
                case "tarde":
                    cabMomento = "tarde";
                    return false;
                default:
                    // Noche y madrugada: Daniel está encerrado. Si la noche le pilló fuera, ya no lo está.
                    if (p.fase == "noche") cabCartas.QuitarNocheFuera();
                    cabMomento = "";
                    return false;
            }
        }

        /// <summary>Rótulo «[E] …» de un objeto mientras tiene algo pendiente del hilo; null = el suyo de siempre.</summary>
        string RotuloCabana(Interactuable i)
        {
            if (i == null || fase != Fase.Dias || cabCartas == null || cabOcupada) return null;
            string clave = ClaveCabana(i);
            if (clave == null) return null;
            if (clave == "furgoneta")
                return cabRetieneDia ? TCab(Time.time < tCabConfirma ? "rotulo_furgoneta_arrancar" : "rotulo_furgoneta") : null;
            if (cabMomento.Length == 0) return null;
            if (clave != cabRotuloClave || Time.time > tCabRotulo)
            {
                cabRotuloClave = clave;
                tCabRotulo = Time.time + 0.4f;
                var f = cabCartas.DeAncla(clave, cabMomento);
                cabRotuloTexto = f != null && !string.IsNullOrEmpty(f.rotulo) ? TCab(f.rotulo) : null;
            }
            return cabRotuloTexto;
        }

        /// <summary>E sobre un objeto durante los días. true = lo atiende el hilo cabaña y el objeto no hace lo suyo.</summary>
        bool UsarCabana(Interactuable i)
        {
            if (i == null || fase != Fase.Dias || !CabanaLista()) return false;
            if (cabOcupada) return true;
            string clave = ClaveCabana(i);
            if (clave == null) return false;
            if (clave == "furgoneta") return UsarFurgoneta();
            if (cabMomento.Length == 0) return false;
            var f = cabCartas.DeAncla(clave, cabMomento);
            if (f == null) return false;
            cabRotuloClave = null;
            StartCoroutine(SecuenciaCabana(new List<FamiliaCabana> { f }, clave == "puerta"));
            return true;
        }

        /// <summary>Qué objeto de la cabaña es este para el hilo: puerta, tele, generador, estufa, furgoneta. null = ninguno.</summary>
        string ClaveCabana(Interactuable i)
        {
            if (i == cabFurgoneta) return "furgoneta";
            if (i == puertaCasa) return "puerta";
            if (i is GeneradorBosque) return "generador";
            var a = i as Accionable;
            if (a == null) return null;
            if (a.clave == "tele") return "tele";
            if (a.clave == "cabana_estufa") return "estufa";
            if (a.clave == "cabana_furgoneta") return "furgoneta";
            return null;
        }

        // ------------------------------------------------------------ La mañana

        void EmpiezaLaManana()
        {
            cabCartas.EmpezarManana();
            cabMomento = "manana";
            cabAutoManana = true;
            cabRetieneDia = false;
            cabBajoHoy = false;
            cabEsperaEntrar = false;
            tCabConfirma = -1f;
            Seguro(PrepararAnclas);
            if (cabVigia == null) cabVigia = StartCoroutine(VigiaCabana());
        }

        /// <summary>Busca en la escena la furgoneta y la estufa. A lo que no sea usable se le pone un Accionable (sin tocar el modelo).</summary>
        void PrepararAnclas()
        {
            if (cabCartas == null) return;
            foreach (var ancla in cabCartas.datos.anclas)
            {
                if (ancla == null || ancla.nombres == null) continue;
                if (ancla.clave == "furgoneta" && cabFurgoneta == null)
                {
                    foreach (string nombre in ancla.nombres)
                    {
                        var go = GameObject.Find(nombre);
                        if (go == null) continue;
                        cabFurgoneta = go.GetComponent<Interactuable>();
                        if (cabFurgoneta == null) cabFurgoneta = Enganchar(TCab("rotulo_furgoneta"), "cabana_furgoneta", nombre);
                        if (cabFurgoneta != null) break;
                    }
                    if (cabFurgoneta == null) Debug.LogWarning("[Cabaña] No encuentro la furgoneta en la escena: no se podrá bajar al pueblo. Reconstruye el bosque (menú 2).");
                }
                else if (ancla.clave == "estufa" && Accionable_("cabana_estufa") == null)
                {
                    if (Enganchar(TCab("rotulo_estufa"), "cabana_estufa", ancla.nombres.ToArray()) == null)
                        Debug.LogWarning("[Cabaña] No encuentro la estufa en la escena: tarea_estufa no tendrá dónde abrirse.");
                }
            }
        }

        /// <summary>Lo que el hilo vigila sin que el jugador pulse nada, unas veces por segundo.</summary>
        IEnumerator VigiaCabana()
        {
            var espera = new WaitForSeconds(0.3f);
            while (fase == Fase.Dias)
            {
                yield return espera;
                if (cabCartas == null || cabOcupada || bloqueado || pausa != 0 || PantallaDiasAbierta
                    || ui.Abierto != BosqueInterfaz.Modal.Ninguno || monitor != null) continue;
                // El porche: lo que haya se ve al salir de casa, aunque la puerta ya estuviera abierta.
                if (cabMomento == "manana" && !MundoBosque.DentroDeCasa(casa, transform.position))
                {
                    var f = cabCartas.DeAncla("puerta", "manana");
                    if (f != null) StartCoroutine(SecuenciaCabana(new List<FamiliaCabana> { f }, false));
                }
            }
            cabVigia = null;
        }

        // ------------------------------------------------------------ Enseñar los eventos

        IEnumerator SecuenciaCabana(List<FamiliaCabana> lista, bool abrirPuerta)
        {
            cabOcupada = true;
            string momento = cabMomento;
            foreach (var f in lista) yield return EventoCabana(f, momento);
            cabOcupada = false;
            if (abrirPuerta) Seguro(AbrirPuertaCasa);
        }

        /// <summary>Un evento del guion: su variante, su texto, la decisión (o el tiempo agotado), el resultado y lo que venga detrás.</summary>
        IEnumerator EventoCabana(FamiliaCabana f, string momento)
        {
            var c = cabCartas.Variante(f);
            for (int vueltas = 0; c != null && vueltas < 6; vueltas++)
            {
                string texto = cabCartas.TextoDe(c);
                ResultadoCarta r = null;
                if (f.EsPensamiento(c.id))
                {
                    // No es una decisión: lo piensa Daniel y sigue andando.
                    foreach (string parrafo in texto.Split(new[] { "\n\n" }, System.StringSplitOptions.RemoveEmptyEntries))
                        Decir(parrafo.Trim(), Mathf.Clamp(3f + parrafo.Length * 0.05f, 3.5f, 8f));
                    int primera = 0;
                    for (int i = 0; i < c.opciones.Count; i++) if (cabCartas.Disponible(c, i)) { primera = i; break; }
                    r = cabCartas.Resolver(f, c, primera, momento, true);
                    yield return Espera(0.6f);
                }
                else
                {
                    // La pantalla de cartas es una: se espera a que quede libre.
                    for (float t = 0f; t < 30f && (PantallaDiasAbierta || ui.Abierto != BosqueInterfaz.Modal.Ninguno || monitor != null); t += Time.deltaTime) yield return null;
                    var textos = new List<string>();
                    var libres = new List<bool>();
                    for (int i = 0; i < c.opciones.Count; i++) { textos.Add(c.opciones[i].texto); libres.Add(cabCartas.Disponible(c, i)); }
                    string origen = !string.IsNullOrEmpty(f.origen) ? f.origen : (datosInt.TieneTexto("origen_" + c.tipo) ? datosInt.T("origen_" + c.tipo) : null);
                    pantalla.PapelDeCarta(c.id, c.papel);     // Hilo interfaz: el papel según el origen de la carta
                    pantalla.MostrarCarta(origen, c.titulo, texto, textos, libres, TCab("pie_opciones"), c.alucinacion, c.imagen);     // Hilo diálogos 2: imagen de la carta
                    if (c.presionSegundos > 0f) pantalla.Tiempo(1f);
                    Seguro(() => SonidoEventoCabana(f));
                    float t0 = Time.time;
                    int elegido = -1;
                    bool forzar = false;
                    while (elegido < 0)
                    {
                        if (!pantalla.Abierta) yield break;                 // alguien cerró la pantalla: el evento queda pendiente
                        int i = pantalla.TomarEleccion();
                        if (i >= 0 && i < c.opciones.Count) elegido = i;
                        else if (c.presionSegundos > 0f)
                        {
                            float queda = 1f - (Time.time - t0) / c.presionSegundos;
                            pantalla.Tiempo(Mathf.Clamp01(queda));
                            if (queda <= 0f) { elegido = Mathf.Clamp(c.opcionPorDefecto, 0, c.opciones.Count - 1); forzar = true; }   // no elegir también es elegir
                        }
                        if (elegido < 0) yield return null;
                    }
                    r = cabCartas.Resolver(f, c, elegido, momento, forzar);
                    sonido.Sonar(BosqueSonido.Efecto.Papel, 0.4f);
                    if (r != null && !string.IsNullOrEmpty(r.texto))
                    {
                        pantalla.MostrarResultado(r.texto, TCab("pie_seguir"));
                        while (pantalla.Abierta && !pantalla.TomarSeguir()) yield return null;
                    }
                    if (r == null || r.continuacion == null) pantalla.Cerrar();
                }
                if (r == null) yield break;
                Seguro(() => arranque.GuardarPartida());
                foreach (string frase in r.frases) Decir(frase, 5.5f);
                if (r.continuacion != null) { c = r.continuacion; continue; }
                if (r.familiaSiguiente != null) { f = r.familiaSiguiente; c = cabCartas.Variante(f); continue; }
                yield break;
            }
        }

        void SonidoEventoCabana(FamiliaCabana f)
        {
            switch (f.sonido)
            {
                case "sintonia":
                    // La tele del cuartel: la sintonía del informativo y su luz, lo que dure la hoja.
                    sonido.SonarEn(BosqueSonido.Efecto.Sintonia, posTele, 0.7f, 12f);
                    break;
                case "puerta":
                    sonido.SonarEn(BosqueSonido.Efecto.Interruptor, posPuerta, 0.4f, 8f);       // la mano en el pestillo
                    break;
                default:
                    sonido.Sonar(BosqueSonido.Efecto.Papel, 0.35f);
                    break;
            }
        }

        // ------------------------------------------------------------ La furgoneta

        bool UsarFurgoneta()
        {
            if (!cabRetieneDia)
            {
                // Fuera de la mañana no se baja: de tarde ya ha vuelto (o no fue) y de noche está encerrado.
                Decir(TCab(cabBajoHoy ? "furgo_hoy_no" : (cabMomento == "manana" ? "furgo_aun_no" : "furgo_no_es_hora")), 3.5f);
                return true;
            }
            // Lo que no se haya mirado y toca cada mañana (el bidón) sale ahora, antes de irse.
            var pendientes = cabCartas.Automaticos("manana", "salida");
            var porche = cabCartas.DeAncla("puerta", "manana");
            if (porche != null) pendientes.Insert(0, porche);
            if (pendientes.Count > 0) { StartCoroutine(SecuenciaCabana(pendientes, false)); return true; }
            if (Time.time > tCabConfirma)
            {
                // Primera vez: se sube. Arrancar es otra pulsación, para que nadie se vaya sin querer.
                tCabConfirma = Time.time + Mathf.Max(2f, cabCartas.datos.confirmarSegundos);
                sonido.SonarEn(BosqueSonido.Efecto.Interruptor, transform.position, 0.5f, 6f);
                Decir(TCab("furgo_confirmar"), 4f);
                return true;
            }
            StartCoroutine(BajarAlPueblo());
            return true;
        }

        IEnumerator BajarAlPueblo()
        {
            cabOcupada = true;
            bloqueado = true;
            tCabConfirma = -1f;
            QuitarMision();
            if (monitor != null) CerrarMonitor();
            if (ui.Abierto != BosqueInterfaz.Modal.Ninguno) ui.Cerrar();
            Seguro(GuardarMemoriaCabana);
            Seguro(() => arranque.GuardarPartida());
            bool sale = false;
            Seguro(() => sale = ViajeFurgoneta.Empezar(cabCartas.datos.escenaPueblo, "ida", EstanciaValdara.AlLlegar));
            if (!sale)
            {
                // No hay pueblo que cargar: el día sigue aquí, como antes de que existiera la furgoneta.
                Debug.LogWarning("[Cabaña] No se pudo empezar el viaje: el día sigue en el cuartel.");
                cabRetieneDia = false;
                cabMomento = "";
                cabOcupada = false;
                bloqueado = false;
                yield break;
            }
            // Desde aquí manda ViajeFurgoneta: lo demás calla solo y esta escena se descarga al llegar.
            sonido.Musica(BosqueSonido.Pista.Ninguna, 0f, 0.8f);
            yield return Espera(60f);
            // Si en un minuto no se ha cambiado de escena, algo ha fallado: se devuelve el control.
            if (!ViajeFurgoneta.EnCurso) { cabOcupada = false; bloqueado = false; }
        }

        // ------------------------------------------------------------ Memoria entre escenas

        /// <summary>Lo que el bosque tiene que recordar mientras Daniel está en el pueblo (la escena se descarga).</summary>
        static class MemoriaCabana
        {
            public static bool activa;
            public static readonly List<EntradaDiario> diario = new List<EntradaDiario>();
            public static readonly List<bool> vista = new List<bool>();
            public static readonly List<string> inventario = new List<string>();
            public static readonly List<AvisoTablet> avisos = new List<AvisoTablet>();
            public static float pilas;
            public static bool observoPista, caminoComprobado;
            public static DecisionFred decisionFred;
        }

        void GuardarMemoriaCabana()
        {
            MemoriaCabana.diario.Clear(); MemoriaCabana.diario.AddRange(diario);
            MemoriaCabana.vista.Clear(); MemoriaCabana.vista.AddRange(vista);
            MemoriaCabana.inventario.Clear(); MemoriaCabana.inventario.AddRange(inventario);
            MemoriaCabana.avisos.Clear(); MemoriaCabana.avisos.AddRange(avisos);
            MemoriaCabana.pilas = pilas;
            MemoriaCabana.observoPista = observoPista;
            MemoriaCabana.caminoComprobado = caminoComprobado;
            MemoriaCabana.decisionFred = decisionFred;
            MemoriaCabana.activa = true;
        }

        void RestaurarMemoriaCabana()
        {
            diario.Clear(); diario.AddRange(MemoriaCabana.diario);
            vista.Clear(); vista.AddRange(MemoriaCabana.vista);
            while (vista.Count < diario.Count) vista.Add(true);
            inventario.Clear();
            foreach (string s in MemoriaCabana.inventario) inventario.Add(s);
            avisos.Clear(); avisos.AddRange(MemoriaCabana.avisos);
            pilas = MemoriaCabana.pilas;
            observoPista = MemoriaCabana.observoPista;
            caminoComprobado = MemoriaCabana.caminoComprobado;
            decisionFred = MemoriaCabana.decisionFred;
        }

        // ------------------------------------------------------------ La vuelta

        /// <summary>
        /// Lo llama Start tras preparar el motor. Si la escena arranca porque Daniel vuelve del pueblo en la furgoneta, se
        /// salta el prólogo (ya pasó, en esta misma partida) y devuelve true. En cualquier otro caso devuelve false.
        /// </summary>
        bool ReanudarTrasViaje()
        {
            Seguro(PrepararObjetosCabana);
            if (!ViajeFurgoneta.EnCurso || !MemoriaCabana.activa || !partidaLista) return false;
            if (!CabanaLista() || ViajeFurgoneta.Destino != cabCartas.datos.escenaCabana) return false;
            if (ArranquePartida.Motor == null || !ArranquePartida.Motor.Empezada) return false;
            StartCoroutine(VueltaAlCuartel());
            return true;
        }

        IEnumerator VueltaAlCuartel()
        {
            // 1. El prólogo ya pasó: todo lo que deja hecho, hecho.
            bloqueado = true;
            fase = Fase.Dias;
            finalizando = true; diasEmpezados = true;
            diarioAbierto = true; leidoTodo = true; puedeDormir = true; noticiaAcabada = true; durmiendo = false;
            comprobado = true; concluyendo = true; salio = true; arrancando = true; lucesHechas = true; sonando = true;
            cabina = true; llamando = true; llamadaHecha = true;
            sabeExplosion = true; pasandoAVuelta = true; fredLanzado = true; fredLlamo = true;
            tAyuda = 0f;
            Seguro(RestaurarMemoriaCabana);
            Seguro(() => { if (fred != null) fred.gameObject.SetActive(false); });
            Seguro(() => { if (figuraSendero != null) figuraSendero.SetActive(false); });
            Seguro(() =>
            {
                // Lo que Daniel ya cogió no vuelve a estar en su sitio; el bidón se gastó en el generador.
                foreach (var r in recogibles)
                    if (r != null && (r.clave == "garrafa" || inventario.Contains(r.clave))) UnityEngine.Object.Destroy(r.gameObject);
                if (generadorB != null) generadorB.enMarcha = true;
            });
            teleNieve = true;
            ui.teleCabecera = null;
            ui.negro = 0f;                          // el negro lo pone el viaje, por encima de todo
            Seguro(() => { flujo = new FlujoDias(ArranquePartida.Motor, datosInt.diaFinDemo); });
            if (flujo == null) { Debug.LogWarning("[Cabaña] No se pudo retomar la partida por días tras el viaje."); bloqueado = false; yield break; }

            // 2. Daniel, junto a la furgoneta, mirando al porche. La luz y el sonido, los de la hora.
            cabMomento = flujo.Estado.fase == "tarde" ? "tarde" : "";
            cabBajoHoy = true; cabRetieneDia = false; cabAutoManana = false; cabOcupada = false;
            Seguro(PrepararAnclas);
            Seguro(ColocarJuntoALaFurgoneta);
            bool deNoche = cabCartas.NocheFuera;
            var amb = datosInt.Fase(deNoche ? "noche" : flujo.Estado.fase);
            horaFase = amb != null && !string.IsNullOrEmpty(amb.hora) ? amb.hora : "17:25";
            tFaseDias = Time.time;
            Seguro(() => Corriente(!flujo.Estado.Bandera("torre_sin_corriente"), false));
            Seguro(() => { if (hayCorriente) TodasLasLuces(true); });
            Seguro(() => AmbientarDias(amb));
            if (puertaCasa != null) puertaCasa.bloqueada = false;

            // 3. Cuando acaba el viaje (el freno, la puerta), Daniel queda libre. La tarde empieza al entrar en la cabaña.
            for (float t = 0f; t < 80f && ViajeFurgoneta.EnCurso; t += Time.unscaledDeltaTime) yield return null;
            ultimaMision = null; ultimoDetalle = null;
            estadoDias = EstadoDias.Pausa;
            ultimoTipo = TipoPaso.Fase;
            tSiguienteDias = Time.time + 1f;
            cabEsperaEntrar = true;
            tCabEntrar = Time.time;
            bloqueado = false;
            Mision(new[] { TCab("mision_vuelta_titulo"), TCab("mision_vuelta_detalle") });
            if (deNoche) Decir(TCab("vuelta_de_noche"), 5f);
            if (cabVigia == null) cabVigia = StartCoroutine(VigiaCabana());
        }

        /// <summary>
        /// Los objetos de la cabaña que son del hilo y no dependen del día (las cosas de Daniel). Se llama al arrancar la
        /// escena, también a la vuelta del pueblo. De momento no hay ninguno: los añaden los pasos de las cartas de Sofía y
        /// del pasado de Daniel (EscritorioCabana.cs).
        /// </summary>
        void PrepararObjetosCabana()
        {
            PrepararEscritorio();
        }

        partial void PrepararEscritorio();

        void ColocarJuntoALaFurgoneta()
        {
            if (walker == null) return;
            Vector3 furgo = cabFurgoneta != null ? cabFurgoneta.transform.position
                          : new Vector3(MundoBosque.Furgoneta.x, MundoBosque.Altura(MundoBosque.Furgoneta), MundoBosque.Furgoneta.y);
            float separa = 2.6f;
            Bounds b;
            if (cabFurgoneta != null && Limites(cabFurgoneta.transform, out b))
            {
                furgo = b.center;
                separa = Mathf.Max(b.extents.x, b.extents.z) + 1.0f;
            }
            Vector3 hacia = posPuerta - furgo; hacia.y = 0f;
            if (hacia.sqrMagnitude < 0.01f) hacia = Vector3.forward;
            Vector3 sitio = furgo + hacia.normalized * separa;
            sitio.y = MundoBosque.Altura(new Vector2(sitio.x, sitio.z)) + 0.15f;
            walker.Teleport(sitio);
            walker.LookAtPoint(posPuerta);
        }
    }
}
