using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using TheFog.Partida;

// Hilo caminos: los finales, vistos desde el simulador.
// Los finales son del hilo de finales (Assets/Resources/Finales/finales.json). Aquí solo se LEEN sus condiciones para
// medir qué final sale en cada partida simulada, por cuántas rutas de decisiones se llega a cada uno y cuáles no se
// pueden alcanzar. La elección repite la de SelectorFinal (Assets/Scripts/Muerte/DatosFinales.cs): desenlaces por
// prioridad, gana el primero con una alternativa cumplida; dentro, la primera variante que cumple.

public class AlternativaDatos { public string[] todas; }
public class FinalDatos { public string id, nombre; public string[] condiciones; }
public class DesenlaceDatos
{
    public string id, nombre;
    public int prioridad;
    public AlternativaDatos[] alternativas;
    public FinalDatos[] finales;
}
public class PerdicionDatos { public string id, nombre; public AlternativaDatos[] alternativas; public bool requiereAprobacion; }
public class MomentoDatos { public string id; public string[] condiciones; }
public class UmbralDatos { public string id; public string[] condicionesComunes; public MomentoDatos[] momentos; }
public class CintaDatos { public string id, titulo; public string[] condiciones; }
public class TarjetaDatos { public string[] condiciones; }
public class PersonajeDatos { public string id, nombre; public TarjetaDatos[] tarjetas; }

public class FinalesDatos
{
    public string nota, version;
    public DesenlaceDatos[] desenlaces;
    public PerdicionDatos[] perdiciones;
    public UmbralDatos umbral;
    public CintaDatos[] cintas;
    public PersonajeDatos[] epilogo;
}

/// <summary>Quién pone una bandera o mueve una medida: una opción de carta, la puerta, el motor, un diálogo…</summary>
public class Productor
{
    public string quien;   // «carta fred_valla · 0 «Bajar con él»», «vecino fred · abrir», «motor · madrugada»…
    public int cantidad;   // para medidas: lo que suma (o resta)
}

public class Finales
{
    public FinalesDatos datos;
    public string origen;
    readonly List<DesenlaceDatos> orden = new List<DesenlaceDatos>();

    public static Finales Cargar(string raiz)
    {
        var opciones = new JsonSerializerOptions { IncludeFields = true };
        string ruta = Path.Combine(raiz, "Assets", "Resources", "Finales", "finales.json");
        if (!File.Exists(ruta)) return null;
        var f = new Finales();
        f.datos = JsonSerializer.Deserialize<FinalesDatos>(File.ReadAllText(ruta), opciones);
        f.origen = "Assets/Resources/Finales/finales.json";
        if (f.datos == null || f.datos.desenlaces == null) return null;
        f.orden.AddRange(f.datos.desenlaces.Where(d => d != null));
        f.orden.Sort((a, b) => a.prioridad.CompareTo(b.prioridad));
        return f;
    }

    public IEnumerable<DesenlaceDatos> Desenlaces { get { return orden; } }

    public IEnumerable<FinalDatos> TodosLosFinales()
    {
        foreach (var d in datos.desenlaces) foreach (var f in d.finales ?? new FinalDatos[0]) yield return f;
    }

    public DesenlaceDatos DesenlaceDe(string finalId)
    {
        return datos.desenlaces.FirstOrDefault(d => (d.finales ?? new FinalDatos[0]).Any(f => f.id == finalId));
    }

    // ------------------------------------------------------------ Selección (como SelectorFinal)

    /// <summary>Final de la partida: (desenlace, final). null si ninguno cumple (no debería pasar: D no pide nada).</summary>
    public KeyValuePair<string, string>? Elegir(Func<string, bool> cumple)
    {
        foreach (var d in orden)
        {
            if (!Alguna(d.alternativas, cumple, d.id, null)) continue;
            foreach (var f in d.finales ?? new FinalDatos[0])
                if (Todas(f.condiciones, cumple, d.id, f.id)) return new KeyValuePair<string, string>(d.id, f.id);
        }
        return null;
    }

    /// <summary>Id del final de perdición que se dispararía ahora (P1–P3; P4 solo sale de la escena del umbral), o null.</summary>
    public string Perdicion(Func<string, bool> cumple, bool incluirP4 = false)
    {
        foreach (var p in datos.perdiciones ?? new PerdicionDatos[0])
        {
            if (p == null || (p.id == "P4" && !incluirP4)) continue;
            if (p.alternativas == null || p.alternativas.Length == 0) continue;
            if (Alguna(p.alternativas, cumple, "P", p.id)) return p.id;
        }
        return null;
    }

    /// <summary>¿Podría aparecer la escena del umbral ahora, en alguno de sus momentos?</summary>
    public bool UmbralPosible(Func<string, bool> cumple)
    {
        var u = datos.umbral;
        if (u == null || u.momentos == null) return false;
        if (!Todas(u.condicionesComunes, cumple, "P", "P4")) return false;
        return u.momentos.Any(m => m != null && Todas(m.condiciones, cumple, "P", "P4"));
    }

    /// <summary>Índice de la tarjeta de epílogo que saldría de cada personaje (la primera que cumple), o -1.</summary>
    public int Tarjeta(PersonajeDatos p, Func<string, bool> cumple, string desenlace, string final)
    {
        if (p.tarjetas == null) return -1;
        for (int i = 0; i < p.tarjetas.Length; i++)
            if (p.tarjetas[i] != null && Todas(p.tarjetas[i].condiciones, cumple, desenlace, final)) return i;
        return -1;
    }

    static bool Alguna(AlternativaDatos[] alternativas, Func<string, bool> cumple, string desenlace, string final)
    {
        if (alternativas == null || alternativas.Length == 0) return true;
        foreach (var a in alternativas) if (a != null && Todas(a.todas, cumple, desenlace, final)) return true;
        return false;
    }

    public static bool Todas(string[] condiciones, Func<string, bool> cumple, string desenlace, string final)
    {
        if (condiciones == null) return true;
        foreach (var raw in condiciones)
        {
            if (string.IsNullOrEmpty(raw)) continue;
            string s = raw.Trim();
            bool no = s.StartsWith("!");
            string cuerpo = no ? s.Substring(1) : s;
            bool ok;
            if (cuerpo.StartsWith("desenlace:")) ok = cuerpo.Substring(10) == desenlace;
            else if (cuerpo.StartsWith("final:")) ok = cuerpo.Substring(6) == final;
            else { if (!cumple(s)) return false; continue; }
            if (no) ok = !ok;
            if (!ok) return false;
        }
        return true;
    }

    // ------------------------------------------------------------ Átomos: qué banderas y medidas lee cada cosa

    /// <summary>Una bandera o medida que leen los finales, y dónde se lee.</summary>
    public class Atomo
    {
        public string bandera;          // o null si es medida/recurso/día
        public string medida;           // nombre de la medida (o «recurso:x», «dia»)
        public readonly SortedSet<string> dondeSeLee = new SortedSet<string>(StringComparer.Ordinal);
        public readonly SortedSet<string> textos = new SortedSet<string>(StringComparer.Ordinal);
    }

    /// <summary>Todas las banderas y medidas que leen desenlaces, variantes, perdiciones, umbral, cintas y epílogo.</summary>
    public Dictionary<string, Atomo> Atomos()
    {
        var d = new Dictionary<string, Atomo>(StringComparer.Ordinal);
        Action<string[], string> suma = (conds, donde) =>
        {
            foreach (string raw in conds ?? new string[0])
            {
                if (string.IsNullOrEmpty(raw)) continue;
                string s = raw.Trim();
                string cuerpo = s.StartsWith("!") ? s.Substring(1) : s;
                if (cuerpo.StartsWith("desenlace:") || cuerpo.StartsWith("final:")) continue;
                Gramatica.Condicion c; string error;
                if (!Gramatica.LeerCondicion(s, out c, out error)) continue;
                string clave;
                Atomo a;
                if (c.tipo == Gramatica.TipoCondicion.Bandera) { clave = "bandera:" + c.nombre; if (!d.TryGetValue(clave, out a)) d[clave] = a = new Atomo { bandera = c.nombre }; }
                else
                {
                    string m = c.tipo == Gramatica.TipoCondicion.Medida ? "medida:" + c.nombre
                             : c.tipo == Gramatica.TipoCondicion.Recurso ? "recurso:" + c.nombre
                             : c.tipo == Gramatica.TipoCondicion.Dia ? "dia" : c.tipo.ToString().ToLowerInvariant();
                    clave = m;
                    if (!d.TryGetValue(clave, out a)) d[clave] = a = new Atomo { medida = m };
                }
                a.dondeSeLee.Add(donde);
                a.textos.Add(s);
            }
        };
        foreach (var de in datos.desenlaces)
        {
            foreach (var al in de.alternativas ?? new AlternativaDatos[0]) suma(al.todas, "desenlace " + de.id);
            foreach (var f in de.finales ?? new FinalDatos[0]) suma(f.condiciones, "variante");
        }
        foreach (var p in datos.perdiciones ?? new PerdicionDatos[0])
            foreach (var al in p.alternativas ?? new AlternativaDatos[0]) suma(al.todas, "perdición " + p.id);
        if (datos.umbral != null)
        {
            suma(datos.umbral.condicionesComunes, "umbral");
            foreach (var m in datos.umbral.momentos ?? new MomentoDatos[0]) suma(m.condiciones, "umbral");
        }
        foreach (var c in datos.cintas ?? new CintaDatos[0]) suma(c.condiciones, "cinta");
        foreach (var p in datos.epilogo ?? new PersonajeDatos[0])
            foreach (var t in p.tarjetas ?? new TarjetaDatos[0]) suma(t.condiciones, "epílogo");
        return d;
    }

    // ------------------------------------------------------------ Análisis estático de los 20 finales

    public class Requisitos
    {
        public string final, nombre, desenlace;
        public readonly List<string> siempreCiertas = new List<string>();   // banderas que tienen que estar puestas
        public readonly List<string> siempreFalsas = new List<string>();    // banderas que no pueden estar puestas
        public readonly List<string> medidas = new List<string>();          // «verdad 6–8»
        public bool alcanzable;                                             // con lo que hoy se puede producir
        public readonly List<string> faltan = new List<string>();           // banderas exigidas que nadie pone
        public int combinaciones;                                           // estados (banderas × medidas) que dan este final
        public int combinacionesProducibles;
    }

    /// <summary>
    /// Para cada final, qué exige de verdad (contando que no gane antes un desenlace de más prioridad ni una variante
    /// anterior). Se calcula por fuerza bruta: todas las combinaciones de las banderas y de los valores de las medidas
    /// que leen desenlaces y variantes; con cada una se pregunta qué final sale.
    /// producible(bandera) dice si hoy hay algo que la ponga; rango(medida) da el mínimo y el máximo alcanzables.
    /// </summary>
    public List<Requisitos> AnalisisEstatico(Func<string, bool> producible, Func<string, KeyValuePair<int, int>> rango)
    {
        var banderas = new SortedSet<string>(StringComparer.Ordinal);
        var medidas = new SortedSet<string>(StringComparer.Ordinal);
        Action<string[]> junta = conds =>
        {
            foreach (string raw in conds ?? new string[0])
            {
                Gramatica.Condicion c; string error;
                if (string.IsNullOrEmpty(raw) || !Gramatica.LeerCondicion(raw, out c, out error)) continue;
                if (c.tipo == Gramatica.TipoCondicion.Bandera) banderas.Add(c.nombre);
                else if (c.tipo == Gramatica.TipoCondicion.Medida) medidas.Add(c.nombre);
            }
        };
        foreach (var de in datos.desenlaces)
        {
            foreach (var al in de.alternativas ?? new AlternativaDatos[0]) junta(al.todas);
            foreach (var f in de.finales ?? new FinalDatos[0]) junta(f.condiciones);
        }
        var lb = banderas.ToList();
        var lm = medidas.ToList();
        var limites = lm.Select(m => LimitesMedida(m)).ToList();

        var porFinal = new Dictionary<string, List<int[]>>(StringComparer.Ordinal);   // final -> asignaciones [mascara, v0, v1…]
        var valores = new int[lm.Count];
        int total = 1 << lb.Count;
        Action<int> recorre = null;
        var actuales = new HashSet<string>(StringComparer.Ordinal);
        int mascaraActual = 0;
        Func<string, bool> cumple = s =>
        {
            Gramatica.Condicion c; string error;
            if (!Gramatica.LeerCondicion(s, out c, out error)) return false;
            if (c.tipo == Gramatica.TipoCondicion.Bandera) { bool r = actuales.Contains(c.nombre); return c.negada ? !r : r; }
            if (c.tipo == Gramatica.TipoCondicion.Medida) return Gramatica.Compara(valores[lm.IndexOf(c.nombre)], c.op, c.numero);
            return true;   // día, recurso…: no deciden entre los 20 finales
        };
        recorre = i =>
        {
            if (i == lm.Count)
            {
                var r = Elegir(cumple);
                if (r == null) return;
                List<int[]> l;
                if (!porFinal.TryGetValue(r.Value.Value, out l)) porFinal[r.Value.Value] = l = new List<int[]>();
                var fila = new int[1 + lm.Count];
                fila[0] = mascaraActual;
                Array.Copy(valores, 0, fila, 1, lm.Count);
                l.Add(fila);
                return;
            }
            for (int v = limites[i].Key; v <= limites[i].Value; v++) { valores[i] = v; recorre(i + 1); }
        };
        for (int mascara = 0; mascara < total; mascara++)
        {
            mascaraActual = mascara;
            actuales.Clear();
            for (int b = 0; b < lb.Count; b++) if ((mascara & (1 << b)) != 0) actuales.Add(lb[b]);
            recorre(0);
        }

        var salida = new List<Requisitos>();
        foreach (var de in datos.desenlaces)
            foreach (var f in de.finales ?? new FinalDatos[0])
            {
                var q = new Requisitos { final = f.id, nombre = f.nombre, desenlace = de.id };
                List<int[]> l;
                if (!porFinal.TryGetValue(f.id, out l)) { salida.Add(q); continue; }
                q.combinaciones = l.Count;
                for (int b = 0; b < lb.Count; b++)
                {
                    bool todasSi = l.All(a => (a[0] & (1 << b)) != 0), todasNo = l.All(a => (a[0] & (1 << b)) == 0);
                    if (todasSi) q.siempreCiertas.Add(lb[b]);
                    if (todasNo) q.siempreFalsas.Add(lb[b]);
                }
                for (int m = 0; m < lm.Count; m++)
                {
                    int min = l.Min(a => a[1 + m]), max = l.Max(a => a[1 + m]);
                    if (min != limites[m].Key || max != limites[m].Value) q.medidas.Add(lm[m] + " " + min + "–" + max);
                }
                var producibles = l.Where(a =>
                {
                    for (int b = 0; b < lb.Count; b++) if ((a[0] & (1 << b)) != 0 && !producible(lb[b])) return false;
                    for (int m = 0; m < lm.Count; m++) { var r = rango(lm[m]); if (a[1 + m] < r.Key || a[1 + m] > r.Value) return false; }
                    return true;
                }).ToList();
                q.combinacionesProducibles = producibles.Count;
                q.alcanzable = producibles.Count > 0;
                foreach (string b in q.siempreCiertas) if (!producible(b)) q.faltan.Add(b);
                salida.Add(q);
            }
        return salida;
    }

    public static KeyValuePair<int, int> LimitesMedida(string m)
    {
        switch (m)
        {
            case "verdad": return new KeyValuePair<int, int>(0, 8);
            case "animo":
            case "exposicion":
            case "lealtad_vertice":
            case "lealtad_gobierno":
            case "lealtad_pueblo": return new KeyValuePair<int, int>(0, 10);
            default: return new KeyValuePair<int, int>(-10, 10);
        }
    }
}
