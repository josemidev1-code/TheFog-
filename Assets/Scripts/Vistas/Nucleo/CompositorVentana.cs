using System;
using System.Collections.Generic;
using TheFog.Cabana;

namespace TheFog.Vistas
{
    // Hilo vistas: la ventana de la cabaña (VISTAS_E_INTERFAZ.md, apartado 2.1). No es una foto por combinación: una imagen
    // base por hora y capas PNG con transparencia que se eligen por el estado y la semilla (Resources/Vistas/ventana.json).
    // Núcleo puro, sin UnityEngine: lo prueba tools/vistas/PruebaVistas.
    //
    // · Tiempo (despejado, llovizna, escarcha, empañado) y cristal (limpio o empañado de frío) salen de la semilla y del
    //   día de forma que, a la misma hora, dos días distintos nunca dan la misma vista: el tiempo recorre una permutación
    //   de los que valen a esa hora (fija por partida) y el cristal cambia cada vuelta. Con tres tiempos posibles salen
    //   seis días seguidos sin repetir; con cuatro, ocho.
    // · «Alguien»: solo de noche, con niebla 2 o más y un infectado suelto (etapa 3 o más). La primera mirada de la fase
    //   puede enseñar la figura; mirar otra vez puede cambiarla (de nada a figura o de figura a «ya no está»). Es la única
    //   capa que se mueve sin que el jugador haya hecho nada.
    // · Las capas son una lista ordenada de abajo arriba; cada una con sus condiciones. «grupo»: de las de un mismo grupo,
    //   solo la primera que valga. «{hora}», «{niebla4}», «{tiempo}» en el nombre se sustituyen.

    [Serializable]
    public class CapaVista
    {
        public string imagen;
        public List<string> condiciones = new List<string>();
        public string grupo;
    }

    [Serializable]
    public class LineaVista
    {
        public string texto;
        public int prioridad;
        public List<string> condiciones = new List<string>();
    }

    [Serializable]
    public class OpcionTiempo
    {
        public string id;
        public List<string> condiciones = new List<string>();
    }

    [Serializable]
    public class DatosVentana
    {
        public int version = 1;
        public string nota;
        /// <summary>Lo que dice la tarjeta oscura si falta la imagen base.</summary>
        public string titulo = "LA VENTANA";
        public string rotulo = "mirar por la ventana";
        public string pie;
        /// <summary>Imagen base («ventana_{hora}»): sin ella, tarjeta oscura con el texto de Daniel.</summary>
        public string fondo = "ventana_{hora}";
        public List<OpcionTiempo> tiempos = new List<OpcionTiempo>();
        /// <summary>Cuándo el cristal puede empañarse de frío (si no, siempre limpio).</summary>
        public List<string> condicionesFrio = new List<string>();
        public List<string> condicionesFigura = new List<string>();
        public float probFiguraPrimera = 0.5f;
        public float probCambioMirada = 0.7f;
        public List<CapaVista> capas = new List<CapaVista>();
        public List<LineaVista> lineas = new List<LineaVista>();

        public List<string> Validar()
        {
            var e = new List<string>();
            if (string.IsNullOrEmpty(fondo)) e.Add("ventana sin fondo");
            if (ListaVista.De(tiempos).Count < 3) e.Add("ventana: hacen falta al menos tres tiempos (si no, se repiten días)");
            bool lineaSiempre = false;
            foreach (var l in ListaVista.De(lineas))
            {
                if (l == null || string.IsNullOrEmpty(l.texto)) { e.Add("ventana: línea vacía"); continue; }
                if (ListaVista.Vacia(l.condiciones)) lineaSiempre = true;
                if (l.texto.Length > 90) e.Add("ventana: línea demasiado larga para una mirada: " + l.texto);
            }
            if (!lineaSiempre) e.Add("ventana: ninguna línea sin condiciones (podría no decir nada)");
            foreach (var c in ListaVista.De(capas)) if (c == null || string.IsNullOrEmpty(c.imagen)) e.Add("ventana: capa sin imagen");
            return e;
        }
    }

    public class ComposicionVista
    {
        /// <summary>Imagen base (ya con la hora puesta).</summary>
        public string fondo;
        /// <summary>Capas de abajo arriba, sin el fondo.</summary>
        public readonly List<string> capas = new List<string>();
        public string linea;
        public string tiempo, cristal;
        public bool figura, figuraIda;

        public string Firma() { return fondo + "|" + string.Join("|", capas.ToArray()); }
    }

    public static class CompositorVentana
    {

        /// <summary>
        /// Compone la vista. mirada = cuántas veces se ha mirado en esta fase, contando esta (1 la primera). figuraAntes =
        /// qué enseñó la mirada anterior de la fase (null si es la primera). lineaAntes = la última línea dicha (para no
        /// repetirla dos veces seguidas si hay otra).
        /// </summary>
        public static ComposicionVista Componer(DatosVentana d, ContextoVista ctx, int mirada, bool? figuraAntes, string lineaAntes)
        {
            var r = new ComposicionVista();
            if (d == null || ctx == null) return r;
            mirada = Math.Max(1, mirada);

            // 1. Tiempo y cristal: permutación fija por partida y hora, recorrida por días.
            var validos = new List<string>();
            foreach (var t in ListaVista.De(d.tiempos)) if (t != null && ctx.CumpleTodas(t.condiciones)) validos.Add(t.id);
            if (validos.Count == 0) validos.Add("despejado");
            var azarHora = new AzarCabana(ctx.semilla, 0, "ventana:tiempo:" + ctx.hora);
            Barajar(validos, azarHora);
            int k = Math.Max(0, ctx.dia - 1);
            r.tiempo = validos[k % validos.Count];
            bool frioPosible = ctx.CumpleTodas(d.condicionesFrio);
            int vuelta = (k / validos.Count + azarHora.Entero(0, 2)) % 2;
            r.cristal = frioPosible && vuelta == 1 ? "empanado" : "limpio";

            // 2. Alguien.
            bool puedeFigura = !ListaVista.Vacia(d.condicionesFigura) && ctx.CumpleTodas(d.condicionesFigura);
            if (puedeFigura)
            {
                var azarFigura = new AzarCabana(ctx.semilla, ctx.dia, "ventana:figura:" + ctx.hora + ":" + mirada);
                if (figuraAntes == null) r.figura = azarFigura.Probabilidad(d.probFiguraPrimera);
                else
                {
                    bool cambia = azarFigura.Probabilidad(d.probCambioMirada);
                    r.figura = cambia ? !figuraAntes.Value : figuraAntes.Value;
                    r.figuraIda = figuraAntes.Value && !r.figura;
                }
            }

            // 3. Claves derivadas para las condiciones de capas y líneas.
            var c2 = Copia(ctx);
            c2.claves.Add("tiempo:" + r.tiempo);
            c2.claves.Add("cristal:" + r.cristal);
            if (r.figura) c2.claves.Add("figura:si");
            if (r.figuraIda) c2.claves.Add("figura:ido");
            if (mirada >= 2) c2.claves.Add("otra_mirada");

            r.fondo = Poner(d.fondo, c2, r);
            var grupos = new HashSet<string>();
            foreach (var capa in ListaVista.De(d.capas))
            {
                if (capa == null || string.IsNullOrEmpty(capa.imagen)) continue;
                if (!string.IsNullOrEmpty(capa.grupo) && grupos.Contains(capa.grupo)) continue;
                if (!c2.CumpleTodas(capa.condiciones)) continue;
                if (!string.IsNullOrEmpty(capa.grupo)) grupos.Add(capa.grupo);
                r.capas.Add(Poner(capa.imagen, c2, r));
            }

            // 4. Lo que dice Daniel.
            r.linea = Elegir(d.lineas, c2, "ventana:linea:" + ctx.hora + ":" + mirada, lineaAntes);
            return r;
        }

        /// <summary>La línea de más prioridad que vale; si empatan, por semilla; sin repetir la anterior si hay otra.</summary>
        public static string Elegir(List<LineaVista> lineas, ContextoVista ctx, string etiqueta, string antes)
        {
            int mejor = int.MinValue;
            var candidatas = new List<string>();
            foreach (var l in ListaVista.De(lineas))
            {
                if (l == null || string.IsNullOrEmpty(l.texto) || !ctx.CumpleTodas(l.condiciones)) continue;
                if (l.prioridad > mejor) { mejor = l.prioridad; candidatas.Clear(); }
                if (l.prioridad == mejor) candidatas.Add(ctx.Rellenar(l.texto));
            }
            if (candidatas.Count == 0) return null;
            if (candidatas.Count > 1 && antes != null) candidatas.Remove(antes);
            return candidatas[new AzarCabana(ctx.semilla, ctx.dia, etiqueta).Entero(0, candidatas.Count)];
        }

        static string Poner(string plantilla, ContextoVista ctx, ComposicionVista r)
        {
            return ctx.Rellenar(plantilla).Replace("{tiempo}", r.tiempo ?? "despejado").Replace("{cristal}", r.cristal ?? "limpio");
        }

        public static ContextoVista Copia(ContextoVista c)
        {
            var n = new ContextoVista { semilla = c.semilla, dia = c.dia, hora = c.hora, niebla = c.niebla, animo = c.animo, cumple = c.cumple };
            foreach (string x in c.claves) n.claves.Add(x);
            foreach (var kv in c.numeros) n.numeros[kv.Key] = kv.Value;
            return n;
        }

        static void Barajar(List<string> l, AzarCabana azar)
        {
            l.Sort(StringComparer.Ordinal);                 // el orden de partida no depende del JSON
            for (int i = l.Count - 1; i > 0; i--)
            {
                int j = azar.Entero(0, i + 1);
                string t = l[i]; l[i] = l[j]; l[j] = t;
            }
        }
    }
}
