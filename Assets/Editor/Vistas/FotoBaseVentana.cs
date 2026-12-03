using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TheFog.EditorVistas
{
    /// <summary>
    /// Coordinador, 2/12/2026: la foto base de la ventana, para repintarla (ChatGPT) con la estética del juego.
    /// Misma cámara que la ventana del juego (EngancheVistas2.CamaraVentana): 0,32 m por fuera del cristal, a 1,52 m,
    /// girada hacia la furgoneta (±45° × 0,85), 5° hacia abajo, 58° de campo, 16:9. Saca dos fotos a 1920 × 1080:
    /// con la niebla de la escena y sin niebla, en tools/ventana/base/ (fuera de Assets: Unity no las importa).
    /// Funciona con la escena del bosque abierta, en edición o en Play.
    /// </summary>
    public static class FotoBaseVentana
    {
        const int Ancho = 1920, Alto = 1080;

        [MenuItem("THE FOG/Ventana/Foto base para pintar")]
        public static void Sacar()
        {
            var casaGo = GameObject.Find("CASA DE DANIEL");
            if (casaGo == null && !Application.isPlaying)
            {
                string escena = "Assets/Scenes/Bosque.unity";
                if (File.Exists(escena) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    EditorSceneManager.OpenScene(escena);
                    casaGo = GameObject.Find("CASA DE DANIEL");
                }
            }
            if (casaGo == null) { Debug.LogError("[Ventana] No encuentro «CASA DE DANIEL»: abre Bosque.unity."); return; }
            var casa = casaGo.transform;
            var ventana = BuscarVentana(casa);
            if (ventana == null) { Debug.LogError("[Ventana] No encuentro la ventana de la casa."); return; }

            Vector3 pos; Quaternion rot;
            Pose(casa, ventana, out pos, out rot);

            string carpeta = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "tools", "ventana", "base"));
            Directory.CreateDirectory(carpeta);
            bool niebla = RenderSettings.fog;
            try
            {
                Foto(pos, rot, Path.Combine(carpeta, "ventana_base_unity.png"));
                RenderSettings.fog = false;
                Foto(pos, rot, Path.Combine(carpeta, "ventana_base_unity_sin_niebla.png"));
            }
            finally { RenderSettings.fog = niebla; }
            File.WriteAllText(Path.Combine(carpeta, "camara.txt"),
                "pos " + pos.ToString("F3") + "\nrot " + rot.eulerAngles.ToString("F2") + "\ncampo 58\n" + Ancho + "x" + Alto + "\n");
            Debug.Log("[Ventana] Fotos base en " + carpeta);
            EditorUtility.RevealInFinder(Path.Combine(carpeta, "ventana_base_unity.png"));
        }

        static Transform BuscarVentana(Transform casa)
        {
            foreach (string n in new[] { "Ventana", "ventana_cortinas", "Windows_C_001" })
            {
                var t = Hijo(casa, n);
                if (t != null) return t;
            }
            foreach (string n in new[] { "Ventana", "ventana_cortinas", "Windows_C_001" })
            {
                var go = GameObject.Find(n);
                if (go != null) return go.transform;
            }
            return null;
        }

        static Transform Hijo(Transform t, string nombre)
        {
            if (t.name == nombre) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var r = Hijo(t.GetChild(i), nombre);
                if (r != null) return r;
            }
            return null;
        }

        /// <summary>La fórmula de EngancheVistas2.CamaraVentana (si cambia allí, cambiar aquí).</summary>
        static void Pose(Transform casa, Transform ventana, out Vector3 pos, out Quaternion rot)
        {
            Vector3 centro = ventana.position;
            var col = ventana.GetComponentInChildren<Collider>();
            if (col != null) centro = col.bounds.center;
            else
            {
                var rd = ventana.GetComponentInChildren<Renderer>();
                if (rd != null) centro = rd.bounds.center;
            }
            Vector3 local = casa.InverseTransformPoint(centro);
            Vector3 normal = casa.TransformDirection(local.z >= 0f ? Vector3.forward : Vector3.back);
            normal.y = 0f; normal.Normalize();
            pos = casa.TransformPoint(new Vector3(local.x, 1.52f, local.z)) + normal * 0.32f;
            Vector3 dir = normal;
            Transform furgo = null;
            foreach (var ex in UnityEngine.Object.FindObjectsByType<TheFog.Entorno.Examinable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (ex != null && ex.rotulo == "mirar la furgoneta") { furgo = ex.transform; break; }
            if (furgo == null) { var go = GameObject.Find("Coche"); if (go != null) furgo = go.transform; }
            if (furgo != null)
            {
                Vector3 a = furgo.position - pos; a.y = 0f;
                if (a.sqrMagnitude > 1f)
                {
                    float ang = Mathf.Clamp(Vector3.SignedAngle(normal, a.normalized, Vector3.up), -45f, 45f);
                    dir = Quaternion.Euler(0f, ang * 0.85f, 0f) * normal;
                }
            }
            rot = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(5f, 0f, 0f);
        }

        static void Foto(Vector3 pos, Quaternion rot, string archivo)
        {
            var rt = new RenderTexture(Ancho, Alto, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            rt.Create();
            var go = new GameObject("VENTANA · CÁMARA DE LA FOTO BASE") { hideFlags = HideFlags.HideAndDontSave };
            var tex = new Texture2D(Ancho, Alto, TextureFormat.RGB24, false);
            try
            {
                var cam = go.AddComponent<Camera>();
                var principal = Camera.main;
                if (principal != null) cam.CopyFrom(principal);
                else { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = RenderSettings.fogColor; }
                var datos = cam.GetUniversalAdditionalCameraData();
                if (principal != null && datos != null)
                {
                    var suyos = principal.GetUniversalAdditionalCameraData();
                    if (suyos != null) { datos.renderPostProcessing = suyos.renderPostProcessing; datos.antialiasing = suyos.antialiasing; }
                }
                cam.transform.SetPositionAndRotation(pos, rot);
                cam.fieldOfView = 58f;
                cam.aspect = (float)Ancho / Alto;
                cam.nearClipPlane = 0.05f;
                cam.targetTexture = rt;
                cam.Render();
                var antes = RenderTexture.active;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, Ancho, Alto), 0, 0);
                tex.Apply();
                RenderTexture.active = antes;
                cam.targetTexture = null;
                File.WriteAllBytes(archivo, tex.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(tex);
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
            }
        }
    }
}
