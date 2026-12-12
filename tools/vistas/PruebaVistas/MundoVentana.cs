using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheFog.Vistas;

// Coordinador, 2/12/2026: prueba del mundo de la ventana (mundo_ventana.json + MundoVentana.cs). Juega muchas partidas
// del prólogo al domingo mirando por la ventana a horas al azar (a veces varias veces seguidas) y comprueba:
//   · que lo que estaba sigue al volver a mirar si no le ha llegado la hora de irse (no desaparece «por la cara»);
//   · que antes del viernes (fase 0) no sale nada de señales, restos ni presencias;
//   · que siempre hay línea y cuántas se repiten;
//   · que guardar (copiar los contadores) y seguir da lo mismo que no guardar;
//   · cuántas miradas tienen algo, por fase, y qué sucesos no salen nunca.
static partial class Program
{
    static Program() { Extras.Add(MundoVentanaPrueba); }

    static Dictionary<string, int> vistosTarde = new Dictionary<string, int>();
    static Dictionary<string, int> ultimaMem = new Dictionary<string, int>();
    static readonly string[] BanderasMundo = { "luz_porche", "anoche_manta_infectado", "fred_manta" };

    static void MundoVentanaPrueba(string dir, int partidas)
    {
        string archivo = Path.Combine(dir, "mundo_ventana.json");
        if (!File.Exists(archivo)) return;
        Console.WriteLine("== El mundo de la ventana (mundo_ventana.json)");
        var d = Leer<DatosMundoVentana>(archivo);
        foreach (string e in d.Validar()) Error(e);
        foreach (var s in d.sucesos)
        {
            if (s.susto != null && !ExisteRecurso(s.susto, ".wav", ".ogg", ".mp3")) Error(s.id + ": falta el susto " + s.susto);
            foreach (var et in s.etapas)
                if (et.susto != null && !ExisteRecurso(et.susto, ".wav", ".ogg", ".mp3")) Error(s.id + ": falta el susto " + et.susto);
        }

        var r = new Random(2026);
        int miradas = 0, sinLinea = 0, repetidas = 0, desaparecidas = 0, pares = 0, sustos = 0;
        var conAlgo = new int[4]; var porFase = new int[4];
        var vistos = new Dictionary<string, int>();
        var tipos = new Dictionary<string, int>();
        int lineasPorPartida = 0;
        for (int p = 0; p < partidas; p++)
        {
            int semilla = r.Next();
            var mem = new Dictionary<string, int>(); ultimaMem = mem;
            var dichas = new HashSet<string>();
            var activas = new HashSet<string>();
            foreach (string b in BanderasMundo) if (r.NextDouble() < 0.4) activas.Add(b);
            // Decisiones de las cartas (ecos) y, a veces, la ventana tapiada entera o a medias.
            foreach (var l in d.ecos) foreach (string c in l.condiciones) if (c.StartsWith("bandera:") && r.NextDouble() < 0.12) activas.Add(c.Substring(8));
            double tabla = r.NextDouble();
            if (tabla < 0.05) activas.Add("ventana_tapiada"); else if (tabla < 0.10) activas.Add("ventana_media");
            int nieblaBase = r.Next(0, 2);
            // Del prólogo (miércoles 22:31) al domingo: unas 30 a 60 miradas, a veces en ráfaga.
            int minuto = 22 * 60 + 31;
            int fin = 5 * 1440 + 6 * 60;
            List<PiezaVisible> antes = null; int minAntes = 0;
            Dictionary<string, int> copia = null; int minutoCopia = -1; string firmaCopia = null;
            while (minuto < fin)
            {
                bool rafaga = r.NextDouble() < 0.35;
                minuto += rafaga ? r.Next(1, 25) : r.Next(40, 260);
                if (minuto >= fin) break;
                bool prologo = minuto < 1440 + 7 * 60;
                int dia = prologo ? 1 : Math.Max(1, (minuto - 7 * 60) / 1440);
                string franja = MundoVentana.Franja(minuto);
                int niebla = Math.Min(5, nieblaBase + (dia - 1) + (r.NextDouble() < 0.3 ? 1 : 0));
                if (franja == "noche" || franja == "madrugada") niebla = Math.Max(niebla, 2);   // decisión de Josemi
                var ctx = new ContextoVista { semilla = semilla, dia = dia, hora = franja, niebla = niebla, animo = -dia / 2 };
                if (prologo) ctx.claves.Add("prologo");
                ctx.claves.Add("corriente");
                if (activas.Contains("luz_porche")) ctx.claves.Add("luz_porche");
                ctx.cumple = c => Cumple(ctx, activas, c);

                // Guardar a mitad: una copia de los contadores sigue igual que el original.
                if (copia == null && minuto > 2 * 1440 && r.NextDouble() < 0.2) { copia = new Dictionary<string, int>(mem); minutoCopia = minuto; }

                var m = MundoVentana.Mirar(d, ctx, minuto, mem);
                if (copia != null && minutoCopia == minuto)
                {
                    var m2 = MundoVentana.Mirar(d, ctx, minuto, copia);
                    if (m2.Firma() != m.Firma()) Error("guardar y cargar cambia la mirada: «" + m.Firma() + "» / «" + m2.Firma() + "»");
                    firmaCopia = m.Firma();
                }
                if (Environment.GetEnvironmentVariable("VM_TRAZA") == "1" && p == 0)
                    Console.WriteLine("   " + new[] { "mié", "jue", "vie", "sáb", "dom", "lun" }[Math.Min(5, minuto / 1440)] + " " + ((minuto % 1440) / 60).ToString("00") + ":" + (minuto % 60).ToString("00") + " n" + niebla + " · " + m.Firma());
                miradas++;
                porFase[m.fase]++;
                if (m.piezas.Count > 0) conAlgo[m.fase]++;
                if (m.susto != null) sustos++;
                if (string.IsNullOrEmpty(m.linea)) sinLinea++;
                else if (!dichas.Add(m.linea)) repetidas++;
                lineasPorPartida++;
                tipos[m.tipo ?? "?"] = tipos.TryGetValue(m.tipo ?? "?", out int t) ? t + 1 : 1;
                foreach (var pz in m.piezas)
                {
                    vistos[pz.suceso] = vistos.TryGetValue(pz.suceso, out int v) ? v + 1 : 1;
                    if (m.fase >= 2) vistosTarde[pz.suceso] = vistosTarde.TryGetValue(pz.suceso, out int vt) ? vt + 1 : 1;
                    var s = d.Suceso(pz.suceso);
                    if (m.fase == 0 && s.faseMin > 0) Error("fase 0 con «" + s.id + "» (fase mínima " + s.faseMin + ")");
                }
                // Lo que se veía hace poco sigue si no le tocaba irse (y si se sigue viendo: la niebla puede taparlo).
                if (antes != null && minuto - minAntes <= 25)
                {
                    pares++;
                    foreach (var pz in antes)
                    {
                        int f = mem.TryGetValue("vm_f_" + pz.suceso, out int ff) ? ff : 0;
                        bool activo = mem.TryGetValue("vm_i_" + pz.suceso, out int ii) && ii > 0 && minuto < f;
                        bool sigue = m.piezas.Any(x => x.suceso == pz.suceso) || m.ocultos.Any(o => o.StartsWith(pz.suceso + "@"));
                        if (activo && !sigue) { desaparecidas++; if (desaparecidas < 4) Error("«" + pz.suceso + "» desaparece sin irse (minuto " + minuto + ")"); }
                    }
                }
                antes = m.piezas; minAntes = minuto;
            }
        }
        Console.WriteLine("  " + partidas + " partidas, " + miradas + " miradas (" + (miradas / Math.Max(1, partidas)) + " por partida), " + sustos + " sustos");
        for (int f = 0; f < 4; f++)
            Console.WriteLine("  fase " + f + ": " + porFase[f] + " miradas, con algo fuera el " + (100.0 * conAlgo[f] / Math.Max(1, porFase[f])).ToString("0") + " %");
        Console.WriteLine("  qué dice: " + string.Join(", ", tipos.OrderByDescending(x => x.Value).Select(x => x.Key + " " + (100.0 * x.Value / miradas).ToString("0") + " %")));
        Console.WriteLine("  líneas repetidas en una misma partida: " + (100.0 * repetidas / Math.Max(1, miradas)).ToString("0.0") + " %; miradas seguidas comprobadas: " + pares);
        var nunca = d.sucesos.Where(s => !vistos.ContainsKey(s.id) && (s.peso > 0 || s.pesos.Any(x => x > 0))).Select(s => s.id).ToList();
        Console.WriteLine("  sucesos vistos alguna vez: " + vistos.Count + " de " + d.sucesos.Count + (nunca.Count > 0 ? "; nunca: " + string.Join(", ", nunca) : ""));
        if (Environment.GetEnvironmentVariable("VM_DEPURAR") == "1")
        {
            var cuenta = new Dictionary<string, int>();
            foreach (var kv in ultimaMem) if (kv.Key.StartsWith("vm_x_")) cuenta[kv.Key] = kv.Value;
            Console.WriteLine("  vm_x en la última partida: " + cuenta.Count + "; idas pendientes: " + ultimaMem.Count(k => k.Key.StartsWith("vm_ida_") && k.Value > 0));
            Console.WriteLine("  fases 2-3, lo que más se ve: " + string.Join(", ", vistosTarde.OrderByDescending(x => x.Value).Take(14).Select(x => x.Key + " " + x.Value)));
            foreach (var l in d.recuerdos) Console.WriteLine("   recuerdo " + l.id + ": " + string.Join(" ", l.condiciones));
        }
        if (sinLinea > 0) Error(sinLinea + " miradas sin línea");
        if (desaparecidas > 0) Error(desaparecidas + " cosas desaparecen sin que les toque irse");
    }
}
