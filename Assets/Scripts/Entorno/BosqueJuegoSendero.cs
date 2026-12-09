using UnityEngine;

namespace TheFog.Entorno
{
    // Hilo sendero, 9/12/2026 (Josemi: «quitaría los postes de cables y haría un sendero que tengas que ir con la
    // linterna»). De noche, bajo los árboles, no llega luz: el ambiente, la niebla y la luna se apagan según Daniel se mete
    // en el bosque (MundoBosque.Espesura) y vuelven al salir a un claro. No es una zona pintada a mano: sale de dónde hay
    // claros, así que vale para el sendero de la torre y para cualquier otro sitio del monte.
    //
    // - SombraDelBosque: lo que multiplica la luz de fondo. Lo aplica LuzDinamica (BosqueJuegoLuz), que ya llevaba el
    //   ambiente, la niebla y la luna con el reloj: aquí solo se le da un factor más.
    // - A tientas: en lo oscuro y sin ninguna luz encendida cerca, Daniel anda despacio y no puede correr; se le recuerda
    //   la tecla de la linterna.
    // - La linterna flojea de tarde en tarde en lo oscuro (CALIDAD.md: «linterna amarillenta que flojea»). Solo baja la
    //   intensidad un instante: no se apaga ni cambia nada de la partida.
    //
    // Otros hilos pueden leer BosqueJuego.OscuridadDelBosque (0 a 1) y BosqueJuego.ATientas para la música, el sonido o
    // la fauna. No hay ningún texto aquí: los dos que usa están en BosqueGuion.
    public partial class BosqueJuego
    {
        /// <summary>0: a cielo abierto, de día o a cubierto. 1: bosque cerrado de noche.</summary>
        public static float OscuridadDelBosque { get; private set; }
        /// <summary>Daniel está en lo oscuro sin ninguna luz: anda a tientas.</summary>
        public static bool ATientas { get; private set; }

        const float SombraNoche = 0.10f;      // lo que queda de la luz de fondo en bosque cerrado, de noche
        const float SombraDia = 0.80f;        // de día, bajo los árboles, un poco menos de luz
        const float PasoATientas = 0.62f;     // andar a tientas: fracción del paso normal (y no se corre)

        float sombraBosque = 1f;
        bool sombraCambia;
        float pasoBase = -1f, carreraBase = -1f, factorPaso = 1f;
        float tOscuro, tAvisoOscuro = -100f, tMirarLuces;
        bool hayLuzCerca;
        float linternaBase = -1f, tFlojea = -1f, tFlojeaFin;
        int golpeFlojea;
        readonly System.Random azarSendero = new System.Random(1987);

        /// <summary>
        /// Factor de la luz de fondo por estar bajo los árboles (1 = sin sombra). Lo llama LuzDinamica cada décima de
        /// segundo; «cambia» dice si se está moviendo, para que la luz lo siga deprisa en vez de en varios segundos.
        /// </summary>
        float SombraDelBosque(float paso, out bool cambia)
        {
            if (!clarosMirados) MirarClaros();
            Vector3 pos = transform.position;
            Vector2 xz = new Vector2(pos.x, pos.z);
            float espesura = MundoBosque.Espesura(xz);
            if (ACubierto(pos)) espesura = 0f;
            float noche = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.36f, 0.70f, CurvaLuz.Nivel(RelojMinutos())));
            OscuridadDelBosque = espesura * noche;
            float objetivo = Mathf.Lerp(1f, Mathf.Lerp(SombraDia, SombraNoche, noche), espesura);
            // Con la tablet abierta se ven las cámaras, que están en otro sitio: no se les echa encima la sombra de Daniel.
            if (monitor != null) objetivo = 1f;
            float antes = sombraBosque;
            sombraBosque = Mathf.MoveTowards(sombraBosque, objetivo, paso * 1.6f);
            cambia = sombraCambia = Mathf.Abs(sombraBosque - antes) > 0.0005f || Mathf.Abs(sombraBosque - objetivo) > 0.01f;
            return sombraBosque;
        }

        /// <summary>
        /// Dentro del cuartel o de la cabina de la torre no hay bosque encima. La caja del cuartel se toma holgada (la
        /// cabaña nueva es más ancha que la que mide MundoBosque.DentroDeCasa): aquí pasarse no hace daño.
        /// </summary>
        bool ACubierto(Vector3 pos)
        {
            if (MundoBosque.EnCabina(torre, pos) || MundoBosque.DentroDeCasa(casa, pos)) return true;
            if (casa == null) return false;
            Vector3 l = casa.InverseTransformPoint(pos);
            return l.x > -4.4f - MundoBosque.Fondo && l.x < 2.6f && Mathf.Abs(l.z) < 5f && l.y > -0.5f && l.y < 4f;
        }

        bool clarosMirados;

        /// <summary>
        /// Escena sin reconstruir (la torre sigue donde estaba antes del 9/12/2026): el claro de la torre se lleva a donde
        /// está la torre de verdad, para no dejar su pie a oscuras. Con la escena reconstruida no hace nada.
        /// </summary>
        void MirarClaros()
        {
            clarosMirados = true;
            if (torre == null) return;
            Vector2 t = new Vector2(torre.position.x, torre.position.z);
            if (Vector2.Distance(t, MundoBosque.Torre) < 5f) return;
            MundoBosque.Claros[1] = new Vector3(t.x + 4f, t.y + 2f, 17f);
            Debug.LogWarning("[Bosque] La torre no está donde dice MundoBosque.Torre: la escena es anterior al sendero nuevo. Reconstrúyela (menú 2).");
        }

        /// <summary>
        /// Cada frame, también en cinemáticas y con pantallas abiertas: el paso de Daniel y el flojeo de la linterna.
        /// «jugando» = Daniel anda libre (ni cinemática, ni conversación, ni pantalla): solo entonces se le dice nada.
        /// </summary>
        void SenderoOscuro(bool jugando)
        {
            if (walker != null && pasoBase < 0f) { pasoBase = walker.walkSpeed; carreraBase = walker.sprintSpeed; }
            bool conLinterna = linterna != null && linterna.enabled;
            bool oscuro = OscuridadDelBosque > 0.55f && !conLinterna;
            if (oscuro && Time.time >= tMirarLuces)
            {
                // ¿Hay alguna otra luz encendida que alumbre aquí? (una lámpara, el porche). Se mira dos veces por segundo.
                tMirarLuces = Time.time + 0.5f;
                hayLuzCerca = TheFog.Infectados.LuzCalida.AlgunaLuzEn(transform.position + Vector3.up);
            }
            ATientas = oscuro && !hayLuzCerca;

            // El paso: a tientas se anda despacio y no se corre. Vuelve a lo normal en cuanto hay luz.
            factorPaso = Mathf.MoveTowards(factorPaso, ATientas ? 1f : 0f, Time.deltaTime * 2.5f);
            if (walker != null && pasoBase > 0f)
            {
                walker.walkSpeed = Mathf.Lerp(pasoBase, pasoBase * PasoATientas, factorPaso);
                walker.sprintSpeed = Mathf.Lerp(carreraBase, pasoBase * 0.9f, factorPaso);
            }

            // El aviso: tras segundo y medio a tientas, el pensamiento (una vez cada minuto como mucho) y la tecla.
            if (ATientas && jugando) tOscuro += Time.deltaTime; else tOscuro = 0f;
            if (tOscuro > 1.5f && Time.time - tAvisoOscuro > 60f)
            {
                tAvisoOscuro = Time.time;
                Decir(BosqueGuion.SenderoAOscuras, 3.5f);
                if (Tiene("linterna")) ui.Pista(BosqueGuion.LinternaTecla, 6f);
            }

            FlojeoDeLaLinterna(conLinterna);
        }

        /// <summary>
        /// En lo oscuro, cada 20-45 s, la linterna baja un instante (dos o tres golpes de 0,06-0,14 s) y se recupera.
        /// Nunca se apaga del todo ni a propósito de nada: es el aparato, que es viejo.
        /// </summary>
        void FlojeoDeLaLinterna(bool encendida)
        {
            if (linterna == null) return;
            if (linternaBase < 0f) linternaBase = linterna.intensity;
            if (!encendida || OscuridadDelBosque < 0.5f || siluetaAlumbrandose)
            {
                if (golpeFlojea > 0) { linterna.intensity = linternaBase; golpeFlojea = 0; }
                tFlojea = -1f;
                return;
            }
            if (tFlojea < 0f) tFlojea = Time.time + Azar(20f, 45f);
            if (golpeFlojea == 0)
            {
                if (Time.time < tFlojea) return;
                golpeFlojea = 2 + azarSendero.Next(2) * 2;      // 2 o 4 medios golpes: baja-sube(-baja-sube)
                tFlojeaFin = Time.time;
            }
            if (Time.time < tFlojeaFin) return;
            bool baja = golpeFlojea % 2 == 0;
            linterna.intensity = baja ? linternaBase * Azar(0.35f, 0.6f) : linternaBase;
            tFlojeaFin = Time.time + (baja ? Azar(0.06f, 0.14f) : Azar(0.05f, 0.1f));
            golpeFlojea--;
            if (golpeFlojea == 0) { tFlojea = Time.time + Azar(20f, 45f); tFlojeaFin = 0f; }
        }

        /// <summary>Mientras la silueta hace fallar la linterna (QuitarSilueta) no se le suma el flojeo.</summary>
        bool siluetaAlumbrandose { get { return siluetaVista && figuraSendero != null && figuraSendero.activeSelf; } }

        float Azar(float a, float b) { return a + (float)azarSendero.NextDouble() * (b - a); }
    }
}
