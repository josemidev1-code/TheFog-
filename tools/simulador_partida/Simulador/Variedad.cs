using System;
using System.Collections.Generic;
using System.Linq;
using TheFog.Partida;

// Hilo caminos: medida de la VARIEDAD real de las partidas.
// Tres preguntas distintas, que no hay que mezclar:
//   1. ¿Cuántas partidas son distintas sobre el papel?  (huella completa: cartas + visitantes + decisiones)
//   2. ¿Cuánta de esa variedad la pone la semilla y cuánta el jugador?
//   3. ¿Cuánto se PARECEN dos partidas cualesquiera?   (cartas compartidas, huecos del día que siempre traen lo mismo)
// La cifra que se puede enseñar sin inflar es la 3: la 1 sale enorme con cualquier juego que tenga 30 decisiones.
public static class Variedad
{
    static string Pct(double n, double total) { return (100.0 * n / Math.Max(1, total)).ToString("0.0") + " %"; }

    /// <summary>Número de huellas distintas y «número efectivo» (inverso de Simpson: cuántas partidas igual de
    /// probables darían las mismas repeticiones). Sin ninguna repetición solo se puede dar una cota inferior.</summary>
    public static string Huellas(IEnumerable<string> huellas)
    {
        var grupos = huellas.GroupBy(h => h, StringComparer.Ordinal).Select(g => (long)g.Count()).ToList();
        long n = grupos.Sum();
        long pares = grupos.Sum(k => k * (k - 1) / 2);
        string efectivo = pares > 0
            ? "efectivo ≈ " + Numero(n * (n - 1) / 2.0 / pares)
            : "sin repeticiones: efectivo > " + Numero(n * (double)n / 6.0) + " (95 %)";
        long mayor = grupos.Count > 0 ? grupos.Max() : 0;
        return $"{grupos.Count,6} distintas de {n} · {efectivo} · la más repetida sale {mayor} {(mayor == 1 ? "vez" : "veces")}";
    }

    public static string Numero(double x)
    {
        if (x < 1000) return x.ToString("0.#");
        if (x < 1e6) return (x / 1000).ToString("0.#") + " mil";
        if (x < 1e9) return (x / 1e6).ToString("0.#") + " millones";
        return "10^" + Math.Log10(x).ToString("0.0");
    }

    public static void Informe(CatalogoPartida cat, List<Programa.Resultado> azar, List<Programa.Resultado> fijoPrimera,
                               List<Programa.Resultado> fijoUltima, List<List<Programa.Resultado>> mismaSemilla)
    {
        int n = azar.Count;
        Console.WriteLine("\n==================================================================");
        Console.WriteLine("== VARIEDAD (hilo caminos)");
        Console.WriteLine("==================================================================");

        // ---------------------------------------------------------------- 1. Sobre el papel
        int libres = cat.vecinos.Count(v => !v.siempreSano);
        double repartos = Math.Pow(3, libres) - (cat.Reglas.alMenosUnInfectado ? Math.Pow(2, libres) : 0);
        Console.WriteLine("\n-- 1. Combinaciones sobre el papel (NO es lo que se siente al jugar):");
        Console.WriteLine($"   Reparto inicial de vecinos que decide la semilla: {repartos:0} (3^{libres}{(cat.Reglas.alMenosUnInfectado ? " − 2^" + libres + ", siempre hay un infectado" : "")}; Fred y Elena, sanos siempre)");
        var vistos = azar.Select(r => r.repartoInicial).Distinct().Count();
        Console.WriteLine($"   Repartos iniciales vistos en {n} semillas: {vistos}");
        if (azar.Any(r => r.rasgos.Count > 0))
            Console.WriteLine($"   Combinaciones de rasgos de partida vistas: {azar.Select(r => string.Join("+", r.rasgos)).Distinct().Count()}");
        Console.WriteLine($"   Puntos de decisión por partida: media {azar.Average(r => r.puntosDecision):0.0} (cartas {azar.Average(r => r.decisionesCarta):0.0} + puerta {azar.Average(r => r.decisionesPuerta):0.0}); mín–máx {azar.Min(r => r.puntosDecision)}–{azar.Max(r => r.puntosDecision)}");
        double log = azar.Average(r => r.log10Arbol);
        Console.WriteLine($"   Árbol de decisiones de UNA partida (producto de las opciones que había en cada punto): 10^{log:0.0} de media (mín 10^{azar.Min(r => r.log10Arbol):0.0}, máx 10^{azar.Max(r => r.log10Arbol):0.0})");
        Console.WriteLine($"   Con el reparto inicial: del orden de 10^{log + Math.Log10(repartos):0.0} recorridos teóricos. Es una cifra de papel: casi todos esos recorridos");
        Console.WriteLine("   enseñan las mismas cartas con otra respuesta marcada.");

        // ---------------------------------------------------------------- 2. Huellas
        Console.WriteLine($"\n-- 2. Partidas distintas en {n} semillas, jugador al azar (huellas):");
        Console.WriteLine("   Punto de partida (reparto de vecinos + rasgos): " + Huellas(azar.Select(r => r.repartoInicial + "|" + string.Join("+", r.rasgos))));
        Console.WriteLine("   Completa (cartas + visitantes + decisiones): " + Huellas(azar.Select(r => r.HuellaCompleta)));
        Console.WriteLine("   Secuencia de cartas (qué sale y cuándo):     " + Huellas(azar.Select(r => string.Join(">", r.secCartas))));
        Console.WriteLine("   Conjunto de cartas (qué sale, sin orden):    " + Huellas(azar.Select(r => string.Join(",", r.cartas.OrderBy(x => x, StringComparer.Ordinal)))));
        Console.WriteLine("   Lo que se lee (cada carta con la versión de texto y opciones que tocó, sin orden): " + Huellas(azar.Select(r => string.Join(",", r.textosCarta.OrderBy(x => x, StringComparer.Ordinal)))));
        Console.WriteLine("   Visitantes (quién llama cada noche):         " + Huellas(azar.Select(r => string.Join(">", r.secVisitantes))));
        Console.WriteLine("   Visitantes con las señales que enseñan:      " + Huellas(azar.Select(r => string.Join(">", r.secVisitantesVistos))));
        Console.WriteLine("   Decisiones (qué se contestó, en orden):      " + Huellas(azar.Select(r => string.Join(">", r.secDecisiones))));
        Console.WriteLine("   Cómo acaba (final, quién se fue, quién queda dentro, niebla, pierna, incidente): " + Huellas(azar.Select(r => r.huellaCierre)));
        Console.WriteLine("   «Efectivo» = cuántas partidas igual de probables darían estas mismas repeticiones (inverso de Simpson).");

        Console.WriteLine($"\n-- 3. Lo que pone la SEMILLA sola (mismo jugador en las {n} semillas; toda la diferencia viene de la semilla):");
        Console.WriteLine("   Jugador «primera opción y abre siempre»:");
        Console.WriteLine("     secuencia de cartas: " + Huellas(fijoPrimera.Select(r => string.Join(">", r.secCartas))));
        Console.WriteLine("     conjunto de cartas:  " + Huellas(fijoPrimera.Select(r => string.Join(",", r.cartas.OrderBy(x => x, StringComparer.Ordinal)))));
        Console.WriteLine("     visitantes:          " + Huellas(fijoPrimera.Select(r => string.Join(">", r.secVisitantes))));
        Console.WriteLine("     cómo acaba:          " + Huellas(fijoPrimera.Select(r => r.huellaCierre)));
        Console.WriteLine("   Jugador «última opción y no abre nunca»:");
        Console.WriteLine("     secuencia de cartas: " + Huellas(fijoUltima.Select(r => string.Join(">", r.secCartas))));
        Console.WriteLine("     conjunto de cartas:  " + Huellas(fijoUltima.Select(r => string.Join(",", r.cartas.OrderBy(x => x, StringComparer.Ordinal)))));
        Console.WriteLine("     visitantes:          " + Huellas(fijoUltima.Select(r => string.Join(">", r.secVisitantes))));
        Console.WriteLine("     cómo acaba:          " + Huellas(fijoUltima.Select(r => r.huellaCierre)));

        if (mismaSemilla.Count > 0)
        {
            int m = mismaSemilla[0].Count;
            Console.WriteLine($"\n-- 4. Lo que pone el JUGADOR solo ({mismaSemilla.Count} semillas fijas, {m} jugadores al azar en cada una; media):");
            Console.WriteLine($"     secuencias de cartas distintas: {mismaSemilla.Average(l => l.Select(r => string.Join(">", r.secCartas)).Distinct().Count()):0.0} de {m}");
            Console.WriteLine($"     conjuntos de cartas distintos:  {mismaSemilla.Average(l => l.Select(r => string.Join(",", r.cartas.OrderBy(x => x, StringComparer.Ordinal))).Distinct().Count()):0.0} de {m}");
            Console.WriteLine($"     visitantes distintos:           {mismaSemilla.Average(l => l.Select(r => string.Join(">", r.secVisitantes)).Distinct().Count()):0.0} de {m}");
            Console.WriteLine($"     formas de acabar distintas:     {mismaSemilla.Average(l => l.Select(r => r.huellaCierre).Distinct().Count()):0.0} de {m}");
            Console.WriteLine($"     cartas compartidas entre dos jugadores de la misma semilla (Jaccard): {mismaSemilla.Average(l => Jaccard(l, 300, 7)):0.00}");
        }

        // ---------------------------------------------------------------- 3. Lo que se siente
        Console.WriteLine("\n-- 5. Lo que se siente: cuánto se parecen dos partidas");
        double media = azar.Average(r => r.cartas.Count);
        Console.WriteLine($"   Cartas distintas que ve una partida: media {media:0.0} de {cat.cartas.Count} ({Pct(media, cat.cartas.Count)} del catálogo); mín–máx {azar.Min(r => r.cartas.Count)}–{azar.Max(r => r.cartas.Count)}");
        var frecuencia = cat.cartas.ToDictionary(c => c.id, c => azar.Count(r => r.cartas.Contains(c.id)));
        var fijas = frecuencia.Where(k => k.Value >= 0.95 * n).Select(k => k.Key).OrderBy(x => x, StringComparer.Ordinal).ToList();
        var raras = frecuencia.Where(k => k.Value < 0.05 * n).OrderBy(k => k.Value).ToList();
        var nunca = frecuencia.Where(k => k.Value == 0).Select(k => k.Key).ToList();
        Console.WriteLine($"   Cartas que salen en el 95 % o más de las partidas («fijas»): {fijas.Count} → {string.Join(", ", fijas)}");
        Console.WriteLine($"   Cartas que salen en menos del 5 % («casi nunca»): {raras.Count} → {string.Join(", ", raras.Select(k => k.Key + " (" + Pct(k.Value, n) + ")"))}");
        Console.WriteLine($"   Cartas que no salen nunca: {nunca.Count}{(nunca.Count > 0 ? " → " + string.Join(", ", nunca) : "")}");
        double fijasPorPartida = azar.Average(r => r.cartas.Count(c => fijas.Contains(c)));
        Console.WriteLine($"   De las {media:0.0} cartas de una partida, {fijasPorPartida:0.0} son de las fijas: lo que de verdad cambia son {media - fijasPorPartida:0.0} cartas.");
        double jac = Jaccard(azar, 4000, 11);
        Console.WriteLine($"   Dos partidas cualesquiera comparten el {100 * jac:0} % de sus cartas (Jaccard medio {jac:0.00}; 1 = idénticas, 0 = nada en común).");
        Console.WriteLine($"   Vecinos distintos que llaman en una partida: media {azar.Average(r => r.vecinosVistos.Count):0.0} de {cat.vecinos.Count}");

        Console.WriteLine("\n   Huecos del calendario (día/fase): cuántas cartas distintas pueden caer en cada uno y cuántos contenidos distintos se ven.");
        Console.WriteLine("   hueco        cartas distintas  contenidos distintos  efectivo  lo más frecuente");
        foreach (int dia in Enumerable.Range(1, cat.Reglas.dias))
            foreach (string fase in Gramatica.Fases)
            {
                string clave = dia + "/" + fase;
                var contenidos = azar.Select(r => r.porHueco.TryGetValue(clave, out var l) ? string.Join("+", l) : "(nada)").ToList();
                var sueltas = azar.SelectMany(r => r.porHueco.TryGetValue(clave, out var l) ? l : new List<string>()).Distinct().Count();
                var grupos = contenidos.GroupBy(x => x).OrderByDescending(g => g.Count()).ToList();
                if (sueltas == 0) continue;
                long pares = grupos.Sum(g => (long)g.Count() * (g.Count() - 1) / 2);
                double efectivo = pares > 0 ? n * (n - 1) / 2.0 / pares : n;
                Console.WriteLine($"   d{dia} {fase,-9} {sueltas,10} {grupos.Count,18} {efectivo,13:0.0}     {Pct(grupos[0].Count(), n)} {Corta(grupos[0].Key, 60)}");
            }
        Console.WriteLine("   (efectivo cercano a 1 = ese rato del día es casi siempre igual)");

        // ---------------------------------------------------------------- Matices
        int cartasConMatices = cat.cartas.Count(c => Lista.De(c.matices).Count > 0);
        int totalMatices = cat.cartas.Sum(c => Lista.De(c.matices).Count);
        Console.WriteLine($"\n   Matices de texto: {totalMatices} en {cartasConMatices} cartas. Matices que se han llegado a leer por partida: media {azar.Average(r => r.maticesVistos):0.0}");
        Console.WriteLine($"   Versiones distintas de una misma carta vistas en la muestra (título, texto con matices y opciones que se ofrecen): {azar.SelectMany(r => r.textosCarta).Distinct().Count()} para {cat.cartas.Count} cartas");
        double jacVersiones = JaccardDe(azar, r => r.textosCarta, 4000, 13);
        Console.WriteLine($"   Dos partidas cualesquiera comparten el {100 * jacVersiones:0} % de lo que leen si se cuenta cada versión como distinta (Jaccard medio {jacVersiones:0.00}).");
    }

    /// <summary>Jaccard medio del conjunto de cartas entre pares de partidas elegidos al azar (con semilla fija).</summary>
    public static double Jaccard(List<Programa.Resultado> l, int pares, int semilla)
    {
        return JaccardDe(l, r => r.cartas, pares, semilla);
    }

    public static double JaccardDe(List<Programa.Resultado> l, Func<Programa.Resultado, HashSet<string>> conjunto, int pares, int semilla)
    {
        if (l.Count < 2) return 1;
        var rnd = new Random(semilla);
        double suma = 0;
        for (int i = 0; i < pares; i++)
        {
            int a = rnd.Next(l.Count), b = rnd.Next(l.Count - 1);
            if (b >= a) b++;
            var x = conjunto(l[a]); var y = conjunto(l[b]);
            int comunes = x.Count(c => y.Contains(c));
            int union = x.Count + y.Count - comunes;
            suma += union == 0 ? 1 : comunes / (double)union;
        }
        return suma / pares;
    }

    static string Corta(string s, int n) { return s.Length <= n ? s : s.Substring(0, n - 1) + "…"; }
}
