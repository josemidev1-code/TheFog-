using System.Collections.Generic;
using TheFog.Entorno;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheFog.EditorTools.Entorno
{
    /// <summary>
    /// El sendero de la torre (hilo sendero, 9/12/2026). Josemi: «quitaría los postes de cables y haría un sendero que
    /// tengas que ir con la linterna, pero no muy largo, y acercaría la torre de control».
    ///
    /// Sustituye a BosqueTendido.cs. En el sendero ya no hay postes, ni cables, ni una luz por poste: va del cruce al
    /// claro de la torre en 57 m, con dos recodos, y el bosque se cierra sobre él. De noche no llega ninguna luz: lo
    /// oscurece el juego (BosqueJuegoSendero) y se recorre con la linterna.
    ///
    /// Los postes que quedan son los de la línea del Collado (decisión de Josemi del mismo día, «Línea muerta fuera
    /// del sendero»): seis postes apagados que corren al otro lado del cercado, pasan por detrás de la torre y se
    /// pierden monte arriba, con el vano del dos al tres caído. Ver PostesDeLaLinea y CablesMuertos.
    ///
    /// Lo que pone, todo con modelos que ya estaban en el proyecto (ninguno nuevo):
    /// - dos filas de árboles a cada lado, pegadas al camino, con muchos secos (kit de Elbolilloduro);
    /// - la encina del primer recodo y dos árboles secos grandes (modelos de Josemi: encina, arbol_seco);
    /// - un cercado viejo de piedra seca, caído a trozos, a lo largo del tramo del medio y cerrando detrás del segundo
    ///   recodo (muro_piedra, de Josemi): es el rincón donde aparece la silueta;
    /// - troncos caídos, tocones, peñas, ramas en el suelo y matorral en los bordes;
    /// - el cableado que queda: la manguera del generador a la pared del cuartel y el cable que sube por una pata de la
    ///   torre (la torre se alimenta por un cable enterrado a lo largo del sendero).
    /// - la línea del Collado: postes (poste_luz, de Josemi) y cables muertos, fuera del sendero.
    ///
    /// Nada usa UnityEngine.Random: todo sale de un System.Random con semilla fija, para no alterar el resto del bosque.
    /// Las medidas del trazado están en MundoBosque (Senderos, Claros, Torre).
    /// </summary>
    public static partial class BosqueBuilder
    {
        const string CableMesh = KitDir + "Tendido/Cables.asset";
        const string CableMat = MatDir + "Cable.mat";
        const float CableRadio = 0.02f;

        const float Comba = 0.028f;          // flecha de un cable tenso, en proporción a la longitud del vano
        /// <summary>Sin árboles a esta distancia de la línea del Collado: la calle abierta entre los pinos.</summary>
        const float CalleTendido = 4f;

        // Asentamiento sigue recorriendo esta lista para conectar las luces del camino al generador: está vacía, porque
        // ni el sendero ni la línea muerta llevan luces.
        static readonly List<Light> lucesCamino = new List<Light>();
        /// <summary>Bajo los cables de la línea del Collado (BosqueBuilder.Arboles quita ahí los árboles).</summary>
        static bool BajoElTendido(Vector2 p, float margen) { return MundoBosque.DistanciaALaLinea(p) < margen; }

        // ---- Sitios del sendero. Los hitos (encina, rincón del cercado, árboles secos) están en MundoBosque, para que el
        //      juego y los demás hilos puedan nombrarlos; si se cambia MundoBosque.Senderos[1], se mueven solos.
        static Vector2 Recodo1 { get { return MundoBosque.SenderoTorre[1]; } }
        static Vector2 Recodo2 { get { return MundoBosque.SenderoTorre[2]; } }
        static Vector2 RumboMedio { get { return (Recodo2 - Recodo1).normalized; } }
        static Vector2 Izquierda(Vector2 rumbo) { return MundoBosque.Izquierda(rumbo); }

        /// <summary>La silueta: en el rincón del cercado, pasado el segundo recodo (donde apunta la linterna).</summary>
        static Vector2 SitioSilueta { get { return MundoBosque.RinconDelCercado; } }
        static Vector2 SitioZonaSilueta { get { return (Recodo1 + Recodo2) * 0.5f; } }
        static Vector2 SitioEncina { get { return MundoBosque.EncinaDelRecodo; } }
        /// <summary>
        /// Cámara 01 (SENDERO): por fuera del primer recodo, en el eje del tramo del medio, mirándolo entero hasta el rincón
        /// del cercado. Queda a 5 m de la encina (fuera de su copa) y los árboles del camino no se plantan a su alrededor.
        /// </summary>
        static Vector2 MiraCamaraSendero { get { return Recodo1 + RumboMedio * 14f; } }
        static Vector2 SitioCamaraSendero { get { return Recodo1 - RumboMedio * 2f; } }

        /// <summary>
        /// Se llama desde Asentamiento donde antes se tendía la línea (por eso conserva el nombre). Pone el sendero
        /// oscuro y el cableado que queda. No crea ninguna luz.
        /// </summary>
        static void Tendido(Transform root, GameObject casa, GameObject torre, Vector3 frenteCasa)
        {
            lucesCamino.Clear();
            // Primero los postes de la línea muerta: así lo del sendero los encuentra ocupando su sitio y no se les echa encima.
            var cabezas = PostesDeLaLinea(Group(root, "Linea del Collado"));
            var rnd = new System.Random(1987);
            var grupo = Group(root, "Sendero de la torre");
            Cercado(Group(grupo, "Cercado de piedra"), rnd);
            Hitos(Group(grupo, "Arboles grandes"), rnd);
            int n = Flanco(Group(grupo, "Arboles del sendero"), rnd);
            int m = Bordes(Group(grupo, "Bordes"), rnd);
            Cableado(Group(root, "Cableado"), casa, torre, cabezas);
            Debug.Log("[Bosque] Sendero de la torre: " + MundoBosque.Longitud(MundoBosque.SenderoTorre).ToString("0") + " m, "
                      + n + " árboles pegados al camino y " + m + " cosas en los bordes. Sin postes ni luces. Línea del Collado: "
                      + cabezas.Count + " postes apagados fuera del sendero, con el vano del " + (MundoBosque.VanoCaido + 1) + " al "
                      + (MundoBosque.VanoCaido + 2) + " en el suelo.");
        }

        // ---------------------------------------------------------------- La línea del Collado (muerta)

        /// <summary>
        /// Los postes de la línea del Collado (decisión de Josemi, 9/12/2026: «Línea muerta fuera del sendero»; detalle en
        /// docs/lore/TEXTOS_PROPUESTOS.md, 8.1). El modelo es el poste que ya había (poste_luz). Sin luz ninguna. Están
        /// donde dice MundoBosque.LineaDelCollado y se llaman «Poste N de la linea», contando desde el cuartel.
        /// Devuelve los cuatro aisladores de cada poste, para colgar los cables; vacío si falta el modelo.
        /// </summary>
        static List<Vector3[]> PostesDeLaLinea(Transform parent)
        {
            var cabezas = new List<Vector3[]>();
            // El modelo entero, no el de bajo detalle: los aisladores se miden en su malla.
            string modelo = TripoDir + "poste_luz/poste_luz.gltf";
            if (!Hay(modelo)) { Debug.LogWarning("[Bosque] Falta poste_luz: la línea del Collado se queda sin postes."); return cabezas; }
            var linea = MundoBosque.LineaDelCollado;
            var rnd = new System.Random(1988);
            for (int k = 0; k < linea.Length; k++)
            {
                // Cada poste mira de través a la línea: el travesaño (eje z del modelo) queda perpendicular a los cables.
                // En los postes de ángulo (el dos y el tres), a la bisectriz.
                Vector2 antes = k == 0 ? linea[0] - (linea[1] - linea[0]) : linea[k - 1];
                Vector2 despues = k == linea.Length - 1 ? linea[k] + (linea[k] - linea[k - 1]) : linea[k + 1];
                Vector2 d = (despues - antes).normalized;
                float giro = Entre(rnd, -3f, 3f);
                var poste = Prop(modelo, parent, linea[k], Yaw(new Vector3(d.x, 0f, d.y)) + 90f + giro, 1f, false, 0.6f);
                if (poste == null) { cabezas.Clear(); return cabezas; }
                poste.name = "Poste " + (k + 1) + " de la linea";
                var c = poste.AddComponent<CapsuleCollider>(); c.direction = 1; c.radius = 0.18f; c.height = 6f;
                c.center = poste.transform.InverseTransformPoint(poste.transform.position + Vector3.up * 3f);
                cabezas.Add(Aisladores(poste));
            }
            Physics.SyncTransforms();
            return cabezas;
        }

        /// <summary>Los cuatro aisladores del travesaño, medidos en la malla del poste: el punto donde apoya el hilo.</summary>
        static Vector3[] Aisladores(GameObject poste)
        {
            var mf = poste.GetComponentInChildren<MeshFilter>();
            var vs = mf.sharedMesh.vertices;
            float[][] bandas = { new[] { -2.6f, -1.95f }, new[] { -1.95f, -1.3f }, new[] { 1.0f, 1.75f }, new[] { 1.75f, 2.6f } }; // en z local
            var res = new Vector3[4];
            for (int i = 0; i < 4; i++)
            {
                Vector3 cima = new Vector3(0f, float.MinValue, 0f);
                foreach (var p in vs) if (p.z >= bandas[i][0] && p.z < bandas[i][1] && p.y > cima.y) cima = p;
                if (cima.y == float.MinValue) cima = new Vector3(0f, mf.sharedMesh.bounds.max.y, (bandas[i][0] + bandas[i][1]) * 0.5f);
                res[i] = mf.transform.TransformPoint(cima + Vector3.down * 0.1f);
            }
            return res;
        }

        /// <summary>
        /// Los cables de la línea muerta: cuatro hilos tensos de poste a poste, salvo el vano caído (MundoBosque.VanoCaido,
        /// del poste dos al tres). Ahí los hilos se partieron junto al dos: del dos cuelgan cuatro cabos sueltos y, desde
        /// el tres, cada hilo baja hasta el suelo y queda tendido en la calle, hacia el dos, sin llegar.
        /// </summary>
        static void CablesMuertos(List<Vector3> v, List<int> tri, List<Vector3[]> cabezas)
        {
            var linea = MundoBosque.LineaDelCollado;
            if (cabezas.Count != linea.Length) return;
            var rnd = new System.Random(1989);
            for (int k = 0; k < linea.Length - 1; k++)
            {
                if (k != MundoBosque.VanoCaido)
                {
                    for (int i = 0; i < 4; i++) Vano(v, tri, cabezas[k][i], cabezas[k + 1][i], Comba);
                    continue;
                }
                Vector2 a = linea[k], b = linea[k + 1], haciaDos = (a - b).normalized, lado = new Vector2(-haciaDos.y, haciaDos.x);
                float largo = Vector2.Distance(a, b);
                for (int i = 0; i < 4; i++)
                {
                    // Todos los números al azar, antes de hacer nada.
                    float cabo = Entre(rnd, 0.7f, 3.1f), cae = Entre(rnd, 2.4f, 4.4f), tendido = Entre(rnd, 7f, 12f);
                    float onda = Entre(rnd, 0.12f, 0.3f), fase = Entre(rnd, 0f, 6.28f), vuelve = Entre(rnd, 0.25f, 0.6f);
                    // Cabo suelto del poste dos: cuelga a plomo, apenas vencido hacia el vano.
                    Vector3 arriba = cabezas[k][i], hacia = new Vector3(-haciaDos.x, 0f, -haciaDos.y);
                    Tubo(v, tri, new[] { arriba, arriba + Vector3.down * (cabo * 0.5f) + hacia * 0.05f, arriba + Vector3.down * cabo + hacia * 0.12f }, CableRadio);
                    // Hilo del poste tres: baja casi a plomo, se tiende al llegar abajo y sigue por el suelo.
                    Vector3 cabeza = cabezas[k + 1][i];
                    Vector2 c = new Vector2(cabeza.x, cabeza.z);
                    float aUnLado = Vector2.Dot(c - b, lado);                       // lo que se aparta el aislador del eje de la línea
                    tendido = Mathf.Min(tendido, largo - cae - 2.5f);
                    Vector2 toca = c + haciaDos * cae;
                    float ySuelo = Suelo(toca, 0f).y + CableRadio * 1.2f;
                    var pts = new List<Vector3>();
                    const int N = 10;
                    for (int j = 0; j < N; j++)
                    {
                        float t = j / (float)N;
                        Vector2 xz = Vector2.Lerp(c, toca, t * t);
                        pts.Add(new Vector3(xz.x, Mathf.Lerp(cabeza.y, ySuelo, 1f - (1f - t) * (1f - t)), xz.y));
                    }
                    for (float s = 0f; s <= tendido; s += 0.8f)
                    {
                        float t = s / Mathf.Max(0.1f, tendido);
                        Vector2 xz = toca + haciaDos * s + lado * (-aUnLado * vuelve * t + Mathf.Sin(s * 0.9f + fase) * onda * Mathf.Min(1f, s));
                        pts.Add(Suelo(xz, 0f) + Vector3.up * (CableRadio * 1.2f));
                    }
                    Tubo(v, tri, pts, CableRadio);
                }
            }
        }

        /// <summary>Hilo colgado entre dos puntos, con su comba.</summary>
        static void Vano(List<Vector3> v, List<int> tri, Vector3 a, Vector3 b, float comba)
        {
            const int N = 14;
            float flecha = Vector3.Distance(a, b) * comba;
            var pts = new Vector3[N + 1];
            for (int i = 0; i <= N; i++)
            {
                float t = i / (float)N;
                pts[i] = Vector3.Lerp(a, b, t) + Vector3.down * (flecha * 4f * t * (1f - t));
            }
            Tubo(v, tri, pts, CableRadio);
        }

        // ---------------------------------------------------------------- Cercado de piedra seca

        /// <summary>
        /// Un cercado viejo de piedra seca: un lienzo a la izquierda del tramo del medio (yendo a la torre) y otro que
        /// cierra por detrás del segundo recodo, haciendo rincón. Le faltan piezas (caído a trozos). Es lo que la linterna
        /// alumbra detrás de la silueta: sin algo claro detrás, una figura negra en un bosque negro no se ve.
        /// </summary>
        static void Cercado(Transform parent, System.Random rnd)
        {
            if (!Hay(Tripo("muro_piedra"))) { Debug.LogWarning("[Bosque] Falta muro_piedra: el sendero se queda sin cercado."); return; }
            const float Pieza = 2.6f;                       // el modelo mide 2,7 m de largo, 0,6 de grueso y 1 de alto
            Vector2 rumbo = RumboMedio, izq = Izquierda(rumbo);
            // Lienzo largo, a 2,9 m del eje del camino.
            Vector2 a = Recodo1 + rumbo * 5f + izq * 2.9f, b = Recodo2 + rumbo * 8.4f + izq * 2.9f;
            Lienzo(parent, a, b, Pieza, rnd, 0.24f);
            // Lienzo que cierra por detrás de la silueta (cruza la prolongación del tramo, a 2 m de su espalda).
            Vector2 c = Recodo2 + rumbo * 8.6f + izq * 2.4f, d = Recodo2 + rumbo * 8.6f - izq * 3.4f;
            Lienzo(parent, c, d, Pieza, rnd, 0f);
        }

        static void Lienzo(Transform parent, Vector2 a, Vector2 b, float pieza, System.Random rnd, float caido)
        {
            Vector2 dir = (b - a).normalized;
            int n = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(a, b) / pieza));
            for (int i = 0; i < n; i++)
            {
                bool falta = rnd.NextDouble() < caido;
                float giro = Entre(rnd, -4f, 4f) + (rnd.Next(2) == 0 ? 180f : 0f);
                float escala = Entre(rnd, 0.94f, 1.06f);
                if (falta) continue;
                Vector2 p = a + dir * (pieza * (i + 0.5f));
                if (ClaroDistance(p) < 1f || PathDistance(p) < 2f) continue;
                var go = Prop(Tripo("muro_piedra"), parent, p, Yaw(new Vector3(dir.x, 0f, dir.y)) + giro, escala, false, 0.7f);
                if (go == null) return;
                go.name = "Muro de piedra";
                Malla(go);
                go.isStatic = true;
            }
        }

        // ---------------------------------------------------------------- Árboles grandes (modelos de Josemi)

        static void Hitos(Transform parent, System.Random rnd)
        {
            // La encina del primer recodo: la copa (7,4 m de ancho) tapa el cielo justo donde se pierde de vista el cuartel.
            Arbol(Tripo("encina"), parent, SitioEncina, Entre(rnd, 0f, 360f), 1.1f, "Encina del recodo");
            // Un árbol seco detrás del rincón del cercado, a la espalda de la silueta, y otro a media recta, al otro lado.
            Arbol(Tripo("arbol_seco"), parent, MundoBosque.ArbolSecoDelRincon, Entre(rnd, 0f, 360f), 1.05f, "Arbol seco del rincon");
            Arbol(Tripo("arbol_seco"), parent, MundoBosque.ArbolSecoDeLaRecta, Entre(rnd, 0f, 360f), 0.9f, "Arbol seco de la recta");
        }

        static void Arbol(string path, Transform parent, Vector2 p, float yaw, float escala, string nombre)
        {
            var go = Prop(path, parent, p, yaw, escala, false, 1.4f);
            if (go == null) return;
            go.name = nombre;
            Tronco(go);
            go.isStatic = true;
        }

        // ---------------------------------------------------------------- Árboles pegados al camino

        /// <summary>
        /// Dos filas de árboles a cada lado del sendero, entre los dos claros: la primera a 2,4-3,4 m del eje (queda un
        /// pasillo de casi cinco metros), con un árbol cada 2,7 m por lado, y la segunda a 5-7 m. El bosque general (BosqueBuilder.Arboles) no planta a menos
        /// de 2,4 m y con una malla de 6 m: sin esto, entre árbol y árbol se veía el cielo y el camino no quedaba cerrado.
        /// </summary>
        static int Flanco(Transform parent, System.Random rnd)
        {
            var pinos = Modelos("Pino_A", "Pino_B", "Pino_C", "Pino_D");
            var pinosSecos = Modelos("Pino_A_Seco", "Pino_B_Seco", "Pino_C_Seco", "Pino_D_Seco");
            var hojaSeca = Modelos("Arbol_A_Seco", "Arbol_B_Seco", "Arbol_C_Seco", "Arbol_D_Seco", "Arbol_E_Seco", "Arbol_F_Seco", "Arbol_G_Seco");
            if (pinos.Count == 0 || pinosSecos.Count == 0 || hojaSeca.Count == 0) return 0;
            var linea = MundoBosque.SenderoTorre;
            float largo = MundoBosque.Longitud(linea);
            Vector2 silueta = SitioSilueta;
            int n = 0;
            for (int fila = 0; fila < 2; fila++)
            {
                float paso = fila == 0 ? 2.7f : 3.7f;
                for (float s = 6f; s < largo - 2f; s += paso)
                for (int ld = 0; ld < 2; ld++)
                {
                    // Todos los números al azar se sacan antes de decidir nada: así un árbol que no cabe no mueve a los demás.
                    float desvio = Entre(rnd, -0.9f, 0.9f), lejos = fila == 0 ? Entre(rnd, 2.4f, 3.4f) : Entre(rnd, 5f, 7.2f);
                    float tipo = (float)rnd.NextDouble(), escala = Entre(rnd, 0.8f, 1.08f), yaw = Entre(rnd, 0f, 360f);
                    float cabeceoX = Entre(rnd, -3f, 3f), cabeceoZ = Entre(rnd, -3f, 3f);
                    int cual = rnd.Next(1000);
                    Vector2 rumbo;
                    Vector2 eje = MundoBosque.PuntoEn(linea, s + desvio, out rumbo);
                    float lado = ld == 0 ? 1f : -1f;
                    Vector2 p = eje + Izquierda(rumbo) * (lado * lejos);
                    if (ClaroDistance(p) < 1.5f) continue;                                   // en los claros no: son lo único despejado
                    if (PathDistance(p) < (fila == 0 ? 2.3f : 4.2f)) continue;               // en los recodos caería sobre el otro tramo
                    if (EntornoLayout.SegmentDistance(p, Recodo2, silueta) < 2.2f) continue; // la línea de vista a la silueta, libre
                    if (Vector2.Distance(p, SitioCamaraSendero) < 2.2f) continue;            // ni un tronco delante de la cámara 01
                    if (BajoElTendido(p, 3.5f)) continue;                                    // ni bajo los cables de la línea del Collado
                    if (!Free(p, 1.6f)) continue;
                    var lista = tipo < 0.5f ? pinos : tipo < 0.82f ? hojaSeca : pinosSecos;
                    var go = Poner(lista[cual % lista.Count], parent, p, yaw, escala, 0.2f * escala, cabeceoX, cabeceoZ);
                    Tronco(go);
                    Lod(go, 0.03f);
                    taken.Add(new Vector3(p.x, p.y, 2.2f));
                    n++;
                }
            }
            return n;
        }

        // ---------------------------------------------------------------- Bordes: troncos, tocones, peñas, ramas y matorral

        static int Bordes(Transform parent, System.Random rnd)
        {
            var linea = MundoBosque.SenderoTorre;
            float largo = MundoBosque.Longitud(linea);
            var troncosCaidos = Modelos("Tronco_A_Musgo", "Tronco_B", "Tronco_B_Musgo", "Tronco_C_Musgo");
            var tocones = Modelos("Tocon_A", "Tocon_A_Musgo");
            var penas = Modelos("Roca_01_Musgo", "Roca_02_Musgo", "Roca_03_Musgo", "Roca_09_Musgo");
            var ramas = Modelos("Rama_Caida");
            var secos = Modelos("Arbusto_A_Seco", "Arbusto_B_Seco", "Arbusto_C_Seco");
            int n = 0;

            // Troncos caídos, a lo largo del borde (no cruzan el camino: se puede pasar siempre).
            float[] dondeTronco = { 15f, 34f, 46f };
            for (int i = 0; i < dondeTronco.Length && troncosCaidos.Count > 0; i++)
            {
                float lado = i % 2 == 0 ? -1f : 1f, lejos = Entre(rnd, 2.3f, 2.9f), giro = Entre(rnd, -18f, 18f), escala = Entre(rnd, 0.9f, 1.2f);
                int cual = rnd.Next(1000);
                Vector2 rumbo; Vector2 eje = MundoBosque.PuntoEn(linea, dondeTronco[i], out rumbo);
                Vector2 p = eje + Izquierda(rumbo) * (lado * lejos);
                if (ClaroDistance(p) < 0.5f || PathDistance(p) < 2.1f || !Free(p, 1.2f)) continue;
                var go = Poner(troncosCaidos[cual % troncosCaidos.Count], parent, p, Yaw(new Vector3(rumbo.x, 0f, rumbo.y)) + giro, escala, 0.08f * escala, 0f, 0f);
                Malla(go); Lod(go, 0.012f);
                taken.Add(new Vector3(p.x, p.y, 2.4f)); n++;
            }

            // Peñas con musgo por dentro del segundo recodo y a la entrada del bosque: sitios por los que orientarse a oscuras.
            float[] dondePena = { 13.5f, 39f, 41.5f };
            for (int i = 0; i < dondePena.Length && penas.Count > 0; i++)
            {
                float lado = i == 0 ? 1f : -1f, lejos = Entre(rnd, 3.1f, 4.0f), escala = Entre(rnd, 0.32f, 0.5f), yaw = Entre(rnd, 0f, 360f);
                int cual = rnd.Next(1000);
                Vector2 rumbo; Vector2 eje = MundoBosque.PuntoEn(linea, dondePena[i], out rumbo);
                Vector2 p = eje + Izquierda(rumbo) * (lado * lejos);
                if (ClaroDistance(p) < 0.5f || PathDistance(p) < 2.6f || !Free(p, 1.6f)) continue;
                var go = Poner(penas[cual % penas.Count], parent, p, yaw, escala, 0f, Entre(rnd, -6f, 6f), Entre(rnd, -6f, 6f));
                var b = Limites(go);
                go.transform.position -= Vector3.up * b.size.y * 0.18f;   // medio enterrada, como las del resto del bosque
                Malla(go); Lod(go, 0.02f);
                taken.Add(new Vector3(p.x, p.y, 3f)); n++;
            }

            // Tocones: alguien taló aquí hace años.
            for (int i = 0; i < 5 && tocones.Count > 0; i++)
            {
                float s = Entre(rnd, 8f, largo - 6f), lado = rnd.Next(2) == 0 ? 1f : -1f, lejos = Entre(rnd, 2.0f, 3.2f), escala = Entre(rnd, 0.8f, 1.3f), yaw = Entre(rnd, 0f, 360f);
                int cual = rnd.Next(1000);
                Vector2 rumbo; Vector2 eje = MundoBosque.PuntoEn(linea, s, out rumbo);
                Vector2 p = eje + Izquierda(rumbo) * (lado * lejos);
                if (ClaroDistance(p) < 0.5f || PathDistance(p) < 1.9f || !Free(p, 1f)) continue;
                var go = Poner(tocones[cual % tocones.Count], parent, p, yaw, escala, 0.05f * escala, 0f, 0f);
                Malla(go); Lod(go, 0.012f);
                taken.Add(new Vector3(p.x, p.y, 1f)); n++;
            }

            // Ramas caídas en el propio camino y en la cuneta (sin colisión: se pisan).
            for (int i = 0; i < 7 && ramas.Count > 0; i++)
            {
                float s = Entre(rnd, 7f, largo - 5f), lejos = Entre(rnd, -1.6f, 1.6f), escala = Entre(rnd, 0.5f, 0.9f), yaw = Entre(rnd, 0f, 360f);
                Vector2 rumbo; Vector2 eje = MundoBosque.PuntoEn(linea, s, out rumbo);
                Vector2 p = eje + Izquierda(rumbo) * lejos;
                if (ClaroDistance(p) < 0.5f) continue;
                var go = Poner(ramas[0], parent, p, yaw, escala, 0.05f * escala, 0f, 0f);
                SinSombra(go); Lod(go, 0.015f);
                despejado.Add(new Vector3(p.x, p.y, 0.8f)); n++;
            }

            // Matorral en las cunetas: el de Josemi (matorral, 1 m) y los arbustos secos del kit.
            bool hayMatorral = Hay(Tripo("matorral"));
            for (int i = 0; i < 22; i++)
            {
                float s = Entre(rnd, 5f, largo - 3f), lado = rnd.Next(2) == 0 ? 1f : -1f, lejos = Entre(rnd, 1.7f, 2.6f), escala = Entre(rnd, 0.7f, 1.25f), yaw = Entre(rnd, 0f, 360f);
                int cual = rnd.Next(1000);
                bool deJosemi = hayMatorral && rnd.Next(3) == 0;
                Vector2 rumbo; Vector2 eje = MundoBosque.PuntoEn(linea, s, out rumbo);
                Vector2 p = eje + Izquierda(rumbo) * (lado * lejos);
                if (ClaroDistance(p) < 0f || PathDistance(p) < 1.6f || !Free(p, 0.7f)) continue;
                if (EntornoLayout.SegmentDistance(p, Recodo2, SitioSilueta) < 1.5f) continue;
                GameObject go;
                if (deJosemi)
                {
                    go = Prop(Tripo("matorral"), parent, p, yaw, escala, false, 0.5f);
                    if (go == null) continue;
                }
                else
                {
                    if (secos.Count == 0) continue;
                    var prefab = secos[cual % secos.Count];
                    go = Poner(prefab, parent, p, yaw, prefab.name.StartsWith("Arbusto_A") ? escala * 0.5f : escala * 0.9f, 0.05f, 0f, 0f);
                    despejado.Add(new Vector3(p.x, p.y, 0.6f));
                }
                SinSombra(go); Lod(go, 0.02f);
                n++;
            }
            return n;
        }

        // ---------------------------------------------------------------- Cableado que queda

        /// <summary>
        /// Sin postes, la corriente del generador llega a la torre por un cable enterrado a lo largo del sendero. De él se
        /// ve lo de siempre en los dos extremos: la manguera del generador a la pared del cuartel y el cable que sale del
        /// suelo al pie de la torre y sube por una pata hasta la cabina. Una sola malla de tubo fino, guardada como asset.
        /// </summary>
        static void Cableado(Transform parent, GameObject casa, GameObject torre, List<Vector3[]> cabezas)
        {
            var v = new List<Vector3>(); var tri = new List<int>();
            cableNormales.Clear();

            // Los cables de la línea del Collado, sin corriente.
            CablesMuertos(v, tri, cabezas);

            // Subida por la pata de la torre más cercana a la llegada del sendero.
            {
                Vector2 llegada = MundoBosque.SenderoTorre[MundoBosque.SenderoTorre.Length - 1];
                Vector3 cerca = Suelo(Vector2.Lerp(TorrePos, llegada, 0.35f), 0f) + Vector3.up * 2f;
                Vector3 pie, alto;
                if (Pata(torre, cerca, out pie, out alto))
                {
                    // Un par de centímetros hacia fuera, para que el cable vaya por fuera de la pata y no dentro.
                    Vector3 fuera = new Vector3(cerca.x - pie.x, 0f, cerca.z - pie.z);
                    fuera = fuera.sqrMagnitude > 1e-4f ? fuera.normalized * (CableRadio * 1.5f) : Vector3.zero;
                    pie += fuera; alto += fuera;
                    float ySuelo = Suelo(new Vector2(pie.x, pie.z), 0f).y;
                    var pts = new List<Vector3>();
                    pts.Add(EnPata(pie, alto, Mathf.Max(pie.y, ySuelo - 0.1f)));       // sale del suelo
                    const int N = 8;
                    for (int i = 1; i <= N; i++) pts.Add(EnPata(pie, alto, Mathf.Lerp(pie.y + 0.4f, alto.y - 0.1f, i / (float)N)));
                    Tubo(v, tri, pts, CableRadio);
                }
                else Debug.LogWarning("[Bosque] No encuentro la pata de la torre para subir el cable.");
            }

            // Manguera del generador a la pared de la casa: por el suelo, con una onda, y sube un palmo por los troncos.
            if (generadorGo != null && casa != null)
            {
                Vector3 g = generadorGo.transform.position, pared = ParedMasCercana(casa, g);
                var suelo = new List<Vector3> { g + Vector3.up * 0.3f };
                Vector2 a = new Vector2(g.x, g.z), b = new Vector2(pared.x, pared.z), n = new Vector2(-(b - a).y, (b - a).x).normalized;
                for (int s = 1; s < 10; s++)
                {
                    float t = s / 10f;
                    float onda = Mathf.Sin(t * Mathf.PI * 2f) * 0.18f * Mathf.Sin(t * Mathf.PI);
                    suelo.Add(Suelo(Vector2.Lerp(a, b, t) + n * onda, 0f) + Vector3.up * CableRadio);
                }
                suelo.Add(pared); suelo.Add(pared + Vector3.up * 0.35f);
                Tubo(v, tri, suelo, CableRadio);
            }
            if (v.Count == 0) return;

            EnsureFolder(System.IO.Path.GetDirectoryName(CableMesh).Replace('\\', '/'));
            AssetDatabase.DeleteAsset(CableMesh);
            var mesh = new Mesh { name = "Cables", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetNormals(cableNormales); mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, CableMesh);
            var m = AssetDatabase.LoadAssetAtPath<Material>(CableMat);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, CableMat); }
            m.shader = Shader.Find("Universal Render Pipeline/Lit"); // goma negra: con luz se ve redondo, no una cinta plana
            m.SetColor("_BaseColor", new Color(0.05f, 0.05f, 0.055f));
            m.SetFloat("_Smoothness", 0.25f); m.SetFloat("_Metallic", 0f);
            m.SetFloat("_EnvironmentReflections", 0f); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            m.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(m);
            var go = new GameObject("Cables");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            go.isStatic = true;
        }

        static readonly List<Vector3> cableNormales = new List<Vector3>();

        /// <summary>
        /// El punto de la pared de la casa que queda frente al generador, a ras del suelo de tablas. Se busca con un rayo
        /// hacia el eje de la casa, así vale para la cabaña de antes (costados en z local ±2,73) y para la nueva, más ancha
        /// (±4,28), y para donde quede el generador. Si el rayo no da con la casa, el costado antiguo.
        /// </summary>
        static Vector3 ParedMasCercana(GameObject casa, Vector3 desde)
        {
            Vector3 l = casa.transform.InverseTransformPoint(desde);
            Vector3 eje = casa.transform.TransformPoint(new Vector3(l.x, SueloCasa + 0.4f, 0f));
            Vector3 origen = new Vector3(desde.x, eje.y, desde.z);
            Physics.SyncTransforms();
            bool hay = false; RaycastHit cerca = default(RaycastHit);
            foreach (var h in Physics.RaycastAll(origen, (eje - origen).normalized, Vector3.Distance(origen, eje), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (h.collider == null || !h.collider.transform.IsChildOf(casa.transform)) continue;
                if (!hay || h.distance < cerca.distance) { cerca = h; hay = true; }      // RaycastAll no los da en orden
            }
            if (hay)
            {
                Vector3 p = cerca.point + (origen - eje).normalized * (CableRadio * 1.5f);
                p.y = casa.transform.TransformPoint(new Vector3(0f, SueloCasa + 0.05f, 0f)).y;
                return p;
            }
            return casa.transform.TransformPoint(new Vector3(l.x, SueloCasa + 0.05f, l.z < 0f ? -2.66f : 2.66f));
        }

        /// <summary>
        /// La pata de la torre más cercana a un punto, por una de sus aristas: en la malla de la estructura, las patas
        /// son las únicas aristas largas y casi verticales. Pie y cabeza son los dos extremos de la misma arista.
        /// </summary>
        static bool Pata(GameObject torre, Vector3 cerca, out Vector3 pie, out Vector3 alto)
        {
            pie = alto = Vector3.zero;
            if (torre == null) return false;
            float d = float.MaxValue;
            foreach (Transform t in torre.transform)
            {
                if (t.name != "Cube_016" && t.name != "Cube_046") continue;
                var mf = t.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var vs = mf.sharedMesh.vertices; var tr = mf.sharedMesh.triangles;
                for (int i = 0; i < tr.Length; i += 3)
                for (int e = 0; e < 3; e++)
                {
                    Vector3 a = t.TransformPoint(vs[tr[i + e]]), b = t.TransformPoint(vs[tr[i + (e + 1) % 3]]);
                    if (a.y > b.y) { var x = a; a = b; b = x; }
                    float dy = b.y - a.y, dh = new Vector2(b.x - a.x, b.z - a.z).magnitude;
                    if (dy < 6f || dh / dy > 0.25f || b.y < cerca.y) continue;
                    float dd = (a.x - cerca.x) * (a.x - cerca.x) + (a.z - cerca.z) * (a.z - cerca.z) + dh * 0.01f;
                    if (dd < d) { d = dd; pie = a; alto = b; }
                }
            }
            return d < float.MaxValue;
        }

        static Vector3 EnPata(Vector3 pie, Vector3 alto, float y) => Vector3.Lerp(pie, alto, Mathf.InverseLerp(pie.y, alto.y, y));

        /// <summary>Tubo fino de cinco caras a lo largo de una línea de puntos.</summary>
        static void Tubo(List<Vector3> v, List<int> tri, IList<Vector3> pts, float radio)
        {
            const int L = 5;
            int n = pts.Count, b0 = v.Count;
            for (int i = 0; i < n; i++)
            {
                Vector3 t = (pts[Mathf.Min(i + 1, n - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 refv = Mathf.Abs(t.y) > 0.9f ? Vector3.right : Vector3.up;
                Vector3 a = Vector3.Cross(refv, t).normalized, b = Vector3.Cross(t, a);
                for (int s = 0; s < L; s++)
                {
                    float ang = s * Mathf.PI * 2f / L;
                    Vector3 radial = a * Mathf.Cos(ang) + b * Mathf.Sin(ang);
                    v.Add(pts[i] + radial * radio);
                    cableNormales.Add(radial);
                }
            }
            for (int i = 0; i < n - 1; i++)
            for (int s = 0; s < L; s++)
            {
                int A = b0 + i * L + s, B = b0 + i * L + (s + 1) % L, C = A + L, D = B + L;
                tri.Add(A); tri.Add(B); tri.Add(C);
                tri.Add(B); tri.Add(D); tri.Add(C);
            }
        }

        // ---------------------------------------------------------------- Utilidades sin UnityEngine.Random

        static float Entre(System.Random rnd, float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }

        /// <summary>Como Plantar, pero sin tocar UnityEngine.Random: la inclinación se le da hecha.</summary>
        static GameObject Poner(GameObject prefab, Transform parent, Vector2 xz, float yaw, float escala, float hundir, float cabeceoX, float cabeceoZ)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = prefab.name;
            go.transform.SetPositionAndRotation(Suelo(xz, hundir), Quaternion.Euler(cabeceoX, yaw, cabeceoZ) * go.transform.rotation);
            go.transform.localScale = go.transform.localScale * escala;
            return go;
        }
    }
}
