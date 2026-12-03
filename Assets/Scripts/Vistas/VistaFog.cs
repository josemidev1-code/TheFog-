using System;
using System.Collections;
using System.Collections.Generic;
using TheFog.Dialogo;
using TheFog.Entorno;
using TheFog.Interfaz;
using TheFog.Puesto;
using UnityEngine;

namespace TheFog.Vistas
{
    /// <summary>Lo que dice alguien que no es Daniel mientras se mira (el locutor del informativo): va como subtítulo.</summary>
    public class SubtituloVista
    {
        public string hablante, texto, origen;
    }

    /// <summary>Lo que hay que pintar en una vista: fondo, capas, texto de Daniel, rótulo de la tele, letra a lápiz.</summary>
    public class PeticionVista
    {
        /// <summary>Lo que dice la tarjeta oscura si falta el fondo.</summary>
        public string titulo;
        public string fondo;
        public readonly List<string> capas = new List<string>();
        /// <summary>Transparencia de cada capa (si falta, 1). La nieve de la tele con la niebla.</summary>
        public readonly List<float> alfas = new List<float>();
        /// <summary>Lo que piensa Daniel al mirar: entra letra a letra, abajo, con la letra de los subtítulos.</summary>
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

        // Hilo vistas 2: imágenes hechas por el propio juego (fotos de la escena y pintura por código).
        /// <summary>Imagen ya hecha (manda sobre «fondo»). Se pinta llenando el encuadre.</summary>
        public Texture imagen;
        /// <summary>Imagen que cambia en cada fotograma (la nieve, el vídeo del informativo). Manda sobre «imagen».</summary>
        public Func<Texture> imagenViva;
        /// <summary>Lo que hay que hacer antes de enseñar la imagen (la foto de la escena). Mientras, negro.</summary>
        public IEnumerator preparar;
        /// <summary>Una hoja encima del fondo (el calendario): tamaño y giro dentro del encuadre. Las anotaciones van sobre ella.</summary>
        public Texture hoja;
        public float hojaEscala = 1f, hojaGiro;
        public Vector2 hojaDesvio;
        /// <summary>Luz y sombra por encima de todo lo de la imagen (también de la letra a lápiz).</summary>
        public Texture luz;
        /// <summary>La tele: la imagen va en la pantalla del mueble, con su cristal, su nieve y sus rótulos dentro.</summary>
        public bool tele;
        /// <summary>Nieve animada encima de la pantalla (0–1).</summary>
        public float nieve;
        /// <summary>Rótulo que cambia mientras se mira (el del informativo del prólogo). Manda sobre «rotulo».</summary>
        public Func<string> rotuloVivo;
        /// <summary>Lo que dice otro mientras se mira (el locutor), como subtítulo; null = nada.</summary>
        public Func<SubtituloVista> subtituloVivo;
        /// <summary>Si deja de cumplirse, la vista se cierra sola (el prólogo cambia de fase, Daniel se duerme…).</summary>
        public Func<bool> seguir;
        /// <summary>Texturas que son de esta vista y se sueltan al cerrarla (las fotos).</summary>
        public readonly List<Texture> propias = new List<Texture>();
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
    /// Hilo vistas: la pantalla de las vistas 2D (VISTAS_E_INTERFAZ.md, apartado 2). La pantalla pasa a una imagen fija con
    /// el grano del juego; encima, lo que piensa Daniel y, si toca, la letra a lápiz del calendario o el rótulo de la tele.
    ///
    /// Hilo vistas 2: el ritmo que pidió Josemi. Primero la imagen, con un fundido corto desde negro (si hay que hacer una
    /// foto de la escena, el negro dura lo que tarda: un fotograma). A los 0,8 s entra el texto de Daniel, letra a letra, a
    /// ritmo de habla (pausas en comas y puntos), abajo, con la letra y el estilo de los subtítulos del juego. La tecla de
    /// acción lo completa; otra vez, cierra. La imagen no está congelada: respira uno o dos píxeles, muy despacio.
    ///
    /// · De dónde sale la imagen, por orden: imagenViva, imagen (las del propio juego), fondo y capas (Resources/Retratos);
    ///   si no hay nada, tarjeta oscura con el título.
    /// · E, Intro o Espacio: completa el texto o cierra. Esc cierra. Con «girar» (la tele), A/D o las flechas cambian.
    /// · Mientras está abierta, quien la abrió tiene a Daniel quieto (BosqueJuego: bloqueado).
    /// No lanza: lo que falle se queda sin pintar.
    /// </summary>
    public class VistaFog : MonoBehaviour
    {
        static VistaFog instancia;
        public static bool Abierta { get { return instancia != null && instancia.abierta; } }
        /// <summary>Coordinador, 2/12/2026: la vista ocupa la pantalla (abierta o todavía fundiéndose). Mientras, nadie más
        /// pinta texto: ni el HUD del bosque (pensamientos, subtítulos, misión, rótulos) ni las hojas del escritorio.</summary>
        public static bool Visible { get { return instancia != null && (instancia.abierta || instancia.alfa > 0.003f); } }
        /// <summary>Hay una vista abierta y no es la de la tele (la ventana, el espejo…): la tele del mundo se pausa.</summary>
        public static bool VisibleSinTele { get { return Visible && !(instancia.actual != null && instancia.actual.tele); } }
        /// <summary>La vista de la tele está abierta y pone su propia voz (entonces el altavoz del vídeo del salón se baja).</summary>
        public static bool VisibleTeleConVoz { get { return Visible && instancia.actual != null && instancia.actual.tele && !string.IsNullOrEmpty(instancia.actual.bucle); } }

        PeticionVista actual;
        Func<int, PeticionVista> girar;
        Action alCerrar;
        bool abierta, cerrando, preparando;
        float alfa, tAbierta, tImagen = -1f;
        AudioSource fuenteBucle, fuenteGolpe;
        string bucleSonando;
        Coroutine preparacion;

        // ---- El texto de Daniel, letra a letra
        const float RetrasoTexto = 0.8f, LetrasPorSegundo = 17f;
        string texto;
        float[] tLetra;                 // segundo (desde que empieza) en que aparece cada letra
        float tTexto0 = -1f;
        bool textoEntero;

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
            instancia.Poner(p, true);
        }

        public static void Cerrar() { if (instancia != null && instancia.abierta) instancia.cerrando = true; }

        /// <summary>Hilo vistas 2: Daniel piensa algo mientras mira (en el prólogo, «La mina…» durante el informativo).</summary>
        public static bool Decir(string t)
        {
            if (instancia == null || !instancia.abierta || instancia.cerrando || string.IsNullOrEmpty(t)) return false;
            instancia.PonerTexto(t, 0f);
            return true;
        }

        void Awake()
        {
            fuenteBucle = gameObject.AddComponent<AudioSource>();
            fuenteBucle.playOnAwake = false; fuenteBucle.loop = true; fuenteBucle.spatialBlend = 0f;
            fuenteGolpe = gameObject.AddComponent<AudioSource>();
            fuenteGolpe.playOnAwake = false; fuenteGolpe.spatialBlend = 0f;
            fuenteBucle.priority = TheFog.Sonido.Mezcla.Prioridad.Voz;     // Hilo mezcla: la voz de la tele de la vista
            fuenteGolpe.priority = TheFog.Sonido.Mezcla.Prioridad.Susto;
        }

        void OnDestroy() { if (instancia == this) { instancia = null; TheFog.Sonido.Mezcla.FueraDeVista(); } Soltar(actual); }

        void Empezar(PeticionVista p, Func<int, PeticionVista> g, Action c)
        {
            // Coordinador, 2/12/2026: una sola pantalla a la vez. Si había un papel, el diario o la tele vieja abiertos, se
            // cierran antes (sus textos se solapaban con los de la vista).
            PantallaUnica.CerrarOtras(this);
            if (abierta && actual != null) Soltar(actual);
            girar = g; alCerrar = c;
            abierta = true; cerrando = false;
            tAbierta = Time.unscaledTime;
            alfa = 0f;
            bucleSonando = null;
            Poner(p, false);
        }

        void Poner(PeticionVista p, bool cambio)
        {
            var antes = actual;
            actual = p;
            if (antes != null && antes != p) Soltar(antes);
            // Se cargan ya (durante el fundido), no en mitad del dibujo.
            if (!string.IsNullOrEmpty(p.fondo) && p.imagen == null && p.imagenViva == null) RetratosFog.Cargar(p.fondo);
            foreach (string c in p.capas) RetratosFog.Cargar(c);
            if (preparacion != null) { StopCoroutine(preparacion); preparacion = null; }
            preparando = p.preparar != null;
            if (preparando) preparacion = StartCoroutine(Preparar(p));
            else tImagen = cambio ? Time.unscaledTime - 1f : Time.unscaledTime;
            // Al girar la ruleta el texto anterior se va; el nuevo (si lo hay) entra de nuevo.
            PonerTexto(p.linea, cambio ? 0.35f : -1f);
            Sonido(p);
        }

        IEnumerator Preparar(PeticionVista p)
        {
            float t0 = Time.unscaledTime;
            var e = p.preparar;
            while (true)
            {
                bool sigue;
                try { sigue = e.MoveNext(); }
                catch (Exception ex) { Debug.LogWarning("[Vistas] Al preparar la imagen: " + ex.Message); sigue = false; }
                if (!sigue) break;
                yield return e.Current;
                if (Time.unscaledTime - t0 > 2f) { Debug.LogWarning("[Vistas] La imagen tarda demasiado: se enseña lo que haya."); break; }
            }
            if (actual == p) { preparando = false; tImagen = Time.unscaledTime; }
            preparacion = null;
        }

        static void Soltar(PeticionVista p)
        {
            if (p == null) return;
            foreach (var t in p.propias) Lienzo.Soltar(t);
            p.propias.Clear();
        }

        /// <summary>retraso &lt; 0: el del ritmo (0,8 s después de la imagen); si no, segundos desde ahora.</summary>
        void PonerTexto(string t, float retraso)
        {
            texto = string.IsNullOrEmpty(t) ? null : t;
            textoEntero = false;
            tTexto0 = retraso < 0f ? -1f : Time.unscaledTime + retraso;
            if (texto == null) { tLetra = null; return; }
            tLetra = new float[texto.Length];
            float s = 0f;
            for (int i = 0; i < texto.Length; i++)
            {
                tLetra[i] = s;
                char c = texto[i];
                s += 1f / LetrasPorSegundo;
                if (c == '.' || c == '?' || c == '!' || c == '…') s += (i + 1 < texto.Length && texto[i + 1] == '»') ? 0.05f : 0.34f;
                else if (c == ',' || c == ';' || c == ':') s += 0.16f;
            }
        }

        /// <summary>Cuántas letras se ven ahora; -1 si el texto aún no ha empezado.</summary>
        int LetrasVisibles()
        {
            if (texto == null) return 0;
            if (textoEntero) return texto.Length;
            float inicio = tTexto0 >= 0f ? tTexto0 : (tImagen >= 0f && !preparando ? tImagen + RetrasoTexto : float.MaxValue);
            float t = Time.unscaledTime - inicio;
            if (t < 0f) return -1;
            int n = 0;
            while (n < tLetra.Length && tLetra[n] <= t) n++;
            if (n >= texto.Length) textoEntero = true;
            return n;
        }

        bool Escribiendo { get { int n = LetrasVisibles(); return texto != null && n < texto.Length; } }

        void Sonido(PeticionVista p)
        {
            if (p.bucle != bucleSonando)
            {
                bucleSonando = p.bucle;
                // Hilo mezcla: cambiar de canal o de vista funde el bucle anterior (40 ms: sigue siendo un corte, sin clic).
                TheFog.Sonido.Mezcla.Soltar(fuenteBucle, TheFog.Sonido.Mezcla.Seco);
                var clip = Clip(p.bucle);
                if (clip != null) { fuenteBucle.clip = clip; fuenteBucle.volume = Mathf.Clamp01(p.volumenBucle); fuenteBucle.Play(); }
            }
            else if (fuenteBucle.isPlaying) fuenteBucle.volume = Mathf.Clamp01(p.volumenBucle);
            // Hilo mezcla: lo que suena aquí no suena a la vez en el mundo (la tele de la casa, el viento interior).
            TheFog.Sonido.Mezcla.EnVista(fuenteBucle.isPlaying ? p.bucle : null, p.tele);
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

        /// <summary>Opacidad de la imagen: fundido corto desde negro cuando está lista.</summary>
        float AlfaImagen()
        {
            if (preparando || tImagen < 0f) return 0f;
            return Mathf.Clamp01((Time.unscaledTime - tImagen) / 0.3f);
        }

        void Update()
        {
            if (!abierta) { alfa = Mathf.MoveTowards(alfa, 0f, Time.unscaledDeltaTime / 0.35f); return; }
            if (cerrando)
            {
                alfa = Mathf.MoveTowards(alfa, 0f, Time.unscaledDeltaTime / 0.3f);
                fuenteBucle.volume = Mathf.Clamp01(actual != null ? actual.volumenBucle * alfa : 0f);
                if (alfa <= 0f)
                {
                    abierta = false; cerrando = false;
                    fuenteBucle.Stop();                                   // ya está a volumen 0: el fundido de cierre lo bajó
                    TheFog.Sonido.Mezcla.FueraDeVista();                  // Hilo mezcla: el mundo vuelve a sonar entero
                    Soltar(actual);
                    var c = alCerrar; alCerrar = null; girar = null;
                    try { if (c != null) c(); } catch (Exception ex) { Debug.LogWarning("[Vistas] Al cerrar la vista: " + ex); }
                }
                return;
            }
            // El negro de fondo entra enseguida; la imagen, cuando está lista (AlfaImagen).
            alfa = Mathf.MoveTowards(alfa, 1f, Time.unscaledDeltaTime / 0.25f);
            if (actual != null && actual.seguir != null)
            {
                bool sigue = true;
                try { sigue = actual.seguir(); } catch (Exception) { sigue = false; }
                if (!sigue) { cerrando = true; return; }
            }
            if (Time.unscaledTime - tAbierta < 0.4f) return;          // la E que la abrió no la cierra
            if (girar != null)
            {
                int paso = PInput.NextCam ? 1 : (PInput.PrevCam ? -1 : 0);
                if (paso != 0)
                {
                    PeticionVista n = null;
                    try { n = girar(paso); } catch (Exception ex) { Debug.LogWarning("[Vistas] Al girar: " + ex.Message); }
                    if (n != null) Poner(n, true);
                    return;
                }
            }
            if (PInput.Pause) { cerrando = true; return; }
            if (PInput.Confirm || PInput.Back)
            {
                // Primero se adelanta el texto; si ya está entero (o no hay), se cierra.
                if (texto != null && Escribiendo && AlfaImagen() > 0.5f) textoEntero = true;
                else cerrando = true;
            }
        }

        // ------------------------------------------------------------ Dibujo

        static Color Hex(int rgb, float a = 1f) { return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a); }
        static readonly Color cBlancoRoto = Hex(0xD8D2C4), cApagado = Hex(0x6E6E72), cLapiz = Hex(0x3A3632), cTinta = Hex(0x2B3550),
                              cRotulo = Hex(0xE9E4D6), cFondo = Hex(0x0E0F0D), cLocutor = Hex(0xC6AD94);

        GUIStyle sTexto, sHabla, sOrigen, sPie, sTitulo, sRotulo, sMano;
        int altoHecho;
        float escalaHecha;
        static Texture2D anillo, rayas;

        void Estilos()
        {
            float esc = BosqueInterfaz.EscalaSubtitulos;
            if (sTexto != null && altoHecho == Screen.height && escalaHecha == esc) return;
            altoHecho = Screen.height; escalaHecha = esc;
            float h = Screen.height;
            // La letra y el tamaño de los subtítulos del juego (BosqueInterfaz), con su ajuste de Ajustes → Subtítulos.
            Font maquina = UiFog.Fuente(null, "SpecialElite-Regular");
            sTexto = Estilo(maquina, Mathf.Max(17, Mathf.RoundToInt(h / 32f * esc)), TextAnchor.UpperCenter);
            sTexto.richText = true;
            sHabla = Estilo(maquina, Mathf.Max(12, Mathf.RoundToInt(h / 46f * esc)), TextAnchor.MiddleCenter);
            sOrigen = Estilo(maquina, Mathf.Max(11, Mathf.RoundToInt(h / 54f)), TextAnchor.MiddleCenter);
            sPie = Estilo(maquina, Mathf.Max(12, Mathf.RoundToInt(h / 54f)), TextAnchor.UpperCenter);
            sTitulo = Estilo(maquina, Mathf.Max(18, Mathf.RoundToInt(h / 22f)), TextAnchor.MiddleCenter);
            sRotulo = Estilo(UiFog.Fuente(null, "BarlowCondensed-SemiBold"), Mathf.Max(14, Mathf.RoundToInt(h / 30f)), TextAnchor.MiddleLeft);
            // Letra a mano: la manuscrita del hilo interfaz si la hay; si no, la de máquina.
            sMano = Estilo(PapelFog.Manuscrita != null ? PapelFog.Manuscrita : maquina, 16, TextAnchor.MiddleCenter);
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
            int e = Mathf.Max(1, Mathf.RoundToInt(h / 180f));
            Color antes = GUI.color;
            Matrix4x4 matriz = GUI.matrix;
            GUI.color = new Color(0f, 0f, 0f, alfa);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);

            // La imagen, entera y sin deformar (16:9 en la pantalla); las anotaciones van en sus coordenadas.
            float ar = 16f / 9f;
            Rect r = w / h > ar ? new Rect((w - h * ar) * 0.5f, 0f, h * ar, h) : new Rect(0f, (h - w / ar) * 0.5f, w, w / ar);
            float ai = alfa * AlfaImagen();
            // Respiración de cámara: uno o dos píxeles, muy despacio (la imagen no está congelada). Un pelo más grande para
            // que no se vean los bordes al moverse.
            float t = Time.unscaledTime;
            float amp = Mathf.Max(1.5f, e * 0.45f);
            Vector2 resp = new Vector2((Mathf.PerlinNoise(t * 0.17f, 3.1f) - 0.5f) * 2f * amp, (Mathf.PerlinNoise(7.7f, t * 0.13f) - 0.5f) * 2f * amp);
            Rect rm = new Rect(r.x - amp * 1.2f + resp.x, r.y - amp * 1.2f + resp.y, r.width + amp * 2.4f, r.height + amp * 2.4f);

            bool hayImagen;
            if (actual.tele) hayImagen = DibujaTele(rm, ai, t);
            else hayImagen = DibujaImagen(rm, ai);
            if (!hayImagen && !preparando)
            {
                // Tarjeta oscura: el sitio y lo que piensa Daniel. La vista funciona igual.
                GUI.color = new Color(cFondo.r, cFondo.g, cFondo.b, alfa);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                sTitulo.normal.textColor = new Color(cApagado.r, cApagado.g, cApagado.b, alfa);
                GUI.color = Color.white;
                GUI.Label(new Rect(r.x, r.y + r.height * 0.36f, r.width, r.height * 0.12f), actual.titulo ?? string.Empty, sTitulo);
            }
            GUI.matrix = matriz;
            RetratosFog.Sucio(w, h, e, alfa);

            // Lo que dice otro (el locutor) y lo que piensa Daniel: abajo, como los subtítulos del juego.
            SubtituloVista otro = null;
            if (actual.subtituloVivo != null) { try { otro = actual.subtituloVivo(); } catch (Exception) { otro = null; } }
            float suelo = h - 22f * Mathf.Max(1, Mathf.FloorToInt(h / 240f));
            if (texto != null && ai > 0.01f)
            {
                int n = LetrasVisibles();
                if (n > 0) suelo = Subtitulo(w, h, suelo, null, null, texto, n, alfa) - 6f * e;
            }
            if (otro != null && !string.IsNullOrEmpty(otro.texto) && ai > 0.01f)
                Subtitulo(w, h, suelo, otro.hablante, otro.origen, otro.texto, otro.texto.Length, alfa);

            if (!string.IsNullOrEmpty(actual.pie))
            {
                sPie.normal.textColor = new Color(cApagado.r, cApagado.g, cApagado.b, alfa * 0.8f);
                GUI.color = Color.white;
                GUI.Label(new Rect(0, h - 3.2f * e - sPie.fontSize, w - 6 * e, sPie.fontSize + 2), actual.pie, sPie);
            }
            GUI.color = antes;
            GUI.matrix = matriz;
        }

        /// <summary>Fondo, capas, hoja con su letra y luz. false si no hay nada que enseñar.</summary>
        bool DibujaImagen(Rect r, float a)
        {
            Texture fondo = ImagenActual();
            if (fondo == null) return false;
            RetratosFog.Cubrir(r, fondo, new Color(1f, 1f, 1f, a));
            for (int i = 0; i < actual.capas.Count; i++)
            {
                var c = RetratosFog.Cargar(actual.capas[i]);
                float ac = i < actual.alfas.Count ? Mathf.Clamp01(actual.alfas[i]) : 1f;
                if (c != null) RetratosFog.Cubrir(r, c, new Color(1f, 1f, 1f, a * ac));
            }
            Rect donde = r;
            Matrix4x4 m = GUI.matrix;
            if (actual.hoja != null)
            {
                float hw = r.width * actual.hojaEscala, hh = r.height * actual.hojaEscala;
                donde = new Rect(r.center.x - hw * 0.5f + actual.hojaDesvio.x * r.width, r.center.y - hh * 0.5f + actual.hojaDesvio.y * r.height, hw, hh);
                if (Mathf.Abs(actual.hojaGiro) > 0.01f) GUIUtility.RotateAroundPivot(actual.hojaGiro, donde.center);
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.DrawTexture(donde, actual.hoja, ScaleMode.StretchToFill, true);
            }
            foreach (var an in actual.anotaciones) Anotar(donde, an, a);
            GUI.matrix = m;
            if (actual.luz != null) { GUI.color = new Color(1f, 1f, 1f, a); GUI.DrawTexture(r, actual.luz, ScaleMode.StretchToFill, true); }
            if (actual.tubo) Tubo(r, a);
            if (!string.IsNullOrEmpty(RotuloAhora())) Rotulo(r, RotuloAhora(), a, 0.7f);
            GUI.color = Color.white;
            return true;
        }

        Texture ImagenActual()
        {
            Texture t = null;
            if (actual.imagenViva != null) { try { t = actual.imagenViva(); } catch (Exception) { t = null; } }
            if (t == null) t = actual.imagen;
            if (t == null && !string.IsNullOrEmpty(actual.fondo)) t = RetratosFog.Cargar(actual.fondo);
            return t;
        }

        string RotuloAhora()
        {
            if (actual.rotuloVivo != null) { try { return actual.rotuloVivo(); } catch (Exception) { return null; } }
            return actual.rotulo;
        }

        /// <summary>La tele: el mueble, y en su pantalla la imagen, la nieve, el rótulo, el canal y el cristal.</summary>
        bool DibujaTele(Rect r, float a, float t)
        {
            Texture img = ImagenActual();
            Rect p = new Rect(r.x + PintorTele.Pantalla.x * r.width, r.y + PintorTele.Pantalla.y * r.height,
                              PintorTele.Pantalla.width * r.width, PintorTele.Pantalla.height * r.height);
            GUI.color = new Color(0.01f, 0.012f, 0.01f, a);
            GUI.DrawTexture(p, Texture2D.whiteTexture);
            if (img != null) RetratosFog.Cubrir(p, img, new Color(1f, 1f, 1f, a));
            for (int i = 0; i < actual.capas.Count; i++)
            {
                var c = RetratosFog.Cargar(actual.capas[i]);
                float ac = i < actual.alfas.Count ? Mathf.Clamp01(actual.alfas[i]) : 1f;
                if (c != null) RetratosFog.Cubrir(p, c, new Color(1f, 1f, 1f, a * ac));
            }
            if (actual.nieve > 0.01f) RetratosFog.Cubrir(p, PintorTele.Nieve(t), new Color(1f, 1f, 1f, a * Mathf.Clamp01(actual.nieve)));
            string rot = RotuloAhora();
            if (!string.IsNullOrEmpty(rot)) Rotulo(p, rot, a, 0.68f);
            if (!string.IsNullOrEmpty(actual.canal))
            {
                sRotulo.normal.textColor = new Color(0.55f, 0.9f, 0.55f, 0.85f * a);
                GUI.color = Color.white;
                GUI.Label(new Rect(p.xMax - p.width * 0.14f, p.y + p.height * 0.06f, p.width * 0.1f, p.height * 0.1f), actual.canal, sRotulo);
            }
            if (actual.tubo) Tubo(p, a);
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.DrawTexture(p, PintorTele.Mascara, ScaleMode.StretchToFill, true);
            GUI.DrawTexture(r, PintorTele.Mueble, ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
            return true;
        }

        /// <summary>
        /// Un subtítulo como los del juego (BosqueInterfaz): blanco roto con sombra fina sobre una penumbra sin bordes, el
        /// hablante en versalitas. Solo se ven las primeras «letras» letras; el resto ocupa su sitio sin verse, así el texto
        /// no baila mientras entra. Devuelve la y de arriba del bloque.
        /// </summary>
        float Subtitulo(float w, float h, float suelo, string hablante, string origen, string t, int letras, float a)
        {
            int e = Mathf.Max(1, Mathf.FloorToInt(h / 240f));
            float ancho = Mathf.Round(Mathf.Min(300 * e, 0.72f * w));
            float anchoTexto = ancho - 24 * e;
            letras = Mathf.Clamp(letras, 0, t.Length);
            string limpio = t.Replace("<", "‹").Replace(">", "›");
            string visible = limpio.Substring(0, letras), oculto = limpio.Substring(letras);
            float altoTexto = sTexto.CalcHeight(new GUIContent(limpio), anchoTexto);
            bool hayHabla = !string.IsNullOrEmpty(hablante) || !string.IsNullOrEmpty(origen);
            float altoHabla = hayHabla ? sHabla.fontSize + 4f * e : 0f;
            float pad = 4 * e;
            float alto = pad + altoHabla + altoTexto + pad;
            Rect caja = new Rect((w - ancho) * 0.5f, suelo - alto, ancho, alto);
            PapelFog.Penumbra(caja, 0.42f * a);
            float y = caja.y + pad;
            if (hayHabla)
            {
                string cab = (string.IsNullOrEmpty(hablante) ? "" : Versalita(hablante)) + (!string.IsNullOrEmpty(hablante) && !string.IsNullOrEmpty(origen) ? "   ·   " : "") + (origen ?? "");
                sHabla.normal.textColor = new Color(cLocutor.r, cLocutor.g, cLocutor.b, a);
                GUI.color = Color.white;
                GUI.Label(new Rect(caja.x, y, caja.width, altoHabla), cab, sHabla);
                y += altoHabla;
            }
            Rect rt = new Rect(caja.x + 12 * e, y, anchoTexto, altoTexto);
            string oc = oculto.Length > 0 ? "<color=#00000000>" + oculto + "</color>" : "";
            GUI.color = Color.white;
            sTexto.normal.textColor = new Color(0f, 0f, 0f, 0.8f * a);
            GUI.Label(new Rect(rt.x + Mathf.Max(1, e * 0.5f), rt.y + Mathf.Max(1, e * 0.5f), rt.width, rt.height), visible + oc, sTexto);
            sTexto.normal.textColor = new Color(cBlancoRoto.r, cBlancoRoto.g, cBlancoRoto.b, a);
            GUI.Label(rt, visible + oc, sTexto);
            return caja.y;
        }

        static string Versalita(string t)
        {
            if (string.IsNullOrEmpty(t)) return t;
            var sb = new System.Text.StringBuilder(t.Length * 2);
            foreach (char c in t.ToUpperInvariant()) { if (sb.Length > 0) sb.Append(' '); sb.Append(c); }
            return sb.ToString();
        }

        void Anotar(Rect r, AnotacionVista an, float a)
        {
            Rect c = new Rect(r.x + an.x * r.width, r.y + an.y * r.height, an.ancho * r.width, an.alto * r.height);
            Color tinta = an.tinta == 1 ? cTinta : cLapiz;
            Matrix4x4 m = GUI.matrix;
            if (Mathf.Abs(an.giro) > 0.01f) GUIUtility.RotateAroundPivot(an.giro, c.center);
            if (an.circulo)
            {
                GUI.color = new Color(tinta.r, tinta.g, tinta.b, 0.8f * a);
                GUI.DrawTexture(c, Anillo, ScaleMode.StretchToFill, true);
            }
            if (!string.IsNullOrEmpty(an.texto))
            {
                sMano.fontSize = Mathf.Max(8, Mathf.RoundToInt(an.tam * r.height * (PapelFog.HayManuscrita ? PapelFog.Tam(Letra.Daniel) : 1f)));
                sMano.normal.textColor = new Color(tinta.r, tinta.g, tinta.b, 0.88f * a);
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
                GUI.color = new Color(cLapiz.r, cLapiz.g, cLapiz.b, 0.7f * a);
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

        void Rotulo(Rect r, string t, float a, float altura)
        {
            // Como un rótulo de informativo viejo: franja oscura en el tercio de abajo, letra clara, sin caja redonda.
            float alto = r.height * 0.13f;
            Rect f = new Rect(r.x + r.width * 0.06f, r.y + r.height * altura, r.width * 0.88f, alto);
            GUI.color = new Color(0.05f, 0.07f, 0.12f, 0.82f * a);
            GUI.DrawTexture(f, Texture2D.whiteTexture);
            GUI.color = new Color(0.7f, 0.12f, 0.1f, 0.9f * a);
            GUI.DrawTexture(new Rect(f.x, f.y, Mathf.Max(2f, r.width * 0.01f), f.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            int tam = sRotulo.fontSize;
            sRotulo.fontSize = Mathf.Max(11, Mathf.RoundToInt(Mathf.Min(tam, f.height * (t.Length > 60 ? 0.36f : 0.5f))));
            sRotulo.normal.textColor = new Color(cRotulo.r, cRotulo.g, cRotulo.b, a);
            GUI.Label(new Rect(f.x + f.width * 0.04f, f.y, f.width * 0.93f, f.height), t, sRotulo);
            sRotulo.fontSize = tam;
        }

        void Tubo(Rect r, float a)
        {
            if (rayas == null)
            {
                rayas = new Texture2D(1, 4, TextureFormat.RGBA32, false);
                rayas.hideFlags = HideFlags.HideAndDontSave;
                rayas.filterMode = FilterMode.Point; rayas.wrapMode = TextureWrapMode.Repeat;
                rayas.SetPixels32(new[] { new Color32(0, 0, 0, 90), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 40), new Color32(0, 0, 0, 0) });
                rayas.Apply(false, false);
            }
            float lineas = Mathf.Max(60f, r.height / Mathf.Max(2f, Screen.height / 180f));
            GUI.color = new Color(1f, 1f, 1f, a);
            float desliza = (Time.unscaledTime * 0.6f) % 1f;
            GUI.DrawTextureWithTexCoords(r, rayas, new Rect(0f, desliza, 1f, lineas / 4f));
            // La barra de barrido que baja despacio, como en un tubo mal sintonizado.
            float yb = Mathf.Repeat(Time.unscaledTime * 0.11f, 1.3f) - 0.15f;
            GUI.color = new Color(1f, 1f, 1f, 0.035f * a);
            GUI.DrawTexture(new Rect(r.x, r.y + yb * r.height, r.width, r.height * 0.08f), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, a);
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
