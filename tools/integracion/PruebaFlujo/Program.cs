// Hilo integración: prueba del bucle de días fuera de Unity.
// Juega N partidas por cada rama de la conversación de Fred (y sin conversación): aplica los efectos de la rama como lo
// haría DialogoReproductor (por el contrato), pasa el puente, y recorre el FlujoDias hasta el final de la demo tomando
// decisiones al azar (cartas, prisa agotada, mirilla, comprobar, abrir / manta / no abrir, puerta sin atender).
// Comprueba: orden de días y fases, que fred_porche no sale repetida, que la cadena de Fred sigue, sin avisos del motor,
// sin excepciones, y que la misma semilla con las mismas decisiones da la misma partida.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using TheFog.Integracion;
using TheFog.Partida;

static class Programa
{
    static readonly JsonSerializerOptions Opciones = new JsonSerializerOptions { IncludeFields = true };
    static readonly List<string> avisos = new List<string>();
    static readonly List<string> fallos = new List<string>();

    // Efectos de cada final de Resources/Dialogos/fred_porche.json (lo que ya habría aplicado la conversación).
    static readonly Dictionary<string, string[]> EfectosConversacion = new Dictionary<string, string[]>
    {
        { "abrir", new[] { "medida:fred+2", "medida:pueblo+1", "medida:exposicion+1", "bandera:fred_dentro", "bandera:fred_dijo_nombre" } },
        { "manta", new[] { "medida:fred+1", "recurso:mantas-1", "bandera:fred_manta" } },
        { "rechazado", new[] { "medida:fred-2", "medida:pueblo-1", "bandera:fred_rechazado" } },
        { "silencio", new[] { "medida:fred-3", "medida:pueblo-1", "bandera:fred_rechazado", "bandera:fred_silencio", "bandera:fred_encargo" } },
        { "", new string[0] },
    };

    static int Main(string[] args)
    {
        int n = args.Length > 0 ? int.Parse(args[0]) : 300;
        string raiz = BuscarRaiz();
        EstadoPartida.Aviso = t => avisos.Add(t);
        var cat = Cargar(raiz);
        var datos = JsonSerializer.Deserialize<DatosIntegracion>(File.ReadAllText(Path.Combine(raiz, "Assets", "Resources", "Integracion", "integracion.json")), Opciones);
        var errores = cat.Validar();
        errores.AddRange(datos.Validar(cat));
        foreach (var e in errores) Console.WriteLine("DATOS: " + e);
        Console.WriteLine(cat.cartas.Count + " cartas, " + cat.vecinos.Count + " vecinos, demo hasta el día " + datos.diaFinDemo);

        var escenarios = new[]
        {
            (puente: "fred_porche", ramas: new[] { "abrir", "manta", "rechazado", "silencio", "" }),
            (puente: "fred_porche_escena", ramas: new[] { "abrir", "manta", "rechazado", "" })
        };
        var cuenta = new Dictionary<string, int>();
        int partidas = 0, cartas = 0, visitantes = 0;
        foreach (var escenario in escenarios)
        foreach (string rama in escenario.ramas)
            for (int s = 1; s <= n; s++)
            {
                partidas++;
                string a = null, b = null;
                try
                {
                    a = Jugar(cat, datos, escenario.puente, rama, s * 7919 + rama.Length, cuenta, ref cartas, ref visitantes);
                    b = Jugar(cat, datos, escenario.puente, rama, s * 7919 + rama.Length, null, ref cartas, ref visitantes);
                }
                catch (Exception ex) { fallos.Add("rama «" + rama + "», semilla " + s + ": EXCEPCIÓN " + ex); }
                if (a != b) fallos.Add("rama «" + rama + "», semilla " + s + ": la misma partida no sale igual dos veces");
            }

        Console.WriteLine(partidas + " partidas; media de " + (cartas / (double)partidas / 2).ToString("0.0") + " cartas y "
                          + (visitantes / (double)partidas / 2).ToString("0.0") + " visitantes por partida");
        foreach (var kv in cuenta.OrderBy(k => k.Key, StringComparer.Ordinal))
            Console.WriteLine("  " + kv.Key + ": " + kv.Value);
        foreach (var x in avisos.Distinct().Take(20)) Console.WriteLine("AVISO: " + x);
        foreach (var x in fallos.Take(30)) Console.WriteLine("FALLO: " + x);
        bool ok = errores.Count == 0 && avisos.Count == 0 && fallos.Count == 0;
        Console.WriteLine(ok ? "PRUEBA SUPERADA" : "PRUEBA CON FALLOS (" + fallos.Count + " fallos, " + avisos.Count + " avisos, " + errores.Count + " errores de datos)");
        return ok ? 0 : 1;
    }

    static void Suma(Dictionary<string, int> c, string k) { if (c == null) return; c.TryGetValue(k, out int v); c[k] = v + 1; }

    static string Jugar(CatalogoPartida cat, DatosIntegracion datos, string puente, string rama, int semilla, Dictionary<string, int> cuenta, ref int cartas, ref int visitantes)
    {
        var azar = new Random(semilla);
        var estado = EstadoPartida.Nueva(cat.Reglas, cat.vecinos, semilla);
        var motor = new MotorPartida(cat, estado);
        string donde = "rama «" + rama + "», semilla " + semilla;

        // 1. La conversación: sus efectos van por el contrato, como en DialogoReproductor.
        IEstadoPartida contrato = estado;
        if (puente == "fred_porche")
            foreach (string e in EfectosConversacion[rama]) contrato.Aplicar(e);
        // 2. El puente.
        foreach (string a in PuenteDialogos.Aplicar(datos.Puente(puente), rama, estado, cat)) fallos.Add(donde + ": puente: " + a);
        if (rama == "abrir" && !estado.Vecino("fred").Dentro) fallos.Add(donde + ": tras abrir, Fred no está dentro");
        string bandera = rama == "abrir" ? "fred_dentro" : rama == "manta" ? "fred_manta"
                       : rama == "rechazado" ? "fred_rechazado" : "fred_espero";
        if (!estado.Cumple("bandera:" + bandera)) fallos.Add(donde + ": el puente " + puente + " no aplica " + bandera);
        if (!estado.CartaVista("fred_porche")) fallos.Add(donde + ": fred_porche no queda vista");
        if (!estado.pendientes.Exists(p => p.id == "fred_julian_1")) fallos.Add(donde + ": no se abre la cadena de Julián");

        // 3. Los días.
        var flujo = new FlujoDias(motor, datos.diaFinDemo);
        flujo.Empezar();
        var fases = new List<string>();
        bool julian = false;
        for (int i = 0; i < 2000; i++)
        {
            var p = flujo.Siguiente();
            if (p.tipo == TipoPaso.FinDemo || p.tipo == TipoPaso.FinPartida) break;
            switch (p.tipo)
            {
                case TipoPaso.Fase:
                    fases.Add(p.dia + ":" + p.fase);
                    break;
                case TipoPaso.Madrugada:
                    if (fases.Count == 0 || fases[fases.Count - 1] != p.dia + ":madrugada") fallos.Add(donde + ": madrugada fuera de su fase");
                    if (p.lineas == null || p.lineas.Count == 0) fallos.Add(donde + ": madrugada sin informe");
                    break;
                case TipoPaso.Carta:
                {
                    cartas++;
                    Suma(cuenta, "carta " + p.carta.id);
                    if (p.carta.id == "fred_porche") fallos.Add(donde + ": sale fred_porche tras la conversación");
                    if (p.carta.id == "fred_julian_1") julian = true;
                    if (string.IsNullOrEmpty(p.texto)) fallos.Add(donde + ": carta sin texto " + p.carta.id);
                    string r;
                    if (p.carta.presionSegundos > 0 && azar.NextDouble() < 0.2) r = flujo.AgotarTiempo();
                    else
                    {
                        var libres = Enumerable.Range(0, p.carta.opciones.Count).Where(flujo.OpcionDisponible).ToList();
                        if (libres.Count == 0) { fallos.Add(donde + ": carta sin opciones disponibles " + p.carta.id); r = flujo.AgotarTiempo(); }
                        else r = flujo.Elegir(libres[azar.Next(libres.Count)]);
                    }
                    if (r == null) fallos.Add(donde + ": no se pudo resolver la carta " + p.carta.id);
                    break;
                }
                case TipoPaso.Visitante:
                {
                    visitantes++;
                    var v = p.visitante;
                    if (p.fase != "noche") fallos.Add(donde + ": visitante fuera de la noche");
                    double t = azar.NextDouble();
                    string r;
                    if (t < 0.1) { r = flujo.NoAbrir(); Suma(cuenta, "puerta sin atender"); }
                    else
                    {
                        bool mira = azar.NextDouble() < 0.7;
                        if (mira)
                            for (int s = 0; s < v.senales.Count; s++)
                                if (flujo.PuedeComprobar(s) && azar.NextDouble() < 0.4 && flujo.Comprobar(s) == null) fallos.Add(donde + ": comprobar falla");
                        double d = azar.NextDouble();
                        if (d < 0.45 && flujo.PuedeAbrir()) { r = flujo.Abrir(); Suma(cuenta, "puerta abrir"); }
                        else if (d < 0.7 && flujo.PuedeDarManta()) { r = flujo.DarManta(); Suma(cuenta, "puerta manta"); }
                        else { r = flujo.NoAbrir(); Suma(cuenta, "puerta no abrir"); }
                    }
                    if (r == null) fallos.Add(donde + ": no se pudo resolver la puerta");
                    break;
                }
            }
            flujo.TomarDiarioNuevo();
        }
        if (!flujo.FinDemo && !flujo.Terminada) fallos.Add(donde + ": no llega al final de la demo");
        var esperadas = new List<string>();
        for (int d = 1; d <= Math.Min(datos.diaFinDemo, cat.Reglas.dias); d++) foreach (string f in Gramatica.Fases) esperadas.Add(d + ":" + f);
        if (!fases.SequenceEqual(esperadas)) fallos.Add(donde + ": fases fuera de orden: " + string.Join(" ", fases));
        if (rama != "" && !julian) Suma(cuenta, "sin fred_julian_1 (rama " + rama + ")");
        flujo.Soltar();
        return motor.Resumen();
    }

    static string BuscarRaiz()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets", "Resources", "Cartas"))) d = d.Parent;
        if (d == null) throw new Exception("No encuentro Assets/Resources/Cartas.");
        return d.FullName;
    }

    static CatalogoPartida Cargar(string raiz)
    {
        var cat = new CatalogoPartida();
        string cartas = Path.Combine(raiz, "Assets", "Resources", "Cartas");
        foreach (var f in Directory.GetFiles(cartas, "*.json").OrderBy(x => x, StringComparer.Ordinal))
        {
            string nombre = Path.GetFileNameWithoutExtension(f);
            if (nombre == "_motor") cat.PonerMotor(JsonSerializer.Deserialize<DatosMotor>(File.ReadAllText(f), Opciones), nombre);
            // Como el juego (CargadorPartida): los rasgos de semilla, piezas y derivadas están en _memoria.json.
            else if (nombre == "_memoria") cat.PonerMemoria(JsonSerializer.Deserialize<DatosMemoria>(File.ReadAllText(f), Opciones), nombre);
            else if (!nombre.StartsWith("_")) cat.AgregarCarta(JsonSerializer.Deserialize<CartaDatos>(File.ReadAllText(f), Opciones), nombre);
        }
        foreach (var f in Directory.GetFiles(Path.Combine(raiz, "Assets", "Resources", "Vecinos"), "*.json").OrderBy(x => x, StringComparer.Ordinal))
            cat.AgregarVecino(JsonSerializer.Deserialize<VecinoDatos>(File.ReadAllText(f), Opciones), f);
        cat.Ordenar();
        return cat;
    }
}
