using System;
using System.Collections.Generic;
using TheFog.Cabana;

namespace TheFog.Vistas
{
    // Coordinador, 2/12/2026 (decisión de Josemi): lo que hay fuera de la ventana de la cabaña es un mundo con reloj, no una
    // tirada por mirada. Lo que aparece se queda el tiempo que tiene que quedarse, en horas de juego, y cambia mientras está:
    // un jabalí hozando se va en una hora; uno destripado sigue ahí al día siguiente, con cuervos, y al otro quedan los
    // huesos. Cerrar la ventana y volver a abrirla no cambia nada: el mundo solo avanza con el reloj de la partida.
    //
    // · Cada hora de juego se tira una vez (con la semilla y la hora, sin gastar tiradas del motor) si empieza un suceso:
    //   cuál, dónde (un sitio libre del claro, sacado del mapa real: tools/ventana/composicion_ventana.json), a qué minuto y
    //   cuánto dura. Se simulan también las horas en que nadie miraba (hasta «horasAtras»): lo que pasó mientras Daniel
    //   estaba en el pueblo puede seguir ahí cuando vuelve.
    // · Fase del mundo: 0 naturaleza (prólogo y jueves), 1 señales (viernes), 2 restos (sábado; el viernes con niebla 3+),
    //   3 presencias (sábado de noche, domingo en adelante; el viernes de noche con niebla 4+). Antes del viernes no hay
    //   infectados ni rastros de ellos.
    // · Ver no es estar: la niebla y la noche acortan lo que se ve (alcance por nivel de niebla; de noche, solo hasta donde
    //   llega la bombilla del porche, o casi nada sin ella). Lo que brilla (unos ojos, una linterna) se ve más lejos.
    // · Daniel dice SIEMPRE una línea: lo nuevo (lo más importante si hay varias cosas), lo que ha cambiado, lo que ya no
    //   está, lo que sigue ahí, un recuerdo o lo vacío. Ninguna línea se repite en una partida mientras queden otras.
    // · Memoria: todo en contadores de la partida (se guardan con ella). Prefijos: vm_i_/vm_f_/vm_s_ (inicio, fin y sitio
    //   de lo que hay), vm_v_ (etapa ya comentada), vm_u_ (cuándo se fue), vm_n_ (veces), vm_x_ (cuándo lo vio por última
    //   vez), vm_ida_ (se fue estando visto), vl_ (líneas dichas), vm_h (horas ya simuladas). Al verlo por primera vez se
    //   enciende la bandera vv_<id>, para que las cartas y los diálogos puedan acordarse.
    // Núcleo puro (sin UnityEngine): lo prueba tools/vistas/PruebaVistas (MundoVentana.cs).

    [Serializable]
    public class LineaMundo
    {
        public string id;
        public string texto;
        public List<string> condiciones = new List<string>();
        public float peso = 1f;
    }

    [Serializable]
    public class EtapaSuceso
    {
        /// <summary>Horas desde que empezó el suceso a partir de las cuales vale esta etapa (la primera, 0).</summary>
        public float desde;
        /// <summary>La pieza pintada (Resources/Retratos/vm_&lt;pieza&gt;_&lt;sitio&gt;[_noche]). Vacía: no se pinta nada.</summary>
        public string pieza;
        /// <summary>Se ve de noche sin luz y más lejos con niebla (unos ojos, una linterna, una luz en el monte).</summary>
        public bool brilla;
        public string susto;
        public float hueco;
        /// <summary>Lo que dice al verla por primera vez.</summary>
        public List<LineaMundo> lineas = new List<LineaMundo>();
        /// <summary>Lo que dice al volver a mirar y que siga igual.</summary>
        public List<LineaMundo> sigue = new List<LineaMundo>();
    }

    [Serializable]
    public class SucesoVentana
    {
        public string id;
        /// <summary>Para «{nombre}» en las líneas comunes («{nombre} sigue ahí»).</summary>
        public string nombre;
        public int faseMin, faseMax = 3;
        /// <summary>Franjas en que puede empezar (manana, dia, tarde, noche, madrugada). Vacía: cualquiera.</summary>
        public List<string> horas = new List<string>();
        public List<string> condiciones = new List<string>();
        public float peso = 1f;
        /// <summary>Peso por fase (0…3), si cambia con la fase. Vacío: «peso» en todas.</summary>
        public List<float> pesos = new List<float>();
        public List<string> sitios = new List<string>();
        /// <summary>Duración en horas de juego (se elige entre las dos).</summary>
        public float durMin = 0.5f, durMax = 1f;
        public bool unaVez;
        /// <summary>Horas, después de irse, antes de poder volver a empezar.</summary>
        public float descanso = 12f;
        /// <summary>Con varias cosas nuevas a la vez, Daniel habla de la más importante.</summary>
        public int importancia = 1;
        public string susto;
        public float hueco;
        /// <summary>Gramática del motor, al verlo por primera vez.</summary>
        public List<string> efectos = new List<string>();
        public List<EtapaSuceso> etapas = new List<EtapaSuceso>();
        /// <summary>Lo que dice si lo había visto y al volver a mirar ya no está.</summary>
        public List<LineaMundo> ida = new List<LineaMundo>();
        /// <summary>
        /// Probabilidad, en cada mirada, de que empiece justo al mirar (en un sitio libre que se vea). Para lo que
        /// responde a que Daniel mire: el que está al otro lado del cristal. Después se queda su duración, como todo.
        /// </summary>
        public float alMirar;
        /// <summary>Al irse, con esta probabilidad empieza otro suceso en el mismo sitio (el cadáver, después el rastro).</summary>
        public string despues;
        public float probDespues;
    }

    [Serializable]
    public class SitioVentana
    {
        public string id;
        /// <summary>Metros desde el cristal (0 = en el cristal mismo).</summary>
        public float dist;
        public string nota;
    }

    [Serializable]
    public class DatosMundoVentana
    {
        public int version = 1;
        public string nota;
        /// <summary>Probabilidad, por fase (0…3), de que empiece algo en una hora de juego.</summary>
        public List<float> probHora = new List<float>();
        /// <summary>Horas hacia atrás que se simulan si nadie ha mirado (lo que pasó mientras tanto).</summary>
        public int horasAtras = 18;
        /// <summary>Metros que se ven de día por nivel de niebla (0…5).</summary>
        public List<float> alcanceNiebla = new List<float>();
        public float alcanceNocheLuz = 12f, alcanceNocheSinLuz = 5f;
        /// <summary>Lo que brilla se ve con la niebla hasta este múltiplo del alcance de día.</summary>
        public float factorBrilla = 1.6f;
        /// <summary>Probabilidad de comentar lo que sigue ahí (si no, lo vacío: Daniel ya no lo mira).</summary>
        public float probSigue = 0.75f;
        public float probRecuerdo = 0.35f;
        /// <summary>Horas durante las que un recuerdo vale («visto_hace<N:id» en sus condiciones lo afina).</summary>
        public float horasRecuerdo = 30f;
        public int prioridadNuevo = 85, prioridadSusto = 95, prioridadEtapa = 80, prioridadIda = 70, prioridadSigue = 45,
                   prioridadRecuerdo = 40, prioridadVacio = 20;
        public List<SitioVentana> sitios = new List<SitioVentana>();
        public List<SucesoVentana> sucesos = new List<SucesoVentana>();
        public List<LineaMundo> sigueComun = new List<LineaMundo>();
        public List<LineaMundo> recuerdos = new List<LineaMundo>();
        public List<LineaMundo> vacio = new List<LineaMundo>();
        /// <summary>Cuando hay algo fuera pero Daniel no lo comenta: el frío, el cristal, la niebla. Nunca «no hay nada».</summary>
        public List<LineaMundo> ambiente = new List<LineaMundo>();
        /// <summary>
        /// Ecos (coordinador, 3/12/2026): lo que Daniel recuerda de una decisión suya cuando fuera no pasa nada nuevo. Cada
        /// línea lleva en sus condiciones la bandera de esa decisión. Así toda decisión tiene un eco más adelante.
        /// </summary>
        public List<LineaMundo> ecos = new List<LineaMundo>();
        public float probEco = 0.45f;
        /// <summary>Si se cumple cualquiera, la ventana está tapiada entera: solo tablas (línea de «tapiada»).</summary>
        public List<string> condicionesTapiada = new List<string>();
        /// <summary>Si se cumple cualquiera, la mitad de abajo está tapiada: solo se ve la franja alta.</summary>
        public List<string> condicionesMedia = new List<string>();
        /// <summary>Sitios que tapa la media ventana (todo lo que está a ras de suelo).</summary>
        public List<string> sitiosTapadosMedia = new List<string>();
        public List<LineaMundo> tapiada = new List<LineaMundo>();

        public SitioVentana Sitio(string id)
        {
            foreach (var s in ListaVista.De(sitios)) if (s != null && s.id == id) return s;
            return null;
        }

        public SucesoVentana Suceso(string id)
        {
            foreach (var s in ListaVista.De(sucesos)) if (s != null && s.id == id) return s;
            return null;
        }

        public List<string> Validar()
        {
            var e = new List<string>();
            var ids = new HashSet<string>();
            var lids = new HashSet<string>();
            Action<List<LineaMundo>, string> lineas = (l, de) =>
            {
                foreach (var x in ListaVista.De(l))
                {
                    if (x == null || string.IsNullOrEmpty(x.id) || string.IsNullOrEmpty(x.texto)) { e.Add(de + ": línea sin id o sin texto"); continue; }
                    if (!lids.Add(x.id)) e.Add(de + ": id de línea repetido «" + x.id + "»");
                }
            };
            if (probHora == null || probHora.Count < 4) e.Add("probHora necesita cuatro valores (fases 0 a 3)");
            if (alcanceNiebla == null || alcanceNiebla.Count < 6) e.Add("alcanceNiebla necesita seis valores (niebla 0 a 5)");
            var sids = new HashSet<string>();
            foreach (var s in ListaVista.De(sitios)) if (s == null || string.IsNullOrEmpty(s.id) || !sids.Add(s.id)) e.Add("sitio sin id o repetido");
            foreach (var s in ListaVista.De(sucesos))
            {
                if (s == null || string.IsNullOrEmpty(s.id)) { e.Add("suceso sin id"); continue; }
                if (!ids.Add(s.id)) e.Add("suceso repetido «" + s.id + "»");
                if (s.faseMin < 0 || s.faseMax > 3 || s.faseMin > s.faseMax) e.Add(s.id + ": fases mal");
                if (s.durMin <= 0f || s.durMax < s.durMin) e.Add(s.id + ": duración mal");
                if (s.alMirar < 0f || s.alMirar > 1f) e.Add(s.id + ": alMirar fuera de 0…1");
                if (ListaVista.Vacia(s.sitios)) e.Add(s.id + ": sin sitios");
                foreach (string si in ListaVista.De(s.sitios)) if (!sids.Contains(si)) e.Add(s.id + ": sitio desconocido «" + si + "»");
                if (!ListaVista.Vacia(s.pesos) && s.pesos.Count < 4) e.Add(s.id + ": pesos necesita cuatro valores");
                foreach (string h in ListaVista.De(s.horas)) if (Array.IndexOf(Franjas, h) < 0) e.Add(s.id + ": franja desconocida «" + h + "»");
                if (ListaVista.Vacia(s.etapas)) { e.Add(s.id + ": sin etapas"); continue; }
                float antes = -1f;
                for (int k = 0; k < s.etapas.Count; k++)
                {
                    var et = s.etapas[k];
                    if (et == null) { e.Add(s.id + ": etapa vacía"); continue; }
                    if (k == 0 && et.desde != 0f) e.Add(s.id + ": la primera etapa empieza en 0");
                    if (et.desde <= antes) e.Add(s.id + ": etapas desordenadas");
                    if (et.desde >= s.durMax) e.Add(s.id + ": la etapa " + k + " empieza después de que se vaya");
                    antes = et.desde;
                    if (ListaVista.Vacia(et.lineas)) e.Add(s.id + ": etapa " + k + " sin líneas");
                    lineas(et.lineas, s.id + " etapa " + k);
                    lineas(et.sigue, s.id + " etapa " + k + " (sigue)");
                }
                lineas(s.ida, s.id + " (ida)");
                if (!string.IsNullOrEmpty(s.despues) && !string.IsNullOrEmpty(s.id) && s.despues == s.id) e.Add(s.id + ": se llama a sí mismo");
            }
            foreach (var s in ListaVista.De(sucesos))
                if (s != null && !string.IsNullOrEmpty(s.despues) && !ids.Contains(s.despues)) e.Add(s.id + ": «despues» desconocido «" + s.despues + "»");
            lineas(sigueComun, "sigueComun"); lineas(recuerdos, "recuerdos"); lineas(vacio, "vacío"); lineas(ambiente, "ambiente"); lineas(ecos, "ecos"); lineas(tapiada, "tapiada");
            if (!ListaVista.Vacia(condicionesTapiada) && ListaVista.Vacia(tapiada)) e.Add("ventana tapiada sin líneas");
            foreach (string si in ListaVista.De(sitiosTapadosMedia)) if (!sids.Contains(si)) e.Add("sitiosTapadosMedia: sitio desconocido «" + si + "»");
            if (ListaVista.Vacia(ambiente)) e.Add("sin líneas de ambiente");
            if (ListaVista.Vacia(vacio)) e.Add("sin líneas de ventana vacía");
            return e;
        }

        public static readonly string[] Franjas = { "manana", "dia", "tarde", "noche", "madrugada" };
    }

    public class PiezaVisible
    {
        public string suceso, pieza, sitio;
        public int etapa;
        public bool nueva, brilla;
    }

    public class MiradaVentana
    {
        public int minuto, fase, alcance;
        public readonly List<PiezaVisible> piezas = new List<PiezaVisible>();
        /// <summary>Lo que hay fuera aunque no se vea (por la niebla o la oscuridad), para el registro.</summary>
        public readonly List<string> ocultos = new List<string>();
        public string linea, idLinea, tipo, sobre;
        public int prioridad;
        public string susto;
        public float hueco;
        /// <summary>La mitad de abajo de la ventana está tapiada con tablas (capa «ventana_tablas_media»).</summary>
        public bool media;
        public readonly List<string> efectos = new List<string>();

        public string Firma()
        {
            var p = new List<string>();
            foreach (var x in piezas) p.Add(x.suceso + "@" + x.sitio + "#" + x.etapa + (x.nueva ? "*" : ""));
            return "fase " + fase + " · " + (p.Count == 0 ? "nada" : string.Join(" ", p.ToArray())) + " · " + tipo + " «" + linea + "»";
        }
    }

    public static class MundoVentana
    {
        const int Dia = 1440;

        /// <summary>El sitio del suceso del que se está hablando (para «sitio:a|b» en las condiciones de sus líneas).</summary>
        [ThreadStatic] static string sitioLinea;

        /// <summary>
        /// Minuto absoluto de la partida: día × 1440 + reloj. El prólogo es el día 0 (miércoles 11) y su madrugada ya es
        /// del día 1; la madrugada de un día del motor (pasada la medianoche) es del día siguiente.
        /// </summary>
        public static int Minuto(int dia, string franja, int reloj, bool prologo)
        {
            reloj = ((reloj % Dia) + Dia) % Dia;
            int baseDia = prologo ? 0 : Math.Max(1, dia) * Dia;
            if (reloj < 12 * 60 && (prologo || franja == "madrugada")) baseDia += Dia;
            return baseDia + reloj;
        }

        /// <summary>La franja de un minuto absoluto, por el reloj.</summary>
        public static string Franja(int minuto)
        {
            int h = (((minuto % Dia) + Dia) % Dia) / 60;
            if (h >= 1 && h < 7) return "madrugada";
            if (h >= 7 && h < 11) return "manana";
            if (h >= 11 && h < 16) return "dia";
            if (h >= 16 && h < 20) return "tarde";
            return "noche";
        }

        static bool EsNoche(string franja) { return franja == "noche" || franja == "madrugada"; }

        /// <summary>La fase del mundo (ver arriba). En el prólogo, 0.</summary>
        public static int Fase(ContextoVista c)
        {
            if (c == null || c.claves.Contains("prologo")) return 0;
            bool noche = EsNoche(c.hora);
            int f = 0;
            if (c.dia >= 2) f = 1;
            if (c.dia >= 3 || (c.dia == 2 && c.niebla >= 3)) f = 2;
            if (c.dia >= 4 || (c.dia == 3 && noche) || (c.dia == 2 && noche && c.niebla >= 4)) f = 3;
            return f;
        }

        static int Leer(IDictionary<string, int> m, string k) { int v; return m != null && m.TryGetValue(k, out v) ? v : 0; }
        static void Poner(IDictionary<string, int> m, string k, int v) { if (m != null) m[k] = v; }

        /// <summary>¿Está ahí este suceso en ese minuto?</summary>
        static bool Activo(IDictionary<string, int> m, string id, int minuto)
        {
            int i = Leer(m, "vm_i_" + id);
            return i > 0 && i - 1 <= minuto && minuto < Leer(m, "vm_f_" + id);
        }

        static string SitioDe(DatosMundoVentana d, IDictionary<string, int> m, SucesoVentana s)
        {
            int k = Leer(m, "vm_s_" + s.id) - 1;
            return k >= 0 && k < s.sitios.Count ? s.sitios[k] : (s.sitios.Count > 0 ? s.sitios[0] : null);
        }

        /// <summary>Sitios ocupados en un minuto (un suceso por sitio).</summary>
        static HashSet<string> Ocupados(DatosMundoVentana d, IDictionary<string, int> m, int minuto)
        {
            var o = new HashSet<string>();
            foreach (var s in ListaVista.De(d.sucesos))
                if (s != null && Activo(m, s.id, minuto)) o.Add(SitioDe(d, m, s));
            return o;
        }

        /// <summary>Se van los que ya han acabado antes de «minuto» (y empiezan sus «despues»).</summary>
        static void Caducar(DatosMundoVentana d, ContextoVista ctx, IDictionary<string, int> m, int minuto)
        {
            for (int vuelta = 0; vuelta < 4; vuelta++)
            {
                bool alguno = false;
                foreach (var s in ListaVista.De(d.sucesos))
                {
                    if (s == null) continue;
                    int i = Leer(m, "vm_i_" + s.id);
                    if (i <= 0) continue;
                    int fin = Leer(m, "vm_f_" + s.id);
                    if (fin > minuto) continue;
                    alguno = true;
                    int sitio = Leer(m, "vm_s_" + s.id);
                    Poner(m, "vm_i_" + s.id, 0);
                    Poner(m, "vm_u_" + s.id, fin + 1);
                    if (Leer(m, "vm_v_" + s.id) > 0) Poner(m, "vm_ida_" + s.id, fin + 1);
                    Poner(m, "vm_v_" + s.id, 0);
                    var sig = string.IsNullOrEmpty(s.despues) ? null : d.Suceso(s.despues);
                    if (sig != null && Leer(m, "vm_i_" + sig.id) <= 0 && !(sig.unaVez && Leer(m, "vm_n_" + sig.id) > 0))
                    {
                        var az = new AzarCabana(ctx.semilla, fin, "vm:despues:" + s.id);
                        if (az.Probabilidad(s.probDespues))
                        {
                            string sitioId = sitio - 1 >= 0 && sitio - 1 < s.sitios.Count ? s.sitios[sitio - 1] : null;
                            int k = sitioId != null ? sig.sitios.IndexOf(sitioId) : -1;
                            if (k < 0) k = az.Entero(0, Math.Max(1, sig.sitios.Count));
                            Empezar(m, sig, fin, (int)Math.Round(az.Entre(sig.durMin, sig.durMax) * 60f), k);
                        }
                    }
                }
                if (!alguno) break;
            }
        }

        static void Empezar(IDictionary<string, int> m, SucesoVentana s, int inicio, int duracion, int sitio)
        {
            Poner(m, "vm_i_" + s.id, inicio + 1);
            Poner(m, "vm_f_" + s.id, inicio + Math.Max(5, duracion));
            Poner(m, "vm_s_" + s.id, sitio + 1);
            Poner(m, "vm_v_" + s.id, 0);
            Poner(m, "vm_n_" + s.id, Leer(m, "vm_n_" + s.id) + 1);
        }

        /// <summary>¿Puede empezar este suceso en esa hora (sin mirar si hay sitio)?</summary>
        static bool Puede(SucesoVentana s, ContextoVista c, IDictionary<string, int> m, int fase, string franja, int minuto)
        {
            if (s == null || fase < s.faseMin || fase > s.faseMax) return false;
            if (!ListaVista.Vacia(s.horas) && !s.horas.Contains(franja)) return false;
            if (Leer(m, "vm_i_" + s.id) > 0) return false;
            if (s.unaVez && Leer(m, "vm_n_" + s.id) > 0) return false;
            int u = Leer(m, "vm_u_" + s.id);
            if (u > 0 && minuto < u - 1 + s.descanso * 60f) return false;
            if (Peso(s, fase) <= 0f) return false;
            return c.CumpleTodas(s.condiciones);
        }

        static float Peso(SucesoVentana s, int fase)
        {
            if (!ListaVista.Vacia(s.pesos) && s.pesos.Count > fase) return s.pesos[fase];
            return s.peso;
        }

        /// <summary>Simula las horas que faltan hasta «minuto»: en cada una, como mucho, empieza un suceso.</summary>
        static void Simular(DatosMundoVentana d, ContextoVista c, IDictionary<string, int> m, int minuto, int fase)
        {
            int hAhora = minuto / 60;
            int hecho = Leer(m, "vm_h");          // primera hora sin simular + 1 (0 = nunca)
            int desde = hecho > 0 ? hecho - 1 : hAhora - 3;
            desde = Math.Max(desde, hAhora - Math.Max(1, d.horasAtras));
            for (int h = desde; h <= hAhora; h++)
            {
                int inicioHora = h * 60;
                Caducar(d, c, m, inicioHora);
                string franja = Franja(inicioHora);
                var az = new AzarCabana(c.semilla, h, "vm:hora");
                float p = d.probHora != null && d.probHora.Count > fase ? d.probHora[fase] : 0.2f;
                bool completa = true;
                if (az.Probabilidad(p))
                {
                    var ocupados = Ocupados(d, m, inicioHora);
                    var validos = new List<SucesoVentana>();
                    var pesos = new List<float>();
                    foreach (var s in ListaVista.De(d.sucesos))
                    {
                        if (!Puede(s, c, m, fase, franja, inicioHora)) continue;
                        bool hueco = false;
                        foreach (string si in s.sitios) if (!ocupados.Contains(si)) { hueco = true; break; }
                        if (!hueco) continue;
                        validos.Add(s); pesos.Add(Peso(s, fase));
                    }
                    if (validos.Count > 0)
                    {
                        var s = validos[az.PorPeso(pesos)];
                        var libres = new List<int>();
                        for (int k = 0; k < s.sitios.Count; k++) if (!ocupados.Contains(s.sitios[k])) libres.Add(k);
                        int sitio = libres[az.Entero(0, libres.Count)];
                        int inicio = inicioHora + az.Entero(0, 60);
                        int dur = (int)Math.Round(az.Entre(s.durMin, s.durMax) * 60f);
                        if (inicio <= minuto) Empezar(m, s, inicio, dur, sitio);
                        else completa = false;        // aún no ha empezado: se vuelve a tirar (igual) en la próxima mirada
                    }
                }
                if (completa) Poner(m, "vm_h", h + 2);
                else break;
            }
            Caducar(d, c, m, minuto);
        }

        /// <summary>Como mucho una cosa empieza justo al mirar, en un sitio libre que se vea desde aquí.</summary>
        static void AlMirar(DatosMundoVentana d, ContextoVista c, ContextoVista ctx, IDictionary<string, int> m, int minuto, int fase)
        {
            if (Leer(m, "vm_m") == minuto + 1) return;          // la misma mirada repetida (cargar partida) no tira dos veces
            Poner(m, "vm_m", minuto + 1);
            var az = new AzarCabana(c.semilla, minuto, "vm:mirar");
            var ocupados = Ocupados(d, m, minuto);
            string franja = Franja(minuto);
            foreach (var s in ListaVista.De(d.sucesos))
            {
                if (s == null || s.alMirar <= 0f || !Puede(s, c, m, fase, franja, minuto)) continue;
                if (!az.Probabilidad(s.alMirar)) continue;
                var libres = new List<int>();
                for (int k = 0; k < s.sitios.Count; k++)
                {
                    var sd = d.Sitio(s.sitios[k]);
                    if (ocupados.Contains(s.sitios[k]) || sd == null) continue;
                    if (sd.dist <= Alcance(d, ctx, s.etapas.Count > 0 && s.etapas[0] != null && s.etapas[0].brilla)) libres.Add(k);
                }
                if (libres.Count == 0) continue;
                Empezar(m, s, minuto, (int)Math.Round(az.Entre(s.durMin, s.durMax) * 60f), libres[az.Entero(0, libres.Count)]);
                return;
            }
        }

        /// <summary>Metros que se ven ahora (de día, por la niebla; de noche, también por la luz).</summary>
        public static float Alcance(DatosMundoVentana d, ContextoVista c, bool brilla)
        {
            int n = Math.Max(0, Math.Min(5, c.niebla));
            float dia = d.alcanceNiebla != null && d.alcanceNiebla.Count > n ? d.alcanceNiebla[n] : 30f;
            if (brilla) return dia * Math.Max(1f, d.factorBrilla);
            if (!EsNoche(c.hora)) return dia;
            bool luz = c.claves.Contains("luz_porche");
            return Math.Min(dia, luz ? d.alcanceNocheLuz : d.alcanceNocheSinLuz);
        }

        static int EtapaEn(SucesoVentana s, int desdeInicio)
        {
            int k = 0;
            for (int i = 0; i < s.etapas.Count; i++) if (s.etapas[i] != null && s.etapas[i].desde * 60f <= desdeInicio) k = i;
            return k;
        }

        /// <summary>
        /// Una mirada por la ventana en el minuto absoluto «minuto». «mem» son los contadores de la partida (o, sin motor,
        /// los del prólogo): aquí se apunta todo. Los efectos del resultado (banderas vv_ y los de los sucesos) los aplica
        /// quien llama, con la gramática del motor.
        /// </summary>
        public static MiradaVentana Mirar(DatosMundoVentana d, ContextoVista ctx, int minuto, IDictionary<string, int> mem)
        {
            var r = new MiradaVentana { minuto = minuto };
            if (d == null || ctx == null || mem == null) return r;
            int fase = Fase(ctx);
            r.fase = fase;
            var c = Copia(ctx, fase, mem, minuto, d);
            Simular(d, c, mem, minuto, fase);
            r.alcance = (int)Alcance(d, ctx, false);
            bool tapiada = false, media = false;
            foreach (string t in ListaVista.De(d.condicionesTapiada)) if (c.Cumple(t)) { tapiada = true; break; }
            if (!tapiada) foreach (string t in ListaVista.De(d.condicionesMedia)) if (c.Cumple(t)) { media = true; break; }
            r.media = media;
            if (tapiada)
            {
                // Tablas: fuera sigue pasando todo (el mundo corre), pero no se ve nada. Lo que se fue, no se sabe.
                foreach (var s in ListaVista.De(d.sucesos)) if (s != null && Activo(mem, s.id, minuto)) r.ocultos.Add(s.id + "@" + SitioDe(d, mem, s));
                Decir(r, d.tapiada, c, mem, minuto, "t");
                if (r.linea == null)
                {
                    var validas = new List<LineaMundo>();
                    foreach (var l in ListaVista.De(d.tapiada)) if (l != null && c.CumpleTodas(l.condiciones)) validas.Add(l);
                    if (validas.Count > 0) { var l = validas[new AzarCabana(c.semilla, minuto, "vm:t2").Entero(0, validas.Count)]; r.linea = ctx.Rellenar(l.texto); r.idLinea = l.id; }
                }
                r.tipo = "tapiada"; r.prioridad = d.prioridadSusto;
                return r;
            }
            AlMirar(d, c, ctx, mem, minuto, fase);

            // 1. Lo que hay y se ve.
            SucesoVentana mejorNuevo = null; PiezaVisible piezaNueva = null; EtapaSuceso etapaNueva = null; int etapaNuevaK = 0;
            bool mejorEsPrimera = false;
            var siguen = new List<KeyValuePair<SucesoVentana, int>>();
            foreach (var s in ListaVista.De(d.sucesos))
            {
                if (s == null || !Activo(mem, s.id, minuto)) continue;
                string sitio = SitioDe(d, mem, s);
                int k = EtapaEn(s, minuto - (Leer(mem, "vm_i_" + s.id) - 1));
                var et = s.etapas[k];
                var sd = d.Sitio(sitio);
                float dist = sd != null ? sd.dist : 10f;
                if (dist > Alcance(d, ctx, et.brilla)) { r.ocultos.Add(s.id + "@" + sitio); continue; }
                if (media && d.sitiosTapadosMedia != null && d.sitiosTapadosMedia.Contains(sitio)) { r.ocultos.Add(s.id + "@" + sitio); continue; }
                int visto = Leer(mem, "vm_v_" + s.id);
                var pv = new PiezaVisible { suceso = s.id, pieza = et.pieza, sitio = sitio, etapa = k, brilla = et.brilla, nueva = visto < k + 1 };
                r.piezas.Add(pv);
                if (pv.nueva)
                {
                    bool primera = visto == 0;
                    int imp = s.importancia + (et.susto != null || (primera && s.susto != null) ? 100 : 0);
                    int impMejor = mejorNuevo == null ? int.MinValue : mejorNuevo.importancia + ((etapaNueva.susto != null || (mejorEsPrimera && mejorNuevo.susto != null)) ? 100 : 0);
                    if (imp > impMejor) { mejorNuevo = s; piezaNueva = pv; etapaNueva = et; etapaNuevaK = k; mejorEsPrimera = primera; }
                }
                else siguen.Add(new KeyValuePair<SucesoVentana, int>(s, k));
                Poner(mem, "vm_x_" + s.id, minuto + 1);
            }
            // Todo lo que se ve queda visto (aunque Daniel solo hable de una cosa).
            foreach (var pv in r.piezas)
            {
                var s = d.Suceso(pv.suceso);
                if (Leer(mem, "vm_v_" + s.id) == 0)
                {
                    r.efectos.Add("bandera:vv_" + s.id);
                    foreach (string e in ListaVista.De(s.efectos)) r.efectos.Add(e);
                }
                Poner(mem, "vm_v_" + s.id, Math.Max(Leer(mem, "vm_v_" + s.id), pv.etapa + 1));
            }

            // 2. Qué dice Daniel.
            if (mejorNuevo != null)
            {
                Decir(r, etapaNueva.lineas, c, mem, minuto, "n:" + mejorNuevo.id + ":" + etapaNuevaK, piezaNueva.sitio);
                if (r.linea != null)
                {
                    r.sobre = mejorNuevo.id;
                    r.tipo = mejorEsPrimera ? "nuevo" : "etapa";
                    r.prioridad = mejorEsPrimera ? d.prioridadNuevo : d.prioridadEtapa;
                    string susto = etapaNueva.susto ?? (mejorEsPrimera ? mejorNuevo.susto : null);
                    if (!string.IsNullOrEmpty(susto))
                    {
                        r.susto = susto;
                        r.hueco = etapaNueva.susto != null ? etapaNueva.hueco : mejorNuevo.hueco;
                        r.prioridad = d.prioridadSusto;
                    }
                }
            }
            if (r.linea == null)
            {
                // Lo que se fue estando visto (lo más reciente primero).
                SucesoVentana ido = null; int cuando = 0;
                foreach (var s in ListaVista.De(d.sucesos))
                {
                    if (s == null) continue;
                    int ida = Leer(mem, "vm_ida_" + s.id);
                    if (ida <= 0) continue;
                    if (minuto - (ida - 1) > d.horasRecuerdo * 60f) { Poner(mem, "vm_ida_" + s.id, 0); continue; }
                    // Solo se nota que no está si su sitio se ve ahora (con niebla espesa, ni se sabe).
                    var sd = d.Sitio(SitioDe(d, mem, s));
                    if (sd != null && sd.dist > Alcance(d, ctx, false)) continue;
                    if (media && sd != null && d.sitiosTapadosMedia != null && d.sitiosTapadosMedia.Contains(sd.id)) continue;
                    if (ida > cuando) { ido = s; cuando = ida; }
                }
                if (ido != null)
                {
                    Poner(mem, "vm_ida_" + ido.id, 0);
                    Decir(r, ido.ida, c, mem, minuto, "i:" + ido.id, SitioDe(d, mem, ido));
                    if (r.linea != null) { r.sobre = ido.id; r.tipo = "ida"; r.prioridad = d.prioridadIda; }
                }
            }
            if (r.linea == null && !ListaVista.Vacia(d.ecos))
            {
                // Nada nuevo fuera: a veces Daniel se acuerda de algo que decidió (el eco de una decisión).
                var az = new AzarCabana(c.semilla, minuto, "vm:eco");
                if (az.Probabilidad(d.probEco))
                {
                    Decir(r, d.ecos, c, mem, minuto, "e");
                    if (r.linea != null) { r.tipo = "eco"; r.prioridad = d.prioridadRecuerdo; }
                }
            }
            if (r.linea == null && siguen.Count > 0)
            {
                var az = new AzarCabana(c.semilla, minuto, "vm:sigue");
                if (az.Probabilidad(d.probSigue))
                {
                    var kv = siguen[az.Entero(0, siguen.Count)];
                    Decir(r, kv.Key.etapas[kv.Value].sigue, c, mem, minuto, "s:" + kv.Key.id, SitioDe(d, mem, kv.Key));
                    if (r.linea == null && !string.IsNullOrEmpty(kv.Key.nombre))
                    {
                        Decir(r, d.sigueComun, c, mem, minuto, "sc:" + kv.Key.id);
                        if (r.linea != null) r.linea = Nombre(r.linea, kv.Key.nombre);
                    }
                    if (r.linea != null) { r.sobre = kv.Key.id; r.tipo = "sigue"; r.prioridad = d.prioridadSigue; }
                }
            }
            if (r.linea == null && r.piezas.Count > 0)
            {
                Decir(r, d.ambiente, c, mem, minuto, "a");
                if (r.linea == null && siguen.Count > 0)
                {
                    // Sin ambiente que decir: lo que sigue, aunque se repita la fórmula.
                    var kv = siguen[new AzarCabana(c.semilla, minuto, "vm:sigue2").Entero(0, siguen.Count)];
                    Decir(r, d.sigueComun, c, mem, minuto, "sc2:" + kv.Key.id);
                    if (r.linea != null) r.linea = Nombre(r.linea, kv.Key.nombre ?? "eso");
                }
                if (r.linea == null)
                {
                    var validas = new List<LineaMundo>();
                    foreach (var l in ListaVista.De(d.ambiente)) if (l != null && c.CumpleTodas(l.condiciones)) validas.Add(l);
                    if (validas.Count > 0)
                    {
                        var l = validas[new AzarCabana(c.semilla, minuto, "vm:repite").Entero(0, validas.Count)];
                        r.linea = ctx.Rellenar(l.texto); r.idLinea = l.id;
                    }
                }
                if (r.linea != null) { r.tipo = "ambiente"; r.prioridad = d.prioridadVacio; }
            }
            if (r.linea == null && r.piezas.Count == 0)
            {
                var az = new AzarCabana(c.semilla, minuto, "vm:recuerdo");
                if (az.Probabilidad(d.probRecuerdo))
                {
                    Decir(r, d.recuerdos, c, mem, minuto, "r");
                    if (r.linea != null) { r.tipo = "recuerdo"; r.prioridad = d.prioridadRecuerdo; }
                }
            }
            if (r.linea == null)
            {
                Decir(r, d.vacio, c, mem, minuto, "v");
                if (r.linea == null)
                {
                    // Todas dichas: se repite una que valga (en una partida normal no debería pasar).
                    var validas = new List<LineaMundo>();
                    foreach (var l in ListaVista.De(d.vacio)) if (l != null && c.CumpleTodas(l.condiciones)) validas.Add(l);
                    if (validas.Count > 0)
                    {
                        var l = validas[new AzarCabana(c.semilla, minuto, "vm:repite").Entero(0, validas.Count)];
                        r.linea = ctx.Rellenar(l.texto); r.idLinea = l.id;
                    }
                }
                r.tipo = "vacio"; r.prioridad = d.prioridadVacio;
            }
            return r;
        }

        /// <summary>«{nombre}» tal cual, «{Nombre}» con mayúscula; la frase siempre empieza en mayúscula.</summary>
        static string Nombre(string linea, string nombre)
        {
            return Mayuscula(linea.Replace("{Nombre}", Mayuscula(nombre)).Replace("{nombre}", nombre));
        }

        static string Mayuscula(string s) { return string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1); }

        /// <summary>Elige una línea que valga y no se haya dicho en la partida; la apunta.</summary>
        static void Decir(MiradaVentana r, List<LineaMundo> lineas, ContextoVista c, IDictionary<string, int> mem, int minuto, string etiqueta,
                          string sitio = null)
        {
            sitioLinea = sitio;
            try { DecirEn(r, lineas, c, mem, minuto, etiqueta); }
            finally { sitioLinea = null; }
        }

        static void DecirEn(MiradaVentana r, List<LineaMundo> lineas, ContextoVista c, IDictionary<string, int> mem, int minuto, string etiqueta)
        {
            var validas = new List<LineaMundo>();
            var pesos = new List<float>();
            foreach (var l in ListaVista.De(lineas))
            {
                if (l == null || string.IsNullOrEmpty(l.texto) || !c.CumpleTodas(l.condiciones)) continue;
                if (Leer(mem, "vl_" + l.id) > 0) continue;
                validas.Add(l); pesos.Add(Math.Max(0.0001f, l.peso));
            }
            if (validas.Count == 0) return;
            var x = validas[new AzarCabana(c.semilla, minuto, "vm:l:" + etiqueta).PorPeso(pesos)];
            r.linea = c.Rellenar(x.texto);
            r.idLinea = x.id;
            Poner(mem, "vl_" + x.id, 1);
        }

        /// <summary>
        /// Copia del contexto con lo que entiende la ventana, además de lo del motor: «fase>=N», «niebla>=N», «animo<=N»,
        /// «dia>=N», «luz» (la bombilla del porche encendida), «noche», «presente:id» (está ahí ahora), «visto:id» (lo ha
        /// visto alguna vez), «visto_hace<N:id» (lo vio hace menos de N horas), «ido:id» (lo vio y ya no está); todas con
        /// «!» delante, al revés.
        /// </summary>
        static ContextoVista Copia(ContextoVista o, int fase, IDictionary<string, int> mem, int minuto, DatosMundoVentana d)
        {
            var c = new ContextoVista { semilla = o.semilla, dia = o.dia, hora = o.hora, niebla = o.niebla, animo = o.animo };
            foreach (string k in o.claves) c.claves.Add(k);
            foreach (var kv in o.numeros) c.numeros[kv.Key] = kv.Value;
            var cumple = o.cumple;
            c.cumple = cond =>
            {
                bool negar = cond.StartsWith("!", StringComparison.Ordinal) && !cond.StartsWith("!contexto:", StringComparison.Ordinal);
                string x = negar ? cond.Substring(1) : cond;
                bool? propia = Propia(x, o, fase, mem, minuto);
                if (propia.HasValue) return propia.Value != negar;
                return cumple != null && cumple(cond);
            };
            return c;
        }

        static bool? Propia(string x, ContextoVista o, int fase, IDictionary<string, int> mem, int minuto)
        {
            if (x.StartsWith("fase", StringComparison.Ordinal) && x.Length > 4 && "<>=!".IndexOf(x[4]) >= 0) return ContextoVista.Comparar(fase, x.Substring(4));
            if (x.StartsWith("niebla", StringComparison.Ordinal) && x.Length > 6 && "<>=!".IndexOf(x[6]) >= 0) return ContextoVista.Comparar(o.niebla, x.Substring(6));
            if (x.StartsWith("animo", StringComparison.Ordinal) && x.Length > 5 && "<>=!".IndexOf(x[5]) >= 0) return ContextoVista.Comparar(o.animo, x.Substring(5));
            if (x.StartsWith("dia", StringComparison.Ordinal) && x.Length > 3 && "<>=!".IndexOf(x[3]) >= 0) return ContextoVista.Comparar(o.dia, x.Substring(3));
            if (x == "luz") return o.claves.Contains("luz_porche");
            if (x.StartsWith("sitio:", StringComparison.Ordinal))
            {
                if (sitioLinea == null) return false;
                foreach (string si in x.Substring(6).Split('|')) if (si.Trim() == sitioLinea) return true;
                return false;
            }
            if (x == "noche") return EsNoche(o.hora);
            if (x.StartsWith("presente:", StringComparison.Ordinal)) return Activo(mem, x.Substring(9), minuto);
            if (x.StartsWith("visto:", StringComparison.Ordinal)) return Leer(mem, "vm_x_" + x.Substring(6)) > 0;
            if (x.StartsWith("ido:", StringComparison.Ordinal))
            {
                string id = x.Substring(4);
                return Leer(mem, "vm_x_" + id) > 0 && !Activo(mem, id, minuto);
            }
            if (x.StartsWith("visto_hace<", StringComparison.Ordinal))
            {
                int dos = x.IndexOf(':');
                float horas;
                if (dos < 0 || !float.TryParse(x.Substring(11, dos - 11), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out horas)) return false;
                int v = Leer(mem, "vm_x_" + x.Substring(dos + 1));
                return v > 0 && minuto - (v - 1) < horas * 60f;
            }
            return null;
        }
    }
}
