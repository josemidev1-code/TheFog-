using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using TheFog.Vistas;

// Hilo vistas: prueba del núcleo sin Unity. Lee los JSON de Assets/Resources/Vistas, los valida, comprueba que los
// sonidos existen y compone transiciones (y, cuando existan, vistas) de muchas partidas con estados al azar.
static partial class Program
{
    static readonly JsonSerializerOptions Opciones = new JsonSerializerOptions { IncludeFields = true };
    static int errores;
    static string raiz;

    static void Error(string s) { errores++; Console.WriteLine("  ERROR " + s); }

    static int Main(string[] args)
    {
        int partidas = args.Length > 0 && int.TryParse(args[0], out int n) ? n : 500;
        raiz = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../.."));
        if (!Directory.Exists(Path.Combine(raiz, "Assets"))) raiz = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "../.."));
        string dir = Path.Combine(raiz, "Assets", "Resources", "Vistas");
        Transiciones(dir, partidas);
        Ventana(dir, partidas);
        Calendario(dir, partidas);
        Tele(dir);
        Simples(dir);
        foreach (var extra in Extras) extra(dir, partidas);
        Console.WriteLine(errores == 0 ? "VISTAS BIEN" : errores + " ERRORES");
        return errores == 0 ? 0 : 1;
    }

    /// <summary>Otras pruebas (ventana, calendario, tele), en archivos aparte.</summary>
    static readonly List<Action<string, int>> Extras = new List<Action<string, int>>();

    static T Leer<T>(string archivo) { return JsonSerializer.Deserialize<T>(File.ReadAllText(archivo), Opciones); }

    public static bool ExisteRecurso(string ruta, params string[] ext)
    {
        foreach (string e in ext) if (File.Exists(Path.Combine(raiz, "Assets", "Resources", ruta + e))) return true;
        return false;
    }

    /// <summary>Un estado al azar: día, hora, niebla, ánimo y unas banderas.</summary>
    public static ContextoVista Azar(Random r, int semilla, string[] banderas)
    {
        var ctx = new ContextoVista { semilla = semilla, dia = r.Next(1, 6), niebla = r.Next(0, 6), animo = r.Next(-4, 3) };
        ctx.hora = new[] { "manana", "dia", "tarde", "noche", "madrugada" }[r.Next(5)];
        var activas = new HashSet<string>();
        foreach (string b in banderas) if (r.NextDouble() < 0.3) activas.Add(b);
        ctx.cumple = c => Cumple(ctx, activas, c);
        if (r.NextDouble() < 0.7) ctx.claves.Add("corriente");
        if (r.NextDouble() < 0.5) ctx.claves.Add("cede");
        return ctx;
    }

    /// <summary>Lo mínimo de la gramática del motor para probar: bandera, !bandera, dia, niebla, medida:animo.</summary>
    public static bool Cumple(ContextoVista ctx, HashSet<string> activas, string c)
    {
        if (c.StartsWith("!bandera:")) return !activas.Contains(c.Substring(9));
        if (c.StartsWith("bandera:")) return activas.Contains(c.Substring(8));
        if (c.StartsWith("dia")) return ContextoVista.Comparar(ctx.dia, c.Substring(3));
        if (c.StartsWith("niebla")) return ContextoVista.Comparar(ctx.niebla, c.Substring(6));
        if (c.StartsWith("medida:animo")) return ContextoVista.Comparar(ctx.animo, c.Substring(12));
        if (c == "corriente") return ctx.claves.Contains("corriente");
        if (c == "infectado_suelto") return activas.Contains("infectado_suelto");
        if (c.StartsWith("fase:")) return ctx.hora == c.Substring(5);
        if (activas.Contains(c)) return true;
        return false;
    }

    static void Transiciones(string dir, int partidas)
    {
        Console.WriteLine("== Transiciones en negro (transiciones.json)");
        var d = Leer<DatosTransiciones>(Path.Combine(dir, "transiciones.json"));
        foreach (string e in d.Validar()) Error(e);
        int clips = 0;
        foreach (var t in d.transiciones)
            foreach (var s in t.siempre.Concat(t.variantes.SelectMany(v => v.sonidos)).Concat(t.raros).Concat(new[] { t.relleno }))
                foreach (string c in s.clips)
                {
                    clips++;
                    if (!ExisteRecurso(c, ".wav", ".ogg", ".mp3") && !s.opcional) Error("falta el sonido " + c + " (" + t.id + "/" + s.id + ")");
                }
        var r = new Random(1987);
        var banderas = new[] { "abuelo_con_fred", "luz_porche" };
        int planes = 0, raros = 0, vacios = 0;
        var variantes = new Dictionary<string, HashSet<string>>();
        var firmas = new HashSet<string>();
        for (int p = 0; p < partidas; p++)
        {
            int semilla = r.Next();
            foreach (var t in d.transiciones)
            {
                var ctx = Azar(r, semilla, banderas);
                var plan = GuionNegro.Componer(d, t.id, ctx, r.Next(0, 3));
                planes++;
                if (plan.raro != null) raros++;
                if (plan.golpes.Count == 0) vacios++;
                if (plan.duracion < 1.5f || plan.duracion > 4.01f) Error(t.id + ": dura " + plan.duracion);
                foreach (var g in plan.golpes) if (g.inicio > plan.duracion) Error(t.id + ": un sonido empieza después del final");
                if (!variantes.TryGetValue(t.id, out var hs)) variantes[t.id] = hs = new HashSet<string>();
                hs.Add(plan.variante);
                firmas.Add(plan.Firma());
                // Con el mismo contexto y la misma vez, lo mismo.
                if (GuionNegro.Componer(d, t.id, ctx, 1).Firma() != GuionNegro.Componer(d, t.id, ctx, 1).Firma()) Error(t.id + ": no es determinista");
            }
        }
        double pr = (double)raros / Math.Max(1, planes);
        Console.WriteLine("  " + d.transiciones.Count + " transiciones, " + clips + " clips; " + planes + " negros compuestos, " + firmas.Count
                          + " distintos; con algo que no encaja: " + (pr * 100).ToString("0.0") + " %");
        foreach (var kv in variantes) Console.WriteLine("    " + kv.Key + ": " + string.Join(", ", kv.Value.OrderBy(x => x)));
        if (pr < 0.06 || pr > 0.14) Error("la proporción de negros raros no ronda uno de cada diez: " + pr.ToString("0.000"));
        if (vacios > 0) Error(vacios + " negros sin ningún sonido");
    }
}
