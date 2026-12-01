using System.Collections;
using TheFog.Integracion;
using TheFog.Menu;
using TheFog.Partida;
using UnityEngine;

namespace TheFog.Entorno
{
    /// <summary>
    /// Hilo menú: el bosque guarda y continúa una partida. Es parte de BosqueJuego (clase parcial), como EnganchePartida.cs
    /// y EngancheCabana.cs, para tocar lo mínimo de BosqueJuego*.cs (una línea en Start).
    ///
    /// · RellenarGuardado: lo que el guardado completo necesita del bosque (sitio y mirada de Daniel, hora del reloj, momento
    ///   del día en la cabaña y la memoria: diario, inventario, tablet, Fred). Lo llama GestorGuardado tras cada guardado.
    /// · ReanudarGuardado: si se viene de «Continuar» (o de una muerte), salta el prólogo como la vuelta de la furgoneta,
    ///   carga el guardado en el motor (la misma carta o el mismo visitante quedan esperando), pone luz, niebla, corriente y
    ///   sonido de la hora, deja a Daniel donde estaba y enseña la tarjeta del día. Si no, aplica la semilla de la partida
    ///   nueva pedida en el menú.
    /// </summary>
    public partial class BosqueJuego
    {
        bool reanudado;

        /// <summary>Se ha continuado una partida guardada en esta escena (para las pruebas).</summary>
        public bool Reanudado { get { return reanudado; } }

        // ------------------------------------------------------------ Guardar

        public void RellenarGuardado(GuardadoCompleto g)
        {
            if (g == null) return;
            g.momentoCabana = cabMomento ?? "";
            g.esperaFurgoneta = cabRetieneDia;
            g.bajoHoy = cabBajoHoy;
            g.autoManana = cabAutoManana;
            g.esperaEntrar = cabEsperaEntrar;
            g.hora = fase == Fase.Dias ? HoraDias() : "";
            Vector3 f = cam != null ? cam.transform.forward : transform.forward;
            GestorGuardado.Posicion(g, transform.position, f);
            var m = g.bosque;
            m.activa = true;
            m.diario.Clear();
            for (int i = 0; i < diario.Count; i++)
                m.diario.Add(new EntradaGuardada { fecha = diario[i].fecha ?? "", texto = diario[i].texto ?? "", vista = i < vista.Count && vista[i] });
            m.inventario.Clear();
            foreach (string s in inventario) m.inventario.Add(s);
            m.avisos.Clear();
            foreach (var a in avisos) m.avisos.Add(new AvisoGuardado { hora = a.hora ?? "", texto = a.texto ?? "", alerta = a.alerta });
            m.pilas = pilas;
            m.observoPista = observoPista;
            m.caminoComprobado = caminoComprobado;
            m.decisionFred = decisionFred.ToString();
        }

        /// <summary>Desde Valdara: lo que el bosque dejó en memoria al subir a la furgoneta.</summary>
        public static void MemoriaParaGuardar(MemoriaBosqueGuardada m)
        {
            if (m == null) return;
            m.activa = MemoriaCabana.activa;
            m.diario.Clear();
            for (int i = 0; i < MemoriaCabana.diario.Count; i++)
                m.diario.Add(new EntradaGuardada { fecha = MemoriaCabana.diario[i].fecha ?? "", texto = MemoriaCabana.diario[i].texto ?? "", vista = i >= MemoriaCabana.vista.Count || MemoriaCabana.vista[i] });
            m.inventario.Clear();
            m.inventario.AddRange(MemoriaCabana.inventario);
            m.avisos.Clear();
            foreach (var a in MemoriaCabana.avisos) m.avisos.Add(new AvisoGuardado { hora = a.hora ?? "", texto = a.texto ?? "", alerta = a.alerta });
            m.pilas = MemoriaCabana.pilas;
            m.observoPista = MemoriaCabana.observoPista;
            m.caminoComprobado = MemoriaCabana.caminoComprobado;
            m.decisionFred = MemoriaCabana.decisionFred.ToString();
        }

        /// <summary>Al continuar en Valdara: el bosque queda en memoria como si Daniel hubiera bajado en la furgoneta.</summary>
        public static void PrepararMemoriaDesde(MemoriaBosqueGuardada m)
        {
            if (m == null) return;
            MemoriaCabana.diario.Clear(); MemoriaCabana.vista.Clear();
            foreach (var e in m.diario) { MemoriaCabana.diario.Add(new EntradaDiario(e.fecha, e.texto)); MemoriaCabana.vista.Add(e.vista); }
            MemoriaCabana.inventario.Clear(); MemoriaCabana.inventario.AddRange(m.inventario);
            MemoriaCabana.avisos.Clear();
            foreach (var a in m.avisos) MemoriaCabana.avisos.Add(new AvisoTablet(a.hora, a.texto, a.alerta));
            MemoriaCabana.pilas = m.pilas;
            MemoriaCabana.observoPista = m.observoPista;
            MemoriaCabana.caminoComprobado = m.caminoComprobado;
            DecisionFred d;
            MemoriaCabana.decisionFred = System.Enum.TryParse(m.decisionFred, out d) ? d : DecisionFred.Pendiente;
            MemoriaCabana.activa = true;
        }

        // ------------------------------------------------------------ Continuar

        /// <summary>
        /// Lo llama Start tras preparar el motor y la vuelta de la furgoneta. reanudado = true: se continúa una partida
        /// guardada (el prólogo no se juega). false: partida nueva; si el menú pidió una semilla, el motor se rehace con ella.
        /// </summary>
        partial void ReanudarGuardado(ref bool reanudado)
        {
            reanudado = ReanudarDesdeMenu();
        }

        bool ReanudarDesdeMenu()
        {
            var g = GestorGuardado.TomarPendiente(GestorGuardado.EscenaBosque);
            if (g == null)
            {
                int s = GestorGuardado.TomarSemillaPedida();
                if (s != 0 && partidaLista && arranque != null) Seguro(() => arranque.NuevaPartida(s, false));
                return false;
            }
            if (!partidaLista || arranque == null || ArranquePartida.Motor == null)
            {
                Debug.LogWarning("[Menú] No hay motor de partida en el bosque: no se puede continuar. Empieza el prólogo.");
                return false;
            }
            string error = null;
            bool ok = false;
            Seguro(() => ok = LogicaGuardado.CargarEnMotor(ArranquePartida.Motor, g, out error));
            if (!ok)
            {
                Debug.LogWarning("[Menú] No se pudo cargar la partida guardada: " + error + ". Empieza el prólogo.");
                return false;
            }
            ServicioPartida.Estado = ArranquePartida.Motor.Estado;
            reanudado = true;
            StartCoroutine(VolverAlGuardado(g));
            return true;
        }

        IEnumerator VolverAlGuardado(GuardadoCompleto g)
        {
            var motor = ArranquePartida.Motor;
            // 1. El prólogo ya pasó: todo lo que deja hecho, hecho (lo mismo que la vuelta de la furgoneta, EngancheCabana).
            bloqueado = true;
            ui.negro = 1f;
            fase = Fase.Dias;
            finalizando = true; diasEmpezados = true;
            diarioAbierto = true; leidoTodo = true; puedeDormir = true; noticiaAcabada = true; durmiendo = false;
            comprobado = true; concluyendo = true; salio = true; arrancando = true; lucesHechas = true; sonando = true;
            cabina = true; llamando = true; llamadaHecha = true;
            sabeExplosion = true; pasandoAVuelta = true; fredLanzado = true; fredLlamo = true;
            tAyuda = 0f;
            Seguro(() => { PrepararMemoriaDesde(g.bosque); if (g.bosque.activa) RestaurarMemoriaCabana(); MemoriaCabana.activa = false; });
            Seguro(() => { if (fred != null) fred.gameObject.SetActive(false); });
            Seguro(() => { if (figuraSendero != null) figuraSendero.SetActive(false); });
            Seguro(() =>
            {
                foreach (var r in recogibles)
                    if (r != null && (r.clave == "garrafa" || inventario.Contains(r.clave))) UnityEngine.Object.Destroy(r.gameObject);
                if (generadorB != null) generadorB.enMarcha = true;
            });
            teleNieve = true;
            ui.teleCabecera = null;
            Seguro(() => { flujo = new FlujoDias(motor, datosInt.diaFinDemo); });
            if (flujo == null) { Debug.LogWarning("[Menú] No se pudo retomar la partida por días."); ui.negro = 0f; bloqueado = false; yield break; }
            var e = flujo.Estado;

            // 2. El día en la cabaña, como estaba.
            if (CabanaLista())
            {
                cabMomento = g.momentoCabana ?? "";
                cabRetieneDia = g.esperaFurgoneta;
                cabBajoHoy = g.bajoHoy;
                cabAutoManana = g.autoManana;
                cabEsperaEntrar = g.esperaEntrar;
                tCabEntrar = Time.time;
                cabOcupada = false;
                tCabConfirma = -1f;
                Seguro(PrepararAnclas);
                // La mañana espera a la furgoneta: el paso de fase «día» sigue retenido hasta que suba.
                if (cabRetieneDia && e.fase == "dia") pasoRetenido = new PasoDias { tipo = TipoPaso.Fase, dia = e.dia, fase = "dia" };
            }

            // 3. Luz, niebla, corriente, sonido y sitio.
            string faseLuz = cabCartas != null && cabCartas.NocheFuera ? "noche" : e.fase;
            var amb = datosInt.Fase(faseLuz);
            horaFase = !string.IsNullOrEmpty(g.hora) ? g.hora : (amb != null && !string.IsNullOrEmpty(amb.hora) ? amb.hora : "08:00");
            tFaseDias = Time.time;
            Seguro(() => Corriente(!e.Bandera("torre_sin_corriente"), false));
            Seguro(() => { if (hayCorriente) TodasLasLuces(true); });
            Seguro(() => AmbientarDias(amb));
            Seguro(() =>
            {
                if (g.hayPosicion && walker != null)
                {
                    Vector3 p = GestorGuardado.Sitio(g);
                    walker.Teleport(p);
                    walker.LookAtPoint(p + GestorGuardado.Mirada(g) * 5f);
                    bool dentro = casa != null && MundoBosque.DentroDeCasa(casa, p);
                    if (puertaCasa != null) { if (amb != null && amb.puertaCerrada && dentro) CerrarPorDentro(); else puertaCasa.bloqueada = false; }
                }
                else ColocarParaFase(amb);
            });

            // 4. La tarjeta del día y la vuelta de la imagen.
            ui.Tarjeta(flujo.TituloDia(e.dia, e.fase), flujo.TituloFase(e.fase) + " · " + horaFase, null);
            yield return Espera(2.6f);
            ui.QuitarTarjeta();
            yield return Espera(0.4f);
            yield return Fundido(1f, 0f, 1.5f);

            ultimaMision = null; ultimoDetalle = null;
            ultimoTipo = TipoPaso.Fase;
            bloqueado = false;
            if (CabanaLista())
            {
                if (cabRetieneDia) Mision(new[] { TCab("mision_manana_titulo"), TCab("mision_manana_detalle") });
                else if (cabEsperaEntrar) Mision(new[] { TCab("mision_vuelta_titulo"), TCab("mision_vuelta_detalle") });
                if (cabVigia == null) cabVigia = StartCoroutine(VigiaCabana());
            }
            // La demo ya había acabado: otra vez el final (con la tarjeta del cierre).
            if (motor.Terminada || e.dia > datosInt.diaFinDemo)
            {
                pasoDias = new PasoDias { tipo = motor.Terminada ? TipoPaso.FinPartida : TipoPaso.FinDemo, dia = Mathf.Min(e.dia, datosInt.diaFinDemo), fase = "madrugada" };
                estadoDias = EstadoDias.Fin;
                StartCoroutine(FinDias(motor.Terminada));
                yield break;
            }
            estadoDias = EstadoDias.Pausa;
            tSiguienteDias = Time.time + 0.8f;
            Debug.Log("[Menú] Partida continuada en el bosque: " + g.resumen + (motor.CartaActual != null ? " · carta " + motor.CartaActual.id : "")
                      + (motor.VisitanteActual != null ? " · llaman: " + motor.VisitanteActual.datos.id : ""));
        }
    }
}
