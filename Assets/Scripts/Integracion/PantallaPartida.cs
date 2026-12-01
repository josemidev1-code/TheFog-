using System.Collections.Generic;
using TheFog.Dialogo;
using TheFog.Entorno;
using TheFog.Interfaz;
using TheFog.Puesto;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheFog.Integracion
{
    /// <summary>
    /// Hilo integración: las pantallas del motor de partida en el bosque, con la misma piel que el resto del juego
    /// (papel del diario «UI/papel», panel del kit «UI/fog/panel», puntero rojo, ámbar en la opción marcada, mismas fuentes y
    /// colores que BosqueInterfaz y DialogoPantalla). Encima, grano y viñeta: el mundo 3D se sigue viendo detrás, apagado.
    ///   · Carta: hoja de papel con el origen (LA EMISORA, LAS CÁMARAS…), el título y el texto, y las opciones al lado.
    ///     Tras elegir, el resultado se escribe en la misma hoja, a lápiz. Las alucinaciones llevan la tinta algo doble
    ///     y el papel un pelo más verde: el jugador no debe poder decir por qué.
    ///   · Puerta: oscuro, lo que se oye tras la puerta y, si se mira por la mirilla, un círculo con lo que se ve.
    ///   · Página: hoja suelta (la madrugada).
    /// Teclas como en DialogoReproductor: 1–9 eligen; flechas, W/S o cruceta mueven la marca; E / Intro / Espacio / A
    /// confirman. La tecla que abre la pantalla no cuenta y nada se acepta en los primeros 0,35 s.
    /// No sabe nada del motor: quien la usa lee TomarEleccion() y TomarSeguir().
    /// Hilo diálogos 2: una carta con «imagen» la enseña (Resources/Retratos/, RetratosFog): sale del negro, se ve sola un
    /// momento y luego entra la hoja encima; una «mirilla_…» se ve en el círculo. En la puerta, al mirar, la imagen del
    /// visitante se ve dentro del círculo de la mirilla, con lo que se nota escrito encima. Si falta el archivo, como antes.
    /// Hilo interfaz: la carta sale en el papel que toca según su origen (cuartilla de Daniel, membrete, papel cebolla,
    /// cartulina de esquela; PapelFog.PapelDeCarta), a máquina o a mano, girada y con la luz del flexo; las opciones van
    /// escritas a lápiz en el margen y la elegida queda rodeada. En la puerta, las opciones son líneas a mano sin panel.
    /// Solo cambia el dibujo: teclas, tiempos y elecciones, como estaban.
    /// </summary>
    public class PantallaPartida : MonoBehaviour
    {
        public enum Modo { Nada, Carta, Puerta, Pagina }

        public static PantallaPartida Crear(GameObject anfitrion)
        {
            var p = anfitrion.GetComponent<PantallaPartida>();
            if (p == null) p = anfitrion.AddComponent<PantallaPartida>();
            p.juego = anfitrion.GetComponent<BosqueJuego>();
            return p;
        }

        const float PausaTeclas = 0.35f;

        BosqueJuego juego;
        Modo modo = Modo.Nada;
        string origen, titulo, cuerpo, resultado, mirilla, pie, fecha;
        readonly List<string> opciones = new List<string>();
        readonly List<bool> disponibles = new List<bool>();
        int marcada, eleccion = -1;
        bool seguir, alucinacion;
        float tAbierta, queda = -1f;
        int frameAbierta = -10;
        // Hilo diálogos 2: imagen de la carta o de la mirilla.
        const float TImagenSola = 0.9f, TImagenEntra = 0.4f;
        string imagen;
        float tImagen;
        Texture ImagenTex { get { return string.IsNullOrEmpty(imagen) ? null : RetratosFog.Cargar(imagen); } }
        /// <summary>La carta tiene imagen y aún no ha entrado la hoja (no se aceptan teclas).</summary>
        bool ImagenSola { get { return modo == Modo.Carta && resultado == null && ImagenTex != null && Time.time - tImagen < TImagenSola; } }

        public Modo ModoActual { get { return modo; } }
        public bool Abierta { get { return modo != Modo.Nada; } }
        /// <summary>Hay opciones a la vista (si no, solo se espera «seguir»).</summary>
        public bool EsperandoEleccion { get { return modo != Modo.Nada && opciones.Count > 0 && resultado == null; } }
        public int Marcada { get { return marcada; } }
        public int Opciones { get { return opciones.Count; } }
        public bool Disponible(int i) { return i >= 0 && i < disponibles.Count && disponibles[i]; }
        public string TextoOpcion(int i) { return i >= 0 && i < opciones.Count ? opciones[i] : null; }
        public string Titulo { get { return titulo; } }
        public string Mirilla { get { return mirilla; } }

        // ------------------------------------------------------------ API

        // Hilo interfaz: el papel de la próxima carta (lo pone quien la enseña justo antes de MostrarCarta).
        TipoPapel papel = TipoPapel.Cuartilla;
        bool papelPedido;
        int semillaPapel;
        string elegidaTexto;
        readonly OpcionesFog escritas = new OpcionesFog();

        /// <summary>Hilo interfaz: papel de la carta que se va a enseñar (id de la carta y su campo opcional «papel»).</summary>
        public void PapelDeCarta(string id, string papelDatos)
        {
            papel = PapelFog.PapelDeCarta(id, papelDatos);
            semillaPapel = PapelFog.Semilla(id);
            papelPedido = true;
        }

        public void MostrarCarta(string origen, string titulo, string cuerpo, IList<string> opciones, IList<bool> disponibles,
                                 string pie, bool alucinacion, string imagen = null)
        {
            Abrir(Modo.Carta);
            // Hilo interfaz: si nadie pidió papel, cuartilla de Daniel (con la semilla del título, para que no cambie).
            if (!papelPedido) { papel = TipoPapel.Cuartilla; semillaPapel = PapelFog.Semilla(titulo); }
            papelPedido = false;
            this.imagen = imagen; tImagen = Time.time;          // Hilo diálogos 2
            this.origen = origen; this.titulo = titulo; this.cuerpo = cuerpo; this.alucinacion = alucinacion;
            PonerOpciones(opciones, disponibles, pie);
        }

        /// <summary>mirilla = lo que se ve al mirar (null = no ha mirado). Se puede llamar otra vez con la pantalla abierta.</summary>
        public void MostrarPuerta(string cabecera, string titulo, string cuerpo, string mirilla, IList<string> opciones, IList<bool> disponibles, string pie)
        {
            if (modo != Modo.Puerta) { Abrir(Modo.Puerta); imagen = null; }
            origen = cabecera; this.titulo = titulo; this.cuerpo = cuerpo; this.mirilla = mirilla; alucinacion = false;
            resultado = null;
            PonerOpciones(opciones, disponibles, pie);
        }

        public void MostrarPagina(string titulo, string fecha, string cuerpo, string pie)
        {
            Abrir(Modo.Pagina);
            semillaPapel = PapelFog.Semilla(fecha);      // Hilo interfaz
            this.titulo = titulo; this.fecha = fecha; this.cuerpo = cuerpo; this.pie = pie;
        }

        /// <summary>Quita las opciones y escribe el resultado; desde ahí solo se espera «seguir».</summary>
        public void MostrarResultado(string texto, string pie)
        {
            if (modo == Modo.Nada) return;
            resultado = texto ?? string.Empty;
            opciones.Clear(); disponibles.Clear();
            queda = -1f;
            this.pie = pie;
            tAbierta = Time.time;
            papelClave = null;
        }

        /// <summary>Hilo diálogos 2: imagen del visitante en la mirilla (null = sin imagen). Llamar con la puerta abierta.</summary>
        public void ImagenMirilla(string id) { if (modo == Modo.Puerta) imagen = id; }

        /// <summary>Fracción de tiempo que queda (1 → 0); negativo = sin prisa.</summary>
        public void Tiempo(float fraccion) { queda = fraccion; }

        public void Cerrar()
        {
            modo = Modo.Nada;
            imagen = null;
            opciones.Clear(); disponibles.Clear();
            resultado = null; mirilla = null; eleccion = -1; seguir = false; queda = -1f;
        }

        /// <summary>Índice elegido (una sola vez), o -1.</summary>
        public int TomarEleccion() { int e = eleccion; eleccion = -1; return e; }
        public bool TomarSeguir() { bool s = seguir; seguir = false; return s; }

        void Abrir(Modo m)
        {
            modo = m;
            elegidaTexto = null;                                 // Hilo interfaz
            resultado = null; mirilla = null; eleccion = -1; seguir = false; queda = -1f;
            tAbierta = Time.time; frameAbierta = Time.frameCount;
            papelClave = null;
        }

        void PonerOpciones(IList<string> o, IList<bool> d, string pie)
        {
            opciones.Clear(); disponibles.Clear();
            if (o != null)
                for (int i = 0; i < o.Count; i++)
                {
                    opciones.Add(o[i] ?? string.Empty);
                    disponibles.Add(d == null || i >= d.Count || d[i]);
                }
            this.pie = pie;
            marcada = Mathf.Clamp(marcada, 0, Mathf.Max(0, opciones.Count - 1));
            if (!Disponible(marcada)) marcada = Proxima(marcada, 1);
            papelClave = null;
        }

        int Proxima(int desde, int paso)
        {
            int n = opciones.Count;
            if (n == 0) return 0;
            for (int k = 1; k <= n; k++)
            {
                int i = ((desde + paso * k) % n + n) % n;
                if (Disponible(i)) return i;
            }
            return Mathf.Clamp(desde, 0, n - 1);
        }

        // ------------------------------------------------------------ Teclas

        static int NumeroPulsado()
        {
            int n = PInput.NumberPressed();
            if (n >= 0) return n;
            var k = Keyboard.current;
            if (k == null) return -1;
            if (k.digit5Key.wasPressedThisFrame || k.numpad5Key.wasPressedThisFrame) return 4;
            if (k.digit6Key.wasPressedThisFrame || k.numpad6Key.wasPressedThisFrame) return 5;
            if (k.digit7Key.wasPressedThisFrame || k.numpad7Key.wasPressedThisFrame) return 6;
            if (k.digit8Key.wasPressedThisFrame || k.numpad8Key.wasPressedThisFrame) return 7;
            if (k.digit9Key.wasPressedThisFrame || k.numpad9Key.wasPressedThisFrame) return 8;
            return -1;
        }

        public void LeerEntrada()
        {
            if (modo == Modo.Nada || Time.frameCount <= frameAbierta + 1) return;
            bool listo = Time.time - tAbierta > PausaTeclas && !ImagenSola;
            if (!EsperandoEleccion)
            {
                if (listo && PInput.Confirm) seguir = true;
                return;
            }
            int numero = NumeroPulsado();
            if (numero >= 0)
            {
                if (listo && Disponible(numero)) { marcada = numero; eleccion = numero; elegidaTexto = opciones[numero]; }   // Hilo interfaz: el texto, para rodearlo
                return;
            }
            int paso = PInput.AdjustY;                       // arriba = +1
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.wKey.wasPressedThisFrame) paso += 1;
                if (k.sKey.wasPressedThisFrame) paso -= 1;
            }
            if (paso != 0) marcada = Proxima(marcada, -paso);    // arriba sube en la lista
            else if (listo && PInput.Confirm && Disponible(marcada)) { eleccion = marcada; elegidaTexto = opciones[marcada]; }   // Hilo interfaz: el texto, para rodearlo
        }

        // ------------------------------------------------------------ Estilo (mismos colores que BosqueInterfaz)

        static Color Hex(int rgb, float alfa = 1f)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alfa);
        }
        static readonly Color cTexto = Hex(0xD4CEC0), cResaltado = Hex(0xE3DFD6), cApagado = Hex(0x92929A), cAmbar = Hex(0xE8B565),
                              cRojo = Hex(0xD63929), cSombra = Hex(0x0A0A09, 0.85f), cRespaldo = Hex(0x181810, 0.9f), cFilete = Hex(0xC6AD94),
                              cTinta = Hex(0x392921), cLapiz = Hex(0x842921), cPapel = Hex(0xDECEA5), cMirilla = Hex(0xC9C7A2),
                              cVelo = new Color(0f, 0f, 0f, 0.62f), cVerdoso = new Color(0.9f, 1f, 0.88f, 1f);

        int e = 1;
        int anchoHecho, altoHecho;
        GUIStyle sOpcion, sNumero, sPie, sOrigen, sPapel, sPapelCuerpo, sOscuro, sOscuroTitulo;
        int tamPapel;
        Font fuenteHud, fuenteTitulo, fuenteNota;
        Texture2D grano, vineta, circulo;
        float granoU, granoV, tGrano;
        readonly System.Random azar = new System.Random(1114);
        readonly GUIContent medida = new GUIContent();
        string papelClave; float papelAncho, papelAlto;

        void Preparar()
        {
            if (sOpcion != null && anchoHecho == Screen.width && altoHecho == Screen.height) return;
            anchoHecho = Screen.width; altoHecho = Screen.height;
            float h = Screen.height;
            e = Mathf.Max(1, Mathf.FloorToInt(h / 240f));
            var ui = GetComponent<BosqueInterfaz>();
            fuenteHud = UiFog.Fuente(ui != null ? ui.fuenteHud : null, "BarlowCondensed-Medium");
            fuenteTitulo = UiFog.Fuente(ui != null ? ui.fuenteTitulo : null, "BarlowCondensed-SemiBold");
            fuenteNota = UiFog.Fuente(ui != null ? ui.fuenteNota : null, "SpecialElite-Regular");
            tamPapel = Mathf.Max(15, Mathf.RoundToInt(h / 40f));
            sOpcion = Estilo(fuenteHud, Mathf.Max(16, Mathf.RoundToInt(h / 34f)));
            sNumero = Estilo(fuenteTitulo, Mathf.Max(16, Mathf.RoundToInt(h / 34f)));
            sPie = Estilo(fuenteHud, Mathf.Max(13, Mathf.RoundToInt(h / 50f)));
            sOrigen = Estilo(fuenteTitulo, Mathf.Max(12, Mathf.RoundToInt(h / 52f)));
            sPapel = Estilo(fuenteNota, tamPapel);
            sPapelCuerpo = Estilo(fuenteNota, tamPapel);
            sOscuro = Estilo(fuenteNota, Mathf.Max(17, Mathf.RoundToInt(h / 32f)));
            sOscuroTitulo = Estilo(fuenteTitulo, Mathf.Max(18, Mathf.RoundToInt(h / 26f)));
            papelClave = null;
            // Las texturas propias se crean una vez (UiFog.Vaciar no las toca: no son suyas).
            if (grano == null) grano = Grano(96);
            if (vineta == null) vineta = Radial(64, 0.35f, 1.05f, 0.8f, false);
            if (circulo == null) circulo = Radial(128, 0.80f, 0.97f, 1f, true);
        }

        static GUIStyle Estilo(Font fuente, int tam)
        {
            var s = new GUIStyle(GUI.skin.label);
            if (fuente != null) s.font = fuente;
            s.fontSize = tam;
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

        /// <summary>Grano en escala de grises (Point, repetido): la imagen «sucia» de una cinta vieja.</summary>
        Texture2D Grano(int lado)
        {
            var px = new Color32[lado * lado];
            for (int i = 0; i < px.Length; i++)
            {
                byte v = (byte)azar.Next(0, 256);
                px[i] = new Color32(v, v, (byte)Mathf.Max(0, v - 12), (byte)azar.Next(90, 256));
            }
            var t = new Texture2D(lado, lado, TextureFormat.RGBA32, false);
            t.hideFlags = HideFlags.HideAndDontSave;
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Repeat;
            t.SetPixels32(px);
            t.Apply(false, false);
            return t;
        }

        /// <summary>Degradado radial negro: transparente dentro de «dentro», opaco fuera de «fuera». hueco = borde duro (mirilla).</summary>
        static Texture2D Radial(int lado, float dentro, float fuera, float maximo, bool hueco)
        {
            var px = new Color32[lado * lado];
            float c = (lado - 1) * 0.5f;
            for (int y = 0; y < lado; y++)
                for (int x = 0; x < lado; x++)
                {
                    float r = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = Mathf.Clamp01((r - dentro) / Mathf.Max(0.001f, fuera - dentro));
                    if (hueco) a = a * a * (3f - 2f * a);
                    px[y * lado + x] = new Color32(0, 0, 0, (byte)(255f * a * maximo));
                }
            var t = new Texture2D(lado, lado, TextureFormat.RGBA32, false);
            t.hideFlags = HideFlags.HideAndDontSave;
            t.filterMode = hueco ? FilterMode.Point : FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;
            t.SetPixels32(px);
            t.Apply(false, false);
            return t;
        }

        void OnDestroy()
        {
            Destruir(grano); Destruir(vineta); Destruir(circulo);
        }

        static void Destruir(UnityEngine.Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o);
        }

        float Alto(GUIStyle s, string t, float ancho)
        {
            if (string.IsNullOrEmpty(t)) return 0f;
            s.wordWrap = true;
            medida.text = t;
            return Mathf.Ceil(s.CalcHeight(medida, ancho));
        }

        float Ancho(GUIStyle s, string t)
        {
            if (string.IsNullOrEmpty(t)) return 0f;
            s.wordWrap = false;
            medida.text = t;
            return Mathf.Ceil(s.CalcSize(medida).x);
        }

        static Rect R(float x, float y, float w, float h) { return new Rect(Mathf.Round(x), Mathf.Round(y), Mathf.Round(w), Mathf.Round(h)); }

        void Caja(Rect r, Color c)
        {
            if (c.a <= 0.003f) return;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void Texto(Rect r, string t, GUIStyle s, Color c, float alfa, TextAnchor ancla, bool envolver, bool sombra)
        {
            if (string.IsNullOrEmpty(t) || alfa <= 0.003f || s == null) return;
            s.alignment = ancla;
            s.wordWrap = envolver;
            if (sombra)
            {
                float d = Mathf.Clamp(Mathf.Round(s.fontSize / 18f), 1f, e);
                s.normal.textColor = new Color(cSombra.r, cSombra.g, cSombra.b, cSombra.a * alfa * alfa);
                GUI.Label(new Rect(r.x + d, r.y + d, r.width, r.height), t, s);
            }
            s.normal.textColor = new Color(c.r, c.g, c.b, c.a * alfa);
            GUI.Label(r, t, s);
        }

        void Marco(string ruta, int borde, Rect r, float alfa)
        {
            var estilo = UiFog.Marco(ruta, borde, borde, borde, borde, e);
            if (estilo != null)
            {
                GUI.color = new Color(1f, 1f, 1f, alfa);
                GUI.Box(r, GUIContent.none, estilo);
                GUI.color = Color.white;
                return;
            }
            Caja(r, new Color(cRespaldo.r, cRespaldo.g, cRespaldo.b, cRespaldo.a * alfa));
            Color f = new Color(cFilete.r, cFilete.g, cFilete.b, alfa);
            Caja(new Rect(r.x, r.y, r.width, e), f);
            Caja(new Rect(r.x, r.yMax - e, r.width, e), f);
            Caja(new Rect(r.x, r.y, e, r.height), f);
            Caja(new Rect(r.xMax - e, r.y, e, r.height), f);
        }

        void Hoja(Rect r, Color tinte)
        {
            var t = UiFog.Textura("UI/papel");
            if (t != null)
            {
                GUI.color = tinte;
                GUI.DrawTexture(r, t, ScaleMode.StretchToFill, true);
                GUI.color = Color.white;
                return;
            }
            Caja(r, new Color(cPapel.r * tinte.r, cPapel.g * tinte.g, cPapel.b * tinte.b, 1f));
        }

        /// <summary>Filete «divider» del kit (o una raya si falta).</summary>
        void Divisor(Rect r)
        {
            var t = UiFog.Textura("UI/fog/divider");
            if (t == null) { Caja(new Rect(r.x, r.y + 2 * e, r.width, e), Hex(0x7B6B52)); return; }
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 5 * e), t, ScaleMode.StretchToFill, true);
        }

        /// <summary>Baja la letra del cuerpo hasta que quepa (mínimo 11), como el papel de BosqueInterfaz.</summary>
        void AjustaPapel(string texto, float ancho, float alto)
        {
            if (ReferenceEquals(papelClave, texto) && papelAncho == ancho && papelAlto == alto) return;
            int tam = tamPapel;
            sPapelCuerpo.fontSize = tam;
            while (tam > 11 && Alto(sPapelCuerpo, texto, ancho) > alto) { tam--; sPapelCuerpo.fontSize = tam; }
            papelClave = texto; papelAncho = ancho; papelAlto = alto;
        }

        // ------------------------------------------------------------ Dibujo

        void OnGUI()
        {
            if (modo == Modo.Nada || (juego != null && juego.EnPausa)) return;
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            GUI.depth = -12;                  // encima de BosqueInterfaz (0) y de DialogoPantalla (-10)
            Preparar();
            Color antes = GUI.color;
            GUI.color = Color.white;
            float w = Screen.width, h = Screen.height;
            float alfa = Mathf.Clamp01((Time.time - tAbierta) / 0.25f);

            switch (modo)
            {
                case Modo.Carta: DibujaCarta(w, h, alfa); break;
                case Modo.Puerta: DibujaPuerta(w, h, alfa); break;
                case Modo.Pagina: DibujaPagina(w, h, alfa); break;
            }
            Sucio(w, h);
            GUI.color = antes;
        }

        /// <summary>Grano que tiembla y viñeta: encima de todo, muy flojo.</summary>
        void Sucio(float w, float h)
        {
            if (vineta != null) { GUI.color = Color.white; GUI.DrawTexture(new Rect(0, 0, w, h), vineta, ScaleMode.StretchToFill, true); }
            if (grano == null) return;
            if (Time.unscaledTime > tGrano) { tGrano = Time.unscaledTime + 0.07f; granoU = (float)azar.NextDouble(); granoV = (float)azar.NextDouble(); }
            float lado = grano.width * e;
            GUI.color = new Color(1f, 1f, 1f, 0.07f);
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, w, h), grano, new Rect(granoU, granoV, w / lado, h / lado));
            GUI.color = Color.white;
        }

        void DibujaCarta(float w, float h, float alfa)
        {
            // Hilo diálogos 2: con imagen, primero la imagen sola (desde negro) y luego la hoja encima.
            var tex = ImagenTex;
            if (tex != null)
            {
                float ti = Time.time - tImagen;
                Caja(new Rect(0, 0, w, h), Color.black);
                float ai = Mathf.Clamp01(ti / TImagenEntra);
                if (RetratosFog.EsMirilla(imagen))
                {
                    float diam = Mathf.Round(Mathf.Min(h * 0.6f, w * 0.5f));
                    Rect cm = R((w - diam) * 0.5f, (h - diam) * 0.5f, diam, diam);
                    RetratosFog.Mirilla(cm, tex, ai, 0.1f);
                    RotulosFog.BordeMirilla(cm, ai);                // Hilo interfaz: la lente sucia
                }
                else RetratosFog.Cubrir(new Rect(0, 0, w, h), tex, new Color(1f, 1f, 1f, ai));
                alfa = resultado != null ? alfa : Mathf.Clamp01((ti - TImagenSola) / 0.3f);
                if (alfa <= 0.003f) return;
                Caja(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.35f * alfa));
            }
            else Caja(new Rect(0, 0, w, h), new Color(cVelo.r, cVelo.g, cVelo.b, cVelo.a * alfa));

            // Hilo interfaz: una sola hoja, con el texto y, en su margen, las opciones a lápiz (o debajo si no hay sitio).
            Letra letra = PapelFog.LetraDe(papel);
            float wu = w / e, hu = h / e;
            float pwU = Mathf.Min(312f, wu - 18f), phU = Mathf.Min(206f, hu - 34f);
            bool margen = pwU >= 250f;
            Rect p = R((w - pwU * e) * 0.5f, Mathf.Max(2 * e, (h - phU * e) * 0.5f - 8 * e), pwU * e, phU * e);
            float angulo = ((semillaPapel % 7) - 3) * 0.28f;
            Color tinte = alucinacion ? cVerdoso : Color.white;
            Matrix4x4 antes = PapelFog.Hoja(p, papel, semillaPapel, angulo, alfa, tinte);

            float mx = 14 * e;
            float anchoMargen = margen ? Mathf.Round(p.width * 0.34f) : 0f;
            float x = p.x + mx, ancho = p.width - 2 * mx - (margen ? anchoMargen + 6 * e : 0f);
            float y = p.y + (papel == TipoPapel.Membrete ? 26 * e : papel == TipoPapel.Cartulina ? 22 * e : 12 * e);
            Color tinta = PapelFog.Tinta(letra);
            PrepararLetra(letra);

            if (!string.IsNullOrEmpty(origen))
            {
                // El origen: a máquina, en el membrete o como cabecera; en la cuartilla, apuntado a lápiz en la esquina.
                float ho = Mathf.Ceil(sOrigenPapel.lineHeight);
                Rect ro = papel == TipoPapel.Membrete ? R(p.x + mx, p.y + 8 * e, p.width - 2 * mx, ho) : R(x, y, ancho, ho);
                PapelFog.Escribir(ro, letra == Letra.Maquina ? origen.ToUpperInvariant() : origen.ToLowerInvariant(), sOrigenPapel, letra,
                                  letra == Letra.Maquina ? PapelFog.Hex(0x3F4A42) : PapelFog.GrafitoClaro, 0.9f * alfa,
                                  papel == TipoPapel.Membrete || papel == TipoPapel.Cartulina ? TextAnchor.UpperCenter : TextAnchor.UpperLeft, false);
                if (papel != TipoPapel.Membrete) y += ho + e;
            }
            string tit = string.IsNullOrEmpty(titulo) ? null : (letra == Letra.Maquina ? titulo.ToUpperInvariant() : titulo);
            if (tit != null)
            {
                float ht = Alto(sTituloPapel, tit, ancho);
                bool centrado = papel == TipoPapel.Cartulina;
                PapelFog.Escribir(R(x, y, ancho, ht), tit, sTituloPapel, letra, tinta, alfa, centrado ? TextAnchor.UpperCenter : TextAnchor.UpperLeft, true);
                y += ht;
                if (letra != Letra.Maquina)
                {
                    float wt = Mathf.Min(ancho, Ancho(sTituloPapel, tit));
                    PapelFog.Subrayado(x, x + wt, y, PapelFog.Grafito, 0.7f * alfa, semillaPapel);
                }
                else PapelFog.Caja(R(x, y + e, ancho, e), new Color(tinta.r, tinta.g, tinta.b, 0.35f * alfa));
                y += 6 * e;
            }

            // El cuerpo y, tras elegir, el resultado a lápiz (siempre con la letra de Daniel).
            float zonaOpc = margen ? 0f : Mathf.Round(Mathf.Min(78 * e, p.height * 0.38f));
            float alto = p.yMax - 12 * e - y - zonaOpc;
            string cuerpoTxt = cuerpo ?? string.Empty;
            if (resultado == null)
            {
                AjustaPapel(cuerpoTxt, ancho, alto);
                TintaDoble(R(x, y, ancho, alto), cuerpoTxt, tinta, letra, alfa);
            }
            else
            {
                string todo = cuerpoTxt + "\n\n— " + resultado;
                AjustaPapel(todo, ancho, alto);
                float ha = Alto(sPapelCuerpo, cuerpoTxt + "\n\n", ancho);
                TintaDoble(R(x, y, ancho, alto), cuerpoTxt, tinta, letra, alfa);
                float aparece = Mathf.Clamp01((Time.time - tAbierta) / 0.6f);
                var sl = sPapelCuerpo;
                if (letra == Letra.Maquina) { sResultado.fontSize = Mathf.Max(11, Mathf.RoundToInt(sPapelCuerpo.fontSize * PapelFog.Tam(Letra.Daniel))); sl = sResultado; }
                PapelFog.Escribir(R(x, y + ha - Mathf.Ceil(sPapelCuerpo.lineHeight), ancho, alto - ha + Mathf.Ceil(sPapelCuerpo.lineHeight)), "— " + resultado, sl,
                                  Letra.Daniel, PapelFog.Grafito, aparece * alfa, TextAnchor.UpperLeft, true);
            }

            // Las opciones: en el margen derecho, separadas por una raya de lápiz; si no cabe, debajo.
            Rect zona = margen ? R(p.xMax - mx - anchoMargen, p.y + 16 * e, anchoMargen, p.height - 28 * e)
                               : R(x, p.yMax - 10 * e - zonaOpc, p.width - 2 * mx, zonaOpc);
            if (margen) PapelFog.Trazo(new Vector2(zona.x - 5 * e, p.y + 8 * e), new Vector2(zona.x - 6 * e, p.yMax - 8 * e), PapelFog.Grosor, PapelFog.Grafito, 0.25f * alfa);
            else PapelFog.Trazo(new Vector2(zona.x, zona.y - 3 * e), new Vector2(zona.xMax, zona.y - 4 * e), PapelFog.Grosor, PapelFog.Grafito, 0.25f * alfa);
            DibujaOpcionesPapel(zona, alfa, margen);
            GUI.matrix = antes;

            if (!string.IsNullOrEmpty(pie))
                PapelFog.Pie(R(0, p.yMax + 5 * e, w, PapelFog.LadoTecla(sPie)), pie, sPie, cTexto, 0.85f * alfa, TextAnchor.MiddleCenter, true);
        }

        // Hilo interfaz: estilos de la carta según la letra que toque.
        GUIStyle sOrigenPapel, sTituloPapel, sResultado;
        Letra letraHecha = (Letra)(-1);
        int altoLetra;

        void PrepararLetra(Letra letra)
        {
            if (letra == letraHecha && altoLetra == Screen.height && sOrigenPapel != null) return;
            letraHecha = letra; altoLetra = Screen.height;
            float h = Screen.height;
            var f = PapelFog.Fuente(letra);
            float k = PapelFog.Tam(letra);
            tamPapel = Mathf.Max(15, Mathf.RoundToInt(h / 40f * k));
            sPapel = Estilo(f, tamPapel);
            sPapelCuerpo = Estilo(f, tamPapel);
            sTituloPapel = Estilo(f, Mathf.RoundToInt(tamPapel * (letra == Letra.Maquina ? 1f : 1.1f)));
            sOrigenPapel = Estilo(f, Mathf.Max(11, Mathf.RoundToInt(h / 54f * k)));
            sResultado = Estilo(PapelFog.Manuscrita, tamPapel);
            papelClave = null;
        }

        /// <summary>Texto en tinta. En una alucinación, un segundo trazo casi invisible que se desplaza despacio.</summary>
        void TintaDoble(Rect r, string t, Color c, Letra letra, float alfa)
        {
            if (alucinacion)
            {
                float d = Mathf.Round(Mathf.Sin(Time.time * 0.37f) * e);
                Texto(new Rect(r.x + d + e * 0.5f, r.y + e * 0.5f, r.width, r.height), t, sPapelCuerpo, c, 0.12f * alfa, TextAnchor.UpperLeft, true, false);
            }
            PapelFog.Escribir(r, t, sPapelCuerpo, letra, c, alfa, TextAnchor.UpperLeft, true);
        }

        /// <summary>Hilo interfaz: las opciones apuntadas a lápiz en el papel; la marcada se va rodeando; tras elegir, la elegida rodeada.</summary>
        void DibujaOpcionesPapel(Rect zona, float alfa, bool margen)
        {
            if (resultado != null)
            {
                if (string.IsNullOrEmpty(elegidaTexto)) return;
                unaOpcion[0] = elegidaTexto;
                escritas.Dibujar(zona, unaOpcion, null, 0, 0, -1f, alfa, false, semillaPapel, false);
                return;
            }
            if (opciones.Count == 0) return;
            escritas.Dibujar(zona, opciones, Disponible, marcada, -1, queda, alfa, false, semillaPapel);
        }

        readonly string[] unaOpcion = new string[1];

        /// <summary>
        /// Hilo interfaz: opciones sobre oscuro (la puerta): líneas a mano sin panel, la marcada subrayada, y el pie de teclas.
        /// Sin opciones, solo el pie.
        /// </summary>
        void DibujaOpciones(Rect zona, float alfa, bool abajo)
        {
            float hPie = string.IsNullOrEmpty(pie) ? 0f : PapelFog.LadoTecla(sPie);
            if (opciones.Count == 0)
            {
                if (hPie > 0f) PapelFog.Pie(R(zona.x, zona.yMax - hPie, zona.width, hPie), pie, sPie, cTexto, 0.85f * alfa, TextAnchor.MiddleCenter, true);
                return;
            }
            float ancho = Mathf.Min(zona.width, 200 * e);
            float alto = escritas.Medir(opciones, ancho) + (queda >= 0f ? 10 * e : 0f);
            float y = abajo ? zona.yMax - hPie - 4 * e - alto : zona.y + (zona.height - alto) * 0.5f;
            escritas.Dibujar(R(zona.x + (zona.width - ancho) * 0.5f, y, ancho, alto), opciones, Disponible, marcada, -1, queda, alfa, true, 1114);
            if (hPie > 0f) PapelFog.Pie(R(zona.x, zona.yMax - hPie, zona.width, hPie), pie, sPie, cTexto, 0.85f * alfa, TextAnchor.MiddleCenter, true);
        }

        void DibujaPuerta(float w, float h, float alfa)
        {
            // Casi negro: lo que hay al otro lado no se ve, se oye.
            Caja(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.82f * alfa));
            float ancho = Mathf.Round(Mathf.Min(300 * e, w * 0.8f));
            float x = Mathf.Round((w - ancho) * 0.5f);
            float y = Mathf.Round(h * 0.07f);
            if (!string.IsNullOrEmpty(origen))
            {
                Texto(R(x, y, ancho, Mathf.Ceil(sOrigen.lineHeight)), origen, sOrigen, cAmbar, alfa * 0.9f, TextAnchor.UpperCenter, false, true);
                y += Mathf.Ceil(sOrigen.lineHeight) + 2 * e;
            }
            if (!string.IsNullOrEmpty(titulo))
            {
                float ht = Mathf.Ceil(sOscuroTitulo.lineHeight);
                Texto(R(x, y, ancho, ht), titulo, sOscuroTitulo, cResaltado, alfa, TextAnchor.UpperCenter, false, true);
                y += ht + 3 * e;
            }
            float hc = Alto(sOscuro, cuerpo, ancho);
            Texto(R(x, y, ancho, hc), cuerpo, sOscuro, cTexto, alfa * 0.95f, TextAnchor.UpperCenter, true, true);
            y += hc + 6 * e;

            // La mirilla: un círculo de cristal sucio con lo que se ve; fuera, negro.
            float zonaOpciones = Mathf.Round(h * 0.34f);
            if (mirilla != null)
            {
                float diam = Mathf.Round(Mathf.Min(h - y - zonaOpciones, ancho));
                if (diam > 60 * e * 0.5f)
                {
                    Rect c = R((w - diam) * 0.5f, y, diam, diam);
                    var tex = ImagenTex;                 // Hilo diálogos 2: el visitante, visto por el agujero
                    if (tex != null) RetratosFog.Mirilla(c, tex, alfa, 0.3f);
                    else Caja(c, new Color(0.10f, 0.11f, 0.08f, 0.9f * alfa));
                    float inter = diam * 0.62f;
                    Rect t = R(c.x + (diam - inter) * 0.5f, c.y + diam * 0.16f, inter, diam * 0.68f);
                    if (tex != null)
                    {
                        // Lo que se nota va abajo, sobre una franja oscura: la cara (o lo que haya) queda a la vista.
                        t = R(c.x + diam * 0.14f, c.y + diam * 0.58f, diam * 0.72f, diam * 0.30f);
                        Caja(t, new Color(0f, 0f, 0f, 0.55f * alfa));
                    }
                    // El texto de la mirilla se ajusta a su círculo.
                    int tam = sOscuro.fontSize, tam0 = tam;
                    while (tam > 11 && Alto(sOscuro, mirilla, inter) > t.height) { tam--; sOscuro.fontSize = tam; }
                    Texto(t, mirilla, sOscuro, cMirilla, alfa, TextAnchor.MiddleCenter, true, true);
                    sOscuro.fontSize = tam0;
                    if (circulo != null) { GUI.color = new Color(1f, 1f, 1f, alfa); GUI.DrawTexture(c, circulo, ScaleMode.StretchToFill, true); GUI.color = Color.white; }
                    RotulosFog.BordeMirilla(c, alfa);            // Hilo interfaz: la lente sucia y algo deformada
                }
                else
                {
                    float hm = Alto(sOscuro, mirilla, ancho);
                    Texto(R(x, y, ancho, hm), mirilla, sOscuro, cMirilla, alfa, TextAnchor.UpperCenter, true, true);
                }
            }
            if (resultado != null)
            {
                float hr = Alto(sOscuro, resultado, ancho);
                Rect rr = R(x, h - zonaOpciones - hr * 0.5f, ancho, hr);
                Texto(rr, resultado, sOscuro, cResaltado, Mathf.Clamp01((Time.time - tAbierta) / 0.6f), TextAnchor.UpperCenter, true, true);
            }
            float ow = Mathf.Round(Mathf.Min(220 * e, w * 0.7f));
            DibujaOpciones(R((w - ow) * 0.5f, h - zonaOpciones, ow, zonaOpciones - 10 * e), alfa, true);
        }

        void DibujaPagina(float w, float h, float alfa)
        {
            // Hilo interfaz: la madrugada, apuntada por Daniel a lápiz en una cuartilla.
            Caja(new Rect(0, 0, w, h), new Color(cVelo.r, cVelo.g, cVelo.b, cVelo.a * alfa));
            float pw = Mathf.Round(Mathf.Min(236 * e, w * 0.9f)), ph = Mathf.Round(Mathf.Min(206 * e, h - 34 * e));
            Rect p = R((w - pw) * 0.5f, Mathf.Max(2 * e, (h - ph) * 0.5f - 10 * e), pw, ph);
            Matrix4x4 antes = PapelFog.Hoja(p, TipoPapel.Cuartilla, semillaPapel, ((semillaPapel % 5) - 2) * 0.35f, alfa, Color.white);
            PrepararLetra(Letra.Daniel);
            Color tinta = PapelFog.Tinta(Letra.Daniel);
            float x = p.x + 14 * e, ancho = p.width - 28 * e, y = p.y + 12 * e;
            float hr = Mathf.Ceil(sTituloPapel.lineHeight);
            PapelFog.Escribir(R(x, y, ancho, hr), titulo, sTituloPapel, Letra.Daniel, tinta, alfa, TextAnchor.UpperLeft, false);
            PapelFog.Escribir(R(x, y, ancho, hr), fecha, sOrigenPapel, Letra.Daniel, PapelFog.GrafitoClaro, 0.9f * alfa, TextAnchor.LowerRight, false);
            y += hr;
            if (!string.IsNullOrEmpty(titulo)) PapelFog.Subrayado(x, x + Mathf.Min(ancho * 0.6f, Ancho(sTituloPapel, titulo)), y, tinta, 0.7f * alfa, semillaPapel);
            y += 7 * e;
            float alto = p.yMax - 12 * e - y;
            AjustaPapel(cuerpo ?? string.Empty, ancho, alto);
            PapelFog.Escribir(R(x, y, ancho, alto), cuerpo, sPapelCuerpo, Letra.Daniel, tinta, alfa, TextAnchor.UpperLeft, true);
            GUI.matrix = antes;
            if (!string.IsNullOrEmpty(pie))
                PapelFog.Pie(R(0, p.yMax + 5 * e, w, PapelFog.LadoTecla(sPie)), pie, sPie, cTexto, 0.85f * alfa, TextAnchor.MiddleCenter, true);
        }
    }
}
