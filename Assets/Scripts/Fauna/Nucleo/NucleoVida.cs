using System;
using System.Collections.Generic;

namespace TheFog.Fauna
{
    /// <summary>Lo que el paisaje sonoro necesita saber del momento (lo rellena VidaDelLugar o la prueba de fuera).</summary>
    public class ContextoVida
    {
        /// <summary>cabana, bosque, torre, valdara; vacío = ninguno (menú, una escena sin juego): no suena nada.</summary>
        public string lugar = "";
        /// <summary>Fase del motor: manana, dia, tarde, noche, madrugada.</summary>
        public string hora = "tarde";
        public int niebla;
        public int dia;
        /// <summary>Daniel está bajo techo (la cabaña, la cabina): lo de fuera se oye menos y más de tarde en tarde.</summary>
        public bool dentro;
        /// <summary>El director de silencio está haciendo el hueco antes de algo.</summary>
        public bool enHueco;
        /// <summary>Un cazador caza cerca (DirectorCazadores.CazaCerca).</summary>
        public bool cazaCerca;
        /// <summary>Transición en negro, pausa o muerte: no se gasta nada.</summary>
        public bool enNegro;
    }

    /// <summary>Lo que hay que hacer sonar ya: el sonido, cuántas veces y dónde (en coordenadas relativas a Daniel).</summary>
    public class SonidoElegido
    {
        public SonidoVida sonido;
        public int veces;
        /// <summary>Segundos desde ahora de cada vez.</summary>
        public readonly List<float> demoras = new List<float>();
        /// <summary>Distancia horizontal (m), ángulo alrededor de Daniel (radianes, 0 = norte del mundo), altura sobre el suelo.</summary>
        public float distancia, angulo, altura;
        /// <summary>Dirección en la que se mueve la fuente entre vez y vez (radianes) y cuánto (m).</summary>
        public float rumbo, paso;
        public float volumen, tono;
    }

    /// <summary>
    /// Hilo fauna (FAUNA.md, apartado 1): el paisaje sonoro de cada lugar. Decide qué sonido de vida suena y cuándo, según el
    /// lugar, la hora, la niebla y el día; nunca el mismo dos veces seguidas, cada id con su memoria. No es «sonido
    /// inquietante»: no gasta el presupuesto del director de silencio. Pero calla:
    ///   · en el hueco antes de un susto (Silencio.HuecoAntes),
    ///   · cuando un cazador caza cerca,
    ///   · con niebla 3 o más (salvo lo marcado conNieblaAlta, muy de tarde en tarde),
    /// y cuando lo que la calló se va, tarda 25–50 s en volver: el jugador aprende que el bosque callado es mala señal.
    /// La música de juego no la condiciona nunca (aclaración de Josemi, 2/12/2026).
    /// C# puro: lo prueba tools/fauna/PruebaFauna.
    /// </summary>
    public class NucleoVida
    {
        public readonly ConfigSonidoVida Config;
        readonly Random azar;
        readonly Dictionary<string, double> ultimaVez = new Dictionary<string, double>();
        string ultimoId;
        double proximo = -1, vuelveEn = -1, silencioHasta = -1;
        bool callabaAntes, nieblaAltaAntes;

        /// <summary>¿Este sonido tiene algún clip que exista? (Unity lo sabe; sin esto, todos sí.)</summary>
        public Func<SonidoVida, bool> TieneClips;
        /// <summary>¿Ya sonó en esta partida lo que suena una vez por partida? Y apuntarlo.</summary>
        public Func<string, bool> UnaVezHecha;
        public Action<string> ApuntarUnaVez;
        /// <summary>Cada decisión, en palabras (la consola de Unity, la línea de tiempo de la prueba).</summary>
        public Action<string> AlRegistrar;

        /// <summary>Por qué calla ahora («hueco», «cazador», «niebla», «vuelta») o null si no calla.</summary>
        public string Callada { get; private set; }

        public NucleoVida(ConfigSonidoVida cfg, int semilla)
        {
            Config = cfg ?? new ConfigSonidoVida();
            azar = new Random(semilla);
        }

        public double Azar() { return azar.NextDouble(); }

        double Intervalo(ContextoVida c)
        {
            double m;
            switch (c.hora)
            {
                case "manana": m = Config.multManana; break;
                case "dia": m = Config.multDia; break;
                case "noche": m = Config.multNoche; break;
                case "madrugada": m = Config.multMadrugada; break;
                default: m = Config.multTarde; break;
            }
            if (c.dentro) m *= Config.multIntervaloDentro;
            return (Config.intervaloMin + (Config.intervaloMax - Config.intervaloMin) * azar.NextDouble()) * Math.Max(0.2, m);
        }

        /// <summary>¿Calla la vida ahora por algo de fuera? (hueco, cazador). La niebla va aparte.</summary>
        static string Causa(ContextoVida c)
        {
            if (c.enHueco) return "hueco";
            if (c.cazaCerca) return "cazador";
            return null;
        }

        /// <summary>Lo que podría sonar ahora mismo (sin contar el turno ni el silencio).</summary>
        public List<SonidoVida> Candidatos(ContextoVida c, double t)
        {
            var l = new List<SonidoVida>();
            if (c == null || string.IsNullOrEmpty(c.lugar) || Config.sonidos == null) return l;
            bool nieblaAlta = c.niebla >= Config.nieblaCalla;
            foreach (var s in Config.sonidos)
            {
                if (s == null || string.IsNullOrEmpty(s.id) || s.peso <= 0f) continue;
                if (s.lugares == null || !s.lugares.Contains(c.lugar)) continue;
                if (s.horas != null && s.horas.Count > 0 && !s.horas.Contains(c.hora)) continue;
                if (c.dia < s.diaMin) continue;
                if (nieblaAlta && !s.conNieblaAlta) continue;
                if (!nieblaAlta && s.soloNieblaAlta) continue;
                if (s.id == ultimoId) continue;                                   // nunca dos iguales seguidos
                double u;
                if (ultimaVez.TryGetValue(s.id, out u) && t - u < s.memoria) continue;
                if (s.unaVezPorPartida && UnaVezHecha != null && UnaVezHecha(s.id)) continue;
                if (TieneClips != null && !TieneClips(s)) continue;
                l.Add(s);
            }
            return l;
        }

        /// <summary>
        /// Llamar a menudo (cada fotograma o cada cuarto de segundo). Devuelve el sonido que toca ahora, o null.
        /// </summary>
        public SonidoElegido Actualizar(double t, ContextoVida c)
        {
            if (c == null || string.IsNullOrEmpty(c.lugar)) { Callada = null; return null; }
            if (proximo < 0) proximo = t + Config.esperaInicial;
            if (c.enNegro) { if (proximo < t + 3) proximo = t + 3; return null; }

            // 1. Lo que la calla: hueco y cazador. Mientras dure, nada; cuando se va, tarda en volver.
            string causa = Causa(c);
            bool nieblaAlta = c.niebla >= Config.nieblaCalla;
            // La niebla que baja de 3 cuenta como algo que se va: la vida no vuelve en el acto.
            if (nieblaAltaAntes && !nieblaAlta) callabaAntes = true;
            nieblaAltaAntes = nieblaAlta;
            bool calla = causa != null;
            if (calla)
            {
                if (Callada != causa) Registrar(t, "calla", "· " + causa);
                Callada = causa;
                callabaAntes = true;
                return null;
            }
            if (callabaAntes)
            {
                callabaAntes = false;
                vuelveEn = t + Config.vueltaMin + (Config.vueltaMax - Config.vueltaMin) * azar.NextDouble();
                Callada = "vuelta";
                Registrar(t, "espera", "· la vida vuelve en " + (vuelveEn - t).ToString("0") + " s");
            }
            if (t < vuelveEn) { Callada = "vuelta"; return null; }
            // La niebla alta no corta de golpe lo que había (no es un susto): simplemente ya no se elige nada salvo lo suyo.
            Callada = nieblaAlta ? "niebla" : null;
            if (t < silencioHasta) return null;
            if (t < proximo) return null;

            proximo = t + Intervalo(c);
            if (nieblaAlta && azar.NextDouble() < Config.saltarNieblaAlta) { Registrar(t, "nada", "· niebla " + c.niebla + ": el turno se queda en nada"); return null; }
            var cand = Candidatos(c, t);
            if (cand.Count == 0) return null;
            double total = 0;
            foreach (var s in cand) total += s.peso;
            double r = azar.NextDouble() * total;
            SonidoVida elegido = cand[cand.Count - 1];
            foreach (var s in cand) { r -= s.peso; if (r <= 0) { elegido = s; break; } }
            return Preparar(elegido, t, c);
        }

        SonidoElegido Preparar(SonidoVida s, double t, ContextoVida c)
        {
            var e = new SonidoElegido { sonido = s };
            int vmin = Math.Max(1, (int)Math.Round(s.veces.min)), vmax = Math.Max(vmin, (int)Math.Round(s.veces.max));
            e.veces = Math.Min(8, vmin + azar.Next(vmax - vmin + 1));
            float d = 0f;
            for (int i = 0; i < e.veces; i++) { e.demoras.Add(d); d += s.cada.En(azar.NextDouble()); }
            e.distancia = s.distancia.En(azar.NextDouble());
            e.angulo = (float)(azar.NextDouble() * Math.PI * 2.0);
            e.altura = s.altura.En(azar.NextDouble());
            e.rumbo = (float)(azar.NextDouble() * Math.PI * 2.0);
            e.paso = s.paso;
            e.volumen = s.volumen.En(azar.NextDouble());
            e.tono = s.tono.En(azar.NextDouble());
            ultimoId = s.id;
            ultimaVez[s.id] = t;
            if (s.unaVezPorPartida && ApuntarUnaVez != null) ApuntarUnaVez(s.id);
            float tras = s.silencioTras != null ? s.silencioTras.En(azar.NextDouble()) : 0f;
            if (tras > 0f)
            {
                silencioHasta = t + d + tras;
                if (proximo < silencioHasta) proximo = silencioHasta;
            }
            Registrar(t, "suena", s.id + " · " + c.lugar + ", " + c.hora + ", niebla " + c.niebla + (c.dentro ? ", desde dentro" : "")
                                  + " · " + e.veces + "× a " + e.distancia.ToString("0") + " m");
            return e;
        }

        /// <summary>Para las pruebas en el editor: el siguiente turno, ya.</summary>
        public void Adelantar(double t) { proximo = t; vuelveEn = -1; silencioHasta = -1; }

        void Registrar(double t, string que, string texto)
        {
            if (AlRegistrar == null) return;
            int s = (int)t;
            AlRegistrar(string.Format("{0:00}:{1:00}  {2,-7} {3}", s / 60, s % 60, que, texto));
        }
    }
}
