using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using TheFog.Sonido;

// Hilo sonido y silencio: simulación de 30 minutos de juego con el director de silencio (NucleoSilencio) y los datos de
// Assets/Resources/Sonido/silencio.json. Imprime la línea de tiempo de una partida y comprueba las reglas en muchas:
//   · nunca dos inquietantes en menos de intervaloMinimoAbsoluto (90 s);
//   · nunca dos del mismo tipo seguidos; ningún id repetido antes de memoriaSegundos (600 s);
//   · nada inquietante dentro de un hueco ni en negro;
//   · el hueco antes baja el ambiente a casi nada en 2–4 s y vuelve después;
//   · noche casi muda: sin viento con niebla 3 o más; la respiración de Daniel solo sube con el miedo.
// Uso: dotnet run -c Release --project SimuladorSilencio -- [semillas]   (desde tools/sonido). Sale con 1 si algo falla.
static class Programa
{
    static readonly List<string> fallos = new List<string>();

    static int Main(string[] args)
    {
        int semillas = args.Length > 0 && int.TryParse(args[0], out var n) ? Math.Max(1, n) : 300;
        string raiz = BuscarRaiz();
        string ruta = Path.Combine(raiz, "Assets", "Resources", "Sonido", "silencio.json");
        var cfg = Leer(ruta);
        Console.WriteLine("== Datos: " + Path.GetRelativePath(raiz, ruta));
        foreach (var e in cfg.Validar()) Fallo("silencio.json: " + e);
        ComprobarClips(cfg, raiz);
        Console.WriteLine("   " + cfg.inquietantes.Count + " inquietantes, " + cfg.emisores.Count + " emisores y " + cfg.bucles.Count + " bucles ajustados.");

        Console.WriteLine();
        Console.WriteLine("== Línea de tiempo de una partida (semilla 1, 30 minutos)");
        var r1 = Simular(cfg, 1, true);
        Console.WriteLine();
        Console.WriteLine("   En 30 min: " + r1.inquietantes + " inquietantes (" + r1.propios + " del director, " + r1.concedidos +
                          " pedidos por otros sistemas), " + r1.saltos + " turnos en silencio, " + r1.negados + " peticiones negadas.");

        Console.WriteLine();
        Console.WriteLine("== Reglas en " + semillas + " partidas de 30 minutos");
        var cuentas = new List<int>();
        for (int s = 2; s < semillas + 2; s++) cuentas.Add(Simular(cfg, s, false).inquietantes);
        Console.WriteLine("   Inquietantes por partida: mín " + cuentas.Min() + ", media " + cuentas.Average().ToString("0.0") + ", máx " + cuentas.Max() + ".");
        if (cuentas.Max() > 20) Fallo("más de 20 inquietantes en 30 minutos: eso es sonar todo el rato");
        if (cuentas.Min() < 2) Fallo("menos de 2 inquietantes en 30 minutos: el director no hace nada");

        PruebaHueco(cfg);
        PruebaLechos(cfg);
        PruebaRespiracion(cfg);

        Console.WriteLine();
        if (fallos.Count == 0) { Console.WriteLine("SILENCIO BIEN"); return 0; }
        foreach (var f in fallos.Distinct().Take(40)) Console.WriteLine("FALLO: " + f);
        return 1;
    }

    static void Fallo(string s) { fallos.Add(s); }

    // ------------------------------------------------------------------ la partida simulada

    class Tramo
    {
        public double desde; public string momento, lugar; public int niebla, dia, animo; public string nota;
    }

    class Resultado { public int inquietantes, propios, concedidos, saltos, negados; }

    /// <summary>
    /// 30 minutos: mañana dentro, salir (negro), tarde fuera, entrar (negro), la noche con alguien en la puerta (hueco antes,
    /// mirilla), dormir (negro) y la madrugada del segundo día con niebla 4: fuera, en el pueblo, un cazador que mira.
    /// </summary>
    static Resultado Simular(ConfigSilencio cfg, int semilla, bool imprimir)
    {
        var tramos = new List<Tramo>
        {
            new Tramo { desde = 0,    momento = "dia",       lugar = "interior", niebla = 1, dia = 1, animo = 7, nota = "Jueves 12, mañana. En la cabaña." },
            new Tramo { desde = 423,  momento = "dia",       lugar = "exterior", niebla = 1, dia = 1, animo = 7, nota = "Sale al monte." },
            new Tramo { desde = 600,  momento = "tarde",     lugar = "exterior", niebla = 2, dia = 1, animo = 6, nota = "Tarde. La niebla sube a 2." },
            new Tramo { desde = 903,  momento = "noche",     lugar = "interior", niebla = 2, dia = 1, animo = 4, nota = "Noche. Dentro, con la tranca." },
            new Tramo { desde = 1203, momento = "madrugada", lugar = "interior", niebla = 4, dia = 2, animo = 3, nota = "Viernes 13, madrugada. Niebla 4." },
            new Tramo { desde = 1320, momento = "madrugada", lugar = "pueblo",   niebla = 4, dia = 2, animo = 3, nota = "Baja a Valdara." },
            new Tramo { desde = 1500, momento = "madrugada", lugar = "exterior", niebla = 4, dia = 2, animo = 3, nota = "Vuelta por el monte. Hay un cazador." },
        };
        var negros = new List<(double desde, double hasta)> { (420, 423), (900, 903), (1200, 1203), (1317, 1320), (1497, 1500) };
        var huecos = new List<(double t, float s, string motivo)>
        {
            (1020, 3f, "puerta"),      // alguien llama: el ambiente se va y, a los 3 s, los golpes
            (1046, 2.5f, "mirilla"),   // Daniel mira por la mirilla
            (1640, 2f, "mirada"),      // el cazador se queda mirando: dos segundos y corre
        };
        double[] soltar = { 1060, 1660 };

        var nucleo = new NucleoSilencio(cfg, semilla);
        var r = new Resultado();
        var sonados = new List<RegistroSilencio>();
        var ventanasMudas = new List<(double, double)>();
        nucleo.AlRegistrar = x =>
        {
            if (x.que == "suena") { r.inquietantes++; r.propios++; sonados.Add(x); }
            else if (x.que == "concede") { r.inquietantes++; r.concedidos++; sonados.Add(x); }
            else if (x.que == "salta") r.saltos++;
            else if (x.que == "niega") r.negados++;
            if (imprimir && x.que != "niega" && x.que != "negro" && x.que != "luz") Console.WriteLine("   " + x);
        };

        var azar = new Random(semilla * 7919);
        var ctx = new ContextoSilencio();
        double proxPersiana = 1330, proxTarareo = 1510, proxPasoFalso = 200, proxEstado = 0;
        int tramo = -1, hueco = 0, sol = 0;
        bool cazadorCorre = false;
        const double dt = 0.5;
        for (double t = 0; t <= 1800; t += dt)
        {
            while (tramo + 1 < tramos.Count && t >= tramos[tramo + 1].desde)
            {
                tramo++;
                if (imprimir) Console.WriteLine("   " + Reloj(t) + "  ·······  " + tramos[tramo].nota);
            }
            var tr = tramos[Math.Max(0, tramo)];
            ctx.momento = tr.momento; ctx.lugar = tr.lugar; ctx.niebla = tr.niebla; ctx.dia = tr.dia; ctx.animo = tr.animo;
            ctx.enNegro = negros.Any(x => t >= x.desde && t < x.hasta);
            nucleo.Actualizar(t, ctx);

            // Momentos fuertes: el hueco antes.
            if (hueco < huecos.Count && t >= huecos[hueco].t)
            {
                var h = huecos[hueco++];
                nucleo.HuecoAntes(t, h.s, h.motivo);
                ventanasMudas.Add((t, t + h.s + cfg.huecoSostener + cfg.huecoVuelta));
                if (imprimir) ImprimirHueco(cfg, nucleo, t, h.s);
                if (h.motivo == "mirada") cazadorCorre = true;
            }
            if (sol < soltar.Length && t >= soltar[sol]) { nucleo.SoltarHueco(t); sol++; }

            // Otros sistemas que piden: pasos que no coinciden (andando), la persiana y los pasos del pueblo, el tarareo.
            if (t >= proxPasoFalso && tr.lugar != "pueblo")
            {
                proxPasoFalso = t + 20 + azar.NextDouble() * 40;
                if (azar.NextDouble() < 0.25) nucleo.Pedir(t, "paso", "paso_falso");
            }
            if (tr.lugar == "pueblo" && t >= proxPersiana)
            {
                proxPersiana = t + 25 + azar.NextDouble() * 45;      // la persiana pedía sonar cada 25–70 s
                if (!nucleo.Pedir(t, "persiana", "persiana")) nucleo.Pedir(t, "paso", "pasos_esquina");
            }
            if (t >= 1500 && t >= proxTarareo && !cazadorCorre)
            {
                proxTarareo = t + 25 + azar.NextDouble() * 25;        // el cazador quería tararear cada 25–50 s
                nucleo.Pedir(t, "tarareo", "tarareo_cazador");
            }
            // El cazador cerca da miedo (avisa cada poco con la cercanía); corriendo, miedo entero.
            if (t >= 1500 && t < 1700) nucleo.AvisarMiedo(t, cazadorCorre ? 1f : (float)Math.Max(0, 0.75 - (1640 - t) / 200.0));

            var e = nucleo.Turno(t);
            if (e != null && ctx.enNegro) Fallo("semilla " + semilla + ": suena «" + e.id + "» en negro");

            if (imprimir && t >= proxEstado)
            {
                proxEstado = t + 120;
                Console.WriteLine("   " + Reloj(t) + "  ·······  ambiente: viento " + nucleo.FactorLecho(0, t).ToString("0.00") +
                                  ", grillos " + nucleo.FactorLecho(2, t).ToString("0.00") + ", dron " + nucleo.FactorLecho(3, t).ToString("0.00") +
                                  ", reloj " + nucleo.FactorEmisor("reloj", t).ToString("0.00") + ", estufa " + nucleo.FactorEmisor("brasas", t).ToString("0.00") +
                                  " · respiración de Daniel " + nucleo.VolumenRespiracion(t).ToString("0.000") +
                                  " · siguiente turno " + Reloj(nucleo.ProximoTurno));
            }
        }

        // Reglas sobre lo que ha sonado.
        for (int i = 1; i < sonados.Count; i++)
        {
            var a = sonados[i - 1]; var b = sonados[i];
            if (b.t - a.t < cfg.intervaloMinimoAbsoluto - 0.01)
                Fallo("semilla " + semilla + ": «" + a.id + "» y «" + b.id + "» separados " + (b.t - a.t).ToString("0") + " s (mínimo " + cfg.intervaloMinimoAbsoluto + ")");
            if (!string.IsNullOrEmpty(a.tipo) && a.tipo == b.tipo)
                Fallo("semilla " + semilla + ": dos del mismo tipo seguidos («" + a.tipo + "»)");
        }
        for (int i = 0; i < sonados.Count; i++)
            for (int k = i + 1; k < sonados.Count; k++)
                if (sonados[i].id == sonados[k].id && sonados[k].t - sonados[i].t < cfg.memoriaSegundos)
                    Fallo("semilla " + semilla + ": «" + sonados[i].id + "» se repite a los " + (sonados[k].t - sonados[i].t).ToString("0") + " s");
        foreach (var x in sonados)
        {
            foreach (var v in ventanasMudas)
                if (x.t >= v.Item1 && x.t < v.Item2) Fallo("semilla " + semilla + ": «" + x.id + "» suena dentro de un hueco (" + Reloj(x.t) + ")");
            foreach (var ng in negros)
                if (x.t >= ng.desde && x.t < ng.hasta + cfg.calmaTrasNegro - 0.01) Fallo("semilla " + semilla + ": «" + x.id + "» en negro o recién salido de él");
            if (x.t < cfg.esperaInicial) Fallo("semilla " + semilla + ": «" + x.id + "» antes de la espera inicial");
        }
        return r;
    }

    static void ImprimirHueco(ConfigSilencio cfg, NucleoSilencio n, double t0, float s)
    {
        var l = new List<string>();
        foreach (double d in new[] { 0, 1, 2, 3, 4, 6, 9, 12 })
            l.Add("+" + d + "s " + n.FactorHueco(t0 + d).ToString("0.00"));
        Console.WriteLine("   " + Reloj(t0) + "  ·······  curva del ambiente (1 = normal): " + string.Join(", ", l));
    }

    // ------------------------------------------------------------------ pruebas sueltas

    static void PruebaHueco(ConfigSilencio cfg)
    {
        var n = new NucleoSilencio(cfg, 3);
        var c = new ContextoSilencio { momento = "noche", lugar = "interior", niebla = 2, dia = 1, animo = 7 };
        n.Actualizar(500, c);
        foreach (float s in new[] { cfg.huecoMin, 3f, cfg.huecoMax })
        {
            double t0 = 500 + s * 100;
            n.Actualizar(t0, c);
            if (Math.Abs(n.FactorHueco(t0) - 1f) > 0.001f) Fallo("hueco: antes de empezar el ambiente no está a 1");
            n.HuecoAntes(t0, s, "prueba");
            float previo = 1.01f;
            for (double d = 0; d <= s; d += 0.25)
            {
                float f = n.FactorHueco(t0 + d);
                if (f > previo + 1e-4) Fallo("hueco de " + s + " s: el ambiente sube mientras baja");
                previo = f;
            }
            if (n.FactorHueco(t0 + s) > cfg.huecoPiso + 0.01f) Fallo("hueco de " + s + " s: al final de la bajada no está en el fondo");
            if (n.FactorHueco(t0 + s * 0.5) < 0.2f) Fallo("hueco de " + s + " s: cae de golpe (debe irse poco a poco)");
            if (n.Pedir(t0 + s, "madera", "x" + s)) Fallo("hueco: se concede un inquietante en el fondo del hueco");
            double fin = t0 + s + cfg.huecoSostener + cfg.huecoVuelta + 0.1;
            if (Math.Abs(n.FactorHueco(fin) - 1f) > 0.001f) Fallo("hueco: el ambiente no vuelve a 1 después");
            if (n.FactorEmisor("reloj", t0 + s) > 0.001f) Fallo("hueco: el reloj sigue oyéndose en el fondo (piso 0)");
            if (n.FactorEmisor("generador", t0 + s) < 0.1f) Fallo("hueco: el generador debe alejarse, no apagarse");
            if (n.FactorEmisor("voz", t0 + s) < 0.99f) Fallo("hueco: una voz por radio no debe callarse");
        }
        // Un segundo hueco encima del primero no hace rebotar el ambiente.
        var m = new NucleoSilencio(cfg, 4);
        m.Actualizar(0, c);
        m.HuecoAntes(100, 3f, "a");
        float abajo = m.FactorHueco(103.5);
        m.HuecoAntes(103.5, 3f, "b");
        if (m.FactorHueco(104) > abajo + 0.01f) Fallo("hueco: el segundo hueco hace subir el ambiente");
        if (m.FactorHueco(109) > cfg.huecoPiso + 0.01f) Fallo("hueco: el segundo hueco no alarga el fondo");
        Console.WriteLine("   Hueco antes: baja en " + cfg.huecoMin + "–" + cfg.huecoMax + " s hasta " + cfg.huecoPiso + ", se sostiene " + cfg.huecoSostener +
                          " s y vuelve en " + cfg.huecoVuelta + " s. Reloj a 0, generador a " + n.FactorEmisor("generador", 0).ToString("0.00") + " (se aleja).");
    }

    static void PruebaLechos(ConfigSilencio cfg)
    {
        var n = new NucleoSilencio(cfg, 5);
        string[] momentos = { "dia", "tarde", "noche", "madrugada" };
        foreach (var mo in momentos)
            for (int ni = 0; ni <= 5; ni++)
            {
                n.Actualizar(1000, new ContextoSilencio { momento = mo, lugar = "exterior", niebla = ni, dia = 1 });
                float v = n.FactorLecho(0, 1000), g = n.FactorLecho(2, 1000), d = n.FactorLecho(3, 1000);
                if (ni >= cfg.nieblaSinViento && v > 0f) Fallo("lechos: con niebla " + ni + " sigue habiendo viento");
                if ((mo == "noche" || mo == "madrugada") && v > 0.35f) Fallo("lechos: la noche no está casi muda (viento " + v + ")");
                if (d > 0f) Fallo("lechos: el dron (sin fuente) suena");
                if (mo == "dia" && g > 0f) Fallo("lechos: grillos de día");
            }
        Console.WriteLine("   Lechos: viento de día " + cfg.vientoDia + ", de noche " + cfg.vientoNoche + ", ninguno con niebla " + cfg.nieblaSinViento + " o más; dron 0.");
    }

    static void PruebaRespiracion(ConfigSilencio cfg)
    {
        var n = new NucleoSilencio(cfg, 6);
        n.Actualizar(0, new ContextoSilencio { momento = "tarde", animo = 8 });
        n.Actualizar(300, new ContextoSilencio { momento = "tarde", animo = 8 });
        if (n.VolumenRespiracion(300) > 0f) Fallo("respiración: se oye sin miedo");
        n.AvisarMiedo(300, 1f);
        float alto = n.VolumenRespiracion(300);
        if (alto < cfg.respiracionMax * 0.9f) Fallo("respiración: con miedo 1 no sube");
        if (alto > cfg.respiracionMax + 1e-4f) Fallo("respiración: pasa del máximo");
        n.Actualizar(330, new ContextoSilencio { momento = "tarde", animo = 8 });
        if (n.VolumenRespiracion(330) > 0f) Fallo("respiración: el miedo no se va solo");
        n.Actualizar(331, new ContextoSilencio { momento = "noche", animo = 1 });
        if (n.VolumenRespiracion(331) <= 0f) Fallo("respiración: con el ánimo en 1 no se oye");
        var h = new NucleoSilencio(cfg, 7);
        h.Actualizar(0, new ContextoSilencio { animo = 3 });
        float antes = h.VolumenRespiracion(0);
        h.HuecoAntes(0, 3f, "prueba");
        if (h.VolumenRespiracion(3.5) <= antes) Fallo("respiración: en el hueco no sube (se va todo y queda tu respiración)");
        Console.WriteLine("   Respiración: 0 sin miedo; " + alto.ToString("0.000") + " con miedo entero; en el hueco, " +
                          h.VolumenRespiracion(3.5).ToString("0.000") + " (ánimo 3).");
    }

    // ------------------------------------------------------------------ utilidades

    static string Reloj(double t) { int s = (int)t; return (s / 60).ToString("00") + ":" + (s % 60).ToString("00"); }

    static ConfigSilencio Leer(string ruta)
    {
        var op = new JsonSerializerOptions { IncludeFields = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var cfg = JsonSerializer.Deserialize<ConfigSilencio>(File.ReadAllText(ruta), op);
        if (cfg == null) throw new Exception("silencio.json vacío");
        return cfg;
    }

    static void ComprobarClips(ConfigSilencio cfg, string raiz)
    {
        string res = Path.Combine(raiz, "Assets", "Resources");
        bool Existe(string r) => new[] { ".wav", ".ogg", ".mp3", ".aiff" }.Any(x => File.Exists(Path.Combine(res, r + x)));
        int total = 0;
        foreach (var e in cfg.inquietantes)
            foreach (var c in e.clips) { total++; if (!Existe(c)) Fallo("falta el clip " + c + " («" + e.id + "»)"); }
        if (!Existe(cfg.respiracionClip)) Fallo("falta el clip de la respiración " + cfg.respiracionClip);
        if (!Existe(cfg.menuClip)) Fallo("falta el clip del menú " + cfg.menuClip);
        Console.WriteLine("   " + total + " clips del catálogo, todos en Resources: " + (fallos.Count == 0 ? "sí" : "no"));
    }

    static string BuscarRaiz()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets", "Resources"))) d = d.Parent;
        if (d == null) throw new Exception("No encuentro la raíz del proyecto (con Assets/Resources).");
        return d.FullName;
    }
}
