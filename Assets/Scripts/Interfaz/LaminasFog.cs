using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Interfaz
{
    /// <summary>
    /// Láminas de la interfaz (hilo interfaces 2): imágenes pintadas de una pieza —el mapa a lápiz, la libreta abierta, los
    /// papeles, la carcasa de la tablet, el walkie, las piezas del HUD— en vez de rectángulos dibujados por código.
    ///
    /// Las genera tools/laminas/ (taller.py y un guion por lámina) y se guardan en Resources/UI/laminas/ como PNG crudo con
    /// extensión .bytes, igual que el resto del kit (así no dependen del importador de texturas de Unity). A diferencia del
    /// kit de píxel, están pintadas en «px1080»: píxeles de una pantalla de 1080 de alto. Se dibujan con filtro bilineal y
    /// multiplicadas por <see cref="Escala"/>, de modo que a 1080p salen 1:1 y a 720p o 1440p se reducen o amplían suaves.
    ///
    /// Nada de aquí lanza una excepción: si falta una lámina se devuelve null/false y quien dibuja usa su respaldo de antes.
    /// </summary>
    public static class LaminasFog
    {
        public const string Carpeta = "UI/laminas/";

        static readonly Dictionary<string, Texture2D> texturas = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, object> datos = new Dictionary<string, object>();
        static readonly HashSet<string> avisadas = new HashSet<string>();

        /// <summary>Píxeles de pantalla por cada px1080 de lámina.</summary>
        public static float Escala { get { return Screen.height / 1080f; } }

        /// <summary>"mapa_monte" → la textura de Resources/UI/laminas/mapa_monte.bytes (bilineal, sin repetir); null si falta.</summary>
        public static Texture2D Textura(string nombre)
        {
            if (string.IsNullOrEmpty(nombre)) return null;
            Texture2D t;
            if (texturas.TryGetValue(nombre, out t))
            {
                if (t != null || avisadas.Contains(nombre)) return t;
                texturas.Remove(nombre);          // la destruyeron por fuera (cambio de escena): se vuelve a cargar
            }
            t = null;
            try
            {
                var crudo = Resources.Load<TextAsset>(Carpeta + nombre);
                if (crudo != null)
                {
                    t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    t.name = "lamina:" + nombre;
                    t.hideFlags = HideFlags.HideAndDontSave;
                    if (t.LoadImage(crudo.bytes))
                    {
                        t.filterMode = FilterMode.Bilinear;
                        t.wrapMode = TextureWrapMode.Clamp;
                    }
                    else { Destruir(t); t = null; }
                }
            }
            catch (System.Exception ex)
            {
                if (t != null) Destruir(t);
                t = null;
                Debug.LogWarning("[Interfaz] No se pudo leer la lámina «" + nombre + "»: " + ex.Message);
            }
            if (t == null && avisadas.Add(nombre))
                Debug.LogWarning("[Interfaz] Falta la lámina Resources/" + Carpeta + nombre + ".bytes: se dibuja el respaldo de antes.");
            texturas[nombre] = t;
            return t;
        }

        public static bool Hay(string nombre) { return Textura(nombre) != null; }

        /// <summary>
        /// Los datos que acompañan a una lámina (Resources/UI/laminas/&lt;nombre&gt;.json), leídos con JsonUtility. El nombre no
        /// puede coincidir con el de la imagen (Resources no distingue extensiones): por eso «mapa_monte_datos». null si falta.
        /// </summary>
        public static T Datos<T>(string nombre) where T : class
        {
            object o;
            if (datos.TryGetValue(nombre, out o)) return o as T;
            T res = null;
            try
            {
                var texto = Resources.Load<TextAsset>(Carpeta + nombre);
                if (texto != null) res = JsonUtility.FromJson<T>(texto.text);
            }
            catch (System.Exception ex)
            {
                res = null;
                Debug.LogWarning("[Interfaz] No se pudieron leer los datos de lámina «" + nombre + "»: " + ex.Message);
            }
            datos[nombre] = res;
            return res;
        }

        /// <summary>Rectángulo de la lámina con su centro en (cx, cy), a la escala de pantalla por «k».</summary>
        public static Rect Centrada(Texture2D t, float cx, float cy, float k = 1f)
        {
            float w = t.width * Escala * k, h = t.height * Escala * k;
            return new Rect(Mathf.Round(cx - w * 0.5f), Mathf.Round(cy - h * 0.5f), Mathf.Round(w), Mathf.Round(h));
        }

        /// <summary>Rectángulo de la lámina con la esquina superior izquierda en (x, y).</summary>
        public static Rect En(Texture2D t, float x, float y, float k = 1f)
        {
            return new Rect(Mathf.Round(x), Mathf.Round(y), Mathf.Round(t.width * Escala * k), Mathf.Round(t.height * Escala * k));
        }

        /// <summary>Dibuja la lámina estirada al rectángulo. false si falta (quien llama pinta su respaldo).</summary>
        public static bool Dibujar(string nombre, Rect r, float alfa = 1f)
        {
            return Dibujar(nombre, r, new Color(1f, 1f, 1f, alfa));
        }

        public static bool Dibujar(string nombre, Rect r, Color tinte)
        {
            var t = Textura(nombre);
            if (t == null) return false;
            if (tinte.a <= 0.003f) return true;
            Color antes = GUI.color;
            GUI.color = tinte;
            GUI.DrawTexture(r, t, ScaleMode.StretchToFill, true);
            GUI.color = antes;
            return true;
        }

        /// <summary>Un trozo de la lámina (en px de la imagen, origen arriba a la izquierda) estirado al rectángulo.</summary>
        public static bool Trozo(string nombre, Rect r, Rect px, Color tinte)
        {
            var t = Textura(nombre);
            if (t == null) return false;
            Color antes = GUI.color;
            GUI.color = tinte;
            // Las coordenadas de textura de IMGUI tienen el origen abajo.
            var uv = new Rect(px.x / t.width, 1f - (px.y + px.height) / t.height, px.width / t.width, px.height / t.height);
            GUI.DrawTextureWithTexCoords(r, t, uv, true);
            GUI.color = antes;
            return true;
        }

        /// <summary>Aire que llevan alrededor las láminas de hoja y de libreta para su sombra (px de la imagen; tools/laminas/papeles.py).</summary>
        public const float MargenHoja = 48f;

        /// <summary>
        /// Una hoja de papel a 9 cortes: «r» es el papel; la sombra de la lámina cae por fuera. Las esquinas y los cantos
        /// (roídos, tostados) se dibujan a su tamaño y solo el centro se estira, así la misma lámina vale para una carta
        /// entera y para la tira de la misión. false si falta la lámina.
        /// </summary>
        public static bool Hoja(string nombre, Rect r, Color tinte, float borde = 110f)
        {
            var t = Textura(nombre);
            if (t == null) return false;
            if (tinte.a <= 0.003f || r.width < 2f || r.height < 2f) return true;
            float k = Escala, m = MargenHoja, mk = m * k;
            float bs = Mathf.Min(m + borde, Mathf.Min(t.width, t.height) * 0.5f - 1f);
            float bx = Mathf.Min((bs - m) * k, r.width * 0.5f), by = Mathf.Min((bs - m) * k, r.height * 0.5f);
            xd[0] = r.x - mk; xd[1] = r.x + bx; xd[2] = r.xMax - bx; xd[3] = r.xMax + mk;
            yd[0] = r.y - mk; yd[1] = r.y + by; yd[2] = r.yMax - by; yd[3] = r.yMax + mk;
            xs[0] = 0f; xs[1] = bs; xs[2] = t.width - bs; xs[3] = t.width;
            ys[0] = 0f; ys[1] = bs; ys[2] = t.height - bs; ys[3] = t.height;
            Color antes = GUI.color;
            GUI.color = tinte;
            for (int j = 0; j < 3; j++)
                for (int i = 0; i < 3; i++)
                {
                    float w = xd[i + 1] - xd[i], h = yd[j + 1] - yd[j];
                    if (w <= 0.01f || h <= 0.01f) continue;
                    var uv = new Rect(xs[i] / t.width, 1f - ys[j + 1] / t.height, (xs[i + 1] - xs[i]) / t.width, (ys[j + 1] - ys[j]) / t.height);
                    GUI.DrawTextureWithTexCoords(new Rect(xd[i], yd[j], w, h), t, uv, true);
                }
            GUI.color = antes;
            return true;
        }
        static readonly float[] xd = new float[4], yd = new float[4], xs = new float[4], ys = new float[4];

        /// <summary>
        /// Una lámina con aire alrededor (la libreta abierta) estirada de modo que su cuerpo —la imagen sin el margen—
        /// ocupe «cuerpo». «abajo» = px de más que la lámina lleva por debajo (lo que cuelga). false si falta.
        /// </summary>
        public static bool ConMargen(string nombre, Rect cuerpo, float alfa = 1f, float abajo = 0f)
        {
            return Encajada(nombre, cuerpo, MargenHoja, MargenHoja, MargenHoja, MargenHoja + abajo, alfa);
        }

        /// <summary>
        /// Una lámina cuyo «cuerpo» (la parte que tiene que casar con lo que pinta el juego: la pantalla de la tablet, la
        /// caja del walkie) está rodeado de más dibujo: carcasa, antena, sombra. Se dan los px de imagen que sobran por cada
        /// lado y se estira para que el cuerpo ocupe justo «cuerpo». false si falta.
        /// </summary>
        public static bool Encajada(string nombre, Rect cuerpo, float izq, float arr, float der, float aba, float alfa = 1f)
        {
            var t = Textura(nombre);
            if (t == null) return false;
            float kx = cuerpo.width / Mathf.Max(1f, t.width - izq - der), ky = cuerpo.height / Mathf.Max(1f, t.height - arr - aba);
            return Dibujar(nombre, new Rect(cuerpo.x - izq * kx, cuerpo.y - arr * ky, t.width * kx, t.height * ky), alfa);
        }

        /// <summary>
        /// Una pieza que se alarga a lo ancho (la tecla larga): los dos cabos a su tamaño y el centro estirado. «margen» = aire
        /// de la imagen alrededor del cuerpo; «cabo» = ancho de cada cabo, sin el margen (px de la imagen). false si falta.
        /// </summary>
        public static bool TresCortes(string nombre, Rect r, float margen, float cabo, float alfa = 1f)
        {
            var t = Textura(nombre);
            if (t == null) return false;
            if (alfa <= 0.003f) return true;
            float k = r.height / Mathf.Max(1f, t.height - 2f * margen);
            float cs = margen + cabo, cd = Mathf.Min(cabo * k, r.width * 0.5f), mk = margen * k;
            float y = r.y - mk, h = t.height * k;
            Color antes = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alfa);
            GUI.DrawTextureWithTexCoords(new Rect(r.x - mk, y, mk + cd, h), t, new Rect(0f, 0f, cs / t.width, 1f), true);
            if (r.width - 2f * cd > 0.01f)
                GUI.DrawTextureWithTexCoords(new Rect(r.x + cd, y, r.width - 2f * cd, h), t, new Rect(cs / t.width, 0f, (t.width - 2f * cs) / t.width, 1f), true);
            GUI.DrawTextureWithTexCoords(new Rect(r.xMax - cd, y, mk + cd, h), t, new Rect((t.width - cs) / t.width, 0f, cs / t.width, 1f), true);
            GUI.color = antes;
            return true;
        }

        /// <summary>Suelta las texturas (cambio de resolución o de escena). Se vuelven a cargar solas al dibujar.</summary>
        public static void Vaciar()
        {
            foreach (var par in texturas) if (par.Value != null) Destruir(par.Value);
            texturas.Clear();
            datos.Clear();
            avisadas.Clear();
        }

        static void Destruir(UnityEngine.Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(o);
            else UnityEngine.Object.DestroyImmediate(o);
        }
    }

    /// <summary>Datos del mapa a lápiz (los escribe tools/laminas/mapa_monte.py en mapa_monte_datos.json).</summary>
    [System.Serializable]
    public class DatosMapaLamina
    {
        public int ancho, alto;                 // de la imagen, en px
        public float origenX, origenY;          // px de la imagen donde cae la esquina noroeste de la ventana del mundo
        public float pxPorMetro;
        public float x0, x1, z0, z1;            // ventana del mundo que cubre el dibujo (metros)
        public int letra;                       // tamaño de la letra de los rótulos, en px de la imagen
        public NotaMapaLamina[] notas;          // sitio de cada anotación a lápiz rojo de Daniel

        public NotaMapaLamina Nota(string id)
        {
            if (notas == null) return null;
            for (int i = 0; i < notas.Length; i++) if (notas[i] != null && notas[i].id == id) return notas[i];
            return null;
        }
    }

    [System.Serializable]
    public class NotaMapaLamina
    {
        public string id;
        public float x, y;                      // px de la imagen: punto de apoyo, a media altura del renglón
        public int ancla;                       // 0 = empieza ahí, 1 = centrada, 2 = termina ahí
        public float giro;                      // grados, positivo = sube hacia la derecha
        public float ancho;                     // si > 0, se parte en renglones a ese ancho (px de la imagen)
    }
}
