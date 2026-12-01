using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TheFog.Partida;

namespace TheFog.Valdara.Degradacion
{
    /// <summary>Cómo está una casa hoy.</summary>
    [Serializable]
    public class CasaPueblo
    {
        public string id;
        public string estado = EstadoCasa.Habitada;
        /// <summary>Día en que entró en el estado actual y día en que dejó de estar habitada (0 = nunca).</summary>
        public int diaEstado, diaCaida;
        /// <summary>0–3: humedad negra en la cal (es el parásito). No retrocede.</summary>
        public int humedad;
        /// <summary>Queda del otro lado del corte: no se llega a ella.</summary>
        public bool trasCordon;
        /// <summary>Por qué cayó: «presion», «sitio:vecino», «primer_muerto:maruja», «equipo»…</summary>
        public string motivo = "";
        /// <summary>Sitio con nombre al que pertenece, o "".</summary>
        public string sitio = "";
        /// <summary>Variante con la que se ve (de los datos).</summary>
        public string variante = "";
        public float puertaGrados;
        public bool sinLlamar;
        public string rotulo = "";

        public int Rango { get { return EstadoCasa.Rango(estado); } }
    }

    /// <summary>El corte de una calle.</summary>
    [Serializable]
    public class CordonPueblo
    {
        public string calle;
        /// <summary>Metros desde la boca de la calle (en la plaza) hasta el corte.</summary>
        public float distancia;
        public string variante = "";
        /// <summary>Centro del corte, dirección a través de la calle y dirección hacia la plaza (unitarias).</summary>
        public float x, z, ax, az, px, pz;
    }

    /// <summary>Algo que se coloca hoy: un modelo del catálogo en un punto.</summary>
    [Serializable]
    public class ElementoPueblo
    {
        public string modelo;
        /// <summary>«casa:&lt;id&gt;» o «cordon:&lt;calle&gt;».</summary>
        public string origen;
        public string lugar;
        public float x, z, giro;
        public string sonido = "";
        /// <summary>Va apoyada encima de la pieza anterior del mismo origen.</summary>
        public bool encima;
        public string nota = "";
    }

    [Serializable]
    public class CuerpoPueblo
    {
        public string casa;
        /// <summary>maruja, vecino_fuera, dueno_bar… o «otro» (sin nombre).</summary>
        public string quien;
        public int dia;
        /// <summary>Es el «primer muerto» del guion (evento valdara_cuerpo).</summary>
        public bool primero;
    }

    /// <summary>Un sitio con nombre, tal como está hoy.</summary>
    [Serializable]
    public class SitioPueblo
    {
        public string id;
        public string version = "";
        /// <summary>Id de la casa (y de su PuertaLlamable) si el sitio es una casa de esta escena; si no, "".</summary>
        public string casa = "";
        /// <summary>Dónde se para Daniel y hacia dónde mira (grados).</summary>
        public float x, z, mira;
        public float radio;
        public string aTravesDe = "";
        public string rotulo = "";
        /// <summary>Hoy hay algo aquí.</summary>
        public bool abierto;
        /// <summary>Hoy no existe (un sitio dinámico sin casa: no hay cuerpo, no hay equipo).</summary>
        public bool ausente;
        public List<EngancheDatos> enganches = new List<EngancheDatos>();
    }

    /// <summary>
    /// Hilo degradación: el pueblo de un día de una partida. Lo calcula GeneradorPueblo; lo coloca AplicadorPueblo.
    /// No guarda nada del motor: con las mismas fotos sale idéntico.
    /// </summary>
    [Serializable]
    public class EstadoPueblo
    {
        public int semilla, dia;
        public string lema = "";
        /// <summary>0–1: la presión del día (depuración).</summary>
        public float presion;
        public bool ejercito;
        public float nieblaDesde;
        public List<CasaPueblo> casas = new List<CasaPueblo>();
        public List<CordonPueblo> cordones = new List<CordonPueblo>();
        public List<ElementoPueblo> elementos = new List<ElementoPueblo>();
        public List<CuerpoPueblo> cuerpos = new List<CuerpoPueblo>();
        public List<SitioPueblo> sitios = new List<SitioPueblo>();
        /// <summary>Índices (0–3) de las farolas de la plaza que siguen vivas, y (0–4) de las siluetas a la vista.</summary>
        public List<int> farolas = new List<int>();
        public List<int> siluetas = new List<int>();
        public List<ParTexto> rasgos = new List<ParTexto>();

        public CasaPueblo Casa(string id)
        {
            foreach (var c in casas) if (c.id == id) return c;
            return null;
        }

        public SitioPueblo Sitio(string id)
        {
            foreach (var s in sitios) if (s.id == id) return s;
            return null;
        }

        public SitioPueblo SitioDeCasa(string casa)
        {
            if (Texto.Vacio(casa)) return null;
            foreach (var s in sitios) if (s.casa == casa && !s.ausente) return s;
            return null;
        }

        public CordonPueblo Cordon(string calle)
        {
            foreach (var c in cordones) if (c.calle == calle) return c;
            return null;
        }

        public int Cuantas(string estado)
        {
            int n = 0;
            foreach (var c in casas) if (c.estado == estado) n++;
            return n;
        }

        public int Caidas()
        {
            int n = 0;
            foreach (var c in casas) if (c.Rango > 0) n++;
            return n;
        }

        /// <summary>Cuerpos que siguen hoy donde cayeron (su casa sigue en «cuerpo»).</summary>
        public int CuerposVisibles()
        {
            return Cuantas(EstadoCasa.Cuerpo);
        }

        public int SitiosAbiertos()
        {
            int n = 0;
            foreach (var s in sitios) if (s.abierto && !s.ausente) n++;
            return n;
        }

        /// <summary>Contadores para las condiciones «pueblo:&lt;contador&gt;&lt;op&gt;N».</summary>
        public bool Contador(string nombre, out int valor)
        {
            switch (nombre)
            {
                case "dia": valor = dia; return true;
                case "caidas": valor = Caidas(); return true;
                case "cerradas": valor = Cuantas(EstadoCasa.Cerrada); return true;
                case "cuerpos": valor = CuerposVisibles(); return true;
                case "monte": valor = Cuantas(EstadoCasa.Monte); return true;
                case "vaciando": valor = Cuantas(EstadoCasa.Vaciando); return true;
                case "vaciadas": valor = Cuantas(EstadoCasa.Vaciada); return true;
                case "precintadas": valor = Cuantas(EstadoCasa.Precintada); return true;
                case "abiertos": valor = SitiosAbiertos(); return true;
                case "farolas": valor = farolas.Count; return true;
            }
            valor = 0;
            return false;
        }

        public static readonly string[] Hechos = { "ejercito", "monos", "cuerpos", "precintos", "casa_puesta" };

        /// <summary>Hechos para las condiciones «pueblo:&lt;hecho&gt;».</summary>
        public bool Hecho(string nombre, out bool valor)
        {
            switch (nombre)
            {
                case "ejercito": valor = ejercito; return true;
                case "monos": valor = Cuantas(EstadoCasa.Vaciando) > 0; return true;
                case "cuerpos": valor = CuerposVisibles() > 0; return true;
                case "precintos": valor = Cuantas(EstadoCasa.Precintada) > 0; return true;
                case "casa_puesta": valor = Cuantas(EstadoCasa.Monte) > 0; return true;
            }
            valor = false;
            return false;
        }

        /// <summary>Huella del pueblo para comparar dos partidas (no incluye los desvíos de posición).</summary>
        public string Firma()
        {
            var sb = new StringBuilder();
            sb.Append('d').Append(dia).Append('|');
            foreach (var c in casas)
            {
                if (c.Rango == 0 && !c.trasCordon && c.humedad == 0) continue;
                sb.Append(c.id).Append(':').Append(c.estado).Append(':').Append(c.variante).Append(':').Append(c.humedad);
                if (c.trasCordon) sb.Append('x');
                sb.Append(';');
            }
            sb.Append('|');
            foreach (var c in cordones) sb.Append(c.calle).Append('@').Append(Math.Round(c.distancia).ToString(CultureInfo.InvariantCulture)).Append(':').Append(c.variante).Append(';');
            sb.Append('|');
            foreach (var s in sitios) if (!s.ausente) sb.Append(s.id).Append('=').Append(s.version).Append(';');
            sb.Append('|');
            foreach (int f in farolas) sb.Append(f);
            sb.Append('|');
            foreach (int f in siluetas) sb.Append(f);
            sb.Append('|');
            foreach (var c in cuerpos) sb.Append(c.casa).Append(':').Append(c.quien).Append(';');
            return sb.ToString();
        }
    }

    /// <summary>
    /// Condiciones del pueblo para los ENGANCHES (se miran en vivo, al pararse en un sitio), además de la gramática del
    /// motor:
    ///   "pueblo:&lt;hecho&gt;" / "!pueblo:&lt;hecho&gt;"      hechos: ejercito, monos, cuerpos, precintos, casa_puesta
    ///   "pueblo:&lt;contador&gt;&lt;op&gt;N"                 contadores: dia, caidas, cerradas, cuerpos, monte, vaciando, vaciadas, precintadas, abiertos, farolas
    ///   "casa:&lt;estado&gt;" / "!casa:&lt;estado&gt;"        la casa del sitio en que se está (habitada, cerrada, cuerpo, monte, vaciando, vaciada, precintada)
    ///   "casa:&lt;id&gt;==&lt;estado&gt;" / "!="              otra casa, por el id de su puerta
    ///   "sitio:&lt;id&gt;==&lt;version&gt;" / "!="            la versión que tiene hoy otro sitio
    ///   "veces&lt;op&gt;N"                              veces que Daniel se ha parado hoy en este sitio (0 la primera)
    /// </summary>
    public static class CondicionPueblo
    {
        static readonly string[] Operadores = { ">=", "<=", "==", "!=", ">", "<" };

        public static bool EsDelPueblo(string condicion)
        {
            string s = (condicion ?? "").Trim();
            if (s.StartsWith("!")) s = s.Substring(1);
            return s.StartsWith("pueblo:") || s.StartsWith("casa:") || s.StartsWith("sitio:") || s.StartsWith("veces");
        }

        static bool Partir(string s, out string izq, out string op, out string der)
        {
            izq = op = der = null;
            foreach (string o in Operadores)
            {
                int i = s.IndexOf(o, StringComparison.Ordinal);
                if (i <= 0) continue;
                izq = s.Substring(0, i); op = o; der = s.Substring(i + o.Length);
                return der.Length > 0;
            }
            return false;
        }

        /// <summary>¿Está bien escrita? Vale la del pueblo, la del motor y la gramática nueva del guion (apartado 10).</summary>
        public static bool Valida(string condicion, out string error)
        {
            error = null;
            string s = (condicion ?? "").Trim();
            bool niega = s.StartsWith("!");
            string sin = niega ? s.Substring(1) : s;
            string izq, op, der;
            int n;
            if (sin.StartsWith("pueblo:"))
            {
                string resto = sin.Substring(7);
                if (Partir(resto, out izq, out op, out der))
                {
                    int v;
                    if (niega || !new EstadoPueblo().Contador(izq, out v) || !int.TryParse(der, NumberStyles.Integer, CultureInfo.InvariantCulture, out n))
                    { error = "contador del pueblo mal escrito: " + condicion; return false; }
                    return true;
                }
                bool b;
                if (!new EstadoPueblo().Hecho(resto, out b)) { error = "hecho del pueblo desconocido: " + condicion; return false; }
                return true;
            }
            if (sin.StartsWith("casa:"))
            {
                string resto = sin.Substring(5);
                if (Partir(resto, out izq, out op, out der))
                {
                    if (niega || (op != "==" && op != "!=") || !EstadoCasa.Existe(der)) { error = "condición de casa mal escrita: " + condicion; return false; }
                    return true;
                }
                if (!EstadoCasa.Existe(resto)) { error = "estado de casa desconocido: " + condicion; return false; }
                return true;
            }
            if (sin.StartsWith("sitio:"))
            {
                if (niega || !Partir(sin.Substring(6), out izq, out op, out der) || (op != "==" && op != "!="))
                { error = "condición de sitio mal escrita (sitio:<id>==<versión>): " + condicion; return false; }
                return true;
            }
            if (sin.StartsWith("veces"))
            {
                if (niega || !Partir(sin, out izq, out op, out der) || izq != "veces" || !int.TryParse(der, NumberStyles.Integer, CultureInfo.InvariantCulture, out n))
                { error = "«veces» mal escrito (veces>=N): " + condicion; return false; }
                return true;
            }
            // Gramática nueva (la añade al motor el hilo caminos): se da por buena aquí y la contesta el motor en vivo.
            if (sin.StartsWith("pieza:") || sin.StartsWith("cuenta:") || sin.StartsWith("rasgo:") || sin.StartsWith("testigo:"))
                return sin.IndexOf(':') < sin.Length - 1 || Falla("falta el nombre: " + condicion, out error);
            Gramatica.Condicion c;
            return Gramatica.LeerCondicion(condicion, out c, out error);
        }

        static bool Falla(string texto, out string error) { error = texto; return false; }

        /// <summary>Contesta una condición del pueblo. casa = la del sitio en que se está (o null).</summary>
        public static bool Cumple(string condicion, EstadoPueblo p, string casa, int veces)
        {
            if (p == null) return false;
            string s = (condicion ?? "").Trim();
            bool niega = s.StartsWith("!");
            string sin = niega ? s.Substring(1) : s;
            string izq, op, der;
            if (sin.StartsWith("pueblo:"))
            {
                string resto = sin.Substring(7);
                if (Partir(resto, out izq, out op, out der))
                {
                    int v, n;
                    if (!p.Contador(izq, out v) || !int.TryParse(der, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return false;
                    return Gramatica.Compara(v, op, n);
                }
                bool b;
                return p.Hecho(resto, out b) && b != niega;
            }
            if (sin.StartsWith("casa:"))
            {
                string resto = sin.Substring(5);
                if (Partir(resto, out izq, out op, out der))
                {
                    var otra = p.Casa(izq);
                    if (otra == null) return false;
                    return op == "==" ? otra.estado == der : otra.estado != der;
                }
                var c = p.Casa(casa);
                return c != null && (c.estado == resto) != niega;
            }
            if (sin.StartsWith("sitio:"))
            {
                if (!Partir(sin.Substring(6), out izq, out op, out der)) return false;
                var sitio = p.Sitio(izq);
                string version = sitio != null && !sitio.ausente ? sitio.version : "";
                return op == "==" ? version == der : version != der;
            }
            if (sin.StartsWith("veces"))
            {
                int n;
                if (!Partir(sin, out izq, out op, out der) || !int.TryParse(der, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return false;
                return Gramatica.Compara(veces, op, n);
            }
            return false;
        }
    }

    /// <summary>Elige qué lanza un sitio ahora: el primer enganche de su versión de hoy cuyas condiciones se cumplen.</summary>
    public static class SelectorEnganche
    {
        /// <summary>
        /// cumpleEnElMotor contesta la gramática del motor EN VIVO (ServicioPartida.Cumple). hechosHoy = enganches ya
        /// lanzados hoy («sitio/id»). existe dice si el diálogo o la carta están escritos. Devuelve null si no hay nada que lanzar.
        /// </summary>
        public static EngancheDatos Elegir(SitioPueblo sitio, EstadoPueblo pueblo, Func<string, bool> cumpleEnElMotor, int veces, ICollection<string> hechosHoy,
                                           Func<EngancheDatos, bool> existe = null)
        {
            if (sitio == null || sitio.ausente) return null;
            foreach (var g in Lista.De(sitio.enganches))
            {
                if (g == null || Texto.Vacio(g.id)) continue;
                if (g.unaVezAlDia && hechosHoy != null && hechosHoy.Contains(Clave(sitio, g))) continue;
                if (existe != null && !existe(g)) continue;   // un diálogo o una carta que aún no se ha escrito: se pasa al siguiente
                bool vale = true;
                foreach (string c in Lista.De(g.condiciones))
                {
                    bool r = CondicionPueblo.EsDelPueblo(c)
                        ? CondicionPueblo.Cumple(c, pueblo, sitio.casa, veces)
                        : (cumpleEnElMotor == null || cumpleEnElMotor(c));
                    if (!r) { vale = false; break; }
                }
                if (vale) return g;
            }
            return null;
        }

        public static string Clave(SitioPueblo sitio, EngancheDatos g) { return sitio.id + "/" + g.id; }
    }
}
