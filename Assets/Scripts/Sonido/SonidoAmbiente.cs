using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TheFog.Entorno;

namespace TheFog.Sonido
{
    /// <summary>
    /// Hilo sonido: gancho único para que otros hilos hagan sonar algo por su nombre.
    ///   SonidoAmbiente.Reproducir("respiracion", puerta.position);
    ///   SonidoAmbiente.Reproducir("Sonido Persiana", punto.position);   // también los nombres de los puntos del mapa
    ///   SonidoAmbiente.Parar("niebla_rendija");
    /// Ids de diálogos: respiracion, tarareo, ropa_humeda, niebla_rendija, golpe, pasos_cojos, silencio_largo.
    /// Ids del mapa (PuntoSonido de Valdara): radio_casa, tele_nieve, farola_zumbido, perro_lejano, persiana, puerta_batiendo,
    /// fuente_goteo, pasos_esquina, campanario_viento, tarareo_lejano, generador_dispensario.
    /// Otros: goteo, extractores, crujido_madera, crujido_metal, golpe_doble, pasos_falsos.
    /// Un id desconocido avisa una vez en la consola y no suena. Nunca lanza excepción.
    /// </summary>
    public static class SonidoAmbiente
    {
        /// <summary>Hace sonar un id en un punto. Devuelve false si el id no se conoce o le falta el clip.</summary>
        public static bool Reproducir(string idAmbiente, Vector3 donde)
        {
            try
            {
                string id = Normalizar(idAmbiente);
                if (id.Length == 0) return false;
                var s = SonidoInquietante.Asegurar();
                var b = s.Banco;
                const string I = "Audio/Inquietante/";
                switch (id)
                {
                    // ---- diálogos (detrás de la puerta: cerca, poco alcance)
                    case "respiracion":
                        return Uno(s, b.Uno(I + "Cuerpos", "respiracion"), donde, 0.55f, 8f, Random.Range(0.92f, 1.02f));
                    case "tarareo":
                        return Uno(s, b.Uno(I + "Cuerpos", "tarareo"), donde, 0.4f, 25f, Random.Range(0.97f, 1.0f));
                    case "ropa_humeda":
                        s.Tocar3D(b.Uno(I + "Ropa", "ropa_humeda"), donde, 0.5f, Random.Range(0.85f, 0.95f), 6f);
                        return Uno(s, b.Uno(I + "Ropa", "ropa_humeda"), donde + Vector3.up * 0.3f, 0.4f, 6f, Random.Range(0.85f, 0.95f), Random.Range(0.35f, 0.6f));
                    case "niebla_rendija":
                        return Bucle(s, id, b.Clip(I + "Aire/niebla_rendija_bucle"), donde, 0.4f, 6f, 30f);
                    case "golpe":
                    case "golpe_doble":
                    case "golpes":
                        // Siempre el mismo (el 1): los dos golpes que ya has oído.
                        return Uno(s, b.Clip(I + "Puertas/golpe_doble_1"), donde, 0.9f, 25f, 1f);
                    case "pasos_cojos":
                    {
                        Vector3 hacia = s.Pies() - donde;
                        // Se alejan de la puerta, a lo largo de la fachada (no hacia el jugador).
                        s.PasosCojos(donde, Vector3.Cross(Vector3.up, hacia.sqrMagnitude > 0.01f ? hacia.normalized : Vector3.forward), 4,
                                     BosqueSonido.Superficie.Madera);
                        return true;
                    }
                    case "silencio_largo":
                        Silencio.HuecoAntes(3f, "silencio_largo");     // Hilo sonido y silencio: el hueco del director
                        s.SilenciarAmbiente(14f, true);
                        return true;
                    case "pasos_falsos":
                        s.ForzarPasoFalso();
                        return true;

                    // ---- pueblo (puntos con nombre del mapa)
                    case "radio_casa":
                        return Bucle(s, id, b.Clip("Audio/Sint/estatica_radio_bucle"), donde, 0.22f, 9f);
                    case "tele_nieve":
                        return Bucle(s, id, b.Clip("Audio/Sint/tele_nieve_bucle"), donde, 0.25f, 8f);
                    case "farola_zumbido":
                        return Bucle(s, id, b.Clip("Audio/Sint/zumbido_electrico_bucle"), donde, 0.2f, 7f);
                    case "generador_dispensario":
                        return Bucle(s, id, b.Clip("Audio/Sint/generador_bucle"), donde, 0.35f, 20f);
                    case "fuente_goteo":
                        return Bucle(s, id, b.Clip(I + "Agua/goteo_bucle"), donde, 0.4f, 10f);
                    case "extractores":
                        return Bucle(s, id, b.Clip(I + "Maquinas/extractores_bucle"), donde, 0.8f, 35f);
                    case "persiana":
                        return Uno(s, b.Uno(I + "Pueblo", "persiana"), donde, 0.5f, 25f, Random.Range(0.9f, 1.05f));
                    case "puerta_batiendo":
                        return Uno(s, b.Clip("Audio/Sint/golpe_puerta"), donde, 0.5f, 20f, Random.Range(0.6f, 0.72f));
                    case "campanario_viento":
                        return Uno(s, b.Clip(I + "Pueblo/campana_viento"), donde, 0.35f, 70f, Random.Range(0.98f, 1.01f));
                    case "tarareo_lejano":
                    {
                        // Como bucle con nombre que dura una pasada: así se puede cortar si Daniel se acerca (Parar).
                        var c = b.Uno(I + "Cuerpos", "tarareo");
                        return c != null && Bucle(s, id, c, donde, 0.3f, 40f, Mathf.Max(1f, c.length - 1.5f));
                    }
                    case "perro_lejano":
                        // No se sintetiza (sonaría falso): suena solo si alguien añade Inquietante/Pueblo/perro_lejano_N.wav (ver doc).
                        // Hilo sonido y silencio: si no está en Inquietante/Pueblo, la grabación que sí hay en Audio/Real.
                    {
                        var perro = b.Hay(I + "Pueblo", "perro_lejano") ? b.Uno(I + "Pueblo", "perro_lejano") : b.Uno("Audio/Real", "perro_lejano");
                        return Uno(s, perro, donde, 0.4f, 140f, Random.Range(0.95f, 1.05f));
                    }
                    case "pasos_esquina":
                    {
                        Vector3 dir = Vector3.Cross(Vector3.up, (s.Pies() - donde).sqrMagnitude > 0.01f ? (s.Pies() - donde).normalized : Vector3.forward);
                        float t = 0f;
                        int n = Random.Range(3, 5);
                        for (int i = 0; i < n; i++) { s.PisadaEn(BosqueSonido.Superficie.Hormigon, donde + dir * (0.7f * i), 0.4f, 18f, t); t += Random.Range(0.5f, 0.6f); }
                        return true;
                    }

                    // ---- sueltos
                    case "goteo":
                        return Uno(s, b.Uno(I + "Agua", "gota"), donde, 0.4f, 10f, Random.Range(0.9f, 1.1f));
                    case "crujido_madera":
                        return Uno(s, b.Uno(I + "Crujidos", "madera"), donde, 0.4f, 16f, Random.Range(0.85f, 1.1f));
                    case "crujido_metal":
                        return Uno(s, b.Uno(I + "Crujidos", "metal"), donde, 0.4f, 22f, Random.Range(0.85f, 1.1f));
                }
                if (desconocidos.Add(id)) Debug.LogWarning("[Sonido] Id de ambiente desconocido: «" + idAmbiente + "». No suena.");
                return false;
            }
            catch (System.Exception x)
            {
                Debug.LogWarning("[Sonido] Reproducir «" + idAmbiente + "»: " + x.Message);
                return false;
            }
        }

        /// <summary>Sin punto: usa el objeto «Sonido …» del mapa si existe; si no, suena a dos metros detrás del jugador.</summary>
        public static bool Reproducir(string idAmbiente)
        {
            var go = string.IsNullOrEmpty(idAmbiente) ? null : GameObject.Find(idAmbiente);
            if (go == null && !string.IsNullOrEmpty(idAmbiente)) go = GameObject.Find("Sonido " + idAmbiente);
            if (go != null) return Reproducir(idAmbiente, go.transform.position);
            var s = SonidoInquietante.Asegurar();
            var o = s.Oyente();
            Vector3 donde = o != null ? o.position - o.forward * 2f : s.Pies();
            return Reproducir(idAmbiente, donde);
        }

        /// <summary>Apaga un bucle por id (niebla_rendija, radio_casa…). Los sueltos terminan solos.</summary>
        public static void Parar(string idAmbiente)
        {
            var s = SonidoInquietante.Instancia;
            if (s != null) s.PararBucle(Normalizar(idAmbiente));
        }

        /// <summary>«Sonido Radio casa» → «radio_casa»; «Respiración» → «respiracion».</summary>
        public static string Normalizar(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            string s = id.Trim().ToLowerInvariant();
            if (s.StartsWith("sonido ")) s = s.Substring(7);
            var sb = new System.Text.StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case 'á': c = 'a'; break; case 'é': c = 'e'; break; case 'í': c = 'i'; break;
                    case 'ó': c = 'o'; break; case 'ú': case 'ü': c = 'u'; break; case 'ñ': c = 'n'; break;
                    case ' ': case '-': c = '_'; break;
                }
                sb.Append(c);
            }
            return sb.ToString();
        }

        static readonly HashSet<string> desconocidos = new HashSet<string>();

        static bool Uno(SonidoInquietante s, AudioClip c, Vector3 donde, float vol, float alcance, float tono, float demora = 0f)
        {
            if (c == null) return false;
            s.Tocar3D(c, donde, vol, tono, alcance, demora);
            return true;
        }

        static bool Bucle(SonidoInquietante s, string id, AudioClip c, Vector3 donde, float vol, float alcance, float segundos = 0f)
        {
            if (c == null) return false;
            s.Bucle(id, c, donde, vol, alcance, segundos);
            return true;
        }

        // ================================================================== arranque solo en Valdara

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AlCargar()
        {
            SceneManager.sceneLoaded -= AlCargarEscena;
            SceneManager.sceneLoaded += AlCargarEscena;
            Arrancar();
        }

        static void AlCargarEscena(Scene e, LoadSceneMode m) { Arrancar(); }

        /// <summary>
        /// En el bosque la capa la crea BosqueSonido. En una escena con «PUEBLO DE VALDARA» y sin BosqueJuego la crea aquí:
        /// pone BosqueSonido en el jugador (EntornoWalker), pasos propios y el motor de los puntos con nombre.
        /// </summary>
        static void Arrancar()
        {
            try
            {
                if (GameObject.Find("PUEBLO DE VALDARA") == null) return;
                if (UnityEngine.Object.FindAnyObjectByType<BosqueJuego>() != null) return;
                var walker = UnityEngine.Object.FindAnyObjectByType<EntornoWalker>();
                if (walker != null)
                {
                    var bs = BosqueSonido.Crear(walker.transform);     // su Preparar engancha SonidoInquietante (Hilo sonido)
                    if (walker.GetComponent<PasosAutonomos>() == null) walker.gameObject.AddComponent<PasosAutonomos>().sonido = bs;
                }
                var s = SonidoInquietante.Asegurar();
                if (s.GetComponent<PuntosAmbiente>() == null) s.gameObject.AddComponent<PuntosAmbiente>();
            }
            catch (System.Exception x) { Debug.LogWarning("[Sonido] Arranque en Valdara: " + x.Message); }
        }
    }
}
