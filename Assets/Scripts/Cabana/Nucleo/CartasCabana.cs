using System;
using System.Collections.Generic;
using System.Globalization;
using TheFog.Partida;

namespace TheFog.Cabana
{
    /// <summary>Lo que deja resolver una carta del hilo cabaña.</summary>
    public class ResultadoCarta
    {
        /// <summary>Texto que se enseña tras elegir (puede ir vacío).</summary>
        public string texto = "";
        /// <summary>Carta que va detrás, sin esperar (tele_dia → tele_dia_resto). null = ninguna.</summary>
        public CartaDatos continuacion;
        /// <summary>Evento que va detrás (furgo_voz de Elena → furgo_bulto). null = ninguno.</summary>
        public FamiliaCabana familiaSiguiente;
        /// <summary>Frases sueltas de Daniel que tocan ahora (PASADO_DANIEL.md): se dicen como pensamiento al cerrar la carta.</summary>
        public readonly List<string> frases = new List<string>();
    }

    /// <summary>
    /// Hilo cabaña: los eventos del guion que no reparte el motor sino la escena, en su sitio y a su hora (la puerta por
    /// la mañana, la tele, el bidón, lo que pasa en el negro de la furgoneta, la campana). Las cartas son las de siempre
    /// (Resources/Cartas, soloEncadenada); aquí se decide cuál toca, se lee su texto con sus matices y se aplica la opción
    /// elegida, todo con el estado real del motor. También lleva lo del día: qué se ha hecho ya hoy, lo que pasó anoche
    /// en el porche y las paradas en Valdara.
    ///
    /// AVISO PARA EL MOTOR: estas cartas se resuelven fuera del registro de acciones de MotorPartida. Sus efectos quedan
    /// en el estado y entran en la foto del guardado de la fase siguiente, pero si se carga la partida antes de cambiar de
    /// fase, se pierden. Haría falta un MotorPartida.ResolverFuera(carta, opción) que lo apunte; este es el único sitio
    /// que habría que cambiar.
    /// Núcleo puro, sin UnityEngine: lo usan la escena y la prueba de tools/cabana.
    /// </summary>
    public class CartasCabana
    {
        public const string Paradas = "paradas_hoy";
        public const string BanderaNoche = "noche_fuera";

        public readonly DatosCabana datos;
        readonly MotorPartida motor;

        public CartasCabana(DatosCabana datos, MotorPartida motor)
        {
            if (datos == null) throw new ArgumentNullException("datos");
            if (motor == null) throw new ArgumentNullException("motor");
            this.datos = datos;
            this.motor = motor;
        }

        public EstadoPartida Estado { get { return motor.Estado; } }
        public CatalogoPartida Catalogo { get { return motor.Catalogo; } }
        public int Dia { get { return Estado.dia; } }
        public int Niebla { get { return Estado.niebla; } }
        public int Semilla { get { return Estado.Azar != null ? Estado.Azar.Semilla : 0; } }

        public bool Cumple(string condicion) { return PuenteGramatica.Cumple(Estado, condicion, datos); }
        public bool CumpleTodas(IList<string> l) { return PuenteGramatica.CumpleTodas(Estado, l, datos); }
        public void Aplicar(string efecto) { PuenteGramatica.Aplicar(Estado, efecto, datos); }

        // ------------------------------------------------------------ Lo del día

        static string Hecho(FamiliaCabana f, string momento) { return "hoy_" + f.id + "_" + momento; }

        /// <summary>
        /// Al empezar la mañana: nada está hecho todavía, se mira qué pasó anoche en el porche (para manana_puerta) y, si el
        /// motor aún no lleva los contadores, las paradas vuelven a cero.
        /// </summary>
        public void EmpezarManana()
        {
            var e = Estado;
            foreach (var f in Lista.De(datos.familias))
            {
                if (f == null) continue;
                foreach (string m in DatosCabana.Momentos) if (e.Bandera(Hecho(f, m))) e.Aplicar("bandera:!" + Hecho(f, m));
            }
            PonerNumero("cab_vistas", e.cartasVistas.Count);

            // Lo de anoche. El motor apunta en cada vecino el día en que se le dio manta o se le dejó fuera.
            int ayer = e.dia - 1;
            bool mantaSano = false, mantaInfectado = false, sinNada = false;
            foreach (var v in e.vecinos)
            {
                if (v == null || v.Dentro) continue;
                if (v.mantaDia == ayer && ayer >= 1) { if (v.estado == "infectado") mantaInfectado = true; else mantaSano = true; }
                else if (v.rechazadoDia == ayer && ayer >= 1) sinNada = true;
            }
            // La primera mañana, «anoche» es el prólogo: Fred en el porche (sus banderas las puso la conversación).
            if (e.dia == 1 && (e.Bandera("dejo_fuera_fred") || e.Bandera("fred_espero"))) sinNada = true;
            Bandera("anoche_manta_sano", mantaSano);
            Bandera("anoche_manta_infectado", mantaInfectado);
            Bandera("anoche_fuera_sin_nada", sinNada);

            if (!PuenteGramatica.MotorEntiendeCondicion("cuenta:" + Paradas + ">=1")) PuenteGramatica.PonerCuenta(e, Paradas, 0);
        }

        void Bandera(string id, bool puesta)
        {
            if (Estado.Bandera(id) != puesta) Estado.Aplicar("bandera:" + (puesta ? "" : "!") + id);
        }

        /// <summary>Un número guardado como bandera («clave_n»): entra en el guardado sin depender de la gramática nueva.</summary>
        void PonerNumero(string clave, int n)
        {
            var e = Estado;
            string prefijo = clave + "_";
            var viejas = new List<string>();
            foreach (string b in e.banderas) if (b.StartsWith(prefijo, StringComparison.Ordinal)) viejas.Add(b);
            foreach (string b in viejas) e.Aplicar("bandera:!" + b);
            e.Aplicar("bandera:" + prefijo + n.ToString(CultureInfo.InvariantCulture));
        }

        int Numero(string clave, int porDefecto)
        {
            string prefijo = clave + "_";
            foreach (string b in Estado.banderas)
            {
                int n;
                if (b.StartsWith(prefijo, StringComparison.Ordinal)
                    && int.TryParse(b.Substring(prefijo.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return n;
            }
            return porDefecto;
        }

        /// <summary>¿Ha salido hoy (desde que empezó la mañana) esta carta del motor?</summary>
        public bool VistaHoy(string carta)
        {
            var l = Estado.cartasVistas;
            for (int i = Math.Max(0, Math.Min(l.Count, Numero("cab_vistas", 0))); i < l.Count; i++) if (l[i] == carta) return true;
            return false;
        }

        // ------------------------------------------------------------ Paradas en Valdara

        /// <summary>Paradas hechas hoy (GUION_MAESTRO §1: caben tres con luz).</summary>
        public int ParadasHoy { get { return PuenteGramatica.Cuenta(Estado, Paradas); } }

        /// <summary>Apunta una parada (o las que cueste la escena).</summary>
        public void Parada(int coste = 1)
        {
            if (coste > 0) Aplicar("cuenta:" + Paradas + "+" + coste);
        }

        public bool NocheFuera { get { return Estado.Bandera(BanderaNoche); } }

        /// <summary>
        /// La noche ha pillado a Daniel fuera de la cabaña. Queda noche_fuera (la lee el sistema de infectados) hasta que
        /// se encierra, y noche_fuera_d&lt;día&gt; para siempre (eco).
        /// </summary>
        public void PonerNocheFuera()
        {
            if (!Estado.Bandera(BanderaNoche)) Estado.Aplicar("bandera:" + BanderaNoche);
            string eco = BanderaNoche + "_d" + Dia;
            if (!Estado.Bandera(eco)) Estado.Aplicar("bandera:" + eco);
        }

        /// <summary>Daniel ya está encerrado en la cabaña: deja de estar a la intemperie.</summary>
        public void QuitarNocheFuera()
        {
            if (Estado.Bandera(BanderaNoche)) Estado.Aplicar("bandera:!" + BanderaNoche);
        }

        // ------------------------------------------------------------ Qué toca

        /// <summary>¿Puede salir este evento ahora, en este momento del día? (No mira si le queda alguna variante.)</summary>
        public bool Pendiente(FamiliaCabana f, string momento)
        {
            if (f == null || !f.EnMomento(momento)) return false;
            var e = Estado;
            if (e.Bandera(Hecho(f, momento))) return false;
            if (f.unaVezDia)
                foreach (string m in DatosCabana.Momentos) if (e.Bandera(Hecho(f, m))) return false;
            if (!Lista.Vacia(f.dias) && !f.dias.Contains(e.dia)) return false;
            if (f.unaVezPartida)
                foreach (string v in Lista.De(f.variantes)) if (e.CartaVista(v)) return false;
            foreach (string v in Lista.De(f.absorbe)) if (VistaHoy(v)) return false;
            if (!CumpleTodas(f.condiciones)) return false;
            foreach (string c in Lista.De(f.ninguna)) if (Cumple(c)) return false;
            if (!Lista.Vacia(f.alguna))
            {
                bool hay = false;
                foreach (var g in f.alguna) if (g != null && CumpleTodas(g.condiciones)) { hay = true; break; }
                if (!hay) return false;
            }
            float p = f.probabilidad + f.porNiebla * e.niebla + f.porDia * (e.dia - 1);
            if (f.probabilidad > 0f || f.porNiebla > 0f || f.porDia > 0f)
                if (!new AzarCabana(Semilla, e.dia, "prob:" + f.id + ":" + momento).Probabilidad(p)) return false;
            return Variante(f) != null;
        }

        bool VarianteVale(CartaDatos c)
        {
            if (c == null) return false;
            var e = Estado;
            if (c.unaVez && e.CartaVista(c.id)) return false;
            if (!Lista.Vacia(c.dias) && !c.dias.Contains(e.dia)) return false;
            return CumpleTodas(c.condiciones);
        }

        /// <summary>La variante que toca: la primera que se cumple o, con porSemilla, la que elige la semilla entre las que valen.</summary>
        public CartaDatos Variante(FamiliaCabana f)
        {
            if (f == null) return null;
            var validas = new List<CartaDatos>();
            foreach (string id in Lista.De(f.variantes))
            {
                var c = Catalogo.Carta(id);
                if (!VarianteVale(c)) continue;
                if (!f.porSemilla) return c;
                validas.Add(c);
            }
            if (validas.Count == 0) return null;
            return validas[new AzarCabana(Semilla, Estado.dia, "var:" + f.id).Entero(0, validas.Count)];
        }

        /// <summary>El evento pendiente de un objeto de la cabaña (puerta, tele, generador, estufa), o null.</summary>
        public FamiliaCabana DeAncla(string ancla, string momento)
        {
            if (Texto.Vacio(ancla)) return null;
            foreach (var f in Lista.De(datos.familias))
                if (f != null && f.ancla == ancla && Pendiente(f, momento)) return f;
            return null;
        }

        /// <summary>Los eventos pendientes que salen solos («inicio», «salida», «campana»…), en el orden de los datos.</summary>
        public List<FamiliaCabana> Automaticos(string momento, string auto)
        {
            var l = new List<FamiliaCabana>();
            foreach (var f in Lista.De(datos.familias))
                if (f != null && f.auto == auto && Pendiente(f, momento)) l.Add(f);
            return l;
        }

        /// <summary>Lo que puede pasar en el negro de la furgoneta («ida» o «vuelta»), en orden.</summary>
        public List<FamiliaCabana> DelViaje(string sentido)
        {
            var l = new List<FamiliaCabana>();
            foreach (var f in Lista.De(datos.familias))
                if (f != null && !Lista.Vacia(f.momentos) && f.momentos.Contains(sentido) && Pendiente(f, sentido)) l.Add(f);
            // Si no caben todos, se caen primero los que dependen de la suerte y luego los últimos; los «siempre», nunca.
            int tope = Math.Max(0, datos.maxEventosViaje);
            for (int pasada = 0; pasada < 2 && l.Count > tope; pasada++)
                for (int i = l.Count - 1; i >= 0 && l.Count > tope; i--)
                {
                    var f = l[i];
                    bool suerte = f.probabilidad > 0f || f.porNiebla > 0f || f.porDia > 0f;
                    if (!f.siempre && (pasada == 1 || suerte)) l.RemoveAt(i);
                }
            return l;
        }

        // ------------------------------------------------------------ Leer y resolver

        /// <summary>Texto de la carta con los matices que tocan ahora.</summary>
        public string TextoDe(CartaDatos c)
        {
            if (c == null) return "";
            string t = Texto.De(c.texto);
            foreach (var m in Lista.De(c.matices))
                if (m != null && !Texto.Vacio(m.texto) && CumpleTodas(m.condiciones)) t += "\n\n" + m.texto;
            return t;
        }

        public bool Disponible(CartaDatos c, int opcion)
        {
            return c != null && c.opciones != null && opcion >= 0 && opcion < c.opciones.Count && CumpleTodas(c.opciones[opcion].condiciones);
        }

        /// <summary>
        /// Aplica la opción elegida de una carta de un evento: efectos, carta vista, hecho por hoy (salvo que la opción lo
        /// reabra) y lo que va detrás. forzar = aunque no se cumplan sus condiciones (tiempo agotado). null si no se puede.
        /// </summary>
        public ResultadoCarta Resolver(FamiliaCabana f, CartaDatos c, int opcion, string momento, bool forzar = false)
        {
            if (c == null || c.opciones == null || opcion < 0 || opcion >= c.opciones.Count) return null;
            if (!forzar && !Disponible(c, opcion)) return null;
            var e = Estado;
            var o = c.opciones[opcion];
            var r = new ResultadoCarta { texto = Texto.De(o.resultado) };

            PuenteGramatica.AplicarTodos(e, o.efectos, datos);
            e.cartasVistas.Add(c.id);
            if (f != null && f.id != c.id && !e.CartaVista(f.id)) e.cartasVistas.Add(f.id);     // «carta:<evento>» vale para cualquier variante
            if (f != null && !f.Reabre(c.id, opcion)) e.Aplicar("bandera:" + Hecho(f, momento));

            foreach (var fr in Lista.De(datos.frases))
            {
                if (fr == null || fr.carta != c.id || (fr.opcion >= 0 && fr.opcion != opcion) || e.Bandera("frase_" + fr.id)) continue;
                e.Aplicar("bandera:frase_" + fr.id);
                PuenteGramatica.AplicarTodos(e, fr.efectos, datos);
                r.frases.Add(Texto.De(fr.texto));
            }

            if (!Texto.Vacio(o.abre))
            {
                var siguiente = Catalogo.Carta(o.abre);
                if (siguiente == null) EstadoPartida.Avisa("[Cabaña] la carta " + c.id + " abre una que no existe: " + o.abre);
                else if (o.retraso <= 0 && f != null && Lista.De(f.continuaciones).Contains(o.abre)) r.continuacion = siguiente; // sigue ahora mismo, en la misma pantalla
                else if (!e.pendientes.Exists(p => p.id == o.abre))
                    e.pendientes.Add(new CartaPendiente { id = o.abre, desdeDia = e.dia + Math.Max(0, o.retraso) });           // la repartirá el motor
            }
            if (f != null && r.continuacion == null)
            {
                string sig = f.Sigue(c.id);
                if (sig != null) r.familiaSiguiente = datos.Familia(sig);
            }
            return r;
        }

        /// <summary>Da un evento por hecho hoy sin enseñarlo (lo absorbió otra carta, o no hay dónde enseñarlo).</summary>
        public void DarPorHecho(FamiliaCabana f, string momento)
        {
            if (f != null && !Estado.Bandera(Hecho(f, momento))) Estado.Aplicar("bandera:" + Hecho(f, momento));
        }
    }
}
