using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Vistas
{
    /// <summary>Lo que la ventana necesita saber de la escena para colocar las capas sobre la foto.</summary>
    public class EscenaVentana
    {
        public Camera cam;
        public Transform casa, furgoneta, torre;
        /// <summary>El porche (delante de la puerta) y hacia dónde se va al monte desde él (horizontal).</summary>
        public Vector3 porche, haciaMonte;
        /// <summary>La figura ya estaba puesta en 3D para la foto (el modelo de la silueta): no se pinta.</summary>
        public bool figuraEnEscena;
        public int semilla;
    }

    /// <summary>
    /// Hilo vistas 2: las capas de la ventana (VISTAS_E_INTERFAZ.md 2.1, ventana.json) que no existen en la escena,
    /// pintadas sobre la foto real del exterior: la niebla de la partida, la llovizna y las gotas, la escarcha, el cristal
    /// empañado, la mano marcada por fuera, la pegatina de la caja de ahorros, lo que ha quedado en el claro (huellas,
    /// manta, perro, lámpara, tejas, la marca de la furgoneta) y, desde el sábado, el convoy, el soldado y la linterna en la
    /// torre. Lo que está en el mundo (colocado con la cámara de la foto) va en su sitio: si no se ve desde la ventana, no
    /// se pinta. Encima de todo, el marco de la ventana y las cortinas, fuera de foco, y el reflejo de la bombilla.
    /// </summary>
    public static class CapasVentana
    {
        static readonly Color cNiebla = new Color(0.56f, 0.57f, 0.5f), cCalida = new Color(1f, 0.72f, 0.38f), cOscuro = new Color(0.04f, 0.045f, 0.04f);

        /// <summary>Pinta las capas pedidas (ids de ventana.json, ya con {hora}, {niebla4}…) sobre la foto, en orden.</summary>
        public static void Pintar(Lienzo l, EscenaVentana e, IList<string> capas, List<string> sinPintar)
        {
            var azar = new System.Random(e != null ? e.semilla : 1);
            bool empanado = false;
            foreach (string id in capas)
            {
                if (string.IsNullOrEmpty(id)) continue;
                bool hecho = true;
                if (id.StartsWith("ventana_niebla_")) { int n; int.TryParse(id.Substring(15), out n); Niebla(l, n); }
                else if (id == "ventana_porche_encendida") hecho = Porche(l, e);
                else if (id == "ventana_porche_apagada") { }
                else if (id == "ventana_tiempo_despejado") { }
                else if (id == "ventana_tiempo_llovizna") Llovizna(l, azar);
                else if (id == "ventana_tiempo_escarcha") Escarcha(l, e != null ? e.semilla : 3);
                else if (id == "ventana_tiempo_empanado" || id == "ventana_cristal_empanado") { if (!empanado) Empanado(l, azar); empanado = true; }
                else if (id == "ventana_cristal_mano") Mano(l, empanado);
                else if (id == "ventana_cristal_pegatina") Pegatina(l);
                else if (id == "ventana_claro_huellas") hecho = Huellas(l, e);
                else if (id == "ventana_claro_manta") hecho = Manta(l, e, false);
                else if (id == "ventana_claro_manta_doblada") hecho = Manta(l, e, true);
                else if (id == "ventana_claro_perro") hecho = Perro(l, e);
                else if (id == "ventana_claro_lampara") hecho = Lampara(l, e);
                else if (id == "ventana_claro_tejas") hecho = Tejas(l, e, azar);
                else if (id == "ventana_claro_furgoneta") hecho = MarcaFurgoneta(l, e);
                else if (id == "ventana_figura") { if (e == null || !e.figuraEnEscena) hecho = Figura(l, e); }
                else if (id == "ventana_figura_ido") { }
                else if (id == "ventana_sabado_convoy") Convoy(l);
                else if (id == "ventana_sabado_linterna") hecho = Linterna(l, e);
                else if (id == "ventana_sabado_soldado") hecho = Soldado(l, e);
                else hecho = false;
                if (!hecho && sinPintar != null) sinPintar.Add(id);
            }
            Marco(l);
        }

        // ------------------------------------------------------------ El aire y el cristal

        static void Niebla(Lienzo l, int nivel)
        {
            if (nivel <= 0) return;
            float fuerza = new[] { 0f, 0.18f, 0.34f, 0.55f, 0.78f }[Mathf.Clamp(nivel, 0, 4)];
            for (int y = 0; y < l.h; y++)
                for (int x = 0; x < l.w; x++)
                {
                    float abajo = Mathf.Clamp01((y / (float)l.h - 0.25f) / 0.6f);       // se pega al suelo
                    float n = Lienzo.Fractal(x * 0.025f, y * 0.06f, 77, 3);
                    float a = fuerza * (0.55f + abajo * 0.45f) * (0.75f + n * 0.5f);
                    l.Poner(x, y, cNiebla, Mathf.Clamp01(a));
                }
        }

        static void Llovizna(Lienzo l, System.Random r)
        {
            for (int i = 0; i < 160; i++)
            {
                float x = (float)r.NextDouble() * l.w, y = (float)r.NextDouble() * l.h;
                l.Linea(x, y, x - 1.5f, y + 5f, new Color(0.75f, 0.78f, 0.8f), 0.12f, 1f);
            }
            // Gotas en el cristal: cada una, un poco del mundo del revés (más clara abajo) y un borde oscuro.
            for (int i = 0; i < 38; i++)
            {
                float x = (float)r.NextDouble() * l.w, y = (float)r.NextDouble() * l.h, rad = 0.8f + (float)r.NextDouble() * 1.4f;
                l.Disco(x, y, rad + 0.5f, cOscuro, 0.35f);
                l.Disco(x, y, rad, new Color(0.7f, 0.72f, 0.72f), 0.45f);
                l.Escribir(Mathf.RoundToInt(x - rad * 0.4f), Mathf.RoundToInt(y - rad * 0.4f), new Color(0.95f, 0.95f, 0.92f, 1f));
                if (r.NextDouble() < 0.3) l.Linea(x, y + rad, x + 0.4f, y + rad + 4 + (float)r.NextDouble() * 9, new Color(0.65f, 0.68f, 0.68f), 0.25f, 1f);
            }
        }

        static void Escarcha(Lienzo l, int semilla)
        {
            for (int y = 0; y < l.h; y++)
                for (int x = 0; x < l.w; x++)
                {
                    float bx = Mathf.Min(x, l.w - 1 - x) / (float)l.w, by = Mathf.Min(y, l.h - 1 - y) / (float)l.h;
                    float borde = 1f - Mathf.Clamp01(Mathf.Min(bx * 5f, by * 3.5f));
                    float cristal = Lienzo.Fractal(x * 0.12f, y * 0.12f, semilla + 300, 4);
                    float a = Mathf.Clamp01((borde * 1.2f + cristal * 0.6f - 0.85f) * 2.2f);
                    if (a > 0f) l.Poner(x, y, new Color(0.84f, 0.88f, 0.92f), a * 0.85f);
                }
        }

        static void Empanado(Lienzo l, System.Random r)
        {
            l.Desenfocar(1);
            for (int y = 0; y < l.h; y++)
                for (int x = 0; x < l.w; x++)
                {
                    float n = Lienzo.Fractal(x * 0.04f, y * 0.04f, 900, 3);
                    float abajo = y / (float)l.h;
                    l.Poner(x, y, new Color(0.62f, 0.64f, 0.62f), 0.22f + n * 0.18f + abajo * 0.12f);
                }
            // Regueros: donde baja una gota, el cristal queda limpio (más oscuro que el vaho).
            for (int i = 0; i < 14; i++)
            {
                float x = (float)r.NextDouble() * l.w, y0 = (float)r.NextDouble() * l.h * 0.6f, largo = 10 + (float)r.NextDouble() * 50;
                for (float t = 0; t < largo; t += 1f)
                    l.Multiplicar(Mathf.RoundToInt(x + Mathf.Sin(t * 0.3f) * 0.6f), Mathf.RoundToInt(y0 + t), new Color(0.72f, 0.72f, 0.72f), 0.8f);
                l.Disco(x, y0 + largo, 1.1f, new Color(0.8f, 0.82f, 0.82f), 0.5f);
            }
        }

        /// <summary>Una mano apoyada por fuera, más pequeña que la de Daniel: vaho y grasa en forma de palma y dedos.</summary>
        static void Mano(Lienzo l, bool empanado)
        {
            float cx = l.w * 0.66f, cy = l.h * 0.58f, k = l.h / 180f;
            Color c = empanado ? new Color(0.25f, 0.27f, 0.26f) : new Color(0.8f, 0.8f, 0.76f);
            float a = empanado ? 0.4f : 0.16f;
            l.Elipse(cx, cy, 6.5f * k, 8f * k, c, a, 1.5f);
            float[] dx = { -6.5f, -3.2f, 0.3f, 3.6f }, largo = { 7f, 9f, 9.5f, 8f };
            for (int i = 0; i < 4; i++)
                l.Linea(cx + dx[i] * k, cy - 6f * k, cx + (dx[i] * 1.25f) * k, cy - (6f + largo[i]) * k, c, a, 2.6f * k);
            l.Linea(cx + 6f * k, cy - 1f * k, cx + 11f * k, cy - 7f * k, c, a, 2.6f * k);   // el pulgar
            // Arrastre: la mano bajó un poco al despegarse.
            for (int i = 1; i <= 4; i++) l.Linea(cx + (-5f + i * 2.4f) * k, cy + 7f * k, cx + (-5f + i * 2.4f) * k, cy + (10f + i) * k, c, a * 0.5f, 1.2f);
        }

        /// <summary>La pegatina de la caja de ahorros del abuelo, pegada por fuera: se ve del revés, por el lado del papel.</summary>
        static void Pegatina(Lienzo l)
        {
            float cx = l.w * 0.075f, cy = l.h * 0.86f, r = 7f * l.h / 180f;
            l.Disco(cx, cy, r + 0.8f, new Color(0.35f, 0.33f, 0.28f), 0.6f);
            l.Disco(cx, cy, r, new Color(0.78f, 0.74f, 0.62f), 0.92f);
            l.Anillo(cx, cy, r * 0.7f, 1.2f, new Color(0.6f, 0.25f, 0.2f), 0.35f);      // el aro rojo, que se transparenta
            l.Rect(cx - r * 0.5f, cy - 0.5f, r, 1, new Color(0.4f, 0.3f, 0.25f), 0.25f);
            l.Elipse(cx + r * 0.5f, cy - r * 0.6f, r * 0.35f, r * 0.2f, new Color(0.55f, 0.52f, 0.45f), 0.6f);   // la esquina despegada
        }

        // ------------------------------------------------------------ El claro (en su sitio)

        /// <summary>Punto del mundo en píxeles de la foto, con el tamaño en píxeles de un metro a esa distancia. false si no se ve.</summary>
        static bool Donde(Lienzo l, EscenaVentana e, Vector3 mundo, out Vector2 p, out float metro)
        {
            p = Vector2.zero; metro = 0f;
            if (e == null || e.cam == null) return false;
            Vector3 v = FotoEscena.EnFoto(e.cam, mundo);
            if (v.z <= 0.3f || v.x < -0.05f || v.x > 1.05f || v.y < -0.05f || v.y > 1.1f) return false;
            Vector3 v2 = FotoEscena.EnFoto(e.cam, mundo + Vector3.up);
            p = new Vector2(v.x * l.w, v.y * l.h);
            metro = Mathf.Abs(v.y - v2.y) * l.h;
            return true;
        }

        static bool Porche(Lienzo l, EscenaVentana e)
        {
            Vector2 p; float m;
            if (Donde(l, e, FotoEscena.Suelo(e.porche), out p, out m))
            {
                l.Elipse(p.x, p.y, m * 3.2f, m * 0.9f, cCalida, 0.22f, m * 1.5f);
                l.Elipse(p.x, p.y, m * 1.6f, m * 0.45f, cCalida, 0.18f, m);
                return true;
            }
            // El porche no entra en el encuadre: el charco de luz asoma por el borde de abajo.
            for (int y = 0; y < l.h; y++)
                for (int x = 0; x < l.w; x++)
                {
                    float k = Mathf.Clamp01(1f - (l.h - y) / (l.h * 0.25f)) * Mathf.Clamp01(1f - x / (l.w * 0.6f));
                    if (k > 0f) l.Poner(x, y, cCalida, k * k * 0.16f);
                }
            return true;
        }

        static Vector3 EnSendero(EscenaVentana e, float metros, float lado = 0f)
        {
            Vector3 dir = e.haciaMonte.sqrMagnitude > 0.01f ? e.haciaMonte.normalized : Vector3.forward;
            Vector3 lat = Vector3.Cross(Vector3.up, dir);
            return FotoEscena.Suelo(e.porche + dir * metros + lat * lado);
        }

        static bool Huellas(Lienzo l, EscenaVentana e)
        {
            if (e == null) return false;
            bool alguna = false;
            for (int i = 0; i < 16; i++)
            {
                float lado = (i % 2 == 0 ? -0.14f : 0.14f);
                Vector2 p; float m;
                if (!Donde(l, e, EnSendero(e, 1.2f + i * 0.75f, lado), out p, out m)) continue;
                alguna = true;
                l.Elipse(p.x, p.y, Mathf.Max(0.6f, m * 0.11f), Mathf.Max(0.5f, m * 0.05f), cOscuro, 0.55f, 0.6f);
            }
            return alguna;
        }

        static bool Manta(Lienzo l, EscenaVentana e, bool doblada)
        {
            if (e == null) return false;
            Vector2 p; float m;
            if (doblada)
            {
                if (!Donde(l, e, EnSendero(e, 1.6f, 0.6f), out p, out m)) return false;
                l.Rect(p.x - m * 0.3f, p.y - m * 0.14f, m * 0.6f, m * 0.18f, new Color(0.3f, 0.22f, 0.17f), 0.95f);
                l.Rect(p.x - m * 0.3f, p.y - m * 0.14f, m * 0.6f, Mathf.Max(1f, m * 0.03f), new Color(0.45f, 0.36f, 0.28f), 0.8f);
                l.Elipse(p.x + m * 0.05f, p.y - m * 0.17f, m * 0.12f, m * 0.07f, new Color(0.42f, 0.42f, 0.4f), 0.95f, 0.6f);   // la piedra
                return true;
            }
            Vector2 a, b; float ma, mb;
            if (!Donde(l, e, EnSendero(e, 7f, 0.2f), out a, out ma) || !Donde(l, e, EnSendero(e, 9.5f, -0.1f), out b, out mb)) return false;
            // Estirada hacia el monte, como si la hubiera llevado alguien a rastras.
            for (float t = 0; t <= 1f; t += 0.05f)
            {
                Vector2 q = Vector2.Lerp(a, b, t);
                float mm = Mathf.Lerp(ma, mb, t);
                l.Elipse(q.x, q.y, mm * 0.35f * (1f - t * 0.5f), mm * 0.07f, new Color(0.24f, 0.18f, 0.14f), 0.9f, 0.6f);
            }
            return true;
        }

        static bool Perro(Lienzo l, EscenaVentana e)
        {
            if (e == null) return false;
            Vector3 donde = e.furgoneta != null ? FotoEscena.Suelo(e.furgoneta.position + (e.porche - e.furgoneta.position).normalized * 2.2f) : EnSendero(e, 6f, 2f);
            Vector2 p; float m;
            if (!Donde(l, e, donde, out p, out m)) return false;
            // De perfil, quieto, la cabeza hacia el sendero.
            float u = Mathf.Max(0.5f, m);
            l.Elipse(p.x, p.y - u * 0.45f, u * 0.38f, u * 0.13f, cOscuro, 0.95f, 0.5f);
            l.Linea(p.x - u * 0.3f, p.y - u * 0.4f, p.x - u * 0.32f, p.y, cOscuro, 0.95f, Mathf.Max(1f, u * 0.06f));
            l.Linea(p.x + u * 0.28f, p.y - u * 0.4f, p.x + u * 0.3f, p.y, cOscuro, 0.95f, Mathf.Max(1f, u * 0.06f));
            l.Linea(p.x + u * 0.33f, p.y - u * 0.5f, p.x + u * 0.48f, p.y - u * 0.7f, cOscuro, 0.95f, Mathf.Max(1f, u * 0.1f));
            l.Elipse(p.x + u * 0.52f, p.y - u * 0.72f, u * 0.1f, u * 0.07f, cOscuro, 0.95f, 0.5f);
            l.Linea(p.x - u * 0.38f, p.y - u * 0.5f, p.x - u * 0.5f, p.y - u * 0.3f, cOscuro, 0.9f, Mathf.Max(1f, u * 0.04f));
            return true;
        }

        static bool Lampara(Lienzo l, EscenaVentana e)
        {
            if (e == null) return false;
            Vector2 p; float m;
            if (!Donde(l, e, FotoEscena.Suelo(e.porche) + Vector3.up * 0.25f, out p, out m)) return false;
            l.Disco(p.x, p.y, Mathf.Max(3f, m * 0.6f), cCalida, 0.12f, Mathf.Max(2f, m * 0.5f));
            l.Disco(p.x, p.y, Mathf.Max(0.8f, m * 0.08f), new Color(1f, 0.9f, 0.6f), 1f, 0.5f);
            return true;
        }

        static bool Tejas(Lienzo l, EscenaVentana e, System.Random r)
        {
            if (e == null || e.casa == null) return false;
            bool alguna = false;
            for (int i = 0; i < 5; i++)
            {
                Vector3 w = FotoEscena.Suelo(e.porche + Quaternion.Euler(0f, -40f + i * 22f, 0f) * (e.haciaMonte.normalized * (1.2f + (float)r.NextDouble() * 1.6f)));
                Vector2 p; float m;
                if (!Donde(l, e, w, out p, out m)) continue;
                alguna = true;
                l.Rect(p.x - m * 0.12f, p.y - m * 0.03f, Mathf.Max(1f, m * 0.24f), Mathf.Max(1f, m * 0.06f), new Color(0.32f, 0.16f, 0.12f), 0.9f);
            }
            return alguna;
        }

        static bool MarcaFurgoneta(Lienzo l, EscenaVentana e)
        {
            if (e == null || e.furgoneta == null) return false;
            Vector2 p; float m;
            if (!Donde(l, e, e.furgoneta.position + Vector3.up * 0.55f, out p, out m)) return false;
            // Un arañazo claro y una abolladura oscura en el frontal.
            l.Linea(p.x - m * 0.25f, p.y - m * 0.05f, p.x + m * 0.15f, p.y + m * 0.04f, new Color(0.75f, 0.72f, 0.66f), 0.7f, 1f);
            l.Elipse(p.x, p.y + m * 0.02f, m * 0.12f, m * 0.06f, cOscuro, 0.45f, 0.6f);
            return true;
        }

        /// <summary>Si no hay modelo de silueta en la escena: una figura quieta, oscura, en el límite del claro, medio comida por la niebla.</summary>
        static bool Figura(Lienzo l, EscenaVentana e)
        {
            Vector2 p; float m;
            if (e == null || !Donde(l, e, EnSendero(e, 17f, 3.5f), out p, out m)) return false;
            float u = Mathf.Max(3f, m);
            Color c = new Color(0.035f, 0.04f, 0.035f);
            l.Elipse(p.x, p.y - u * 0.55f, u * 0.17f, u * 0.5f, c, 0.85f, 0.8f);        // cuerpo
            l.Elipse(p.x + u * 0.03f, p.y - u * 1.18f, u * 0.09f, u * 0.11f, c, 0.85f, 0.6f);   // la cabeza, algo ladeada
            l.Elipse(p.x, p.y - u * 0.95f, u * 0.2f, u * 0.08f, c, 0.8f, 0.6f);        // hombros
            // La niebla se la come por abajo.
            for (int y = Mathf.RoundToInt(p.y - u * 0.4f); y <= Mathf.RoundToInt(p.y + 1); y++)
                for (int x = Mathf.RoundToInt(p.x - u * 0.3f); x <= Mathf.RoundToInt(p.x + u * 0.3f); x++)
                    l.Poner(x, y, cNiebla, Mathf.Clamp01((y - (p.y - u * 0.4f)) / (u * 0.4f)) * 0.7f);
            return true;
        }

        static void Convoy(Lienzo l)
        {
            float y = l.h * 0.43f;
            for (int i = 0; i < 7; i++)
            {
                float x = l.w * (0.52f + i * 0.045f);
                float yy = y + i * 0.6f;
                l.Disco(x, yy, 3.5f, new Color(1f, 0.92f, 0.75f), 0.08f, 3f);
                l.Escribir(Mathf.RoundToInt(x - 1), Mathf.RoundToInt(yy), new Color(1f, 0.95f, 0.8f, 1f));
                l.Escribir(Mathf.RoundToInt(x + 1), Mathf.RoundToInt(yy), new Color(1f, 0.95f, 0.8f, 1f));
            }
        }

        static bool Linterna(Lienzo l, EscenaVentana e)
        {
            if (e == null || e.torre == null) return false;
            Vector2 p; float m;
            if (!Donde(l, e, e.torre.position + Vector3.up * 18.6f, out p, out m)) return false;
            l.Disco(p.x, p.y, Mathf.Max(2.5f, m * 1.2f), new Color(1f, 0.9f, 0.65f), 0.12f, 2f);
            l.Escribir(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), new Color(1f, 0.95f, 0.8f, 1f));
            return true;
        }

        static bool Soldado(Lienzo l, EscenaVentana e)
        {
            if (e == null || e.torre == null) return false;
            Vector2 p; float m;
            if (!Donde(l, e, FotoEscena.Suelo(e.torre.position + (e.porche - e.torre.position).normalized * 3f), out p, out m)) return false;
            float u = Mathf.Max(2f, m);
            l.Elipse(p.x, p.y - u * 0.55f, u * 0.16f, u * 0.5f, cOscuro, 0.9f, 0.5f);
            l.Elipse(p.x, p.y - u * 1.15f, u * 0.1f, u * 0.08f, cOscuro, 0.9f, 0.5f);     // la gorra
            l.Disco(p.x + u * 0.12f, p.y - u * 1.0f, Mathf.Max(0.6f, u * 0.03f), new Color(1f, 0.5f, 0.2f), 0.9f, 0.4f);   // la brasa
            return true;
        }

        // ------------------------------------------------------------ El marco

        /// <summary>El marco de madera y la cruceta, fuera de foco, con la luz de la bombilla por el canto; las cortinas a los lados.</summary>
        static void Marco(Lienzo l)
        {
            float k = l.h / 180f;
            Color madera = new Color(0.13f, 0.085f, 0.055f), canto = new Color(0.5f, 0.32f, 0.18f);
            int borde = Mathf.RoundToInt(9 * k), cruz = Mathf.RoundToInt(4 * k);
            int cx = Mathf.RoundToInt(l.w * 0.5f), cy = Mathf.RoundToInt(l.h * 0.46f);
            // Fuera de foco: bordes con caída suave.
            for (int y = 0; y < l.h; y++)
                for (int x = 0; x < l.w; x++)
                {
                    float d = Mathf.Min(Mathf.Min(x, l.w - 1 - x), Mathf.Min(y, l.h - 1 - y));
                    float aMarco = Mathf.Clamp01((borde + 1.5f - d) / 3f);
                    float aCruz = Mathf.Max(Mathf.Clamp01((cruz * 0.5f + 1.5f - Mathf.Abs(x - cx)) / 3f), Mathf.Clamp01((cruz * 0.5f + 1.5f - Mathf.Abs(y - cy)) / 3f));
                    float a = Mathf.Max(aMarco, aCruz);
                    if (a > 0f)
                    {
                        float veta = Lienzo.Fractal(x * 0.08f, y * 0.5f, 5, 2);
                        l.Poner(x, y, madera * (0.8f + veta * 0.5f), a);
                        // El canto que mira a la bombilla (izquierda), algo encendido.
                        bool cantoIzq = (Mathf.Abs(x - (cx - cruz * 0.5f)) < 1.2f && Mathf.Abs(y - cy) > cruz) || Mathf.Abs(y - (cy - cruz * 0.5f)) < 1.2f && Mathf.Abs(x - cx) > cruz;
                        if (cantoIzq) l.Poner(x, y, canto, 0.35f);
                    }
                }
            // Las cortinas, a los lados, con sus pliegues.
            for (int lado = 0; lado < 2; lado++)
            {
                int ancho = Mathf.RoundToInt(l.w * 0.075f);
                for (int y = 0; y < l.h; y++)
                    for (int i = 0; i < ancho + 4; i++)
                    {
                        int x = lado == 0 ? i : l.w - 1 - i;
                        float onda = Mathf.Sin((i + y * 0.04f) * 0.75f) * 0.5f + 0.5f;
                        float a = Mathf.Clamp01((ancho + 2 - i - Mathf.Sin(y * 0.05f) * 2f) / 3f);
                        Color c = Color.Lerp(new Color(0.12f, 0.1f, 0.07f), new Color(0.38f, 0.3f, 0.2f), onda * (lado == 0 ? 1f : 0.55f));
                        l.Poner(x, y, c, a);
                    }
            }
            // El reflejo de la bombilla en el cristal, arriba a la izquierda: dentro siempre hay algo de luz.
            l.Elipse(l.w * 0.3f, l.h * 0.25f, l.w * 0.14f, l.h * 0.12f, new Color(1f, 0.8f, 0.5f), 0.05f, l.h * 0.12f);
            l.Vineta(0.45f, 0.6f);
        }
    }
}
