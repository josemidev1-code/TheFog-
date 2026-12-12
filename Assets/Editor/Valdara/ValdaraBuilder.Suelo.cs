using TheFog.EditorTools.Entorno;
using UnityEditor;
using UnityEngine;

namespace TheFog.EditorTools.Valdara
{
    /// <summary>
    /// Suelo propio de Valdara. La escena copiaba el TERRENO de TorreDaniel tal cual, con su capa base de tierra seca
    /// anaranjada (dry_ground_rocks): un desierto alrededor de un pueblo de la montaña de León en noviembre. Aquí se
    /// hace una copia del relieve (mismas alturas: no se mueve nada de lo colocado) en un TerrainData aparte,
    /// «SueloValdara.asset», y se pinta de nuevo con las texturas del proyecto oscurecidas y enverdecidas
    /// (tools/valdara_suelos.py; las originales son todas de tierra clara y desde arriba seguía pareciendo arena):
    ///   0 suelo de monte (hojarasca oscura)   1 camino de tierra y piedra   2 hierba   3 empedrado   4 tierra pisada con paja
    /// - Monte: hojarasca oscura con claros de hierba, en todo el terreno (también más allá de los árboles).
    /// - Prado alrededor del pueblo, que se pierde en el monte entre 25 y 60 m, con el borde irregular.
    /// - Tierra pisada pegada a las calles y la plaza (casas, patios, corrales), también con borde irregular.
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

            // Color: texturas del proyecto graduadas con tools/valdara_suelos.py (las originales son todas tierra clara y
            // seca). Normales: las originales.
            const string V = "Assets/Art/Retro/Suelo/Valdara/", S = "Assets/Art/Retro/Suelo/";
            var capas = new[]
            {
                CapaSuelo("Valdara_Monte", V + "valdara_monte_Color.jpg", S + "forrest_ground_03/forrest_ground_03_NormalGL.jpg", 3.0f),
                CapaSuelo("Valdara_Camino", V + "valdara_camino_Color.jpg", S + "dry_ground_rocks/dry_ground_rocks_NormalGL.jpg", 2.5f),
                CapaSuelo("Valdara_Hierba", V + "valdara_prado_Color.jpg", S + "grass_path_3/grass_path_3_NormalGL.jpg", 3.5f),
                CapaSuelo("Valdara_Empedrado", "Assets/Art/Retro/Materiales/PavingStones046/PavingStones046_1K-JPG_Color.jpg", "Assets/Art/Retro/Materiales/PavingStones046/PavingStones046_1K-JPG_NormalGL.jpg", 2.5f),
                CapaSuelo("Valdara_TierraPaja", V + "valdara_barro_Color.jpg", S + "Ground072/Ground072_1K-JPG_NormalGL.jpg", 4.0f),
            };
            if (capas[0].diffuseTexture == null || capas[2].diffuseTexture == null)
            {
                faltan.Add("texturas de suelo de Valdara (Assets/Art/Retro/Suelo/Valdara/, salen de tools/valdara_suelos.py): el terreno se queda con el de TorreDaniel");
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
                // Sin escalones: todo sale de distancias con ruido, así que no hay bordes rectos (antes el rectángulo del
                // pueblo se veía desde arriba como un cuadrado).
                // Tierra pisada: pegada a las calles y a la plaza (casas, patios, corrales), hasta unos 14–22 m del eje.
                float dCasas = Mathf.Min(EntornoLayout.CalleDistance(p), EntornoLayout.PlazaDistance(p) + media);
                float tierra = (1f - SuaveS(13f, 24f, dCasas + (ruidoG - 0.5f) * 16f)) * Mathf.Lerp(0.55f, 1f, ruidoF);
                // Prado: alrededor del pueblo, perdiéndose en el monte entre 25 y 60 m; dentro del monte, claros de hierba.
                float prado = 1f - SuaveS(22f, 60f, dPueblo + (ruidoG - 0.5f) * 30f);
                float claros = SuaveS(0.60f, 0.76f, ruidoG) * 0.65f;
                float hierba = Mathf.Max(prado * Mathf.Lerp(0.7f, 1f, ruidoF), claros) * (1f - tierra);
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

        static TerrainLayer CapaSuelo(string nombre, string color, string normales, float baldosa)
        {
            var ruta = DirSuelo + "/" + nombre + ".terrainlayer";
            var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(ruta);
            if (l == null) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, ruta); }
            l.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(color);
            l.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(normales);
            l.normalScale = 1f;
            l.tileSize = new Vector2(baldosa, baldosa);
            l.smoothness = 0.05f; l.metallic = 0f;
            EditorUtility.SetDirty(l);
            return l;
        }
    }
}
