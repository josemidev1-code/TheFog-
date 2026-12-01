using System.Collections.Generic;

namespace TheFog.Cabana
{
    /// <summary>
    /// Hilo cabaña: el azar propio del día (qué suena en la furgoneta, qué variante de un evento toca), sacado de la
    /// semilla de la partida, el día y una etiqueta. No gasta tiradas de AzarPartida: el guardado del motor repite sus
    /// tiradas al cargar y una tirada de más cambiaría las cartas. Con la misma semilla, el mismo día y la misma etiqueta
    /// sale siempre lo mismo, en Unity y fuera (no usa System.Random, cuyo algoritmo depende de la plataforma).
    /// Núcleo puro, sin UnityEngine.
    /// </summary>
    public class AzarCabana
    {
        uint s;

        public AzarCabana(int semilla, int dia, string etiqueta)
        {
            s = Mezcla(semilla, dia, etiqueta);
            if (s == 0) s = 0x9E3779B9u;
            for (int i = 0; i < 4; i++) Siguiente();
        }

        /// <summary>Huella de 32 bits (FNV-1a con remate) de la semilla, el día y la etiqueta.</summary>
        public static uint Mezcla(int semilla, int dia, string etiqueta)
        {
            unchecked
            {
                uint h = 2166136261u;
                for (int i = 0; i < 4; i++) { h ^= (uint)((semilla >> (8 * i)) & 0xFF); h *= 16777619u; }
                for (int i = 0; i < 4; i++) { h ^= (uint)((dia >> (8 * i)) & 0xFF); h *= 16777619u; }
                if (etiqueta != null)
                    for (int i = 0; i < etiqueta.Length; i++)
                    {
                        h ^= (uint)(etiqueta[i] & 0xFF); h *= 16777619u;
                        h ^= (uint)(etiqueta[i] >> 8); h *= 16777619u;
                    }
                h ^= h >> 16; h *= 0x85EBCA6Bu; h ^= h >> 13; h *= 0xC2B2AE35u; h ^= h >> 16;
                return h;
            }
        }

        uint Siguiente()
        {
            unchecked
            {
                s ^= s << 13; s ^= s >> 17; s ^= s << 5;
                return s;
            }
        }

        /// <summary>Número en [0, 1).</summary>
        public double Decimal01() { return (Siguiente() >> 8) / 16777216.0; }

        public bool Probabilidad(double p) { return Decimal01() < p; }

        /// <summary>Número en [a, b]. Si b no es mayor que a, devuelve a (y gasta la tirada igual).</summary>
        public float Entre(float a, float b)
        {
            double r = Decimal01();
            return b > a ? (float)(a + (b - a) * r) : a;
        }

        /// <summary>Entero en [min, max).</summary>
        public int Entero(int min, int max)
        {
            double r = Decimal01();
            if (max <= min) return min;
            int n = min + (int)(r * (max - min));
            return n >= max ? max - 1 : n;
        }

        /// <summary>Índice elegido por peso; -1 si todos pesan 0. Gasta una tirada siempre.</summary>
        public int PorPeso(IList<float> pesos)
        {
            double total = 0;
            for (int i = 0; i < pesos.Count; i++) if (pesos[i] > 0) total += pesos[i];
            double r = Decimal01() * total;
            if (total <= 0) return -1;
            double acumulado = 0;
            int ultimo = -1;
            for (int i = 0; i < pesos.Count; i++)
            {
                if (pesos[i] <= 0) continue;
                acumulado += pesos[i];
                ultimo = i;
                if (r < acumulado) return i;
            }
            return ultimo;
        }
    }
}
