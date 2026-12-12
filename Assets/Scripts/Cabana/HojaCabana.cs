using System.Collections.Generic;
using TheFog.Entorno;
using TheFog.Interfaz;
using TheFog.Puesto;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheFog.Cabana
{
    /// <summary>
    /// Hilo cabaña: una hoja escrita a mano en pantalla (CARTAS_SOFIA.md, apartado 2). Si existe la imagen 2D
    /// (Resources/Retratos/&lt;id&gt;), se enseña a la izquierda y la transcripción, sobre papel, al lado, para que se lea bien.
    /// Si falta, la transcripción va sola sobre la hoja de papel que ya usa el juego («UI/papel»).
    /// Lo tachado («~~así~~») se escribe y se tacha con una raya: se lee lo que Daniel no quiso decir.
    /// Opcionalmente, opciones debajo del texto (1–9, W/S o flechas, E/Intro). Sin opciones, E/Intro sigue.
    /// No sabe nada del motor: quien la usa lee TomarEleccion() y TomarSeguir().
    /// Hilo interfaz: la hoja es de papel de verdad (PapelFog): la carta 1 de Sofía en cuartilla, las otras en papel de
    /// carta, el borrador de Daniel en la hoja de su libreta; letra de Sofía (azul, redonda) o de Daniel (lápiz, pequeña);
    /// lo tachado, con una raya de lápiz. Las opciones, apuntadas a mano en una cuartilla al lado, y la marcada rodeada.
    /// </summary>
    public class HojaCabana : MonoBehaviour
    {
        const float PausaTeclas = 0.35f;

        /// <summary>Mientras devuelva true (la pausa del juego) no se pinta ni se leen teclas.</summary>
        public System.Func<bool> enPausa;

        bool abierta;
        string imagen, titulo, fecha, texto, pie;
        readonly List<string> opciones = new List<string>();
        readonly List<bool> libres = new List<bool>();
        int marcada, eleccion = -1, frameAbierta;
        bool seguir;
        float tAbierta;

        readonly Dictionary<string, Texture2D> imagenes = new Dictionary<string, Texture2D>();
        GUIStyle sTexto, sOpcion, sPie, sTitulo;
        int altoHecho, tamTexto;
        Font fuenteNota, fuenteHud, fuenteTitulo;
        readonly GUIContent medida = new GUIContent();
        List<LineaPintada> cacheLineas;      // la maqueta del texto, hasta que cambie el texto o la pantalla
        string cacheTexto; float cacheAncho, cacheAlto;

        static readonly Color cTinta = new Color(0.22f, 0.16f, 0.13f), cPapel = new Color(0.87f, 0.81f, 0.65f),
                              cTexto = new Color(0.83f, 0.81f, 0.75f), cApagado = new Color(0.57f, 0.57f, 0.60f),
                              cAmbar = new Color(0.91f, 0.71f, 0.40f), cRojo = new Color(0.84f, 0.22f, 0.16f);

        public bool Abierta { get { return abierta; } }
        static readonly List<HojaCabana> todas = new List<HojaCabana>();
        /// <summary>Coordinador, 2/12/2026: hay alguna hoja del escritorio abierta (para que nadie más pinte encima).</summary>
        public static bool AlgunaAbierta { get { foreach (var h in todas) if (h != null && h.abierta) return true; return false; } }
        public static void CerrarTodas() { foreach (var h in todas) if (h != null && h.abierta) h.Cerrar(); }
        void OnEnable() { if (!todas.Contains(this)) todas.Add(this); }
        void OnDisable() { todas.Remove(this); }

        // Hilo interfaz: papel y letra según de quién es la hoja (por el id de su imagen).
        readonly OpcionesFog escritas = new OpcionesFog();
        Letra letraHecha = (Letra)(-1);

        void PapelYLetra(out TipoPapel papel, out Letra letra)
        {
            string id = (imagen ?? string.Empty).ToLowerInvariant();
            if (id.Contains("sofia")) { letra = Letra.Sofia; papel = id.EndsWith("_1") ? TipoPapel.Cuartilla : TipoPapel.Hueso; }
            else if (id.Contains("abuelo")) { letra = Letra.Abuelo; papel = TipoPapel.Cuartilla; }
            else if (id.Contains("daniel_2")) { letra = Letra.Daniel; papel = TipoPapel.Libreta; }
            else if (id.Contains("daniel") || id.Contains("sobre")) { letra = Letra.Daniel; papel = TipoPapel.Hueso; }
            else { letra = Letra.Daniel; papel = TipoPapel.Cuartilla; }
        }

        public void Mostrar(string imagen, string titulo, string fecha, string texto, IList<string> opciones, IList<bool> libres, string pie)
        {
            abierta = true;
            this.imagen = imagen; this.titulo = titulo; this.fecha = fecha; this.texto = texto ?? ""; this.pie = pie;
            this.opciones.Clear(); this.libres.Clear();
            if (opciones != null)
                for (int i = 0; i < opciones.Count; i++)
                {
                    this.opciones.Add(opciones[i] ?? "");
                    this.libres.Add(libres == null || i >= libres.Count || libres[i]);
                }
            marcada = 0;
            if (!Libre(marcada)) marcada = Proxima(marcada, 1);
            eleccion = -1; seguir = false;
            tAbierta = Time.unscaledTime; frameAbierta = Time.frameCount;
        }

        public void Cerrar() { abierta = false; opciones.Clear(); libres.Clear(); eleccion = -1; seguir = false; }
        public int TomarEleccion() { int e = eleccion; eleccion = -1; return e; }
        public bool TomarSeguir() { bool s = seguir; seguir = false; return s; }

        bool Libre(int i) { return i >= 0 && i < libres.Count && libres[i]; }

        int Proxima(int desde, int paso)
        {
            int n = opciones.Count;
            if (n == 0) return 0;
            for (int k = 1; k <= n; k++)
            {
                int i = ((desde + paso * k) % n + n) % n;
                if (Libre(i)) return i;
            }
            return Mathf.Clamp(desde, 0, n - 1);
        }

        bool Pausado() { return enPausa != null && enPausa(); }

        void Update()
        {
            if (!abierta || Pausado() || Time.frameCount <= frameAbierta + 1) return;
            if (TheFog.Vistas.VistaFog.Visible) return;
            bool listo = Time.unscaledTime - tAbierta > PausaTeclas;
            if (opciones.Count == 0)
            {
                if (listo && PInput.Confirm) seguir = true;
                return;
            }
            int n = PInput.NumberPressed();
            var k = Keyboard.current;
            if (n < 0 && k != null)
            {
                if (k.digit5Key.wasPressedThisFrame || k.numpad5Key.wasPressedThisFrame) n = 4;
                else if (k.digit6Key.wasPressedThisFrame || k.numpad6Key.wasPressedThisFrame) n = 5;
            }
            if (n >= 0) { if (listo && Libre(n)) { marcada = n; eleccion = n; } return; }
            int paso = PInput.AdjustY;
            if (k != null)
            {
                if (k.wKey.wasPressedThisFrame) paso += 1;
                if (k.sKey.wasPressedThisFrame) paso -= 1;
            }
            if (paso != 0) marcada = Proxima(marcada, -paso);
            else if (listo && PInput.Confirm && Libre(marcada)) eleccion = marcada;
        }

        // ------------------------------------------------------------ Pintar

        Texture2D Imagen(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            Texture2D t;
            if (!imagenes.TryGetValue(id, out t))
            {
                t = Resources.Load<Texture2D>("Retratos/" + id);
                imagenes[id] = t;                 // también el null: no se busca cada frame
            }
            return t;
        }

        void Preparar()
        {
            if (sTexto != null && altoHecho == Screen.height) return;
            altoHecho = Screen.height;
            float h = Screen.height;
            if (fuenteNota == null) fuenteNota = UiFog.Fuente(null, "SpecialElite-Regular");
            if (fuenteHud == null) fuenteHud = UiFog.Fuente(null, "BarlowCondensed-Medium");
            if (fuenteTitulo == null) fuenteTitulo = UiFog.Fuente(null, "BarlowCondensed-SemiBold");
            sTexto = Estilo(fuenteNota, Mathf.Max(13, Mathf.RoundToInt(h / 40f)), cTinta);
            sTitulo = Estilo(fuenteTitulo, Mathf.Max(12, Mathf.RoundToInt(h / 50f)), cTinta);
            sOpcion = Estilo(fuenteHud, Mathf.Max(15, Mathf.RoundToInt(h / 36f)), cTexto);
            sPie = Estilo(fuenteHud, Mathf.Max(12, Mathf.RoundToInt(h / 52f)), cApagado);
        }

        static GUIStyle Estilo(Font f, int tam, Color c)
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = tam, wordWrap = false, richText = false, clipping = TextClipping.Overflow };
            if (f != null) s.font = f;
            s.normal.textColor = c;
            s.padding = new RectOffset(0, 0, 0, 0);
            s.margin = new RectOffset(0, 0, 0, 0);
            return s;
        }

        static void Caja(Rect r, Color c)
        {
            var antes = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = antes;
        }

        void OnGUI()
        {
            if (!abierta || Pausado()) return;
            if (TheFog.Vistas.VistaFog.Visible) return;     // coordinador, 2/12/2026: una sola pantalla a la vez
            GUI.depth = -21;
            Preparar();
            float w = Screen.width, h = Screen.height;
            Caja(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.78f));

            var img = Imagen(imagen);
            float altoOpc = opciones.Count * sOpcion.fontSize * 1.45f;
            Rect papel;
            if (img != null)
            {
                // La imagen a la izquierda, entera; la transcripción, al lado.
                Rect zona = new Rect(w * 0.03f, h * 0.06f, w * 0.55f, h * 0.88f);
                float esc = Mathf.Min(zona.width / img.width, zona.height / img.height);
                Rect r = new Rect(0f, 0f, img.width * esc, img.height * esc);
                r.center = zona.center;
                GUI.DrawTexture(r, img, ScaleMode.ScaleToFit, true);
                papel = new Rect(w * 0.60f, h * 0.05f, w * 0.37f, h * 0.90f);
            }
            else
            {
                float ancho = Mathf.Min(w * 0.5f, h * 0.82f);
                papel = new Rect((w - ancho) * 0.5f, h * 0.04f, ancho, h * 0.92f);
                if (opciones.Count > 0) papel.x = w * 0.08f;   // con opciones, el papel a la izquierda y ellas a la derecha
            }
            // Hilo interfaz: papel de verdad, algo girado, con la letra de quien escribe.
            TipoPapel tipo; Letra letra;
            PapelYLetra(out tipo, out letra);
            if (letra != letraHecha)
            {
                letraHecha = letra; cacheLineas = null;
                sTexto.font = PapelFog.Fuente(letra);
                sTitulo.font = PapelFog.Fuente(letra);
            }
            Color tinta = PapelFog.Tinta(letra);
            sTexto.normal.textColor = tinta; sTitulo.normal.textColor = tinta;
            int semillaHoja = PapelFog.Semilla(imagen ?? titulo);
            Matrix4x4 antesHoja = PapelFog.Hoja(papel, tipo, semillaHoja, ((semillaHoja % 5) - 2) * 0.4f, 1f, Color.white);

            float m = papel.width * 0.09f;
            Rect dentro = new Rect(papel.x + m, papel.y + m * 0.8f, papel.width - 2f * m, papel.height - 1.6f * m);
            float y = dentro.y;
            if (!string.IsNullOrEmpty(fecha))
            {
                medida.text = fecha;
                Vector2 t = sTexto.CalcSize(medida);
                GUI.Label(new Rect(dentro.xMax - t.x, y, t.x, t.y), fecha, sTexto);
                y += t.y * 1.6f;
            }
            if (!string.IsNullOrEmpty(titulo))
            {
                medida.text = titulo.ToUpperInvariant();
                Vector2 t = sTitulo.CalcSize(medida);
                GUI.Label(new Rect(dentro.x, y, t.x, t.y), medida.text, sTitulo);
                y += t.y * 1.8f;
            }
            // El texto se encoge hasta caber en la hoja.
            Rect cuerpo = new Rect(dentro.x, y, dentro.width, dentro.yMax - y);
            if (cacheLineas == null || cacheTexto != texto || !Mathf.Approximately(cacheAncho, cuerpo.width) || !Mathf.Approximately(cacheAlto, cuerpo.height))
            {
                int tam = Mathf.Max(13, Mathf.RoundToInt(h / 40f));
                for (; tam >= 10; tam--)
                {
                    sTexto.fontSize = tam;
                    float alto;
                    cacheLineas = Maquetar(texto, cuerpo.width, out alto);
                    if (alto <= cuerpo.height) break;
                }
                tamTexto = Mathf.Max(10, tam);
                cacheTexto = texto; cacheAncho = cuerpo.width; cacheAlto = cuerpo.height;
            }
            sTexto.fontSize = tamTexto;
            Pintar(cacheLineas, cuerpo.x, cuerpo.y);
            sTexto.fontSize = Mathf.Max(13, Mathf.RoundToInt(h / 40f));
            GUI.matrix = antesHoja;                                  // Hilo interfaz

            // Hilo interfaz: opciones escritas a mano, sin panel: en una cuartilla al lado del papel (la marcada se rodea a
            // lápiz) o, con imagen, debajo de ella sobre lo oscuro (la marcada se subraya). Pie con las teclas dibujadas.
            if (opciones.Count > 0)
            {
                float e = PapelFog.Escala;
                if (img != null)
                {
                    Rect zonaOpc = new Rect(w * 0.06f, 0f, w * 0.50f, 0f);
                    zonaOpc.height = escritas.Medir(opciones, zonaOpc.width);
                    zonaOpc.y = h * 0.90f - zonaOpc.height;
                    escritas.Dibujar(zonaOpc, opciones, Libre, marcada, -1, -1f, 1f, true, 515);
                }
                else
                {
                    float anchoNota = Mathf.Min(w - papel.xMax - w * 0.06f, 150 * e);
                    float altoOpc2 = escritas.Medir(opciones, anchoNota - 20 * e);
                    Rect nota = new Rect(papel.xMax + w * 0.03f, h * 0.5f - (altoOpc2 + 24 * e) * 0.5f, anchoNota, altoOpc2 + 24 * e);
                    Matrix4x4 antesNota = PapelFog.Hoja(nota, TipoPapel.Cuartilla, 616, 1.8f, 1f, Color.white);
                    escritas.Dibujar(new Rect(nota.x + 10 * e, nota.y + 12 * e, nota.width - 20 * e, altoOpc2), opciones, Libre, marcada, -1, -1f, 1f, false, 616);
                    GUI.matrix = antesNota;
                }
            }
            if (!string.IsNullOrEmpty(pie))
            {
                float lado = PapelFog.LadoTecla(sPie);
                PapelFog.Pie(new Rect(0f, h * 0.965f - lado * 0.5f, w, lado), pie, sPie, cApagado, 1f, TextAnchor.MiddleCenter, true);
            }
        }

        // ------------------------------------------------------------ Maquetar con tachados

        struct PalabraPintada { public string texto; public float x, ancho; public bool tachado, tachaHueco; }
        class LineaPintada { public readonly List<PalabraPintada> palabras = new List<PalabraPintada>(); public float y; }

        float Ancho(string s) { medida.text = s; return sTexto.CalcSize(medida).x; }

        /// <summary>Reparte el texto en renglones del ancho dado. Párrafos con «\n\n»; «\n» suelto, salto de renglón.</summary>
        List<LineaPintada> Maquetar(string t, float ancho, out float alto)
        {
            var lineas = new List<LineaPintada>();
            float renglon = sTexto.fontSize * 1.5f, espacio = Ancho("a a") - Ancho("aa");
            float y = 0f;
            foreach (string parrafo in (t ?? "").Replace("\r", "").Split(new[] { "\n\n" }, System.StringSplitOptions.None))
            {
                foreach (string linea in parrafo.Split('\n'))
                {
                    var actual = new LineaPintada { y = y };
                    float x = 0f;
                    // Palabras con su marca de tachado.
                    var palabras = new List<KeyValuePair<string, bool>>();
                    foreach (var trozo in DatosEscritorio.Trozos(linea))
                        foreach (string p in trozo.texto.Split(' '))
                            if (p.Length > 0) palabras.Add(new KeyValuePair<string, bool>(p, trozo.tachado));
                    for (int i = 0; i < palabras.Count; i++)
                    {
                        float a = Ancho(palabras[i].Key);
                        if (x > 0f && x + a > ancho)
                        {
                            lineas.Add(actual);
                            y += renglon;
                            actual = new LineaPintada { y = y };
                            x = 0f;
                        }
                        bool siguienteTachada = i + 1 < palabras.Count && palabras[i + 1].Value && palabras[i].Value;
                        actual.palabras.Add(new PalabraPintada { texto = palabras[i].Key, x = x, ancho = a, tachado = palabras[i].Value, tachaHueco = siguienteTachada });
                        x += a + espacio;
                    }
                    lineas.Add(actual);
                    y += renglon;
                }
                y += renglon * 0.55f;           // entre párrafos, medio renglón más
            }
            alto = y;
            return lineas;
        }

        void Pintar(List<LineaPintada> lineas, float x0, float y0)
        {
            if (lineas == null) return;
            float espacio = Ancho("a a") - Ancho("aa");
            float grueso = Mathf.Max(1f, tamTexto / 11f);
            foreach (var l in lineas)
                foreach (var p in l.palabras)
                {
                    medida.text = p.texto;
                    Vector2 t = sTexto.CalcSize(medida);
                    GUI.Label(new Rect(x0 + p.x, y0 + l.y, t.x + 2f, t.y), p.texto, sTexto);
                    if (p.tachado)
                    {
                        float largo = p.ancho + (p.tachaHueco ? espacio : 0f);
                        // Hilo interfaz: la raya del tachado, a lápiz y algo torcida.
                        float yT = y0 + l.y + t.y * 0.52f;
                        PapelFog.Trazo(new Vector2(x0 + p.x - 1f, yT + grueso * 0.3f), new Vector2(x0 + p.x + largo + 1f, yT - grueso * 0.3f), grueso, sTexto.normal.textColor, 1f);
                    }
                }
        }
    }
}
