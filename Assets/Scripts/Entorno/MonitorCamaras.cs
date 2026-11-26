using UnityEngine;

namespace TheFog.Entorno
{
    /// <summary>
    /// El monitor de la cabina: enseña las cámaras del sendero, el camino de Valdara, la pista de la mina y el cuartel.
    /// camValdara y camMina son los índices de las dos cámaras de la primera vigilancia (-1 = no hay).
    /// </summary>
    public class MonitorCamaras : Interactuable
    {
        public Camera[] camaras;
        public string[] nombres;
        [Tooltip("Índice de la cámara del camino de Valdara: mirarla cumple el encargo del cabo.")]
        public int camValdara = -1;
        [Tooltip("Índice de la cámara de la pista de la mina: ahí se ve la niebla cruzando y a alguien parado.")]
        public int camMina = -1;
        public override void Usar(BosqueJuego j) => j.AbrirMonitor(this);
    }
}
