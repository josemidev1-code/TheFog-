using System.Collections.Generic;
using TheFog.Partida;

namespace TheFog.Infectados
{
    /// <summary>
    /// Puente con el motor de partida: quién está infectado lo decide el motor (semilla y madrugadas); aquí solo se lee.
    /// </summary>
    public static class CandidatosMotor
    {
        /// <summary>Infectados que andan fuera esta noche: no están en el cuartel ni en la torre. Los que se fueron al monte
        /// (etapa 4) cuentan: andan por ahí.</summary>
        public static List<CandidatoCruce> Fuera(EstadoPartida e)
        {
            var l = new List<CandidatoCruce>();
            if (e == null) return l;
            foreach (var v in e.vecinos)
            {
                if (v == null || v.estado != "infectado" || v.Dentro) continue;
                l.Add(new CandidatoCruce(v.id, v.Etapa));
            }
            return l;
        }

        /// <summary>Infectados dentro de la cabaña (cuartel o torre).</summary>
        public static List<CandidatoCruce> Dentro(EstadoPartida e)
        {
            var l = new List<CandidatoCruce>();
            if (e == null) return l;
            foreach (var v in e.vecinos)
                if (v != null && v.estado == "infectado" && v.Dentro) l.Add(new CandidatoCruce(v.id, v.Etapa));
            return l;
        }

        /// <summary>Es de noche para los infectados: fase noche o madrugada, o la noche ha pillado a Daniel fuera.</summary>
        public static bool DeNoche(EstadoPartida e)
        {
            if (e == null) return false;
            return e.fase == "noche" || e.fase == "madrugada" || e.Bandera(BanderasInfectados.NocheFuera);
        }

        /// <summary>Semilla de la partida (0 si no hay azar).</summary>
        public static int Semilla(EstadoPartida e)
        {
            return e != null && e.Azar != null ? e.Azar.Semilla : 0;
        }
    }

    /// <summary>Banderas que lee o deja el sistema de infectados.</summary>
    public static class BanderasInfectados
    {
        /// <summary>La pone el hilo cabaña (tarde_ultima_parada, DiaValdara): la noche ha pillado a Daniel fuera.</summary>
        public const string NocheFuera = "noche_fuera";
        /// <summary>La bombilla del porche encendida (casa_luz_porche, noche_mirilla).</summary>
        public const string LuzPorche = "luz_porche";
        /// <summary>Daniel ha visto cazar a uno (noche_mirilla): sabe lo que la bombilla significa.</summary>
        public const string SabeCazan = "sabe_cazan";
        /// <summary>Hubo un cruce con cazadores hoy (prefijo; se añade _d&lt;día&gt; y la ocasión).</summary>
        public const string Cruce = "cruce_cazador";
        /// <summary>Daniel se libró de un cazador (prefijo; se añade el modo: furgoneta, iglesia, luz).</summary>
        public const string Librado = "librado_cazador";
    }
}
