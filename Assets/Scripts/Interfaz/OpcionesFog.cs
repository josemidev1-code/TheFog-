using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Interfaz
{
    /// <summary>
    /// Hilo interfaz: las opciones escritas a mano (VISTAS_E_INTERFAZ.md, apartados 3 y 4). No son botones:
    ///   · En papel (cartas, hojas): posibilidades que Daniel apunta a lápiz en el margen; la marcada se va rodeando con un
    ///     círculo a lápiz y la elegida queda rodeada del todo. Las que no se pueden elegir, apuntadas y tachadas.
    ///   · Sobre oscuro (conversaciones, la puerta): líneas a mano, en blanco roto con sombra fina, sin panel; la marcada se
    ///     subraya a lápiz claro.
    /// Con prisa, debajo, la línea de lápiz que se va borrando. Solo dibuja: las teclas siguen donde estaban.
    /// </summary>
    public class OpcionesFog
    {
        GUIStyle s, sNum;
        int altoHecho;
        float escalaHecha = -1f;
        int marcadaAntes = -1;
        float tMarca = -10f;
        int frameDibujo = -10;
        readonly List<float> altos = new List<float>();

        /// <summary>Multiplica el tamaño de la letra (los subtítulos grandes de Ajustes también agrandan las opciones).</summary>
        public float escala = 1f;

        const float TCirculo = 0.22f;

        void Preparar()
        {
            if (s != null && altoHecho == Screen.height && escalaHecha == escala) return;
            altoHecho = Screen.height; escalaHecha = escala;
            float h = Screen.height;
            var mano = PapelFog.Manuscrita;
            s = PapelFog.Estilo(mano, Mathf.Max(15, Mathf.RoundToInt(h / 34f * PapelFog.Tam(Letra.Daniel) * escala)));
            sNum = PapelFog.Estilo(mano, Mathf.Max(12, Mathf.RoundToInt(h / 44f * escala)));
        }

        public GUIStyle EstiloTexto { get { Preparar(); return s; } }

        float AnchoNum { get { return Mathf.Ceil(sNum.CalcSize(new GUIContent("9.")).x) + 3 * PapelFog.Escala; } }

        /// <summary>Alto que ocupan las opciones en «ancho» (sin la raya de tiempo).</summary>
        public float Medir(IList<string> ops, float ancho)
        {
            Preparar();
            if (ops == null || ops.Count == 0) return 0f;
            float e = PapelFog.Escala, a = 0f, an = ancho - AnchoNum - 6 * e;
            s.wordWrap = true;
            for (int i = 0; i < ops.Count; i++) a += Mathf.Ceil(s.CalcHeight(new GUIContent(ops[i] ?? ""), an)) + (i < ops.Count - 1 ? 4 * e : 0f);
            return a;
        }

        /// <summary>
        /// Dibuja las opciones en «r». libre(i) = se puede elegir; marcada = la que lleva la marca; elegida = ya decidida
        /// (≥ 0: se rodea del todo y las demás se apagan); queda = prisa (1 → 0; negativo, sin prisa).
        /// sobreOscuro: blanco roto con sombra y subrayado (conversaciones); si no, grafito sobre papel y círculo.
        /// Devuelve la y donde acaban.
        /// </summary>
        public float Dibujar(Rect r, IList<string> ops, System.Func<int, bool> libre, int marcada, int elegida, float queda, float alfa,
                             bool sobreOscuro, int semilla, bool numerar = true)
        {
            Preparar();
            if (ops == null || ops.Count == 0 || alfa <= 0.003f) return r.y;
            float e = PapelFog.Escala;
            if (Time.frameCount - frameDibujo > 3) { marcadaAntes = -1; }
            frameDibujo = Time.frameCount;
            if (marcada != marcadaAntes) { marcadaAntes = marcada; tMarca = Time.unscaledTime; }
            float progreso = Mathf.Clamp01((Time.unscaledTime - tMarca) / TCirculo);

            Color tinta = sobreOscuro ? PapelFog.BlancoRoto : PapelFog.Grafito;
            Color marca = sobreOscuro ? PapelFog.Hex(0xCFC6B0) : PapelFog.Grafito;
            float an = numerar ? AnchoNum : 0f;
            float anchoTexto = r.width - an - 6 * e;
            float y = r.y;
            altos.Clear();
            s.wordWrap = true;
            for (int i = 0; i < ops.Count; i++) altos.Add(Mathf.Ceil(s.CalcHeight(new GUIContent(ops[i] ?? ""), anchoTexto)));

            for (int i = 0; i < ops.Count; i++)
            {
                bool sePuede = libre == null || libre(i);
                bool esMarcada = elegida < 0 && i == marcada && sePuede;
                bool esElegida = elegida >= 0 && i == elegida;
                float a = alfa * (!sePuede ? 0.4f : elegida >= 0 && !esElegida ? 0.35f : esMarcada || esElegida ? 1f : 0.78f);
                Rect rt = new Rect(r.x + an, y, anchoTexto, altos[i]);
                if (numerar)
                    Texto(new Rect(r.x, y + (Mathf.Ceil(s.lineHeight) - Mathf.Ceil(sNum.lineHeight)) * 0.6f, an, Mathf.Ceil(sNum.lineHeight)), (i + 1) + ".", sNum, tinta, a * 0.8f, sobreOscuro);
                Texto(rt, ops[i], s, tinta, a, sobreOscuro);

                // Ancho real de lo escrito (para que el círculo o el subrayado abracen el texto, no la columna).
                float wReal = Mathf.Min(anchoTexto, Mathf.Ceil(s.CalcSize(new GUIContent(ops[i] ?? "")).x));
                if (altos[i] > Mathf.Ceil(s.lineHeight) * 1.5f) wReal = anchoTexto;
                if (!sePuede)
                {
                    float ym = y + Mathf.Ceil(s.lineHeight) * 0.55f;
                    PapelFog.Trazo(new Vector2(rt.x - e, ym), new Vector2(rt.x + Mathf.Min(wReal, anchoTexto) + e, ym - e * 0.5f), PapelFog.Grosor, tinta, alfa * 0.5f);
                }
                if (esMarcada || esElegida)
                {
                    float p = esElegida ? 1f : progreso;
                    if (sobreOscuro) PapelFog.Subrayado(rt.x, rt.x + wReal, y + altos[i] + e, marca, alfa * (esElegida ? 1f : 0.85f), semilla + i, p);
                    else PapelFog.Circulo(new Rect(rt.x - e, y, wReal + 2 * e, altos[i]), marca, alfa * (esElegida ? 1f : 0.7f), semilla + i, p);
                }
                y += altos[i] + 4 * e;
            }
            y -= 4 * e;
            if (queda >= 0f)
            {
                y += 6 * e;
                PapelFog.LineaQueSeBorra(new Rect(r.x, y, r.width, 3 * e), queda, sobreOscuro ? PapelFog.BlancoRoto : PapelFog.Grafito, alfa * 0.9f, semilla + 99);
                y += 4 * e;
            }
            return y;
        }

        static void Texto(Rect r, string t, GUIStyle st, Color c, float alfa, bool sombra)
        {
            if (string.IsNullOrEmpty(t)) return;
            st.alignment = TextAnchor.UpperLeft; st.wordWrap = true;
            if (sombra)
            {
                float d = Mathf.Max(1f, Mathf.Round(st.fontSize / 18f));
                st.normal.textColor = new Color(0.04f, 0.04f, 0.035f, 0.85f * alfa * alfa);
                GUI.Label(new Rect(r.x + d, r.y + d, r.width, r.height), t, st);
                st.normal.textColor = new Color(c.r, c.g, c.b, alfa);
                GUI.Label(r, t, st);
            }
            else PapelFog.Escribir(r, t, st, Letra.Daniel, c, alfa, TextAnchor.UpperLeft, true);
        }
    }
}
