using System.Collections.Generic;
using System.Text;
using TheFog.Partida;
using UnityEngine;

namespace TheFog.Valdara.Degradacion
{
    /// <summary>
    /// Hilo degradación: coloca en la escena el pueblo que ha decidido GeneradorPueblo. Vale en Play y en el editor (la
    /// ventana «Pueblo por días»). No decide nada: solo abre puertas, cambia materiales, clona plantillas, mueve el corte
    /// y pone los puntos de parada. Todo lo de un día cuelga de «VALDARA DEGRADACION/Hoy» y se rehace entero cada vez.
    ///
    /// Norma del equipo: lo que se coloca es un modelo del proyecto. Si el modelo de una pieza no tiene plantilla, no se
    /// pone nada en su lugar: queda un SitioPendiente (sin malla) y se apunta en el informe.
    /// </summary>
    public static class AplicadorPueblo
    {
        public const string NombreHoy = "Hoy";

        // Materiales con los que se construyó cada casa, para devolverlos antes de volver a aplicar la humedad.
        static readonly Dictionary<Renderer, Material> originales = new Dictionary<Renderer, Material>();

        public static string Aplicar(DatosDegradacion datos, CensoPueblo censo, EstadoPueblo p, PlantillasPueblo plantillas, Transform raiz)
        {
            var puestos = new SortedDictionary<string, int>(System.StringComparer.Ordinal);
            var pendientes = new SortedDictionary<string, int>(System.StringComparer.Ordinal);

            var viejo = raiz.Find(NombreHoy);
            if (viejo != null) Destruir(viejo.gameObject);
            var hoy = new GameObject(NombreHoy).transform;
            hoy.SetParent(raiz, false);

            var puertas = new Dictionary<string, PuertaLlamable>();
            foreach (var pl in UnityEngine.Object.FindObjectsByType<PuertaLlamable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (pl != null && !string.IsNullOrEmpty(pl.id) && !puertas.ContainsKey(pl.id)) puertas[pl.id] = pl;

            Casas(datos, p, plantillas, puertas);
            Piezas(datos, p, plantillas, puertas, hoy, puestos, pendientes);
            Corte(datos, p, plantillas);
            Sitios(datos, p, puertas, hoy);
            Ambiente(datos, p);

            var sb = new StringBuilder();
            sb.Append("Puesto: ").AppendLine(puestos.Count > 0 ? Lista(puestos) : "(nada)");
            sb.Append("Pendiente de modelo (no se ha puesto nada en su lugar): ").AppendLine(pendientes.Count > 0 ? Lista(pendientes) : "(nada)");
            sb.Append("Sitios:");
            foreach (var s in p.sitios) if (!s.ausente) sb.Append(' ').Append(s.id).Append('=').Append(s.version).Append(s.abierto ? "" : "(cerrado)");
            return sb.ToString();
        }

        static string Lista(SortedDictionary<string, int> d)
        {
            var sb = new StringBuilder();
            foreach (var kv in d) { if (sb.Length > 0) sb.Append(", "); sb.Append(kv.Key); if (kv.Value > 1) sb.Append(" ×").Append(kv.Value); }
            return sb.ToString();
        }

        static void Destruir(GameObject go)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(go); else UnityEngine.Object.DestroyImmediate(go);
            // En Play el objeto sigue ahí hasta el final del fotograma: se aparta para que Find no lo vuelva a encontrar.
            if (Application.isPlaying) { go.name = "(retirado)"; go.SetActive(false); }
        }

        // ------------------------------------------------------------------ Casas: puerta, rótulo y humedad

        static void Casas(DatosDegradacion datos, EstadoPueblo p, PlantillasPueblo plantillas, Dictionary<string, PuertaLlamable> puertas)
        {
            foreach (var par in originales) if (par.Key != null) par.Key.sharedMaterial = par.Value;
            originales.Clear();
            string llamar = datos.T("rotulo_llamar");

            foreach (var casa in p.casas)
            {
                PuertaLlamable puerta;
                if (!puertas.TryGetValue(casa.id, out puerta)) continue;
                var hoja = puerta.transform;
                var reposo = hoja.GetComponent<PuertaReposo>();
                if (reposo == null) reposo = hoja.gameObject.AddComponent<PuertaReposo>();
                if (!reposo.tomada) { reposo.posicion = hoja.localPosition; reposo.giro = hoja.localRotation; reposo.rotulo = puerta.rotulo; reposo.tomada = true; }
                hoja.localPosition = reposo.posicion;
                hoja.localRotation = reposo.giro;

                if (casa.puertaGrados > 0.5f)
                {
                    // Gira sobre su canto izquierdo hacia dentro de la casa, como la puerta entreabierta del constructor.
                    var mf = hoja.GetComponent<MeshFilter>();
                    float media = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.extents.x : 0.5f;
                    hoja.RotateAround(hoja.TransformPoint(new Vector3(-media, 0f, 0f)), Vector3.up, -casa.puertaGrados);
                }

                var sitio = p.SitioDeCasa(casa.id);
                string rotulo = !string.IsNullOrEmpty(casa.rotulo) ? casa.rotulo : (sitio != null && !string.IsNullOrEmpty(sitio.rotulo) ? sitio.rotulo : null);
                puerta.rotulo = rotulo ?? (string.IsNullOrEmpty(reposo.rotulo) ? llamar : reposo.rotulo);

                if (casa.humedad <= 0 || plantillas == null || hoja.parent == null) continue;
                foreach (var r in hoja.parent.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var m = r.sharedMaterial;
                    if (m == null) continue;
                    Material nuevo = null;
                    if (r.name == "Zocalo" && plantillas.zocaloHumedo != null) nuevo = plantillas.zocaloHumedo;
                    else if (casa.humedad >= 2 && plantillas.calHumeda != null && r.name != "Hastial" && (m.name == "Casa_CalExterior" || m.name == "Pueblo_CalSucia")) nuevo = plantillas.calHumeda;
                    if (nuevo == null || nuevo == m) continue;
                    originales[r] = m;
                    r.sharedMaterial = nuevo;
                }
            }
        }

        // ------------------------------------------------------------------ Piezas

        static void Piezas(DatosDegradacion datos, EstadoPueblo p, PlantillasPueblo plantillas, Dictionary<string, PuertaLlamable> puertas,
                           Transform hoy, SortedDictionary<string, int> puestos, SortedDictionary<string, int> pendientes)
        {
            var grupos = new Dictionary<string, Transform>();
            var techo = new Dictionary<string, float>();   // por origen: hasta dónde llega la última pieza que no va «encima»
            foreach (var el in p.elementos)
            {
                Transform g;
                if (!grupos.TryGetValue(el.origen, out g))
                {
                    g = new GameObject(el.origen).transform;
                    g.SetParent(hoy, false);
                    grupos[el.origen] = g;
                }
                float suelo = Suelo(el, puertas);
                float y = suelo, arriba;
                if (el.encima && techo.TryGetValue(el.origen, out arriba)) y = arriba;

                var plantilla = plantillas != null ? plantillas.Buscar(el.modelo) : null;
                GameObject go;
                if (plantilla == null)
                {
                    go = new GameObject("FALTA " + el.modelo);
                    go.transform.SetParent(g, false);
                    go.transform.SetPositionAndRotation(new Vector3(el.x, y, el.z), Quaternion.Euler(0f, el.giro, 0f));
                    var sp = go.AddComponent<SitioPendiente>();
                    var md = datos.Modelo(el.modelo);
                    sp.clave = el.modelo; sp.que = md != null ? md.que : ""; sp.origen = el.origen;
                    Suma(pendientes, el.modelo);
                }
                else
                {
                    go = UnityEngine.Object.Instantiate(plantilla, g);
                    go.name = el.modelo;
                    go.transform.SetPositionAndRotation(new Vector3(el.x, y, el.z), Quaternion.Euler(0f, el.giro, 0f));
                    go.SetActive(true);
                    var b = Limites(go);
                    if (b.size.sqrMagnitude > 0f)
                    {
                        go.transform.position += Vector3.up * (y - b.min.y);   // apoyada, sea donde sea su pivote
                        if (!el.encima) techo[el.origen] = y + b.size.y;
                    }
                    Suma(puestos, el.modelo);
                }

                if (string.IsNullOrEmpty(el.sonido)) continue;
                var s = new GameObject("Sonido " + el.sonido).AddComponent<PuntoSonido>();
                s.transform.SetParent(go.transform, false);
                s.transform.localPosition = Vector3.up * 0.5f;
                s.id = el.sonido; s.bucle = true; s.distanciaMax = 9f; s.volumen = 0.3f;
                s.notas = "Hilo degradación: acompaña a «" + el.modelo + "» (" + el.origen + "). " + el.nota;
            }
        }

        static void Suma(SortedDictionary<string, int> d, string k) { int v; d.TryGetValue(k, out v); d[k] = v + 1; }

        /// <summary>Altura del suelo para una pieza: el de su casa si es de una casa; si no, el terreno.</summary>
        static float Suelo(ElementoPueblo el, Dictionary<string, PuertaLlamable> puertas)
        {
            PuertaLlamable puerta;
            if (el.origen.StartsWith("casa:") && puertas.TryGetValue(el.origen.Substring(5), out puerta) && puerta.transform.parent != null)
                return puerta.transform.parent.position.y;
            return Suelo(el.x, el.z);
        }

        public static float Suelo(float x, float z)
        {
            var t = Terrain.activeTerrain;
            if (t != null) return t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y;
            RaycastHit hit;
            return Physics.Raycast(new Vector3(x, 200f, z), Vector3.down, out hit, 400f) ? hit.point.y : 0f;
        }

        static Bounds Limites(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        // ------------------------------------------------------------------ El corte de la calle sur

        static void Corte(DatosDegradacion datos, EstadoPueblo p, PlantillasPueblo plantillas)
        {
            foreach (var co in p.cordones)
            {
                if (plantillas != null && plantillas.vallasCalleSur != null && co.calle == "sur")
                {
                    // Las vallas que ya puso el constructor se mueven con el corte (están hechas en z = zVallasAlConstruir).
                    plantillas.vallasCalleSur.position = plantillas.posicionVallasAlConstruir + new Vector3(0f, 0f, co.z - plantillas.zVallasAlConstruir);
                }
            }
        }

        // ------------------------------------------------------------------ Sitios

        static void Sitios(DatosDegradacion datos, EstadoPueblo p, Dictionary<string, PuertaLlamable> puertas, Transform hoy)
        {
            var g = new GameObject("Paradas").transform;
            g.SetParent(hoy, false);
            foreach (var s in p.sitios)
            {
                if (s.ausente) continue;
                var sd = datos.Sitio(s.id);
                Vector3 pos = new Vector3(s.x, Suelo(s.x, s.z), s.z);
                Quaternion giro = Quaternion.Euler(0f, s.mira, 0f);
                AnclaGuion ancla = sd != null && !string.IsNullOrEmpty(sd.lugar.ancla) ? BuscarAncla(sd.lugar.ancla) : null;
                bool delCorte = sd != null && !string.IsNullOrEmpty(sd.lugar.cordon);
                if (ancla != null && delCorte) ancla.transform.SetPositionAndRotation(pos, giro);          // el ancla sigue al corte
                else if (ancla != null && string.IsNullOrEmpty(s.casa)) { pos = ancla.transform.position; giro = ancla.transform.rotation; }

                // Los sitios que son una casa se usan llamando a su puerta. Los demás, con un punto de parada.
                if (!string.IsNullOrEmpty(s.casa) && puertas.ContainsKey(s.casa)) continue;
                if (!s.abierto) continue;
                var go = new GameObject("Parada " + s.id);
                go.transform.SetParent(g, false);
                go.transform.SetPositionAndRotation(pos, giro);
                var pp = go.AddComponent<PuntoParada>();
                pp.sitio = s.id; pp.rotulo = s.rotulo; pp.radio = s.radio > 0f ? s.radio : 2.5f;
            }
        }

        static AnclaGuion BuscarAncla(string id)
        {
            foreach (var a in UnityEngine.Object.FindObjectsByType<AnclaGuion>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (a != null && a.id == id) return a;
            return null;
        }

        // ------------------------------------------------------------------ Farolas, siluetas y niebla baja

        static void Ambiente(DatosDegradacion datos, EstadoPueblo p)
        {
            // Farolas de sodio de la plaza: cada día queda una menos. Orden fijo: por x y luego por z.
            var farolas = new List<Light>();
            var pueblo = GameObject.Find("PUEBLO DE VALDARA");
            if (pueblo != null)
                foreach (var l in pueblo.GetComponentsInChildren<Light>(true))
                    if (l.name == "Luz" && l.transform.parent != null && l.transform.parent.name == "Farola") farolas.Add(l);
            farolas.Sort((a, b) =>
            {
                int r = a.transform.position.x.CompareTo(b.transform.position.x);
                return r != 0 ? r : a.transform.position.z.CompareTo(b.transform.position.z);
            });
            for (int i = 0; i < farolas.Count; i++) farolas[i].enabled = p.farolas.Contains(i);

            // Siluetas quietas: las que tocan hoy.
            var siluetas = GameObject.Find("SILUETAS");
            if (siluetas != null)
                for (int i = 0; i < siluetas.transform.childCount; i++)
                {
                    var punto = siluetas.transform.GetChild(i);
                    bool visible = p.siluetas.Contains(i);
                    var q = punto.GetComponent<SiluetaQuieta>();
                    if (q != null) q.visibleAlEmpezar = visible;
                    if (punto.childCount > 0) punto.GetChild(0).gameObject.SetActive(visible);
                }

            // Niebla baja: el jueves solo en las afueras y en la calle sur; cada día más adentro.
            var niebla = GameObject.Find("NIEBLA BAJA");
            if (niebla != null)
            {
                var t = datos.trazado;
                foreach (Transform banco in niebla.transform)
                {
                    float dx = banco.position.x - t.plazaX, dz = banco.position.z - t.plazaZ;
                    bool sur = banco.position.z < t.plazaZ - t.plazaMedioZ - 4f;
                    banco.gameObject.SetActive(sur || Mathf.Sqrt(dx * dx + dz * dz) >= p.nieblaDesde);
                }
            }
        }
    }
}
