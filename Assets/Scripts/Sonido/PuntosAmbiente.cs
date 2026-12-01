using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace TheFog.Sonido
{
    /// <summary>
    /// Hace sonar los PuntoSonido del mapa (componente del hilo de Valdara) sin depender de su código: los lee por reflexión
    /// (campos id, bucle, intervalo, distanciaMax, volumen). Bucles: siempre puestos. Sueltos: cada «intervalo» segundos,
    /// solo si el jugador está a menos de distanciaMax. El tarareo lejano se corta si el jugador se acerca a menos de 12 m.
    /// </summary>
    public class PuntosAmbiente : MonoBehaviour
    {
        class Punto
        {
            public Transform t;
            public string id;
            public bool bucle;
            public Vector2 intervalo;
            public float distancia, volumen, proximo;
            public bool puesto;
        }

        readonly List<Punto> puntos = new List<Punto>();
        float tBuscar;

        void Update()
        {
            try
            {
                if (Time.time >= tBuscar) { tBuscar = Time.time + 10f; Buscar(); }
                var s = SonidoInquietante.Instancia;
                if (s == null) return;
                Vector3 p = s.Pies();
                for (int i = 0; i < puntos.Count; i++)
                {
                    var q = puntos[i];
                    if (q.t == null) continue;
                    float d = Vector3.Distance(p, q.t.position);
                    if (q.bucle)
                    {
                        if (!q.puesto) { q.puesto = SonidoAmbiente.Reproducir(q.id, q.t.position); }
                        continue;
                    }
                    if (Time.time < q.proximo) continue;
                    q.proximo = Time.time + Random.Range(Mathf.Max(5f, q.intervalo.x), Mathf.Max(q.intervalo.x + 1f, q.intervalo.y));
                    if (d > q.distancia) continue;
                    if (q.id == "tarareo_lejano" && d < 12f) continue;           // se calla si te acercas
                    SonidoAmbiente.Reproducir(q.id, q.t.position);
                }
                // El tarareo que ya suena se corta si Daniel se acerca (como las siluetas, que no están cuando llegas).
                for (int i = 0; i < puntos.Count; i++)
                    if (puntos[i].t != null && puntos[i].id == "tarareo_lejano" && Vector3.Distance(p, puntos[i].t.position) < 12f)
                        SonidoAmbiente.Parar("tarareo_lejano");
            }
            catch (System.Exception x) { Debug.LogWarning("[Sonido] Puntos de ambiente: " + x.Message); enabled = false; }
        }

        void Buscar()
        {
            var todos = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < todos.Length; i++)
            {
                var m = todos[i];
                if (m == null || m.GetType().Name != "PuntoSonido") continue;
                bool ya = false;
                for (int k = 0; k < puntos.Count; k++) if (puntos[k].t == m.transform) { ya = true; break; }
                if (ya) continue;
                var q = new Punto();
                q.t = m.transform;
                q.id = SonidoAmbiente.Normalizar(Leer(m, "id", m.name));
                q.bucle = Leer(m, "bucle", false);
                q.intervalo = Leer(m, "intervalo", new Vector2(40f, 120f));
                q.distancia = Leer(m, "distanciaMax", 25f);
                q.volumen = Leer(m, "volumen", 0.5f);
                q.proximo = Time.time + Random.Range(5f, Mathf.Max(6f, q.intervalo.x));
                puntos.Add(q);
            }
        }

        static T Leer<T>(object o, string campo, T porDefecto)
        {
            var f = o.GetType().GetField(campo, BindingFlags.Public | BindingFlags.Instance);
            if (f == null || !(f.GetValue(o) is T)) return porDefecto;
            return (T)f.GetValue(o);
        }
    }
}
