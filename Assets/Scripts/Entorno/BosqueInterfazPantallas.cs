using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Entorno
{
    /// <summary>
    /// Las pantallas modales de BosqueInterfaz: nota, diario, mapa, walkie, tele y tablet de cámaras. Solo dibujo:
    /// aquí no se lee el teclado ni se cambia el estado (salvo el ajuste del tamaño de letra del papel, que es una caché).
    /// </summary>
    public partial class BosqueInterfaz
    {
        // ---- Estado de las pantallas (lo fijan los Abrir… de BosqueInterfaz.cs)
        string notaTitulo, notaTexto;
        IList<EntradaDiario> diario;
        int diarioPagina;
        System.Action<int> alPasar;
        NotaMapa mapaNotas;
        bool mapaHayObjetivo;
        Vector3 mapaObjetivo;
        CanalWalkie[] canales;
        int canal;
        System.Action<int> alSintonizar;
        Texture imagen;
        // Tablet de cámaras
        string[] tabNombres;
        int tabCamara, tabPestana, tabNuevos;
        IList<AvisoTablet> tabAvisos;
        string tabEstado;
        bool tabEstadoAlerta, tabEstadoBarra;
        float tabEstadoEntra, tabEstadoSale, tabVibra = -10f;
        Material matCamara;
        bool matCamaraBuscado;

        string papelClave;   // texto para el que ya se ajustó el tamaño de letra del cuerpo
        float papelAncho, papelAlto;
        string lecturaClave; // lo mismo para la columna de lectura de la nota
        float lecturaAncho, lecturaAlto;

        static readonly Color cFiloClaro = Hex(0x7B6B52), cFiloOscuro = Hex(0x080808);
        // Tablet de cámaras: carcasa, canto con luz, canto en sombra, goma de las cantoneras, cristal, filetes y texto.
        static readonly Color cTabCarcasa = Hex(0x2A2620), cTabCanto = Hex(0x4D463A), cTabHondo = Hex(0x100F0D), cTabGoma = Hex(0x1B1916),
                              cTabPantalla = Hex(0x0A0C0C), cTabLinea = Hex(0x5E5647), cTabTexto = Hex(0xD9CFB8);
        const string Barra = "/";

        // ------------------------------------------------------------ Papel (nota y diario)

        /// <summary>Papel de 230e × 200e y mapa de 210e × 223e: centrados en horizontal y subidos, para dejar sitio al subtítulo compacto.</summary>
        Rect RectSubido(float w, float h, int ancho, int alto)
        {
            float y0 = Mathf.Max(2 * e, (h - alto * e) * 0.5f - 12 * e);
            return R((w - ancho * e) * 0.5f, y0, ancho * e, alto * e);
        }

        void Hoja(Rect r)
        {
            if (!Pieza("UI/papel", r, 1f)) Respaldo(r, cPapel, 1f);
        }

        /// <summary>Baja la letra del cuerpo de 1 en 1 hasta que el texto quepa en el rectángulo (mínimo 11).</summary>
        void AjustaPapel(string texto, float ancho, float alto)
        {
            if (ReferenceEquals(papelClave, texto) && papelAncho == ancho && papelAlto == alto) return;
            int tam = tamPapel;
            sPapelCuerpo.fontSize = tam;
            while (tam > 11 && Alto(sPapelCuerpo, texto, ancho) > alto)
            {
                tam--;
                sPapelCuerpo.fontSize = tam;
            }
            papelClave = texto; papelAncho = ancho; papelAlto = alto;
        }

        /// <summary>
        /// Filete «divider» del kit a lo ancho de r (alto 5e). La pieza tiene un rombo en el centro, así que no se estira:
        /// se pintan sus dos puntas, el centro tal cual y dos tramos lisos entre medias.
        /// </summary>
        void Divisor(Rect r)
        {
            var t = UiFog.Textura("UI/fog/divider");
            float c = 8 * e;
            if (t == null || r.width < 3 * c)
            {
                Caja(new Rect(r.x, r.y + 2 * e, r.width, e), cFiloClaro);
                return;
            }
            float medio = Mathf.Round(r.x + (r.width - c) * 0.5f);
            GUI.color = Color.white;
            GUI.DrawTextureWithTexCoords(new Rect(r.x, r.y, c, 5 * e), t, new Rect(0f, 0f, 1f / 3f, 1f));
            GUI.DrawTextureWithTexCoords(new Rect(medio, r.y, c, 5 * e), t, new Rect(1f / 3f, 0f, 1f / 3f, 1f));
            GUI.DrawTextureWithTexCoords(new Rect(r.xMax - c, r.y, c, 5 * e), t, new Rect(2f / 3f, 0f, 1f / 3f, 1f));
            float a0 = r.x + c, a1 = medio, b0 = medio + c, b1 = r.xMax - c;
            Caja(new Rect(a0, r.y + 2 * e, a1 - a0, e), cFiloClaro);
            Caja(new Rect(a0, r.y + 3 * e, a1 - a0, e), cFiloOscuro);
            Caja(new Rect(b0, r.y + 2 * e, b1 - b0, e), cFiloClaro);
            Caja(new Rect(b0, r.y + 3 * e, b1 - b0, e), cFiloOscuro);
        }

        void PieDePantalla(float w, float y, string texto)
        {
            // Hilo interfaz: cada [X] del pie, como tecla de máquina de escribir; el resto en minúscula, sin caja.
            TheFog.Interfaz.PapelFog.Pie(R(0, y, w, TheFog.Interfaz.PapelFog.LadoTecla(sPeq)), texto, sPeq, cTexto, 0.85f, TextAnchor.UpperCenter, true);
        }

        /// <summary>
        /// Lectura de una nota (guía de interfaces, página 8): la hoja mecanografiada a la izquierda, algo ladeada, como en
        /// la mano; a la derecha, sobre niebla, el mismo texto en letra clara para leerlo sin esfuerzo. Esc (o E) cierra.
        /// </summary>
        void DibujaNota(float w, float h)
        {
            Caja(new Rect(0, 0, w, h), cVelo);
            DibujaBruma(w, h, 0.55f);

            // ---- La hoja, a la izquierda
            Rect p = RectSubido(w, h, 230, 200);
            p.x = Mathf.Max(2 * e, Mathf.Round(w * 0.255f - p.width * 0.5f));
            // Hilo interfaz: papel hueso generado (fibras, cantos, sombra tramada y luz del flexo), mecanografiado.
            Matrix4x4 antes = TheFog.Interfaz.PapelFog.Hoja(p, TheFog.Interfaz.TipoPapel.Hueso, TheFog.Interfaz.PapelFog.Semilla(notaTitulo), -1.6f, 1f, Color.white);
            float x = p.x + 16 * e, ancho = 198 * e;
            float y = p.y + 16 * e;
            string titulo = string.IsNullOrEmpty(notaTitulo) ? null : notaTitulo.ToUpperInvariant();
            if (titulo != null)
            {
                float ht = Alto(sPapel, titulo, ancho);
                Texto(R(x, y, ancho, ht), titulo, sPapel, cTinta, 1f, TextAnchor.UpperLeft, true, false);
                y += ht + 2 * e;
                Caja(R(x, y + 2 * e, ancho, Mathf.Max(1f, e * 0.5f)), new Color(cTinta.r, cTinta.g, cTinta.b, 0.4f));   // Hilo interfaz: raya a máquina
                y += 8 * e;
            }
            float alto = p.yMax - 16 * e - y;
            string cuerpo = notaTexto ?? string.Empty;
            AjustaPapel(cuerpo, ancho, alto);
            Texto(R(x, y, ancho, alto), cuerpo, sPapelCuerpo, cTinta, 1f, TextAnchor.UpperLeft, true, false);
            GUI.matrix = antes;

            // ---- El texto, a la derecha, sobre la niebla
            float lx = Mathf.Round(Mathf.Max(p.xMax + 10 * e, w * 0.54f)), lw = Mathf.Round(w - 12 * e - lx);
            if (lw > 60 * e)
            {
                float ly = Mathf.Round(h * 0.16f), lfin = h - 20 * e;
                if (titulo != null)
                {
                    float ht = Alto(sMisTitulo, titulo, lw);
                    Texto(R(lx, ly, lw, ht), titulo, sMisTitulo, cAmbar, 1f, TextAnchor.UpperLeft, true, true);
                    ly += ht + 3 * e;
                    Caja(new Rect(lx, ly, lw, Mathf.Max(1f, Mathf.Round(e * 0.5f))), new Color(cFilete.r, cFilete.g, cFilete.b, 0.6f));
                    ly += 5 * e;
                }
                // La letra baja de uno en uno hasta que el texto quepa (mínimo 12).
                if (!ReferenceEquals(lecturaClave, cuerpo) || lecturaAncho != lw || lecturaAlto != lfin - ly)
                {
                    int tam = Mathf.Max(16, Mathf.RoundToInt(h / 34f));
                    sLectura.fontSize = tam;
                    while (tam > 12 && Alto(sLectura, cuerpo, lw) > lfin - ly) { tam--; sLectura.fontSize = tam; }
                    lecturaClave = cuerpo; lecturaAncho = lw; lecturaAlto = lfin - ly;
                }
                Texto(R(lx, ly, lw, lfin - ly), cuerpo, sLectura, cTexto, 1f, TextAnchor.UpperLeft, true, true);
            }
            PieDePantalla(w, h - 12 * e, BosqueGuion.NotaPie);
        }

        // Hilo interfaz: el diario es una libreta de hule negro abierta (Assets/Scripts/Interfaz/LibretaFog.cs).
        TheFog.Interfaz.LibretaFog libreta;
        bool libretaFallo;

        void DibujaDiario(float w, float h)
        {
            Caja(new Rect(0, 0, w, h), cVelo);
            // Hilo interfaz: la libreta; lo de abajo queda de respaldo por si fallara algo al dibujarla.
            try
            {
                if (libreta == null)
                {
                    libreta = new TheFog.Interfaz.LibretaFog();
                    var partes = BosqueGuion.DiarioSubtitulo.Split(new[] { " · " }, System.StringSplitOptions.None);
                    libreta.nombre = partes[0];
                    libreta.lugar = partes.Length > 1 ? partes[1] : null;
                }
                libreta.Dibujar(w, h, diario, diarioPagina, BosqueGuion.DiarioPie);
                return;
            }
            catch (System.Exception ex)
            {
                if (!libretaFallo) { libretaFallo = true; Debug.LogWarning("[Interfaz] La libreta no se pudo dibujar: " + ex); }
                GUI.matrix = Matrix4x4.identity;
            }
            Rect p = RectSubido(w, h, 230, 200);
            Hoja(p);
            float x = p.x + 16 * e, ancho = 198 * e;
            float hr = Renglon(sPapel);
            // Cabecera: título a la izquierda y, en el mismo renglón, el subtítulo pequeño a la derecha.
            Texto(R(x, p.y + 13 * e, ancho, hr), BosqueGuion.DiarioTitulo, sPapel, cTinta, 1f, TextAnchor.LowerLeft, false, false);
            Texto(R(x, p.y + 13 * e, ancho, hr), BosqueGuion.DiarioSubtitulo, sMapa, cTinta, 0.75f, TextAnchor.LowerRight, false, false);

            int total = diario != null ? diario.Count : 0;
            if (total > 0)
            {
                int i = Mathf.Clamp(diarioPagina, 0, total - 1);
                EntradaDiario en = diario[i];
                Texto(R(x, p.y + 22 * e, ancho, hr), en.fecha, sPapel, cLapiz, 1f, TextAnchor.LowerLeft, false, false);
                Divisor(R(x, p.y + 32 * e, ancho, 5 * e));
                string cuerpo = en.texto ?? string.Empty;
                AjustaPapel(cuerpo, ancho, 136 * e);
                Texto(R(x, p.y + 40 * e, ancho, 136 * e), cuerpo, sPapelCuerpo, cTinta, 1f, TextAnchor.UpperLeft, true, false);
                Texto(R(p.x, p.y + 179 * e, p.width, 8 * e), (i + 1) + Barra + total, sMapa, cTinta, 0.8f, TextAnchor.MiddleCenter, false, false);
            }
            else Divisor(R(x, p.y + 32 * e, ancho, 5 * e));
            PieDePantalla(w, p.yMax + e, BosqueGuion.DiarioPie);
        }

        // ------------------------------------------------------------ Mapa

        void Rotulo(Rect mapa, float u, float v, string texto, Color color)
        {
            Texto(R(mapa.x + (5 + u) * e, mapa.y + (18 + v) * e, 120 * e, Renglon(sMapa)), texto, sMapa, color, 1f, TextAnchor.UpperLeft, false, false);
        }

        Vector2 EnMapa(Rect mapa, Vector3 mundo)
        {
            float u = Mathf.Clamp(mundo.x + 125f, 3f, 197f);   // fuera de la ventana: sujeto al borde
            float v = Mathf.Clamp(100f - mundo.z, 3f, 197f);
            return new Vector2(Mathf.Round(mapa.x + (5 + u) * e), Mathf.Round(mapa.y + (18 + v) * e));
        }

        // ---- Hilo interfaces 2: el mapa es una hoja a lápiz pintada de una pieza (tools/laminas/mapa_monte.py).
        GUIStyle sMapaMano;
        bool mapaLaminaFallo;

        /// <summary>
        /// El mapa del monte: una hoja doblada, dibujada a lápiz (guía de interfaces, página 4), sobre la mesa. Los rótulos
        /// fijos van ya dibujados en la lámina; encima, a lápiz rojo y con la letra de Daniel, lo que él va apuntando
        /// (como en Silent Hill 2), el círculo del sitio al que hay que ir y la flecha de dónde está. Devuelve false si
        /// falta la lámina o sus datos: entonces se dibuja el mapa de píxel de antes.
        /// </summary>
        bool DibujaMapaLamina(float w, float h, float ahora)
        {
            var hoja = TheFog.Interfaz.LaminasFog.Textura("mapa_monte");
            var d = TheFog.Interfaz.LaminasFog.Datos<TheFog.Interfaz.DatosMapaLamina>("mapa_monte_datos");
            if (hoja == null || d == null || d.pxPorMetro <= 0f) return false;

            Caja(new Rect(0, 0, w, h), cVelo);
            DibujaBruma(w, h, 0.45f);

            // La hoja entera cabe siempre: escala de lámina, reducida si la pantalla es más estrecha o baja de lo normal.
            float sitioAlto = h - 36 * e;                        // abajo queda el sitio del subtítulo del walkie
            float k = Mathf.Min(TheFog.Interfaz.LaminasFog.Escala, Mathf.Min(sitioAlto / hoja.height, (w - 8 * e) / hoja.width));
            float mw = hoja.width * k, mh = hoja.height * k;
            Rect m = new Rect(Mathf.Round((w - mw) * 0.5f), Mathf.Round(Mathf.Max(2 * e, (sitioAlto - mh) * 0.5f + 2 * e)), Mathf.Round(mw), Mathf.Round(mh));

            Matrix4x4 antes = GUI.matrix;
            GUIUtility.RotateAroundPivot(-0.8f, m.center);      // dejada sobre la mesa, no cuadrada con la pantalla
            GUI.color = Color.white;
            GUI.DrawTexture(m, hoja, ScaleMode.StretchToFill, true);

            if (sMapaMano == null) sMapaMano = Estilo(TheFog.Interfaz.PapelFog.Manuscrita, 12);
            sMapaMano.font = TheFog.Interfaz.PapelFog.Manuscrita;
            sMapaMano.fontSize = Mathf.Max(11, Mathf.RoundToInt(d.letra * k));
            Color rojo = new Color(0.56f, 0.13f, 0.10f, 0.92f);

            // Anotaciones a lápiz de Daniel.
            NotaLamina(m, k, d, "sin_luz", NotaMapa.SinLuz, BosqueGuion.MapaNotaSinLuz, rojo);
            NotaLamina(m, k, d, "luces", NotaMapa.LucesFuncionan, BosqueGuion.MapaNotaLuces, rojo);
            NotaLamina(m, k, d, "valdara", NotaMapa.ValdaraSinLuz, BosqueGuion.MapaNotaValdara, rojo);
            NotaLamina(m, k, d, "explosion", NotaMapa.Explosion, BosqueGuion.MapaNotaExplosion, rojo);
            NotaLamina(m, k, d, "camino", NotaMapa.CaminoCerrado, BosqueGuion.MapaNotaCamino, rojo);
            NotaLamina(m, k, d, "atajo", NotaMapa.Atajo, BosqueGuion.MapaNotaAtajo, rojo);

            // Objetivo de la misión: un círculo a lápiz rojo que respira (no un parpadeo de aparato: es papel).
            if (mapaHayObjetivo)
            {
                Vector2 c = EnLamina(m, k, d, mapaObjetivo);
                float pulso = 0.62f + 0.38f * Mathf.Sin(ahora * 3.2f);
                float lado = 96f * k * (1f + 0.04f * pulso);
                Rect ro = new Rect(c.x - lado * 0.5f, c.y - lado * 0.5f, lado, lado);
                if (!TheFog.Interfaz.LaminasFog.Dibujar("mapa_marca_objetivo", ro, 0.55f + 0.45f * pulso))
                    Caja(R(c.x - 2 * e, c.y - 2 * e, 4 * e, 4 * e), cRojo);
            }

            // Jugador: la flecha a lápiz, girada según el rumbo (0 = +z = arriba), y «yo» al lado.
            if (jugador != null)
            {
                Vector2 c = EnLamina(m, k, d, jugador.position);
                float lado = 64f * k;
                Matrix4x4 sinGiro = GUI.matrix;
                GUIUtility.RotateAroundPivot(jugador.eulerAngles.y, c);
                if (!TheFog.Interfaz.LaminasFog.Dibujar("mapa_marca_yo", new Rect(c.x - lado * 0.5f, c.y - lado * 0.5f, lado, lado), 1f))
                {
                    GUI.color = Color.white;
                    GUI.DrawTexture(new Rect(c.x - 3.5f * e, c.y - 3.5f * e, 7 * e, 7 * e), Flecha(), ScaleMode.StretchToFill, true);
                }
                GUI.matrix = sinGiro;
                float hr = Renglon(sMapaMano);
                // El «yo» se pone del lado donde hay hoja: a la derecha, salvo pegado al canto derecho.
                bool aLaIzquierda = c.x > m.xMax - 90f * k;
                Rect ry = aLaIzquierda ? new Rect(c.x - lado * 0.45f - 80 * e, c.y - hr * 0.5f, 80 * e, hr) : new Rect(c.x + lado * 0.45f, c.y - hr * 0.5f, 80 * e, hr);
                Texto(ry, BosqueGuion.MapaYo, sMapaMano, rojo, 1f, aLaIzquierda ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, false, false);
            }
            GUI.matrix = antes;

            // El pie, en la esquina de abajo a la derecha: en el centro lo pisaba el subtítulo cuando alguien habla por el walkie.
            TheFog.Interfaz.PapelFog.Pie(R(0, h - 12 * e, w - 8 * e, TheFog.Interfaz.PapelFog.LadoTecla(sPeq)), BosqueGuion.MapaPie, sPeq, cTexto, 0.85f, TextAnchor.UpperRight, true);
            return true;
        }

        /// <summary>Metros del mundo → píxel de pantalla sobre la lámina. Lo que cae fuera del dibujo se sujeta al borde.</summary>
        static Vector2 EnLamina(Rect m, float k, TheFog.Interfaz.DatosMapaLamina d, Vector3 mundo)
        {
            float x = Mathf.Clamp(mundo.x, d.x0 + 3f, d.x1 - 3f), z = Mathf.Clamp(mundo.z, d.z0 + 3f, d.z1 - 3f);
            return new Vector2(m.x + (d.origenX + (x - d.x0) * d.pxPorMetro) * k, m.y + (d.origenY + (d.z1 - z) * d.pxPorMetro) * k);
        }

        void NotaLamina(Rect m, float k, TheFog.Interfaz.DatosMapaLamina d, string id, NotaMapa bandera, string texto, Color color)
        {
            if ((mapaNotas & bandera) == 0) return;
            var n = d.Nota(id);
            if (n == null) return;
            float x = m.x + n.x * k, y = m.y + n.y * k;
            float hr = Renglon(sMapaMano);
            bool partida = n.ancho > 1f;
            float ancho = partida ? n.ancho * k : 150 * e;
            float alto = partida ? Alto(sMapaMano, texto, ancho) : hr;
            Rect r = n.ancla == 0 ? new Rect(x, y - alto * 0.5f, ancho, alto)
                   : n.ancla == 2 ? new Rect(x - ancho, y - alto * 0.5f, ancho, alto)
                   : new Rect(x - ancho * 0.5f, y - alto * 0.5f, ancho, alto);
            TextAnchor ancla = n.ancla == 0 ? TextAnchor.MiddleLeft : n.ancla == 2 ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter;
            Matrix4x4 antes = GUI.matrix;
            if (Mathf.Abs(n.giro) > 0.1f) GUIUtility.RotateAroundPivot(-n.giro, new Vector2(x, y));
            Texto(r, texto, sMapaMano, color, 1f, ancla, partida, false);
            GUI.matrix = antes;
        }

        void DibujaMapa(float w, float h, float ahora)
        {
            // Hilo interfaces 2: la hoja a lápiz; el mapa de píxel de abajo queda de respaldo si falta la lámina o falla algo.
            if (!mapaLaminaFallo)
            {
                Matrix4x4 matriz = GUI.matrix;
                try { if (DibujaMapaLamina(w, h, ahora)) return; }
                catch (System.Exception ex)
                {
                    mapaLaminaFallo = true;
                    GUI.matrix = matriz; GUI.color = Color.white;
                    Debug.LogWarning("[Interfaz] El mapa a lápiz no se pudo dibujar: " + ex);
                }
            }
            Caja(new Rect(0, 0, w, h), cVelo);
            Rect m = RectSubido(w, h, 210, 223);
            if (!Pieza("UI/mapa", m, 1f))
            {
                Respaldo(m, cRespaldo, 1f);
                Caja(R(m.x + 5 * e, m.y + 18 * e, 200 * e, 200 * e), cPapel);   // hoja lisa: los rótulos y las marcas siguen sirviendo
            }
            Texto(R(m.x + 8 * e, m.y + 3 * e, 194 * e, 12 * e), BosqueGuion.MapaTitulo, sBarra, cResaltado, 1f, TextAnchor.MiddleLeft, false, true);
            Texto(R(m.x + 8 * e, m.y + 3 * e, 194 * e, 12 * e), BosqueGuion.MapaPuesto, sPeq, cApagado, 1f, TextAnchor.MiddleRight, false, true);

            // Posiciones en px del plano (esquina superior izquierda del texto). Comprobadas en la maqueta: la torre, las peñas,
            // el cruce y dos notas se han movido respecto a la tabla del diseño porque pisaban las peñas, el tendido o el sendero.
            // Si se cambian, cambiar también los huecos sin arbolado (CALVAS) de tools/genera_mapa.py.
            Rotulo(m, 142, 112, BosqueGuion.MapaCasa, cTinta);
            // Hilo sendero, 9/12/2026: la torre se ha acercado; torre, cruce, sendero, peñas y las dos notas de la luz se han
            // movido con ella (mismas posiciones en CALVAS de tools/genera_mapa.py).
            // Mismo día, después: la línea del Collado (muerta) pasa por debajo de la torre en el plano. El rótulo de la
            // torre sube a su izquierda, las peñas encima, y las dos notas de la luz bajan una sobre otra.
            Rotulo(m, 4, 92, BosqueGuion.MapaTorre, cTinta);
            Rotulo(m, 4, 116, BosqueGuion.MapaLinea, cTinta);
            Rotulo(m, 4, 123, BosqueGuion.MapaLineaEstado, cTinta);
            Rotulo(m, 114, 81, BosqueGuion.MapaCruce, cTinta);
            Rotulo(m, 42, 72, BosqueGuion.MapaSendero, cTinta);
            Rotulo(m, 150, 24, BosqueGuion.MapaCarbonera, cTinta);
            Rotulo(m, 22, 82, BosqueGuion.MapaPenas, cTinta);
            Rotulo(m, 132, 190, BosqueGuion.MapaValdara, cTinta);
            Rotulo(m, 128, 5, BosqueGuion.MapaPista, cTinta);
            Rotulo(m, 150, 11, BosqueGuion.MapaCortada, cRojo);

            // Anotaciones a lápiz de Daniel.
            if ((mapaNotas & NotaMapa.SinLuz) != 0) Rotulo(m, 60, 128, BosqueGuion.MapaNotaSinLuz, cLapiz);
            if ((mapaNotas & NotaMapa.LucesFuncionan) != 0) Rotulo(m, 60, 135, BosqueGuion.MapaNotaLuces, cLapiz);
            if ((mapaNotas & NotaMapa.ValdaraSinLuz) != 0)
                Texto(R(m.x + (5 + 139) * e, m.y + (18 + 171) * e, 56 * e, 16 * e), BosqueGuion.MapaNotaValdara, sMapa, cLapiz, 1f, TextAnchor.UpperLeft, true, false);
            if ((mapaNotas & NotaMapa.Explosion) != 0) Rotulo(m, 140, 17, BosqueGuion.MapaNotaExplosion, cLapiz);
            if ((mapaNotas & NotaMapa.CaminoCerrado) != 0) Rotulo(m, 62, 150, BosqueGuion.MapaNotaCamino, cLapiz);
            if ((mapaNotas & NotaMapa.Atajo) != 0) Rotulo(m, 8, 182, BosqueGuion.MapaNotaAtajo, cLapiz);

            // Objetivo de la misión: marca que parpadea a 2 Hz.
            if (mapaHayObjetivo && Mathf.Repeat(ahora * 2f, 1f) < 0.5f)
            {
                Vector2 c = EnMapa(m, mapaObjetivo);
                Rect ro = R(c.x - 2.5f * e, c.y - 2.5f * e, 5 * e, 5 * e);
                if (!Pieza("UI/fog/mark_item", ro, 1f)) Caja(ro, cRojo);
            }

            // Jugador: triángulo que apunta según el rumbo (0 = +z = arriba).
            if (jugador != null)
            {
                Vector2 c = EnMapa(m, jugador.position);
                Matrix4x4 antes = GUI.matrix;
                GUIUtility.RotateAroundPivot(jugador.eulerAngles.y, c);
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(c.x - 3.5f * e, c.y - 3.5f * e, 7 * e, 7 * e), Flecha(), ScaleMode.StretchToFill, true);
                GUI.matrix = antes;
                float hr = Renglon(sMapa);
                Texto(R(c.x + 5 * e, c.y - hr * 0.5f, 40 * e, hr), BosqueGuion.MapaYo, sMapa, cLapiz, 1f, TextAnchor.MiddleLeft, false, false);
            }

            PieDePantalla(w, m.yMax + e, BosqueGuion.MapaPie);
        }

        /// <summary>Triángulo de 7×7 creado por código, apuntando hacia arriba: rojo con borde negro.</summary>
        Texture2D Flecha()
        {
            if (flecha != null) return flecha;
            var px = new Color32[49];
            Color32 rojo = cRojo, negro32 = new Color32(8, 8, 8, 255), nada = new Color32(0, 0, 0, 0);
            for (int j = 0; j < 7; j++)             // j = fila desde arriba
            {
                int k = (j + 1) / 2;                // semianchura: 0,1,1,2,2,3,3
                for (int i = 0; i < 7; i++)
                {
                    Color32 c = nada;
                    if (i >= 3 - k && i <= 3 + k) c = (i == 3 - k || i == 3 + k || j == 6) ? negro32 : rojo;
                    px[(6 - j) * 7 + i] = c;        // las texturas van de abajo arriba
                }
            }
            flecha = UiFog.Nueva(7, 7, px, TextureWrapMode.Clamp);
            return flecha;
        }

        // ------------------------------------------------------------ Walkie

        /// <summary>El aparato, abajo a la derecha (margen 8e), dejando debajo el renglón de su pie de teclas.</summary>
        Rect RectWalkie(float w, float h)
        {
            return R(w - 8 * e - 160 * e, h - 8 * e - Renglon(sPeq) - e - 100 * e, 160 * e, 100 * e);
        }

        void DibujaWalkie(float w, float h, float ahora)
        {
            Rect r = RectWalkie(w, h);
            // Hilo interfaces 2: el aparato pintado (la caja son 640 × 400 px de la lámina; por arriba sobran la antena y los mandos).
            bool pintado = TheFog.Interfaz.LaminasFog.Encajada("walkie_cuerpo", r, 48f, 218f, 48f, 48f);
            if (!pintado && !Pieza("UI/walkie", r, 1f))
            {
                Respaldo(r, cRespaldo, 1f);
                Caja(R(r.x + 8 * e, r.y + 24 * e, 144 * e, 52 * e), Color.black);
            }
            Texto(R(r.x + 8 * e, r.y + 3 * e, 144 * e, 12 * e), BosqueGuion.WalkieTitulo, sBarra, cResaltado, 1f, TextAnchor.MiddleLeft, false, true);
            Texto(R(r.x + 8 * e, r.y + 3 * e, 144 * e, 12 * e), BosqueGuion.WalkieAparato, sPeq, cApagado, 1f, TextAnchor.MiddleRight, false, true);

            int n = canales != null ? canales.Length : 0;
            if (n > 0)
            {
                CanalWalkie c = canales[Mathf.Clamp(canal, 0, n - 1)];
                float x = r.x + 11 * e, y = r.y + 27 * e, ancho = 138 * e;
                float hr = Renglon(sVtP);
                Texto(R(x, y, ancho, hr), c.nombre, sVtP, cFosforo, 1f, TextAnchor.UpperLeft, false, false);
                if (c.alerta) Texto(R(x, y + hr, ancho, hr), c.estado, sVtP, cRojo, Mathf.Repeat(ahora * 2f, 1f) < 0.5f ? 1f : 0.25f, TextAnchor.UpperLeft, false, false);
                else Texto(R(x, y + hr, ancho, hr), c.estado, sVtP, cFosforo, 0.7f, TextAnchor.UpperLeft, false, false);
                Texto(R(x, y + 2 * hr, ancho, 2 * hr), c.texto, sVtP, cFosforo, 1f, TextAnchor.UpperLeft, true, false);

                // Selector de canal: un cuadradito por canal (sin texto), encendido el sintonizado.
                float lado = 3 * e, hueco = 3 * e;
                float x0 = r.x + r.width * 0.5f - (n * lado + (n - 1) * hueco) * 0.5f;
                for (int i = 0; i < n; i++)
                {
                    Color cp = i == canal ? cFosforo : new Color(cFosforo.r * 0.35f, cFosforo.g * 0.35f, cFosforo.b * 0.35f, 0.5f);
                    Rect rp = R(x0 + i * (lado + hueco), r.y + 84 * e, lado, lado);
                    // Un piloto redondo por canal; encendido, el sintonizado.
                    float lp = 9 * e;
                    if (!pintado || !TheFog.Interfaz.LaminasFog.Dibujar("piloto", new Rect(rp.center.x - lp * 0.5f, rp.center.y - lp * 0.5f, lp, lp), cp))
                        Caja(rp, i == canal ? cFosforo : new Color(cFosforo.r, cFosforo.g, cFosforo.b, 0.2f));
                }
            }
            Texto(R(r.x, r.yMax + e, r.width, Renglon(sPeq)), BosqueGuion.WalkiePie, sPeq, cTexto, 0.85f, TextAnchor.UpperCenter, false, true);
        }

        // ------------------------------------------------------------ Tele

        /// <summary>Líneas de barrido con una sola textura de 1×4 repetida, y la banda clara que baja.</summary>
        void Barrido(Rect r, float h, float ahora)
        {
            if (barrido == null)
            {
                var px = new Color32[4];
                px[0] = new Color32(0, 0, 0, 71);   // 0,28 de alfa
                barrido = UiFog.Nueva(1, 4, px, TextureWrapMode.Repeat);
            }
            float texel = Mathf.Max(1, e / 2);
            GUI.color = Color.white;
            GUI.DrawTextureWithTexCoords(r, barrido, new Rect(0f, 0f, 1f, r.height / (4f * texel)));
            float y = Mathf.Repeat(ahora * 0.23f, 1f);
            float alto = Mathf.Min(h * 0.03f, r.height * (1f - y));
            Caja(new Rect(r.x, r.y + r.height * y, r.width, alto), new Color(1f, 1f, 1f, 0.045f));
        }

        void Nieve(Rect r, float alfa)
        {
            if (ruido == null)
            {
                var rnd = new System.Random(4);
                var px = new Color32[64 * 48];
                for (int i = 0; i < px.Length; i++)
                {
                    byte g = (byte)rnd.Next(20, 236);
                    px[i] = new Color32(g, g, g, 255);
                }
                ruido = UiFog.Nueva(64, 48, px, TextureWrapMode.Repeat);
            }
            GUI.color = new Color(1f, 1f, 1f, alfa);
            GUI.DrawTextureWithTexCoords(r, ruido, new Rect(ruidoU, ruidoV, 4f, 4f));
            GUI.color = Color.white;
        }

        void DibujaTele(float w, float h, float ahora)
        {
            Caja(new Rect(0, 0, w, h), Color.black);
            Rect r = R(w * 0.06f, h * 0.06f, w * 0.88f, h * 0.88f);
            if (imagen != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(r, imagen, ScaleMode.ScaleToFit, false);
            }
            else if (teleCabecera == null) Nieve(r, 0.8f);
            else
            {
                Nieve(r, 0.25f);
                float hg = Renglon(sVtG), hp = Renglon(sVtP);
                Texto(R(r.x, r.y + r.height * 0.10f, r.width, hg), teleCabecera, sVtG, cFosforo, 1f, TextAnchor.UpperCenter, false, true);
                Texto(R(r.x, r.y + r.height * 0.10f + hg + 2 * e, r.width, hg), teleSubcabecera, sVtG, cFosforo, 0.8f, TextAnchor.UpperCenter, false, true);
                if (!string.IsNullOrEmpty(telePie))
                {
                    // Rótulo de la noticia: franja a 0,62h, por encima de donde caen los subtítulos.
                    Rect f = R(r.x, h * 0.62f, r.width, hp + 4 * e);
                    Caja(f, new Color(0f, 0f, 0f, 0.6f));
                    Caja(new Rect(f.x, f.y, f.width, e), new Color(cFosforo.r, cFosforo.g, cFosforo.b, 0.55f));
                    Texto(R(f.x + 10 * e, f.y + e, f.width - 20 * e, f.height - e), telePie, sVtP, cFosforo, 1f, TextAnchor.MiddleLeft, false, false);
                }
            }
            Barrido(r, h, ahora);
            float ht = Renglon(sPeq);
            Texto(R(w * 0.3f, h - 2 * e - ht, w * 0.7f - 6 * e, ht), BosqueGuion.TelePieTeclas, sPeq, cApagado, 1f, TextAnchor.LowerRight, false, true);
        }

        // ------------------------------------------------------------ Tablet de cámaras

        /// <summary>
        /// La pantalla de la tablet (lo de dentro del marco): 286e × 158e, centrada y algo baja, como la sostiene Daniel en
        /// la guía de interfaces. Alrededor va el marco (9e) y, debajo, el renglón de teclas.
        /// </summary>
        Rect RectTablet(float w, float h)
        {
            float aw = 286 * e, ah = 158 * e;
            float y = Mathf.Min((h - ah) * 0.5f + 5 * e, h - ah - 15 * e - Renglon(sPeq));
            return R((w - aw) * 0.5f, Mathf.Max(11 * e, y), aw, ah);
        }

        /// <summary>
        /// La imagen de las cámaras pasa por un sombreador que la aclara y le quita color (Resources/Shaders/TabletCamara):
        /// de madrugada y con niebla, tal cual sale casi negra. Si el sombreador falta, se pinta sin tocar.
        /// </summary>
        Material MaterialCamara()
        {
            if (!matCamaraBuscado)
            {
                matCamaraBuscado = true;
                var sh = Resources.Load<Shader>("Shaders/TabletCamara");
                if (sh != null && sh.isSupported) matCamara = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            }
            return matCamara;
        }

        /// <summary>Rectángulo hueco: cuatro filetes del grosor dado.</summary>
        void Hueco(Rect r, float grosor, Color c)
        {
            Caja(new Rect(r.x, r.y, r.width, grosor), c);
            Caja(new Rect(r.x, r.yMax - grosor, r.width, grosor), c);
            Caja(new Rect(r.x, r.y + grosor, grosor, r.height - 2 * grosor), c);
            Caja(new Rect(r.xMax - grosor, r.y + grosor, grosor, r.height - 2 * grosor), c);
        }

        /// <summary>
        /// La tablet de cámaras de la guía de interfaces: el mundo se sigue viendo alrededor (algo oscurecido), pestañas
        /// Cámaras y Avisos, pilas, lista de cámaras, imagen limpia, botón de reportar y la hora de la partida.
        /// El marco es un dibujo en 2D (primera versión; el modelo en las manos de Daniel está pedido).
        /// </summary>
        void DibujaTablet(float w, float h, float ahora)
        {
            Caja(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.36f));

            Rect quieta = RectTablet(w, h), s = quieta;
            // Vibración al llegar un aviso: medio segundo, amortiguada.
            float tv = Time.unscaledTime - tabVibra;
            if (tv >= 0f && tv < 0.5f)
            {
                float k = (1f - tv / 0.5f) * 2f * e;
                s.x += Mathf.Round(Mathf.Sin(tv * 95f) * k);
                s.y += Mathf.Round(Mathf.Cos(tv * 71f) * k * 0.5f);
            }
            float fino = Mathf.Max(1f, Mathf.Round(e * 0.5f));
            MarcoTablet(s);

            // Cabecera: pestañas a la izquierda, pilas a la derecha y un filete debajo.
            float y0 = s.y + 4 * e, hCab = 12 * e;
            float x = Pestana(s.x + 10 * e, y0, hCab, BosqueGuion.TabletCamaras, tabPestana == 0, 0, ahora);
            Pestana(x + 12 * e, y0, hCab, BosqueGuion.TabletAvisos, tabPestana == 1, tabPestana == 1 ? 0 : tabletSinVer, ahora);
            Bateria(s.xMax - 10 * e, y0, hCab, fino);
            Caja(new Rect(s.x + 6 * e, s.y + 18 * e, s.width - 12 * e, fino), cTabLinea);

            if (tabPestana == 0) TabletCamaras(s, fino, ahora);
            else TabletAvisosLista(s, fino);
            // Hilo interfaces 2: el cristal por encima de todo lo que muestra (sombra del marco, reflejo, huellas, polvo).
            TheFog.Interfaz.LaminasFog.Dibujar("tablet_cristal", s, 1f);

            // Teclas, bajo la tablet; y encima, la indicación del momento (el tutorial de la guía).
            Texto(R(quieta.x - 9 * e, quieta.yMax + 13 * e, quieta.width + 18 * e, Renglon(sPeq)),
                  tabPestana == 0 ? BosqueGuion.TabletPie : BosqueGuion.TabletPieAvisos, sPeq, cTexto, 0.85f, TextAnchor.UpperCenter, false, true);
            if (!string.IsNullOrEmpty(tabletGuia))
            {
                float tw = Ancho(sHud, tabletGuia), th = Renglon(sHud);
                Rect g = R(w * 0.5f - tw * 0.5f - 6 * e, Mathf.Max(2 * e, quieta.y - 14 * e - th - 6 * e), tw + 12 * e, th + 6 * e);
                Marco("UI/fog/tooltip", 4, 4, 4, 4, g, 1f);
                Texto(g, tabletGuia, sHud, cResaltado, 1f, TextAnchor.MiddleCenter, false, true);
            }
        }

        /// <summary>El cuerpo de la tablet: carcasa con cantos, cantoneras de goma con su tornillo, agarres y el cristal.</summary>
        void MarcoTablet(Rect s)
        {
            // Hilo interfaces 2: el monitor es una lámina pintada (carcasa rozada, cantoneras de goma, tornillos, chapa);
            // sobran 118 px de imagen a los lados y 94 arriba y abajo de la pantalla. Si falta, el marco de rectángulos.
            if (TheFog.Interfaz.LaminasFog.Encajada("tablet_cuerpo", s, 118f, 94f, 118f, 94f)) return;
            float b = 9 * e;
            Rect c = new Rect(s.x - b, s.y - b, s.width + 2 * b, s.height + 2 * b);
            Caja(new Rect(c.x + 3 * e, c.y + 4 * e, c.width, c.height), new Color(0f, 0f, 0f, 0.45f));   // sombra
            Caja(c, cTabCarcasa);
            Caja(new Rect(c.x, c.y, c.width, e), cTabCanto);                    // cantos de arriba y de la izquierda, con luz
            Caja(new Rect(c.x, c.y, e, c.height), cTabCanto);
            Caja(new Rect(c.x, c.yMax - e, c.width, e), cTabHondo);             // cantos de abajo y de la derecha, en sombra
            Caja(new Rect(c.xMax - e, c.y, e, c.height), cTabHondo);
            // Cantoneras: tapan la esquina del marco y sobresalen 2e.
            float g = b + 2 * e;
            for (int i = 0; i < 4; i++)
            {
                bool der = (i & 1) != 0, aba = (i & 2) != 0;
                Rect r = new Rect(der ? s.xMax : c.x - 2 * e, aba ? s.yMax : c.y - 2 * e, g, g);
                Caja(r, cTabGoma);
                Caja(new Rect(r.x, r.y, r.width, e), new Color(cTabCanto.r, cTabCanto.g, cTabCanto.b, 0.6f));
                Caja(new Rect(r.x + (g - 2 * e) * 0.5f, r.y + (g - 2 * e) * 0.5f, 2 * e, 2 * e), cTabLinea);   // tornillo
            }
            // Agarres: tres costillas a media altura en cada lado.
            for (int j = 0; j < 3; j++)
            {
                float y = Mathf.Round(c.center.y - 9 * e + j * 7 * e);
                Caja(new Rect(c.x + 3 * e, y, 3 * e, 4 * e), cTabHondo);
                Caja(new Rect(c.xMax - 6 * e, y, 3 * e, 4 * e), cTabHondo);
            }
            // El cristal, hundido un píxel.
            Caja(new Rect(s.x - e, s.y - e, s.width + 2 * e, s.height + 2 * e), cTabHondo);
            Caja(s, cTabPantalla);
        }

        /// <summary>Una pestaña de la cabecera. La elegida va subrayada (no se distingue solo por el color). Devuelve dónde acaba.</summary>
        float Pestana(float x, float y, float alto, string texto, bool elegida, int sinVer, float ahora)
        {
            string t = sinVer > 0 ? texto + " (" + sinVer + ")" : texto;
            float tw = Ancho(sVtP, t);
            bool late = Mathf.Repeat(ahora * 2f, 1f) < 0.5f;
            Color c = elegida || sinVer > 0 ? cAmbar : cApagado;
            Texto(R(x, y, tw, alto), t, sVtP, c, sinVer > 0 && !late ? 0.55f : 1f, TextAnchor.MiddleLeft, false, false);
            if (elegida) Caja(R(x, y + alto, tw, e), cAmbar);
            return x + tw;
        }

        /// <summary>«PILAS 68%» con su dibujo, acabando en xDer. Por debajo del 20 %, en rojo.</summary>
        void Bateria(float xDer, float y, float alto, float fino)
        {
            float nivel = Mathf.Clamp01(tabletPilas);
            string t = BosqueGuion.TabletPilas + " " + Mathf.RoundToInt(nivel * 100f) + "%";
            float tw = Ancho(sVtP, t);
            bool baja = nivel < 0.2f;
            Color c = baja ? cRojo : cAmbar;
            Texto(R(xDer - tw, y, tw, alto), t, sVtP, baja ? cRojo : cTabTexto, 1f, TextAnchor.MiddleLeft, false, false);
            float bw = 14 * e, bh = 7 * e;
            float bx = Mathf.Round(xDer - tw - 6 * e - bw), by = Mathf.Round(y + (alto - bh) * 0.5f);
            Hueco(new Rect(bx, by, bw, bh), fino, c);
            Caja(new Rect(bx + bw, by + 2 * e, Mathf.Max(1f, Mathf.Round(1.5f * e)), 3 * e), c);      // el borne
            Caja(new Rect(bx + 2 * fino, by + 2 * fino, Mathf.Round((bw - 4 * fino) * nivel), bh - 4 * fino), c);
        }

        void TabletCamaras(Rect s, float fino, float ahora)
        {
            float hp = Renglon(sVtP);
            // ---- Lista de cámaras, a la izquierda. La elegida: marco ámbar, fondo y un triángulo que la señala.
            float lx = s.x + 10 * e, ly = s.y + 24 * e, lw = 68 * e, lh = 14 * e, hueco = 4 * e;
            int n = tabNombres != null ? tabNombres.Length : 0;
            for (int i = 0; i < n; i++)
            {
                Rect r = R(lx, ly + i * (lh + hueco), lw, lh);
                bool sel = i == tabCamara;
                Hueco(r, fino, sel ? cAmbar : cTabLinea);
                if (sel)
                {
                    Caja(new Rect(r.x + fino, r.y + fino, r.width - 2 * fino, r.height - 2 * fino), new Color(cAmbar.r, cAmbar.g, cAmbar.b, 0.10f));
                    for (int j = 0; j < 3; j++)       // triángulo de 3e × 5e, apuntando a la casilla
                        Caja(R(r.x - 5 * e + j * e, r.y + r.height * 0.5f - (5 - 2 * j) * e * 0.5f, e, (5 - 2 * j) * e), cAmbar);
                }
                Texto(r, tabNombres[i], sVtP, sel ? cAmbar : cTabTexto, sel ? 1f : 0.8f, TextAnchor.MiddleCenter, false, false);
            }

            // ---- La imagen, limpia: sin tinte ni rayas. 196e × 110e (la textura de la cámara es de 392 × 220).
            Rect im = R(s.x + 84 * e, s.y + 24 * e, 196 * e, 110 * e);
            Caja(new Rect(im.x - fino, im.y - fino, im.width + 2 * fino, im.height + 2 * fino), cTabLinea);
            Caja(im, Color.black);
            if (imagen != null && tabletSenal)
            {
                var m = MaterialCamara();
                if (m != null) Graphics.DrawTexture(im, imagen, m);
                else { GUI.color = Color.white; GUI.DrawTexture(im, imagen, ScaleMode.StretchToFill, false); }
                // «EN DIRECTO», con su piloto, en la esquina de la imagen.
                float tw = Ancho(sVtP, BosqueGuion.TabletDirecto);
                Rect et = R(im.x + 3 * e, im.y + 3 * e, tw + 11 * e, hp + 2 * e);
                Caja(et, new Color(0f, 0f, 0f, 0.55f));
                if (Mathf.Repeat(ahora, 1.6f) < 1.1f) Caja(R(et.x + 3 * e, et.y + (et.height - 3 * e) * 0.5f, 3 * e, 3 * e), cRojo);
                Texto(R(et.x + 8 * e, et.y, tw, et.height), BosqueGuion.TabletDirecto, sVtP, cTabTexto, 1f, TextAnchor.MiddleLeft, false, false);
            }
            else
            {
                Nieve(im, 0.22f);
                Texto(im, BosqueGuion.TabletSinSenal, sVtG, cTabTexto, 0.9f, TextAnchor.MiddleCenter, false, true);
            }

            // ---- Abajo: el botón de reportar y, tras un filete, la hora de la partida.
            float by = s.y + 138 * e, bh = 14 * e, hw = 30 * e;
            Caja(new Rect(im.xMax - hw - 4 * e, by + 2 * e, fino, bh - 4 * e), cTabLinea);
            if (!string.IsNullOrEmpty(hora)) Texto(R(im.xMax - hw, by, hw, bh), hora, sVtP, cTabTexto, 1f, TextAnchor.MiddleRight, false, false);
            Rect bt = R(im.x + 19 * e, by, 120 * e, bh);
            bool hayEstado = tabEstado != null && ahora < tabEstadoSale;
            if (hayEstado && tabEstadoBarra)
            {
                // Anotando: la barra se llena.
                float k = Mathf.Clamp01((ahora - tabEstadoEntra) / Mathf.Max(0.05f, tabEstadoSale - tabEstadoEntra));
                Hueco(bt, fino, cAmbar);
                Caja(new Rect(bt.x + fino, bt.y + fino, Mathf.Round((bt.width - 2 * fino) * k), bt.height - 2 * fino), new Color(cAmbar.r, cAmbar.g, cAmbar.b, 0.35f));
                Texto(bt, tabEstado, sVtP, cAmbar, 1f, TextAnchor.MiddleCenter, false, false);
            }
            else if (hayEstado)
            {
                Color c = tabEstadoAlerta ? cRojo : cAmbar;
                Hueco(bt, fino, c);
                Texto(bt, tabEstado, sVtP, c, 1f, TextAnchor.MiddleCenter, false, false);
            }
            else if (tabletResalta && tabletSenal)
            {
                // El paso del tutorial: el botón, encendido y latiendo.
                float late = 0.22f + 0.10f * Mathf.Sin(ahora * 4f);
                Caja(bt, new Color(cAmbar.r, cAmbar.g, cAmbar.b, late));
                Hueco(bt, fino, cAmbar);
                Texto(bt, BosqueGuion.TabletReportar, sVtP, cResaltado, 1f, TextAnchor.MiddleCenter, false, false);
            }
            else
            {
                Hueco(bt, fino, new Color(cTabTexto.r, cTabTexto.g, cTabTexto.b, tabletSenal ? 0.9f : 0.35f));
                Texto(bt, BosqueGuion.TabletReportar, sVtP, cTabTexto, tabletSenal ? 1f : 0.4f, TextAnchor.MiddleCenter, false, false);
            }
        }

        /// <summary>Pestaña Avisos: cada aviso con su hora, el más nuevo arriba; los recién llegados, en ámbar. Los que no caben se quedan fuera.</summary>
        void TabletAvisosLista(Rect s, float fino)
        {
            float hp = Renglon(sVtP);
            float x = s.x + 12 * e, ancho = s.width - 24 * e, y = s.y + 23 * e, fin = s.yMax - 6 * e;
            float xTexto = x + 36 * e, anchoTexto = ancho - 36 * e;
            int n = tabAvisos != null ? tabAvisos.Count : 0;
            if (n == 0)
            {
                Texto(R(x, y + 2 * e, ancho, hp), BosqueGuion.TabletSinAvisos, sVtP, cApagado, 1f, TextAnchor.UpperLeft, false, false);
                return;
            }
            for (int i = 0; i < n; i++)
            {
                AvisoTablet a = tabAvisos[i];
                float alto = Mathf.Max(hp, Alto(sVtP, a.texto, anchoTexto));
                if (y + alto + 5 * e > fin) break;
                bool nuevo = i < tabNuevos;
                Color c = nuevo ? cAmbar : cTabTexto;
                if (a.alerta) Caja(R(x - 5 * e, y + 2 * e + (hp - 3 * e) * 0.5f, 3 * e, 3 * e), cAmbar);      // marca de «hay algo que mirar»
                Texto(R(x, y + 2 * e, 34 * e, hp), a.hora, sVtP, c, nuevo ? 1f : 0.7f, TextAnchor.UpperLeft, false, false);
                Texto(R(xTexto, y + 2 * e, anchoTexto, alto), a.texto, sVtP, c, nuevo ? 1f : 0.85f, TextAnchor.UpperLeft, true, false);
                y += alto + 5 * e;
                Caja(new Rect(x, y - e, ancho, fino), new Color(cTabLinea.r, cTabLinea.g, cTabLinea.b, 0.7f));
            }
        }
    }
}
