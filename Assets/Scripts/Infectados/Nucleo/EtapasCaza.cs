namespace TheFog.Infectados
{
    /// <summary>Dónde y cómo está el infectado en este momento: lo que decide si puede cazar.</summary>
    public struct Situacion
    {
        /// <summary>Es de noche (fase noche o madrugada, o se ha ido la luz en Valdara).</summary>
        public bool deNoche;
        /// <summary>Bajo techo (cabaña, torre, sótano, casa, iglesia).</summary>
        public bool interior;
        /// <summary>No hay ninguna luz encendida (ni fría ni cálida): apagón, sótano, casa cerrada.</summary>
        public bool oscuridadTotal;
        /// <summary>Hay luz cálida o calor cerca (bombilla de filamento, estufa, vela, quinqué, brasero, la iglesia con velas).</summary>
        public bool luzCalida;

        public static Situacion DiaFuera() { return new Situacion(); }
        public static Situacion NocheFuera(bool luzCalida) { return new Situacion { deNoche = true, luzCalida = luzCalida }; }
        public static Situacion Interior(bool deNoche, bool oscuridadTotal, bool luzCalida)
        {
            return new Situacion { deNoche = deNoche, interior = true, oscuridadTotal = oscuridadTotal, luzCalida = luzCalida };
        }

        public override string ToString()
        {
            return (deNoche ? "noche" : "día") + (interior ? ", dentro" : ", fuera") + (oscuridadTotal ? ", a oscuras" : "") + (luzCalida ? ", luz cálida" : "");
        }
    }

    /// <summary>Cómo llega un infectado a la puerta de noche.</summary>
    public enum LlegadaPuerta
    {
        /// <summary>Llama, habla, pide, miente y empuja. Se queda un paso fuera del cuadro de luz.</summary>
        Persona,
        /// <summary>No llama. Respira a la altura de la rodilla. Si Daniel mira por la mirilla, el ojo y luego la carga (noche_mirilla).</summary>
        Cazador,
    }

    /// <summary>
    /// Las reglas de caza por etapa (GUION_MAESTRO §5, «Etapas y caza»; CALIDAD §3, «Fase cazadora»).
    ///   etapa 0 (sano o expuesto) y etapa 1 (cojera, manos frías): nunca caza.
    ///   etapa 2 (ropa húmeda, piel gris, repite frases): solo en oscuridad total y en interior.
    ///   etapa 3 o más (quieto en la niebla, tararea; 4 = se fue al monte): de noche en cualquier sitio sin luz cálida, y
    ///   en un interior a oscuras también de día.
    ///   Nunca caza nadie de día al aire libre. La luz cálida y el calor los frenan siempre.
    /// PROPUESTA: las etapas están pendientes de aprobar por Josemi (GUION_MAESTRO §11, punto 5). Los umbrales se ajustan
    /// en infectados.json sin tocar el código. La bombilla del porche sí está aprobada (§11, punto 3).
    /// </summary>
    public static class EtapasCaza
    {
        public static bool PuedeCazar(int etapa, Situacion s, ReglasInfectados r)
        {
            if (r == null) r = new ReglasInfectados();
            if (etapa <= 1) return false;                       // la etapa 1 nunca caza (ni los sanos y expuestos)
            if (s.luzCalida) return false;                      // la luz cálida y el calor los frenan
            if (!s.deNoche && !s.interior) return false;        // nunca de día al aire libre
            bool interiorOscuro = s.interior && s.oscuridadTotal;
            if (etapa >= r.etapaCazaNoche) return s.deNoche || interiorOscuro;
            if (etapa >= r.etapaCazaInterior) return interiorOscuro;
            return false;
        }

        /// <summary>
        /// La bombilla del porche decide (aprobado por Josemi, 1/12/2026): encendida, el infectado llega como persona;
        /// apagada, como cazador. Con las etapas (propuesta), un infectado que todavía no caza fuera de noche llega como
        /// persona aunque la bombilla esté apagada: así el riesgo de abrir se puede leer en las señales.
        /// </summary>
        public static LlegadaPuerta ComoLlega(bool bombillaEncendida, int etapa, ReglasInfectados r)
        {
            if (r == null) r = new ReglasInfectados();
            if (bombillaEncendida || etapa <= 0) return LlegadaPuerta.Persona;
            return etapa >= r.etapaCazadorPorche ? LlegadaPuerta.Cazador : LlegadaPuerta.Persona;
        }

        /// <summary>Con la luz que hay, ¿un infectado de esta etapa que esté DENTRO de la cabaña es un peligro esta noche?
        /// «Un infectado de etapa 2 acogido en la cabaña es seguro mientras haya estufa y luz, y deja de serlo la noche que
        /// falte la leña.»</summary>
        public static bool PeligroDentro(int etapa, bool hayLuz, bool hayEstufa, ReglasInfectados r)
        {
            var s = Situacion.Interior(true, !hayLuz && !hayEstufa, hayLuz || hayEstufa);
            return PuedeCazar(etapa, s, r);
        }
    }
}
