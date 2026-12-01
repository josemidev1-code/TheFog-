// Hilo infectados: prueba SIN Unity de las cartas de la noche con el enganche del sistema de infectados.
//   Uso: dotnet run -c Release --project PruebaCartas -- <raíz del motor> <raíz de este repositorio> [partidas]
//   (comprobar.sh lo hace solo: la raíz del motor es una copia de la rama claude/caminos).
// Comprueba:
//   · que el validador del motor no encuentra errores (en las cartas noche_* y en el resto);
//   · N partidas de 5 días con decisiones al azar y el enganche conectado: sin avisos del motor ni excepciones; cada
//     carta noche_* sale alguna vez; las reglas de cada una se cumplen (bombilla, perro, etapas, alcanzado);
//   · que la misma semilla con las mismas decisiones da la misma partida;
//   · que guardar a media partida y cargar (el motor repite las acciones) deja el mismo estado, enganche incluido.
// Lo que en el juego pone el hilo cabaña (generador_justo) o valdara (perro_suelto) se simula aquí con una semilla.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using TheFog.Infectados;
using TheFog.Partida;

static class Programa
{
    static readonly JsonSerializerOptions Opciones = new JsonSerializerOptions { IncludeFields = true };
    static readonly List<string> fallos = new List<string>();
    static readonly List<string> avisos = new List<string>();
    static readonly string[] Mias = { "noche_mirilla", "noche_mirilla_golpe", "noche_luz_baja", "noche_generador", "noche_tejado",
                                      "noche_perro", "noche_cama_vacia", "noche_ventana", "noche_ventana_despues" };

    static int Main(string[] args)
    {
        string raizMotor = args.Length > 0 ? args[0] : BuscarRaiz();
        string raizRepo = args.Length > 1 ? args[1] : BuscarRaiz();
        int n = args.Length > 2 ? int.Parse(args[2]) : 600;
        EstadoPartida.Aviso = t => avisos.Add(t);
        var reglas = LeerReglas(raizRepo);
        var cat = Cargar(raizMotor, raizRepo);

        var errores = cat.Validar();
        foreach (var e in errores) Console.WriteLine("DATOS: " + e);
        bool gramaticaCaminos = Type.GetType("TheFog.Partida.DatosMemoria") != null;
        Console.WriteLine(cat.cartas.Count + " cartas (" + Mias.Count(id => cat.Carta(id) != null) + " de la noche), "
                          + cat.vecinos.Count + " vecinos; motor " + (gramaticaCaminos ? "con" : "SIN") + " la gramática de caminos");
        if (!gramaticaCaminos) Console.WriteLine("AVISO: las cartas noche_* necesitan la gramática de caminos; con este motor no se pueden probar.");
        foreach (string id in Mias) if (cat.Carta(id) == null) fallos.Add("falta la carta " + id);

        var salidas = new Dictionary<string, int>();
        var opciones = new Dictionary<string, int>();
        int alcanzados = 0, cruces = 0, partidas = 0, cargas = 0;
        for (int s = 1; s <= n; s++)
        {
            partidas++;
            string a = null, b = null;
            try
            {
                a = Jugar(cat, reglas, s, salidas, opciones, ref alcanzados, ref cruces, true, ref cargas);
                int x = 0, y = 0, z = 0;
                b = Jugar(cat, reglas, s, null, null, ref x, ref y, false, ref z);
            }
            catch (Exception ex) { fallos.Add("semilla " + s + ": EXCEPCIÓN " + ex); }
            if (a != b) fallos.Add("semilla " + s + ": la misma partida no sale igual dos veces");
        }

        Console.WriteLine(partidas + " partidas, " + cargas + " cargas a media partida, " + cruces + " cruces con cazadores, " + alcanzados + " veces alcanzado");
        foreach (string id in Mias)
        {
            int v; salidas.TryGetValue(id, out v);
            Console.WriteLine("  " + id + ": " + v + " veces");
            if (v == 0 && gramaticaCaminos) fallos.Add("la carta " + id + " no sale nunca en " + n + " partidas");
        }
        foreach (var kv in opciones.OrderBy(k => k.Key, StringComparer.Ordinal)) Console.WriteLine("    " + kv.Key + ": " + kv.Value);
        foreach (var x in avisos.Distinct().Take(20)) Console.WriteLine("AVISO DEL MOTOR: " + x);
        foreach (var x in fallos.Distinct().Take(40)) Console.WriteLine("FALLO: " + x);
        bool ok = errores.Count == 0 && avisos.Count == 0 && fallos.Count == 0 && gramaticaCaminos;
        Console.WriteLine(ok ? "PRUEBA SUPERADA" : "PRUEBA CON FALLOS (" + fallos.Count + " fallos, " + avisos.Count + " avisos, " + errores.Count + " errores de datos)");
        return ok ? 0 : 1;
    }

    static void Suma(Dictionary<string, int> c, string k) { if (c == null) return; int v; c.TryGetValue(k, out v); c[k] = v + 1; }

    /// <summary>Lo que el juego pone fuera del motor, decidido con la semilla (igual en la partida y al cargar).</summary>
    static void Simular(EstadoPartida e, int semilla, string fase)
    {
        if (fase == "tarde" && new Random(CruceInfectados.Mezcla(semilla, e.dia, "generador_justo", 0)).NextDouble() < 0.45)
            { if (!e.Bandera("generador_justo")) e.Aplicar("bandera:generador_justo"); }
        else if (fase == "tarde" && e.Bandera("generador_justo")) e.Aplicar("bandera:!generador_justo");
        if (fase == "dia" && e.dia == 1 && new Random(CruceInfectados.Mezcla(semilla, 1, "perro_suelto", 0)).NextDouble() < 0.35)
            e.Aplicar("bandera:perro_suelto");
    }

    static string Jugar(CatalogoPartida cat, ReglasInfectados reglas, int s, Dictionary<string, int> salidas, Dictionary<string, int> opciones,
                        ref int alcanzados, ref int cruces, bool probarCarga, ref int cargas)
    {
        int semilla = s * 7919 + 13;
        var motor = new MotorPartida(cat, EstadoPartida.Nueva(cat.Reglas, cat.vecinos, semilla));
        var enganche = new EngancheMotorInfectados(reglas);
        enganche.Conectar(motor);
        var traza = new List<string>();
        int alc = 0, cru = 0;
        enganche.Alcanzado += (id, ctx) => { alc++; traza.Add("ALCANZADO " + id + " " + ctx); };
        enganche.CruceDecidido += p => { if (p.HayCruce) cru++; };
        motor.FaseEmpezada += (d, f) => { Simular(motor.Estado, semilla, f); traza.Add("F" + d + f); };
        CartaDatos cartaVista = null;
        motor.CartaMostrada += c =>
        {
            cartaVista = c;
            traza.Add("C" + c.id);
            Suma(salidas, c.id);
            ComprobarAlSalir(motor.Estado, c, reglas);
        };
        motor.CartaResuelta += (c, o, r) => { traza.Add("o:" + o.texto); if (Array.IndexOf(Mias, c.id) >= 0) Suma(opciones, c.id + " · " + o.texto); };

        var azar = new Random(s);
        int cargarEn = 20 + azar.Next(160);   // se tira siempre: que la partida no dependa de si se prueba la carga
        if (!probarCarga) cargarEn = -1;
        int pasos = 0;
        motor.Empezar();
        while (!motor.Terminada && pasos < 6000)
        {
            pasos++;
            if (pasos == cargarEn) { ProbarCarga(cat, reglas, motor, semilla); cargas++; }
            if (motor.CartaActual != null)
            {
                var c = motor.CartaActual;
                int k = c.opciones.Count;
                bool hecho = c.presionSegundos > 0 && azar.NextDouble() < 0.15 && motor.AgotarTiempo();
                if (!hecho) hecho = motor.ElegirOpcion(azar.Next(k));
                for (int i = 0; i < k && !hecho; i++) hecho = motor.ElegirOpcion(i);
                if (!hecho && !motor.AgotarTiempo()) { fallos.Add("semilla " + s + ": la carta " + c.id + " se queda sin salida"); break; }
            }
            else if (motor.VisitanteActual != null)
            {
                int q = azar.Next(3);
                if (q == 0 && motor.Abrir() != null) continue;
                if (q == 1 && motor.DarManta() != null) continue;
                motor.NoAbrir();
            }
            else motor.Continuar();
        }
        if (!motor.Terminada) fallos.Add("semilla " + s + ": la partida no termina");
        alcanzados += alc; cruces += cru;
        enganche.Desconectar();
        return string.Join("|", traza) + "\n" + motor.Resumen();
    }

    /// <summary>Reglas que se pueden mirar en el momento en que sale cada carta.</summary>
    static void ComprobarAlSalir(EstadoPartida e, CartaDatos c, ReglasInfectados r)
    {
        bool bombilla = e.Bandera("luz_porche") && !e.Bandera("torre_sin_corriente");
        switch (c.id)
        {
            case "noche_mirilla":
                if (bombilla) fallos.Add("noche_mirilla con la bombilla encendida");
                if (!e.Bandera(EngancheMotorInfectados.LuzBajaTranca))
                {
                    if (e.niebla < 2) fallos.Add("noche_mirilla con niebla " + e.niebla);
                    if (!r.permitirSinNombre && !CandidatosMotor.Fuera(e).Any(x => x.etapa >= r.etapaCazadorPorche)) fallos.Add("noche_mirilla sin ningún infectado fuera que cace");
                }
                break;
            case "noche_luz_baja":
                if (!e.Bandera(EngancheMotorInfectados.PuertaFuera)) fallos.Add("noche_luz_baja sin nadie en la puerta");
                break;
            case "noche_perro":
                bool infectadoHoy = e.vecinos.Any(v => v.estado == "infectado" && !v.Dentro && !v.ido && v.ultimaVisita == e.dia);
                bool infectadoDentro = e.vecinos.Any(v => v.estado == "infectado" && v.Dentro && v.id != "tomas");
                if (!infectadoHoy && !infectadoDentro) fallos.Add("noche_perro sin ningún infectado ni en la puerta ni dentro");
                break;
            case "noche_ventana":
            case "noche_ventana_despues":
                if (!e.vecinos.Any(v => v.Dentro && v.estado == "infectado")) fallos.Add(c.id + " sin infectados dentro");
                break;
            case "noche_cama_vacia":
                if (!e.vecinos.Any(v => v.Dentro && v.estado != "sano")) fallos.Add("noche_cama_vacia sin expuestos ni infectados dentro");
                break;
        }
    }

    /// <summary>Guarda en este punto, carga en un motor nuevo (con su enganche) y compara el estado.</summary>
    static void ProbarCarga(CatalogoPartida cat, ReglasInfectados reglas, MotorPartida motor, int semilla)
    {
        var g = motor.Guardado();
        string antes = motor.Resumen();
        var otro = new MotorPartida(cat, EstadoPartida.Nueva(cat.Reglas, cat.vecinos, semilla));
        var enganche = new EngancheMotorInfectados(reglas);
        enganche.Conectar(otro);
        otro.FaseEmpezada += (d, f) => Simular(otro.Estado, semilla, f);
        string error;
        if (!otro.Cargar(g, out error)) { fallos.Add("no se pudo cargar: " + error); return; }
        string despues = otro.Resumen();
        if (antes != despues) fallos.Add("guardar y cargar no deja el mismo estado (día " + motor.Estado.dia + ", " + motor.Estado.fase + ")\n  ANTES:   " + antes.Replace("\n", " ") + "\n  DESPUÉS: " + despues.Replace("\n", " "));
        enganche.Desconectar();
    }

    static ReglasInfectados LeerReglas(string raiz)
    {
        string f = Path.Combine(raiz, "Assets", "Resources", "Infectados", "infectados.json");
        var d = File.Exists(f) ? JsonSerializer.Deserialize<DatosInfectados>(File.ReadAllText(f), Opciones) : null;
        return d != null && d.reglas != null ? d.reglas : new ReglasInfectados();
    }

    static string BuscarRaiz()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets", "Resources", "Cartas"))) d = d.Parent;
        if (d == null) throw new Exception("No encuentro Assets/Resources/Cartas.");
        return d.FullName;
    }

    /// <summary>Cartas y vecinos del motor; las noche_* de este repositorio sustituyen a las del motor si las hubiera.</summary>
    static CatalogoPartida Cargar(string raizMotor, string raizRepo)
    {
        var cat = new CatalogoPartida();
        var archivos = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var f in Directory.GetFiles(Path.Combine(raizMotor, "Assets", "Resources", "Cartas"), "*.json")) archivos[Path.GetFileNameWithoutExtension(f)] = f;
        foreach (var f in Directory.GetFiles(Path.Combine(raizRepo, "Assets", "Resources", "Cartas"), "noche_*.json"))
        {
            string id = Path.GetFileNameWithoutExtension(f);
            if (Array.IndexOf(Mias, id) >= 0) archivos[id] = f;
        }
        foreach (var kv in archivos)
        {
            string nombre = kv.Key, texto = File.ReadAllText(kv.Value);
            if (nombre == "_motor") cat.PonerMotor(JsonSerializer.Deserialize<DatosMotor>(texto, Opciones), nombre);
            else if (nombre == "_memoria")
            {
                // Solo con el motor de caminos (DatosMemoria y PonerMemoria no existen en main).
                var tipo = Type.GetType("TheFog.Partida.DatosMemoria");
                var poner = typeof(CatalogoPartida).GetMethod("PonerMemoria");
                if (tipo != null && poner != null) poner.Invoke(cat, new object[] { JsonSerializer.Deserialize(texto, tipo, Opciones), nombre });
            }
            else if (!nombre.StartsWith("_")) cat.AgregarCarta(JsonSerializer.Deserialize<CartaDatos>(texto, Opciones), nombre);
        }
        foreach (var f in Directory.GetFiles(Path.Combine(raizMotor, "Assets", "Resources", "Vecinos"), "*.json").OrderBy(x => x, StringComparer.Ordinal))
            cat.AgregarVecino(JsonSerializer.Deserialize<VecinoDatos>(File.ReadAllText(f), Opciones), f);
        cat.Ordenar();
        return cat;
    }
}
