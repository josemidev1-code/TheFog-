using System;
using System.Collections.Generic;
using TheFog.Partida;

namespace TheFog.Integracion
{
    public enum TipoPaso { Fase, Carta, Visitante, Madrugada, FinDemo, FinPartida }

    /// <summary>Lo siguiente que tiene que enseñar la escena.</summary>
    public class PasoDias
    {
        public TipoPaso tipo;
        public int dia;
        public string fase;
        /// <summary>Carta: la carta y su texto con matices (MotorPartida.CartaActualTexto, nunca carta.texto).</summary>
        public CartaDatos carta;
        public string texto;
        public Visitante visitante;
        /// <summary>Madrugada: lo que Daniel nota (MotorPartida.InformeMadrugada).</summary>
        public List<string> lineas;
    }

    /// <summary>
    /// Hilo integración: el bucle de días visto desde la escena. El MOTOR manda: este flujo solo escucha sus eventos y los
    /// pone en cola, en el orden en que pasan, para que la escena los enseñe de uno en uno (título de fase → cartas →
    /// visitantes → madrugada…). Cuando la escena termina con un paso pide el siguiente; si la cola está vacía se llama a
    /// MotorPartida.Continuar(), que saca lo que toque o pasa de fase. Nunca se salta una fase ni decide nada por su cuenta.
    /// La demo acaba al entrar en un día posterior a diaFinDemo (tras la madrugada de ese día).
    /// Núcleo puro (sin UnityEngine): lo usa EnganchePartida en el bosque y la prueba de tools/integracion.
    /// </summary>
    public class FlujoDias
    {
        public const int MaxContinuarSeguidos = 64;

        readonly MotorPartida motor;
        readonly int diaFin;
        readonly Queue<PasoDias> cola = new Queue<PasoDias>();
        int diarioVisto;
        bool conectado;

        public MotorPartida Motor { get { return motor; } }
        public EstadoPartida Estado { get { return motor.Estado; } }
        public bool FinDemo { get; private set; }
        public bool Terminada { get { return motor.Terminada; } }
        public int DiaFin { get { return diaFin; } }

        public FlujoDias(MotorPartida motor, int diaFinDemo)
        {
            if (motor == null) throw new ArgumentNullException("motor");
            this.motor = motor;
            diaFin = Math.Max(1, diaFinDemo);
            Conectar();
        }

        void Conectar()
        {
            if (conectado) return;
            conectado = true;
            motor.FaseEmpezada += AlEmpezarFase;
            motor.MadrugadaResuelta += AlResolverMadrugada;
            motor.CartaMostrada += AlMostrarCarta;
            motor.VisitanteEnPuerta += AlLlegarVisitante;
            motor.PartidaTerminada += AlTerminar;
        }

        /// <summary>Deja de escuchar al motor (al destruir la escena).</summary>
        public void Soltar()
        {
            if (!conectado) return;
            conectado = false;
            motor.FaseEmpezada -= AlEmpezarFase;
            motor.MadrugadaResuelta -= AlResolverMadrugada;
            motor.CartaMostrada -= AlMostrarCarta;
            motor.VisitanteEnPuerta -= AlLlegarVisitante;
            motor.PartidaTerminada -= AlTerminar;
        }

        /// <summary>Arranca el motor si no lo estaba (sale el título del primer día).</summary>
        public void Empezar()
        {
            if (!motor.Empezada) motor.Empezar();
        }

        // ------------------------------------------------------------ Eventos del motor

        void AlEmpezarFase(int dia, string fase)
        {
            if (dia > diaFin) { FinDemo = true; return; }
            cola.Enqueue(new PasoDias { tipo = TipoPaso.Fase, dia = dia, fase = fase });
        }

        void AlResolverMadrugada(List<string> lineas)
        {
            if (FinDemo) return;
            cola.Enqueue(new PasoDias { tipo = TipoPaso.Madrugada, dia = motor.Estado.dia, fase = motor.Estado.fase, lineas = new List<string>(lineas ?? new List<string>()) });
        }

        void AlMostrarCarta(CartaDatos c)
        {
            cola.Enqueue(new PasoDias { tipo = TipoPaso.Carta, dia = motor.Estado.dia, fase = motor.Estado.fase, carta = c, texto = motor.CartaActualTexto });
        }

        void AlLlegarVisitante(Visitante v)
        {
            cola.Enqueue(new PasoDias { tipo = TipoPaso.Visitante, dia = motor.Estado.dia, fase = motor.Estado.fase, visitante = v });
        }

        void AlTerminar() { }

        // ------------------------------------------------------------ Lo que pide la escena

        /// <summary>
        /// El siguiente paso. Si el motor espera una decisión que la escena no ha resuelto, devuelve ese mismo paso otra vez
        /// (red: la escena perdió la pantalla). Nunca devuelve null.
        /// </summary>
        public PasoDias Siguiente()
        {
            for (int i = 0; i <= MaxContinuarSeguidos; i++)
            {
                if (cola.Count > 0)
                {
                    var p = cola.Dequeue();
                    // Una carta o un visitante que ya se resolvió (no debería pasar) no se vuelve a enseñar.
                    if (p.tipo == TipoPaso.Carta && motor.CartaActual != p.carta) continue;
                    if (p.tipo == TipoPaso.Visitante && motor.VisitanteActual != p.visitante) continue;
                    return p;
                }
                if (motor.Terminada) return new PasoDias { tipo = TipoPaso.FinPartida, dia = motor.Estado.dia, fase = motor.Estado.fase };
                if (FinDemo) return new PasoDias { tipo = TipoPaso.FinDemo, dia = diaFin, fase = "madrugada" };
                if (motor.CartaActual != null)
                    return new PasoDias { tipo = TipoPaso.Carta, dia = motor.Estado.dia, fase = motor.Estado.fase, carta = motor.CartaActual, texto = motor.CartaActualTexto };
                if (motor.VisitanteActual != null)
                    return new PasoDias { tipo = TipoPaso.Visitante, dia = motor.Estado.dia, fase = motor.Estado.fase, visitante = motor.VisitanteActual };
                motor.Continuar();
            }
            EstadoPartida.Avisa("[Integración] el motor no saca nada tras " + MaxContinuarSeguidos + " llamadas: se da la demo por acabada.");
            FinDemo = true;
            return new PasoDias { tipo = TipoPaso.FinDemo, dia = motor.Estado.dia, fase = motor.Estado.fase };
        }

        /// <summary>Entradas de diario del motor ganadas desde la última vez (ids, en orden).</summary>
        public List<string> TomarDiarioNuevo()
        {
            var l = new List<string>();
            var d = motor.Estado.diario;
            for (int i = diarioVisto; i < d.Count; i++) l.Add(d[i]);
            diarioVisto = d.Count;
            return l;
        }

        // ---- Carta
        public bool OpcionDisponible(int i)
        {
            var c = motor.CartaActual;
            return c != null && c.opciones != null && i >= 0 && i < c.opciones.Count && motor.Baraja.OpcionDisponible(c.opciones[i]);
        }

        /// <summary>Texto del resultado, o null si no se pudo elegir.</summary>
        public string Elegir(int i) { return motor.ElegirOpcion(i) ? Texto.De(motor.UltimoTexto) : null; }
        public string AgotarTiempo() { return motor.AgotarTiempo() ? Texto.De(motor.UltimoTexto) : null; }

        // ---- Puerta
        public bool PuedeComprobar(int senal) { return motor.Puerta.PuedeComprobar(motor.VisitanteActual, senal); }
        public bool PuedeAbrir() { return motor.Puerta.PuedeAbrir(motor.VisitanteActual); }
        public bool PuedeDarManta() { return motor.Puerta.PuedeDarManta(motor.VisitanteActual); }
        public string Comprobar(int senal) { return motor.Comprobar(senal); }
        public string Abrir() { return motor.Abrir(); }
        public string DarManta() { return motor.DarManta(); }
        public string NoAbrir() { return motor.NoAbrir(); }

        // ---- Textos del motor
        public string TituloDia(int dia, string fase = null) { return motor.Catalogo.T("dia_" + (fase == "madrugada" ? dia + 1 : dia)); }
        public string TituloFase(string fase) { return motor.Catalogo.T("fase_" + fase); }
    }
}
