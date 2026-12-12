using System;
using System.Collections.Generic;

namespace TheFog.Fauna
{
    /// <summary>Azar estable (igual en Unity y en .NET: string.GetHashCode no lo es).</summary>
    public static class AzarFauna
    {
        public static uint Fnv(string s)
        {
            uint h = 2166136261;
            if (s != null) foreach (char ch in s) { h ^= ch; h *= 16777619; }
            return h;
        }

        /// <summary>Un número en [0, 1) que solo depende de los datos.</summary>
        public static double Uno(int semilla, int dia, string hora, string id)
        {
            uint h = Fnv(hora + "|" + id);
            unchecked
            {
                h ^= (uint)semilla * 0x9E3779B1u;
                h = (h ^ (h >> 15)) * 0x85EBCA77u;
                h ^= (uint)dia * 0xC2B2AE3Du;
                h = (h ^ (h >> 13)) * 0x27D4EB2Fu;
                h ^= h >> 16;
            }
            return (h & 0xFFFFFF) / (double)0x1000000;
        }
    }

    /// <summary>Lo que la ventana necesita saber para poner animales en el claro.</summary>
    public class ContextoVentanaFauna
    {
        public int dia, niebla, semilla;
        public string hora = "manana";
        /// <summary>La bombilla del porche encendida (y con corriente).</summary>
        public bool luzPorche;
        /// <summary>Cuántas veces se ha mirado por la ventana en esta fase (1 = al abrir).</summary>
        public int mirada = 1;
        /// <summary>Esta foto lleva la figura («Alguien») o acaba de irse: no hay animales.</summary>
        public bool figura;
    }

    /// <summary>Lo que sale en la foto de la ventana: los animales, si el claro está levantado y la línea de Daniel.</summary>
    public class FaunaEnVentana
    {
        public readonly List<AnimalVentana> animales = new List<AnimalVentana>();
        /// <summary>Cuántos de cada uno (mismo orden que animales).</summary>
        public readonly List<int> cuantos = new List<int>();
        public bool claroLevantado;
        /// <summary>Noche sin luz y con niebla: ningún animal. Eso es lo raro.</summary>
        public bool ninguno;
        public string linea;
        public int prioridad;
        public string Firma()
        {
            var l = new List<string>();
            for (int i = 0; i < animales.Count; i++) l.Add(animales[i].id + (cuantos[i] > 1 ? "×" + cuantos[i] : ""));
            if (claroLevantado) l.Add("claro levantado");
            if (ninguno) l.Add("ningún animal");
            return (l.Count == 0 ? "nada" : string.Join(", ", l.ToArray())) + (string.IsNullOrEmpty(linea) ? "" : " · «" + linea + "»");
        }
    }

    /// <summary>
    /// Hilo fauna (FAUNA.md, apartado 3): los animales en el claro, vistos por la ventana. Los elige la hora y la semilla
    /// (mirar dos veces en la misma fase da lo mismo, salvo lo que solo está «al abrir»). Eventos sueltos: el corzo junto a la
    /// furgoneta por la mañana (con su línea), los jabalíes de la tarde y el claro levantado a la mañana siguiente, los ojos
    /// del zorro bajo la luz del porche, el búho en el poste. De noche, sin luz y con niebla: ningún animal. C# puro.
    /// </summary>
    public static class ComposicionFaunaVentana
    {
        /// <summary>¿Sale este animal en esta fase de este día? (sin mirar la mirada ni la figura).</summary>
        public static bool Sale(AnimalVentana a, int semilla, int dia, string hora, bool luzPorche)
        {
            if (a == null || dia < a.diaMin || !a.horas.Contains(hora)) return false;
            if (a.conLuzPorche && !luzPorche) return false;
            if (a.sinLuzPorche && luzPorche) return false;
            return AzarFauna.Uno(semilla, dia, hora, a.id) < a.prob;
        }

        public static FaunaEnVentana Elegir(ConfigVentana cfg, ContextoVentanaFauna c)
        {
            var f = new FaunaEnVentana();
            if (cfg == null || !cfg.activa || c == null) return f;
            bool deNoche = c.hora == "noche" || c.hora == "madrugada";
            if (deNoche && !c.luzPorche && c.niebla >= cfg.nieblaSinAnimales) { f.ninguno = true; return f; }
            // Por la mañana, si la tarde de ayer hubo jabalíes, el claro está levantado (eso no se va con la figura).
            if (c.hora == "manana" && c.dia >= 2)
            {
                var jab = cfg.animales.Find(a => a != null && a.id == cfg.idJabalies);
                if (jab != null && Sale(jab, c.semilla, c.dia - 1, "tarde", false)
                    && AzarFauna.Uno(c.semilla, c.dia, "manana", "claro_levantado") < cfg.claroLevantadoProb)
                {
                    f.claroLevantado = true;
                    if (!string.IsNullOrEmpty(cfg.lineaClaroLevantado)) { f.linea = cfg.lineaClaroLevantado; f.prioridad = cfg.prioridadClaroLevantado; }
                }
            }
            if (c.figura) return f;                    // con la figura en el claro no hay ningún animal
            foreach (var a in cfg.animales)
            {
                if (!Sale(a, c.semilla, c.dia, c.hora, c.luzPorche)) continue;
                if (a.soloPrimeraMirada && c.mirada > 1) continue;                 // ya se ha ido
                // Dos en el mismo sitio no: el primero de la lista manda.
                bool ocupado = false;
                foreach (var b in f.animales) if (b.sitio == a.sitio) ocupado = true;
                if (ocupado) continue;
                f.animales.Add(a);
                int cmin = Math.Max(1, (int)Math.Round(a.cuantos.min)), cmax = Math.Max(cmin, (int)Math.Round(a.cuantos.max));
                f.cuantos.Add(cmin + (int)(AzarFauna.Uno(c.semilla, c.dia, c.hora, a.id + ":n") * (cmax - cmin + 1)));
                if (!string.IsNullOrEmpty(a.linea) && a.prioridad > f.prioridad && (!a.soloPrimeraMirada || c.mirada == 1))
                {
                    f.linea = a.linea; f.prioridad = a.prioridad;
                }
                if (f.animales.Count >= 2) break;
            }
            return f;
        }
    }
}
