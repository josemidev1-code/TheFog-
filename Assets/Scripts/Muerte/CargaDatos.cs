using UnityEngine;

namespace TheFog.Muerte
{
    /// <summary>
    /// Carga de los datos de muertes y finales desde Resources (JsonUtility). Se lee una vez y se guarda en memoria;
    /// Recargar() los vuelve a leer (útil en el editor al retocar los textos).
    /// </summary>
    public static class CargaDatos
    {
        public const string RutaMuertes = "Muertes/muertes";
        public const string RutaFinales = "Finales/finales";

        static CatalogoMuertes muertes;
        static CatalogoFinales finales;

        public static CatalogoMuertes Muertes
        {
            get { if (muertes == null) muertes = Leer<CatalogoMuertes>(RutaMuertes); return muertes; }
        }

        public static CatalogoFinales Finales
        {
            get { if (finales == null) finales = Leer<CatalogoFinales>(RutaFinales); return finales; }
        }

        public static void Recargar() { muertes = null; finales = null; }

        static T Leer<T>(string ruta) where T : class
        {
            var texto = Resources.Load<TextAsset>(ruta);
            if (texto == null) { Debug.LogWarning("[Muerte] Falta Resources/" + ruta + ".json"); return null; }
            try { return JsonUtility.FromJson<T>(texto.text); }
            catch (System.Exception ex) { Debug.LogWarning("[Muerte] No se pudo leer Resources/" + ruta + ".json: " + ex.Message); return null; }
            finally { Resources.UnloadAsset(texto); }
        }
    }
}
