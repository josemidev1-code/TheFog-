using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using TheFog.Partida;

// Simulador de partidas: carga cartas y vecinos de Assets/Resources y juega N partidas de 5 días con decisiones al azar.
// Informa: cartas que nunca salen, recursos que se agotan siempre o nunca, niebla final, tipos de decisión por partida,
// y comprueba que guardar y cargar (foto de fase + acciones) reproduce la partida exacta.
static class Programa
{
    class SerializadorSim : ISerializadorJson
    {
        public static readonly JsonSerializerOptions Opciones = new JsonSerializerOptions { IncludeFields = true, WriteIndented = true };
        public T Leer<T>(string json) where T : class { return JsonSerializer.Deserialize<T>(json, Opciones); }
        public string Escribir(object datos) { return JsonSerializer.Serialize(datos, datos.GetType(), Opciones); }
    }

    static readonly SerializadorSim json = new SerializadorSim();
    static readonly List<string> avisos = new List<string>();

    static int Main(string[] args)
    {
        int partidas = args.Length > 0 ? int.Parse(args[0]) : 1000;
        string raiz = args.Length > 1 ? args[1] : BuscarRaiz();
        EstadoPartida.Aviso = s => { lock (avisos) avisos.Add(s); };

        var cat = Cargar(raiz);
        var errores = cat.Validar();
        Console.WriteLine($"== Datos: {cat.cartas.Count} cartas, {cat.vecinos.Count} vecinos, {errores.Count} errores");
        foreach (var e in errores) Console.WriteLine("   ERROR " + e);
        if (errores.Count > 0) return 1;

        var st = new Estadisticas(cat);
        for (int s = 1; s <= partidas; s++) st.Sumar(Jugar(cat, s, -1, null));
        st.Informe(partidas);

        // Jugador que se aísla de forma sostenida: nunca abre, nunca da mantas, el resto al azar. El ánimo muy bajo debería salir aquí, no arriba.
        var aislado = new Estadisticas(cat);
        for (int s = 1; s <= partidas; s++) aislado.Sumar(Jugar(cat, s, -1, null, true));
        aislado.InformeAnimo(partidas, "Jugador que nunca abre ni da mantas");

        // Guardar y cargar: a mitad de partida, guardar, serializar a JSON, cargar en otro motor y seguir con las mismas decisiones.
        int fallos = 0, pruebas = Math.Min(200, partidas);
        for (int s = 1; s <= pruebas; s++)
        {
            var completa = Jugar(cat, s, -1, null);
            int corte = 5 + (s * 7) % Math.Max(6, completa.pasos - 5);
            var conCarga = Jugar(cat, s, corte, json);
            if (completa.resumenFinal != conCarga.resumenFinal) { fallos++; if (fallos <= 3) Console.WriteLine($"   DIFERENCIA semilla {s} corte {corte}:\n{completa.resumenFinal}\n---\n{conCarga.resumenFinal}"); }
        }
        Console.WriteLine($"\n== Guardar/cargar (JSON) a mitad de partida: {pruebas - fallos}/{pruebas} partidas idénticas");

        var unicos = avisos.Distinct().ToList();
        Console.WriteLine($"\n== Avisos de datos en juego: {unicos.Count}");
        foreach (var a in unicos.Take(20)) Console.WriteLine("   " + a);
        return fallos == 0 && unicos.Count == 0 ? 0 : 2;
    }

    static string BuscarRaiz()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets", "Resources", "Cartas"))) d = d.Parent;
        if (d == null) throw new Exception("No encuentro Assets/Resources/Cartas; pasa la raíz del proyecto como segundo argumento.");
        return d.FullName;
    }

    static CatalogoPartida Cargar(string raiz)
    {
        var cat = new CatalogoPartida();
        string cartas = Path.Combine(raiz, "Assets", "Resources", "Cartas");
        foreach (var f in Directory.GetFiles(cartas, "*.json", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal))
        {
            string nombre = Path.GetFileNameWithoutExtension(f);
            try
            {
                if (nombre == "_motor") cat.PonerMotor(json.Leer<DatosMotor>(File.ReadAllText(f)), nombre);
                else if (!nombre.StartsWith("_")) cat.AgregarCarta(json.Leer<CartaDatos>(File.ReadAllText(f)), "Cartas/" + nombre);
            }
            catch (Exception ex) { cat.erroresCarga.Add(nombre + ": " + ex.Message); }
        }
        foreach (var f in Directory.GetFiles(Path.Combine(raiz, "Assets", "Resources", "Vecinos"), "*.json").OrderBy(x => x, StringComparer.Ordinal))
        {
            try { cat.AgregarVecino(json.Leer<VecinoDatos>(File.ReadAllText(f)), "Vecinos/" + Path.GetFileName(f)); }
            catch (Exception ex) { cat.erroresCarga.Add(f + ": " + ex.Message); }
        }
        cat.Ordenar();
        return cat;
    }

    public class Resultado
    {
        public int pasos, nieblaFinal, visitantes, abiertos, comprobaciones, tiemposAgotados;
        public string resumenFinal;
        public HashSet<string> cartas = new HashSet<string>();
        public Dictionary<string, int> tipos = new Dictionary<string, int>();
        public HashSet<string> agotados = new HashSet<string>();
        public Dictionary<string, int> recursoFinal = new Dictionary<string, int>();
        public Dictionary<string, int> medidaFinal = new Dictionary<string, int>();
        public int vecinosIdos, infectadosFinal, alucinaciones;
        public bool incidente, torreParada, pierna;
        public int animoMinimo = 10;
    }

    /// <summary>Juega una partida con decisiones al azar. Cada decisión depende solo de (semilla, paso): así se puede repetir tras cargar.
    /// Si corte ≥ 0, en ese paso guarda, pasa el guardado por JSON y sigue en un motor nuevo.</summary>
    static Resultado Jugar(CatalogoPartida cat, int semilla, int corte, SerializadorSim ser, bool aislado = false)
    {
        var r = new Resultado();
        var motor = new MotorPartida(cat, EstadoPartida.Nueva(cat.Reglas, cat.vecinos, semilla));
        Conectar(motor, r);
        motor.Empezar();
        int paso = 0;
        while (!motor.Terminada && paso < 2000)
        {
            if (paso == corte && ser != null)
            {
                string texto = ser.Escribir(motor.Guardado());
                var g = ser.Leer<PartidaGuardada>(texto);
                var nuevo = new MotorPartida(cat, EstadoPartida.Nueva(cat.Reglas, cat.vecinos, 999));
                string error;
                if (!nuevo.Cargar(g, out error)) throw new Exception("No carga: " + error);
                motor = nuevo;
                Conectar(motor, r);
            }
            var azar = new Random(semilla * 1000003 + paso * 7919);
            paso++;
            foreach (string rec in Gramatica.Recursos) if (rec != "dosis" && motor.Estado.Recurso(rec) == 0) r.agotados.Add(rec);
            r.animoMinimo = Math.Min(r.animoMinimo, motor.Estado.Medida("animo"));

            if (motor.CartaActual != null)
            {
                var c = motor.CartaActual;
                if (c.presionSegundos > 0 && azar.NextDouble() < 0.15) { motor.AgotarTiempo(); r.tiemposAgotados++; continue; }
                var libres = Enumerable.Range(0, c.opciones.Count).Where(i => motor.Baraja.OpcionDisponible(c.opciones[i])).ToList();
                motor.ElegirOpcion(libres[azar.Next(libres.Count)]);
            }
            else if (motor.VisitanteActual != null)
            {
                var v = motor.VisitanteActual;
                if (azar.NextDouble() < 0.5)
                {
                    var posibles = Enumerable.Range(0, v.senales.Count).Where(i => motor.Puerta.PuedeComprobar(v, i)).ToList();
                    if (posibles.Count > 0) { motor.Comprobar(posibles[azar.Next(posibles.Count)]); r.comprobaciones++; continue; }
                }
                double t = azar.NextDouble();
                if (aislado) motor.NoAbrir();
                else if (t < 0.45 && motor.Puerta.PuedeAbrir(v)) { motor.Abrir(); r.abiertos++; }
                else if (t < 0.70 && motor.Puerta.PuedeDarManta(v)) motor.DarManta();
                else motor.NoAbrir();
            }
            else motor.Continuar();
        }
        var e = motor.Estado;
        r.animoMinimo = Math.Min(r.animoMinimo, e.Medida("animo"));
        r.pasos = paso;
        r.nieblaFinal = e.niebla;
        foreach (string rec in Gramatica.Recursos) r.recursoFinal[rec] = e.Recurso(rec);
        foreach (string m in Gramatica.Medidas) r.medidaFinal[m] = e.Medida(m);
        r.vecinosIdos = e.vecinos.Count(v => v.ido);
        r.infectadosFinal = e.vecinos.Count(v => v.estado == "infectado");
        r.incidente = e.Bandera("hubo_incidente");
        r.torreParada = e.Bandera("torre_se_paro");
        r.pierna = e.Bandera("daniel_pierna");
        r.resumenFinal = motor.Resumen() + "\nVistas: " + string.Join(",", e.cartasVistas) + "\nAzar: " + e.Azar.Tiradas;
        return r;
    }

    static void Conectar(MotorPartida motor, Resultado r)
    {
        motor.CartaMostrada += c => { r.cartas.Add(c.id); if (c.alucinacion) r.alucinaciones++; };
        motor.CartaResuelta += (c, o, t) => { r.tipos[c.tipoDecision] = (r.tipos.TryGetValue(c.tipoDecision, out int n) ? n : 0) + 1; };
        motor.VisitanteEnPuerta += v => r.visitantes++;
    }

    class Estadisticas
    {
        public void InformeAnimo(int n, string quien)
        {
            int muyBajo = cat.Reglas.animoMuyBajo;
            Console.WriteLine($"\n-- Ánimo final ({quien}):");
            for (int i = 0; i <= 10; i++)
            {
                int k = todos.Count(r => r.medidaFinal["animo"] == i);
                if (k > 0) Console.WriteLine($"   {i,2}: {Pct(k, n),8}  {new string('#', (int)(50.0 * k / n))}");
            }
            Console.WriteLine($"   Media final {todos.Average(r => r.medidaFinal["animo"]):0.0} · llega a ánimo muy bajo (≤ {muyBajo}) alguna vez: {Pct(todos.Count(r => r.animoMinimo <= muyBajo), n)}");
        }

        readonly CatalogoPartida cat;
        readonly List<Resultado> todos = new List<Resultado>();
        public Estadisticas(CatalogoPartida cat) { this.cat = cat; }
        public void Sumar(Resultado r) { todos.Add(r); }

        static string Pct(int n, int total) { return (100.0 * n / total).ToString("0.0") + " %"; }

        public void Informe(int n)
        {
            Console.WriteLine($"\n== {n} partidas de {cat.Reglas.dias} días, decisiones al azar");
            Console.WriteLine("\n-- Cartas (partidas en que sale):");
            foreach (var c in cat.cartas.OrderBy(c => todos.Count(r => r.cartas.Contains(c.id))))
            {
                int k = todos.Count(r => r.cartas.Contains(c.id));
                Console.WriteLine($"   {Pct(k, n),8}  {c.id,-22} [{c.tipo}/{c.tipoDecision}]{(k == 0 ? "  <- NUNCA SALE" : "")}");
            }
            Console.WriteLine($"   Media de cartas por partida: {todos.Average(r => r.cartas.Count):0.0}");

            Console.WriteLine("\n-- Recursos (partidas en que llega a 0 alguna vez · media final · mín–máx final):");
            foreach (string rec in Gramatica.Recursos)
            {
                int k = todos.Count(r => r.agotados.Contains(rec));
                var f = todos.Select(r => r.recursoFinal[rec]).ToList();
                string marca = rec == "dosis" ? "" : (k == n ? "  <- SE AGOTA SIEMPRE" : (k == 0 ? "  <- NO SE AGOTA NUNCA" : ""));
                Console.WriteLine($"   {rec,-9} {(rec == "dosis" ? "   -    " : Pct(k, n)),8} · {f.Average():0.0} · {f.Min()}–{f.Max()}{marca}");
            }
            Console.WriteLine("\n-- Niebla final:");
            for (int i = 0; i <= EstadoPartida.NieblaMax; i++)
            {
                int k = todos.Count(r => r.nieblaFinal == i);
                Console.WriteLine($"   {i}: {Pct(k, n),8}  {new string('#', (int)(50.0 * k / n))}");
            }
            Console.WriteLine($"   Torre parada alguna noche: {Pct(todos.Count(r => r.torreParada), n)}");

            Console.WriteLine("\n-- Tipos de decisión (partidas con al menos una):");
            foreach (string t in CatalogoPartida.TiposDecision)
                Console.WriteLine($"   {t,-11} {Pct(todos.Count(r => r.tipos.ContainsKey(t)), n),8}   media {todos.Average(r => r.tipos.TryGetValue(t, out int x) ? x : 0):0.0} por partida");
            int ambos = todos.Count(r => r.tipos.ContainsKey("dilema") && r.tipos.ContainsKey("silenciosa"));
            int seis = todos.Count(r => CatalogoPartida.TiposDecision.All(t => r.tipos.ContainsKey(t)));
            Console.WriteLine($"   MÉTRICA: al menos un dilema y una silenciosa: {Pct(ambos, n)}");
            Console.WriteLine($"   Los seis tipos en la misma partida: {Pct(seis, n)}");
            Console.WriteLine($"   Partidas con alguna alucinación: {Pct(todos.Count(r => r.alucinaciones > 0), n)}");

            Console.WriteLine("\n-- Puerta y vecinos:");
            Console.WriteLine($"   Visitantes por partida: {todos.Average(r => r.visitantes):0.0} · abiertos {todos.Average(r => r.abiertos):0.0} · comprobaciones {todos.Average(r => r.comprobaciones):0.0}");
            Console.WriteLine($"   Vecinos idos al final: {todos.Average(r => r.vecinosIdos):0.00} · infectados al final: {todos.Average(r => r.infectadosFinal):0.00}");
            Console.WriteLine($"   Incidente dentro del refugio: {Pct(todos.Count(r => r.incidente), n)} · Daniel con la pierna: {Pct(todos.Count(r => r.pierna), n)}");
            Console.WriteLine($"   Presión de tiempo agotada (15 % de las veces que hay prisa): {todos.Average(r => r.tiemposAgotados):0.00} por partida");

            InformeAnimo(n, "Jugador al azar");

            Console.WriteLine("\n-- Medidas finales (media · mín–máx):");
            foreach (string m in Gramatica.Medidas)
            {
                var f = todos.Select(r => r.medidaFinal[m]).ToList();
                Console.WriteLine($"   {m,-17} {f.Average(),5:0.0} · {f.Min()}–{f.Max()}");
            }
        }
    }
}
