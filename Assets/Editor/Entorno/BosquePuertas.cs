using System.Linq;
using TheFog.Entorno;
using UnityEditor;
using UnityEngine;

namespace TheFog.EditorTools.Entorno
{
    /// <summary>
    /// Cuelga la puerta de tablas del guardabosques (tools/puerta_guardabosques.py) en el hueco de una puerta del pack.
    ///
    /// Por qué existe (Josemi, 9/12/2026: «el pomo está al revés y tiene agujeritos»). La hoja del pack (pieza «Door» de
    /// Cabana_Ampliada.fbx) es una caja plana con una foto pegada: la manilla está pintada y los cuatro cristales son
    /// huecos abiertos en la malla. La de tablas es maciza y trae manilla, pernios y cerrojo de verdad.
    ///
    /// Aquí no se adivina nada por los ejes de la malla. El modelo trae cuatro vacíos que dicen dónde está cada cosa
    /// (M_Bisagra, M_Pomo, M_Alto y M_Fuera) y la hoja se coloca con ellos: la manilla cae siempre en el canto libre y la
    /// cara de los pernios siempre hacia fuera, venga el modelo como venga de glTF. Si la bisagra tiene que ir al otro lado
    /// del que trae el modelo, se pone en espejo (la puerta es casi simétrica); no se le da la vuelta.
    ///
    /// Lo que deja en la escena es lo mismo que BosqueBuilder.Puerta, para que nada de lo que mide la puerta cambie
    /// (BosqueBuilder.Fred, el menú 3, PuertaAbatible, la prueba de Play):
    ///   «Bisagra Door…» (PuertaAbatible + cuerpo cinemático), en el pie del canto de la bisagra, sobre la cara de fuera,
    ///       mirando hacia fuera
    ///     └ «Door…» (BoxCollider con la caja de la hoja, sin herrajes), en el centro de la hoja
    ///         └ ajuste (escala y espejo) └ el modelo
    /// La caja del Renderer es más gruesa que la hoja (la manilla sobresale 5 cm por cada cara), pero su centro es el de la
    /// hoja: de ahí saca BosqueBuilder.Fred el punto donde llama. Por eso los herrajes sobresalen lo mismo por las dos
    /// caras y no pasan del ancho ni del alto; el guion de Blender lo comprueba y aquí se avisa si no se cumple.
    /// </summary>
    public static class BosquePuertas
    {
        public const string Modelo = "Assets/Models/Retro/Blender/puerta_guardabosques/puerta_guardabosques.gltf";
        /// <summary>Con esto dentro del nombre va todo lo que cuelga de la hoja y no es madera (la prueba de Play lo salta al medir).</summary>
        public const string NombreHoja = "Door_Tablas";

        public static bool HayModelo { get { return AssetDatabase.LoadAssetAtPath<GameObject>(Modelo) != null; } }

        /// <summary>
        /// Sustituye la hoja del pack por la de tablas y la deja colgada de su bisagra. Devuelve false, sin tocar nada, si
        /// falta el modelo o no trae sus marcas: entonces se cuelga la del pack, como antes
        /// (<c>if (!BosquePuertas.Colgar(...)) Puerta(...)</c>).
        /// «mediaVuelta» es el mismo dato que se le pasa a BosqueBuilder.Puerta y aquí solo decide el lado de la bisagra:
        /// el canto donde la pondría Puerta con esa hoja, para que la puerta siga abriendo hacia el mismo sitio y Fred
        /// siga llamando en el mismo punto.
        /// </summary>
        public static bool Colgar(GameObject edificio, Transform hojaVieja, float angulo, bool mediaVuelta)
        {
            if (edificio == null || hojaVieja == null) return false;
            var mf = hojaVieja.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return false;
            if (!HayModelo)
            {
                Debug.LogWarning("[Bosque] Falta " + Modelo + " (tools/puerta_guardabosques.py; es un archivo de Git LFS: git lfs pull): la puerta de " + edificio.name + " se queda con la hoja del pack.");
                return false;
            }

            // La hoja vieja, medida en el mundo igual que BosqueBuilder.Puerta: el eje local más vertical es el alto; de los
            // otros dos, el mayor es el ancho y el menor el grosor.
            var b = mf.sharedMesh.bounds;
            var dir = new Vector3[3]; var tam = new float[3];
            int iAlto = 0; float masVertical = -1f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 eje = i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;
                Vector3 v = hojaVieja.TransformVector(eje * b.size[i]);
                tam[i] = v.magnitude; dir[i] = v.normalized;
                float vert = Mathf.Abs(Vector3.Dot(dir[i], Vector3.up));
                if (vert > masVertical) { masVertical = vert; iAlto = i; }
            }
            int i1 = (iAlto + 1) % 3, i2 = (iAlto + 2) % 3;
            int iAncho = tam[i1] >= tam[i2] ? i1 : i2, iGrosor = iAncho == i1 ? i2 : i1;
            Vector3 centro = hojaVieja.TransformPoint(b.center);
            Vector3 dAncho = Vector3.ProjectOnPlane(dir[iAncho], Vector3.up).normalized;      // hacia el máximo local del ancho
            Vector3 dGrosor = Vector3.ProjectOnPlane(dir[iGrosor], Vector3.up).normalized;
            Vector3 desdeCentro = Vector3.ProjectOnPlane(centro - Limites(edificio).center, Vector3.up);
            Vector3 fuera = Vector3.Dot(dGrosor, desdeCentro) >= 0f ? dGrosor : -dGrosor;
            // Puerta pone la bisagra en el mínimo local del ancho, después de darle media vuelta a la hoja si se le pide:
            // con media vuelta, ese canto es el que ahora es el máximo.
            Vector3 alCantoLibre = mediaVuelta ? -dAncho : dAncho;

            Transform padre = hojaVieja.parent;
            string nombre = hojaVieja.name;
            var puerta = ColgarEnHueco(padre, nombre, centro - Vector3.up * (tam[iAlto] * 0.5f), fuera, alCantoLibre, tam[iAncho], tam[iAlto], tam[iGrosor], angulo);
            if (puerta == null) return false;
            UnityEngine.Object.DestroyImmediate(hojaVieja.gameObject);
            Debug.Log("[Bosque] Puerta de tablas en " + edificio.name + " (sustituye a «" + nombre + "»): hoja de " + tam[iAncho].ToString("0.00") + " x " + tam[iAlto].ToString("0.00")
                      + " x " + tam[iGrosor].ToString("0.000") + " m, bisagra en " + puerta.transform.position.ToString("0.00") + ", abre " + puerta.anguloAbierta.ToString("0") + " grados hacia fuera.");
            return true;
        }

        /// <summary>
        /// Cuelga una puerta de tablas en un hueco del que se sabe todo: el punto medio del pie de la hoja (en el centro
        /// del grosor), hacia dónde es fuera, hacia qué lado queda el canto libre (el de la manilla) y lo que mide. Para
        /// edificios que no traen pieza de puerta. Devuelve la puerta, o null si falta el modelo.
        /// </summary>
        public static PuertaAbatible ColgarEnHueco(Transform padre, string nombre, Vector3 pieCentro, Vector3 fuera, Vector3 alCantoLibre,
                                                    float ancho, float alto, float grosor, float angulo)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Modelo);
            if (prefab == null) return null;
            fuera = Vector3.ProjectOnPlane(fuera, Vector3.up).normalized;
            alCantoLibre = Vector3.ProjectOnPlane(alCantoLibre, Vector3.up);
            alCantoLibre = (alCantoLibre - fuera * Vector3.Dot(alCantoLibre, fuera)).normalized;       // a lo largo de la hoja, sin nada de grosor

            // El modelo, tal como viene, y sus cuatro marcas.
            var inst = UnityEngine.Object.Instantiate(prefab);
            inst.name = prefab.name;
            inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Transform mB = Marca(inst, "M_Bisagra"), mP = Marca(inst, "M_Pomo"), mA = Marca(inst, "M_Alto"), mF = Marca(inst, "M_Fuera");
            if (mB == null || mP == null || mA == null || mF == null)
            {
                Debug.LogError("[Bosque] " + Modelo + " no trae las marcas M_Bisagra, M_Pomo, M_Alto y M_Fuera: no se puede saber dónde está la manilla. Rehacerlo con tools/puerta_guardabosques.py.");
                UnityEngine.Object.DestroyImmediate(inst);
                return null;
            }
            Vector3 o = mB.position, ex = mP.position - o, ez = mA.position - o, ey = mF.position - o;
            float w = ex.magnitude, h = ez.magnitude, medioGrosor = ey.magnitude;
            if (w < 0.01f || h < 0.01f || medioGrosor < 0.001f)
            {
                Debug.LogError("[Bosque] Las marcas de " + Modelo + " están unas encima de otras: el modelo se ha importado sin sus posiciones.");
                UnityEngine.Object.DestroyImmediate(inst);
                return null;
            }

            // «ajuste»: un marco con el origen en el pie de la bisagra del modelo, Z hacia su cara de fuera e Y hacia arriba.
            // Dentro de él, el ancho del modelo corre por +X o por −X; se apunta cuál.
            var ajuste = new GameObject("ajuste").transform;
            ajuste.SetPositionAndRotation(o, Quaternion.LookRotation(ey / medioGrosor, ez / h));
            float sModelo = Vector3.Dot(ajuste.right, ex / w) >= 0f ? 1f : -1f;
            inst.transform.SetParent(ajuste, true);

            // La hoja: un objeto sin escala en el centro del hueco, con la caja de la madera. Es lo que mide PuertaAbatible.
            var hoja = new GameObject(nombre).transform;
            hoja.SetPositionAndRotation(pieCentro + Vector3.up * (alto * 0.5f), Quaternion.LookRotation(fuera, Vector3.up));
            var caja = hoja.gameObject.AddComponent<BoxCollider>();
            float sHueco = Vector3.Dot(hoja.right, alCantoLibre) >= 0f ? 1f : -1f;
            caja.center = Vector3.zero;
            caja.size = new Vector3(ancho, alto, grosor);

            // El marco del modelo se lleva al pie de la bisagra del hueco y se estira a su medida. Si el canto libre del
            // hueco cae al lado contrario que el del modelo, la X sale negativa: la puerta va en espejo.
            Vector3 pieBisagra = pieCentro - alCantoLibre * (ancho * 0.5f);
            ajuste.SetParent(hoja, false);
            ajuste.SetPositionAndRotation(pieBisagra, Quaternion.LookRotation(fuera, Vector3.up));
            ajuste.localScale = new Vector3(sModelo * sHueco * ancho / w, alto / h, grosor * 0.5f / medioGrosor);
            bool espejo = sModelo * sHueco < 0f;

            // La bisagra, como la deja BosqueBuilder.Puerta: en la esquina de la cara de fuera, derecha y mirando hacia fuera.
            var bisagra = new GameObject("Bisagra " + nombre).transform;
            if (padre != null) bisagra.SetParent(padre, false);
            bisagra.SetPositionAndRotation(pieBisagra + fuera * (grosor * 0.5f), Quaternion.LookRotation(fuera, Vector3.up));
            hoja.SetParent(bisagra, true);
            var rb = bisagra.gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true; rb.useGravity = false;
            // Abre hacia fuera: el sentido de giro (alrededor de la vertical) que saca el canto libre.
            Vector3 libre = alCantoLibre * ancho;
            float mas = Vector3.Dot(Quaternion.AngleAxis(angulo, Vector3.up) * libre, fuera);
            float menos = Vector3.Dot(Quaternion.AngleAxis(-angulo, Vector3.up) * libre, fuera);
            var puerta = bisagra.gameObject.AddComponent<PuertaAbatible>();
            puerta.anguloAbierta = mas >= menos ? angulo : -angulo;

            foreach (var t in bisagra.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
            foreach (var r in bisagra.GetComponentsInChildren<Renderer>(true))
                if (!r.name.StartsWith("Door")) r.name = NombreHoja;          // quien recorre el edificio salta lo que empieza por «Door»

            // Lo que no puede fallar: el centro de lo que se pinta tiene que ser el de la hoja (de ahí sale el punto de Fred).
            Physics.SyncTransforms();
            var pintado = bisagra.GetComponentsInChildren<Renderer>(true);
            if (pintado.Length > 0)
            {
                var lim = pintado[0].bounds;
                foreach (var r in pintado) lim.Encapsulate(r.bounds);
                Vector3 d = lim.center - hoja.position;
                float fueraDeSitio = Mathf.Max(Mathf.Abs(Vector3.Dot(d, fuera)), Mathf.Abs(Vector3.Dot(d, alCantoLibre)), Mathf.Abs(d.y));
                if (fueraDeSitio > 0.004f)
                    Debug.LogWarning("[Bosque] La puerta de tablas «" + nombre + "» no queda centrada en su hueco (" + (fueraDeSitio * 1000f).ToString("0") + " mm): el punto donde llama Fred se corre lo mismo. "
                                     + "Los herrajes del modelo tienen que sobresalir igual por las dos caras y no pasar del ancho ni del alto (tools/puerta_guardabosques.py).");
            }
            else Debug.LogWarning("[Bosque] La puerta de tablas «" + nombre + "» no trae nada que pintar: " + Modelo + " se ha importado vacío.");
            Debug.Log("[Bosque] Puerta de tablas «" + nombre + "»: manilla en el canto libre" + (espejo ? " (modelo en espejo: la bisagra va al otro lado del que trae)" : "")
                      + ", bisagra a la " + (Vector3.Dot(Vector3.Cross(Vector3.up, -fuera), alCantoLibre) >= 0f ? "izquierda" : "derecha") + " vista desde fuera.");
            return puerta;
        }

        static Transform Marca(GameObject modelo, string nombre)
        {
            return modelo.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == nombre);
        }

        static Bounds Limites(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.3f);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
