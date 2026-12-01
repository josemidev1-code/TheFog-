using System;
using System.Collections.Generic;

namespace TheFog.Cabana
{
    public enum SucesoValdara
    {
        /// <summary>Tercera parada: suena la campana (o, el sábado, no suena). Quedan dos minutos de luz.</summary>
        Campana,
        /// <summary>Se ha ido la luz y Daniel sigue en el pueblo: queda puesta noche_fuera.</summary>
        NocheFuera,
    }

    /// <summary>
    /// Hilo cabaña: el reloj de la luz en Valdara (GUION_MAESTRO §1 y EVENTOS.md, grupo E). No es un reloj de minutos:
    /// el día se mide en paradas. Caben tres con luz; a la tercera suena la campana y quedan dos minutos de día; la cuarta
    /// parada, o quedarse hasta que oscurezca, es de noche y deja noche_fuera para el sistema de infectados.
    /// Las paradas las apunta quien las hace (efecto cuenta:paradas_hoy+1 de su carta o de su diálogo); aquí solo se leen.
    /// Núcleo puro: lo usan EstanciaValdara y la prueba de tools/cabana.
    /// </summary>
    public class DiaValdara
    {
        readonly CartasCabana cartas;
        float tCampana;

        public bool CampanaSonada { get; private set; }
        public bool EsDeNoche { get; private set; }
        public int Paradas { get; private set; }
        /// <summary>Segundos desde la campana.</summary>
        public float TrasCampana { get { return tCampana; } }

        public DiaValdara(CartasCabana cartas)
        {
            if (cartas == null) throw new ArgumentNullException("cartas");
            this.cartas = cartas;
            Paradas = cartas.ParadasHoy;
            // Si se llega ya con las paradas gastadas (o de noche), no se repite el aviso.
            EsDeNoche = cartas.NocheFuera && Paradas > cartas.datos.paradasConLuz;
        }

        /// <summary>Luz de día que queda: 1 = pleno día, 0 = noche. Baja un escalón con cada parada y, desde la campana, del todo.</summary>
        public float Luz
        {
            get
            {
                if (EsDeNoche) return 0f;
                var d = cartas.datos;
                float luz = d.Luz(Paradas);
                if (!CampanaSonada) return luz;
                float queda = d.segundosTrasCampana > 0f ? 1f - tCampana / d.segundosTrasCampana : 0f;
                return luz * Math.Max(0f, Math.Min(1f, queda));
            }
        }

        /// <summary>Avanza el reloj «segundos» (0 = solo mirar las paradas). Devuelve lo que acaba de pasar, en orden.</summary>
        public List<SucesoValdara> Avanzar(float segundos)
        {
            var l = new List<SucesoValdara>();
            var d = cartas.datos;
            Paradas = cartas.ParadasHoy;
            if (!CampanaSonada && !EsDeNoche && Paradas >= d.paradasConLuz)
            {
                CampanaSonada = true;
                tCampana = 0f;
                l.Add(SucesoValdara.Campana);
            }
            if (CampanaSonada && !EsDeNoche)
            {
                tCampana += Math.Max(0f, segundos);
                // La cuarta parada es de noche, haya pasado el tiempo que haya pasado.
                if (Paradas > d.paradasConLuz || tCampana >= d.segundosTrasCampana)
                {
                    EsDeNoche = true;
                    cartas.PonerNocheFuera();
                    l.Add(SucesoValdara.NocheFuera);
                }
            }
            return l;
        }
    }
}
