using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheFog.Partida.EditorTools
{
    /// <summary>
    /// Menús del motor de partida. No reconstruye ni regenera escenas: el primero añade un objeto a la escena abierta
    /// (como hacerlo a mano) y la deja marcada sin guardar; el segundo solo lee los datos.
    /// </summary>
    public static class MenuPartida
    {
        [MenuItem("THE FOG/Partida/Añadir motor de partida a la escena")]
        static void Anadir()
        {
            var existente = UnityEngine.Object.FindAnyObjectByType<ArranquePartida>();
            if (existente != null)
            {
                Selection.activeGameObject = existente.gameObject;
                Debug.Log("[Partida] La escena ya tiene un motor de partida: " + existente.gameObject.name);
                return;
            }
            var go = new GameObject("MotorPartida");
            go.AddComponent<ArranquePartida>();
            go.AddComponent<DepuracionPartida>();
            Undo.RegisterCreatedObjectUndo(go, "Añadir motor de partida");
            EditorSceneManager.MarkSceneDirty(go.scene);
            Selection.activeGameObject = go;
            Debug.Log("[Partida] Añadido «MotorPartida» (sin guardar la escena). Entra en Play y pulsa F9 para el panel.");
        }

        [MenuItem("THE FOG/Partida/Validar cartas y vecinos")]
        static void Validar()
        {
            var cat = CargadorPartida.CargarCatalogo();
            var errores = cat.Validar();
            foreach (string e in errores) Debug.LogWarning("[Partida] " + e);
            Debug.Log("[Partida] " + cat.cartas.Count + " cartas y " + cat.vecinos.Count + " vecinos: "
                      + (errores.Count == 0 ? "OK" : errores.Count + " errores (ver avisos)"));
        }
    }
}
