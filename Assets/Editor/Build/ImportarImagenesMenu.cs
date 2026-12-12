using UnityEditor;
using UnityEngine;

namespace TheFog.EditorTools.Build
{
    /// <summary>
    /// Hilo menú 2: cómo se importan las imágenes del menú y de los logos (Assets/Resources/Menu/ y Assets/Resources/Logos/).
    /// Sin comprimir y sin mipmaps (la imagen del escritorio es pixel art: comprimida se emborrona y mancha), sin reescalar
    /// a potencia de dos, y legibles: el menú lee los píxeles para el mapa de luz del flexo y para revelar el logo de
    /// Tronkstudios desde la niebla. Los colores no se tocan.
    /// </summary>
    public class ImportarImagenesMenu : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            string ruta = assetPath.Replace('\\', '/');
            bool menu = ruta.StartsWith("Assets/Resources/Menu/"), logos = ruta.StartsWith("Assets/Resources/Logos/");
            if (!menu && !logos) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.mipmapEnabled = false;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.isReadable = true;
            ti.alphaIsTransparency = logos;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.maxTextureSize = 2048;
        }
    }
}
