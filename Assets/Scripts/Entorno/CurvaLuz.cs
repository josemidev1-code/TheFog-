using System;

namespace TheFog.Entorno
{
    /// <summary>
    /// Coordinador, 3/12/2026 (Josemi: «haz que la iluminación sea dinámica»): cómo cambia la luz de un día de noviembre en
    /// el monte según el reloj. Cálculo puro (sin UnityEngine); lo usa BosqueJuego.LuzDinamica, que lo aplica en relación con
    /// la luz con que empezó la franja: cada franja arranca con su aspecto de siempre y, a partir de ahí, la luz sigue al
    /// reloj (la tarde se apaga hacia el anochecer, la madrugada clarea, el sol cruza el cielo).
    /// </summary>
    public static class CurvaLuz
    {
        const float Noche = 0.30f;

        static float Suave(float a, float b, float x)
        {
            float t = Math.Max(0f, Math.Min(1f, (x - a) / (b - a)));
            return t * t * (3f - 2f * t);
        }

        static float Horas(int minutos) { return (((minutos % 1440) + 1440) % 1440) / 60f; }

        /// <summary>Cuánta luz de día hay (0,30 de noche, 1 de día, algo más a mediodía).</summary>
        public static float Nivel(int minutos)
        {
            float h = Horas(minutos);
            float amanece = Suave(5.5f, 8.25f, h);           // en noviembre amanece hacia las ocho
            float anochece = 1f - Suave(16.75f, 19.25f, h);  // y a las seis y media ya es de noche
            float dia = Math.Min(amanece, anochece);
            float mediodia = 0.1f * (float)Math.Exp(-((h - 13.5f) * (h - 13.5f)) / 4f);
            return Noche + (1f - Noche) * dia + mediodia * dia;
        }

        /// <summary>Tono de la luz (multiplicadores r, g, b): azulado al alba y de noche, ámbar sucio al atardecer.</summary>
        public static void Tinte(int minutos, out float r, out float g, out float b)
        {
            float h = Horas(minutos);
            // Noche: azul frío. Alba: gris azulado. Día: neutro. Atardecer: ámbar apagado.
            float alba = Suave(5.5f, 7f, h) * (1f - Suave(8f, 9.5f, h));
            float tarde = Suave(15.75f, 17.25f, h) * (1f - Suave(18.5f, 19.75f, h));
            float dia = Suave(7.5f, 9f, h) * (1f - Suave(17.5f, 19f, h));
            float noche = Math.Max(0f, 1f - alba - tarde - dia);
            r = noche * 0.86f + alba * 0.93f + dia * 1f + tarde * 1.10f;
            g = noche * 0.92f + alba * 0.96f + dia * 1f + tarde * 0.98f;
            b = noche * 1.10f + alba * 1.06f + dia * 1f + tarde * 0.84f;
        }

        /// <summary>
        /// Posición del sol (grados): elevación y rumbo, y cuánto pesa el sol frente a la luz de noche (0 de noche, 1 de día).
        /// Noviembre a 42° de latitud: sale hacia el ESE, sube unos 27° a mediodía y se pone hacia el OSO.
        /// </summary>
        public static void Sol(int minutos, out float elevacion, out float rumbo, out float peso)
        {
            float h = Horas(minutos);
            float t = Math.Max(0f, Math.Min(1f, (h - 8f) / (18f - 8f)));
            elevacion = 6f + 21f * (float)Math.Sin(Math.PI * t);
            rumbo = 120f + 120f * t;
            peso = Suave(7.75f, 9f, h) * (1f - Suave(16.5f, 18f, h));
        }
    }
}
