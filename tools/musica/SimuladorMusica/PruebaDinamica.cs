using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheFog.Sonido;

// Hilo música 2 (9/12/2026): pruebas SIN Unity de la tensión con sus capas, del lecho de cada zona y de los acentos
// (NucleoMusica, musica.json → capas, zonas, acentos, trasHueco). Imprime la línea de tiempo de la noche del prólogo
// (tarde en la cabaña, apagón, el sendero, la torre, la vuelta y Fred en la puerta) y comprueba las reglas:
//   · sin archivos de capas, zonas ni acentos, nada de eso suena ni da órdenes;
//   · la tensión va de 0 a 1; el ambiente solo no pasa de su tope; una mañana tranquila no mueve ninguna capa;
//   · el filo agudo solo suena con peligro de verdad o tras un acento;
//   · las capas y el lecho callan en el hueco, bajo la radio y la tele y en los negros, como el resto de la música;
//   · cruzar una puerta un instante no cambia el lecho de zona; quedarse sí, con fundido cruzado;
//   · un acento nunca suena antes de su hora, nunca pasa del tope, respeta la separación y su enfriamiento, se pierde
//     si suena algo del mundo, baja en una conversación y no repite pista dos veces seguidas;
//   · un acento empuja la tensión y el empujón se va solo;
//   · la mirada del cazador, la mirilla y la respiración en la puerta NO tienen acento (CALIDAD.md: ahí manda el silencio);
//   · todo junto (pista, capas y lecho) no pasa de 0,6.
static class Dinamica
{
    static Action<string> fallo;
    static void Fallo(string s) { fallo("dinámica: " + s); }

    static readonly string[] Temas = { "juego_dia", "juego_noche", "juego_peligro" };

    public static void Probar(ConfigMusica cfg, string raiz, Action<string> alFallar)
    {
        fallo = alFallar;
        Console.WriteLine();
        Console.WriteLine("== Hilo música 2: tensión, capas, zonas y acentos");
        Console.WriteLine("   " + cfg.capas.Count + " capas (" + string.Join(", ", cfg.capas.Select(c => c.id + " " + c.desde + "–" + c.hasta)) + "), "
                          + cfg.zonas.Count + " zonas, " + cfg.acentos.Count + " acentos, " + cfg.trasHueco.Count + " reglas tras el hueco.");
        Console.WriteLine("   Tope de un acento: " + cfg.acentoTope + " (" + Db(cfg.acentoTope) + "); separación mínima " + cfg.acentoSeparacion + " s.");
        EnDisco(cfg, raiz);
        SinExtras(cfg);
        LineaDeTiempo(cfg);
        Reglas(cfg);
        Acentos(cfg);
        Canon(cfg);
    }

    // ------------------------------------------------------------------ archivos simulados

    static float Todo(ConfigMusica cfg, string id)
    {
        if (Temas.Contains(id)) return 150f;
        if (cfg.capas.Any(c => c.id == id)) return 60f;
        if (cfg.zonas.Any(z => z.pista == id)) return 90f;
        if (cfg.acentos.Any(a => a.pistas.Contains(id))) return 8f;
        return 0f;
    }

    static float SoloTemas(string id) => Temas.Contains(id) ? 150f : 0f;

    static string Db(float v) => v <= 0.000001f ? "−∞ dB" : (20 * Math.Log10(v)).ToString("0") + " dB";
    static string Hora(double t) { int s = (int)Math.Floor(t + 1e-6); return (s / 60).ToString("00") + ":" + (s % 60).ToString("00"); }

    // ------------------------------------------------------------------ lo que hay en el proyecto

    static void EnDisco(ConfigMusica cfg, string raiz)
    {
        string carpeta = Path.Combine(raiz, "Assets", "Resources", cfg.carpeta.Replace('/', Path.DirectorySeparatorChar));
        var pedidos = new List<string>();
        pedidos.AddRange(cfg.capas.Select(c => c.id));
        pedidos.AddRange(cfg.zonas.Select(z => z.pista));
        foreach (var a in cfg.acentos) pedidos.AddRange(a.pistas);
        var faltan = pedidos.Distinct().Where(id => !File.Exists(Path.Combine(carpeta, id + ".ogg")) && !File.Exists(Path.Combine(carpeta, id + ".wav"))).ToList();
        Console.WriteLine("   Archivos de capas, zonas y acentos en el proyecto: " + (pedidos.Distinct().Count() - faltan.Count) + " de " + pedidos.Distinct().Count()
                          + (faltan.Count > 0 ? " (faltan: " + string.Join(", ", faltan) + "; lo que falta calla, no es un error)" : "") + ".");
    }

    // ------------------------------------------------------------------ sin archivos de lo nuevo

    static void SinExtras(ConfigMusica cfg)
    {
        var nu = new NucleoMusica(cfg, 5, SoloTemas);
        int ordenes = 0; float capas = 0f, zona = 0f;
        bool pedido = false;
        for (double t = 0; t < 300; t += 0.05)
        {
            var c = new ContextoMusica { fase = "madrugada", dia = 3, niebla = 4, animo = 1, zona = t < 150 ? "cabana" : "bosque", oscuras = true, visitante = t > 200 };
            if (Math.Abs(t - 100) < 0.01) pedido = nu.PedirAcento(t, "grave", 0f);
            nu.Actualizar(t, c);
            ordenes += nu.OrdenesZona.Count + nu.OrdenesAcento.Count;
            capas = Math.Max(capas, nu.VolCapas.Sum());
            zona = Math.Max(zona, nu.TotalZona);
        }
        if (ordenes > 0 || capas > 0f || zona > 0f || pedido) Fallo("sin archivos de capas, zonas ni acentos ha sonado algo de eso");
        if (nu.Tension < 0.5f) Fallo("sin archivos de capas la tensión no se calcula (" + nu.Tension + ")");
        Console.WriteLine("   Solo con las tres pistas: órdenes de zona y de acento = " + ordenes + ", capas = " + capas + ", lecho = " + zona + ", tensión calculada = " + nu.Tension.ToString("0.00") + ".");
    }

    // ------------------------------------------------------------------ la noche del prólogo

    class Momento
    {
        public ContextoMusica c = new ContextoMusica();
        public string quees = "";
        public string acento;          // pedir este acento ahora
        public float demora;
    }

    /// <summary>La noche del prólogo en siete minutos: lo que el director leería del juego en el segundo t.</summary>
    static Momento Prologo(double t)
    {
        var m = new Momento();
        var c = m.c;
        c.prologo = true; c.dia = 0; c.animo = -1; c.lugar = "cabana";
        if (t < 60) { c.fase = "tarde"; c.zona = "cabana"; c.niebla = 1; m.quees = "Tarde del 11 en la cabaña, con luz. Niebla 1."; }
        else if (t < 75) { c.fase = "noche"; c.zona = "cabana"; c.niebla = 1; c.apagado = true; m.quees = "Se acuesta: negro."; }
        else if (t < 130) { c.fase = "madrugada"; c.zona = "cabana"; c.niebla = 2; c.oscuras = true; m.quees = "04:17. Despierta a oscuras: no hay corriente. Niebla 2."; }
        else if (t < 133) { c.fase = "madrugada"; c.zona = "bosque"; c.fuera = true; c.niebla = 2; c.oscuras = true; m.quees = "Abre la puerta y se asoma al porche (3 s)."; }
        else if (t < 140) { c.fase = "madrugada"; c.zona = "cabana"; c.niebla = 2; c.oscuras = true; m.quees = "Vuelve dentro a por la linterna."; }
        else if (t < 180) { c.fase = "madrugada"; c.zona = "bosque"; c.fuera = true; c.niebla = 2; c.oscuras = true; m.quees = "Sale: bidón, generador. Fuera, a oscuras."; }
        else if (t < 240) { c.fase = "madrugada"; c.zona = "bosque"; c.fuera = true; c.niebla = 3; m.quees = "Vuelve la luz. Sendero hacia la torre. Niebla 3."; }
        else if (t < 300) { c.fase = "madrugada"; c.zona = "torre"; c.niebla = 3; m.quees = "La torre: escalera y cabina."; }
        else if (t < 340) { c.fase = "madrugada"; c.zona = "bosque"; c.fuera = true; c.niebla = 4; m.quees = "Vuelta por el sendero. Niebla 4."; }
        else { c.fase = "madrugada"; c.zona = "cabana"; c.niebla = 4; m.quees = "Dentro, con la puerta cerrada. Niebla 4."; }

        if (t >= 200 && t < 215) { c.conversacion = true; m.quees += " | La emisora: el cabo Salcedo."; }
        if (t >= 262 && t < 262.05) { m.acento = "frio"; m.demora = 0.6f; }
        if (t >= 262 && t < 263) m.quees += " | Reporta a quien está parado en la pista (tablet): acento frío.";
        // Fred: el hueco de 3 s, los dos golpes en 363, y se queda esperando en el porche.
        if (t >= 360 && t < 372) { c.hueco = true; m.quees += " | HUECO (Fred llega al porche)."; }
        if (t >= 363) { c.visitante = true; }
        if (t >= 363 && t < 363.05) { m.acento = "grave"; m.demora = 1.2f; }
        if (t >= 363 && t < 380) m.quees += " | Dos golpes. Fred espera en el porche.";
        if (t >= 380 && t < 405) { c.conversacion = true; m.quees += " | Conversación con la hoja cerrada."; }
        if (t >= 405) m.quees += " | Fred sigue ahí.";
        return m;
    }

    static string Estado(ConfigMusica cfg, NucleoMusica nu)
    {
        var p = new List<string>();
        p.Add("tensión " + nu.Tension.ToString("0.00"));
        var v = nu.Voces[nu.Activa];
        p.Add(v.tema == null ? "pista: nada" : v.tema.Replace("juego_", "") + " " + Db(v.volumen));
        for (int i = 0; i < cfg.capas.Count; i++) p.Add(cfg.capas[i].id.Replace("capa_", "") + " " + Db(nu.VolCapas[i]));
        p.Add("lecho " + (nu.ZonaSonando ?? "nada").Replace("zona_", "") + " " + Db(nu.TotalZona));
        return string.Join(" · ", p);
    }

    static void LineaDeTiempo(ConfigMusica cfg)
    {
        Console.WriteLine();
        Console.WriteLine("== La noche del prólogo (7 minutos, todos los archivos, semilla 1)");
        var nu = new NucleoMusica(cfg, 1, id => Todo(cfg, id));
        nu.AlRegistrar = r => { if (r.que == "zona" || r.que.StartsWith("acento") || r.que == "entra" || r.que == "cambia") Console.WriteLine("   " + r); };
        const double dt = 0.05;
        string antes = null;
        float maxTotal = 0f;
        for (int paso = 0; paso < (int)(430 / dt); paso++)
        {
            double t = paso * dt;
            var m = Prologo(t);
            if (m.quees != antes) { Console.WriteLine("   " + Hora(t) + "  ·······   " + m.quees); antes = m.quees; }
            if (m.acento != null) nu.PedirAcento(t, m.acento, m.demora);
            nu.Actualizar(t, m.c);
            float total = nu.Total + nu.VolCapas.Sum() + nu.TotalZona;
            maxTotal = Math.Max(maxTotal, total);
            if (paso % (int)(20 / dt) == 0 && paso > 0) Console.WriteLine("   " + Hora(t) + "  suena     " + Estado(cfg, nu));
        }
        Console.WriteLine("   Lo más alto que llega todo junto: " + maxTotal.ToString("0.000") + " (" + Db(maxTotal) + ").");
    }

    // ------------------------------------------------------------------ reglas de tensión, capas y zonas

    static void Reglas(ConfigMusica cfg)
    {
        Console.WriteLine();
        Console.WriteLine("== Reglas de la tensión, las capas y las zonas");
        int filo = cfg.capas.FindIndex(c => c.id == "capa_filo");
        int pulso = cfg.capas.FindIndex(c => c.id == "capa_pulso");

        // 1. Una mañana tranquila del jueves: ninguna capa.
        {
            var nu = new NucleoMusica(cfg, 2, id => Todo(cfg, id));
            float capas = 0f, tmax = 0f;
            for (double t = 0; t < 240; t += 0.05)
            {
                nu.Actualizar(t, new ContextoMusica { fase = "manana", dia = 1, niebla = 0, animo = 7, zona = "cabana" });
                capas = Math.Max(capas, nu.VolCapas.Sum()); tmax = Math.Max(tmax, nu.Tension);
            }
            if (capas > 0.0001f) Fallo("una mañana tranquila mueve las capas de tensión (" + capas + ")");
            Console.WriteLine("   Jueves por la mañana, ánimo 7, sin niebla: tensión " + tmax.ToString("0.00") + ", capas " + Db(capas) + ".");
        }

        // 2. Lo peor del ambiente sin peligro: no pasa del tope y el filo no suena.
        {
            var nu = new NucleoMusica(cfg, 3, id => Todo(cfg, id));
            float tmax = 0f, vFilo = 0f, vPulso = 0f;
            for (double t = 0; t < 240; t += 0.05)
            {
                nu.Actualizar(t, new ContextoMusica { fase = "madrugada", dia = 3, niebla = 5, animo = 0, zona = "bosque", fuera = true, oscuras = true });
                tmax = Math.Max(tmax, nu.Tension);
                if (filo >= 0) vFilo = Math.Max(vFilo, nu.VolCapas[filo]);
                if (pulso >= 0) vPulso = Math.Max(vPulso, nu.VolCapas[pulso]);
            }
            if (tmax > cfg.tensionTopeAmbiente + 0.001f) Fallo("el ambiente solo pasa de su tope (" + tmax + ")");
            if (filo >= 0 && cfg.capas[filo].desde >= cfg.tensionTopeAmbiente && vFilo > 0.0001f) Fallo("el filo suena sin peligro de verdad (" + vFilo + ")");
            if (pulso >= 0 && vPulso <= 0.0001f) Fallo("en la peor noche el pulso no llega a sonar");
            Console.WriteLine("   Sábado de madrugada, fuera, a oscuras, niebla 5, ánimo 0, sin nadie: tensión " + tmax.ToString("0.00") + " (tope " + cfg.tensionTopeAmbiente
                              + "), pulso " + Db(vPulso) + ", filo " + Db(vFilo) + ".");
        }

        // 2b. El sendero a oscuras (hilo sendero): el bosque cerrado suma dentro del tope; a tientas pasa del tope y el
        //     pulso se oye; al encender la linterna vuelve a bajar.
        {
            var nu = new NucleoMusica(cfg, 5, id => Todo(cfg, id));
            float tClaro = 0f, tBosque = 0f, tTientas = 0f, tLuego = 0f, vPulso = 0f;
            for (double t = 0; t < 400; t += 0.05)
            {
                var c = new ContextoMusica { fase = "noche", dia = 1, niebla = 1, animo = 7, zona = "bosque", fuera = true };
                if (t >= 60) c.oscuridadBosque = 0.9f;
                c.aTientas = t >= 150 && t < 220;
                nu.Actualizar(t, c);
                if (t < 60) tClaro = nu.Tension;
                else if (t < 150) tBosque = nu.Tension;
                else if (t < 220) { tTientas = nu.Tension; if (pulso >= 0) vPulso = Math.Max(vPulso, nu.VolCapas[pulso]); }
                else tLuego = nu.Tension;
            }
            if (cfg.tensionBosqueOscuro > 0f && tBosque <= tClaro + 0.01f) Fallo("el bosque cerrado de noche no sube la tensión (" + tClaro + " → " + tBosque + ")");
            if (tBosque > cfg.tensionTopeAmbiente + 0.001f) Fallo("el bosque oscuro solo pasa del tope del ambiente (" + tBosque + ")");
            if (tTientas < cfg.tensionATientas - 0.02f) Fallo("a tientas la tensión no llega a tensionATientas (" + tTientas + ")");
            if (cfg.tensionATientas >= cfg.tensionVisitante) Fallo("andar a tientas tensa tanto como alguien en la puerta (tensionATientas ≥ tensionVisitante)");
            if (pulso >= 0 && vPulso <= 0.0001f) Fallo("a tientas el pulso no llega a sonar");
            if (tLuego > tBosque + 0.02f) Fallo("al encender la linterna la tensión no vuelve a la del bosque (" + tLuego + ")");
            Console.WriteLine("   Sendero de noche: en el claro " + tClaro.ToString("0.00") + ", bosque cerrado " + tBosque.ToString("0.00") + ", a tientas "
                              + tTientas.ToString("0.00") + " (pulso " + Db(vPulso) + "), con la linterna otra vez " + tLuego.ToString("0.00") + ".");
        }

        // 3. Con un cazador encima: tensión a 1, filo entero; al irse, baja despacio.
        {
            var nu = new NucleoMusica(cfg, 4, id => Todo(cfg, id));
            float tmax = 0f, vFilo = 0f; double tSube = -1, tBaja = -1;
            for (double t = 0; t < 200; t += 0.05)
            {
                bool caza = t >= 30 && t < 80;
                var c = new ContextoMusica { fase = "noche", dia = 2, niebla = 2, animo = 5, zona = "bosque", fuera = true };
                if (caza) { c.cazadorDistancia = 4f; c.peligro = 0.9f; }
                nu.Actualizar(t, c);
                tmax = Math.Max(tmax, nu.Tension);
                if (filo >= 0) vFilo = Math.Max(vFilo, nu.VolCapas[filo]);
                if (tSube < 0 && caza && nu.Tension > 0.9f) tSube = t - 30;
                if (tBaja < 0 && t > 80 && nu.Tension < 0.5f) tBaja = t - 80;
            }
            if (tmax < 0.95f) Fallo("con un cazador a 4 m la tensión no llega arriba (" + tmax + ")");
            if (filo >= 0 && vFilo <= 0.0001f) Fallo("con un cazador encima el filo no suena");
            if (tSube < 0 || tSube > cfg.tensionSube + 0.5) Fallo("la tensión tarda demasiado en subir (" + tSube + " s)");
            if (tBaja >= 0 && tBaja < 3) Fallo("la tensión cae demasiado deprisa al irse el cazador (" + tBaja + " s)");
            Console.WriteLine("   Cazador a 4 m: tensión " + tmax.ToString("0.00") + " en " + tSube.ToString("0.0") + " s, filo " + Db(vFilo) + "; al irse baja de 0,5 a los " + tBaja.ToString("0") + " s.");
        }

        // 4. Las capas y el lecho callan en el hueco, bajo la tele y en negro.
        foreach (string que in new[] { "hueco", "mundo", "apagado" })
        {
            var nu = new NucleoMusica(cfg, 6, id => Todo(cfg, id));
            float dentro = 0f, antes = 0f;
            for (double t = 0; t < 120; t += 0.05)
            {
                var c = new ContextoMusica { fase = "madrugada", dia = 2, niebla = 3, animo = 3, zona = "cabana", visitante = true };
                bool si = t >= 60 && t < 90;
                if (si) { if (que == "hueco") c.hueco = true; else if (que == "mundo") c.mundo = true; else c.apagado = true; }
                nu.Actualizar(t, c);
                float suma = nu.VolCapas.Sum() + nu.TotalZona;
                if (t > 50 && t < 60) antes = Math.Max(antes, suma);
                if (si && t > 60 + 2.5) dentro = Math.Max(dentro, suma);
            }
            float tope = que == "hueco" ? antes * (cfg.hueco + 0.02f) : 0.0005f;
            if (antes <= 0.001f) Fallo("con alguien en la puerta las capas y el lecho no suenan");
            if (dentro > tope) Fallo("las capas y el lecho no callan en «" + que + "» (" + dentro + ")");
            Console.WriteLine("   En «" + que + "»: capas y lecho de " + Db(antes) + " a " + Db(dentro) + ".");
        }

        // 5. Zonas: asomarse no cambia; quedarse sí, con fundido; nunca hay hueco entre un lecho y otro.
        {
            var nu = new NucleoMusica(cfg, 7, id => Todo(cfg, id));
            var cambios = new List<string>();
            float minCruce = 1f; double tCambio = -1;
            for (double t = 0; t < 200; t += 0.05)
            {
                string zona = t < 40 ? "cabana" : t < 41.5 ? "bosque" : t < 80 ? "cabana" : t < 140 ? "bosque" : "torre";
                nu.Actualizar(t, new ContextoMusica { fase = "tarde", dia = 1, niebla = 1, animo = 7, zona = zona, fuera = zona == "bosque" });
                foreach (var o in nu.OrdenesZona) { cambios.Add(Hora(t) + " " + o.tema); if (t > 60 && tCambio < 0) tCambio = t; }
                if (tCambio >= 0 && t >= tCambio && t < tCambio + cfg.zonaFundido) minCruce = Math.Min(minCruce, nu.TotalZona / Math.Max(0.0001f, cfg.volumenGeneral * cfg.zonasVolumen));
            }
            Console.WriteLine("   Zonas (cabaña, 1,5 s en el porche, cabaña, bosque, torre): " + string.Join(", ", cambios) + ".");
            if (cambios.Count != 3) Fallo("los cambios de zona no son los esperados (" + string.Join(", ", cambios) + ")");
            if (cambios.Count >= 1 && !cambios[0].EndsWith("zona_cabana")) Fallo("la primera zona no es la cabaña");
            if (minCruce < 0.6f) Fallo("en el fundido entre zonas hay un bache (" + minCruce.ToString("0.00") + ")");
        }

        // 6. Todo junto no pasa de 0,6 ni en lo peor.
        {
            var nu = new NucleoMusica(cfg, 8, id => Todo(cfg, id));
            float max = 0f;
            for (double t = 0; t < 200; t += 0.05)
            {
                var c = new ContextoMusica { fase = "madrugada", dia = 1, niebla = 0, animo = 7, zona = "bosque", fuera = true, visitante = true, cazadorDistancia = 2f, peligro = 1f };
                nu.Actualizar(t, c);
                max = Math.Max(max, nu.Total + nu.VolCapas.Sum() + nu.TotalZona);
            }
            if (max > 0.6f) Fallo("todo junto pasa de 0,6 (" + max + ")");
            Console.WriteLine("   Lo más alto posible (pista del peligro, las capas y el lecho): " + max.ToString("0.000") + " (" + Db(max) + ").");
        }
    }

    // ------------------------------------------------------------------ acentos

    static void Acentos(ConfigMusica cfg)
    {
        Console.WriteLine();
        Console.WriteLine("== Reglas de los acentos");
        var noche = new Func<ContextoMusica>(() => new ContextoMusica { fase = "noche", dia = 1, niebla = 1, animo = 6, zona = "cabana" });

        // 1. Hora, tope, separación, enfriamiento y alternancia.
        {
            var nu = new NucleoMusica(cfg, 11, id => Todo(cfg, id));
            var sonados = new List<(double t, string id, string pista, float vol)>();
            var pedidos = new Dictionary<double, bool>();
            var a = cfg.Acento("grave");
            for (double t = 0; t < 600; t += 0.05)
            {
                // Se pide a los 10 s (demora 1,5), otra vez a los 20 (demasiado pronto), a los 50 (otro acento: sí),
                // a los 60 (el grave, en su enfriamiento si este es mayor de 50 s) y a los 300 (sí).
                foreach (var (cuando, id, dem) in new[] { (10.0, "grave", 1.5f), (20.0, "grave", 0f), (50.0, "frio", 0f), (60.0, "grave", 0f), (300.0, "grave", 0f), (400.0, "grave", 0f) })
                    if (Math.Abs(t - cuando) < 0.01) pedidos[cuando] = nu.PedirAcento(t, id, dem);
                nu.Actualizar(t, noche());
                foreach (var o in nu.OrdenesAcento) sonados.Add((t, o.id, o.pista, o.volumen));
            }
            Console.WriteLine("   Sonaron: " + string.Join("; ", sonados.Select(s => Hora(s.t) + " " + s.id + " (" + s.pista + ") a " + s.vol.ToString("0.00"))) + ".");
            if (sonados.Count == 0 || Math.Abs(sonados[0].t - 11.5) > 0.11) Fallo("el acento no suena a su hora (pedido a 10 s con 1,5 de demora)");
            if (sonados.Any(s => s.t < 11.4)) Fallo("un acento ha sonado antes de su hora");
            if (pedidos[20.0]) Fallo("se aceptó un acento a los 8,5 s del anterior (separación " + cfg.acentoSeparacion + ")");
            if (!pedidos[50.0]) Fallo("no se aceptó otro acento pasada la separación");
            if (a.enfriamiento > 50 && pedidos[60.0]) Fallo("el acento grave sonó dentro de su enfriamiento");
            if (!pedidos[300.0]) Fallo("el acento grave no vuelve pasado su enfriamiento");
            if (sonados.Any(s => s.vol > cfg.acentoTope + 0.0001f)) Fallo("un acento pasa del tope");
            var graves = sonados.Where(s => s.id == "grave").Select(s => s.pista).ToList();
            if (a.pistas.Count > 1) for (int i = 1; i < graves.Count; i++) if (graves[i] == graves[i - 1]) Fallo("el acento grave repite pista dos veces seguidas");
            for (int i = 1; i < sonados.Count; i++) if (sonados[i].t - sonados[i - 1].t < cfg.acentoSeparacion - 0.1) Fallo("dos acentos a menos de la separación");
        }

        // 2. Se pierde bajo la tele o en negro; baja en una conversación.
        {
            foreach (string que in new[] { "mundo", "apagado", "conversacion" })
            {
                var nu = new NucleoMusica(cfg, 12, id => Todo(cfg, id));
                int n = 0; float vol = 0f;
                for (double t = 0; t < 60; t += 0.05)
                {
                    var c = noche();
                    if (que == "mundo") c.mundo = true; else if (que == "apagado") c.apagado = true; else c.conversacion = true;
                    if (Math.Abs(t - 10) < 0.01) nu.PedirAcento(t, "grave", 1f);
                    nu.Actualizar(t, c);
                    foreach (var o in nu.OrdenesAcento) { n++; vol = o.volumen; }
                }
                var a = cfg.Acento("grave");
                if (que != "conversacion" && n > 0) Fallo("un acento suena en «" + que + "»");
                if (que == "conversacion" && (n != 1 || vol > a.volumen * cfg.acentosVolumen * cfg.acentoEnConversacion + 0.001f)) Fallo("en una conversación el acento no baja (" + vol + ")");
                Console.WriteLine("   En «" + que + "»: " + (n == 0 ? "se pierde" : "suena a " + vol.ToString("0.00")) + ".");
            }
        }

        // 3. Empuja la tensión y el empujón se va.
        {
            var nu = new NucleoMusica(cfg, 13, id => Todo(cfg, id));
            float antes = 0f, pico = 0f, despues = 0f;
            var a = cfg.Acento("frio");
            for (double t = 0; t < 200; t += 0.05)
            {
                if (Math.Abs(t - 60) < 0.01) nu.PedirAcento(t, "frio", 0f);
                nu.Actualizar(t, noche());
                if (t > 55 && t < 60) antes = nu.Tension;
                if (t > 60 && t < 60 + cfg.tensionSube + 2) pico = Math.Max(pico, nu.Tension);
                if (t > 60 + cfg.empujeDura + cfg.tensionBaja) despues = nu.Tension;
            }
            if (pico < antes + a.empuje * 0.5f) Fallo("un acento no empuja la tensión (de " + antes + " a " + pico + ")");
            if (despues > antes + 0.03f) Fallo("el empujón de un acento no se va (" + despues + " frente a " + antes + ")");
            Console.WriteLine("   Un acento frío empuja la tensión de " + antes.ToString("0.00") + " a " + pico.ToString("0.00") + " y vuelve a " + despues.ToString("0.00") + ".");
        }

        // 4. El mismo acento pedido otra vez mientras espera solo mueve su hora (el hueco se alargó).
        {
            var nu = new NucleoMusica(cfg, 14, id => Todo(cfg, id));
            var horas = new List<double>();
            for (double t = 0; t < 60; t += 0.05)
            {
                if (Math.Abs(t - 10) < 0.01) nu.PedirAcento(t, "grave", 3f);
                if (Math.Abs(t - 12) < 0.01) nu.PedirAcento(t, "grave", 4f);
                nu.Actualizar(t, noche());
                foreach (var o in nu.OrdenesAcento) horas.Add(t);
            }
            if (horas.Count != 1 || Math.Abs(horas[0] - 16) > 0.11) Fallo("pedir dos veces el mismo acento no mueve su hora (" + string.Join(", ", horas) + ")");
        }
    }

    // ------------------------------------------------------------------ el canon

    static void Canon(ConfigMusica cfg)
    {
        // CALIDAD.md: «No es un susto con golpe de música: el silencio de antes y los dos segundos de mirada son el miedo».
        foreach (string motivo in new[] { "mirada", "mirilla", "mirilla_golpe", "respiracion_puerta", "silencio_largo", "silueta_se_va" })
            if (cfg.TrasHueco(motivo) != null) Fallo("el hueco «" + motivo + "» tiene acento: ese momento se queda en silencio (CALIDAD.md)");
        foreach (var r in cfg.trasHueco) if (r.demora < 0.3f) Fallo("el acento tras «" + r.motivo + "» llega pegado al momento (demora " + r.demora + "): debe ir después");
        Console.WriteLine("   Canon: la mirada del cazador, la mirilla y la respiración en la puerta no llevan acento; los demás van después del momento (" +
                          string.Join(", ", cfg.trasHueco.Select(r => r.motivo + " → " + r.acento + " a los " + r.demora + " s")) + ").");
    }
}
