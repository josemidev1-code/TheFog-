using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using TheFog.Fauna;
using TheFog.Vistas;

// Hilo fauna: lo que se puede comprobar de la vida del lugar sin Unity. Sale con 1 si algo falla.
static class Program
{
    static int fallos;
    static string raiz;

    static void Falla(string m) { fallos++; if (fallos <= 40) Console.WriteLine("  FALLO: " + m); }

    static int Main(string[] args)
    {
        int semillas = args.Length > 0 && int.TryParse(args[0], out int n) ? n : 200;
        raiz = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../.."));
        if (!File.Exists(Path.Combine(raiz, "Assets/Resources/Fauna/fauna.json")))
            raiz = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "../.."));
        var cfg = Cargar();
        if (cfg == null) return 1;

        Console.WriteLine("== 1. Datos (fauna.json)");
        var errores = cfg.Validar();
        foreach (var e in errores) Falla(e);
        Console.WriteLine(errores.Count == 0 ? "  sin errores" : "  " + errores.Count + " errores");

        Console.WriteLine("== 2. Clips: los que hay y los que faltan");
        var existe = Clips(cfg);

        Console.WriteLine("== 3. Qué suena en cada lugar y hora (30 min, semilla 1)");
        Paisaje(cfg, existe);

        Console.WriteLine("== 4. Calla: hueco, cazador, niebla; vuelve tarde; nunca dos iguales; el aullido una vez");
        Calla(cfg, semillas);

        Console.WriteLine("== 5. Sombras: frecuencia por semilla y la ambigua");
        Frecuencia(cfg, semillas);

        Console.WriteLine("== 6. Sombras: nunca se acercan, nunca a menos de 25 m, se van si Daniel va hacia ellas");
        Comportamiento(cfg, semillas);

        Console.WriteLine("== 7. Ventana: animales del claro, la línea del corzo, el claro levantado, la noche sin nada");
        Ventana(cfg, semillas);

        Console.WriteLine("== 8. Siluetas dibujadas (tools/fauna/siluetas.png)");
        Dibujar();

        Console.WriteLine(fallos == 0 ? "FAUNA BIEN" : "FAUNA MAL: " + fallos + " fallos");
        return fallos == 0 ? 0 : 1;
    }

    static ConfigFauna Cargar()
    {
        string ruta = Path.Combine(raiz, "Assets/Resources/Fauna/fauna.json");
        try
        {
            var op = new JsonSerializerOptions { IncludeFields = true, ReadCommentHandling = JsonCommentHandling.Skip };
            return JsonSerializer.Deserialize<ConfigFauna>(File.ReadAllText(ruta), op);
        }
        catch (Exception x) { Console.WriteLine("No puedo leer " + ruta + ": " + x.Message); return null; }
    }

    // ------------------------------------------------------------------ 2. clips

    static bool ExisteClip(string ruta)
    {
        string b = Path.Combine(raiz, "Assets/Resources", ruta);
        foreach (string ext in new[] { ".wav", ".ogg", ".mp3", ".aif" })
        {
            if (File.Exists(b + ext)) return true;
            for (int i = 1; i <= 9; i++) if (File.Exists(b + "_" + i + ext)) return true;
        }
        return false;
    }

    static HashSet<string> Clips(ConfigFauna cfg)
    {
        var con = new HashSet<string>();
        var faltan = new SortedDictionary<string, List<string>>();
        foreach (var s in cfg.sonido.sonidos)
        {
            bool alguno = false;
            foreach (var c in s.clips)
            {
                if (ExisteClip(c)) alguno = true;
                else { if (!faltan.ContainsKey(c)) faltan[c] = new List<string>(); faltan[c].Add(s.id); }
            }
            if (alguno) con.Add(s.id);
        }
        Console.WriteLine("  Suenan ya (" + con.Count + "/" + cfg.sonido.sonidos.Count + "): " + string.Join(", ", con.OrderBy(x => x)));
        Console.WriteLine("  Faltan " + faltan.Count + " clips (mudos hasta que existan):");
        foreach (var kv in faltan) Console.WriteLine("    " + kv.Key + "_1… ← " + string.Join(", ", kv.Value));
        return con;
    }

    // ------------------------------------------------------------------ 3. paisaje

    static readonly string[] Lugares = { "cabana", "bosque", "torre", "valdara" };
    static readonly string[] Horas = { "manana", "dia", "tarde", "noche", "madrugada" };

    static void Paisaje(ConfigFauna cfg, HashSet<string> existe)
    {
        foreach (string lugar in Lugares)
            foreach (int niebla in new[] { 1, 3 })
                foreach (string hora in Horas)
                {
                    if (hora == "dia" || hora == "madrugada") continue;          // como mañana y noche: no se repite en la tabla
                    var todo = Simular(cfg, 1, lugar, hora, niebla, 3, 1800, null, s => true);
                    var ya = Simular(cfg, 1, lugar, hora, niebla, 3, 1800, null, s => existe.Contains(s.id));
                    string txt = todo.Count == 0 ? "nada" : string.Join(", ", todo.GroupBy(x => x).OrderByDescending(g => g.Count()).Select(g => g.Key + "×" + g.Count()));
                    Console.WriteLine(string.Format("  {0,-8} {1,-9} niebla {2}: {3,3} sonidos ({4,2} con los clips de hoy) · {5}", lugar, hora, niebla, todo.Count, ya.Count, txt));
                    // Reglas de la tabla de FAUNA.md
                    if (niebla >= 3)
                    {
                        foreach (string id in todo)
                            if (!cfg.sonido.sonidos.First(s => s.id == id).conNieblaAlta) Falla(lugar + " " + hora + " niebla 3: suena " + id);
                        if ((lugar == "bosque" || lugar == "valdara") && todo.Count > 0) Falla(lugar + " con niebla 3 debería ser nada");
                    }
                    else
                    {
                        if (todo.Count == 0) Falla(lugar + " " + hora + " sin ningún sonido de vida");
                        foreach (string id in todo) if (cfg.sonido.sonidos.First(s => s.id == id).soloNieblaAlta) Falla(lugar + " " + hora + " niebla " + niebla + ": suena " + id + " (solo con niebla alta)");
                    }
                }
    }

    /// <summary>Simula «segundos» con el contexto fijo. alterar(t, ctx) cambia el contexto en cada paso.</summary>
    static List<string> Simular(ConfigFauna cfg, int semilla, string lugar, string hora, int niebla, int dia, double segundos,
                                Action<double, ContextoVida> alterar, Func<SonidoVida, bool> clips, List<double> tiempos = null)
    {
        var n = new NucleoVida(cfg.sonido, semilla) { TieneClips = clips };
        var hechas = new HashSet<string>();
        n.UnaVezHecha = id => hechas.Contains(id);
        n.ApuntarUnaVez = id => hechas.Add(id);
        var c = new ContextoVida { lugar = lugar, hora = hora, niebla = niebla, dia = dia };
        var l = new List<string>();
        for (double t = 0; t < segundos; t += 0.25)
        {
            alterar?.Invoke(t, c);
            var e = n.Actualizar(t, c);
            if (e != null) { l.Add(e.sonido.id); tiempos?.Add(t); }
        }
        return l;
    }

    // ------------------------------------------------------------------ 4. calla

    static void Calla(ConfigFauna cfg, int semillas)
    {
        int huecos = 0, cazadores = 0, aullidos = 0, partidasConAullido = 0, total = 0;
        double minVuelta = double.MaxValue;
        for (int s = 1; s <= semillas; s++)
        {
            foreach (string lugar in Lugares)
            {
                // Media hora de noche con un hueco de 10 s cada 3 minutos y un cazador cerca de 600 a 720 s.
                var tiempos = new List<double>();
                double finCausa = -1;
                var sonados = Simular(cfg, s, lugar, s % 2 == 0 ? "noche" : "tarde", 1, 3, 1800, (t, c) =>
                {
                    bool hueco = (t % 180) >= 120 && (t % 180) < 130;
                    bool caz = t >= 600 && t < 720;
                    if ((c.enHueco && !hueco) || (c.cazaCerca && !caz)) finCausa = t;
                    c.enHueco = hueco; c.cazaCerca = caz;
                }, x => true, tiempos);
                total += sonados.Count;
                for (int i = 0; i < sonados.Count; i++)
                {
                    double t = tiempos[i];
                    if ((t % 180) >= 120 && (t % 180) < 130) { huecos++; Falla("suena " + sonados[i] + " en un hueco (t=" + t + ")"); }
                    if (t >= 600 && t < 720) { cazadores++; Falla("suena " + sonados[i] + " con un cazador cerca (t=" + t + ")"); }
                    // Tras el cazador (720) y tras cada hueco (130 + 180k): la vida tarda en volver.
                    double desde = t >= 720 ? t - 720 : double.MaxValue;
                    double k = (t - 130) % 180;
                    if (t > 130 && k >= 0 && k < 120) desde = Math.Min(desde, k);
                    if (desde < cfg.sonido.vueltaMin - 0.01) Falla(lugar + ": vuelve a sonar " + desde.ToString("0.0") + " s después (mínimo " + cfg.sonido.vueltaMin + ")");
                    if (desde < minVuelta) minVuelta = desde;
                    if (i > 0 && sonados[i] == sonados[i - 1]) Falla("dos iguales seguidos: " + sonados[i]);
                }
                // Memoria por id.
                var ultimo = new Dictionary<string, double>();
                for (int i = 0; i < sonados.Count; i++)
                {
                    var def = cfg.sonido.sonidos.First(x => x.id == sonados[i]);
                    if (ultimo.TryGetValue(sonados[i], out double u) && tiempos[i] - u < def.memoria) Falla(sonados[i] + " repite antes de su memoria");
                    ultimo[sonados[i]] = tiempos[i];
                }
            }
            // El aullido lejano: dos horas de noche en el bosque, una vez por partida como mucho.
            var noche = Simular(cfg, s, "bosque", "noche", 1, 3, 7200, null, x => true);
            int a = noche.Count(x => x == "aullido_lejano");
            aullidos += a;
            if (a > 0) partidasConAullido++;
            if (a > 1) Falla("el aullido suena " + a + " veces en una partida");
            // Niebla que baja: tarda en volver.
            var tn = new List<double>();
            var trasNiebla = Simular(cfg, s, "bosque", "tarde", 4, 2, 600, (t, c) => c.niebla = t < 300 ? 4 : 1, x => true, tn);
            foreach (double t in tn) if (t < 300 + cfg.sonido.vueltaMin - 0.01) Falla("bosque con niebla 4 (o recién bajada) suena a los " + t + " s");
        }
        Console.WriteLine("  " + semillas + " partidas × 4 lugares × 30 min: " + total + " sonidos de vida, " + huecos + " en un hueco, " + cazadores + " con cazador cerca");
        Console.WriteLine("  Lo más pronto que vuelve tras callar: " + minVuelta.ToString("0") + " s (mínimo " + cfg.sonido.vueltaMin + ")");
        Console.WriteLine("  Aullido lejano: en " + partidasConAullido + " de " + semillas + " partidas (2 h de noche en el bosque), nunca dos");
        // Media por minuto en cada lugar (para juzgar si es mucho).
        foreach (string lugar in Lugares)
            foreach (string hora in new[] { "manana", "tarde", "noche" })
            {
                double sum = 0;
                for (int s = 1; s <= Math.Min(semillas, 60); s++) sum += Simular(cfg, s, lugar, hora, 1, 3, 1800, null, x => true).Count;
                Console.Write(string.Format("  {0}/{1}: {2:0.0}/min", lugar, hora, sum / Math.Min(semillas, 60) / 30.0));
            }
        Console.WriteLine();
    }

    // ------------------------------------------------------------------ 5. frecuencia de sombras

    static void Frecuencia(ConfigFauna cfg, int semillas)
    {
        var casos = new[]
        {
            ("cabana", "manana", 1, 1), ("bosque", "tarde", 2, 1), ("cabana", "noche", 1, 1), ("bosque", "noche", 2, 3),
            ("cabana", "noche", 3, 3), ("bosque", "noche", 2, 1), ("torre", "tarde", 1, 2), ("valdara", "tarde", 1, 2), ("bosque", "tarde", 0, 2),
        };
        foreach (var (lugar, hora, niebla, dia) in casos)
        {
            int ap = 0, amb = 0;
            var porAnimal = new Dictionary<string, int>();
            for (int s = 1; s <= semillas; s++)
            {
                var plan = new PlanSiluetas(cfg.siluetas);
                var hechas = new HashSet<string>();
                plan.UnaVezHecha = id => hechas.Contains(id);
                plan.ApuntarUnaVez = id => hechas.Add(id);
                var c = new ContextoSiluetas { lugar = lugar, hora = hora, niebla = niebla, dia = dia, fuera = true, andando = true, semilla = s * 97 };
                for (double t = 0; t < 3600; t += 0.5)
                {
                    var a = plan.Actualizar(t, c);
                    if (a == null) continue;
                    ap++;
                    if (a.ambigua) amb++;
                    porAnimal[a.animal.id] = porAnimal.TryGetValue(a.animal.id, out int k) ? k + 1 : 1;
                    if (a.ambigua && !(dia >= cfg.siluetas.ambiguaDiaMin && (hora == "noche" || hora == "madrugada") && niebla >= cfg.siluetas.ambiguaNieblaMin))
                        Falla("ambigua fuera de su momento: " + lugar + " " + hora + " niebla " + niebla + " día " + dia);
                    if (!a.ambigua && (niebla < cfg.siluetas.nieblaMin || niebla > cfg.siluetas.nieblaMax)) Falla("animal de verdad con niebla " + niebla);
                    if (!a.ambigua && !a.animal.horas.Contains(hora)) Falla(a.animal.id + " fuera de su hora (" + hora + ")");
                    if (a.distancia < cfg.siluetas.distanciaMinima) Falla("aparece a " + a.distancia + " m");
                }
            }
            double porHora = ap / (double)semillas;
            Console.WriteLine(string.Format("  {0,-7} {1,-7} niebla {2} día {3}: {4:0.00} por hora ({5:0.00} ambiguas) · {6}", lugar, hora, niebla, dia, porHora, amb / (double)semillas,
                porAnimal.Count == 0 ? "—" : string.Join(", ", porAnimal.OrderByDescending(kv => kv.Value).Select(kv => kv.Key + " " + (kv.Value / (double)semillas).ToString("0.00")))));
            if ((lugar == "torre" || lugar == "valdara") && ap > 0) Falla("sombras en " + lugar);
            if (porHora > 20) Falla("demasiadas sombras: " + porHora.ToString("0.0") + " por hora");
            if ((lugar == "cabana" || lugar == "bosque") && niebla >= 1 && niebla <= 2 && porHora < 2) Falla("casi nunca hay sombras en " + lugar + " " + hora);
        }
        // Dentro, con cazador o en hueco: nada.
        var p2 = new PlanSiluetas(cfg.siluetas);
        for (double t = 0; t < 3600; t += 0.5)
        {
            var c = new ContextoSiluetas { lugar = "cabana", hora = "tarde", niebla = 1, dia = 2, fuera = t < 1200 ? false : true, cazaCerca = t >= 1200 && t < 2400, enHueco = t >= 2400, semilla = 5 };
            if (p2.Actualizar(t, c) != null) Falla("sombra dentro, con cazador o en hueco (t=" + t + ")");
        }
        // Determinismo: la misma semilla, la misma serie.
        string Serie(int s)
        {
            var p = new PlanSiluetas(cfg.siluetas); var l = new List<string>();
            var c = new ContextoSiluetas { lugar = "bosque", hora = "tarde", niebla = 2, dia = 2, fuera = true, andando = true, semilla = s };
            for (double t = 0; t < 3600; t += 0.5) { var a = p.Actualizar(t, c); if (a != null) l.Add(t + ":" + a); }
            return string.Join("|", l);
        }
        if (Serie(42) != Serie(42)) Falla("la misma semilla no da la misma serie de sombras");
        if (Serie(42) == Serie(43)) Falla("dos semillas dan la misma serie");
        Console.WriteLine("  Misma semilla, misma serie: sí. Dentro, con cazador o en un hueco: ninguna.");
    }

    // ------------------------------------------------------------------ 6. comportamiento

    static void Comportamiento(ConfigFauna cfg, int semillas)
    {
        int casos = 0, vistasCerca = 0, acercamientos = 0, sinFin = 0, ambiguaApartaVista = 0, ambiguaApartaOk = 0, ambiguaSalta = 0;
        float maxDur = 0f;
        var r = new Random(7);
        foreach (var animal in cfg.siluetas.animales)
            foreach (bool ambigua in new[] { false, true })
            {
                if (ambigua && animal.comportamiento != "mira_y_salta") continue;
                for (int s = 0; s < semillas; s++)
                {
                    casos++;
                    // Daniel: quieto, andando hacia la sombra (1,6 m/s), corriendo hacia ella (4,5 m/s) o de lado.
                    int modo = s % 4;
                    var daniel = new P2(0f, 0f);
                    float d0 = animal.distancia.En(r.NextDouble());
                    var sitio = P2.DesdeAngulo(r.NextDouble() * Math.PI * 2) * d0;
                    var m = new MaquinaSilueta(animal, ambigua, cfg.siluetas, sitio, daniel, s * 13 + 1);
                    float t = 0f, dt = 0.05f;
                    bool apartaVista = ambigua && s % 3 == 0;
                    bool huyo = false;
                    float sinMirar = 0f;
                    while (!m.Terminada && t < 90f)
                    {
                        P2 haciaAnimal = (m.Posicion - daniel).Unidad;
                        float vel = modo == 1 ? 1.6f : modo == 2 ? 4.5f : modo == 3 ? 1.6f : 0f;
                        P2 dir = modo == 3 ? haciaAnimal.Perpendicular : haciaAnimal;
                        daniel = daniel + dir * (vel * dt);
                        float antes = (m.Posicion - daniel).Largo;
                        bool loVe = !(apartaVista && m.Estado == EstadoSilueta.Queda && m.Tiempo > 0f && t > 1f && (int)(t * 2) % 7 == 0);
                        var estadoAntes = m.Estado;
                        m.Paso(dt, daniel, loVe);
                        if (m.Estado == EstadoSilueta.Huye && estadoAntes != EstadoSilueta.Huye) huyo = true;
                        float despues = (m.Posicion - daniel).Largo;
                        if (despues < antes - 1e-3f) { acercamientos++; if (acercamientos < 4) Falla(animal.id + ": su paso le acerca a Daniel (" + antes + " → " + despues + ")"); }
                        if (despues < cfg.siluetas.distanciaMinima && m.Alfa > 0.001f) { vistasCerca++; if (vistasCerca < 4) Falla(animal.id + ": se ve a " + despues.ToString("0.0") + " m (alfa " + m.Alfa + ")"); }
                        if (ambigua && m.Estado == EstadoSilueta.Queda) sinMirar = loVe ? 0f : sinMirar + dt;
                        if (ambigua && estadoAntes == EstadoSilueta.Queda && !loVe && m.Terminada) ambiguaApartaOk++;
                        if (ambigua && m.Estado == EstadoSilueta.Queda && sinMirar > 0.3f) { ambiguaApartaVista++; Falla("la ambigua sigue ahí " + sinMirar.ToString("0.00") + " s después de apartar la vista"); }
                        t += dt;
                    }
                    if (!m.Terminada) { sinFin++; Falla(animal.id + (ambigua ? " (ambigua)" : "") + " no termina en 90 s (estado " + m.Estado + ", modo " + modo + ")"); }
                    if (ambigua && huyo && animal.comportamiento == "mira_y_salta") ambiguaSalta++;
                    if (t > maxDur) maxDur = t;
                }
            }
        if (ambiguaSalta > 0) Falla("la ambigua salta al bosque " + ambiguaSalta + " veces");
        Console.WriteLine("  " + casos + " sombras (Daniel quieto, andando hacia ella, corriendo hacia ella, de lado): " + acercamientos + " pasos que acercan, "
                          + vistasCerca + " fotogramas visibles a menos de " + cfg.siluetas.distanciaMinima + " m, " + sinFin + " sin terminar; la más larga " + maxDur.ToString("0") + " s");
        Console.WriteLine("  La ambigua nunca salta; al apartar la vista, en menos de 0,3 s ya no está (" + ambiguaApartaOk + " veces; " + ambiguaApartaVista + " fallos)");
        if (ambiguaApartaOk == 0) Falla("ninguna ambigua desaparece al apartar la vista");

        // Una línea de tiempo de ejemplo: el corzo, y la ambigua.
        var corzo = cfg.siluetas.animales.First(a => a.id == "corzo");
        foreach (bool amb in new[] { false, true })
        {
            var m = new MaquinaSilueta(corzo, amb, cfg.siluetas, new P2(0, 40), new P2(0, 0), 3);
            var l = new List<string>(); var antes = (EstadoSilueta)(-1);
            for (float t = 0; t < 40 && !m.Terminada; t += 0.05f)
            {
                m.Paso(0.05f, new P2(0, 0), !(amb && t > 9f));
                if (m.Estado != antes) { l.Add(t.ToString("0.0") + " s " + m.Estado + (m.SonidoAhora != null ? " (" + m.SonidoAhora + ")" : "") + (m.HuecoAhora ? " (hueco)" : "")); antes = m.Estado; }
            }
            Console.WriteLine("  " + (amb ? "¿Corzo? (ambigua, Daniel aparta la vista a los 9 s)" : "Corzo") + ": " + string.Join(" → ", l));
        }
    }

    // ------------------------------------------------------------------ 7. ventana

    static void Ventana(ConfigFauna cfg, int semillas)
    {
        var v = cfg.ventana;
        int corzoLinea = 0, mañanas = 0, levantados = 0, ojos = 0, nochesNiebla = 0;
        // «La línea del corzo» es la del corzo junto a la furgoneta (solo al abrir por la mañana). El corzo de la linde
        // tiene su propia frase y sale también de día: no cuenta aquí.
        string lineaCorzo = null;
        foreach (var a in v.animales) if (a.id == "corzo_furgoneta") lineaCorzo = a.linea;
        var cuenta = new Dictionary<string, int>();
        for (int s = 1; s <= semillas; s++)
            for (int dia = 1; dia <= 5; dia++)
                foreach (string hora in Horas)
                    foreach (bool luz in new[] { false, true })
                        foreach (int niebla in new[] { 1, 3 })
                            for (int mirada = 1; mirada <= 2; mirada++)
                            {
                                var c = new ContextoVentanaFauna { dia = dia, hora = hora, niebla = niebla, semilla = s * 31, luzPorche = luz, mirada = mirada };
                                var f = ComposicionFaunaVentana.Elegir(v, c);
                                var f2 = ComposicionFaunaVentana.Elegir(v, c);
                                if (f.Firma() != f2.Firma()) Falla("la ventana no es determinista");
                                foreach (var a in f.animales) cuenta[a.id] = cuenta.TryGetValue(a.id, out int k) ? k + 1 : 1;
                                bool noche = hora == "noche" || hora == "madrugada";
                                if (noche && !luz && niebla >= v.nieblaSinAnimales)
                                {
                                    nochesNiebla++;
                                    if (f.animales.Count > 0 || !f.ninguno) Falla("noche sin luz y con niebla con animales");
                                }
                                if (f.linea != null && f.linea == lineaCorzo)
                                {
                                    if (hora == "manana" && mirada == 1 && luz && niebla == 1) corzoLinea++;
                                    if (hora != "manana" || mirada != 1) Falla("la línea del corzo fuera de la mañana al abrir");
                                }
                                if (hora == "manana" && mirada == 1 && luz && niebla == 1) mañanas++;
                                if (f.claroLevantado)
                                {
                                    if (hora != "manana") Falla("claro levantado fuera de la mañana");
                                    var jab = v.animales.First(a => a.id == v.idJabalies);
                                    if (!ComposicionFaunaVentana.Sale(jab, c.semilla, dia - 1, "tarde", false)) Falla("claro levantado sin jabalíes la tarde de antes");
                                    if (luz && niebla == 1 && mirada == 1) levantados++;
                                }
                                foreach (var a in f.animales)
                                {
                                    if (a.soloOjos && !luz) Falla("ojos del zorro sin luz del porche");
                                    if (a.soloOjos && mirada == 1 && niebla == 1) ojos++;
                                    if (a.soloPrimeraMirada && mirada > 1) Falla(a.id + " sigue en la segunda mirada");
                                }
                                // Con la figura no hay animales.
                                c.figura = true;
                                if (ComposicionFaunaVentana.Elegir(v, c).animales.Count > 0) Falla("animales con la figura");
                            }
        Console.WriteLine("  Animales que salen (todas las fases y miradas): " + string.Join(", ", cuenta.OrderByDescending(kv => kv.Value).Select(kv => kv.Key + " " + kv.Value)));
        Console.WriteLine("  Mañanas (al abrir) con la línea del corzo: " + corzoLinea + " de " + mañanas + "; claro levantado: " + levantados + " de " + (semillas * 4)
                          + " mañanas posibles; ojos del zorro: " + ojos + "; noches sin luz y con niebla, todas sin animales: " + nochesNiebla);
        var ej = ComposicionFaunaVentana.Elegir(v, new ContextoVentanaFauna { dia = 2, hora = "manana", niebla = 1, semilla = 0, mirada = 1 });
        for (int s = 0; s < 400 && (ej.linea == null || !ej.linea.Contains("corzo")); s++)
            ej = ComposicionFaunaVentana.Elegir(v, new ContextoVentanaFauna { dia = 2, hora = "manana", niebla = 1, semilla = s, mirada = 1 });
        Console.WriteLine("  Ejemplo: " + ej.Firma());
    }

    // ------------------------------------------------------------------ 8. dibujo

    static void Dibujar()
    {
        string[] animales = { "corzo", "jabali", "zorro", "lobo", "buho", "cuervos" };
        int W = DibujoSiluetas.Ancho, H = DibujoSiluetas.Alto, cols = 4;
        var hoja = new Lienzo(W * cols * 2, H * animales.Length * 2, new UnityEngine.Color(0.55f, 0.56f, 0.5f, 1f));
        for (int i = 0; i < animales.Length; i++)
            for (int p = 0; p < DibujoSiluetas.Posturas(animales[i]); p++)
            {
                var l = DibujoSiluetas.Dibujar(animales[i], p);
                int cubiertos = 0;
                foreach (var c in l.px) if (c.a > 0.5f) cubiertos++;
                if (cubiertos < 60) Falla(animales[i] + " postura " + p + ": casi vacía (" + cubiertos + " píxeles)");
                // Que no toque los bordes (se vería el corte del plano).
                for (int x = 0; x < l.w; x++) if (l.Leer(x, 0).a > 0.05f || l.Leer(x, l.h - 1).a > 0.05f) { Falla(animales[i] + " " + p + ": toca el borde de arriba o abajo"); break; }
                for (int y = 0; y < l.h; y++) if (l.Leer(0, y).a > 0.05f || l.Leer(l.w - 1, y).a > 0.05f) { Falla(animales[i] + " " + p + ": toca un borde lateral"); break; }
                // Al doble, sobre un gris de niebla.
                for (int y = 0; y < H * 2; y++)
                    for (int x = 0; x < W * 2; x++)
                    {
                        var c = l.Leer(x / 2, y / 2);
                        hoja.Poner(p * W * 2 + x, i * H * 2 + y, c, 1f);
                    }
            }
        string ruta = Path.Combine(raiz, "tools/fauna/siluetas.png");
        Png(hoja, ruta);
        Console.WriteLine("  " + ruta + " (" + hoja.w + "×" + hoja.h + ")");
    }

    static void Png(Lienzo l, string ruta)
    {
        using var ms = new MemoryStream();
        void Chunk(BinaryWriter w, string tipo, byte[] datos)
        {
            var len = BitConverter.GetBytes(datos.Length); Array.Reverse(len); w.Write(len);
            var t = System.Text.Encoding.ASCII.GetBytes(tipo); w.Write(t); w.Write(datos);
            uint crc = Crc(t.Concat(datos).ToArray()); var cb = BitConverter.GetBytes(crc); Array.Reverse(cb); w.Write(cb);
        }
        var bw = new BinaryWriter(ms);
        bw.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var ih = new MemoryStream(); var iw = new BinaryWriter(ih);
        void BE(int v) { var b = BitConverter.GetBytes(v); Array.Reverse(b); iw.Write(b); }
        BE(l.w); BE(l.h); iw.Write((byte)8); iw.Write((byte)2); iw.Write((byte)0); iw.Write((byte)0); iw.Write((byte)0);
        Chunk(bw, "IHDR", ih.ToArray());
        var crudo = new MemoryStream();
        for (int y = 0; y < l.h; y++)
        {
            crudo.WriteByte(0);
            for (int x = 0; x < l.w; x++)
            {
                var c = l.Leer(x, y);
                crudo.WriteByte((byte)(Math.Clamp(c.r, 0, 1) * 255)); crudo.WriteByte((byte)(Math.Clamp(c.g, 0, 1) * 255)); crudo.WriteByte((byte)(Math.Clamp(c.b, 0, 1) * 255));
            }
        }
        var z = new MemoryStream();
        using (var zs = new System.IO.Compression.ZLibStream(z, System.IO.Compression.CompressionLevel.Optimal, true)) { crudo.Position = 0; crudo.CopyTo(zs); }
        Chunk(bw, "IDAT", z.ToArray());
        Chunk(bw, "IEND", new byte[0]);
        File.WriteAllBytes(ruta, ms.ToArray());
    }

    static uint Crc(byte[] b)
    {
        uint c = 0xFFFFFFFF;
        foreach (byte x in b) { c ^= x; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; }
        return c ^ 0xFFFFFFFF;
    }
}
