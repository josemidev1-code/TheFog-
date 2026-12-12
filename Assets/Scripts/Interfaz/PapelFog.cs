using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Interfaz
{
    /// <summary>De dónde sale una hoja (VISTAS_E_INTERFAZ.md, apartado 3). Cada una tiene su papel y su letra.</summary>
    public enum TipoPapel
    {
        /// <summary>Cuartilla cuadriculada de bloc: lo que apunta Daniel.</summary>
        Cuartilla,
        /// <summary>Hoja de la libreta del diario: cuadrícula, más amarilla, con la sombra del lomo.</summary>
        Libreta,
        /// <summary>Papel liso color hueso: notas sueltas.</summary>
        Hueso,
        /// <summary>Papel de carta con membrete (Vértice, Gobierno Civil).</summary>
        Membrete,
        /// <summary>Papel cebolla de máquina de escribir (bandos, el expediente).</summary>
        Cebolla,
        /// <summary>Cartulina de la iglesia con el filete negro de las esquelas.</summary>
        Cartulina,
        /// <summary>La tapa de hule negro de la libreta.</summary>
        Tapa
    }

    /// <summary>Quién escribe: máquina para lo oficial; a mano para Daniel, Sofía y el abuelo.</summary>
    public enum Letra { Maquina, Daniel, Sofia, Abuelo }

    /// <summary>
    /// Hilo interfaz: el estilo común del papel, la letra y el lápiz (guion, VISTAS_E_INTERFAZ.md, apartados 3 y 4).
    /// Todo en IMGUI, como el resto de la interfaz. Las texturas se generan por código con semilla fija (nunca con
    /// UnityEngine.Random) a la resolución del kit: un texel por cada «e» píxeles de pantalla (la misma rejilla de 240 px de
    /// alto que el resto del juego), con filtro Point, así el papel tiene el mismo píxel gordo que el 3D.
    /// Si existen, se usan en su lugar las de Resources/Retratos/ (diario_tapa, diario_hoja, papel_cuartilla, papel_hueso,
    /// papel_membrete, papel_cebolla, papel_cartulina). Si una falla, se dibuja la generada: nada lanza excepción.
    /// Sin esquinas redondeadas ni sombras de programa moderno: la sombra es de píxel tramado, como de flexo.
    /// </summary>
    public static class PapelFog
    {
        // ------------------------------------------------------------ Paleta (hueso, grafito, ocre de bombilla, verde gris)

        public static Color Hex(int rgb, float alfa = 1f)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alfa);
        }

        public static readonly Color Hueso = Hex(0xDCD0B0), Grafito = Hex(0x3B3934), GrafitoClaro = Hex(0x6E6A60),
                                     Ocre = Hex(0xE8B565), VerdeGris = Hex(0x7D8676), Cinta = Hex(0x2A2522),
                                     TintaAzul = Hex(0x2C3552), TintaVieja = Hex(0x35302A), Blanco = Hex(0xE6E0D2),
                                     BlancoRoto = Hex(0xD8D2C4), Sombra = Hex(0x0A0A09, 0.85f), Celo = Hex(0xE9D99A, 0.55f),
                                     Hule = Hex(0x161513);

        /// <summary>Escala entera del kit (como BosqueInterfaz): 2 a 540 px, 3 a 720 px, 4 a 1080 px.</summary>
        public static int Escala { get { return Mathf.Max(1, Mathf.FloorToInt(Screen.height / 240f)); } }

        // ------------------------------------------------------------ Letra

        static Font maquina, manuscrita;
        static bool maquinaBuscada, manuscritaBuscada, hayManuscrita;

        /// <summary>Fuentes manuscritas que se prueban, por orden: primero las del proyecto, luego las del sistema.</summary>
        static readonly string[] ManuscritasProyecto = { "Fuentes/Manuscrita-Regular", "Fuentes/Manuscrita", "Fuentes/Daniel-Regular" };
        static readonly string[] ManuscritasSistema = { "Ink Free", "Segoe Print", "Bradley Hand", "Noteworthy", "Chalkboard" };

        public static Font Maquina
        {
            get
            {
                if (!maquinaBuscada || maquina == null)
                {
                    maquinaBuscada = true;
                    try { maquina = Resources.Load<Font>("Fuentes/SpecialElite-Regular"); } catch (System.Exception) { maquina = null; }
                }
                return maquina;
            }
        }

        /// <summary>
        /// La letra a mano. Hoy el proyecto no trae ninguna (ver el informe del hilo: se pide una con licencia libre y se deja
        /// en Resources/Fuentes/Manuscrita-Regular.ttf). Mientras, una del sistema si la hay (Ink Free y Segoe Print vienen
        /// con Windows) y, si no, la de máquina.
        /// </summary>
        public static Font Manuscrita
        {
            get
            {
                if (manuscritaBuscada && (manuscrita != null || !hayManuscrita)) return manuscrita != null ? manuscrita : Maquina;
                manuscritaBuscada = true;
                manuscrita = null; hayManuscrita = false;
                foreach (var ruta in ManuscritasProyecto)
                {
                    try { manuscrita = Resources.Load<Font>(ruta); } catch (System.Exception) { manuscrita = null; }
                    if (manuscrita != null) { hayManuscrita = true; return manuscrita; }
                }
                try
                {
                    var instaladas = new HashSet<string>(Font.GetOSInstalledFontNames() ?? new string[0]);
                    foreach (var n in ManuscritasSistema)
                        if (instaladas.Contains(n)) { manuscrita = Font.CreateDynamicFontFromOSFont(n, 32); break; }
                }
                catch (System.Exception) { manuscrita = null; }
                hayManuscrita = manuscrita != null;
                return hayManuscrita ? manuscrita : Maquina;
            }
        }

        /// <summary>true si la letra a mano es de verdad manuscrita (y no la de máquina de respaldo).</summary>
        public static bool HayManuscrita { get { var f = Manuscrita; return hayManuscrita && f != null; } }

        // Hilo interfaces 2: cada mano tiene su letra, si su fuente está en Resources/Fuentes/ (Manuscrita-Sofia, Manuscrita-Abuelo).
        // Si falta alguna, escribe con la de Daniel, como antes.
        static Font manoSofia, manoAbuelo;
        static bool sinSofia, sinAbuelo;

        public static Font Fuente(Letra l)
        {
            if (l == Letra.Maquina) return Maquina;
            if (l == Letra.Sofia)
            {
                if (manoSofia == null && !sinSofia) { manoSofia = Carga("Fuentes/Manuscrita-Sofia"); sinSofia = manoSofia == null; }
                if (manoSofia != null) return manoSofia;
            }
            else if (l == Letra.Abuelo)
            {
                if (manoAbuelo == null && !sinAbuelo) { manoAbuelo = Carga("Fuentes/Manuscrita-Abuelo"); sinAbuelo = manoAbuelo == null; }
                if (manoAbuelo != null) return manoAbuelo;
            }
            return Manuscrita;
        }

        static Font Carga(string ruta)
        {
            try { return Resources.Load<Font>(ruta); } catch (System.Exception) { return null; }
        }

        /// <summary>Tamaño relativo: la de Daniel, pequeña y recta; la de Sofía, redonda y más grande; la del abuelo, temblona.</summary>
        public static float Tam(Letra l)
        {
            if (!HayManuscrita || l == Letra.Maquina) return 1f;
            return l == Letra.Sofia ? 1.18f : l == Letra.Abuelo ? 1.12f : 1.06f;
        }

        public static Color Tinta(Letra l)
        {
            switch (l)
            {
                case Letra.Daniel: return Grafito;
                case Letra.Sofia: return TintaAzul;
                case Letra.Abuelo: return TintaVieja;
                default: return Cinta;
            }
        }

        public static Letra LetraDe(TipoPapel p)
        {
            return p == TipoPapel.Cuartilla || p == TipoPapel.Libreta || p == TipoPapel.Hueso ? Letra.Daniel : Letra.Maquina;
        }

        /// <summary>Estilo de etiqueta sin fondo ni márgenes (como los de BosqueInterfaz).</summary>
        public static GUIStyle Estilo(Font fuente, int tam)
        {
            var s = new GUIStyle(GUI.skin.label);
            if (fuente != null) s.font = fuente;
            s.fontSize = Mathf.Max(8, tam);
            s.fontStyle = FontStyle.Normal;
            s.richText = false;
            s.wordWrap = false;
            s.clipping = TextClipping.Overflow;
            s.alignment = TextAnchor.UpperLeft;
            s.padding = new RectOffset(0, 0, 0, 0);
            s.margin = new RectOffset(0, 0, 0, 0);
            s.border = new RectOffset(0, 0, 0, 0);
            s.normal.background = null;
            return s;
        }

        /// <summary>
        /// Texto escrito en el papel. A lápiz, un segundo trazo medio píxel corrido y muy flojo (el grafito engorda la letra);
        /// la del abuelo tiembla un poco (dos trazos que no casan); a máquina, la cinta gastada deja la letra algo irregular.
        /// </summary>
        public static void Escribir(Rect r, string t, GUIStyle s, Letra letra, Color c, float alfa, TextAnchor ancla, bool envolver)
        {
            if (string.IsNullOrEmpty(t) || s == null || alfa <= 0.003f) return;
            s.alignment = ancla; s.wordWrap = envolver;
            float d = Mathf.Max(1f, Mathf.Round(s.fontSize / 22f));
            if (letra == Letra.Abuelo)
            {
                s.normal.textColor = new Color(c.r, c.g, c.b, c.a * alfa * 0.35f);
                GUI.Label(new Rect(r.x + d, r.y - d * 0.5f, r.width, r.height), t, s);
            }
            else
            {
                s.normal.textColor = new Color(c.r, c.g, c.b, c.a * alfa * (letra == Letra.Maquina ? 0.22f : 0.28f));
                GUI.Label(new Rect(r.x + d * 0.5f, r.y + (letra == Letra.Maquina ? d * 0.5f : 0f), r.width, r.height), t, s);
            }
            s.normal.textColor = new Color(c.r, c.g, c.b, c.a * alfa);
            GUI.Label(r, t, s);
        }

        /// <summary>Baja el tamaño de 1 en 1 hasta que el texto quepa (mínimo «minimo»). Devuelve el tamaño final.</summary>
        public static int Ajustar(GUIStyle s, string t, float ancho, float alto, int tam, int minimo)
        {
            s.fontSize = tam;
            if (string.IsNullOrEmpty(t)) return tam;
            s.wordWrap = true;
            var c = new GUIContent(t);
            while (tam > minimo && s.CalcHeight(c, ancho) > alto) { tam--; s.fontSize = tam; }
            return tam;
        }

        // ------------------------------------------------------------ Texturas

        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Texture2D> externas = new Dictionary<string, Texture2D>();
        static readonly HashSet<string> externasBuscadas = new HashSet<string>();

        /// <summary>Destruye todo lo generado (se rehace al volver a pedirlo).</summary>
        public static void Vaciar()
        {
            foreach (var t in cache.Values) Destruir(t);
            cache.Clear();
        }

        static void Destruir(UnityEngine.Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o);
        }

        static Texture2D Nueva(int w, int h, Color32[] px, bool repetir = false, bool suave = false)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.hideFlags = HideFlags.HideAndDontSave;
            t.filterMode = suave ? FilterMode.Bilinear : FilterMode.Point;
            t.wrapMode = repetir ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            t.SetPixels32(px);
            t.Apply(false, false);
            return t;
        }

        static string NombreExterno(TipoPapel p)
        {
            switch (p)
            {
                case TipoPapel.Tapa: return "Retratos/diario_tapa";
                case TipoPapel.Libreta: return "Retratos/diario_hoja";
                case TipoPapel.Cuartilla: return "Retratos/papel_cuartilla";
                case TipoPapel.Membrete: return "Retratos/papel_membrete";
                case TipoPapel.Cebolla: return "Retratos/papel_cebolla";
                case TipoPapel.Cartulina: return "Retratos/papel_cartulina";
                default: return "Retratos/papel_hueso";
            }
        }

        /// <summary>Hilo interfaces 2: nombre de la lámina pintada de cada papel suelto; null para la tapa y las hojas de libreta.</summary>
        static string Lamina(TipoPapel p)
        {
            switch (p)
            {
                case TipoPapel.Cuartilla: return "papel_cuartilla";
                case TipoPapel.Hueso: return "papel_hueso";
                case TipoPapel.Membrete: return "papel_membrete";
                case TipoPapel.Cebolla: return "papel_cebolla";
                case TipoPapel.Cartulina: return "papel_cartulina";
                default: return null;
            }
        }

        /// <summary>La imagen hecha por una persona, si está en Resources/Retratos/; null si no.</summary>
        static Texture2D Externa(TipoPapel p)
        {
            string ruta = NombreExterno(p);
            Texture2D t;
            if (externas.TryGetValue(ruta, out t) && t != null) return t;
            if (externasBuscadas.Contains(ruta)) return null;
            externasBuscadas.Add(ruta);
            try { t = Resources.Load<Texture2D>(ruta); } catch (System.Exception) { t = null; }
            if (t != null) { t.filterMode = FilterMode.Point; externas[ruta] = t; }
            return t;
        }

        static uint Mezcla(uint x)
        {
            x ^= x >> 16; x *= 0x7feb352d; x ^= x >> 15; x *= 0x846ca68b; x ^= x >> 16;
            return x;
        }

        /// <summary>Ruido de valor (0–1) en una rejilla de «paso» texels, suavizado: manchas grandes del papel.</summary>
        static float Valor(int x, int y, int paso, uint semilla)
        {
            float fx = (float)x / paso, fy = (float)y / paso;
            int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0, ty = fy - y0;
            tx = tx * tx * (3f - 2f * tx); ty = ty * ty * (3f - 2f * ty);
            float a = Azar01(x0, y0, semilla), b = Azar01(x0 + 1, y0, semilla), c = Azar01(x0, y0 + 1, semilla), d = Azar01(x0 + 1, y0 + 1, semilla);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }

        static float Azar01(int x, int y, uint semilla)
        {
            return (Mezcla((uint)x * 73856093u ^ (uint)y * 19349663u ^ semilla) & 0xFFFF) / 65535f;
        }

        /// <summary>Base del papel según su origen.</summary>
        static Color Base(TipoPapel p)
        {
            switch (p)
            {
                case TipoPapel.Libreta: return Hex(0xD8C99E);
                case TipoPapel.Cuartilla: return Hex(0xDDD1AE);
                case TipoPapel.Membrete: return Hex(0xE2DBC8);
                case TipoPapel.Cebolla: return Hex(0xE3DFD0);
                case TipoPapel.Cartulina: return Hex(0xDCD5C2);
                case TipoPapel.Tapa: return Hule;
                default: return Hex(0xDCD0B0);
            }
        }

        /// <summary>La imagen de una hoja: la de Resources/Retratos/ si existe; si no, la generada.</summary>
        public static Texture Imagen(TipoPapel p, int ancho, int alto, int semilla)
        {
            var ext = Externa(p);
            return ext != null ? (Texture)ext : Textura(p, ancho, alto, semilla);
        }

        /// <summary>
        /// La hoja generada, de «ancho» × «alto» texels (unidades del kit). Fibras, manchas, motas de óxido, cuadrícula si toca,
        /// cantos irregulares y esquinas gastadas. Caché por (tipo, tamaño, semilla).
        /// </summary>
        public static Texture2D Textura(TipoPapel p, int ancho, int alto, int semilla)
        {
            ancho = Mathf.Clamp(ancho, 8, 1024); alto = Mathf.Clamp(alto, 8, 1024);
            string clave = (int)p + ":" + ancho + "x" + alto + ":" + semilla;
            Texture2D t;
            if (cache.TryGetValue(clave, out t) && t != null) return t;
            t = Nueva(ancho, alto, PixelesPapel(p, ancho, alto, semilla));
            t.name = "Papel " + p + " " + ancho + "x" + alto;
            cache[clave] = t;
            return t;
        }

        static Color32[] PixelesPapel(TipoPapel p, int w, int h, int semilla)
        {
            var px = new Color32[w * h];
            var rnd = new System.Random(semilla * 7919 + (int)p * 104729 + 17);
            uint s = (uint)(semilla * 2654435761u) ^ (uint)p;
            Color b = Base(p);
            bool tapa = p == TipoPapel.Tapa;
            bool rejilla = p == TipoPapel.Cuartilla || p == TipoPapel.Libreta;
            Color cRejilla = p == TipoPapel.Libreta ? Hex(0x8C9AA0) : Hex(0x93A0A6);
            var col = new Color[w * h];

            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // y de la textura va de abajo arriba; «fila» cuenta desde arriba.
                    int fila = h - 1 - y;
                    float manchas = Valor(x, fila, 23, s) * 0.6f + Valor(x, fila, 9, s ^ 0x5bd1u) * 0.4f;
                    float grano = Azar01(x, fila, s ^ 0x1234u) - 0.5f;
                    Color c = b;
                    if (tapa)
                    {
                        // Hule: negro con una trama fina y un brillo diagonal muy flojo.
                        float trama = ((x + fila) % 3 == 0 ? 0.012f : 0f) + grano * 0.03f;
                        float brillo = Mathf.Clamp01(1f - Mathf.Abs((x - fila * 0.6f) / w - 0.25f) * 5f) * 0.035f;
                        c = new Color(c.r + trama + brillo, c.g + trama + brillo, c.b + trama * 0.8f + brillo, 1f);
                    }
                    else
                    {
                        float k = 1f + (manchas - 0.5f) * 0.07f + grano * 0.035f;
                        c = new Color(c.r * k, c.g * k, c.b * (k - (manchas - 0.5f) * 0.03f), 1f);
                        if (rejilla && (x % 5 == 2 || fila % 5 == 2))
                        {
                            float fuerza = p == TipoPapel.Libreta ? 0.20f : 0.17f;
                            // La tinta de la cuadrícula no es pareja: se va y vuelve.
                            fuerza *= 0.75f + Valor(x, fila, 13, s ^ 0x77u) * 0.5f;
                            c = Color.Lerp(c, cRejilla, fuerza);
                        }
                        if (p == TipoPapel.Cebolla)
                        {
                            // Papel fino: arrugas como pliegues claros y oscuros.
                            float pliegue = Mathf.Sin((x * 0.21f + fila * 0.05f) + Valor(x, fila, 31, s ^ 0x99u) * 6f);
                            c *= 1f + pliegue * 0.012f;
                            c.a = 0.95f;
                        }
                        if (p == TipoPapel.Libreta)
                        {
                            // Hacia el lomo (lado izquierdo de la hoja) el papel se curva y se oscurece.
                            float lomo = Mathf.Clamp01(1f - x / (w * 0.12f));
                            c *= 1f - lomo * lomo * 0.22f;
                            c.a = 1f;
                        }
                    }
                    col[y * w + x] = c;
                }

            if (!tapa)
            {
                // Fibras: trazos cortos un pelo más oscuros o más claros.
                int fibras = w * h / 60;
                for (int i = 0; i < fibras; i++)
                {
                    int x = rnd.Next(w), y = rnd.Next(h), largo = 2 + rnd.Next(5);
                    int dx = rnd.Next(3) - 1, dy = rnd.Next(3) - 1;
                    if (dx == 0 && dy == 0) dx = 1;
                    float k = rnd.NextDouble() < 0.6 ? 0.95f : 1.03f;
                    for (int j = 0; j < largo; j++)
                    {
                        int xx = x + dx * j, yy = y + dy * j;
                        if (xx < 0 || yy < 0 || xx >= w || yy >= h) break;
                        Color c = col[yy * w + xx];
                        col[yy * w + xx] = new Color(c.r * k, c.g * k, c.b * k, c.a);
                    }
                }
                // Motas de óxido (las del papel viejo) y alguna de grafito.
                int motas = Mathf.Max(3, w * h / 900);
                Color oxido = Hex(0x9C7A4E);
                for (int i = 0; i < motas; i++)
                {
                    int x = rnd.Next(w), y = rnd.Next(h);
                    float f = 0.15f + (float)rnd.NextDouble() * 0.25f;
                    Pinta(col, w, h, x, y, oxido, f);
                    if (rnd.NextDouble() < 0.4) Pinta(col, w, h, x + 1, y, oxido, f * 0.6f);
                }
                // Membrete: doble filete arriba. Cartulina: filete de luto y cruz.
                if (p == TipoPapel.Membrete)
                {
                    Color verde = Hex(0x3F4A42);
                    int f1 = Mathf.Max(8, h / 9);
                    for (int x = 6; x < w - 6; x++) { Pinta(col, w, h, x, h - 1 - f1, verde, 0.7f); Pinta(col, w, h, x, h - 1 - f1 - 2, verde, 0.45f); }
                }
                if (p == TipoPapel.Cartulina)
                {
                    Color luto = Hex(0x141311);
                    for (int x = 4; x < w - 4; x++) for (int g = 0; g < 2; g++) { Pinta(col, w, h, x, 4 + g, luto, 0.92f); Pinta(col, w, h, x, h - 5 - g, luto, 0.92f); }
                    for (int y = 4; y < h - 4; y++) for (int g = 0; g < 2; g++) { Pinta(col, w, h, 4 + g, y, luto, 0.92f); Pinta(col, w, h, w - 5 - g, y, luto, 0.92f); }
                    int cx = w / 2, cy = h - 12;
                    for (int j = -4; j <= 4; j++) Pinta(col, w, h, cx, cy + j, luto, 0.85f);
                    for (int j = -2; j <= 2; j++) Pinta(col, w, h, cx + j, cy + 2, luto, 0.85f);
                }
            }

            // Cantos: irregulares, algo más oscuros (el papel viejo amarillea por el borde), esquinas comidas.
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    int borde = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                    float muesca = Azar01(x / 2, y / 2, s ^ 0xabcdu);
                    Color c = col[i];
                    if (borde == 0 && muesca < (tapa ? 0.15f : 0.35f)) c.a = 0f;
                    else if (borde <= 1) c = new Color(c.r * (tapa ? 1.25f : 0.9f), c.g * (tapa ? 1.22f : 0.88f), c.b * (tapa ? 1.15f : 0.82f), c.a);
                    else if (borde <= 3 && !tapa) c = new Color(c.r * 0.965f, c.g * 0.955f, c.b * 0.93f, c.a);
                    // Esquinas: se comen unos texels en diagonal (gastadas, no redondeadas a compás).
                    int ex = Mathf.Min(x, w - 1 - x), ey = Mathf.Min(y, h - 1 - y);
                    int comido = tapa ? 3 : 2;
                    if (ex + ey < comido) c.a = 0f;
                    else if (tapa && ex + ey < comido + 3) c = new Color(c.r + 0.10f, c.g + 0.09f, c.b + 0.07f, c.a);   // hule pelado
                    col[i] = c;
                }

            for (int i = 0; i < px.Length; i++) px[i] = col[i];
            return px;
        }

        static void Pinta(Color[] col, int w, int h, int x, int y, Color c, float f)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return;
            int i = y * w + x;
            float a = col[i].a;
            col[i] = Color.Lerp(col[i], c, f);
            col[i].a = a;
        }

        /// <summary>Sombra de la hoja sobre la mesa: tramada a la resolución del kit (no un difuminado de programa moderno).</summary>
        static Texture2D TexturaSombra(int ancho, int alto)
        {
            const int M = 5;
            string clave = "sombra:" + ancho + "x" + alto;
            Texture2D t;
            if (cache.TryGetValue(clave, out t) && t != null) return t;
            int w = ancho + 2 * M, h = alto + 2 * M;
            var px = new Color32[w * h];
            int[,] bayer = { { 0, 8, 2, 10 }, { 12, 4, 14, 6 }, { 3, 11, 1, 9 }, { 15, 7, 13, 5 } };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(M - x, x - (w - 1 - M))), dy = Mathf.Max(0f, Mathf.Max(M - y, y - (h - 1 - M)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / M;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a;
                    // Tramado ordenado: cuatro niveles, como un juego de 1987.
                    float umbral = (bayer[x & 3, y & 3] + 0.5f) / 16f;
                    byte al = (byte)(a > umbral ? 255 : 0);
                    if (a > 0.95f) al = 255;
                    px[y * w + x] = new Color32(5, 5, 4, al);
                }
            t = Nueva(w, h, px);
            cache[clave] = t;
            return t;
        }

        /// <summary>Luz del flexo por un lado: ocre cálido a la izquierda que se apaga, y algo de sombra al otro canto.</summary>
        static Texture2D TexturaLuz()
        {
            const string clave = "luz";
            Texture2D t;
            if (cache.TryGetValue(clave, out t) && t != null) return t;
            const int w = 32;
            var px = new Color32[w * 2];
            for (int x = 0; x < w; x++)
            {
                float u = x / (w - 1f);
                Color32 c;
                if (u < 0.55f) { float a = (1f - u / 0.55f); c = new Color32(232, 181, 101, (byte)(a * a * 58f)); }
                else { float a = (u - 0.55f) / 0.45f; c = new Color32(8, 8, 6, (byte)(a * a * 46f)); }
                px[x] = c; px[w + x] = c;
            }
            t = Nueva(w, 2, px, false, true);
            cache[clave] = t;
            return t;
        }

        /// <summary>Grafito: una tira de 8 texels con huecos, que se repite a lo largo de un trazo (el lápiz no pinta parejo).</summary>
        static Texture2D TexturaGrafito()
        {
            const string clave = "grafito";
            Texture2D t;
            if (cache.TryGetValue(clave, out t) && t != null) return t;
            const int w = 16, h = 2;
            var px = new Color32[w * h];
            var r = new System.Random(4401);
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, (byte)(r.NextDouble() < 0.18 ? 70 : 170 + r.Next(85)));
            t = Nueva(w, h, px, true);
            cache[clave] = t;
            return t;
        }

        /// <summary>Mancha blanda (borrón de lápiz o de café): opaca en el centro, irregular hacia fuera.</summary>
        static Texture2D TexturaMancha(int semilla, bool anillo, int n)
        {
            n = Mathf.Clamp(n, 8, 128);
            string clave = "mancha:" + semilla + (anillo ? "a" : "b") + n;
            Texture2D t;
            if (cache.TryGetValue(clave, out t) && t != null) return t;
            var px = new Color32[n * n];
            uint s = (uint)semilla * 2246822519u + 3u;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float ang = Mathf.Atan2(dy, dx);
                    float radio = 0.78f + (Valor(Mathf.RoundToInt((ang + 3.2f) * 4f), 0, 3, s) - 0.5f) * 0.25f;
                    if (anillo) radio = 0.86f + (Valor(Mathf.RoundToInt((ang + 3.2f) * 3f), 0, 2, s) - 0.5f) * 0.10f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / radio;
                    float a;
                    float grueso = 2.2f / n;     // el cerco, de uno o dos texels
                    if (anillo) a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.9f) / grueso) * 0.9f + (d < 0.9f ? 0.14f : 0f);
                    else a = Mathf.Clamp01(1f - d) * (0.6f + Azar01(x, y, s) * 0.4f);
                    a *= 0.7f + Azar01(x * 3, y * 3, s ^ 9u) * 0.3f;
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                }
            t = Nueva(n, n, px);
            cache[clave] = t;
            return t;
        }

        // ------------------------------------------------------------ Hoja

        /// <summary>
        /// Dibuja una hoja en «r» (píxeles de pantalla) con su sombra en la mesa, girada «angulo» grados alrededor de su
        /// centro, y la luz del flexo por la izquierda. Deja el giro puesto en GUI.matrix para que quien llama escriba encima
        /// y devuelve la matriz de antes: <c>var antes = PapelFog.Hoja(…); …; GUI.matrix = antes;</c>
        /// tinte multiplica el papel (las alucinaciones, un pelo más verde).
        /// </summary>
        public static Matrix4x4 Hoja(Rect r, TipoPapel p, int semilla, float angulo, float alfa, Color tinte, bool sombra = true, bool luz = true)
        {
            Matrix4x4 antes = GUI.matrix;
            if (alfa <= 0.003f) return antes;
            int e = Escala;
            if (Mathf.Abs(angulo) > 0.01f) GUIUtility.RotateAroundPivot(angulo, r.center);
            Color previo = GUI.color;
            // Hilo interfaces 2: si hay lámina pintada para este papel (Resources/UI/laminas/papel_*.bytes), es la hoja, con
            // su sombra y su luz ya dentro. Lo de abajo (papel generado por código) queda de respaldo.
            string lamina = Lamina(p);
            if (lamina != null && LaminasFog.Hoja(lamina, r, new Color(tinte.r, tinte.g, tinte.b, tinte.a * alfa)))
            {
                GUI.color = previo;
                return antes;
            }
            int au = Mathf.Max(8, Mathf.RoundToInt(r.width / e)), hu = Mathf.Max(8, Mathf.RoundToInt(r.height / e));
            if (sombra)
            {
                var ts = TexturaSombra(au, hu);
                GUI.color = new Color(1f, 1f, 1f, 0.5f * alfa);
                GUI.DrawTexture(new Rect(r.x - 5 * e + 2 * e, r.y - 5 * e + 3 * e, r.width + 10 * e, r.height + 10 * e), ts, ScaleMode.StretchToFill, true);
            }
            var ext = Externa(p);
            GUI.color = new Color(tinte.r, tinte.g, tinte.b, tinte.a * alfa);
            if (ext != null) GUI.DrawTexture(r, ext, ScaleMode.StretchToFill, true);
            else GUI.DrawTexture(r, Textura(p, au, hu, semilla), ScaleMode.StretchToFill, true);
            if (luz && p != TipoPapel.Tapa)
            {
                GUI.color = new Color(1f, 1f, 1f, alfa);
                GUI.DrawTexture(new Rect(r.x + e, r.y + e, r.width - 2 * e, r.height - 2 * e), TexturaLuz(), ScaleMode.StretchToFill, true);
            }
            GUI.color = previo;
            return antes;
        }

        /// <summary>Solo la sombra tramada de un rectángulo (para la libreta entera, el billete, la tarjeta).</summary>
        public static void SombraDe(Rect r, float alfa)
        {
            int e = Escala;
            int au = Mathf.Max(8, Mathf.RoundToInt(r.width / e)), hu = Mathf.Max(8, Mathf.RoundToInt(r.height / e));
            Color previo = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.5f * alfa);
            GUI.DrawTexture(new Rect(r.x - 3 * e, r.y - 2 * e, r.width + 10 * e, r.height + 10 * e), TexturaSombra(au, hu), ScaleMode.StretchToFill, true);
            GUI.color = previo;
        }

        /// <summary>Luz cálida por la izquierda sobre cualquier rectángulo (la libreta abierta, la tarjeta).</summary>
        public static void Luz(Rect r, float alfa)
        {
            Color previo = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alfa);
            GUI.DrawTexture(r, TexturaLuz(), ScaleMode.StretchToFill, true);
            GUI.color = previo;
        }

        /// <summary>Un rectángulo liso (para filetes, el lomo, la goma de la libreta).</summary>
        public static void Caja(Rect r, Color c)
        {
            if (c.a <= 0.003f) return;
            Color previo = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = previo;
        }

        /// <summary>Mancha de café (anillo) o borrón de grafito (sin anillo), centrada en «c» con radio «radio» píxeles.</summary>
        public static void Mancha(Vector2 c, float radio, Color color, float alfa, int semilla, bool anillo)
        {
            Color previo = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, color.a * alfa);
            // A la resolución del kit: un texel por cada «e» píxeles, como el papel.
            int n = Mathf.RoundToInt(radio * 2f / Escala);
            GUI.DrawTexture(new Rect(c.x - radio, c.y - radio, radio * 2f, radio * 2f), TexturaMancha(semilla, anillo, n), ScaleMode.StretchToFill, true);
            GUI.color = previo;
        }

        /// <summary>
        /// Penumbra: oscurece suave y sin bordes la zona de «r» (elipse), para que la letra clara se lea sobre una imagen o
        /// un fondo claro sin poner una caja.
        /// </summary>
        public static void Penumbra(Rect r, float alfa)
        {
            if (alfa <= 0.003f) return;
            const string clave = "penumbra";
            Texture2D t;
            if (!cache.TryGetValue(clave, out t) || t == null)
            {
                const int n = 32;
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                        float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                        float a = 1f - d; a = a * a * (3f - 2f * a);
                        px[y * n + x] = new Color32(0, 0, 0, (byte)(a * 255f));
                    }
                t = Nueva(n, n, px, false, true);
                cache[clave] = t;
            }
            Color previo = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alfa);
            GUI.DrawTexture(new Rect(r.x - r.width * 0.15f, r.y - r.height * 0.45f, r.width * 1.3f, r.height * 1.9f), t, ScaleMode.StretchToFill, true);
            GUI.color = previo;
        }

        /// <summary>Tira de celo amarillento, girada: para lo que va pegado en la libreta.</summary>
        public static void TiraCelo(Vector2 centro, float largo, float ancho, float angulo, float alfa)
        {
            Matrix4x4 antes = GUI.matrix;
            GUIUtility.RotateAroundPivot(angulo, centro);
            Caja(new Rect(centro.x - largo * 0.5f, centro.y - ancho * 0.5f, largo, ancho), new Color(Celo.r, Celo.g, Celo.b, Celo.a * alfa));
            float e = Escala;
            Caja(new Rect(centro.x - largo * 0.5f, centro.y - ancho * 0.5f, largo, Mathf.Max(1f, e * 0.5f)), new Color(1f, 1f, 0.9f, 0.25f * alfa));
            GUI.matrix = antes;
        }

        // ------------------------------------------------------------ Lápiz

        /// <summary>Un trazo de lápiz de «a» a «b» (píxeles), de «grosor» píxeles, con el grano del grafito.</summary>
        public static void Trazo(Vector2 a, Vector2 b, float grosor, Color c, float alfa)
        {
            Vector2 d = b - a;
            float largo = d.magnitude;
            if (largo < 0.5f || alfa <= 0.003f) return;
            Matrix4x4 antes = GUI.matrix;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            GUIUtility.RotateAroundPivot(ang, a);
            Color previo = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * alfa);
            var t = TexturaGrafito();
            float e = Escala;
            GUI.DrawTextureWithTexCoords(new Rect(a.x, a.y - grosor * 0.5f, largo, grosor), t, new Rect(a.x / (16f * e), 0f, largo / (16f * e), 1f));
            GUI.color = previo;
            GUI.matrix = antes;
        }

        /// <summary>Grosor del lápiz a esta escala.</summary>
        public static float Grosor { get { return Mathf.Max(1f, Mathf.Round(Escala * 0.75f)); } }

        /// <summary>
        /// Subrayado a lápiz bajo una palabra: un trazo algo ondulado, que no empieza ni acaba recto, y a veces un segundo
        /// repaso más corto. progreso (0–1) lo dibuja a medias (para que se vea hacerse).
        /// </summary>
        public static void Subrayado(float x0, float x1, float y, Color c, float alfa, int semilla, float progreso = 1f)
        {
            if (x1 <= x0 || progreso <= 0f) return;
            var r = new System.Random(semilla * 31 + 7);
            float e = Escala, g = Grosor;
            int tramos = Mathf.Clamp(Mathf.RoundToInt((x1 - x0) / (14f * e)), 2, 8);
            float fin = x0 + (x1 - x0) * Mathf.Clamp01(progreso);
            Vector2 antes = new Vector2(x0 - e, y + (float)(r.NextDouble() - 0.3) * e);
            for (int i = 1; i <= tramos; i++)
            {
                float x = Mathf.Lerp(x0, x1 + e, i / (float)tramos);
                var p = new Vector2(Mathf.Min(x, fin), y + (float)(r.NextDouble() - 0.5) * e * 0.9f - i * 0.12f * e);
                Trazo(antes, p, g, c, alfa);
                if (x >= fin) break;
                antes = p;
            }
            if (r.NextDouble() < 0.5 && progreso >= 1f)
            {
                float a = x0 + (x1 - x0) * 0.15f, b = x0 + (x1 - x0) * (0.7f + (float)r.NextDouble() * 0.25f);
                Trazo(new Vector2(a, y + g + e * 0.4f), new Vector2(b, y + g * 0.5f + e * 0.6f), g, c, alfa * 0.6f);
            }
        }

        /// <summary>
        /// Círculo a lápiz alrededor de «r»: una elipse algo torcida, de una vuelta y un poco más (la punta se pasa del
        /// principio), como se rodea a mano. progreso (0–1) la dibuja a medias.
        /// </summary>
        public static void Circulo(Rect r, Color c, float alfa, int semilla, float progreso = 1f)
        {
            if (progreso <= 0f) return;
            var rnd = new System.Random(semilla * 13 + 5);
            float e = Escala, g = Grosor;
            Vector2 centro = r.center;
            float rx = r.width * 0.5f + 4f * e, ry = r.height * 0.5f + 2.5f * e;
            float inicio = (float)(rnd.NextDouble() * Mathf.PI * 2f);
            float vuelta = Mathf.PI * 2f * (1.12f + (float)rnd.NextDouble() * 0.08f);
            float giro = (float)(rnd.NextDouble() - 0.5) * 0.12f;
            int n = 40;
            int hasta = Mathf.Max(1, Mathf.RoundToInt(n * Mathf.Clamp01(progreso)));
            float fase1 = (float)rnd.NextDouble() * 6f, fase2 = (float)rnd.NextDouble() * 6f;
            Vector2 previo = Vector2.zero;
            for (int i = 0; i <= hasta; i++)
            {
                float t = i / (float)n;
                float ang = inicio + vuelta * t;
                // El radio se abre un poco al cerrar (la segunda pasada no cae encima de la primera).
                float k = 1f + Mathf.Sin(ang * 2f + fase1) * 0.04f + Mathf.Sin(ang * 3f + fase2) * 0.03f + t * 0.06f;
                float px = Mathf.Cos(ang) * rx * k, py = Mathf.Sin(ang) * ry * k;
                var p = new Vector2(centro.x + px * Mathf.Cos(giro) - py * Mathf.Sin(giro), centro.y + px * Mathf.Sin(giro) + py * Mathf.Cos(giro));
                if (i > 0) Trazo(previo, p, g, c, alfa * (t > 1f ? 0.7f : 1f));
                previo = p;
            }
        }

        /// <summary>
        /// La raya de tiempo: una línea de lápiz que se va borrando de derecha a izquierda. Lo borrado deja un rastro
        /// sucio de goma. Con poco tiempo la punta tiembla (sin colores de alarma).
        /// </summary>
        public static void LineaQueSeBorra(Rect r, float queda, Color c, float alfa, int semilla)
        {
            queda = Mathf.Clamp01(queda);
            float e = Escala, g = Grosor;
            float y = r.center.y;
            float fin = r.x + r.width * queda;
            // Rastro de goma: gris claro, corrido, a lo largo de lo borrado.
            if (queda < 1f)
            {
                Caja(new Rect(fin, y - g * 1.5f, r.xMax - fin, g * 3f), new Color(c.r, c.g, c.b, 0.06f * alfa));
                Trazo(new Vector2(fin, y + e * 0.3f), new Vector2(r.xMax, y - e * 0.2f), g, c, 0.12f * alfa);
            }
            if (queda <= 0f) return;
            float tiembla = queda < 0.3f ? Mathf.Round(Mathf.Sin(Time.unscaledTime * 31f + semilla) * e * 0.6f) : 0f;
            var rnd = new System.Random(semilla);
            int tramos = Mathf.Clamp(Mathf.RoundToInt(r.width / (18f * e)), 2, 12);
            Vector2 a = new Vector2(r.x, y);
            for (int i = 1; i <= tramos; i++)
            {
                float x = Mathf.Lerp(r.x, r.xMax, i / (float)tramos);
                float dy = (float)(rnd.NextDouble() - 0.5) * e * 0.8f;
                var b = new Vector2(Mathf.Min(x, fin), y + dy);
                if (x >= fin) b.y += tiembla;
                Trazo(a, b, g * (queda < 0.3f ? 1.4f : 1f), c, alfa);
                if (x >= fin) break;
                a = b;
            }
        }

        /// <summary>Tachón: rayas en zigzag sobre una palabra (lo que Daniel no quiso dejar escrito).</summary>
        public static void Tachon(Rect r, Color c, float alfa, int semilla)
        {
            var rnd = new System.Random(semilla * 3 + 1);
            float g = Grosor;
            int n = 5 + rnd.Next(4);
            Vector2 a = new Vector2(r.x, r.center.y);
            for (int i = 1; i <= n; i++)
            {
                float x = Mathf.Lerp(r.x, r.xMax, i / (float)n);
                float y = (i % 2 == 0 ? r.y + r.height * 0.25f : r.yMax - r.height * 0.25f) + (float)(rnd.NextDouble() - 0.5) * r.height * 0.2f;
                var b = new Vector2(x, y);
                Trazo(a, b, g * 1.2f, c, alfa);
                a = b;
            }
        }

        // ------------------------------------------------------------ La tecla

        /// <summary>
        /// Tecla de máquina de escribir (13 × 13 texels): aro de metal con brillo arriba a la izquierda, cara negra algo
        /// cóncava y el canto en sombra abajo. La letra se escribe encima con la de máquina.
        /// </summary>
        static Texture2D TexturaTecla()
        {
            const string clave = "tecla";
            Texture2D t;
            if (cache.TryGetValue(clave, out t) && t != null) return t;
            const int n = 13;
            var px = new Color32[n * n];
            float c = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int fila = n - 1 - y;
                    float dx = x - c, dy = fila - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color32 col = new Color32(0, 0, 0, 0);
                    if (d <= c + 0.35f)
                    {
                        if (d > c - 1.3f)
                        {
                            // Aro de metal: claro arriba a la izquierda, oscuro abajo a la derecha.
                            float luz = Mathf.Clamp01(0.5f - (dx + dy) / (2.2f * c));
                            byte v = (byte)(70 + luz * 130);
                            col = new Color32(v, v, (byte)(v - 6), 255);
                        }
                        else
                        {
                            // Cara: negra, con un canto algo más claro arriba (cóncava) y el fondo más hondo.
                            float k = Mathf.Clamp01(-dy / c) * 0.6f;
                            byte v = (byte)(22 + k * 18);
                            col = new Color32(v, v, (byte)(v + 1), 255);
                        }
                    }
                    px[y * n + x] = col;
                }
            t = Nueva(n, n, px);
            cache[clave] = t;
            return t;
        }

        /// <summary>Lado de la tecla para una letra de estilo «s» (alto del renglón y un poco más).</summary>
        public static float LadoTecla(GUIStyle s)
        {
            float e = Escala;
            float lado = Mathf.Ceil(s.lineHeight) + 3 * e;
            return Mathf.Round(lado / e) * e;
        }

        /// <summary>La tecla en «r» (cuadrado) con su letra, y su sombra de un texel en la mesa.</summary>
        public static void Tecla(Rect r, string letra, GUIStyle s, float alfa)
        {
            if (alfa <= 0.003f) return;
            float e = Escala;
            Color previo = GUI.color;
            // Hilo interfaces 2: la tecla pintada (aro de metal, cara negra); si falta la lámina, la de píxel de antes.
            if (!LaminasFog.Encajada("tecla", r, 12f, 12f, 12f, 12f, alfa))
            {
                var t = TexturaTecla();
                GUI.color = new Color(0f, 0f, 0f, 0.55f * alfa);
                GUI.DrawTexture(new Rect(r.x + e, r.y + e, r.width, r.height), t, ScaleMode.StretchToFill, true);
                GUI.color = new Color(1f, 1f, 1f, alfa);
                GUI.DrawTexture(r, t, ScaleMode.StretchToFill, true);
            }
            GUI.color = previo;
            if (string.IsNullOrEmpty(letra) || s == null) return;
            var f = s.font; int tam = s.fontSize; var al = s.alignment;
            var m = Maquina;
            if (m != null) s.font = m;
            s.fontSize = Mathf.Max(8, Mathf.RoundToInt(r.height * (letra.Length > 1 ? 0.42f : 0.62f)));
            s.alignment = TextAnchor.MiddleCenter;
            s.wordWrap = false;
            s.normal.textColor = new Color(BlancoRoto.r, BlancoRoto.g, BlancoRoto.b, alfa);
            GUI.Label(new Rect(r.x, r.y - e * 0.5f, r.width, r.height), letra, s);
            s.font = f; s.fontSize = tam; s.alignment = al;
        }

        /// <summary>
        /// Ancho de un pie de teclas: «[E] seguir   [A] [D] pasar página» se pinta con cada [X] como una tecla de máquina y el
        /// resto en minúscula, sin caja.
        /// </summary>
        public static float AnchoPie(string pie, GUIStyle s)
        {
            if (string.IsNullOrEmpty(pie) || s == null) return 0f;
            float e = Escala, lado = LadoTecla(s), x = 0f;
            s.wordWrap = false;
            foreach (var trozo in Trozos(pie))
            {
                if (trozo.Length > 2 && trozo[0] == '[' && trozo[trozo.Length - 1] == ']')
                {
                    string letra = trozo.Substring(1, trozo.Length - 2);
                    x += (letra.Length > 2 ? Mathf.Ceil(s.CalcSize(new GUIContent(letra)).x) + 4 * e : lado) + 2 * e;
                }
                else x += Mathf.Ceil(s.CalcSize(new GUIContent(trozo)).x);
            }
            return x;
        }

        /// <summary>
        /// Pinta un pie de teclas en «r» (alineado a la izquierda, al centro o a la derecha según «ancla»). Las teclas de
        /// una o dos letras van redondas; las largas (Esc, Intro) en una placa de máquina. Texto con sombra fina si «sombra».
        /// </summary>
        public static void Pie(Rect r, string pie, GUIStyle s, Color c, float alfa, TextAnchor ancla, bool sombra)
        {
            if (string.IsNullOrEmpty(pie) || s == null || alfa <= 0.003f) return;
            float e = Escala, lado = LadoTecla(s), total = AnchoPie(pie, s);
            float x = r.x;
            if (ancla == TextAnchor.UpperCenter || ancla == TextAnchor.MiddleCenter || ancla == TextAnchor.LowerCenter) x = r.x + (r.width - total) * 0.5f;
            else if (ancla == TextAnchor.UpperRight || ancla == TextAnchor.MiddleRight || ancla == TextAnchor.LowerRight) x = r.xMax - total;
            x = Mathf.Round(x);
            float yMedio = r.y + r.height * 0.5f;
            foreach (var trozo in Trozos(pie))
            {
                if (trozo.Length > 2 && trozo[0] == '[' && trozo[trozo.Length - 1] == ']')
                {
                    string letra = trozo.Substring(1, trozo.Length - 2);
                    if (letra.Length > 2)
                    {
                        float wl = Mathf.Ceil(s.CalcSize(new GUIContent(letra)).x) + 4 * e;
                        Placa(new Rect(x, Mathf.Round(yMedio - lado * 0.5f), wl, lado), letra, s, alfa);
                        x += wl + 2 * e;
                    }
                    else
                    {
                        Tecla(new Rect(x, Mathf.Round(yMedio - lado * 0.5f), lado, lado), letra, s, alfa);
                        x += lado + 2 * e;
                    }
                    continue;
                }
                float wt = Mathf.Ceil(s.CalcSize(new GUIContent(trozo)).x);
                float ht = Mathf.Ceil(s.lineHeight);
                var rt = new Rect(x, Mathf.Round(yMedio - ht * 0.5f), wt + 2 * e, ht);
                s.alignment = TextAnchor.UpperLeft; s.wordWrap = false;
                if (sombra)
                {
                    float d = Mathf.Max(1f, Mathf.Round(s.fontSize / 18f));
                    s.normal.textColor = new Color(Sombra.r, Sombra.g, Sombra.b, Sombra.a * alfa * alfa);
                    GUI.Label(new Rect(rt.x + d, rt.y + d, rt.width, rt.height), trozo, s);
                }
                s.normal.textColor = new Color(c.r, c.g, c.b, c.a * alfa);
                GUI.Label(rt, trozo, s);
                x += wt;
            }
        }

        /// <summary>Tecla larga (Esc, Intro, Espacio): placa negra con el canto de metal arriba y abajo, sin esquinas redondas.</summary>
        public static void Placa(Rect r, string letra, GUIStyle s, float alfa)
        {
            float e = Escala;
            // Hilo interfaces 2: la tecla larga pintada (esc, espacio); si falta, la placa de rectángulos de antes.
            if (!LaminasFog.TresCortes("tecla_larga", r, 12f, 48f, alfa))
            {
                Caja(new Rect(r.x + e, r.y + e, r.width, r.height), new Color(0f, 0f, 0f, 0.55f * alfa));
                Caja(r, new Color(0.30f, 0.30f, 0.28f, alfa));
                Caja(new Rect(r.x, r.y, r.width, e), new Color(0.62f, 0.62f, 0.58f, alfa));
                Caja(new Rect(r.x + e, r.y + e, r.width - 2 * e, r.height - 2 * e), new Color(0.09f, 0.09f, 0.09f, alfa));
            }
            var f = s.font; int tam = s.fontSize; var al = s.alignment;
            if (Maquina != null) s.font = Maquina;
            s.fontSize = Mathf.Max(8, Mathf.RoundToInt(r.height * 0.5f));
            s.alignment = TextAnchor.MiddleCenter; s.wordWrap = false;
            s.normal.textColor = new Color(BlancoRoto.r, BlancoRoto.g, BlancoRoto.b, alfa);
            GUI.Label(r, letra.ToLowerInvariant(), s);
            s.font = f; s.fontSize = tam; s.alignment = al;
        }

        static readonly List<string> trozos = new List<string>();

        /// <summary>«[A] [D] pasar página» → «[A]», « », «[D]», « pasar página». Las acciones van en minúscula.</summary>
        static List<string> Trozos(string pie)
        {
            trozos.Clear();
            int i = 0;
            while (i < pie.Length)
            {
                int a = pie.IndexOf('[', i);
                if (a < 0) { trozos.Add(Minuscula(pie.Substring(i))); break; }
                int b = pie.IndexOf(']', a);
                if (b < 0) { trozos.Add(Minuscula(pie.Substring(i))); break; }
                if (a > i) trozos.Add(Minuscula(pie.Substring(i, a - i)));
                trozos.Add(pie.Substring(a, b - a + 1));
                i = b + 1;
            }
            return trozos;
        }

        static string Minuscula(string t)
        {
            return string.IsNullOrEmpty(t) ? t : t.ToLower(System.Globalization.CultureInfo.GetCultureInfo("es-ES"));
        }

        // ------------------------------------------------------------ Qué papel lleva cada carta

        /// <summary>
        /// El papel de una carta de evento: el campo «papel» de sus datos si lo tiene (cuartilla, hueso, membrete, cebolla,
        /// cartulina) y, si no, por su id: bandos y partes a máquina en papel cebolla, esquelas en cartulina, lo de Vértice y
        /// del Gobierno Civil con membrete; lo demás lo apunta Daniel en una cuartilla.
        /// </summary>
        public static TipoPapel PapelDeCarta(string id, string papel)
        {
            if (!string.IsNullOrEmpty(papel))
            {
                switch (papel.Trim().ToLowerInvariant())
                {
                    case "cuartilla": return TipoPapel.Cuartilla;
                    case "hueso": case "nota": return TipoPapel.Hueso;
                    case "membrete": return TipoPapel.Membrete;
                    case "cebolla": case "maquina": return TipoPapel.Cebolla;
                    case "cartulina": case "esquela": return TipoPapel.Cartulina;
                    case "libreta": case "diario": return TipoPapel.Libreta;
                }
            }
            string i = (id ?? string.Empty).ToLowerInvariant();
            if (i.Contains("esquela")) return TipoPapel.Cartulina;
            if (i.Contains("bando") || i.Contains("expediente") || i.Contains("_parte") || i.StartsWith("cierre")) return TipoPapel.Cebolla;
            if (i.Contains("vertice") || i.Contains("gobierno") || i.Contains("membrete")) return TipoPapel.Membrete;
            return TipoPapel.Cuartilla;
        }

        /// <summary>Semilla estable a partir de un texto (el id de la carta, la fecha de la entrada).</summary>
        public static int Semilla(string t)
        {
            unchecked
            {
                int h = 23;
                if (t != null) for (int i = 0; i < t.Length; i++) h = h * 31 + t[i];
                return h & 0x7FFFFFFF;
            }
        }
    }
}
