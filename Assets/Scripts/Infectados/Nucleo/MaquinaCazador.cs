using System;

namespace TheFog.Infectados
{
    public enum EstadoCazador
    {
        /// <summary>De pie, a lo suyo: quieto en la niebla o andando despacio. Todavía es «alguien».</summary>
        Normal,
        /// <summary>Ha visto a Daniel. Se queda mirándolo, quieto, unos dos segundos. Silencio.</summary>
        Mirada,
        /// <summary>Corre a cuatro patas hacia Daniel, muy rápido. Empieza con la transición (de pie a cuatro patas).</summary>
        Carrera,
        /// <summary>Ha perdido a Daniel: va despacio hasta donde le vio por última vez y husmea.</summary>
        PierdeRastro,
        /// <summary>Retrocede ante la luz cálida o el calor (o porque Daniel está en un refugio).</summary>
        Retrocede,
        /// <summary>Ha alcanzado a Daniel. Final: lo recoge el sistema de muertes.</summary>
        Alcanzado,
    }

    /// <summary>Lo que el cazador percibe en este instante (lo calcula la percepción en Unity o la prueba de fuera).</summary>
    public struct PercepcionCazador
    {
        /// <summary>Ve u oye a Daniel ahora mismo.</summary>
        public bool percibe;
        /// <summary>Distancia a Daniel (m).</summary>
        public float distancia;
        /// <summary>Daniel está dentro de una luz cálida (o junto a un calor): no se acerca.</summary>
        public bool danielEnLuzCalida;
        /// <summary>El propio cazador ha entrado en una luz cálida.</summary>
        public bool cazadorEnLuzCalida;
        /// <summary>Daniel está en un refugio (furgoneta, iglesia, cabaña cerrada).</summary>
        public bool danielEnRefugio;
        /// <summary>Puede cazar ahora (EtapasCaza.PuedeCazar con la situación del momento).</summary>
        public bool puedeCazar;
    }

    /// <summary>
    /// Máquina de estados del infectado en fase cazadora (CALIDAD §3):
    ///   Normal → (ve a Daniel) Mirada → (≈2 s quieto) Carrera → (le alcanza) Alcanzado
    ///                                                  ↘ (deja de verle) PierdeRastro → Normal
    ///   Cualquier estado activo → (luz cálida, calor, refugio, o deja de poder cazar) Retrocede → Normal
    /// No sabe nada de Unity: recibe lo que percibe y el tiempo, y dice en qué estado está y adónde quiere ir.
    /// El azar (la duración de la mirada) sale de un System.Random con la semilla del cazador.
    /// </summary>
    public class MaquinaCazador
    {
        public readonly ReglasInfectados reglas;
        readonly Random azar;

        public EstadoCazador Estado { get; private set; }
        /// <summary>Segundos en el estado actual.</summary>
        public float TiempoEnEstado { get; private set; }
        /// <summary>Duración de la mirada que toca esta vez (con su variación).</summary>
        public float MiradaActual { get; private set; }
        /// <summary>Segundos sin percibir a Daniel (durante la mirada o la carrera).</summary>
        public float SinPercibir { get; private set; }
        /// <summary>Segundos que quedan de enfriamiento (no se fija en Daniel).</summary>
        public float Enfriamiento { get; private set; }
        /// <summary>Daniel tiene una posición conocida a la que ir (la última donde se le percibió).</summary>
        public bool TieneRastro { get; private set; }
        /// <summary>Cuántas veces ha arrancado a correr (para el sonido y la prueba).</summary>
        public int Carreras { get; private set; }

        /// <summary>Al cambiar de estado: (anterior, nuevo).</summary>
        public event Action<EstadoCazador, EstadoCazador> Cambio;

        public MaquinaCazador(ReglasInfectados reglas, int semilla)
        {
            this.reglas = reglas ?? new ReglasInfectados();
            azar = new Random(semilla);
            Estado = EstadoCazador.Normal;
        }

        public bool Terminado { get { return Estado == EstadoCazador.Alcanzado; } }

        /// <summary>En la transición de pie a cuatro patas (primeros instantes de la carrera).</summary>
        public bool EnTransicion { get { return Estado == EstadoCazador.Carrera && TiempoEnEstado < reglas.segundosTransicion; } }

        /// <summary>A cuatro patas (carrera ya lanzada).</summary>
        public bool ACuatroPatas { get { return Estado == EstadoCazador.Carrera && !EnTransicion; } }

        /// <summary>Velocidad que quiere llevar ahora (m/s). La dirección la pone quien lo mueve.</summary>
        public float Velocidad
        {
            get
            {
                switch (Estado)
                {
                    case EstadoCazador.Carrera:
                        if (TiempoEnEstado < reglas.segundosTransicion)
                            return reglas.velocidadCarrera * (TiempoEnEstado / Math.Max(0.01f, reglas.segundosTransicion)) * 0.5f;
                        return reglas.velocidadCarrera;
                    case EstadoCazador.PierdeRastro: return TieneRastro ? reglas.velocidadAndar : 0f;
                    case EstadoCazador.Retrocede: return reglas.velocidadAndar * 1.6f;
                    case EstadoCazador.Normal: return 0f;   // quien lo mueve decide si deambula (a velocidadAndar)
                    default: return 0f;
                }
            }
        }

        /// <summary>Hacia dónde quiere ir: 1 = hacia Daniel (o su rastro), -1 = alejándose, 0 = quieto o a lo suyo.</summary>
        public int Sentido
        {
            get
            {
                switch (Estado)
                {
                    case EstadoCazador.Carrera: return 1;
                    case EstadoCazador.PierdeRastro: return TieneRastro ? 1 : 0;
                    case EstadoCazador.Retrocede: return -1;
                    default: return 0;
                }
            }
        }

        /// <summary>Avanza la máquina dt segundos con lo que percibe ahora. Devuelve el estado tras el paso.</summary>
        public EstadoCazador Paso(float dt, PercepcionCazador p)
        {
            if (Terminado) return Estado;
            if (dt < 0f) dt = 0f;
            TiempoEnEstado += dt;
            if (Enfriamiento > 0f) Enfriamiento = Math.Max(0f, Enfriamiento - dt);
            if (p.percibe) { SinPercibir = 0f; TieneRastro = true; } else SinPercibir += dt;

            // Lo que frena siempre, esté como esté: la luz cálida, el calor, un refugio, o que ya no pueda cazar (amanece,
            // se enciende la luz del sitio). Si estaba a lo suyo, se queda a lo suyo.
            bool freno = p.danielEnLuzCalida || p.cazadorEnLuzCalida || p.danielEnRefugio || !p.puedeCazar;
            if (freno && Estado != EstadoCazador.Normal && Estado != EstadoCazador.Retrocede)
            {
                Ir(EstadoCazador.Retrocede);
                return Estado;
            }

            switch (Estado)
            {
                case EstadoCazador.Normal:
                    if (p.puedeCazar && p.percibe && Enfriamiento <= 0f && !freno) EmpezarMirada();
                    break;

                case EstadoCazador.Mirada:
                    if (SinPercibir > reglas.toleranciaMiradaSinVer) { Ir(EstadoCazador.PierdeRastro); break; }
                    if (TiempoEnEstado >= MiradaActual) { Carreras++; Ir(EstadoCazador.Carrera); }
                    break;

                case EstadoCazador.Carrera:
                    if (p.percibe && p.distancia <= reglas.distanciaAlcance) { Ir(EstadoCazador.Alcanzado); break; }
                    if (SinPercibir >= reglas.segundosSinVerHastaPerder) Ir(EstadoCazador.PierdeRastro);
                    break;

                case EstadoCazador.PierdeRastro:
                    if (p.percibe && Enfriamiento <= 0f) { EmpezarMirada(); break; }
                    if (TiempoEnEstado >= reglas.segundosBuscando) { TieneRastro = false; Enfriamiento = reglas.segundosEnfriamiento; Ir(EstadoCazador.Normal); }
                    break;

                case EstadoCazador.Retrocede:
                    if (TiempoEnEstado >= reglas.segundosRetroceso && !p.cazadorEnLuzCalida)
                    {
                        TieneRastro = false;
                        Enfriamiento = reglas.segundosEnfriamiento;
                        Ir(EstadoCazador.Normal);
                    }
                    break;
            }
            return Estado;
        }

        /// <summary>Quien lo mueve avisa de que ha llegado al rastro (ya no hay adónde ir: husmea en el sitio).</summary>
        public void LlegoAlRastro()
        {
            if (Estado == EstadoCazador.PierdeRastro) TieneRastro = false;
        }

        void EmpezarMirada()
        {
            double v = (azar.NextDouble() * 2.0 - 1.0) * reglas.variacionMirada;
            MiradaActual = Math.Max(0.8f, reglas.segundosMirada + (float)v);
            Ir(EstadoCazador.Mirada);
        }

        void Ir(EstadoCazador nuevo)
        {
            if (nuevo == Estado) return;
            var antes = Estado;
            Estado = nuevo;
            TiempoEnEstado = 0f;
            if (nuevo == EstadoCazador.Mirada || nuevo == EstadoCazador.Carrera) SinPercibir = 0f;
            if (Cambio != null) Cambio(antes, nuevo);
        }
    }
}
