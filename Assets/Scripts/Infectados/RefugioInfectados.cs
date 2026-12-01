using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Infectados
{
    public enum TipoRefugio { Furgoneta, Iglesia, Cabana, Otro }

    /// <summary>
    /// Un sitio donde los cazadores no entran: la furgoneta, la iglesia (con sus velas), la cabaña con la puerta cerrada.
    /// Si Daniel está dentro del radio, los cazadores retroceden y el director anota cómo se libró
    /// (librado_cazador_furgoneta / _iglesia / _cabana / _otro). DirectorCazadores lo pone solo en los objetos que se
    /// llaman «Furgoneta» e «Iglesia» si no lo llevan ya; también se puede poner a mano.
    /// </summary>
    [DisallowMultipleComponent]
    public class RefugioInfectados : MonoBehaviour
    {
        public TipoRefugio tipo = TipoRefugio.Otro;
        [Tooltip("Radio (m) alrededor del centro.")]
        public float radio = 2f;
        [Tooltip("Centro respecto al objeto. Si se deja en cero y hay modelos debajo, se usa el centro de sus mallas.")]
        public Vector3 centroLocal = Vector3.zero;

        static readonly List<RefugioInfectados> todos = new List<RefugioInfectados>();
        Vector3 centroMundo;
        bool centroCalculado;

        void OnEnable() { if (!todos.Contains(this)) todos.Add(this); centroCalculado = false; }
        void OnDisable() { todos.Remove(this); }

        public Vector3 Centro
        {
            get
            {
                if (centroLocal != Vector3.zero) return transform.TransformPoint(centroLocal);
                if (!centroCalculado)
                {
                    centroCalculado = true;
                    centroMundo = transform.position;
                    var rs = GetComponentsInChildren<Renderer>();
                    if (rs.Length > 0)
                    {
                        var b = rs[0].bounds;
                        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                        centroMundo = b.center;
                    }
                }
                return centroMundo;
            }
        }

        public bool Contiene(Vector3 p)
        {
            Vector3 c = Centro;
            float dx = p.x - c.x, dz = p.z - c.z;
            return dx * dx + dz * dz <= radio * radio && Mathf.Abs(p.y - c.y) < 4f;
        }

        /// <summary>El refugio en el que está este punto, o null.</summary>
        public static RefugioInfectados En(Vector3 p)
        {
            for (int i = 0; i < todos.Count; i++)
                if (todos[i] != null && todos[i].isActiveAndEnabled && todos[i].Contiene(p)) return todos[i];
            return null;
        }

        /// <summary>Pone un refugio en el objeto con ese nombre, si existe y no lo tiene. El radio de la iglesia sale de sus mallas.</summary>
        public static RefugioInfectados Asegurar(string nombre, TipoRefugio tipo, float radio)
        {
            var go = GameObject.Find(nombre);
            if (go == null) return null;
            var r = go.GetComponent<RefugioInfectados>();
            if (r != null) return r;
            r = go.AddComponent<RefugioInfectados>();
            r.tipo = tipo;
            r.radio = radio;
            if (radio <= 0f)
            {
                var rs = go.GetComponentsInChildren<Renderer>();
                if (rs.Length > 0)
                {
                    var b = rs[0].bounds;
                    for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                    r.radio = Mathf.Max(2f, Mathf.Min(b.extents.x, b.extents.z));
                }
                else r.radio = 4f;
            }
            return r;
        }
    }
}
