using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheFog.EditorTools.Entorno
{
    /// <summary>
    /// Al pulsar Play en el editor siempre arranca el juego (primera escena habilitada de la compilación), tengas abierta la escena que tengas.
    /// Al salir de Play vuelves a la escena en la que estabas. Desactivar: THE FOG → Play arranca el juego.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayArrancaJuego
    {
        const string Pref = "TheFog.PlayArrancaJuego";
        const string Menu = "THE FOG/Play arranca el juego";

        // Escenas de entorno que se prueban tal cual: con una de estas abierta, Play arranca en ella.
        // Hilo mapa: se añade Valdara.unity para que Play pruebe el pueblo directamente.
        static readonly string[] Propias = { "Assets/Scenes/Bosque.unity", "Assets/Scenes/Valdara.unity" };

        static PlayArrancaJuego()
        {
            EditorApplication.delayCall += Aplicar;
            EditorSceneManager.activeSceneChangedInEditMode += (a, b) => Aplicar();
            EditorSceneManager.sceneOpened += (s, m) => Aplicar();
            EditorSceneManager.sceneSaved += s => Aplicar();
        }

        static bool Activo
        {
            get => EditorPrefs.GetBool(Pref, true);
            set => EditorPrefs.SetBool(Pref, value);
        }

        static void Aplicar()
        {
            bool propia = System.Array.IndexOf(Propias, EditorSceneManager.GetActiveScene().path) >= 0;
            var inicio = System.Array.Find(EditorBuildSettings.scenes, escena => escena.enabled);
            EditorSceneManager.playModeStartScene = Activo && !propia && inicio != null
                ? AssetDatabase.LoadAssetAtPath<SceneAsset>(inicio.path) : null;
        }

        [MenuItem(Menu)]
        static void Alternar() { Activo = !Activo; Aplicar(); }

        [MenuItem(Menu, true)]
        static bool AlternarCheck() { Menu.ToString(); UnityEditor.Menu.SetChecked(Menu, Activo); return true; }
    }
}
