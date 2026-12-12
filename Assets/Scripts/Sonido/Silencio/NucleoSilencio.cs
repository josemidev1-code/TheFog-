using System;
using System.Collections.Generic;

namespace TheFog.Sonido
{
    // =====================================================================================================================
    // Hilo sonido y silencio (SONIDO_Y_SILENCIO.md): la lógica del director de silencio, sin nada de Unity, para poder
    // probarla con .NET (tools/sonido/SimuladorSilencio). Aquí se decide QUÉ suena y CUÁNDO; dónde y cómo lo hace sonar
    // DirectorSilencio (MonoBehaviour). Los datos salen de Resources/Sonido/silencio.json (ConfigSilencio).
    //
    // Las reglas que aplica:
    //   · Presupuesto: como mucho un sonido inquietante cada 90–180 s. El hueco se alarga de día y en la primera hora, y se
    //     acorta (nunca por debajo del mínimo) con la noche, la niebla y los días. Un turno puede quedarse en nada: si no ha
    //     pasado nada en un rato, no se rellena.
    //   · Nunca dos del mismo tipo seguidos. Memoria de 10 minutos por sonido (por id).
    //   · El hueco antes: HuecoAntes(s) va quitando el ambiente en 2–4 s, lo sostiene y lo devuelve despacio. Mientras dura
    //     (y un rato después) no se concede nada inquietante.
    //   · En negro (las transiciones) no se concede nada, y al volver hay una calma.
    //   · La respiración de Daniel sube con el miedo (ánimo bajo, algo cerca, el hueco). Es lo único que sube.
    //   · Noche casi muda; con niebla 3 o más, sin viento.
    // =====================================================================================================================

    [Serializable]
    public class RangoSilencio
    {
        public float min, max;
        public RangoSilencio() { }
        public RangoSilencio(float a, float b) { min = a; max = b; }
        public float En(double u) { return (float)(min + (max - min) * u); }
    }

    /// <summary>Un sonido inquietante del catálogo: pequeño, cercano, con fuente en el mundo.</summary>
    [Serializable]
    public class EntradaInquietante
    {
        public string id;
        /// <summary>Familia («madera», «roce», «respiracion», «paso», «goteo», «perro», «rama», «metal», «viento»…).
        /// Nunca suenan dos del mismo tipo seguidos.</summary>
        public string tipo;
        public string nota;
        /// <summary>Rutas de Resources sin extensión. Se elige una al azar.</summary>
        public List<string> clips = new List<string>();
        public RangoSilencio volumen = new RangoSilencio(0.2f, 0.3f);
        public RangoSilencio tono = new RangoSilencio(0.95f, 1.05f);
        /// <summary>Metros desde los pies de Daniel (o desde la puerta en «porche»).</summary>
        public RangoSilencio distancia = new RangoSilencio(2f, 4f);
        public RangoSilencio altura = new RangoSilencio(0.3f, 2f);
        public float alcance = 16f;
        /// <summary>pared · fuera_pared · techo · detras · lejos · porche · cerca</summary>
        public string donde = "pared";
        /// <summary>interior · exterior · torre · pueblo. Vacío = en cualquier sitio.</summary>
        public List<string> lugares = new List<string>();
        /// <summary>dia · tarde · noche · madrugada. Vacío = a cualquier hora.</summary>
        public List<string> momentos = new List<string>();
        public int nieblaMin = 0, nieblaMax = 5, diaMin = 0;
        /// <summary>Solo con el miedo por encima de esto (0–1). 0 = siempre.</summary>
        public float miedoMin = 0f;
        public float peso = 1f;
        /// <summary>Cuántas veces seguidas (pasos en el porche: 1–2) y cada cuánto.</summary>
        public int vecesMin = 1, vecesMax = 1;
        public RangoSilencio cada = new RangoSilencio(0.5f, 0.6f);
        /// <summary>Cuánta sala lleva (0 seco, 1 normal, 1,1 algo más).</summary>
        public float sala = 1f;
    }

    /// <summary>Volumen de un bucle con nombre (emisor de BosqueSonido o bucle de SonidoInquietante) y cuánto baja en el hueco.</summary>
    [Serializable]
    public class AjusteBucle
    {
        public string id;
        public float factor = 1f;
        /// <summary>Lo que queda en el fondo del hueco (0–1). Negativo = el general (huecoPiso).</summary>
        public float piso = -1f;
        public string nota;
    }

    [Serializable]
    public class ConfigSilencio
    {
        public int version = 1;
        public string nota;
        public bool activo = true;

        // ---- Presupuesto
        public float intervaloMin = 90f, intervaloMax = 180f;
        /// <summary>Nunca dos inquietantes en menos de esto, pase lo que pase.</summary>
        public float intervaloMinimoAbsoluto = 90f;
        /// <summary>Nada inquietante antes de esto (segundos de juego).</summary>
        public float esperaInicial = 150f;
        /// <summary>Segundos que el director espera con el turno abierto antes de usarlo él, por si otro sistema lo pide.</summary>
        public float cortesia = 4f;
        /// <summary>Si algún sistema ha pedido hace poco (menos de 90 s), el director le deja el turno hasta esto.</summary>
        public float cortesiaConPeticiones = 45f;
        public float memoriaSegundos = 600f;
        public float multDia = 1.5f, multTarde = 1.15f, multNoche = 0.9f, multMadrugada = 0.85f;
        public float primeraHora = 3600f, multPrimeraHora = 1.3f;
        public int nieblaAlta = 3;
        public float multNieblaAlta = 0.85f;
        /// <summary>Por cada día de partida después del primero, el hueco se multiplica por esto.</summary>
        public float multPorDia = 0.93f;
        /// <summary>Probabilidad de que un turno se quede en nada.</summary>
        public float saltarDia = 0.5f, saltarTarde = 0.35f, saltarNoche = 0.25f, saltarMadrugada = 0.2f;
        public float saltarPrimeraHora = 0.15f, saltarMenosPorNiebla = 0.04f, saltarMinimo = 0.08f;

        // ---- El hueco antes
        public float huecoMin = 2f, huecoMax = 4f;
        /// <summary>Cuánto se sostiene el casi nada después de la bajada (si nadie lo suelta antes).</summary>
        public float huecoSostener = 3f;
        public float huecoVuelta = 6f;
        public float huecoPiso = 0.06f;
        /// <summary>Tras un momento fuerte, nada inquietante durante esto.</summary>
        public float calmaTrasMomento = 40f;
        /// <summary>Tras un negro, nada inquietante durante esto.</summary>
        public float calmaTrasNegro = 20f;

        // ---- Lechos de BosqueSonido (0 viento, 1 viento interior, 2 grillos, 3 dron, 4 la noche)
        public float vientoDia = 0.75f, vientoTarde = 0.6f, vientoNoche = 0.3f, vientoMadrugada = 0.25f;
        /// <summary>Con niebla igual o mayor que esto, ni viento: el silencio de la niebla es la señal de peligro.</summary>
        public int nieblaSinViento = 3;
        public float grillosTarde = 0.6f, grillosNoche = 0.25f;
        public int grillosNieblaMax = 1;
        /// <summary>El dron no tiene fuente: 0.</summary>
        public float dron = 0f;
        public float lechoNoche = 0.5f;

        public List<AjusteBucle> emisores = new List<AjusteBucle>();
        public List<AjusteBucle> bucles = new List<AjusteBucle>();

        // ---- Respiración de Daniel
        public string respiracionClip = "Audio/Inquietante/Cuerpos/respiracion_bucle";
        public float respiracionMax = 0.12f;
        /// <summary>Por debajo de este miedo (0–1) no se oye.</summary>
        public float respiracionUmbral = 0.3f;
        public float respiracionSubida = 1.5f, respiracionBajada = 5f;
        /// <summary>Lo que el hueco suma al miedo mientras dura: se va todo y queda tu respiración.</summary>
        public float respiracionEnHueco = 0.45f;
        /// <summary>Con el ánimo (0–10) igual o por encima de esto no hay miedo por ánimo; en 0, miedo 1.</summary>
        public int animoSinMiedo = 5;
        /// <summary>Lo que baja por segundo el miedo que avisan otros sistemas (un cazador cerca).</summary>
        public float miedoCaida = 0.12f;

        // ---- Música: solo el menú y el cierre de la demo
        public string menuClip = "Audio/Sint/dron_bucle";
        public float menuVolumen = 0.08f, menuCorte = 380f, menuFundido = 4f;
        public float cierreVolumen = 0.3f;

        public List<EntradaInquietante> inquietantes = new List<EntradaInquietante>();

        /// <summary>Lo que no tiene sentido en los datos (para avisar en la consola y en la prueba).</summary>
        public List<string> Validar()
        {
            var l = new List<string>();
            if (intervaloMin < intervaloMinimoAbsoluto) l.Add("intervaloMin (" + intervaloMin + ") es menor que intervaloMinimoAbsoluto");
            if (intervaloMax < intervaloMin) l.Add("intervaloMax es menor que intervaloMin");
            if (huecoMin < 0.2f || huecoMax < huecoMin) l.Add("huecoMin/huecoMax no tienen sentido");
            if (memoriaSegundos < 0f) l.Add("memoriaSegundos negativo");
            var ids = new HashSet<string>();
            if (inquietantes == null) { l.Add("no hay lista de inquietantes"); return l; }
            foreach (var e in inquietantes)
            {
                if (e == null) { l.Add("entrada vacía"); continue; }
                if (string.IsNullOrEmpty(e.id)) l.Add("inquietante sin id");
                else if (!ids.Add(e.id)) l.Add("id repetido: " + e.id);
                if (string.IsNullOrEmpty(e.tipo)) l.Add(e.id + ": sin tipo");
                if (e.clips == null || e.clips.Count == 0) l.Add(e.id + ": sin clips");
                if (e.volumen == null || e.volumen.max > 0.6f) l.Add(e.id + ": volumen máximo por encima de 0,6 (los inquietantes son bajos)");
                if (e.peso <= 0f) l.Add(e.id + ": peso 0 o negativo");
                if (e.nieblaMin > e.nieblaMax) l.Add(e.id + ": nieblaMin > nieblaMax");
            }
            return l;
        }
    }

    /// <summary>Lo que el director sabe del momento. Lo rellena DirectorSilencio (o el simulador).</summary>
    public class ContextoSilencio
    {
        /// <summary>dia · tarde · noche · madrugada</summary>
        public string momento = "tarde";
        /// <summary>interior · exterior · torre · pueblo</summary>
        public string lugar = "interior";
        public int niebla;          // 0–5
        public int dia;             // día de partida (0 en el prólogo)
        /// <summary>Ánimo de Daniel 0–10; negativo = no se sabe (sin motor).</summary>
        public int animo = -1;
        /// <summary>La pantalla está en negro (una transición) o el sonido del mundo está callado.</summary>
        public bool enNegro;

        public bool EsNoche { get { return momento == "noche" || momento == "madrugada"; } }
    }

    /// <summary>Una línea de la historia de lo que ha pasado (para el simulador y la consola).</summary>
    public struct RegistroSilencio
    {
        public double t;
        public string que;      // «suena», «concede», «niega», «salta», «hueco», «anota», «negro»
        public string id, tipo, motivo;
        public override string ToString()
        {
            int s = (int)t;
            return (s / 60).ToString("00") + ":" + (s % 60).ToString("00") + "  " + que.PadRight(8) + " " + (id ?? "") +
                   (string.IsNullOrEmpty(tipo) ? "" : " [" + tipo + "]") + (string.IsNullOrEmpty(motivo) ? "" : " · " + motivo);
        }
    }

    public sealed class NucleoSilencio
    {
        public readonly ConfigSilencio Config;
        readonly Random azar;

        // Presupuesto
        double proximoTurno, ultimoInquietante = double.NegativeInfinity, ultimaPeticion = double.NegativeInfinity;
        string ultimoTipo;
        readonly Dictionary<string, double> memoria = new Dictionary<string, double>();
        bool programado;

        // Hueco
        double huecoInicio = double.NegativeInfinity, huecoBajada = 3, huecoSuelta = double.NegativeInfinity;
        string huecoMotivo;

        // Negro
        bool enNegro;

        // Miedo
        float miedoExterno;
        double tMiedo;

        ContextoSilencio ctx = new ContextoSilencio();
        double ahora;

        /// <summary>Lo que va pasando (se recorta a las últimas 400 líneas).</summary>
        public readonly List<RegistroSilencio> Historia = new List<RegistroSilencio>();
        /// <summary>Si alguien quiere enterarse en el momento (la consola de Unity, el simulador).</summary>
        public Action<RegistroSilencio> AlRegistrar;

        public NucleoSilencio(ConfigSilencio config, int semilla)
        {
            Config = config ?? new ConfigSilencio();
            azar = new Random(semilla);
        }

        public ContextoSilencio Contexto { get { return ctx; } }
        public double ProximoTurno { get { return proximoTurno; } }
        public string UltimoTipo { get { return ultimoTipo; } }
        public double UltimoInquietante { get { return ultimoInquietante; } }

        // ================================================================== reloj y contexto

        /// <summary>Cada fotograma (o cada poco): el reloj de juego en segundos y lo que se sabe del momento.</summary>
        public void Actualizar(double t, ContextoSilencio c)
        {
            if (c != null) ctx = c;
            double dt = Math.Max(0, t - ahora);
            ahora = t;
            if (!programado) { programado = true; proximoTurno = t + Config.esperaInicial; }

            // El miedo que avisan otros se va solo.
            if (t > tMiedo) miedoExterno = Math.Max(0f, miedoExterno - (float)(Config.miedoCaida * dt));

            // El negro: al entrar, nada; al salir, calma.
            if (ctx.enNegro != enNegro)
            {
                enNegro = ctx.enNegro;
                Registrar(t, enNegro ? "negro" : "luz", null, null, enNegro ? "empieza el negro" : "vuelve la imagen");
                if (!enNegro) Empujar(t + Config.calmaTrasNegro);
            }
        }

        // ================================================================== presupuesto

        /// <summary>
        /// El turno del director: si toca y hay algo que encaje, devuelve lo que debe sonar ahora (y lo apunta). Si no, null.
        /// Puede devolver null aunque toque: el turno se queda en silencio y se programa el siguiente.
        /// </summary>
        public EntradaInquietante Turno(double t)
        {
            if (!Config.activo || enNegro || EnHueco(t)) return null;
            if (t < proximoTurno + Config.cortesia) return null;
            // Hay quien pide (un cazador cerca, los puntos del pueblo): su sonido tiene sitio y fuente; se le deja el turno.
            if (t - ultimaPeticion < 90 && t < proximoTurno + Math.Max(Config.cortesia, Config.cortesiaConPeticiones)) return null;

            double pSaltar = ProbSaltar(t);
            if (azar.NextDouble() < pSaltar)
            {
                Registrar(t, "salta", null, null, "el turno se queda en nada (p=" + pSaltar.ToString("0.00") + ")");
                Programar(t, false);
                return null;
            }
            var e = Elegir(t);
            if (e == null)
            {
                Registrar(t, "salta", null, null, "nada encaja aquí ahora");
                Programar(t, false);
                return null;
            }
            Apuntar(t, e.id, e.tipo);
            Registrar(t, "suena", e.id, e.tipo, ctx.momento + ", " + ctx.lugar + ", niebla " + ctx.niebla + ", día " + ctx.dia);
            Programar(t, true);
            return e;
        }

        /// <summary>
        /// Otro sistema (un cazador que tararea, una persiana del pueblo, un paso que no coincide) pide hacer sonar algo
        /// inquietante. Se concede solo si el turno está abierto, no es del mismo tipo que el último, no ha sonado en los
        /// últimos 10 minutos, no hay hueco ni negro. Si se concede, gasta el turno.
        /// </summary>
        public bool Pedir(double t, string tipo, string id)
        {
            if (!Config.activo) return true;
            ultimaPeticion = t;
            string clave = string.IsNullOrEmpty(id) ? tipo : id;
            string porque = null;
            if (enNegro) porque = "en negro";
            else if (EnHueco(t)) porque = "hay un hueco";
            else if (t < proximoTurno) porque = "aún no toca (faltan " + (int)(proximoTurno - t) + " s)";
            else if (!string.IsNullOrEmpty(tipo) && tipo == ultimoTipo) porque = "mismo tipo que el último";
            else if (EnMemoria(t, clave)) porque = "sonó hace menos de " + (int)Config.memoriaSegundos + " s";
            if (porque != null)
            {
                Registrar(t, "niega", clave, tipo, porque);
                return false;
            }
            Apuntar(t, clave, tipo);
            Registrar(t, "concede", clave, tipo, "pedido por otro sistema");
            Programar(t, true);
            return true;
        }

        /// <summary>Algo guionizado ha sonado (una rama al ver la silueta): cuenta como el último y aleja el siguiente.</summary>
        public void Anotar(double t, string tipo, string id)
        {
            Apuntar(t, string.IsNullOrEmpty(id) ? tipo : id, tipo);
            Registrar(t, "anota", id, tipo, "suceso del guion");
            Empujar(t + Config.calmaTrasMomento);
        }

        void Apuntar(double t, string clave, string tipo)
        {
            ultimoInquietante = t;
            if (!string.IsNullOrEmpty(tipo)) ultimoTipo = tipo;
            if (!string.IsNullOrEmpty(clave)) memoria[clave] = t;
        }

        bool EnMemoria(double t, string clave)
        {
            double cuando;
            return !string.IsNullOrEmpty(clave) && memoria.TryGetValue(clave, out cuando) && t - cuando < Config.memoriaSegundos;
        }

        /// <summary>El siguiente turno. sonado = el anterior sonó (cuenta desde él); si no, desde ahora.</summary>
        void Programar(double t, bool sonado)   // sonado: solo para leerlo; el hueco cuenta desde ahora
        {
            double u = azar.NextDouble();
            double hueco = Config.intervaloMin + (Config.intervaloMax - Config.intervaloMin) * u;
            hueco *= Multiplicador(t);
            double siguiente = t + hueco;       // tras un turno en nada también: no se rellena
            // Pase lo que pase, nunca menos del mínimo desde el último que sonó.
            siguiente = Math.Max(siguiente, ultimoInquietante + Config.intervaloMinimoAbsoluto);
            proximoTurno = Math.Max(siguiente, t + 1);
        }

        void Empujar(double noAntesDe) { if (proximoTurno < noAntesDe) proximoTurno = noAntesDe; }

        /// <summary>Cuánto se estira (mayor que 1) o encoge (menor que 1) el hueco entre inquietantes ahora.</summary>
        public double Multiplicador(double t)
        {
            double m = 1;
            switch (ctx.momento)
            {
                case "dia": m *= Config.multDia; break;
                case "tarde": m *= Config.multTarde; break;
                case "noche": m *= Config.multNoche; break;
                case "madrugada": m *= Config.multMadrugada; break;
            }
            if (t < Config.primeraHora) m *= Config.multPrimeraHora;
            if (ctx.niebla >= Config.nieblaAlta) m *= Config.multNieblaAlta;
            if (ctx.dia > 1) m *= Math.Pow(Config.multPorDia, ctx.dia - 1);
            return m;
        }

        public double ProbSaltar(double t)
        {
            double p;
            switch (ctx.momento)
            {
                case "dia": p = Config.saltarDia; break;
                case "noche": p = Config.saltarNoche; break;
                case "madrugada": p = Config.saltarMadrugada; break;
                default: p = Config.saltarTarde; break;
            }
            if (t < Config.primeraHora) p += Config.saltarPrimeraHora;
            if (ctx.niebla >= Config.nieblaAlta) p -= Config.saltarMenosPorNiebla * (ctx.niebla - Config.nieblaAlta + 1);
            return Math.Min(0.95, Math.Max(Config.saltarMinimo, p));
        }

        /// <summary>Lo que encaja ahora: sitio, hora, niebla, día, miedo; ni el mismo tipo que el último ni nada en memoria.</summary>
        public List<EntradaInquietante> Candidatos(double t)
        {
            var l = new List<EntradaInquietante>();
            if (Config.inquietantes == null) return l;
            float miedo = Miedo(t);
            foreach (var e in Config.inquietantes)
            {
                if (e == null || string.IsNullOrEmpty(e.id) || e.peso <= 0f) continue;
                if (!string.IsNullOrEmpty(ultimoTipo) && e.tipo == ultimoTipo) continue;
                if (EnMemoria(t, e.id)) continue;
                if (e.lugares != null && e.lugares.Count > 0 && !e.lugares.Contains(ctx.lugar)) continue;
                if (e.momentos != null && e.momentos.Count > 0 && !e.momentos.Contains(ctx.momento)) continue;
                if (ctx.niebla < e.nieblaMin || ctx.niebla > e.nieblaMax) continue;
                if (ctx.dia < e.diaMin) continue;
                if (miedo < e.miedoMin) continue;
                l.Add(e);
            }
            return l;
        }

        EntradaInquietante Elegir(double t)
        {
            var l = Candidatos(t);
            if (l.Count == 0) return null;
            double total = 0;
            foreach (var e in l) total += e.peso;
            double r = azar.NextDouble() * total;
            foreach (var e in l)
            {
                r -= e.peso;
                if (r <= 0) return e;
            }
            return l[l.Count - 1];
        }

        /// <summary>Un número al azar en [0, 1) del mismo generador (para que el director elija clip, sitio y volumen).</summary>
        public double Azar() { return azar.NextDouble(); }

        // ================================================================== el hueco antes

        /// <summary>
        /// Antes de un momento fuerte: el ambiente se va en «segundos» (2–4 por defecto), se queda en casi nada y vuelve
        /// despacio. Si ya hay un hueco abajo, solo se alarga. Aleja el siguiente inquietante.
        /// </summary>
        public void HuecoAntes(double t, float segundos, string motivo)
        {
            float s = segundos > 0f ? Math.Max(0.2f, Math.Min(6f, segundos)) : (Config.huecoMin + Config.huecoMax) * 0.5f;
            if (FactorHueco(t) < 0.5f)
            {
                // Ya está bajando o abajo: se sostiene más, no se reinicia (no hay «rebote» del ambiente).
                huecoSuelta = Math.Max(huecoSuelta, t + s + Config.huecoSostener);
            }
            else
            {
                huecoInicio = t;
                huecoBajada = s;
                huecoSuelta = t + s + Config.huecoSostener;
            }
            huecoMotivo = motivo;
            HuecosPedidos++;                                    // Hilo música 2
            momentoHueco = t + s;
            Registrar(t, "hueco", motivo, null, "el ambiente se va en " + s.ToString("0.0") + " s");
            Empujar(huecoSuelta + Config.huecoVuelta + Config.calmaTrasMomento);
        }

        /// <summary>El momento ya ha pasado: el ambiente empieza a volver ahora (si no, vuelve solo al acabar de sostenerse).</summary>
        public void SoltarHueco(double t)
        {
            if (t < huecoSuelta) huecoSuelta = Math.Max(t, huecoInicio + huecoBajada);
        }

        public bool EnHueco(double t) { return t >= huecoInicio && t < huecoSuelta + Config.huecoVuelta; }

        // Hilo música 2: para que la música ponga su acento DESPUÉS del momento (nunca antes). Cuántos huecos se han pedido,
        // el motivo del último y el segundo en que llega su momento (el final de la bajada).
        public int HuecosPedidos { get; private set; }
        public string MotivoHueco { get { return huecoMotivo; } }
        public double MomentoHueco { get { return momentoHueco; } }
        double momentoHueco = double.NegativeInfinity;

        /// <summary>1 = ambiente normal; huecoPiso = casi nada. Curva suave de bajada, meseta y vuelta.</summary>
        public float FactorHueco(double t) { return FactorHueco(t, Config.huecoPiso); }

        public float FactorHueco(double t, float piso)
        {
            if (t < huecoInicio) return 1f;
            double baja = huecoBajada <= 0 ? 1 : (t - huecoInicio) / huecoBajada;
            double k;                                   // 1 = todo el hueco
            if (t < huecoSuelta) k = Suave(Math.Min(1, baja));
            else
            {
                double desde = Suave(Math.Min(1, (huecoSuelta - huecoInicio) / Math.Max(0.01, huecoBajada)));
                double vuelta = (t - huecoSuelta) / Math.Max(0.01, Config.huecoVuelta);
                if (vuelta >= 1) return 1f;
                k = desde * (1 - Suave(vuelta));
            }
            return (float)(1 - k * (1 - Math.Max(0, Math.Min(1, piso))));
        }

        static double Suave(double x) { x = Math.Max(0, Math.Min(1, x)); return x * x * (3 - 2 * x); }

        // ================================================================== lechos y bucles

        /// <summary>Multiplicador de cada lecho de BosqueSonido (0 viento, 1 viento interior, 2 grillos, 3 dron, 4 noche).</summary>
        public float FactorLecho(int i, double t)
        {
            float h = FactorHueco(t);
            bool sinViento = ctx.niebla >= Config.nieblaSinViento;
            switch (i)
            {
                case 0:
                case 1:
                {
                    if (sinViento) return 0f;
                    float v;
                    switch (ctx.momento)
                    {
                        case "dia": v = Config.vientoDia; break;
                        case "noche": v = Config.vientoNoche; break;
                        case "madrugada": v = Config.vientoMadrugada; break;
                        default: v = Config.vientoTarde; break;
                    }
                    return v * h;
                }
                case 2:
                {
                    if (ctx.niebla > Config.grillosNieblaMax) return 0f;
                    float g = ctx.momento == "tarde" ? Config.grillosTarde : ctx.EsNoche ? Config.grillosNoche : 0f;
                    return g * h;
                }
                case 3: return Config.dron * h;
                case 4: return (ctx.EsNoche && !sinViento ? Config.lechoNoche : 0f) * h;
            }
            return h;
        }

        /// <summary>Multiplicador de un emisor de BosqueSonido por su id («reloj», «brasas», «generador»…), con el hueco.</summary>
        public float FactorEmisor(string id, double t) { return Factor(Config.emisores, id, t); }

        /// <summary>Lo mismo para los bucles con nombre de SonidoInquietante (los del pueblo).</summary>
        public float FactorBucle(string id, double t) { return Factor(Config.bucles, id, t); }

        float Factor(List<AjusteBucle> l, string id, double t)
        {
            float f = 1f, piso = Config.huecoPiso;
            if (l != null && !string.IsNullOrEmpty(id))
                foreach (var a in l)
                    if (a != null && a.id == id) { f = a.factor; if (a.piso >= 0f) piso = a.piso; break; }
            return f * FactorHueco(t, piso);
        }

        // ================================================================== miedo y respiración

        /// <summary>Otro sistema avisa de miedo (0–1): un cazador cerca, la mirilla. Se queda con el mayor y se va solo.</summary>
        public void AvisarMiedo(double t, float valor)
        {
            if (float.IsNaN(valor)) return;
            valor = Math.Max(0f, Math.Min(1f, valor));
            if (valor > miedoExterno) miedoExterno = valor;
            tMiedo = t;
        }

        /// <summary>Miedo de Daniel (0–1): el ánimo bajo, lo que avisan otros y el hueco.</summary>
        public float Miedo(double t)
        {
            float m = 0f;
            if (ctx.animo >= 0 && Config.animoSinMiedo > 0)
                m = Math.Max(m, Math.Max(0f, Math.Min(1f, (Config.animoSinMiedo - ctx.animo) / (float)Config.animoSinMiedo)));
            m = Math.Max(m, miedoExterno);
            float h = 1f - FactorHueco(t);                        // 0 sin hueco, casi 1 en el fondo
            m = Math.Min(1f, m + h * Config.respiracionEnHueco);
            return m;
        }

        /// <summary>Volumen al que debe ir la respiración de Daniel (0 si no hay miedo).</summary>
        public float VolumenRespiracion(double t)
        {
            float m = Miedo(t);
            if (m <= Config.respiracionUmbral) return 0f;
            float k = (m - Config.respiracionUmbral) / Math.Max(0.01f, 1f - Config.respiracionUmbral);
            return Config.respiracionMax * (float)Suave(k);
        }

        // ================================================================== historia

        void Registrar(double t, string que, string id, string tipo, string motivo)
        {
            var r = new RegistroSilencio { t = t, que = que, id = id, tipo = tipo, motivo = motivo };
            Historia.Add(r);
            if (Historia.Count > 400) Historia.RemoveRange(0, Historia.Count - 400);
            if (AlRegistrar != null) { try { AlRegistrar(r); } catch (Exception) { } }
        }
    }
}
