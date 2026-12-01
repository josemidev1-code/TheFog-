using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using TheFog.Vistas;

// Hilo vistas: prueba de la tele. Todas las horas, canales, días, nieblas y con o sin corriente tienen programa; la voz
// del canal 5 solo en la Segunda con niebla 3 o más; la noticia del día sale de las cartas tele_dia y tele_dia_resto.
static partial class Program
{
    class MatizJson { public List<string> condiciones = new List<string>(); public string texto; }
    class CartaJson { public string id; public List<MatizJson> matices = new List<MatizJson>(); }

    static void Tele(string dir)
    {
        Console.WriteLine("== La tele (tele.json)");
        var d = Leer<DatosTele>(Path.Combine(dir, "tele.json"));
        foreach (string e in d.Validar()) Error(e);
        string cartas = Path.Combine(raiz, "Assets", "Resources", "Cartas");
        var cache = new Dictionary<string, CartaJson>();
        Func<string, IList<KeyValuePair<IList<string>, string>>> matices = id =>
        {
            if (!cache.TryGetValue(id, out var c))
            {
                string f = Path.Combine(cartas, id + ".json");
                c = File.Exists(f) ? JsonSerializer.Deserialize<CartaJson>(File.ReadAllText(f), Opciones) : null;
                cache[id] = c;
            }
            return c?.matices.Select(m => new KeyValuePair<IList<string>, string>(m.condiciones, m.texto)).ToList();
        };
        var vistos = new HashSet<string>();
        int voz = 0;
        foreach (string hora in new[] { "manana", "dia", "tarde", "noche", "madrugada" })
            foreach (string canal in d.ruleta.Distinct())
                for (int dia = 1; dia <= 3; dia++)
                    for (int niebla = 0; niebla <= 5; niebla++)
                        foreach (bool corriente in new[] { true, false })
                            foreach (bool oida in new[] { false, true })
                            {
                                var ctx = new ContextoVista { semilla = 7, dia = dia, hora = hora, niebla = niebla };
                                if (corriente) ctx.claves.Add("corriente");
                                var act = new HashSet<string> { "rasgo:caso_tele==ganado" };
                                if (oida) act.Add("tele_voz_canal5");
                                ctx.cumple = c => Cumple(ctx, act, c);
                                var p = ProgramacionTele.Elegir(d, canal, ctx);
                                if (p == null) { Error("sin programa: " + canal + " " + hora + " día " + dia); continue; }
                                vistos.Add(p.id);
                                if (!corriente && !p.apagada) Error("sin corriente y la tele encendida: " + p.id);
                                if (p.id == "voz_canal5") { voz++; if (canal != "segunda" || niebla < 3 || oida) Error("la voz del canal 5 donde no toca"); }
                                if (niebla >= 3 && corriente && p.imagen != d.nieve) Error("con niebla " + niebla + " se ve " + p.id);
                                if (p.rotuloDeCartas && corriente && niebla < 3)
                                {
                                    string r = ProgramacionTele.Rotulo(d, ctx, matices);
                                    if (string.IsNullOrEmpty(r)) Error("sin rótulo: " + p.id + " día " + dia);
                                    else vistos.Add("«" + r + "»");
                                }
                            }
        // Los ecos del sábado mandan sobre el resto.
        var cs = new ContextoVista { dia = 3, hora = "manana" };
        var a = new HashSet<string> { "pilar_salio", "rasgo:caso_tele==nube" };
        cs.cumple = c => Cumple(cs, a, c);
        string eco = ProgramacionTele.Rotulo(d, cs, matices);
        if (eco == null || !eco.Contains("Zamora")) Error("el sábado, con pilar_salio, el rótulo no es el de Zamora: " + eco);
        Console.WriteLine("  Programas que salen: " + string.Join(", ", vistos.Where(x => !x.StartsWith("«")).OrderBy(x => x)));
        Console.WriteLine("  Rótulos: " + string.Join(" | ", vistos.Where(x => x.StartsWith("«")).OrderBy(x => x)));
        if (voz == 0) Error("la voz del canal 5 no sale nunca");
        foreach (var p in d.programas) if (p.condiciones.Count > 0 && !vistos.Contains(p.id)) Error("programa que no sale nunca: " + p.id);
        foreach (var p in d.programas)
            if (!string.IsNullOrEmpty(p.bucle) && !ExisteRecurso(p.bucle, ".wav", ".ogg")) Error("falta el sonido " + p.bucle);
        if (!ExisteRecurso(d.golpeRuleta, ".wav", ".ogg")) Error("falta el sonido " + d.golpeRuleta);
    }
}
