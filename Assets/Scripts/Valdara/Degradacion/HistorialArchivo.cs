using System;
using System.IO;
using UnityEngine;

namespace TheFog.Valdara.Degradacion
{
    /// <summary>
    /// Hilo degradación: guarda las fotos de la partida (una por día) en un archivo propio, al lado del guardado del motor:
    /// persistentDataPath/thefog_&lt;ranura&gt;_valdara.json. No toca el guardado del motor ni su formato.
    /// Si el archivo se pierde no pasa nada grave: los días que falten se rellenan con la foto de hoy.
    /// </summary>
    public static class HistorialArchivo
    {
        public static string Ruta(string ranura)
        {
            return Path.Combine(Application.persistentDataPath, "thefog_" + (string.IsNullOrEmpty(ranura) ? "partida" : ranura) + "_valdara.json");
        }

        public static HistorialPueblo Leer(string ranura)
        {
            try
            {
                string ruta = Ruta(ranura);
                if (!File.Exists(ruta)) return new HistorialPueblo();
                var h = JsonUtility.FromJson<HistorialPueblo>(File.ReadAllText(ruta));
                return h != null && h.version == 1 ? h : new HistorialPueblo();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Valdara] No se pudo leer el historial del pueblo: " + ex.Message);
                return new HistorialPueblo();
            }
        }

        public static void Guardar(string ranura, HistorialPueblo h)
        {
            try
            {
                string ruta = Ruta(ranura), tmp = ruta + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(h, true));
                if (File.Exists(ruta)) File.Delete(ruta);
                File.Move(tmp, ruta);
            }
            catch (Exception ex) { Debug.LogWarning("[Valdara] No se pudo guardar el historial del pueblo: " + ex.Message); }
        }
    }
}
