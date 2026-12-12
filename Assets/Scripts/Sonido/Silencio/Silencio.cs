using System;

namespace TheFog.Sonido
{
    /// <summary>
    /// Hilo sonido y silencio: la puerta de entrada al director de silencio para el resto del juego. No depende de Unity
    /// (se compila también en las pruebas de los infectados y en el simulador), así que cualquier hilo puede llamarla:
    ///
    ///   Silencio.HuecoAntes(3f, "puerta");          // antes de un momento fuerte: el ambiente se va en 2–4 s
    ///   Silencio.SoltarHueco();                     // el momento ya pasó: que vuelva el ambiente (si no, vuelve solo)
    ///   if (Silencio.Pedir("tarareo", "tarareo_cazador")) { …suena… }   // algo inquietante: ¿hay presupuesto?
    ///   Silencio.Anotar("rama", "rama_silueta");    // un sonido del guion que ya ha sonado: cuenta para el presupuesto
    ///   Silencio.AvisarMiedo(0.7f);                 // algo cerca: la respiración de Daniel sube
    ///
    /// Sin director (escenas sin sonido del juego, pruebas) todo deja pasar: Pedir devuelve true y los factores valen 1.
    /// El director (DirectorSilencio) instala aquí su núcleo y su reloj (Time.time).
    /// </summary>
    public static class Silencio
    {
        static NucleoSilencio nucleo;
        static Func<double> reloj;

        /// <summary>Lo llama DirectorSilencio al arrancar (o el simulador). nucleo null = quitarlo.</summary>
        public static void Instalar(NucleoSilencio n, Func<double> r)
        {
            nucleo = n;
            reloj = r;
        }

        /// <summary>El núcleo instalado (null si no hay director).</summary>
        public static NucleoSilencio Nucleo { get { return nucleo; } }

        public static bool Activo { get { return nucleo != null && nucleo.Config.activo; } }

        static double Ahora()
        {
            if (reloj == null) return 0;
            try { return reloj(); } catch (Exception) { return 0; }
        }

        // ------------------------------------------------------------------ el hueco antes

        /// <summary>
        /// Llamar ANTES de un momento fuerte (golpes en la puerta, una figura, la mirada de un cazador, la carta de la puerta).
        /// El ambiente (viento, estufa, reloj, generador, grillos, bucles del pueblo) se va en «segundos» y se queda en casi
        /// nada; el momento debe llegar al final de esos segundos. segundos ≤ 0 = el término medio del JSON (3 s).
        /// </summary>
        public static void HuecoAntes(float segundos = 0f, string motivo = null)
        {
            if (nucleo == null) return;
            try { nucleo.HuecoAntes(Ahora(), segundos, motivo); } catch (Exception) { }
        }

        /// <summary>El momento ya ha pasado: el ambiente empieza a volver ya.</summary>
        public static void SoltarHueco()
        {
            if (nucleo == null) return;
            try { nucleo.SoltarHueco(Ahora()); } catch (Exception) { }
        }

        /// <summary>1 sin hueco; casi 0 en el fondo de un hueco.</summary>
        public static float FactorHueco
        {
            get
            {
                if (nucleo == null) return 1f;
                try { return nucleo.FactorHueco(Ahora()); } catch (Exception) { return 1f; }
            }
        }

        // ------------------------------------------------------------------ presupuesto

        /// <summary>
        /// ¿Puede sonar ahora algo inquietante de este tipo? Si devuelve true, el turno queda gastado: hazlo sonar ya.
        /// Si devuelve false, no suena (y no hace falta reintentar enseguida: el siguiente turno tarda 90–180 s).
        /// </summary>
        public static bool Pedir(string tipo, string id = null)
        {
            if (nucleo == null) return true;
            try { return nucleo.Pedir(Ahora(), tipo, id); } catch (Exception) { return true; }
        }

        /// <summary>Un sonido del guion (no se pide: ya ha sonado). Cuenta como el último y aleja el siguiente.</summary>
        public static void Anotar(string tipo, string id = null)
        {
            if (nucleo == null) return;
            try { nucleo.Anotar(Ahora(), tipo, id); } catch (Exception) { }
        }

        // ------------------------------------------------------------------ factores para quien hace sonar

        /// <summary>Multiplicador de un lecho de BosqueSonido (0 viento, 1 viento interior, 2 grillos, 3 dron, 4 noche).</summary>
        public static float FactorLecho(int i)
        {
            if (!Activo) return 1f;
            try { return nucleo.FactorLecho(i, Ahora()); } catch (Exception) { return 1f; }
        }

        /// <summary>Multiplicador de un emisor de BosqueSonido por su id. Las voces no pasan por el hueco (voz = true → 1).</summary>
        public static float FactorEmisor(string id, bool voz = false)
        {
            if (!Activo || voz) return 1f;
            try { return nucleo.FactorEmisor(id, Ahora()); } catch (Exception) { return 1f; }
        }

        /// <summary>Multiplicador de un bucle con nombre de SonidoInquietante (los del pueblo).</summary>
        public static float FactorBucle(string id)
        {
            if (!Activo) return 1f;
            try { return nucleo.FactorBucle(id, Ahora()); } catch (Exception) { return 1f; }
        }

        // ------------------------------------------------------------------ miedo

        /// <summary>Algo da miedo ahora (0–1): un cazador a pocos metros, la mirilla. Se va solo si nadie lo repite.</summary>
        public static void AvisarMiedo(float valor)
        {
            if (nucleo == null) return;
            try { nucleo.AvisarMiedo(Ahora(), valor); } catch (Exception) { }
        }

        // ------------------------------------------------------------------ música

        /// <summary>
        /// La música solo suena en el menú y en el cierre de la demo (regla 9). BosqueSonido.Musica calla cualquier pista
        /// mientras esto sea false. Lo abre el cierre de la demo; se cierra solo al cargar otra escena.
        /// </summary>
        public static bool MusicaPermitida { get; private set; }

        public static void PermitirMusica(bool si) { MusicaPermitida = si; }
    }
}
