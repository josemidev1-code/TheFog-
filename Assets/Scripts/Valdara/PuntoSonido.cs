using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Valdara
{
    /// <summary>
    /// Sitio con nombre para un sonido ambiental del pueblo («Sonido Radio casa», «Sonido Perro lejano»…). No suena:
    /// solo dice dónde y cómo. La capa de audio lo busca por <see cref="id"/> y le pone su AudioSource.
    /// Criterio (docs CALIDAD.md, sección 3): el silencio es la base; estos sonidos son escasos y casi normales.
    /// </summary>
    [DisallowMultipleComponent]
    public class PuntoSonido : MonoBehaviour
    {
        [Tooltip("radio_casa, perro_lejano, persiana, puerta_batiendo, fuente_goteo, pasos_esquina, campanario_viento, generador_dispensario")]
        public string id;
        [Tooltip("true = en bucle (radio, goteo); false = suelta, de vez en cuando (persiana, perro, pasos).")]
        public bool bucle;
        [Tooltip("Segundos entre dos veces, para los sonidos sueltos (mínimo y máximo).")]
        public Vector2 intervalo = new Vector2(40f, 120f);
        [Tooltip("Distancia a la que deja de oírse, en metros.")]
        public float distanciaMax = 25f;
        [Range(0f, 1f)] public float volumen = 0.5f;
        [Tooltip("Para la capa de audio: qué debe sonar y por qué inquieta. No lo ve el jugador.")]
        [TextArea] public string notas;

        static readonly List<PuntoSonido> todos = new List<PuntoSonido>();
        public static IReadOnlyList<PuntoSonido> Todos => todos;

        void OnEnable() { if (!todos.Contains(this)) todos.Add(this); }
        void OnDisable() { todos.Remove(this); }

        public static PuntoSonido Buscar(string id)
        {
            foreach (var s in todos) if (s != null && s.id == id) return s;
            return null;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.45f, 0.75f, 1f);
            Gizmos.DrawWireSphere(transform.position, 0.3f);
            Gizmos.color = new Color(0.45f, 0.75f, 1f, 0.15f);
            Gizmos.DrawWireSphere(transform.position, distanciaMax);
        }
    }
}
