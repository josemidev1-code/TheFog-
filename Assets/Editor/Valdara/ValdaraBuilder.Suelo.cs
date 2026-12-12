using TheFog.EditorTools.Entorno;
using UnityEditor;
using UnityEngine;

namespace TheFog.EditorTools.Valdara
{
    /// <summary>
    /// Suelo propio de Valdara. La escena copiaba el TERRENO de TorreDaniel tal cual, con su capa base de tierra seca
    /// anaranjada (dry_ground_rocks): un desierto alrededor de un pueblo de la montaña de León en noviembre. Aquí se
    /// hace una copia del relieve (mismas alturas: no se mueve nada de lo colocado) en un TerrainData aparte,
    /// «SueloValdara.asset», y se pinta de nuevo con texturas que ya están en el proyecto (las del bosque):
    ///   0 suelo de monte (hojarasca oscura)   1 camino de tierra y piedra   2 hierba   3 empedrado   4 tierra pisada con paja
    /// - Monte: hojarasca con manchas de hierba.  - Orla del pueblo (hasta ~25 m): prado, con calvas de tierra.
    /// - Dentro del pueblo, fuera de las calles: tierra pisada (patios, corrales) con hierba en manchas.
    /// - Calles y plaza: el mismo empedrado de antes.  - Caminos: tierra y piedra, como antes.
    /// SueloDaniel.asset (el de la torre) no se toca.
    /// </summary>
    public static partial class ValdaraBuilder
    {
        const string DirSuelo = "Assets/Art/Retro/Suelo/Terreno";
        const string RutaSueloValdara = DirSuelo + "/SueloValdara.asset";
        const int AlfaValdara = 1024;

        static void SueloDeValdara()
        {
            if (terrain == null || terrain.terrainData == null) return;
            var origen = terrain.terrainData;
            if (AssetDatabase.GetAssetPath(origen) == RutaSueloValdara) return;   // ya es el suyo

            var capas = new[]
            {
                CapaSuelo("Valdara_Monte", "Assets/Art/Retro/Suelo/forrest_ground_03/forrest_ground_03", 3.0f),
                CapaSuelo("Valdara_Camino", "Assets/Art/Retro/Suelo/dry_ground_rocks/dry_ground_rocks", 2.5f),
                CapaSuelo("Valdara_Hierba", "Assets/Art/Retro/Suelo/grass_path_3/grass_path_3", 3.5f),
                CapaSuelo("Valdara_Empedrado", "Assets/Art/Retro/Materiales/PavingStones046/PavingStones046_1K-JPG", 2.5f),
                CapaSuelo("Valdara_TierraPaja", "Assets/Art/Retro/Suelo/Ground072/Ground072_1K-JPG", 4.0f),
            };
            if (capas[0].diffuseTexture == null || capas[2].diffuseTexture == null)
            {
                faltan.Add("texturas de suelo de monte y hierba (forrest_ground_03, grass_path_3): el terreno se queda con el de TorreDaniel");
                return;
            }

            var td = AssetDatabase.LoadAssetAtPath<TerrainData>(RutaSueloValdara);
            if (td == null) { td = new TerrainData(); AssetDatabase.CreateAsset(td, RutaSueloValdara); }
            int res = origen.heightmapResolution;
            td.heightmapResolution = res;
            td.alphamapResolution = AlfaValdara;
            td.baseMapResolution = 1024;
            td.size = origen.size;
            td.SetHeights(0, 0, origen.GetHeights(0, 0, res, res));
            td.terrainLayers = capas;

            var pos = terrain.transform.position; var size = td.size;
            var a = new float[AlfaValdara, AlfaValdara, 5];
            float media = EntornoLayout.CalleMedia;
            for (int zi = 0; zi < AlfaValdara; zi++)
            for (int xi = 0; xi < AlfaValdara; xi++)
            {
                float x = pos.x + size.x * (xi + 0.5f) / AlfaValdara, z = pos.z + size.z * (zi + 0.5f) / AlfaValdara;
                var p = new Vector2(x, z);
                float tiembla = (Mathf.PerlinNoise(x * 0.6f, z * 0.6f) - 0.5f) * 0.7f;
                // Empedrado: calles y plaza (igual que SueloBuilder).
                float calle = 1f - SuaveS(media - 0.2f, media + 0.5f,
                    Mathf.Min(EntornoLayout.CalleDistance(p), EntornoLayout.PlazaDistance(p) + media - 0.4f) + tiembla * 0.6f);
                // Caminos de tierra y piedra (el de la entrada lleva la carretera encima).
                float camino = (1f - SuaveS(0.55f, 1.25f, EntornoLayout.SenderoDistance(p) + tiembla)) * (1f - calle);
                float dPueblo = EntornoLayout.PuebloDistance(p);
                float ruidoG = Mathf.PerlinNoise(x * 0.05f + 31f, z * 0.05f + 17f) * 0.8f + Mathf.PerlinNoise(x * 0.25f, z * 0.25f + 5f) * 0.2f;
                float ruidoF = Mathf.PerlinNoise(x * 0.33f + 9f, z * 0.33f + 71f);
                float hierba, tierra;
                if (dPueblo <= 0f)
                {
                    // Patios, corrales y solares: tierra pisada, con hierba en manchas.
                    hierba = SuaveS(0.45f, 0.65f, ruidoG) * 0.85f;
                    tierra = 1f - hierba;
                }
                else
                {
                    // Prado alrededor del pueblo que se va perdiendo en el monte; calvas de tierra cerca de las casas.
                    float prado = 1f - SuaveS(12f, 30f, dPueblo + (ruidoG - 0.5f) * 14f);
                    float claros = SuaveS(0.58f, 0.74f, ruidoG) * 0.7f;          // claros de hierba dentro del monte
                    hierba = Mathf.Max(prado * 0.9f, claros);
                    tierra = prado * SuaveS(0.62f, 0.8f, ruidoF) * 0.6f;
                    hierba *= 1f - tierra;
                }
                float resto = 1f - calle - camino;
                hierba *= resto; tierra *= resto;
                a[zi, xi, 0] = Mathf.Max(0f, resto - hierba - tierra);
                a[zi, xi, 1] = camino;
                a[zi, xi, 2] = hierba;
                a[zi, xi, 3] = calle;
                a[zi, xi, 4] = tierra;
            }
            td.SetAlphamaps(0, 0, a);
            EditorUtility.SetDirty(td);
            AssetDatabase.SaveAssets();

            terrain.terrainData = td;
            var col = terrain.GetComponent<TerrainCollider>();
            if (col != null) col.terrainData = td;
            terrain.Flush();
            Physics.SyncTransforms();
            puestos.Add("suelo propio de Valdara (monte, prado, tierra de patio y empedrado), sin tocar el de la torre");
        }

        static float SuaveS(float a, float b, float v) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, v));

        static TerrainLayer CapaSuelo(string nombre, string texBase, float baldosa)
        {
            var ruta = DirSuelo + "/" + nombre + ".terrainlayer";
            var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(ruta);
            if (l == null) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, ruta); }
            l.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texBase + "_Color.jpg");
            l.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texBase + "_NormalGL.jpg");
            l.normalScale = 1f;
            l.tileSize = new Vector2(baldosa, baldosa);
            l.smoothness = 0.05f; l.metallic = 0f;
            EditorUtility.SetDirty(l);
            return l;
        }
    }
}
