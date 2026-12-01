using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Sonido
{
    /// <summary>
    /// Caja (en coordenadas locales de su objeto) que dice cómo suena el sitio cuando el oyente está dentro: casas de Valdara,
    /// la iglesia, un callejón, la boca de la mina... Lo añaden los constructores de escena de otros hilos (no hace falta
    /// collider). Si varias cajas contienen al oyente, gana la de mayor prioridad. Sin ninguna, SonidoInquietante decide
    /// por su cuenta (casa y torre del bosque, calles si existe «PUEBLO DE VALDARA», y si no, exterior).
    /// silenciaAmbiente: dentro, los grillos callan (zonas donde «algo» no deja cantar a nada).
    /// </summary>
    [DisallowMultipleComponent]
    public class EspacioSonoro : MonoBehaviour
    {
        public EspacioAcustico espacio = EspacioAcustico.CallesValdara;
        public Vector3 centro = Vector3.zero;
        public Vector3 tamano = new Vector3(10f, 5f, 10f);
        public int prioridad = 0;
        [Tooltip("Dentro, los grillos y el viento flojo se callan.")]
        public bool silenciaAmbiente;

        static readonly List<EspacioSonoro> todos = new List<EspacioSonoro>();
        public static IReadOnlyList<EspacioSonoro> Todos { get { return todos; } }

        void OnEnable() { if (!todos.Contains(this)) todos.Add(this); }
        void OnDisable() { todos.Remove(this); }

        public bool Contiene(Vector3 p)
        {
            Vector3 l = transform.InverseTransformPoint(p) - centro;
            Vector3 m = tamano * 0.5f;
            return Mathf.Abs(l.x) <= m.x && Mathf.Abs(l.y) <= m.y && Mathf.Abs(l.z) <= m.z;
        }

        /// <summary>La caja de más prioridad que contiene p, o null.</summary>
        public static EspacioSonoro En(Vector3 p)
        {
            EspacioSonoro mejor = null;
            for (int i = 0; i < todos.Count; i++)
            {
                var e = todos[i];
                if (e == null || !e.isActiveAndEnabled || !e.Contiene(p)) continue;
                if (mejor == null || e.prioridad > mejor.prioridad) mejor = e;
            }
            return mejor;
        }

        /// <summary>Atajo para constructores: crea la caja como hijo de «padre».</summary>
        public static EspacioSonoro Crear(Transform padre, string nombre, EspacioAcustico espacio, Vector3 centroLocal, Vector3 tamano, int prioridad = 0)
        {
            var go = new GameObject(nombre);
            if (padre != null) go.transform.SetParent(padre, false);
            var e = go.AddComponent<EspacioSonoro>();
            e.espacio = espacio; e.centro = centroLocal; e.tamano = tamano; e.prioridad = prioridad;
            return e;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.6f, 0.9f, 0.6f, 0.6f);
            Gizmos.DrawWireCube(centro, tamano);
        }
    }
}
