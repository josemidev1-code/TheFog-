using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheFog.EditorTools.Build
{
    /// <summary>
    /// Hilo menú: el ejecutable de Windows de la demo.
    ///   · THE FOG → Compilar → Poner escenas de la demo: deja en Build Settings, en este orden y solas, Menu, Bosque y
    ///     Valdara (los prototipos antiguos salen de la compilación, no del proyecto).
    ///   · THE FOG → Compilar → Windows: construye la escena del menú si falta, comprueba que existen Bosque y Valdara,
    ///     pone las escenas, ajusta lo mínimo del reproductor (nombre, pantalla completa en ventana) y genera
    ///     Builds/Windows/THE FOG.exe (64 bits). Al acabar abre la carpeta.
    ///   · Desde la línea de comandos: Unity.exe -batchmode -quit -projectPath … -executeMethod
    ///     TheFog.EditorTools.Build.CompilarWindows.DesdeLineaDeComandos  (sale con 0 si va bien). Necesita Unity Hub abierto.
    /// Pasos para una persona: docs/hilos/compilar.md.
    /// </summary>
    public static class CompilarWindows
    {
        public const string Menu = ConstructorMenu.RutaEscena;
        public const string Bosque = "Assets/Scenes/Bosque.unity";
        public const string Valdara = "Assets/Scenes/Valdara.unity";
        public const string Carpeta = "Builds/Windows";
        public const string Ejecutable = "THE FOG.exe";

        public static readonly string[] EscenasDemo = { Menu, Bosque, Valdara };

        [MenuItem("THE FOG/Compilar/Poner escenas de la demo en Build Settings", false, 20)]
        public static void PonerEscenasDesdeMenu()
        {
            var faltan = PonerEscenas();
            if (faltan.Count > 0)
                EditorUtility.DisplayDialog("THE FOG", "Escenas puestas, pero faltan estas (genéralas antes de compilar):\n\n" + string.Join("\n", faltan.ToArray()), "Vale");
        }

        /// <summary>Menu, Bosque y Valdara, en ese orden y solas. Devuelve las que no existen (se ponen igual, sin marcar).</summary>
        public static List<string> PonerEscenas()
        {
            var faltan = new List<string>();
            var lista = new List<EditorBuildSettingsScene>();
            foreach (string ruta in EscenasDemo)
            {
                bool existe = File.Exists(ruta);
                if (!existe) faltan.Add(ruta);
                lista.Add(new EditorBuildSettingsScene(ruta, existe));
            }
            EditorBuildSettings.scenes = lista.ToArray();
            Debug.Log("[Compilar] Build Settings: " + string.Join(" → ", EscenasDemo) + (faltan.Count > 0 ? " (faltan: " + string.Join(", ", faltan.ToArray()) + ")" : ""));
            return faltan;
        }

        [MenuItem("THE FOG/Compilar/Windows", false, 0)]
        public static void CompilarDesdeMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string error;
            var r = Compilar(out error);
            if (r == null) { EditorUtility.DisplayDialog("THE FOG", "No se ha compilado:\n\n" + error, "Vale"); return; }
            var s = r.summary;
            bool ok = s.result == BuildResult.Succeeded;
            string texto = ok
                ? "Compilado en " + Path.GetFullPath(Path.Combine(Carpeta, Ejecutable)) + "\n\n" + (s.totalSize / (1024 * 1024)) + " MB · " + s.totalTime.ToString(@"mm\:ss") + " · " + s.totalWarnings + " avisos"
                : "La compilación ha fallado (" + s.result + ", " + s.totalErrors + " errores). Mira la consola.";
            EditorUtility.DisplayDialog("THE FOG", texto, "Vale");
            if (ok) EditorUtility.RevealInFinder(Path.Combine(Carpeta, Ejecutable));
        }

        /// <summary>Para -executeMethod: sale de Unity con 0 si compila y 1 si no.</summary>
        public static void DesdeLineaDeComandos()
        {
            string error;
            var r = Compilar(out error);
            bool ok = r != null && r.summary.result == BuildResult.Succeeded;
            if (!ok) Debug.LogError("[Compilar] " + (r == null ? error : "Resultado: " + r.summary.result + ", " + r.summary.totalErrors + " errores"));
            EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>Hace todo. null (con error) si falta algo antes de empezar.</summary>
        public static BuildReport Compilar(out string error)
        {
            error = null;
            if (!File.Exists(Menu))
            {
                Debug.Log("[Compilar] No hay escena del menú: se construye.");
                if (!ConstructorMenu.Construir()) { error = "No se pudo construir la escena del menú (" + Menu + "). Mira la consola."; return null; }
            }
            var faltan = PonerEscenas();
            if (faltan.Contains(Bosque)) { error = "Falta " + Bosque + ": THE FOG → Bosque → 2. Construir escena del bosque."; return null; }
            if (faltan.Contains(Valdara))
                Debug.LogWarning("[Compilar] Falta " + Valdara + " (THE FOG → Valdara → 1): el ejecutable no tendrá viaje al pueblo; el día seguirá en el cuartel.");

            PlayerSettings.productName = "THE FOG";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;

            Directory.CreateDirectory(Carpeta);
            var opciones = new BuildPlayerOptions
            {
                scenes = EscenasDemo.Where(File.Exists).ToArray(),
                locationPathName = Path.Combine(Carpeta, Ejecutable),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            };
            Debug.Log("[Compilar] Compilando " + opciones.locationPathName + " con " + string.Join(", ", opciones.scenes));
            var informe = BuildPipeline.BuildPlayer(opciones);
            if (informe != null) Debug.Log("[Compilar] " + informe.summary.result + " · " + (informe.summary.totalSize / (1024 * 1024)) + " MB · " + informe.summary.totalTime);
            return informe;
        }
    }
}
