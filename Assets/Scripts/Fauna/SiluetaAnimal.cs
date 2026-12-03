using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheFog.Fauna
{
    /// <summary>
    /// Hilo fauna (FAUNA.md, apartado 2): una sombra de animal en la niebla. Un plano que mira siempre a la cámara (solo gira
    /// en vertical: la sombra se queda de pie), con la textura negra recortada de DibujoSiluetas y 2–4 posturas que se
    /// alternan. El comportamiento es MaquinaSilueta (probado fuera de Unity): nunca se acerca, nunca se ve a menos de 25 m y
    /// se va si Daniel va hacia ella. Sin colisiones, sin sombras proyectadas. La crea VidaDelLugar; se destruye sola.
    /// Excepción a «todo es un modelo 3D» aprobada por Josemi: nunca se ve de cerca.
    /// </summary>
    public class SiluetaAnimal : MonoBehaviour
    {
        public MaquinaSilueta Maquina { get; private set; }

        MeshRenderer rend;
        MaterialPropertyBlock bloque;
        string animal;
        float alto, ancho, sobreSuelo;
        bool alturaFija;
        float yFija, ySuelo, tSuelo, tVista;
        bool vista;
        int posturaPuesta = -1;

        static Mesh malla;
        static Material material;
        static bool materialConNiebla;
        static readonly Dictionary<string, Texture2D> texturas = new Dictionary<string, Texture2D>();

        /// <summary>
        /// Prepara la sombra. alturaAbsoluta: la y del mundo donde se apoya (el búho en lo alto del poste) o NaN para el suelo.
        /// escala: 1 = el tamaño del JSON (los rayones de los jabalíes, más pequeños).
        /// </summary>
        public void Preparar(AnimalSilueta a, bool ambigua, ConfigSiluetas cfg, Vector3 donde, int semilla, float escala = 1f,
                             float alturaAbsoluta = float.NaN, float alturaInicial = 0f)
        {
            animal = a.id;
            var cam = Camera.main;
            Vector3 d = cam != null ? cam.transform.position : donde + Vector3.forward * 40f;
            Maquina = new MaquinaSilueta(a, ambigua, cfg, new P2(donde.x, donde.z), new P2(d.x, d.z), semilla, alturaInicial);
            alto = a.alto / DibujoSiluetas.FraccionAlto * Mathf.Max(0.2f, escala);
            ancho = alto * DibujoSiluetas.Ancho / (float)DibujoSiluetas.Alto;
            sobreSuelo = -alto * DibujoSiluetas.FraccionBajoPies;    // las pezuñas en el suelo, no el borde del plano
            alturaFija = !float.IsNaN(alturaAbsoluta);
            yFija = alturaAbsoluta;
            ySuelo = donde.y;
            Montar(gameObject, out rend);
            bloque = new MaterialPropertyBlock();
            transform.position = donde;
            transform.localScale = new Vector3(ancho, alto, 1f);
            Pintar(0, 0f);
        }

        /// <summary>Monta el plano (malla, material) en un objeto. Lo usa también la foto de la ventana.</summary>
        public static void Montar(GameObject go, out MeshRenderer r)
        {
            var mf = go.GetComponent<MeshFilter>();
            if (mf == null) mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = Malla();
            r = go.GetComponent<MeshRenderer>();
            if (r == null) r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = MaterialSombra();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        /// <summary>Un plano de 1 × 1 con el pivote abajo en el centro (los pies).</summary>
        static Mesh Malla()
        {
            if (malla != null) return malla;
            malla = new Mesh { name = "FAUNA · plano de silueta", hideFlags = HideFlags.DontSave };
            malla.vertices = new[] { new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(-0.5f, 1f, 0f), new Vector3(0.5f, 1f, 0f) };
            malla.SetUVs(0, new List<Vector2> { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) });
            malla.SetColors(new List<Color> { Color.white, Color.white, Color.white, Color.white });   // el shader de partículas multiplica por el color del vértice
            // Las dos caras: si el giro hacia la cámara va con retraso, la sombra no desaparece de canto.
            malla.triangles = new[] { 0, 2, 1, 1, 2, 3, 0, 1, 2, 1, 3, 2 };
            malla.RecalculateBounds();
            return malla;
        }

        /// <summary>
        /// Transparente, sin luz, con la niebla de la escena: el mismo shader y los mismos ajustes que la niebla de la pista
        /// del constructor del bosque (así la variante está en la compilación). Si no está, Sprites/Default (y la niebla la
        /// pone este script a mano).
        /// </summary>
        public static Material MaterialSombra()
        {
            if (material != null) return material;
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh != null && sh.isSupported)
            {
                material = new Material(sh) { name = "FAUNA · sombra", hideFlags = HideFlags.DontSave };
                material.SetFloat("_Surface", 1f); material.SetFloat("_Blend", 0f); material.SetOverrideTag("RenderType", "Transparent");
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f); material.SetFloat("_Cull", 0f); material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)RenderQueue.Transparent;
                material.SetColor("_BaseColor", Color.white);
                materialConNiebla = true;
            }
            else
            {
                material = new Material(Shader.Find("Sprites/Default")) { name = "FAUNA · sombra (sin URP)", hideFlags = HideFlags.DontSave };
                materialConNiebla = false;
            }
            return material;
        }

        /// <summary>La textura de un animal en una postura: la trazada a mano (Resources/Fauna/Siluetas) o, si falta, la dibujada por código. Se guarda; con mipmaps, de lejos no parpadea.</summary>
        public static Texture2D Textura(string animal, int postura)
        {
            string k = animal + ":" + postura;
            Texture2D t;
            if (texturas.TryGetValue(k, out t) && t != null) return t;
            // Primero la silueta trazada a mano (curvas, tools/fauna/arte); si no está, la dibujada por código.
            var hecha = Resources.Load<Texture2D>("Fauna/Siluetas/" + animal + "_" + postura);
            if (hecha != null)
            {
                hecha.wrapMode = TextureWrapMode.Clamp;
                hecha.filterMode = FilterMode.Bilinear;
                texturas[k] = hecha;
                return hecha;
            }
            var l = DibujoSiluetas.Dibujar(animal, postura);
            t = new Texture2D(l.w, l.h, TextureFormat.RGBA32, true);
            t.name = "FAUNA · " + k;
            t.hideFlags = HideFlags.HideAndDontSave;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            t.SetPixels(l.px);
            t.Apply(true, true);
            texturas[k] = t;
            return t;
        }

        /// <summary>Pone la postura y el color (casi negro; sin el shader de URP, mezclado a mano con el color de la niebla).</summary>
        public static void Colorear(MeshRenderer r, MaterialPropertyBlock b, Texture2D tex, float alfa, float distancia)
        {
            if (r == null || b == null) return;
            Color c = DibujoSiluetas.Sombra;
            if (!materialConNiebla && RenderSettings.fog)
            {
                float f = 1f - Mathf.Exp(-Mathf.Pow(RenderSettings.fogDensity * distancia, 2f));
                c = Color.Lerp(c, RenderSettings.fogColor, Mathf.Clamp01(f));
            }
            c.a = Mathf.Clamp01(alfa);
            r.GetPropertyBlock(b);
            if (tex != null) { b.SetTexture("_BaseMap", tex); b.SetTexture("_MainTex", tex); }
            b.SetColor("_BaseColor", c);
            b.SetColor("_Color", c);
            r.SetPropertyBlock(b);
            r.enabled = alfa > 0.002f;
        }

        void Pintar(int postura, float alfa)
        {
            var cam = Camera.main;
            float dist = cam != null ? Vector3.Distance(cam.transform.position, transform.position) : 40f;
            Texture2D tex = null;
            if (postura != posturaPuesta)
            {
                tex = Textura(animal, Mathf.Clamp(postura, 0, DibujoSiluetas.Posturas(animal) - 1));
                posturaPuesta = postura;
            }
            Colorear(rend, bloque, tex, alfa, dist);
        }

        void LateUpdate()
        {
            if (Maquina == null) { Destroy(gameObject); return; }
            try
            {
                var cam = Camera.main;
                if (cam == null) return;
                Vector3 ojo = cam.transform.position;
                bool loVe = Visible(cam);
                Maquina.Paso(Time.deltaTime, new P2(ojo.x, ojo.z), loVe);
                var vida = VidaDelLugar.Instancia;
                if (!string.IsNullOrEmpty(Maquina.SonidoAhora) && vida != null) vida.SonarAnimal(Maquina.SonidoAhora, transform.position + Vector3.up * (alto * 0.4f));
                if (Maquina.HuecoAhora) TheFog.Sonido.Silencio.HuecoAntes(2f, "silueta");   // la ambigua: el mundo se calla mientras mira
                if (Maquina.Terminada) { Destroy(gameObject); return; }

                // Dónde: x, z de la máquina; y del suelo (o la del poste) y lo que suba (la bandada).
                if (Time.time >= tSuelo)
                {
                    tSuelo = Time.time + 0.2f;
                    if (!alturaFija) ySuelo = VidaDelLugar.SueloEn(new Vector3(Maquina.Posicion.x, ySuelo, Maquina.Posicion.z));
                }
                float y = (alturaFija ? yFija : ySuelo) + Maquina.Altura + sobreSuelo;
                transform.position = new Vector3(Maquina.Posicion.x, y, Maquina.Posicion.z);

                // De cara a la cámara, de pie. De perfil hacia donde va (o hacia Daniel si le mira).
                Vector3 haciaCam = ojo - transform.position; haciaCam.y = 0f;
                if (haciaCam.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(-haciaCam.normalized, Vector3.up);
                Vector3 rumbo = new Vector3(Maquina.Rumbo.x, 0f, Maquina.Rumbo.z);
                float lado = Vector3.Dot(rumbo, cam.transform.right) >= 0f ? 1f : -1f;
                transform.localScale = new Vector3(ancho * lado, alto, 1f);
                Pintar(Maquina.Postura, Maquina.Alfa);
            }
            catch (System.Exception x)
            {
                Debug.LogWarning("[Fauna] Silueta «" + animal + "»: " + x.Message);
                Destroy(gameObject);
            }
        }

        /// <summary>¿La ve Daniel? Dentro del encuadre y sin nada delante (se mira cada cuarto de segundo).</summary>
        bool Visible(Camera cam)
        {
            Vector3 centro = transform.position + Vector3.up * (alto * 0.55f);
            Vector3 v = cam.WorldToViewportPoint(centro);
            if (v.z <= 0f || v.x < -0.02f || v.x > 1.02f || v.y < -0.02f || v.y > 1.02f) { vista = false; return false; }
            if (Time.time >= tVista)
            {
                tVista = Time.time + 0.25f;
                vista = !VidaDelLugar.Tapado(cam.transform.position, centro);
            }
            return vista;
        }

        /// <summary>Que se vaya ya (un cazador caza cerca, un hueco que no es suyo, Daniel entra en casa).</summary>
        public void Irse() { if (Maquina != null) Maquina.Irse(); }

        public bool Ambigua { get { return Maquina != null && Maquina.Ambigua; } }
    }
}
