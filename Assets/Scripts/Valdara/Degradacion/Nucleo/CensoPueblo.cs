using System;
using System.Collections.Generic;
using TheFog.Partida;

namespace TheFog.Valdara.Degradacion
{
    /// <summary>
    /// Hilo degradación: todo el azar del pueblo. Siempre System.Random con semilla (nunca UnityEngine.Random) y siempre
    /// derivado de la semilla de la partida más una clave de texto, para que el resultado no dependa del orden en que se
    /// pregunte ni de cuántas tiradas se hayan hecho antes. No se usa string.GetHashCode: cambia de una ejecución a otra.
    /// </summary>
    public static class Azar
    {
        /// <summary>Huella estable de un texto (FNV-1a de 32 bits).</summary>
        public static int Huella(string s)
        {
            unchecked
            {
                uint h = 2166136261;
                if (s != null)
                    for (int i = 0; i < s.Length; i++) { h ^= s[i]; h *= 16777619; }
                return (int)h;
            }
        }

        public static int Mezcla(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)a * 0x9E3779B1u;
                h ^= (uint)b + 0x85EBCA6Bu + (h << 6) + (h >> 2);
                h ^= (uint)c + 0xC2B2AE35u + (h << 6) + (h >> 2);
                h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; h ^= h >> 15;
                return (int)(h & 0x7FFFFFFF);
            }
        }

        /// <summary>Generador para un día y un asunto («paso», «piezas»…).</summary>
        public static Random De(int semilla, int dia, string asunto)
        {
            return new Random(Mezcla(semilla, dia, Huella(asunto)));
        }

        /// <summary>Número en [0, 1) fijo para toda la partida para una clave (una casa, una farola…).</summary>
        public static double Fijo(int semilla, string clave, string asunto)
        {
            return new Random(Mezcla(semilla, Huella(clave), Huella(asunto))).NextDouble();
        }

        /// <summary>Valor de un rasgo de semilla, por peso.</summary>
        public static string PorPeso(RasgoDatos r, int semilla)
        {
            double total = 0;
            foreach (var v in r.valores) if (v != null && v.peso > 0f) total += v.peso;
            if (total <= 0) return r.valores[0].valor;
            double t = Fijo(semilla, r.id, "rasgo") * total, suma = 0;
            string ultimo = r.valores[0].valor;
            foreach (var v in r.valores)
            {
                if (v == null || v.peso <= 0f) continue;
                suma += v.peso;
                ultimo = v.valor;
                if (t < suma) return v.valor;
            }
            return ultimo;
        }
    }

    /// <summary>Una casa habitada del pueblo, con su puerta llamable.</summary>
    [Serializable]
    public class CasaCenso
    {
        /// <summary>El id de su PuertaLlamable: «vecino», «dispensario», «calle_norte_este.casa_3»…</summary>
        public string id;
        /// <summary>Fila de PuebloBuilder («Calle norte, oeste») y número de casa dentro de ella.</summary>
        public string fila;
        public int numero;
        /// <summary>La puerta, en XZ del mundo.</summary>
        public float x, z;
        /// <summary>Hacia la calle, unitario.</summary>
        public float fx, fz;

        // Derivados del trazado (los calcula CensoPueblo.Crear).
        /// <summary>norte, sur, este, oeste o plaza.</summary>
        public string calle;
        /// <summary>Metros desde la boca de su calle (0 en la plaza).</summary>
        public float distancia;
        /// <summary>0–1: lo lejos que está en su calle.</summary>
        public float lejos;
        public float haciaMina;
    }

    /// <summary>
    /// Las casas habitadas de esta escena. En Unity sale de las PuertaLlamable; en la prueba de fuera, de un pueblo de
    /// mentira con las mismas filas. El generador no supone cuántas casas hay ni cómo se llaman.
    /// </summary>
    public class CensoPueblo
    {
        public readonly List<CasaCenso> casas = new List<CasaCenso>();
        readonly Dictionary<string, CasaCenso> porId = new Dictionary<string, CasaCenso>();

        public static CensoPueblo Crear(TrazadoDatos t, IEnumerable<CasaCenso> crudas)
        {
            var c = new CensoPueblo();
            if (crudas != null)
                foreach (var k in crudas)
                {
                    if (k == null || Texto.Vacio(k.id) || c.porId.ContainsKey(k.id)) continue;
                    float m = (float)Math.Sqrt(k.fx * k.fx + k.fz * k.fz);
                    if (m > 0.0001f) { k.fx /= m; k.fz /= m; } else { k.fx = 0f; k.fz = 1f; }
                    Situar(t, k);
                    c.porId[k.id] = k;
                    c.casas.Add(k);
                }
            // Orden fijo: el que salgan de la escena no debe cambiar el azar.
            c.casas.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            return c;
        }

        static void Situar(TrazadoDatos t, CasaCenso k)
        {
            k.calle = "plaza"; k.distancia = 0f; k.lejos = 0f; k.haciaMina = 0f;
            if (t == null) return;
            if (Math.Abs(k.x - t.plazaX) <= t.plazaMedioX + 1.5f && Math.Abs(k.z - t.plazaZ) <= t.plazaMedioZ + 1.5f) return;
            float mejor = float.MaxValue;
            foreach (var c in Lista.De(t.calles))
            {
                if (c == null) continue;
                float dx = c.x1 - c.x0, dz = c.z1 - c.z0, largo2 = dx * dx + dz * dz;
                if (largo2 < 0.01f) continue;
                float u = ((k.x - c.x0) * dx + (k.z - c.z0) * dz) / largo2;
                float uc = u < 0f ? 0f : (u > 1f ? 1f : u);
                float px = c.x0 + dx * uc - k.x, pz = c.z0 + dz * uc - k.z;
                float d = (float)Math.Sqrt(px * px + pz * pz);
                if (d >= mejor) continue;
                mejor = d;
                float largo = (float)Math.Sqrt(largo2);
                k.calle = c.id; k.distancia = uc * largo; k.lejos = uc; k.haciaMina = c.haciaMina;
            }
        }

        public CasaCenso Casa(string id)
        {
            CasaCenso c;
            return id != null && porId.TryGetValue(id, out c) ? c : null;
        }

        /// <summary>La casa de un lugar de los datos (por puerta, o por fila y orden), o null si no es una casa o no existe aquí.</summary>
        public CasaCenso Resolver(LugarDatos l)
        {
            if (l == null) return null;
            if (!Texto.Vacio(l.puerta)) { var c = Casa(l.puerta); if (c != null) return c; }
            if (Texto.Vacio(l.fila)) return null;
            var fila = new List<CasaCenso>();
            foreach (var c in casas) if (c.fila == l.fila) fila.Add(c);
            if (fila.Count == 0) return null;
            fila.Sort((a, b) => a.numero != b.numero ? a.numero.CompareTo(b.numero) : string.CompareOrdinal(a.id, b.id));
            if (l.orden == "ultima") return fila[fila.Count - 1];
            if (l.orden == "media") return fila[fila.Count / 2];
            return fila[0];
        }

        public static float Distancia(CasaCenso a, CasaCenso b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }
    }
}
