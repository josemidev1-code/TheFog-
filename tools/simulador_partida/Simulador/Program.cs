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
// Hilo caminos: además mide la VARIEDAD (Variedad.cs: huellas de cartas, visitantes y decisiones; qué pone la semilla y
// qué el jugador; cuánto se parecen dos partidas) y los FINALES (Finales.cs y Rutas.cs: qué final sale, por cuántas
// rutas de decisiones, cuáles no se pueden alcanzar y qué banderas faltan).
// Uso (desde tools/simulador_partida):  dotnet run --project Simulador -c Release -- [partidas] [raíz]
//   --traza=<semilla>[:<jugador>]  escribe una partida entera en texto y sale (jugadores: azar, aislado, primera, ultima, cauto, abretodo).
//   --dias=N                       corta la partida en el día N (la demo son 3 días).
public static class Programa
{
    class SerializadorSim : ISerializadorJson
    {
        public static readonly JsonSerializerOptions Opciones = new JsonSerializerOptions { IncludeFields = true, WriteIndented = true };
        public T Leer<T>(string json) where T : class { return JsonSerializer.Deserialize<T>(json, Opciones); }
        public string Escribir(object datos) { return JsonSerializer.Serialize(datos, datos.GetType(), Opciones); }
    }

    static readonly SerializadorSim json = new SerializadorSim();
    static readonly List<string> avisos = new List<string>();
    static Finales finales;

    // Hilo caminos: cobertura de matices, variantes y opciones condicionadas (solo con el jugador al azar).
    static bool midiendoCobertura, trazando;
    public static readonly Dictionary<string, int> cobertura = new Dictionary<string, int>(StringComparer.Ordinal);
    public static readonly Dictionary<string, int> apariciones = new Dictionary<string, int>(StringComparer.Ordinal);
    static void Cubre(string clave, bool si) { cobertura.TryGetValue(clave, out int n); cobertura[clave] = n + (si ? 1 : 0); }

    /// <summary>Cómo decide el jugador simulado.</summary>
    public enum Jugador
    {
        /// <summary>Todo al azar: abre el 45 %, manta el 25 %, deja pasar el tiempo el 15 % de las veces que hay prisa.</summary>
        Azar,
        /// <summary>Cartas al azar; nunca abre ni da mantas.</summary>
        Aislado,
        /// <summary>Siempre la primera opción disponible; abre siempre que puede. Sin azar: toda la variedad es de la semilla.</summary>
        Primera,
        /// <summary>Siempre la última opción disponible (suele ser callar o no hacer nada); nunca abre. Sin azar.</summary>
        Ultima,
        /// <summary>Cartas al azar; en la puerta comprueba lo que puede y solo abre a quien enseña una señal o ninguna.</summary>
        Cauto,
        /// <summary>Cartas al azar; abre a todo el mundo sin mirar.</summary>
        AbreTodo
    }

    static int Main(string[] args)
    {
        var posicionales = args.Where(a => !a.StartsWith("--")).ToList();
        int partidas = posicionales.Count > 0 ? int.Parse(posicionales[0]) : 1000;
        string raiz = posicionales.Count > 1 ? posicionales[1] : BuscarRaiz();
        EstadoPartida.Aviso = s => { lock (avisos) avisos.Add(s); };

        var cat = Cargar(raiz);
        // Hilo caminos: «--traza=<semilla>[:<jugador>]» escribe una partida entera en texto (cartas con su texto efectivo,
        // opciones, lo elegido y su resultado, visitantes, madrugadas) y sale. Jugadores: azar, aislado, primera, ultima, cauto, abretodo.
        string traza = args.FirstOrDefault(a => a.StartsWith("--traza="));
        if (traza != null)
        {
            finales = Finales.Cargar(raiz);
            string[] t = traza.Substring(8).Split(':');
            Jugador j = t.Length > 1 ? (Jugador)Enum.Parse(typeof(Jugador), t[1], true) : Jugador.Azar;
            trazando = true;
            var r = Jugar(cat, int.Parse(t[0]), -1, null, j);
            Console.WriteLine("\n=== FIN · final " + (r.final ?? "?") + " · " + r.huellaCierre);
            Console.WriteLine(r.resumenFinal);
            return 0;
        }
        var errores = cat.Validar();
        Console.WriteLine($"== Datos: {cat.cartas.Count} cartas, {cat.vecinos.Count} vecinos, {errores.Count} errores");
        foreach (var e in errores) Console.WriteLine("   ERROR " + e);
        if (errores.Count > 0) return 1;
        // Hilo caminos: «--dias=N» corta la partida en el día N (la demo son 3). Se pone después de validar: las cartas
        // de los días 4 y 5 siguen siendo válidas, solo que no llegan a salir.
        string dias = args.FirstOrDefault(a => a.StartsWith("--dias="));
        if (dias != null)
        {
            cat.Reglas.dias = Math.Max(1, Math.Min(cat.Reglas.dias, int.Parse(dias.Substring(7))));
            Console.WriteLine($"== PARTIDA CORTADA EN EL DÍA {cat.Reglas.dias} (--dias): los finales no se aplican; valen la variedad y las medidas");
        }

        finales = Finales.Cargar(raiz);

        // Hilo caminos: pruebas de la gramática ampliada (piezas, contadores, si(…), testigos, paradas, rasgos, variantes…).
        int fallosGramatica = PruebasGramatica.Ejecutar(cat, raiz);
        Rutas.ValidaOtrosDatos(cat, raiz);

        var st = new Estadisticas(cat);
        midiendoCobertura = true;
        for (int s = 1; s <= partidas; s++) st.Sumar(Jugar(cat, s, -1, null));
        midiendoCobertura = false;
        st.Informe(partidas);

        // Jugador que se aísla de forma sostenida: nunca abre, nunca da mantas, el resto al azar. El ánimo muy bajo debería salir aquí, no arriba.
        var aislado = new Estadisticas(cat);
        for (int s = 1; s <= partidas; s++) aislado.Sumar(Jugar(cat, s, -1, null, Jugador.Aislado));
        aislado.InformeAnimo(partidas, "Jugador que nunca abre ni da mantas");

        // Hilo caminos: variedad y finales.
        var primera = new List<Resultado>();
        var ultima = new List<Resultado>();
        var cauto = new List<Resultado>();
        var abreTodo = new List<Resultado>();
        for (int s = 1; s <= partidas; s++)
        {
            primera.Add(Jugar(cat, s, -1, null, Jugador.Primera));
            ultima.Add(Jugar(cat, s, -1, null, Jugador.Ultima));
            cauto.Add(Jugar(cat, s, -1, null, Jugador.Cauto));
            abreTodo.Add(Jugar(cat, s, -1, null, Jugador.AbreTodo));
        }
        var mismaSemilla = new List<List<Resultado>>();
        int jugadores = Math.Min(200, partidas);
        foreach (int s in new[] { 3, 17, 101, 512, 907 })
        {
            var l = new List<Resultado>();
            for (int j = 1; j <= jugadores; j++) l.Add(Jugar(cat, s, -1, null, Jugador.Azar, 50000 + j * 31 + s));
            mismaSemilla.Add(l);
        }
        Variedad.Informe(cat, st.Todos, primera, ultima, mismaSemilla);
        InformeCobertura(cat, raiz);

        if (finales != null)
        {
            var porJugador = new List<KeyValuePair<string, List<Resultado>>>
            {
                new KeyValuePair<string, List<Resultado>>("azar", st.Todos),
                new KeyValuePair<string, List<Resultado>>("cauto", cauto),
                new KeyValuePair<string, List<Resultado>>("abre todo", abreTodo),
                new KeyValuePair<string, List<Resultado>>("aislado", aislado.Todos),
                new KeyValuePair<string, List<Resultado>>("primera", primera),
                new KeyValuePair<string, List<Resultado>>("última", ultima),
            };
            Rutas.Informe(cat, finales, raiz, porJugador);
        }
        else Console.WriteLine("\n== FINALES: no encuentro Assets/Resources/Finales/finales.json; no se miden rutas.");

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
        return fallos == 0 && unicos.Count == 0 && fallosGramatica == 0 ? 0 : 2;
    }

    static string BuscarRaiz()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets", "Resources", "Cartas"))) d = d.Parent;
        if (d == null) throw new Exception("No encuentro Assets/Resources/Cartas; pasa la raíz del proyecto como segundo argumento.");
        return d.FullName;
    }

    public static CatalogoPartida Cargar(string raiz)
    {
        var cat = new CatalogoPartida();
        string cartas = Path.Combine(raiz, "Assets", "Resources", "Cartas");
        foreach (var f in Directory.GetFiles(cartas, "*.json", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal))
        {
            string nombre = Path.GetFileNameWithoutExtension(f);
            try
            {
                if (nombre == "_motor") cat.PonerMotor(json.Leer<DatosMotor>(File.ReadAllText(f)), nombre);
                else if (nombre == "_memoria") cat.PonerMemoria(json.Leer<DatosMemoria>(File.ReadAllText(f)), nombre);   // Hilo caminos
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

        // Hilo caminos: huellas de la partida.
        public int semilla;
        public string repartoInicial = "";
        public List<string> rasgos = new List<string>();
        public List<string> secCartas = new List<string>();             // «2t:elena_manuel» (día, inicial de la fase, carta)
        public List<string> secVisitantes = new List<string>();         // «2:remedios»
        public List<string> secVisitantesVistos = new List<string>();   // «2:remedios[tos+olor_tierra]»
        public List<string> secDecisiones = new List<string>();         // «elena_manuel=1», «remedios=abrir»
        public List<string> secVersiones = new List<string>();          // «elena_manuel#1f3a»: la carta con la versión de texto y opciones que tocó
        public Dictionary<string, List<string>> porHueco = new Dictionary<string, List<string>>();   // «2/tarde» -> cartas
        public HashSet<string> vecinosVistos = new HashSet<string>();
        public HashSet<string> textosCarta = new HashSet<string>();
        public int maticesVistos, puntosDecision, decisionesCarta, decisionesPuerta;
        public double log10Arbol;
        public string huellaCierre = "";
        public string HuellaCompleta { get { return string.Join(">", secCartas) + "|" + string.Join(">", secVisitantesVistos) + "|" + string.Join(">", secDecisiones); } }

        // Hilo caminos: finales y rutas.
        public string desenlace, final, perdicion, tarjetas = "";
        public int diaPerdicion;
        public bool umbralPosible;
        public HashSet<string> banderasFin = new HashSet<string>();
        /// <summary>Quién puso cada bandera que sigue puesta (carta:opción, puerta:vecino:acción, motor).</summary>
        public Dictionary<string, string> origen = new Dictionary<string, string>();
        /// <summary>Quién subió cada medida.</summary>
        public Dictionary<string, List<string>> aportes = new Dictionary<string, List<string>>();
        public string contexto = "motor";

        public void Efecto(string efecto)
        {
            Gramatica.Efecto e; string error;
            if (!Gramatica.LeerEfecto(efecto, out e, out error)) return;
            if (e.tipo == Gramatica.TipoEfecto.Bandera)
            {
                if (e.quitar) origen.Remove(e.nombre);
                else if (!origen.ContainsKey(e.nombre)) origen[e.nombre] = contexto;
            }
            else if (e.tipo == Gramatica.TipoEfecto.Medida && e.signo == '+' && e.numero > 0) Aporta(e.nombre);
            else if (e.tipo == Gramatica.TipoEfecto.Pieza)
            {
                // Una pieza solo suma la primera vez: la ruta apunta quién la dio entonces.
                if (!origen.ContainsKey("sabe_" + e.nombre)) { origen["sabe_" + e.nombre] = contexto; Aporta("verdad"); piezas.Add(e.nombre); }
            }
            else if (e.tipo == Gramatica.TipoEfecto.Testigo)
            {
                if (!origen.ContainsKey("testigo_" + e.nombre)) origen["testigo_" + e.nombre] = contexto;
            }
        }

        void Aporta(string medida)
        {
            List<string> l;
            if (!aportes.TryGetValue(medida, out l)) aportes[medida] = l = new List<string>();
            l.Add(contexto);
        }

        public HashSet<string> piezas = new HashSet<string>();
        public Dictionary<string, int> contadoresFin = new Dictionary<string, int>();
    }

    /// <summary>Juega una partida. Cada decisión depende solo de (semillaDecisiones, paso): así se puede repetir tras cargar.
    /// Si corte ≥ 0, en ese paso guarda, pasa el guardado por JSON y sigue en un motor nuevo.
    /// semillaDecisiones distinta de la semilla sirve para medir qué cambia el jugador con la misma partida repartida.</summary>
    static Resultado Jugar(CatalogoPartida cat, int semilla, int corte, SerializadorSim ser, Jugador jugador = Jugador.Azar, int semillaDecisiones = int.MinValue)
    {
        if (semillaDecisiones == int.MinValue) semillaDecisiones = semilla;
        bool aislado = jugador == Jugador.Aislado;
        var r = new Resultado { semilla = semilla };
        var motor = new MotorPartida(cat, EstadoPartida.Nueva(cat.Reglas, cat.vecinos, semilla));
        r.repartoInicial = string.Join(",", motor.Estado.vecinos.Select(v => v.id + "=" + v.estado));
        r.rasgos = motor.Estado.banderas.Where(b => b.StartsWith("rasgo_")).OrderBy(b => b, StringComparer.Ordinal).ToList();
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
            var azar = new Random(semillaDecisiones * 1000003 + paso * 7919);
            paso++;
            foreach (string rec in Gramatica.Recursos) if (rec != "dosis" && motor.Estado.Recurso(rec) == 0) r.agotados.Add(rec);
            r.animoMinimo = Math.Min(r.animoMinimo, motor.Estado.Medida("animo"));

            if (motor.CartaActual != null)
            {
                var c = motor.CartaActual;
                var libres = Enumerable.Range(0, c.opciones.Count).Where(i => motor.Baraja.OpcionDisponible(c.opciones[i])).ToList();
                r.puntosDecision++; r.decisionesCarta++;
                r.log10Arbol += Math.Log10(Math.Max(1, libres.Count));
                if (jugador == Jugador.Primera || jugador == Jugador.Ultima)
                {
                    int i = jugador == Jugador.Primera ? libres[0] : libres[libres.Count - 1];
                    r.contexto = c.id + ":" + i;
                    r.secDecisiones.Add(c.id + "=" + i);
                    motor.ElegirOpcion(i);
                }
                else if (c.presionSegundos > 0 && azar.NextDouble() < 0.15)
                {
                    r.contexto = c.id + ":" + c.opcionPorDefecto;
                    r.secDecisiones.Add(c.id + "=t");
                    motor.AgotarTiempo();
                    r.tiemposAgotados++;
                }
                else
                {
                    int i = libres[azar.Next(libres.Count)];
                    r.contexto = c.id + ":" + i;
                    r.secDecisiones.Add(c.id + "=" + i);
                    motor.ElegirOpcion(i);
                }
            }
            else if (motor.VisitanteActual != null)
            {
                var v = motor.VisitanteActual;
                string id = v.datos.id;
                bool comprueba = jugador == Jugador.Cauto || ((jugador == Jugador.Azar || jugador == Jugador.Aislado) && azar.NextDouble() < 0.5);
                if (comprueba)
                {
                    var posibles = Enumerable.Range(0, v.senales.Count).Where(i => motor.Puerta.PuedeComprobar(v, i)).ToList();
                    if (posibles.Count > 0)
                    {
                        int i = posibles[azar.Next(posibles.Count)];
                        r.contexto = "puerta:" + id + ":comprobar";
                        r.secDecisiones.Add(id + "?" + v.senales[i].senal);
                        motor.Comprobar(i);
                        r.comprobaciones++;
                        continue;
                    }
                }
                bool puedeAbrir = motor.Puerta.PuedeAbrir(v), puedeManta = motor.Puerta.PuedeDarManta(v);
                r.puntosDecision++; r.decisionesPuerta++;
                r.log10Arbol += Math.Log10(1 + (puedeAbrir ? 1 : 0) + (puedeManta ? 1 : 0));
                double t = azar.NextDouble();
                string que;
                switch (jugador)
                {
                    case Jugador.Aislado:
                    case Jugador.Ultima: que = "no_abrir"; break;
                    case Jugador.Primera:
                    case Jugador.AbreTodo: que = puedeAbrir ? "abrir" : (puedeManta ? "manta" : "no_abrir"); break;
                    case Jugador.Cauto: que = v.senales.Count <= 1 && puedeAbrir ? "abrir" : (puedeManta ? "manta" : "no_abrir"); break;
                    default: que = t < 0.45 && puedeAbrir ? "abrir" : (t < 0.70 && puedeManta ? "manta" : "no_abrir"); break;
                }
                r.contexto = "puerta:" + id + ":" + que;
                r.secDecisiones.Add(id + "=" + que);
                if (que == "abrir") { motor.Abrir(); r.abiertos++; }
                else if (que == "manta") motor.DarManta();
                else motor.NoAbrir();
            }
            else
            {
                r.contexto = "motor";
                motor.Continuar();
            }

            // Hilo caminos: finales de perdición (los comprueba quien integre las muertes; aquí solo se mide si se dan).
            // Coordinador, 4/12/2026: también en la partida con carga (corte >= 0). Desde que las perdiciones se dan de verdad,
            // cortar solo la partida entera hacía comparar una partida truncada con otra completa.
            if (finales != null)
            {
                var e2 = motor.Estado;
                if (!r.umbralPosible && e2.fase == "noche" && finales.UmbralPosible(e2.Cumple)) r.umbralPosible = true;
                string p = finales.Perdicion(e2.Cumple);
                if (p != null) { r.perdicion = p; r.diaPerdicion = e2.dia; break; }
            }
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

        foreach (string b in e.banderas) r.banderasFin.Add(b);
        foreach (var k in e.contadores) r.contadoresFin[k.Key] = k.Value;
        if (finales != null)
        {
            if (r.perdicion != null) { r.desenlace = "P"; r.final = r.perdicion; }
            else
            {
                var sel = finales.Elegir(e.Cumple);
                if (sel != null) { r.desenlace = sel.Value.Key; r.final = sel.Value.Value; }
            }
            r.tarjetas = string.Join(",", (finales.datos.epilogo ?? new PersonajeDatos[0]).Select(p => p.id + finales.Tarjeta(p, e.Cumple, r.desenlace, r.final)));
        }
        r.huellaCierre = (r.final ?? "-") + "|idos:" + string.Join("+", e.vecinos.Where(v => v.ido).Select(v => v.id))
                         + "|dentro:" + string.Join("+", e.vecinos.Where(v => v.Dentro).Select(v => v.id))
                         + "|niebla:" + e.niebla + (r.pierna ? "|pierna" : "") + (r.incidente ? "|incidente" : "");
        return r;
    }

    static void Conectar(MotorPartida motor, Resultado r)
    {
        motor.CartaMostrada += c =>
        {
            r.cartas.Add(c.id);
            if (c.alucinacion) r.alucinaciones++;
            var e = motor.Estado;
            r.secCartas.Add(e.dia + e.fase.Substring(0, 1) + ":" + c.id);
            string hueco = e.dia + "/" + e.fase;
            List<string> l;
            if (!r.porHueco.TryGetValue(hueco, out l)) r.porHueco[hueco] = l = new List<string>();
            l.Add(c.id);
            r.maticesVistos += Lista.De(c.matices).Count(m => m != null && !Texto.Vacio(m.texto) && e.CumpleTodas(m.condiciones));
            string version = c.id + "#" + Huella((c.titulo ?? "") + "|" + (motor.CartaActualTexto ?? "") + "|" + string.Join("|", c.opciones.Select(o => o.texto)));
            r.textosCarta.Add(version);
            r.secVersiones.Add(version);
            if (midiendoCobertura) MideCobertura(motor.Catalogo.Carta(c.id), e);
        };
        motor.CartaResuelta += (c, o, t) =>
        {
            r.tipos[c.tipoDecision] = (r.tipos.TryGetValue(c.tipoDecision, out int n) ? n : 0) + 1;
            if (trazando) Console.WriteLine("   → «" + o.texto + "» [" + string.Join(", ", Lista.De(o.efectos)) + "]\n     " + (t ?? "").Replace("\n", "\n     "));
        };
        if (trazando)
        {
            motor.FaseEmpezada += (dia, fase) => Console.WriteLine("\n──────── día " + dia + " · " + fase + " · niebla " + motor.Estado.niebla + " · " + string.Join(" ", Gramatica.Recursos.Select(x => x + "=" + motor.Estado.Recurso(x))));
            motor.CartaMostrada += c =>
            {
                Console.WriteLine("\n■ " + c.id + " — " + c.titulo + " [" + c.tipoDecision + (c.presionSegundos > 0 ? ", " + c.presionSegundos + " s" : "") + "]");
                Console.WriteLine("  " + (motor.CartaActualTexto ?? "").Replace("\n", "\n  "));
                for (int i = 0; i < c.opciones.Count; i++)
                    Console.WriteLine("   " + (i + 1) + ". " + c.opciones[i].texto + (motor.Baraja.OpcionDisponible(c.opciones[i]) ? "" : "  (apagada)"));
            };
            motor.VisitanteEnPuerta += v => Console.WriteLine("\n● PUERTA: " + v.datos.nombre + " (" + v.estado.estado + (v.estado.estado == "infectado" ? ", etapa " + v.estado.Etapa : "") + ") · señales: " + string.Join(", ", v.senales.Select(x => x.senal)));
            motor.PuertaResuelta += (v, t) => Console.WriteLine("   → " + v.decision + ": " + t);
            motor.MadrugadaResuelta += l => { foreach (string x in l) Console.WriteLine("  · " + x); };
        }
        motor.VisitanteEnPuerta += v =>
        {
            r.visitantes++;
            r.vecinosVistos.Add(v.datos.id);
            r.secVisitantes.Add(motor.Estado.dia + ":" + v.datos.id);
            r.secVisitantesVistos.Add(motor.Estado.dia + ":" + v.datos.id + "[" + string.Join("+", v.senales.Select(s => s.senal)) + "]");
        };
        motor.Estado.EfectoAplicado += r.Efecto;
    }

    /// <summary>Huella corta y estable de un texto (FNV-1a), para contar versiones distintas sin guardar el texto.</summary>
    static string Huella(string s)
    {
        uint h = 2166136261;
        foreach (char ch in s) { h ^= ch; h *= 16777619; }
        return h.ToString("x8");
    }

    /// <summary>Hilo caminos: cada vez que sale una carta, qué matices, variantes y opciones condicionadas le tocan.</summary>
    static void MideCobertura(CartaDatos b, EstadoPartida e)
    {
        if (b == null) return;
        apariciones.TryGetValue(b.id, out int n); apariciones[b.id] = n + 1;
        Func<List<string>, string> txt = l => string.Join(" y ", Lista.De(l));
        foreach (var m in Lista.De(b.matices)) Cubre(b.id + " · matiz · " + txt(m.condiciones), e.CumpleTodas(m.condiciones));
        bool ganada = false;
        foreach (var v in Lista.De(b.variantes))
        {
            bool si = !ganada && e.CumpleTodas(v.condiciones);
            Cubre(b.id + " · variante de carta · " + txt(v.condiciones), si);
            if (si) ganada = true;
        }
        foreach (var o in Lista.De(b.opciones))
        {
            if (!Lista.Vacia(o.visibleSi)) Cubre(b.id + " · opción «" + o.texto + "» visible · " + txt(o.visibleSi), e.CumpleTodas(o.visibleSi));
            foreach (var v in Lista.De(o.variantes)) Cubre(b.id + " · opción «" + o.texto + "», variante · " + txt(v.condiciones), e.CumpleTodas(v.condiciones));
        }
    }

    /// <summary>Hilo caminos: qué matices, variantes y opciones condicionadas llegan a salir, y cuáles no pueden todavía.</summary>
    static void InformeCobertura(CatalogoPartida cat, string raiz)
    {
        var mapa = Rutas.Recorre(cat, raiz);
        Console.WriteLine("\n-- 6. Matices, variantes y opciones que dependen del pasado (jugador al azar): de las veces que sale la carta, cuántas le toca cada uno");
        int nunca = 0, sinQuien = 0;
        foreach (var k in cobertura.OrderBy(k => k.Key.Split(new[] { " · " }, StringSplitOptions.None)[0], StringComparer.Ordinal).ThenByDescending(k => k.Value))
        {
            string carta = k.Key.Split(new[] { " · " }, StringSplitOptions.None)[0];
            int veces = apariciones.TryGetValue(carta, out int a) ? a : 0;
            string condiciones = k.Key.Substring(k.Key.LastIndexOf(" · ", StringComparison.Ordinal) + 3);
            var huerfanas = condiciones.Split(new[] { " y " }, StringSplitOptions.None).SelectMany(c => c.TrimStart().StartsWith("!") ? new List<string>() : Rutas.BanderasLeidas(c))
                                       .Where(b => mapa.Productores(b) == 0).Distinct().ToList();
            // Banderas que solo pone un diálogo u otro dato que el simulador no juega (no una carta, la puerta ni el motor).
            var deFuera = condiciones.Split(new[] { " y " }, StringSplitOptions.None).SelectMany(c => c.TrimStart().StartsWith("!") ? new List<string>() : Rutas.BanderasLeidas(c))
                                     .Where(b => mapa.Productores(b) > 0 && mapa.QuienPone(b).All(q => q.Contains(".json"))).Distinct().ToList();
            string marca = "";
            if (k.Value == 0)
            {
                nunca++;
                if (huerfanas.Count > 0) { sinQuien++; marca = "  <- todavía no puede salir: nadie pone " + string.Join(", ", huerfanas); }
                else if (deFuera.Count > 0) { sinQuien++; marca = "  <- el simulador no puede verlo: " + string.Join(", ", deFuera) + " solo la pone un diálogo"; }
                else marca = "  <- NO HA SALIDO NUNCA";
            }
            Console.WriteLine($"   {(veces > 0 ? (100.0 * k.Value / veces).ToString("0.0") + " %" : "-"),8}  {k.Key}{marca}");
        }
        Console.WriteLine($"   RESUMEN: {cobertura.Count} matices, variantes y opciones condicionadas; {nunca} no han salido ninguna vez ({sinQuien} de ellos, porque dependen de una bandera que pone un diálogo o un evento que aún no existe o que el simulador no juega)");
    }

    public class Estadisticas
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
        public List<Resultado> Todos { get { return todos; } }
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
