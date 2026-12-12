using System;
using System.Collections.Generic;
using System.Text;

namespace TheFog.Partida
{
    /// <summary>
    /// El motor de partida: lleva los 5 días y sus fases (Mañana → Día → Tarde → Noche → Madrugada), pide cartas a la
    /// baraja, pasa los visitantes de la noche y resuelve la madrugada. Núcleo puro: lo usan ArranquePartida en Unity y el
    /// simulador fuera de Unity.
    ///
    /// Uso desde una interfaz:
    ///   motor.Empezar();
    ///   cada vez que la interfaz quede libre:  if (!motor.Esperando) motor.Continuar();
    ///   con una carta en pantalla (CartaActual):          motor.ElegirOpcion(i)
    ///   con un vecino en la puerta (VisitanteActual):     motor.Comprobar(i) / Abrir() / DarManta() / NoAbrir()
    /// Continuar() saca lo siguiente de la fase y, cuando no queda nada, pasa a la fase siguiente.
    /// Orden dentro de una fase: cartas forzadas (cadenas y obligatorias, máx. 2) → visitantes (solo de noche) → cartas por sorteo.
    /// </summary>
    public class MotorPartida
    {
        public const int ForzadasPorFase = 2;

        public readonly CatalogoPartida Catalogo;
        public EstadoPartida Estado { get; private set; }
        public BarajaEventos Baraja { get; private set; }
        public PuertaNoche Puerta { get; private set; }

        public CartaDatos CartaActual { get; private set; }
        /// <summary>Texto de la carta actual con sus matices, fijado al sacarla.</summary>
        public string CartaActualTexto { get; private set; }
        public Visitante VisitanteActual { get; private set; }
        /// <summary>Texto del último resultado (opción elegida, decisión en la puerta, comprobación).</summary>
        public string UltimoTexto { get; private set; }
        /// <summary>Lo que pasó en la última madrugada, en líneas para enseñar.</summary>
        public List<string> InformeMadrugada { get; private set; }
        public bool Terminada { get; private set; }
        /// <summary>Ya se llamó a Empezar() con el estado actual (no volver a llamarlo: repetiría la fase y el azar).</summary>
        public bool Empezada { get; private set; }
        public bool Esperando { get { return CartaActual != null || VisitanteActual != null; } }
        /// <summary>Hilo menú: el motor está repitiendo las acciones de un guardado (al cargar). Lo que pase ahora ya pasó
        /// una vez: quien escuche efectos (p. ej. un alcance de los infectados) no debe tratarlo como nuevo.</summary>
        public bool Repitiendo { get { return repitiendo; } }

        int forzadasHechas, sorteosRestantes;
        List<Visitante> fila = new List<Visitante>();
        readonly HashSet<string> salidasFase = new HashSet<string>();
        PartidaGuardada inicioFase;
        readonly List<string> acciones = new List<string>();
        bool repitiendo;

        public event Action<int, string> FaseEmpezada;
        public event Action<CartaDatos> CartaMostrada;
        public event Action<CartaDatos, OpcionCarta, string> CartaResuelta;
        public event Action<Visitante> VisitanteEnPuerta;
        public event Action<Visitante, string> PuertaResuelta;
        public event Action<List<string>> MadrugadaResuelta;
        public event Action PartidaTerminada;
        /// <summary>Tras cada decisión del jugador (opción, comprobación, puerta). ArranquePartida guarda aquí.</summary>
        public event Action DecisionTomada;

        public MotorPartida(CatalogoPartida catalogo, EstadoPartida estado)
        {
            Catalogo = catalogo;
            InformeMadrugada = new List<string>();
            PonerEstado(estado);
        }

        void PonerEstado(EstadoPartida e)
        {
            Estado = e;
            // Hilo caminos: el libro de memoria en datos (banderas derivadas) y los rasgos de semilla, que se reparten
            // una sola vez por partida (una partida cargada ya los trae en sus banderas).
            e.PonerMemoria(Catalogo.memoria);
            e.RepartirRasgos();
            Baraja = new BarajaEventos(Catalogo, e);
            Puerta = new PuertaNoche(Catalogo, e);
        }

        ReglasPartida R { get { return Estado.reglas; } }

        // ------------------------------------------------------------ Arranque y guardado

        /// <summary>Empieza (o reanuda tras cargar) en la fase que diga el estado.</summary>
        public void Empezar()
        {
            Terminada = false;
            Empezada = true;
            EntrarEnFase();
            if (pendientesDeRepetir != null)
            {
                var l = pendientesDeRepetir;
                pendientesDeRepetir = null;
                Repetir(l);
            }
        }

        List<string> pendientesDeRepetir;
        /// <summary>Coordinador, 4/12/2026: al repetir un guardado, la carta que salió de verdad en ese paso (ver CartaRepetida).</summary>
        string repetirCarta;

        /// <summary>
        /// Al repetir las acciones de un guardado, la carta elegida tiene que ser la que salió en la partida original. Casi
        /// siempre lo es (mismo azar, mismo estado). Deja de serlo si entre el principio de la fase y el sorteo otra capa
        /// cambió el estado sin pasar por el motor (un diálogo, la cabaña): la repetición parte de la foto del principio de la
        /// fase, no conoce ese cambio y puede sortear otra carta. El guardado apunta el id («k:id») y aquí se respeta.
        /// </summary>
        CartaDatos CartaRepetida(CartaDatos elegida)
        {
            if (repetirCarta == null || elegida == null || elegida.id == repetirCarta) return elegida;
            var buena = Catalogo.Carta(repetirCarta);
            if (buena == null) return elegida;
            int i = Estado.cartasVistas.LastIndexOf(elegida.id);
            if (i >= 0) Estado.cartasVistas.RemoveAt(i);
            Estado.cartasVistas.Add(buena.id);
            return buena;
        }

        /// <summary>Repite las acciones guardadas (mismo azar → mismo resultado). Sin avisar de decisiones.</summary>
        void Repetir(List<string> l)
        {
            repitiendo = true;
            try
            {
                foreach (string a in l)
                {
                    if (a == "k") Continuar();
                    else if (a.StartsWith("k:")) { repetirCarta = a.Substring(2); try { Continuar(); } finally { repetirCarta = null; } }
                    else if (a == "t") AgotarTiempo();
                    else if (a == "a") Abrir();
                    else if (a == "m") DarManta();
                    else if (a == "n") NoAbrir();
                    else if (a == "f") AvanzarFase();
                    else if (a.StartsWith("o:")) ElegirOpcion(Num(a));
                    else if (a.StartsWith("s:")) Comprobar(Num(a));
                }
            }
            finally { repitiendo = false; }
        }

        static int Num(string a)
        {
            int n;
            return int.TryParse(a.Substring(2), out n) ? n : -1;
        }

        void Anota(string accion, bool decision)
        {
            acciones.Add(accion);
            if (decision && !repitiendo && DecisionTomada != null) DecisionTomada();
        }

        /// <summary>Foto del inicio de la fase en curso: es lo que se guarda.</summary>
        public PartidaGuardada Guardado()
        {
            var g = (inicioFase ?? PartidaGuardada.Desde(Estado)).Copia();
            g.acciones = new List<string>(acciones);
            return g;
        }

        /// <summary>Sustituye el estado por uno cargado y (si empezar) vuelve a entrar en su fase. false si el guardado no vale.</summary>
        public bool Cargar(PartidaGuardada g, out string error, bool empezar = true)
        {
            error = null;
            if (g == null) { error = "guardado vacío"; return false; }
            var e = g.AEstado(R, out error);
            if (e == null) return false;
            PonerEstado(e);
            CartaActual = null;
            VisitanteActual = null;
            Terminada = false;
            Empezada = false;
            inicioFase = null;
            pendientesDeRepetir = new List<string>(Lista.De(g.acciones));
            if (empezar) Empezar();
            return true;
        }

        /// <summary>
        /// Hilo menú: tras Cargar (foto del inicio de la fase + acciones repetidas, que dejan al motor en el mismo punto de
        /// la fase: carta o visitante en pantalla, sorteos y fila de la noche), sustituye el estado por la foto completa del
        /// momento de guardar. Así vuelve también lo que cambiaron otras capas sin pasar por el motor (diálogos, cabaña,
        /// Valdara: efectos por el contrato y cartas marcadas a mano), que la repetición no conoce. No avisa a nadie ni gasta
        /// azar: el azar sigue desde las tiradas de la foto. false (y no cambia nada) si la foto no vale.
        /// </summary>
        public bool CorregirEstado(PartidaGuardada ahora, out string error)
        {
            error = null;
            if (ahora == null) { error = "foto vacía"; return false; }
            var e = ahora.AEstado(R, out error);
            if (e == null) return false;
            PonerEstado(e);
            // Los visitantes de la noche apuntan a los vecinos del estado nuevo (los mismos, por id).
            foreach (var v in fila)
                if (v != null && v.estado != null) { var n = e.Vecino(v.estado.id); if (n != null) v.estado = n; }
            if (VisitanteActual != null && VisitanteActual.estado != null)
            {
                var n = e.Vecino(VisitanteActual.estado.id);
                if (n != null) VisitanteActual.estado = n;
            }
            return true;
        }

        // ------------------------------------------------------------ Fases

        void EntrarEnFase()
        {
            CartaActual = null;
            CartaActualTexto = null;
            VisitanteActual = null;
            UltimoTexto = null;
            // Coordinador, 4/12/2026: las banderas derivadas se ponen al día al entrar en cada fase. Solo se recalculaban al
            // aplicar un efecto, y las que dependen del día o de la fase (daniel_infectado, daniel_etapa4, fiebre) iban un paso
            // por detrás: una partida cargada, que las trae al día, se separaba de la original.
            Estado.ActualizarDerivadas();
            inicioFase = PartidaGuardada.Desde(Estado);
            acciones.Clear();
            salidasFase.Clear();
            forzadasHechas = 0;
            sorteosRestantes = CartasPorFase(Estado.fase);
            fila = new List<Visitante>();

            switch (Estado.fase)
            {
                case "manana":
                    // Hilo caminos: cada mañana, las paradas de Valdara vuelven a cero y se quita la marca de haber
                    // vuelto de noche (guion maestro, apartado 10.6). Va después de la foto del guardado: al cargar se repite.
                    if (Estado.Cuenta(EstadoPartida.ContadorParadas) != 0) Estado.Aplicar("cuenta:" + EstadoPartida.ContadorParadas + "=0");
                    if (Estado.Bandera(EstadoPartida.BanderaNocheFuera)) Estado.Aplicar("bandera:!" + EstadoPartida.BanderaNocheFuera);
                    break;
                case "dia":
                    // Salir con la niebla alta expone (también si la salida la pinta una carta).
                    if (Estado.niebla >= R.nieblaSalidaPeligrosa) Estado.Aplicar("medida:exposicion+" + R.exposicionSalidaNiebla);
                    break;
                case "noche":
                    fila = Puerta.PrepararNoche();
                    break;
                case "madrugada":
                    InformeMadrugada = ResolverMadrugada();
                    break;
            }
            if (FaseEmpezada != null) FaseEmpezada(Estado.dia, Estado.fase);
            if (Estado.fase == "madrugada" && MadrugadaResuelta != null) MadrugadaResuelta(InformeMadrugada);
        }

        int CartasPorFase(string fase)
        {
            switch (fase)
            {
                case "manana": return R.cartasManana;
                case "dia": return R.cartasDia;
                case "tarde": return R.cartasTarde;
                case "noche": return R.cartasNoche;
                default: return R.cartasMadrugada;
            }
        }

        /// <summary>Saca lo siguiente de la fase; si no queda nada, pasa de fase. No hace nada si se espera una decisión.</summary>
        public void Continuar()
        {
            if (Terminada || Esperando) return;
            UltimoTexto = null;

            if (forzadasHechas < ForzadasPorFase)
            {
                var c = Baraja.ElegirForzada(Estado.fase);
                if (c != null) { forzadasHechas++; Mostrar(CartaRepetida(c)); return; }
                forzadasHechas = ForzadasPorFase;
            }
            foreach (var v in fila)
            {
                if (v.Resuelto) continue;
                VisitanteActual = v;
                Anota("k", false);
                Puerta.Anunciar(v);
                if (VisitanteEnPuerta != null) VisitanteEnPuerta(v);
                return;
            }
            while (sorteosRestantes > 0)
            {
                sorteosRestantes--;
                var c = Baraja.ElegirPorPeso(Estado.fase, salidasFase);
                if (c != null) { Mostrar(CartaRepetida(c)); return; }
            }
            AvanzarFase();
        }

        void Mostrar(CartaDatos c)
        {
            salidasFase.Add(c.id);
            c = Baraja.Efectiva(c);   // Hilo caminos: variantes de carta y de opciones según el estado de ahora
            CartaActual = c;
            CartaActualTexto = Baraja.TextoDe(c);
            Anota("k:" + c.id, false);   // con el id: ver CartaRepetida. Los guardados viejos traen «k» a secas y siguen valiendo
            if (CartaMostrada != null) CartaMostrada(c);
        }

        /// <summary>Pasa a la fase siguiente (o termina la partida tras la madrugada del último día).</summary>
        /// <summary>Salta el resto de la fase (depuración). Normalmente lo hace Continuar() cuando no queda nada.</summary>
        public void SaltarFase()
        {
            if (Terminada) return;
            CartaActual = null;
            VisitanteActual = null;
            AvanzarFase();
        }

        void AvanzarFase()
        {
            if (Terminada) return;
            int i = Array.IndexOf(Gramatica.Fases, Estado.fase);
            if (i < 0 || i >= Gramatica.Fases.Length - 1)
            {
                if (Estado.dia >= R.dias)
                {
                    Terminada = true;
                    CartaActual = null;
                    VisitanteActual = null;
                    if (PartidaTerminada != null) PartidaTerminada();
                    return;
                }
                Estado.dia++;
                Estado.fase = Gramatica.Fases[0];
            }
            else Estado.fase = Gramatica.Fases[i + 1];
            EntrarEnFase();
        }

        // ------------------------------------------------------------ Decisiones

        public bool ElegirOpcion(int indice) { return Resolver(indice, false, "o:" + indice); }

        /// <summary>Se agotó presionSegundos: se aplica la opción por defecto (aunque tenga condiciones). false si la carta no tiene prisa.</summary>
        public bool AgotarTiempo()
        {
            if (CartaActual == null || CartaActual.presionSegundos <= 0f) return false;
            return Resolver(CartaActual.opcionPorDefecto, true, "t");
        }

        bool Resolver(int indice, bool forzar, string accion)
        {
            if (CartaActual == null) return false;
            var c = CartaActual;
            string r = Baraja.Resolver(c, indice, forzar);
            if (r == null) return false;
            CartaActual = null;
            CartaActualTexto = null;
            UltimoTexto = r;
            Anota(accion, true);
            if (CartaResuelta != null) CartaResuelta(c, c.opciones[indice], r);
            return true;
        }

        public string Comprobar(int indiceSenal)
        {
            string r = Puerta.Comprobar(VisitanteActual, indiceSenal);
            if (r == null) return null;
            UltimoTexto = r;
            Anota("s:" + indiceSenal, true);
            return r;
        }

        public string Abrir() { return Decide(Puerta.Abrir(VisitanteActual), "a"); }
        public string DarManta() { return Decide(Puerta.DarManta(VisitanteActual), "m"); }
        public string NoAbrir() { return Decide(Puerta.NoAbrir(VisitanteActual), "n"); }

        string Decide(string texto, string accion)
        {
            if (texto == null) return null;
            var v = VisitanteActual;
            VisitanteActual = null;
            UltimoTexto = texto;
            Anota(accion, true);
            if (PuertaResuelta != null) PuertaResuelta(v, texto);
            return texto;
        }

        // ------------------------------------------------------------ Madrugada

        /// <summary>
        /// Gasto de recursos, infecciones y niebla. Devuelve solo lo que Daniel puede notar: el estado real de los vecinos
        /// no se dice nunca, se insinúa.
        /// </summary>
        List<string> ResolverMadrugada()
        {
            var l = new List<string>();
            var e = Estado;
            var cat = Catalogo;
            int llamaronHoy = 0, abiertosHoy = 0;
            foreach (var v in e.vecinos)
                if (v.ultimaVisita == e.dia) { llamaronHoy++; if (v.Dentro) abiertosHoy++; }
            int muertes = 0;
            // Hilo caminos: noches en que llamaron a la puerta y Daniel no abrió a nadie (libro de memoria: c_no_abrio).
            if (llamaronHoy > 0 && abiertosHoy == 0) e.Aplicar("cuenta:c_no_abrio+1");

            // 1. La torre: el generador gasta gasolina. Sin gasolina se paran los extractores y la niebla baja (canon).
            if (e.Recurso("gasolina") >= R.gasolinaTorrePorNoche)
            {
                e.Aplicar("recurso:gasolina-" + R.gasolinaTorrePorNoche);
                e.Aplicar("bandera:!torre_sin_corriente");
                l.Add(cat.T("madrugada_torre_ok"));
            }
            else
            {
                e.Aplicar("recurso:gasolina=0");
                e.Aplicar("niebla+1");
                e.Aplicar("bandera:torre_sin_corriente");
                e.Aplicar("bandera:torre_se_paro");
                l.Add(cat.T("madrugada_torre_parada"));
            }

            // 2. La estufa: leña. El calor frena la infección (canon).
            bool luz = !e.Bandera("torre_sin_corriente");
            bool calor = e.Recurso("lena") >= R.lenaPorNoche;
            if (calor) e.Aplicar("recurso:lena-" + R.lenaPorNoche);
            else
            {
                e.Aplicar("medida:exposicion+" + R.exposicionSinLena);
                l.Add(cat.T("madrugada_sin_lena"));
            }

            // 3. Comida: una ración cada dos personas (Daniel cuenta).
            int personas = 1 + e.Ocupantes();
            int raciones = (personas + R.personasPorRacion - 1) / Math.Max(1, R.personasPorRacion);
            if (e.Recurso("comida") >= raciones) e.Aplicar("recurso:comida-" + raciones);
            else
            {
                e.Aplicar("recurso:comida=0");
                e.Aplicar("medida:pueblo-1");
                e.Aplicar("bandera:paso_hambre");
                l.Add(cat.T(personas > 1 ? "madrugada_hambre_varios" : "madrugada_hambre"));
            }

            // 4. Los de dentro.
            bool incidente = false;
            foreach (var v in e.vecinos)
            {
                if (!v.Dentro) continue;
                string nombre = Nombre(v);
                if (v.estado == "expuesto")
                {
                    if (calor && e.Azar.Probabilidad(R.probRecuperarConCalor)) v.estado = "sano";
                }
                else if (v.estado == "infectado")
                {
                    bool sube = !calor || e.Azar.Probabilidad(R.probEmpeorarConCalor);
                    if (!sube) continue;
                    v.gravedad++;
                    if (v.gravedad == 1) l.Add(cat.T("madrugada_etapa2_dentro", nombre));
                    if (v.gravedad >= R.gravedadIncidente && !incidente)
                    {
                        incidente = true;
                        muertes++;
                        v.refugio = "";
                        v.ido = true;
                        e.Aplicar("medida:exposicion+2");
                        e.Aplicar("bandera:incidente_" + v.id);
                        e.Aplicar("bandera:hubo_incidente");
                        l.Add(cat.T("madrugada_incidente", nombre));
                    }
                    else if (v.gravedad == R.gravedadIncidente - 1) l.Add(cat.T("madrugada_etapa3_dentro", nombre));
                }
            }
            if (incidente)
                foreach (var v in e.vecinos)
                    if (v.Dentro && v.estado == "sano") v.estado = "expuesto";

            // 5. Los de fuera.
            foreach (var v in e.vecinos)
            {
                if (v.Dentro || v.ido) continue;
                float f = v.mantaDia == e.dia ? R.factorManta : (v.rechazadoDia == e.dia ? R.factorRechazado : 1f);
                if (v.estado == "sano")
                {
                    if (e.Azar.Probabilidad(R.probSanoAExpuesto * e.niebla * f)) v.estado = "expuesto";
                }
                else if (v.estado == "expuesto")
                {
                    if (e.Azar.Probabilidad((R.probExpuestoAInfectado + R.probExpuestoAInfectadoNiebla * e.niebla) * f))
                    { v.estado = "infectado"; v.gravedad = 0; }
                }
                else
                {
                    v.gravedad++;
                    if (v.gravedad == 2) e.Aplicar("bandera:quieto_en_niebla_" + v.id);
                    if (v.gravedad >= R.gravedadSeVa)
                    {
                        v.ido = true;
                        if (v.rechazadoDia == e.dia) muertes++;
                        e.Aplicar("bandera:se_fue_" + v.id);
                        l.Add(cat.T("madrugada_se_fue", Nombre(v)));
                    }
                }
            }

            // 6. Daniel: primer síntoma (dolor sordo en una pierna, canon).
            if (e.Medida("exposicion") >= R.exposicionSintoma && !e.Bandera("daniel_pierna"))
            {
                e.Aplicar("bandera:daniel_pierna");
                e.Aplicar("diario:daniel_pierna");
                l.Add(cat.T("madrugada_pierna"));
            }

            // 7. Ánimo: se ve en las cartas de pensamientos (noche_sola_*), nunca como número.
            int animo = -R.animoPorNoche;
            if (e.Ocupantes() > 0) animo += R.animoCompania; else animo -= R.animoSolo;
            if (llamaronHoy > 0 && abiertosHoy == 0 && e.Ocupantes() == 0) animo -= R.animoAislado;
            if (luz && calor) animo += R.animoLuzYEstufa;
            animo -= R.animoMuerte * muertes;
            if (animo != 0) e.Aplicar("medida:animo" + (animo > 0 ? "+" : "-") + Math.Abs(animo));
            if (e.Medida("animo") <= R.animoMuyBajo) e.Aplicar("bandera:animo_muy_bajo");
            else e.Aplicar("bandera:!animo_muy_bajo");

            // 8. Daniel deja de ser fiable: desde aquí pueden salir cartas que mienten (alucinacion).
            if (e.Medida("exposicion") >= R.exposicionNoFiable) e.Aplicar("bandera:daniel_no_fiable");

            l.Add(cat.T("madrugada_niebla_" + e.niebla));
            e.ActualizarDerivadas();   // Hilo caminos: los vecinos han cambiado sin pasar por Aplicar
            return l;
        }

        string Nombre(VecinoEstado v)
        {
            var d = Catalogo.Vecino(v.id);
            return d != null ? d.nombre : v.id;
        }

        // ------------------------------------------------------------ Depuración

        /// <summary>Resumen del estado (incluido lo oculto) para la depuración y el simulador.</summary>
        public string Resumen()
        {
            var e = Estado;
            var sb = new StringBuilder();
            sb.Append("Día ").Append(e.dia).Append(" · ").Append(e.fase).Append(" · niebla ").Append(e.niebla)
              .Append(" · semilla ").Append(e.Azar.Semilla).Append(Terminada ? " · TERMINADA" : "").Append('\n');
            sb.Append("Recursos:");
            foreach (string r in Gramatica.Recursos) sb.Append(' ').Append(r).Append('=').Append(e.Recurso(r));
            sb.Append("\nMedidas:");
            foreach (string m in Gramatica.Medidas) sb.Append(' ').Append(m).Append('=').Append(e.Medida(m));
            sb.Append("\nVecinos:");
            foreach (var v in e.vecinos)
            {
                sb.Append("\n  ").Append(Nombre(v)).Append(": ").Append(v.estado);
                if (v.estado == "infectado") sb.Append(" (g").Append(v.gravedad).Append(')');
                if (v.Dentro) sb.Append(" · en ").Append(v.refugio);
                if (v.ido) sb.Append(" · ido");
            }
            var banderas = new List<string>(e.banderas);
            banderas.Sort(StringComparer.Ordinal);
            sb.Append("\nBanderas: ").Append(string.Join(", ", banderas.ToArray()));
            // Hilo caminos: contadores.
            if (e.contadores.Count > 0)
            {
                var ids = new List<string>(e.contadores.Keys);
                ids.Sort(StringComparer.Ordinal);
                sb.Append("\nContadores:");
                foreach (string id in ids) sb.Append(' ').Append(id).Append('=').Append(e.contadores[id]);
            }
            if (e.pendientes.Count > 0)
            {
                sb.Append("\nPendientes:");
                foreach (var p in e.pendientes) sb.Append(' ').Append(p.id).Append("(d").Append(p.desdeDia).Append(')');
            }
            return sb.ToString();
        }
    }
}
