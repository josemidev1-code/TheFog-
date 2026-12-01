using System;
using UnityEngine;

namespace TheFog.Menu
{
    /// <summary>
    /// Hilo menú 2: lo que suena en el escritorio, bajo y seco. Teclas al moverse, al aceptar (con el pitido del altavoz
    /// interno) y al volver; el tubo que se enciende con un chasquido de estática al entrar; de fondo, el siseo del monitor y
    /// un ventilador lejano; y el chasquido eléctrico de la lámpara cuando falla. Lo que no está en Resources se genera aquí
    /// (AudioClip.Create, semilla fija). El menú no tiene director de silencio (solo existe en las escenas de juego), así
    /// que nada de esto cuenta como ambiente inquietante.
    /// </summary>
    public class SonidoEscritorio
    {
        const int Frecuencia = 44100;
        readonly DatosSonidosEscritorio d;
        readonly AudioSource efectos, siseo, ventilador;
        AudioClip tecla, teclaFirme, pitido, tubo, estatica, chasquido;
        bool fondoEncendido;
        float tFondo;

        public SonidoEscritorio(GameObject dueno, DatosSonidosEscritorio datos)
        {
            d = datos ?? new DatosSonidosEscritorio();
            efectos = Fuente(dueno, false);
            siseo = Fuente(dueno, true);
            ventilador = Fuente(dueno, true);
            var azar = new System.Random(1987);
            tecla = Cargar(d.teclaRecurso) ?? Tecla(azar, false);
            teclaFirme = Cargar(d.teclaFirmeRecurso) ?? Tecla(azar, true);
            pitido = Cargar(d.pitidoRecurso) ?? Pitido(d.pitidoFrecuencia, d.pitidoDuracion);
            tubo = Cargar(d.tuboRecurso) ?? Tubo(azar);
            estatica = Cargar(d.estaticaRecurso) ?? Estatica(azar, 0.22f, "Estática del tubo");
            chasquido = Cargar(d.chasquidoRecurso) ?? Chasquido(azar);
            siseo.clip = Cargar(d.siseoRecurso) ?? Siseo(azar);
            ventilador.clip = Cargar(d.ventiladorRecurso) ?? Ventilador(azar);
        }

        static AudioSource Fuente(GameObject go, bool bucle)
        {
            var f = go.AddComponent<AudioSource>();
            f.playOnAwake = false; f.loop = bucle; f.spatialBlend = 0f; f.volume = 0f; f.bypassReverbZones = true; f.priority = 64;
            return f;
        }

        static AudioClip Cargar(string recurso)
        {
            if (string.IsNullOrEmpty(recurso)) return null;
            try { return Resources.Load<AudioClip>(recurso); } catch (Exception) { return null; }
        }

        // ------------------------------------------------------------ Qué suena

        public void Mover() { Uno(tecla, d.teclaVolumen, 1f); }
        public void Aceptar() { Uno(teclaFirme, d.teclaFirmeVolumen, 1f); Uno(pitido, d.pitidoVolumen, 1f); }
        public void Volver() { Uno(tecla, d.teclaFirmeVolumen * 0.85f, d.volverTono); }
        public void Lampara(float volumen) { Uno(chasquido, volumen, 0.9f + (float)new System.Random(Environment.TickCount).NextDouble() * 0.2f); }

        /// <summary>Al entrar al menú: el tubo se enciende con un chasquido de estática, y empieza el fondo.</summary>
        public void Encender()
        {
            Uno(tubo, d.tuboVolumen, 1f);
            Uno(estatica, d.estaticaVolumen, 1f);
            fondoEncendido = true;
            tFondo = 0f;
            if (siseo.clip != null && !siseo.isPlaying) siseo.Play();
            if (ventilador.clip != null && !ventilador.isPlaying) { ventilador.timeSamples = 0; ventilador.Play(); }
        }

        /// <summary>Al empezar partida: el fondo se apaga con la música.</summary>
        public void Apagar() { fondoEncendido = false; }

        public void Actualizar()
        {
            float dt = Time.unscaledDeltaTime;
            tFondo += dt;
            float k = fondoEncendido ? Mathf.Clamp01(tFondo / Mathf.Max(0.1f, d.fondoFundido)) : 0f;
            float paso = dt / 0.8f;
            siseo.volume = Mathf.MoveTowards(siseo.volume, d.siseoVolumen * k, paso * Mathf.Max(0.001f, d.siseoVolumen));
            ventilador.volume = Mathf.MoveTowards(ventilador.volume, d.ventiladorVolumen * k, paso * Mathf.Max(0.001f, d.ventiladorVolumen));
        }

        void Uno(AudioClip c, float volumen, float tono)
        {
            if (c == null || efectos == null || volumen <= 0f) return;
            if (Mathf.Abs(tono - 1f) < 0.001f) { efectos.PlayOneShot(c, volumen); return; }
            // Con otro tono: una fuente de usar y tirar (PlayOneShot no cambia el tono).
            var f = efectos.gameObject.AddComponent<AudioSource>();
            f.playOnAwake = false; f.spatialBlend = 0f; f.bypassReverbZones = true; f.clip = c; f.pitch = tono; f.volume = volumen;
            f.Play();
            UnityEngine.Object.Destroy(f, c.length / Mathf.Max(0.1f, tono) + 0.1f);
        }

        // ------------------------------------------------------------ Generados (semilla fija, sin archivos)

        static AudioClip Hacer(string nombre, float[] m, bool bucle)
        {
            var c = AudioClip.Create(nombre, m.Length, 1, Frecuencia, false);
            if (c == null) return null;
            c.SetData(m, 0);
            return c;
        }

        static float Ruido(System.Random r) { return (float)(r.NextDouble() * 2.0 - 1.0); }

        /// <summary>Provisional: una tecla de teclado mecánico de los 80 (apuntada como pendiente de grabación real).</summary>
        static AudioClip Tecla(System.Random r, bool firme)
        {
            int n = (int)(Frecuencia * (firme ? 0.07f : 0.045f));
            var m = new float[n];
            float prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                float ruido = Ruido(r); float agudo = ruido - prev; prev = ruido;          // ruido con el grave quitado: el plástico
                float golpe = agudo * Mathf.Exp(-t / 0.0035f) * 0.6f + Mathf.Sin(2f * Mathf.PI * 150f * t) * Mathf.Exp(-t / 0.012f) * 0.5f;
                if (firme)
                {
                    float t2 = t - 0.018f;   // la tecla que toca fondo
                    if (t2 > 0f) golpe += agudo * Mathf.Exp(-t2 / 0.004f) * 0.45f + Mathf.Sin(2f * Mathf.PI * 110f * t2) * Mathf.Exp(-t2 / 0.015f) * 0.55f;
                }
                m[i] = golpe * 0.7f;
            }
            return Hacer(firme ? "Tecla firme" : "Tecla", m, false);
        }

        /// <summary>El pitido del altavoz interno: onda cuadrada suavizada, corta y grave.</summary>
        static AudioClip Pitido(float f, float dur)
        {
            int n = (int)(Frecuencia * Mathf.Clamp(dur, 0.02f, 0.5f));
            var m = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                float s = Mathf.Sin(2f * Mathf.PI * f * t);
                float cuadrada = Mathf.Clamp(s * 4f, -1f, 1f);
                float env = Mathf.Clamp01(t / 0.003f) * Mathf.Clamp01((dur - t) / 0.006f);
                m[i] = cuadrada * env * 0.5f;
            }
            return Hacer("Pitido del altavoz", m, false);
        }

        /// <summary>El tubo al encenderse: un golpe sordo, el zumbido que sube y se calma, y un siseo que se va.</summary>
        static AudioClip Tubo(System.Random r)
        {
            int n = (int)(Frecuencia * 1.4f);
            var m = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                float golpe = Mathf.Sin(2f * Mathf.PI * 55f * t) * Mathf.Exp(-t / 0.08f) * 0.8f;
                float zumbido = (Mathf.Sin(2f * Mathf.PI * 100f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 200f * t) * 0.25f + Mathf.Sin(2f * Mathf.PI * 300f * t) * 0.1f)
                                * Mathf.Clamp01(t / 0.12f) * Mathf.Exp(-t / 0.55f) * 0.35f;
                lp += (Ruido(r) - lp) * 0.25f;
                float aire = lp * Mathf.Exp(-t / 0.35f) * 0.18f;
                m[i] = (golpe + zumbido + aire) * Mathf.Clamp01((1.4f - t) / 0.2f);
            }
            return Hacer("Tubo que se enciende", m, false);
        }

        /// <summary>Estática: chasquidos sueltos sobre un poco de ruido, que se apagan deprisa.</summary>
        static AudioClip Estatica(System.Random r, float dur, string nombre)
        {
            int n = (int)(Frecuencia * dur);
            var m = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                float env = Mathf.Exp(-t / (dur * 0.35f));
                float chas = r.NextDouble() < 0.004 ? Ruido(r) * 1.0f : 0f;
                m[i] = (Ruido(r) * 0.25f + chas) * env;
            }
            for (int i = n - 2; i > 0; i--) m[i] = (m[i] + m[i - 1] + m[i + 1]) / 3f;   // sin el filo de lo digital
            return Hacer(nombre, m, false);
        }

        /// <summary>El chasquido eléctrico de la lámpara al fallar: un crujido corto con algo de zumbido de red.</summary>
        static AudioClip Chasquido(System.Random r)
        {
            int n = (int)(Frecuencia * 0.06f);
            var m = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                float env = Mathf.Exp(-t / 0.012f);
                m[i] = (Ruido(r) * 0.7f + Mathf.Sin(2f * Mathf.PI * 100f * t) * 0.4f) * env;
            }
            return Hacer("Chasquido de la lámpara", m, false);
        }

        /// <summary>Siseo del monitor, en bucle de 4 s (ruido sin tono: empalma sin costura).</summary>
        static AudioClip Siseo(System.Random r)
        {
            int n = Frecuencia * 4;
            var m = new float[n];
            float prev = 0f;
            for (int i = 0; i < n; i++) { float x = Ruido(r); m[i] = (x - prev) * 0.25f; prev = x; }
            return Hacer("Siseo del monitor", m, true);
        }

        /// <summary>Ventilador lejano, bucle de 4 s: ruido grave y dos parciales con un número entero de ciclos en el bucle.</summary>
        static AudioClip Ventilador(System.Random r)
        {
            int n = Frecuencia * 4;
            var m = new float[n];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                lp += (Ruido(r) - lp) * 0.03f;
                lp2 += (lp - lp2) * 0.05f;
                float aspas = Mathf.Sin(2f * Mathf.PI * 47.5f * t) * 0.10f + Mathf.Sin(2f * Mathf.PI * 95f * t) * 0.05f;
                m[i] = lp2 * 2.4f + aspas;
            }
            // Empalme: la primera décima de segundo se funde con el final para que el bucle no chasquee.
            int f = Frecuencia / 10;
            for (int i = 0; i < f; i++) { float k = (float)i / f; m[i] = m[i] * k + m[n - f + i] * (1f - k); }
            var fin = new float[n - f];
            Array.Copy(m, 0, fin, 0, n - f);
            return Hacer("Ventilador lejano", fin, true);
        }
    }
}
