using System;
using System.Collections.Generic;
using TheFog.Partida;

namespace TheFog.Infectados
{
    /// <summary>
    /// Lo que el sistema de infectados hace dentro del motor de partida, sin tocar el motor: escucha sus eventos y pone o
    /// lee banderas. Núcleo puro: lo conecta DirectorCazadores en Unity y la prueba de tools/infectados fuera.
    ///
    ///   Al empezar cada fase quita las banderas de una sola noche. Al empezar la noche:
    ///     · cazador_en_puerta: con la bombilla apagada (o el generador parado) y niebla 2 o más, si un infectado de fuera
    ///       llega como cazador (EtapasCaza.ComoLlega) y sale la tirada de cruce «puerta». La lee noche_mirilla.
    ///     · perro_grune_puerta / perro_grune_dentro: si uno de los que llaman esta noche está infectado, o duerme dentro
    ///       un infectado. Las lee noche_perro. (Los visitantes de la noche ya están elegidos: ultimaVisita == día.)
    ///   Al resolver la puerta (no abrir o manta): noche_puerta_fuera, noche_puerta_infectado, noche_puerta_caza y
    ///   noche_puerta_&lt;id&gt;. Las lee noche_luz_baja.
    ///   Marcas que ponen las cartas (bandera:inf_*), que este enganche consume y quita:
    ///     · inf_salir_gasolina (noche_luz_baja): con un cazador en la puerta, le alcanza.
    ///     · inf_tranca_fuera (noche_luz_baja): el que estaba fuera se queda fuera (&lt;id&gt;_fuera).
    ///     · inf_salir_generador (noche_generador): desde el viernes y con niebla, tirada de cruce «generador».
    ///     · inf_espera_alba (noche_generador): los infectados que duermen dentro suben un punto de gravedad.
    ///     · inf_espera_dia (noche_ventana): si falta leña y luz, un infectado de etapa 2 o más dentro le alcanza.
    /// Determinista: no gasta tiradas del azar del motor (CruceInfectados usa su propia semilla). Cargar una partida
    /// repite las acciones y con ellas los eventos, así que este enganche vuelve a dejar lo mismo.
    /// </summary>
    public class EngancheMotorInfectados
    {
        public const string CazadorEnPuerta = "cazador_en_puerta";
        public const string PerroPuerta = "perro_grune_puerta";
        public const string PerroDentro = "perro_grune_dentro";
        public const string PuertaFuera = "noche_puerta_fuera";
        public const string PuertaInfectado = "noche_puerta_infectado";
        public const string PuertaCaza = "noche_puerta_caza";
        public const string PrefijoPuerta = "noche_puerta_";
        public const string LuzBajaTranca = "luz_baja_tranca";
        public const string SalirGasolina = "inf_salir_gasolina";
        public const string TrancaFuera = "inf_tranca_fuera";
        public const string SalirGenerador = "inf_salir_generador";
        public const string EsperaAlba = "inf_espera_alba";
        public const string EsperaDia = "inf_espera_dia";

        public readonly ReglasInfectados reglas;
        MotorPartida motor;
        EstadoPartida suscrito;
        string ultimoFuera;
        bool dentroDeAplicar;

        /// <summary>Se ha decidido un cruce (con o sin cazadores). Unity lo usa para el sonido y la escena.</summary>
        public event Action<PlanCruce> CruceDecidido;
        /// <summary>Un cazador ha alcanzado a Daniel: (id del vecino o "", contexto). Unity enseña la pantalla de muerte.</summary>
        public event Action<string, string> Alcanzado;
        /// <summary>Esta noche hay un cazador en la puerta (para el sonido: respiración a la altura de la rodilla).</summary>
        public event Action<string> CazadorLlegaAPuerta;

        public EngancheMotorInfectados(ReglasInfectados reglas)
        {
            this.reglas = reglas ?? new ReglasInfectados();
        }

        public MotorPartida Motor { get { return motor; } }
        public bool Conectado { get { return motor != null; } }

        public void Conectar(MotorPartida m)
        {
            if (m == motor) { Resuscribir(); return; }
            Desconectar();
            motor = m;
            if (motor == null) return;
            motor.FaseEmpezada += AlEmpezarFase;
            motor.PuertaResuelta += AlResolverPuerta;
            Resuscribir();
        }

        public void Desconectar()
        {
            if (motor != null)
            {
                motor.FaseEmpezada -= AlEmpezarFase;
                motor.PuertaResuelta -= AlResolverPuerta;
            }
            if (suscrito != null) suscrito.EfectoAplicado -= AlAplicar;
            suscrito = null;
            motor = null;
        }

        /// <summary>El motor cambia de estado al cargar una partida: hay que escuchar al nuevo.</summary>
        void Resuscribir()
        {
            var e = motor != null ? motor.Estado : null;
            if (e == suscrito) return;
            if (suscrito != null) suscrito.EfectoAplicado -= AlAplicar;
            suscrito = e;
            if (suscrito != null) suscrito.EfectoAplicado += AlAplicar;
        }

        EstadoPartida E { get { return motor != null ? motor.Estado : null; } }

        // ------------------------------------------------------------ Fases

        void AlEmpezarFase(int dia, string fase)
        {
            Resuscribir();
            var e = E;
            if (e == null) return;
            LimpiarNoche(e, fase);
            if (fase != "noche") return;

            // La bombilla decide. Apagada = sin luz_porche o con el generador parado.
            bool bombilla = e.Bandera(BanderasInfectados.LuzPorche) && !e.Bandera("torre_sin_corriente");
            if (!bombilla && e.niebla >= 2)
            {
                var candidatos = new List<CandidatoCruce>();
                foreach (var c in CandidatosMotor.Fuera(e))
                    if (EtapasCaza.ComoLlega(false, c.etapa, reglas) == LlegadaPuerta.Cazador) candidatos.Add(c);
                var plan = Tirar(e, Ocasion.Puerta, Situacion.NocheFuera(false), candidatos, 0);
                if (plan.HayCruce)
                {
                    Pon(e, CazadorEnPuerta);
                    Pon(e, BanderasInfectados.Cruce + "_d" + e.dia);
                    if (CazadorLlegaAPuerta != null) CazadorLlegaAPuerta(plan.cazadores[0].id);
                }
            }

            // El perro: lo que viene esta noche (ya elegido por la puerta) y lo que duerme dentro.
            bool hayPerro = e.Bandera("perro_suelto") || EstaDentro(e, "tomas");
            if (hayPerro)
            {
                foreach (var v in e.vecinos)
                {
                    if (v.estado != "infectado") continue;
                    if (!v.Dentro && !v.ido && v.ultimaVisita == e.dia) Pon(e, PerroPuerta);
                    if (v.Dentro && v.id != "tomas") Pon(e, PerroDentro);
                }
            }
        }

        void LimpiarNoche(EstadoPartida e, string fase)
        {
            var quitar = new List<string>();
            foreach (string b in e.banderas)
            {
                if (b == CazadorEnPuerta || b == PerroPuerta || b == PerroDentro || b.StartsWith(PrefijoPuerta, StringComparison.Ordinal)) quitar.Add(b);
                else if (fase == "manana" && b == LuzBajaTranca) quitar.Add(b);
            }
            // En la madrugada se conserva lo de la puerta (noche_mirilla puede salir encadenada); se quita por la mañana.
            if (fase == "madrugada") quitar.RemoveAll(b => b.StartsWith(PrefijoPuerta, StringComparison.Ordinal));
            quitar.Sort(StringComparer.Ordinal);
            foreach (string b in quitar) Quita(e, b);
            if (fase != "noche" && fase != "madrugada") ultimoFuera = null;
        }

        // ------------------------------------------------------------ Puerta

        void AlResolverPuerta(Visitante v, string texto)
        {
            var e = E;
            if (e == null || v == null || v.estado == null || v.decision == "abrir") return;
            ultimoFuera = v.estado.id;
            Pon(e, PuertaFuera);
            Pon(e, PrefijoPuerta + v.estado.id);
            bool infectado = v.estado.estado == "infectado";
            if (infectado) Pon(e, PuertaInfectado); else Quita(e, PuertaInfectado);
            // ¿Cazaría si Daniel sale de la luz? De noche, fuera, sin luz cálida.
            if (infectado && EtapasCaza.PuedeCazar(v.estado.Etapa, Situacion.NocheFuera(false), reglas)) Pon(e, PuertaCaza); else Quita(e, PuertaCaza);
            // Solo cuenta el último que se ha quedado fuera.
            foreach (var otro in e.vecinos)
                if (otro.id != v.estado.id && e.Bandera(PrefijoPuerta + otro.id)) Quita(e, PrefijoPuerta + otro.id);
        }

        // ------------------------------------------------------------ Marcas de las cartas

        void AlAplicar(string efecto)
        {
            if (dentroDeAplicar || efecto == null || !efecto.StartsWith("bandera:inf_", StringComparison.Ordinal)) return;
            var e = E;
            if (e == null) return;
            string marca = efecto.Substring(8);
            dentroDeAplicar = true;
            try
            {
                switch (marca)
                {
                    case SalirGasolina: SalirAGasolina(e); break;
                    case TrancaFuera: if (!string.IsNullOrEmpty(ultimoFuera)) Pon(e, ultimoFuera + "_fuera"); break;
                    case SalirGenerador: SalirAlGenerador(e); break;
                    case EsperaAlba: EmpeoranLosDeDentro(e); break;
                    case EsperaDia: EsperarAlDia(e); break;
                    default: return;   // otra marca: no es mía
                }
                Quita(e, marca);
            }
            finally { dentroDeAplicar = false; }
        }

        void SalirAGasolina(EstadoPartida e)
        {
            var v = string.IsNullOrEmpty(ultimoFuera) ? null : e.Vecino(ultimoFuera);
            if (v == null || v.estado != "infectado") return;
            // Daniel sale del cuadro de luz para llegar al generador: de noche, fuera, sin luz cálida.
            if (reglas.luzBajaAlcanza && EtapasCaza.PuedeCazar(v.Etapa, Situacion.NocheFuera(false), reglas)) Alcanza(e, v.id, "luz_baja");
        }

        void SalirAlGenerador(EstadoPartida e)
        {
            // «Desde el viernes y con niebla» (EVENTOS.md, noche_generador).
            if (e.dia < 2 || e.niebla < 1) return;
            var plan = Tirar(e, Ocasion.Generador, Situacion.NocheFuera(false), CandidatosMotor.Fuera(e), 0);
            if (plan.HayCruce) Pon(e, BanderasInfectados.Cruce + "_d" + e.dia);
        }

        void EmpeoranLosDeDentro(EstadoPartida e)
        {
            foreach (var v in e.vecinos)
                if (v.Dentro && v.estado == "infectado") v.gravedad++;
        }

        void EsperarAlDia(EstadoPartida e)
        {
            bool luz = !e.Bandera("torre_sin_corriente");
            bool estufa = e.Recurso("lena") >= Math.Max(1, e.reglas.lenaPorNoche);
            var dentro = CandidatosMotor.Dentro(e);
            dentro.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            foreach (var c in dentro)
                if (EtapasCaza.PeligroDentro(c.etapa, luz, estufa, reglas)) { Alcanza(e, c.id, "dentro"); return; }
        }

        void Alcanza(EstadoPartida e, string id, string contexto)
        {
            if (!string.IsNullOrEmpty(reglas.banderaAlcanzado))
            {
                Pon(e, reglas.banderaAlcanzado);
                Pon(e, reglas.banderaAlcanzado + "_" + contexto);
            }
            if (Alcanzado != null) Alcanzado(id ?? "", contexto);
        }

        // ------------------------------------------------------------ Útiles

        PlanCruce Tirar(EstadoPartida e, string ocasion, Situacion s, IList<CandidatoCruce> candidatos, int sueltos)
        {
            // «vez» sale del estado (cartas vistas hasta ahora), no de un contador en memoria: al cargar se repite igual.
            int vez = e.cartasVistas.Count;
            var plan = CruceInfectados.Decidir(reglas, CandidatosMotor.Semilla(e), e.dia, e.niebla, ocasion, vez, s, candidatos, sueltos);
            if (CruceDecidido != null) CruceDecidido(plan);
            return plan;
        }

        static bool EstaDentro(EstadoPartida e, string id)
        {
            var v = e.Vecino(id);
            return v != null && v.Dentro;
        }

        static void Pon(EstadoPartida e, string b) { if (!e.Bandera(b)) e.Aplicar("bandera:" + b); }
        static void Quita(EstadoPartida e, string b) { if (e.Bandera(b)) e.Aplicar("bandera:!" + b); }
    }
}
