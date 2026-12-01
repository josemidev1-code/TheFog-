using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Infectados
{
    /// <summary>
    /// Lee Resources/Infectados/infectados.json (una vez) y guarda los sonidos ya cargados. Si falta el archivo, valen las
    /// reglas por defecto y no suena nada (nunca se sustituye un sonido que falta por otro).
    /// </summary>
    public static class CargaInfectados
    {
        public const string Ruta = "Infectados/infectados";

        static DatosInfectados datos;
        static readonly Dictionary<string, AudioClip[]> clips = new Dictionary<string, AudioClip[]>();

        public static DatosInfectados Datos
        {
            get
            {
                if (datos != null) return datos;
                var t = Resources.Load<TextAsset>(Ruta);
                if (t != null)
                {
                    try { datos = JsonUtility.FromJson<DatosInfectados>(t.text); }
                    catch (System.Exception ex) { Debug.LogWarning("[Infectados] No se pudo leer Resources/" + Ruta + ".json: " + ex.Message); }
                }
                else Debug.LogWarning("[Infectados] Falta Resources/" + Ruta + ".json: se usan las reglas por defecto y no hay sonidos.");
                if (datos == null) datos = new DatosInfectados();
                if (datos.reglas == null) datos.reglas = new ReglasInfectados();
                if (datos.sonidos == null) datos.sonidos = new SonidosCazador();
                return datos;
            }
        }

        public static ReglasInfectados Reglas { get { return Datos.reglas; } }
        public static SonidosCazador Sonidos { get { return Datos.sonidos; } }

        /// <summary>Los clips de una lista de rutas de Resources (los que existan). Vacío si no hay ninguno.</summary>
        public static AudioClip[] Clips(List<string> rutas)
        {
            if (rutas == null || rutas.Count == 0) return new AudioClip[0];
            string clave = string.Join("|", rutas.ToArray());
            AudioClip[] r;
            if (clips.TryGetValue(clave, out r)) return r;
            var l = new List<AudioClip>();
            foreach (string ruta in rutas)
            {
                if (string.IsNullOrEmpty(ruta)) continue;
                var c = Resources.Load<AudioClip>(ruta);
                if (c != null) l.Add(c);
                else Debug.LogWarning("[Infectados] Falta el sonido Resources/" + ruta);
            }
            r = l.ToArray();
            clips[clave] = r;
            return r;
        }

        /// <summary>Vuelve a leer el JSON (en el editor, tras retocarlo).</summary>
        public static void Recargar() { datos = null; clips.Clear(); }
    }
}
