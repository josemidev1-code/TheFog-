using System;
using System.Globalization;

namespace TheFog.Partida
{
    /// <summary>
    /// Lee las cadenas de efectos y condiciones. La gramática base es la del contrato (Contrato/IEstadoPartida.cs);
    /// el motor añade unas pocas extensiones (además de la medida «animo», 0–10, ver ReglasPartida) que solo usan las cartas y los vecinos (los diálogos no las necesitan):
    ///   Efectos:     "medida:n=N"  "recurso:n=N" (fijar)   "niebla=N"
    ///                "vecino:&lt;id&gt;=&lt;sano|expuesto|infectado&gt;"   "vecino:&lt;id&gt;:entra" (al cuartel o, si está lleno, a la torre)
    ///                "vecino:&lt;id&gt;:sale"   "vecino:&lt;id&gt;:ido" (se va al monte / desaparece)   "vecino:&lt;id&gt;:cura" (gravedad -2)
    ///   Condiciones: "medida:n!=N" (y el resto de operadores con "!=")
    ///                "carta:&lt;id&gt;" / "!carta:&lt;id&gt;" (la carta ya salió)
    ///                "vecino:&lt;id&gt;==&lt;estado&gt;"  "vecino:&lt;id&gt;!=&lt;estado&gt;"  "vecino:&lt;id&gt;:dentro"  "!vecino:&lt;id&gt;:dentro"
    ///                "vecino:&lt;id&gt;:ido"  "!vecino:&lt;id&gt;:ido"   "ocupantes&lt;op&gt;N" (vecinos dentro)   "plazas&lt;op&gt;N" (camas libres)
    /// </summary>
    public static class Gramatica
    {
        public static readonly string[] Medidas =
            { "verdad", "exposicion", "pueblo", "fred", "elena", "lealtad_vertice", "lealtad_gobierno", "lealtad_pueblo", "animo" };
        public static readonly string[] Recursos = { "gasolina", "pilas", "lena", "comida", "mantas", "dosis" };
        public static readonly string[] Fases = { "manana", "dia", "tarde", "noche", "madrugada" };
        public static readonly string[] EstadosVecino = { "sano", "expuesto", "infectado" };

        public enum TipoCondicion { Siempre, Bandera, Carta, Fase, Medida, Recurso, Dia, Niebla, Ocupantes, Plazas, VecinoEstado, VecinoDentro, VecinoIdo }
        public enum TipoEfecto { Medida, Recurso, Bandera, Niebla, Diario, VecinoEstado, VecinoEntra, VecinoSale, VecinoIdo, VecinoCura }

        public struct Condicion
        {
            public TipoCondicion tipo;
            public bool negada;
            public string nombre;   // medida, recurso, bandera, carta, fase, id de vecino
            public string op;       // >= <= > < == !=
            public int numero;
            public string valor;    // estado de vecino
        }

        public struct Efecto
        {
            public TipoEfecto tipo;
            public string nombre;
            public char signo;      // '+', '-', '='
            public int numero;
            public bool quitar;     // bandera:!id
            public string valor;
        }

        public static bool Contiene(string[] lista, string s)
        {
            return Array.IndexOf(lista, s) >= 0;
        }

        // ------------------------------------------------------------ Condiciones

        public static bool LeerCondicion(string texto, out Condicion c, out string error)
        {
            c = new Condicion();
            error = null;
            string s = (texto ?? "").Trim();
            if (s.Length == 0) { c.tipo = TipoCondicion.Siempre; return true; }

            bool neg = false;
            if (s[0] == '!') { neg = true; s = s.Substring(1); }

            if (s.StartsWith("bandera:")) return Simple(TipoCondicion.Bandera, s.Substring(8), neg, ref c, ref error, texto);
            if (s.StartsWith("carta:")) return Simple(TipoCondicion.Carta, s.Substring(6), neg, ref c, ref error, texto);
            if (s.StartsWith("fase:"))
            {
                string f = s.Substring(5);
                if (!Contiene(Fases, f)) { error = "fase desconocida: " + texto; return false; }
                return Simple(TipoCondicion.Fase, f, neg, ref c, ref error, texto);
            }
            if (s.StartsWith("vecino:"))
            {
                string resto = s.Substring(7);
                if (resto.EndsWith(":dentro")) return Simple(TipoCondicion.VecinoDentro, resto.Substring(0, resto.Length - 7), neg, ref c, ref error, texto);
                if (resto.EndsWith(":ido")) return Simple(TipoCondicion.VecinoIdo, resto.Substring(0, resto.Length - 4), neg, ref c, ref error, texto);
                int i = resto.IndexOf("==", StringComparison.Ordinal);
                string op = "==";
                if (i < 0) { i = resto.IndexOf("!=", StringComparison.Ordinal); op = "!="; }
                if (i <= 0 || neg) { error = "condición de vecino mal escrita: " + texto; return false; }
                c.tipo = TipoCondicion.VecinoEstado;
                c.nombre = resto.Substring(0, i);
                c.op = op;
                c.valor = resto.Substring(i + 2);
                if (!Contiene(EstadosVecino, c.valor)) { error = "estado de vecino desconocido: " + texto; return false; }
                return true;
            }
            if (neg) { error = "solo bandera, carta, fase y vecino admiten «!» delante: " + texto; return false; }

            // Numéricas: <izquierda><op><N>
            int p = s.IndexOfAny(new[] { '<', '>', '=', '!' });
            if (p <= 0) { error = "condición sin operador: " + texto; return false; }
            string izq = s.Substring(0, p);
            string opNum = (p + 1 < s.Length && s[p + 1] == '=') ? s.Substring(p, 2) : s.Substring(p, 1);
            if (opNum == "=" || opNum == "!") { error = "operador no válido (usa == o !=): " + texto; return false; }
            string num = s.Substring(p + opNum.Length);
            if (!int.TryParse(num, NumberStyles.Integer, CultureInfo.InvariantCulture, out c.numero)) { error = "número no válido: " + texto; return false; }
            c.op = opNum;

            if (izq.StartsWith("medida:"))
            {
                c.tipo = TipoCondicion.Medida; c.nombre = izq.Substring(7);
                if (!Contiene(Medidas, c.nombre)) { error = "medida desconocida: " + texto; return false; }
                return true;
            }
            if (izq.StartsWith("recurso:"))
            {
                c.tipo = TipoCondicion.Recurso; c.nombre = izq.Substring(8);
                if (!Contiene(Recursos, c.nombre)) { error = "recurso desconocido: " + texto; return false; }
                return true;
            }
            switch (izq)
            {
                case "dia": c.tipo = TipoCondicion.Dia; return true;
                case "niebla": c.tipo = TipoCondicion.Niebla; return true;
                case "ocupantes": c.tipo = TipoCondicion.Ocupantes; return true;
                case "plazas": c.tipo = TipoCondicion.Plazas; return true;
            }
            error = "condición desconocida: " + texto;
            return false;
        }

        static bool Simple(TipoCondicion tipo, string nombre, bool neg, ref Condicion c, ref string error, string texto)
        {
            if (nombre.Length == 0) { error = "falta el nombre: " + texto; return false; }
            c.tipo = tipo; c.nombre = nombre; c.negada = neg;
            return true;
        }

        public static bool Compara(int a, string op, int b)
        {
            switch (op)
            {
                case ">=": return a >= b;
                case "<=": return a <= b;
                case ">": return a > b;
                case "<": return a < b;
                case "==": return a == b;
                case "!=": return a != b;
            }
            return false;
        }

        // ------------------------------------------------------------ Efectos

        public static bool LeerEfecto(string texto, out Efecto e, out string error)
        {
            e = new Efecto();
            error = null;
            string s = (texto ?? "").Trim();
            if (s.Length == 0) { error = "efecto vacío"; return false; }

            if (s.StartsWith("bandera:"))
            {
                string id = s.Substring(8);
                e.tipo = TipoEfecto.Bandera;
                if (id.StartsWith("!")) { e.quitar = true; id = id.Substring(1); }
                if (id.Length == 0) { error = "bandera sin id: " + texto; return false; }
                e.nombre = id;
                return true;
            }
            if (s.StartsWith("diario:"))
            {
                e.tipo = TipoEfecto.Diario; e.nombre = s.Substring(7);
                if (e.nombre.Length == 0) { error = "diario sin id: " + texto; return false; }
                return true;
            }
            if (s.StartsWith("vecino:"))
            {
                string resto = s.Substring(7);
                if (resto.EndsWith(":entra")) { e.tipo = TipoEfecto.VecinoEntra; e.nombre = resto.Substring(0, resto.Length - 6); return e.nombre.Length > 0 || Falla(texto, out error); }
                if (resto.EndsWith(":sale")) { e.tipo = TipoEfecto.VecinoSale; e.nombre = resto.Substring(0, resto.Length - 5); return e.nombre.Length > 0 || Falla(texto, out error); }
                if (resto.EndsWith(":ido")) { e.tipo = TipoEfecto.VecinoIdo; e.nombre = resto.Substring(0, resto.Length - 4); return e.nombre.Length > 0 || Falla(texto, out error); }
                if (resto.EndsWith(":cura")) { e.tipo = TipoEfecto.VecinoCura; e.nombre = resto.Substring(0, resto.Length - 5); return e.nombre.Length > 0 || Falla(texto, out error); }
                int i = resto.IndexOf('=');
                if (i <= 0) return Falla(texto, out error);
                e.tipo = TipoEfecto.VecinoEstado; e.nombre = resto.Substring(0, i); e.valor = resto.Substring(i + 1);
                if (!Contiene(EstadosVecino, e.valor)) { error = "estado de vecino desconocido: " + texto; return false; }
                return true;
            }

            // Numéricos: <izquierda><+|-|=><N>
            int p = s.LastIndexOfAny(new[] { '+', '-', '=' });
            if (p <= 0) return Falla(texto, out error);
            string izq = s.Substring(0, p);
            e.signo = s[p];
            if (!int.TryParse(s.Substring(p + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out e.numero) || e.numero < 0)
            { error = "número no válido: " + texto; return false; }

            if (izq == "niebla") { e.tipo = TipoEfecto.Niebla; return true; }
            if (izq.StartsWith("medida:"))
            {
                e.tipo = TipoEfecto.Medida; e.nombre = izq.Substring(7);
                if (!Contiene(Medidas, e.nombre)) { error = "medida desconocida: " + texto; return false; }
                return true;
            }
            if (izq.StartsWith("recurso:"))
            {
                e.tipo = TipoEfecto.Recurso; e.nombre = izq.Substring(8);
                if (!Contiene(Recursos, e.nombre)) { error = "recurso desconocido: " + texto; return false; }
                return true;
            }
            return Falla(texto, out error);
        }

        static bool Falla(string texto, out string error)
        {
            error = "efecto desconocido: " + texto;
            return false;
        }
    }
}
