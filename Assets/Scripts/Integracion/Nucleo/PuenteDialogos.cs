using System;
using System.Collections.Generic;
using TheFog.Partida;

namespace TheFog.Integracion
{
    /// <summary>
    /// Hilo integración: pasa al motor lo que se decidió en una conversación jugada en la escena (p. ej. Fred en el porche).
    /// Los efectos de cada línea y opción ya los aplicó DialogoReproductor por el contrato (ServicioPartida → IEstadoPartida),
    /// en el momento. Aquí solo se completa lo que la conversación no sabe hacer:
    ///   1. los efectos de la rama que pide el motor y la conversación no pone (meter a Fred en el cuartel, dejo_fuera_fred…),
    ///      también por IEstadoPartida.Aplicar;
    ///   2. marcar como vista la carta que la conversación sustituye, para que no salga repetida;
    ///   3. abrir la cadena que habría abierto la opción equivalente de esa carta (fred_porche → fred_julian_1).
    /// Se llama UNA vez, antes de MotorPartida.Empezar(), para que la foto del inicio de la fase (el guardado) ya lo incluya.
    /// </summary>
    public static class PuenteDialogos
    {
        /// <summary>Devuelve los avisos (vacía si todo fue bien). rama null o vacía = ramaSinConversacion.</summary>
        public static List<string> Aplicar(PuenteDialogo p, string rama, EstadoPartida e, CatalogoPartida cat)
        {
            var avisos = new List<string>();
            if (p == null || e == null) { avisos.Add("puente o estado vacío"); return avisos; }
            string id = Texto.Vacio(rama) ? p.ramaSinConversacion : rama;
            RamaPuente r = null;
            foreach (var x in Lista.De(p.ramas)) if (x != null && x.rama == id) { r = x; break; }
            if (r == null)
            {
                avisos.Add("el puente de " + p.dialogo + " no conoce la rama «" + id + "»: se usa «" + p.ramaSinConversacion + "»");
                foreach (var x in Lista.De(p.ramas)) if (x != null && x.rama == p.ramaSinConversacion) { r = x; break; }
                if (r == null) return avisos;
            }

            // 1. Lo que falta, por el contrato.
            IEstadoPartida contrato = e;
            foreach (string ef in Lista.De(r.efectos)) contrato.Aplicar(ef);

            // 2 y 3. La carta equivalente: vista, y su cadena abierta.
            if (Texto.Vacio(p.carta)) return avisos;
            CartaDatos c = cat != null ? cat.Carta(p.carta) : null;
            if (c == null) { avisos.Add("no existe la carta " + p.carta); return avisos; }
            if (!e.CartaVista(c.id)) e.cartasVistas.Add(c.id);
            var opciones = Lista.De(c.opciones);
            if (r.opcionCarta < 0 || r.opcionCarta >= opciones.Count) return avisos;
            var o = opciones[r.opcionCarta];
            if (Texto.Vacio(o.abre)) return avisos;
            if (cat.Carta(o.abre) == null) { avisos.Add("la carta " + c.id + " abre una que no existe: " + o.abre); return avisos; }
            if (!e.pendientes.Exists(pe => pe.id == o.abre))
                e.pendientes.Add(new CartaPendiente { id = o.abre, desdeDia = e.dia + Math.Max(0, o.retraso) });
            return avisos;
        }
    }
}
