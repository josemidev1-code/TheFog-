using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using TheFog.Partida;

// Hilo caminos: caminos a los finales.
//   - Qué final sale en las partidas simuladas, por tipo de jugador.
//   - Por cuántas RUTAS de decisiones se llega a cada final. Una ruta es «qué decisión puso cada bandera que decide
//     ese final» (y, si el final exige una medida, qué decisiones la subieron).
//   - Análisis estático: qué exige cada final, si hoy hay algo que lo pueda producir y qué banderas no pone nadie.
//   - Eco: banderas que se ponen y nadie lee, y banderas que se leen y nadie pone.
public static class Rutas
{
    static string Pct(double n, double total) { return (100.0 * n / Math.Max(1, total)).ToString("0.0") + " %"; }

    /// <summary>Quién pone cada bandera, quién mueve cada medida y quién lee cada bandera, en todos los datos del juego.</summary>
    public class Mapa
    {
        public readonly Dictionary<string, List<string>> ponen = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        public readonly Dictionary<string, List<string>> quitan = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        public readonly Dictionary<string, List<string>> suben = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        public readonly Dictionary<string, List<string>> leen = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        static void Suma(Dictionary<string, List<string>> d, string clave, string quien)
        {
            List<string> l;
            if (!d.TryGetValue(clave, out l)) d[clave] = l = new List<string>();
            if (!l.Contains(quien)) l.Add(quien);
        }

        public void Efecto(string efecto, string quien)
        {
            foreach (var e in Desenvuelve(efecto))
            {
                if (e.tipo == Gramatica.TipoEfecto.Bandera) Suma(e.quitar ? quitan : ponen, e.nombre, quien);
                else if (e.tipo == Gramatica.TipoEfecto.Medida && e.signo == '+' && e.numero > 0) Suma(suben, e.nombre, quien);
                else if (e.tipo == Gramatica.TipoEfecto.Medida && e.signo == '=') Suma(suben, e.nombre, quien);
            }
        }

        public void Condicion(string condicion, string quien)
        {
            foreach (string b in BanderasLeidas(condicion)) Suma(leen, b, quien);
        }

        public int Productores(string bandera) { List<string> l; return ponen.TryGetValue(bandera, out l) ? l.Count : 0; }
        public List<string> QuienPone(string bandera) { List<string> l; return ponen.TryGetValue(bandera, out l) ? l : new List<string>(); }
        public List<string> QuienSube(string medida) { List<string> l; return suben.TryGetValue(medida, out l) ? l : new List<string>(); }
    }

    /// <summary>El efecto leído (y, si la gramática los tiene, lo que hay dentro de un efecto compuesto).</summary>
    public static List<Gramatica.Efecto> Desenvuelve(string efecto)
    {
        var l = new List<Gramatica.Efecto>();
        Gramatica.Efecto e; string error;
        if (Gramatica.LeerEfecto(efecto, out e, out error)) l.Add(e);
        return l;
    }

    /// <summary>Banderas que mira una condición.</summary>
    public static List<string> BanderasLeidas(string condicion)
    {
        var l = new List<string>();
        Gramatica.Condicion c; string error;
        if (Gramatica.LeerCondicion(condicion, out c, out error) && c.tipo == Gramatica.TipoCondicion.Bandera) l.Add(c.nombre);
        return l;
    }

    public static Mapa Recorre(CatalogoPartida cat, string raiz)
    {
        var m = new Mapa();
        foreach (var c in cat.cartas)
        {
            foreach (string s in Lista.De(c.condiciones)) m.Condicion(s, "carta " + c.id);
            foreach (var mo in Lista.De(c.modificadores)) foreach (string s in Lista.De(mo.condiciones)) m.Condicion(s, "carta " + c.id + " (peso)");
            foreach (var ma in Lista.De(c.matices)) foreach (string s in Lista.De(ma.condiciones)) m.Condicion(s, "carta " + c.id + " (matiz)");
            for (int i = 0; i < Lista.De(c.opciones).Count; i++)
            {
                var o = c.opciones[i];
                string quien = "carta " + c.id + ":" + i + " «" + o.texto + "»";
                foreach (string s in Lista.De(o.condiciones)) m.Condicion(s, "carta " + c.id + " (opción)");
                foreach (string s in Lista.De(o.efectos)) m.Efecto(s, quien);
            }
            RecorreExtras(m, c);
        }
        foreach (var v in cat.vecinos)
        {
            foreach (string s in Lista.De(v.efectosAbrir)) m.Efecto(s, "puerta: abrir a " + v.id);
            foreach (string s in Lista.De(v.efectosManta)) m.Efecto(s, "puerta: manta a " + v.id);
            foreach (string s in Lista.De(v.efectosNoAbrir)) m.Efecto(s, "puerta: no abrir a " + v.id);
            foreach (var se in Lista.De(v.senales))
            {
                if (se.comprobar == null) continue;
                foreach (string s in Lista.De(se.comprobar.condiciones)) m.Condicion(s, "puerta: comprobar a " + v.id);
                foreach (string s in Lista.De(se.comprobar.coste)) m.Efecto(s, "puerta: comprobar a " + v.id);
            }
        }
        // Lo que pone y lee el motor por su cuenta (MotorPartida.ResolverMadrugada, PuertaNoche).
        foreach (string b in new[] { "torre_sin_corriente", "torre_se_paro", "paso_hambre", "hubo_incidente", "daniel_pierna", "daniel_no_fiable", "animo_muy_bajo" })
            m.Efecto("bandera:" + b, "motor (madrugada)");
        foreach (var v in cat.vecinos)
            foreach (string pre in new[] { "incidente_", "se_fue_", "quieto_en_niebla_" })
                m.Efecto("bandera:" + pre + v.id, "motor (madrugada)");
        foreach (var b in MotorPone(cat)) m.Efecto("bandera:" + b.Key, b.Value);
        foreach (string b in new[] { "torre_sin_corriente", "daniel_pierna" }) m.Condicion("bandera:" + b, "motor");
        foreach (var v in cat.vecinos) m.Condicion("bandera:no_viene_" + v.id, "motor (puerta)");
        if (!Texto.Vacio(cat.Reglas.banderaVisitanteExtra)) m.Condicion("bandera:" + cat.Reglas.banderaVisitanteExtra, "motor (puerta)");

        // El resto de datos del juego: diálogos, integración, finales (umbral), y lo que traigan otros hilos.
        string recursos = Path.Combine(raiz, "Assets", "Resources");
        foreach (string f in Directory.GetFiles(recursos, "*.json", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal))
        {
            string rel = f.Substring(recursos.Length + 1).Replace('\\', '/');
            if (rel.StartsWith("Cartas/") || rel.StartsWith("Vecinos/")) continue;
            try
            {
                using (var doc = JsonDocument.Parse(File.ReadAllText(f))) Camina(doc.RootElement, "", rel, m);
            }
            catch (JsonException) { }
        }
        return m;
    }

    /// <summary>Banderas que pone el motor con las extensiones del hilo caminos (se rellena al ampliar el motor).</summary>
    static IEnumerable<KeyValuePair<string, string>> MotorPone(CatalogoPartida cat)
    {
        yield break;
    }

    /// <summary>Campos de carta que añade el hilo caminos (variantes). Se rellena al ampliar el motor.</summary>
    static void RecorreExtras(Mapa m, CartaDatos c)
    {
    }

    static void Camina(JsonElement e, string clave, string archivo, Mapa m)
    {
        switch (e.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var p in e.EnumerateObject()) Camina(p.Value, p.Name, archivo, m);
                break;
            case JsonValueKind.Array:
                string k = clave.ToLowerInvariant();
                bool efectos = k.Contains("efecto") || k.Contains("coste");
                bool condiciones = k.Contains("condicion") || k == "todas";
                foreach (var x in e.EnumerateArray())
                {
                    if (x.ValueKind == JsonValueKind.String)
                    {
                        if (efectos) m.Efecto(x.GetString(), archivo);
                        else if (condiciones) m.Condicion(x.GetString(), archivo);
                    }
                    else Camina(x, clave, archivo, m);
                }
                break;
        }
    }

    // ------------------------------------------------------------ Informe

    public static void Informe(CatalogoPartida cat, Finales fin, string raiz, List<KeyValuePair<string, List<Programa.Resultado>>> porJugador)
    {
        var mapa = Recorre(cat, raiz);
        var todas = porJugador.SelectMany(k => k.Value).ToList();
        int n = porJugador[0].Value.Count;

        Console.WriteLine("\n==================================================================");
        Console.WriteLine("== FINALES Y RUTAS (hilo caminos) · condiciones de " + fin.origen);
        Console.WriteLine("==================================================================");

        // ---------------------------------------------------------------- 1. Qué final sale
        Console.WriteLine($"\n-- 1. Qué final sale, por tipo de jugador ({n} partidas cada uno; el final se elige con el estado del lunes 16):");
        Console.WriteLine("   final  " + "nombre".PadRight(26) + string.Join("", porJugador.Select(k => k.Key.PadLeft(11))));
        var filas = fin.TodosLosFinales().Select(f => new KeyValuePair<string, string>(f.id, f.nombre)).ToList();
        foreach (var p in fin.datos.perdiciones ?? new PerdicionDatos[0]) filas.Add(new KeyValuePair<string, string>(p.id, p.nombre + " (perdición)"));
        foreach (var f in filas)
            Console.WriteLine("   " + f.Key.PadRight(6) + " " + Corta(f.Value, 25).PadRight(26) + string.Join("", porJugador.Select(k => Pct(k.Value.Count(r => r.final == f.Key), k.Value.Count).PadLeft(11))));
        var alcanzados = todas.Where(r => r.final != null).Select(r => r.final).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
        int veinte = fin.TodosLosFinales().Count();
        Console.WriteLine($"   Finales alcanzados entre todos los jugadores: {alcanzados.Count(x => !x.StartsWith("P"))} de {veinte} ({string.Join(", ", alcanzados)})");

        // ---------------------------------------------------------------- 2. Rutas
        var estatico = fin.AnalisisEstatico(b => mapa.Productores(b) > 0, m =>
        {
            var v = todas.Select(r => r.medidaFinal.TryGetValue(m, out int x) ? x : 0).ToList();
            return new KeyValuePair<int, int>(v.Min(), v.Max());
        });
        var decisivas = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var q in estatico) { foreach (string b in q.siempreCiertas) decisivas.Add(b); foreach (string b in q.siempreFalsas) decisivas.Add(b); }
        foreach (var d in fin.datos.desenlaces)
        {
            foreach (var al in d.alternativas ?? new AlternativaDatos[0]) foreach (string s in al.todas ?? new string[0]) foreach (string b in BanderasLeidas(s)) decisivas.Add(b);
            foreach (var f in d.finales ?? new FinalDatos[0]) foreach (string s in f.condiciones ?? new string[0]) foreach (string b in BanderasLeidas(s)) decisivas.Add(b);
        }

        Console.WriteLine($"\n-- 2. Rutas por final (todas las partidas simuladas juntas: {todas.Count}).");
        Console.WriteLine("   Ruta = qué decisión puso cada bandera de las que deciden el final (" + string.Join(", ", decisivas) + ")");
        Console.WriteLine("   y, si el final exige una medida, qué decisiones la subieron (ruta amplia).");
        Console.WriteLine("   final  partidas   rutas  rutas amplias  ¿la decide una sola decisión?");
        int conTres = 0, conUnaODos = 0, sinNinguna = 0;
        foreach (var q in estatico)
        {
            var suyas = todas.Where(r => r.final == q.final).ToList();
            if (suyas.Count == 0) { sinNinguna++; Console.WriteLine($"   {q.final,-6} {0,8}       0              0  no se alcanza en la simulación"); continue; }
            var medidas = q.medidas.Select(x => x.Split(' ')[0]).ToList();
            var estrictas = suyas.GroupBy(r => Ruta(r, decisivas, null)).OrderByDescending(g => g.Count()).ToList();
            var amplias = suyas.Select(r => Ruta(r, decisivas, medidas)).Distinct().Count();
            if (estrictas.Count >= 3) conTres++; else conUnaODos++;
            var unicas = new List<string>();
            foreach (string b in decisivas)
            {
                if (!suyas.All(r => r.banderasFin.Contains(b))) continue;
                var fuentes = suyas.Select(r => r.origen.TryGetValue(b, out string o) ? o : "?").Distinct().ToList();
                if (fuentes.Count == 1) unicas.Add(b + " ← " + fuentes[0]);
            }
            string aviso = estrictas.Count == 1 && estrictas[0].Key.Length == 0
                ? "ninguna: es el final por defecto, nada lo abre ni lo cierra"
                : (unicas.Count > 0 ? "SÍ: " + string.Join("; ", unicas) : "no");
            Console.WriteLine($"   {q.final,-6} {suyas.Count,8} {estrictas.Count,7} {amplias,14}  {aviso}");
            foreach (var g in estrictas.Take(3))
                if (g.Key.Length > 0) Console.WriteLine($"            {Pct(g.Count(), suyas.Count),7}  {Corta(g.Key, 150)}");
        }
        Console.WriteLine($"   RESUMEN: finales con 3 rutas o más: {conTres} de {veinte} · con 1 o 2: {conUnaODos} · sin ninguna: {sinNinguna}");

        // ---------------------------------------------------------------- 3. Estático
        Console.WriteLine("\n-- 3. Qué exige cada final (contando que no gane antes otro de más prioridad) y si hoy hay quien lo produzca:");
        foreach (var q in estatico)
        {
            string exige = q.siempreCiertas.Count > 0 ? string.Join(", ", q.siempreCiertas.Select(b => b + "[" + mapa.Productores(b) + "]")) : "—";
            string impide = q.siempreFalsas.Count > 0 ? string.Join(", ", q.siempreFalsas) : "—";
            string medidas = q.medidas.Count > 0 ? string.Join(", ", q.medidas) : "—";
            string veredicto = q.combinaciones == 0 ? "IMPOSIBLE (ninguna combinación de banderas lo da)"
                : (q.alcanzable ? "se puede producir" : "INALCANZABLE HOY" + (q.faltan.Count > 0 ? ": nadie pone " + string.Join(", ", q.faltan) : ": ninguna combinación producible"));
            Console.WriteLine($"   {q.final,-4} {Corta("«" + q.nombre + "»", 28),-28} exige: {exige} · sin: {impide} · medidas: {medidas}");
            Console.WriteLine($"        → {veredicto}");
        }
        Console.WriteLine("   (entre corchetes, cuántas decisiones o sucesos distintos pueden poner esa bandera hoy; 0 = nadie)");
        Console.WriteLine($"   RESUMEN ESTÁTICO: se pueden producir {estatico.Count(q => q.alcanzable)} de {veinte}; inalcanzables hoy {estatico.Count(q => !q.alcanzable)}");

        // ---------------------------------------------------------------- 4. Banderas y medidas de los finales
        Console.WriteLine("\n-- 4. Lo que leen los finales (desenlaces, variantes, perdición, umbral, cintas, epílogo) y quién lo pone hoy:");
        var atomos = fin.Atomos();
        foreach (var a in atomos.Values.Where(x => x.bandera != null).OrderBy(x => mapa.Productores(x.bandera)).ThenBy(x => x.bandera, StringComparer.Ordinal))
        {
            var quien = mapa.QuienPone(a.bandera);
            string lista = quien.Count == 0 ? "NADIE LA PONE" : string.Join(" | ", quien.Take(4).Select(x => Corta(x, 60))) + (quien.Count > 4 ? " (+" + (quien.Count - 4) + ")" : "");
            Console.WriteLine($"   {a.bandera,-30} [{quien.Count}] leída en: {string.Join(", ", a.dondeSeLee)}");
            Console.WriteLine($"        ← {lista}");
        }
        foreach (var a in atomos.Values.Where(x => x.medida != null).OrderBy(x => x.medida, StringComparer.Ordinal))
        {
            string extra = "";
            if (a.medida.StartsWith("medida:"))
            {
                string m = a.medida.Substring(7);
                var v = todas.Select(r => r.medidaFinal.TryGetValue(m, out int x) ? x : 0).ToList();
                extra = $" · la suben {mapa.QuienSube(m).Count} decisiones o sucesos · en la simulación acaba entre {v.Min()} y {v.Max()} (media {v.Average():0.0})";
            }
            Console.WriteLine($"   {a.medida,-30} condiciones: {string.Join("  ", a.textos)}{extra}");
        }
        var sinProductor = atomos.Values.Where(x => x.bandera != null && mapa.Productores(x.bandera) == 0).Select(x => x.bandera).ToList();
        Console.WriteLine($"   RESUMEN: los finales leen {atomos.Values.Count(x => x.bandera != null)} banderas; {sinProductor.Count} no las pone nadie.");

        // ---------------------------------------------------------------- 5. Perdición y umbral
        Console.WriteLine("\n-- 5. Perdición y umbral:");
        foreach (var p in fin.datos.perdiciones ?? new PerdicionDatos[0])
            Console.WriteLine($"   {p.id} «{p.nombre}»: " + string.Join(" · ", porJugador.Select(k => k.Key + " " + Pct(k.Value.Count(r => r.perdicion == p.id), k.Value.Count)))
                              + (p.id == "P4" ? "  (solo sale de la escena del umbral; no se simula la decisión)" : ""));
        Console.WriteLine("   Noches en que la escena del umbral podría aparecer (alguna vez en la partida): " + string.Join(" · ", porJugador.Select(k => k.Key + " " + Pct(k.Value.Count(r => r.umbralPosible), k.Value.Count))));

        // ---------------------------------------------------------------- 6. Epílogo
        Console.WriteLine("\n-- 6. Tarjetas de epílogo (una por personaje; gana la primera que cumple):");
        foreach (var p in fin.datos.epilogo ?? new PersonajeDatos[0])
        {
            int total = (p.tarjetas ?? new TarjetaDatos[0]).Length;
            var vistas = new SortedDictionary<int, int>();
            foreach (var r in todas)
            {
                foreach (string t in r.tarjetas.Split(','))
                    if (t.StartsWith(p.id) && int.TryParse(t.Substring(p.id.Length), out int i)) { vistas.TryGetValue(i, out int c); vistas[i] = c + 1; }
            }
            Console.WriteLine($"   {p.id,-8} {vistas.Count(k => k.Key >= 0)} de {total} tarjetas alcanzadas → " + string.Join(", ", vistas.Select(k => "#" + k.Key + " " + Pct(k.Value, todas.Count))));
        }
        Console.WriteLine($"   Combinaciones distintas de final + tarjetas vistas: {todas.Select(r => r.final + "/" + r.tarjetas).Distinct().Count()}");

        // ---------------------------------------------------------------- 7. Eco
        Console.WriteLine("\n-- 7. Eco de las decisiones en los datos (cartas, vecinos, diálogos, integración, finales):");
        var sinEco = mapa.ponen.Keys.Where(b => !mapa.leen.ContainsKey(b)).OrderBy(x => x, StringComparer.Ordinal).ToList();
        var sinPoner = mapa.leen.Keys.Where(b => !mapa.ponen.ContainsKey(b)).OrderBy(x => x, StringComparer.Ordinal).ToList();
        Console.WriteLine($"   Banderas que alguien pone: {mapa.ponen.Count} · que alguien lee: {mapa.leen.Count}");
        Console.WriteLine($"   Se ponen y NADIE las lee ({sinEco.Count}): {string.Join(", ", sinEco)}");
        Console.WriteLine($"   Se leen y NADIE las pone ({sinPoner.Count}): {string.Join(", ", sinPoner)}");
    }

    /// <summary>La ruta de una partida: «bandera←quién la puso» de las banderas decisivas que acabaron puestas.</summary>
    static string Ruta(Programa.Resultado r, IEnumerable<string> decisivas, List<string> medidas)
    {
        var partes = new List<string>();
        foreach (string b in decisivas)
            if (r.banderasFin.Contains(b)) partes.Add(b + "←" + (r.origen.TryGetValue(b, out string o) ? o : "?"));
        if (medidas != null)
            foreach (string m in medidas)
                if (r.aportes.TryGetValue(m, out var l)) partes.Add(m + "↑{" + string.Join(",", l.Distinct().OrderBy(x => x, StringComparer.Ordinal)) + "}");
        return string.Join(" · ", partes);
    }

    static string Corta(string s, int n) { return s == null ? "" : (s.Length <= n ? s : s.Substring(0, n - 1) + "…"); }
}
