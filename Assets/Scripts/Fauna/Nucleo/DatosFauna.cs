using System;
using System.Collections.Generic;

namespace TheFog.Fauna
{
    // Hilo fauna (FAUNA.md): los datos de la vida del lugar, tal cual vienen de Resources/Fauna/fauna.json.
    // C# puro, sin Unity (JsonUtility los lee igual: campos públicos, [Serializable], listas). Lo prueba tools/fauna.

    /// <summary>Un intervalo cerrado [min, max].</summary>
    [Serializable]
    public class Rango
    {
        public float min, max;
        public Rango() { }
        public Rango(float a, float b) { min = a; max = b; }
        /// <summary>Un valor del rango con u en [0, 1).</summary>
        public float En(double u) { return (float)(min + (Math.Max(min, max) - min) * u); }
    }

    /// <summary>Un sonido de vida de un lugar (FAUNA.md, apartado 1).</summary>
    [Serializable]
    public class SonidoVida
    {
        public string id;
        /// <summary>Qué es, en palabras (para el informe y la consola).</summary>
        public string que;
        /// <summary>cabana, bosque, torre, valdara.</summary>
        public List<string> lugares = new List<string>();
        /// <summary>Fases del motor: manana, dia, tarde, noche, madrugada. Vacía = todas.</summary>
        public List<string> horas = new List<string>();
        /// <summary>Rutas en Resources sin extensión. Cada una se prueba tal cual y con _1 … _9.</summary>
        public List<string> clips = new List<string>();
        public float peso = 1f;
        /// <summary>Metros desde Daniel (posición real 3D).</summary>
        public Rango distancia = new Rango(20f, 45f);
        /// <summary>Metros sobre el suelo: un pájaro en la copa, un jabalí a ras.</summary>
        public Rango altura = new Rango(0.3f, 1f);
        public Rango volumen = new Rango(0.2f, 0.35f);
        public Rango tono = new Rango(0.95f, 1.05f);
        /// <summary>Alcance de la fuente (caída lineal hasta aquí).</summary>
        public float alcance = 60f;
        /// <summary>Cuántas veces seguidas (un perro que ladra tres veces) y cada cuánto.</summary>
        public Rango veces = new Rango(1f, 1f);
        public Rango cada = new Rango(0.6f, 1.2f);
        /// <summary>Metros que se mueve la fuente entre una vez y la siguiente (algo que pisa hojas y avanza).</summary>
        public float paso = 0f;
        /// <summary>Segundos antes de que vuelva a sonar este mismo id.</summary>
        public float memoria = 60f;
        /// <summary>Suena también con niebla alta (la rama rota cerca de la cabaña, muy de tarde en tarde).</summary>
        public bool conNieblaAlta;
        /// <summary>Solo con niebla alta (no suena con el monte despejado).</summary>
        public bool soloNieblaAlta;
        /// <summary>Una vez por partida (el aullido lejano). Se apunta con una bandera del motor si lo hay.</summary>
        public bool unaVezPorPartida;
        /// <summary>Desde qué día de partida (0 = el prólogo).</summary>
        public int diaMin;
        /// <summary>Silencio de vida después de sonar (los perros que ladran y callan de golpe): segundos.</summary>
        public Rango silencioTras = new Rango(0f, 0f);
    }

    /// <summary>El paisaje sonoro: cada cuánto suena algo y cuándo calla.</summary>
    [Serializable]
    public class ConfigSonidoVida
    {
        /// <summary>Segundos entre dos sonidos de vida (de día; de tarde y de noche se estira con mult*).</summary>
        public float intervaloMin = 12f, intervaloMax = 34f;
        public float multManana = 1f, multDia = 1f, multTarde = 1.25f, multNoche = 1.7f, multMadrugada = 2f;
        /// <summary>Dentro de la cabaña lo de fuera se oye menos y más de tarde en tarde.</summary>
        public float multVolumenDentro = 0.55f, multIntervaloDentro = 1.4f;
        public float esperaInicial = 5f;
        /// <summary>Con esta niebla o más, la vida calla (salvo lo marcado conNieblaAlta).</summary>
        public int nieblaCalla = 3;
        /// <summary>Con niebla alta, de cada turno que podría sonar, cuántos se quedan en nada.</summary>
        public float saltarNieblaAlta = 0.65f;
        /// <summary>Un cazador a menos de esto: todo calla.</summary>
        public float radioCazador = 45f;
        /// <summary>Cuando se va lo que la calló (hueco, cazador, niebla), la vida tarda esto en volver.</summary>
        public float vueltaMin = 25f, vueltaMax = 50f;
        /// <summary>Por debajo de este factor del hueco del director de silencio, se considera hueco.</summary>
        public float umbralHueco = 0.92f;
        public List<SonidoVida> sonidos = new List<SonidoVida>();
        /// <summary>Inquietantes del director de silencio que en realidad son vida del lugar: se les pone peso 0.</summary>
        public List<string> cederDelSilencio = new List<string>();
        /// <summary>Sueltos de los puntos del mapa de Valdara (PuntosAmbiente) que pasan a sonar aquí.</summary>
        public List<string> cederPuntos = new List<string>();
    }

    /// <summary>Un animal que se ve de lejos como sombra (FAUNA.md, apartado 2).</summary>
    [Serializable]
    public class AnimalSilueta
    {
        public string id;
        /// <summary>mira_y_salta (corzo), hoza (jabalí), cruza (zorro), loma (lobo), rama (búho), bandada (cuervos).</summary>
        public string comportamiento;
        public List<string> horas = new List<string>();
        /// <summary>cabana (el claro y la linde), bosque (sendero y monte).</summary>
        public List<string> lugares = new List<string>();
        public float peso = 1f;
        /// <summary>Alto de la silueta en metros (el ancho sale de la textura).</summary>
        public float alto = 1f;
        /// <summary>Metros desde Daniel al aparecer (nunca menos que siluetas.distanciaMinima).</summary>
        public Rango distancia = new Rango(30f, 50f);
        /// <summary>Cuántos (jabalíes con rayones, cuervos).</summary>
        public Rango cuantos = new Rango(1f, 1f);
        /// <summary>Metros por segundo cuando anda, cruza o se va.</summary>
        public float velocidad = 1.2f, velocidadHuida = 5f;
        /// <summary>Sonidos del animal (ids de sonidos de vida) al hacer lo suyo y al irse.</summary>
        public string sonido, sonidoHuida;
        public bool unaVezPorPartida;
        public int diaMin;
    }

    /// <summary>Las sombras de animales: frecuencia, distancias, la ambigüedad.</summary>
    [Serializable]
    public class ConfigSiluetas
    {
        public bool activas = true;
        /// <summary>Segundos entre dos tiradas de aparición mientras Daniel está fuera.</summary>
        public float intervaloMin = 140f, intervaloMax = 320f;
        public float esperaInicial = 90f;
        /// <summary>Probabilidad de que la tirada saque un animal.</summary>
        public float probAparicion = 0.45f;
        /// <summary>Regla dura: nunca se ven más cerca que esto. Se desvanecen entre distanciaMinima y +3 m.</summary>
        public float distanciaMinima = 25f;
        /// <summary>Si Daniel se acerca a menos de esto, o va hacia ellos, se van.</summary>
        public float distanciaHuida = 32f;
        /// <summary>Daniel «va hacia ellos» si se acerca más rápido que esto (m/s).</summary>
        public float acercamientoHuida = 0.6f;
        /// <summary>Solo dentro de la niebla: niebla mínima y máxima para los animales de verdad.</summary>
        public int nieblaMin = 1, nieblaMax = 2;
        /// <summary>La ambigüedad: desde este día, en estas horas y con esta niebla o más, a veces la silueta que mira no salta.</summary>
        public int ambiguaDiaMin = 2;
        public List<string> ambiguaHoras = new List<string>();
        public int ambiguaNieblaMin = 2;
        public float probAmbigua = 0.35f;
        /// <summary>Segundos que se queda la silueta ambigua después de mirar (si Daniel no aparta la vista antes).</summary>
        public Rango ambiguaQueda = new Rango(5f, 11f);
        /// <summary>La mirada: lo que se para el corzo a mirar a Daniel (los dos segundos del cazador).</summary>
        public Rango mirada = new Rango(1.8f, 2.3f);
        public List<AnimalSilueta> animales = new List<AnimalSilueta>();
    }

    /// <summary>Un animal en la foto de la ventana (FAUNA.md, apartado 3).</summary>
    [Serializable]
    public class AnimalVentana
    {
        public string id;
        /// <summary>Qué silueta (id de siluetas.animales) y qué postura.</summary>
        public string silueta;
        public int postura;
        /// <summary>linde, furgoneta, porche, poste.</summary>
        public string sitio;
        public List<string> horas = new List<string>();
        /// <summary>Probabilidad por fase y día (decide la semilla: mirar dos veces da lo mismo).</summary>
        public float prob = 0.3f;
        public Rango cuantos = new Rango(1f, 1f);
        /// <summary>Solo con la luz del porche encendida (los ojos del zorro) o solo sin ella.</summary>
        public bool conLuzPorche, sinLuzPorche;
        /// <summary>En vez de la silueta, dos ojos que devuelven la luz.</summary>
        public bool soloOjos;
        /// <summary>La línea de Daniel si sale (vacía = no dice nada distinto) y su prioridad frente a las de ventana.json.</summary>
        public string linea;
        public int prioridad = 45;
        /// <summary>Solo la primera vez que se mira por la ventana en esa fase («al abrir»).</summary>
        public bool soloPrimeraMirada;
        public int diaMin;
    }

    [Serializable]
    public class ConfigVentana
    {
        public bool activa = true;
        public List<AnimalVentana> animales = new List<AnimalVentana>();
        /// <summary>Por la mañana, si la tarde anterior hubo jabalíes, el claro está levantado.</summary>
        public string idJabalies = "jabalies_claro";
        public float claroLevantadoProb = 1f;
        /// <summary>Línea de la mañana con el claro levantado (vacía hasta que el guion la dé) y su prioridad.</summary>
        public string lineaClaroLevantado;
        public int prioridadClaroLevantado = 40;
        /// <summary>Noche sin luz y con niebla: no hay ningún animal. Esta niebla o más.</summary>
        public int nieblaSinAnimales = 2;
    }

    /// <summary>La raíz de fauna.json.</summary>
    [Serializable]
    public class ConfigFauna
    {
        public int version = 1;
        public string nota;
        public bool activo = true;
        public bool registrarEnConsola = true;
        public ConfigSonidoVida sonido = new ConfigSonidoVida();
        public ConfigSiluetas siluetas = new ConfigSiluetas();
        public ConfigVentana ventana = new ConfigVentana();

        static readonly string[] Lugares = { "cabana", "bosque", "torre", "valdara" };
        static readonly string[] Horas = { "manana", "dia", "tarde", "noche", "madrugada" };
        static readonly string[] Comportamientos = { "mira_y_salta", "hoza", "cruza", "loma", "rama", "bandada" };
        static readonly string[] Sitios = { "linde", "furgoneta", "porche", "poste" };

        /// <summary>Lo que está mal en los datos (vacío = todo bien).</summary>
        public List<string> Validar()
        {
            var l = new List<string>();
            if (sonido == null) { l.Add("falta «sonido»"); return l; }
            if (sonido.intervaloMin <= 0f || sonido.intervaloMax < sonido.intervaloMin) l.Add("sonido: intervalo mal");
            var ids = new HashSet<string>();
            foreach (var s in sonido.sonidos)
            {
                if (s == null || string.IsNullOrEmpty(s.id)) { l.Add("sonido sin id"); continue; }
                if (!ids.Add(s.id)) l.Add(s.id + ": id repetido");
                if (s.clips == null || s.clips.Count == 0) l.Add(s.id + ": sin clips");
                if (s.lugares == null || s.lugares.Count == 0) l.Add(s.id + ": sin lugares");
                else foreach (string g in s.lugares) if (Array.IndexOf(Lugares, g) < 0) l.Add(s.id + ": lugar desconocido «" + g + "»");
                if (s.horas != null) foreach (string h in s.horas) if (Array.IndexOf(Horas, h) < 0) l.Add(s.id + ": hora desconocida «" + h + "»");
                if (s.peso <= 0f) l.Add(s.id + ": peso 0");
                if (s.volumen == null || s.volumen.max > 0.8f) l.Add(s.id + ": volumen por encima de 0,8 (la vida del lugar es de fondo)");
                if (s.distancia == null || s.distancia.min < 3f) l.Add(s.id + ": demasiado cerca (menos de 3 m)");
                if (s.alcance < (s.distancia != null ? s.distancia.max : 0f)) l.Add(s.id + ": el alcance no llega a la distancia máxima");
            }
            if (siluetas != null)
            {
                if (siluetas.distanciaMinima < 25f) l.Add("siluetas: distanciaMinima por debajo de 25 m (FAUNA.md: siempre de lejos)");
                foreach (var a in siluetas.animales)
                {
                    if (a == null || string.IsNullOrEmpty(a.id)) { l.Add("silueta sin id"); continue; }
                    if (Array.IndexOf(Comportamientos, a.comportamiento) < 0) l.Add(a.id + ": comportamiento desconocido «" + a.comportamiento + "»");
                    if (a.distancia == null || a.distancia.min < siluetas.distanciaMinima) l.Add(a.id + ": aparece más cerca que distanciaMinima");
                    foreach (string h in a.horas) if (Array.IndexOf(Horas, h) < 0) l.Add(a.id + ": hora desconocida «" + h + "»");
                    if (!string.IsNullOrEmpty(a.sonido) && !ids.Contains(a.sonido)) l.Add(a.id + ": sonido «" + a.sonido + "» no está en sonido.sonidos");
                    if (!string.IsNullOrEmpty(a.sonidoHuida) && !ids.Contains(a.sonidoHuida)) l.Add(a.id + ": sonidoHuida «" + a.sonidoHuida + "» no está en sonido.sonidos");
                }
            }
            if (ventana != null)
                foreach (var v in ventana.animales)
                {
                    if (v == null || string.IsNullOrEmpty(v.id)) { l.Add("animal de ventana sin id"); continue; }
                    if (Array.IndexOf(Sitios, v.sitio) < 0) l.Add(v.id + ": sitio desconocido «" + v.sitio + "»");
                    if (!v.soloOjos && (siluetas == null || siluetas.animales.Find(a => a != null && a.id == v.silueta) == null))
                        l.Add(v.id + ": silueta «" + v.silueta + "» no existe");
                }
            return l;
        }
    }
}
