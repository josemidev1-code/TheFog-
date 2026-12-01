using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using TheFog.Partida;

// Hilo caminos: pruebas de lo que el guion maestro pide al motor (apartado 10) y de los extras que lo acompañan.
// No usan las cartas del juego: montan un catálogo pequeño en memoria, para que sigan valiendo aunque cambien los datos.
// Se ejecutan al arrancar el simulador; si alguna falla, el simulador sale con código distinto de 0.
public static class PruebasGramatica
{
    static int hechas, fallos;

    static void Comprueba(bool ok, string que)
    {
        hechas++;
        if (ok) return;
        fallos++;
        Console.WriteLine("   FALLA: " + que);
    }

    public static int Ejecutar(CatalogoPartida real, string raiz)
    {
        hechas = 0; fallos = 0;
        var avisoDeAntes = EstadoPartida.Aviso;
        var avisos = new List<string>();
        EstadoPartida.Aviso = s => avisos.Add(s);
        try
        {
            Piezas();
            Contadores();
            Condicionales();
            Combinadas();
            Testigos();
            Paradas();
            Rasgos();
            Derivadas();
            Variantes();
            Puerta();
            Guardado();
            Validador();
            Comprueba(avisos.Count == 0, "las pruebas no deberían dar avisos del motor: " + string.Join(" · ", avisos.Take(3)));
            MalEscritas(avisos);
        }
        catch (Exception ex)
        {
            fallos++;
            Console.WriteLine("   EXCEPCIÓN en las pruebas de gramática: " + ex);
        }
        finally { EstadoPartida.Aviso = avisoDeAntes; }
        Console.WriteLine($"== Pruebas de la gramática ampliada (hilo caminos): {hechas - fallos}/{hechas} bien");
        return fallos;
    }

    // ------------------------------------------------------------ Montaje

    static VecinoDatos Vecino(string id)
    {
        return new VecinoDatos
        {
            id = id, nombre = id, pesoVisita = 10, primerDia = 1, llegada = "llama", sinSenales = "nada",
            senales = new List<SenalVecino>
            {
                new SenalVecino { senal = "tos", texto = "tose", mostrarSi = new List<string> { "sano", "expuesto", "infectado" }, probabilidad = 1f,
                                  comprobar = new ComprobacionSenal { metodo = "mirar", resultadoSano = "s", resultadoExpuesto = "e", resultadoInfectado = "i" } }
            },
            efectosAbrir = new List<string> { "medida:pueblo+1" }
        };
    }

    static DatosMemoria Memoria()
    {
        return new DatosMemoria
        {
            piezas = new List<IdConNota> { new IdConNota { id = "p_a" }, new IdConNota { id = "p_b" } },
            hechos = new List<IdConNota> { new IdConNota { id = "t_x" } },
            rasgos = new List<RasgoDatos>
            {
                new RasgoDatos { id = "r1", valores = new List<ValorRasgo> { new ValorRasgo { valor = "a" }, new ValorRasgo { valor = "b" }, new ValorRasgo { valor = "c" } } },
                new RasgoDatos { id = "r2", valores = new List<ValorRasgo> { new ValorRasgo { valor = "x" }, new ValorRasgo { valor = "y", efectos = new List<string> { "recurso:lena+1" } } } },
                new RasgoDatos { id = "r3", activo = false, valores = new List<ValorRasgo> { new ValorRasgo { valor = "z" } } },
                new RasgoDatos { id = "r4", valores = new List<ValorRasgo> { new ValorRasgo { valor = "nunca", condiciones = new List<string> { "dia>=9" } }, new ValorRasgo { valor = "siempre" } } },
            },
            derivadas = new List<BanderaDerivada>
            {
                new BanderaDerivada { bandera = "d_fija", condiciones = new List<string> { "bandera:x" }, fija = true },
                new BanderaDerivada { bandera = "d_viva", condiciones = new List<string> { "cuartel:infectado>=1" }, fija = false },
                new BanderaDerivada { bandera = "d_cadena", condiciones = new List<string> { "bandera:d_fija", "cuenta:k>=1|bandera:y" }, fija = true },
            }
        };
    }

    static CatalogoPartida Catalogo(bool conMemoria = true, params CartaDatos[] cartas)
    {
        var cat = new CatalogoPartida();
        cat.PonerMotor(new DatosMotor(), "prueba");
        cat.AgregarVecino(Vecino("ana"), "prueba");
        cat.AgregarVecino(Vecino("blas"), "prueba");
        cat.AgregarVecino(Vecino("cruz"), "prueba");
        if (conMemoria) cat.PonerMemoria(Memoria(), "prueba");
        foreach (var c in cartas) cat.AgregarCarta(c, "prueba");
        cat.Ordenar();
        return cat;
    }

    static MotorPartida Motor(CatalogoPartida cat, int semilla = 7)
    {
        return new MotorPartida(cat, EstadoPartida.Nueva(cat.Reglas, cat.vecinos, semilla));
    }

    // ------------------------------------------------------------ 10.1 Piezas

    static void Piezas()
    {
        var e = Motor(Catalogo()).Estado;
        Comprueba(!e.Cumple("pieza:p_a") && e.Cumple("!pieza:p_a"), "pieza: al empezar no se sabe");
        e.Aplicar("pieza:p_a");
        Comprueba(e.Medida("verdad") == 1 && e.Bandera("sabe_p_a") && e.Cumple("pieza:p_a") && !e.Cumple("!pieza:p_a"), "pieza: la primera vez pone sabe_p_a y suma 1 a verdad");
        e.Aplicar("pieza:p_a");
        Comprueba(e.Medida("verdad") == 1, "pieza: la segunda vez no suma");
        e.Aplicar("pieza:p_b");
        Comprueba(e.Medida("verdad") == 2, "pieza: otra pieza distinta sí suma");
        e.Aplicar("medida:verdad=8");
        e.Aplicar("bandera:!sabe_p_a");
        e.Aplicar("pieza:p_a");
        Comprueba(e.Medida("verdad") == 8, "pieza: verdad no pasa de 8");
    }

    // ------------------------------------------------------------ 10.2 Contadores

    static void Contadores()
    {
        var e = Motor(Catalogo()).Estado;
        Comprueba(e.Cumple("cuenta:c_mintio==0") && !e.Cumple("cuenta:c_mintio>=1"), "contador: sin tocar vale 0");
        e.Aplicar("cuenta:c_mintio+1");
        e.Aplicar("cuenta:c_mintio+1");
        Comprueba(e.Cuenta("c_mintio") == 2 && e.Cumple("cuenta:c_mintio>=2") && e.Cumple("cuenta:c_mintio==2") && !e.Cumple("cuenta:c_mintio>2")
                  && e.Cumple("cuenta:c_mintio!=0") && e.Cumple("cuenta:c_mintio<3") && e.Cumple("cuenta:c_mintio<=2"), "contador: sumar y comparar con todos los operadores");
        e.Aplicar("cuenta:c_mintio-5");
        Comprueba(e.Cuenta("c_mintio") == 0, "contador: no baja de 0");
        e.Aplicar("cuenta:c_mintio=7");
        Comprueba(e.Cuenta("c_mintio") == 7, "contador: fijar un valor");
    }

    // ------------------------------------------------------------ 10.3 Efectos condicionales

    static void Condicionales()
    {
        var e = Motor(Catalogo()).Estado;
        e.Aplicar("si(bandera:apunto_cajas):pieza:p_a");
        Comprueba(e.Medida("verdad") == 0 && !e.Bandera("sabe_p_a"), "si(…): no se aplica si la condición no se cumple");
        e.Aplicar("bandera:apunto_cajas");
        e.Aplicar("si(bandera:apunto_cajas):pieza:p_a");
        Comprueba(e.Medida("verdad") == 1, "si(…): se aplica si se cumple");
        e.Aplicar("medida:fred+3");
        e.Aplicar("si(medida:fred>=3):si(!pieza:p_b):cuenta:k+2");
        Comprueba(e.Cuenta("k") == 2, "si(…) anidado: las dos condiciones");
        e.Aplicar("pieza:p_b");
        e.Aplicar("si(medida:fred>=3):si(!pieza:p_b):cuenta:k+2");
        Comprueba(e.Cuenta("k") == 2, "si(…) anidado: falla la de dentro");
        e.Aplicar("si(pieza:p_a&pieza:p_b):bandera:las_dos");
        e.Aplicar("si(bandera:no_existe|cuenta:k>=2):bandera:alguna");
        Comprueba(e.Bandera("las_dos") && e.Bandera("alguna"), "si(…) con «&» y con «|» dentro");
        int avisados = 0;
        e.EfectoAplicado += x => avisados++;
        e.Aplicar("si(bandera:no_existe):bandera:nada");
        e.Aplicar("si(bandera:alguna):bandera:algo");
        Comprueba(avisados == 1, "si(…): solo se avisa del efecto de dentro, y solo si se aplica");
    }

    // ------------------------------------------------------------ «|» y «&»

    static void Combinadas()
    {
        var e = Motor(Catalogo()).Estado;
        e.Aplicar("bandera:a");
        Comprueba(e.Cumple("bandera:a|bandera:b") && e.Cumple("bandera:b|bandera:a") && !e.Cumple("bandera:b|bandera:c"), "«|»: basta una");
        Comprueba(!e.Cumple("bandera:a&bandera:b") && e.Cumple("bandera:a&!bandera:b"), "«&»: las dos");
        Comprueba(e.Cumple("bandera:b&bandera:c|bandera:a") && !e.Cumple("bandera:a&bandera:b|bandera:c"), "«&» ata más que «|»");
        Comprueba(e.Cumple("dia==1&fase:manana|niebla>=9"), "«|» y «&» con día, fase y niebla");
        Comprueba(e.CumpleTodas(new List<string> { "bandera:a|bandera:b", "!bandera:b" }) && !e.CumpleTodas(new List<string> { "bandera:a|bandera:b", "bandera:b" }), "una lista sigue siendo «todas», y cada una admite alternativas");
    }

    // ------------------------------------------------------------ 10.5 Testigos

    static void Testigos()
    {
        var e = Motor(Catalogo()).Estado;
        e.Aplicar("vecino:ana=sano"); e.Aplicar("vecino:blas=infectado"); e.Aplicar("vecino:cruz=infectado");
        e.Aplicar("testigo:t_x");
        Comprueba(e.Cumple("testigo:t_x") && !e.Cumple("testigo:t_x:alguien") && !e.Cumple("testigo:t_x:infectado") && e.Cumple("!testigo:t_x:infectado"), "testigo: a solas queda el hecho, sin testigos");
        e.Aplicar("vecino:ana:entra");
        e.Aplicar("testigo:t_x");
        Comprueba(e.Cumple("testigo:t_x:alguien") && !e.Cumple("testigo:t_x:infectado"), "testigo: con un sano dentro hay testigo, pero no infectado");
        e.Aplicar("vecino:blas:entra");
        e.Aplicar("vecino:blas:torre");
        Comprueba(e.Cumple("vecino:blas:torre") && e.Cumple("torre:infectado==1") && e.Cumple("cuartel:infectado==0") && e.Cumple("dentro:infectado==1"), "vecino:<id>:torre lo sube a la torre");
        e.Aplicar("testigo:t_x");
        Comprueba(!e.Cumple("testigo:t_x:infectado"), "testigo: un infectado en la torre no ve lo que pasa en la cabaña");
        e.Aplicar("vecino:cruz:entra");
        e.Aplicar("testigo:t_x");
        Comprueba(e.Cumple("testigo:t_x:infectado"), "testigo: con un infectado en la cabaña, lo sabe la niebla");
        e.Aplicar("vecino:cruz:sale");
        e.Aplicar("testigo:t_x");
        Comprueba(e.Cumple("testigo:t_x:infectado"), "testigo: lo que vio un infectado no se desaprende");
        Comprueba(e.Cumple("dentro:alguien==2") && e.Cumple("cuartel:sano>=1") && e.Cumple("vecino:blas:etapa>=1") && e.Cumple("vecino:ana:etapa==0") && e.Cumple("dentro:etapa2==0"), "recuentos de quién hay dentro y etapa de un vecino");
        e.Vecino("blas").gravedad = 1;
        Comprueba(e.Cumple("dentro:etapa2>=1") && e.Cumple("vecino:blas:etapa==2") && !e.Cumple("dentro:etapa3>=1"), "etapa 2 dentro");
    }

    // ------------------------------------------------------------ 10.6 Paradas

    static void Paradas()
    {
        var motor = Motor(Catalogo());
        var e = motor.Estado;
        motor.Empezar();
        e.Aplicar("cuenta:paradas_hoy+1"); e.Aplicar("cuenta:paradas_hoy+1"); e.Aplicar("cuenta:paradas_hoy+1");
        Comprueba(!e.Bandera("noche_fuera") && e.Cumple("cuenta:paradas_hoy==3"), "paradas: tres con luz");
        e.Aplicar("cuenta:paradas_hoy+1");
        Comprueba(e.Bandera("noche_fuera"), "paradas: la cuarta activa noche_fuera");
        int tope = 0;
        while (!(e.dia == 2 && e.fase == "manana") && tope++ < 200)
        {
            if (motor.VisitanteActual != null) motor.NoAbrir();
            else if (motor.CartaActual != null) motor.ElegirOpcion(0);
            else motor.Continuar();
        }
        Comprueba(e.dia == 2 && e.Cuenta("paradas_hoy") == 0 && !e.Bandera("noche_fuera"), "paradas: a la mañana siguiente, a cero y sin noche_fuera");
        e.Aplicar("cuenta:paradas_hoy+2"); e.Aplicar("cuenta:paradas_hoy+2");
        Comprueba(e.Bandera("noche_fuera"), "paradas: una escena que cuesta dos también puede pasar de tres");
        Comprueba(e.Cuenta("c_no_abrio") == 1 && e.Cuenta("c_fuera") >= 1, "puerta: una noche llamando sin abrir a nadie suma c_no_abrio");
    }

    // ------------------------------------------------------------ 10.7 Rasgos de semilla

    static void Rasgos()
    {
        var con = Catalogo();
        var sin = Catalogo(false);
        var cuenta = new Dictionary<string, int>();
        bool unoPorRasgo = true, inactivoFuera = true, mismoAzar = true, repetible = true, efectos = true, condicion = true;
        int n = 3000;
        for (int s = 1; s <= n; s++)
        {
            var a = Motor(con, s).Estado;
            var b = Motor(con, s).Estado;
            var c = Motor(sin, s).Estado;
            foreach (string r in new[] { "r1", "r2", "r4" })
            {
                var suyas = a.banderas.Where(x => x.StartsWith("rasgo_" + r + "_")).ToList();
                if (suyas.Count != 1) unoPorRasgo = false;
                foreach (string x in suyas) { cuenta.TryGetValue(x, out int k); cuenta[x] = k + 1; }
            }
            if (a.banderas.Any(x => x.StartsWith("rasgo_r3_"))) inactivoFuera = false;
            if (a.Azar.Tiradas != c.Azar.Tiradas || string.Join(",", a.vecinos.Select(v => v.estado)) != string.Join(",", c.vecinos.Select(v => v.estado))) mismoAzar = false;
            if (string.Join(",", a.banderas.OrderBy(x => x)) != string.Join(",", b.banderas.OrderBy(x => x))) repetible = false;
            if (a.Recurso("lena") != c.Recurso("lena") + (a.Cumple("rasgo:r2==y") ? 1 : 0)) efectos = false;
            if (a.Cumple("rasgo:r1==a") == a.Cumple("rasgo:r1!=a") || a.Rasgo("r1").Length != 1 || !a.Cumple("rasgo:r1==" + a.Rasgo("r1")) || a.Cumple("rasgo:r4==nunca")) condicion = false;
            if (c.banderas.Any(x => x.StartsWith("rasgo_"))) inactivoFuera = false;
        }
        Comprueba(unoPorRasgo, "rasgos: un valor, y solo uno, por rasgo activo");
        Comprueba(inactivoFuera, "rasgos: un rasgo inactivo (o sin libro de memoria) no deja nada");
        Comprueba(mismoAzar, "rasgos: no mueven el azar de la partida (mismas tiradas y mismo reparto de vecinos que sin rasgos)");
        Comprueba(repetible, "rasgos: la misma semilla da los mismos rasgos");
        Comprueba(efectos, "rasgos: los efectos del valor se aplican al empezar");
        Comprueba(condicion, "rasgos: rasgo:<id>==<valor>, != y valores con condición");
        bool repartido = new[] { "rasgo_r1_a", "rasgo_r1_b", "rasgo_r1_c" }.All(x => cuenta.TryGetValue(x, out int k) && Math.Abs(k - n / 3.0) < n * 0.04)
                         && new[] { "rasgo_r2_x", "rasgo_r2_y" }.All(x => cuenta.TryGetValue(x, out int k) && Math.Abs(k - n / 2.0) < n * 0.04);
        Comprueba(repartido, "rasgos: con pesos iguales, los valores salen repartidos (" + string.Join(" ", cuenta.OrderBy(k => k.Key).Select(k => k.Key + "=" + k.Value)) + ")");
    }

    // ------------------------------------------------------------ Banderas derivadas (equivalencias)

    static void Derivadas()
    {
        var e = Motor(Catalogo()).Estado;
        Comprueba(!e.Bandera("d_fija") && !e.Bandera("d_viva"), "derivadas: apagadas al empezar");
        e.Aplicar("bandera:x");
        Comprueba(e.Bandera("d_fija"), "derivada fija: se pone con su condición");
        e.Aplicar("bandera:!x");
        Comprueba(e.Bandera("d_fija"), "derivada fija: no se quita aunque la condición deje de cumplirse");
        Comprueba(!e.Bandera("d_cadena"), "derivada en cadena: le falta la segunda condición");
        e.Aplicar("cuenta:k+1");
        Comprueba(e.Bandera("d_cadena"), "derivada en cadena: depende de otra derivada y de un contador");
        e.Aplicar("vecino:ana=infectado");
        e.Aplicar("vecino:ana:entra");
        Comprueba(e.Bandera("d_viva"), "derivada viva: sigue al estado (hay un infectado en el cuartel)");
        e.Aplicar("vecino:ana:sale");
        Comprueba(!e.Bandera("d_viva"), "derivada viva: se quita cuando deja de ser verdad");
    }

    // ------------------------------------------------------------ 10.8 Variantes de texto y de opciones

    static CartaDatos CartaDePrueba()
    {
        return new CartaDatos
        {
            id = "c1", tipo = "casa", tipoDecision = "cotidiana", titulo = "T", texto = "BASE", obligatoria = true, unaVez = true,
            presionSegundos = 10, opcionPorDefecto = 3,
            matices = new List<MatizTexto> { new MatizTexto { condiciones = new List<string> { "bandera:m" }, texto = "MATIZ" } },
            opciones = new List<OpcionCarta>
            {
                new OpcionCarta { texto = "A", efectos = new List<string> { "bandera:eligio_a" }, resultado = "RA" },
                new OpcionCarta { texto = "B", visibleSi = new List<string> { "bandera:ve_b" }, efectos = new List<string> { "bandera:eligio_b" }, resultado = "RB" },
                new OpcionCarta
                {
                    texto = "C", efectos = new List<string> { "bandera:eligio_c" }, resultado = "RC",
                    variantes = new List<VarianteOpcion>
                    {
                        new VarianteOpcion { condiciones = new List<string> { "bandera:alt" }, texto = "C2", resultado = "RC2", efectos = new List<string> { "bandera:c2" } },
                        new VarianteOpcion { condiciones = new List<string> { "bandera:alt3" }, resultado = "RC3", efectos = new List<string> { "bandera:c3" }, sustituyeEfectos = true },
                    }
                },
                new OpcionCarta { texto = "[Nada]", efectos = new List<string> { "bandera:nada" }, resultado = "RN" },
            },
            variantes = new List<VarianteCarta>
            {
                new VarianteCarta
                {
                    condiciones = new List<string> { "bandera:v1" }, texto = "V1", opcionPorDefecto = 1,
                    opciones = new List<OpcionCarta>
                    {
                        new OpcionCarta { texto = "X", efectos = new List<string> { "bandera:eligio_x" }, resultado = "RX" },
                        new OpcionCarta { texto = "[Y]", efectos = new List<string> { "bandera:eligio_y" }, resultado = "RY" },
                    }
                },
                new VarianteCarta { condiciones = new List<string> { "bandera:v2" }, titulo = "T2", texto = "V2",
                                    matices = new List<MatizTexto> { new MatizTexto { condiciones = new List<string> { "bandera:m" }, texto = "MATIZ2" } } },
                new VarianteCarta { condiciones = new List<string> { "bandera:v3" }, titulo = "T3" },
            }
        };
    }

    static void Variantes()
    {
        var carta = CartaDePrueba();
        var simple = new CartaDatos { id = "c0", tipo = "casa", tipoDecision = "cotidiana", texto = "x", soloEncadenada = true, opciones = new List<OpcionCarta> { new OpcionCarta { texto = "ok" } } };
        var cat = Catalogo(true, carta, simple);
        Comprueba(cat.Validar().Count == 0, "variantes: la carta de prueba pasa el validador: " + string.Join(" · ", cat.Validar().Take(3)));

        var m = Motor(cat);
        var e = m.Estado;
        Comprueba(ReferenceEquals(m.Baraja.Efectiva(simple), simple), "variantes: una carta sin variantes sale tal cual (el mismo objeto)");
        var ef = m.Baraja.Efectiva(carta);
        Comprueba(ef.texto == "BASE" && ef.opciones.Count == 3 && ef.opciones[1].texto == "C" && ef.opcionPorDefecto == 2, "variantes: la opción con visibleSi sin cumplir no aparece y la opción por defecto se recoloca");
        e.Aplicar("bandera:ve_b");
        ef = m.Baraja.Efectiva(carta);
        Comprueba(ef.opciones.Count == 4 && ef.opciones[1].texto == "B" && ef.opcionPorDefecto == 3, "variantes: con visibleSi cumplido, aparece");
        e.Aplicar("bandera:alt");
        ef = m.Baraja.Efectiva(carta);
        Comprueba(ef.opciones[2].texto == "C2" && ef.opciones[2].resultado == "RC2" && ef.opciones[2].efectos.Count == 2, "variante de opción: cambia texto y resultado y AÑADE efectos");
        e.Aplicar("bandera:!alt"); e.Aplicar("bandera:alt3");
        ef = m.Baraja.Efectiva(carta);
        Comprueba(ef.opciones[2].texto == "C" && ef.opciones[2].resultado == "RC3" && ef.opciones[2].efectos.Count == 1 && ef.opciones[2].efectos[0] == "bandera:c3", "variante de opción: sustituyeEfectos y texto vacío = el de la opción");
        e.Aplicar("bandera:v2"); e.Aplicar("bandera:m");
        ef = m.Baraja.Efectiva(carta);
        Comprueba(ef.titulo == "T2" && ef.texto == "V2" && ef.opciones.Count == 4 && m.Baraja.TextoDe(ef) == "V2\n\nMATIZ2", "variante de carta con texto: cambia título y texto, deja las opciones y lleva sus propios matices");
        e.Aplicar("bandera:!v2"); e.Aplicar("bandera:v3");
        ef = m.Baraja.Efectiva(carta);
        Comprueba(ef.titulo == "T3" && m.Baraja.TextoDe(ef) == "BASE\n\nMATIZ", "variante de carta sin texto: solo cambia el título y se quedan el texto y los matices de la carta");
        e.Aplicar("bandera:v1");
        ef = m.Baraja.Efectiva(carta);
        Comprueba(ef.texto == "V1" && ef.titulo == "T" && ef.opciones.Count == 2 && ef.opciones[0].texto == "X" && ef.opcionPorDefecto == 1, "variante de carta: gana la primera que cumple y trae sus opciones");
        Comprueba(carta.texto == "BASE" && carta.opciones.Count == 4 && carta.opciones[2].texto == "C" && carta.variantes.Count == 3 && carta.matices.Count == 1, "variantes: los datos cargados no se tocan");

        // Por el motor: la carta que se enseña es la efectiva, y los índices son los suyos.
        m.Empezar();
        m.Continuar();
        Comprueba(m.CartaActual != null && m.CartaActual.id == "c1" && m.CartaActualTexto == "V1" && m.CartaActual.opciones.Count == 2, "motor: enseña la carta efectiva");
        m.AgotarTiempo();
        Comprueba(e.Bandera("eligio_y") && m.UltimoTexto == "RY", "motor: el tiempo agotado aplica la opción por defecto de la variante");

        var m2 = Motor(cat, 9);
        m2.Estado.Aplicar("bandera:alt");
        m2.Empezar();
        m2.Continuar();
        bool elegida = m2.ElegirOpcion(1);
        Comprueba(elegida && m2.Estado.Bandera("eligio_c") && m2.Estado.Bandera("c2") && m2.UltimoTexto == "RC2" && !m2.Estado.Bandera("eligio_b"), "motor: elegir por índice de la carta efectiva (B está oculta: el 1 es C, con su variante)");
    }

    // ------------------------------------------------------------ 10.4 La puerta

    static void Puerta()
    {
        var cat = Catalogo();
        var m = Motor(cat);
        var e = m.Estado;
        Func<string, Visitante> visita = id => new Visitante { datos = cat.Vecino(id), estado = e.Vecino(id) };
        m.Puerta.Abrir(visita("ana"));
        Comprueba(e.Bandera("ana_acogido") && e.Cuenta("c_abrio") == 1 && e.Cumple("vecino:ana:dentro") && !e.Bandera("ana_fuera"), "puerta: abrir deja <vecino>_acogido y suma c_abrio");
        e.Aplicar("recurso:mantas+1");
        m.Puerta.DarManta(visita("blas"));
        Comprueba(e.Bandera("blas_manta") && e.Cuenta("c_manta") == 1 && e.Cuenta("c_abrio") == 1, "puerta: la manta deja <vecino>_manta");
        m.Puerta.NoAbrir(visita("cruz"));
        Comprueba(e.Bandera("cruz_fuera") && e.Cuenta("c_fuera") == 1, "puerta: no abrir deja <vecino>_fuera");
        m.Puerta.Abrir(visita("cruz"));
        Comprueba(e.Bandera("cruz_fuera") && e.Bandera("cruz_acogido") && e.Cuenta("c_abrio") == 2, "puerta: las banderas son recuerdos y se acumulan");
    }

    // ------------------------------------------------------------ Guardado

    static void Guardado()
    {
        var opciones = new JsonSerializerOptions { IncludeFields = true };
        var cat = Catalogo();
        var m = Motor(cat, 21);
        var e = m.Estado;
        e.Aplicar("cuenta:c_mintio+3"); e.Aplicar("pieza:p_a"); e.Aplicar("testigo:t_x"); e.Aplicar("bandera:x");
        m.Empezar();
        string texto = JsonSerializer.Serialize(m.Guardado(), opciones);
        var g = JsonSerializer.Deserialize<PartidaGuardada>(texto, opciones);
        var m2 = Motor(cat, 999);
        string error;
        bool ok = m2.Cargar(g, out error);
        var e2 = m2.Estado;
        Comprueba(ok && e2.Cuenta("c_mintio") == 3 && e2.Cumple("pieza:p_a") && e2.Cumple("testigo:t_x") && e2.Bandera("d_fija") && e2.rasgosRepartidos
                  && e2.Rasgo("r1") == e.Rasgo("r1") && e2.Rasgo("r2") == e.Rasgo("r2"), "guardado: contadores, piezas, testigos, derivadas y rasgos vuelven igual" + (error != null ? " (" + error + ")" : ""));
        // Un guardado de antes de los contadores (sin esos campos) tiene que cargar.
        var viejo = JsonSerializer.Deserialize<PartidaGuardada>(texto.Replace("\"contadores\"", "\"_ya_no\"").Replace("\"rasgosRepartidos\":true", "\"_tampoco\":true"), opciones);
        var m3 = Motor(cat, 5);
        ok = m3.Cargar(viejo, out error);
        Comprueba(ok && m3.Estado.Cuenta("c_mintio") == 0 && m3.Estado.rasgosRepartidos && m3.Estado.Rasgo("r1") == e.Rasgo("r1"), "guardado: uno anterior carga con contadores a cero y reparte sus rasgos (los de su semilla)");
    }

    // ------------------------------------------------------------ Validador

    static void Validador()
    {
        var cat = Catalogo();
        string[] bien =
        {
            "pieza:p_a", "!pieza:p_b", "cuenta:c_abrio>=1", "cuenta:c_mintio==0", "testigo:t_x", "testigo:t_x:infectado", "!testigo:t_x:alguien",
            "rasgo:r1==a", "rasgo:r2!=y", "dentro:infectado>=1", "cuartel:etapa2>=1", "torre:alguien==0", "vecino:ana:etapa>=2", "!vecino:ana:torre",
            "bandera:a|bandera:b", "bandera:a&cuenta:k>=2|!pieza:p_a", "dia>=2", "fase:noche", "vecino:ana==infectado",
        };
        foreach (string c in bien) Comprueba(cat.ErrorDeCondicion(c) == null, "validador: debería aceptar la condición «" + c + "»: " + cat.ErrorDeCondicion(c));
        string[] mal =
        {
            "pieza:p_zzz", "pieza:", "cuenta:c abrio>=1", "cuenta:c_abrio", "testigo:t_x:muerto", "testigo:t_zzz", "rasgo:r1==zzz", "rasgo:zzz==a", "rasgo:r1",
            "!rasgo:r1==a", "dentro:raro>=1", "vecino:nadie:dentro", "vecino:ana:etapa", "bandera:a|", "&bandera:a", "!cuenta:k>=1", "carta:no_existe",
        };
        foreach (string c in mal) Comprueba(cat.ErrorDeCondicion(c) != null, "validador: debería rechazar la condición «" + c + "»");
        string[] efectosBien =
        {
            "pieza:p_a", "cuenta:c_callo+1", "cuenta:paradas_hoy=0", "cuenta:k-1", "testigo:t_x", "vecino:ana:torre",
            "si(bandera:apunto_cajas):pieza:p_a", "si(medida:fred>=3):si(!pieza:p_b):cuenta:k+2", "si(pieza:p_a&rasgo:r1==a|dentro:infectado>=1):medida:animo-1",
        };
        foreach (string x in efectosBien) Comprueba(cat.ErrorDeEfecto(x) == null, "validador: debería aceptar el efecto «" + x + "»: " + cat.ErrorDeEfecto(x));
        string[] efectosMal =
        {
            "pieza:p_zzz", "cuenta:k", "cuenta:k+x", "testigo:t_x:infectado", "testigo:t_zzz", "vecino:nadie:torre",
            "si(bandera:a:pieza:p_a", "si():pieza:p_a", "si(bandera:a):", "si(bandera:a):pieza:p_zzz", "si(rasgo:r1==zzz):cuenta:k+1", "si(esto no es nada):cuenta:k+1",
        };
        foreach (string x in efectosMal) Comprueba(cat.ErrorDeEfecto(x) != null, "validador: debería rechazar el efecto «" + x + "»");

        // Errores de carta: variante sin condiciones, opción por defecto oculta, sin salida.
        var mala = CartaDePrueba();
        mala.variantes[0].condiciones = new List<string>();
        mala.opciones[3].visibleSi = new List<string> { "bandera:z" };
        mala.opciones[0].visibleSi = new List<string> { "bandera:z" };
        mala.opciones[2].condiciones = new List<string> { "bandera:z" };
        var errores = Catalogo(true, mala).Validar();
        Comprueba(errores.Any(x => x.Contains("sin condiciones (taparía")) && errores.Any(x => x.Contains("por defecto no puede")) && errores.Any(x => x.Contains("podría quedarse sin salida")),
                  "validador: variante que lo tapa todo, opción por defecto oculta y carta sin salida: " + string.Join(" · ", errores));
    }

    /// <summary>Lo mal escrito no rompe nada en juego: avisa y no hace nada (como hasta ahora).</summary>
    static void MalEscritas(List<string> avisos)
    {
        avisos.Clear();
        var e = Motor(Catalogo()).Estado;
        e.Aplicar("si(bandera:a:pieza:p_a");
        e.Aplicar("cuenta:k");
        bool r = e.Cumple("dentro:raro>=1") || e.Cumple("bandera:a|") || e.Cumple("rasgo:r1");
        Comprueba(!r && avisos.Count == 5 && e.Medida("verdad") == 0, "lo mal escrito avisa y no hace nada (avisos: " + avisos.Count + ")");
        avisos.Clear();
    }
}
