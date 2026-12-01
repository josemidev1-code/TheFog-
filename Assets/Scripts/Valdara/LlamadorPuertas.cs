using TheFog.Puesto;
using UnityEngine;

namespace TheFog.Valdara
{
    /// <summary>
    /// Va en Daniel en la escena de Valdara: con E, si mira de cerca una <see cref="PuertaLlamable"/>, llama.
    /// Es el mínimo para probar las puertas en Play mientras no haya un director de partida en el pueblo.
    /// Si se añade a la escena un director que ya use E con los Interactuable (BosqueJuego), quitar este componente
    /// para no llamar dos veces.
    /// </summary>
    public class LlamadorPuertas : MonoBehaviour
    {
        public float alcance = 2.2f;
        Camera cam;

        void Awake() { cam = GetComponentInChildren<Camera>(); }

        void Update()
        {
            if (cam == null || !PInput.Interact) return;
            var rayo = new Ray(cam.transform.position, cam.transform.forward);
            if (!Physics.Raycast(rayo, out var hit, alcance, ~0, QueryTriggerInteraction.Collide)) return;
            var puerta = hit.collider.GetComponentInParent<PuertaLlamable>();
            if (puerta != null) puerta.Llamar();
        }
    }
}
