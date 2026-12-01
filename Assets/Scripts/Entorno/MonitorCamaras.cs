using UnityEngine;

namespace TheFog.Entorno
{
    /// <summary>
    /// El puesto de cámaras de la cabina: de aquí se lleva Daniel la tablet (después del encargo del cabo) y estas son
    /// las cámaras que enseña: el sendero, el camino de Valdara, la pista de la mina y la casa. Desde que la lleva, la
    /// tablet se abre con [C] en cualquier sitio; usar este objeto la abre también.
    /// camValdara y camMina son los índices de las dos cámaras de la primera vigilancia (-1 = no hay).
    /// </summary>
    public class MonitorCamaras : Interactuable
    {
        public Camera[] camaras;
        [Tooltip("Respaldo: los nombres salen de BosqueGuion.CamarasNombres si hay uno por cámara.")]
        public string[] nombres;
        [Tooltip("Índice de la cámara del camino de Valdara: reportar en ella cumple el encargo del cabo.")]
        public int camValdara = -1;
        [Tooltip("Índice de la cámara de la pista de la mina: ahí se ve la niebla cruzando y a alguien parado.")]
        public int camMina = -1;
        [Tooltip("Este objeto es la propia tablet (el modelo de Josemi): desaparece del banco cuando Daniel se la lleva.")]
        public bool seLleva;
        public override void Usar(BosqueJuego j) => j.AbrirMonitor(this);
    }
}
