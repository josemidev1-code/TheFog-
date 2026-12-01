using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TheFog.Partida;

namespace TheFog.Cabana
{
    // Hilo cabaña: el viaje en furgoneta. Pantalla en negro y solo sonido: puerta, arranque, motor, carretera, algo en la
    // niebla, freno, puerta. Aquí están los datos (Resources/Cabana/viaje.json) y quien compone, a partir de ellos, del día,
    // de la niebla y de la semilla, la lista de sonidos con sus tiempos. Quien los hace sonar es ViajeFurgoneta (Unity).
    // Núcleo puro: se compone y se mide fuera de Unity (tools/cabana).

    [Serializable]
    public class Rango
    {
        public float min, max;
        public bool Vacio { get { return min == 0f && max == 0f; } }
        public float Valor(AzarCabana a) { return a.Entre(min, Math.Max(min, max)); }
        /// <summary>Como Valor, pero un rango sin escribir (0, 0) vale «porDefecto». Gasta la tirada igual.</summary>
        public float ValorO(AzarCabana a, float porDefecto) { float v = Valor(a); return Vacio ? porDefecto : v; }
    }

    /// <summary>Cuándo vale un sonido o un bucle: días, sentido del viaje, condiciones del estado y suerte de la semilla.</summary>
    [Serializable]
    public class FiltroViaje
    {
        /// <summary>Días (1 = jueves 12). Vacío = cualquiera.</summary>
        public List<int> dias = new List<int>();
        /// <summary>«ida», «vuelta» o vacío (los dos).</summary>
        public string sentido;
        public List<string> condiciones = new List<string>();
        /// <summary>0 = siempre. Se le suma porNiebla por punto de niebla.</summary>
        public float probabilidad, porNiebla;
    }

    /// <summary>Un sonido suelto dentro de un tramo (un portazo, un tirón del arranque, una pisada).</summary>
    [Serializable]
    public class SonidoViaje : FiltroViaje
    {
        public string id;
        /// <summary>Rutas de Resources sin extensión; la semilla elige una.</summary>
        public List<string> clips = new List<string>();
        /// <summary>true = el clip puede no estar en el proyecto (no es un error de datos).</summary>
        public bool opcional;
        /// <summary>Segundos desde el principio del tramo.</summary>
        public Rango inicio = new Rango();
        public Rango volumen = new Rango(), tono = new Rango(), paneo = new Rango();
        /// <summary>Repeticiones (0 = una) y separación entre ellas.</summary>
        public Rango veces = new Rango(), cada = new Rango();
        /// <summary>Lo que ocupa, más o menos (para que el tramo no se quede corto). 0 = 0,4 s.</summary>
        public float dura;
        public float volumenPorNiebla, tonoPorDia;
        /// <summary>true = es una voz: se multiplica por el volumen de voces del juego (hoy, apagadas).</summary>
        public bool voz;
    }

    /// <summary>Valores de un bucle al ACABAR un tramo; entre clave y clave se va en línea recta.</summary>
    [Serializable]
    public class ClaveBucle
    {
        public string tramo;
        public Rango volumen = new Rango(), tono = new Rango();
    }

    /// <summary>Un sonido continuo que cruza tramos (el motor, la rodadura, el fondo de la niebla).</summary>
    [Serializable]
    public class BucleViaje : FiltroViaje
    {
        public string id;
        public string clip;
        public bool opcional;
        /// <summary>Empieza al principio del tramo «desde» (más «desfase» segundos) y acaba al final del tramo «hasta».</summary>
        public string desde, hasta;
        public float desfase;
        /// <summary>Fundidos de entrada y de salida, en segundos.</summary>
        public float entra, sale;
        /// <summary>Valores al empezar.</summary>
        public Rango volumen = new Rango(), tono = new Rango();
        /// <summary>Paneo al empezar y al acabar (−1 izquierda, 1 derecha): un motor que se cruza.</summary>
        public Rango paneo = new Rango(), paneoFin = new Rango();
        public List<ClaveBucle> claves = new List<ClaveBucle>();
        public float volumenPorNiebla, tonoPorDia;
        public bool voz;
    }

    [Serializable]
    public class TramoViaje
    {
        public string id;
        public Rango segundos = new Rango();
        public float segundosPorNiebla;
        /// <summary>true = el tramo que se estira o se encoge para que el viaje dure lo justo; al acabarlo se espera a que
        /// la escena esté cargada (la carretera se alarga, no se corta).</summary>
        public bool espera;
        /// <summary>true = aquí caben los eventos del negro (cartas furgo_*), a media duración.</summary>
        public bool eventos;
        public List<SonidoViaje> sonidos = new List<SonidoViaje>();
    }

    /// <summary>Lo que suena cuando ocurre un evento en el negro (furgo_bulto: un golpe sordo).</summary>
    [Serializable]
    public class SenalViaje
    {
        public string id;
        public List<SonidoViaje> sonidos = new List<SonidoViaje>();
    }

    /// <summary>Raíz de Resources/Cabana/viaje.json.</summary>
    [Serializable]
    public class DatosViaje
    {
        public int version = 1;
        public float duracionMin = 6f, duracionMax = 10f;
        /// <summary>Lo que tarda en irse a negro al subir y en volver la imagen al bajar.</summary>
        public float fundidoEntrada = 0.4f, fundidoSalida = 1.2f;
        /// <summary>Volumen general del viaje.</summary>
        public float volumen = 1f;
        /// <summary>Segundos mínimos antes de poder saltar; además la escena tiene que estar cargada. 0 = no se puede saltar nunca.</summary>
        public float saltarDesde;
        /// <summary>Si la escena no carga en este tiempo, se avisa en la consola y se sigue esperando.</summary>
        public float avisoCargaLenta = 30f;
        public List<TramoViaje> tramos = new List<TramoViaje>();
        public List<BucleViaje> bucles = new List<BucleViaje>();
        public List<SenalViaje> senales = new List<SenalViaje>();

        public SenalViaje Senal(string id)
        {
            foreach (var s in Lista.De(senales)) if (s != null && s.id == id) return s;
            return null;
        }

        public TramoViaje Tramo(string id)
        {
            foreach (var t in Lista.De(tramos)) if (t != null && t.id == id) return t;
            return null;
        }

        /// <summary>Todas las rutas de clip que nombran los datos, con si son opcionales (para comprobar que existen).</summary>
        public List<KeyValuePair<string, bool>> Clips()
        {
            var l = new List<KeyValuePair<string, bool>>();
            foreach (var t in Lista.De(tramos))
                foreach (var s in Lista.De(t != null ? t.sonidos : null))
                    foreach (string c in Lista.De(s != null ? s.clips : null)) l.Add(new KeyValuePair<string, bool>(c, s.opcional));
            foreach (var b in Lista.De(bucles)) if (b != null) l.Add(new KeyValuePair<string, bool>(b.clip, b.opcional));
            foreach (var n in Lista.De(senales))
                foreach (var s in Lista.De(n != null ? n.sonidos : null))
                    foreach (string c in Lista.De(s != null ? s.clips : null)) l.Add(new KeyValuePair<string, bool>(c, s.opcional));
            return l;
        }

        public List<string> Validar()
        {
            var err = new List<string>();
            if (duracionMin <= 0f || duracionMax < duracionMin) err.Add("viaje: duracionMin y duracionMax mal puestos");
            int esperas = 0;
            var ids = new HashSet<string>();
            foreach (var t in Lista.De(tramos))
            {
                if (t == null || Texto.Vacio(t.id)) { err.Add("viaje: tramo sin id"); continue; }
                if (!ids.Add(t.id)) err.Add("viaje: tramo repetido " + t.id);
                if (t.espera) esperas++;
                foreach (var s in Lista.De(t.sonidos)) ValidaSonido(s, "viaje: tramo " + t.id + ": ", err);
            }
            if (esperas != 1) err.Add("viaje: tiene que haber exactamente un tramo con «espera» (hay " + esperas + ")");
            foreach (var b in Lista.De(bucles))
            {
                if (b == null || Texto.Vacio(b.id)) { err.Add("viaje: bucle sin id"); continue; }
                string p = "viaje: bucle " + b.id + ": ";
                if (Texto.Vacio(b.clip)) err.Add(p + "sin clip");
                if (!ids.Contains(Texto.De(b.desde)) || !ids.Contains(Texto.De(b.hasta))) err.Add(p + "«desde» o «hasta» no son tramos");
                foreach (var k in Lista.De(b.claves)) if (k == null || !ids.Contains(Texto.De(k.tramo))) err.Add(p + "clave de un tramo que no existe");
                ValidaFiltro(b, p, err);
            }
            foreach (var n in Lista.De(senales))
            {
                if (n == null || Texto.Vacio(n.id)) { err.Add("viaje: señal sin id"); continue; }
                foreach (var s in Lista.De(n.sonidos)) ValidaSonido(s, "viaje: señal " + n.id + ": ", err);
            }
            return err;
        }

        static void ValidaSonido(SonidoViaje s, string p, List<string> err)
        {
            if (s == null) { err.Add(p + "sonido vacío"); return; }
            if (Lista.Vacia(s.clips)) err.Add(p + "sonido «" + s.id + "» sin clips");
            ValidaFiltro(s, p + "«" + s.id + "»: ", err);
        }

        static void ValidaFiltro(FiltroViaje f, string p, List<string> err)
        {
            if (!Texto.Vacio(f.sentido) && f.sentido != "ida" && f.sentido != "vuelta") err.Add(p + "sentido desconocido «" + f.sentido + "»");
            foreach (string c in Lista.De(f.condiciones))
                if (!PuenteGramatica.MotorEntiendeCondicion(c) && !PuenteGramatica.PuenteEntiendeCondicion(c)) err.Add(p + "condición que no entiende nadie: " + c);
        }
    }

    // ------------------------------------------------------------------ El plan compuesto

    public class PuntoEnvolvente
    {
        public float t, volumen, tono;
    }

    /// <summary>Un sonido ya colocado en el tiempo del viaje.</summary>
    public class SonidoPlan
    {
        public string id, clip, tramo;
        public bool bucle, voz, opcional;
        /// <summary>Segundos desde el principio del viaje. «fin» solo cuenta en los bucles.</summary>
        public float inicio, fin;
        public float entra, sale;
        public float volumen = 1f, tono = 1f, paneo, paneoFin;
        /// <summary>Bucles: volumen y tono a lo largo del viaje (primer punto = al empezar).</summary>
        public List<PuntoEnvolvente> puntos;

        /// <summary>Volumen y tono de un bucle en el instante t (sin los fundidos de entrada y salida).</summary>
        public void En(float t, out float vol, out float ton, out float pan)
        {
            float u = fin > inicio ? Math.Max(0f, Math.Min(1f, (t - inicio) / (fin - inicio))) : 0f;
            pan = paneo + (paneoFin - paneo) * u;
            vol = volumen; ton = tono;
            if (puntos == null || puntos.Count == 0) return;
            var a = puntos[0];
            if (t <= a.t) { vol = a.volumen; ton = a.tono; return; }
            for (int i = 1; i < puntos.Count; i++)
            {
                var b = puntos[i];
                if (t <= b.t)
                {
                    float k = b.t > a.t ? (t - a.t) / (b.t - a.t) : 1f;
                    vol = a.volumen + (b.volumen - a.volumen) * k;
                    ton = a.tono + (b.tono - a.tono) * k;
                    return;
                }
                a = b;
            }
            vol = a.volumen; ton = a.tono;
        }
    }

    public class TramoPlan
    {
        public string id;
        public float inicio, fin;
        public bool espera, eventos;
    }

    /// <summary>El viaje ya compuesto: qué suena y cuándo.</summary>
    public class PlanViaje
    {
        public readonly List<SonidoPlan> sonidos = new List<SonidoPlan>();
        public readonly List<TramoPlan> tramos = new List<TramoPlan>();
        public float duracion;
        /// <summary>Instante en que acaba el tramo elástico: si la escena no ha cargado, el reloj del viaje se para ahí.</summary>
        public float tEspera;
        /// <summary>Instante en que caben los eventos del negro (−1 = ninguno).</summary>
        public float tEventos = -1f;

        /// <summary>Resumen del plan para medir cuántos viajes distintos salen.</summary>
        public string Firma()
        {
            var sb = new StringBuilder();
            foreach (var t in tramos) sb.Append(t.id).Append('=').Append((t.fin - t.inicio).ToString("0.0", CultureInfo.InvariantCulture)).Append(' ');
            foreach (var s in sonidos) sb.Append(s.id).Append('@').Append(s.inicio.ToString("0.0", CultureInfo.InvariantCulture)).Append(' ');
            return sb.ToString();
        }
    }

    public static class GuionViaje
    {
        const float SueloElastico = 0.8f;

        /// <summary>
        /// Compone el viaje. cumple = cómo se miran las condiciones contra el estado (null = todas valen). Con la misma
        /// semilla, el mismo día, la misma niebla y el mismo sentido sale siempre el mismo viaje.
        /// </summary>
        public static PlanViaje Componer(DatosViaje d, Func<string, bool> cumple, int semilla, int dia, int niebla, string sentido)
        {
            var plan = new PlanViaje();
            if (d == null) return plan;
            var azar = new AzarCabana(semilla, dia, "viaje:" + sentido + ":" + niebla);

            // 1. Sonidos sueltos de cada tramo, con tiempos relativos, y lo que dura cada tramo.
            var relativos = new List<List<SonidoPlan>>();
            var duraciones = new List<float>();
            int elastico = -1;
            var tramos = Lista.De(d.tramos);
            for (int i = 0; i < tramos.Count; i++)
            {
                var t = tramos[i];
                var l = new List<SonidoPlan>();
                float pide = 0f;
                foreach (var s in Lista.De(t.sonidos))
                {
                    if (s == null || Lista.Vacia(s.clips)) continue;
                    if (!Vale(s, cumple, azar, dia, niebla, sentido)) continue;
                    Soltar(s, azar, dia, niebla, t.id, l, ref pide);
                }
                float dur = Math.Max(t.segundos.Valor(azar) + t.segundosPorNiebla * niebla, pide);
                relativos.Add(l);
                duraciones.Add(dur);
                if (t.espera && elastico < 0) elastico = i;
            }

            // 2. Que dure lo justo: se estira o se encoge el tramo elástico (la carretera).
            float total = 0f;
            foreach (float x in duraciones) total += x;
            if (elastico >= 0)
            {
                float resto = total - duraciones[elastico];
                float e = duraciones[elastico];
                if (resto + e > d.duracionMax) e = Math.Max(SueloElastico, d.duracionMax - resto);
                if (resto + e < d.duracionMin) e = d.duracionMin - resto;
                duraciones[elastico] = e;
            }

            // 3. Tiempos absolutos.
            float reloj = 0f;
            for (int i = 0; i < tramos.Count; i++)
            {
                var tp = new TramoPlan { id = tramos[i].id, inicio = reloj, fin = reloj + duraciones[i], espera = i == elastico, eventos = tramos[i].eventos };
                plan.tramos.Add(tp);
                foreach (var s in relativos[i])
                {
                    if (s.inicio > duraciones[i] - 0.05f) continue;       // no cabe en el tramo ya encogido
                    s.inicio += reloj;
                    plan.sonidos.Add(s);
                }
                if (tp.espera) plan.tEspera = tp.fin;
                if (tp.eventos && plan.tEventos < 0f) plan.tEventos = tp.inicio + (tp.fin - tp.inicio) * 0.5f;
                reloj = tp.fin;
            }
            plan.duracion = reloj;
            if (elastico < 0) plan.tEspera = reloj;

            // 4. Bucles que cruzan tramos.
            foreach (var b in Lista.De(d.bucles))
            {
                if (b == null || Texto.Vacio(b.clip)) continue;
                if (!Vale(b, cumple, azar, dia, niebla, sentido)) continue;
                var desde = Buscar(plan, b.desde);
                var hasta = Buscar(plan, b.hasta);
                if (desde == null || hasta == null) continue;
                float masVol = b.volumenPorNiebla * niebla, masTono = b.tonoPorDia * (dia - 1);
                var s = new SonidoPlan
                {
                    id = b.id, clip = b.clip, tramo = b.desde, bucle = true, voz = b.voz, opcional = b.opcional,
                    inicio = desde.inicio + Math.Max(0f, b.desfase), fin = hasta.fin, entra = b.entra, sale = b.sale,
                    puntos = new List<PuntoEnvolvente>(),
                };
                s.volumen = Limita01(b.volumen.ValorO(azar, 1f) + masVol);
                s.tono = Math.Max(0.1f, b.tono.ValorO(azar, 1f) + masTono);
                s.paneo = b.paneo.Valor(azar);
                s.paneoFin = b.paneoFin.Vacio ? s.paneo : b.paneoFin.Valor(azar);
                if (s.fin <= s.inicio) continue;
                s.puntos.Add(new PuntoEnvolvente { t = s.inicio, volumen = s.volumen, tono = s.tono });
                foreach (var k in Lista.De(b.claves))
                {
                    var tk = k != null ? Buscar(plan, k.tramo) : null;
                    float v = k != null ? k.volumen.ValorO(azar, s.volumen) : 0f, tn = k != null ? k.tono.ValorO(azar, s.tono) : 0f;
                    if (tk == null || tk.fin <= s.inicio || tk.fin > s.fin + 0.001f) continue;
                    bool volDado = !k.volumen.Vacio, tonoDado = !k.tono.Vacio;
                    var ultimo = s.puntos[s.puntos.Count - 1];
                    s.puntos.Add(new PuntoEnvolvente
                    {
                        t = tk.fin,
                        volumen = volDado ? Limita01(v + masVol) : ultimo.volumen,
                        tono = tonoDado ? Math.Max(0.1f, tn + masTono) : ultimo.tono,
                    });
                }
                s.puntos.Sort((x, y) => x.t.CompareTo(y.t));
                plan.sonidos.Add(s);
            }
            plan.sonidos.Sort((x, y) => x.inicio.CompareTo(y.inicio));
            return plan;
        }

        /// <summary>Los sonidos de una señal (lo que suena al ocurrir un evento del negro), con tiempos desde ese instante.</summary>
        public static List<SonidoPlan> Senal(DatosViaje d, string id, Func<string, bool> cumple, int semilla, int dia, int niebla, string sentido)
        {
            var l = new List<SonidoPlan>();
            var n = d != null ? d.Senal(id) : null;
            if (n == null) return l;
            var azar = new AzarCabana(semilla, dia, "senal:" + id + ":" + sentido);
            float pide = 0f;
            foreach (var s in Lista.De(n.sonidos))
            {
                if (s == null || Lista.Vacia(s.clips)) continue;
                if (!Vale(s, cumple, azar, dia, niebla, sentido)) continue;
                Soltar(s, azar, dia, niebla, id, l, ref pide);
            }
            l.Sort((x, y) => x.inicio.CompareTo(y.inicio));
            return l;
        }

        static bool Vale(FiltroViaje f, Func<string, bool> cumple, AzarCabana azar, int dia, int niebla, string sentido)
        {
            // La tirada se gasta siempre: que un sonido valga o no, no cambia la suerte de los siguientes.
            double suerte = azar.Decimal01();
            if (!Lista.Vacia(f.dias) && !f.dias.Contains(dia)) return false;
            if (!Texto.Vacio(f.sentido) && f.sentido != sentido) return false;
            if (cumple != null)
                foreach (string c in Lista.De(f.condiciones)) if (!cumple(c)) return false;
            if (f.probabilidad > 0f || f.porNiebla > 0f) return suerte < f.probabilidad + f.porNiebla * niebla;
            return true;
        }

        static void Soltar(SonidoViaje s, AzarCabana azar, int dia, int niebla, string tramo, List<SonidoPlan> l, ref float pide)
        {
            int veces = Math.Max(1, (int)Math.Round(s.veces.Valor(azar)));
            float t = Math.Max(0f, s.inicio.Valor(azar));
            float dura = s.dura > 0f ? s.dura : 0.4f;
            for (int k = 0; k < veces; k++)
            {
                if (k > 0) t += Math.Max(0.05f, s.cada.Valor(azar));
                l.Add(new SonidoPlan
                {
                    id = s.id, tramo = tramo, voz = s.voz, opcional = s.opcional,
                    clip = s.clips[azar.Entero(0, s.clips.Count)],
                    inicio = t,
                    volumen = Limita01(s.volumen.ValorO(azar, 1f) + s.volumenPorNiebla * niebla),
                    tono = Math.Max(0.1f, s.tono.ValorO(azar, 1f) + s.tonoPorDia * (dia - 1)),
                    paneo = s.paneo.Valor(azar),
                });
                pide = Math.Max(pide, t + dura);
            }
        }

        static TramoPlan Buscar(PlanViaje p, string id)
        {
            foreach (var t in p.tramos) if (t.id == id) return t;
            return null;
        }

        static float Limita01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
    }
}
