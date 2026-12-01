using System;
using TheFog.Menu;

/// <summary>
/// Hilo menú 2: la vida del escritorio del menú (VidaEscritorio) durante horas simuladas, con varias semillas: la lámpara
/// falla cada 25–70 s (1 a 3 chasquidos, fallo de 0,2 a 1,4 s con la media luz), la niebla dura 6–12 s y sale cada
/// 40–90 s, nunca a la vez y con la separación pedida.
/// </summary>
static class PruebaVida
{
    public static void Ejecutar(Action<bool, string> comprueba)
    {
        var d = new DatosVida();
        int fallos = 0, nieblas = 0;
        for (int semilla = 1; semilla <= 20; semilla++)
        {
            var v = new VidaEscritorio(d, semilla);
            float dt = 1f / 60f;
            bool fAntes = false, nAntes = false;
            float iniF = 0f, iniN = 0f, finF = -999f, finN = -999f, ultimoF = 0f;
            int chasq = 0;
            bool primeraF = true;
            for (float t = 0f; t < 3600f; t += dt)
            {
                int c = v.Actualizar(t);
                chasq += c;
                if (v.FalloActivo && v.NieblaActiva) { comprueba(false, "lámpara y niebla a la vez (semilla " + semilla + ", " + t + " s)"); return; }
                float luz = v.Lampara(t);
                if (luz < 0f || luz > 1f) comprueba(false, "luz fuera de 0..1");
                if (v.FalloActivo && !fAntes)
                {
                    iniF = t; chasq = c;
                    comprueba(t - finN >= d.separacion - dt, "separación niebla → lámpara");
                    float hueco = t - ultimoF;
                    comprueba(primeraF ? t >= d.lamparaCadaMin - dt : hueco >= d.lamparaCadaMin - dt, "la lámpara no falla antes de " + d.lamparaCadaMin + " s (" + hueco + ")");
                    primeraF = false;
                    fallos++;
                }
                if (!v.FalloActivo && fAntes)
                {
                    float dur = t - iniF;
                    comprueba(dur >= d.falloDuracionMin - 0.05f && dur <= d.falloDuracionMax + d.mediaLuzDuracionMax + 0.05f, "duración del fallo " + dur);
                    comprueba(chasq >= d.parpadeosMin && chasq <= d.parpadeosMax, "chasquidos por fallo " + chasq);
                    finF = t; ultimoF = t;
                }
                if (v.NieblaActiva && !nAntes)
                {
                    iniN = t; nieblas++;
                    comprueba(t - finF >= d.separacion - dt, "separación lámpara → niebla");
                    comprueba(v.DuracionNiebla >= d.nieblaDuracionMin && v.DuracionNiebla <= d.nieblaDuracionMax, "duración de la niebla");
                }
                if (!v.NieblaActiva && nAntes) finN = t;
                float desh;
                float env = v.Envolvente(t, out desh);
                if (env < 0f || env > 1f || desh < 0f || desh > 1f) comprueba(false, "envolvente fuera de 0..1");
                fAntes = v.FalloActivo; nAntes = v.NieblaActiva;
            }
        }
        // Una hora: con 25–70 s entre fallos salen entre ~45 y ~140 por semilla (menos, porque la niebla los retrasa).
        comprueba(fallos > 20 * 35 && fallos < 20 * 150, "número de fallos de la lámpara en 20 h: " + fallos);
        comprueba(nieblas > 20 * 20 && nieblas < 20 * 90, "número de hilos de niebla en 20 h: " + nieblas);
        Console.WriteLine("Vida del escritorio: " + fallos + " fallos de la lámpara y " + nieblas + " hilos de niebla en 20 h simuladas.");
    }
}
