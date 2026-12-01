using System;
using System.Collections.Generic;
using TheFog.Partida;

namespace TheFog.Menu
{
    [Serializable]
    public class LineaCondicionada
    {
        public List<string> condiciones = new List<string>();
        public string texto = "";
    }

    [Serializable]
    public class CategoriaCierre
    {
        public string id = "";
        public string nota = "";
        public List<LineaCondicionada> lineas = new List<LineaCondicionada>();
    }

    [Serializable]
    public class LineaPosdata
    {
        public string bandera = "";
        public string texto = "";
    }

    /// <summary>Datos del cierre de la demo (Resources/Menu/cierre.json). Los textos son los del guion.</summary>
    [Serializable]
    public class DatosCierre
    {
        public int version = 1;
        public string nota = "";
        public int maxLineas = 3;
        public List<CategoriaCierre> categorias = new List<CategoriaCierre>();
        public string banderaPosdata = "posdata_escrita";
        public string banderaPosdataPerdida = "carta_rota";
        public int maxPosdata = 3;
        public List<LineaPosdata> posdata = new List<LineaPosdata>();
        public string posdataNinguna = "";
        public List<LineaCondicionada> lineaCarta = new List<LineaCondicionada>();
        public List<LineaCondicionada> varela = new List<LineaCondicionada>();
        public string continuara = "";
        public string origenEmisora = "";
        public string pieSeguir = "";
        public string pieFinal = "";
        public string creditos = "";
    }

    /// <summary>Lo que enseña el cierre de esta partida.</summary>
    public class ResultadoCierre
    {
        public readonly List<string> lineas = new List<string>();
        /// <summary>Vacía = no hay posdata (no escribió, o rompió la carta).</summary>
        public readonly List<string> posdata = new List<string>();
        public string lineaCarta = "";
        public string varela = "";
        public bool HayPosdata { get { return posdata.Count > 0; } }
    }

    /// <summary>
    /// Hilo menú: el cierre de la demo (EVENTOS.md, grupo G, `demo_cierre`; CARTAS_SOFIA.md §5). Núcleo puro:
    ///   · Tarjeta: hasta maxLineas líneas, una por categoría y en el orden del guion (quién duerme en la cabaña, qué sabe
    ///     Daniel, a quién le debe algo, qué lleva del abuelo, con quién ha tratado); de cada categoría, la primera que se
    ///     cumpla.
    ///   · Posdata: la que Daniel escribió en noche_sola_sofia («Escribirle»), congelada entonces en banderas posdata_*;
    ///     hasta maxPosdata líneas en el orden de la tabla; si escribió y no se cumplía ninguna, la de «Ninguna». Si rompió
    ///     la carta, no hay posdata. Debajo, la línea de dónde está la carta.
    ///   · Varela: la primera fila de su tabla que se cumpla; la última no tiene condiciones.
    /// </summary>
    public static class CierreDemo
    {
        public static ResultadoCierre Componer(DatosCierre d, Func<string, bool> cumple)
        {
            var r = new ResultadoCierre();
            if (d == null || cumple == null) return r;
            foreach (var cat in Lista.De(d.categorias))
            {
                if (r.lineas.Count >= Math.Max(0, d.maxLineas)) break;
                var l = Primera(cat != null ? cat.lineas : null, cumple);
                if (l != null) r.lineas.Add(l);
            }
            bool escrita = !Texto.Vacio(d.banderaPosdata) && cumple("bandera:" + d.banderaPosdata);
            bool perdida = !Texto.Vacio(d.banderaPosdataPerdida) && cumple("bandera:" + d.banderaPosdataPerdida);
            if (escrita && !perdida)
            {
                foreach (var p in Lista.De(d.posdata))
                {
                    if (r.posdata.Count >= Math.Max(1, d.maxPosdata)) break;
                    if (p != null && !Texto.Vacio(p.bandera) && !Texto.Vacio(p.texto) && cumple("bandera:" + p.bandera)) r.posdata.Add(p.texto);
                }
                if (r.posdata.Count == 0 && !Texto.Vacio(d.posdataNinguna)) r.posdata.Add(d.posdataNinguna);
                r.lineaCarta = Primera(d.lineaCarta, cumple) ?? "";
            }
            r.varela = Primera(d.varela, cumple) ?? "";
            return r;
        }

        static string Primera(List<LineaCondicionada> l, Func<string, bool> cumple)
        {
            foreach (var x in Lista.De(l))
            {
                if (x == null || Texto.Vacio(x.texto)) continue;
                bool ok = true;
                foreach (string c in Lista.De(x.condiciones)) if (!Texto.Vacio(c) && !cumple(c)) { ok = false; break; }
                if (ok) return x.texto;
            }
            return null;
        }

        /// <summary>Errores de los datos (para la prueba y la consola).</summary>
        public static List<string> Validar(DatosCierre d)
        {
            var e = new List<string>();
            if (d == null) { e.Add("faltan los datos del cierre"); return e; }
            if (Lista.Vacia(d.varela)) e.Add("Varela no tiene ninguna línea");
            else if (!Lista.Vacia(d.varela[d.varela.Count - 1].condiciones)) e.Add("la última línea de Varela debe ir sin condiciones (la fila «Ninguna»)");
            if (Texto.Vacio(d.posdataNinguna)) e.Add("falta la posdata de «Ninguna de las anteriores»");
            if (Texto.Vacio(d.continuara)) e.Add("falta «Continuará.»");
            foreach (var p in Lista.De(d.posdata)) if (p == null || Texto.Vacio(p.bandera) || Texto.Vacio(p.texto)) e.Add("posdata sin bandera o sin texto");
            return e;
        }
    }
}
