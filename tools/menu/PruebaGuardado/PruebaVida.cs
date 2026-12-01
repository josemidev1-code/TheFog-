using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using TheFog.Menu;

/// <summary>
/// Hilo menú 2: la vida del escritorio del menú (VidaEscritorio) durante horas simuladas, con varias semillas: la lámpara
/// falla cada 25–70 s (1 a 3 chasquidos, fallo de 0,2 a 1,4 s con la media luz), la niebla dura 6–12 s y sale cada
/// 40–90 s, nunca a la vez y con la separación pedida.
/// </summary>
static class PruebaVida
{
    public static void Ejecutar(string raiz, Action<bool, string> comprueba)
    {
        // Los datos de verdad: el bloque «escritorio» de menu.json.
        var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(raiz, "Assets/Resources/Menu/menu.json")));
        var esc = JsonSerializer.Deserialize<DatosEscritorio>(doc.RootElement.GetProperty("escritorio").GetRawText(), new JsonSerializerOptions { IncludeFields = true });
        comprueba(esc != null && esc.vida != null && esc.ambiente != null && esc.ambiente.sonidos.Count >= 6, "menu.json: bloque escritorio legible");
        Ambiente(esc, comprueba);
        var d = esc.vida;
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

    /// <summary>El ambiente del menú: uno a la vez, nunca el mismo seguido, cada uno con su espera, y ratos de silencio.</summary>
    static void Ambiente(DatosEscritorio esc, Action<bool, string> comprueba)
    {
        var a = esc.ambiente;
        int eventos = 0; float sonando = 0f, silencioMax = 0f, total = 0f;
        var cuenta = new Dictionary<string, int>();
        for (int semilla = 1; semilla <= 10; semilla++)
        {
            var vida = new VidaEscritorio(esc.vida, semilla);
            var amb = new AmbienteEscritorio(a, semilla * 31, 0f);
            float dt = 0.05f, finAnterior = 0f;
            string idAnterior = "";
            var ultima = new Dictionary<string, float>();
            bool nieblaAntes = false;
            for (float t = 0f; t < 6 * 3600f; t += dt)
            {
                vida.Actualizar(t);
                SonidoAmbiente e = null; float dur = 0f;
                if (vida.NieblaActiva && !nieblaAntes && vida.Niebla == VidaEscritorio.TipoNiebla.Cigarro)
                {
                    var c = amb.Buscar("cigarro");
                    float largo = Math.Min(vida.DuracionNiebla * 0.6f, c.duracionMax);
                    if (amb.Pedir("cigarro", t, largo)) { e = c; dur = largo; }
                }
                nieblaAntes = vida.NieblaActiva;
                if (e == null) e = amb.Actualizar(t, vida.NieblaActiva, s => 3f, out dur);
                if (e == null) continue;
                comprueba(t >= finAnterior - 0.001f, "dos sonidos del ambiente a la vez (" + idAnterior + " y " + e.id + ")");
                comprueba(e.id != idAnterior, "el mismo sonido del ambiente dos veces seguidas: " + e.id);
                float u;
                if (ultima.TryGetValue(e.id, out u)) comprueba(t - u >= e.cadaMin - 0.001f, e.id + " se repite antes de " + e.cadaMin + " s");
                if (e.id != "cigarro") comprueba(!vida.NieblaActiva, "un sonido del ambiente empieza con el hilo de niebla pasando: " + e.id);
                silencioMax = Math.Max(silencioMax, t - finAnterior);
                ultima[e.id] = t; idAnterior = e.id; finAnterior = t + dur;
                sonando += dur; eventos++;
                cuenta[e.id] = (cuenta.ContainsKey(e.id) ? cuenta[e.id] : 0) + 1;
            }
            total += 6 * 3600f;
        }
        foreach (var s in a.sonidos) comprueba(cuenta.ContainsKey(s.id), "el ambiente nunca usa «" + s.id + "»");
        comprueba(sonando / total < 0.45f, "el ambiente suena demasiado: " + (sonando / total * 100f).ToString("0") + " % del tiempo");
        comprueba(silencioMax >= a.descansoMin, "no hay ratos casi en silencio (" + silencioMax + " s)");
        var partes = new List<string>();
        foreach (var kv in cuenta) partes.Add(kv.Key + " " + kv.Value);
        Console.WriteLine("Ambiente del menú: " + eventos + " sonidos en 60 h, sonando el " + (sonando / total * 100f).ToString("0") + " % del tiempo; silencio más largo " + silencioMax.ToString("0") + " s (" + string.Join(", ", partes) + ").");
    }
}
