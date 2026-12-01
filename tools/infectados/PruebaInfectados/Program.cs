// Hilo infectados: prueba SIN Unity de la lógica pura del sistema de infectados.
//   1. Etapas: quién caza y dónde (GUION_MAESTRO §5), y nunca de día al aire libre.
//   2. La bombilla del porche decide cómo llega un infectado de noche.
//   3. Máquina de estados del cazador: normal → mirada (≈2 s, quieto) → carrera → alcanza / pierde el rastro /
//      retrocede ante la luz cálida, el calor o un refugio.
//   4. Cruces: tope de sueltos, probabilidad que sube con los días y la niebla, determinismo, independencia del orden.
//   5. Con el motor real y los JSON reales: N partidas de 5 días con decisiones al azar; cada noche se tira el cruce
//      «noche_fuera» con los infectados que decide el motor. Los cazadores son siempre infectados de fuera y que pueden cazar.
// Sale con 0 si todo va bien.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using TheFog.Infectados;
using TheFog.Partida;

static partial class Programa
{
    static readonly JsonSerializerOptions Opciones = new JsonSerializerOptions { IncludeFields = true };
    static readonly List<string> fallos = new List<string>();
    static int comprobaciones;

    static void Comprueba(bool ok, string que)
    {
        comprobaciones++;
        if (!ok) fallos.Add(que);
    }

    static int Main(string[] args)
    {
        int n = args.Length > 0 ? int.Parse(args[0]) : 400;
        string raiz = BuscarRaiz();
        var r = LeerReglas(raiz);

        PruebaEtapas(r);
        PruebaBombilla(r);
        PruebaMaquina(r);
        PruebaCruces(r);
        PruebaConMotor(raiz, r, n);
        PruebasExtra(raiz, r);

        foreach (var f in fallos.Take(40)) Console.WriteLine("FALLO: " + f);
        Console.WriteLine(comprobaciones + " comprobaciones, " + fallos.Count + " fallos");
        Console.WriteLine(fallos.Count == 0 ? "PRUEBA SUPERADA" : "PRUEBA CON FALLOS");
        return fallos.Count == 0 ? 0 : 1;
    }

    static ReglasInfectados LeerReglas(string raiz)
    {
        string f = Path.Combine(raiz, "Assets", "Resources", "Infectados", "infectados.json");
        if (!File.Exists(f)) { Console.WriteLine("(sin infectados.json: reglas por defecto)"); return new ReglasInfectados(); }
        var d = JsonSerializer.Deserialize<DatosInfectados>(File.ReadAllText(f), Opciones);
        Comprueba(d != null && d.reglas != null, "infectados.json se lee");
        return d != null && d.reglas != null ? d.reglas : new ReglasInfectados();
    }

    // ------------------------------------------------------------ 1. Etapas

    static void PruebaEtapas(ReglasInfectados r)
    {
        var situaciones = new (string nombre, Situacion s)[]
        {
            ("día fuera", Situacion.DiaFuera()),
            ("día fuera (marcado oscuro)", new Situacion { oscuridadTotal = true }),
            ("noche fuera", Situacion.NocheFuera(false)),
            ("noche fuera con luz cálida", Situacion.NocheFuera(true)),
            ("noche dentro con luz", Situacion.Interior(true, false, true)),
            ("noche dentro, luz fría", Situacion.Interior(true, false, false)),
            ("noche dentro a oscuras", Situacion.Interior(true, true, false)),
            ("día dentro a oscuras", Situacion.Interior(false, true, false)),
            ("día dentro con luz", Situacion.Interior(false, false, true)),
        };
        // Lo que dice el guion (apartado 5), etapa por etapa: [etapa][situación]
        var esperado = new Dictionary<int, bool[]>
        {
            { 0, new[] { false, false, false, false, false, false, false, false, false } },
            { 1, new[] { false, false, false, false, false, false, false, false, false } },
            { 2, new[] { false, false, false, false, false, false, true, true, false } },
            { 3, new[] { false, false, true, false, false, true, true, true, false } },
            { 4, new[] { false, false, true, false, false, true, true, true, false } },
        };
        foreach (var kv in esperado)
            for (int i = 0; i < situaciones.Length; i++)
            {
                bool b = EtapasCaza.PuedeCazar(kv.Key, situaciones[i].s, r);
                Comprueba(b == kv.Value[i], "etapa " + kv.Key + ", " + situaciones[i].nombre + ": " + (b ? "caza" : "no caza") + " y el guion dice lo contrario");
            }
        // Nunca de día al aire libre, con cualquier etapa y cualquier combinación del resto.
        for (int e = 0; e <= 6; e++)
            for (int m = 0; m < 4; m++)
                Comprueba(!EtapasCaza.PuedeCazar(e, new Situacion { oscuridadTotal = (m & 1) != 0, luzCalida = (m & 2) != 0 }, r),
                          "etapa " + e + " caza de día al aire libre");
        // Dentro de la cabaña: etapa 2 segura con estufa o luz; deja de serlo sin las dos.
        Comprueba(!EtapasCaza.PeligroDentro(2, true, true, r), "etapa 2 dentro con luz y estufa es peligro");
        Comprueba(!EtapasCaza.PeligroDentro(2, false, true, r), "etapa 2 dentro con estufa es peligro");
        Comprueba(EtapasCaza.PeligroDentro(2, false, false, r), "etapa 2 dentro sin luz ni estufa no es peligro");
        Comprueba(!EtapasCaza.PeligroDentro(1, false, false, r), "etapa 1 dentro a oscuras es peligro");
        Console.WriteLine("1. Etapas: tabla del guion comprobada (" + esperado.Count + " etapas × " + situaciones.Length + " situaciones)");
    }

    // ------------------------------------------------------------ 2. Bombilla

    static void PruebaBombilla(ReglasInfectados r)
    {
        for (int e = 0; e <= 4; e++)
            Comprueba(EtapasCaza.ComoLlega(true, e, r) == LlegadaPuerta.Persona, "bombilla encendida y etapa " + e + ": no llega como persona");
        Comprueba(EtapasCaza.ComoLlega(false, 0, r) == LlegadaPuerta.Persona, "un sano llega como cazador");
        Comprueba(EtapasCaza.ComoLlega(false, 1, r) == LlegadaPuerta.Persona, "etapa 1 con la bombilla apagada llega como cazador (la etapa 1 nunca caza)");
        Comprueba(EtapasCaza.ComoLlega(false, 3, r) == LlegadaPuerta.Cazador, "etapa 3 con la bombilla apagada no llega como cazador");
        Comprueba(EtapasCaza.ComoLlega(false, 4, r) == LlegadaPuerta.Cazador, "etapa 4 con la bombilla apagada no llega como cazador");
        var r2 = new ReglasInfectados { etapaCazadorPorche = 2 };
        Comprueba(EtapasCaza.ComoLlega(false, 2, r2) == LlegadaPuerta.Cazador, "etapaCazadorPorche=2 no se respeta");
        Console.WriteLine("2. Bombilla: encendida → persona; apagada → cazador desde la etapa " + r.etapaCazadorPorche);
    }

    // ------------------------------------------------------------ 3. Máquina

    /// <summary>Daniel y el cazador en una recta. Daniel en x=0 (o huyendo), el cazador en x=dist.</summary>
    class Escena
    {
        public float danielX, cazadorX, velDaniel, luzDesde = float.MaxValue, refugioDesde = float.MaxValue;
        public bool puedeCazar = true, ciego;
        public float t;
    }

    static List<string> Jugar(MaquinaCazador m, Escena e, float segundos, float dt = 0.02f)
    {
        var traza = new List<string>();
        m.Cambio += (a, b) => traza.Add(e.t.ToString("0.00") + " " + a + "→" + b);
        while (e.t < segundos && !m.Terminado)
        {
            float d = Math.Abs(e.cazadorX - e.danielX);
            var p = new PercepcionCazador
            {
                distancia = d,
                percibe = !e.ciego && d <= m.reglas.distanciaVistaMax,
                danielEnLuzCalida = e.t >= e.luzDesde,
                danielEnRefugio = e.t >= e.refugioDesde,
                puedeCazar = e.puedeCazar,
            };
            m.Paso(dt, p);
            float dir = Math.Sign(e.danielX - e.cazadorX);
            e.cazadorX += dir * m.Sentido * m.Velocidad * dt;
            e.danielX += e.velDaniel * dt;
            e.t += dt;
        }
        return traza;
    }

    static void PruebaMaquina(ReglasInfectados r)
    {
        // a) Le ve, se queda mirando unos dos segundos sin moverse, arranca y le alcanza aunque Daniel corra.
        var m = new MaquinaCazador(r, 1234);
        var e = new Escena { danielX = 0, cazadorX = 20, velDaniel = 0 };
        float xAntes = e.cazadorX;
        var tr = Jugar(m, e, 1.0f);
        Comprueba(m.Estado == EstadoCazador.Mirada, "a los 1 s no está mirando: " + m.Estado);
        Comprueba(Math.Abs(e.cazadorX - xAntes) < 1e-4, "se mueve durante la mirada");
        float mirada = m.MiradaActual;
        Comprueba(mirada >= r.segundosMirada - r.variacionMirada - 1e-3 && mirada <= r.segundosMirada + r.variacionMirada + 1e-3, "mirada fuera de 2 ± variación: " + mirada);
        e.velDaniel = -4.5f;   // Daniel echa a correr (sprint de EntornoWalker)
        Jugar(m, e, 30f);
        Comprueba(m.Estado == EstadoCazador.Alcanzado, "corriendo en línea recta Daniel no es alcanzado: " + m.Estado);
        Comprueba(m.Carreras == 1, "más de una carrera");

        // b) La misma semilla da la misma mirada; otra semilla, normalmente otra.
        var m1 = new MaquinaCazador(r, 77); var m2 = new MaquinaCazador(r, 77); var m3 = new MaquinaCazador(r, 78);
        Jugar(m1, new Escena { cazadorX = 10 }, 0.1f); Jugar(m2, new Escena { cazadorX = 10 }, 0.1f); Jugar(m3, new Escena { cazadorX = 10 }, 0.1f);
        Comprueba(m1.MiradaActual == m2.MiradaActual, "la misma semilla da miradas distintas");
        Comprueba(m1.MiradaActual != m3.MiradaActual, "semillas distintas dan la misma mirada (posible, pero raro)");

        // c) Daniel entra en una luz cálida en plena carrera: retrocede y luego vuelve a lo suyo.
        m = new MaquinaCazador(r, 5);
        e = new Escena { cazadorX = 25, luzDesde = 3.0f };
        tr = Jugar(m, e, 3.1f);
        Comprueba(m.Estado == EstadoCazador.Retrocede, "con Daniel en la luz cálida no retrocede: " + m.Estado + " | " + string.Join("; ", tr));
        float dAntes = Math.Abs(e.cazadorX - e.danielX);
        Jugar(m, e, 3.1f + r.segundosRetroceso * 0.5f);
        Comprueba(Math.Abs(e.cazadorX - e.danielX) > dAntes, "retrocediendo no se aleja");
        Jugar(m, e, 3.2f + r.segundosRetroceso + 0.1f);
        Comprueba(m.Estado == EstadoCazador.Normal, "tras retroceder no vuelve a lo suyo: " + m.Estado);
        Jugar(m, e, 3.2f + r.segundosRetroceso + 0.1f + r.segundosEnfriamiento + 3f);
        Comprueba(m.Estado == EstadoCazador.Normal, "con Daniel aún en la luz vuelve a fijarse en él: " + m.Estado);

        // d) Pierde el rastro: deja de percibirle corriendo, busca y vuelve a lo suyo.
        m = new MaquinaCazador(r, 9);
        e = new Escena { cazadorX = 27, velDaniel = 0 };
        Jugar(m, e, 2.6f);
        Comprueba(m.Estado == EstadoCazador.Carrera, "no arranca a los 2,6 s: " + m.Estado);
        e.ciego = true;
        Jugar(m, e, 2.6f + r.segundosSinVerHastaPerder + 0.1f);
        Comprueba(m.Estado == EstadoCazador.PierdeRastro, "sin percibirle no pierde el rastro: " + m.Estado);
        Jugar(m, e, 2.6f + r.segundosSinVerHastaPerder + r.segundosBuscando + 0.3f);
        Comprueba(m.Estado == EstadoCazador.Normal, "tras buscar no vuelve a lo suyo: " + m.Estado);

        // e) Si no puede cazar (día, luz del sitio, etapa baja), aunque le vea, no pasa nada.
        m = new MaquinaCazador(r, 3);
        e = new Escena { cazadorX = 5, puedeCazar = false };
        Jugar(m, e, 10f);
        Comprueba(m.Estado == EstadoCazador.Normal, "sin poder cazar ha hecho algo: " + m.Estado);
        Comprueba(Math.Abs(e.cazadorX - 5) < 1e-4, "sin poder cazar se mueve");

        // f) Amanece (deja de poder cazar) en plena carrera: retrocede.
        m = new MaquinaCazador(r, 4);
        e = new Escena { cazadorX = 27 };
        Jugar(m, e, 2.7f);
        e.puedeCazar = false;
        Jugar(m, e, 2.8f);
        Comprueba(m.Estado == EstadoCazador.Retrocede, "al dejar de poder cazar en carrera no retrocede: " + m.Estado);

        // g) Refugio (furgoneta, iglesia): igual que la luz.
        m = new MaquinaCazador(r, 6);
        e = new Escena { cazadorX = 27, refugioDesde = 2.9f };
        Jugar(m, e, 3.0f);
        Comprueba(m.Estado == EstadoCazador.Retrocede, "con Daniel en un refugio no retrocede: " + m.Estado);

        // h) Mira, pero Daniel se esconde antes de que acabe la mirada: no arranca.
        m = new MaquinaCazador(r, 10);
        e = new Escena { cazadorX = 15 };
        Jugar(m, e, 0.5f);
        e.ciego = true;
        Jugar(m, e, 0.5f + r.toleranciaMiradaSinVer + 0.1f);
        Comprueba(m.Estado == EstadoCazador.PierdeRastro, "escondido durante la mirada sigue mirando: " + m.Estado);
        Comprueba(m.Carreras == 0, "escondido durante la mirada arranca igual");

        // i) La transición a cuatro patas va primero y luego la carrera a toda velocidad.
        m = new MaquinaCazador(r, 11);
        e = new Escena { cazadorX = 27 };
        Jugar(m, e, m.reglas.segundosMirada + m.reglas.variacionMirada + 0.05f);
        Comprueba(m.Estado == EstadoCazador.Carrera, "no corre tras la mirada");
        Comprueba(m.Velocidad <= r.velocidadCarrera, "velocidad de carrera por encima del máximo");

        Console.WriteLine("3. Máquina: mirada de " + mirada.ToString("0.00") + " s quieto, carrera a " + r.velocidadCarrera
                          + " m/s (Daniel corre a 4,5), retrocede ante la luz y el refugio, pierde el rastro");
    }

    // ------------------------------------------------------------ 4. Cruces

    static void PruebaCruces(ReglasInfectados r)
    {
        var cand = new List<CandidatoCruce> { new CandidatoCruce("remedios", 3), new CandidatoCruce("tomas", 1), new CandidatoCruce("matias", 2), new CandidatoCruce("pilar", 4) };
        var noche = Situacion.NocheFuera(false);

        // Nunca de día al aire libre.
        for (int s = 0; s < 500; s++)
            Comprueba(!CruceInfectados.Decidir(r, s, 5, 5, Ocasion.NocheFuera, 0, Situacion.DiaFuera(), cand, 0).HayCruce, "cruce de día al aire libre (semilla " + s + ")");
        // Con luz cálida, nada.
        for (int s = 0; s < 200; s++)
            Comprueba(!CruceInfectados.Decidir(r, s, 5, 5, Ocasion.NocheFuera, 0, Situacion.NocheFuera(true), cand, 0).HayCruce, "cruce con luz cálida");

        // Tope: nunca más sueltos que el tope.
        for (int sueltos = 0; sueltos <= r.topeSueltos + 1; sueltos++)
            for (int s = 0; s < 300; s++)
            {
                var p = CruceInfectados.Decidir(r, s, 5, 5, Ocasion.NocheFuera, 0, noche, cand, sueltos);
                Comprueba(sueltos + p.cazadores.Count <= Math.Max(sueltos, r.topeSueltos), "tope superado: " + sueltos + " + " + p.cazadores.Count);
                Comprueba(p.cazadores.Count <= r.maxPorCruce, "más cazadores en un cruce que maxPorCruce");
                foreach (var c in p.cazadores)
                {
                    Comprueba(c.id != "tomas", "sale un infectado de etapa 1");
                    Comprueba(c.id != "matias", "sale uno de etapa 2 al aire libre");
                    Comprueba(c.retraso >= 0 && c.distancia01 >= 0 && c.distancia01 <= 1 && c.lado >= -1 && c.lado <= 1, "plan con valores fuera de rango");
                }
                var ids = p.cazadores.Where(c => c.id != "").Select(c => c.id).ToList();
                Comprueba(ids.Distinct().Count() == ids.Count, "el mismo vecino dos veces en un cruce");
            }

        // La probabilidad sube con los días y con la niebla (y la frecuencia real la sigue).
        float anterior = -1f;
        for (int d = 1; d <= 5; d++)
        {
            float p = CruceInfectados.Probabilidad(r, d, 1, Ocasion.NocheFuera);
            Comprueba(p >= anterior, "la probabilidad baja al pasar el día " + d);
            anterior = p;
        }
        anterior = -1f;
        for (int nb = 0; nb <= 5; nb++)
        {
            float p = CruceInfectados.Probabilidad(r, 2, nb, Ocasion.NocheFuera);
            Comprueba(p >= anterior, "la probabilidad baja con niebla " + nb);
            anterior = p;
        }
        var lineas = new List<string>();
        double frecAnterior = -1;
        for (int d = 1; d <= 5; d++)
        {
            int nb = Math.Min(5, d - 1);
            int hay = 0, total = 4000;
            for (int s = 0; s < total; s++) if (CruceInfectados.Decidir(r, s * 31 + 7, d, nb, Ocasion.NocheFuera, 0, noche, cand, 0).HayCruce) hay++;
            double f = hay / (double)total;
            float teorica = CruceInfectados.Probabilidad(r, d, nb, Ocasion.NocheFuera);
            Comprueba(Math.Abs(f - teorica) < 0.04, "día " + d + ": frecuencia " + f.ToString("0.000") + " lejos de la probabilidad " + teorica.ToString("0.000"));
            Comprueba(f >= frecAnterior - 0.01, "la frecuencia de cruces baja el día " + d);
            frecAnterior = f;
            lineas.Add("día " + d + " niebla " + nb + ": " + (f * 100).ToString("0") + " %");
        }

        // Determinismo e independencia del orden de los candidatos.
        var alReves = new List<CandidatoCruce>(cand); alReves.Reverse();
        for (int s = 0; s < 300; s++)
        {
            string a = CruceInfectados.Decidir(r, s, 4, 3, Ocasion.Generador, 1, noche, cand, 0).ToString();
            string b = CruceInfectados.Decidir(r, s, 4, 3, Ocasion.Generador, 1, noche, cand, 0).ToString();
            string c = CruceInfectados.Decidir(r, s, 4, 3, Ocasion.Generador, 1, noche, alReves, 0).ToString();
            Comprueba(a == b, "el mismo estado da cruces distintos");
            Comprueba(a == c, "el orden de los candidatos cambia el cruce");
        }

        // Sin infectados que puedan cazar y sin «sin nombre», nada.
        var r2 = new ReglasInfectados { permitirSinNombre = false };
        for (int s = 0; s < 200; s++)
            Comprueba(!CruceInfectados.Decidir(r2, s, 5, 5, Ocasion.NocheFuera, 0, noche, new List<CandidatoCruce> { new CandidatoCruce("tomas", 1) }, 0).HayCruce,
                      "cruce sin nadie que pueda cazar");
        // Interior a oscuras: también salen los de etapa 2.
        bool salioEtapa2 = false;
        for (int s = 0; s < 400 && !salioEtapa2; s++)
            foreach (var c in CruceInfectados.Decidir(r, s, 5, 5, Ocasion.InteriorOscuro, 0, Situacion.Interior(true, true, false), cand, 0).cazadores)
                if (c.id == "matias") salioEtapa2 = true;
        Comprueba(salioEtapa2, "en un interior a oscuras nunca sale el de etapa 2");

        Console.WriteLine("4. Cruces: tope " + r.topeSueltos + ", nunca de día fuera; frecuencia «noche_fuera»: " + string.Join(" · ", lineas));
    }

    // ------------------------------------------------------------ 5. Con el motor real

    static void PruebaConMotor(string raiz, ReglasInfectados r, int n)
    {
        var avisos = new List<string>();
        EstadoPartida.Aviso = t => avisos.Add(t);
        var cat = Cargar(raiz);
        var porDia = new int[6]; var nochesPorDia = new int[6]; var conNombre = new int[6];
        int cazadores = 0;
        for (int s = 1; s <= n; s++)
        {
            var estado = EstadoPartida.Nueva(cat.Reglas, cat.vecinos, s * 7919);
            var motor = new MotorPartida(cat, estado);
            var azar = new Random(s);
            motor.FaseEmpezada += (dia, fase) =>
            {
                if (fase != "noche") return;
                var e = motor.Estado;
                var cand = CandidatosMotor.Fuera(e);
                var plan = CruceInfectados.Decidir(r, CandidatosMotor.Semilla(e), e.dia, e.niebla, Ocasion.NocheFuera, 0, Situacion.NocheFuera(false), cand, 0);
                nochesPorDia[e.dia]++;
                if (plan.HayCruce) porDia[e.dia]++;
                foreach (var c in plan.cazadores)
                {
                    cazadores++;
                    if (c.id == "") continue;
                    conNombre[e.dia]++;
                    var v = e.Vecino(c.id);
                    Comprueba(v != null && v.estado == "infectado", "sale de cazador alguien que el motor no tiene infectado: " + c.id);
                    Comprueba(v != null && !v.Dentro, "sale de cazador alguien que está dentro: " + c.id);
                    Comprueba(v != null && v.Etapa >= r.etapaCazaNoche, "sale de cazador fuera alguien de etapa " + (v != null ? v.Etapa : -1));
                }
                Comprueba(plan.cazadores.Count <= r.topeSueltos, "cruce por encima del tope");
            };
            motor.Empezar();
            int pasos = 0;
            while (!motor.Terminada && pasos++ < 5000)
            {
                if (motor.CartaActual != null)
                {
                    int k = motor.CartaActual.opciones.Count;
                    bool hecho = motor.ElegirOpcion(azar.Next(k));
                    for (int i = 0; i < k && !hecho; i++) hecho = motor.ElegirOpcion(i);
                    if (!hecho) motor.AgotarTiempo();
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
            Comprueba(motor.Terminada, "la partida " + s + " no termina");
        }
        var t = new List<string>();
        for (int d = 1; d <= 5; d++)
            if (nochesPorDia[d] > 0) t.Add("noche " + d + ": " + (100.0 * porDia[d] / nochesPorDia[d]).ToString("0") + " % (" + conNombre[d] + " con nombre)");
        Console.WriteLine("5. Con el motor: " + n + " partidas, " + cazadores + " cazadores; si la noche pillara fuera: " + string.Join(" · ", t));
        Comprueba(avisos.Count == 0, "avisos del motor: " + string.Join(" | ", avisos.Distinct().Take(5)));
    }

    static string BuscarRaiz()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets", "Resources", "Cartas"))) d = d.Parent;
        if (d == null) throw new Exception("No encuentro Assets/Resources/Cartas.");
        return d.FullName;
    }

    static readonly string[] CartasDelHilo = { "noche_mirilla", "noche_mirilla_golpe", "noche_luz_baja", "noche_generador", "noche_tejado",
                                               "noche_perro", "noche_cama_vacia", "noche_ventana", "noche_ventana_despues" };

    static CatalogoPartida Cargar(string raiz)
    {
        var cat = new CatalogoPartida();
        string cartas = Path.Combine(raiz, "Assets", "Resources", "Cartas");
        foreach (var f in Directory.GetFiles(cartas, "*.json").OrderBy(x => x, StringComparer.Ordinal))
        {
            string nombre = Path.GetFileNameWithoutExtension(f);
            if (nombre == "_motor") cat.PonerMotor(JsonSerializer.Deserialize<DatosMotor>(File.ReadAllText(f), Opciones), nombre);
            // Las cartas noche_* de este hilo usan la gramática de caminos: aquí (motor de este repositorio) no se cargan;
            // las prueba PruebaCartas con el motor de caminos.
            else if (Array.IndexOf(CartasDelHilo, nombre) >= 0) continue;
            else if (!nombre.StartsWith("_")) cat.AgregarCarta(JsonSerializer.Deserialize<CartaDatos>(File.ReadAllText(f), Opciones), nombre);
        }
        foreach (var f in Directory.GetFiles(Path.Combine(raiz, "Assets", "Resources", "Vecinos"), "*.json").OrderBy(x => x, StringComparer.Ordinal))
            cat.AgregarVecino(JsonSerializer.Deserialize<VecinoDatos>(File.ReadAllText(f), Opciones), f);
        cat.Ordenar();
        return cat;
    }

    /// <summary>Lo que añaden las piezas siguientes (cartas, enganche con el motor). Vacío por ahora.</summary>
    static partial void PruebasExtraParcial(string raiz, ReglasInfectados r);
    static void PruebasExtra(string raiz, ReglasInfectados r) { PruebasExtraParcial(raiz, r); }
}
