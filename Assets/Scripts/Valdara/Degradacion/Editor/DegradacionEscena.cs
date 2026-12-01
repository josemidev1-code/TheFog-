using System.Collections.Generic;
using System.Text;
using TheFog.Partida;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheFog.Valdara.Degradacion.EditorTools
{
    /// <summary>
    /// Hilo degradación: prepara la escena de Valdara para que pueda cambiar de un día a otro.
    ///   THE FOG → Valdara → 3. Preparar la degradación (escena abierta)   (también lo llama el constructor de la escena)
    ///   THE FOG → Valdara → 4. Pueblo por días (ventana)                   previsualiza cualquier día y semilla sin jugar
    ///   THE FOG → Valdara → 5. Comprobar la degradación                    lista OK / FALTA en la consola
    /// «Preparar» crea el objeto «VALDARA DEGRADACION» con DirectorPueblo, EnganchesPueblo y PlantillasPueblo, y deja en
    /// él una copia apagada de cada modelo del catálogo (degradacion.json) que exista en el proyecto. Lo que falte no se
    /// sustituye: se lista. Además quita la marca de estático a las hojas de las puertas llamables y a las vallas de la
    /// calle sur, porque en Play se mueven (una malla estática no se movería).
    /// </summary>
    public static class DegradacionEscena
    {
        public const string Raiz = "VALDARA DEGRADACION";
        const string RutaDatos = "Assets/Resources/Valdara/degradacion.json";
        const string DirMateriales = "Assets/Art/Retro/Arquitectura/Materiales/";

        public static DatosDegradacion LeerDatos()
        {
            var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(RutaDatos);
            if (ta == null) { Debug.LogError("[Valdara] Falta " + RutaDatos); return null; }
            var d = JsonUtility.FromJson<DatosDegradacion>(ta.text);
            if (d == null) Debug.LogError("[Valdara] " + RutaDatos + " no se entiende.");
            return d;
        }

        [MenuItem("THE FOG/Valdara/3. Preparar la degradación (escena abierta)")]
        public static void Preparar()
        {
            var datos = LeerDatos();
            if (datos == null) return;
            foreach (string e in datos.Validar()) Debug.LogWarning("[Valdara] Datos: " + e);

            var viejo = GameObject.Find(Raiz);
            if (viejo != null) UnityEngine.Object.DestroyImmediate(viejo);
            var raiz = new GameObject(Raiz);
            raiz.AddComponent<DirectorPueblo>();
            raiz.AddComponent<EnganchesPueblo>();
            var pl = raiz.AddComponent<PlantillasPueblo>();

            // Una copia apagada de cada modelo que exista. Los que tienen ruta y no cargan (p. ej. sin LFS) también faltan.
            var grupo = new GameObject("Plantillas (apagadas)").transform;
            grupo.SetParent(raiz.transform, false);
            var hay = new List<string>();
            var faltan = new List<string>();
            foreach (var m in Lista.De(datos.modelos))
            {
                if (m == null || string.IsNullOrEmpty(m.clave)) continue;
                var prefab = string.IsNullOrEmpty(m.ruta) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(m.ruta);
                if (prefab == null) { faltan.Add(m.clave + (string.IsNullOrEmpty(m.ruta) ? "" : " (no carga " + m.ruta + ")")); continue; }
                var go = PrefabUtility.InstantiatePrefab(prefab, grupo) as GameObject;
                if (go == null) go = UnityEngine.Object.Instantiate(prefab, grupo);
                go.name = m.clave;
                go.transform.localPosition = Vector3.zero;
                go.transform.localScale = Vector3.one;
                var b = Limites(go);
                if (m.alto > 0f && b.size.y > 0.001f) go.transform.localScale = Vector3.one * (m.alto / b.size.y);
                if (m.colision && go.GetComponentInChildren<Collider>() == null)
                {
                    var lb = LimitesLocales(go);
                    if (lb.size.sqrMagnitude > 0f) { var c = go.AddComponent<BoxCollider>(); c.center = lb.center; c.size = lb.size; }
                }
                go.SetActive(false);
                pl.plantillas.Add(new PlantillasPueblo.Plantilla { clave = m.clave, modelo = go });
                hay.Add(m.clave);
            }

            // Materiales de humedad del constructor de Valdara.
            pl.calHumeda = AssetDatabase.LoadAssetAtPath<Material>(DirMateriales + "Valdara_CalHumeda.mat");
            pl.zocaloHumedo = AssetDatabase.LoadAssetAtPath<Material>(DirMateriales + "Valdara_ZocaloHumedo.mat");

            // Las vallas de la calle sur, para moverlas con el corte.
            var vida = GameObject.Find("VALDARA VIDA");
            var vallas = vida != null ? vida.transform.Find("Zona acordonada") : null;
            if (vallas != null)
            {
                pl.vallasCalleSur = vallas;
                pl.posicionVallasAlConstruir = vallas.position;
                var sur = datos.Calle("sur");
                if (sur != null) pl.zVallasAlConstruir = sur.z0 + (sur.z1 - sur.z0) / DatosDegradacion.Largo(sur) * sur.cordonInicial;
                foreach (var t in vallas.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
            }

            // Las hojas de las puertas se abren en Play: no pueden ser estáticas.
            int puertas = 0;
            foreach (var p in UnityEngine.Object.FindObjectsByType<PuertaLlamable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                p.gameObject.isStatic = false;
                puertas++;
            }

            EditorSceneManager.MarkSceneDirty(raiz.scene);
            var sb = new StringBuilder("[Valdara] Degradación preparada. Puertas llamables: " + puertas + ".\n");
            sb.AppendLine("Modelos con plantilla: " + (hay.Count > 0 ? string.Join(", ", hay) : "(ninguno)"));
            sb.AppendLine("FALTAN (no se pone nada en su lugar): " + (faltan.Count > 0 ? string.Join(", ", faltan) : "(ninguno)"));
            if (pl.calHumeda == null || pl.zocaloHumedo == null) sb.AppendLine("Faltan los materiales de humedad (los crea THE FOG → Valdara → 1): la humedad no avanzará.");
            if (vallas == null) sb.AppendLine("No encuentro «VALDARA VIDA/Zona acordonada»: el corte de la calle sur no se moverá.");
            Debug.Log(sb.ToString());
        }

        [MenuItem("THE FOG/Valdara/5. Comprobar la degradación")]
        public static void Comprobar()
        {
            var sb = new StringBuilder("[Valdara] Comprobación de la degradación\n");
            int faltas = 0;
            System.Action<bool, string> linea = (ok, texto) => { sb.AppendLine((ok ? "OK    " : "FALTA ") + texto); if (!ok) faltas++; };

            var datos = LeerDatos();
            linea(datos != null, "datos en " + RutaDatos);
            if (datos == null) { Debug.Log(sb.ToString()); return; }
            var errores = datos.Validar();
            linea(errores.Count == 0, "datos sin errores" + (errores.Count > 0 ? ": " + string.Join(" · ", errores) : ""));

            var raiz = GameObject.Find(Raiz);
            linea(raiz != null, "objeto «" + Raiz + "» (si falta: THE FOG → Valdara → 3)");
            var pl = raiz != null ? raiz.GetComponent<PlantillasPueblo>() : null;
            linea(raiz != null && raiz.GetComponent<DirectorPueblo>() != null, "DirectorPueblo");
            linea(raiz != null && raiz.GetComponent<EnganchesPueblo>() != null, "EnganchesPueblo");
            linea(pl != null, "PlantillasPueblo");
            if (pl != null)
            {
                linea(pl.calHumeda != null && pl.zocaloHumedo != null, "materiales de humedad");
                linea(pl.vallasCalleSur != null, "vallas de la calle sur");
                int sin = 0; var nombres = new List<string>();
                foreach (var m in Lista.De(datos.modelos)) if (m != null && pl.Buscar(m.clave) == null) { sin++; nombres.Add(m.clave); }
                sb.AppendLine("      modelos sin plantilla (pendientes, no cuentan como fallo): " + sin + (sin > 0 ? " → " + string.Join(", ", nombres) : ""));
            }

            var censo = DirectorPueblo.HacerCenso(datos);
            linea(censo.casas.Count >= 10, "censo: " + censo.casas.Count + " casas con puerta llamable");
            foreach (string id in new[] { "vecino", "dispensario" }) linea(censo.Casa(id) != null, "puerta «" + id + "»");
            int estaticas = 0;
            foreach (var p in UnityEngine.Object.FindObjectsByType<PuertaLlamable>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (p.gameObject.isStatic) estaticas++;
            linea(estaticas == 0, "ninguna hoja de puerta es estática" + (estaticas > 0 ? " (" + estaticas + " lo son: no se abrirían)" : ""));
            foreach (var s in Lista.De(datos.sitios))
            {
                if (s == null || s.lugar == null || !string.IsNullOrEmpty(s.lugar.dinamico)) continue;
                bool esCasa = !string.IsNullOrEmpty(s.lugar.puerta) || !string.IsNullOrEmpty(s.lugar.fila);
                if (esCasa) linea(censo.Resolver(s.lugar) != null, "sitio «" + s.id + "»: su casa existe en esta escena (si no, queda en su punto de reserva)");
            }

            // Tres días de una partida de prueba: ninguno debe contradecir el canon.
            var fotos = new List<FotoPartida>();
            EstadoPueblo ayer = null;
            for (int d = 1; d <= 3; d++)
            {
                var f = new FotoPartida { semilla = 1987, dia = d, niebla = d };
                f.PonerRasgos(datos, null);
                fotos.Add(f);
                var pueblo = GeneradorPueblo.Generar(datos, censo, fotos);
                var canon = ComprobadorCanon.Comprobar(datos, censo, pueblo, ayer);
                linea(canon.Count == 0, "día " + d + " «" + pueblo.lema + "»: " + pueblo.Caidas() + " casas caídas, " + pueblo.SitiosAbiertos() + " sitios con algo"
                      + (canon.Count > 0 ? " · " + string.Join(" · ", canon) : ""));
                ayer = pueblo;
            }
            sb.AppendLine(faltas == 0 ? "TODO OK" : faltas + " FALTA(S)");
            Debug.Log(sb.ToString());
        }

        static Bounds Limites(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        static Bounds LimitesLocales(GameObject go)
        {
            var w = Limites(go);
            var c = go.transform.InverseTransformPoint(w.center);
            var s = go.transform.lossyScale;
            return new Bounds(c, new Vector3(w.size.x / Mathf.Max(0.0001f, s.x), w.size.y / Mathf.Max(0.0001f, s.y), w.size.z / Mathf.Max(0.0001f, s.z)));
        }
    }

    /// <summary>
    /// Ventana para ver el pueblo de cualquier día sin jugar: se elige semilla, día, niebla y banderas, y «Aplicar» lo
    /// coloca en la escena abierta (en modo edición). No guarda la escena: al acabar, no guardar o volver a preparar.
    /// </summary>
    public class VentanaPueblo : EditorWindow
    {
        int semilla = 1987, dia = 1, niebla = 1, pueblo = 0;
        string banderas = "";
        string resumen = "";
        Vector2 barra;

        [MenuItem("THE FOG/Valdara/4. Pueblo por días (ventana)")]
        public static void Abrir() { GetWindow<VentanaPueblo>("Pueblo por días"); }

        void OnGUI()
        {
            EditorGUILayout.HelpBox("Coloca en la escena abierta el pueblo de un día. No guardes la escena después: es solo para mirar.", MessageType.Info);
            semilla = EditorGUILayout.IntField("Semilla", semilla);
            dia = EditorGUILayout.IntSlider("Día (1 = jueves 12)", dia, 1, DatosDegradacion.DiasPartida);
            niebla = EditorGUILayout.IntSlider("Niebla", niebla, 0, 5);
            pueblo = EditorGUILayout.IntSlider("Medida «pueblo»", pueblo, -10, 10);
            banderas = EditorGUILayout.TextField("Banderas (con comas)", banderas);
            if (GUILayout.Button("Otra semilla")) semilla = semilla * 31 + 7;
            if (GUILayout.Button("Aplicar a la escena")) Aplicar();
            barra = EditorGUILayout.BeginScrollView(barra);
            EditorGUILayout.LabelField(resumen, EditorStyles.wordWrappedLabel);
            EditorGUILayout.EndScrollView();
        }

        void Aplicar()
        {
            var datos = DegradacionEscena.LeerDatos();
            var raiz = GameObject.Find(DegradacionEscena.Raiz);
            if (datos == null || raiz == null) { resumen = "Falta «" + DegradacionEscena.Raiz + "»: THE FOG → Valdara → 3."; return; }
            var censo = DirectorPueblo.HacerCenso(datos);
            var fotos = new List<FotoPartida>();
            for (int d = 1; d <= dia; d++)
            {
                var f = new FotoPartida { semilla = semilla, dia = d, niebla = niebla };
                f.PonerMedida("pueblo", pueblo);
                foreach (string b in banderas.Split(',')) if (b.Trim().Length > 0) f.banderas.Add(b.Trim());
                foreach (string v in new[] { "elena", "fred", "matias", "pilar", "remedios", "tomas" }) f.vecinos.Add(new FotoVecino { id = v });
                f.PonerRasgos(datos, null);
                fotos.Add(f);
            }
            var p = GeneradorPueblo.Generar(datos, censo, fotos);
            var sb = new StringBuilder();
            sb.AppendLine("Día " + p.dia + " «" + p.lema + "» · semilla " + p.semilla + " · presión " + p.presion.ToString("0.00"));
            sb.AppendLine(p.Caidas() + " de " + p.casas.Count + " casas caídas · " + p.CuerposVisibles() + " cuerpos · " + p.Cuantas(EstadoCasa.Vaciando) + " vaciándose · " + p.Cuantas(EstadoCasa.Precintada) + " precintadas");
            foreach (var r in p.rasgos) sb.AppendLine("rasgo " + r.clave + " = " + r.valor);
            foreach (string f in ComprobadorCanon.Comprobar(datos, censo, p, null)) sb.AppendLine("CANON: " + f);
            sb.AppendLine(AplicadorPueblo.Aplicar(datos, censo, p, raiz.GetComponent<PlantillasPueblo>(), raiz.transform));
            foreach (var c in p.casas) if (c.Rango > 0) sb.AppendLine("  " + c.id + ": " + c.estado + " (" + c.variante + ", desde el día " + c.diaEstado + ", " + c.motivo + ")");
            resumen = sb.ToString();
            SceneView.RepaintAll();
        }
    }
}
