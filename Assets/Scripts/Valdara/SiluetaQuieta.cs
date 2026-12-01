using TheFog.Entorno;
using UnityEngine;

namespace TheFog.Valdara
{
    /// <summary>
    /// Silueta quieta a media distancia, en la niebla. No se mueve ni se acerca. Cuando Daniel se ha acercado y deja de
    /// mirarla, ya no está (y si llega a tocarla casi, desaparece igual). Va en el punto «Silueta N»; la figura es el
    /// primer hijo. Otra capa puede volver a mostrarla con <see cref="Mostrar"/> (p. ej. otro día, en otro sitio).
    /// No es un susto: no hay sonido, ni movimiento, ni aparición delante de la cámara.
    /// </summary>
    public class SiluetaQuieta : MonoBehaviour
    {
        [Tooltip("Visible al cargar la escena. Las demás esperan a que otra capa las muestre.")]
        public bool visibleAlEmpezar = true;
        [Tooltip("A partir de esta distancia, desaparece en cuanto Daniel deja de mirarla.")]
        public float desaparecerA = 20f;
        [Tooltip("A esta distancia desaparece aunque la esté mirando (nunca se llega a ella).")]
        public float nuncaMasCercaDe = 9f;

        Transform jugador;
        GameObject figura;
        Renderer[] renderers;

        void Start()
        {
            var walker = FindAnyObjectByType<EntornoWalker>();
            if (walker != null) jugador = walker.transform;
            if (transform.childCount > 0) figura = transform.GetChild(0).gameObject;
            if (figura != null) { renderers = figura.GetComponentsInChildren<Renderer>(true); figura.SetActive(visibleAlEmpezar); }
        }

        public void Mostrar() { if (figura != null) figura.SetActive(true); }

        void Update()
        {
            if (figura == null || jugador == null || !figura.activeSelf) return;
            float d2 = (jugador.position - transform.position).sqrMagnitude;
            if (d2 < nuncaMasCercaDe * nuncaMasCercaDe) { figura.SetActive(false); return; }
            if (d2 > desaparecerA * desaparecerA) return;
            foreach (var r in renderers) if (r != null && r.isVisible) return;   // mientras se la mire, sigue ahí
            figura.SetActive(false);
        }
    }
}
