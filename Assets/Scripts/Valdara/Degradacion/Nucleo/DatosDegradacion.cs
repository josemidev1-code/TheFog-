using System;
using System.Collections.Generic;
using TheFog.Partida;

namespace TheFog.Valdara.Degradacion
{
    // Hilo degradación: clases de DATOS del «estado del pueblo». Se leen de Assets/Resources/Valdara/degradacion.json.
    // Núcleo puro (sin UnityEngine): lo compilan Unity y la prueba de fuera (tools/valdara_degrada).
    // Mismas reglas que el motor de partida para que valgan a la vez JsonUtility y System.Text.Json:
    // solo campos públicos, un objeto en la raíz, sin diccionarios, sin null y sin comentarios en el JSON.
    //
    // De qué depende: del canon («Decisiones de Josemi (1/12/2026)»: el pueblo se degrada día a día) y del guion maestro
    // (docs/coordinacion/guion/DIAS.md: «Sin luz», «Puertas cerradas», «Casas vacías»). El guion es una PROPUESTA
    // pendiente de aprobar (GUION_MAESTRO.md, apartado 11): todo lo que aquí viene de él lleva «nota» en el JSON.

    /// <summary>Estados de una casa, de menos a más caída. El rango nunca baja de un día al siguiente.</summary>
    public static class EstadoCasa
    {
        public const string Habitada = "habitada";       // 0: puede contestar alguien
        public const string Cerrada = "cerrada";         // 1: persiana bajada, nadie contesta
        public const string Cuerpo = "cuerpo";           // 2: esta noche mataron a alguien aquí
        public const string Monte = "monte";             // 2: quien vivía aquí se fue: puerta abierta, la cena servida
        public const string Vaciando = "vaciando";       // 3: hoy la vacían los de los monos blancos
        public const string Vaciada = "vaciada";         // 4: ya pasaron: limpia, demasiado limpia
        public const string Precintada = "precintada";   // 5: precinto en la puerta

        public static readonly string[] Todos = { Habitada, Cerrada, Cuerpo, Monte, Vaciando, Vaciada, Precintada };

        public static int Rango(string estado)
        {
            switch (estado)
            {
                case Cerrada: return 1;
                case Cuerpo:
                case Monte: return 2;
                case Vaciando: return 3;
                case Vaciada: return 4;
                case Precintada: return 5;
                default: return 0;
            }
        }

        public static bool Existe(string estado) { return Array.IndexOf(Todos, estado) >= 0; }
    }

    /// <summary>Una calle del pueblo, de la plaza hacia fuera. Las medidas repiten las de EntornoLayout (constructor).</summary>
    [Serializable]
    public class CalleDatos
    {
        /// <summary>norte, sur, este, oeste.</summary>
        public string id;
        /// <summary>Solo para el equipo (no lo ve el jugador).</summary>
        public string nombre;
        /// <summary>Boca de la calle en la plaza.</summary>
        public float x0, z0;
        /// <summary>Final de la calle, fuera del pueblo.</summary>
        public float x1, z1;
        /// <summary>0–1: cuánto mira esta calle hacia la mina. Por ahí llegan antes la humedad, la niebla y los cierres.</summary>
        public float haciaMina;
        /// <summary>Por aquí entra Daniel: nunca se corta.</summary>
        public bool entrada;
        /// <summary>Tiene un corte que puede avanzar hacia la plaza (la calle sur, la de la mina).</summary>
        public bool cordonable;
        /// <summary>Metros desde la boca al corte que YA hay el jueves (la valla de la calle sur). 0 = ninguno.</summary>
        public float cordonInicial;
        /// <summary>El corte nunca se acerca a la plaza más que esto.</summary>
        public float cordonMinimo = 8f;
    }

    /// <summary>Una luz que sigue encendida en el pueblo: cerca de ella no aparece un cuerpo («nunca a plena luz»).</summary>
    [Serializable]
    public class LuzDatos
    {
        public string id;
        public float x, z, radio;
    }

    [Serializable]
    public class TrazadoDatos
    {
        public float plazaX, plazaZ = -150f, plazaMedioX = 12f, plazaMedioZ = 11f;
        /// <summary>Media calle: de eje a fachada.</summary>
        public float calleMedia = 3.2f;
        /// <summary>Donde para la furgoneta.</summary>
        public float llegadaX, llegadaZ;
        public List<CalleDatos> calles = new List<CalleDatos>();
        public List<LuzDatos> luces = new List<LuzDatos>();
    }

    /// <summary>Lo que puede pasar como mucho (y como poco) en un día. Los topes vienen del guion: el jueves, casi nada.</summary>
    [Serializable]
    public class DiaDatos
    {
        /// <summary>Día del motor: 1 = jueves 12 … 5 = lunes 16.</summary>
        public int dia;
        public string nombre;
        /// <summary>El título del día en el guion: «Sin luz», «Puertas cerradas», «Casas vacías».</summary>
        public string lema;
        /// <summary>Fracción de casas sin nombre caídas (cerradas o peor) con la presión a 0 y a 1.</summary>
        public float caidasMin, caidasMax;
        /// <summary>Casas cuyos dueños se han ido esa noche: puerta abierta y la cena servida.</summary>
        public int monteMax;
        /// <summary>Cuerpos nuevos esa noche, además del «primer muerto» del guion.</summary>
        public int cuerposOtros;
        /// <summary>Cuerpos a la vista que el día tiene como poco (el sábado del guion: «un cuerpo bajo una manta en un portal»).</summary>
        public int cuerposMin;
        /// <summary>Equipos de monos blancos vaciando casas ese día (cada equipo, una casa).</summary>
        public int equiposVertice;
        /// <summary>Puertas que se precintan ese día.</summary>
        public int sellos;
        /// <summary>Metros que avanza el corte de la calle sur hacia la plaza.</summary>
        public float avanceCordonMin, avanceCordonMax;
        /// <summary>Farolas de sodio de la plaza que siguen vivas.</summary>
        public int farolasVivas;
        /// <summary>Siluetas quietas a la vista (de las cinco que pone el constructor).</summary>
        public int siluetas;
        /// <summary>Nivel de humedad (0–3) que alcanza ese día el final de una calle que mira del todo a la mina.</summary>
        public float humedad;
        /// <summary>Metros desde el centro de la plaza a partir de los que hay niebla baja (la calle sur, siempre).</summary>
        public float nieblaDesde;
        /// <summary>Hay soldados en el pueblo.</summary>
        public bool ejercito;
    }

    [Serializable]
    public class GrupoCondiciones
    {
        public List<string> condiciones = new List<string>();
        public string nota;
    }

    [Serializable]
    public class ModificadorPresion
    {
        public List<string> condiciones = new List<string>();
        /// <summary>Se suma a la presión (0–1) si se cumplen las condiciones.</summary>
        public float suma;
        public string nota;
    }

    /// <summary>La presión del día (0–1): de qué depende que el pueblo caiga más deprisa o más despacio.</summary>
    [Serializable]
    public class PresionDatos
    {
        public float porNiebla = 0.10f;
        /// <summary>Por cada punto de la medida «pueblo» por debajo de 0: te cierran antes las puertas.</summary>
        public float porPuebloNegativo = 0.04f;
        /// <summary>Por cada punto de «pueblo» por encima de 0 (resta).</summary>
        public float porPuebloPositivo = 0.03f;
        /// <summary>Por cada vecino infectado que duerme fuera del refugio (cuenta su etapa).</summary>
        public float porInfectadoSuelto = 0.08f;
        public float porIdo = 0.06f;
        /// <summary>Desvío al azar por partida y día (±).</summary>
        public float azar = 0.15f;
        public List<ModificadorPresion> modificadores = new List<ModificadorPresion>();
    }

    /// <summary>Un rasgo de semilla (guion maestro, apartado 9): lo decide la semilla y no cambia en toda la partida.</summary>
    [Serializable]
    public class RasgoValor
    {
        public string valor;
        public float peso = 1f;
    }

    [Serializable]
    public class RasgoDatos
    {
        public string id;
        public List<RasgoValor> valores = new List<RasgoValor>();
        public string nota;
    }

    /// <summary>Dónde está un sitio: una puerta por id, una casa por fila y orden, un ancla que ya existe o un punto fijo.</summary>
    [Serializable]
    public class LugarDatos
    {
        /// <summary>Id fijo de PuertaLlamable («vecino», «dispensario», «casa_radio»).</summary>
        public string puerta;
        /// <summary>Fila de PuebloBuilder («Plaza este sur», «Calle este, norte»…) y qué casa de ella.</summary>
        public string fila;
        /// <summary>primera, ultima o media (por el número de casa).</summary>
        public string orden;
        /// <summary>Sitio que no es una casa: el de un «cuerpo» o el de un equipo de hoy («cuerpo», «vaciando», «monte»).</summary>
        public string dinamico;
        /// <summary>Id de un AnclaGuion que ya pone el constructor («bar», «plaza»…): en Unity manda su posición.</summary>
        public string ancla;
        /// <summary>Calle con corte: el sitio se queda siempre delante del corte, esté donde esté («sur»).</summary>
        public string cordon;
        /// <summary>Punto fijo (y reserva si la casa no existe en esta escena): XZ del mundo y hacia dónde se mira, en grados.</summary>
        public float x, z, mira;
    }

    /// <summary>Qué lanza un sitio al pararse en él: un diálogo (Resources/Dialogos) o un evento (carta del motor).</summary>
    [Serializable]
    public class EngancheDatos
    {
        /// <summary>dialogo o carta.</summary>
        public string tipo;
        public string id;
        /// <summary>Se miran con el estado de la partida EN ESE MOMENTO (gramática del motor, la nueva incluida) y con
        /// las del pueblo («pueblo:», «casa:», «sitio:», «veces»). Gana el primero de la lista que las cumple.</summary>
        public List<string> condiciones = new List<string>();
        /// <summary>Paradas que cuesta solo por lanzarlo (cuenta:paradas_hoy). Los diálogos y cartas de este hilo la cobran
        /// dentro de su JSON (así cuenta igual los lance quien los lance), y aquí van con 0 para no cobrarla dos veces.</summary>
        public int paradas;
        /// <summary>No se repite el mismo día (el guion permite volver otro día con otra apertura).</summary>
        public bool unaVezAlDia = true;
        public string nota;
    }

    /// <summary>Cómo está un sitio un día, según lo que hizo Daniel. Gana la primera versión que se cumple.</summary>
    [Serializable]
    public class VersionSitio
    {
        public string id;
        public List<int> dias = new List<int>();
        /// <summary>Se miran con la foto del día (lo que pasó hasta esta mañana). Gramática del motor, más pieza: y rasgo:.</summary>
        public List<string> condiciones = new List<string>();
        /// <summary>Si el sitio es una casa: el estado que enseña hoy. Vacío = habitada.</summary>
        public string casa;
        /// <summary>Variante (de «variantes») con las piezas que se colocan. Vacío = nada.</summary>
        public string variante;
        /// <summary>Regla del guion (apartado 6): a través de qué se habla aquí. puerta, postigo, reja, ventanilla, biombo, contraluz, de_espaldas, nadie.</summary>
        public string aTravesDe;
        /// <summary>Hoy hay algo que hacer aquí (cuenta entre los «cinco a siete sitios con algo»).</summary>
        public bool abierto = true;
        public List<EngancheDatos> enganches = new List<EngancheDatos>();
        public string notas;
    }

    /// <summary>Un sitio con nombre del pueblo: la tienda, el dispensario, la casa de Maruja, el cordón…</summary>
    [Serializable]
    public class SitioDatos
    {
        public string id;
        /// <summary>Para el equipo.</summary>
        public string nombre;
        public LugarDatos lugar = new LugarDatos();
        /// <summary>Metros a los que se puede usar (los que no son una puerta).</summary>
        public float radio = 2.5f;
        /// <summary>Rótulo al mirarlo de cerca.</summary>
        public string rotulo;
        public List<VersionSitio> versiones = new List<VersionSitio>();
        public string nota;
    }

    /// <summary>Quién es «el primer muerto» (evento valdara_cuerpo) y en qué portal aparece. Gana el primero que se cumple.</summary>
    [Serializable]
    public class CuerpoQuien
    {
        public string quien;
        public List<int> dias = new List<int>();
        public List<string> condiciones = new List<string>();
        public LugarDatos lugar = new LugarDatos();
        public string nota;
    }

    [Serializable]
    public class CuerposDatos
    {
        /// <summary>Canon: los matan los infectados «durante la noche». La primera noche con cazadores es la del 12 al 13.</summary>
        public int diaMinimo = 2;
        /// <summary>Rasgo de semilla que dice qué día aparece el primero, y el día al que corresponde cada valor.</summary>
        public string rasgoPrimero = "primer_muerto";
        public List<ParValor> diaPorValor = new List<ParValor>();
        public List<CuerpoQuien> quien = new List<CuerpoQuien>();
        /// <summary>Otros cuerpos por noche = porNoche + porInfectadoSuelto × (etapas) + porNiebla × niebla (con el tope del día).</summary>
        public float porNoche = 0.1f;
        public float porInfectadoSuelto = 0.30f, porNiebla = 0.12f;
        /// <summary>Tope de cuerpos a la vista a la vez en todo el pueblo. Nunca decenas: pesan más si son pocos.</summary>
        public int maxVisibles = 3;
        /// <summary>Distancia mínima entre dos cuerpos visibles.</summary>
        public float separacion = 14f;
    }

    /// <summary>Una pieza que se coloca: un modelo (por clave) en un sitio relativo a la puerta de la casa o al corte de la calle.</summary>
    [Serializable]
    public class PiezaDatos
    {
        /// <summary>Clave de «modelos». Si el modelo falta, no se pone nada: queda un sitio pendiente con su nombre.</summary>
        public string modelo;
        /// <summary>portal (dentro, tras la puerta), umbral (pegado a la fachada, fuera), acera, calle (eje), tras (detrás del corte).</summary>
        public string lugar;
        /// <summary>Metros a lo largo de la fachada (dx) y hacia la calle (dz; negativo = dentro de la casa).</summary>
        public float dx, dz;
        public float azarPos;
        /// <summary>Giro respecto a «mirando a la calle» y su desvío al azar.</summary>
        public float giro, giroAzar;
        public int cantidadMin = 1, cantidadMax = 1;
        /// <summary>Separación entre copias, a lo largo de la fachada.</summary>
        public float paso = 0.6f;
        public float prob = 1f;
        /// <summary>Solo sale cuando la casa lleva estos días en ese estado (las moscas, el perro que no se aparta).</summary>
        public int trasDias;
        /// <summary>Id de PuntoSonido que acompaña a la pieza (no suena aquí: lo recoge la capa de audio).</summary>
        public string sonido;
        /// <summary>Va apoyada encima de la pieza anterior de la misma variante (los platos sobre la mesa).</summary>
        public bool encima;
        public string nota;
    }

    /// <summary>Una manera de verse una casa en un estado, o el corte de la calle. Se elige por peso con la semilla.</summary>
    [Serializable]
    public class VarianteDatos
    {
        public string id;
        /// <summary>Estado de casa (cerrada, cuerpo, monte, vaciando, vaciada, precintada), «cordon» o «sitio» (solo por nombre).</summary>
        public string estado;
        public List<string> condiciones = new List<string>();
        public float peso = 10f;
        public int diaMin = 1, diaMax = 5;
        /// <summary>Calles en que vale (norte, sur, este, oeste, plaza). Vacío = cualquiera.</summary>
        public List<string> calles = new List<string>();
        /// <summary>Cuánto se abre la hoja de la puerta, en grados (0 = cerrada).</summary>
        public float puertaMin, puertaMax;
        /// <summary>Solo para «cuerpo» (CALIDAD.md §3): tapado, o dentro y en sombra. Nunca entero ni a plena luz.</summary>
        public bool cubierto, interior;
        /// <summary>Rótulo al mirar la puerta. Vacío = el de siempre («llamar»).</summary>
        public string rotulo;
        /// <summary>La puerta deja de poder llamarse (hay un precinto, o no hay a quién).</summary>
        public bool sinLlamar;
        public List<PiezaDatos> piezas = new List<PiezaDatos>();
        /// <summary>Dirección de arte para quien lo monte y lo mire en Unity. No lo ve el jugador.</summary>
        public string notas;
    }

    /// <summary>Un modelo 3D del catálogo. Con «ruta» vacía, FALTA: no se sustituye por nada (norma del equipo).</summary>
    [Serializable]
    public class ModeloDatos
    {
        public string clave;
        /// <summary>Ruta del asset en el proyecto. Vacía = falta el modelo.</summary>
        public string ruta;
        /// <summary>Metros de alto a los que se escala (0 = tamaño original).</summary>
        public float alto;
        public bool colision;
        public string que, tamano, para;
        /// <summary>1 = lo que más mal rollo aporta (o sin lo que no se entiende la escena).</summary>
        public int prioridad;
    }

    /// <summary>Raíz de Resources/Valdara/degradacion.json.</summary>
    [Serializable]
    public class DatosDegradacion
    {
        public int version = 1;
        public string nota;
        public TrazadoDatos trazado = new TrazadoDatos();
        public List<DiaDatos> dias = new List<DiaDatos>();
        public PresionDatos presion = new PresionDatos();
        public List<RasgoDatos> rasgos = new List<RasgoDatos>();
        public CuerposDatos cuerpos = new CuerposDatos();
        /// <summary>Canon: antes de este día no hay monos blancos vaciando casas, ni precintos ni soldados.</summary>
        public int diaVaciado = 3, diaEjercito = 3;
        public List<SitioDatos> sitios = new List<SitioDatos>();
        public List<VarianteDatos> variantes = new List<VarianteDatos>();
        public List<ModeloDatos> modelos = new List<ModeloDatos>();
        /// <summary>Nada de casquería: ninguna nota ni rótulo de los datos puede llevar estas palabras.</summary>
        public List<string> palabrasVetadas = new List<string>();
        /// <summary>Textos de interfaz (rótulos y pies de tecla). Nada de guion.</summary>
        public List<TextoClave> textos = new List<TextoClave>();

        public const int DiasPartida = 5;
        public static readonly string[] Lugares = { "portal", "umbral", "acera", "calle", "tras" };
        public static readonly string[] TiposEnganche = { "dialogo", "carta" };
        public static readonly string[] ATravesDe = { "puerta", "postigo", "reja", "ventanilla", "biombo", "contraluz", "de_espaldas", "nadie" };

        public DiaDatos Dia(int dia)
        {
            foreach (var d in Lista.De(dias)) if (d != null && d.dia == dia) return d;
            return null;
        }

        public CalleDatos Calle(string id)
        {
            foreach (var c in Lista.De(trazado != null ? trazado.calles : null)) if (c != null && c.id == id) return c;
            return null;
        }

        public ModeloDatos Modelo(string clave)
        {
            foreach (var m in Lista.De(modelos)) if (m != null && m.clave == clave) return m;
            return null;
        }

        public VarianteDatos Variante(string id)
        {
            foreach (var v in Lista.De(variantes)) if (v != null && v.id == id) return v;
            return null;
        }

        public SitioDatos Sitio(string id)
        {
            foreach (var s in Lista.De(sitios)) if (s != null && s.id == id) return s;
            return null;
        }

        public RasgoDatos Rasgo(string id)
        {
            foreach (var r in Lista.De(rasgos)) if (r != null && r.id == id) return r;
            return null;
        }

        public string T(string clave)
        {
            foreach (var t in Lista.De(textos)) if (t != null && t.clave == clave) return Texto.De(t.texto);
            return "";
        }

        public static float Largo(CalleDatos c)
        {
            float dx = c.x1 - c.x0, dz = c.z1 - c.z0;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Errores de datos: días que faltan, estados y lugares desconocidos, condiciones mal escritas, modelos sin definir…</summary>
        public List<string> Validar()
        {
            var e = new List<string>();
            if (trazado == null) { e.Add("falta «trazado»"); return e; }
            if (Lista.Vacia(trazado.calles)) e.Add("trazado sin calles");
            int entradas = 0;
            var ids = new HashSet<string>();
            foreach (var c in Lista.De(trazado.calles))
            {
                if (c == null || Texto.Vacio(c.id)) { e.Add("calle sin id"); continue; }
                if (!ids.Add(c.id)) e.Add("calle repetida: " + c.id);
                if (c.entrada) entradas++;
                if (c.entrada && c.cordonable) e.Add("calle " + c.id + ": la calle de entrada no puede cortarse");
                if (Largo(c) < 5f) e.Add("calle " + c.id + ": demasiado corta");
                if (c.cordonInicial > Largo(c)) e.Add("calle " + c.id + ": cordonInicial más largo que la calle");
                if (c.haciaMina < 0f || c.haciaMina > 1f) e.Add("calle " + c.id + ": haciaMina debe ir de 0 a 1");
            }
            if (entradas != 1) e.Add("debe haber exactamente una calle de entrada (hay " + entradas + ")");

            for (int d = 1; d <= DiasPartida; d++) if (Dia(d) == null) e.Add("falta el día " + d);
            DiaDatos antes = null;
            foreach (var d in Lista.De(dias))
            {
                if (d == null) continue;
                string p = "día " + d.dia + ": ";
                if (d.caidasMin < 0f || d.caidasMax > 1f || d.caidasMin > d.caidasMax) e.Add(p + "caidasMin/caidasMax fuera de 0–1 o al revés");
                if (d.avanceCordonMin > d.avanceCordonMax) e.Add(p + "avance del corte al revés");
                if (antes != null && d.dia == antes.dia + 1)
                {
                    if (d.caidasMin < antes.caidasMin || d.caidasMax < antes.caidasMax) e.Add(p + "el pueblo no puede caer menos que el día anterior");
                    if (d.farolasVivas > antes.farolasVivas) e.Add(p + "no pueden volver farolas");
                    if (d.humedad < antes.humedad) e.Add(p + "la humedad no retrocede");
                    if (antes.ejercito && !d.ejercito) e.Add(p + "el ejército no se va");
                }
                int diaCuerpos = cuerpos != null ? cuerpos.diaMinimo : 2;
                if (d.dia < diaCuerpos && (d.cuerposOtros > 0 || d.monteMax > 0 || d.cuerposMin > 0)) e.Add(p + "cuerpos o casas abandonadas antes del día " + diaCuerpos);
                if (d.dia < diaVaciado && d.equiposVertice > 0) e.Add(p + "monos blancos antes del día " + diaVaciado);
                if (d.dia < diaEjercito && (d.sellos > 0 || d.ejercito)) e.Add(p + "precintos o soldados antes del día " + diaEjercito);
                antes = d;
            }

            foreach (var m in Lista.De(presion != null ? presion.modificadores : null))
                if (m != null) foreach (string c in Lista.De(m.condiciones)) CondicionFoto(c, "presión: ", e);

            foreach (var r in Lista.De(rasgos))
            {
                if (r == null || Texto.Vacio(r.id)) { e.Add("rasgo sin id"); continue; }
                if (Lista.Vacia(r.valores)) e.Add("rasgo " + r.id + ": sin valores");
            }
            if (cuerpos != null)
            {
                if (Rasgo(cuerpos.rasgoPrimero) == null) e.Add("cuerpos: no existe el rasgo «" + cuerpos.rasgoPrimero + "»");
                else
                    foreach (var v in Rasgo(cuerpos.rasgoPrimero).valores)
                    {
                        int dia = 0;
                        foreach (var p in Lista.De(cuerpos.diaPorValor)) if (p != null && p.clave == v.valor) dia = p.valor;
                        if (dia < cuerpos.diaMinimo) e.Add("cuerpos: el valor «" + v.valor + "» del rasgo no tiene día, o es anterior al día " + cuerpos.diaMinimo);
                    }
                bool hayResto = false;
                foreach (var q in Lista.De(cuerpos.quien))
                {
                    if (q == null) continue;
                    if (Lista.Vacia(q.condiciones) && Lista.Vacia(q.dias)) hayResto = true;
                    foreach (string c in Lista.De(q.condiciones)) CondicionFoto(c, "cuerpos.quien " + q.quien + ": ", e);
                    Lugar(q.lugar, "cuerpos.quien " + q.quien + ": ", e);
                }
                if (!hayResto) e.Add("cuerpos.quien: falta uno sin condiciones (alguien tiene que ser el primer muerto)");
            }

            var estadosConVariante = new HashSet<string>();
            var idsVariante = new HashSet<string>();
            foreach (var v in Lista.De(variantes))
            {
                if (v == null) continue;
                string p = "variante " + v.id + ": ";
                if (Texto.Vacio(v.id)) e.Add("variante sin id");
                else if (!idsVariante.Add(v.id)) e.Add("variante repetida: " + v.id);
                bool esCasa = EstadoCasa.Existe(v.estado) && v.estado != EstadoCasa.Habitada;
                if (!esCasa && v.estado != "cordon" && v.estado != "sitio") e.Add(p + "estado desconocido «" + v.estado + "»");
                if (v.estado != "sitio") estadosConVariante.Add(v.estado);
                if (v.peso <= 0f && v.estado != "sitio") e.Add(p + "peso 0 o negativo");
                if (v.puertaMin > v.puertaMax || v.puertaMin < 0f || v.puertaMax > 110f) e.Add(p + "apertura de puerta fuera de 0–110 o al revés");
                if (v.estado == EstadoCasa.Cuerpo && !v.cubierto && !v.interior) e.Add(p + "un cuerpo va tapado o dentro y en sombra, nunca entero ni a plena luz (CALIDAD.md §3)");
                if (v.estado == EstadoCasa.Cuerpo && v.interior && v.puertaMax > 40f) e.Add(p + "con el cuerpo dentro, la puerta solo se entorna (≤ 40°)");
                foreach (string c in Lista.De(v.condiciones)) CondicionFoto(c, p, e);
                foreach (var pz in Lista.De(v.piezas))
                {
                    if (pz == null) continue;
                    if (Modelo(pz.modelo) == null) e.Add(p + "pieza con modelo sin definir «" + pz.modelo + "»");
                    if (Array.IndexOf(Lugares, pz.lugar) < 0) e.Add(p + "lugar desconocido «" + pz.lugar + "»");
                    if (pz.cantidadMin < 0 || pz.cantidadMax < pz.cantidadMin) e.Add(p + "cantidades al revés en " + pz.modelo);
                    if (pz.prob < 0f || pz.prob > 1f) e.Add(p + "prob fuera de 0–1 en " + pz.modelo);
                }
                Vetadas(v.notas, p, e);
                Vetadas(v.rotulo, p, e);
            }
            foreach (string s in new[] { EstadoCasa.Cerrada, EstadoCasa.Cuerpo, EstadoCasa.Monte, EstadoCasa.Vaciando, EstadoCasa.Vaciada, EstadoCasa.Precintada, "cordon" })
                if (!estadosConVariante.Contains(s)) e.Add("no hay ninguna variante para «" + s + "»");

            var claves = new HashSet<string>();
            foreach (var m in Lista.De(modelos))
            {
                if (m == null || Texto.Vacio(m.clave)) { e.Add("modelo sin clave"); continue; }
                if (!claves.Add(m.clave)) e.Add("modelo repetido: " + m.clave);
                if (Texto.Vacio(m.ruta) && (Texto.Vacio(m.que) || Texto.Vacio(m.tamano) || Texto.Vacio(m.para) || m.prioridad <= 0))
                    e.Add("modelo " + m.clave + ": falta y no dice qué es, tamaño, para qué o prioridad");
                Vetadas(m.que, "modelo " + m.clave + ": ", e);
                Vetadas(m.para, "modelo " + m.clave + ": ", e);
            }

            var idsSitio = new HashSet<string>();
            foreach (var s in Lista.De(sitios))
            {
                if (s == null || Texto.Vacio(s.id)) { e.Add("sitio sin id"); continue; }
                string p = "sitio " + s.id + ": ";
                if (!idsSitio.Add(s.id)) e.Add("sitio repetido: " + s.id);
                Lugar(s.lugar, p, e);
                if (Lista.Vacia(s.versiones)) e.Add(p + "sin versiones");
                foreach (var v in Lista.De(s.versiones))
                {
                    if (v == null) continue;
                    string pv = p + "versión " + v.id + ": ";
                    foreach (int d in Lista.De(v.dias)) if (d < 1 || d > DiasPartida) e.Add(pv + "día fuera de rango " + d);
                    foreach (string c in Lista.De(v.condiciones)) CondicionFoto(c, pv, e);
                    if (!Texto.Vacio(v.casa))
                    {
                        if (!EstadoCasa.Existe(v.casa)) e.Add(pv + "estado de casa desconocido «" + v.casa + "»");
                        int min = MinimoDia(v.dias);
                        if (v.casa == EstadoCasa.Cuerpo && cuerpos != null && min < cuerpos.diaMinimo) e.Add(pv + "cuerpo antes del día " + cuerpos.diaMinimo);
                        if ((v.casa == EstadoCasa.Vaciando || v.casa == EstadoCasa.Vaciada) && min < diaVaciado) e.Add(pv + "casa vaciada antes del día " + diaVaciado);
                        if (v.casa == EstadoCasa.Precintada && min < diaEjercito) e.Add(pv + "precinto antes del día " + diaEjercito);
                    }
                    if (!Texto.Vacio(v.variante) && Variante(v.variante) == null) e.Add(pv + "no existe la variante «" + v.variante + "»");
                    if (!Texto.Vacio(v.aTravesDe) && Array.IndexOf(ATravesDe, v.aTravesDe) < 0) e.Add(pv + "aTravesDe desconocido «" + v.aTravesDe + "»");
                    foreach (var g in Lista.De(v.enganches))
                    {
                        if (g == null) continue;
                        if (Array.IndexOf(TiposEnganche, g.tipo) < 0) e.Add(pv + "enganche de tipo desconocido «" + g.tipo + "»");
                        if (Texto.Vacio(g.id)) e.Add(pv + "enganche sin id");
                        if (g.paradas < 0 || g.paradas > 2) e.Add(pv + "paradas fuera de 0–2 en " + g.id);
                        foreach (string c in Lista.De(g.condiciones))
                        {
                            string error;
                            if (!CondicionPueblo.Valida(c, out error)) e.Add(pv + g.id + ": " + error);
                        }
                    }
                    Vetadas(v.notas, pv, e);
                }
            }
            return e;
        }

        static int MinimoDia(List<int> dias)
        {
            if (Lista.Vacia(dias)) return 1;
            int m = int.MaxValue;
            foreach (int d in dias) if (d < m) m = d;
            return m;
        }

        void Lugar(LugarDatos l, string p, List<string> e)
        {
            if (l == null) { e.Add(p + "sin lugar"); return; }
            if (!Texto.Vacio(l.orden) && l.orden != "primera" && l.orden != "ultima" && l.orden != "media") e.Add(p + "orden desconocido «" + l.orden + "»");
            if (!Texto.Vacio(l.dinamico) && !EstadoCasa.Existe(l.dinamico)) e.Add(p + "lugar dinámico desconocido «" + l.dinamico + "»");
        }

        void Vetadas(string texto, string p, List<string> e)
        {
            if (Texto.Vacio(texto)) return;
            string t = texto.ToLowerInvariant();
            foreach (string v in Lista.De(palabrasVetadas))
                if (!Texto.Vacio(v) && t.Contains(v.ToLowerInvariant())) e.Add(p + "lleva la palabra vetada «" + v + "» (nada de casquería)");
        }

        /// <summary>Una condición que se mira con la foto del día: la gramática del motor, más pieza: y rasgo:.</summary>
        static void CondicionFoto(string c, string p, List<string> e)
        {
            string error;
            if (!FotoPartida.Entiende(c, out error)) e.Add(p + error);
        }
    }
}
