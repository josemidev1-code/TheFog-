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
        readonly DatosAmbiente da;
        readonly AudioSource efectos, siseo, ventilador, zumbido, soplo, ambiente;
        AudioClip tecla, teclaFirme, pitido, tubo, estatica, chasquido, tink, seleccion;
        AudioClip[] crujidos;
        // Coordinador, 2/12/2026: teclado y ratón de verdad.
        public enum Origen { Teclado, Raton, Mando }
        AudioClip[] teclas, enters, clicsRaton;
        AudioClip disquetera;
        readonly AudioSource rodar;
        int ultimaToma = -1;
        bool fondoEncendido;
        float tFondo;

        // La lámpara
        float nivelAntes = 1f;
        // La niebla
        float tCrujido = -1f, envNiebla;
        // El ambiente: uno a la vez (AmbienteEscritorio decide cuándo)
        AmbienteEscritorio reparto;
        readonly System.Random azarAmbiente = new System.Random(1987 + System.Environment.TickCount % 997);
        readonly System.Collections.Generic.Dictionary<string, AudioClip> sinteticos = new System.Collections.Generic.Dictionary<string, AudioClip>();
        readonly System.Collections.Generic.Dictionary<string, AudioClip> elegidos = new System.Collections.Generic.Dictionary<string, AudioClip>();
        float fraseInicio, fraseFin, fraseVolumen;
        bool enFrase;

        public SonidoEscritorio(GameObject dueno, DatosSonidosEscritorio datos, DatosAmbiente ambienteDatos)
        {
            d = datos ?? new DatosSonidosEscritorio();
            da = ambienteDatos ?? new DatosAmbiente();
            efectos = Fuente(dueno, false);
            siseo = Fuente(dueno, true);
            ventilador = Fuente(dueno, true);
            zumbido = Fuente(dueno, true);
            soplo = Fuente(dueno, true);
            ambiente = Fuente(dueno, false);
            rodar = Fuente(dueno, true);
            var azar = new System.Random(1987);
            teclas = CargarVarios(d.teclaRecursos);
            enters = CargarVarios(d.enterRecursos);
            clicsRaton = CargarVarios(d.ratonClicRecursos);
            disquetera = Cargar(d.disqueteraRecurso);
            rodar.clip = Cargar(d.ratonRodarRecurso);
            tecla = Cargar(d.teclaRecurso) ?? Tecla(azar, false);
            seleccion = Cargar(d.seleccionRecurso) ?? Blip(d.seleccionFrecuencia, d.seleccionDuracion);
            teclaFirme = Cargar(d.teclaFirmeRecurso) ?? Tecla(azar, true);
            pitido = Cargar(d.pitidoRecurso) ?? Pitido(d.pitidoFrecuencia, d.pitidoDuracion);
            tubo = Cargar(d.tuboRecurso) ?? Tubo(azar);
            estatica = Cargar(d.estaticaRecurso) ?? Estatica(azar, 0.22f, "Estática del tubo");
            chasquido = Cargar(d.chasquidoRecurso) ?? Chasquido(azar);
            siseo.clip = Cargar(d.siseoRecurso) ?? Siseo(azar);
            ventilador.clip = Cargar(d.ventiladorRecurso) ?? Ventilador(azar);
            zumbido.clip = Cargar(d.zumbidoRecurso) ?? Zumbido();
            soplo.clip = Cargar(d.soploRecurso) ?? Soplo(azar);
            tink = Cargar(d.tinkRecurso) ?? Tink(azar);
            var lista = new System.Collections.Generic.List<AudioClip>();
            if (d.crujidoRecursos != null) foreach (var r in d.crujidoRecursos) { var c = Cargar(r); if (c != null) lista.Add(c); }
            crujidos = lista.ToArray();
        }

        static AudioSource Fuente(GameObject go, bool bucle)
        {
            var f = go.AddComponent<AudioSource>();
            f.playOnAwake = false; f.loop = bucle; f.spatialBlend = 0f; f.volume = 0f; f.bypassReverbZones = true; f.priority = 64;
            return f;
        }

        static AudioClip[] CargarVarios(string[] recursos)
        {
            var l = new System.Collections.Generic.List<AudioClip>();
            if (recursos != null) foreach (var r in recursos) { var c = Cargar(r); if (c != null) l.Add(c); }
            return l.ToArray();
        }

        /// <summary>Una toma al azar, nunca la misma dos veces seguidas, con el tono variando un pelo.</summary>
        bool Toma(AudioClip[] tomas, float volumen)
        {
            if (tomas == null || tomas.Length == 0) return false;
            int i = azarAmbiente.Next(tomas.Length);
            if (tomas.Length > 1 && i == ultimaToma) i = (i + 1) % tomas.Length;
            ultimaToma = i;
            float v = Mathf.Clamp(d.variacionTono, 0f, 0.2f);
            Uno(tomas[i], volumen * (0.88f + 0.12f * (float)azarAmbiente.NextDouble()), 1f + ((float)azarAmbiente.NextDouble() * 2f - 1f) * v);
            return true;
        }

        static AudioClip Cargar(string recurso)
        {
            if (string.IsNullOrEmpty(recurso)) return null;
            try { return Resources.Load<AudioClip>(recurso); } catch (Exception) { return null; }
        }

        // ------------------------------------------------------------ Qué suena

        /// <summary>
        /// Al entrar en otra opción. Con el teclado (o el mando), una tecla. Con el ratón no suena nada: en un PC real
        /// pasar el puntero por encima no hace ruido; lo que se oye es la bola rodando (Actualizar). Si no están las
        /// tomas grabadas, el «blip» de antes.
        /// </summary>
        public void Mover(Origen o)
        {
            if (o == Origen.Raton)
            {
                if (!d.blipAlPasarRaton && rodar.clip != null) return;
                if (!d.blipAlPasarRaton && teclas.Length > 0) return;
            }
            else if (Toma(teclas, d.teclaOrdenadorVolumen * (o == Origen.Mando ? 0.8f : 1f))) return;
            float v = Mathf.Clamp(d.seleccionVariacion, 0f, 0.3f);
            Uno(seleccion, d.seleccionVolumen, 1f + ((float)azarAmbiente.NextDouble() * 2f - 1f) * v);
        }
        public void Mover() { Mover(Origen.Teclado); }

        /// <summary>Aceptar: con el teclado, INTRO (la tecla grande); con el ratón, el clic del botón.</summary>
        public void Aceptar(Origen o)
        {
            if (o == Origen.Raton ? Toma(clicsRaton, d.ratonClicVolumen) : Toma(enters, d.enterVolumen * (o == Origen.Mando ? 0.8f : 1f))) return;
            Uno(teclaFirme, d.teclaFirmeVolumen, 1f); Uno(pitido, d.pitidoVolumen, 1f);
        }
        public void Aceptar() { Aceptar(Origen.Teclado); }

        /// <summary>Volver: con el teclado, ESC (una tecla normal, algo más seca); con el ratón, el clic.</summary>
        public void Volver(Origen o)
        {
            if (o == Origen.Raton ? Toma(clicsRaton, d.ratonClicVolumen) : Toma(teclas, d.teclaOrdenadorVolumen)) return;
            Uno(tecla, d.teclaFirmeVolumen * 0.85f, d.volverTono);
        }
        public void Volver() { Volver(Origen.Teclado); }

        /// <summary>Al empezar o continuar partida: la disquetera lee.</summary>
        public void Cargando() { Uno(disquetera, d.disqueteraVolumen, 1f); }

        /// <summary>Al entrar al menú: el tubo se enciende con un chasquido de estática, y empieza el fondo.</summary>
        public void Encender()
        {
            Uno(tubo, d.tuboVolumen, 1f);
            Uno(estatica, d.estaticaVolumen, 1f);
            fondoEncendido = true;
            tFondo = 0f;
            if (siseo.clip != null && !siseo.isPlaying) siseo.Play();
            if (ventilador.clip != null && !ventilador.isPlaying) { ventilador.timeSamples = 0; ventilador.Play(); }
            if (zumbido.clip != null && !zumbido.isPlaying) zumbido.Play();
            if (soplo.clip != null && !soplo.isPlaying) soplo.Play();
            if (reparto == null) reparto = new AmbienteEscritorio(da, azarAmbiente.Next(), Time.unscaledTime);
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
            // El zumbido del flexo: sigue a la lámpara al instante (se corta y vuelve), y con el fondo al entrar y al salir.
            float z = nivelAntes < 0.4f ? 0f : nivelAntes < 0.9f ? 0.55f : 1f;
            zumbido.volume = d.zumbidoVolumen * z * k;
            zumbido.pitch = nivelAntes >= 0.4f && nivelAntes < 0.9f ? d.zumbidoTonoMediaLuz : 1f;
            soplo.volume = d.soploVolumen * envNiebla * k;
            // La bola del ratón: suena mientras se mueve, más cuanto más deprisa; quieto, nada.
            if (rodar.clip != null)
            {
                var m = UnityEngine.InputSystem.Mouse.current;
                float vel = m != null && dt > 0f ? m.delta.ReadValue().magnitude / dt : 0f;
                float objetivo = fondoEncendido ? d.ratonRodarVolumen * Mathf.Clamp01(vel / Mathf.Max(1f, d.ratonRodarVelocidad)) : 0f;
                rodar.volume = Mathf.MoveTowards(rodar.volume, objetivo, dt * (objetivo > rodar.volume ? 0.6f : 0.25f));
                rodar.pitch = 0.9f + 0.2f * Mathf.Clamp01(vel / Mathf.Max(1f, d.ratonRodarVelocidad));
                if (rodar.volume > 0.0005f) { if (!rodar.isPlaying) { rodar.timeSamples = azarAmbiente.Next(Mathf.Max(1, rodar.clip.samples)); rodar.Play(); } }
                else if (rodar.isPlaying) rodar.Pause();
            }
            if (!fondoEncendido && enFrase) { enFrase = false; ambiente.Stop(); }
            if (enFrase)
            {
                float t = Time.unscaledTime;
                if (t >= fraseFin) { enFrase = false; ambiente.Stop(); }
                else
                {
                    float largo = fraseFin - fraseInicio, entra = Mathf.Min(1.5f, largo * 0.3f), sale = Mathf.Min(2f, largo * 0.35f);
                    ambiente.volume = fraseVolumen * Mathf.Clamp01((t - fraseInicio) / entra) * Mathf.Clamp01((fraseFin - t) / sale);
                }
            }
        }

        // ------------------------------------------------------------ La lámpara y la niebla

        /// <summary>La luz del flexo en este fotograma (1 encendida). Al volver de un apagón, el «tink» del filamento.</summary>
        public void Lampara(float nivel, float volumenChasquido, bool chasquea)
        {
            if (chasquea) Uno(chasquido, volumenChasquido, 0.9f + (float)azarAmbiente.NextDouble() * 0.2f);
            if (nivelAntes < 0.4f && nivel >= 0.4f && fondoEncendido) Uno(tink, d.tinkVolumen, 0.94f + (float)azarAmbiente.NextDouble() * 0.12f);
            nivelAntes = nivel;
        }

        /// <summary>Empieza un hilo de niebla: a veces, un crujido de la madera en algún momento de su paso.</summary>
        public void NieblaEmpieza(float duracion, bool cigarro)
        {
            tCrujido = crujidos.Length > 0 && azarAmbiente.NextDouble() < d.crujidoProb
                ? Time.unscaledTime + duracion * (0.3f + 0.4f * (float)azarAmbiente.NextDouble()) : -1f;
            // El humo que sube: el papel del cigarro que se consume, si el ambiente está libre (cuenta como uno más).
            if (cigarro && reparto != null && fondoEncendido)
            {
                var s = reparto.Buscar("cigarro");
                float largo = Mathf.Min(duracion * 0.6f, s != null && s.duracionMax > 0f ? s.duracionMax : 5f);
                if (s != null && reparto.Pedir("cigarro", Time.unscaledTime, largo)) Sonar(s, largo);
            }
        }

        /// <summary>Cada fotograma: cuánto se ve el hilo de niebla (el soplo sube y baja con él) y si está pasando.</summary>
        public void Niebla(float envolvente, bool activa)
        {
            envNiebla = Mathf.Clamp01(envolvente);
            if (tCrujido > 0f && Time.unscaledTime >= tCrujido)
            {
                tCrujido = -1f;
                if (fondoEncendido) Uno(crujidos[azarAmbiente.Next(crujidos.Length)], d.crujidoVolumen, 0.85f + (float)azarAmbiente.NextDouble() * 0.2f);
            }
            if (reparto == null || !fondoEncendido) return;
            float dur;
            var e = reparto.Actualizar(Time.unscaledTime, activa, LargoDe, out dur);
            if (e != null) Sonar(e, dur);
        }

        float LargoDe(SonidoAmbiente s)
        {
            var c = ClipDe(s, true);
            return c != null ? c.length : 1f;
        }

        /// <summary>El clip de un sonido del ambiente: uno de sus recursos al azar o el generado. elegir: sortear otro.</summary>
        AudioClip ClipDe(SonidoAmbiente s, bool elegir)
        {
            AudioClip c;
            if (!elegir && elegidos.TryGetValue(s.id, out c)) return c;
            c = null;
            if (s.recursos != null && s.recursos.Length > 0) c = Cargar(s.recursos[azarAmbiente.Next(s.recursos.Length)]);
            if (c == null && !string.IsNullOrEmpty(s.sintetico))
            {
                if (!sinteticos.TryGetValue(s.sintetico, out c)) { c = Generar(s.sintetico); sinteticos[s.sintetico] = c; }
            }
            elegidos[s.id] = c;
            return c;
        }

        void Sonar(SonidoAmbiente s, float duracion)
        {
            var c = ClipDe(s, false);
            if (c == null) return;
            ambiente.Stop();
            ambiente.clip = c;
            ambiente.pitch = 1f;
            if (s.frase)
            {
                ambiente.loop = true;
                ambiente.time = (float)azarAmbiente.NextDouble() * Mathf.Max(0f, c.length - 0.05f);
                ambiente.volume = 0f;
                enFrase = true; fraseInicio = Time.unscaledTime; fraseFin = fraseInicio + duracion; fraseVolumen = s.volumen;
            }
            else { ambiente.loop = false; ambiente.volume = s.volumen; enFrase = false; }
            ambiente.Play();
        }

        AudioClip Generar(string nombre)
        {
            var r = new System.Random(nombre.GetHashCode() & 0x7fffffff);
            switch (nombre)
            {
                case "lluvia": return Lluvia(r);
                case "hielo": return Hielo(r);
                case "cigarro": return Cigarro(r);
                case "tictac": return TicTac(r);
                case "soplo": return Soplo(r);
                default: Debug.LogWarning("[Menú] Sonido generado desconocido: " + nombre); return null;
            }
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

        /// <summary>El «blip» de selección: altavoz interno, grave y seco (cuadrada suavizada con caída rápida).</summary>
        static AudioClip Blip(float f, float dur)
        {
            int n = (int)(Frecuencia * Mathf.Clamp(dur, 0.02f, 0.08f));
            var m = new float[n];
            float total = (float)n / Frecuencia;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                float cuadrada = Mathf.Clamp(Mathf.Sin(2f * Mathf.PI * f * t) * 3f, -1f, 1f);
                float env = Mathf.Clamp01(t / 0.002f) * Mathf.Exp(-t / (total * 0.45f)) * Mathf.Clamp01((total - t) / 0.004f);
                m[i] = cuadrada * env * 0.5f;
            }
            return Hacer("Blip de selección", m, false);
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
        /// <summary>Zumbido de bombilla incandescente, bucle de 2 s: 100 Hz y armónicos (red de 50 Hz), muy apagado.</summary>
        static AudioClip Zumbido()
        {
            int n = Frecuencia * 2;
            var m = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                m[i] = (Mathf.Sin(2f * Mathf.PI * 100f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 200f * t) * 0.25f + Mathf.Sin(2f * Mathf.PI * 300f * t) * 0.12f) * 0.5f;
            }
            return Hacer("Zumbido del flexo", m, true);
        }

        /// <summary>El «tink» del filamento al recuperarse: un parcial agudo y otro más alto que se apagan enseguida.</summary>
        static AudioClip Tink(System.Random r)
        {
            int n = (int)(Frecuencia * 0.16f);
            var m = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                m[i] = (Mathf.Sin(2f * Mathf.PI * 3150f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 6420f * t) * 0.25f) * Mathf.Exp(-t / 0.022f) * Mathf.Clamp01(t / 0.0008f)
                     + Ruido(r) * Mathf.Exp(-t / 0.002f) * 0.2f;
            }
            return Hacer("Tink del filamento", m, false);
        }

        /// <summary>Soplo de aire frío, bucle de 4 s: ruido suave que respira despacio (empalme fundido).</summary>
        static AudioClip Soplo(System.Random r)
        {
            int n = Frecuencia * 4;
            var m = new float[n];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                lp += (Ruido(r) - lp) * 0.08f;
                lp2 += (lp - lp2) * 0.12f;
                float aire = lp - lp2 * 0.6f;
                m[i] = aire * (0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 0.25f * t)) * 1.6f;
            }
            return Empalmar(m, "Soplo frío");
        }

        /// <summary>Lluvia fina en el cristal, bucle de 6 s: gotas sueltas (golpecitos agudos) sobre un rumor muy bajo.</summary>
        static AudioClip Lluvia(System.Random r)
        {
            int n = Frecuencia * 6;
            var m = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++) { lp += (Ruido(r) - lp) * 0.15f; m[i] = lp * 0.12f; }
            int gotas = 140;
            for (int g = 0; g < gotas; g++)
            {
                int ini = r.Next(n - Frecuencia / 20);
                float f = 2200f + (float)r.NextDouble() * 3000f, amp = 0.05f + (float)r.NextDouble() * 0.25f;
                int largo = Frecuencia / 25;
                for (int i = 0; i < largo; i++)
                {
                    float t = (float)i / Frecuencia;
                    m[ini + i] += Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t / 0.004f) * amp;
                }
            }
            return Empalmar(m, "Lluvia fina en el cristal");
        }

        /// <summary>El hielo del vaso que cruje: tres o cuatro chasquidos vidriosos muy juntos.</summary>
        static AudioClip Hielo(System.Random r)
        {
            int n = (int)(Frecuencia * 0.9f);
            var m = new float[n];
            int golpes = 3 + r.Next(2);
            float tg = 0f;
            for (int g = 0; g < golpes; g++)
            {
                tg += 0.03f + (float)r.NextDouble() * 0.15f;
                int ini = (int)(tg * Frecuencia);
                float f1 = 1800f + (float)r.NextDouble() * 1500f, f2 = f1 * 2.37f, amp = 0.35f + (float)r.NextDouble() * 0.5f;
                for (int i = 0; ini + i < n && i < Frecuencia / 6; i++)
                {
                    float t = (float)i / Frecuencia;
                    m[ini + i] += (Ruido(r) * Mathf.Exp(-t / 0.0015f) * 0.8f + (Mathf.Sin(2f * Mathf.PI * f1 * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * f2 * t) * 0.25f) * Mathf.Exp(-t / 0.03f)) * amp;
                }
            }
            return Hacer("Hielo del vaso", m, false);
        }

        /// <summary>El papel del cigarro que se consume, bucle de 3 s: un siseo mínimo con chisporroteos finos.</summary>
        static AudioClip Cigarro(System.Random r)
        {
            int n = Frecuencia * 3;
            var m = new float[n];
            float prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float x = Ruido(r); float agudo = x - prev; prev = x;
                float chis = r.NextDouble() < 0.0012 ? Ruido(r) * 0.9f : 0f;
                m[i] = agudo * 0.06f + chis;
            }
            for (int i = n - 2; i > 0; i--) m[i] = (m[i] + m[i - 1]) * 0.5f;
            return Empalmar(m, "Papel del cigarro");
        }

        /// <summary>Tic-tac lento de reloj de pared, bucle de 2 s (uno por segundo; el «tac» más apagado).</summary>
        static AudioClip TicTac(System.Random r)
        {
            int n = Frecuencia * 2;
            var m = new float[n];
            for (int k = 0; k < 2; k++)
            {
                int ini = k * Frecuencia;
                float f = k == 0 ? 2400f : 1900f, amp = k == 0 ? 0.6f : 0.42f;
                for (int i = 0; i < Frecuencia / 30; i++)
                {
                    float t = (float)i / Frecuencia;
                    m[ini + i] += (Ruido(r) * Mathf.Exp(-t / 0.0012f) * 0.6f + Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t / 0.006f) * 0.5f) * amp;
                }
            }
            return Hacer("Tic-tac", m, true);
        }

        /// <summary>Funde la primera décima de segundo con el final para que el bucle no chasquee.</summary>
        static AudioClip Empalmar(float[] m, string nombre)
        {
            int n = m.Length, f = Frecuencia / 10;
            for (int i = 0; i < f; i++) { float k = (float)i / f; m[i] = m[i] * k + m[n - f + i] * (1f - k); }
            var fin = new float[n - f];
            Array.Copy(m, 0, fin, 0, n - f);
            return Hacer(nombre, fin, true);
        }
    }
}
