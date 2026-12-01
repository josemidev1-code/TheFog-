using UnityEngine;

namespace TheFog.Muerte
{
    /// <summary>
    /// Sonidos de la pantalla de muerte, sintetizados (no hacen falta archivos): el zumbido del generador que se apaga
    /// bajando de tono, dos golpes en una puerta de madera y el golpe seco de cada letra. Se generan una vez.
    /// </summary>
    public static class SonidoMuerte
    {
        const int Rate = 44100;
        static AudioClip corte, golpes, letra;

        static float Ruido(int i)
        {
            uint x = (uint)i * 747796405u + 2891336453u;
            x = ((x >> (int)((x >> 28) + 4)) ^ x) * 277803737u; x = (x >> 22) ^ x;
            return (x / (float)uint.MaxValue) * 2f - 1f;
        }

        static AudioClip Crear(string nombre, float segundos, System.Func<float, int, float> f)
        {
            int n = Mathf.CeilToInt(segundos * Rate);
            var datos = new float[n];
            for (int i = 0; i < n; i++) datos[i] = Mathf.Clamp(f(i / (float)Rate, i), -1f, 1f);
            var clip = AudioClip.Create(nombre, n, 1, Rate, false);
            clip.SetData(datos, 0);
            return clip;
        }

        /// <summary>El generador que se para: 50 Hz y armónicos cayendo de tono hasta nada en 1,6 s.</summary>
        public static AudioClip Corte
        {
            get
            {
                if (corte != null) return corte;
                float fase = 0f;
                return corte = Crear("muerte_corte", 1.6f, (t, i) =>
                {
                    float k = Mathf.Clamp01(t / 1.6f);
                    float hz = 50f * (1f - k * k);
                    fase += 2f * Mathf.PI * hz / Rate;
                    float v = 0.30f * Mathf.Sin(fase) + 0.12f * Mathf.Sin(fase * 2f) + 0.05f * Mathf.Sin(fase * 3f) + 0.015f * Ruido(i);
                    return v * (1f - k) * Mathf.Min(1f, t * 40f);
                });
            }
        }

        /// <summary>Dos golpes de nudillo en una puerta de madera, separados medio segundo.</summary>
        public static AudioClip Golpes
        {
            get
            {
                if (golpes != null) return golpes;
                float lp = 0f;
                float[] ins = { 0.05f, 0.58f };
                return golpes = Crear("muerte_golpes", 1.4f, (t, i) =>
                {
                    float v = 0f;
                    foreach (var t0 in ins)
                    {
                        float d = t - t0;
                        if (d < 0f || d > 0.35f) continue;
                        float env = Mathf.Exp(-d * 28f);
                        v += env * (0.55f * Mathf.Sin(2f * Mathf.PI * 95f * d) + 0.25f * Mathf.Sin(2f * Mathf.PI * 180f * d) + 0.35f * Ruido(i) * Mathf.Exp(-d * 90f));
                    }
                    lp += (v - lp) * 0.35f;
                    return lp * 0.9f;
                });
            }
        }

        /// <summary>Golpecito seco de cada letra (tecla de máquina de escribir muy apagada).</summary>
        public static AudioClip Letra
        {
            get
            {
                if (letra != null) return letra;
                float lp = 0f;
                return letra = Crear("muerte_letra", 0.035f, (t, i) =>
                {
                    float v = Ruido(i * 7 + 3) * Mathf.Exp(-t * 180f) + 0.4f * Mathf.Sin(2f * Mathf.PI * 1400f * t) * Mathf.Exp(-t * 250f);
                    lp += (v - lp) * 0.45f;
                    return lp * 0.35f;
                });
            }
        }

        public static AudioClip Por(string nombre)
        {
            switch (nombre)
            {
                case "golpes": return Golpes;
                case "silencio": return null;
                default: return Corte;
            }
        }
    }
}
