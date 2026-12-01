using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheFog.Vistas;

// Hilo vistas: prueba de la ventana. Genera las vistas de muchas partidas (unas diez miradas por partida, repartidas
// por días y horas, con banderas que se van encendiendo) y comprueba que no se repite la misma vista dos días.
static partial class Program
{
    static readonly string[] HorasVentana = { "manana", "dia", "tarde", "noche", "madrugada" };
    static readonly string[] BanderasVentana =
        { "dejo_las_huellas", "anoche_manta_infectado", "anoche_manta_sano", "perro_suelto", "lampara_porche", "tejas_movidas",
          "no_freno", "vio_aranazos", "luz_porche", "trato_gobierno", "trato_vertice" };

    static void Ventana(string dir, int partidas)
    {
        Console.WriteLine("== La ventana (ventana.json)");
        var d = Leer<DatosVentana>(Path.Combine(dir, "ventana.json"));
        foreach (string e in d.Validar()) Error(e);
        var r = new Random(1114);
        var firmas = new HashSet<string>();
        int miradas = 0, repetidas = 0, figuras = 0, idas = 0, sinLinea = 0, cambiosSegunda = 0, segundas = 0;
        var imagenes = new HashSet<string>();
        for (int p = 0; p < partidas; p++)
        {
            int semilla = r.Next();
            var activas = new HashSet<string>();
            int niebla = r.Next(0, 3);
            var vistasPorDia = new Dictionary<int, HashSet<string>>();
            int dias = r.Next(3, 6);
            for (int dia = 1; dia <= dias; dia++)
            {
                niebla = Math.Max(0, Math.Min(5, niebla + r.Next(-1, 2)));
                foreach (string b in BanderasVentana) if (r.NextDouble() < 0.12) activas.Add(b);
                bool suelto = r.NextDouble() < 0.4 + 0.1 * dia;
                vistasPorDia[dia] = new HashSet<string>();
                int veces = r.Next(1, 4);                 // una partida mira unas diez veces en total
                var horas = HorasVentana.OrderBy(_ => r.Next()).Take(veces).ToList();
                foreach (string hora in horas)
                {
                    var ctx = new ContextoVista { semilla = semilla, dia = dia, hora = hora, niebla = niebla, animo = r.Next(-3, 2) };
                    if (r.NextDouble() < 0.75) ctx.claves.Add("corriente");
                    if (suelto) ctx.claves.Add("infectado_suelto");
                    var act = new HashSet<string>(activas);
                    ctx.cumple = c => Cumple(ctx, act, c);
                    var v = CompositorVentana.Componer(d, ctx, 1, null, null);
                    miradas++;
                    string f = v.Firma();
                    firmas.Add(f);
                    imagenes.Add(v.fondo); foreach (string c in v.capas) imagenes.Add(c);
                    if (v.figura) figuras++;
                    if (string.IsNullOrEmpty(v.linea)) sinLinea++;
                    foreach (var kv in vistasPorDia) if (kv.Key != dia && kv.Value.Contains(f)) { repetidas++; if (repetidas <= 5) Error("partida " + semilla + ": la misma vista el día " + kv.Key + " y el " + dia + ": " + f); }
                    vistasPorDia[dia].Add(f);
                    // Mirar dos veces seguidas: solo puede cambiar «Alguien».
                    if (r.NextDouble() < 0.35)
                    {
                        segundas++;
                        var v2 = CompositorVentana.Componer(d, ctx, 2, v.figura, v.linea);
                        if (v2.figuraIda) idas++;
                        if (v2.figura != v.figura) cambiosSegunda++;
                        var sinAlguien1 = v.capas.Where(x => !x.StartsWith("ventana_figura")).ToList();
                        var sinAlguien2 = v2.capas.Where(x => !x.StartsWith("ventana_figura")).ToList();
                        if (!sinAlguien1.SequenceEqual(sinAlguien2) || v.fondo != v2.fondo) Error("la segunda mirada ha cambiado algo más que «Alguien»");
                        if (v2.figuraIda && v2.linea != "Ahí estaba. Ahora no.") Error("la figura se ha ido y Daniel no lo dice: " + v2.linea);
                        if (v2.linea == v.linea && v2.figura == v.figura && v.linea != null) { /* puede pasar si solo hay una línea */ }
                        firmas.Add(v2.Firma());
                    }
                }
            }
        }
        // Las combinaciones posibles, contadas como el guion: horas × niebla × tiempo × porche × cristal × claro × alguien.
        Console.WriteLine("  " + partidas + " partidas, " + miradas + " miradas (" + (miradas / (double)partidas).ToString("0.0") + " por partida), "
                          + firmas.Count + " vistas distintas; con figura: " + figuras + "; segundas miradas: " + segundas
                          + " (cambia «Alguien» en " + cambiosSegunda + ", «ya no está» " + idas + ")");
        Console.WriteLine("  Repetidas entre días de una misma partida: " + repetidas + "; miradas sin línea de Daniel: " + sinLinea);
        Console.WriteLine("  Imágenes que pide: " + imagenes.Count + " (" + string.Join(", ", imagenes.OrderBy(x => x).Take(12)) + "…)");
        if (sinLinea > 0) Error(sinLinea + " miradas sin línea");
        if (figuras == 0) Error("nunca sale la figura");
        if (idas == 0) Error("nunca «ya no está»");

        // Prueba dura: a la misma hora, con el mismo estado, cinco días seguidos dan cinco vistas distintas (para cada hora).
        for (int s = 0; s < 2000; s++)
        {
            int semilla = r.Next();
            foreach (string hora in HorasVentana)
            {
                var vistas = new HashSet<string>();
                for (int dia = 1; dia <= 5; dia++)
                {
                    var ctx = new ContextoVista { semilla = semilla, dia = dia, hora = hora, niebla = 2 };
                    var vacio = new HashSet<string>();
                    ctx.cumple = c => Cumple(ctx, vacio, c);
                    if (!vistas.Add(CompositorVentana.Componer(d, ctx, 1, null, null).Firma())) { Error("semilla " + semilla + ", " + hora + ": se repite la vista el día " + dia + " con el mismo estado"); s = 2000; break; }
                }
            }
        }
    }
}
