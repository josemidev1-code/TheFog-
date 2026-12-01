using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TheFog.Cabana;

namespace TheFog.Vistas
{
    // Hilo vistas: las transiciones en negro con sonido (VISTAS_E_INTERFAZ.md, apartado 1). Cada vez que Daniel cambia de
    // sitio o pasa el tiempo, la pantalla se queda en negro y solo se oye lo que hace. Aquí se compone qué suena y cuándo
    // (Resources/Vistas/transiciones.json); TransicionNegro (Unity) lo hace sonar. Núcleo puro, sin UnityEngine.
    //
    // · Cada transición tiene de 2 a 4 variantes según la noche, la niebla y el ánimo (condiciones del motor). Entre las que
    //   valen se elige por peso con la semilla, el día y cuántas veces se ha hecho hoy: la misma partida repite lo mismo.
    // · Una de cada diez (probRaro, por semilla) añade algo que no encaja: un paso de más, alguien que respira cerca, un
    //   golpe lejano. Nunca se explica.
    // · El mismo AzarCabana del viaje en furgoneta: no gasta tiradas del motor (el guardado las repite al cargar).

    [Serializable]
    public class SonidoNegro
    {
        public string id;
        /// <summary>Rutas en Resources («Audio/Real/puerta_pestillo_1»); se elige una por golpe.</summary>
        public List<string> clips = new List<string>();
        /// <summary>Segundo de la transición en que suena (desde que está en negro).</summary>
        public RangoVista en = new RangoVista();
        public RangoVista volumen = new RangoVista();
        public RangoVista tono = new RangoVista();
        public RangoVista paneo = new RangoVista();
        /// <summary>Cuántas veces (pasos, tirones) y cada cuánto.</summary>
        public RangoVista veces = new RangoVista();
        public RangoVista cada = new RangoVista();
        /// <summary>true = bucle desde «en» hasta «hasta» (o hasta el final si hasta es 0), con fundidos.</summary>
        public bool bucle;
        public float hasta;
        public float entra = 0.3f, sale = 0.4f;
        /// <summary>0 o 1 = siempre; si no, probabilidad de que suene.</summary>
        public float probabilidad;
        public List<string> condiciones = new List<string>();
        /// <summary>true = si falta el archivo no se avisa (sonidos pedidos que aún no existen).</summary>
        public bool opcional;
    }

    [Serializable]
    public class VarianteNegro
    {
        public string id;
        public float peso = 1f;
        public List<string> condiciones = new List<string>();
        /// <summary>Duración de esta variante (si está vacía, la de la transición).</summary>
        public RangoVista duracion = new RangoVista();
        public List<SonidoNegro> sonidos = new List<SonidoNegro>();
    }

    [Serializable]
    public class TransicionDatos
    {
        public string id;
        public string nota;
        public RangoVista duracion = new RangoVista();
        /// <summary>Lo que suena siempre, con cualquier variante (la base: el viento de fuera, la habitación).</summary>
        public List<SonidoNegro> siempre = new List<SonidoNegro>();
        public List<VarianteNegro> variantes = new List<VarianteNegro>();
        /// <summary>Lo que no encaja: se elige uno, si toca, y suena en un momento cualquiera del negro.</summary>
        public List<SonidoNegro> raros = new List<SonidoNegro>();
        /// <summary>Lo que rellena el negro si la carga tarda más: su respiración o el sitio. Nunca silencio absoluto.</summary>
        public SonidoNegro relleno;
    }

    /// <summary>Qué transición sigue a una carta y opción del motor (noche_generador, «Salir a arrancarlo» → generador).</summary>
    [Serializable]
    public class TrasCartaNegro
    {
        public string carta;
        public int opcion = -1;
        public string transicion;
    }

    /// <summary>Qué transición entra cuando un diálogo pasa a una imagen (casa_abuelo_sotano → sotano_abuelo).</summary>
    [Serializable]
    public class PorImagenNegro
    {
        public string imagen;
        public string transicion;
    }

    [Serializable]
    public class DatosTransiciones
    {
        public int version = 1;
        public string nota;
        public float fundidoEntrada = 0.35f, fundidoSalida = 0.9f;
        /// <summary>Segundos desde el negro a partir de los que se puede saltar (con todo cargado y no la primera vez).</summary>
        public float saltarDesde = 1.0f;
        public float probRaro = 0.1f;
        public float volumen = 1f;
        /// <summary>true = las puertas de la cabaña cruzan en negro (Daniel aparece al otro lado). false = se abren como siempre.</summary>
        public bool puertaCabana = true;
        public List<TransicionDatos> transiciones = new List<TransicionDatos>();
        public List<TrasCartaNegro> trasCarta = new List<TrasCartaNegro>();
        public List<PorImagenNegro> porImagen = new List<PorImagenNegro>();
        /// <summary>Sonidos que el guion pide y aún no existen (para el informe y para la comprobación).</summary>
        public List<string> faltan = new List<string>();

        public TransicionDatos Buscar(string id)
        {
            foreach (var t in ListaVista.De(transiciones)) if (t != null && t.id == id) return t;
            return null;
        }

        public string TrasCarta(string carta, int opcion)
        {
            foreach (var t in ListaVista.De(trasCarta))
                if (t != null && t.carta == carta && (t.opcion < 0 || t.opcion == opcion)) return t.transicion;
            return null;
        }

        public string PorImagen(string imagen)
        {
            foreach (var p in ListaVista.De(porImagen)) if (p != null && p.imagen == imagen) return p.transicion;
            return null;
        }

        /// <summary>Errores de forma (ids repetidos, transiciones sin variantes, sonidos sin clips, enlaces rotos).</summary>
        public List<string> Validar()
        {
            var e = new List<string>();
            var ids = new HashSet<string>();
            foreach (var t in ListaVista.De(transiciones))
            {
                if (t == null || string.IsNullOrEmpty(t.id)) { e.Add("transición sin id"); continue; }
                if (!ids.Add(t.id)) e.Add("transición repetida: " + t.id);
                int n = ListaVista.De(t.variantes).Count;
                if (n < 2 || n > 4) e.Add(t.id + ": tiene " + n + " variantes (el guion pide de 2 a 4)");
                if (ListaVista.Vacia(t.raros)) e.Add(t.id + ": sin sonidos raros (una de cada diez)");
                if (t.relleno == null || ListaVista.Vacia(t.relleno.clips)) e.Add(t.id + ": sin relleno para la carga");
                bool hayIncondicional = false;
                var solas = new HashSet<string>();
                foreach (var v in ListaVista.De(t.variantes))
                {
                    if (v == null) { e.Add(t.id + ": variante vacía"); continue; }
                    if (ListaVista.Vacia(v.condiciones)) hayIncondicional = true;
                    else if (v.condiciones.Count == 1) solas.Add(v.condiciones[0]);
                    foreach (var s in ListaVista.De(v.sonidos)) if (s == null || ListaVista.Vacia(s.clips)) e.Add(t.id + "/" + v.id + ": sonido sin clips");
                }
                // Dos variantes con una condición y su contraria («contexto:cede» y «!contexto:cede») también lo cubren todo.
                foreach (string c in solas) if (solas.Contains("!" + c)) hayIncondicional = true;
                if (!hayIncondicional) e.Add(t.id + ": ninguna variante sin condiciones (podría no sonar nada)");
                float dmin = t.duracion != null ? t.duracion.min : 0f;
                if (dmin < 1.5f || (t.duracion != null && t.duracion.max > 4.01f)) e.Add(t.id + ": la duración debe ir de 1,5 a 4 s");
            }
            foreach (var c in ListaVista.De(trasCarta)) if (c != null && Buscar(c.transicion) == null) e.Add("trasCarta " + c.carta + " → transición inexistente " + c.transicion);
            foreach (var p in ListaVista.De(porImagen)) if (p != null && Buscar(p.transicion) == null) e.Add("porImagen " + p.imagen + " → transición inexistente " + p.transicion);
            return e;
        }
    }

    /// <summary>Un golpe de sonido ya decidido.</summary>
    public class GolpeNegro
    {
        public string id, clip;
        public float inicio, fin, volumen = 1f, tono = 1f, paneo, entra, sale;
        public bool bucle, opcional, raro;
    }

    public class PlanNegro
    {
        public string transicion, variante, raro;
        public float duracion;
        public readonly List<GolpeNegro> golpes = new List<GolpeNegro>();
        public GolpeNegro relleno;

        public string Firma()
        {
            var sb = new StringBuilder(transicion).Append('/').Append(variante);
            if (raro != null) sb.Append("+").Append(raro);
            foreach (var g in golpes) sb.Append(' ').Append(g.clip).Append('@').Append(g.inicio.ToString("0.0", CultureInfo.InvariantCulture));
            return sb.ToString();
        }
    }

    public static class GuionNegro
    {
        /// <summary>
        /// Compone una transición. vez = cuántas veces se ha hecho esta transición hoy (0 la primera): cambia la variante
        /// sin cambiar la partida. Con el mismo contexto y la misma vez sale siempre lo mismo.
        /// </summary>
        public static PlanNegro Componer(DatosTransiciones d, string id, ContextoVista ctx, int vez)
        {
            var plan = new PlanNegro { transicion = id };
            var t = d != null ? d.Buscar(id) : null;
            if (t == null || ctx == null) { plan.duracion = 1.5f; return plan; }
            var azar = new AzarCabana(ctx.semilla, ctx.dia, "negro:" + id + ":" + ctx.hora + ":" + vez);

            // 1. La variante: entre las que valen, por peso.
            var validas = new List<VarianteNegro>();
            var pesos = new List<float>();
            foreach (var v in ListaVista.De(t.variantes))
                if (v != null && ctx.CumpleTodas(v.condiciones)) { validas.Add(v); pesos.Add(Math.Max(0.0001f, v.peso)); }
            int i = azar.PorPeso(pesos);
            var elegida = i >= 0 ? validas[i] : null;
            plan.variante = elegida != null ? elegida.id : "-";

            // 2. Lo que dura: el de la variante o el de la transición; nunca menos de 1,5 s.
            var rd = elegida != null && elegida.duracion != null && !elegida.duracion.Vacio ? elegida.duracion : t.duracion;
            plan.duracion = Math.Max(1.5f, rd != null ? rd.Valor(azar) : 2f);

            // 3. Los sonidos: base + variante.
            foreach (var s in ListaVista.De(t.siempre)) Soltar(s, azar, ctx, plan, false);
            if (elegida != null) foreach (var s in ListaVista.De(elegida.sonidos)) Soltar(s, azar, ctx, plan, false);

            // 4. Una de cada diez, algo que no encaja.
            var raros = new List<SonidoNegro>();
            foreach (var s in ListaVista.De(t.raros)) if (s != null && ctx.CumpleTodas(s.condiciones)) raros.Add(s);
            var azarRaro = new AzarCabana(ctx.semilla, ctx.dia, "raro:" + id + ":" + ctx.hora + ":" + vez);
            if (raros.Count > 0 && azarRaro.Probabilidad(d.probRaro))
            {
                var r = raros[azarRaro.Entero(0, raros.Count)];
                plan.raro = r.id;
                // En un momento cualquiera del negro, pero no en el primer medio segundo ni en el último.
                float cuando = azarRaro.Entre(0.5f, Math.Max(0.6f, plan.duracion - 0.5f));
                Soltar(r, azarRaro, ctx, plan, true, cuando);
            }

            // 5. El relleno de la carga, por si hace falta.
            if (t.relleno != null && !ListaVista.Vacia(t.relleno.clips))
            {
                var s = t.relleno;
                plan.relleno = new GolpeNegro
                {
                    id = s.id, clip = s.clips[azar.Entero(0, s.clips.Count)], bucle = true, opcional = s.opcional,
                    volumen = Limita01(s.volumen.ValorO(azar, 0.3f)), tono = Math.Max(0.1f, s.tono.ValorO(azar, 1f)),
                    entra = Math.Max(0.2f, s.entra), sale = Math.Max(0.2f, s.sale),
                };
            }
            plan.golpes.Sort((a, b) => a.inicio.CompareTo(b.inicio));
            return plan;
        }

        static void Soltar(SonidoNegro s, AzarCabana azar, ContextoVista ctx, PlanNegro plan, bool raro, float desplazamiento = 0f)
        {
            if (s == null || ListaVista.Vacia(s.clips)) return;
            if (!ctx.CumpleTodas(s.condiciones)) return;
            float p = s.probabilidad;
            bool suena = p <= 0f || p >= 1f || azar.Probabilidad(p);
            if (!suena) return;
            int veces = Math.Max(1, (int)Math.Round(s.veces.ValorO(azar, 1f)));
            float t = s.en.Valor(azar) + desplazamiento;
            for (int k = 0; k < veces; k++)
            {
                if (t > plan.duracion - 0.05f && !s.bucle) break;               // no cabe: el negro se acaba antes
                var g = new GolpeNegro
                {
                    id = s.id, raro = raro, opcional = s.opcional, bucle = s.bucle,
                    clip = s.clips[azar.Entero(0, s.clips.Count)],
                    inicio = t,
                    volumen = Limita01(s.volumen.ValorO(azar, 0.6f)),
                    tono = Math.Max(0.1f, s.tono.ValorO(azar, 1f)),
                    paneo = Math.Max(-1f, Math.Min(1f, s.paneo.ValorO(azar, 0f))),
                    entra = s.entra, sale = s.sale,
                };
                g.fin = s.bucle ? (s.hasta > 0f ? Math.Min(plan.duracion, s.hasta + desplazamiento) : plan.duracion) : t;
                if (!s.bucle || g.fin > g.inicio) plan.golpes.Add(g);
                if (s.bucle) break;
                t += Math.Max(0.05f, s.cada.ValorO(azar, 0.5f));
            }
        }

        static float Limita01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
    }
}
