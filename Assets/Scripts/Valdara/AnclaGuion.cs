using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Valdara
{
    /// <summary>
    /// Punto con nombre del pueblo para el guion (dónde aparece alguien, dónde empieza una escena, a dónde mira la
    /// cámara). No hace nada por sí mismo: otro sistema lo busca por <see cref="id"/> o por el nombre del objeto
    /// («Ancla Plaza», «Ancla Bar»…). La posición está a ras de suelo y el eje Z apunta a lo que hay que mirar.
    /// </summary>
    [DisallowMultipleComponent]
    public class AnclaGuion : MonoBehaviour
    {
        [Tooltip("llegada_furgoneta, puerta_vecino, dispensario, zona_acordonada, bar, plaza")]
        public string id;

        static readonly List<AnclaGuion> todas = new List<AnclaGuion>();
        public static IReadOnlyList<AnclaGuion> Todas => todas;

        void OnEnable() { if (!todas.Contains(this)) todas.Add(this); }
        void OnDisable() { todas.Remove(this); }

        public static AnclaGuion Buscar(string id)
        {
            foreach (var a in todas) if (a != null && a.id == id) return a;
            return null;
        }

        void OnDrawGizmos()
        {
            var p = transform.position;
            Gizmos.color = new Color(1f, 0.75f, 0.3f);
            Gizmos.DrawWireSphere(p + Vector3.up * 0.1f, 0.4f);
            Gizmos.DrawLine(p + Vector3.up * 0.1f, p + Vector3.up * 0.1f + transform.forward * 1.2f);
            Gizmos.DrawLine(p, p + Vector3.up * 1.8f);
        }
    }
}
