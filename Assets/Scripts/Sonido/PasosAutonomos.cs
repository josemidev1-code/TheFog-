using UnityEngine;
using TheFog.Entorno;

namespace TheFog.Sonido
{
    /// <summary>
    /// Pasos de Daniel donde no hay BosqueJuego que los dé (Valdara): misma zancada que el bosque (0,8 m andando, 1,55 m corriendo)
    /// y superficie por lo que pisa: terreno → grava, caja de cuartel → madera, lo demás (calles, aceras) → hormigón/piedra.
    /// </summary>
    public class PasosAutonomos : MonoBehaviour
    {
        public BosqueSonido sonido;
        CharacterController cc;
        Vector3 ultima;
        float andado;

        void Start()
        {
            cc = GetComponent<CharacterController>();
            ultima = transform.position;
        }

        void Update()
        {
            if (sonido == null || cc == null) return;
            Vector3 d = transform.position - ultima; d.y = 0f;
            ultima = transform.position;
            if (!cc.isGrounded || d.magnitude > 1f) return;
            andado += d.magnitude;
            float v = d.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            if (andado < Mathf.Lerp(0.8f, 1.55f, Mathf.InverseLerp(2.0f, 4.2f, v))) return;
            andado = 0f;
            sonido.Paso(Suelo(), Random.Range(0.4f, 0.52f));
        }

        BosqueSonido.Superficie Suelo()
        {
            var caja = EspacioSonoro.En(transform.position + Vector3.up * 0.9f);
            if (caja != null && caja.espacio == EspacioAcustico.Cuartel) return BosqueSonido.Superficie.Madera;
            RaycastHit h;
            if (Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out h, 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && h.collider is TerrainCollider) return BosqueSonido.Superficie.Grava;
            return BosqueSonido.Superficie.Hormigon;
        }
    }
}
