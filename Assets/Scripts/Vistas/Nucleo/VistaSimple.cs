using System;
using System.Collections.Generic;

namespace TheFog.Vistas
{
    // Hilo vistas: las vistas pequeñas del apartado 2.4 (el espejo del baño, el bidón del generador): un fondo elegido
    // por el estado entre varios, capas opcionales y una línea de Daniel. Datos en Resources/Vistas/espejo.json y
    // bidon.json. Núcleo puro, sin UnityEngine.

    [Serializable]
    public class DatosVistaSimple
    {
        public int version = 1;
        public string nota;
        public string titulo, rotulo, pie;
        /// <summary>Fondos en orden: vale el primero que cumpla sus condiciones (el último, sin condiciones, de respaldo).</summary>
        public List<CapaVista> fondos = new List<CapaVista>();
        public List<CapaVista> capas = new List<CapaVista>();
        public List<LineaVista> lineas = new List<LineaVista>();
        /// <summary>Punto sin malla en la casa (vacío = no se pone: falta el sitio o el modelo).</summary>
        public List<float> local = new List<float>();
        public List<float> caja = new List<float>();
        public string bucle;
        public float volumen = 0.25f;

        public List<string> Validar(string nombre)
        {
            var e = new List<string>();
            bool respaldo = false;
            foreach (var f in ListaVista.De(fondos)) if (f != null && ListaVista.Vacia(f.condiciones)) respaldo = true;
            if (!respaldo) e.Add(nombre + ": ningún fondo sin condiciones (de respaldo)");
            bool linea = false;
            foreach (var l in ListaVista.De(lineas)) if (l != null && ListaVista.Vacia(l.condiciones)) linea = true;
            if (!linea) e.Add(nombre + ": ninguna línea sin condiciones");
            return e;
        }
    }

    public static class CompositorSimple
    {
        public static ComposicionVista Componer(DatosVistaSimple d, ContextoVista ctx, string etiqueta, string lineaAntes)
        {
            var r = new ComposicionVista();
            if (d == null || ctx == null) return r;
            foreach (var f in ListaVista.De(d.fondos))
                if (f != null && !string.IsNullOrEmpty(f.imagen) && ctx.CumpleTodas(f.condiciones)) { r.fondo = ctx.Rellenar(f.imagen); break; }
            var grupos = new HashSet<string>();
            foreach (var c in ListaVista.De(d.capas))
            {
                if (c == null || string.IsNullOrEmpty(c.imagen)) continue;
                if (!string.IsNullOrEmpty(c.grupo) && grupos.Contains(c.grupo)) continue;
                if (!ctx.CumpleTodas(c.condiciones)) continue;
                if (!string.IsNullOrEmpty(c.grupo)) grupos.Add(c.grupo);
                r.capas.Add(ctx.Rellenar(c.imagen));
            }
            r.linea = CompositorVentana.Elegir(d.lineas, ctx, etiqueta + ":" + ctx.hora, lineaAntes);
            return r;
        }
    }
}
