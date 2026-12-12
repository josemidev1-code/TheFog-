using System;
using System.Collections.Generic;

namespace TheFog.Menu
{
    /// <summary>Hilo menú 2: un sonido del ambiente del menú (lista «escritorio.ambiente.sonidos» de menu.json).</summary>
    [Serializable]
    public class SonidoAmbiente
    {
        public string id = "";
        /// <summary>Recursos de Resources/ (se elige uno al azar). Vacío o sin cargar: el generado por código «sintetico».</summary>
        public string[] recursos = new string[0];
        public string sintetico = "";
        public float volumen = 0.03f;
        /// <summary>Frase en bucle (el reloj, la lluvia): dura entre duracionMin y duracionMax. Si no, suena una vez entero.</summary>
        public bool frase;
        public float duracionMin = 0f, duracionMax = 0f;
        /// <summary>Segundos mínimos antes de que vuelva a sonar este mismo.</summary>
        public float cadaMin = 60f;
        /// <summary>Peso al elegir el siguiente (0: solo cuando lo pide otra cosa, como el cigarro con el humo).</summary>
        public float peso = 1f;
    }

    /// <summary>Hilo menú 2: el reparto del ambiente (bloque «escritorio.ambiente» de menu.json).</summary>
    [Serializable]
    public class DatosAmbiente
    {
        /// <summary>Silencio antes del primer sonido, tras encenderse el tubo.</summary>
        public float primeroTras = 12f;
        /// <summary>Hueco de silencio entre un sonido y el siguiente.</summary>
        public float huecoMin = 9f, huecoMax = 26f;
        /// <summary>Cada 3–5 sonidos, un rato casi en silencio (solo el siseo del monitor y el ventilador).</summary>
        public int descansoCadaMin = 3, descansoCadaMax = 5;
        public float descansoMin = 40f, descansoMax = 80f;
        public List<SonidoAmbiente> sonidos = new List<SonidoAmbiente>();
    }

    /// <summary>
    /// Hilo menú 2: cuándo suena cada cosa del ambiente del menú (sin Unity: se prueba en tools/menu/PruebaGuardado).
    /// Petición de Josemi: todo muy bajo y repartido para que no canse; nunca dos a la vez, nunca el mismo seguido, y ratos
    /// casi en silencio. Mientras pasa el hilo de niebla no empieza ninguno (la niebla trae su soplo); el cigarro se pide
    /// desde fuera cuando sube el humo, y cuenta como uno más.
    /// </summary>
    public class AmbienteEscritorio
    {
        readonly DatosAmbiente d;
        readonly Random azar;
        readonly Dictionary<string, float> ultimaVez = new Dictionary<string, float>();
        string ultimo = "";
        float ocupadoHasta = -1f, proximo;
        int desdeDescanso, tocaDescanso;

        public AmbienteEscritorio(DatosAmbiente datos, int semilla, float ahora)
        {
            d = datos ?? new DatosAmbiente();
            azar = new Random(semilla);
            proximo = ahora + d.primeroTras;
            tocaDescanso = NuevoDescanso();
        }

        int NuevoDescanso() { return Math.Max(1, d.descansoCadaMin + azar.Next(Math.Max(1, d.descansoCadaMax - d.descansoCadaMin + 1))); }
        float Entre(float a, float b) { if (b < a) { var x = a; a = b; b = x; } return a + (float)azar.NextDouble() * (b - a); }

        public bool Ocupado(float t) { return t < ocupadoHasta; }

        /// <summary>
        /// Lo llama el menú cada fotograma. Devuelve el sonido que empieza ahora (o null) y cuánto dura (en las frases, el
        /// azar; en los sueltos, lo que diga «largo» del recurso elegido). bloqueado: no empezar nada (el hilo de niebla).
        /// </summary>
        public SonidoAmbiente Actualizar(float t, bool bloqueado, Func<SonidoAmbiente, float> largo, out float duracion)
        {
            duracion = 0f;
            if (bloqueado || t < ocupadoHasta || t < proximo || d.sonidos == null) return null;
            // Los que pueden sonar: con peso, no el último y no antes de su cadaMin.
            float total = 0f;
            foreach (var s in d.sonidos) if (Puede(s, t)) total += s.peso;
            if (total <= 0f) { proximo = t + 3f; return null; }
            float r = (float)azar.NextDouble() * total;
            SonidoAmbiente elegido = null;
            foreach (var s in d.sonidos)
            {
                if (!Puede(s, t)) continue;
                elegido = s;
                r -= s.peso;
                if (r <= 0f) break;
            }
            if (elegido == null) return null;
            duracion = elegido.frase ? Entre(elegido.duracionMin, elegido.duracionMax) : Math.Max(0.1f, largo != null ? largo(elegido) : 1f);
            Empezar(elegido, t, duracion);
            return elegido;
        }

        bool Puede(SonidoAmbiente s, float t)
        {
            if (s == null || s.peso <= 0f || s.id == ultimo) return false;
            float u;
            return !ultimaVez.TryGetValue(s.id, out u) || t - u >= s.cadaMin;
        }

        /// <summary>Pedir uno concreto (el cigarro con el humo). Solo si no suena otro, no fue el último y pasó su cadaMin.</summary>
        public bool Pedir(string id, float t, float duracion)
        {
            if (t < ocupadoHasta || id == ultimo || d.sonidos == null) return false;
            foreach (var s in d.sonidos)
            {
                if (s == null || s.id != id) continue;
                float u;
                if (ultimaVez.TryGetValue(id, out u) && t - u < s.cadaMin) return false;
                Empezar(s, t, duracion);
                return true;
            }
            return false;
        }

        public SonidoAmbiente Buscar(string id)
        {
            if (d.sonidos != null) foreach (var s in d.sonidos) if (s != null && s.id == id) return s;
            return null;
        }

        void Empezar(SonidoAmbiente s, float t, float duracion)
        {
            ultimo = s.id;
            ultimaVez[s.id] = t;
            ocupadoHasta = t + duracion;
            desdeDescanso++;
            float hueco = Entre(d.huecoMin, d.huecoMax);
            if (desdeDescanso >= tocaDescanso) { hueco = Entre(d.descansoMin, d.descansoMax); desdeDescanso = 0; tocaDescanso = NuevoDescanso(); }
            proximo = ocupadoHasta + hueco;
        }
    }
}
