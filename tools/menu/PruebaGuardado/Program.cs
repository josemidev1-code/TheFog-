using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using TheFog.Menu;
using TheFog.Partida;

/// <summary>Hilo menú: pruebas de la lógica pura del guardado completo y del cierre de la demo.</summary>
static class Program
{
    class Json : ISerializadorJson
    {
        public static readonly JsonSerializerOptions Op = new JsonSerializerOptions { IncludeFields = true, WriteIndented = true };
        public T Leer<T>(string s) where T : class { return JsonSerializer.Deserialize<T>(s, Op); }
        public string Escribir(object d) { return JsonSerializer.Serialize(d, d.GetType(), Op); }
    }

    /// <summary>Archivos en memoria, con la misma regla de escritura segura.</summary>
    class Memoria : IAlmacenGuardado
    {
        public readonly Dictionary<string, string> archivos = new Dictionary<string, string>();
        public bool Existe(string r) { return archivos.ContainsKey(r); }
        public string Leer(string r) { return archivos[r]; }
        public void Escribir(string r, string t) { archivos[r] = t; }
        public void Borrar(string r) { archivos.Remove(r); }
        public void Mover(string a, string b) { archivos[b] = archivos[a]; archivos.Remove(a); }
    }

    static readonly Json json = new Json();
    static int fallos, pruebas;

    static void Comprueba(bool ok, string que)
    {
        pruebas++;
        if (!ok) { fallos++; Console.WriteLine("  FALLA: " + que); }
    }

    static int Main(string[] args)
    {
        int partidas = args.Length > 0 ? int.Parse(args[0]) : 300;
        EstadoPartida.Aviso = s => { };
        string raiz = Raiz();
        var cat = Cargar(raiz);
        Console.WriteLine("Catálogo: " + cat.cartas.Count + " cartas, " + cat.vecinos.Count + " vecinos.");

        PruebaFormato();
        PruebaVersiones();
        PruebaCorrupto();
        PruebaRotacionYMuerte();
        PruebaSemilla();
        int cargas = PruebaPartidas(cat, partidas);
        PruebasCierre.Ejecutar(raiz, cat, json, Comprueba);
        PruebaVida.Ejecutar(raiz, Comprueba);      // Hilo menú 2

        Console.WriteLine(pruebas + " comprobaciones, " + cargas + " cargas a mitad de partida, " + fallos + " fallos.");
        return fallos == 0 ? 0 : 1;
    }

    // ------------------------------------------------------------ Formato

    static GuardadoCompleto Ejemplo(int dia, string fase, string escena = "Bosque")
    {
        var e = new EstadoPartida(new ReglasPartida(), new AzarPartida(1234));
        e.dia = dia; e.fase = fase;
        var g = new GuardadoCompleto { escena = escena, motor = PartidaGuardada.Desde(e), hayAhora = true, ahora = PartidaGuardada.Desde(e) };
        g.motor.acciones.Add("k");
        return g;
    }

    static void PruebaFormato()
    {
        var g = Ejemplo(2, "tarde");
        g.hayPosicion = true; g.px = 1.5f; g.py = 2f; g.pz = -3f; g.momentoCabana = "tarde"; g.hora = "17:40";
        g.bosque.activa = true; g.bosque.diario.Add(new EntradaGuardada { fecha = "12/11", texto = "x", vista = true }); g.bosque.inventario.Add("linterna");
        var mem = new Memoria();
        var r = new RanuraGuardado(mem, json, "c.json", "m.json");
        Comprueba(r.Leer().estado == EstadoArchivo.NoHay, "sin archivos no hay partida");
        string err;
        Comprueba(r.Guardar(g, out err), "se guarda: " + err);
        var l = r.Leer();
        Comprueba(l.estado == EstadoArchivo.Valido, "se lee lo guardado: " + l.error);
        Comprueba(l.Actual != null && l.Actual.px == 1.5f && l.Actual.momentoCabana == "tarde" && l.Actual.hora == "17:40", "posición, momento y hora vuelven");
        Comprueba(l.Actual != null && l.Actual.bosque.diario.Count == 1 && l.Actual.bosque.inventario.Contains("linterna"), "la memoria del bosque vuelve");
        Comprueba(l.Actual != null && l.Actual.motor.dia == 2 && l.Actual.motor.fase == "tarde" && l.Actual.motor.acciones.Count == 1, "el motor vuelve");
        // Guardado antiguo (solo el del motor): se envuelve.
        var mem2 = new Memoria();
        mem2.Escribir("m.json", json.Escribir(Ejemplo(3, "noche").motor));
        var l2 = new RanuraGuardado(mem2, json, "c.json", "m.json").Leer();
        Comprueba(l2.estado == EstadoArchivo.Valido && l2.Actual.escena == "Bosque" && !l2.Actual.hayAhora && l2.Actual.motor.dia == 3, "un guardado antiguo del motor se continúa en el bosque");
        // Borrar
        r.Borrar(true);
        Comprueba(r.Leer().estado == EstadoArchivo.NoHay, "partida nueva borra la ranura");
    }

    static void PruebaVersiones()
    {
        var mem = new Memoria();
        var r = new RanuraGuardado(mem, json, "c.json", null);
        var a = LogicaGuardado.Registrar(null, Ejemplo(1, "manana"), json);
        a.version = GuardadoCompleto.VersionActual + 1;
        mem.Escribir("c.json", json.Escribir(a));
        var l = r.Leer();
        Comprueba(l.estado == EstadoArchivo.OtraVersion && !l.HayPartida, "archivo de otra versión: se avisa y no se carga (" + l.error + ")");
        a.version = GuardadoCompleto.VersionActual;
        a.actual.motor.version = PartidaGuardada.VersionActual + 7;
        mem.Escribir("c.json", json.Escribir(a));
        l = r.Leer();
        Comprueba(l.estado == EstadoArchivo.OtraVersion, "motor de otra versión dentro del archivo: otra versión (" + l.error + ")");
        // Nueva partida aparta el archivo que no vale.
        r.Borrar(true);
        Comprueba(mem.Existe("c.json.apartado") && !mem.Existe("c.json"), "el archivo que no vale se aparta al empezar de nuevo");
        // Un motor de otra versión no se carga en el motor.
        string err;
        Comprueba(!LogicaGuardado.CargarEnMotor(new MotorPartida(new CatalogoPartida(), new EstadoPartida(null, new AzarPartida(1))), a.actual, out err), "CargarEnMotor rechaza otra versión");
    }

    static void PruebaCorrupto()
    {
        var mem = new Memoria();
        var r = new RanuraGuardado(mem, json, "c.json", "m.json");
        foreach (string basura in new[] { "", "{", "no es json", "{\"juego\":\"OTRO\",\"version\":1}", "{\"juego\":\"THE FOG\",\"version\":1}", "[1,2,3]", "{\"juego\":\"THE FOG\",\"version\":1,\"actual\":{\"version\":1,\"escena\":\"Bosque\",\"motor\":{\"version\":1,\"dia\":2,\"fase\":\"siesta\"}}}" })
        {
            mem.Escribir("c.json", basura);
            var l = r.Leer();
            Comprueba(l.estado == EstadoArchivo.Corrupto && !l.HayPartida, "archivo corrupto «" + (basura.Length > 30 ? basura.Substring(0, 30) : basura) + "» se detecta (" + l.estado + ")");
        }
        // Medio archivo (corte al escribir sin la escritura segura).
        string bueno = json.Escribir(LogicaGuardado.Registrar(null, Ejemplo(2, "dia"), json));
        mem.Escribir("c.json", bueno.Substring(0, bueno.Length / 2));
        Comprueba(r.Leer().estado == EstadoArchivo.Corrupto, "un archivo cortado a la mitad se detecta");
        // Guardar encima de uno corrupto funciona y empieza sin anterior.
        string err;
        Comprueba(r.Guardar(Ejemplo(2, "dia"), out err) && r.Leer().estado == EstadoArchivo.Valido && !r.Leer().archivo.hayAnterior, "se puede guardar encima de un archivo corrupto");
        // Solo el del motor y corrupto.
        var mem2 = new Memoria();
        mem2.Escribir("m.json", "{basura");
        Comprueba(new RanuraGuardado(mem2, json, "c.json", "m.json").Leer().estado == EstadoArchivo.Corrupto, "el del motor corrupto se detecta");
    }

    static void PruebaRotacionYMuerte()
    {
        var mem = new Memoria();
        var r = new RanuraGuardado(mem, json, "c.json", null);
        string err;
        var g1 = Ejemplo(1, "noche"); g1.motor.acciones.Add("o:0");
        var g2 = Ejemplo(1, "noche"); g2.motor.acciones.Add("o:0"); g2.motor.acciones.Add("a");
        r.Guardar(g1, out err);
        Comprueba(!r.Leer().archivo.hayAnterior, "el primer guardado no tiene anterior");
        // Solo se mueve Daniel: no rota.
        var g1b = Ejemplo(1, "noche"); g1b.motor.acciones.Add("o:0"); g1b.px = 9f; g1b.hayPosicion = true;
        r.Guardar(g1b, out err);
        Comprueba(!r.Leer().archivo.hayAnterior && r.Leer().Actual.px == 9f, "moverse no cuenta como decisión: no rota, pero guarda el sitio");
        r.Guardar(g2, out err);
        var l = r.Leer();
        Comprueba(l.archivo.hayAnterior && l.archivo.anterior.motor.acciones.Count == 2 && l.Actual.motor.acciones.Count == 3, "una decisión nueva deja la de antes como anterior");
        // Muerte por la decisión guardada: se vuelve al anterior, también desde el menú.
        var p = r.Muerte(true);
        Comprueba(p != null && p.motor.acciones.Count == 2, "muerte con la decisión guardada: se vuelve a antes de ella");
        l = r.Leer();
        Comprueba(l.Actual.motor.acciones.Count == 2 && l.archivo.trasMuerte, "tras morir, «Continuar» vuelve al mismo punto");
        // Morir otra vez en el mismo sitio: el mismo punto.
        p = r.Muerte(true);
        Comprueba(p != null && p.motor.acciones.Count == 2, "morir dos veces seguidas vuelve al mismo punto");
        // Se repite la decisión (sin morir) y se sigue: rota normal.
        r.Guardar(g2, out err);
        l = r.Leer();
        Comprueba(l.Actual.motor.acciones.Count == 3 && l.archivo.anterior.motor.acciones.Count == 2 && !l.archivo.trasMuerte, "tras volver, la partida sigue guardándose");
        // Muerte que no viene de la decisión guardada (un cazador en el pueblo): se vuelve al último.
        p = r.Muerte(false);
        Comprueba(p != null && p.motor.acciones.Count == 3, "muerte sin decisión guardada: se vuelve al último guardado");
        // Sin anterior: el último.
        var mem2 = new Memoria();
        var r2 = new RanuraGuardado(mem2, json, "c.json", null);
        r2.Guardar(g1, out err);
        p = r2.Muerte(true);
        Comprueba(p != null && p.motor.acciones.Count == 2, "sin anterior se vuelve al único guardado");
        Comprueba(new RanuraGuardado(new Memoria(), json, "c.json", null).Muerte(true) == null, "sin guardado no hay a dónde volver");
    }

    static void PruebaSemilla()
    {
        var vistas = new HashSet<int>();
        long t = 638_000_000_000_000_000L;
        for (int i = 0; i < 2000; i++) { int s = SemillaPartida.Nueva(t + i); Comprueba(s > 0, "semilla positiva"); vistas.Add(s); }
        Comprueba(vistas.Count == 2000, "dos mil partidas nuevas seguidas, dos mil semillas distintas");
        int f;
        Comprueba(SemillaPartida.Leer(" 1234 ", out f) && f == 1234, "se lee una semilla escrita a mano");
        Comprueba(!SemillaPartida.Leer("", out f) && !SemillaPartida.Leer("abc", out f) && !SemillaPartida.Leer("0", out f), "vacío, letras o 0: sin fijar");
    }

    // ------------------------------------------------------------ Partidas reales: guardar y cargar a mitad

    /// <summary>
    /// Juega partidas con el motor real. En momentos al azar: aplica efectos «de fuera» (como un diálogo o la cabaña),
    /// guarda el archivo completo, lo carga en un motor nuevo y comprueba que el estado, la carta o el visitante en curso y
    /// el resto de la partida (con las mismas decisiones) salen idénticos.
    /// </summary>
    static int PruebaPartidas(CatalogoPartida cat, int partidas)
    {
        var externos = new[] { "bandera:menu_prueba_dialogo", "medida:fred+1", "recurso:lena+1", "cuenta:c_callo+1", "medida:animo-1" };
        int cargas = 0;
        for (int p = 0; p < partidas; p++)
        {
            int semilla = 1000 + p * 7919;
            var rnd = new Random(semilla);
            var motor = new MotorPartida(cat, EstadoPartida.Nueva(cat.Reglas, cat.vecinos, semilla));
            motor.Empezar();
            var mem = new Memoria();
            var ranura = new RanuraGuardado(mem, json, "c.json", "m.json");
            int pasos = 0;
            while (!motor.Terminada && pasos++ < 600)
            {
                if (rnd.NextDouble() < 0.05) motor.Estado.Aplicar(externos[rnd.Next(externos.Length)]);   // un diálogo, la cabaña…
                if (rnd.NextDouble() < 0.08)
                {
                    cargas++;
                    if (!CargarYComparar(cat, motor, ranura, rnd.Next(), semilla)) break;
                }
                Paso(motor, rnd);
            }
        }
        return cargas;
    }

    static void Paso(MotorPartida m, Random rnd)
    {
        if (m.CartaActual != null)
        {
            var c = m.CartaActual;
            var libres = new List<int>();
            for (int i = 0; i < c.opciones.Count; i++) if (m.Baraja.OpcionDisponible(c.opciones[i])) libres.Add(i);
            if (libres.Count == 0 || (c.presionSegundos > 0 && rnd.NextDouble() < 0.15)) { if (!m.AgotarTiempo()) m.SaltarFase(); }
            else m.ElegirOpcion(libres[rnd.Next(libres.Count)]);
        }
        else if (m.VisitanteActual != null)
        {
            var v = m.VisitanteActual;
            if (rnd.NextDouble() < 0.3) for (int s = 0; s < v.senales.Count; s++) if (m.Puerta.PuedeComprobar(v, s)) { m.Comprobar(s); break; }
            double d = rnd.NextDouble();
            if (d < 0.4 && m.Puerta.PuedeAbrir(v)) m.Abrir();
            else if (d < 0.6 && m.Puerta.PuedeDarManta(v)) m.DarManta();
            else m.NoAbrir();
        }
        else m.Continuar();
    }

    static bool CargarYComparar(CatalogoPartida cat, MotorPartida motor, RanuraGuardado ranura, int semillaResto, int semillaPartida)
    {
        var g = new GuardadoCompleto { escena = "Bosque", motor = motor.Guardado(), hayAhora = true, ahora = PartidaGuardada.Desde(motor.Estado) };
        string err;
        if (!ranura.Guardar(g, out err)) { Comprueba(false, "guardar: " + err); return false; }
        var l = ranura.Leer();
        if (!l.HayPartida) { Comprueba(false, "leer: " + l.error); return false; }
        var otro = new MotorPartida(cat, EstadoPartida.Nueva(cat.Reglas, cat.vecinos, 1));
        if (!LogicaGuardado.CargarEnMotor(otro, l.Actual, out err)) { Comprueba(false, "cargar (semilla " + semillaPartida + "): " + err); return false; }
        // Las banderas derivadas del libro de memoria (p. ej. sotano_abierto ← carta:abuelo_sotano) se recalculan solo al
        // aplicar un efecto; el estado cargado ya las trae al día. Se ponen al día en el original para comparar lo mismo.
        motor.Estado.ActualizarDerivadas();
        bool igual = Firma(motor) == Firma(otro);
        Comprueba(igual, "cargar a mitad deja el mismo estado (semilla " + semillaPartida + ", día " + motor.Estado.dia + " " + motor.Estado.fase + ")");
        Comprueba(motor.CartaActual?.id == otro.CartaActual?.id, "la misma carta en pantalla");
        Comprueba(motor.VisitanteActual?.datos.id == otro.VisitanteActual?.datos.id, "el mismo visitante en la puerta");
        if (!igual) { Console.WriteLine("   original: " + motor.Resumen().Replace("\n", " | ")); Console.WriteLine("   cargado:  " + otro.Resumen().Replace("\n", " | ")); return false; }
        // Y el resto de la partida, con las mismas decisiones, sale igual (copia del original para no tocarlo).
        var copia = new MotorPartida(cat, EstadoPartida.Nueva(cat.Reglas, cat.vecinos, 1));
        LogicaGuardado.CargarEnMotor(copia, l.Actual, out err);
        var r1 = new Random(semillaResto); var r2 = new Random(semillaResto);
        for (int i = 0; i < 80 && !copia.Terminada; i++) { Paso(copia, r1); Paso(otro, r2); }
        Comprueba(Firma(copia) == Firma(otro), "el resto de la partida sale igual tras cargar");
        return true;
    }

    static string Firma(MotorPartida m)
    {
        var g = PartidaGuardada.Desde(m.Estado);
        g.guardadoEn = "";
        return json.Escribir(g) + "|" + (m.CartaActual?.id ?? "-") + "|" + (m.VisitanteActual?.datos.id ?? "-") + "|" + m.Terminada;
    }

    // ------------------------------------------------------------ Datos

    public static string Raiz()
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
            if (nombre == "_motor") cat.PonerMotor(JsonSerializer.Deserialize<DatosMotor>(File.ReadAllText(f), Json.Op), nombre);
            else if (nombre == "_memoria") cat.PonerMemoria(JsonSerializer.Deserialize<DatosMemoria>(File.ReadAllText(f), Json.Op), nombre);
            else if (!nombre.StartsWith("_")) cat.AgregarCarta(JsonSerializer.Deserialize<CartaDatos>(File.ReadAllText(f), Json.Op), nombre);
        }
        foreach (var f in Directory.GetFiles(Path.Combine(raiz, "Assets", "Resources", "Vecinos"), "*.json").OrderBy(x => x, StringComparer.Ordinal))
            cat.AgregarVecino(JsonSerializer.Deserialize<VecinoDatos>(File.ReadAllText(f), Json.Op), f);
        cat.Ordenar();
        return cat;
    }
}
