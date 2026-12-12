using System;
using TheFog.Partida;
using UnityEngine;

namespace TheFog.Vistas
{
    /// <summary>
    /// Hilo vistas: el contexto de una vista o de una transición sacado del motor de partida (día, fase, niebla, ánimo,
    /// semilla, recursos) y de la escena (corriente, infectado suelto). Sin motor (una escena suelta), día 1 por la mañana
    /// y ninguna condición del motor se cumple.
    /// </summary>
    public static class ContextoJuego
    {
        /// <summary>Lo que contesta las condiciones del motor. Por defecto, ServicioPartida (el contrato); quien tenga algo
        /// mejor (el puente de gramática del hilo cabaña) lo pone aquí.</summary>
        public static Func<string, bool> Cumple;

        /// <summary>¿Hay corriente en la cabaña? Lo pone el bosque; sin él, se mira la bandera del motor.</summary>
        public static Func<bool> HayCorriente;

        /// <summary>¿Estamos en el prólogo? Por defecto se pregunta a BosqueJuego (EnDias falso = prólogo).</summary>
        public static Func<bool> EnPrologo;

        static TheFog.Entorno.BosqueJuego juego;
        static bool PrologoEnEscena()
        {
            if (juego == null) juego = UnityEngine.Object.FindAnyObjectByType<TheFog.Entorno.BosqueJuego>();
            return juego != null && !juego.EnDias;
        }

        public static EstadoPartida Estado
        {
            get { var m = ArranquePartida.Motor; return m != null ? m.Estado : null; }
        }

        public static ContextoVista Ahora()
        {
            var ctx = new ContextoVista();
            var e = Estado;
            if (e != null)
            {
                ctx.dia = e.dia;
                ctx.hora = string.IsNullOrEmpty(e.fase) ? "manana" : e.fase;
                ctx.niebla = e.niebla;
                ctx.animo = e.Medida("animo");
                ctx.semilla = e.Azar != null ? e.Azar.Semilla : 0;
                foreach (var kv in e.recursos) ctx.numeros[kv.Key] = kv.Value;
                foreach (var kv in e.medidas) ctx.numeros["m_" + kv.Key] = kv.Value;
                if (InfectadoSuelto(e, 3)) ctx.claves.Add("infectado_suelto");
            }
            // Hilo ventana: el prólogo (la noche del miércoles 11, antes y durante la explosión) se pregunta como
            // «contexto:prologo». Ahí no hay infectados ni señales de ellos: solo naturaleza (FAUNA.md 5).
            if (EnPrologo != null ? Seguro(EnPrologo) : PrologoEnEscena()) ctx.claves.Add("prologo");
            bool corriente = HayCorriente != null ? Seguro(HayCorriente) : (e == null || !e.Bandera("torre_sin_corriente"));
            if (corriente) ctx.claves.Add("corriente");
            var c = Cumple;
            ctx.cumple = cond =>
            {
                if (cond == "corriente") return ctx.claves.Contains("corriente");
                if (cond == "!corriente") return !ctx.claves.Contains("corriente");
                if (cond == "infectado_suelto") return ctx.claves.Contains("infectado_suelto");
                try { return c != null ? c(cond) : (ServicioPartida.Estado != null && ServicioPartida.Cumple(cond)); }
                catch (Exception ex) { Debug.LogWarning("[Vistas] Condición «" + cond + "»: " + ex.Message); return false; }
            };
            return ctx;
        }

        /// <summary>Algún vecino infectado, fuera de la cabaña, no ido, en esa etapa o más (etapa = gravedad + 1).</summary>
        public static bool InfectadoSuelto(EstadoPartida e, int etapa)
        {
            if (e == null) return false;
            foreach (var v in e.vecinos)
                if (v != null && v.estado == "infectado" && !v.ido && string.IsNullOrEmpty(v.refugio) && v.gravedad + 1 >= etapa) return true;
            return false;
        }

        static bool Seguro(Func<bool> f) { try { return f(); } catch (Exception) { return false; } }
    }
}
