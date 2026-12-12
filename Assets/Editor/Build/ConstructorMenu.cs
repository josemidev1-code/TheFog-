using TheFog.Menu;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheFog.EditorTools.Build
{
    /// <summary>
    /// Hilo menú: construye Assets/Scenes/Menu.unity, la escena del menú principal. No se edita a mano: se rehace con
    /// THE FOG → Compilar → Construir escena del menú (y la compilación de Windows la rehace si falta).
    ///
    /// Hilo menú 2: la escena ya no es la torre en la niebla. Es el escritorio a oscuras de la imagen de Josemi
    /// (Resources/Menu/menu_fondo.png), que pinta MenuPrincipal a pantalla completa (16:9, con bandas negras si hace falta)
    /// con todo lo del menú en la pantalla del monitor. Aquí solo hay una cámara en negro (con el oído) y el objeto del menú.
    /// Nada en 3D: no se coloca ningún objeto en escena. Sin niebla ni luces (la imagen ya trae su luz).
    /// </summary>
    public static class ConstructorMenu
    {
        public const string RutaEscena = "Assets/Scenes/Menu.unity";

        [MenuItem("THE FOG/Compilar/Construir escena del menú", false, 10)]
        public static void ConstruirDesdeMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Construir();
        }

        /// <summary>Rehace y guarda la escena. Devuelve false si falta algo imprescindible (lo dice en la consola).</summary>
        public static bool Construir()
        {
            if (AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Menu/menu_fondo.png") == null)
                Debug.LogWarning("[Menú] Falta Assets/Resources/Menu/menu_fondo.png: el menú se verá sobre negro.");

            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;

            // La cámara: solo limpia a negro (todo lo demás es IMGUI) y lleva el oído.
            var camGo = new GameObject("Cámara del menú");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.cullingMask = 0;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 10f;
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();

            // El escritorio, el monitor, la secuencia de logos y sus sonidos (la música la pone el hilo sonido: MusicaMenu).
            new GameObject("MENÚ PRINCIPAL").AddComponent<MenuPrincipal>();

            bool ok = EditorSceneManager.SaveScene(escena, RutaEscena);
            Debug.Log(ok ? "[Menú] Escena del menú construida: " + RutaEscena + " (escritorio)." : "[Menú] No se pudo guardar " + RutaEscena);
            return ok;
        }
    }
}
