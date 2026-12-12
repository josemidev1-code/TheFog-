using System.Collections.Generic;
using TheFog.Entorno;
using UnityEngine;

namespace TheFog.Interfaz
{
    /// <summary>
    /// Hilo interfaz: el diario de Daniel (VISTAS_E_INTERFAZ.md, apartado 3). Una libreta de papelería abierta sobre la
    /// mesa: tapas de hule negro con las esquinas peladas y la goma colgando, hojas cuadriculadas amarillentas, letra de
    /// Daniel a lápiz. A la derecha, la entrada que se lee; a la izquierda, la anterior (en la primera, la guarda con su
    /// nombre). Detalles: algún borrón donde apretó el lápiz, algún tachón, una mancha de café, el resto de la hoja
    /// arrancada (la de la noche del jueves 12) si borró la cinta de la cámara 03 (`borro_03`), el billete del coche de línea
    /// pegado con celo en «Cosas que no cuento» si lo encontró (`d_marcha`). Al pasar página, la hoja gira sobre el lomo con
    /// un negro corto (el sonido del papel ya lo pone BosqueJuego). Los cantos de las hojas engordan del lado leído.
    /// Solo dibuja: las teclas y qué página se ve los lleva BosqueInterfaz, como antes. Lee banderas por el contrato
    /// (ServicioPartida.Estado.Cumple), sin escribir nada; sin motor, ninguna.
    /// </summary>
    public class LibretaFog
    {
        /// <summary>Lo que se escribe en la guarda («Daniel», «Valdara, 1987»).</summary>
        public string nombre, lugar;

        const float TPaso = 0.32f;
        int paginaAntes = -1, dir, frameDibujo = -10;
        float tCambio = -10f, tBanderas = -10f;
        bool borroCinta, billete;

        int altoHecho;
        GUIStyle sFecha, sCuerpo, sCuerpoIzq, sNum, sBillete, sGuarda;
        int tamBase;
        string claveDer, claveIzq; float anchoDer, altoDer, anchoIzq, altoIzq;

        static readonly Color cCafe = PapelFog.Hex(0x6E4B2A), cLapizSuave = PapelFog.Hex(0x55524A);

        void Preparar(float h)
        {
            if (sCuerpo != null && altoHecho == Screen.height) return;
            altoHecho = Screen.height;
            var mano = PapelFog.Manuscrita;
            var maq = PapelFog.Maquina;
            float k = PapelFog.Tam(Letra.Daniel);
            tamBase = Mathf.Max(14, Mathf.RoundToInt(h / 38f * k));
            sFecha = PapelFog.Estilo(mano, tamBase);
            sCuerpo = PapelFog.Estilo(mano, tamBase);
            sCuerpoIzq = PapelFog.Estilo(mano, tamBase);
            sGuarda = PapelFog.Estilo(mano, Mathf.RoundToInt(tamBase * 1.4f));
            sNum = PapelFog.Estilo(mano, Mathf.Max(11, Mathf.RoundToInt(h / 56f)));
            sBillete = PapelFog.Estilo(maq, Mathf.Max(8, Mathf.RoundToInt(h / 80f)));
            claveDer = null; claveIzq = null;
        }

        static bool Bandera(string id)
        {
            var est = TheFog.Partida.ServicioPartida.Estado;
            if (est == null) return false;
            try { return est.Cumple("bandera:" + id); } catch (System.Exception) { return false; }
        }

        /// <summary>«Cosas que no cuento» y otras hojas con título en vez de fecha: sin cifras.</summary>
        static bool EsHojaTitulada(string fecha)
        {
            if (string.IsNullOrEmpty(fecha)) return false;
            for (int i = 0; i < fecha.Length; i++) if (char.IsDigit(fecha[i])) return false;
            return true;
        }

        /// <summary>Índice de la entrada tras la cual falta la hoja arrancada (la última de la noche del 11 al 12), o -1.</summary>
        static int HojaArrancadaTras(IList<EntradaDiario> d)
        {
            int k = -1;
            for (int i = 0; i < d.Count; i++) if (d[i].fecha != null && d[i].fecha.Contains("12 de noviembre")) k = i;
            if (k < 0) for (int i = 0; i < d.Count; i++) if (d[i].fecha != null && d[i].fecha.Contains("11 de noviembre")) k = i;
            return k;
        }

        /// <summary>Pinta la libreta abierta en la entrada «pagina». pie: las teclas, debajo.</summary>
        public void Dibujar(float w, float h, IList<EntradaDiario> diario, int pagina, string pie)
        {
            Preparar(h);
            int e = PapelFog.Escala;
            int total = diario != null ? diario.Count : 0;
            int i = total > 0 ? Mathf.Clamp(pagina, 0, total - 1) : 0;

            // ¿Se acaba de abrir? Sin animación y se vuelven a leer las banderas.
            bool recienAbierta = Time.frameCount - frameDibujo > 3;
            frameDibujo = Time.frameCount;
            if (recienAbierta) { paginaAntes = i; tCambio = -10f; tBanderas = -10f; }
            if (i != paginaAntes) { dir = i > paginaAntes ? 1 : -1; tCambio = Time.unscaledTime; paginaAntes = i; }
            if (Time.unscaledTime - tBanderas > 1f)
            {
                tBanderas = Time.unscaledTime;
                borroCinta = Bandera("borro_03");
                billete = Bandera("d_marcha");
            }

            // ---- Medidas: dos hojas y la tapa alrededor, en unidades del kit.
            int wu = Mathf.RoundToInt(w / e), hu = Mathf.RoundToInt(h / e);
            int pw = Mathf.Clamp((wu - 30) / 2 - 6, 110, 176);
            int ph = Mathf.Clamp(hu - 34, 120, 206);
            int borde = 5, lomo = 4;
            int libroW = 2 * pw + lomo + 2 * borde, libroH = ph + 2 * borde;
            float x0 = Mathf.Round((w - libroW * e) * 0.5f), y0 = Mathf.Max(2 * e, Mathf.Round((h - libroH * e) * 0.5f - 8 * e));
            Rect tapa = new Rect(x0, y0, libroW * e, libroH * e);
            Rect izq = new Rect(x0 + borde * e, y0 + borde * e, pw * e, ph * e);
            Rect der = new Rect(izq.xMax + lomo * e, izq.y, pw * e, ph * e);

            Matrix4x4 antes = GUI.matrix;
            GUIUtility.RotateAroundPivot(-0.7f, tapa.center);

            // ---- Hilo interfaces 2: la libreta abierta es una lámina pintada (tapa de hule, hojas cuadriculadas que caen
            // hacia el lomo, cosido, cinta y goma). Si falta, se dibuja por piezas como antes.
            bool pintada = LaminasFog.ConMargen("libreta_abierta", tapa, 1f, 40f);
            if (!pintada)
            {
                // ---- La tapa de hule, con su sombra, y la goma colgando por la derecha.
                PapelFog.Hoja(tapa, TipoPapel.Tapa, 1987, 0f, 1f, Color.white, true, false);
                float goma = 3 * e;
                Rect rGoma = new Rect(tapa.xMax - 2 * e, tapa.y + 6 * e, goma, tapa.height + 10 * e);
                PapelFog.Caja(new Rect(rGoma.x + e, rGoma.y + e, rGoma.width, rGoma.height), new Color(0f, 0f, 0f, 0.5f));
                PapelFog.Caja(rGoma, PapelFog.Hex(0x1E1D1B));
                PapelFog.Caja(new Rect(rGoma.x, rGoma.y, e, rGoma.height), PapelFog.Hex(0x3A3834));

                // ---- Cantos de las hojas: engordan del lado ya leído.
                int leidas = total > 1 ? Mathf.RoundToInt(3f * i / (total - 1)) : 0;
                Cantos(izq, true, 1 + leidas, e);
                Cantos(der, false, 1 + (3 - leidas), e);

                // ---- Las dos hojas (la izquierda, con el lomo a su derecha: la textura volteada).
                // Cuatro pares de hojas que se turnan: variedad sin generar una textura nueva por página (no hay tirón al pasar).
                var texIzq = PapelFog.Imagen(TipoPapel.Libreta, pw, ph, 31 + (i % 4) * 2);
                var texDer = PapelFog.Imagen(TipoPapel.Libreta, pw, ph, 32 + (i % 4) * 2);
                GUI.color = Color.white;
                GUI.DrawTextureWithTexCoords(izq, texIzq, new Rect(1f, 0f, -1f, 1f));
                GUI.DrawTexture(der, texDer, ScaleMode.StretchToFill, true);
                // El lomo: sombra honda y las puntadas.
                PapelFog.Caja(new Rect(izq.xMax, izq.y, lomo * e, izq.height), PapelFog.Hex(0x2A2620));
                PapelFog.Caja(new Rect(izq.xMax + e, izq.y, (lomo - 2) * e, izq.height), PapelFog.Hex(0x1A1814));
                for (float yy = izq.y + 8 * e; yy < izq.yMax - 6 * e; yy += 14 * e)
                    PapelFog.Caja(new Rect(izq.xMax + e, yy, (lomo - 2) * e, 2 * e), PapelFog.Hex(0x8A8170, 0.8f));
            }

            // ---- Lo escrito.
            if (total > 0)
            {
                if (i == 0) Guarda(izq, e);
                else Pagina(izq, diario[i - 1], i - 1, true, e);
                Pagina(der, diario[i], i, false, e);
                if (borroCinta)
                {
                    int k = HojaArrancadaTras(diario);
                    if (k >= 0 && i == k + 1) Arrancada(der, e);
                }
            }
            else Guarda(izq, e);

            // ---- Luz del flexo por la izquierda sobre todo el libro abierto.
            if (!pintada) PapelFog.Luz(new Rect(izq.x, izq.y, der.xMax - izq.x, izq.height), 1f);   // la lámina ya trae su luz

            // ---- Pasar página: la hoja gira sobre el lomo, con un negro corto.
            float tp = (Time.unscaledTime - tCambio) / TPaso;
            if (tp >= 0f && tp < 1f) Paso(izq, der, tp, e);

            GUI.matrix = antes;

            // ---- Pie de teclas, fuera del libro.
            if (!string.IsNullOrEmpty(pie))
            {
                var sp = sNum;
                int tam0 = sp.fontSize; var f0 = sp.font;
                sp.font = PapelFog.Maquina != null ? PapelFog.Maquina : f0;
                sp.fontSize = Mathf.Max(12, Mathf.RoundToInt(h / 50f));
                PapelFog.Pie(new Rect(0, tapa.yMax + 6 * e, w, PapelFog.LadoTecla(sp)), pie, sp, PapelFog.BlancoRoto, 0.9f, TextAnchor.MiddleCenter, true);
                sp.fontSize = tam0; sp.font = f0;
            }
        }

        /// <summary>Los cantos de las hojas de debajo: rayas finas de papel en el borde de fuera.</summary>
        static void Cantos(Rect hoja, bool izquierda, int n, int e)
        {
            for (int k = n; k >= 1; k--)
            {
                float x = izquierda ? hoja.x - k * e : hoja.xMax + (k - 1) * e;
                Color c = k % 2 == 0 ? PapelFog.Hex(0xB9AC88) : PapelFog.Hex(0xCFC29C);
                PapelFog.Caja(new Rect(x, hoja.y + k * e, e, hoja.height - k * e), c);
            }
        }

        void Guarda(Rect r, int e)
        {
            float m = 16 * e;
            var c = PapelFog.Tinta(Letra.Daniel);
            float hg = Mathf.Ceil(sGuarda.lineHeight);
            float y = r.y + r.height * 0.36f;
            if (!string.IsNullOrEmpty(nombre))
            {
                PapelFog.Escribir(new Rect(r.x + m, y, r.width - 2 * m, hg), nombre, sGuarda, Letra.Daniel, c, 0.95f, TextAnchor.UpperCenter, false);
                y += hg;
                float wn = Mathf.Ceil(sGuarda.CalcSize(new GUIContent(nombre)).x);
                PapelFog.Subrayado(r.center.x - wn * 0.5f, r.center.x + wn * 0.5f, y, c, 0.8f, 77);
                y += 4 * e;
            }
            if (!string.IsNullOrEmpty(lugar))
                PapelFog.Escribir(new Rect(r.x + m, y, r.width - 2 * m, Mathf.Ceil(sCuerpo.lineHeight)), lugar, sCuerpo, Letra.Daniel, c, 0.85f, TextAnchor.UpperCenter, false);
        }

        void Pagina(Rect r, EntradaDiario en, int indice, bool izquierda, int e)
        {
            var c = PapelFog.Tinta(Letra.Daniel);
            int semilla = PapelFog.Semilla(en.fecha) ^ indice;
            float mx = 12 * e, x = r.x + mx + (izquierda ? 0 : 2 * e), ancho = r.width - 2 * mx - 2 * e;
            float y = r.y + 10 * e;
            bool titulada = EsHojaTitulada(en.fecha);
            string fecha = en.fecha ?? string.Empty;

            // Fecha (o título) a lápiz, subrayada.
            float hf = Mathf.Ceil(Alto(sFecha, fecha, ancho));
            PapelFog.Escribir(new Rect(x, y, ancho, hf), fecha, sFecha, Letra.Daniel, c, 1f, titulada ? TextAnchor.UpperCenter : TextAnchor.UpperLeft, true);
            float wf = Mathf.Min(ancho, Mathf.Ceil(sFecha.CalcSize(new GUIContent(fecha)).x));
            float xs = titulada ? r.center.x - wf * 0.5f : x;
            y += hf;
            PapelFog.Subrayado(xs, xs + wf, y, c, 0.75f, semilla);
            if (titulada) PapelFog.Subrayado(xs + 3 * e, xs + wf - 2 * e, y + 2 * e, c, 0.55f, semilla + 1);
            // Algunas páginas: una palabra tachada tras la fecha (lo que no quiso dejar escrito).
            if (!titulada && semilla % 4 == 1 && wf + 30 * e < ancho)
            {
                float ht = Mathf.Ceil(sFecha.lineHeight) * 0.6f;
                PapelFog.Tachon(new Rect(x + wf + 6 * e, y - ht - 2 * e, 22 * e, ht), c, 0.75f, semilla);
            }
            y += 6 * e;

            float alto = r.yMax - 14 * e - y;
            string cuerpo = en.texto ?? string.Empty;
            var s = izquierda ? sCuerpoIzq : sCuerpo;
            if (titulada) Renglones(new Rect(x, y, ancho, alto), cuerpo, s, c, izquierda, e);
            else
            {
                AjustarCuerpo(s, cuerpo, ancho, alto, izquierda);
                PapelFog.Escribir(new Rect(x, y, ancho, alto), cuerpo, s, Letra.Daniel, c, 0.95f, TextAnchor.UpperLeft, true);
            }

            // Número de página, abajo en la esquina de fuera.
            string num = (indice + 1).ToString();
            PapelFog.Escribir(new Rect(r.x + 6 * e, r.yMax - 10 * e, r.width - 12 * e, Mathf.Ceil(sNum.lineHeight)), num, sNum, Letra.Daniel, cLapizSuave, 0.8f,
                              izquierda ? TextAnchor.UpperLeft : TextAnchor.UpperRight, false);

            // Borrón donde apretó el lápiz (una de cada tres hojas), en un margen.
            if (semilla % 3 == 0)
            {
                var rnd = new System.Random(semilla);
                var p = new Vector2(r.x + r.width * (0.2f + (float)rnd.NextDouble() * 0.6f), r.yMax - (8 + rnd.Next(10)) * e);
                PapelFog.Mancha(p, (5 + rnd.Next(3)) * e, PapelFog.Grafito, 0.22f, semilla, false);
            }
            // La mancha de café: siempre en la misma hoja (la del lunes 9: tres noches en la torre con el guarda).
            if (fecha.Contains("9 de noviembre"))
                PapelFog.Mancha(new Vector2(r.xMax - 26 * e, r.yMax - 30 * e), 19 * e, cCafe, 0.30f, 909, true);

            // El billete del coche de línea, pegado con celo en «Cosas que no cuento».
            // Hilo interfaces 2: el billete va pegado abajo a la derecha (arriba tapaba el título de la página).
            if (titulada && billete) Billete(new Rect(r.xMax - 58 * e, r.yMax - 34 * e, 50 * e, 21 * e), e);
        }

        /// <summary>«Cosas que no cuento»: un renglón por cosa; lo que aún no sabe, una raya de lápiz en blanco.</summary>
        void Renglones(Rect r, string texto, GUIStyle s, Color c, bool izquierda, int e)
        {
            var partes = texto.Split(new[] { "\n\n" }, System.StringSplitOptions.None);
            // Tamaño: que quepan todos (los vacíos ocupan un renglón).
            string clave = texto;
            if (!(izquierda ? ReferenceEquals(claveIzq, clave) && anchoIzq == r.width && altoIzq == r.height
                            : ReferenceEquals(claveDer, clave) && anchoDer == r.width && altoDer == r.height))
            {
                int tam = tamBase;
                while (true)
                {
                    s.fontSize = tam;
                    float total = 0f;
                    foreach (var p in partes) total += (EsRaya(p) ? Mathf.Ceil(s.lineHeight) : Alto(s, p, r.width)) + 2 * e;
                    if (total <= r.height || tam <= 10) break;
                    tam--;
                }
                if (izquierda) { claveIzq = clave; anchoIzq = r.width; altoIzq = r.height; }
                else { claveDer = clave; anchoDer = r.width; altoDer = r.height; }
            }
            float y = r.y;
            int n = 0;
            foreach (var p in partes)
            {
                if (EsRaya(p))
                {
                    float hl = Mathf.Ceil(s.lineHeight);
                    PapelFog.Trazo(new Vector2(r.x + 4 * e, y + hl * 0.75f), new Vector2(r.xMax - 10 * e - (n % 3) * 6 * e, y + hl * 0.75f + (n % 2) * e * 0.5f), PapelFog.Grosor, c, 0.3f);
                    y += hl + 2 * e;
                }
                else
                {
                    float ha = Alto(s, p, r.width);
                    PapelFog.Escribir(new Rect(r.x, y, r.width, ha), p, s, Letra.Daniel, c, 0.95f, TextAnchor.UpperLeft, true);
                    y += ha + 2 * e;
                }
                n++;
            }
        }

        static bool EsRaya(string p)
        {
            if (string.IsNullOrEmpty(p)) return true;
            string t = p.Trim();
            if (t.Length == 0) return true;
            for (int i = 0; i < t.Length; i++) if (t[i] != '_' && t[i] != '-' && t[i] != '—') return false;
            return true;
        }

        void AjustarCuerpo(GUIStyle s, string texto, float ancho, float alto, bool izquierda)
        {
            if (izquierda)
            {
                if (ReferenceEquals(claveIzq, texto) && anchoIzq == ancho && altoIzq == alto) return;
                PapelFog.Ajustar(s, texto, ancho, alto, tamBase, 10);
                claveIzq = texto; anchoIzq = ancho; altoIzq = alto;
            }
            else
            {
                if (ReferenceEquals(claveDer, texto) && anchoDer == ancho && altoDer == alto) return;
                PapelFog.Ajustar(s, texto, ancho, alto, tamBase, 10);
                claveDer = texto; anchoDer = ancho; altoDer = alto;
            }
        }

        static float Alto(GUIStyle s, string t, float ancho)
        {
            if (string.IsNullOrEmpty(t)) return 0f;
            s.wordWrap = true;
            return Mathf.Ceil(s.CalcHeight(new GUIContent(t), ancho));
        }

        /// <summary>El resto de una hoja arrancada, pegado al lomo: una tira con el borde roto en dientes.</summary>
        static void Arrancada(Rect der, int e)
        {
            // Hilo interfaces 2: la tira rasgada pintada (80 × 824 px de lámina, pegada al lomo); si falta, la de píxel.
            float ka = der.height / 824f;
            if (LaminasFog.Dibujar("hoja_arrancada", new Rect(der.x - 2f * ka, der.y, 80f * ka, der.height), 1f)) return;
            var rnd = new System.Random(1111);
            Color papel = PapelFog.Hex(0xCDBE94), sombra = PapelFog.Hex(0x0A0908, 0.35f);
            for (float y = der.y + e; y < der.yMax - e; y += 2 * e)
            {
                float ancho = (4 + rnd.Next(5)) * e;
                PapelFog.Caja(new Rect(der.x + ancho, y, e, 2 * e), sombra);
                PapelFog.Caja(new Rect(der.x, y, ancho, 2 * e), papel);
                if (rnd.NextDouble() < 0.15) PapelFog.Caja(new Rect(der.x + ancho, y, e, e), PapelFog.Hex(0xE2D6B4));   // fibra suelta
            }
            PapelFog.Caja(new Rect(der.x, der.y, e, der.height), PapelFog.Hex(0x2A2620, 0.5f));
        }

        /// <summary>Billete del coche de línea (Valdara – Valladolid, 3 de septiembre de 1973), picado, con dos tiras de celo.</summary>
        void Billete(Rect r, int e)
        {
            Matrix4x4 antes = GUI.matrix;
            GUIUtility.RotateAroundPivot(5.5f, r.center);
            // Hilo interfaces 2: el cartón del billete pintado (con su filete, su orla y el picado); si falta, el de rectángulos.
            bool pintado = LaminasFog.Encajada("billete", r, 24f, 24f, 24f, 24f);
            if (!pintado)
            {
                PapelFog.SombraDe(r, 0.6f);
                PapelFog.Caja(r, PapelFog.Hex(0xCFB49E));
                PapelFog.Caja(new Rect(r.x, r.y, r.width, e), PapelFog.Hex(0xE0CDBB));
                PapelFog.Caja(new Rect(r.x + 3 * e, r.y + 3 * e, r.width - 6 * e, e), PapelFog.Hex(0x7A5B4C, 0.6f));
            }
            var c = PapelFog.Hex(0x3C2A24);
            float hb = Mathf.Ceil(sBillete.lineHeight);
            PapelFog.Escribir(new Rect(r.x + 3 * e, r.y + 5 * e, r.width - 6 * e, hb), "VALDARA - VALLADOLID", sBillete, Letra.Maquina, c, 0.9f, TextAnchor.UpperLeft, false);
            PapelFog.Escribir(new Rect(r.x + 3 * e, r.y + 5 * e + hb, r.width - 6 * e, hb), "3-IX-1973", sBillete, Letra.Maquina, c, 0.9f, TextAnchor.UpperLeft, false);
            // El picado del revisor.
            if (!pintado) PapelFog.Caja(new Rect(r.xMax - 8 * e, r.y + r.height * 0.5f - e, 3 * e, 3 * e), PapelFog.Hex(0x1A1612));
            GUI.matrix = antes;
            PapelFog.TiraCelo(new Vector2(r.x + 2 * e, r.y + 4 * e), 14 * e, 5 * e, -38f, 1f);
            PapelFog.TiraCelo(new Vector2(r.xMax - 2 * e, r.yMax - 3 * e), 14 * e, 5 * e, -30f, 1f);
        }

        /// <summary>Una hoja girando sobre el lomo: se estrecha hacia el lomo y se abre al otro lado; a mitad, un negro corto.</summary>
        void Paso(Rect izq, Rect der, float t, int e)
        {
            float lomoX = izq.xMax + 2 * e;
            bool primera = t < 0.5f;
            float k = primera ? 1f - t * 2f : (t - 0.5f) * 2f;   // 1 → 0 → 1
            // Adelante: la hoja sale de la derecha y cae a la izquierda; atrás, al revés.
            bool desdeDerecha = dir > 0 ? primera : !primera;
            Rect hoja = desdeDerecha ? new Rect(lomoX, der.y - 2 * e * (1f - k), der.width * k, der.height + 4 * e * (1f - k))
                                     : new Rect(lomoX - izq.width * k, izq.y - 2 * e * (1f - k), izq.width * k, izq.height + 4 * e * (1f - k));
            if (hoja.width >= 1f)
            {
                var tex = PapelFog.Imagen(TipoPapel.Libreta, Mathf.RoundToInt(der.width / e), Mathf.RoundToInt(der.height / e), 7);
                GUI.color = new Color(1f - 0.45f * (1f - k), 1f - 0.45f * (1f - k), 1f - 0.45f * (1f - k), 1f);
                GUI.DrawTextureWithTexCoords(hoja, tex, desdeDerecha ? new Rect(0f, 0f, 1f, 1f) : new Rect(1f, 0f, -1f, 1f));
                GUI.color = Color.white;
                PapelFog.Caja(new Rect(desdeDerecha ? hoja.xMax - e : hoja.x, hoja.y, e, hoja.height), PapelFog.Hex(0x2A2620, 0.6f));
            }
            // Negro corto (VISTAS_E_INTERFAZ.md, apartado 1: «pasar las páginas del diario: el mismo negro corto»).
            float negro = Mathf.Clamp01(1f - Mathf.Abs(t - 0.5f) * 4f) * 0.35f;
            PapelFog.Caja(new Rect(izq.x - 12 * e, izq.y - 12 * e, der.xMax - izq.x + 24 * e, izq.height + 24 * e), new Color(0f, 0f, 0f, negro));
        }
    }
}
