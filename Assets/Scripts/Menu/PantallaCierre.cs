using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Menu
{
    /// <summary>
    /// Hilo menú: lo que se ve en el cierre de la demo, sobre negro. Una hoja cada vez, con fundido:
    ///   1. La tarjeta: la fecha y las tres líneas de lo que Daniel lleva encima.
    ///   2. La posdata (si la hay), con letra de máquina de escribir gastada, como el papel del diario; debajo, dónde está
    ///      la carta. Es la pantalla que cada jugador va a capturar: va limpia, sin pie hasta que se puede seguir.
    ///   3. La emisora: una voz nueva (Varela), en subtítulo, sobre el soplido de la estática.
    ///   4. «Continuará.» y los créditos.
    /// La secuencia la lleva quien la crea (CierreDemoBosque): Mostrar* y Listo. Teclado, ratón y mando.
    /// </summary>
    public class PantallaCierre : MonoBehaviour
    {
        enum Hoja { Nada, Tarjeta, Posdata, Emisora, Final }

        Hoja hoja = Hoja.Nada;
        string titulo, pie, origen;
        readonly List<string> lineas = new List<string>();
        string debajo;
        float tEntra, minimo;
        bool pulsado;
        readonly EntradaMenu entrada = new EntradaMenu();
        GUIStyle sTitulo, sLinea, sPapel, sDebajo, sOrigen, sVoz, sPie, sFinal;
        int altoHecho;

        public static PantallaCierre Crear()
        {
            var go = new GameObject("CIERRE DE LA DEMO");
            return go.AddComponent<PantallaCierre>();
        }

        public void MostrarTarjeta(string fecha, IList<string> l, string pieSeguir)
        {
            Poner(Hoja.Tarjeta, fecha, l, null, pieSeguir, 2.5f);
        }

        public void MostrarPosdata(IList<string> l, string dondeEstaLaCarta, string pieSeguir)
        {
            Poner(Hoja.Posdata, null, l, dondeEstaLaCarta, pieSeguir, 3.5f);
        }

        public void MostrarEmisora(string etiqueta, string voz)
        {
            Poner(Hoja.Emisora, null, new[] { voz }, null, null, 0f);
            origen = etiqueta;
        }

        public void MostrarFinal(string continuara, string creditos, string piefinal)
        {
            Poner(Hoja.Final, continuara, null, creditos, piefinal, 3f);
        }

        void Poner(Hoja h, string t, IList<string> l, string d, string p, float min)
        {
            hoja = h; titulo = t; debajo = d; pie = p; minimo = min;
            lineas.Clear();
            if (l != null) foreach (string s in l) if (!string.IsNullOrEmpty(s)) lineas.Add(s);
            tEntra = Time.unscaledTime;
            pulsado = false;
        }

        /// <summary>Ha pasado el mínimo y el jugador ha pulsado seguir (se consume).</summary>
        public bool TomarSeguir()
        {
            if (!pulsado) return false;
            pulsado = false;
            return true;
        }

        public float Segundos { get { return Time.unscaledTime - tEntra; } }

        void Update()
        {
            entrada.Leer(true);
            if (hoja == Hoja.Nada || string.IsNullOrEmpty(pie) || Segundos < minimo) return;
            if (entrada.aceptar || entrada.clic) pulsado = true;
        }

        void Preparar()
        {
            if (sLinea != null && altoHecho == Screen.height) return;
            altoHecho = Screen.height;
            float h = Mathf.Max(360, Screen.height);
            Font barlow = Resources.Load<Font>("Fuentes/BarlowCondensed-Medium");
            Font barlowB = Resources.Load<Font>("Fuentes/BarlowCondensed-SemiBold");
            Font maquina = Resources.Load<Font>("Fuentes/SpecialElite-Regular");
            Font serif = null;
            try { serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Times New Roman", "Liberation Serif", "DejaVu Serif" }, 64); } catch { }
            sTitulo = E(barlowB, h / 24f, TextAnchor.MiddleCenter);
            sLinea = E(barlow, h / 27f, TextAnchor.UpperCenter); sLinea.wordWrap = true;
            // Hilo interfaz: la posdata, con la letra de Daniel (CARTAS_SOFIA.md, apartado 5), en papel de verdad.
            sPapel = E(TheFog.Interfaz.PapelFog.Manuscrita != null ? TheFog.Interfaz.PapelFog.Manuscrita : barlow, h / 28f * TheFog.Interfaz.PapelFog.Tam(TheFog.Interfaz.Letra.Daniel), TextAnchor.UpperLeft); sPapel.wordWrap = true;
            sDebajo = E(barlow, h / 34f, TextAnchor.UpperLeft); sDebajo.wordWrap = true;
            sOrigen = E(barlowB, h / 46f, TextAnchor.MiddleCenter);
            sVoz = E(barlow, h / 28f, TextAnchor.UpperCenter); sVoz.wordWrap = true;
            sPie = E(barlow, h / 50f, TextAnchor.MiddleCenter);
            sFinal = E(serif != null ? serif : barlowB, h / 13f, TextAnchor.MiddleCenter); sFinal.fontStyle = FontStyle.Italic;
        }

        static GUIStyle E(Font f, float tam, TextAnchor a)
        {
            var s = new GUIStyle(GUI.skin.label) { font = f, fontSize = Mathf.Max(12, Mathf.RoundToInt(tam)), alignment = a, richText = false };
            s.normal.textColor = Color.white;
            return s;
        }

        void Texto(Rect r, string t, GUIStyle s, Color c, float a)
        {
            var previo = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * a);
            GUI.Label(r, t, s);
            GUI.color = previo;
        }

        void OnGUI()
        {
            GUI.depth = -15000;
            Preparar();
            float W = Screen.width, H = Screen.height;
            PintorMenu.Velo(1f, new Color(0.012f, 0.013f, 0.011f));
            float a = Mathf.Clamp01(Segundos / 1.4f);
            float ancho = Mathf.Min(W * 0.66f, H * 1.15f), x = (W - ancho) * 0.5f;
            switch (hoja)
            {
                case Hoja.Tarjeta:
                {
                    float ht = PintorMenu.Alto(sTitulo);
                    float y = H * 0.30f;
                    Texto(new Rect(0, y, W, ht), PintorMenu.Espaciado(titulo ?? ""), sTitulo, PintorMenu.Hueso, a);
                    y += ht + H * 0.06f;
                    for (int i = 0; i < lineas.Count; i++)
                    {
                        // Cada línea entra un poco después de la anterior.
                        float al = Mathf.Clamp01((Segundos - 0.8f - i * 0.9f) / 1.2f);
                        float hl = sLinea.CalcHeight(new GUIContent(lineas[i]), ancho);
                        Texto(new Rect(x, y, ancho, hl), lineas[i], sLinea, PintorMenu.Gris * 1.25f, al);
                        y += hl + H * 0.025f;
                    }
                    break;
                }
                case Hoja.Posdata:
                {
                    // Una hoja de papel viejo, sin marco: el papel es la luz.
                    float anchoP = Mathf.Min(W * 0.56f, H * 0.95f), xp = (W - anchoP) * 0.5f, m = H * 0.05f;
                    string cuerpo = "P. D.\n\n" + string.Join("\n\n", lineas.ToArray());
                    float hc = sPapel.CalcHeight(new GUIContent(cuerpo), anchoP - 2 * m);
                    float hd = string.IsNullOrEmpty(debajo) ? 0f : sDebajo.CalcHeight(new GUIContent(debajo), anchoP - 2 * m);
                    float alto = hc + 2 * m, y = (H - alto - hd - H * 0.05f) * 0.5f;
                    var papel = new Rect(xp, y, anchoP, alto);
                    // Hilo interfaz: papel de carta generado (fibras, cantos gastados, sombra tramada, luz del flexo), un pelo
                    // girado, con la mancha de humedad en una esquina y la letra de Daniel.
                    var antesHoja = TheFog.Interfaz.PapelFog.Hoja(papel, TheFog.Interfaz.TipoPapel.Hueso, 1105, -0.9f, a, Color.white);
                    TheFog.Interfaz.PapelFog.Mancha(new Vector2(papel.xMax - papel.width * 0.12f, papel.yMax - papel.height * 0.12f), papel.width * 0.16f,
                                                    new Color(0.30f, 0.26f, 0.18f), 0.25f * a, 1105, false);
                    TheFog.Interfaz.PapelFog.Escribir(new Rect(xp + m, y + m, anchoP - 2 * m, hc), cuerpo, sPapel, TheFog.Interfaz.Letra.Daniel,
                                                      TheFog.Interfaz.PapelFog.Tinta(TheFog.Interfaz.Letra.Daniel), a, TextAnchor.UpperLeft, true);
                    GUI.matrix = antesHoja;
                    if (hd > 0f)
                    {
                        float ad = Mathf.Clamp01((Segundos - 2.2f) / 1.2f);
                        Texto(new Rect(xp + m, papel.yMax + H * 0.03f, anchoP - 2 * m, hd), debajo, sDebajo, PintorMenu.Gris * 1.2f, ad);
                    }
                    break;
                }
                case Hoja.Emisora:
                {
                    float ho = PintorMenu.Alto(sOrigen), hv = sVoz.CalcHeight(new GUIContent(lineas.Count > 0 ? lineas[0] : ""), ancho);
                    float y = H * 0.72f;
                    Texto(new Rect(0, y, W, ho), PintorMenu.Espaciado(origen ?? ""), sOrigen, PintorMenu.Calido, a * 0.8f);
                    if (lineas.Count > 0) Texto(new Rect(x, y + ho + H * 0.015f, ancho, hv), lineas[0], sVoz, PintorMenu.Hueso, Mathf.Clamp01((Segundos - 0.6f) / 0.8f));
                    break;
                }
                case Hoja.Final:
                {
                    float hf = PintorMenu.Alto(sFinal);
                    Texto(new Rect(0, H * 0.42f - hf * 0.5f, W, hf), titulo ?? "", sFinal, PintorMenu.Hueso, a * PintorMenu.Temblor(9f));
                    if (!string.IsNullOrEmpty(debajo))
                    {
                        var s = new GUIStyle(sPie) { wordWrap = true };
                        Texto(new Rect(x, H * 0.80f, ancho, H * 0.06f), debajo, s, PintorMenu.Gris, Mathf.Clamp01((Segundos - 2f) / 1.5f) * 0.8f);
                    }
                    break;
                }
            }
            if (!string.IsNullOrEmpty(pie) && Segundos >= minimo)
                Texto(new Rect(0, H * 0.91f, W, PintorMenu.Alto(sPie)), pie, sPie, PintorMenu.Gris, Mathf.Clamp01((Segundos - minimo) / 0.6f) * 0.75f);
            PintorMenu.Grano(0.07f);
        }
    }
}
