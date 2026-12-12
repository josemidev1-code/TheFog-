using System;
using System.Collections.Generic;

namespace TheFog.Menu
{
    /// <summary>
    /// Hilo menú 2: cuándo pasa algo en el escritorio del menú (sin Unity: se prueba en tools/menu/PruebaGuardado).
    /// Petición de Josemi: vida, pero poca. La lámpara falla cada 25–70 s (uno a tres parpadeos en 0,2–0,8 s, a veces se
    /// queda a media luz un instante); un hilo de niebla cada 40–90 s, de 6–12 s. Nunca las dos cosas a la vez, y con unos
    /// segundos de separación entre una y otra. Todo en DatosVida (menu.json).
    /// </summary>
    public class VidaEscritorio
    {
        public enum TipoNiebla { Escritorio, Cigarro }

        struct Tramo { public float desde, hasta, nivel; }

        readonly DatosVida d;
        readonly Random azar;
        float proxLampara, proxNiebla;
        float finFallo = -999f, finNiebla = -999f;
        float inicioFallo;
        readonly List<Tramo> tramos = new List<Tramo>();
        int chasquidosDados;

        public bool FalloActivo { get; private set; }
        public bool NieblaActiva { get; private set; }
        public float InicioNiebla { get; private set; }
        public float DuracionNiebla { get; private set; }
        public TipoNiebla Niebla { get; private set; }
        /// <summary>Números al azar del hilo de niebla actual (sitio, sentido, largo), de 0 a 1.</summary>
        public float NieblaA { get; private set; }
        public float NieblaB { get; private set; }
        public float NieblaC { get; private set; }

        public VidaEscritorio(DatosVida datos, int semilla)
        {
            d = datos ?? new DatosVida();
            azar = new Random(semilla);
            proxLampara = Entre(d.lamparaCadaMin, d.lamparaCadaMax);
            proxNiebla = Entre(d.nieblaCadaMin, d.nieblaCadaMax);
        }

        float Entre(float a, float b) { if (b < a) { var x = a; a = b; b = x; } return a + (float)azar.NextDouble() * (b - a); }

        /// <summary>Avanza hasta el segundo t (desde que se abrió el menú). Devuelve cuántos chasquidos de la lámpara tocan ahora.</summary>
        public int Actualizar(float t)
        {
            int chasquidos = 0;
            if (FalloActivo)
            {
                while (chasquidosDados < tramos.Count && t >= tramos[chasquidosDados].desde)
                {
                    // Solo chasquea al apagarse (los tramos bajos), no la media luz.
                    if (tramos[chasquidosDados].nivel < 0.4f) chasquidos++;
                    chasquidosDados++;
                }
                if (t >= finFallo) { FalloActivo = false; proxLampara = t + Entre(d.lamparaCadaMin, d.lamparaCadaMax); }
            }
            if (NieblaActiva && t >= finNiebla) { NieblaActiva = false; proxNiebla = t + Entre(d.nieblaCadaMin, d.nieblaCadaMax); }

            if (!FalloActivo && !NieblaActiva)
            {
                // Si las dos tocan a la vez, primero la que tocaba antes; la otra espera su separación.
                bool lampara = t >= proxLampara && t >= finNiebla + d.separacion;
                bool niebla = t >= proxNiebla && t >= finFallo + d.separacion;
                if (lampara && (!niebla || proxLampara <= proxNiebla)) { EmpezarFallo(t); chasquidos += Actualizar(t); }
                else if (niebla) EmpezarNiebla(t);
            }
            return chasquidos;
        }

        void EmpezarFallo(float t)
        {
            FalloActivo = true;
            inicioFallo = t;
            tramos.Clear();
            chasquidosDados = 0;
            float dur = Entre(d.falloDuracionMin, d.falloDuracionMax);
            int n = Math.Max(1, d.parpadeosMin + azar.Next(Math.Max(1, d.parpadeosMax - d.parpadeosMin + 1)));
            float hueco = dur / n;
            for (int i = 0; i < n; i++)
            {
                float desde = t + i * hueco + hueco * Entre(0f, 0.25f);
                float largo = hueco * Entre(0.35f, 0.6f);
                tramos.Add(new Tramo { desde = desde, hasta = desde + largo, nivel = Entre(0.02f, 0.25f) });
            }
            float fin = t + dur;
            if (azar.NextDouble() < d.probMediaLuz)
            {
                float largo = Entre(d.mediaLuzDuracionMin, d.mediaLuzDuracionMax);
                tramos.Add(new Tramo { desde = fin, hasta = fin + largo, nivel = d.mediaLuz });
                fin += largo;
            }
            finFallo = fin;
        }

        void EmpezarNiebla(float t)
        {
            NieblaActiva = true;
            InicioNiebla = t;
            DuracionNiebla = Entre(d.nieblaDuracionMin, d.nieblaDuracionMax);
            finNiebla = t + DuracionNiebla;
            Niebla = azar.NextDouble() < 0.5 ? TipoNiebla.Escritorio : TipoNiebla.Cigarro;
            NieblaA = (float)azar.NextDouble(); NieblaB = (float)azar.NextDouble(); NieblaC = (float)azar.NextDouble();
        }

        /// <summary>Luz de la lámpara en el segundo t: 1 encendida, 0 apagada.</summary>
        public float Lampara(float t)
        {
            if (!FalloActivo) return 1f;
            for (int i = 0; i < tramos.Count; i++) if (t >= tramos[i].desde && t < tramos[i].hasta) return tramos[i].nivel;
            return 1f;
        }

        /// <summary>
        /// Cuánto se ve el hilo de niebla en el segundo t (0 a 1): entra despacio, se queda y se deshace.
        /// deshecho: de 0 a 1 mientras se va (para que se abra al irse).
        /// </summary>
        public float Envolvente(float t, out float deshecho)
        {
            deshecho = 0f;
            if (!NieblaActiva || DuracionNiebla <= 0f) return 0f;
            float p = (t - InicioNiebla) / DuracionNiebla;
            if (p < 0f || p > 1f) return 0f;
            if (p < 0.3f) return Suave(p / 0.3f);
            if (p < 0.6f) return 1f;
            deshecho = (p - 0.6f) / 0.4f;
            return 1f - Suave(deshecho);
        }

        static float Suave(float x) { x = Math.Max(0f, Math.Min(1f, x)); return x * x * (3f - 2f * x); }
    }
}
