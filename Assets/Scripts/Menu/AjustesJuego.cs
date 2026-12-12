using System;
using System.Collections.Generic;
using TheFog.Entorno;
using TheFog.Partida;
using TheFog.Puesto;
using UnityEngine;

namespace TheFog.Menu
{
    /// <summary>Textos de servicio del menú (Resources/Menu/menu.json).</summary>
    [Serializable]
    public class DatosMenu
    {
        public const string Recurso = "Menu/menu";
        public int version = 1;
        public string titulo = "THE FOG";
        public List<TextoClave> textos = new List<TextoClave>();
        /// <summary>Hilo menú 2: el menú del escritorio (arranque, vida, música, sonidos, créditos).</summary>
        public DatosEscritorio escritorio = new DatosEscritorio();

        static DatosMenu cargados;

        public static DatosMenu Cargar()
        {
            if (cargados != null) return cargados;
            var ta = Resources.Load<TextAsset>(Recurso);
            if (ta != null) { try { cargados = JsonUtility.FromJson<DatosMenu>(ta.text); } catch (Exception ex) { Debug.LogWarning("[Menú] menu.json no se puede leer: " + ex.Message); } }
            if (cargados == null) { Debug.LogWarning("[Menú] Falta Resources/" + Recurso + ".json: el menú enseña las claves."); cargados = new DatosMenu(); }
            return cargados;
        }

        public string T(string clave, params object[] args)
        {
            foreach (var t in textos)
                if (t != null && t.clave == clave)
                    return args != null && args.Length > 0 ? string.Format(t.texto ?? "", args) : (t.texto ?? "");
            return clave;
        }
    }

    /// <summary>
    /// Hilo menú: los ajustes del jugador, guardados en PlayerPrefs y aplicados al momento: volumen general
    /// (AudioListener.volume), sensibilidad del ratón (PInput.MouseSensitivity, la que usa EntornoWalker), pantalla completa
    /// y resolución, brillo (una capa sobre todo, sin tocar la iluminación de las escenas) y tamaño de los subtítulos del
    /// bosque (BosqueInterfaz.EscalaSubtitulos).
    /// </summary>
    public static class AjustesJuego
    {
        const string P = "thefog.ajustes.";
        public const float SensMin = 0.03f, SensMax = 0.21f;
        public static readonly float[] EscalasSubtitulos = { 1f, 1.3f, 1.6f };

        public static float Volumen = 0.8f;
        public static float Sensibilidad = 0.09f;
        public static bool PantallaCompleta = true;
        public static int AnchoPantalla, AltoPantalla;
        /// <summary>-0,5 (más oscuro) a 0,5 (más claro). 0 = como está pensado.</summary>
        public static float Brillo;
        /// <summary>0 normales, 1 grandes, 2 muy grandes.</summary>
        public static int Subtitulos;
        /// <summary>Semilla fija para depurar (0 = cada partida una nueva). Ajuste oculto: F8 en el menú, o «-semilla N».</summary>
        public static int SemillaFija;

        static bool cargados;

        public static void Cargar()
        {
            if (cargados) return;
            cargados = true;
            Volumen = Mathf.Clamp01(PlayerPrefs.GetFloat(P + "volumen", 0.8f));
            Sensibilidad = Mathf.Clamp(PlayerPrefs.GetFloat(P + "sensibilidad", 0.09f), SensMin, SensMax);
            PantallaCompleta = PlayerPrefs.GetInt(P + "completa", 1) == 1;
            AnchoPantalla = PlayerPrefs.GetInt(P + "ancho", 0);
            AltoPantalla = PlayerPrefs.GetInt(P + "alto", 0);
            Brillo = Mathf.Clamp(PlayerPrefs.GetFloat(P + "brillo", 0f), -0.5f, 0.5f);
            Subtitulos = Mathf.Clamp(PlayerPrefs.GetInt(P + "subtitulos", 0), 0, EscalasSubtitulos.Length - 1);
            SemillaFija = Math.Max(0, PlayerPrefs.GetInt(P + "semilla", 0));
            // «THE FOG.exe -semilla 1234» fija la semilla para esa sesión.
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
            {
                int s;
                if (args[i] == "-semilla" && SemillaPartida.Leer(args[i + 1], out s)) SemillaFija = s;
            }
            if (AnchoPantalla <= 0 || AltoPantalla <= 0) { AnchoPantalla = Screen.currentResolution.width; AltoPantalla = Screen.currentResolution.height; }
            Aplicar(true);
        }

        public static void Guardar()
        {
            PlayerPrefs.SetFloat(P + "volumen", Volumen);
            PlayerPrefs.SetFloat(P + "sensibilidad", Sensibilidad);
            PlayerPrefs.SetInt(P + "completa", PantallaCompleta ? 1 : 0);
            PlayerPrefs.SetInt(P + "ancho", AnchoPantalla);
            PlayerPrefs.SetInt(P + "alto", AltoPantalla);
            PlayerPrefs.SetFloat(P + "brillo", Brillo);
            PlayerPrefs.SetInt(P + "subtitulos", Subtitulos);
            PlayerPrefs.SetInt(P + "semilla", SemillaFija);
            PlayerPrefs.Save();
        }

        /// <summary>Aplica todo. pantalla = también resolución y modo (cambiarlos cada fotograma hace parpadear).</summary>
        public static void Aplicar(bool pantalla)
        {
            AudioListener.volume = Volumen;
            PInput.MouseSensitivity = Sensibilidad;
            BosqueInterfaz.EscalaSubtitulos = EscalasSubtitulos[Mathf.Clamp(Subtitulos, 0, EscalasSubtitulos.Length - 1)];
            if (pantalla && !Application.isEditor && AnchoPantalla > 0 && AltoPantalla > 0)
                Screen.SetResolution(AnchoPantalla, AltoPantalla, PantallaCompleta ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }

        /// <summary>Resoluciones de la pantalla, sin repetir (sin contar la frecuencia) y de 800×600 para arriba.</summary>
        public static List<Vector2Int> Resoluciones()
        {
            var l = new List<Vector2Int>();
            foreach (var r in Screen.resolutions)
            {
                var v = new Vector2Int(r.width, r.height);
                if (r.width >= 800 && r.height >= 600 && !l.Contains(v)) l.Add(v);
            }
            var actual = new Vector2Int(AnchoPantalla, AltoPantalla);
            if (actual.x > 0 && !l.Contains(actual)) l.Add(actual);
            if (l.Count == 0) l.Add(new Vector2Int(Mathf.Max(800, Screen.width), Mathf.Max(600, Screen.height)));
            l.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            return l;
        }
    }

    /// <summary>La capa del brillo: un velo negro (más oscuro) o de luz sucia (más claro) por encima de todo.</summary>
    public class CapaBrillo : MonoBehaviour
    {
        void OnGUI()
        {
            float b = AjustesJuego.Brillo;
            if (Mathf.Abs(b) < 0.01f || Event.current.type != EventType.Repaint) return;
            GUI.depth = -30000;
            var previo = GUI.color;
            GUI.color = b < 0f ? new Color(0f, 0f, 0f, -b * 0.75f) : new Color(0.86f, 0.83f, 0.74f, b * 0.22f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previo;
        }
    }
}
