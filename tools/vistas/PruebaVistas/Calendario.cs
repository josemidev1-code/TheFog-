using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheFog.Vistas;

// Hilo vistas: prueba del calendario. Escribe el calendario de muchas partidas, día a día, y comprueba que todo cae dentro
// de la imagen, que se tachan los días pasados, que los números se rellenan y que lo de mañana no aparece antes de tiempo.
static partial class Program
{
    static void Calendario(string dir, int partidas)
    {
        Console.WriteLine("== El calendario (calendario.json)");
        var d = Leer<DatosCalendario>(Path.Combine(dir, "calendario.json"));
        foreach (string e in d.Validar()) Error(e);
        var r = new Random(1987);
        var banderas = new[] { "fred_dentro", "fred_manta", "fred_rechazado", "fred_dentro_d1", "pilar_acogido", "abuelo_aplazado",
                               "dio_gasolina_elena", "nego_gasolina_elena", "vio_expediente", "entro_casa_abuelo", "muerte_por_su_mano" };
        int escritos = 0, maxTrazos = 0;
        var textos = new HashSet<string>();
        for (int p = 0; p < partidas; p++)
        {
            int semilla = r.Next();
            var activas = new HashSet<string>();
            foreach (string b in banderas) if (r.NextDouble() < 0.3) activas.Add(b);
            foreach (string hora in new[] { "manana", "tarde" })
                for (int dia = 1; dia <= 3; dia++)
                {
                    var ctx = new ContextoVista { semilla = semilla, dia = dia, hora = hora };
                    ctx.numeros["gasolina"] = r.Next(0, 6);
                    ctx.cumple = c => Cumple(ctx, activas, c);
                    var l = CalendarioDaniel.Escribir(d, ctx);
                    escritos++;
                    maxTrazos = Math.Max(maxTrazos, l.Count);
                    int hoy = 11 + dia;
                    int tachados = l.Count(t => t.tachar);
                    if (tachados != hoy - 1) Error("día " + hoy + ": " + tachados + " días tachados");
                    foreach (var t in l)
                    {
                        if (t.x < 0 || t.y < 0 || t.x + t.ancho > 1.001f || t.y + t.alto > 1.001f) Error("fuera de la imagen: día " + t.dia + " «" + t.texto + "»");
                        if (t.texto != null && t.texto.Contains("{")) Error("sin rellenar: " + t.texto);
                        if (!t.tachar && t.dia > hoy && t.dia != 16) Error("escrito antes de tiempo: día " + t.dia + " «" + t.texto + "» (hoy " + hoy + ")");
                        if (!t.tachar && t.dia == hoy && hora == "manana") Error("hoy por la mañana ya hay algo escrito: «" + t.texto + "»");
                        if (!string.IsNullOrEmpty(t.texto)) textos.Add(t.texto.StartsWith("Gasolina") ? "Gasolina: N" : t.texto);
                    }
                    if (!l.Any(t => t.texto == "Llego.")) Error("falta «Llego.»");
                    if (l.Count(t => t.dia == 11 && t.texto != null && t.texto.StartsWith("Fred")) > 1) Error("dos anotaciones de Fred el 11");
                }
        }
        Console.WriteLine("  " + escritos + " calendarios escritos; hasta " + maxTrazos + " trazos; textos: " + string.Join(" · ", textos.OrderBy(x => x)));
    }
}
