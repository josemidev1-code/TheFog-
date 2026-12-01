using System;
using System.Collections.Generic;

namespace TheFog.Partida
{
    /// <summary>
    /// El azar de la partida: System.Random con semilla guardada (nunca UnityEngine.Random, que comparte estado con el
    /// resto del juego y no se puede reproducir). Como System.Random no deja guardar su estado interno, se guarda la
    /// semilla y el número de tiradas hechas; al cargar se crea otra vez con la misma semilla y se repiten las tiradas.
    /// Todas las tiradas pasan por NextDouble para que repetirlas sea exacto.
    /// </summary>
    public class AzarPartida
    {
        public int Semilla { get; private set; }
        public int Tiradas { get; private set; }
        Random rnd;

        public AzarPartida(int semilla, int tiradasPrevias = 0)
        {
            Semilla = semilla;
            rnd = new Random(semilla);
            Tiradas = 0;
            for (int i = 0; i < tiradasPrevias; i++) Decimal01();
        }

        /// <summary>Semilla nueva a partir del reloj (para una partida nueva sin semilla fijada).</summary>
        public static int SemillaNueva()
        {
            return (int)(DateTime.Now.Ticks & 0x7FFFFFFF);
        }

        /// <summary>Número en [0, 1).</summary>
        public double Decimal01()
        {
            Tiradas++;
            return rnd.NextDouble();
        }

        /// <summary>true con probabilidad p.</summary>
        public bool Probabilidad(double p)
        {
            double r = Decimal01();
            return r < p;
        }

        /// <summary>Entero en [min, max).</summary>
        public int Entero(int min, int max)
        {
            if (max <= min) { Decimal01(); return min; }
            int n = min + (int)(Decimal01() * (max - min));
            return n >= max ? max - 1 : n;
        }

        /// <summary>Índice elegido por peso. -1 si todos los pesos son 0. Gasta una tirada siempre.</summary>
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
