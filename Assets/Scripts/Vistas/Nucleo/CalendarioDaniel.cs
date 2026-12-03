using System;
using System.Collections.Generic;
using TheFog.Cabana;

namespace TheFog.Vistas
{
    // Hilo vistas: el calendario de la caja de ahorros, en la pared de la cocina (VISTAS_E_INTERFAZ.md, apartado 2.2).
    // Lo escribe Daniel: cada mañana tacha el día y, según lo que haya pasado, anota algo a lápiz en la casilla. El jugador
    // ve su propia partida escrita. Una imagen base (calendario) y la letra puesta por el juego sobre cada casilla, con los
    // datos de Resources/Vistas/calendario.json. Núcleo puro, sin UnityEngine.
    //
    // · Noviembre de 1987 empieza en domingo; la rejilla va de lunes a domingo (primerHueco = 6).
    // · Una casilla de un día ya pasado se tacha y enseña sus anotaciones. La de hoy enseña las suyas desde la tarde (lo
    //   anota al volver), sin tachar. Las de días futuros, nada, salvo lo que ya estaba escrito antes (el círculo del
    //   abuelo en el 16, la esquina).
    // · «grupo»: de las anotaciones de un mismo grupo, solo la primera que valga («Fred» / «Fred, fuera» / nada).

    [Serializable]
    public class RejillaCalendario
    {
        /// <summary>Rectángulo de las casillas sobre la imagen, de 0 a 1 (0,0 arriba a la izquierda).</summary>
        public float x = 0.1f, y = 0.3f, ancho = 0.8f, alto = 0.62f;
        public int columnas = 7, filas = 6;
        /// <summary>Casilla del día 1 (0 = lunes de la primera fila). El 1/11/1987 fue domingo: 6.</summary>
        public int primerHueco = 6;
        /// <summary>Dónde empieza el texto dentro de la casilla (bajo el número) y lo que baja cada renglón.</summary>
        public float arribaTexto = 0.36f, renglon = 0.3f;
    }

    [Serializable]
    public class AnotacionDatos
    {
        /// <summary>Día del mes. 0 = fuera de la rejilla (con x, y, ancho y alto propios).</summary>
        public int dia;
        public string texto;
        public int renglon;
        public float tam = 0.026f;
        /// <summary>0 = lápiz de Daniel; 1 = tinta del abuelo.</summary>
        public int tinta;
        public bool circulo;
        /// <summary>true = estaba escrito antes de que llegara Daniel: se ve siempre.</summary>
        public bool deAntes;
        public string grupo;
        public List<string> condiciones = new List<string>();
        public float x, y, ancho, alto;
    }

    [Serializable]
    public class TurnoCalendario
    {
        public int desde = 3, hasta = 10;
        public string texto = "Turno.";
        public float tamInicial = 0.03f, tamFinal = 0.018f;
    }

    [Serializable]
    public class DatosCalendario
    {
        public int version = 1;
        public string nota;
        public string titulo = "EL CALENDARIO";
        public string rotulo = "mirar el calendario";
        public string pie;
        public string fondo = "calendario";
        /// <summary>Día del mes que es el día 1 del motor (jueves 12).</summary>
        public int diaMesPartida1 = 12;
        /// <summary>Dónde va el punto para mirarlo, en coordenadas de la casa, y el tamaño de su caja (sin malla).</summary>
        public List<float> local = new List<float>();
        public List<float> caja = new List<float>();
        public RejillaCalendario rejilla = new RejillaCalendario();
        public TurnoCalendario turno = new TurnoCalendario();
        public List<AnotacionDatos> anotaciones = new List<AnotacionDatos>();
        public List<LineaVista> lineas = new List<LineaVista>();

        public List<string> Validar()
        {
            var e = new List<string>();
            if (rejilla == null || rejilla.columnas != 7) e.Add("calendario: la rejilla debe tener 7 columnas");
            foreach (var a in ListaVista.De(anotaciones))
            {
                if (a == null) { e.Add("calendario: anotación vacía"); continue; }
                if (a.dia < 0 || a.dia > 30) e.Add("calendario: día fuera de noviembre: " + a.dia);
                if (a.dia == 0 && (a.ancho <= 0f || a.alto <= 0f)) e.Add("calendario: anotación sin casilla y sin rectángulo: " + a.texto);
                if (string.IsNullOrEmpty(a.texto) && !a.circulo) e.Add("calendario: anotación sin texto ni círculo (día " + a.dia + ")");
            }
            if (local == null || local.Count != 3 || caja == null || caja.Count != 3) e.Add("calendario: falta el punto en la cabaña (local y caja)");
            return e;
        }
    }

    /// <summary>Algo escrito sobre el calendario, ya colocado (coordenadas de 0 a 1 sobre la imagen).</summary>
    public class TrazoCalendario
    {
        public int dia;
        public string texto;
        public float x, y, ancho, alto, tam, giro;
        public int tinta;
        public bool tachar, circulo;
    }

    public static class CalendarioDaniel
    {
        /// <summary>Lo que hay escrito hoy en el calendario. Con el mismo estado, siempre lo mismo (la letra no tiembla).</summary>
        public static List<TrazoCalendario> Escribir(DatosCalendario d, ContextoVista ctx)
        {
            var l = new List<TrazoCalendario>();
            if (d == null || ctx == null) return l;
            var rj = d.rejilla ?? new RejillaCalendario();
            int hoy = d.diaMesPartida1 + Math.Max(0, ctx.dia) - 1;     // Hilo vistas 2: día 0 = el prólogo, miércoles 11
            bool yaAnotoHoy = ctx.hora == "tarde" || ctx.hora == "noche" || ctx.hora == "madrugada";

            // 1. Los días pasados, tachados.
            for (int dia = 1; dia < hoy && dia <= 30; dia++)
            {
                var c = Casilla(rj, dia);
                l.Add(new TrazoCalendario { dia = dia, tachar = true, x = c[0], y = c[1], ancho = c[2], alto = c[3], giro = Giro(ctx, dia, 0) });
            }

            // 2. «Turno.», cada vez más corto.
            var t = d.turno;
            if (t != null && !string.IsNullOrEmpty(t.texto))
                for (int dia = t.desde; dia <= t.hasta; dia++)
                {
                    if (!Visible(dia, hoy, yaAnotoHoy, false)) continue;
                    float k = t.hasta > t.desde ? (dia - t.desde) / (float)(t.hasta - t.desde) : 0f;
                    l.Add(EnCasilla(rj, dia, 0, t.texto, t.tamInicial + (t.tamFinal - t.tamInicial) * k, 0, false, ctx));
                }

            // 3. Lo demás, por días.
            var grupos = new HashSet<string>();
            foreach (var a in ListaVista.De(d.anotaciones))
            {
                if (a == null) continue;
                if (!string.IsNullOrEmpty(a.grupo) && grupos.Contains(a.grupo)) continue;
                if (a.dia > 0 && !Visible(a.dia, hoy, yaAnotoHoy, a.deAntes)) continue;
                if (!ctx.CumpleTodas(a.condiciones)) continue;
                if (!string.IsNullOrEmpty(a.grupo)) grupos.Add(a.grupo);
                string texto = ctx.Rellenar(a.texto);
                if (a.dia == 0)
                    l.Add(new TrazoCalendario { dia = 0, texto = texto, x = a.x, y = a.y, ancho = a.ancho, alto = a.alto, tam = a.tam, tinta = a.tinta, circulo = a.circulo, giro = Giro(ctx, 0, a.renglon + 7) });
                else
                {
                    var tr = EnCasilla(rj, a.dia, a.renglon, texto, a.tam, a.tinta, a.circulo, ctx);
                    if (a.circulo && string.IsNullOrEmpty(texto))
                    {
                        // El círculo rodea la casilla entera (algo menos), no un renglón.
                        var c = Casilla(rj, a.dia);
                        tr.x = c[0] + c[2] * 0.08f; tr.y = c[1] + c[3] * 0.06f; tr.ancho = c[2] * 0.84f; tr.alto = c[3] * 0.88f;
                    }
                    l.Add(tr);
                }
            }
            return l;
        }

        static bool Visible(int dia, int hoy, bool yaAnotoHoy, bool deAntes)
        {
            return deAntes || dia < hoy || (dia == hoy && yaAnotoHoy);
        }

        /// <summary>x, y, ancho y alto de la casilla del día (de 0 a 1 sobre la imagen).</summary>
        public static float[] Casilla(RejillaCalendario rj, int dia)
        {
            int i = rj.primerHueco + dia - 1;
            int col = i % Math.Max(1, rj.columnas), fila = i / Math.Max(1, rj.columnas);
            float w = rj.ancho / Math.Max(1, rj.columnas), h = rj.alto / Math.Max(1, rj.filas);
            return new[] { rj.x + col * w, rj.y + fila * h, w, h };
        }

        static TrazoCalendario EnCasilla(RejillaCalendario rj, int dia, int renglon, string texto, float tam, int tinta, bool circulo, ContextoVista ctx)
        {
            var c = Casilla(rj, dia);
            float y = c[1] + c[3] * (rj.arribaTexto + rj.renglon * renglon);
            return new TrazoCalendario
            {
                dia = dia, texto = texto, tam = tam, tinta = tinta, circulo = circulo,
                x = c[0] + c[2] * 0.06f, y = y, ancho = c[2] * 0.88f, alto = c[3] * rj.renglon,
                giro = Giro(ctx, dia, renglon + 1),
            };
        }

        /// <summary>Un poco torcido, como se escribe en una pared de pie: de −4 a 4 grados, fijo por partida.</summary>
        static float Giro(ContextoVista ctx, int dia, int renglon)
        {
            return new AzarCabana(ctx.semilla, dia, "calendario:" + renglon).Entre(-4f, 4f);
        }
    }
}
