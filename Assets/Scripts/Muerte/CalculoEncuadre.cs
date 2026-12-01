using UnityEngine;

namespace TheFog.Muerte
{
    /// <summary>
    /// Dónde se pone la cámara de la toma fija. Si existe en la escena un objeto con el nombre de encuadre.punto, se usa
    /// su posición y giro (y su Camera, si tiene, para el campo de visión). Si no, se calcula desde los ojos de Daniel
    /// (Camera.main o el objeto «Daniel») según el tipo. La cámara nunca atraviesa paredes: se acerca hasta el obstáculo.
    /// Daniel no tiene cuerpo visible: la toma enseña el sitio donde estaba, no a él. Es a propósito.
    /// </summary>
    public static class CalculoEncuadre
    {
        const float AlturaOjos = 1.6f;

        public static void Calcular(EncuadreMuerte e, out Vector3 pos, out Quaternion rot, out float campo)
        {
            if (e == null) e = new EncuadreMuerte();
            campo = e.campo > 1f ? e.campo : 50f;

            if (!string.IsNullOrEmpty(e.punto))
            {
                var p = GameObject.Find(e.punto);
                if (p != null)
                {
                    pos = p.transform.position; rot = p.transform.rotation;
                    var c = p.GetComponent<Camera>();
                    if (c != null) campo = c.fieldOfView;
                    return;
                }
            }

            Vector3 ojo; Quaternion mirada;
            Referencia(out ojo, out mirada);
            Vector3 frente = mirada * Vector3.forward; frente.y = 0f;
            if (frente.sqrMagnitude < 0.001f) frente = Vector3.forward;
            frente.Normalize();
            Vector3 pies = ojo - Vector3.up * AlturaOjos;
            Vector3 dir = Quaternion.Euler(0f, e.giro, 0f) * frente;
            Vector3 objetivo;

            switch ((e.tipo ?? "").ToLowerInvariant())
            {
                case "mirada":
                    pos = ojo; objetivo = ojo + (mirada * Vector3.forward) * 5f;
                    break;
                case "contra":
                    objetivo = ojo;
                    pos = Libre(ojo, dir, e.distancia) + Vector3.up * (e.altura - AlturaOjos);
                    break;
                case "suelo":
                    objetivo = pies + Vector3.up * 0.25f;
                    pos = Libre(objetivo, dir, e.distancia);
                    pos.y = pies.y + Mathf.Max(0.1f, e.altura);
                    break;
                case "cenital":
                    objetivo = pies;
                    pos = Libre(pies + Vector3.up * 0.2f, Vector3.up, e.distancia);
                    pos += dir * 0.01f;   // evita la mirada exactamente vertical
                    break;
                case "lejos":
                    {
                        objetivo = pies + Vector3.up * 1.0f;
                        Vector3 d = Quaternion.Euler(0f, 180f, 0f) * dir;
                        pos = Libre(objetivo, d, e.distancia);
                        pos.y = Suelo(pos, pies.y) + e.altura;
                        break;
                    }
                default: // "nuca"
                    objetivo = ojo + frente * 6f;
                    pos = Libre(ojo, -dir, e.distancia) + Vector3.up * (e.altura - AlturaOjos + 0.5f);
                    break;
            }

            Vector3 ver = objetivo - pos;
            if (ver.sqrMagnitude < 0.0001f) ver = frente;
            Vector3 arriba = Mathf.Abs(Vector3.Dot(ver.normalized, Vector3.up)) > 0.98f ? frente : Vector3.up;
            rot = Quaternion.LookRotation(ver, arriba) * Quaternion.Euler(0f, 0f, e.inclinacion);
        }

        /// <summary>Ojos y mirada de Daniel: la cámara principal, o el objeto «Daniel», o el origen.</summary>
        public static void Referencia(out Vector3 ojo, out Quaternion mirada)
        {
            var cam = Camera.main;
            if (cam != null) { ojo = cam.transform.position; mirada = cam.transform.rotation; return; }
            var d = GameObject.Find("Daniel");
            if (d != null) { ojo = d.transform.position + Vector3.up * AlturaOjos; mirada = d.transform.rotation; return; }
            ojo = Vector3.up * AlturaOjos; mirada = Quaternion.identity;
        }

        /// <summary>Punto a «distancia» de «desde» en la dirección dada, parando 25 cm antes del primer obstáculo.</summary>
        static Vector3 Libre(Vector3 desde, Vector3 dir, float distancia)
        {
            if (distancia <= 0f) return desde;
            dir.Normalize();
            RaycastHit hit;
            if (Physics.Raycast(desde, dir, out hit, distancia, ~0, QueryTriggerInteraction.Ignore))
                return desde + dir * Mathf.Max(0.2f, hit.distance - 0.25f);
            return desde + dir * distancia;
        }

        /// <summary>Altura del suelo bajo un punto (o la de reserva si no hay nada debajo).</summary>
        static float Suelo(Vector3 p, float reserva)
        {
            RaycastHit hit;
            if (Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out hit, 80f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point.y;
            return reserva;
        }
    }
}
