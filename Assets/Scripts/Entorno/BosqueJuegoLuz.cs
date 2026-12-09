using UnityEngine;

namespace TheFog.Entorno
{
    // Coordinador, 3/12/2026 (Josemi): luz dinámica. Ambientar (prólogo) y AmbientarDias (días) siguen poniendo el aspecto de
    // cada franja; al terminar, BaseDeLuz lo apunta junto con la hora. Desde ahí, LuzDinamica lo hace seguir al reloj de la
    // partida (CurvaLuz), en relación con la hora a la que empezó: los colores del ambiente y de la niebla y la luz principal
    // (la «Luna», que de día hace de sol) cambian poco a poco, sin saltos. La densidad de la niebla no se toca: la anima
    // Niebla() y la llevan las franjas.
    public partial class BosqueJuego
    {
        bool luzBase, lunaGuardada;
        int luzBaseMin;
        Color baseNiebla, baseAmb, baseCielo, baseEcuador, baseSuelo, lunaColor0;
        float baseLuna;
        Quaternion lunaRot0;
        float tLuz;

        /// <summary>Apunta la luz que acaba de poner la franja y la hora del reloj: es el punto de partida.</summary>
        void BaseDeLuz()
        {
            baseNiebla = RenderSettings.fogColor;
            baseAmb = RenderSettings.ambientLight;
            baseCielo = RenderSettings.ambientSkyColor;
            baseEcuador = RenderSettings.ambientEquatorColor;
            baseSuelo = RenderSettings.ambientGroundColor;
            if (luna != null)
            {
                baseLuna = luna.intensity;
                if (!lunaGuardada) { lunaRot0 = luna.transform.rotation; lunaColor0 = luna.color; lunaGuardada = true; }
            }
            luzBaseMin = RelojMinutos();
            luzBase = true;
        }

        void LuzDinamica()
        {
            if (!luzBase || !ambienteGuardado || Time.unscaledTime < tLuz) return;
            float paso = 0.1f;
            tLuz = Time.unscaledTime + paso;
            int ahora = RelojMinutos();
            float k = 1f - Mathf.Exp(-paso / 2.5f);            // hacia el objetivo en unos segundos: nunca de golpe
            float nivel = Mathf.Clamp(CurvaLuz.Nivel(ahora) / Mathf.Max(0.05f, CurvaLuz.Nivel(luzBaseMin)), 0.4f, 2.2f);
            float r1, g1, b1, r0, g0, b0;
            CurvaLuz.Tinte(ahora, out r1, out g1, out b1);
            CurvaLuz.Tinte(luzBaseMin, out r0, out g0, out b0);
            var tinte = new Color(r1 / r0, g1 / g0, b1 / b0, 1f);
            // Hilo sendero, 9/12/2026: bajo los árboles, de noche, la luz de fondo se apaga (BosqueJuegoSendero). Mientras
            // Daniel entra o sale del bosque la luz lo sigue en menos de un segundo, no en varios.
            bool sombraSeMueve;
            float sombra = SombraDelBosque(paso, out sombraSeMueve);
            if (sombraSeMueve) k = 1f - Mathf.Exp(-paso / 0.6f);

            RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, Objetivo(baseAmb, nivel * sombra, tinte), k);
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, Objetivo(baseCielo, nivel * sombra, tinte), k);
            RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, Objetivo(baseEcuador, nivel * sombra, tinte), k);
            RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, Objetivo(baseSuelo, nivel * sombra, tinte), k);
            // La niebla cambia menos que la luz: de noche se oscurece, pero nunca se va a negro.
            Color niebla = Color.Lerp(RenderSettings.fogColor, Objetivo(baseNiebla, Mathf.Lerp(1f, nivel, 0.6f) * Mathf.Lerp(1f, sombra, 0.9f), tinte), k);
            niebla.a = 1f;
            RenderSettings.fogColor = niebla;
            if (cam != null) cam.backgroundColor = niebla;

            if (luna != null)
            {
                luna.intensity = Mathf.Lerp(luna.intensity, baseLuna * nivel * sombra, k);
                luna.color = Color.Lerp(luna.color, new Color(lunaColor0.r * tinte.r, lunaColor0.g * tinte.g, lunaColor0.b * tinte.b, lunaColor0.a), k);
                float elev, rumbo, peso;
                CurvaLuz.Sol(ahora, out elev, out rumbo, out peso);
                // De día la luz viene de donde está el sol; de noche, de donde la puso el bosque.
                Quaternion sol = Quaternion.Euler(elev, rumbo, 0f);
                Quaternion objetivo = Quaternion.Slerp(lunaRot0, sol, peso * 0.85f);
                luna.transform.rotation = Quaternion.Slerp(luna.transform.rotation, objetivo, k);
            }
        }

        // Coordinador, 3/12/2026 (mezcla, pendiente 20): con la vista de la tele abierta y su propia voz, el altavoz del vídeo
        // del salón se baja (si no, se oyen dos teles). Al cerrarla vuelve a su volumen.
        float altavozVolumen = -1f;

        void AltavozTele()
        {
            if (altavozTele == null) return;
            if (altavozVolumen < 0f) altavozVolumen = altavozTele.volume;
            float objetivo = TheFog.Vistas.VistaFog.VisibleTeleConVoz ? 0f : altavozVolumen;
            altavozTele.volume = Mathf.MoveTowards(altavozTele.volume, objetivo, Time.unscaledDeltaTime * altavozVolumen / 0.3f);
        }

        static Color Objetivo(Color c, float nivel, Color tinte)
        {
            return new Color(c.r * nivel * tinte.r, c.g * nivel * tinte.g, c.b * nivel * tinte.b, c.a);
        }
    }
}
