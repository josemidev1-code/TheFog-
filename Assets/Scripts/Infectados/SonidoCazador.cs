using UnityEngine;

namespace TheFog.Infectados
{
    /// <summary>
    /// Lo que se oye de un cazador, que pesa más que lo que se ve (CALIDAD §3):
    ///   · A lo suyo: respiración baja de vez en cuando, pasos arrastrando un pie si anda, y (etapa 3 o más) un tarareo
    ///     lejano muy de tarde en tarde.
    ///   · Mirada: silencio. Todo se corta. Los dos segundos de mirada son el miedo.
    ///   · Transición: ropa mojada y un primer apoyo.
    ///   · Carrera: apoyos de cuatro en cuatro, rápidos y desiguales (no del todo humano), y la ropa.
    ///   · Retrocede: un roce y pasos que se alejan. Pierde el rastro: respiración, nada más.
    /// Nada de golpes de música. Con la distancia y la niebla el sonido se apaga (filtro de paso bajo).
    /// Los intervalos salen de un System.Random con la semilla del cazador.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class SonidoCazador : MonoBehaviour
    {
        AudioSource fuente;
        // Coordinador, 3/12/2026 (mezcla, pendiente 19): la respiración y el tarareo van por una segunda fuente. Antes todo
        // iba por la misma y cada paso le cambiaba el tono (pitch), así que la respiración se desafinaba al pisar.
        AudioSource voz;
        AudioLowPassFilter filtro;
        System.Random azar;
        SonidosCazador s;
        AudioClip[] respiracion, tarareo, pasosPie, apoyos, ropa, retroceso, unas, golpe;
        float proxRespiracion, proxTarareo, proxPaso, proxApoyo;
        int apoyoEnGrupo;
        EstadoCazador anterior = EstadoCazador.Normal;
        int etapa;

        /// <summary>Lo deja CazadorInfectado cada fotograma.</summary>
        [HideInInspector] public float niebla01;

        public void Preparar(int semilla, int etapaInfectado)
        {
            azar = new System.Random(semilla);
            etapa = etapaInfectado;
            s = CargaInfectados.Sonidos;
            fuente = GetComponent<AudioSource>();
            fuente.playOnAwake = false;
            fuente.loop = false;
            fuente.spatialBlend = 1f;
            fuente.rolloffMode = AudioRolloffMode.Linear;
            fuente.minDistance = s.distanciaMin;
            fuente.maxDistance = s.distanciaMax;
            fuente.dopplerLevel = 0f;
            fuente.volume = s.volumen;
            voz = gameObject.AddComponent<AudioSource>();
            voz.playOnAwake = false; voz.loop = false; voz.spatialBlend = 1f;
            voz.rolloffMode = AudioRolloffMode.Linear; voz.minDistance = s.distanciaMin; voz.maxDistance = s.distanciaMax;
            voz.dopplerLevel = 0f; voz.volume = s.volumen; voz.priority = fuente.priority;
            filtro = GetComponent<AudioLowPassFilter>();
            if (filtro == null) filtro = gameObject.AddComponent<AudioLowPassFilter>();
            respiracion = CargaInfectados.Clips(s.respiracion);
            tarareo = CargaInfectados.Clips(s.tarareo);
            pasosPie = CargaInfectados.Clips(s.pasosPie);
            apoyos = CargaInfectados.Clips(s.apoyos);
            ropa = CargaInfectados.Clips(s.ropa);
            retroceso = CargaInfectados.Clips(s.retroceso);
            unas = CargaInfectados.Clips(s.unas);
            golpe = CargaInfectados.Clips(s.golpePuerta);
            proxRespiracion = Rango(4f, 9f);
            proxTarareo = Rango(18f, 40f);
        }

        float Rango(float a, float b) { return a + (float)azar.NextDouble() * (b - a); }

        AudioClip Uno(AudioClip[] l) { return l == null || l.Length == 0 ? null : l[azar.Next(l.Length)]; }

        static int siguienteIdMezcla;
        int idMezcla;

        void Suena(AudioClip[] l, float volumen = 1f, float tono = 1f) { Suena(l, volumen, tono, false); }

        /// <summary>«largo»: respiración y tarareo, por su fuente propia (no se pisan el tono con los pasos ni entre sí).</summary>
        void Suena(AudioClip[] l, float volumen, float tono, bool largo)
        {
            var c = Uno(l);
            var f = largo && voz != null ? voz : fuente;
            if (c == null || f == null) return;
            if (largo && f.isPlaying) return;          // un sonido largo a la vez: cambiar el tono desafinaría el que suena
            // Hilo mezcla: como mucho cuatro sonidos de este cazador encima (apoyos a la carrera + ropa + respiración).
            // Unity 6.6 da GetInstanceID() por obsoleto (error): cada cazador lleva su propio número para la mezcla.
            if (idMezcla == 0) idMezcla = ++siguienteIdMezcla;
            if (!TheFog.Sonido.Mezcla.Cabe("cazador" + idMezcla, 4, TheFog.Sonido.Mezcla.Duracion(c, tono))) return;
            f.pitch = tono;
            f.PlayOneShot(c, volumen);
        }

        /// <summary>Un sonido suelto desde el cazador (la carga contra una puerta, las uñas).</summary>
        public void Golpe() { Suena(golpe, 1f, Rango(0.9f, 1.0f)); }
        public void Unas() { Suena(unas, 0.7f, Rango(1.1f, 1.3f)); }

        /// <summary>Lo llama CazadorInfectado cada fotograma con el estado y la velocidad a la que va.</summary>
        public void Actualizar(MaquinaCazador m, float velocidad, float distanciaADaniel, float dt)
        {
            if (fuente == null || azar == null) return;
            // La niebla y la distancia apagan el sonido (dentro de la niebla el sonido se apaga).
            float lejos = Mathf.Clamp01(distanciaADaniel / Mathf.Max(1f, s.distanciaMax));
            filtro.cutoffFrequency = Mathf.Lerp(16000f, 900f, Mathf.Clamp01(lejos * 0.8f + niebla01 * 0.45f));

            var e = m.Estado;
            // Hilo sonido y silencio: cerca da miedo (la respiración de Daniel sube); corriendo hacia él, miedo entero.
            if (e == EstadoCazador.Carrera || e == EstadoCazador.Mirada) TheFog.Sonido.Silencio.AvisarMiedo(1f);
            else if (distanciaADaniel < 20f) TheFog.Sonido.Silencio.AvisarMiedo(Mathf.Clamp01(1f - distanciaADaniel / 20f) * 0.8f);
            if (e != anterior)
            {
                if (e == EstadoCazador.Mirada) TheFog.Sonido.Silencio.HuecoAntes(2f, "mirada");     // Hilo sonido: el hueco antes de la carrera
                if (anterior == EstadoCazador.Mirada || e == EstadoCazador.Normal) TheFog.Sonido.Silencio.SoltarHueco();
                if (e == EstadoCazador.Mirada || e == EstadoCazador.Alcanzado) { TheFog.Sonido.Mezcla.Soltar(fuente, TheFog.Sonido.Mezcla.Seco); if (voz != null) TheFog.Sonido.Mezcla.Soltar(voz, TheFog.Sonido.Mezcla.Seco); }     // silencio (Hilo mezcla: 40 ms, sin clic)
                if (e == EstadoCazador.Carrera) { Suena(ropa, 0.8f); proxApoyo = 0.12f; apoyoEnGrupo = 0; }
                if (e == EstadoCazador.Retrocede) Suena(retroceso, 0.7f);
                anterior = e;
            }

            switch (e)
            {
                case EstadoCazador.Normal:
                case EstadoCazador.PierdeRastro:
                    proxRespiracion -= dt;
                    // Hilo sonido y silencio: antes cada 5–11 s a cualquier distancia; ahora más espaciada y solo si está cerca.
                    if (proxRespiracion <= 0f) { if (distanciaADaniel < 18f) Suena(respiracion, 0.5f, Rango(0.85f, 0.95f), true); proxRespiracion = Rango(10f, 20f); }
                    if (velocidad > 0.1f)
                    {
                        proxPaso -= dt;
                        if (proxPaso <= 0f) { Suena(pasosPie, 0.6f, Rango(0.9f, 1.0f)); proxPaso = Rango(1.05f, 1.35f); }
                    }
                    if (etapa >= 3 && e == EstadoCazador.Normal && distanciaADaniel > 12f)
                    {
                        proxTarareo -= dt;
                        // Hilo sonido y silencio: el tarareo es un inquietante: lo concede el director (presupuesto y memoria).
                        if (proxTarareo <= 0f)
                        {
                            if (TheFog.Sonido.Silencio.Pedir("tarareo", "tarareo")) Suena(tarareo, 0.35f, 1f, true);
                            proxTarareo = Rango(25f, 50f);
                        }
                    }
                    break;

                case EstadoCazador.Carrera:
                    if (m.EnTransicion) break;
                    proxApoyo -= dt;
                    if (proxApoyo <= 0f)
                    {
                        // Cuatro apoyos desiguales y una pausa: mano, mano, pie… pie. Más deprisa cuanto más corre.
                        Suena(apoyos, 0.9f, Rango(1.0f, 1.15f));
                        apoyoEnGrupo = (apoyoEnGrupo + 1) % 4;
                        float ritmo = Mathf.Clamp(6.2f / Mathf.Max(1f, velocidad), 0.7f, 1.6f);
                        float hueco;
                        switch (apoyoEnGrupo)
                        {
                            case 1: hueco = 0.07f; break;
                            case 2: hueco = 0.12f; break;
                            case 3: hueco = 0.05f; break;
                            default: hueco = 0.21f; break;
                        }
                        proxApoyo = hueco * ritmo + Rango(-0.01f, 0.02f);
                        if (apoyoEnGrupo == 0 && azar.NextDouble() < 0.25) Suena(ropa, 0.4f);
                    }
                    break;

                case EstadoCazador.Retrocede:
                    proxPaso -= dt;
                    if (proxPaso <= 0f) { Suena(pasosPie, 0.45f, Rango(0.95f, 1.05f)); proxPaso = Rango(0.5f, 0.7f); }
                    break;
            }
        }
    }
}
