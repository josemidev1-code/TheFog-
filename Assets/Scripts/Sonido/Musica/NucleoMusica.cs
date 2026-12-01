using System;
using System.Collections.Generic;

namespace TheFog.Sonido
{
    // =====================================================================================================================
    // Hilo música: la lógica de la música de juego adaptativa (BANDA_SONORA.md, apartado 4, con los cambios de Josemi del
    // 2/12/2026). Sin nada de Unity: la usa DirectorMusica en el juego y tools/musica/SimuladorMusica fuera de Unity.
    //
    //   · La música de juego suena SIEMPRE, muy de fondo (unos −27 dB respecto a los efectos), con un paso bajo suave para
    //     que no compita con los pasos, la estufa y el bosque. No hay tramos de silencio.
    //   · Cada momento tiene su tema (juego_manana, juego_pueblo, juego_tarde, juego_noche, juego_puerta, juego_caza,
    //     juego_madrugada, juego_abuelo) y cada tema sus capas (<id>_base, <id>_melodia, <id>_tension), o el tema entero.
    //   · Las capas suben y bajan con el día (jueves entera; viernes faltan notas y entra la tensión; sábado la melodía
    //     desafina y la tensión manda), la niebla (3 o más: solo la base), el ánimo (bajo: menos notas, más eco) y el
    //     peligro (sube la tensión; la caza y la puerta, también el volumen).
    //   · Baja a casi nada en las conversaciones; desaparece bajo la radio, la tele y las vistas con sonido; en el hueco
    //     del director de silencio baja mucho en 1–2 s y vuelve despacio; con un inquietante cercano baja 3 dB medio
    //     segundo. Nunca bloquea ni retrasa un efecto.
    //   · Los cambios de tema esperan al siguiente compás (60 BPM, 4 pulsos) y se hacen con fundido cruzado.
    // Todo ajustable en Assets/Resources/Sonido/musica.json. Si no existe ningún archivo de música, no suena nada.
    // =====================================================================================================================

    [Serializable]
    public class RangoMusica
    {
        public float min, max;
        public RangoMusica() { }
        public RangoMusica(float a, float b) { min = a; max = b; }
        public float En(double u) { return (float)(min + (max - min) * u); }
    }

    /// <summary>Un tema de juego (musica.json → temas).</summary>
    [Serializable]
    public class TemaMusica
    {
        public string id;
        public string nota;
        /// <summary>Volumen relativo del tema (1 = el general).</summary>
        public float volumen = 1f;
        /// <summary>Cuánto sube el volumen del tema con el peligro entero (0,8 = ×1,8). La caza y la puerta, más.</summary>
        public float subePeligro = 0.15f;
        /// <summary>Con niebla alta la tensión sigue (la caza y la puerta no tienen melodía: son tensión).</summary>
        public bool ignoraNiebla;
        /// <summary>Si faltan los archivos de este tema, el que suena en su lugar (vacío = el que ya sonaba).</summary>
        public string respaldo;
    }

    /// <summary>Cómo suenan las capas cada día de partida (musica.json → dias). dia 0 = prólogo.</summary>
    [Serializable]
    public class CapasDia
    {
        public int dia;
        public string nota;
        public float melodia = 1f, tension = 0f;
        /// <summary>Fracción del tiempo en que la melodía calla a ratos (faltan notas). 0 = entera.</summary>
        public float huecosMelodia = 0f;
        /// <summary>Profundidad del tono inestable de la melodía (0,012 = ±1,2 %). 0 = afinada.</summary>
        public float desafinar = 0f;
        /// <summary>Paso bajo propio de la melodía, en Hz (0 = el general).</summary>
        public float corteMelodia = 0f;
    }

    /// <summary>Una regla de una canción dentro del mundo (musica.json → radio).</summary>
    [Serializable]
    public class ReglaRadio
    {
        public string aparato;              // furgoneta, bar, abuelo
        public string pista;                // radio_cancion_1…
        public string nota;
        public int diaMin = 0, diaMax = 99;
        public string sentido;              // ida / vuelta / vacío = los dos (solo furgoneta)
        public float prob = 1f;
        public string inicio = "azar";      // azar, principio, mitad
        /// <summary>Fracción de la canción en que la estática se la come y ya no vuelve (-1 = no se corta).</summary>
        public float corte = -1f;
        public float volumen = 0.3f;
    }

    /// <summary>El truco (BANDA_SONORA.md, apartado 2): desde el viernes, la canción alegre del jueves, lenta y comida por la estática.</summary>
    [Serializable]
    public class TrucoRadio
    {
        public bool activo = true;
        public int diaMin = 2;
        public float prob = 0.35f;
        public List<string> pistas = new List<string>();
        public List<string> aparatos = new List<string>();
        public float tono = 0.86f;
        public float estatica = 0.55f;
        /// <summary>0–1: cuánto se come la estática la voz (la canción se hunde a ratos y la estática sube).</summary>
        public float comeVoz = 0.65f;
        public float volumen = 0.26f;
    }

    /// <summary>Un programa de la tele con canción (musica.json → tele).</summary>
    [Serializable]
    public class ProgramaTele
    {
        public string programa;             // id de tele.json (concurso, dibujos, pelicula, fin_emision)
        public string pista;                // tele_concurso…
        public float volumen = 0.3f;
    }

    [Serializable]
    public class ConfigMusica
    {
        public int version = 1;
        public string nota;
        public bool activo = true;
        public string carpeta = "Audio/Musica/";

        // ---- Nivel y color
        /// <summary>Volumen de la música de juego (0,045 ≈ −27 dB respecto a un efecto a 1).</summary>
        public float volumenGeneral = 0.045f;
        /// <summary>Paso bajo suave de toda la música de juego, en Hz.</summary>
        public float corteGeneral = 2400f;

        // ---- Pulso y cambios de tema
        public float bpm = 60f;
        public int pulsosPorCompas = 4;
        public int compasesFundido = 2;
        /// <summary>Segundos de la primera entrada (desde nada).</summary>
        public float entradaInicial = 8f;
        /// <summary>Un tema no se cambia por otro antes de estos segundos (salvo la caza y la puerta).</summary>
        public float permanenciaMinima = 16f;
        /// <summary>Segundos que tardan las capas en llegar a su nuevo nivel.</summary>
        public float capasTiempo = 6f;

        // ---- Temas y momentos
        public List<TemaMusica> temas = new List<TemaMusica>();
        public string temaPrologoTarde = "juego_tarde", temaPrologoNoche = "juego_noche", temaPrologoMadrugada = "juego_madrugada";
        public string temaManana = "juego_manana", temaDiaCabana = "juego_manana", temaPueblo = "juego_pueblo";
        public string temaTarde = "juego_tarde", temaNoche = "juego_noche", temaMadrugada = "juego_madrugada";
        public string temaPuerta = "juego_puerta", temaCaza = "juego_caza", temaAbuelo = "juego_abuelo";
        public float cazaDistancia = 22f, cazaDistanciaSale = 32f;
        public List<CapasDia> dias = new List<CapasDia>();

        // ---- Niebla, ánimo y peligro
        public int nieblaSoloBase = 3;
        /// <summary>El tema entero (sin capas) con niebla alta: se queda a este nivel.</summary>
        public float enteroConNiebla = 0.7f;
        public int animoPleno = 6;
        public float animoMelodiaMin = 0.35f;
        public float animoHuecosExtra = 0.25f;
        /// <summary>Eco de la melodía con el ánimo en 0 (0–1).</summary>
        public float animoEcoMax = 0.6f;
        public float peligroTension = 0.7f;
        public RangoMusica huecoMelodia = new RangoMusica(2f, 6f);

        // ---- Lo que la baja (factor y segundos de bajada y de vuelta)
        public float conversacion = 0.12f, conversacionBaja = 1f, conversacionSube = 3f;
        public float mundo = 0f, mundoBaja = 0.8f, mundoSube = 4f;
        public float hueco = 0.05f, huecoBaja = 1.5f, huecoSube = 10f;
        /// <summary>Con un inquietante cercano: 0,7 ≈ −3 dB, medio segundo, y vuelve sola.</summary>
        public float inquietante = 0.7f, inquietanteDura = 0.5f, inquietanteBaja = 0.12f, inquietanteSube = 1.5f;
        public float apagadoBaja = 1f, apagadoSube = 4f;
        /// <summary>Emisores de BosqueSonido que cuentan como «suena algo en el mundo» (la tele, las voces por radio).</summary>
        public List<string> emisoresMundo = new List<string>();

        // ---- Momentos contados (cierre de la demo, finales, créditos)
        public float cierreVolumen = 0.35f, finalVolumen = 0.5f, creditosVolumen = 0.55f, contadosFundido = 4f;
        /// <summary>El cierre de la demo bajo la tarjeta (antes de «Continuará»), y cuánto se aparta bajo la voz de Varela.</summary>
        public float cierreVolumenTarjeta = 0.18f, cierreBajoVoz = 0.45f;

        // ---- Canciones dentro del mundo
        public float radioGraves = 380f, radioAgudos = 3200f, radioSaturacion = 0.35f;
        public float radioViejaAgudos = 2400f, radioViejaSaturacion = 0.5f;
        public string estaticaClip = "Audio/Sint/estatica_radio_bucle";
        public float estaticaVolumen = 0.05f;
        public float furgonetaPaneo = 0.55f;
        /// <summary>Con «inicio: mitad» y corte: cuántos segundos antes del corte empieza (el viaje dura 6–10 s; el bar, lo que estés).</summary>
        public float furgonetaAntesDelCorte = 4f, barAntesDelCorte = 30f;
        public string barAncla = "bar";
        public float barAlcance = 14f;
        public string abueloImagen = "casa_abuelo";
        public string abueloPista = "radio_copla";
        /// <summary>La imagen en la que se ve el radiocasete (casa_abuelo_cocina: «una radio con el dial encendido»): ahí empieza la copla.</summary>
        public string abueloRadioImagen = "casa_abuelo_cocina";
        public float abueloVolumen = 0.22f;
        public float teleVozFactor = 0.3f;
        public List<ReglaRadio> radio = new List<ReglaRadio>();
        public TrucoRadio truco = new TrucoRadio();
        public List<ProgramaTele> tele = new List<ProgramaTele>();

        public float Compas { get { return Math.Max(1, pulsosPorCompas) * 60f / Math.Max(1f, bpm); } }

        public TemaMusica Tema(string id)
        {
            if (temas != null) foreach (var t in temas) if (t != null && t.id == id) return t;
            return null;
        }

        /// <summary>Las capas del día (el más alto que no pase de «dia»; si no hay ninguno, entera).</summary>
        public CapasDia Dia(int dia)
        {
            CapasDia mejor = null;
            if (dias != null)
                foreach (var d in dias)
                    if (d != null && d.dia <= dia && (mejor == null || d.dia > mejor.dia)) mejor = d;
            return mejor ?? new CapasDia();
        }

        public List<string> Validar()
        {
            var l = new List<string>();
            if (volumenGeneral <= 0f || volumenGeneral > 0.5f) l.Add("volumenGeneral fuera de 0–0,5 (" + volumenGeneral + ")");
            if (bpm <= 0f) l.Add("bpm debe ser mayor que 0");
            if (temas == null || temas.Count == 0) l.Add("no hay temas");
            else foreach (var t in temas) if (t == null || string.IsNullOrEmpty(t.id)) l.Add("un tema sin id");
            if (radio != null) foreach (var r in radio) if (r == null || string.IsNullOrEmpty(r.pista) || string.IsNullOrEmpty(r.aparato)) l.Add("una regla de radio sin pista o sin aparato");
            return l;
        }
    }

    /// <summary>Lo que el director lee del juego cada fotograma.</summary>
    public class ContextoMusica
    {
        /// <summary>manana, dia, tarde, noche, madrugada.</summary>
        public string fase = "tarde";
        public bool prologo;
        /// <summary>cabana, pueblo.</summary>
        public string lugar = "cabana";
        public int dia;                     // 0 = prólogo; 1 jueves, 2 viernes, 3 sábado
        public int niebla;                  // 0–5
        public int animo = -1;              // 0–10; -1 = no se sabe (entero)
        public float peligro;               // 0–1
        public float cazadorDistancia = float.PositiveInfinity;
        public bool visitante;              // alguien llama a la puerta
        public bool abuelo;                 // en casa del abuelo
        public bool conversacion;
        public bool mundo;                  // radio, tele, vista con sonido, canción dentro del mundo
        public bool hueco;                  // el director de silencio ha pedido el hueco
        public bool inquietante;            // un inquietante cercano acaba de sonar (un pulso)
        public bool apagado;                // negro, muerte, viaje, momento contado
    }

    /// <summary>Una orden para quien hace sonar: arranca el tema en esta voz desde este segundo.</summary>
    public struct OrdenMusica
    {
        public int voz;
        public string tema;
        public float desde;
        public bool entero;
    }

    /// <summary>Cómo suena ahora una voz (dos voces para los fundidos cruzados).</summary>
    public class VozMusica
    {
        public string tema;
        public bool entero;                 // el tema sin capas: solo suena «base»
        public double inicio;               // segundo de juego en que empezó a sonar desde «desde»
        public float desde;
        public float fundido;               // 0–1
        public float objetivoFundido;
        public float velFundido;
        public readonly float[] capas = new float[3];     // volumen final de base, melodía y tensión (0–1)
        public float tonoMelodia = 1f;
        public float corteMelodia;
        public float ecoMelodia;
        public bool Suena { get { return tema != null && (fundido > 0.0001f || objetivoFundido > 0f); } }
    }

    public struct RegistroMusica
    {
        public double t;
        public string que, detalle;
        public override string ToString()
        {
            int s = (int)Math.Floor(t);
            return (s / 60).ToString("00") + ":" + (s % 60).ToString("00") + "  " + que.PadRight(9) + " " + detalle;
        }
    }

    public sealed class NucleoMusica
    {
        public const int Base = 0, Melodia = 1, Tension = 2;
        public static readonly string[] SufijoCapa = { "_base", "_melodia", "_tension" };

        public readonly ConfigMusica Config;
        readonly Random azar;
        readonly Func<string, float> duracion;
        readonly Dictionary<string, bool> enteros = new Dictionary<string, bool>();
        readonly Dictionary<string, float> largos = new Dictionary<string, float>();

        public readonly VozMusica[] Voces = { new VozMusica(), new VozMusica() };
        public int Activa { get; private set; }
        public string TemaPedido { get; private set; }
        public string TemaActual { get { return Voces[Activa].tema; } }
        public readonly List<OrdenMusica> Ordenes = new List<OrdenMusica>();
        public readonly List<RegistroMusica> Historia = new List<RegistroMusica>();
        public Action<RegistroMusica> AlRegistrar;

        // Factores que la bajan, cada uno con su suavizado.
        float fConversacion = 1f, fMundo = 1f, fHueco = 1f, fInquietante = 1f, fApagado = 1f;
        double finInquietante = double.NegativeInfinity;
        // Capas suavizadas (antes del fundido y de los factores).
        readonly float[] capaNivel = new float[3];
        float volTema = 1f;
        // La melodía que calla a ratos.
        bool melodiaCallada;
        double proximoCambioMelodia;
        float puertaMelodia = 1f;
        // Cambio de tema pendiente (espera al compás).
        string temaPendiente;
        double cambioEn = double.NaN, ultimoCambio = double.NegativeInfinity;
        bool cazando;
        double ultimoT;
        bool empezado;

        /// <summary>duracion(ruta relativa a la carpeta, sin extensión) = segundos del clip, o 0 si no existe.</summary>
        public NucleoMusica(ConfigMusica config, int semilla, Func<string, float> duracion)
        {
            Config = config ?? new ConfigMusica();
            azar = new Random(semilla);
            this.duracion = duracion ?? (s => 0f);
            foreach (var t in Config.temas)
            {
                if (t == null || string.IsNullOrEmpty(t.id)) continue;
                float b = Largo(t.id + SufijoCapa[Base]);
                if (b > 0f) { enteros[t.id] = false; largos[t.id] = b; continue; }
                float e = Largo(t.id);
                if (e > 0f) { enteros[t.id] = true; largos[t.id] = e; }
            }
        }

        float Largo(string id) { try { return Math.Max(0f, duracion(id)); } catch (Exception) { return 0f; } }

        /// <summary>¿Hay algún tema de juego con archivo? Si no, el director no hace nada.</summary>
        public bool HayMusica { get { return Config.activo && enteros.Count > 0; } }
        public bool Existe(string tema) { return tema != null && enteros.ContainsKey(tema); }
        public bool EsEntero(string tema) { bool e; return enteros.TryGetValue(tema ?? "", out e) && e; }
        /// <summary>¿Tiene el tema esta capa? (el entero solo tiene la base)</summary>
        public bool TieneCapa(string tema, int capa)
        {
            if (!Existe(tema)) return false;
            if (EsEntero(tema)) return capa == Base;
            return capa == Base || Largo(tema + SufijoCapa[capa]) > 0f;
        }
        public IEnumerable<string> TemasConArchivo { get { return enteros.Keys; } }

        public double Azar() { return azar.NextDouble(); }

        void Registrar(double t, string que, string detalle)
        {
            var r = new RegistroMusica { t = t, que = que, detalle = detalle };
            Historia.Add(r);
            if (Historia.Count > 400) Historia.RemoveAt(0);
            if (AlRegistrar != null) try { AlRegistrar(r); } catch (Exception) { }
        }

        // ================================================================== qué tema toca

        /// <summary>El tema que pide el momento (sin mirar si existe).</summary>
        public string TemaDelMomento(ContextoMusica c)
        {
            var k = Config;
            float dist = c.cazadorDistancia;
            cazando = cazando ? dist <= k.cazaDistanciaSale : dist <= k.cazaDistancia;
            if (cazando) return k.temaCaza;
            if (c.visitante) return k.temaPuerta;
            if (c.abuelo) return k.temaAbuelo;
            if (c.prologo)
                return c.fase == "madrugada" ? k.temaPrologoMadrugada : c.fase == "noche" ? k.temaPrologoNoche : k.temaPrologoTarde;
            if (c.lugar == "pueblo")
                return c.fase == "noche" || c.fase == "madrugada" ? k.temaNoche : c.fase == "tarde" ? k.temaTarde : k.temaPueblo;
            switch (c.fase)
            {
                case "manana": return k.temaManana;
                case "dia": return k.temaDiaCabana;
                case "noche": return k.temaNoche;
                case "madrugada": return k.temaMadrugada;
                default: return k.temaTarde;
            }
        }

        /// <summary>El tema que va a sonar: el del momento o su respaldo si no tiene archivo (null = el que ya sonaba).</summary>
        public string TemaConArchivo(string tema)
        {
            for (int i = 0; i < 4 && tema != null; i++)
            {
                if (Existe(tema)) return tema;
                var t = Config.Tema(tema);
                tema = t != null && !string.IsNullOrEmpty(t.respaldo) ? t.respaldo : null;
            }
            return null;
        }

        bool Urgente(string tema) { return tema == Config.temaCaza || tema == Config.temaPuerta; }

        // ================================================================== cada fotograma

        public void Actualizar(double t, ContextoMusica c)
        {
            Ordenes.Clear();
            if (!HayMusica || c == null) return;
            float dt = empezado ? (float)Math.Max(0, Math.Min(0.25, t - ultimoT)) : 0f;
            ultimoT = t;
            empezado = true;
            var k = Config;

            // 1. El tema.
            string quiere = TemaConArchivo(TemaDelMomento(c)) ?? TemaActual;
            TemaPedido = quiere;
            var activa = Voces[Activa];
            if (quiere != null && activa.tema == null)
            {
                Arrancar(t, quiere, k.entradaInicial, "entra");
            }
            else if (quiere != null && quiere != activa.tema)
            {
                if (temaPendiente != quiere)
                {
                    temaPendiente = quiere;
                    bool urgente = Urgente(quiere) || Urgente(activa.tema);
                    double noAntes = urgente ? t : Math.Max(t, ultimoCambio + k.permanenciaMinima);
                    cambioEn = SiguienteCompas(activa, noAntes);
                    Registrar(t, "espera", quiere + " al compás (" + Hora(cambioEn) + ")");
                }
            }
            else if (temaPendiente != null) { temaPendiente = null; cambioEn = double.NaN; }
            if (temaPendiente != null && t >= cambioEn)
            {
                Arrancar(t, temaPendiente, k.compasesFundido * k.Compas, "cambia");
                temaPendiente = null; cambioEn = double.NaN;
            }

            // 2. Los factores que la bajan.
            if (c.inquietante) finInquietante = t + k.inquietanteDura;
            fConversacion = Hacia(fConversacion, c.conversacion ? k.conversacion : 1f, c.conversacion ? k.conversacionBaja : k.conversacionSube, dt);
            fMundo = Hacia(fMundo, c.mundo ? k.mundo : 1f, c.mundo ? k.mundoBaja : k.mundoSube, dt);
            fHueco = Hacia(fHueco, c.hueco ? k.hueco : 1f, c.hueco ? k.huecoBaja : k.huecoSube, dt);
            bool dip = t < finInquietante;
            fInquietante = Hacia(fInquietante, dip ? k.inquietante : 1f, dip ? k.inquietanteBaja : k.inquietanteSube, dt);
            fApagado = Hacia(fApagado, c.apagado ? 0f : 1f, c.apagado ? k.apagadoBaja : k.apagadoSube, dt);

            // 3. Las capas del momento.
            var dia = k.Dia(c.dia);
            var tema = k.Tema(Voces[Activa].tema) ?? new TemaMusica();
            float animo = c.animo < 0 ? 1f : Clamp01(c.animo / (float)Math.Max(1, k.animoPleno));
            bool niebla = c.niebla >= k.nieblaSoloBase;
            float peligro = Clamp01(c.peligro);
            float[] obj = new float[3];
            obj[Base] = 1f;
            obj[Melodia] = niebla ? 0f : Clamp01(dia.melodia * Lerp(k.animoMelodiaMin, 1f, animo));
            obj[Tension] = niebla && !tema.ignoraNiebla ? 0f : Clamp01(dia.tension + k.peligroTension * peligro);
            float objVol = tema.volumen * (1f + tema.subePeligro * peligro);
            if (EsEntero(Voces[Activa].tema) && niebla) objVol *= k.enteroConNiebla;
            float vel = 1f / Math.Max(0.1f, k.capasTiempo);
            for (int i = 0; i < 3; i++) capaNivel[i] = Mover(capaNivel[i], obj[i], vel, dt);
            volTema = Mover(volTema, objVol, vel * Math.Max(1f, objVol), dt);

            // 4. La melodía que calla a ratos (faltan notas): más huecos con el día y con el ánimo bajo.
            float huecos = Clamp01(dia.huecosMelodia + (1f - animo) * k.animoHuecosExtra);
            if (huecos <= 0.001f) { melodiaCallada = false; }
            else if (t >= proximoCambioMelodia)
            {
                melodiaCallada = !melodiaCallada;
                float callada = k.huecoMelodia.En(azar.NextDouble());
                float suena = callada * (1f - huecos) / Math.Max(0.05f, huecos) * (float)(0.5 + azar.NextDouble());
                proximoCambioMelodia = t + (melodiaCallada ? callada : Math.Max(1.5f, suena));
            }
            puertaMelodia = Mover(puertaMelodia, melodiaCallada ? 0f : 1f, 1f / 0.7f, dt);

            // 5. El tono inestable (sábado) y el eco (ánimo bajo). Media cero: las capas no se desfasan.
            float tono = 1f + dia.desafinar * (float)(0.6 * Math.Sin(t * 2 * Math.PI / 7.3) + 0.4 * Math.Sin(t * 2 * Math.PI / 3.1 + 1.0));
            float eco = (1f - animo) * k.animoEcoMax;

            // 6. Los fundidos y el volumen final de cada capa de cada voz.
            float factores = fConversacion * fMundo * fHueco * fInquietante * fApagado;
            for (int v = 0; v < 2; v++)
            {
                var voz = Voces[v];
                if (voz.tema == null) continue;
                voz.fundido = Mover(voz.fundido, voz.objetivoFundido, voz.velFundido, dt);
                if (voz.fundido <= 0.0001f && voz.objetivoFundido <= 0f) { Registrar(t, "sale", voz.tema); voz.tema = null; for (int i = 0; i < 3; i++) voz.capas[i] = 0f; continue; }
                // Fundido de igual potencia: a mitad no hay bache.
                float f = (float)Math.Sin(voz.fundido * Math.PI * 0.5);
                float g = k.volumenGeneral * volTema * f * factores;
                voz.capas[Base] = Clamp01(g * capaNivel[Base]);
                voz.capas[Melodia] = voz.entero ? 0f : Clamp01(g * capaNivel[Melodia] * puertaMelodia);
                voz.capas[Tension] = voz.entero ? 0f : Clamp01(g * capaNivel[Tension]);
                voz.tonoMelodia = voz.entero ? 1f + (tono - 1f) * 0.5f : tono;
                voz.corteMelodia = dia.corteMelodia > 0f ? dia.corteMelodia : k.corteGeneral;
                voz.ecoMelodia = eco;
            }
        }

        void Arrancar(double t, string tema, float fundido, string que)
        {
            var k = Config;
            int nueva = Voces[Activa].tema == null ? Activa : 1 - Activa;
            var vieja = Voces[Activa];
            if (nueva != Activa && vieja.tema != null)
            {
                vieja.objetivoFundido = 0f;
                vieja.velFundido = 1f / Math.Max(0.1f, fundido);
            }
            var v = Voces[nueva];
            if (v.tema != null) Registrar(t, "corta", v.tema);
            v.tema = tema;
            v.entero = EsEntero(tema);
            v.fundido = 0f;
            v.objetivoFundido = 1f;
            v.velFundido = 1f / Math.Max(0.1f, fundido);
            // Desde un compás al azar del tema: la misma música no empieza siempre igual.
            float largo; largos.TryGetValue(tema, out largo);
            int compases = (int)Math.Floor(largo / k.Compas);
            v.desde = compases > 2 ? (float)(azar.Next(0, compases - 1) * k.Compas) : 0f;
            v.inicio = t;
            Activa = nueva;
            ultimoCambio = t;
            Ordenes.Add(new OrdenMusica { voz = nueva, tema = tema, desde = v.desde, entero = v.entero });
            Registrar(t, que, tema + (v.entero ? " (entero)" : "") + " desde " + v.desde.ToString("0") + " s, fundido " + fundido.ToString("0.0") + " s");
        }

        /// <summary>El primer comienzo de compás del tema que suena a partir de «noAntes».</summary>
        public double SiguienteCompas(VozMusica v, double noAntes)
        {
            if (v == null || v.tema == null) return noAntes;
            double c = Config.Compas;
            double pasado = noAntes - v.inicio;
            double n = Math.Ceiling(pasado / c - 1e-9);
            return v.inicio + n * c;
        }

        /// <summary>Volumen total que suena ahora (todas las capas de las dos voces).</summary>
        public float Total
        {
            get { float s = 0f; foreach (var v in Voces) if (v.tema != null) s += v.capas[0] + v.capas[1] + v.capas[2]; return s; }
        }

        public float FactorAhora { get { return fConversacion * fMundo * fHueco * fInquietante * fApagado; } }
        public float FactorInquietante { get { return fInquietante; } }
        public bool MelodiaCallada { get { return melodiaCallada; } }

        static string Hora(double t) { int s = (int)Math.Floor(t); return (s / 60).ToString("00") + ":" + (s % 60).ToString("00"); }

        /// <summary>De «actual» a «objetivo» en «segundos» (recorrido entero 0–1), lineal.</summary>
        static float Hacia(float actual, float objetivo, float segundos, float dt)
        {
            return Mover(actual, objetivo, 1f / Math.Max(0.05f, segundos), dt);
        }

        static float Mover(float a, float b, float vel, float dt)
        {
            float d = b - a, paso = vel * dt;
            if (Math.Abs(d) <= paso) return b;
            return a + Math.Sign(d) * paso;
        }

        static float Clamp01(float x) { return x < 0f ? 0f : x > 1f ? 1f : x; }
        static float Lerp(float a, float b, float u) { return a + (b - a) * Clamp01(u); }
    }

    // =====================================================================================================================
    // Canciones dentro del mundo: qué suena en cada aparato (sin Unity, para probarlo fuera).
    // =====================================================================================================================

    public class PlanRadio
    {
        public string aparato, pista;
        public bool truco;
        public float tono = 1f, volumen = 0.3f, estatica, comeVoz;
        public float inicioFraccion = -1f;  // -1 = al azar
        public float corte = -1f;           // fracción en que la estática se la come
        public override string ToString()
        {
            return aparato + ": " + pista + (truco ? " (EL TRUCO: tono " + tono.ToString("0.00") + ", estática " + estatica.ToString("0.00") + ")" : "")
                   + (corte >= 0f ? " (se corta al " + (corte * 100f).ToString("0") + " %)" : "");
        }
    }

    public static class EleccionRadio
    {
        /// <summary>
        /// Qué suena en un aparato (furgoneta, bar). existe(pista) dice si hay archivo. null = nada (el aparato no suena o no
        /// hay archivo). El truco va primero: desde el viernes, con su probabilidad, la canción alegre del jueves deformada.
        /// </summary>
        public static PlanRadio Elegir(ConfigMusica k, string aparato, int dia, string sentido, Func<double> azar, Func<string, bool> existe)
        {
            if (k == null || existe == null || azar == null) return null;
            var tr = k.truco;
            if (tr != null && tr.activo && dia >= tr.diaMin && (tr.aparatos == null || tr.aparatos.Count == 0 || tr.aparatos.Contains(aparato))
                && tr.pistas != null && tr.pistas.Count > 0 && azar() < tr.prob)
            {
                var pistas = new List<string>();
                foreach (var p in tr.pistas) if (!string.IsNullOrEmpty(p) && existe(p)) pistas.Add(p);
                if (pistas.Count > 0)
                    return new PlanRadio
                    {
                        aparato = aparato, pista = pistas[(int)(azar() * pistas.Count) % pistas.Count], truco = true,
                        tono = tr.tono, volumen = tr.volumen, estatica = tr.estatica, comeVoz = tr.comeVoz
                    };
            }
            if (k.radio == null) return null;
            foreach (var r in k.radio)
            {
                if (r == null || r.aparato != aparato || dia < r.diaMin || dia > r.diaMax) continue;
                if (!string.IsNullOrEmpty(r.sentido) && !string.IsNullOrEmpty(sentido) && r.sentido != sentido) continue;
                if (!existe(r.pista)) continue;
                if (azar() >= r.prob) return null;           // la primera regla que encaja decide: o suena o el aparato calla
                return new PlanRadio
                {
                    aparato = aparato, pista = r.pista, volumen = r.volumen, estatica = k.estaticaVolumen,
                    inicioFraccion = r.inicio == "principio" ? 0f : r.inicio == "mitad" ? 0.5f : -1f,
                    corte = r.corte
                };
            }
            return null;
        }

        /// <summary>
        /// Lo que se oye de la canción en el truco (0–1) y cuánto sube la estática, en el segundo t: la voz se hunde a ratos.
        /// Media alta al principio y cada vez más comida. Determinista con t (para el simulador).
        /// </summary>
        public static void Comida(double t, float comeVoz, out float cancion, out float estatica)
        {
            double ola = 0.5 + 0.5 * Math.Sin(t * 1.7) * Math.Sin(t * 0.43 + 2.0);   // 0–1, irregular
            double hundida = Math.Max(0, ola - (1 - comeVoz)) / Math.Max(0.05, comeVoz);
            cancion = (float)(1 - 0.85 * hundida);
            estatica = (float)(0.35 + 0.65 * hundida);
        }

        /// <summary>Con corte: la canción suena entera hasta la fracción «corte» y la estática se la come en 1,5 s.</summary>
        public static void Corte(float posicion, float largo, float corte, out float cancion, out float estatica)
        {
            cancion = 1f; estatica = 0f;
            if (corte < 0f || largo <= 0f) return;
            float tCorte = corte * largo;
            float u = (posicion - tCorte) / 1.5f;
            if (u <= 0f) return;
            u = Math.Min(1f, u);
            cancion = 1f - u;
            estatica = u;
        }
    }
}
