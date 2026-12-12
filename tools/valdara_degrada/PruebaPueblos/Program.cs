// Hilo degradación: prueba del estado del pueblo fuera de Unity.
// Genera N pueblos con semillas distintas (sobre varios censos de mentira con las mismas filas que PuebloBuilder) y
// partidas de dos clases: de mentira (el estado cambia al azar, con las banderas del guion) y reales (el motor de
// partida jugado con decisiones al azar, con una foto cada mañana). Comprueba:
//   · los datos (degradacion.json) no tienen errores;
//   · ningún pueblo contradice el canon ni el guion (ComprobadorCanon), ni de un día para otro;
//   · la misma partida da siempre el mismo pueblo, sea cual sea el orden de las fotos;
//   · dos partidas no enseñan el mismo pueblo el mismo día (huellas distintas), y ninguna casa cae siempre ni nunca;
//   · el pueblo empeora cada día y cae antes cuando la partida va peor;
//   · cada sitio abierto tiene algo que lanzar, y lo que lanza existe (o está apuntado como pendiente).
// Sale con 0 si todo va bien.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using TheFog.Partida;
using TheFog.Valdara.Degradacion;

static class Programa
{
    static readonly JsonSerializerOptions Opciones = new JsonSerializerOptions { IncludeFields = true };
    static readonly List<string> fallos = new List<string>();
    static readonly List<string> avisos = new List<string>();

    // Enganches preparados para diálogos de otros hilos: pueden no existir todavía.
    static readonly HashSet<string> DeOtrosHilos = new HashSet<string> { "fred_julian", "fred_valla", "fred_plan" };

    static int Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        int n = args.Length > 0 ? int.Parse(args[0]) : 500;
        bool estricto = args.Contains("--estricto");
        string raiz = BuscarRaiz();
        var datos = JsonSerializer.Deserialize<DatosDegradacion>(File.ReadAllText(Path.Combine(raiz, "Assets", "Resources", "Valdara", "degradacion.json")), Opciones);

        // 1. Datos.
        var errores = datos.Validar();
        foreach (var e in errores) Console.WriteLine("DATOS: " + e);
        int faltan = datos.modelos.Count(m => string.IsNullOrEmpty(m.ruta));
        Console.WriteLine("Datos: " + datos.sitios.Count + " sitios, " + datos.variantes.Count + " variantes, " + datos.modelos.Count + " modelos (" + faltan + " faltan), " + errores.Count + " errores");

        // 2. Lo que lanzan los sitios existe.
        Contenido(raiz, datos, estricto);

        // 3. Censos.
        var censos = new List<CensoPueblo>();
        for (int i = 0; i < 12; i++) censos.Add(CensoDeMentira(datos, 1987 + i * 31));
        censos.Add(CensoPueblo.Crear(datos.trazado, new List<CasaCenso>()));   // pueblo sin casas: no debe romper nada
        Console.WriteLine("Censos: " + string.Join(", ", censos.Select(c => c.casas.Count)) + " casas");

        // 4. Partidas de mentira.
        var huellas = new Dictionary<int, HashSet<string>>();
        var huellasMismaPartida = new Dictionary<int, HashSet<string>>();
        var caidasPorDia = new Dictionary<int, List<double>>();
        var cuenta = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var caeCasa = new Dictionary<string, int>();
        int pueblos = 0;
        for (int d = 1; d <= 5; d++) { huellas[d] = new HashSet<string>(); huellasMismaPartida[d] = new HashSet<string>(); caidasPorDia[d] = new List<double>(); }

        var censoFijo = censos[0];
        var sensibles = new Dictionary<bool, List<double>> { { true, new List<double>() }, { false, new List<double>() } };
        // Casas sin nombre que el corte de la calle sur no alcanza nunca: las únicas de las que tiene sentido preguntar
        // si caen siempre o nunca (las de detrás del corte quedan cerradas en todas las partidas, y así debe ser).
        var calleSur = datos.Calle("sur");
        var libres = new HashSet<string>(censoFijo.casas.Where(c => !datos.sitios.Any(st => censoFijo.Resolver(st.lugar) == c)
            && !(c.calle == "sur" && c.distancia > calleSur.cordonInicial - 10f)).Select(c => c.id));
        for (int s = 1; s <= n; s++)
        {
            int semilla = s * 7919 + 13;
            var censo = censos[s % (censos.Count - 1)];
            var fotos = PartidaDeMentira(datos, semilla, new Random(semilla ^ 0x5bd1e995));
            pueblos += Revisar(datos, censo, fotos, "mentira " + semilla, cuenta, caidasPorDia, sensibles);
            // Variedad con el MISMO censo: solo cambian la semilla y la partida.
            var mismos = GeneradorPueblo.GenerarTodos(datos, censoFijo, fotos);
            foreach (var p in mismos)
            {
                huellas[p.dia].Add(p.Firma());
                if (p.dia == 3) foreach (var c in p.casas) if (c.Rango > 0 && libres.Contains(c.id)) { caeCasa.TryGetValue(c.id, out int v); caeCasa[c.id] = v + 1; }
            }
            // Variedad con la MISMA partida (mismas decisiones) y otra semilla: solo cambia la semilla.
            var igual = PartidaDeMentira(datos, semilla, new Random(424242));
            foreach (var p in GeneradorPueblo.GenerarTodos(datos, censoFijo, igual)) huellasMismaPartida[p.dia].Add(p.Firma());
        }
        // El pueblo sin casas.
        Revisar(datos, censos[censos.Count - 1], PartidaDeMentira(datos, 77, new Random(77)), "sin casas", null, null, null);

        // 5. Partidas reales del motor.
        var cat = CargarMotor(raiz);
        var erroresMotor = cat.Validar();
        int reales = Math.Max(50, n / 4), avisosMotor = 0;
        EstadoPartida.Aviso = t => avisosMotor++;
        for (int s = 1; s <= reales; s++)
        {
            int semilla = s * 104729 + 7;
            var fotos = PartidaReal(cat, datos, semilla);
            if (fotos.Count < 5) { fallos.Add("real " + semilla + ": solo " + fotos.Count + " fotos"); continue; }
            pueblos += Revisar(datos, censos[s % (censos.Count - 1)], fotos, "real " + semilla, cuenta, null, null);
        }
        Console.WriteLine("Partidas: " + n + " de mentira y " + reales + " del motor real (" + cat.cartas.Count + " cartas, " + erroresMotor.Count + " errores de datos del motor ajenos a este hilo); " + pueblos + " pueblos generados");

        // 6. Variedad y curva.
        Console.WriteLine("\nDía  lema               caídas (media / mín / máx)   huellas distintas (otra partida)   (misma partida, otra semilla)");
        for (int d = 1; d <= 5; d++)
        {
            var l = caidasPorDia[d];
            var dd = datos.Dia(d);
            Console.WriteLine(" " + d + "   " + (dd.lema ?? "").PadRight(18) + " " + Pct(l.Average()) + " / " + Pct(l.Min()) + " / " + Pct(l.Max())
                + "            " + huellas[d].Count + " de " + n + "                         " + huellasMismaPartida[d].Count + " de " + n);
            if (d > 1 && l.Average() <= caidasPorDia[d - 1].Average()) fallos.Add("el día " + d + " no cae más pueblo que el " + (d - 1));
            double minimo = d == 1 ? 0.08 : 0.9;   // el jueves casi todos los pueblos están enteros: es canon que se parezcan
            if (huellas[d].Count < minimo * n) fallos.Add("día " + d + ": solo " + huellas[d].Count + " pueblos distintos de " + n);
            if (d >= 2 && huellasMismaPartida[d].Count < 0.8 * n) fallos.Add("día " + d + ": con las mismas decisiones y otra semilla solo salen " + huellasMismaPartida[d].Count + " pueblos distintos de " + n);
        }
        int anonimas = libres.Count;
        int siempre = caeCasa.Count(k => k.Value == n), nunca = anonimas - caeCasa.Count;
        Console.WriteLine("\nEl sábado, con el mismo censo (" + anonimas + " casas sin nombre): " + siempre + " caen siempre, " + nunca + " no caen nunca"
            + "; la que más, " + Pct(caeCasa.Values.DefaultIfEmpty(0).Max() / (double)n) + "; la que menos, " + Pct(caeCasa.Values.DefaultIfEmpty(0).Min() / (double)n));
        if (siempre > 0) fallos.Add(siempre + " casas caen en todas las partidas");
        if (nunca > 0) fallos.Add(nunca + " casas no caen en ninguna partida");
        if (sensibles[true].Count > 5 && sensibles[false].Count > 5)
        {
            double mal = sensibles[true].Average(), bien = sensibles[false].Average();
            Console.WriteLine("El sábado, casas caídas con niebla 3 o más: " + Pct(mal) + " (" + sensibles[true].Count + " partidas); con niebla 1: " + Pct(bien) + " (" + sensibles[false].Count + ")");
            if (mal <= bien) fallos.Add("el pueblo no cae más deprisa cuando la niebla es alta");
        }
        PruebaDeLaPrueba(datos, censoFijo);
        Console.WriteLine("\nRecuento:");
        foreach (var kv in cuenta) Console.WriteLine("  " + kv.Key + ": " + kv.Value);

        foreach (var x in avisos.Distinct().Take(40)) Console.WriteLine("AVISO: " + x);
        foreach (var x in fallos.Distinct().Take(40)) Console.WriteLine("FALLO: " + x);
        bool ok = errores.Count == 0 && fallos.Count == 0;
        Console.WriteLine(ok ? "PRUEBA SUPERADA" : "PRUEBA CON FALLOS (" + fallos.Distinct().Count() + " fallos, " + errores.Count + " errores de datos)");
        return ok ? 0 : 1;
    }

    /// <summary>¿Ve el comprobador lo que tiene que ver? Se estropea un pueblo bueno de seis maneras y cada una debe dar falta.</summary>
    static void PruebaDeLaPrueba(DatosDegradacion datos, CensoPueblo censo)
    {
        // Una partida que tenga un cuerpo con su bulto a la vista el sábado (para poder moverlo).
        List<FotoPartida> fotos = null;
        for (int s = 31337; s < 31337 + 200; s++)
        {
            fotos = PartidaDeMentira(datos, s, new Random(s));
            if (GeneradorPueblo.GenerarTodos(datos, censo, fotos)[2].elementos.Exists(x => ComprobadorCanon.EsCuerpo(x.modelo))) break;
        }
        var estropeos = new (string nombre, Func<List<EstadoPueblo>, List<string>> hacer)[]
        {
            ("un cuerpo el jueves", d => { var c = d[0].casas.First(x => string.IsNullOrEmpty(x.sitio)); c.estado = EstadoCasa.Cuerpo; c.diaEstado = 1; c.diaCaida = 1; return ComprobadorCanon.Comprobar(datos, censo, d[0], null); }),
            ("soldados el viernes", d => { d[1].ejercito = true; return ComprobadorCanon.Comprobar(datos, censo, d[1], d[0]); }),
            ("una casa que mejora", d => { var c = d[3].casas.First(x => x.Rango >= 1 && d[2].Casa(x.id).Rango >= 1); c.estado = EstadoCasa.Habitada; return ComprobadorCanon.Comprobar(datos, censo, d[3], d[2]); }),
            ("un cuerpo en mitad de la calle", d => { var el = d[2].elementos.First(x => ComprobadorCanon.EsCuerpo(x.modelo)); var cc = censo.Casa(el.origen.Substring(5)); el.x = cc.x + cc.fx * 3f; el.z = cc.z + cc.fz * 3f; return ComprobadorCanon.Comprobar(datos, censo, d[2], d[1]); }),
            ("el corte retrocede", d => { d[4].cordones[0].distancia += 12f; return ComprobadorCanon.Comprobar(datos, censo, d[4], d[3]); }),
            ("una casa vaciada el viernes", d => { var c = d[1].casas.First(x => string.IsNullOrEmpty(x.sitio)); c.estado = EstadoCasa.Vaciada; c.diaEstado = 2; c.diaCaida = 2; return ComprobadorCanon.Comprobar(datos, censo, d[1], d[0]); }),
        };
        int vistos = 0;
        foreach (var e in estropeos)
        {
            var copia = GeneradorPueblo.GenerarTodos(datos, censo, fotos);
            List<string> faltas;
            try { faltas = e.hacer(copia); }
            catch (InvalidOperationException) { avisos.Add("prueba de la prueba: no había dónde hacer «" + e.nombre + "»"); continue; }
            if (faltas.Count > 0) vistos++; else fallos.Add("el comprobador no ve «" + e.nombre + "»");
        }
        Console.WriteLine("Comprobador: ve " + vistos + " de " + estropeos.Length + " estropeos hechos a propósito");
    }

    static string Pct(double v) { return (v * 100).ToString("0").PadLeft(3) + " %"; }
    static void Suma(SortedDictionary<string, int> c, string k) { if (c == null) return; c.TryGetValue(k, out int v); c[k] = v + 1; }

    // ------------------------------------------------------------------ Revisión de una partida

    static int Revisar(DatosDegradacion datos, CensoPueblo censo, List<FotoPartida> fotos, string donde,
                       SortedDictionary<string, int> cuenta, Dictionary<int, List<double>> caidas, Dictionary<bool, List<double>> sensibles)
    {
        List<EstadoPueblo> dias;
        try { dias = GeneradorPueblo.GenerarTodos(datos, censo, fotos); }
        catch (Exception ex) { fallos.Add(donde + ": EXCEPCIÓN " + ex); return 0; }
        EstadoPueblo ayer = null;
        foreach (var p in dias)
        {
            foreach (string f in ComprobadorCanon.Comprobar(datos, censo, p, ayer)) fallos.Add(donde + ": " + f);
            ayer = p;

            // La misma partida, el mismo pueblo: otra vez, y con las fotos en otro orden.
            var hasta = fotos.Where(f => f.dia <= p.dia).ToList();
            var otra = GeneradorPueblo.Generar(datos, censo, hasta);
            hasta.Reverse();
            var revuelta = GeneradorPueblo.Generar(datos, censo, hasta);
            string a = Entero(p), b = Entero(otra), c = Entero(revuelta);
            if (a != b) fallos.Add(donde + ", día " + p.dia + ": la misma partida no da el mismo pueblo dos veces");
            if (a != c) fallos.Add(donde + ", día " + p.dia + ": el pueblo depende del orden de las fotos");

            // Cada sitio abierto lanza algo (con la foto de hoy haciendo de motor).
            var foto = fotos.First(f => f.dia == p.dia);
            foreach (var s in p.sitios)
            {
                if (!s.abierto || s.ausente) continue;
                var g = SelectorEnganche.Elegir(s, p, foto.Cumple, 0, new HashSet<string>());
                Suma(cuenta, "día " + p.dia + " · sitio " + s.id + " = " + s.version + (g != null ? " → " + g.id : " (nada que lanzar ahora)"));
            }
            int anon = p.casas.Count(x => string.IsNullOrEmpty(x.sitio));
            if (anon > 0)
            {
                double frac = p.casas.Count(x => string.IsNullOrEmpty(x.sitio) && x.Rango > 0) / (double)anon;
                if (caidas != null) caidas[p.dia].Add(frac);
                if (sensibles != null && p.dia == 3 && (foto.niebla >= 3 || foto.niebla <= 1)) sensibles[foto.niebla >= 3].Add(frac);
            }
            Suma(cuenta, "día " + p.dia + " · cuerpos a la vista: " + p.CuerposVisibles());
            Suma(cuenta, "día " + p.dia + " · casas vaciándose: " + p.Cuantas(EstadoCasa.Vaciando));
            if (p.dia == 3) Suma(cuenta, "sábado · precintadas: " + p.Cuantas(EstadoCasa.Precintada));
            foreach (var cu in p.cuerpos) if (cu.primero && cu.dia == p.dia) Suma(cuenta, "primer muerto: día " + cu.dia + ", " + cu.quien);
            if (p.dia == 3 && censo.casas.Count > 0 && !p.cuerpos.Exists(x => x.primero)) fallos.Add(donde + ": el sábado aún no hay primer muerto");
            if (p.dia == 3 && censo.casas.Count > 10 && p.Cuantas(EstadoCasa.Vaciando) == 0) fallos.Add(donde + ": el sábado nadie vacía ninguna casa (el guion lo pide siempre)");
        }
        return dias.Count;
    }

    /// <summary>El pueblo entero como texto, piezas incluidas, para comparar dos generaciones.</summary>
    static string Entero(EstadoPueblo p) { return JsonSerializer.Serialize(p, Opciones); }

    // ------------------------------------------------------------------ Contenido

    static void Contenido(string raiz, DatosDegradacion datos, bool estricto)
    {
        string dDialogos = Path.Combine(raiz, "Assets", "Resources", "Dialogos"), dCartas = Path.Combine(raiz, "Assets", "Resources", "Cartas");
        var pendientes = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var s in datos.sitios)
            foreach (var v in s.versiones)
                foreach (var g in v.enganches)
                {
                    string ruta = Path.Combine(g.tipo == "dialogo" ? dDialogos : dCartas, g.id + ".json");
                    if (File.Exists(ruta)) continue;
                    if (DeOtrosHilos.Contains(g.id)) continue;
                    pendientes.Add(g.tipo + " " + g.id);
                }
        foreach (string p in pendientes)
        {
            if (estricto) fallos.Add("falta el " + p + " que lanza un sitio");
            else avisos.Add("todavía no existe el " + p + " (lo lanza un sitio)");
        }
        Console.WriteLine("Contenido: " + pendientes.Count + " diálogos o cartas de este hilo por escribir");
    }

    // ------------------------------------------------------------------ Censo de mentira

    /// <summary>Un pueblo con las mismas filas, medidas y reglas que PuebloBuilder.Fila, pero con su propio azar.</summary>
    static CensoPueblo CensoDeMentira(DatosDegradacion datos, int semilla)
    {
        var rng = new Random(semilla);
        var filas = new (string nombre, double ax, double az, double bx, double bz, double hx, double hz)[]
        {
            ("Plaza norte este", 3.2, -139, 12, -139, 0, -1), ("Plaza sur oeste", -12, -161, -3.2, -161, 0, 1),
            ("Plaza oeste sur", -12, -161, -12, -153.2, 1, 0), ("Plaza este norte", 12, -146.8, 12, -139, -1, 0),
            ("Plaza este sur", 12, -161, 12, -153.2, -1, 0),
            ("Calle norte, oeste", -3.2, -110, -3.2, -129, 1, 0), ("Calle norte, este", 3.2, -110, 3.2, -129, -1, 0),
            ("Calle sur, oeste", -3.2, -171, -3.2, -198, 1, 0), ("Calle sur, este", 3.2, -180.5, 3.2, -198, -1, 0),
            ("Calle oeste, norte", -60, -146.8, -22, -146.8, 0, -1), ("Calle oeste, sur", -60, -153.2, -22, -153.2, 0, 1),
            ("Calle este, norte", 22, -146.8, 60, -146.8, 0, -1), ("Calle este, sur", 22, -153.2, 60, -153.2, 0, 1),
        };
        var especiales = new Dictionary<string, string> { { "Calle norte, oeste", "vecino" }, { "Plaza este norte", "dispensario" }, { "Calle oeste, sur", "casa_radio" } };
        var casas = new List<CasaCenso>();
        foreach (var f in filas)
        {
            double dx = f.bx - f.ax, dz = f.bz - f.az, len = Math.Sqrt(dx * dx + dz * dz);
            dx /= len; dz /= len;
            double s = 0; int num = 0; bool primera = true;
            while (len - s > 3.5)
            {
                double w = Math.Min(5.5 + rng.NextDouble() * 3.5, len - s);
                if (len - s - w < 3.5) w = len - s;
                bool tapia = w > 4 && rng.NextDouble() < 0.12 && num > 0;
                if (!tapia)
                {
                    num++;
                    bool abandonada = rng.NextDouble() < 0.12;
                    if (!abandonada)
                    {
                        double c = s + w / 2 + (rng.NextDouble() - 0.5) * Math.Max(0, w - 2.2);
                        string id = primera && especiales.ContainsKey(f.nombre) ? especiales[f.nombre] : Slug(f.nombre) + ".casa_" + num;
                        primera = false;
                        casas.Add(new CasaCenso { id = id, fila = f.nombre, numero = num, x = (float)(f.ax + dx * c), z = (float)(f.az + dz * c), fx = (float)f.hx, fz = (float)f.hz });
                    }
                }
                s += w;
            }
        }
        return CensoPueblo.Crear(datos.trazado, casas);
    }

    static string Slug(string s)
    {
        var sb = new StringBuilder();
        foreach (char ch in s.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(ch)) sb.Append(ch);
            else if (sb.Length > 0 && sb[sb.Length - 1] != '_') sb.Append('_');
        }
        return sb.ToString().Trim('_');
    }

    // ------------------------------------------------------------------ Partidas

    static readonly string[] Vecinos = { "elena", "fred", "matias", "pilar", "remedios", "tomas" };
    // Banderas del guion que mueven el pueblo, con el primer día en que una partida puede tenerlas por la mañana.
    static readonly (string bandera, int dia, double prob)[] DelGuion =
    {
        ("hablo_con_voz", 1, 0.4), ("dije_sin_novedad", 1, 0.4), ("abuelo_decidido", 1, 0.2), ("no_freno", 2, 0.2), ("dejo_fuera_alguien", 1, 0.4),
        ("perro_suelto", 2, 0.3), ("perro_agua", 2, 0.3), ("perro_dejado", 2, 0.3),
        ("maruja_abrio", 3, 0.35), ("lena_maruja", 3, 0.3), ("eusebio_delatado", 3, 0.2), ("trato_vertice", 2, 0.2), ("vio_cruces", 2, 0.25),
        ("tiene_expediente", 3, 0.3), ("vio_expediente", 3, 0.2), ("elena_cerro_consulta", 3, 0.1), ("dio_gasolina_elena", 3, 0.3),
        ("pilar_salio", 2, 0.15), ("matias_salio", 2, 0.15), ("matias_subio", 2, 0.2), ("entro_casa_abuelo", 4, 0.5),
        ("torre_se_paro", 2, 0.4), ("hubo_incidente", 3, 0.3), ("sabe_crio", 3, 0.3), ("tienda_decidida", 3, 0.3), ("cartilla_artillero", 4, 0.3),
    };

    /// <summary>Cinco fotos de una partida inventada: la niebla sube, los vecinos enferman o se van, caen banderas del guion.</summary>
    static List<FotoPartida> PartidaDeMentira(DatosDegradacion datos, int semilla, Random rng)
    {
        var fotos = new List<FotoPartida>();
        int niebla = 1, pueblo = rng.Next(-2, 3);
        var estado = Vecinos.ToDictionary(v => v, v => (v == "elena" || v == "fred") ? "sano" : (rng.NextDouble() < 0.45 ? "sano" : rng.NextDouble() < 0.64 ? "expuesto" : "infectado"));
        var etapa = Vecinos.ToDictionary(v => v, v => estado[v] == "infectado" ? 1 + rng.Next(2) : 0);
        var ido = new HashSet<string>(); var dentro = new HashSet<string>(); var fuera = new HashSet<string>();
        var banderas = new HashSet<string>();
        var tiradas = DelGuion.ToDictionary(b => b.bandera, b => rng.NextDouble() < b.prob);
        for (int d = 1; d <= 5; d++)
        {
            if (d > 1)
            {
                if (rng.NextDouble() < 0.45) niebla = Math.Min(5, niebla + 1);
                pueblo = Math.Max(-8, Math.Min(8, pueblo + rng.Next(-2, 3)));
                foreach (string v in Vecinos)
                {
                    if (ido.Contains(v)) continue;
                    if (dentro.Contains(v)) { if (rng.NextDouble() < 0.15) dentro.Remove(v); }
                    else if (rng.NextDouble() < 0.25) dentro.Add(v);
                    else if (rng.NextDouble() < 0.3) { fuera.Add(v); banderas.Add(v + "_fuera"); }
                    if (estado[v] == "sano" && rng.NextDouble() < 0.08 * niebla) estado[v] = "expuesto";
                    else if (estado[v] == "expuesto" && rng.NextDouble() < 0.25) { estado[v] = "infectado"; etapa[v] = 1; }
                    else if (estado[v] == "infectado")
                    {
                        etapa[v] = Math.Min(4, Math.Max(1, etapa[v]) + (rng.NextDouble() < 0.7 ? 1 : 0));
                        if (etapa[v] >= 3 && !dentro.Contains(v)) banderas.Add("quieto_en_niebla_" + v);
                        if (etapa[v] >= 4 && !dentro.Contains(v)) { ido.Add(v); banderas.Add("se_fue_" + v); }
                    }
                }
            }
            foreach (var b in DelGuion) if (d >= b.dia && tiradas[b.bandera]) banderas.Add(b.bandera);
            // No todo cabe a la vez: lo que el guion hace excluyente.
            if (banderas.Contains("perro_suelto")) { banderas.Remove("perro_agua"); banderas.Remove("perro_dejado"); }
            if (banderas.Contains("perro_agua")) banderas.Remove("perro_dejado");
            if (banderas.Contains("eusebio_delatado")) banderas.Add("maruja_abrio");
            var f = new FotoPartida { semilla = semilla, dia = d, fase = "dia", niebla = niebla };
            f.PonerMedida("pueblo", pueblo);
            f.banderas = banderas.OrderBy(x => x, StringComparer.Ordinal).ToList();
            foreach (string v in Vecinos)
                f.vecinos.Add(new FotoVecino { id = v, estado = estado[v], etapa = estado[v] == "infectado" ? (ido.Contains(v) ? 4 : Math.Max(1, Math.Min(3, etapa[v]))) : 0, ido = ido.Contains(v), dentro = dentro.Contains(v) && !ido.Contains(v) });
            f.PonerRasgos(datos, null);
            fotos.Add(f);
        }
        return fotos;
    }

    /// <summary>Una partida del motor real con decisiones al azar; una foto la primera vez que se entra en la fase «dia» de cada día.</summary>
    static List<FotoPartida> PartidaReal(CatalogoPartida cat, DatosDegradacion datos, int semilla)
    {
        var azar = new Random(semilla * 31 + 1);
        var estado = EstadoPartida.Nueva(cat.Reglas, cat.vecinos, semilla);
        var motor = new MotorPartida(cat, estado);
        var fotos = new List<FotoPartida>();
        IEstadoPartida contrato = estado;
        motor.FaseEmpezada += (dia, fase) =>
        {
            if (fase != "dia" || fotos.Exists(f => f.dia == dia)) return;
            // Lo que el guion habría puesto ya a estas alturas (los diálogos de Valdara aún no pasan por el motor).
            foreach (var b in DelGuion) if (dia >= b.dia && azar.NextDouble() < b.prob * 0.5) contrato.Aplicar("bandera:" + b.bandera);
            var foto = FotoPartida.Desde(estado);
            foto.PonerRasgos(datos, null);
            fotos.Add(foto);
        };
        motor.Empezar();
        for (int i = 0; i < 4000 && !motor.Terminada; i++)
        {
            if (motor.CartaActual != null)
            {
                var c = motor.CartaActual;
                var libres = Enumerable.Range(0, c.opciones.Count).Where(k => motor.Baraja.OpcionDisponible(c.opciones[k])).ToList();
                if (libres.Count == 0 || !motor.ElegirOpcion(libres[azar.Next(libres.Count)])) motor.SaltarFase();
            }
            else if (motor.VisitanteActual != null)
            {
                double t = azar.NextDouble();
                string r = t < 0.45 ? motor.Abrir() : (t < 0.7 ? motor.DarManta() : motor.NoAbrir());
                if (r == null) r = motor.NoAbrir();
                if (r == null) motor.SaltarFase();
            }
            else motor.Continuar();
        }
        return fotos;
    }

    // ------------------------------------------------------------------ Carga

    static string BuscarRaiz()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets", "Resources", "Valdara"))) d = d.Parent;
        if (d == null) throw new Exception("No encuentro Assets/Resources/Valdara.");
        return d.FullName;
    }

    static CatalogoPartida CargarMotor(string raiz)
    {
        var cat = new CatalogoPartida();
        foreach (var f in Directory.GetFiles(Path.Combine(raiz, "Assets", "Resources", "Cartas"), "*.json").OrderBy(x => x, StringComparer.Ordinal))
        {
            string nombre = Path.GetFileNameWithoutExtension(f);
            try
            {
                if (nombre == "_motor") cat.PonerMotor(JsonSerializer.Deserialize<DatosMotor>(File.ReadAllText(f), Opciones), nombre);
                // Hilo eventos: el libro de memoria (rasgos de semilla, piezas, hechos); sin él, toda condición «rasgo:» da error.
                else if (nombre == "_memoria") cat.PonerMemoria(JsonSerializer.Deserialize<DatosMemoria>(File.ReadAllText(f), Opciones), nombre);
                else if (!nombre.StartsWith("_")) cat.AgregarCarta(JsonSerializer.Deserialize<CartaDatos>(File.ReadAllText(f), Opciones), "Cartas/" + nombre);
            }
            catch (Exception ex) { cat.erroresCarga.Add(nombre + ": " + ex.Message); }
        }
        foreach (var f in Directory.GetFiles(Path.Combine(raiz, "Assets", "Resources", "Vecinos"), "*.json").OrderBy(x => x, StringComparer.Ordinal))
        {
            try { cat.AgregarVecino(JsonSerializer.Deserialize<VecinoDatos>(File.ReadAllText(f), Opciones), "Vecinos/" + Path.GetFileName(f)); }
            catch (Exception ex) { cat.erroresCarga.Add(f + ": " + ex.Message); }
        }
        cat.Ordenar();
        return cat;
    }
}
