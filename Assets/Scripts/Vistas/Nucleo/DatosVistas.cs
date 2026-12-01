using System;
using System.Collections.Generic;

namespace TheFog.Vistas
{
    // Hilo vistas: piezas comunes de los datos (Resources/Vistas/*.json). Núcleo puro, sin UnityEngine: se lee igual con
    // JsonUtility en Unity y con System.Text.Json en las pruebas de tools/vistas.

    /// <summary>Un número entre min y max (si max no es mayor que min, vale min).</summary>
    [Serializable]
    public class RangoVista
    {
        public float min, max;

        public bool Vacio { get { return min == 0f && max == 0f; } }

        public float Valor(TheFog.Cabana.AzarCabana azar)
        {
            float r = azar != null ? azar.Entre(min, max) : min;
            return max > min ? r : min;
        }

        public float ValorO(TheFog.Cabana.AzarCabana azar, float siVacio)
        {
            if (Vacio) { if (azar != null) azar.Decimal01(); return siVacio; }
            return Valor(azar);
        }
    }

    /// <summary>
    /// Contexto de una vista o de una transición: lo que el juego sabe en ese momento. «cumple» contesta las condiciones
    /// del motor (gramática de IEstadoPartida y la de caminos: bandera, medida, recurso, dia, niebla, fase, vecino, rasgo…)
    /// y las claves de escena que pone quien llama (corriente, infectado_suelto…). Sin «cumple», ninguna condición vale.
    /// </summary>
    public class ContextoVista
    {
        public int semilla;
        public int dia = 1;
        /// <summary>manana, dia, tarde, noche o madrugada (la fase del motor).</summary>
        public string hora = "manana";
        public int niebla;
        public int animo;
        public Func<string, bool> cumple;
        /// <summary>Claves sueltas de quien llama («cede», «primera»…); se preguntan como «contexto:cede».</summary>
        public readonly HashSet<string> claves = new HashSet<string>();
        /// <summary>Valores numéricos para los textos: «{gasolina}» → recursos["gasolina"].</summary>
        public readonly Dictionary<string, int> numeros = new Dictionary<string, int>();

        /// <summary>
        /// Las condiciones de las vistas: las del motor (se pasan a «cumple») y las de la escena, con el prefijo «contexto:»
        /// que ya usan los diálogos (el simulador no las mira): «contexto:cede», «contexto:corriente»,
        /// «contexto:hora:noche|madrugada» (alguna de esas horas). Con «!» delante, al revés.
        /// </summary>
        public bool Cumple(string condicion)
        {
            if (string.IsNullOrEmpty(condicion)) return true;
            string c = condicion.Trim();
            bool negar = c.StartsWith("!contexto:", StringComparison.Ordinal);
            if (negar) c = c.Substring(1);
            if (c.StartsWith("contexto:", StringComparison.Ordinal))
            {
                string k = c.Substring(9);
                bool si;
                if (k.StartsWith("hora:", StringComparison.Ordinal))
                {
                    si = false;
                    foreach (string h in k.Substring(5).Split('|')) if (h.Trim() == hora) { si = true; break; }
                }
                else si = claves.Contains(k);
                return si != negar;
            }
            return cumple != null && cumple(c);
        }

        public bool CumpleTodas(IList<string> condiciones)
        {
            if (condiciones == null) return true;
            foreach (string c in condiciones) if (!Cumple(c)) return false;
            return true;
        }

        /// <summary>«>=2», «<-1», «==0», «!=3».</summary>
        public static bool Comparar(int valor, string resto)
        {
            string op = resto.Length >= 2 && (resto[1] == '=') ? resto.Substring(0, 2) : resto.Substring(0, 1);
            int n;
            if (!int.TryParse(resto.Substring(op.Length).Trim(), out n)) return false;
            switch (op)
            {
                case ">=": return valor >= n;
                case "<=": return valor <= n;
                case "==": case "=": return valor == n;
                case "!=": return valor != n;
                case ">": return valor > n;
                case "<": return valor < n;
            }
            return false;
        }

        /// <summary>Sustituye «{clave}» por su número (o por la hora / el día / la niebla).</summary>
        public string Rellenar(string texto)
        {
            if (string.IsNullOrEmpty(texto) || texto.IndexOf('{') < 0) return texto;
            string t = texto.Replace("{hora}", hora).Replace("{dia}", dia.ToString()).Replace("{niebla}", niebla.ToString())
                            .Replace("{niebla4}", Math.Max(0, Math.Min(4, niebla)).ToString());
            foreach (var kv in numeros) t = t.Replace("{" + kv.Key + "}", kv.Value.ToString());
            return t;
        }
    }

    public static class ListaVista
    {
        public static List<T> De<T>(List<T> l) { return l ?? new List<T>(); }
        public static bool Vacia<T>(List<T> l) { return l == null || l.Count == 0; }
    }
}
