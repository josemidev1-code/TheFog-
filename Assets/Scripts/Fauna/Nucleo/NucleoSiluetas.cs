using System;
using System.Collections.Generic;

namespace TheFog.Fauna
{
    /// <summary>Un punto o una dirección en el suelo (x, z del mundo). Sin Unity, para poder probarlo fuera.</summary>
    public struct P2
    {
        public float x, z;
        public P2(float x, float z) { this.x = x; this.z = z; }
        public static P2 operator +(P2 a, P2 b) { return new P2(a.x + b.x, a.z + b.z); }
        public static P2 operator -(P2 a, P2 b) { return new P2(a.x - b.x, a.z - b.z); }
        public static P2 operator *(P2 a, float k) { return new P2(a.x * k, a.z * k); }
        public float Largo { get { return (float)Math.Sqrt(x * x + z * z); } }
        public P2 Unidad { get { float l = Largo; return l > 1e-5f ? new P2(x / l, z / l) : new P2(0f, 1f); } }
        /// <summary>Girada 90° a la izquierda (vista desde arriba).</summary>
        public P2 Perpendicular { get { return new P2(-z, x); } }
        public static float Punto(P2 a, P2 b) { return a.x * b.x + a.z * b.z; }
        public static P2 DesdeAngulo(double a) { return new P2((float)Math.Cos(a), (float)Math.Sin(a)); }
        public override string ToString() { return "(" + x.ToString("0.0") + ", " + z.ToString("0.0") + ")"; }
    }

    /// <summary>Lo que el planificador de sombras necesita saber del momento.</summary>
    public class ContextoSiluetas
    {
        /// <summary>cabana (el claro, la linde, el sendero de la cabaña) o bosque; otro valor = aquí no salen.</summary>
        public string lugar = "";
        public string hora = "tarde";
        public int niebla;
        public int dia;
        /// <summary>Daniel está al aire libre (desde dentro no se tiran apariciones: la ventana va aparte).</summary>
        public bool fuera;
        /// <summary>Daniel anda (los cuervos salen «cuando Daniel pasa»).</summary>
        public bool andando;
        public bool cazaCerca, enHueco, enNegro;
        /// <summary>Semilla de la partida (sin motor, una fija).</summary>
        public int semilla;
    }

    /// <summary>Una aparición decidida: qué animal, cuántos, si es la ambigua, y la semilla de su comportamiento.</summary>
    public class AparicionPlaneada
    {
        public AnimalSilueta animal;
        public bool ambigua;
        public int cuantos;
        public float distancia;
        public int semilla;
        public override string ToString() { return (ambigua ? "¿" + animal.id + "?" : animal.id) + (cuantos > 1 ? " ×" + cuantos : "") + " a " + distancia.ToString("0") + " m"; }
    }

    /// <summary>
    /// Hilo fauna (FAUNA.md, apartado 2): cuándo se ve una sombra de animal y cuál. Poca frecuencia y por semilla (la misma
    /// partida, en la misma fase, saca la misma serie). Solo fuera, en el bosque, el claro y el sendero, dentro de la niebla
    /// (niebla 1–2 para los animales de verdad). Desde el viernes, de noche y con niebla, a veces sale la silueta ambigua: la
    /// que mira dos segundos y no salta. Con niebla más alta, los animales ya no salen; la ambigua, sí.
    /// Nada sale si un cazador caza cerca ni durante un hueco del director de silencio. C# puro: lo prueba tools/fauna.
    /// </summary>
    public class PlanSiluetas
    {
        public readonly ConfigSiluetas Config;
        Random azar;
        string claveFase;
        double proximo = -1;

        public Func<string, bool> UnaVezHecha;
        public Action<string> ApuntarUnaVez;
        public Action<string> AlRegistrar;

        public PlanSiluetas(ConfigSiluetas cfg) { Config = cfg ?? new ConfigSiluetas(); }

        static int Hora(string h)
        {
            switch (h) { case "manana": return 1; case "dia": return 2; case "tarde": return 3; case "noche": return 4; case "madrugada": return 5; default: return 0; }
        }

        /// <summary>¿Puede salir aquí la ambigua?</summary>
        public bool AmbiguaPosible(ContextoSiluetas c)
        {
            return c.dia >= Config.ambiguaDiaMin && Config.ambiguaHoras.Contains(c.hora) && c.niebla >= Config.ambiguaNieblaMin;
        }

        /// <summary>Los animales de verdad que pueden salir ahora.</summary>
        public List<AnimalSilueta> Candidatos(ContextoSiluetas c)
        {
            var l = new List<AnimalSilueta>();
            if (c.niebla < Config.nieblaMin || c.niebla > Config.nieblaMax) return l;
            foreach (var a in Config.animales)
            {
                if (a == null || a.peso <= 0f) continue;
                if (!a.lugares.Contains(c.lugar) || !a.horas.Contains(c.hora) || c.dia < a.diaMin) continue;
                if (a.comportamiento == "bandada" && !c.andando) continue;
                if (a.unaVezPorPartida && UnaVezHecha != null && UnaVezHecha("silueta_" + a.id)) continue;
                l.Add(a);
            }
            return l;
        }

        /// <summary>Llamar a menudo. Devuelve una aparición cuando toca, o null.</summary>
        public AparicionPlaneada Actualizar(double t, ContextoSiluetas c)
        {
            if (!Config.activas || c == null) return null;
            string clave = c.semilla + ":" + c.dia + ":" + c.hora;
            if (clave != claveFase)
            {
                claveFase = clave;
                azar = new Random(unchecked(c.semilla * 7919 + c.dia * 131 + Hora(c.hora) * 17 + 5));
                if (proximo < 0) proximo = t + Config.esperaInicial;
            }
            bool sitio = c.lugar == "cabana" || c.lugar == "bosque";
            if (!sitio || !c.fuera || c.enNegro || c.enHueco || c.cazaCerca) { if (proximo < t + 10) proximo = t + 10; return null; }
            if (t < proximo) return null;
            proximo = t + Config.intervaloMin + (Config.intervaloMax - Config.intervaloMin) * azar.NextDouble();
            double tirada = azar.NextDouble();
            bool ambiguaPosible = AmbiguaPosible(c);
            var cand = Candidatos(c);
            if (cand.Count == 0 && !ambiguaPosible) return null;
            if (tirada >= Config.probAparicion) { Registrar(t, "· la tirada no saca nada"); return null; }

            var ap = new AparicionPlaneada { semilla = azar.Next() };
            // La ambigua sale «a veces»: con probAmbigua, también cuando ya no hay animales de verdad (niebla alta).
            bool ambigua = ambiguaPosible && azar.NextDouble() < Config.probAmbigua;
            if (!ambigua && cand.Count == 0) { Registrar(t, "· nada: con esta niebla ya no hay animales"); return null; }
            if (ambigua)
            {
                ap.animal = Config.animales.Find(a => a != null && a.comportamiento == "mira_y_salta");
                if (ap.animal == null) return null;
                ap.ambigua = true;
                ap.cuantos = 1;
            }
            else
            {
                double total = 0;
                foreach (var a in cand) total += a.peso;
                double r = azar.NextDouble() * total;
                ap.animal = cand[cand.Count - 1];
                foreach (var a in cand) { r -= a.peso; if (r <= 0) { ap.animal = a; break; } }
                int cmin = Math.Max(1, (int)Math.Round(ap.animal.cuantos.min)), cmax = Math.Max(cmin, (int)Math.Round(ap.animal.cuantos.max));
                ap.cuantos = cmin + azar.Next(cmax - cmin + 1);
                if (ap.animal.unaVezPorPartida && ApuntarUnaVez != null) ApuntarUnaVez("silueta_" + ap.animal.id);
            }
            ap.distancia = Math.Max(Config.distanciaMinima + 3f, ap.animal.distancia.En(azar.NextDouble()));
            Registrar(t, "sale " + ap + " · " + c.lugar + ", " + c.hora + ", niebla " + c.niebla + ", día " + c.dia);
            return ap;
        }

        /// <summary>Para las pruebas en el editor: la siguiente tirada, ya.</summary>
        public void Adelantar(double t) { proximo = t; }

        void Registrar(double t, string texto)
        {
            if (AlRegistrar == null) return;
            int s = (int)t;
            AlRegistrar(string.Format("{0:00}:{1:00}  sombra  {2}", s / 60, s % 60, texto));
        }
    }

    public enum EstadoSilueta { Anda, Para, Mira, Queda, Hace, Huye, Desvanece, Fin }

    /// <summary>
    /// El comportamiento de una sombra, en el suelo (x, z). Sin Unity: recibe dónde está Daniel y si la está viendo, y dice
    /// dónde está la sombra, qué postura enseña, cuánto se ve y qué sonido suelta. Reglas duras, comprobadas en la prueba:
    ///   · nunca se mueve hacia Daniel (su paso nunca le acerca);
    ///   · por debajo de distanciaMinima no se ve (se desvanece en los 3 m de antes);
    ///   · si Daniel va hacia ella o se acerca a distanciaHuida, se va o se pierde en la niebla.
    /// La ambigua: mira dos segundos y no salta; se queda. Cuando Daniel aparta la vista (o se acerca, o pasa el rato), ya
    /// no está. Sin sonido. Nunca ataca ni hace daño.
    /// </summary>
    public class MaquinaSilueta
    {
        public readonly AnimalSilueta Animal;
        public readonly bool Ambigua;
        readonly ConfigSiluetas cfg;
        readonly Random azar;

        public EstadoSilueta Estado { get; private set; }
        public P2 Posicion { get; private set; }
        /// <summary>Hacia dónde mira o avanza (para dar la vuelta a la textura: de perfil a un lado o al otro).</summary>
        public P2 Rumbo { get; private set; }
        public int Postura { get; private set; }
        /// <summary>0–1: lo que se ve (desvanecerse en la niebla, distancia mínima).</summary>
        public float Alfa { get; private set; }
        /// <summary>Metros sobre su suelo (el búho en su rama, los cuervos que suben).</summary>
        public float Altura { get; private set; }
        public float Tiempo { get; private set; }
        public bool Terminada { get { return Estado == EstadoSilueta.Fin; } }

        /// <summary>Sonido que hay que soltar en este paso (id de sonidos de vida), o null. Se vacía en cada paso.</summary>
        public string SonidoAhora { get; private set; }
        /// <summary>true en el paso en que la ambigua empieza a mirar: VidaDelLugar pide el hueco al director de silencio.</summary>
        public bool HuecoAhora { get; private set; }

        float tEstado, durEstado, tSonido = 1.2f, alfaEstado = 1f, alfaEntrada;
        float lado;                 // +1 / −1: por dónde cruza
        float ultimaDistancia = -1f;
        float sinVer;
        bool visto;

        public MaquinaSilueta(AnimalSilueta a, bool ambigua, ConfigSiluetas c, P2 donde, P2 daniel, int semilla, float alturaInicial = 0f)
        {
            Animal = a; Ambigua = ambigua; cfg = c ?? new ConfigSiluetas();
            azar = new Random(semilla);
            Posicion = donde;
            Altura = alturaInicial;
            lado = azar.NextDouble() < 0.5 ? -1f : 1f;
            P2 haciaDaniel = (daniel - donde).Unidad;
            Rumbo = haciaDaniel.Perpendicular * lado;
            switch (a.comportamiento)
            {
                case "mira_y_salta": Ir(EstadoSilueta.Anda, R(3f, 6f)); break;
                case "cruza": Ir(EstadoSilueta.Anda, R(3f, 5f)); break;
                case "hoza": Ir(EstadoSilueta.Hace, R(7f, 15f)); break;
                case "loma": Rumbo = haciaDaniel; Ir(EstadoSilueta.Hace, R(5f, 9f)); break;
                case "rama": Ir(EstadoSilueta.Hace, R(12f, 22f)); SonidoAhora = a.sonido; break;
                case "bandada": Rumbo = (donde - daniel).Unidad; Ir(EstadoSilueta.Huye, R(4f, 6f)); SonidoAhora = a.sonido; break;
                default: Ir(EstadoSilueta.Hace, 6f); break;
            }
        }

        float R(float a, float b) { return a + (b - a) * (float)azar.NextDouble(); }

        void Ir(EstadoSilueta e, float dur)
        {
            Estado = e; tEstado = 0f; durEstado = dur;
        }

        /// <summary>Un paso. daniel = dónde está Daniel; loVe = la sombra está en su campo de visión y sin tapar.</summary>
        public void Paso(float dt, P2 daniel, bool loVe)
        {
            SonidoAhora = Tiempo == 0f ? SonidoAhora : null;
            HuecoAhora = false;
            if (Terminada) return;
            if (dt <= 0f) return;
            Tiempo += dt; tEstado += dt;
            P2 desdeDaniel = Posicion - daniel;
            float dist = desdeDaniel.Largo;
            float acerca = ultimaDistancia < 0f ? 0f : (ultimaDistancia - dist) / dt;     // > 0 si Daniel se acerca
            ultimaDistancia = dist;
            if (loVe) { visto = true; sinVer = 0f; } else sinVer += dt;

            // Entra despacio en la niebla (no «aparece»).
            alfaEntrada = Math.Min(1f, alfaEntrada + dt / 1.5f);

            // Daniel va hacia ella o se acerca demasiado: se va.
            bool amenaza = dist < cfg.distanciaHuida || acerca > cfg.acercamientoHuida;
            if (amenaza && Estado != EstadoSilueta.Huye && Estado != EstadoSilueta.Desvanece) Asustarse(loVe);

            P2 lejos = desdeDaniel.Unidad;
            float vel = 0f;
            P2 dir = Rumbo;
            switch (Estado)
            {
                case EstadoSilueta.Anda:
                {
                    // Cruza de lado, siempre con un poco de alejarse: nunca se acerca.
                    dir = (lejos.Perpendicular * lado + lejos * 0.25f).Unidad;
                    vel = Animal.comportamiento == "cruza" ? Animal.velocidadHuida * 0.8f : Animal.velocidad;
                    Postura = Alterna(Animal.comportamiento == "cruza" ? 0.13f : 0.45f, 0, 1);
                    if (tEstado >= durEstado)
                    {
                        if (Animal.comportamiento == "cruza") Ir(EstadoSilueta.Desvanece, 0.9f);
                        else Ir(EstadoSilueta.Para, R(0.5f, 0.9f));
                    }
                    break;
                }
                case EstadoSilueta.Para:
                    Postura = 2;                               // se para, levanta la cabeza
                    if (tEstado >= durEstado) { Ir(EstadoSilueta.Mira, cfg.mirada.En(azar.NextDouble())); if (Ambigua) HuecoAhora = true; }
                    break;
                case EstadoSilueta.Mira:
                    Postura = 2;                               // mira a Daniel dos segundos, quieta
                    dir = lejos * -1f;
                    if (tEstado >= durEstado)
                    {
                        if (Ambigua) Ir(EstadoSilueta.Queda, cfg.ambiguaQueda.En(azar.NextDouble()));
                        else { SonidoAhora = Animal.sonidoHuida; Ir(EstadoSilueta.Huye, R(1.4f, 2f)); }
                    }
                    break;
                case EstadoSilueta.Queda:
                    // No salta. Se queda. Cuando Daniel aparta la vista, ya no está; si la mira todo el rato, se la come la niebla.
                    Postura = 2;
                    dir = lejos * -1f;
                    if (visto && sinVer > 0.25f) { alfaEstado = 0f; Ir(EstadoSilueta.Fin, 0f); }
                    else if (tEstado >= durEstado) Ir(EstadoSilueta.Desvanece, 2.5f);
                    break;
                case EstadoSilueta.Hace:
                    switch (Animal.comportamiento)
                    {
                        case "hoza":
                            Postura = Alterna(0.9f, 0, 1);
                            tSonido -= dt;
                            if (tSonido <= 0f) { tSonido = R(3.5f, 7f); SonidoAhora = Animal.sonido; }
                            if (tEstado >= durEstado) { SonidoAhora = Animal.sonidoHuida; Ir(EstadoSilueta.Huye, R(2f, 3f)); }
                            break;
                        case "loma":
                            Postura = tEstado < durEstado * 0.6f ? 0 : 1;   // quieto mirando; luego gira la cabeza
                            dir = lejos * -1f;
                            if (tEstado >= durEstado) Ir(EstadoSilueta.Huye, R(3f, 4.5f));
                            break;
                        case "rama":
                            Postura = ((int)(tEstado / 2.6f)) % 3 == 1 ? 1 : 0;   // gira la cabeza de vez en cuando
                            if (tEstado >= durEstado) Ir(EstadoSilueta.Desvanece, 2f);
                            break;
                        default:
                            if (tEstado >= durEstado) Ir(EstadoSilueta.Desvanece, 1.5f);
                            break;
                    }
                    break;
                case EstadoSilueta.Huye:
                {
                    // Se aleja: salta al bosque, trota, se va por la loma, la bandada sube. Siempre de espaldas a Daniel.
                    dir = Animal.comportamiento == "bandada" ? Rumbo : (lejos + lejos.Perpendicular * (lado * 0.6f)).Unidad;
                    vel = Animal.comportamiento == "loma" ? Animal.velocidad : Animal.velocidadHuida;
                    Postura = Animal.comportamiento == "bandada" ? Alterna(0.12f, 0, 1)
                            : Animal.comportamiento == "loma" ? Alterna(0.5f, 2, 3)
                            : Animal.comportamiento == "rama" ? 0
                            : Animal.comportamiento == "mira_y_salta" ? Alterna(0.32f, 3, 1)
                            : Alterna(0.2f, 2, 3);
                    if (Animal.comportamiento == "bandada") Altura += dt * 2.2f;
                    alfaEstado = Math.Max(0f, 1f - tEstado / Math.Max(0.3f, durEstado));
                    if (tEstado >= durEstado) Ir(EstadoSilueta.Fin, 0f);
                    break;
                }
                case EstadoSilueta.Desvanece:
                    alfaEstado = Math.Max(0f, 1f - tEstado / Math.Max(0.3f, durEstado));
                    if (Animal.comportamiento == "cruza") { dir = (lejos.Perpendicular * lado + lejos * 0.25f).Unidad; vel = Animal.velocidadHuida * 0.8f; Postura = Alterna(0.13f, 0, 1); }
                    if (tEstado >= durEstado) Ir(EstadoSilueta.Fin, 0f);
                    break;
            }
            // Regla dura: el paso nunca acerca a Daniel.
            if (vel > 0f)
            {
                if (P2.Punto(dir, lejos) < 0f) dir = (dir - lejos * P2.Punto(dir, lejos)).Unidad;
                Posicion = Posicion + dir * (vel * dt);
                Rumbo = dir;
            }
            else if (Estado == EstadoSilueta.Mira || Estado == EstadoSilueta.Queda || Animal.comportamiento == "loma") Rumbo = dir;
            // Nunca se ve por debajo de la distancia mínima: se desvanece en los 3 m de antes.
            float dNueva = (Posicion - daniel).Largo;
            float alfaDist = Clamp01((dNueva - cfg.distanciaMinima) / 3f);
            Alfa = Terminada ? 0f : alfaEntrada * alfaEstado * alfaDist;
        }

        /// <summary>Que se vaya ya (un cazador caza cerca, Daniel entra en casa). La ambigua no: esa se va sola.</summary>
        public void Irse()
        {
            if (Terminada || Ambigua || Estado == EstadoSilueta.Huye || Estado == EstadoSilueta.Desvanece) return;
            Asustarse(true);
        }

        void Asustarse(bool loVe)
        {
            switch (Animal.comportamiento)
            {
                case "mira_y_salta":
                    if (Ambigua)
                    {
                        // La ambigua no huye: si Daniel va hacia ella, ya no está (de golpe si no la mira; si la mira, la niebla).
                        if (!loVe) { alfaEstado = 0f; Ir(EstadoSilueta.Fin, 0f); }
                        else Ir(EstadoSilueta.Desvanece, 1.2f);
                        return;
                    }
                    SonidoAhora = Animal.sonidoHuida; Ir(EstadoSilueta.Huye, R(1.3f, 1.8f)); return;
                case "hoza": SonidoAhora = Animal.sonidoHuida; Ir(EstadoSilueta.Huye, R(1.8f, 2.6f)); return;
                case "rama": Ir(EstadoSilueta.Desvanece, 1.2f); return;
                case "bandada": return;                       // ya se va
                case "cruza": Ir(EstadoSilueta.Desvanece, 0.8f); return;
                default: Ir(EstadoSilueta.Huye, R(2f, 3f)); return;
            }
        }

        int Alterna(float cada, int a, int b) { return ((int)(tEstado / Math.Max(0.05f, cada))) % 2 == 0 ? a : b; }

        static float Clamp01(float v) { return v < 0f ? 0f : v > 1f ? 1f : v; }
    }
}
