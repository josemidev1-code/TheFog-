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
    ///
    /// Hilo caminos (guion maestro, apartado 10; documentación completa con ejemplos en docs/hilos/caminos.md):
    ///   Efectos:     "pieza:&lt;id&gt;" (pone sabe_&lt;id&gt; y suma 1 a verdad solo la primera vez)
    ///                "cuenta:&lt;id&gt;+N" / "-N" / "=N" (contadores)
    ///                "si(&lt;condición&gt;):&lt;efecto&gt;" (efecto condicional; se puede anidar)
    ///                "testigo:&lt;hecho&gt;" (apunta el hecho y si había alguien, o alguien infectado, en la cabaña)
    ///                "vecino:&lt;id&gt;:torre" (lo sube a la torre, si hay cama)
    ///   Condiciones: "pieza:&lt;id&gt;" / "!pieza:&lt;id&gt;"     "cuenta:&lt;id&gt;&lt;op&gt;N"
    ///                "testigo:&lt;hecho&gt;" · "testigo:&lt;hecho&gt;:alguien" · "testigo:&lt;hecho&gt;:infectado" (con «!» delante, lo contrario)
    ///                "rasgo:&lt;id&gt;==&lt;valor&gt;" / "rasgo:&lt;id&gt;!=&lt;valor&gt;" (rasgos de semilla)
    ///                "dentro:&lt;quién&gt;&lt;op&gt;N" · "cuartel:&lt;quién&gt;&lt;op&gt;N" · "torre:&lt;quién&gt;&lt;op&gt;N"
    ///                    quién: alguien, sano, expuesto, infectado, etapa2 (infectados de etapa 2 o más), etapa3
    ///                "vecino:&lt;id&gt;:etapa&lt;op&gt;N" (0 si no está infectado)   "vecino:&lt;id&gt;:torre" / "!vecino:&lt;id&gt;:torre"
    ///   Combinar:    "a|b" (basta una)   "a&amp;b" (las dos)   «&amp;» ata más que «|»: "a&amp;b|c" es (a y b) o c.
    /// </summary>
    public static class Gramatica
    {
        public static readonly string[] Medidas =
            { "verdad", "exposicion", "pueblo", "fred", "elena", "lealtad_vertice", "lealtad_gobierno", "lealtad_pueblo", "animo" };
        public static readonly string[] Recursos = { "gasolina", "pilas", "lena", "comida", "mantas", "dosis" };
        public static readonly string[] Fases = { "manana", "dia", "tarde", "noche", "madrugada" };
        public static readonly string[] EstadosVecino = { "sano", "expuesto", "infectado" };

        // Hilo caminos: Pieza, Cuenta, Testigo, Rasgo, Refugio, VecinoEtapa y VecinoTorre (condiciones); Pieza, Cuenta, Testigo, Si y VecinoTorre (efectos).
        public enum TipoCondicion { Siempre, Bandera, Carta, Fase, Medida, Recurso, Dia, Niebla, Ocupantes, Plazas, VecinoEstado, VecinoDentro, VecinoIdo,
                                    Pieza, Cuenta, Testigo, Rasgo, Refugio, VecinoEtapa, VecinoTorre }
        public enum TipoEfecto { Medida, Recurso, Bandera, Niebla, Diario, VecinoEstado, VecinoEntra, VecinoSale, VecinoIdo, VecinoCura,
                                 Pieza, Cuenta, Testigo, Si, VecinoTorre }

        // Hilo caminos: a quién se cuenta en «dentro:», «cuartel:» y «torre:».
        public static readonly string[] QuienDentro = { "alguien", "sano", "expuesto", "infectado", "etapa2", "etapa3" };

        public struct Condicion
        {
            public TipoCondicion tipo;
            public bool negada;
            public string nombre;   // medida, recurso, bandera, carta, fase, id de vecino; pieza, contador, hecho, rasgo, refugio
            public string op;       // >= <= > < == !=
            public int numero;
            public string valor;    // estado de vecino; valor del rasgo; quién (testigo, refugio)
        }

        public struct Efecto
        {
            public TipoEfecto tipo;
            public string nombre;
            public char signo;      // '+', '-', '='
            public int numero;
            public bool quitar;     // bandera:!id
            public string valor;    // estado de vecino; en «si(…):…», el efecto de dentro (la condición va en nombre)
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
            // Hilo caminos: pieza, testigo y rasgo.
            if (s.StartsWith("pieza:"))
            {
                if (!EsId(s.Substring(6))) { error = "pieza mal escrita: " + texto; return false; }
                return Simple(TipoCondicion.Pieza, s.Substring(6), neg, ref c, ref error, texto);
            }
            if (s.StartsWith("testigo:"))
            {
                string hecho = s.Substring(8), quien = "";
                int i = hecho.IndexOf(':');
                if (i >= 0) { quien = hecho.Substring(i + 1); hecho = hecho.Substring(0, i); }
                if (!EsId(hecho) || (quien != "" && quien != "infectado" && quien != "alguien"))
                { error = "testigo mal escrito (testigo:<hecho>, testigo:<hecho>:alguien o testigo:<hecho>:infectado): " + texto; return false; }
                c.valor = quien;
                return Simple(TipoCondicion.Testigo, hecho, neg, ref c, ref error, texto);
            }
            if (s.StartsWith("rasgo:"))
            {
                string resto = s.Substring(6);
                int i = resto.IndexOf("==", StringComparison.Ordinal);
                string op = "==";
                if (i < 0) { i = resto.IndexOf("!=", StringComparison.Ordinal); op = "!="; }
                if (i <= 0 || neg || !EsId(resto.Substring(0, i)) || !EsId(resto.Substring(i + 2)))
                { error = "rasgo mal escrito (rasgo:<id>==<valor> o rasgo:<id>!=<valor>): " + texto; return false; }
                c.tipo = TipoCondicion.Rasgo; c.nombre = resto.Substring(0, i); c.op = op; c.valor = resto.Substring(i + 2);
                return true;
            }
            if (s.StartsWith("vecino:"))
            {
                string resto = s.Substring(7);
                // Hilo caminos: «vecino:<id>:torre» y «vecino:<id>:etapa<op>N».
                if (resto.EndsWith(":torre")) return Simple(TipoCondicion.VecinoTorre, resto.Substring(0, resto.Length - 6), neg, ref c, ref error, texto);
                int ie = resto.IndexOf(":etapa", StringComparison.Ordinal);
                if (ie > 0)
                {
                    string cola = resto.Substring(ie + 6);
                    string opE = cola.Length >= 2 && cola[1] == '=' ? cola.Substring(0, 2) : (cola.Length >= 1 ? cola.Substring(0, 1) : "");
                    if (neg || (opE != ">=" && opE != "<=" && opE != "==" && opE != "!=" && opE != ">" && opE != "<")
                        || !int.TryParse(cola.Substring(opE.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out c.numero))
                    { error = "etapa de vecino mal escrita (vecino:<id>:etapa>=N): " + texto; return false; }
                    c.tipo = TipoCondicion.VecinoEtapa; c.nombre = resto.Substring(0, ie); c.op = opE;
                    return true;
                }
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
            if (neg) { error = "solo bandera, carta, fase, vecino, pieza y testigo admiten «!» delante: " + texto; return false; }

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
            // Hilo caminos: contadores y recuentos de quién hay dentro.
            if (izq.StartsWith("cuenta:"))
            {
                c.tipo = TipoCondicion.Cuenta; c.nombre = izq.Substring(7);
                if (!EsId(c.nombre)) { error = "contador mal escrito: " + texto; return false; }
                return true;
            }
            foreach (string refugio in Refugios)
                if (izq.StartsWith(refugio + ":"))
                {
                    c.tipo = TipoCondicion.Refugio; c.nombre = refugio; c.valor = izq.Substring(refugio.Length + 1);
                    if (!Contiene(QuienDentro, c.valor)) { error = "no sé a quién contar (alguien, sano, expuesto, infectado, etapa2, etapa3): " + texto; return false; }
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

        // Hilo caminos: «dentro» cuenta el cuartel (la cabaña) y la torre; los otros dos, uno solo.
        public static readonly string[] Refugios = { "dentro", "cuartel", "torre" };

        /// <summary>Hilo caminos: identificador válido (letras, cifras y guion bajo).</summary>
        public static bool EsId(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i];
                if (!(ch == '_' || (ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9'))) return false;
            }
            return true;
        }

        /// <summary>Hilo caminos: ¿lleva «|» o «&amp;»? (si no, es una condición sola y se lee con LeerCondicion).</summary>
        public static bool EsCompuesta(string texto)
        {
            return texto != null && (texto.IndexOf('|') >= 0 || texto.IndexOf('&') >= 0);
        }

        /// <summary>
        /// Hilo caminos: condición con alternativas. "a|b" se cumple si se cumple una; "a&amp;b", si se cumplen las dos;
        /// «&amp;» ata más que «|». Devuelve la lista de alternativas, cada una con las condiciones que deben darse juntas.
        /// </summary>
        public static bool LeerExpresion(string texto, out System.Collections.Generic.List<Condicion[]> alternativas, out string error)
        {
            alternativas = new System.Collections.Generic.List<Condicion[]>();
            error = null;
            string s = texto ?? "";
            if (!EsCompuesta(s))
            {
                Condicion sola;
                if (!LeerCondicion(s, out sola, out error)) return false;
                alternativas.Add(new[] { sola });
                return true;
            }
            foreach (string alternativa in s.Split('|'))
            {
                string[] partes = alternativa.Split('&');
                var juntas = new Condicion[partes.Length];
                for (int i = 0; i < partes.Length; i++)
                {
                    if (partes[i].Trim().Length == 0) { error = "condición vacía junto a «|» o «&»: " + texto; return false; }
                    if (!LeerCondicion(partes[i], out juntas[i], out error)) return false;
                }
                alternativas.Add(juntas);
            }
            return true;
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

            // Hilo caminos: efecto condicional «si(<condición>):<efecto>». La condición va en nombre y el efecto de dentro en valor.
            if (s.StartsWith("si("))
            {
                int fin = s.IndexOf("):", StringComparison.Ordinal);
                if (fin < 0) { error = "efecto condicional mal escrito (si(<condición>):<efecto>): " + texto; return false; }
                e.tipo = TipoEfecto.Si; e.nombre = s.Substring(3, fin - 3); e.valor = s.Substring(fin + 2);
                System.Collections.Generic.List<Condicion[]> alternativas;
                if (e.nombre.Trim().Length == 0 || !LeerExpresion(e.nombre, out alternativas, out error))
                { error = "condición no válida en «" + texto + "»" + (error != null ? ": " + error : ""); return false; }
                Efecto dentro;
                if (!LeerEfecto(e.valor, out dentro, out error)) { error = "efecto no válido en «" + texto + "»: " + error; return false; }
                return true;
            }
            // Hilo caminos: pieza de la verdad y hecho con testigo.
            if (s.StartsWith("pieza:"))
            {
                e.tipo = TipoEfecto.Pieza; e.nombre = s.Substring(6);
                if (!EsId(e.nombre)) { error = "pieza mal escrita: " + texto; return false; }
                return true;
            }
            if (s.StartsWith("testigo:"))
            {
                e.tipo = TipoEfecto.Testigo; e.nombre = s.Substring(8);
                if (!EsId(e.nombre)) { error = "testigo mal escrito (como efecto es testigo:<hecho>): " + texto; return false; }
                return true;
            }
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
                // Hilo caminos: subir a alguien a la torre (cuarentena con luz).
                if (resto.EndsWith(":torre")) { e.tipo = TipoEfecto.VecinoTorre; e.nombre = resto.Substring(0, resto.Length - 6); return e.nombre.Length > 0 || Falla(texto, out error); }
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
            // Hilo caminos: contadores.
            if (izq.StartsWith("cuenta:"))
            {
                e.tipo = TipoEfecto.Cuenta; e.nombre = izq.Substring(7);
                if (!EsId(e.nombre)) { error = "contador mal escrito: " + texto; return false; }
                return true;
            }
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
