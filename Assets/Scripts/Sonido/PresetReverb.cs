using UnityEngine;

namespace TheFog.Sonido
{
    /// <summary>Los espacios que suenan distinto. El orden importa: <see cref="PresetReverb.De"/> da sus valores.</summary>
    public enum EspacioAcustico
    {
        ExteriorDespejado,   // bosque sin niebla: seco, poca cola
        ExteriorNiebla,      // niebla: apagado, sin agudos, cola larga y oscura (la niebla "se traga" el sonido)
        Cuartel,             // casa / cuartel de madera: pequeño, seco, tablas
        CabinaTorre,         // cabina de la torre: chapa y cristal, resonante y brillante
        EscaleraTorre,       // escalera y pasarela de la torre: metal hueco al aire, eco aleteante
        CallesValdara,       // calles de piedra: eco entre fachadas
        Galeria              // mina (para más adelante): piedra, cola muy larga
    }

    /// <summary>
    /// Valores de una AudioReverbZone en modo User (unidades de Unity/FMOD: niveles en milibelios, tiempos en segundos,
    /// difusión y densidad en %). Rangos según el manual de Unity 6 (Audio Reverb Filter): room/roomHF/roomLF -10000..0,
    /// decayTime 0,1..20, decayHFRatio 0,1..2, reflections -10000..1000, reflectionsDelay 0..0,3, reverb -10000..2000,
    /// reverbDelay 0..0,1, HFReference 1000..20000, LFReference 20..1000, diffusion y density 0..100.
    /// Hilo sonido: valores de partida pensados sobre el papel; NADIE LOS HA OÍDO. Se afinan en Play (docs/hilos/sonido.md).
    /// </summary>
    [System.Serializable]
    public struct PresetReverb
    {
        public string nombre;
        public float room, roomHF, roomLF;
        public float decayTime, decayHFRatio;
        public float reflections, reflectionsDelay;
        public float reverb, reverbDelay;
        public float hfReference, lfReference;
        public float diffusion, density;
        /// <summary>Corte del paso bajo (Hz) que se aplica a lo que suena lejos en este espacio (la niebla apaga). 22000 = nada.</summary>
        public float corteLejano;

        public static PresetReverb Crear(string nombre, float room, float roomHF, float roomLF, float decay, float hfRatio,
                                         float refl, float reflDelay, float rev, float revDelay, float hfRef, float lfRef,
                                         float diff, float dens, float corte)
        {
            var p = new PresetReverb();
            p.nombre = nombre;
            p.room = room; p.roomHF = roomHF; p.roomLF = roomLF;
            p.decayTime = decay; p.decayHFRatio = hfRatio;
            p.reflections = refl; p.reflectionsDelay = reflDelay;
            p.reverb = rev; p.reverbDelay = revDelay;
            p.hfReference = hfRef; p.lfReference = lfRef;
            p.diffusion = diff; p.density = dens;
            p.corteLejano = corte;
            return p;
        }

        //                                       room   roomHF roomLF decay  HFrat  refl   rDel   rev    rvDel  HFref  LFref diff dens corte
        public static readonly PresetReverb ExteriorDespejado =
            Crear("Exterior despejado",          -1800, -1400, -100,  1.60f, 0.50f, -2600, 0.040f, -1300, 0.050f, 5000f, 250f, 90f, 80f, 16000f);
        public static readonly PresetReverb ExteriorNiebla =
            Crear("Exterior con niebla",         -1200, -3200, -150,  4.50f, 0.25f, -3000, 0.070f,  -500, 0.090f, 4000f, 200f, 100f, 100f, 3800f);
        public static readonly PresetReverb Cuartel =
            Crear("Cuartel de madera",           -1000,  -700, -150,  0.55f, 0.60f,  -350, 0.004f,  -250, 0.006f, 5000f, 250f, 80f, 70f, 9000f);
        public static readonly PresetReverb CabinaTorre =
            Crear("Cabina de la torre",           -700,  -150, -250,  1.10f, 1.25f,  -200, 0.003f,   150, 0.008f, 5000f, 250f, 40f, 60f, 14000f);
        public static readonly PresetReverb EscaleraTorre =
            Crear("Escalera y pasarela",          -600,  -350,    0,  1.70f, 0.90f,  -700, 0.012f,     0, 0.022f, 5000f, 300f, 30f, 100f, 9000f);
        public static readonly PresetReverb CallesValdara =
            Crear("Calles de Valdara",            -700,  -550, -150,  2.30f, 0.75f,  -150, 0.030f,  -350, 0.045f, 5000f, 250f, 35f, 80f, 7000f);
        public static readonly PresetReverb Galeria =
            Crear("Galería de la mina",           -500,  -900, -100,  6.50f, 0.40f,  -400, 0.025f,   300, 0.050f, 4000f, 200f, 60f, 100f, 5000f);

        /// <summary>Preset de cada espacio.</summary>
        public static PresetReverb De(EspacioAcustico e)
        {
            switch (e)
            {
                case EspacioAcustico.ExteriorNiebla: return ExteriorNiebla;
                case EspacioAcustico.Cuartel: return Cuartel;
                case EspacioAcustico.CabinaTorre: return CabinaTorre;
                case EspacioAcustico.EscaleraTorre: return EscaleraTorre;
                case EspacioAcustico.CallesValdara: return CallesValdara;
                case EspacioAcustico.Galeria: return Galeria;
                default: return ExteriorDespejado;
            }
        }

        /// <summary>Mezcla lineal de todos los valores (para fundir de un espacio a otro y para la niebla, que es gradual).</summary>
        public static PresetReverb Mezcla(PresetReverb a, PresetReverb b, float k)
        {
            k = Mathf.Clamp01(k);
            var p = new PresetReverb();
            p.nombre = k < 0.5f ? a.nombre : b.nombre;
            p.room = Mathf.Lerp(a.room, b.room, k);
            p.roomHF = Mathf.Lerp(a.roomHF, b.roomHF, k);
            p.roomLF = Mathf.Lerp(a.roomLF, b.roomLF, k);
            p.decayTime = Mathf.Lerp(a.decayTime, b.decayTime, k);
            p.decayHFRatio = Mathf.Lerp(a.decayHFRatio, b.decayHFRatio, k);
            p.reflections = Mathf.Lerp(a.reflections, b.reflections, k);
            p.reflectionsDelay = Mathf.Lerp(a.reflectionsDelay, b.reflectionsDelay, k);
            p.reverb = Mathf.Lerp(a.reverb, b.reverb, k);
            p.reverbDelay = Mathf.Lerp(a.reverbDelay, b.reverbDelay, k);
            p.hfReference = Mathf.Lerp(a.hfReference, b.hfReference, k);
            p.lfReference = Mathf.Lerp(a.lfReference, b.lfReference, k);
            p.diffusion = Mathf.Lerp(a.diffusion, b.diffusion, k);
            p.density = Mathf.Lerp(a.density, b.density, k);
            p.corteLejano = Mathf.Lerp(a.corteLejano, b.corteLejano, k);
            return p;
        }

        /// <summary>Vuelca el preset en una zona (la pone en modo User). Los niveles se redondean a entero por si la API los pide así.</summary>
        public void Aplicar(AudioReverbZone z)
        {
            if (z == null) return;
            z.reverbPreset = AudioReverbPreset.User;
            z.room = Mathf.RoundToInt(Mathf.Clamp(room, -10000f, 0f));
            z.roomHF = Mathf.RoundToInt(Mathf.Clamp(roomHF, -10000f, 0f));
            z.roomLF = Mathf.RoundToInt(Mathf.Clamp(roomLF, -10000f, 0f));
            z.decayTime = Mathf.Clamp(decayTime, 0.1f, 20f);
            z.decayHFRatio = Mathf.Clamp(decayHFRatio, 0.1f, 2f);
            z.reflections = Mathf.RoundToInt(Mathf.Clamp(reflections, -10000f, 1000f));
            z.reflectionsDelay = Mathf.Clamp(reflectionsDelay, 0f, 0.3f);
            z.reverb = Mathf.RoundToInt(Mathf.Clamp(reverb, -10000f, 2000f));
            z.reverbDelay = Mathf.Clamp(reverbDelay, 0f, 0.1f);
            z.HFReference = Mathf.Clamp(hfReference, 1000f, 20000f);
            z.LFReference = Mathf.Clamp(lfReference, 20f, 1000f);
            z.diffusion = Mathf.Clamp(diffusion, 0f, 100f);
            z.density = Mathf.Clamp(density, 0f, 100f);
        }
    }
}
