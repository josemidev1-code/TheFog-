using System;
using System.Collections.Generic;

namespace TheFog.Infectados
{
    /// <summary>Un infectado que puede salir al cruce (lo decide el motor: quién está infectado y en qué etapa).</summary>
    public struct CandidatoCruce
    {
        /// <summary>Id del vecino ("" = sin nombre: uno de los del monte).</summary>
        public string id;
        /// <summary>Etapa 1–4 (VecinoEstado.Etapa del motor).</summary>
        public int etapa;

        public CandidatoCruce(string id, int etapa) { this.id = id; this.etapa = etapa; }
        public bool SinNombre { get { return string.IsNullOrEmpty(id); } }
    }

    /// <summary>Lo que sale de una tirada de cruce.</summary>
    public class PlanCruce
    {
        public string ocasion;
        public int dia, niebla;
        /// <summary>Probabilidad que se tiró (0 si no podía haber cruce).</summary>
        public float probabilidad;
        /// <summary>Por qué no hay cruce, si no lo hay («de día al aire libre», «tope», «nadie puede cazar»…).</summary>
        public string motivo = "";
        public readonly List<CazadorPlaneado> cazadores = new List<CazadorPlaneado>();
        public bool HayCruce { get { return cazadores.Count > 0; } }

        public override string ToString()
        {
            if (!HayCruce) return ocasion + " d" + dia + " n" + niebla + ": nada (" + motivo + ", p=" + probabilidad.ToString("0.00") + ")";
            var s = ocasion + " d" + dia + " n" + niebla + ": ";
            for (int i = 0; i < cazadores.Count; i++) s += (i > 0 ? ", " : "") + cazadores[i];
            return s + " (p=" + probabilidad.ToString("0.00") + ")";
        }
    }

    /// <summary>Un cazador decidido: quién es, cuándo aparece y con qué semilla se mueve.</summary>
    public struct CazadorPlaneado
    {
        public string id;
        public int etapa;
        /// <summary>Segundos de silencio antes de que aparezca.</summary>
        public float retraso;
        /// <summary>0–1: dónde, entre la distancia mínima y la máxima de aparición.</summary>
        public float distancia01;
        /// <summary>-1…1: a qué lado de la espalda de Daniel (fuera de su vista).</summary>
        public float lado;
        /// <summary>Semilla de su máquina (la duración de cada mirada).</summary>
        public int semilla;

        public override string ToString()
        {
            return (string.IsNullOrEmpty(id) ? "(sin nombre)" : id) + " e" + etapa + " +" + retraso.ToString("0.0") + "s";
        }
    }

    /// <summary>
    /// Los cruces con cazadores (CANON_Y_MOTOR, «Encuentros con cazadores»): hay un número máximo de infectados sueltos a
    /// la vez (pocos, nunca decenas); la probabilidad de cruzarse con uno sube con los días y con la niebla; nunca hay
    /// cazadores de día al aire libre. Quién está infectado lo decide el motor: aquí solo se elige entre sus candidatos.
    /// Determinista: el mismo estado (semilla de partida, día, ocasión, vez) da siempre el mismo resultado, sin gastar
    /// tiradas del azar del motor (así cargar una partida no cambia nada y el simulador sigue dando lo mismo).
    /// </summary>
    public static class CruceInfectados
    {
        /// <summary>Probabilidad de cruce en una ocasión: base + día + niebla + ajuste de la ocasión, entre 0 y el techo.</summary>
        public static float Probabilidad(ReglasInfectados r, int dia, int niebla, string ocasion)
        {
            if (r == null) r = new ReglasInfectados();
            float p = r.probBase + r.probPorDia * Math.Max(0, dia - 1) + r.probPorNiebla * Math.Max(0, niebla) + r.ProbabilidadOcasion(ocasion);
            return Math.Max(0f, Math.Min(r.probMax, p));
        }

        /// <summary>
        /// Decide si hay cruce y quién sale.
        /// semillaPartida: la del motor. vez: cuántas veces se ha tirado ya esta ocasión hoy (para que dos salidas la misma
        /// noche no den lo mismo). sueltos: cazadores que ya hay en la escena (cuentan para el tope).
        /// </summary>
        public static PlanCruce Decidir(ReglasInfectados r, int semillaPartida, int dia, int niebla, string ocasion, int vez,
                                        Situacion situacion, IList<CandidatoCruce> candidatos, int sueltos)
        {
            if (r == null) r = new ReglasInfectados();
            var plan = new PlanCruce { ocasion = ocasion ?? "", dia = dia, niebla = niebla };

            if (!situacion.deNoche && !situacion.interior) { plan.motivo = "de día al aire libre"; return plan; }
            if (situacion.luzCalida) { plan.motivo = "hay luz cálida"; return plan; }
            int hueco = r.topeSueltos - Math.Max(0, sueltos);
            if (hueco <= 0) { plan.motivo = "tope de sueltos"; return plan; }

            // Los que pueden cazar aquí y ahora (por etapa). Sin repetir id; los «sin nombre» se añaden aparte.
            var validos = new List<CandidatoCruce>();
            var vistos = new HashSet<string>();
            if (candidatos != null)
                foreach (var c in candidatos)
                {
                    if (c.SinNombre || !vistos.Add(c.id)) continue;
                    if (EtapasCaza.PuedeCazar(c.etapa, situacion, r)) validos.Add(c);
                }
            validos.Sort((a, b) => string.CompareOrdinal(a.id, b.id));   // que el orden de entrada no cambie el resultado
            if (validos.Count == 0 && r.permitirSinNombre && EtapasCaza.PuedeCazar(r.etapaSinNombre, situacion, r))
                validos.Add(new CandidatoCruce("", r.etapaSinNombre));
            if (validos.Count == 0) { plan.motivo = "nadie puede cazar aquí"; return plan; }

            plan.probabilidad = Probabilidad(r, dia, niebla, ocasion);
            var azar = new Random(Mezcla(semillaPartida, dia, ocasion, vez));
            if (azar.NextDouble() >= plan.probabilidad) { plan.motivo = "no ha tocado"; return plan; }

            int cuantos = 1;
            int maximo = Math.Min(Math.Min(r.maxPorCruce, hueco), validos.Count + (r.permitirSinNombre ? 1 : 0));
            while (cuantos < maximo && niebla >= r.nieblaVarios && azar.NextDouble() < r.probOtroMas) cuantos++;

            // Pesan más los de etapa alta (los del monte salen más de noche que los que todavía duermen en su casa).
            var pesos = new List<double>();
            foreach (var c in validos) pesos.Add(c.etapa);
            float retrasoAcum = 0f;
            for (int k = 0; k < cuantos; k++)
            {
                CandidatoCruce elegido;
                if (validos.Count > 0)
                {
                    int i = PorPeso(azar, pesos);
                    elegido = validos[i];
                    validos.RemoveAt(i);
                    pesos.RemoveAt(i);
                }
                else if (r.permitirSinNombre && EtapasCaza.PuedeCazar(r.etapaSinNombre, situacion, r)) elegido = new CandidatoCruce("", r.etapaSinNombre);
                else break;

                retrasoAcum += (float)(azar.NextDouble() * r.retrasoMaxAparicion * (k == 0 ? 1.0 : 0.5));
                plan.cazadores.Add(new CazadorPlaneado
                {
                    id = elegido.id ?? "",
                    etapa = elegido.etapa,
                    retraso = retrasoAcum,
                    distancia01 = (float)azar.NextDouble(),
                    lado = (float)(azar.NextDouble() * 2.0 - 1.0),
                    semilla = azar.Next(),
                });
            }
            if (!plan.HayCruce) plan.motivo = "nadie puede cazar aquí";
            return plan;
        }

        static int PorPeso(Random azar, List<double> pesos)
        {
            double total = 0;
            foreach (double p in pesos) total += Math.Max(0, p);
            double t = azar.NextDouble() * total;
            for (int i = 0; i < pesos.Count; i++)
            {
                t -= Math.Max(0, pesos[i]);
                if (t < 0) return i;
            }
            return pesos.Count - 1;
        }

        /// <summary>Semilla estable a partir de la de la partida, el día, la ocasión y la vez (FNV-1a: string.GetHashCode
        /// cambia entre ejecuciones en .NET y no sirve para reproducir).</summary>
        public static int Mezcla(int semilla, int dia, string ocasion, int vez)
        {
            unchecked
            {
                uint h = 2166136261u;
                h = (h ^ (uint)semilla) * 16777619u;
                h = (h ^ (uint)dia) * 16777619u;
                h = (h ^ (uint)vez) * 16777619u;
                foreach (char ch in ocasion ?? "") h = (h ^ ch) * 16777619u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
                return (int)(h & 0x7FFFFFFF);
            }
        }
    }
}
