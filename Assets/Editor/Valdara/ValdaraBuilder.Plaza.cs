using System.Collections.Generic;
using TheFog.EditorTools.Entorno;
using UnityEditor;
using UnityEngine;

namespace TheFog.EditorTools.Valdara
{
    public static partial class ValdaraBuilder
    {
        // La llamada va después de CosasDeTripo. Las posiciones son locales a las piezas de PuebloBuilder.
        // No se recalculan los pivotes: el origen de Campanas está al pie de la torre.
        static void PlazaDeCodex(Transform pueblo, Transform vida)
        {
            var plaza = pueblo.Find("Plaza mayor");
            if (plaza == null) { faltan.Add("Plaza mayor de Valdara"); return; }

            var fuente = plaza.Find("Fuente");
            if (MontarEnPlaza(fuente, "FuenteOchavada"))
                OcultarPiezasDePlaza(fuente, "Pilon", "Agua", "Pilar", "Taza", "Cano");

            var ayto = plaza.Find("Ayuntamiento");
            if (MontarEnPlaza(ayto, "CasaConsistorial"))
                OcultarPiezasDePlaza(ayto, "Fachada", "Zocalo", "Imposta", "Dintel", "Jamba",
                    "Alfeizar", "Hoja", "Cristal", "Reja", "LosaBalcon", "Barandilla", "BarandillaLado",
                    "Espadana", "Reloj", "Aguja", "Mastil");

            var iglesia = plaza.Find("Iglesia");
            if (MontarEnPlaza(iglesia, "PortadaIglesia"))
            {
                OcultarPiezasDePlaza(iglesia, "Fachada", "Dintel", "Jamba", "Portalon", "Dovela");
                // El vidrio conserva el nombre que usa ApagarPueblo. No cambia las ventanas de las casas.
                var vidrio = iglesia.Find("Roseton");
                if (vidrio != null)
                {
                    // Color cálido visible en el apagón sin depender de la variante iluminada del vidrio.
                    var shader = Shader.Find("Universal Render Pipeline/Unlit");
                    var cristal = vidrio.GetComponent<MeshRenderer>();
                    if (shader != null && shader.isSupported && cristal != null)
                    {
                        string ruta = ArquiKit.MatDir + "/Valdara_RosetonAmbar.mat";
                        var ambar = AssetDatabase.LoadAssetAtPath<Material>(ruta);
                        if (ambar == null)
                        {
                            ambar = new Material(shader);
                            ambar.SetColor("_BaseColor", new Color(1f, .68f, .33f, 1f));
                            AssetDatabase.CreateAsset(ambar, ruta);
                        }
                        cristal.sharedMaterial = ambar;
                    }
                    vidrio.localPosition = new Vector3(0f, 5.9f, -0.07f);
                    vidrio.localScale = new Vector3(1.52f, 1.05f, 1f);
                }
                else faltan.Add("vidrio del rosetón de la iglesia");
            }
            var bar = plaza.Find("Bar");
            if (MontarEnPlaza(bar, "FrenteBar"))
                OcultarPiezasDePlaza(bar, "Zocalo", "Toldo", "Letrero");
            var torre = plaza.Find("Iglesia/Campanario");
            if (MontarEnPlaza(torre, "Campanas"))
                OcultarPiezasDePlaza(torre, "Cornisa", "Chapitel", "Cruz", "CruzBrazo", "Campana");
            HuecosDeValdara(pueblo, torre);
        }

        // Muro admite huecos en una sola fila. Si hay dos a la misma X, el paño inferior
        // del segundo tapa el primero. Separamos por planta solo en esta escena.
        static void HuecosDeValdara(Transform pueblo, Transform torre)
        {
            if (torre != null)
            {
                foreach (Transform cara in torre)
                {
                    if (cara.name != "Cara") continue;
                    var muro = cara.Find("Muro");
                    if (muro == null || cara.Find("Campanas altas") != null) continue;
                    var original = muro.GetComponentInChildren<MeshRenderer>();
                    if (original == null) continue;
                    var a = new Vector3(-2.1f, 0, -1.75f);
                    var b = new Vector3( 2.1f, 0, -1.75f);
                    ArquiKit.Muro(cara, "Saetera", a, b, .7f, 0, 12.9f, original.sharedMaterial, false,
                        new ArquiKit.Hueco(2.1f, .35f, 7.65f, 8.55f));
                    ArquiKit.Muro(cara, "Campanas altas", a, b, .7f, 12.9f, 17f, original.sharedMaterial, false,
                        new ArquiKit.Hueco(2.1f, 1.2f, 13.6f, 16f));
                    OcultarPiezasDePlaza(cara, "Muro");
                }
            }

            int reparadas = 0;
            foreach (var casa in pueblo.GetComponentsInChildren<Transform>(true))
            {
                if (!casa.name.StartsWith("Casa ") || casa.Find("Fachada alta") != null) continue;
                var muro = casa.Find("Fachada");
                if (muro == null) continue;  // Tripo no usa los muros de piezas
                var original = muro.GetComponentInChildren<MeshRenderer>();
                if (original == null) continue;
                var caja = LimitesLocalesEn(muro.gameObject, casa);
                if (caja.size.y < 5f || caja.size.y > 6.3f) continue;
                var bajos = new List<ArquiKit.Hueco>();
                var altos = new List<ArquiKit.Hueco>();
                // Marco deja un dintel y dos jambas por hueco. Leerlos mantiene la semilla
                // y no cambia la puerta, el cristal ni los puntos de interacción del guion.
                foreach (Transform dintel in casa)
                {
                    if (dintel.name != "Dintel") continue;
                    var d = LimitesLocalesEn(dintel.gameObject, casa);
                    foreach (Transform jamba in casa)
                    {
                        if (jamba.name != "Jamba") continue;
                        var j = LimitesLocalesEn(jamba.gameObject, casa);
                        if (Mathf.Abs(j.max.y - d.max.y) > .005f || Mathf.Abs(j.min.x - d.min.x) > .005f) continue;
                        var lista = d.max.y < 2.9f ? bajos : altos;
                        lista.Add(new ArquiKit.Hueco(d.center.x - caja.min.x, d.size.x, Mathf.Max(0f,j.min.y), d.max.y));
                        break;
                    }
                }
                if (bajos.Count == 0 || bajos.Count != altos.Count) continue;
                var a = new Vector3(caja.min.x, 0, caja.center.z);
                var b = new Vector3(caja.max.x, 0, caja.center.z);
                bool habitable = !casa.name.Contains("abandonada");
                ArquiKit.Muro(casa, "Fachada baja", a, b, caja.size.z, 0, 2.9f, original.sharedMaterial, habitable, bajos.ToArray());
                ArquiKit.Muro(casa, "Fachada alta", a, b, caja.size.z, 2.9f, caja.max.y, original.sharedMaterial, habitable, altos.ToArray());
                OcultarPiezasDePlaza(casa, "Fachada");
                if (habitable)
                    foreach (var c in muro.GetComponentsInChildren<BoxCollider>()) c.enabled = false;
                reparadas++;
            }
            puestos.Add("fachadas de dos plantas con huecos separados: " + reparadas);
        }


        static bool MontarEnPlaza(Transform raiz, string nombre)
        {
            const string dir = "Assets/Models/Retro/Valdara/Plaza/";
            if (raiz == null) { faltan.Add("anclaje de " + nombre); return false; }
            if (raiz.Find(nombre) != null) return true;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(dir + nombre + ".glb");
            if (prefab == null || prefab.GetComponentInChildren<MeshRenderer>() == null)
            {
                faltan.Add(nombre + " sin importar, se conserva la geometría anterior");
                return false;
            }
            var pieza = PrefabUtility.InstantiatePrefab(prefab, raiz) as GameObject;
            if (pieza == null) { faltan.Add("instancia de " + nombre); return false; }
            pieza.name = nombre;
            pieza.transform.localPosition = Vector3.zero;
            pieza.transform.localRotation = Quaternion.Euler(0, 180, 0) * prefab.transform.localRotation;
            pieza.transform.localScale = prefab.transform.localScale;
            foreach (Transform t in pieza.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
            puestos.Add("plaza de Valdara / " + nombre);
            return true;
        }

        // Los BoxCollider originales, el sonido y los puntos del guion siguen en su jerarquía.
        static void OcultarPiezasDePlaza(Transform padre, params string[] nombres)
        {
            foreach (Transform hijo in padre)
                if (System.Array.IndexOf(nombres, hijo.name) >= 0)
                    foreach (var m in hijo.GetComponentsInChildren<MeshRenderer>(true)) m.enabled = false;
        }
    }
}
