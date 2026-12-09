using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using TheFog.Sonido;

// Hilo música: simulación de 30 minutos de juego con el director de música (NucleoMusica) y los datos de
// Assets/Resources/Sonido/musica.json. Imprime la línea de tiempo de una partida (qué pista, a qué nivel, con qué filtro y
// por qué baja) y comprueba las reglas en muchas partidas:
//   · sin archivos no suena nada ni hay errores; con algunos, los que faltan tiran de su respaldo;
//   · la música suena siempre, muy de fondo (alrededor de −27 dB), sin tramos de silencio;
//   · baja a casi nada en las conversaciones y desaparece bajo la radio, la tele y las vistas;
//   · en el hueco del director de silencio baja mucho en 1–2 s y vuelve despacio;
//   · con un inquietante cercano baja entre 2 y 4 dB medio segundo y vuelve sola (nunca bloquea un efecto);
//   · tres pistas de un solo archivo (juego_dia, juego_noche, juego_peligro) elegidas por el momento, con respaldo;
//   · con niebla 3 o más se cierra el paso bajo (salvo el peligro); el sábado el tono es inestable; el viernes y el
//     sábado se hunde a ratos; el jueves, entera y afinada;
//   · los cambios de pista caen en compás (60 BPM, 4 pulsos) con fundido cruzado; el peligro suena más que la noche;
//   · los finales: cada desenlace de Finales/finales.json lleva final_bueno o final_malo, y la perdición nada;
//   · las canciones dentro del mundo (preparadas, sin archivos): la del jueves, el corte del viernes y el truco.
// Uso: dotnet run -c Release --project SimuladorMusica -- [semillas]   (desde tools/musica). Sale con 1 si algo falla.
static class Programa
{
    static readonly List<string> fallos = new List<string>();
    static void Fallo(string s) { fallos.Add(s); }

    static readonly string[] Temas = { "juego_dia", "juego_noche", "juego_peligro" };

    static int Main(string[] args)
    {
        int semillas = args.Length > 0 && int.TryParse(args[0], out var n) ? Math.Max(1, n) : 200;
        string raiz = BuscarRaiz();
        string ruta = Path.Combine(raiz, "Assets", "Resources", "Sonido", "musica.json");
        var cfg = Leer(ruta);
        Console.WriteLine("== Datos: " + Path.GetRelativePath(raiz, ruta));
        foreach (var e in cfg.Validar()) Fallo("musica.json: " + e);
        Console.WriteLine("   " + cfg.temas.Count + " pistas de juego, " + cfg.dias.Count + " colores de día, " + cfg.radio.Count + " reglas de radio, " + cfg.tele.Count + " programas de tele.");
        Console.WriteLine("   Nivel general " + Db(cfg.volumenGeneral) + " respecto a un efecto a 1; paso bajo a " + cfg.corteGeneral + " Hz; compás de " + cfg.Compas + " s.");
        Console.WriteLine("   Archivos de música en el proyecto: " + ArchivosReales(raiz, cfg));

        // 1. Sin archivos.
        Console.WriteLine();
        Console.WriteLine("== Sin ningún archivo de música");
        {
            var nu = new NucleoMusica(cfg, 1, s => 0f);
            int ordenes = 0; float max = 0f;
            for (double t = 0; t < 1800; t += 0.1)
            {
                nu.Actualizar(t, Escenario(t, 1, out _));
                ordenes += nu.Ordenes.Count;
                max = Math.Max(max, nu.Total);
            }
            if (nu.HayMusica || ordenes > 0 || max > 0f) Fallo("sin archivos ha sonado algo");
            Console.WriteLine("   HayMusica = " + nu.HayMusica + ", órdenes = " + ordenes + ", volumen máximo = " + max + ".");
            var pr = EleccionRadio.Elegir(cfg, "furgoneta", 1, "ida", () => 0.1, s => false);
            if (pr != null) Fallo("sin archivos la radio ha elegido " + pr);
            Console.WriteLine("   Radio de la furgoneta el jueves sin archivos: " + (pr == null ? "nada" : pr.ToString()) + ".");
        }

        // 2. Línea de tiempo con las tres pistas.
        Console.WriteLine();
        Console.WriteLine("== Línea de tiempo de una partida (las tres pistas, semilla 1, 30 minutos)");
        Simular(cfg, 1, Todas, true);

        // 3. Reglas en muchas partidas.
        Console.WriteLine();
        Console.WriteLine("== Reglas en " + semillas + " partidas de 30 minutos (la mitad con las tres pistas, la otra solo con juego_noche)");
        for (int s = 2; s < semillas + 2; s++) Simular(cfg, s, s % 2 == 0 ? Todas : (Func<string, float>)Parcial, false);
        Console.WriteLine("   Hechas.");

        PruebaRespaldo(cfg);
        PruebaContados(cfg, raiz);
        PruebaRadio(cfg);
        Dinamica.Probar(cfg, raiz, Fallo);     // Hilo música 2: tensión, capas, zonas y acentos

        Console.WriteLine();
        if (fallos.Count == 0) { Console.WriteLine("MÚSICA BIEN"); return 0; }
        foreach (var f in fallos.Distinct().Take(40)) Console.WriteLine("FALLO: " + f);
        Console.WriteLine("(" + fallos.Count + " fallos)");
        return 1;
    }

    // ------------------------------------------------------------------ archivos simulados

    /// <summary>Las tres pistas de juego, de 150 s.</summary>
    static float Todas(string id) => Temas.Contains(id) ? 150f : 0f;

    /// <summary>Solo juego_noche (de 133 s): el día y el peligro tiran de su respaldo.</summary>
    static float Parcial(string id) => id == "juego_noche" ? 133f : 0f;

    // ------------------------------------------------------------------ el guion de los 30 minutos

    /// <summary>Qué pasa en el segundo t. «quees» = lo que ocurre (para imprimir cuando cambia).</summary>
    static ContextoMusica Escenario(double t, int semilla, out string quees)
    {
        var c = new ContextoMusica();
        double m = t / 60.0;
        quees = "";
        // Día, lugar y fase.
        if (m < 7) { c.dia = 1; c.fase = "manana"; c.lugar = "cabana"; c.niebla = 0; c.animo = 7; quees = "Jueves 12, mañana en la cabaña. Niebla 0, ánimo 7."; }
        else if (m < 12) { c.dia = 1; c.fase = "dia"; c.lugar = "pueblo"; c.niebla = 1; c.animo = 6; quees = "Jueves, Valdara de día. Niebla 1."; }
        else if (m < 13) { c.dia = 1; c.fase = "tarde"; c.lugar = "pueblo"; c.niebla = 2; c.animo = 6; quees = "Jueves, suena la campana: tarde en Valdara. Niebla 2."; }
        else if (m < 15) { c.dia = 1; c.fase = "tarde"; c.lugar = "cabana"; c.niebla = 2; c.animo = 6; quees = "Jueves, tarde en la cabaña."; }
        else if (m < 20) { c.dia = 1; c.fase = "noche"; c.lugar = "cabana"; c.niebla = 2; c.animo = 5; quees = "Jueves, noche encerrado. Niebla 2."; }
        else if (m < 22) { c.dia = 2; c.fase = "madrugada"; c.lugar = "cabana"; c.niebla = 4; c.animo = 4; quees = "Viernes 13, madrugada. Niebla 4, ánimo 4."; }
        else if (m < 25) { c.dia = 2; c.fase = "dia"; c.lugar = "pueblo"; c.niebla = 1; c.animo = 4; quees = "Viernes, Valdara de día. Niebla 1."; }
        else if (m < 28) { c.dia = 3; c.fase = "noche"; c.lugar = "cabana"; c.niebla = 2; c.animo = 2; quees = "Sábado 14, noche fuera. Niebla 2, ánimo 2."; }
        else { c.dia = 3; c.fase = "dia"; c.lugar = "pueblo"; c.niebla = 2; c.animo = 2; c.abuelo = true; quees = "Sábado, casa del abuelo."; }

        // Lo que la baja.
        if (Entre(m, 2, 2 + 40 / 60.0)) { c.conversacion = true; quees += " | Conversación (Salcedo por radio)."; }
        if (Entre(m, 4, 4 + 25 / 60.0)) { c.mundo = true; quees += " | La tele (vista con sonido)."; }
        if (Entre(m, 7 - 10 / 60.0, 7)) { c.apagado = true; quees += " | Viaje en furgoneta (negro; suena la radio)."; c.mundo = true; }
        if (Entre(m, 9, 9.5)) { c.mundo = true; quees += " | Cerca del transistor del bar."; }
        if (Entre(m, 10, 11)) { c.conversacion = true; quees += " | Conversación (Remedios)."; }
        if (Entre(m, 13 - 8 / 60.0, 13)) { c.apagado = true; quees += " | Viaje de vuelta (negro)."; }
        // La puerta de noche: hueco de 3 s, golpes, conversación, decide.
        if (Entre(m, 16.45, 17.5)) { c.visitante = true; quees += " | Alguien llama a la puerta."; }
        if (Entre(m, 16.4, 16.45 + 9 / 60.0)) { c.hueco = true; quees += " | HUECO (puerta)."; }
        if (Entre(m, 16.7, 17.3)) { c.conversacion = true; quees += " | Conversación en la puerta."; }
        if (Entre(m, 22 - 10 / 60.0, 22)) { c.apagado = true; quees += " | Viaje (negro)."; }
        // Un cazador se acerca el sábado de noche y se va; a mitad, su mirada (hueco).
        if (m >= 25 && m < 27.5)
        {
            double u = (m - 25) / 2.5;
            c.cazadorDistancia = (float)(10 + 60 * Math.Abs(u - 0.5) * 2);
            if (c.cazadorDistancia < 40) quees += " | Cazador a " + (int)(c.cazadorDistancia / 5) * 5 + " m.";
            c.peligro = Math.Max(0f, 1f - c.cazadorDistancia / 25f);
        }
        if (Entre(m, 26.2, 26.2 + 7 / 60.0)) { c.hueco = true; quees += " | HUECO (mirada)."; }
        if (Entre(m, 28.5, 29.5)) { c.conversacion = true; quees += " | Diálogo en casa del abuelo."; }
        // Inquietantes del director de silencio: más o menos cada 2 min, al azar (un pulso).
        var r = new Random(semilla * 7919 + (int)(t / 120));
        double cuando = (int)(t / 120) * 120 + 30 + r.NextDouble() * 80;
        if (t >= cuando && t < cuando + 0.05) c.inquietante = true;      // un pulso de un paso (dt = 0,05)
        return c;
    }

    static bool Entre(double m, double a, double b) => m >= a && m < b;

    // ------------------------------------------------------------------ la simulación

    static void Simular(ConfigMusica cfg, int semilla, Func<string, float> archivos, bool imprimir)
    {
        var nu = new NucleoMusica(cfg, semilla, archivos);
        if (!nu.HayMusica) { Fallo("semilla " + semilla + ": con archivos no hay música"); return; }
        if (imprimir) nu.AlRegistrar = r => Console.WriteLine("   " + r);
        const double dt = 0.05;
        string antes = null;
        double tConv = -1, tMundo = -1, tHueco = -1, tFinHueco = -1, tInq = -1, tNiebla = -1;
        bool vuelto = true;
        float minInq = 1f;
        double normalTotal = 0, normalSonando = 0;
        float nivelCaza = 0f, nivelNoche = 0f;
        float tonoJueves = 0f, tonoSabado = 0f;
        var inicioVoz = new double[2];
        bool huecoAntes = false;
        bool convAntes = false, mundoAntes = false, inqAntes = false, nieblaAntes = false, vaciosVistos = false, animoPlenoAntes = false;
        double tAnimoPleno = 0;
        for (int paso = 0; paso < (int)(1800 / dt); paso++)
        {
            double t = paso * dt;
            var c = Escenario(t, semilla, out string quees);
            if (imprimir && quees != antes) { Console.WriteLine("   " + Hora(t) + "  ·······  " + quees); antes = quees; }
            if (imprimir && c.inquietante) Console.WriteLine("   " + Hora(t) + "  efecto    un inquietante cercano del director de silencio (suena igual; la música baja un poco)");
            nu.Actualizar(t, c);
            foreach (var o in nu.Ordenes)
            {
                // Un cambio (no la primera entrada) debe caer en compás del tema que sonaba.
                var otra = nu.Voces[1 - o.voz];
                if (otra.tema != null && t > 1)
                {
                    double pasado = t - inicioVoz[1 - o.voz];
                    double resto = pasado % cfg.Compas;
                    if (resto > dt * 1.5 && cfg.Compas - resto > dt * 1.5) Fallo("semilla " + semilla + ": cambio a " + o.tema + " fuera de compás (" + resto.ToString("0.00") + " s)");
                }
                inicioVoz[o.voz] = t;
            }
            if (imprimir && paso % (int)(30 / dt) == 0) Console.WriteLine("   " + Hora(t) + "  suena     " + Estado(nu));

            // Conversación.
            if (c.conversacion && !convAntes) tConv = t;
            convAntes = c.conversacion;
            if (c.conversacion && !c.mundo && !c.hueco && !c.apagado && t - tConv > cfg.conversacionBaja + 0.1 && nu.FactorAhora > cfg.conversacion * 1.01f + 0.001f)
                Fallo("semilla " + semilla + ": en una conversación la música no baja a casi nada (" + nu.FactorAhora.ToString("0.00") + ")");
            // Mundo (radio, tele, vistas).
            if (c.mundo && !mundoAntes) tMundo = t;
            mundoAntes = c.mundo;
            if (c.mundo && t - tMundo > cfg.mundoBaja + 0.1 && nu.Total > 0.0005f) Fallo("semilla " + semilla + ": suena encima de la radio o la tele (" + nu.Total + ")");
            // Hueco.
            if (c.hueco && !huecoAntes) tHueco = t;
            if (!c.hueco && huecoAntes) { tFinHueco = t; vuelto = false; }
            huecoAntes = c.hueco;
            if (c.hueco && t - tHueco > cfg.huecoBaja + 0.1 && nu.FactorAhora > cfg.hueco + 0.01f) Fallo("semilla " + semilla + ": en el hueco no baja en 1–2 s (" + nu.FactorAhora.ToString("0.00") + ")");
            if (!vuelto && !c.hueco && !c.conversacion && !c.mundo && !c.apagado && nu.FactorInquietante > 0.99f && nu.FactorAhora > 0.9f)
            {
                vuelto = true;
                if (t - tFinHueco < 5) Fallo("semilla " + semilla + ": tras el hueco vuelve demasiado deprisa (" + (t - tFinHueco).ToString("0.0") + " s)");
            }
            // Inquietante: −2 a −4 dB, medio segundo, y vuelve sola.
            if (c.inquietante && !inqAntes) { tInq = t; minInq = 1f; }
            inqAntes = c.inquietante;
            if (tInq >= 0 && t - tInq < 3) minInq = Math.Min(minInq, nu.FactorInquietante);
            if (tInq >= 0 && t - tInq >= 3)
            {
                if (minInq < 0.63f || minInq > 0.8f) Fallo("semilla " + semilla + ": con un inquietante baja " + Db(minInq) + " (debe ser −2 a −4 dB)");
                if (nu.FactorInquietante < 0.99f) Fallo("semilla " + semilla + ": tras un inquietante no vuelve sola");
                tInq = -1;
            }
            // Siempre suena en estado normal.
            bool normal = !c.conversacion && !c.mundo && !c.hueco && !c.apagado && nu.FactorAhora > 0.95f;
            if (normal && t > cfg.entradaInicial + 1) { normalTotal += dt; if (nu.Total > 0.002f) normalSonando += dt; }
            // Niebla alta: solo la base (y la tensión de la caza y la puerta).
            bool nieblaAlta = c.niebla >= cfg.nieblaAlta;
            if (nieblaAlta && !nieblaAntes) tNiebla = t;
            nieblaAntes = nieblaAlta;
            if (nieblaAlta && t - tNiebla > cfg.ajusteTiempo + 0.5)
            {
                var v = nu.Voces[nu.Activa];
                var tema = cfg.Tema(v.tema);
                if (tema != null && !tema.ignoraNiebla && v.corte > cfg.corteNiebla + 1f) Fallo("semilla " + semilla + ": con niebla " + c.niebla + " no se cierra el filtro (" + v.corte.ToString("0") + " Hz)");
            }
            bool animoPleno = c.animo >= cfg.animoPleno;
            if (animoPleno && !animoPlenoAntes) tAnimoPleno = t;
            animoPlenoAntes = animoPleno;
            if (c.dia == 1 && c.animo >= cfg.animoPleno && nu.EnVacio && t - tAnimoPleno > cfg.vacioDura.max + 0.5) Fallo("semilla " + semilla + ": el jueves con buen ánimo se hunde a ratos");
            if (c.dia >= 2 && nu.EnVacio) vaciosVistos = true;
            // Caza frente a noche; tono del jueves y del sábado.
            var va = nu.Voces[nu.Activa];
            if (normal && va.fundido > 0.99f)
            {
                float suma = va.volumen;
                if (va.tema == cfg.temaCaza) nivelCaza = Math.Max(nivelCaza, suma);
                if (va.tema == cfg.temaNoche && c.dia == 1 && c.niebla < cfg.nieblaAlta) nivelNoche = Math.Max(nivelNoche, suma);
                if (c.dia == 1) tonoJueves = Math.Max(tonoJueves, Math.Abs(va.tono - 1f));
                if (c.dia == 3) tonoSabado = Math.Max(tonoSabado, Math.Abs(va.tono - 1f));
            }
            if (nu.Total > 0.5f) Fallo("semilla " + semilla + ": la música de juego pasa de 0,5 (" + nu.Total + ")");
        }
        double frac = normalTotal > 0 ? normalSonando / normalTotal : 0;
        if (frac < 0.999) Fallo("semilla " + semilla + ": en estado normal solo suena el " + (frac * 100).ToString("0.0") + " % del tiempo (debe sonar siempre)");
        if (nivelCaza > 0f && nivelNoche > 0f && nivelCaza <= nivelNoche) Fallo("semilla " + semilla + ": la caza no suena más que la noche");
        if (tonoJueves > 0.0001f) Fallo("semilla " + semilla + ": el jueves desafina");
        if (tonoSabado < 0.004f) Fallo("semilla " + semilla + ": el sábado el tono no es inestable");
        if (!vaciosVistos) Fallo("semilla " + semilla + ": el viernes y el sábado no se hunde nunca");
        if (imprimir)
        {
            Console.WriteLine();
            Console.WriteLine("   En estado normal suena el " + (frac * 100).ToString("0.0") + " % del tiempo. Caza " + Db(nivelCaza) + " frente a noche " + Db(nivelNoche)
                              + ". Tono: jueves ±" + (tonoJueves * 100).ToString("0.0") + " %, sábado ±" + (tonoSabado * 100).ToString("0.0") + " %.");
        }
    }

    static string Estado(NucleoMusica nu)
    {
        var partes = new List<string>();
        for (int v = 0; v < 2; v++)
        {
            var x = nu.Voces[v];
            if (x.tema == null) continue;
            string s = x.tema.Replace("juego_", "") + " " + Db(x.volumen) + ", paso bajo " + x.corte.ToString("0") + " Hz";
            if (Math.Abs(x.tono - 1f) > 0.0005f) s += ", tono " + x.tono.ToString("0.000");
            if (x.eco > 0.01f) s += ", eco " + x.eco.ToString("0.00");
            if (x.objetivoFundido < 1f) s += " (saliendo)";
            partes.Add(s);
        }
        string f = nu.FactorAhora < 0.999f ? "  · baja ×" + nu.FactorAhora.ToString("0.00") : "";
        if (nu.EnVacio) f += "  · se hunde a ratos";
        return (partes.Count == 0 ? "nada" : string.Join("  |  ", partes)) + f;
    }

    // ------------------------------------------------------------------ pruebas sueltas

    static void PruebaRespaldo(ConfigMusica cfg)
    {
        Console.WriteLine();
        Console.WriteLine("== Respaldo: solo existe juego_noche");
        var nu = new NucleoMusica(cfg, 3, Parcial);
        string d = nu.TemaConArchivo("juego_dia"), p = nu.TemaConArchivo("juego_peligro");
        Console.WriteLine("   juego_dia → " + d + ", juego_peligro → " + p);
        if (d != "juego_noche" || p != "juego_noche") Fallo("sin juego_dia o juego_peligro no se tira de juego_noche");
        var c = new ContextoMusica { fase = "manana", dia = 1 };
        if (nu.TemaDelMomento(c) != "juego_dia") Fallo("la mañana no pide juego_dia");
        c = new ContextoMusica { fase = "dia", lugar = "pueblo", dia = 1 };
        if (nu.TemaDelMomento(c) != "juego_dia") Fallo("Valdara de día no pide juego_dia");
        c = new ContextoMusica { fase = "dia", lugar = "pueblo", dia = 3, abuelo = true };
        if (nu.TemaDelMomento(c) != "juego_dia") Fallo("la casa del abuelo no pide juego_dia");
        foreach (var f in new[] { "tarde", "noche", "madrugada" })
            if (nu.TemaDelMomento(new ContextoMusica { fase = f, dia = 2 }) != "juego_noche") Fallo("la fase " + f + " no pide juego_noche");
        if (nu.TemaDelMomento(new ContextoMusica { fase = "noche", visitante = true }) != "juego_peligro") Fallo("la puerta no pide juego_peligro");
    }

    static void PruebaContados(ConfigMusica cfg, string raiz)
    {
        Console.WriteLine();
        Console.WriteLine("== Momentos contados");
        string res = Path.Combine(raiz, "Assets", "Resources");
        bool Existe(string r) { string ruta = r.Contains("/") ? r : cfg.carpeta + r; return new[] { ".ogg", ".wav", ".mp3" }.Any(x => File.Exists(Path.Combine(res, ruta + x))); }
        string cierre = cfg.cierrePistas.FirstOrDefault(Existe), cred = cfg.creditosPistas.FirstOrDefault(Existe);
        Console.WriteLine("   Cierre de la demo: " + (cierre ?? "ninguna (sigue la pista de la torre)") + ". Créditos: " + (cred ?? "ninguna") + ".");
        if (!cfg.cierrePistas.Contains("Audio/Menu/musica_menu")) Fallo("el cierre de la demo no cae en musica_menu si no hay otra");
        // Los finales: finales.json.
        var op = new JsonSerializerOptions { IncludeFields = true, AllowTrailingCommas = true };
        var cat = JsonSerializer.Deserialize<TheFog.Muerte.CatalogoFinales>(File.ReadAllText(Path.Combine(res, "Finales", "finales.json")), op);
        foreach (var d in cat.desenlaces)
        {
            string m = cat.MusicaDe(new TheFog.Muerte.ResultadoFinal { desenlace = d.id, final = d.finales != null && d.finales.Length > 0 ? d.finales[0] : null });
            Console.WriteLine("   Desenlace " + d.id + " «" + d.nombre + "»: " + (m ?? "sin música"));
            string quiere = d.id == "A" || d.id == "C" ? "final_bueno" : "final_malo";
            if (m != quiere) Fallo("el desenlace " + d.id + " debería llevar " + quiere + " (" + m + ")");
        }
        if (cat.MusicaDe(new TheFog.Muerte.ResultadoFinal { desenlace = "P" }) != null) Fallo("la perdición lleva música");
        Console.WriteLine("   Perdición: sin música.");
    }

    static void PruebaRadio(ConfigMusica cfg)
    {
        Console.WriteLine();
        Console.WriteLine("== Canciones dentro del mundo (todas las pistas existen)");
        Func<string, bool> todas = s => true;
        var r = new Random(5);
        Func<double> az = () => r.NextDouble();
        foreach (var caso in new[] { ("furgoneta", 1, "ida"), ("furgoneta", 1, "vuelta"), ("furgoneta", 2, "ida"), ("furgoneta", 3, "ida"), ("bar", 1, ""), ("bar", 2, ""), ("bar", 3, "") })
        {
            var cuenta = new Dictionary<string, int>();
            int trucos = 0;
            const int N = 4000;
            for (int i = 0; i < N; i++)
            {
                var p = EleccionRadio.Elegir(cfg, caso.Item1, caso.Item2, caso.Item3, az, todas);
                string k = p == null ? "nada" : p.pista + (p.truco ? " (truco)" : "") + (p.corte >= 0 ? " (corte)" : "");
                cuenta[k] = cuenta.TryGetValue(k, out int x) ? x + 1 : 1;
                if (p != null && p.truco) trucos++;
            }
            Console.WriteLine("   " + caso.Item1 + ", día " + caso.Item2 + (caso.Item3 != "" ? ", " + caso.Item3 : "") + ": "
                              + string.Join(", ", cuenta.OrderByDescending(kv => kv.Value).Select(kv => kv.Key + " " + (100.0 * kv.Value / N).ToString("0") + " %")));
            if (caso.Item2 < cfg.truco.diaMin && trucos > 0) Fallo("el truco sale antes del viernes");
            if (caso.Item2 >= cfg.truco.diaMin && Math.Abs(trucos / (double)N - cfg.truco.prob) > 0.04) Fallo("el truco no sale con su probabilidad el día " + caso.Item2 + " (" + trucos / (double)N + ")");
        }
        var j = EleccionRadio.Elegir(cfg, "furgoneta", 1, "ida", () => 0.5, todas);
        if (j == null || j.pista != "radio_cancion_1" || j.truco) Fallo("el jueves a la ida la furgoneta no pone radio_cancion_1");
        var v = EleccionRadio.Elegir(cfg, "furgoneta", 2, "ida", () => 0.9, todas);
        if (v == null || v.pista != "radio_cancion_3" || v.corte < 0) Fallo("el viernes sin truco no suena radio_cancion_3 con corte");
        // El corte y la estática que se come la voz.
        EleccionRadio.Corte(60f, 120f, 0.5f, out float c0, out float e0);
        EleccionRadio.Corte(62f, 120f, 0.5f, out float c1, out float e1);
        if (c0 < 0.99f || c1 > 0.01f || e1 < 0.99f) Fallo("el corte del viernes no deja paso a la estática en 1,5 s");
        float minC = 1f, maxE = 0f;
        for (double t = 0; t < 60; t += 0.05) { EleccionRadio.Comida(t, cfg.truco.comeVoz, out float c, out float e); minC = Math.Min(minC, c); maxE = Math.Max(maxE, e); }
        Console.WriteLine("   El truco: la canción se hunde hasta ×" + minC.ToString("0.00") + " y la estática sube hasta ×" + maxE.ToString("0.00") + "; tono " + cfg.truco.tono + " (más lenta y más grave).");
        if (minC > 0.4f || maxE < 0.8f) Fallo("en el truco la estática no se come la voz");
    }

    // ------------------------------------------------------------------ utilidades

    static string ArchivosReales(string raiz, ConfigMusica cfg)
    {
        string dir = Path.Combine(raiz, "Assets", "Resources", cfg.carpeta.TrimEnd('/'));
        if (!Directory.Exists(dir)) return "ninguno (no existe la carpeta)";
        var l = Directory.GetFiles(dir).Select(Path.GetFileNameWithoutExtension).Where(f => !f.EndsWith(".ogg") && !f.EndsWith(".wav") && (f.StartsWith("juego_") || f.StartsWith("radio_") || f.StartsWith("tele_") || f.StartsWith("final_") || f == "creditos" || f == "cierre_demo")).Distinct().ToList();
        return l.Count == 0 ? "ninguno de los de Suno todavía" : string.Join(", ", l);
    }

    static string Db(float v) => v <= 0.000001f ? "−∞ dB" : (20 * Math.Log10(v)).ToString("0") + " dB";
    static string Hora(double t) { int s = (int)Math.Floor(t + 1e-6); return (s / 60).ToString("00") + ":" + (s % 60).ToString("00"); }

    static ConfigMusica Leer(string ruta)
    {
        var op = new JsonSerializerOptions { IncludeFields = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var cfg = JsonSerializer.Deserialize<ConfigMusica>(File.ReadAllText(ruta), op);
        if (cfg == null) throw new Exception("musica.json vacío");
        return cfg;
    }

    static string BuscarRaiz()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets", "Resources"))) d = d.Parent;
        if (d == null) throw new Exception("No encuentro la raíz del proyecto (con Assets/Resources).");
        return d.FullName;
    }
}
