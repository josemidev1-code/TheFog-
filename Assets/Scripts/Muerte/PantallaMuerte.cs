using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TheFog.Muerte
{
    /// <summary>
    /// Pantalla de muerte de THE FOG (con reintento: no es un final). PantallaMuerte.Mostrar("id") congela el juego,
    /// compone una toma fija del sitio (cámara en un punto con nombre o calculada desde Daniel) a pantalla ancha con
    /// bandas y con el mismo pixelado y paleta que PixelArtCamera, deja la niebla moviéndose sobre la imagen quieta,
    /// escribe la frase letra a letra en un recuadro de borde blanco y espera a BARRA ESPACIADORA (o al botón A / sur del
    /// mando). Al continuar avisa con AlContinuar(id) para que el motor cargue el último guardado; si nadie escucha ese
    /// evento, recarga la escena activa.
    ///
    /// Orden: negro y silencio → la imagen aparece → el texto se escribe → «Pulsa…» → fundido a negro → AlContinuar.
    /// Mientras está activa, PantallaMuerte.Activa es true: el motor y el jugador deberían ignorar la entrada (paso de
    /// integración: BosqueJuego no lo comprueba todavía).
    ///
    /// No se usa NUNCA para los finales de perdición (P1–P4): esos no tienen reintento ni frase irónica.
    /// </summary>
    [DisallowMultipleComponent]
    public class PantallaMuerte : MonoBehaviour
    {
        /// <summary>Al empezar a mostrarse (id de la muerte).</summary>
        public static event Action<string> AlMostrar;
        /// <summary>Al pulsar continuar, ya con el tiempo y el sonido devueltos. El motor carga aquí el último guardado.</summary>
        public static event Action<string> AlContinuar;

        public static bool Activa => instancia != null;
        static PantallaMuerte instancia;

        /// <summary>Muestra la muerte con ese id (de Resources/Muertes/muertes.json). Si ya hay una en pantalla, no hace nada.</summary>
        public static void Mostrar(string idMuerte)
        {
            if (instancia != null) return;
            var go = new GameObject("PantallaMuerte");
            instancia = go.AddComponent<PantallaMuerte>();
            instancia.Empezar(idMuerte);
        }

        enum Paso { Negro, Revelar, Escribir, Esperar, Salir }

        string id;
        DatosMuerte datos;
        AjustesMuerte ajustes;
        TextosMuerte textos;
        Mecanografo meca;
        Paso paso;
        float reloj, relojTexto, inicioImagen;
        int ultimaLetra;
        bool salidaHecha;

        float escalaAnterior;
        bool pausaAudioAnterior;
        CursorLockMode cursorAnterior;
        bool cursorVisibleAnterior;

        Camera camToma;
        RenderTexture rtCruda, rtFinal;
        Material matPaleta;
        Texture2D lut, niebla, blanco;
        bool tomaLista;
        AudioSource fuente;
        Font fuente1;
        GUIStyle sFrase, sPie;
        int altoHecho;

        void Empezar(string idMuerte)
        {
            id = idMuerte;
            var cat = CargaDatos.Muertes;
            datos = cat != null ? cat.Buscar(idMuerte) : null;
            ajustes = cat != null && cat.ajustes != null ? cat.ajustes : new AjustesMuerte();
            textos = cat != null && cat.textos != null ? cat.textos : new TextosMuerte();
            if (datos == null)
            {
                Debug.LogWarning("[Muerte] No hay ninguna muerte con id «" + idMuerte + "» en muertes.json.");
                datos = new DatosMuerte { id = idMuerte, frase = textos.desconocida ?? "", encuadre = new EncuadreMuerte(), sonido = "silencio" };
            }
            meca = new Mecanografo(datos.frase, ajustes.letrasPorSegundo, ajustes.pausaPunto, ajustes.pausaComa);

            // Congelar el juego: tiempo y sonido del mundo. Lo nuestro suena aunque el oyente esté en pausa.
            escalaAnterior = Time.timeScale;
            pausaAudioAnterior = AudioListener.pause;
            cursorAnterior = Cursor.lockState; cursorVisibleAnterior = Cursor.visible;
            Time.timeScale = 0f;
            AudioListener.pause = true;

            fuente = gameObject.AddComponent<AudioSource>();
            fuente.ignoreListenerPause = true;
            fuente.spatialBlend = 0f;
            fuente.playOnAwake = false;
            var clip = SonidoMuerte.Por(datos.sonido);
            if (clip != null) fuente.PlayOneShot(clip, 0.9f);

            fuente1 = Resources.Load<Font>("Fuentes/VT323-Regular");
            blanco = Texture2D.whiteTexture;
            niebla = CrearNiebla();
            paso = Paso.Negro;
            StartCoroutine(Componer());
            if (AlMostrar != null) AlMostrar(id);
        }

        // ------------------------------------------------------------ Toma fija

        IEnumerator Componer()
        {
            var pixel = UnityEngine.Object.FindAnyObjectByType<TheFog.Pixel.PixelArtCamera>();
            int altura = pixel != null ? pixel.altura : 180;
            int w = Mathf.Max(64, Mathf.RoundToInt(altura * (float)Screen.width / Mathf.Max(1, Screen.height)));
            int h = Mathf.Max(32, Mathf.RoundToInt(w / Mathf.Max(1f, ajustes.aspecto)));
            rtCruda = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point, name = "Muerte_cruda" };
            rtCruda.Create();

            Vector3 pos; Quaternion rot; float campo;
            CalculoEncuadre.Calcular(datos.encuadre, out pos, out rot, out campo);
            var go = new GameObject("Muerte_Camara");
            go.transform.SetParent(transform, false);
            camToma = go.AddComponent<Camera>();
            var principal = Camera.main;
            if (principal != null) camToma.CopyFrom(principal);
            else { camToma.clearFlags = CameraClearFlags.SolidColor; camToma.backgroundColor = Color.black; }
            camToma.transform.SetPositionAndRotation(pos, rot);
            camToma.fieldOfView = campo;
            camToma.nearClipPlane = 0.05f;
            camToma.targetTexture = rtCruda;
            camToma.depth = 100f;
            camToma.enabled = true;

            // Se deja renderizar un fotograma (vale para cualquier pipeline) y se congela.
            yield return new WaitForEndOfFrame();
            camToma.enabled = false;
            camToma.targetTexture = null;

            rtFinal = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point, name = "Muerte_final" };
            rtFinal.Create();
            Shader sh = pixel != null && pixel.shader != null ? pixel.shader : Shader.Find("TheFog/PixelPaleta");
            if (sh != null)
            {
                matPaleta = new Material(sh) { hideFlags = HideFlags.DontSave };
                lut = ConstruirLut(pixel != null ? pixel.paleta : null);
                matPaleta.SetTexture("_Lut", lut);
                matPaleta.SetFloat("_Tramado", pixel != null ? pixel.tramado : 0.25f);
                matPaleta.SetFloat("_Brillo", pixel != null ? pixel.brillo : 1.05f);
                matPaleta.SetFloat("_Contraste", pixel != null ? pixel.contraste : 1.05f);
                matPaleta.SetFloat("_Vineta", Mathf.Max(0.5f, pixel != null ? pixel.vineta : 0.35f));   // más viñeta que en juego
                matPaleta.SetFloat("_Fidelidad", pixel != null ? Mathf.Min(pixel.fidelidad, 0.3f) : 0.2f); // y menos color: más seca
                Graphics.Blit(rtCruda, rtFinal, matPaleta);
            }
            else Graphics.Blit(rtCruda, rtFinal);
            tomaLista = true;
        }

        /// <summary>Misma tabla que PixelArtCamera (32×32×32 aplanada): para cada color, el más cercano de la paleta.</summary>
        static Texture2D ConstruirLut(Texture2D paleta)
        {
            Color32[] pal;
            if (paleta != null && paleta.isReadable) pal = paleta.GetPixels32();
            else
            {
                pal = new Color32[16];
                for (int i = 0; i < 16; i++) { byte v = (byte)(i * 17); pal[i] = new Color32(v, v, v, 255); }
            }
            var t = new Texture2D(1024, 32, TextureFormat.RGB24, false, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color32[1024 * 32];
            for (int b = 0; b < 32; b++)
            for (int g = 0; g < 32; g++)
            for (int r = 0; r < 32; r++)
            {
                float fr = r * 255f / 31f, fg = g * 255f / 31f, fb = b * 255f / 31f;
                float mejor = float.MaxValue; Color32 bc = pal[0];
                foreach (var p in pal)
                {
                    float dr = fr - p.r, dg = fg - p.g, db = fb - p.b;
                    float d = dr * dr * 0.3f + dg * dg * 0.59f + db * db * 0.11f;
                    if (d < mejor) { mejor = d; bc = p; }
                }
                px[g * 1024 + b * 32 + r] = bc;
            }
            t.SetPixels32(px);
            t.Apply(false, false);
            return t;
        }

        /// <summary>Ruido de valor suave y repetible (96×48), en alfa: la niebla que sigue moviéndose sobre la foto.</summary>
        static Texture2D CrearNiebla()
        {
            const int W = 96, H = 48, C = 8;
            var rnd = new System.Random(1987);
            var rejilla = new float[(W / C) * (H / C)];
            for (int i = 0; i < rejilla.Length; i++) rejilla[i] = (float)rnd.NextDouble();
            int gw = W / C, gh = H / C;
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float fx = x / (float)C, fy = y / (float)C;
                int x0 = (int)fx, y0 = (int)fy;
                float tx = fx - x0, ty = fy - y0;
                tx = tx * tx * (3f - 2f * tx); ty = ty * ty * (3f - 2f * ty);
                float a = rejilla[(y0 % gh) * gw + (x0 % gw)], b = rejilla[(y0 % gh) * gw + ((x0 + 1) % gw)];
                float c = rejilla[((y0 + 1) % gh) * gw + (x0 % gw)], d = rejilla[((y0 + 1) % gh) * gw + ((x0 + 1) % gw)];
                float v = Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
                v = Mathf.Clamp01((v - 0.35f) * 1.8f);
                px[y * W + x] = new Color32(255, 255, 255, (byte)(v * 255f));
            }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.DontSave };
            t.SetPixels32(px);
            t.Apply(false, false);
            return t;
        }

        // ------------------------------------------------------------ Tiempo y entrada

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            reloj += dt;
            switch (paso)
            {
                case Paso.Negro:
                    // Si la toma falla, a los dos segundos se sigue sin imagen (mejor que quedarse en negro).
                    if (reloj >= ajustes.esperaNegro && (tomaLista || reloj >= ajustes.esperaNegro + 2f)) { paso = Paso.Revelar; reloj = 0f; inicioImagen = Time.unscaledTime; }
                    break;
                case Paso.Revelar:
                    if (reloj >= ajustes.fundido * 0.6f) { paso = Paso.Escribir; relojTexto = 0f; }
                    if (Pulsado() && PuedeContinuar()) { paso = Paso.Escribir; relojTexto = meca.Duracion; }
                    break;
                case Paso.Escribir:
                    relojTexto += dt;
                    int n = meca.Visibles(relojTexto);
                    for (int i = ultimaLetra; i < n; i++)
                        if (meca.Suena(i)) { fuente.pitch = 0.9f + 0.2f * Mathf.PerlinNoise(i * 0.37f, 0.5f); fuente.PlayOneShot(SonidoMuerte.Letra, 0.5f); break; }
                    ultimaLetra = n;
                    if (Pulsado() && PuedeContinuar()) relojTexto = meca.Duracion;   // primera pulsación: el texto entero
                    if (meca.Terminado(relojTexto)) { paso = Paso.Esperar; reloj = 0f; fuente.pitch = 1f; }
                    break;
                case Paso.Esperar:
                    if (reloj > 0.25f && Pulsado()) { paso = Paso.Salir; reloj = 0f; }
                    break;
                case Paso.Salir:
                    if (reloj >= 0.7f) Continuar();
                    break;
            }
        }

        bool PuedeContinuar() => Time.unscaledTime - inicioImagen >= ajustes.tiempoMinimo;

        static bool Pulsado()
        {
            var k = Keyboard.current;
            if (k != null && k.spaceKey.wasPressedThisFrame) return true;
            var g = Gamepad.current;
            return g != null && g.buttonSouth.wasPressedThisFrame;
        }

        /// <summary>El último aparato usado fue el mando (para decir «Pulsa A» en vez de la barra).</summary>
        static bool UsaMando()
        {
            var g = Gamepad.current;
            if (g == null) return false;
            var k = Keyboard.current;
            return k == null || g.lastUpdateTime > k.lastUpdateTime;
        }

        void Continuar()
        {
            if (salidaHecha) return;
            salidaHecha = true;
            Restaurar();
            string idHecho = id;
            var oyentes = AlContinuar;
            Destroy(gameObject);
            if (oyentes != null) { oyentes(idHecho); return; }
            // Nadie ha conectado el guardado todavía: se vuelve a empezar la escena.
            var escena = SceneManager.GetActiveScene();
            if (escena.buildIndex >= 0) SceneManager.LoadScene(escena.buildIndex);
            else Debug.LogWarning("[Muerte] Nadie escucha PantallaMuerte.AlContinuar y la escena no está en Build Settings: no se recarga.");
        }

        void Restaurar()
        {
            Time.timeScale = escalaAnterior > 0f ? escalaAnterior : 1f;
            AudioListener.pause = pausaAudioAnterior;
            Cursor.lockState = cursorAnterior; Cursor.visible = cursorVisibleAnterior;
        }

        void OnDestroy()
        {
            if (!salidaHecha) Restaurar();   // destruida por fuera (cambio de escena, fin de Play)
            if (instancia == this) instancia = null;
            if (rtCruda != null) { rtCruda.Release(); Destroy(rtCruda); }
            if (rtFinal != null) { rtFinal.Release(); Destroy(rtFinal); }
            if (matPaleta != null) Destroy(matPaleta);
            if (lut != null) Destroy(lut);
            if (niebla != null) Destroy(niebla);
        }

        // ------------------------------------------------------------ Dibujo

        void Estilos()
        {
            if (sFrase != null && altoHecho == Screen.height) return;
            altoHecho = Screen.height;
            float H = Screen.height;
            // VT323 se ve nítida en múltiplos de 16.
            int grande = 16 * Mathf.Max(1, Mathf.RoundToInt(H / 24f / 16f));
            int peque = 16 * Mathf.Max(1, Mathf.RoundToInt(H / 40f / 16f));
            sFrase = new GUIStyle(GUI.skin.label) { font = fuente1, fontSize = grande, wordWrap = true, richText = true, alignment = TextAnchor.UpperLeft };
            sFrase.normal.textColor = new Color(0.93f, 0.92f, 0.88f);
            sFrase.padding = new RectOffset(0, 0, 0, 0);
            sPie = new GUIStyle(sFrase) { fontSize = peque, wordWrap = false, alignment = TextAnchor.MiddleCenter, richText = false };
            sPie.normal.textColor = new Color(0.78f, 0.77f, 0.72f);
        }

        void OnGUI()
        {
            GUI.depth = -10000;
            Estilos();
            float W = Screen.width, H = Screen.height;
            int e = Mathf.Max(1, Mathf.FloorToInt(H / 240f));   // un «píxel» de interfaz, como BosqueInterfaz

            Pintar(0, 0, W, H, Color.black);
            if (paso == Paso.Negro) return;

            float alfaImagen = paso == Paso.Revelar ? Mathf.Clamp01(reloj / Mathf.Max(0.01f, ajustes.fundido)) : 1f;
            if (paso == Paso.Salir) alfaImagen = 1f - Mathf.Clamp01(reloj / 0.7f);

            // Medidas: la imagen ocupa el ancho; el recuadro monta un poco sobre su borde inferior (como la referencia).
            float imgW = W, imgH = W / Mathf.Max(1f, ajustes.aspecto);
            float altoLinea = Mathf.Ceil(sFrase.lineHeight);
            float cajaW = Mathf.Min(imgW * 0.86f, altoLinea * 36f);
            // Dos líneas como mínimo; si la frase no cabe (pantalla estrecha), crece en vez de cortarse.
            float altoTexto = Mathf.Max(altoLinea * 2f, sFrase.CalcHeight(new GUIContent(meca.Texto), cajaW - e * 12));
            float cajaH = altoTexto + e * 14;
            float pieH = Mathf.Ceil(sPie.lineHeight) + e * 4;
            float total = imgH + cajaH * 0.7f + pieH + e * 6;
            if (total > H) { float k = H / total; imgH *= k; imgW = imgH * ajustes.aspecto; total = H; }
            float imgX = (W - imgW) * 0.5f, imgY = Mathf.Floor((H - total) * 0.5f);
            var rImg = new Rect(imgX, imgY, imgW, imgH);

            if (rtFinal != null)
            {
                GUI.color = new Color(1f, 1f, 1f, alfaImagen);
                GUI.DrawTexture(rImg, rtFinal, ScaleMode.StretchToFill, false);
                // La niebla se sigue moviendo sobre la foto quieta, en pasos de un píxel de la textura.
                if (niebla != null && ajustes.nieblaAlfa > 0f)
                {
                    var cn = ajustes.colorNiebla != null && ajustes.colorNiebla.Length >= 3 ? ajustes.colorNiebla : new[] { 0.55f, 0.56f, 0.45f };
                    float t = Time.unscaledTime - inicioImagen;
                    float u1 = Mathf.Floor(t * 1.6f) / niebla.width, u2 = -Mathf.Floor(t * 0.9f + 17f) / niebla.width;
                    GUI.color = new Color(cn[0], cn[1], cn[2], ajustes.nieblaAlfa * alfaImagen);
                    GUI.DrawTextureWithTexCoords(rImg, niebla, new Rect(u1, 0f, 1f, 1f));
                    GUI.color = new Color(cn[0], cn[1], cn[2], ajustes.nieblaAlfa * 0.6f * alfaImagen);
                    GUI.DrawTextureWithTexCoords(rImg, niebla, new Rect(u2, 0.37f, 0.7f, 0.7f));
                }
                GUI.color = Color.white;
            }

            if (paso == Paso.Revelar && reloj < ajustes.fundido * 0.6f) return;

            // Recuadro: negro, borde blanco de un píxel de interfaz con un margen negro por fuera.
            float a = paso == Paso.Salir ? alfaImagen : 1f;
            float cx = Mathf.Floor((W - cajaW) * 0.5f), cy = Mathf.Floor(rImg.yMax - cajaH * 0.3f);
            Pintar(cx - e, cy - e, cajaW + 2 * e, cajaH + 2 * e, new Color(0f, 0f, 0f, a));
            Borde(cx, cy, cajaW, cajaH, e, new Color(0.93f, 0.92f, 0.88f, a));

            int vis = paso == Paso.Escribir ? meca.Visibles(relojTexto) : meca.Longitud;
            string texto = meca.Texto;
            // El resto del texto se pinta transparente: así las palabras no saltan de línea mientras se escriben.
            string mostrado = vis >= texto.Length ? texto : texto.Substring(0, vis) + "<color=#00000000>" + texto.Substring(vis) + "</color>";
            var colorPrevio = sFrase.normal.textColor;
            sFrase.normal.textColor = new Color(colorPrevio.r, colorPrevio.g, colorPrevio.b, a);
            GUI.Label(new Rect(cx + e * 6, cy + e * 6, cajaW - e * 12, cajaH - e * 8), mostrado, sFrase);
            sFrase.normal.textColor = colorPrevio;

            if (paso == Paso.Esperar || paso == Paso.Salir)
            {
                // Triangulito del borde inferior, parpadeando como en una caja de diálogo.
                if (paso == Paso.Salir || Mathf.Repeat(Time.unscaledTime, 1.1f) < 0.7f)
                {
                    float tx = Mathf.Floor(cx + cajaW * 0.5f), ty = cy + cajaH - e;
                    for (int fila = 0; fila < 3; fila++)
                    {
                        float ancho = (5 - fila * 2) * e;
                        Pintar(tx - ancho * 0.5f, ty + fila * e, ancho, e, new Color(0.93f, 0.92f, 0.88f, a));
                    }
                }
                string pie = UsaMando() ? textos.continuarMando : textos.continuarTeclado;
                if (!string.IsNullOrEmpty(pie))
                {
                    float ap = paso == Paso.Esperar ? Mathf.Clamp01(reloj / 0.4f) : a;
                    var c = sPie.normal.textColor; sPie.normal.textColor = new Color(c.r, c.g, c.b, ap);
                    GUI.Label(new Rect(0, cy + cajaH + e * 4, W, pieH), pie, sPie);
                    sPie.normal.textColor = c;
                }
            }
        }

        void Pintar(float x, float y, float w, float h, Color c)
        {
            var previo = GUI.color; GUI.color = c;
            GUI.DrawTexture(new Rect(x, y, w, h), blanco);
            GUI.color = previo;
        }

        void Borde(float x, float y, float w, float h, float g, Color c)
        {
            Pintar(x, y, w, g, c); Pintar(x, y + h - g, w, g, c);
            Pintar(x, y, g, h, c); Pintar(x + w - g, y, g, h, c);
        }
    }
}
