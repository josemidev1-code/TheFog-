using UnityEngine;

namespace TheFog.Entorno
{
    /// <summary>
    /// Una luz que hace lo que haga otra: se enciende y se apaga con ella y copia su intensidad en proporción (así
    /// parpadea a la vez). Para las bombillas del dormitorio y del baño de la cabaña, que cuelgan del mismo circuito que
    /// la «Luz interior» sin entrar en la lista de diez luces del generador.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class LuzSigue : MonoBehaviour
    {
        public Light maestra;
        public float proporcion = 0.6f;
        Light luz;

        void Awake() { luz = GetComponent<Light>(); }

        void LateUpdate()
        {
            if (maestra == null || luz == null) return;
            bool encendida = maestra.enabled && maestra.gameObject.activeInHierarchy;
            if (luz.enabled != encendida) luz.enabled = encendida;
            if (encendida) luz.intensity = maestra.intensity * proporcion;
        }
    }
}
