using System.Collections.Generic;
using System.Linq;
using TheFog.Entorno;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace TheFog.EditorTools.Entorno
{
    /// <summary>
    /// Prepara en Unity el personaje de Fred a partir de su FBX (tools/fred_exportar.py):
    ///   · Material propio (URP Lit, mate) con el color y el relieve horneados (Fred_Color.png y Fred_Normal.png, que el
    ///     exportador deja junto al FBX). La carpeta está entre las retro: las texturas entran a 512 px y sin suavizar.
    ///   · Avatar humanoide propio, creado desde el modelo, y comprobación de isValid e isHuman.
    ///   · Las cuatro tomas (Fred_Andar, Fred_Parado, Fred_Llamar, Fred_Esperar) con sus bucles, sin desplazamiento de
    ///     raíz (el ciclo de andar es in situ: a Fred lo mueve FredLlegada) y los dos eventos «Golpe» de Fred_Llamar
    ///     en los fotogramas 20 y 33 de 66, que es donde el nudillo toca la hoja.
    ///   · El controlador (parámetros Velocidad, Ritmo, Llamar y Esperando, los que usa FredLlegada).
    ///   · El prefab Fred.prefab, con Animator y FredEventos: el constructor del bosque lo usa en cuanto existe.
    ///   · Una medida de las tomas ya importadas, sin entrar en Play (MedirTomas): que al llamar la mano llegue a la
    ///     madera en los dos golpes sin atravesarla y que en todas pise el suelo. Unity pasa las tomas por su esqueleto
    ///     humanoide y puede no dejarlas idénticas a las de Blender: aquí se ve.
    /// Se puede repetir. Con -executeMethod sirve en modo batch.
    /// </summary>
    public static class FredPersonaje
    {
        public const string Carpeta = "Assets/Models/Retro/Personajes/Fred";
        const string Fbx = Carpeta + "/Fred.fbx";
        const string Controlador = Carpeta + "/Fred.controller";
        const string Prefab = Carpeta + "/Fred.prefab";
        const float GolpeUno = 20f / 66f, GolpeDos = 33f / 66f;     // tiempo normalizado dentro de Fred_Llamar

        [MenuItem("THE FOG/Fred/1. Preparar personaje (Avatar, animaciones y prefab)")]
        public static void Preparar() { PrepararEn(Fbx, Controlador, Prefab); }

        /// <summary>Lo mismo con otras rutas (para ensayar el montaje con un modelo de prueba sin tocar el definitivo).</summary>
        public static bool PrepararEn(string fbx, string controlador, string prefab)
        {
            var mi = AssetImporter.GetAtPath(fbx) as ModelImporter;
            if (mi == null) { Debug.LogError("[Fred] No encuentro " + fbx + " (expórtalo con tools/fred_exportar.py)."); return false; }

            // ---- Material
            string dir = System.IO.Path.GetDirectoryName(fbx).Replace('\\', '/');
            var material = HacerMaterial(dir + "/" + System.IO.Path.GetFileNameWithoutExtension(fbx) + ".mat", dir + "/Fred_Color.png", dir + "/Fred_Normal.png");

            // ---- Modelo y Avatar
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importAnimation = true;
            mi.importCameras = false; mi.importLights = false; mi.importBlendShapes = true;   // la forma «Puno»: el puño con el que llama
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.SaveAndReimport();   // primero el esqueleto: las tomas se leen ya como humanoides

            // ---- Tomas
            var tomas = new List<ModelImporterClipAnimation>();
            foreach (var d in mi.defaultClipAnimations)
            {
                string nombre = new[] { "Fred_Andar", "Fred_Parado", "Fred_Llamar", "Fred_Esperar" }.FirstOrDefault(n => d.name.Contains(n));
                if (nombre == null) continue;
                d.name = nombre;
                d.loopTime = nombre != "Fred_Llamar";
                d.loopPose = false;
                // Nada de desplazamiento de raíz: giro, altura y avance se quedan en la pose.
                d.lockRootRotation = true; d.lockRootHeightY = true; d.lockRootPositionXZ = true;
                d.keepOriginalOrientation = true; d.keepOriginalPositionY = true; d.keepOriginalPositionXZ = true;
                d.heightFromFeet = false;
                d.events = nombre == "Fred_Llamar"
                    ? new[] { new AnimationEvent { functionName = "Golpe", time = GolpeUno }, new AnimationEvent { functionName = "Golpe", time = GolpeDos } }
                    : new AnimationEvent[0];
                tomas.Add(d);
            }
            if (tomas.Count < 4) Debug.LogWarning("[Fred] El FBX trae " + tomas.Count + " de las 4 tomas esperadas: " + string.Join(", ", tomas.Select(t => t.name)));
            mi.clipAnimations = tomas.ToArray();
            mi.SaveAndReimport();

            var todo = AssetDatabase.LoadAllAssetsAtPath(fbx);
            var avatar = todo.OfType<Avatar>().FirstOrDefault();
            bool avatarBien = avatar != null && avatar.isValid && avatar.isHuman;
            var clips = todo.OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToDictionary(c => c.name, c => c);
            Debug.Log("[Fred] Avatar: " + (avatar == null ? "NO HAY" : "isValid = " + avatar.isValid + ", isHuman = " + avatar.isHuman)
                      + ". Tomas: " + string.Join(", ", clips.Values.Select(c => c.name + " " + c.length.ToString("0.00") + " s" + (c.isLooping ? " (bucle)" : "") + (c.events.Length > 0 ? " [" + c.events.Length + " eventos]" : ""))));
            if (!avatarBien) Debug.LogError("[Fred] El Avatar humanoide no es válido: revisa el esqueleto (cadera, columna, cabeza, brazos, piernas y pies).");

            // ---- Controlador
            AssetDatabase.DeleteAsset(controlador);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(controlador);
            ctrl.AddParameter("Velocidad", AnimatorControllerParameterType.Float);
            ctrl.AddParameter(new AnimatorControllerParameter { name = "Ritmo", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            ctrl.AddParameter("Llamar", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Esperando", AnimatorControllerParameterType.Bool);
            var sm = ctrl.layers[0].stateMachine;
            AnimatorState Estado(string nombre, string clip)
            {
                var s = sm.AddState(nombre);
                AnimationClip c; clips.TryGetValue(clip, out c);
                s.motion = c;
                if (c == null) Debug.LogWarning("[Fred] Falta la toma " + clip);
                return s;
            }
            var parado = Estado("Parado", "Fred_Parado");
            var andar = Estado("Andar", "Fred_Andar");
            var llamar = Estado("Llamar", "Fred_Llamar");
            var esperar = Estado("Esperar", "Fred_Esperar");
            sm.defaultState = parado;
            andar.speedParameterActive = true; andar.speedParameter = "Ritmo";   // el paso se acorta cuando frena ante la puerta

            void Paso(AnimatorState de, AnimatorState a, float mezcla, System.Action<AnimatorStateTransition> condiciones, bool alAcabar = false)
            {
                var t = de.AddTransition(a);
                t.hasExitTime = alAcabar; t.exitTime = 0.97f; t.duration = mezcla; t.hasFixedDuration = true;
                condiciones(t);
            }
            Paso(parado, andar, 0.25f, t => t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Velocidad"));
            Paso(andar, parado, 0.30f, t => t.AddCondition(AnimatorConditionMode.Less, 0.1f, "Velocidad"));
            Paso(esperar, andar, 0.35f, t => t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Velocidad"));
            Paso(parado, llamar, 0.15f, t => t.AddCondition(AnimatorConditionMode.If, 0f, "Llamar"));
            Paso(esperar, llamar, 0.25f, t => t.AddCondition(AnimatorConditionMode.If, 0f, "Llamar"));
            Paso(llamar, esperar, 0.20f, t => t.AddCondition(AnimatorConditionMode.If, 0f, "Esperando"), true);
            Paso(llamar, parado, 0.20f, t => t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Esperando"), true);
            Paso(parado, esperar, 0.50f, t => { t.AddCondition(AnimatorConditionMode.If, 0f, "Esperando"); t.AddCondition(AnimatorConditionMode.Less, 0.1f, "Velocidad"); });
            Paso(esperar, parado, 0.40f, t => t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Esperando"));
            EditorUtility.SetDirty(ctrl);

            // ---- Prefab
            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
            var anim = go.GetComponent<Animator>();
            if (anim == null) anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.avatar = avatar;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;     // los eventos «Golpe» tienen que saltar aunque no se le vea
            if (go.GetComponent<FredEventos>() == null) go.AddComponent<FredEventos>();
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.updateWhenOffscreen = true;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                if (material != null) r.sharedMaterials = r.sharedMaterials.Select(_ => material).ToArray();
            }
            PrefabUtility.SaveAsPrefabAsset(go, prefab);
            Object.DestroyImmediate(go);
            AssetDatabase.SaveAssets();

            // Medidas, para el registro: altura y hacia dónde mira.
            var b = new Bounds(Vector3.zero, Vector3.zero); bool hay = false;
            foreach (var r in modelo.GetComponentsInChildren<Renderer>()) { if (!hay) { b = r.bounds; hay = true; } else b.Encapsulate(r.bounds); }
            int tris = modelo.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.sharedMesh != null).Sum(r => r.sharedMesh.triangles.Length / 3);
            Debug.Log("[Fred] Prefab " + prefab + " hecho. Malla: " + (hay ? b.size.y.ToString("0.00") + " m de alto, pies en y = " + b.min.y.ToString("0.00") + ", " + tris + " triángulos" : "sin malla")
                      + ". Material: " + (material != null ? material.name + " (color " + Lado(material.GetTexture("_BaseMap")) + ", relieve " + Lado(material.GetTexture("_BumpMap")) + ")" : "el del FBX (no hay Fred_Color.png)")
                      + ". Avatar válido y humano: " + avatarBien + ".");
            bool tomasBien = MedirTomas(prefab, clips);
            return avatarBien && tomas.Count == 4 && tomasBien;
        }

        /// <summary>
        /// Pone al personaje en cada fotograma de cada toma y mide su malla, en su propio marco (x = su derecha, y = arriba,
        /// z = delante). La madera es el plano de FredLlegada.ContactoPrevisto y HojaPrevista.
        /// </summary>
        static bool MedirTomas(string prefab, Dictionary<string, AnimationClip> clips)
        {
            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(prefab);
            if (modelo == null) return false;
            var go = Object.Instantiate(modelo);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var piel = go.GetComponentsInChildren<SkinnedMeshRenderer>();
            var mano = go.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "hand.R");
            var horneada = new Mesh();
            var verts = new List<Vector3>();
            var madera = new Plane(FredLlegada.HojaPrevista.normalized, FredLlegada.ContactoPrevisto);
            bool bien = piel.Length > 0 && mano != null;
            bool medible = bien;   // que una toma salga mal no impide medir las demás
            if (!bien) Debug.LogWarning("[Fred] No se pueden medir las tomas: " + (piel.Length == 0 ? "el modelo no trae malla con esqueleto" : "no encuentro el hueso hand.R"));
            try
            {
                foreach (var nombre in new[] { "Fred_Andar", "Fred_Parado", "Fred_Llamar", "Fred_Esperar" })
                {
                    AnimationClip clip;
                    if (!medible || !clips.TryGetValue(nombre, out clip)) continue;
                    int n = Mathf.Max(1, Mathf.RoundToInt(clip.length * 30f));
                    float bajoMin = float.MaxValue, bajoMax = float.MinValue, manoMin = float.MaxValue, cuerpoMin = float.MaxValue;
                    var enGolpe = new List<string>();
                    bool golpesBien = true;
                    // Todos los fotogramas y, en la de llamar, además los dos instantes exactos de los golpes.
                    var tiempos = Enumerable.Range(0, n + 1).Select(f => clip.length * f / n).ToList();
                    if (nombre == "Fred_Llamar") { tiempos.Add(GolpeUno * clip.length); tiempos.Add(GolpeDos * clip.length); }
                    for (int k = 0; k < tiempos.Count; k++)
                    {
                        clip.SampleAnimation(go, tiempos[k]);
                        float bajo = float.MaxValue, dMano = float.MaxValue, dCuerpo = float.MaxValue; Vector3 toca = Vector3.zero;
                        foreach (var r in piel)
                        {
                            r.BakeMesh(horneada, true);
                            horneada.GetVertices(verts);
                            var aMundo = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one);
                            for (int i = 0; i < verts.Count; i++)
                            {
                                Vector3 w = aMundo.MultiplyPoint3x4(verts[i]);
                                if (w.y < bajo) bajo = w.y;
                                float d = madera.GetDistanceToPoint(w);
                                if (d < dCuerpo) dCuerpo = d;
                                if ((w - mano.position).sqrMagnitude < 0.2f * 0.2f && d < dMano) { dMano = d; toca = w; }
                            }
                        }
                        bajoMin = Mathf.Min(bajoMin, bajo); bajoMax = Mathf.Max(bajoMax, bajo);
                        manoMin = Mathf.Min(manoMin, dMano); cuerpoMin = Mathf.Min(cuerpoMin, dCuerpo);
                        if (k > n)
                        {
                            float lejos = Vector3.Distance(toca, FredLlegada.ContactoPrevisto);
                            enGolpe.Add((dMano * 1000f).ToString("0") + " mm de la madera, a " + (lejos * 100f).ToString("0.0") + " cm del contacto, en " + toca.ToString("0.000"));
                            if (Mathf.Abs(dMano) > 0.015f || lejos > 0.06f) golpesBien = false;
                        }
                    }
                    bool pisa = bajoMin > -0.02f && bajoMax < 0.03f;
                    // Andando no está ante la puerta: el braceo cruza ese plano y no es un fallo (el dato se escribe igual).
                    bool noAtraviesa = nombre == "Fred_Andar" || cuerpoMin > -0.012f;
                    string linea = "[Fred] Toma " + nombre + " (" + clip.length.ToString("0.00") + " s): el punto más bajo va de " + (bajoMin * 100f).ToString("0.0") + " a " + (bajoMax * 100f).ToString("0.0")
                                   + " cm del suelo; lo más que se arrima a la madera: la mano " + (manoMin * 1000f).ToString("0") + " mm, el cuerpo " + (cuerpoMin * 1000f).ToString("0") + " mm";
                    if (nombre == "Fred_Llamar") linea += "; en los golpes la mano queda a " + string.Join(" y a ", enGolpe);
                    bool toma = pisa && noAtraviesa && (nombre != "Fred_Llamar" || golpesBien);
                    if (toma) Debug.Log(linea + ". BIEN.");
                    else Debug.LogWarning(linea + ". REVISAR:" + (pisa ? "" : " no pisa el suelo;") + (noAtraviesa ? "" : " atraviesa la madera;") + (nombre == "Fred_Llamar" && !golpesBien ? " la mano no da donde debe;" : ""));
                    bien &= toma;
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(horneada);
            }
            return bien;
        }

        static string Lado(Texture t) { return t == null ? "no hay" : t.width + " px"; }

        /// <summary>El material de Fred: URP Lit opaco y mate, con el color y el relieve horneados. Sin textura de color, null.</summary>
        static Material HacerMaterial(string ruta, string color, string relieve)
        {
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(color) == null) return null;
            // El relieve es un mapa de normales en espacio tangente: Unity tiene que saberlo.
            var tiN = AssetImporter.GetAtPath(relieve) as TextureImporter;
            if (tiN != null && tiN.textureType != TextureImporterType.NormalMap) { tiN.textureType = TextureImporterType.NormalMap; tiN.SaveAndReimport(); }
            var tiC = AssetImporter.GetAtPath(color) as TextureImporter;
            if (tiC != null && (!tiC.sRGBTexture || tiC.alphaIsTransparency)) { tiC.sRGBTexture = true; tiC.alphaIsTransparency = false; tiC.SaveAndReimport(); }

            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, ruta); }
            m.shader = lit;
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(color));
            m.SetColor("_BaseColor", Color.white);
            var n = AssetDatabase.LoadAssetAtPath<Texture2D>(relieve);
            m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", 1f);
            if (n != null) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
            // Tela, piel y cuero mates: sin brillos ni reflejos del cielo (como el resto del bosque).
            m.SetFloat("_Smoothness", 0.08f); m.SetFloat("_Metallic", 0f);
            m.SetFloat("_SpecularHighlights", 0f); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.SetFloat("_EnvironmentReflections", 0f); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Ensayo del montaje con un modelo de prueba (carpeta Ensayo dentro de la de Fred). No lo usa la escena.</summary>
        public static void Ensayo()
        {
            const string dir = Carpeta + "/Ensayo";
            bool ok = PrepararEn(dir + "/Fred_Ensayo.fbx", dir + "/Fred_Ensayo.controller", dir + "/Fred_Ensayo.prefab");
            Debug.Log("[Fred] ENSAYO DEL MONTAJE: " + (ok ? "CORRECTO" : "CON FALLOS"));
        }
    }
}
