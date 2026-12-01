using System;
using System.Collections.Generic;
using System.Globalization;
using TheFog.Partida;

namespace TheFog.Cabana
{
    /// <summary>
    /// Hilo cabaña: puente con la gramática nueva del guion maestro (GUION_MAESTRO.md, apartado 10), que añade al motor el
    /// hilo «caminos»:  cuenta:&lt;id&gt;+N · cuenta:&lt;id&gt;&gt;=N · pieza:&lt;id&gt; · si(&lt;condición&gt;):&lt;efecto&gt; · rasgo:&lt;id&gt;==&lt;valor&gt;.
    ///
    /// Todo pasa primero por el motor (Gramatica.LeerCondicion / LeerEfecto). Solo si el motor aún no entiende la cadena se
    /// usa el respaldo de aquí, que hace lo que dice el guion con lo que el motor ya tiene:
    ///   · cuenta: se guarda como una bandera «cta_&lt;id&gt;_&lt;n&gt;» (así entra en el guardado);
    ///   · pieza:&lt;id&gt;: bandera «sabe_&lt;id&gt;» y medida:verdad+1 la primera vez;
    ///   · rasgo: se saca de la semilla entre los valores de cabana.json (rasgosRespaldo);
    ///   · si(c):e: se mira c con este mismo puente y se aplica e.
    /// El día que el motor las entienda, este respaldo deja de usarse solo. Núcleo puro, sin UnityEngine.
    /// </summary>
    public static class PuenteGramatica
    {
        const string PrefijoCuenta = "cta_";
        const int TopeCuenta = 60;

        // ------------------------------------------------------------ ¿Quién entiende qué?

        public static bool MotorEntiendeCondicion(string c)
        {
            Gramatica.Condicion x; string error;
            return Gramatica.LeerCondicion(c, out x, out error);
        }

        public static bool MotorEntiendeEfecto(string e)
        {
            Gramatica.Efecto x; string error;
            return Gramatica.LeerEfecto(e, out x, out error);
        }

        public static bool PuenteEntiendeCondicion(string c)
        {
            string id, op, valor; int n;
            return LeerCuenta(c, out id, out op, out n) || LeerRasgo(c, out id, out op, out valor) || LeerPieza(Limpia(c).TrimStart('!'), out id);
        }

        public static bool PuenteEntiendeEfecto(string e)
        {
            string id, cond, resto; char signo; int n;
            if (LeerSi(e, out cond, out resto))
                return (MotorEntiendeCondicion(cond) || PuenteEntiendeCondicion(cond)) && (MotorEntiendeEfecto(resto) || PuenteEntiendeEfecto(resto));
            return LeerEfectoCuenta(e, out id, out signo, out n) || LeerPieza(Limpia(e), out id);
        }

        // ------------------------------------------------------------ Condiciones

        public static bool Cumple(EstadoPartida e, string condicion, DatosCabana d)
        {
            if (e == null) return true;
            string s = Limpia(condicion);
            if (s.Length == 0) return true;
            if (MotorEntiendeCondicion(s)) return e.Cumple(s);

            string id, op, valor; int n;
            if (LeerCuenta(s, out id, out op, out n)) return Gramatica.Compara(Cuenta(e, id), op, n);
            if (LeerRasgo(s, out id, out op, out valor))
            {
                bool igual = Rasgo(e, id, d) == valor;
                return op == "==" ? igual : !igual;
            }
            bool neg = s[0] == '!';
            if (LeerPieza(neg ? s.Substring(1) : s, out id)) return e.Bandera("sabe_" + id) != neg;
            return false;
        }

        public static bool CumpleTodas(EstadoPartida e, IList<string> l, DatosCabana d)
        {
            if (l == null) return true;
            for (int i = 0; i < l.Count; i++) if (!Cumple(e, l[i], d)) return false;
            return true;
        }

        // ------------------------------------------------------------ Efectos

        public static void Aplicar(EstadoPartida e, string efecto, DatosCabana d)
        {
            if (e == null) return;
            string s = Limpia(efecto);
            if (s.Length == 0) return;
            if (MotorEntiendeEfecto(s)) { e.Aplicar(s); return; }

            string id, cond, resto; char signo; int n;
            if (LeerSi(s, out cond, out resto)) { if (Cumple(e, cond, d)) Aplicar(e, resto, d); return; }
            if (LeerEfectoCuenta(s, out id, out signo, out n))
            {
                int v = Cuenta(e, id);
                PonerCuenta(e, id, signo == '+' ? v + n : signo == '-' ? v - n : n);
                return;
            }
            if (LeerPieza(s, out id))
            {
                if (e.Bandera("sabe_" + id)) return;
                e.Aplicar("bandera:sabe_" + id);
                e.Aplicar("medida:verdad+1");
                return;
            }
            EstadoPartida.Avisa("[Cabaña] efecto que aún no entiende ni el motor ni el puente: " + efecto);
        }

        public static void AplicarTodos(EstadoPartida e, IList<string> l, DatosCabana d)
        {
            if (l == null) return;
            for (int i = 0; i < l.Count; i++) Aplicar(e, l[i], d);
        }

        // ------------------------------------------------------------ Contadores

        /// <summary>Valor de un contador. Si el motor ya los lleva, se le pregunta a él (cuenta:id&gt;=k); si no, la bandera de respaldo.</summary>
        public static int Cuenta(EstadoPartida e, string id)
        {
            if (e == null || Texto.Vacio(id)) return 0;
            if (MotorEntiendeCondicion("cuenta:" + id + ">=1"))
            {
                int k = 0;
                while (k < TopeCuenta && e.Cumple("cuenta:" + id + ">=" + (k + 1))) k++;
                return k;
            }
            string prefijo = PrefijoCuenta + id + "_";
            foreach (string b in e.banderas)
            {
                if (!b.StartsWith(prefijo, StringComparison.Ordinal)) continue;
                int n;
                if (int.TryParse(b.Substring(prefijo.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return n;
            }
            return 0;
        }

        /// <summary>Fija un contador. Con el motor nuevo usa su efecto; si no, la bandera de respaldo.</summary>
        public static void PonerCuenta(EstadoPartida e, string id, int valor)
        {
            if (e == null || Texto.Vacio(id)) return;
            valor = Math.Max(0, Math.Min(TopeCuenta, valor));
            int ahora = Cuenta(e, id);
            if (ahora == valor) return;
            if (MotorEntiendeEfecto("cuenta:" + id + "+1"))
            {
                if (valor > ahora) e.Aplicar("cuenta:" + id + "+" + (valor - ahora));
                else if (MotorEntiendeEfecto("cuenta:" + id + "-1")) e.Aplicar("cuenta:" + id + "-" + (ahora - valor));
                return;
            }
            if (ahora > 0) e.Aplicar("bandera:!" + PrefijoCuenta + id + "_" + ahora);
            if (valor > 0) e.Aplicar("bandera:" + PrefijoCuenta + id + "_" + valor);
        }

        // ------------------------------------------------------------ Rasgos de semilla

        /// <summary>Valor de respaldo de un rasgo de semilla: siempre el mismo para la misma partida. null si no está en los datos.</summary>
        public static string Rasgo(EstadoPartida e, string id, DatosCabana d)
        {
            var valores = d != null ? d.ValoresRasgo(id) : null;
            if (valores == null || valores.Count == 0 || e == null || e.Azar == null) return null;
            return valores[new AzarCabana(e.Azar.Semilla, 0, "rasgo:" + id).Entero(0, valores.Count)];
        }

        // ------------------------------------------------------------ Lectura

        static string Limpia(string s) { return (s ?? "").Trim(); }

        static bool LeerCuenta(string c, out string id, out string op, out int n)
        {
            id = null; op = null; n = 0;
            string s = Limpia(c);
            if (!s.StartsWith("cuenta:", StringComparison.Ordinal)) return false;
            s = s.Substring(7);
            int p = s.IndexOfAny(new[] { '<', '>', '=', '!' });
            if (p <= 0) return false;
            op = (p + 1 < s.Length && s[p + 1] == '=') ? s.Substring(p, 2) : s.Substring(p, 1);
            if (op == "=" || op == "!") return false;
            id = s.Substring(0, p);
            return int.TryParse(s.Substring(p + op.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out n);
        }

        static bool LeerEfectoCuenta(string e, out string id, out char signo, out int n)
        {
            id = null; signo = '+'; n = 0;
            string s = Limpia(e);
            if (!s.StartsWith("cuenta:", StringComparison.Ordinal)) return false;
            s = s.Substring(7);
            int p = s.LastIndexOfAny(new[] { '+', '-', '=' });
            if (p <= 0) return false;
            id = s.Substring(0, p);
            signo = s[p];
            return int.TryParse(s.Substring(p + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) && n >= 0;
        }

        static bool LeerRasgo(string c, out string id, out string op, out string valor)
        {
            id = null; op = null; valor = null;
            string s = Limpia(c);
            if (!s.StartsWith("rasgo:", StringComparison.Ordinal)) return false;
            s = s.Substring(6);
            int p = s.IndexOf("==", StringComparison.Ordinal);
            op = "==";
            if (p < 0) { p = s.IndexOf("!=", StringComparison.Ordinal); op = "!="; }
            if (p <= 0 || p + 2 >= s.Length) return false;
            id = s.Substring(0, p);
            valor = s.Substring(p + 2);
            return true;
        }

        static bool LeerPieza(string s, out string id)
        {
            id = null;
            s = Limpia(s);
            if (!s.StartsWith("pieza:", StringComparison.Ordinal) || s.Length <= 6) return false;
            id = s.Substring(6);
            return true;
        }

        /// <summary>«si(condición):efecto».</summary>
        static bool LeerSi(string e, out string condicion, out string efecto)
        {
            condicion = null; efecto = null;
            string s = Limpia(e);
            if (!s.StartsWith("si(", StringComparison.Ordinal)) return false;
            int p = s.IndexOf("):", StringComparison.Ordinal);
            if (p <= 3 || p + 2 >= s.Length) return false;
            condicion = s.Substring(3, p - 3);
            efecto = s.Substring(p + 2);
            return true;
        }
    }
}
