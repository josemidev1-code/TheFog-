// Hilo cabaña: prueba del día fuera de Unity.
// 1. Datos: valida cabana.json y viaje.json contra las cartas reales, separa lo que el motor aún no entiende (gramática
//    nueva del guion) de lo que no entiende nadie, y comprueba que cada audio que nombra viaje.json existe en Resources.
// 2. Viajes: compone el viaje de ida y de vuelta para muchos días, nieblas y semillas; cada uno debe durar de 6 a 10 s,
//    llevar sus tramos en orden y repetirse igual con los mismos datos. Cuenta cuántos viajes distintos salen.
// 3. Partidas: juega N partidas de tres días con el motor real y decisiones al azar, haciendo lo que hará la escena:
//    la mañana (tele, puerta, bidón, estufa), la furgoneta con sus eventos, las paradas en Valdara, la campana, la
//    última parada, la vuelta, la tarde y la noche. Comprueba que nada se queda sin resolver, que noche_fuera se pone y
//    se quita cuando toca y que la misma semilla con las mismas decisiones da la misma partida.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using TheFog.Cabana;
using TheFog.Integracion;
using TheFog.Partida;

static class Programa
{
    static readonly JsonSerializerOptions Opciones = new JsonSerializerOptions { IncludeFields = true };
    static readonly List<string> avisos = new List<string>();
    static readonly List<string> fallos = new List<string>();
    static readonly Dictionary<string, int> cuenta = new Dictionary<string, int>();

    static int Main(string[] args)
    {
        int n = args.Length > 0 ? int.Parse(args[0]) : 300;
        string raiz = BuscarRaiz();
        EstadoPartida.Aviso = t => avisos.Add(t);
        var cat = Cargar(raiz);
        string dir = Path.Combine(raiz, "Assets", "Resources", "Cabana");
        var datos = JsonSerializer.Deserialize<DatosCabana>(File.ReadAllText(Path.Combine(dir, "cabana.json")), Opciones);
        var viaje = JsonSerializer.Deserialize<DatosViaje>(File.ReadAllText(Path.Combine(dir, "viaje.json")), Opciones);
        var integracion = JsonSerializer.Deserialize<DatosIntegracion>(File.ReadAllText(Path.Combine(raiz, "Assets", "Resources", "Integracion", "integracion.json")), Opciones);

        // ---------------------------------------------------------------- 1. Datos
        Console.WriteLine("== 1. Datos");
        var pendientes = new List<string>();
        var errores = datos.Validar(cat, pendientes);
        errores.AddRange(viaje.Validar());
        int faltanOpcionales = 0;
        foreach (var kv in viaje.Clips().GroupBy(k => k.Key).Select(g => g.First()))
        {
            string ruta = Path.Combine(raiz, "Assets", "Resources", kv.Key.Replace('/', Path.DirectorySeparatorChar));
            bool esta = File.Exists(ruta + ".wav") || File.Exists(ruta + ".ogg") || File.Exists(ruta + ".mp3");
            if (esta) continue;
            if (kv.Value) faltanOpcionales++;
            else errores.Add("viaje: falta el audio Resources/" + kv.Key);
        }
        var delMotor = cat.Validar();
        Console.WriteLine(cat.cartas.Count + " cartas; " + Lista.De(datos.familias).Count + " eventos del hilo con "
                          + Lista.De(datos.familias).Sum(f => Lista.De(f.variantes).Count + Lista.De(f.continuaciones).Count) + " cartas; "
                          + viaje.Clips().Select(k => k.Key).Distinct().Count() + " audios en el viaje (" + faltanOpcionales + " opcionales sin archivo)");
        Console.WriteLine("Gramática nueva que el motor aún no entiende y el puente sí: " + pendientes.Count + " usos ("
                          + string.Join(", ", pendientes.Select(p => p.Substring(p.LastIndexOf(": ", StringComparison.Ordinal) + 2).Split(':')[0]).Distinct().OrderBy(x => x)) + ")");
        Console.WriteLine("Errores que da hoy el validador del motor (esperados hasta que entre la gramática de «caminos»): " + delMotor.Count);
        // El escritorio (cartas de Sofía y cosas de Daniel): datos y una lectura de prueba con el motor real.
        var esc = JsonSerializer.Deserialize<DatosEscritorio>(File.ReadAllText(Path.Combine(dir, "escritorio.json")), Opciones);
        foreach (string e in esc.Validar(c => PuenteGramatica.MotorEntiendeCondicion(c) || PuenteGramatica.PuenteEntiendeCondicion(c),
                                         e => PuenteGramatica.MotorEntiendeEfecto(e) || PuenteGramatica.PuenteEntiendeEfecto(e)))
            errores.Add("escritorio: " + e);
        errores.AddRange(ProbarEscritorio(esc, datos, cat));
        Console.WriteLine("Escritorio: " + esc.cartas.Count + " cartas, " + esc.cosas.Count + " objetos, "
                          + DatosEscritorio.Trozos(esc.Carta("carta_daniel_2")?.texto).Count(t => t.tachado) + " tachados en el borrador");
        foreach (var e in errores) Console.WriteLine("DATOS: " + e);

        // ---------------------------------------------------------------- 2. Viajes
        Console.WriteLine("== 2. Viajes");
        var firmas = new Dictionary<string, HashSet<string>>();
        float minDur = float.MaxValue, maxDur = 0f;
        int viajes = 0;
        foreach (string sentido in new[] { "ida", "vuelta" })
            for (int dia = 1; dia <= 5; dia++)
                for (int niebla = 0; niebla <= 5; niebla++)
                    for (int s = 1; s <= Math.Max(40, n / 4); s++)
                    {
                        int semilla = s * 7919 + 13;
                        Func<string, bool> cumple = c => CumpleSuelta(c, dia, niebla);
                        var p = GuionViaje.Componer(viaje, cumple, semilla, dia, niebla, sentido);
                        var q = GuionViaje.Componer(viaje, cumple, semilla, dia, niebla, sentido);
                        viajes++;
                        string donde = "viaje " + sentido + " día " + dia + " niebla " + niebla + " semilla " + semilla;
                        if (p.Firma() != q.Firma()) fallos.Add(donde + ": no sale igual dos veces");
                        if (p.duracion < viaje.duracionMin - 0.01f || p.duracion > viaje.duracionMax + 0.01f)
                            fallos.Add(donde + ": dura " + p.duracion.ToString("0.00") + " s (debe ir de " + viaje.duracionMin + " a " + viaje.duracionMax + ")");
                        minDur = Math.Min(minDur, p.duracion); maxDur = Math.Max(maxDur, p.duracion);
                        ComprobarPlan(p, viaje, dia, sentido, donde);
                        string clave = sentido + " d" + dia;
                        if (!firmas.TryGetValue(clave, out var set)) firmas[clave] = set = new HashSet<string>();
                        set.Add(p.Firma());
                    }
        Console.WriteLine(viajes + " viajes compuestos; duran de " + minDur.ToString("0.00") + " a " + maxDur.ToString("0.00") + " s");
        Console.WriteLine("Viajes distintos por sentido y día: " + string.Join(" · ", firmas.OrderBy(k => k.Key).Select(k => k.Key + "=" + k.Value.Count)));

        // ---------------------------------------------------------------- 3. Partidas
        Console.WriteLine("== 3. Partidas");
        int partidas = 0;
        var trazas = new List<string>();
        for (int s = 1; s <= n; s++)
        {
            partidas++;
            string a = null, b = null;
            try
            {
                a = Jugar(cat, datos, viaje, integracion, s * 104729 + 7, true);
                b = Jugar(cat, datos, viaje, integracion, s * 104729 + 7, false);
            }
            catch (Exception ex) { fallos.Add("semilla " + s + ": EXCEPCIÓN " + ex); }
            if (a != b) fallos.Add("semilla " + s + ": la misma partida no sale igual dos veces");
            if (a != null) trazas.Add(a);
        }
        Console.WriteLine(partidas + " partidas de tres días");
        foreach (var kv in cuenta.OrderBy(k => k.Key, StringComparer.Ordinal)) Console.WriteLine("  " + kv.Key + ": " + kv.Value);
        Variedad(trazas);
        foreach (var x in avisos.Distinct().Take(20)) Console.WriteLine("AVISO: " + x);
        foreach (var x in fallos.Take(30)) Console.WriteLine("FALLO: " + x);
        bool ok = errores.Count == 0 && avisos.Count == 0 && fallos.Count == 0;
        Console.WriteLine(ok ? "PRUEBA SUPERADA" : "PRUEBA CON FALLOS (" + fallos.Count + " fallos, " + avisos.Count + " avisos, " + errores.Count + " errores de datos)");
        return ok ? 0 : 1;
    }

    // ------------------------------------------------------------------ Hilo eventos: variedad de la partida entera
    // La traza de Jugar lleva, por fases («|1m», «|1d»…), cada carta o evento que salió con la opción elegida (id:o), las
    // puertas (v0–v2), las paradas (P3) y los viajes (i12.3). Aquí se mide cuántas partidas distintas salen y cuánto se
    // parecen dos cualesquiera, con el jugador al azar del propio programa.
    static readonly System.Text.RegularExpressions.Regex IdCarta = new System.Text.RegularExpressions.Regex(@"(?:v\d)*([a-z][a-z0-9_]+):\d+");
    static List<string> Ids(string tramo) { return IdCarta.Matches(tramo).Select(m => m.Groups[1].Value).ToList(); }
    /// <summary>Los ids de toda la traza, tramo a tramo (cada tramo empieza por día y letra de fase: «1m», «2n»…).</summary>
    static List<string> IdsTraza(string t) { return t.Split('|').Where(x => x.Length >= 2).SelectMany(x => Ids(x.Substring(2))).ToList(); }
    static void Variedad(List<string> trazas)
    {
        int n = trazas.Count;
        if (n == 0) return;
        Console.WriteLine("== 4. Variedad (partida entera: cabaña, viajes, paradas, motor y puertas)");
        string Cuenta(IEnumerable<string> claves)
        {
            var g = claves.GroupBy(k => k, StringComparer.Ordinal).Select(x => (long)x.Count()).ToList();
            long pares = g.Sum(k => k * (k - 1) / 2);
            string ef = pares > 0 ? "efectivo ≈ " + (n * (n - 1) / 2.0 / pares).ToString("0") : "ninguna se repite";
            return g.Count + " distintas de " + n + " (" + ef + "; la más repetida, " + g.Max() + ")";
        }
        var sinFinal = trazas.Select(t => t.Split('#')[0]).ToList();
        if (Environment.GetEnvironmentVariable("TRAZA_EJEMPLO") != null) Console.WriteLine("  Ejemplo de traza: " + sinFinal[0]);
        Console.WriteLine("  Partidas completas (eventos, opciones, puertas, paradas): " + Cuenta(sinFinal));
        var secuencias = sinFinal.Select(t => string.Join(" ", IdsTraza(t))).ToList();
        Console.WriteLine("  Secuencia de eventos (qué sale y en qué orden, sin opciones): " + Cuenta(secuencias));
        var conjuntos = sinFinal.Select(t => IdsTraza(t).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList()).ToList();
        Console.WriteLine("  Conjunto de eventos (qué sale, sin orden): " + Cuenta(conjuntos.Select(c => string.Join(" ", c))));
        Console.WriteLine("  Eventos distintos por partida: media " + conjuntos.Average(c => c.Count).ToString("0.0") + "; ids distintos vistos en total: "
                          + conjuntos.SelectMany(c => c).Distinct().Count());
        var azar = new Random(4242);
        double jac = 0; int m = Math.Min(4000, n * (n - 1) / 2);
        for (int k = 0; k < m; k++)
        {
            int i = azar.Next(n), j = azar.Next(n); if (i == j) { k--; continue; }
            var a = new HashSet<string>(conjuntos[i]); var b = conjuntos[j];
            int inter = b.Count(a.Contains); int uni = a.Count + b.Count - inter;
            jac += uni == 0 ? 1 : (double)inter / uni;
        }
        Console.WriteLine("  Dos partidas cualesquiera comparten el " + (100 * jac / m).ToString("0") + " % de sus eventos (Jaccard medio)");
        // Por momento: el tramo de cada fase de cada día (contenido = ids en orden).
        var momentos = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
        string[] nombre = { "mañana", "día", "tarde", "noche", "madrugada" };
        foreach (string t in sinFinal)
        {
            var tramos = t.Split('|').Skip(1).ToList();
            var visto = new Dictionary<string, int>();
            foreach (string tr in tramos)
            {
                if (tr.Length < 2) continue;
                string dia = tr.Substring(0, 1);
                visto.TryGetValue(dia, out int k); visto[dia] = k + 1;
                string clave = "d" + dia + " " + (k < nombre.Length ? nombre[k] : "fase" + k);
                if (!momentos.TryGetValue(clave, out var l)) momentos[clave] = l = new List<string>();
                l.Add(string.Join(" ", Ids(tr.Substring(2))));
            }
        }
        Console.WriteLine("  Por momento (contenidos distintos · efectivo · lo más frecuente):");
        foreach (var kv in momentos)
        {
            var g = kv.Value.GroupBy(x => x, StringComparer.Ordinal).Select(x => (x.Key, (long)x.Count())).OrderByDescending(x => x.Item2).ToList();
            long tot = kv.Value.Count; long pares = g.Sum(x => x.Item2 * (x.Item2 - 1) / 2);
            double ef = pares > 0 ? tot * (tot - 1) / 2.0 / pares : tot;
            string top = g[0].Key.Length == 0 ? "(nada)" : g[0].Key;
            if (top.Length > 70) top = top.Substring(0, 70) + "…";
            long vacios = kv.Value.LongCount(x => x.Length == 0);
            Console.WriteLine("    " + kv.Key.PadRight(14) + g.Count.ToString().PadLeft(6) + "  " + ef.ToString("0.0").PadLeft(8) + "  " + (100.0 * g[0].Item2 / tot).ToString("0.0") + " % " + top
                              + (vacios > 0 ? "  · sin nada: " + (100.0 * vacios / tot).ToString("0") + " %" : ""));
        }
    }

    static void Suma(string k, bool contar = true) { if (!contar) return; cuenta.TryGetValue(k, out int v); cuenta[k] = v + 1; }

    /// <summary>Condiciones de viaje.json sin estado de partida: solo día y niebla (lo demás, falso).</summary>
    static bool CumpleSuelta(string c, int dia, int niebla)
    {
        Gramatica.Condicion x; string error;
        if (!Gramatica.LeerCondicion(c, out x, out error)) return false;
        if (x.tipo == Gramatica.TipoCondicion.Dia) return Gramatica.Compara(dia, x.op, x.numero);
        if (x.tipo == Gramatica.TipoCondicion.Niebla) return Gramatica.Compara(niebla, x.op, x.numero);
        return x.tipo == Gramatica.TipoCondicion.Siempre;
    }

    static void ComprobarPlan(PlanViaje p, DatosViaje d, int dia, string sentido, string donde)
    {
        float t = 0f;
        foreach (var tr in p.tramos)
        {
            if (Math.Abs(tr.inicio - t) > 0.001f || tr.fin < tr.inicio) fallos.Add(donde + ": tramos mal encadenados en " + tr.id);
            t = tr.fin;
        }
        if (p.tramos.Count != d.tramos.Count) fallos.Add(donde + ": faltan tramos");
        if (p.tEspera <= 0f || p.tEspera > p.duracion) fallos.Add(donde + ": sin punto de espera");
        if (p.tEventos < 0f || p.tEventos > p.tEspera) fallos.Add(donde + ": los eventos del negro no caben antes de la espera");
        foreach (var s in p.sonidos)
        {
            if (s.inicio < -0.001f || s.inicio > p.duracion) fallos.Add(donde + ": «" + s.id + "» fuera del viaje");
            if (s.bucle && (s.fin <= s.inicio || s.puntos == null || s.puntos.Count == 0)) fallos.Add(donde + ": bucle «" + s.id + "» mal compuesto");
            if (s.volumen < 0f || s.volumen > 1f || s.tono <= 0f) fallos.Add(donde + ": «" + s.id + "» con volumen o tono imposibles");
        }
        // Lo que dice el grupo C del guion: el jueves arranca a la segunda, el viernes tarda, el sábado se cruza un motor más grande.
        int tirones = p.sonidos.Count(s => s.tramo == "arranque" && s.id.StartsWith("arranque"));
        if (dia == 1 && tirones != 2) fallos.Add(donde + ": el jueves debe arrancar a la segunda (tirones: " + tirones + ")");
        if (dia == 2 && tirones < 4) fallos.Add(donde + ": el viernes el motor debe tardar (tirones: " + tirones + ")");
        bool grande = p.sonidos.Any(s => s.id == "motor_grande");
        if (grande != (dia == 3 && sentido == "ida")) fallos.Add(donde + ": el motor grande solo se cruza el sábado, a la ida");
        if (!p.sonidos.Any(s => s.id == "motor" && s.bucle)) fallos.Add(donde + ": sin motor");
        if (!p.sonidos.Any(s => s.id == "portazo") || !p.sonidos.Any(s => s.id == "portazo_baja")) fallos.Add(donde + ": falta una de las dos puertas");
    }

    // ------------------------------------------------------------------ Una partida

    static string Jugar(CatalogoPartida cat, DatosCabana datos, DatosViaje viaje, DatosIntegracion integracion, int semilla, bool contar)
    {
        var azar = new Random(semilla);
        var traza = new StringBuilder();
        var estado = EstadoPartida.Nueva(cat.Reglas, cat.vecinos, semilla);
        var motor = new MotorPartida(cat, estado);
        string donde = "semilla " + semilla;

        // El prólogo: una de las salidas de Fred, como la dejaría la conversación, y el puente de integración.
        string[] ramas = { "abrir", "manta", "rechazado", "silencio", "" };
        string rama = ramas[azar.Next(ramas.Length)];
        IEstadoPartida contrato = estado;
        if (rama == "abrir") foreach (string e in new[] { "medida:fred+2", "bandera:fred_dentro", "bandera:fred_dentro_d1" }) contrato.Aplicar(e);
        if (rama == "manta") foreach (string e in new[] { "medida:fred+1", "recurso:mantas-1", "bandera:fred_manta" }) contrato.Aplicar(e);
        if (rama == "rechazado" || rama == "silencio") contrato.Aplicar("bandera:fred_rechazado");
        if (azar.Next(2) == 0) contrato.Aplicar("bandera:hablo_con_voz");
        var puente = integracion.Puente("fred_porche");
        if (puente != null) PuenteDialogos.Aplicar(puente, rama, estado, cat);

        var cartas = new CartasCabana(datos, motor);
        var flujo = new FlujoDias(motor, integracion.diaFinDemo);
        flujo.Empezar();
        PasoDias retenido = null;
        bool mananaAuto = false;
        int pasos = 0;
        while (pasos++ < 600)
        {
            var p = retenido ?? flujo.Siguiente();
            retenido = null;
            if (p.tipo == TipoPaso.FinDemo || p.tipo == TipoPaso.FinPartida) break;
            if (mananaAuto && !(p.tipo == TipoPaso.Fase && p.fase == "manana"))
            {
                mananaAuto = false;
                foreach (var f in cartas.Automaticos("manana", "inicio")) Evento(cartas, f, "manana", azar, traza, donde, contar);
            }
            switch (p.tipo)
            {
                case TipoPaso.Fase:
                    traza.Append('|').Append(p.dia).Append(p.fase[0]);
                    if (p.fase == "manana")
                    {
                        if (cartas.NocheFuera) fallos.Add(donde + ": amanece con noche_fuera puesta");
                        cartas.EmpezarManana();
                        if (cartas.ParadasHoy != 0) fallos.Add(donde + ": las paradas no vuelven a cero por la mañana");
                        mananaAuto = true;
                    }
                    else if (p.fase == "dia") retenido = ElDia(cartas, flujo, datos, viaje, azar, traza, donde, contar);
                    else if (p.fase == "tarde") LaCabana(cartas, "tarde", azar, traza, donde, contar, false);
                    else if (p.fase == "noche") cartas.QuitarNocheFuera();
                    break;
                case TipoPaso.Carta:
                    ElegirDelMotor(flujo, p, azar, traza, donde);
                    break;
                case TipoPaso.Visitante:
                {
                    int k = azar.Next(3);
                    string r = k == 0 && flujo.PuedeAbrir() ? flujo.Abrir() : k == 1 && flujo.PuedeDarManta() ? flujo.DarManta() : flujo.NoAbrir();
                    if (r == null) fallos.Add(donde + ": la puerta no se resuelve");
                    traza.Append("v").Append(k);
                    break;
                }
            }
        }
        if (pasos >= 600) fallos.Add(donde + ": la partida no acaba");
        traza.Append('#').Append(motor.Resumen());
        return traza.ToString();
    }

    static void ElegirDelMotor(FlujoDias flujo, PasoDias p, Random azar, StringBuilder traza, string donde)
    {
        var libres = new List<int>();
        for (int i = 0; i < p.carta.opciones.Count; i++) if (flujo.OpcionDisponible(i)) libres.Add(i);
        if (libres.Count == 0) { fallos.Add(donde + ": carta del motor sin salida: " + p.carta.id); return; }
        int o = libres[azar.Next(libres.Count)];
        if (flujo.Elegir(o) == null) fallos.Add(donde + ": no se pudo elegir en " + p.carta.id);
        traza.Append(p.carta.id).Append(':').Append(o).Append(' ');
    }

    /// <summary>Un evento del hilo: elige variante, lee el texto, elige una opción al azar (o agota el tiempo) y sigue lo que venga detrás.</summary>
    static void Evento(CartasCabana cartas, FamiliaCabana f, string momento, Random azar, StringBuilder traza, string donde, bool contar, bool forzado = false)
    {
        var c = cartas.Variante(f);
        for (int vueltas = 0; c != null && vueltas < 6; vueltas++)
        {
            string texto = cartas.TextoDe(c);
            if (string.IsNullOrEmpty(texto)) fallos.Add(donde + ": " + c.id + " sin texto");
            int o;
            bool forzar = false;
            if (c.presionSegundos > 0f && azar.Next(3) == 0) { o = c.opcionPorDefecto; forzar = true; }      // se agota el tiempo
            else
            {
                var libres = new List<int>();
                for (int i = 0; i < c.opciones.Count; i++) if (cartas.Disponible(c, i)) libres.Add(i);
                if (libres.Count == 0) { fallos.Add(donde + ": " + c.id + " sin ninguna opción disponible"); return; }
                o = f.EsPensamiento(c.id) ? libres[0] : libres[azar.Next(libres.Count)];
            }
            var r = cartas.Resolver(f, c, o, momento, forzar);
            if (r == null) { fallos.Add(donde + ": no se pudo resolver " + c.id + " opción " + o); return; }
            Suma("evento " + f.id + " → " + c.id + " [" + c.opciones[o].texto + "]", contar);
            traza.Append(c.id).Append(':').Append(o).Append(' ');
            if (r.continuacion != null) { c = r.continuacion; continue; }
            if (r.familiaSiguiente != null) { Evento(cartas, r.familiaSiguiente, momento, azar, traza, donde, contar, true); return; }
            // Una opción que reabre (bajar a mirar el zumbido): el evento sigue pendiente y se vuelve a abrir.
            if (!forzado && cartas.Pendiente(f, momento)) { c = cartas.Variante(f); continue; }
            return;
        }
    }

    /// <summary>La cabaña por la mañana o por la tarde: lo que tiene ancla. alSalir = al ir a la furgoneta, lo que sale solo si no se vio.</summary>
    static void LaCabana(CartasCabana cartas, string momento, Random azar, StringBuilder traza, string donde, bool contar, bool alSalir)
    {
        foreach (string ancla in new[] { "puerta", "tele", "generador", "estufa" })
        {
            if (ancla != "puerta" && azar.Next(3) == 0) continue;             // el jugador no siempre lo toca todo
            var f = cartas.DeAncla(ancla, momento);
            if (f != null) Evento(cartas, f, momento, azar, traza, donde, contar);
        }
        if (!alSalir) return;
        foreach (var f in cartas.Automaticos(momento, "salida")) Evento(cartas, f, momento, azar, traza, donde, contar);
        if (cartas.DeAncla("puerta", momento) != null) fallos.Add(donde + ": se va sin haber abierto la puerta");
        if (cartas.Pendiente(cartas.datos.Familia("tarea_generador"), momento)) fallos.Add(donde + ": se va sin mirar el bidón");
    }

    /// <summary>
    /// La fase «dia»: lo que queda de la mañana en la cabaña, la furgoneta, Valdara con sus paradas y la vuelta.
    /// Devuelve el paso de fase «tarde» que el motor haya sacado mientras tanto (para enseñarlo al volver), o null.
    /// </summary>
    static PasoDias ElDia(CartasCabana cartas, FlujoDias flujo, DatosCabana datos, DatosViaje viaje, Random azar, StringBuilder traza, string donde, bool contar)
    {
        LaCabana(cartas, "manana", azar, traza, donde, contar, true);
        Viaje(cartas, viaje, "ida", azar, traza, donde, contar);

        var dv = new DiaValdara(cartas);
        PasoDias tarde = null;
        bool vuelve = false, unaMas = false;
        int quiere = azar.Next(0, 6);                    // paradas que el jugador intenta hacer
        for (int k = 0; k < 40 && !vuelve; k++)
        {
            // Una parada: mientras el motor tenga cartas de «dia», salen aquí (puente provisional); si no, la apunta el sitio.
            if (cartas.ParadasHoy < quiere)
            {
                bool hecha = false;
                if (datos.cartasDelMotorEnPueblo && tarde == null)
                {
                    var p = flujo.Siguiente();
                    if (p.tipo == TipoPaso.Carta) { ElegirDelMotor(flujo, p, azar, traza, donde); cartas.Parada(); hecha = true; }
                    else if (p.tipo == TipoPaso.Fase) tarde = p;
                    else { fallos.Add(donde + ": en Valdara sale un paso que no toca: " + p.tipo); return null; }
                }
                if (!hecha) cartas.Parada(azar.Next(5) == 0 ? 2 : 1);
            }
            foreach (var s in dv.Avanzar(azar.Next(0, 50)))
            {
                if (s == SucesoValdara.Campana)
                {
                    Suma("campana", contar);
                    foreach (var f in cartas.Automaticos("pueblo", "campana")) Evento(cartas, f, "pueblo", azar, traza, donde, contar);
                    bool antes = cartas.NocheFuera;
                    foreach (var f in cartas.Automaticos("pueblo", "tras_campana")) Evento(cartas, f, "pueblo", azar, traza, donde, contar);
                    unaMas = cartas.NocheFuera && !antes;
                    if (!unaMas && !cartas.NocheFuera) vuelve = true;                  // «A la furgoneta»
                    else quiere = Math.Max(quiere, cartas.ParadasHoy + 1);
                }
                else if (s == SucesoValdara.NocheFuera)
                {
                    Suma("noche_fuera (día " + cartas.Dia + ")", contar);
                    if (!cartas.NocheFuera) fallos.Add(donde + ": se hace de noche fuera y no queda noche_fuera");
                    vuelve = true;
                }
            }
            if (cartas.ParadasHoy >= quiere && !dv.CampanaSonada) vuelve = true;       // se vuelve con luz, sin apurar
            if (dv.EsDeNoche) vuelve = true;
        }
        if (dv.Luz < 0f || dv.Luz > 1f) fallos.Add(donde + ": luz fuera de rango");
        if (cartas.ParadasHoy > datos.paradasConLuz && !cartas.NocheFuera) fallos.Add(donde + ": cuatro paradas y no queda noche_fuera");
        if (cartas.ParadasHoy < datos.paradasConLuz && cartas.NocheFuera) fallos.Add(donde + ": noche_fuera sin haber apurado la luz");
        traza.Append("P").Append(cartas.ParadasHoy).Append(cartas.NocheFuera ? "N " : " ");
        Suma("paradas del día: " + Math.Min(cartas.ParadasHoy, 5), contar);
        Viaje(cartas, viaje, "vuelta", azar, traza, donde, contar);
        return tarde;
    }

    static void Viaje(CartasCabana cartas, DatosViaje viaje, string sentido, Random azar, StringBuilder traza, string donde, bool contar)
    {
        var plan = GuionViaje.Componer(viaje, cartas.Cumple, cartas.Semilla, cartas.Dia, cartas.Niebla, sentido);
        if (plan.duracion < viaje.duracionMin - 0.01f || plan.duracion > viaje.duracionMax + 0.01f)
            fallos.Add(donde + ": viaje de " + sentido + " de " + plan.duracion.ToString("0.00") + " s");
        // A veces va alguien al lado (lo pondrá el diálogo que le suba a la furgoneta): bandera viaja_<vecino>.
        string[] quien = { "fred", "pilar", "matias", "elena" };
        string lleva = azar.Next(4) == 0 ? quien[azar.Next(quien.Length)] : null;
        if (lleva != null) cartas.Aplicar("bandera:viaja_" + lleva);
        var eventos = cartas.DelViaje(sentido);
        if (eventos.Count > cartas.datos.maxEventosViaje + 1) fallos.Add(donde + ": demasiados eventos en el negro");
        if (sentido == "vuelta" && cartas.Dia == 3 && !eventos.Exists(f => f.id == "furgo_control")) fallos.Add(donde + ": el sábado, a la vuelta, falta el control");
        foreach (var f in eventos)
        {
            if (viaje.Senal(Texto.De(f.sonido)) == null) fallos.Add(donde + ": el evento " + f.id + " no tiene señal de sonido en viaje.json");
            Evento(cartas, f, sentido, azar, traza, donde, contar);
        }
        if (lleva != null) cartas.Aplicar("bandera:!viaja_" + lleva);
        traza.Append(sentido[0]).Append(plan.duracion.ToString("0.0")).Append(' ');
    }

    // ------------------------------------------------------------------ Carga

    static string BuscarRaiz()
    {
        string d = Directory.GetCurrentDirectory();
        while (d != null && !Directory.Exists(Path.Combine(d, "Assets", "Resources", "Cartas"))) d = Path.GetDirectoryName(d);
        if (d == null) throw new Exception("No se encuentra Assets/Resources/Cartas desde " + Directory.GetCurrentDirectory());
        return d;
    }

    static CatalogoPartida Cargar(string raiz)
    {
        var cat = new CatalogoPartida();
        string cartas = Path.Combine(raiz, "Assets", "Resources", "Cartas");
        foreach (string f in Directory.GetFiles(cartas, "*.json").OrderBy(x => x, StringComparer.Ordinal))
        {
            string nombre = Path.GetFileNameWithoutExtension(f);
            if (nombre == "_motor") { cat.PonerMotor(JsonSerializer.Deserialize<DatosMotor>(File.ReadAllText(f), Opciones), nombre); continue; }
            if (nombre.StartsWith("_")) continue;
            cat.AgregarCarta(JsonSerializer.Deserialize<CartaDatos>(File.ReadAllText(f), Opciones), nombre);
        }
        foreach (string f in Directory.GetFiles(Path.Combine(raiz, "Assets", "Resources", "Vecinos"), "*.json").OrderBy(x => x, StringComparer.Ordinal))
            cat.AgregarVecino(JsonSerializer.Deserialize<VecinoDatos>(File.ReadAllText(f), Opciones), Path.GetFileNameWithoutExtension(f));
        cat.Ordenar();
        return cat;
    }
    /// <summary>Lo del apartado 4 de CARTAS_SOFIA.md y la hoja de PASADO_DANIEL.md, sobre un estado real del motor.</summary>
    static List<string> ProbarEscritorio(DatosEscritorio esc, DatosCabana datos, CatalogoPartida cat)
    {
        var l = new List<string>();
        var e = EstadoPartida.Nueva(cat.Reglas, cat.vecinos, 7);
        void Aplicar(IEnumerable<string> efectos) { foreach (string x in efectos ?? new List<string>()) PuenteGramatica.Aplicar(e, x, datos); }
        bool Bandera(string b) => e.Bandera(b);
        int animo0 = e.Medida("animo");
        Aplicar(esc.Carta("carta_sofia_4").efectos);
        Aplicar(esc.Carta("carta_sofia_4").efectos);
        if (e.Medida("animo") != animo0 - 1) l.Add("leer dos veces la carta 4 debe bajar el ánimo una sola vez (" + animo0 + " → " + e.Medida("animo") + ")");
        var linea = esc.diario[0];
        if (PuenteGramatica.CumpleTodas(e, linea.condiciones, datos)) l.Add("la línea del diario sale sin haber leído las tres cartas");
        Aplicar(esc.Carta("carta_sofia_1").efectos);
        Aplicar(esc.Carta("carta_sofia_3").efectos);
        if (!PuenteGramatica.CumpleTodas(e, linea.condiciones, datos)) l.Add("con las tres cartas leídas no sale la línea del diario");
        var casete = esc.Cosa("casete").opciones[0];
        int animo1 = e.Medida("animo");
        Aplicar(casete.efectos); Aplicar(casete.efectos);
        if (e.Medida("animo") != animo1 + 1 || !Bandera("oyo_cinta")) l.Add("la casete debe subir el ánimo solo la primera vez");
        string vacia = esc.HojaCosas(Bandera);
        if (vacia.Split(new[] { "\n\n" }, StringSplitOptions.None).Count(r => r == esc.cosasVacio) != 10) l.Add("«Cosas que no cuento» no empieza con diez renglones en blanco");
        foreach (var c in esc.cosas) if (string.IsNullOrEmpty(c.lee) && Lista.Vacia(c.opciones)) Aplicar(c.efectos);
        string llena = esc.HojaCosas(Bandera);
        if (llena.Contains(esc.cosasVacio)) l.Add("mirando los diez objetos queda algún renglón en blanco: " + llena.Replace("\n\n", " | "));
        return l;
    }

}
