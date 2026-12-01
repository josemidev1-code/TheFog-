using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using TheFog.Partida;

// Hilo caminos: caminos a los finales.
//   - Qué final sale en las partidas simuladas, por tipo de jugador.
//   - Por cuántas RUTAS de decisiones se llega a cada final. Una ruta es «qué decisión puso cada bandera que decide
//     ese final» (y, si el final exige una medida, qué decisiones la subieron).
//   - Análisis estático: qué exige cada final, si hoy hay algo que lo pueda producir y qué banderas no pone nadie.
//   - Eco: banderas que se ponen y nadie lee, y banderas que se leen y nadie pone.
public static class Rutas
{
    static string Pct(double n, double total) { return (100.0 * n / Math.Max(1, total)).ToString("0.0") + " %"; }

    /// <summary>Quién pone cada bandera, quién mueve cada medida y quién lee cada bandera, en todos los datos del juego.</summary>
    public class Mapa
    {
        public readonly Dictionary<string, List<string>> ponen = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        public readonly Dictionary<string, List<string>> quitan = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        public readonly Dictionary<string, List<string>> suben = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        public readonly Dictionary<string, List<string>> leen = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        static void Suma(Dictionary<string, List<string>> d, string clave, string quien)
        {
            List<string> l;
            if (!d.TryGetValue(clave, out l)) d[clave] = l = new List<string>();
            if (!l.Contains(quien)) l.Add(quien);
        }

        public void Efecto(string efecto, string quien)
        {
            foreach (string c in CondicionesDeEfecto(efecto)) Condicion(c, quien + " (si)");
            foreach (var e in Desenvuelve(efecto))
            {
                if (e.tipo == Gramatica.TipoEfecto.Bandera) Suma(e.quitar ? quitan : ponen, e.nombre, quien);
                else if (e.tipo == Gramatica.TipoEfecto.Medida && e.signo == '+' && e.numero > 0) Suma(suben, e.nombre, quien);
                else if (e.tipo == Gramatica.TipoEfecto.Medida && e.signo == '=') Suma(suben, e.nombre, quien);
            }
        }

        public void Condicion(string condicion, string quien)
        {
            foreach (string b in BanderasLeidas(condicion)) Suma(leen, b, quien);
        }

        public int Productores(string bandera) { List<string> l; return ponen.TryGetValue(bandera, out l) ? l.Count : 0; }
        public List<string> QuienPone(string bandera) { List<string> l; return ponen.TryGetValue(bandera, out l) ? l : new List<string>(); }
        public List<string> QuienSube(string medida) { List<string> l; return suben.TryGetValue(medida, out l) ? l : new List<string>(); }
    }

    /// <summary>El efecto leído, traducido a lo que deja en el estado: un «si(…):…» da lo de dentro; una pieza, su
    /// bandera sabe_… y un punto de verdad; un testigo, sus banderas.</summary>
    public static List<Gramatica.Efecto> Desenvuelve(string efecto)
    {
        var l = new List<Gramatica.Efecto>();
        Gramatica.Efecto e; string error;
        if (!Gramatica.LeerEfecto(efecto, out e, out error)) return l;
        switch (e.tipo)
        {
            case Gramatica.TipoEfecto.Si: l.AddRange(Desenvuelve(e.valor)); break;
            case Gramatica.TipoEfecto.Pieza:
                l.Add(new Gramatica.Efecto { tipo = Gramatica.TipoEfecto.Bandera, nombre = "sabe_" + e.nombre });
                l.Add(new Gramatica.Efecto { tipo = Gramatica.TipoEfecto.Medida, nombre = "verdad", signo = '+', numero = 1 });
                break;
            case Gramatica.TipoEfecto.Testigo:
                foreach (string cola in new[] { "", "_alguien", "_infectado" })
                    l.Add(new Gramatica.Efecto { tipo = Gramatica.TipoEfecto.Bandera, nombre = "testigo_" + e.nombre + cola });
                break;
            default: l.Add(e); break;
        }
        return l;
    }

    /// <summary>Condiciones que van dentro de un efecto («si(…):…»).</summary>
    public static List<string> CondicionesDeEfecto(string efecto)
    {
        var l = new List<string>();
        Gramatica.Efecto e; string error;
        if (Gramatica.LeerEfecto(efecto, out e, out error) && e.tipo == Gramatica.TipoEfecto.Si) { l.Add(e.nombre); l.AddRange(CondicionesDeEfecto(e.valor)); }
        return l;
    }

    /// <summary>Banderas que mira una condición (también las que hay detrás de pieza, testigo y rasgo).</summary>
    public static List<string> BanderasLeidas(string condicion)
    {
        var l = new List<string>();
        List<Gramatica.Condicion[]> alternativas; string error;
        if (!Gramatica.LeerExpresion(condicion, out alternativas, out error)) return l;
        foreach (var juntas in alternativas)
            foreach (var c in juntas)
                switch (c.tipo)
                {
                    case Gramatica.TipoCondicion.Bandera: l.Add(c.nombre); break;
                    case Gramatica.TipoCondicion.Pieza: l.Add("sabe_" + c.nombre); break;
                    case Gramatica.TipoCondicion.Testigo: l.Add("testigo_" + c.nombre + (string.IsNullOrEmpty(c.valor) ? "" : "_" + c.valor)); break;
                    case Gramatica.TipoCondicion.Rasgo: l.Add("rasgo_" + c.nombre + "_" + c.valor); break;
                }
        return l;
    }

    public static Mapa Recorre(CatalogoPartida cat, string raiz)
    {
        var m = new Mapa();
        foreach (var c in cat.cartas)
        {
            foreach (string s in Lista.De(c.condiciones)) m.Condicion(s, "carta " + c.id);
            foreach (var mo in Lista.De(c.modificadores)) foreach (string s in Lista.De(mo.condiciones)) m.Condicion(s, "carta " + c.id + " (peso)");
            foreach (var ma in Lista.De(c.matices)) foreach (string s in Lista.De(ma.condiciones)) m.Condicion(s, "carta " + c.id + " (matiz)");
            for (int i = 0; i < Lista.De(c.opciones).Count; i++)
            {
                var o = c.opciones[i];
                string quien = "carta " + c.id + ":" + i + " «" + o.texto + "»";
                foreach (string s in Lista.De(o.condiciones)) m.Condicion(s, "carta " + c.id + " (opción)");
                foreach (string s in Lista.De(o.efectos)) m.Efecto(s, quien);
            }
            RecorreExtras(m, c);
        }
        foreach (var v in cat.vecinos)
        {
            foreach (string s in Lista.De(v.efectosAbrir)) m.Efecto(s, "puerta: abrir a " + v.id);
            foreach (string s in Lista.De(v.efectosManta)) m.Efecto(s, "puerta: manta a " + v.id);
            foreach (string s in Lista.De(v.efectosNoAbrir)) m.Efecto(s, "puerta: no abrir a " + v.id);
            foreach (var se in Lista.De(v.senales))
            {
                if (se.comprobar == null) continue;
                foreach (string s in Lista.De(se.comprobar.condiciones)) m.Condicion(s, "puerta: comprobar a " + v.id);
                foreach (string s in Lista.De(se.comprobar.coste)) m.Efecto(s, "puerta: comprobar a " + v.id);
            }
        }
        // Lo que pone y lee el motor por su cuenta (MotorPartida.ResolverMadrugada, PuertaNoche).
        foreach (string b in new[] { "torre_sin_corriente", "torre_se_paro", "paso_hambre", "hubo_incidente", "daniel_pierna", "daniel_no_fiable", "animo_muy_bajo" })
            m.Efecto("bandera:" + b, "motor (madrugada)");
        foreach (var v in cat.vecinos)
            foreach (string pre in new[] { "incidente_", "se_fue_", "quieto_en_niebla_" })
                m.Efecto("bandera:" + pre + v.id, "motor (madrugada)");
        foreach (var b in MotorPone(cat)) m.Efecto("bandera:" + b.Key, b.Value);
        foreach (string b in new[] { "torre_sin_corriente", "daniel_pierna" }) m.Condicion("bandera:" + b, "motor");
        foreach (var v in cat.vecinos) m.Condicion("bandera:no_viene_" + v.id, "motor (puerta)");
        if (!Texto.Vacio(cat.Reglas.banderaVisitanteExtra)) m.Condicion("bandera:" + cat.Reglas.banderaVisitanteExtra, "motor (puerta)");
        foreach (var d in Lista.De(cat.memoria.derivadas))
            if (d != null) foreach (string s in Lista.De(d.condiciones)) m.Condicion(s, "derivada " + d.bandera);

        // El resto de datos del juego: diálogos, integración, finales (umbral), y lo que traigan otros hilos.
        string recursos = Path.Combine(raiz, "Assets", "Resources");
        foreach (string f in Directory.GetFiles(recursos, "*.json", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal))
        {
            string rel = f.Substring(recursos.Length + 1).Replace('\\', '/');
            if (rel.StartsWith("Cartas/") || rel.StartsWith("Vecinos/")) continue;
            try
            {
                using (var doc = JsonDocument.Parse(File.ReadAllText(f))) Camina(doc.RootElement, "", rel, m);
            }
            catch (JsonException) { }
        }
        return m;
    }

    /// <summary>Banderas que pone el motor con las extensiones del hilo caminos: la memoria de la puerta por vecino,
    /// la cuarta parada, los rasgos de semilla y las banderas derivadas de Cartas/_memoria.json.</summary>
    static IEnumerable<KeyValuePair<string, string>> MotorPone(CatalogoPartida cat)
    {
        foreach (var v in cat.vecinos)
        {
            yield return new KeyValuePair<string, string>(v.id + "_acogido", "puerta: abrir a " + v.id);
            yield return new KeyValuePair<string, string>(v.id + "_manta", "puerta: manta a " + v.id);
            yield return new KeyValuePair<string, string>(v.id + "_fuera", "puerta: no abrir a " + v.id);
        }
        yield return new KeyValuePair<string, string>(EstadoPartida.BanderaNocheFuera, "motor (cuarta parada del día)");
        foreach (var r in Lista.De(cat.memoria.rasgos))
            if (r != null && r.activo)
                foreach (var v in Lista.De(r.valores))
                    if (v != null) yield return new KeyValuePair<string, string>("rasgo_" + r.id + "_" + v.valor, "semilla");
        foreach (var d in Lista.De(cat.memoria.derivadas))
            if (d != null && !Texto.Vacio(d.bandera))
                yield return new KeyValuePair<string, string>(d.bandera, "derivada: " + string.Join(" y ", Lista.De(d.condiciones)));
    }

    /// <summary>Campos de carta que añade el hilo caminos: variantes de carta, visibleSi y variantes de opción.</summary>
    static void RecorreExtras(Mapa m, CartaDatos c)
    {
        Action<OpcionCarta, string> opcion = (o, quien) =>
        {
            foreach (string s in Lista.De(o.visibleSi)) m.Condicion(s, "carta " + c.id + " (opción visible)");
            foreach (var v in Lista.De(o.variantes))
            {
                if (v == null) continue;
                foreach (string s in Lista.De(v.condiciones)) m.Condicion(s, "carta " + c.id + " (variante de opción)");
                foreach (string s in Lista.De(v.efectos)) m.Efecto(s, quien);
            }
        };
        for (int i = 0; i < Lista.De(c.opciones).Count; i++) opcion(c.opciones[i], "carta " + c.id + ":" + i + " «" + c.opciones[i].texto + "»");
        int n = 0;
        foreach (var v in Lista.De(c.variantes))
        {
            n++;
            if (v == null) continue;
            foreach (string s in Lista.De(v.condiciones)) m.Condicion(s, "carta " + c.id + " (variante)");
            foreach (var ma in Lista.De(v.matices)) foreach (string s in Lista.De(ma.condiciones)) m.Condicion(s, "carta " + c.id + " (matiz)");
            for (int i = 0; i < Lista.De(v.opciones).Count; i++)
            {
                var o = v.opciones[i];
                string quien = "carta " + c.id + " (variante " + n + "):" + i + " «" + o.texto + "»";
                foreach (string s in Lista.De(o.condiciones)) m.Condicion(s, "carta " + c.id + " (opción)");
                foreach (string s in Lista.De(o.efectos)) m.Efecto(s, quien);
                opcion(o, quien);
            }
        }
    }

    /// <summary>
    /// Valida con el validador del motor las condiciones y los efectos de los demás datos del juego (diálogos,
    /// integración, finales y lo que traigan otros hilos). No se da por error del simulador: son datos de otros hilos;
    /// se listan para que nadie escriba contra una gramática que el motor no entiende.
    /// No se miran «contexto:» (solo de los diálogos) ni «desenlace:» y «final:» (solo de los finales).
    /// </summary>
    public static void ValidaOtrosDatos(CatalogoPartida cat, string raiz)
    {
        string recursos = Path.Combine(raiz, "Assets", "Resources");
        int leidas = 0;
        var malas = new List<string>();
        foreach (string f in Directory.GetFiles(recursos, "*.json", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal))
        {
            string rel = f.Substring(recursos.Length + 1).Replace('\\', '/');
            if (rel.StartsWith("Cartas/") || rel.StartsWith("Vecinos/")) continue;
            var cadenas = new List<KeyValuePair<bool, string>>();
            try
            {
                using (var doc = JsonDocument.Parse(File.ReadAllText(f))) Recoge(doc.RootElement, "", cadenas);
            }
            catch (JsonException) { continue; }
            foreach (var c in cadenas)
            {
                string s = (c.Value ?? "").Trim();
                string cuerpo = s.StartsWith("!") ? s.Substring(1) : s;
                if (s.Length == 0 || cuerpo.StartsWith("contexto:") || cuerpo.StartsWith("desenlace:") || cuerpo.StartsWith("final:")) continue;
                leidas++;
                string error = c.Key ? cat.ErrorDeEfecto(s) : cat.ErrorDeCondicion(s);
                if (error != null) malas.Add(rel + ": " + (c.Key ? "efecto" : "condición") + " «" + s + "» → " + error);
            }
        }
        Console.WriteLine($"== Otros datos (diálogos, integración, finales…): {leidas} condiciones y efectos leídos con la gramática del motor, {malas.Distinct().Count()} no válidos");
        foreach (string x in malas.Distinct().Take(25)) Console.WriteLine("   AVISO " + x);
    }

    static void Recoge(JsonElement e, string clave, List<KeyValuePair<bool, string>> cadenas)
    {
        switch (e.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var p in e.EnumerateObject()) Recoge(p.Value, p.Name, cadenas);
                break;
            case JsonValueKind.Array:
                string k = clave.ToLowerInvariant();
                bool efectos = k.Contains("efecto") || k.Contains("coste");
                bool condiciones = k.Contains("condicion") || k == "todas";
                foreach (var x in e.EnumerateArray())
                {
                    if (x.ValueKind == JsonValueKind.String) { if (efectos || condiciones) cadenas.Add(new KeyValuePair<bool, string>(efectos, x.GetString())); }
                    else Recoge(x, clave, cadenas);
                }
                break;
        }
    }

    static void Camina(JsonElement e, string clave, string archivo, Mapa m)
    {
        switch (e.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var p in e.EnumerateObject()) Camina(p.Value, p.Name, archivo, m);
                break;
            case JsonValueKind.Array:
                string k = clave.ToLowerInvariant();
                bool efectos = k.Contains("efecto") || k.Contains("coste");
                bool condiciones = k.Contains("condicion") || k == "todas";
                foreach (var x in e.EnumerateArray())
                {
                    if (x.ValueKind == JsonValueKind.String)
                    {
                        if (efectos) m.Efecto(x.GetString(), archivo);
                        else if (condiciones) m.Condicion(x.GetString(), archivo);
                    }
                    else Camina(x, clave, archivo, m);
                }
                break;
        }
    }

    // ------------------------------------------------------------ Informe

    public static void Informe(CatalogoPartida cat, Finales fin, string raiz, List<KeyValuePair<string, List<Programa.Resultado>>> porJugador)
    {
        var mapa = Recorre(cat, raiz);
        var todas = porJugador.SelectMany(k => k.Value).ToList();
        int n = porJugador[0].Value.Count;

        Console.WriteLine("\n==================================================================");
        Console.WriteLine("== FINALES Y RUTAS (hilo caminos) · condiciones de " + fin.origen);
        Console.WriteLine("==================================================================");

        // ---------------------------------------------------------------- 1. Qué final sale
        Console.WriteLine($"\n-- 1. Qué final sale, por tipo de jugador ({n} partidas cada uno; el final se elige con el estado del lunes 16):");
        Console.WriteLine("   final  " + "nombre".PadRight(26) + string.Join("", porJugador.Select(k => k.Key.PadLeft(11))));
        var filas = fin.TodosLosFinales().Select(f => new KeyValuePair<string, string>(f.id, f.nombre)).ToList();
        foreach (var p in fin.datos.perdiciones ?? new PerdicionDatos[0]) filas.Add(new KeyValuePair<string, string>(p.id, p.nombre + " (perdición)"));
        foreach (var f in filas)
            Console.WriteLine("   " + f.Key.PadRight(6) + " " + Corta(f.Value, 25).PadRight(26) + string.Join("", porJugador.Select(k => Pct(k.Value.Count(r => r.final == f.Key), k.Value.Count).PadLeft(11))));
        var alcanzados = todas.Where(r => r.final != null).Select(r => r.final).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
        int veinte = fin.TodosLosFinales().Count();
        Console.WriteLine($"   Finales alcanzados entre todos los jugadores: {alcanzados.Count(x => !x.StartsWith("P"))} de {veinte} ({string.Join(", ", alcanzados)})");

        // ---------------------------------------------------------------- 2. Rutas
        var estatico = fin.AnalisisEstatico(b => mapa.Productores(b) > 0, m =>
        {
            var v = todas.Select(r => r.medidaFinal.TryGetValue(m, out int x) ? x : 0).ToList();
            return new KeyValuePair<int, int>(v.Min(), v.Max());
        });
        var decisivas = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var q in estatico) { foreach (string b in q.siempreCiertas) decisivas.Add(b); foreach (string b in q.siempreFalsas) decisivas.Add(b); }
        foreach (var d in fin.datos.desenlaces)
        {
            foreach (var al in d.alternativas ?? new AlternativaDatos[0]) foreach (string s in al.todas ?? new string[0]) foreach (string b in BanderasLeidas(s)) decisivas.Add(b);
            foreach (var f in d.finales ?? new FinalDatos[0]) foreach (string s in f.condiciones ?? new string[0]) foreach (string b in BanderasLeidas(s)) decisivas.Add(b);
        }

        Console.WriteLine($"\n-- 2. Rutas por final (todas las partidas simuladas juntas: {todas.Count}).");
        Console.WriteLine("   Ruta = qué decisión puso cada bandera de las que deciden el final (" + string.Join(", ", decisivas) + ")");
        Console.WriteLine("   y, si el final exige una medida, qué decisiones la subieron (ruta amplia).");
        Console.WriteLine("   final  partidas   rutas  rutas amplias  ¿la decide una sola decisión?");
        int conTres = 0, conUnaODos = 0, sinNinguna = 0;
        foreach (var q in estatico)
        {
            var suyas = todas.Where(r => r.final == q.final).ToList();
            if (suyas.Count == 0) { sinNinguna++; Console.WriteLine($"   {q.final,-6} {0,8}       0              0  no se alcanza en la simulación"); continue; }
            var medidas = q.medidas.Select(x => x.Split(' ')[0]).ToList();
            // Solo cuentan las banderas que ESTE final mira en positivo: las que exige, las de las alternativas de su
            // desenlace y las de su variante. Lo demás (que Fred se fuera, en un final que no pregunta por Fred) no es ruta.
            var suyasBanderas = new SortedSet<string>(q.siempreCiertas, StringComparer.Ordinal);
            var desenlace = fin.DesenlaceDe(q.final);
            foreach (var al in desenlace.alternativas ?? new AlternativaDatos[0]) foreach (string s in al.todas ?? new string[0]) if (!s.TrimStart().StartsWith("!")) foreach (string b in BanderasLeidas(s)) suyasBanderas.Add(b);
            foreach (var f in desenlace.finales ?? new FinalDatos[0]) if (f.id == q.final) foreach (string s in f.condiciones ?? new string[0]) if (!s.TrimStart().StartsWith("!")) foreach (string b in BanderasLeidas(s)) suyasBanderas.Add(b);
            var estrictas = suyas.GroupBy(r => Ruta(r, suyasBanderas, null)).OrderByDescending(g => g.Count()).ToList();
            var amplias = suyas.Select(r => Ruta(r, suyasBanderas, medidas)).Distinct().Count();
            if (estrictas.Count >= 3) conTres++; else conUnaODos++;
            var unicas = new List<string>();
            foreach (string b in suyasBanderas)
            {
                if (!suyas.All(r => r.banderasFin.Contains(b))) continue;
                var fuentes = suyas.Select(r => r.origen.TryGetValue(b, out string o) ? o : "(derivada del estado)").Distinct().ToList();
                if (fuentes.Count == 1) unicas.Add(b + " ← " + fuentes[0]);
            }
            string aviso = estrictas.Count == 1 && estrictas[0].Key.Length == 0
                ? "ninguna: es el final por defecto, nada lo abre ni lo cierra"
                : (unicas.Count > 0 ? "SÍ: " + string.Join("; ", unicas) : "no");
            Console.WriteLine($"   {q.final,-6} {suyas.Count,8} {estrictas.Count,7} {amplias,14}  {aviso}");
            foreach (var g in estrictas.Take(3))
                if (g.Key.Length > 0) Console.WriteLine($"            {Pct(g.Count(), suyas.Count),7}  {Corta(g.Key, 150)}");
        }
        Console.WriteLine($"   RESUMEN: finales con 3 rutas o más: {conTres} de {veinte} · con 1 o 2: {conUnaODos} · sin ninguna: {sinNinguna}");

        // ---------------------------------------------------------------- 3. Estático
        Console.WriteLine("\n-- 3. Qué exige cada final (contando que no gane antes otro de más prioridad) y si hoy hay quien lo produzca:");
        foreach (var q in estatico)
        {
            string exige = q.siempreCiertas.Count > 0 ? string.Join(", ", q.siempreCiertas.Select(b => b + "[" + mapa.Productores(b) + "]")) : "—";
            string impide = q.siempreFalsas.Count > 0 ? string.Join(", ", q.siempreFalsas) : "—";
            string medidas = q.medidas.Count > 0 ? string.Join(", ", q.medidas) : "—";
            string veredicto = q.combinaciones == 0 ? "IMPOSIBLE (ninguna combinación de banderas lo da)"
                : (q.alcanzable ? "se puede producir" : "INALCANZABLE HOY" + (q.faltan.Count > 0 ? ": nadie pone " + string.Join(", ", q.faltan) : ": ninguna combinación producible"));
            Console.WriteLine($"   {q.final,-4} {Corta("«" + q.nombre + "»", 28),-28} exige: {exige} · sin: {impide} · medidas: {medidas}");
            Console.WriteLine($"        → {veredicto}");
        }
        Console.WriteLine("   (entre corchetes, cuántas decisiones o sucesos distintos pueden poner esa bandera hoy; 0 = nadie)");
        Console.WriteLine($"   RESUMEN ESTÁTICO: se pueden producir {estatico.Count(q => q.alcanzable)} de {veinte}; inalcanzables hoy {estatico.Count(q => !q.alcanzable)}");

        // ---------------------------------------------------------------- 4. Banderas y medidas de los finales
        Console.WriteLine("\n-- 4. Lo que leen los finales (desenlaces, variantes, perdición, umbral, cintas, epílogo) y quién lo pone hoy:");
        var atomos = fin.Atomos();
        foreach (var a in atomos.Values.Where(x => x.bandera != null).OrderBy(x => mapa.Productores(x.bandera)).ThenBy(x => x.bandera, StringComparer.Ordinal))
        {
            var quien = mapa.QuienPone(a.bandera);
            string lista = quien.Count == 0 ? "NADIE LA PONE" : string.Join(" | ", quien.Take(4).Select(x => Corta(x, 60))) + (quien.Count > 4 ? " (+" + (quien.Count - 4) + ")" : "");
            Console.WriteLine($"   {a.bandera,-30} [{quien.Count}] leída en: {string.Join(", ", a.dondeSeLee)}");
            Console.WriteLine($"        ← {lista}");
        }
        foreach (var a in atomos.Values.Where(x => x.medida != null).OrderBy(x => x.medida, StringComparer.Ordinal))
        {
            string extra = "";
            if (a.medida.StartsWith("medida:"))
            {
                string m = a.medida.Substring(7);
                var v = todas.Select(r => r.medidaFinal.TryGetValue(m, out int x) ? x : 0).ToList();
                extra = $" · la suben {mapa.QuienSube(m).Count} decisiones o sucesos · en la simulación acaba entre {v.Min()} y {v.Max()} (media {v.Average():0.0})";
            }
            Console.WriteLine($"   {a.medida,-30} condiciones: {string.Join("  ", a.textos)}{extra}");
        }
        var sinProductor = atomos.Values.Where(x => x.bandera != null && mapa.Productores(x.bandera) == 0).Select(x => x.bandera).ToList();
        Console.WriteLine($"   RESUMEN: los finales leen {atomos.Values.Count(x => x.bandera != null)} banderas; {sinProductor.Count} no las pone nadie.");

        // ---------------------------------------------------------------- 5. Perdición y umbral
        Console.WriteLine("\n-- 5. Perdición y umbral:");
        foreach (var p in fin.datos.perdiciones ?? new PerdicionDatos[0])
            Console.WriteLine($"   {p.id} «{p.nombre}»: " + string.Join(" · ", porJugador.Select(k => k.Key + " " + Pct(k.Value.Count(r => r.perdicion == p.id), k.Value.Count)))
                              + (p.id == "P4" ? "  (solo sale de la escena del umbral; no se simula la decisión)" : ""));
        Console.WriteLine("   Noches en que la escena del umbral podría aparecer (alguna vez en la partida): " + string.Join(" · ", porJugador.Select(k => k.Key + " " + Pct(k.Value.Count(r => r.umbralPosible), k.Value.Count))));

        // ---------------------------------------------------------------- 6. Epílogo
        Console.WriteLine("\n-- 6. Tarjetas de epílogo (una por personaje; gana la primera que cumple):");
        foreach (var p in fin.datos.epilogo ?? new PersonajeDatos[0])
        {
            int total = (p.tarjetas ?? new TarjetaDatos[0]).Length;
            var vistas = new SortedDictionary<int, int>();
            foreach (var r in todas)
            {
                foreach (string t in r.tarjetas.Split(','))
                    if (t.StartsWith(p.id) && int.TryParse(t.Substring(p.id.Length), out int i)) { vistas.TryGetValue(i, out int c); vistas[i] = c + 1; }
            }
            Console.WriteLine($"   {p.id,-8} {vistas.Count(k => k.Key >= 0)} de {total} tarjetas alcanzadas → " + string.Join(", ", vistas.Select(k => "#" + k.Key + " " + Pct(k.Value, todas.Count))));
        }
        Console.WriteLine($"   Combinaciones distintas de final + tarjetas vistas: {todas.Select(r => r.final + "/" + r.tarjetas).Distinct().Count()}");

        // ---------------------------------------------------------------- Medidas que piden los desenlaces según el guion
        Console.WriteLine("\n-- 7. Las medidas de las que el guion maestro (apartado 8) hace depender los desenlaces: en cuántas partidas se llega a cada valor");
        Console.WriteLine("   (jugador al azar; sirve para poner los umbrales de la última noche sin que una sola decisión los cruce)");
        var alAzar = porJugador[0].Value;
        Console.WriteLine("   medida             fuentes   ≥1      ≥2      ≥3      ≥4      ≥5      ≥6      ≥7      ≥8     media por jugador (" + string.Join(" / ", porJugador.Select(k => k.Key)) + ")");
        foreach (string m in new[] { "verdad", "pueblo", "lealtad_vertice", "lealtad_gobierno", "lealtad_pueblo", "fred", "elena", "exposicion" })
        {
            string fila = "";
            for (int k = 1; k <= 8; k++) fila += Pct(alAzar.Count(r => r.medidaFinal[m] >= k), alAzar.Count).PadLeft(8);
            Console.WriteLine($"   {m,-17} {mapa.QuienSube(m).Count,6} {fila}     " + string.Join(" / ", porJugador.Select(k => k.Value.Average(r => r.medidaFinal[m]).ToString("0.0"))));
        }
        Console.WriteLine("   Piezas de la verdad reunidas (pieza:<id>), jugador al azar: " + string.Join(" · ", Enumerable.Range(0, 9).Select(k => k + ": " + Pct(alAzar.Count(r => r.piezas.Count == k), alAzar.Count)).Where(x => !x.EndsWith(": 0.0 %"))));
        var porPieza = Lista.De(cat.memoria.piezas).Where(x => x != null).Select(x => x.id + " " + Pct(alAzar.Count(r => r.piezas.Contains(x.id)), alAzar.Count) + " [" + mapa.Productores("sabe_" + x.id) + " caminos escritos]");
        Console.WriteLine("   Cada pieza (partidas en que se consigue y caminos que hoy la dan): " + string.Join(" · ", porPieza));
        Console.WriteLine("   Ánimo: llega a 2 o menos alguna vez: " + string.Join(" · ", porJugador.Select(k => k.Key + " " + Pct(k.Value.Count(r => r.animoMinimo <= 2), k.Value.Count))));
        var contadores = alAzar.SelectMany(r => r.contadoresFin.Keys).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
        Console.WriteLine("   Contadores al acabar (media · máximo), jugador al azar: " + string.Join(" · ", contadores.Select(c => c + " " + alAzar.Average(r => r.contadoresFin.TryGetValue(c, out int v) ? v : 0).ToString("0.0") + "·" + alAzar.Max(r => r.contadoresFin.TryGetValue(c, out int v) ? v : 0))));
        Console.WriteLine("   Hechos con testigo (partidas en que ocurre · con alguien delante · con un infectado delante), jugador al azar: "
                          + string.Join(" · ", Lista.De(cat.memoria.hechos).Where(x => x != null).Select(x => x.id + " " + Pct(alAzar.Count(r => r.banderasFin.Contains("testigo_" + x.id)), alAzar.Count)
                              + "/" + Pct(alAzar.Count(r => r.banderasFin.Contains("testigo_" + x.id + "_alguien")), alAzar.Count) + "/" + Pct(alAzar.Count(r => r.banderasFin.Contains("testigo_" + x.id + "_infectado")), alAzar.Count))));

        // ---------------------------------------------------------------- 8. Eco
        Console.WriteLine("\n-- 8. Eco de las decisiones en los datos (cartas, vecinos, diálogos, integración, finales):");
        var sinEco = mapa.ponen.Keys.Where(b => !mapa.leen.ContainsKey(b)).OrderBy(x => x, StringComparer.Ordinal).ToList();
        var sinPoner = mapa.leen.Keys.Where(b => !mapa.ponen.ContainsKey(b)).OrderBy(x => x, StringComparer.Ordinal).ToList();
        Console.WriteLine($"   Banderas que alguien pone: {mapa.ponen.Count} · que alguien lee: {mapa.leen.Count}");
        Console.WriteLine($"   Se ponen y NADIE las lee ({sinEco.Count}): {string.Join(", ", sinEco)}");
        Console.WriteLine($"   Se leen y NADIE las pone ({sinPoner.Count}): {string.Join(", ", sinPoner)}");
    }

    /// <summary>La ruta de una partida: «bandera←quién la puso» de las banderas decisivas que acabaron puestas.</summary>
    static string Ruta(Programa.Resultado r, IEnumerable<string> decisivas, List<string> medidas)
    {
        var partes = new List<string>();
        foreach (string b in decisivas)
            if (r.banderasFin.Contains(b)) partes.Add(b + "←" + (r.origen.TryGetValue(b, out string o) ? o : "(derivada del estado)"));
        if (medidas != null)
            foreach (string m in medidas)
                if (r.aportes.TryGetValue(m, out var l)) partes.Add(m + "↑{" + string.Join(",", l.Distinct().OrderBy(x => x, StringComparer.Ordinal)) + "}");
        return string.Join(" · ", partes);
    }

    static string Corta(string s, int n) { return s == null ? "" : (s.Length <= n ? s : s.Substring(0, n - 1) + "…"); }
}
