using System.Collections.Generic;
using TheFog.Entorno;
using TheFog.Vistas;
using UnityEngine;

namespace TheFog.Fauna
{
    /// <summary>
    /// Hilo fauna (FAUNA.md, apartado 3): los animales del claro en la foto de la ventana. Las mismas siluetas de
    /// SiluetaAnimal, colocadas en su sitio real (la linde, la furgoneta, el poste de la luz) solo durante el fotograma de la
    /// foto y quitadas después, como hace vistas 2 con la figura. Lo que no es una silueta se pinta sobre la foto: el claro
    /// levantado por los jabalíes (bajo la niebla) y los ojos del zorro que devuelven la luz del porche (encima). Qué sale lo
    /// decide ComposicionFaunaVentana (C# puro, probado fuera de Unity) por hora y semilla.
    /// De noche, sin luz y con niebla: ningún animal. Eso es lo raro.
    /// </summary>
    public class CapaFaunaVentana : ICapaVentana
    {
        readonly ConfigFauna cfg;
        FaunaEnVentana actual;
        int fotogramaPreparado = -100000;
        int semilla;
        readonly List<GameObject> puestos = new List<GameObject>();

        public CapaFaunaVentana(ConfigFauna c) { cfg = c; }

        /// <summary>La foto de esta mirada (si se preparó hace poco: la del prólogo no pasa por aquí y sale sin animales).</summary>
        bool Vigente { get { return actual != null && Time.frameCount - fotogramaPreparado < 900; } }

        public string Preparar(ContextoVista ctx, int mirada, bool figura, out int prioridad)
        {
            prioridad = 0;
            actual = null;
            if (cfg == null || cfg.ventana == null || !cfg.ventana.activa || ctx == null) return null;
            bool luz = false;
            try { luz = ctx.claves.Contains("corriente") && ctx.cumple != null && ctx.cumple("bandera:luz_porche"); } catch (System.Exception) { }
            var c = new ContextoVentanaFauna { dia = ctx.dia, hora = ctx.hora, niebla = ctx.niebla, semilla = ctx.semilla, luzPorche = luz, mirada = mirada, figura = figura };
            actual = ComposicionFaunaVentana.Elegir(cfg.ventana, c);
            semilla = ctx.semilla * 31 + ctx.dia * 7 + mirada;
            fotogramaPreparado = Time.frameCount;
            if (cfg.registrarEnConsola) Debug.Log("[Fauna] Ventana (" + ctx.hora + ", día " + ctx.dia + ", niebla " + ctx.niebla + (luz ? ", luz del porche" : "") + ", " + mirada + "ª mirada): " + actual.Firma());
            prioridad = actual.prioridad;
            return actual.linea;
        }

        // ------------------------------------------------------------ en 3D, solo para la foto

        public void Poner(EscenaVentana e, Vector3 posCamara)
        {
            Quitar();
            if (!Vigente || e == null) return;
            try
            {
                var r = new System.Random(semilla);
                for (int i = 0; i < actual.animales.Count; i++)
                {
                    var a = actual.animales[i];
                    if (a.soloOjos) continue;                                // los ojos se pintan encima de la foto
                    var def = cfg.siluetas.animales.Find(x => x != null && x.id == a.silueta);
                    if (def == null) continue;
                    int n = Mathf.Max(1, actual.cuantos[i]);
                    for (int k = 0; k < n; k++)
                    {
                        Vector3 p;
                        float yFija = float.NaN;
                        if (!Sitio(e, a.sitio, k, r, out p, out yFija)) break;
                        float escala = a.silueta == "jabali" && k > 0 ? 0.55f + 0.1f * (float)r.NextDouble() : 1f;
                        int postura = a.silueta == "jabali" ? (k % 2 == 0 ? a.postura : 1 - Mathf.Clamp(a.postura, 0, 1)) : a.postura;
                        puestos.Add(Silueta(def, postura, p, posCamara, escala, r.NextDouble() < 0.5, !float.IsNaN(yFija)));
                    }
                }
            }
            catch (System.Exception x) { Debug.LogWarning("[Fauna] Ventana, al poner los animales: " + x.Message); }
        }

        public void Quitar()
        {
            foreach (var go in puestos) if (go != null) UnityEngine.Object.Destroy(go);
            puestos.Clear();
        }

        /// <summary>Una silueta quieta, de cara a la cámara de la foto, en su postura. Sin comportamiento: dura un fotograma.</summary>
        static GameObject Silueta(AnimalSilueta def, int postura, Vector3 pies, Vector3 camara, float escala, bool alReves, bool enPoste)
        {
            var go = new GameObject("FAUNA · " + def.id + " para la foto");
            go.hideFlags = HideFlags.DontSave;
            MeshRenderer rend;
            SiluetaAnimal.Montar(go, out rend);
            float alto = def.alto / DibujoSiluetas.FraccionAlto * escala;
            float ancho = alto * DibujoSiluetas.Ancho / (float)DibujoSiluetas.Alto;
            go.transform.position = pies + Vector3.up * (-alto * DibujoSiluetas.FraccionBajoPies + (enPoste ? 0f : 0.02f));
            Vector3 h = camara - go.transform.position; h.y = 0f;
            if (h.sqrMagnitude > 0.01f) go.transform.rotation = Quaternion.LookRotation(-h.normalized, Vector3.up);
            go.transform.localScale = new Vector3(ancho * (alReves ? -1f : 1f), alto, 1f);
            var tex = SiluetaAnimal.Textura(def.id, Mathf.Clamp(postura, 0, DibujoSiluetas.Posturas(def.id) - 1));
            SiluetaAnimal.Colorear(rend, new MaterialPropertyBlock(), tex, 1f, Vector3.Distance(camara, pies));
            return go;
        }

        /// <summary>Dónde va cada uno en el claro, en coordenadas reales (las de CapasVentana: porche, hacia el monte, furgoneta).</summary>
        static bool Sitio(EscenaVentana e, string sitio, int k, System.Random r, out Vector3 p, out float yFija)
        {
            p = Vector3.zero; yFija = float.NaN;
            Vector3 monte = e.haciaMonte.sqrMagnitude > 0.01f ? e.haciaMonte.normalized : Vector3.forward;
            Vector3 lat = Vector3.Cross(Vector3.up, monte);
            switch (sitio)
            {
                case "linde":
                    p = FotoEscena.Suelo(e.porche + monte * (17f + (float)r.NextDouble() * 4f) + lat * ((float)r.NextDouble() * 8f - 4f + k * 1.8f));
                    return true;
                case "furgoneta":
                {
                    Vector3 f = e.furgoneta != null ? e.furgoneta.position : e.porche + monte * 9f + lat * 3f;
                    // Al lado de la furgoneta que da al claro, un poco más allá (no tapado por ella).
                    Vector3 fuera = f - e.porche; fuera.y = 0f;
                    if (fuera.sqrMagnitude < 0.01f) fuera = monte;
                    fuera.Normalize();
                    Vector3 lado = Vector3.Cross(Vector3.up, fuera);
                    p = FotoEscena.Suelo(f + fuera * (2.2f + k * 0.9f) + lado * ((k % 2 == 0 ? 1f : -1f) * (2.4f + k * 0.7f) + (float)r.NextDouble() - 0.5f));
                    return true;
                }
                case "poste":
                {
                    // El poste de la luz más a la vista desde la ventana (el más alineado con el monte, a menos de 60 m).
                    float mejor = float.MaxValue; bool hay = false;
                    for (int i = 0; i < MundoBosque.Postes.Length; i++)
                    {
                        var luz = GameObject.Find("Luz poste " + i);
                        Vector2 q = MundoBosque.Postes[i];
                        Vector3 cima = luz != null ? luz.transform.position + Vector3.up * 0.35f : new Vector3(q.x, MundoBosque.Altura(q) + 7.4f, q.y);
                        Vector3 h = cima - e.porche; h.y = 0f;
                        if (h.magnitude > 60f || h.magnitude < 6f) continue;
                        float nota = Vector3.Angle(monte, h);
                        if (nota < mejor) { mejor = nota; p = cima; hay = true; }
                    }
                    // Hilo sendero (9/12/2026): los postes con luz ya no existen. Quedan los de la línea del Collado,
                    // apagados; el uno está al borde del claro, a la vista de la ventana.
                    var linea = MundoBosque.LineaDelCollado;
                    for (int i = 0; i < linea.Length; i++)
                    {
                        Vector2 q = linea[i];
                        Vector3 cima = new Vector3(q.x, MundoBosque.Altura(q) + MundoBosque.AltoPoste, q.y);
                        Vector3 h = cima - e.porche; h.y = 0f;
                        if (h.magnitude > 60f || h.magnitude < 6f) continue;
                        float nota = Vector3.Angle(monte, h);
                        if (nota < mejor) { mejor = nota; p = cima; hay = true; }
                    }
                    if (!hay || k > 0) return false;
                    yFija = p.y;
                    return true;
                }
                default:
                    return false;
            }
        }

        // ------------------------------------------------------------ pintado sobre la foto

        static readonly Color cTierra = new Color(0.1f, 0.08f, 0.055f), cOjo = new Color(0.72f, 0.95f, 0.58f);

        public void Pintar(Lienzo l, EscenaVentana e, bool encima)
        {
            if (!Vigente || l == null || e == null || e.cam == null) return;
            try
            {
                if (!encima && actual.claroLevantado) ClaroLevantado(l, e);
                if (encima)
                {
                    for (int i = 0; i < actual.animales.Count; i++)
                        if (actual.animales[i].soloOjos) Ojos(l, e);
                    actual = null;                                          // la foto ya está hecha
                }
            }
            catch (System.Exception x) { Debug.LogWarning("[Fauna] Ventana, al pintar: " + x.Message); }
        }

        static bool Donde(Lienzo l, EscenaVentana e, Vector3 mundo, out Vector2 p, out float metro)
        {
            p = Vector2.zero; metro = 0f;
            Vector3 v = FotoEscena.EnFoto(e.cam, mundo);
            if (v.z <= 0.3f || v.x < -0.05f || v.x > 1.05f || v.y < -0.05f || v.y > 1.1f) return false;
            Vector3 v2 = FotoEscena.EnFoto(e.cam, mundo + Vector3.up);
            p = new Vector2(v.x * l.w, v.y * l.h);
            metro = Mathf.Abs(v.y - v2.y) * l.h;
            return true;
        }

        /// <summary>La tierra del claro levantada a hozadas junto a la furgoneta: manchas oscuras, terrones, sin orden.</summary>
        void ClaroLevantado(Lienzo l, EscenaVentana e)
        {
            var r = new System.Random(semilla + 5);
            Vector3 monte = e.haciaMonte.sqrMagnitude > 0.01f ? e.haciaMonte.normalized : Vector3.forward;
            Vector3 lat = Vector3.Cross(Vector3.up, monte);
            Vector3 centro = e.furgoneta != null ? Vector3.Lerp(e.porche, e.furgoneta.position, 0.7f) : e.porche + monte * 8f;
            for (int i = 0; i < 70; i++)
            {
                Vector3 q = FotoEscena.Suelo(centro + monte * ((float)r.NextDouble() * 9f - 3f) + lat * ((float)r.NextDouble() * 10f - 5f)) + Vector3.up * 0.03f;
                Vector2 p; float m;
                if (!Donde(l, e, q, out p, out m)) continue;
                float rx = Mathf.Max(0.8f, m * (0.25f + (float)r.NextDouble() * 0.45f)), ry = Mathf.Max(0.5f, rx * 0.35f);
                l.Elipse(p.x, p.y, rx, ry, cTierra, 0.55f, Mathf.Max(0.8f, rx * 0.5f));
                if (r.NextDouble() < 0.4) l.Disco(p.x + rx * 0.4f, p.y - ry, Mathf.Max(0.5f, ry * 0.6f), new Color(0.05f, 0.04f, 0.03f), 0.6f, 0.6f);
            }
        }

        /// <summary>Dos ojos verdes a la altura del suelo, quietos, en el borde de la luz del porche. Nada más del zorro.</summary>
        void Ojos(Lienzo l, EscenaVentana e)
        {
            var r = new System.Random(semilla + 9);
            Vector3 monte = e.haciaMonte.sqrMagnitude > 0.01f ? e.haciaMonte.normalized : Vector3.forward;
            Vector3 lat = Vector3.Cross(Vector3.up, monte);
            Vector3 q = FotoEscena.Suelo(e.porche + monte * (6.5f + (float)r.NextDouble() * 2f) + lat * ((float)r.NextDouble() * 4f - 2f)) + Vector3.up * 0.3f;
            Vector2 p; float m;
            if (!Donde(l, e, q, out p, out m)) return;
            float sep = Mathf.Max(1.6f, m * 0.07f), rad = Mathf.Max(0.55f, m * 0.018f);
            for (int k = -1; k <= 1; k += 2)
            {
                l.Disco(p.x + k * sep * 0.5f, p.y, rad * 3.2f, cOjo, 0.12f, rad * 2f);   // el halo, comido por la niebla
                l.Disco(p.x + k * sep * 0.5f, p.y, rad, cOjo, 0.95f, 0.5f);
                l.Escribir(Mathf.RoundToInt(p.x + k * sep * 0.5f), Mathf.RoundToInt(p.y), new Color(0.95f, 1f, 0.9f, 1f));
            }
        }
    }
}
