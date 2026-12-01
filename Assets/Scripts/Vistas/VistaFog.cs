using System;
using System.Collections.Generic;
using TheFog.Dialogo;
using TheFog.Entorno;
using TheFog.Puesto;
using UnityEngine;

namespace TheFog.Vistas
{
    /// <summary>Lo que hay que pintar en una vista: fondo, capas, texto de Daniel, rótulo de la tele, letra a lápiz.</summary>
    public class PeticionVista
    {
        /// <summary>Lo que dice la tarjeta oscura si falta el fondo.</summary>
        public string titulo;
        public string fondo;
        public readonly List<string> capas = new List<string>();
        /// <summary>Transparencia de cada capa (si falta, 1). La nieve de la tele con la niebla.</summary>
        public readonly List<float> alfas = new List<float>();
        /// <summary>Lo que piensa Daniel al mirar (abajo, como sus pensamientos).</summary>
        public string linea;
        /// <summary>Rótulo de la tele, encima de la imagen (la noticia). Y el número del canal, en una esquina.</summary>
        public string rotulo, canal;
        public readonly List<AnotacionVista> anotaciones = new List<AnotacionVista>();
        /// <summary>Teclas, en pequeño, abajo.</summary>
        public string pie;
        /// <summary>Imagen de tubo: rayas de barrido y bordes más oscuros (la tele).</summary>
        public bool tubo;
        /// <summary>Sonido de fondo en bucle mientras se mira (Resources) y su volumen; golpe = un sonido suelto al abrir.</summary>
        public string bucle, golpe;
        public float volumenBucle = 0.4f, volumenGolpe = 0.5f;
    }

    /// <summary>Algo escrito a mano sobre la imagen (el calendario). Coordenadas de 0 a 1 sobre la imagen (0,0 arriba a la izquierda).</summary>
    public class AnotacionVista
    {
        public float x, y, ancho, alto;
        public string texto;
        /// <summary>Alto de la letra, en fracción del alto de la imagen.</summary>
        public float tam = 0.03f;
        public float giro;
        /// <summary>0 = lápiz de Daniel; 1 = tinta del abuelo.</summary>
        public int tinta;
        public bool tachar, circulo;
    }

    /// <summary>
    /// Hilo vistas: la pantalla de las vistas 2D (VISTAS_E_INTERFAZ.md, apartado 2). Igual que las conversaciones: la
    /// pantalla pasa a una imagen fija con el grano del juego, hecha de un fondo y capas con transparencia (RetratosFog del
    /// hilo diálogos 2: misma resolución baja, filtro Point, grano y viñeta). Encima, lo que piensa Daniel y, si toca, la
    /// letra a lápiz del calendario o el rótulo de la tele.
    ///
    /// · Si falta una capa, se omite. Si falta el fondo, tarjeta oscura con el título y la línea de Daniel.
    /// · E, Intro, Espacio o Esc la cierran. Con «girar» (la tele), A/D o las flechas cambian (la ruleta).
    /// · Mientras está abierta, quien la abrió tiene a Daniel quieto (BosqueJuego: bloqueado).
    /// No lanza: lo que falle se queda sin pintar.
    /// </summary>
    public class VistaFog : MonoBehaviour
    {
        static VistaFog instancia;
        public static bool Abierta { get { return instancia != null && instancia.abierta; } }

        PeticionVista actual;
        Func<int, PeticionVista> girar;
        Action alCerrar;
        bool abierta, cerrando;
        float alfa, tAbierta;
        AudioSource fuenteBucle, fuenteGolpe;
        string bucleSonando;

        public static void Abrir(PeticionVista p, Func<int, PeticionVista> girar = null, Action alCerrar = null)
        {
            if (p == null) return;
            if (instancia == null)
            {
                var go = new GameObject("VISTA 2D");
                instancia = go.AddComponent<VistaFog>();
            }
            instancia.Empezar(p, girar, alCerrar);
        }

        /// <summary>Cambia lo que se ve sin cerrar (la tele al girar la ruleta).</summary>
        public static void Cambiar(PeticionVista p)
        {
            if (instancia == null || !instancia.abierta || p == null) return;
            instancia.Poner(p);
        }

        public static void Cerrar() { if (instancia != null && instancia.abierta) instancia.cerrando = true; }

        void Awake()
        {
            fuenteBucle = gameObject.AddComponent<AudioSource>();
            fuenteBucle.playOnAwake = false; fuenteBucle.loop = true; fuenteBucle.spatialBlend = 0f;
            fuenteGolpe = gameObject.AddComponent<AudioSource>();
            fuenteGolpe.playOnAwake = false; fuenteGolpe.spatialBlend = 0f;
        }

        void OnDestroy() { if (instancia == this) instancia = null; }

        void Empezar(PeticionVista p, Func<int, PeticionVista> g, Action c)
        {
            girar = g; alCerrar = c;
            abierta = true; cerrando = false;
            tAbierta = Time.unscaledTime;
            bucleSonando = null;
            Poner(p);
        }

        void Poner(PeticionVista p)
        {
            actual = p;
            // Se cargan ya (durante el fundido), no en mitad del dibujo.
            if (!string.IsNullOrEmpty(p.fondo)) RetratosFog.Cargar(p.fondo);
            foreach (string c in p.capas) RetratosFog.Cargar(c);
            Sonido(p);
        }

        void Sonido(PeticionVista p)
        {
            if (p.bucle != bucleSonando)
            {
                bucleSonando = p.bucle;
                fuenteBucle.Stop();
                var clip = Clip(p.bucle);
                if (clip != null) { fuenteBucle.clip = clip; fuenteBucle.volume = Mathf.Clamp01(p.volumenBucle); fuenteBucle.Play(); }
            }
            else if (fuenteBucle.isPlaying) fuenteBucle.volume = Mathf.Clamp01(p.volumenBucle);
            var g = Clip(p.golpe);
            if (g != null) fuenteGolpe.PlayOneShot(g, Mathf.Clamp01(p.volumenGolpe));
        }

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioClip Clip(string ruta)
        {
            if (string.IsNullOrEmpty(ruta)) return null;
            AudioClip c;
            if (clips.TryGetValue(ruta, out c)) return c;
            try { c = Resources.Load<AudioClip>(ruta); } catch (Exception) { c = null; }
            if (c == null) Debug.Log("[Vistas] Falta el sonido Resources/" + ruta + ": la vista se queda sin él.");
            clips[ruta] = c;
            return c;
        }

        void Update()
        {
            if (!abierta) { alfa = Mathf.MoveTowards(alfa, 0f, Time.unscaledDeltaTime / 0.35f); return; }
            if (cerrando)
            {
                alfa = Mathf.MoveTowards(alfa, 0f, Time.unscaledDeltaTime / 0.35f);
                fuenteBucle.volume = Mathf.Clamp01(actual != null ? actual.volumenBucle * alfa : 0f);
                if (alfa <= 0f)
                {
                    abierta = false; cerrando = false;
                    fuenteBucle.Stop();
                    var c = alCerrar; alCerrar = null; girar = null;
                    try { if (c != null) c(); } catch (Exception ex) { Debug.LogWarning("[Vistas] Al cerrar la vista: " + ex); }
                }
                return;
            }
            alfa = Mathf.MoveTowards(alfa, 1f, Time.unscaledDeltaTime / 0.35f);
            if (Time.unscaledTime - tAbierta < 0.4f) return;          // la E que la abrió no la cierra
            if (girar != null)
            {
                int paso = PInput.NextCam ? 1 : (PInput.PrevCam ? -1 : 0);
                if (paso != 0)
                {
                    PeticionVista n = null;
                    try { n = girar(paso); } catch (Exception ex) { Debug.LogWarning("[Vistas] Al girar: " + ex.Message); }
                    if (n != null) Poner(n);
                    return;
                }
            }
            if (PInput.Confirm || PInput.Back) cerrando = true;
        }

        // ------------------------------------------------------------ Dibujo

        static Color Hex(int rgb, float a = 1f) { return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a); }
        static readonly Color cTexto = Hex(0xD4CEC0), cApagado = Hex(0x6E6E72), cLapiz = Hex(0x3A3632), cTinta = Hex(0x2B3550), cRotulo = Hex(0xE9E4D6), cFondo = Hex(0x0E0F0D);

        GUIStyle sLinea, sPie, sTitulo, sRotulo, sMano;
        int altoHecho;
        static Texture2D anillo, rayas;

        void Estilos()
        {
            if (sLinea != null && altoHecho == Screen.height) return;
            altoHecho = Screen.height;
            float h = Screen.height;
            sLinea = Estilo(UiFog.Fuente(null, "SpecialElite-Regular"), Mathf.Max(16, Mathf.RoundToInt(h / 32f)), TextAnchor.UpperCenter);
            sPie = Estilo(UiFog.Fuente(null, "BarlowCondensed-Medium"), Mathf.Max(12, Mathf.RoundToInt(h / 54f)), TextAnchor.UpperCenter);
            sTitulo = Estilo(UiFog.Fuente(null, "SpecialElite-Regular"), Mathf.Max(18, Mathf.RoundToInt(h / 22f)), TextAnchor.MiddleCenter);
            sRotulo = Estilo(UiFog.Fuente(null, "BarlowCondensed-SemiBold"), Mathf.Max(14, Mathf.RoundToInt(h / 30f)), TextAnchor.MiddleLeft);
            // Letra a mano: si llega una fuente manuscrita a Resources/Fuentes, se usa; si no, la de máquina.
            sMano = Estilo(UiFog.Fuente(Resources.Load<Font>("Fuentes/Manuscrita"), "SpecialElite-Regular"), 16, TextAnchor.MiddleCenter);
        }

        static GUIStyle Estilo(Font f, int tam, TextAnchor ancla)
        {
            var s = new GUIStyle(GUI.skin.label);
            if (f != null) s.font = f;
            s.fontSize = tam; s.wordWrap = true; s.richText = false; s.alignment = ancla;
            s.clipping = TextClipping.Overflow;
            s.padding = new RectOffset(0, 0, 0, 0); s.margin = new RectOffset(0, 0, 0, 0);
            s.normal.background = null;
            return s;
        }

        void OnGUI()
        {
            if (alfa <= 0.003f || actual == null) return;
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            GUI.depth = -20;                      // encima del bosque, de los diálogos (-10) y de las cartas (-12); por debajo del negro (-1001)
            Estilos();
            float w = Screen.width, h = Screen.height;
            Color antes = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, alfa);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);

            // La imagen, entera y sin deformar (16:9 en la pantalla); las anotaciones van en sus coordenadas.
            float ar = 16f / 9f;
            Rect r = w / h > ar ? new Rect((w - h * ar) * 0.5f, 0f, h * ar, h) : new Rect(0f, (h - w / ar) * 0.5f, w, w / ar);
            var fondo = RetratosFog.Cargar(actual.fondo);
            if (fondo != null)
            {
                RetratosFog.Cubrir(r, fondo, new Color(1f, 1f, 1f, alfa));
                for (int i = 0; i < actual.capas.Count; i++)
                {
                    var t = RetratosFog.Cargar(actual.capas[i]);
                    float a = i < actual.alfas.Count ? Mathf.Clamp01(actual.alfas[i]) : 1f;
                    if (t != null) RetratosFog.Cubrir(r, t, new Color(1f, 1f, 1f, alfa * a));
                }
                foreach (var an in actual.anotaciones) Anotar(r, an);
                if (actual.tubo) Tubo(r);
            }
            else
            {
                // Tarjeta oscura: el sitio y lo que piensa Daniel. La vista funciona igual.
                GUI.color = new Color(cFondo.r, cFondo.g, cFondo.b, alfa);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                sTitulo.normal.textColor = new Color(cApagado.r, cApagado.g, cApagado.b, alfa);
                GUI.color = Color.white;
                GUI.Label(new Rect(r.x, r.y + r.height * 0.36f, r.width, r.height * 0.12f), actual.titulo ?? string.Empty, sTitulo);
            }
            int e = Mathf.Max(1, Mathf.RoundToInt(h / 180f));
            RetratosFog.Sucio(w, h, e, alfa);

            if (!string.IsNullOrEmpty(actual.rotulo) && fondo != null) Rotulo(r, actual.rotulo);
            if (!string.IsNullOrEmpty(actual.canal) && fondo != null)
            {
                sRotulo.normal.textColor = new Color(0.55f, 0.9f, 0.55f, 0.85f * alfa);
                GUI.color = Color.white;
                GUI.Label(new Rect(r.xMax - r.width * 0.12f, r.y + r.height * 0.06f, r.width * 0.08f, r.height * 0.08f), actual.canal, sRotulo);
            }
            if (!string.IsNullOrEmpty(actual.linea))
            {
                float ancho = Mathf.Min(w * 0.7f, h * 1.2f);
                GUI.color = new Color(0f, 0f, 0f, 0.55f * alfa);
                GUI.DrawTexture(new Rect(0, h * 0.80f, w, h * 0.13f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                sLinea.normal.textColor = new Color(cTexto.r, cTexto.g, cTexto.b, alfa);
                GUI.Label(new Rect((w - ancho) * 0.5f, h * 0.82f, ancho, h * 0.1f), actual.linea, sLinea);
            }
            if (!string.IsNullOrEmpty(actual.pie))
            {
                sPie.normal.textColor = new Color(cApagado.r, cApagado.g, cApagado.b, alfa);
                GUI.Label(new Rect(0, h * 0.95f, w, h * 0.04f), actual.pie, sPie);
            }
            GUI.color = antes;
        }

        void Anotar(Rect r, AnotacionVista an)
        {
            Rect c = new Rect(r.x + an.x * r.width, r.y + an.y * r.height, an.ancho * r.width, an.alto * r.height);
            Color tinta = an.tinta == 1 ? cTinta : cLapiz;
            Matrix4x4 m = GUI.matrix;
            if (Mathf.Abs(an.giro) > 0.01f) GUIUtility.RotateAroundPivot(an.giro, c.center);
            if (an.circulo)
            {
                GUI.color = new Color(tinta.r, tinta.g, tinta.b, 0.8f * alfa);
                GUI.DrawTexture(c, Anillo, ScaleMode.StretchToFill, true);
            }
            if (!string.IsNullOrEmpty(an.texto))
            {
                sMano.fontSize = Mathf.Max(8, Mathf.RoundToInt(an.tam * r.height));
                sMano.normal.textColor = new Color(tinta.r, tinta.g, tinta.b, 0.9f * alfa);
                GUI.color = Color.white;
                GUI.Label(c, an.texto, sMano);
            }
            GUI.matrix = m;
            if (an.tachar)
            {
                // Dos trazos de lápiz en aspa, algo torcidos: el día ya pasó.
                float grosor = Mathf.Max(1f, r.height / 300f);
                float diag = Mathf.Sqrt(c.width * c.width + c.height * c.height);
                float ang = Mathf.Atan2(c.height, c.width) * Mathf.Rad2Deg;
                GUI.color = new Color(cLapiz.r, cLapiz.g, cLapiz.b, 0.7f * alfa);
                foreach (float s in new[] { ang, -ang })
                {
                    Matrix4x4 m2 = GUI.matrix;
                    GUIUtility.RotateAroundPivot(s, c.center);
                    GUI.DrawTexture(new Rect(c.center.x - diag * 0.42f, c.center.y - grosor * 0.5f, diag * 0.84f, grosor), Texture2D.whiteTexture);
                    GUI.matrix = m2;
                }
            }
            GUI.color = Color.white;
        }

        void Rotulo(Rect r, string texto)
        {
            // Como un rótulo de informativo viejo: franja oscura en el tercio de abajo, letra clara, sin caja redonda.
            float alto = r.height * 0.13f;
            Rect f = new Rect(r.x + r.width * 0.06f, r.y + r.height * 0.70f, r.width * 0.88f, alto);
            GUI.color = new Color(0.05f, 0.07f, 0.12f, 0.82f * alfa);
            GUI.DrawTexture(f, Texture2D.whiteTexture);
            GUI.color = Color.white;
            sRotulo.normal.textColor = new Color(cRotulo.r, cRotulo.g, cRotulo.b, alfa);
            GUI.Label(new Rect(f.x + f.width * 0.03f, f.y, f.width * 0.94f, f.height), texto, sRotulo);
        }

        void Tubo(Rect r)
        {
            if (rayas == null)
            {
                rayas = new Texture2D(1, 4, TextureFormat.RGBA32, false);
                rayas.hideFlags = HideFlags.HideAndDontSave;
                rayas.filterMode = FilterMode.Point; rayas.wrapMode = TextureWrapMode.Repeat;
                rayas.SetPixels32(new[] { new Color32(0, 0, 0, 90), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 40), new Color32(0, 0, 0, 0) });
                rayas.Apply(false, false);
            }
            float lineas = Mathf.Max(60f, r.height / Mathf.Max(2f, r.height / 180f));
            GUI.color = new Color(1f, 1f, 1f, alfa);
            float desliza = (Time.unscaledTime * 0.6f) % 1f;
            GUI.DrawTextureWithTexCoords(r, rayas, new Rect(0f, desliza, 1f, lineas / 4f));
            GUI.DrawTexture(r, RetratosFog.Vineta, ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
        }

        static Texture2D Anillo
        {
            get
            {
                if (anillo != null) return anillo;
                const int lado = 64;
                var px = new Color32[lado * lado];
                float c = (lado - 1) * 0.5f;
                for (int y = 0; y < lado; y++)
                    for (int x = 0; x < lado; x++)
                    {
                        float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                        float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.86f) / 0.07f);
                        px[y * lado + x] = new Color32(255, 255, 255, (byte)(255f * a));
                    }
                anillo = new Texture2D(lado, lado, TextureFormat.RGBA32, false);
                anillo.hideFlags = HideFlags.HideAndDontSave;
                anillo.filterMode = FilterMode.Bilinear;
                anillo.SetPixels32(px);
                anillo.Apply(false, false);
                return anillo;
            }
        }
    }
}
