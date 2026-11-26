using UnityEngine;

namespace TheFog.Entorno
{
    /// <summary>
    /// Puente entre los eventos de animación de Fred y FredLlegada. Va en el mismo objeto que el Animator del personaje
    /// (Unity entrega ahí los eventos de los clips). El clip «Llamar» lleva dos eventos «Golpe», uno en cada contacto
    /// de la mano con la hoja: así el sonido cae en el fotograma del nudillo.
    /// </summary>
    public class FredEventos : MonoBehaviour
    {
        FredLlegada fred;

        void Awake() { fred = GetComponentInParent<FredLlegada>(); }

        /// <summary>Evento de animación: la mano toca la hoja.</summary>
        public void Golpe() { if (fred != null) fred.Golpe(); }

        /// <summary>Evento de animación opcional en los clips de marcha: no hace nada (las pisadas se cuentan por distancia).</summary>
        public void Paso() { }
    }
}
