using UnityEditor;
using UnityEngine;

namespace TheFog.EditorTools.Entorno
{
    /// <summary>
    /// Ajustes de importación del sonido del bosque (Assets/Resources/Audio/). Solo afina memoria y costuras:
    /// la música larga va en streaming (la de juego, comprimida en memoria), los bucles en PCM (para que la costura sea exacta) y el resto en ADPCM.
    /// Si faltara, el juego suena igual con los ajustes por defecto de Unity.
    /// La interfaz no necesita nada parecido: sus imágenes van como .bytes y se decodifican en ejecución.
    /// </summary>
    class RecursosFogPostprocessor : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Resources/Audio/")) return;
            var ai = (AudioImporter)assetImporter;
            ai.forceToMono = false;
            var s = ai.defaultSampleSettings;
            if (assetPath.Contains("/Musica/"))
            {
                // Hilo música 2: lo que suena en bucle y a la vez (pistas de juego, capas de tensión, lechos de zona) va
                // comprimido en memoria, para no abrir seis lecturas de disco a la vez y para que los fundidos entren al
                // compás; los acentos, cortos, ya descomprimidos (sin espera al dispararlos); lo largo que suena una vez
                // (finales, cierre), en streaming.
                string nombre = System.IO.Path.GetFileNameWithoutExtension(assetPath);
                bool enBucle = nombre.StartsWith("juego_") || nombre.StartsWith("capa_") || nombre.StartsWith("zona_");
                s.loadType = nombre.StartsWith("acento_") ? AudioClipLoadType.DecompressOnLoad
                           : enBucle ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
            }
            else if (System.IO.Path.GetFileNameWithoutExtension(assetPath).Contains("_bucle"))
            {
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.PCM;
            }
            else
            {
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.ADPCM;
            }
            ai.defaultSampleSettings = s;
        }
    }
}
