using System;
using System.Collections.Generic;
using TheFog.Partida;

namespace TheFog.Valdara.Degradacion
{
    [Serializable]
    public class ParValor
    {
        public string clave;
        public int valor;
    }

    [Serializable]
    public class ParTexto
    {
        public string clave;
        public string valor;
    }

    /// <summary>Un vecino del motor tal como estaba al tomar la foto.</summary>
    [Serializable]
    public class FotoVecino
    {
        public string id;
        /// <summary>sano, expuesto o infectado.</summary>
        public string estado = "sano";
        /// <summary>0 si no está infectado; 1–3 mientras sigue en el pueblo; 4 = se fue al monte.</summary>
        public int etapa;
        public bool ido;
        /// <summary>Duerme en el cuartel o en la torre de Daniel.</summary>
        public bool dentro;
    }

    /// <summary>
    /// Hilo degradación: foto del estado de la partida en un día. Es TODO lo que el pueblo sabe de la partida: con la
    /// misma lista de fotos sale siempre el mismo pueblo. Núcleo puro; se guarda con JsonUtility (sin diccionarios).
    /// Se toma del motor con <see cref="Desde"/> (lee EstadoPartida; no toca el contrato IEstadoPartida) y entiende las
    /// condiciones con la misma gramática que las cartas (Gramatica del motor).
    /// </summary>
    [Serializable]
    public class FotoPartida
    {
        public int semilla;
        /// <summary>Día del motor: 1 = jueves 12 … 5 = lunes 16.</summary>
        public int dia = 1;
        public string fase = "dia";
        public int niebla;
        public List<ParValor> medidas = new List<ParValor>();
        public List<ParValor> recursos = new List<ParValor>();
        public List<string> banderas = new List<string>();
        public List<string> cartas = new List<string>();
        public List<FotoVecino> vecinos = new List<FotoVecino>();
        /// <summary>Rasgos de semilla (guion maestro, apartado 9): primer_muerto, copia_expediente…</summary>
        public List<ParTexto> rasgos = new List<ParTexto>();
        public int ocupantes, plazas;

        public static FotoPartida Desde(EstadoPartida e)
        {
            var f = new FotoPartida();
            if (e == null) return f;
            f.semilla = e.Azar != null ? e.Azar.Semilla : 0;
            f.dia = e.dia;
            f.fase = e.fase;
            f.niebla = e.niebla;
            foreach (string m in Gramatica.Medidas) f.medidas.Add(new ParValor { clave = m, valor = e.Medida(m) });
            foreach (string r in Gramatica.Recursos) f.recursos.Add(new ParValor { clave = r, valor = e.Recurso(r) });
            f.banderas = new List<string>(e.banderas);
            f.banderas.Sort(StringComparer.Ordinal);
            f.cartas = new List<string>(e.cartasVistas);
            foreach (var v in e.vecinos)
                f.vecinos.Add(new FotoVecino { id = v.id, estado = v.estado, etapa = v.Etapa, ido = v.ido, dentro = v.Dentro });
            f.vecinos.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            f.ocupantes = e.Ocupantes();
            f.plazas = e.PlazasLibres();
            return f;
        }

        /// <summary>La misma foto con otro día (para rellenar un día que no se llegó a fotografiar).</summary>
        public FotoPartida ConDia(int otroDia)
        {
            var f = new FotoPartida { semilla = semilla, dia = otroDia, fase = fase, niebla = niebla, ocupantes = ocupantes, plazas = plazas };
            foreach (var p in Lista.De(medidas)) f.medidas.Add(new ParValor { clave = p.clave, valor = p.valor });
            foreach (var p in Lista.De(recursos)) f.recursos.Add(new ParValor { clave = p.clave, valor = p.valor });
            f.banderas = new List<string>(Lista.De(banderas));
            f.cartas = new List<string>(Lista.De(cartas));
            foreach (var v in Lista.De(vecinos))
                f.vecinos.Add(new FotoVecino { id = v.id, estado = v.estado, etapa = v.etapa, ido = v.ido, dentro = v.dentro });
            foreach (var r in Lista.De(rasgos)) f.rasgos.Add(new ParTexto { clave = r.clave, valor = r.valor });
            return f;
        }

        /// <summary>Valor de un rasgo de semilla, o "" si la foto no lo lleva.</summary>
        public string Rasgo(string id)
        {
            foreach (var r in Lista.De(rasgos)) if (r != null && r.clave == id) return Texto.De(r.valor);
            return "";
        }

        /// <summary>
        /// Rellena los rasgos de semilla. Manda el motor: si entiende «rasgo:id==valor» (lo añade el hilo caminos), se
        /// toma el valor que dé por cierto; si todavía no lo entiende, se sortea aquí con la semilla, siempre igual.
        /// </summary>
        public void PonerRasgos(DatosDegradacion datos, Func<string, bool> cumpleEnElMotor)
        {
            if (rasgos == null) rasgos = new List<ParTexto>();
            rasgos.Clear();
            if (datos == null) return;
            foreach (var r in Lista.De(datos.rasgos))
            {
                if (r == null || Texto.Vacio(r.id) || Lista.Vacia(r.valores)) continue;
                string valor = null;
                if (cumpleEnElMotor != null)
                    foreach (var v in r.valores)
                        if (v != null && cumpleEnElMotor("rasgo:" + r.id + "==" + v.valor)) { valor = v.valor; break; }
                if (valor == null) valor = Azar.PorPeso(r, semilla);
                rasgos.Add(new ParTexto { clave = r.id, valor = valor });
            }
        }

        public int Medida(string nombre)
        {
            foreach (var p in Lista.De(medidas)) if (p != null && p.clave == nombre) return p.valor;
            return 0;
        }

        public int Recurso(string nombre)
        {
            foreach (var p in Lista.De(recursos)) if (p != null && p.clave == nombre) return p.valor;
            return 0;
        }

        public void PonerMedida(string nombre, int valor)
        {
            foreach (var p in medidas) if (p.clave == nombre) { p.valor = valor; return; }
            medidas.Add(new ParValor { clave = nombre, valor = valor });
        }

        public bool Bandera(string id) { return Lista.De(banderas).Contains(id); }

        public FotoVecino Vecino(string id)
        {
            foreach (var v in Lista.De(vecinos)) if (v != null && v.id == id) return v;
            return null;
        }

        /// <summary>Vecinos infectados que duermen fuera del refugio y siguen por el pueblo: de noche, los que cazan.</summary>
        public int EtapasSueltas()
        {
            int n = 0;
            foreach (var v in Lista.De(vecinos))
                if (v != null && v.estado == "infectado" && !v.dentro && !v.ido) n += Math.Max(1, v.etapa);
            return n;
        }

        public int Idos()
        {
            int n = 0;
            foreach (var v in Lista.De(vecinos)) if (v != null && v.ido) n++;
            return n;
        }

        /// <summary>Condición con la gramática del motor (contrato + extensiones). Lo que no entiende o no conoce no se cumple.</summary>
        public bool Cumple(string condicion)
        {
            Gramatica.Condicion c;
            string error;
            string s = (condicion ?? "").Trim();
            bool niega = s.StartsWith("!");
            string sin = niega ? s.Substring(1) : s;
            // Gramática nueva del guion (apartado 10), la que una foto puede contestar: pieza: y rasgo:.
            if (sin.StartsWith("pieza:")) return Bandera("sabe_" + sin.Substring(6)) != niega;
            if (sin.StartsWith("rasgo:"))
            {
                string id, op, valor;
                if (niega || !PartirRasgo(sin, out id, out op, out valor)) return false;
                return op == "==" ? Rasgo(id) == valor : Rasgo(id) != valor;
            }
            if (!Gramatica.LeerCondicion(condicion, out c, out error)) return false;
            bool r;
            switch (c.tipo)
            {
                case Gramatica.TipoCondicion.Siempre: return true;
                case Gramatica.TipoCondicion.Bandera: r = Bandera(c.nombre); break;
                case Gramatica.TipoCondicion.Carta: r = Lista.De(cartas).Contains(c.nombre); break;
                case Gramatica.TipoCondicion.Fase: r = fase == c.nombre; break;
                case Gramatica.TipoCondicion.Medida: return Gramatica.Compara(Medida(c.nombre), c.op, c.numero);
                case Gramatica.TipoCondicion.Recurso: return Gramatica.Compara(Recurso(c.nombre), c.op, c.numero);
                case Gramatica.TipoCondicion.Dia: return Gramatica.Compara(dia, c.op, c.numero);
                case Gramatica.TipoCondicion.Niebla: return Gramatica.Compara(niebla, c.op, c.numero);
                case Gramatica.TipoCondicion.Ocupantes: return Gramatica.Compara(ocupantes, c.op, c.numero);
                case Gramatica.TipoCondicion.Plazas: return Gramatica.Compara(plazas, c.op, c.numero);
                case Gramatica.TipoCondicion.VecinoEstado:
                {
                    var v = Vecino(c.nombre);
                    if (v == null) return false;
                    return c.op == "==" ? v.estado == c.valor : v.estado != c.valor;
                }
                case Gramatica.TipoCondicion.VecinoDentro:
                {
                    var v = Vecino(c.nombre);
                    if (v == null) return false;
                    r = v.dentro; break;
                }
                case Gramatica.TipoCondicion.VecinoIdo:
                {
                    var v = Vecino(c.nombre);
                    if (v == null) return false;
                    r = v.ido; break;
                }
                default: return false;
            }
            return c.negada ? !r : r;
        }

        public bool CumpleTodas(List<string> condiciones)
        {
            foreach (string c in Lista.De(condiciones)) if (!Cumple(c)) return false;
            return true;
        }

        static bool PartirRasgo(string sin, out string id, out string op, out string valor)
        {
            id = op = valor = null;
            string resto = sin.Substring(6);
            int i = resto.IndexOf("==", StringComparison.Ordinal);
            op = "==";
            if (i < 0) { i = resto.IndexOf("!=", StringComparison.Ordinal); op = "!="; }
            if (i <= 0 || i + 2 >= resto.Length) return false;
            id = resto.Substring(0, i);
            valor = resto.Substring(i + 2);
            return true;
        }

        /// <summary>
        /// ¿Puede una foto contestar a esta condición? Vale la gramática del motor y, de la nueva, pieza: y rasgo:.
        /// Los contadores y los testigos (cuenta:, testigo:) solo los sabe el motor en vivo: van en los enganches.
        /// </summary>
        public static bool Entiende(string condicion, out string error)
        {
            error = null;
            string s = (condicion ?? "").Trim();
            string sin = s.StartsWith("!") ? s.Substring(1) : s;
            if (sin.StartsWith("pieza:")) { if (sin.Length > 6) return true; error = "pieza sin id: " + condicion; return false; }
            if (sin.StartsWith("rasgo:"))
            {
                string id, op, valor;
                if (!s.StartsWith("!") && PartirRasgo(sin, out id, out op, out valor)) return true;
                error = "rasgo mal escrito (rasgo:<id>==<valor>): " + condicion;
                return false;
            }
            if (sin.StartsWith("cuenta:") || sin.StartsWith("testigo:") || sin.StartsWith("si("))
            {
                error = "una foto no sabe de contadores ni testigos (eso va en los enganches): " + condicion;
                return false;
            }
            Gramatica.Condicion c;
            return Gramatica.LeerCondicion(condicion, out c, out error);
        }

        /// <summary>¿Se cumple alguno de los grupos? (cada grupo, todas sus condiciones). Lista vacía = no.</summary>
        public bool CumpleAlguno(List<GrupoCondiciones> grupos)
        {
            foreach (var g in Lista.De(grupos)) if (g != null && CumpleTodas(g.condiciones)) return true;
            return false;
        }

        public int CuantosCumple(List<GrupoCondiciones> grupos)
        {
            int n = 0;
            foreach (var g in Lista.De(grupos)) if (g != null && CumpleTodas(g.condiciones)) n++;
            return n;
        }
    }

    /// <summary>Las fotos de una partida, una por día, en un archivo aparte del guardado del motor.</summary>
    [Serializable]
    public class HistorialPueblo
    {
        public int version = 1;
        public int semilla;
        public List<FotoPartida> fotos = new List<FotoPartida>();

        public FotoPartida Foto(int dia)
        {
            foreach (var f in Lista.De(fotos)) if (f != null && f.dia == dia) return f;
            return null;
        }

        /// <summary>
        /// Apunta la foto de hoy sin tocar las que ya hay: el pueblo de un día se decide una vez (lo que pasó esa noche)
        /// y no cambia aunque Daniel vuelva por la tarde. Si la partida es otra (otra semilla) o se ha vuelto atrás, se
        /// tiran las fotos que ya no valen. Los días que nadie fotografió se rellenan con la de hoy, y se quedan.
        /// Devuelve true si ha cambiado algo (hay que guardar).
        /// </summary>
        public bool Apuntar(FotoPartida hoy)
        {
            if (hoy == null) return false;
            bool cambia = false;
            if (fotos == null) fotos = new List<FotoPartida>();
            if (semilla != hoy.semilla) { fotos.Clear(); semilla = hoy.semilla; cambia = true; }
            // Otra partida con la misma semilla (o una partida vuelta a empezar): las cartas vistas solo crecen, así que
            // si la última foto guardada vio una carta que la partida de ahora no ha visto, esas fotos son de otra vida.
            FotoPartida ultima = null;
            foreach (var f in fotos) if (f != null && f.dia <= hoy.dia && (ultima == null || f.dia > ultima.dia)) ultima = f;
            if (ultima != null)
                foreach (string c in Lista.De(ultima.cartas))
                    if (!Lista.De(hoy.cartas).Contains(c)) { fotos.Clear(); cambia = true; break; }
            int antes = fotos.Count;
            fotos.RemoveAll(f => f == null || f.dia > hoy.dia || f.dia < 1 || f.semilla != hoy.semilla);
            cambia |= fotos.Count != antes;
            for (int d = 1; d <= hoy.dia; d++)
            {
                if (Foto(d) != null) continue;
                fotos.Add(d == hoy.dia ? hoy : hoy.ConDia(d));
                cambia = true;
            }
            fotos.Sort((a, b) => a.dia.CompareTo(b.dia));
            return cambia;
        }

        /// <summary>Las fotos de los días 1…dia, en orden (las que haya).</summary>
        public List<FotoPartida> Hasta(int dia)
        {
            var l = new List<FotoPartida>();
            foreach (var f in Lista.De(fotos)) if (f != null && f.dia >= 1 && f.dia <= dia) l.Add(f);
            l.Sort((a, b) => a.dia.CompareTo(b.dia));
            return l;
        }
    }
}
