using System;
using System.Collections.Generic;
using System.Text;
using TheFog.Partida;

namespace TheFog.Cabana
{
    // Hilo cabaña: datos de Resources/Cabana/escritorio.json. El escritorio de la cabaña con las cartas de Sofía
    // (CARTAS_SOFIA.md, rama claude/guion) y las cosas de Daniel repartidas por la casa (PASADO_DANIEL.md). Núcleo puro
    // (sin UnityEngine): lo compilan Unity y la prueba de tools/cabana. Lo enseña EscritorioCabana.cs.
    //
    // El juego nunca explica el pasado: cada cosa enseña su pieza (una hoja, una frase de Daniel) y pone su bandera.

    /// <summary>Una opción de un objeto del escritorio. accion: «leer:&lt;carta&gt;», «cosa:&lt;clave&gt;», «cinta» o vacío.</summary>
    [Serializable]
    public class OpcionEscritorio
    {
        public string texto;
        public List<string> condiciones = new List<string>();
        public List<string> efectos = new List<string>();
        public string accion;
    }

    /// <summary>Una carta escrita a mano. texto con «~~así~~» para lo tachado. efectos: al leerla (cada vez).</summary>
    [Serializable]
    public class CartaEscrita
    {
        public string id;
        public string imagen;
        public string fecha;
        public string texto;
        public List<string> efectos = new List<string>();
    }

    /// <summary>
    /// Un objeto de la cabaña. Se usa de una de tres maneras, por este orden:
    ///   · «lee» (y «leeSi», si lo hay, se cumple): se lee esa carta;
    ///   · «opciones»: se enseña (imagen + cuerpo) con sus opciones;
    ///   · si no: la hoja (hojaTitulo/hojaTexto), si la hay, y luego lo que dice Daniel (pensamiento). Pone sus efectos.
    /// «siguiente»: cuando se cumple «siguienteSi», este punto pasa a ser ese otro objeto (la tapa del despertador).
    /// </summary>
    [Serializable]
    public class CosaEscritorio
    {
        public string clave;
        public string rotulo;               // clave de texto
        public List<float> local = new List<float>();
        public List<float> caja = new List<float>();
        public bool fondo, apoyar, sinPunto;
        public string requiere;             // objeto de la escena que tiene que existir (si no, no se pone)
        public string titulo, imagen, cuerpo;
        public string lee, leeSi, ocultoSi;
        public List<OpcionEscritorio> opciones = new List<OpcionEscritorio>();
        public string pensamiento, hojaTitulo, hojaTexto;
        public List<string> efectos = new List<string>();
        public string siguiente, siguienteSi;
        public string nota;
    }

    [Serializable]
    public class LineaDiarioEscritorio
    {
        public List<string> condiciones = new List<string>();
        public string bandera;
        public string texto;
    }

    [Serializable]
    public class RenglonCosas
    {
        public string bandera;
        public string texto;
    }

    /// <summary>Un trozo de texto con o sin tachar.</summary>
    public struct TrozoEscrito
    {
        public string texto;
        public bool tachado;
        public TrozoEscrito(string texto, bool tachado) { this.texto = texto; this.tachado = tachado; }
    }

    [Serializable]
    public class DatosEscritorio
    {
        public int version = 1;
        public string nota;
        public List<CartaEscrita> cartas = new List<CartaEscrita>();
        public List<CosaEscritorio> cosas = new List<CosaEscritorio>();
        public List<LineaDiarioEscritorio> diario = new List<LineaDiarioEscritorio>();
        public string cosasTitulo;
        public string cosasVacio;
        public List<RenglonCosas> cosasRenglones = new List<RenglonCosas>();
        public string cintaClip, cintaTexto;
        public float cintaSegundos;
        public List<TextoClave> textos = new List<TextoClave>();

        Dictionary<string, string> indice;

        public const string CondCorriente = "@corriente";

        public string T(string clave)
        {
            if (indice == null)
            {
                indice = new Dictionary<string, string>();
                foreach (var t in Lista.De(textos)) if (t != null && !Texto.Vacio(t.clave)) indice[t.clave] = Texto.De(t.texto);
            }
            if (Texto.Vacio(clave)) return "";
            string s;
            return indice.TryGetValue(clave, out s) ? s : clave;     // sin clave: el propio texto (opciones escritas tal cual)
        }

        public CartaEscrita Carta(string id)
        {
            foreach (var c in Lista.De(cartas)) if (c != null && c.id == id) return c;
            return null;
        }

        public CosaEscritorio Cosa(string clave)
        {
            foreach (var c in Lista.De(cosas)) if (c != null && c.clave == clave) return c;
            return null;
        }

        /// <summary>Parte un texto en trozos tachados (entre «~~») y sin tachar.</summary>
        public static List<TrozoEscrito> Trozos(string texto)
        {
            var l = new List<TrozoEscrito>();
            if (string.IsNullOrEmpty(texto)) return l;
            bool tachado = false;
            int i = 0;
            while (i <= texto.Length)
            {
                int j = texto.IndexOf("~~", i, StringComparison.Ordinal);
                string trozo = j < 0 ? texto.Substring(i) : texto.Substring(i, j - i);
                if (trozo.Length > 0) l.Add(new TrozoEscrito(trozo, tachado));
                if (j < 0) break;
                tachado = !tachado;
                i = j + 2;
            }
            return l;
        }

        /// <summary>El texto sin las marcas de tachado.</summary>
        public static string Plano(string texto) { return string.IsNullOrEmpty(texto) ? "" : texto.Replace("~~", ""); }

        /// <summary>La hoja «Cosas que no cuento»: diez renglones; cada uno, en blanco hasta que se sabe su hecho.</summary>
        public string HojaCosas(Func<string, bool> bandera)
        {
            var sb = new StringBuilder();
            foreach (var r in Lista.De(cosasRenglones))
            {
                if (r == null) continue;
                if (sb.Length > 0) sb.Append("\n\n");
                sb.Append(bandera != null && bandera(r.bandera) ? r.texto : cosasVacio);
            }
            return sb.ToString();
        }

        /// <summary>Problemas de los datos (vacío = bien). entiende* dicen si el motor o el puente leen una condición o un efecto.</summary>
        public List<string> Validar(Func<string, bool> entiendeCondicion, Func<string, bool> entiendeEfecto)
        {
            var l = new List<string>();
            var vistas = new HashSet<string>();
            foreach (var c in Lista.De(cartas))
            {
                if (c == null || Texto.Vacio(c.id)) { l.Add("carta sin id"); continue; }
                if (!vistas.Add(c.id)) l.Add("carta repetida: " + c.id);
                if (Texto.Vacio(c.texto)) l.Add(c.id + ": sin texto");
                if (Trozos(c.texto).Count > 0 && c.texto.Split(new[] { "~~" }, StringSplitOptions.None).Length % 2 == 0) l.Add(c.id + ": un tachado sin cerrar");
                foreach (string e in Lista.De(c.efectos)) if (entiendeEfecto != null && !entiendeEfecto(e)) l.Add(c.id + ": efecto que no se entiende: " + e);
            }
            var claves = new HashSet<string>();
            foreach (var o in Lista.De(cosas))
            {
                if (o == null || Texto.Vacio(o.clave)) { l.Add("objeto sin clave"); continue; }
                if (!claves.Add(o.clave)) l.Add("objeto repetido: " + o.clave);
                if (!o.sinPunto && (o.local == null || o.local.Count != 3 || o.caja == null || o.caja.Count != 3)) l.Add(o.clave + ": le falta «local» o «caja» (tres números)");
                if (!Texto.Vacio(o.lee) && Carta(o.lee) == null) l.Add(o.clave + ": lee una carta que no existe: " + o.lee);
                if (!Texto.Vacio(o.siguiente) && Cosa(o.siguiente) == null) l.Add(o.clave + ": sigue con un objeto que no existe: " + o.siguiente);
                bool hace = !Texto.Vacio(o.lee) || !Lista.Vacia(o.opciones) || !Texto.Vacio(o.pensamiento) || !Texto.Vacio(o.hojaTexto);
                if (!hace) l.Add(o.clave + ": no hace nada");
                foreach (string c in new[] { o.leeSi, o.ocultoSi, o.siguienteSi })
                    if (!Texto.Vacio(c) && c != CondCorriente && entiendeCondicion != null && !entiendeCondicion(c)) l.Add(o.clave + ": condición que no se entiende: " + c);
                foreach (string e in Lista.De(o.efectos)) if (entiendeEfecto != null && !entiendeEfecto(e)) l.Add(o.clave + ": efecto que no se entiende: " + e);
                foreach (var op in Lista.De(o.opciones))
                {
                    if (op == null || Texto.Vacio(op.texto)) { l.Add(o.clave + ": opción sin texto"); continue; }
                    foreach (string c in Lista.De(op.condiciones))
                        if (c != CondCorriente && entiendeCondicion != null && !entiendeCondicion(c)) l.Add(o.clave + ": condición que no se entiende: " + c);
                    foreach (string e in Lista.De(op.efectos)) if (entiendeEfecto != null && !entiendeEfecto(e)) l.Add(o.clave + ": efecto que no se entiende: " + e);
                    string a = op.accion ?? "";
                    if (a.StartsWith("leer:") && Carta(a.Substring(5)) == null) l.Add(o.clave + ": lee una carta que no existe: " + a);
                    else if (a.StartsWith("cosa:") && Cosa(a.Substring(5)) == null) l.Add(o.clave + ": abre un objeto que no existe: " + a);
                    else if (a.Length > 0 && a != "cinta" && !a.StartsWith("leer:") && !a.StartsWith("cosa:")) l.Add(o.clave + ": acción desconocida: " + a);
                }
            }
            var hechos = new HashSet<string>();
            foreach (var r in Lista.De(cosasRenglones)) if (r != null) hechos.Add(r.bandera);
            if (hechos.Count != 10) l.Add("«Cosas que no cuento» debe tener diez renglones, uno por hecho (tiene " + hechos.Count + ")");
            foreach (var o in Lista.De(cosas))
                foreach (string e in Lista.De(o.efectos))
                    if (e.StartsWith("bandera:d_") && !hechos.Contains(e.Substring(8))) l.Add(o.clave + ": " + e + " no tiene renglón en «Cosas que no cuento»");
            return l;
        }
    }
}
