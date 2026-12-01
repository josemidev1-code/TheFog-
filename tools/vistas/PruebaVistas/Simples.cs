using System;
using System.Collections.Generic;
using System.IO;
using TheFog.Vistas;

// Hilo vistas: prueba del espejo y del bidón: siempre hay fondo y línea, y el bidón sigue el nivel real de gasolina.
static partial class Program
{
    static void Simples(string dir)
    {
        Console.WriteLine("== El espejo y el bidón (espejo.json, bidon.json)");
        foreach (string nombre in new[] { "espejo", "bidon" })
        {
            var d = Leer<DatosVistaSimple>(Path.Combine(dir, nombre + ".json"));
            foreach (string e in d.Validar(nombre)) Error(e);
            var fondos = new SortedSet<string>();
            for (int animo = -5; animo <= 2; animo++)
                for (int gasolina = 0; gasolina <= 5; gasolina++)
                    foreach (bool tapado in new[] { false, true })
                    {
                        var ctx = new ContextoVista { dia = 2, hora = "manana", animo = animo };
                        var act = new HashSet<string>();
                        if (tapado) act.Add("espejo_tapado");
                        ctx.cumple = c =>
                        {
                            if (c.StartsWith("recurso:gasolina")) return ContextoVista.Comparar(gasolina, c.Substring(16));
                            if (c.StartsWith("medida:exposicion")) return ContextoVista.Comparar(animo + 6, c.Substring(17));
                            return Cumple(ctx, act, c);
                        };
                        var v = CompositorSimple.Componer(d, ctx, nombre, null);
                        if (string.IsNullOrEmpty(v.fondo)) Error(nombre + ": sin fondo");
                        if (string.IsNullOrEmpty(v.linea)) Error(nombre + ": sin línea");
                        fondos.Add(v.fondo);
                        if (nombre == "bidon" && gasolina == 0 && v.fondo != "bidon_vacio") Error("bidón sin gasolina y no se ve vacío");
                    }
            Console.WriteLine("  " + nombre + ": " + string.Join(", ", fondos));
        }
    }
}
