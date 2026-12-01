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

        // Hilo fauna: los sueltos que ahora hace sonar la vida del lugar (TheFog.Fauna), para no oírlos dos veces.
        public static readonly HashSet<string> Cedidos = new HashSet<string>();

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
                    if (Cedidos.Contains(q.id)) continue;                         // Hilo fauna: lo hace sonar la vida del lugar
                    if (q.id == "tarareo_lejano" && d < 12f) continue;           // se calla si te acercas
                    // Hilo sonido y silencio: los sueltos del pueblo son inquietantes: los concede el director (uno cada
                    // 90–180 s entre todos, nunca dos del mismo tipo seguidos, ninguno repetido antes de 10 minutos).
                    if (!Silencio.Pedir(TipoDe(q.id), q.id)) { q.proximo = Time.time + Random.Range(15f, 30f); continue; }
                    SonidoAmbiente.Reproducir(q.id, q.t.position);
                }
                // El tarareo que ya suena se corta si Daniel se acerca (como las siluetas, que no están cuando llegas).
                for (int i = 0; i < puntos.Count; i++)
                    if (puntos[i].t != null && puntos[i].id == "tarareo_lejano" && Vector3.Distance(p, puntos[i].t.position) < 12f)
                        SonidoAmbiente.Parar("tarareo_lejano");
            }
            catch (System.Exception x) { Debug.LogWarning("[Sonido] Puntos de ambiente: " + x.Message); enabled = false; }
        }

        /// <summary>Hilo sonido y silencio: la familia de cada punto suelto, para no oír dos del mismo tipo seguidos.</summary>
        static string TipoDe(string id)
        {
            switch (id)
            {
                case "persiana": case "puerta_batiendo": return "golpe";
                case "pasos_esquina": return "paso";
                case "tarareo_lejano": return "tarareo";
                case "perro_lejano": return "perro";
                case "campanario_viento": return "campana";
                default: return id;
            }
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
