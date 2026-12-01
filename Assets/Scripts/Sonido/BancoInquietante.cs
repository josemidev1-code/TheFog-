using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Sonido
{
    /// <summary>
    /// Grupos de clips de Resources/Audio/Inquietante/ (y de las carpetas viejas cuando hace falta). Un grupo es una carpeta
    /// más un prefijo: «Pasos» + «madera_pesada» junta madera_pesada_1…6. Elige al azar sin repetir el último.
    /// Si falta todo un grupo avisa una sola vez y devuelve null (el juego sigue en silencio, nunca lanza excepción).
    /// </summary>
    public class BancoInquietante
    {
        class Grupo
        {
            public readonly List<AudioClip> clips = new List<AudioClip>();
            public int ultimo = -1;
        }

        readonly Dictionary<string, Grupo> grupos = new Dictionary<string, Grupo>();
        readonly Dictionary<string, AudioClip[]> carpetas = new Dictionary<string, AudioClip[]>();
        readonly Dictionary<string, AudioClip> sueltos = new Dictionary<string, AudioClip>();
        readonly HashSet<string> avisados = new HashSet<string>();

        /// <summary>Un clip del grupo (carpeta relativa a Resources, p. ej. "Audio/Inquietante/Pasos", y prefijo sin número).</summary>
        public AudioClip Uno(string carpeta, string prefijo)
        {
            var g = GrupoDe(carpeta, prefijo);
            if (g == null || g.clips.Count == 0) return null;
            int i = Random.Range(0, g.clips.Count);
            if (g.clips.Count > 1 && i == g.ultimo) i = (i + 1 + Random.Range(0, g.clips.Count - 1)) % g.clips.Count;
            g.ultimo = i;
            return g.clips[i];
        }

        public bool Hay(string carpeta, string prefijo)
        {
            var g = GrupoDe(carpeta, prefijo);
            return g != null && g.clips.Count > 0;
        }

        /// <summary>Un clip suelto por ruta (sin extensión). Null si falta (avisa una vez).</summary>
        public AudioClip Clip(string ruta)
        {
            AudioClip c;
            if (sueltos.TryGetValue(ruta, out c)) return c;
            try { c = Resources.Load<AudioClip>(ruta); } catch (System.Exception) { c = null; }
            if (c == null && avisados.Add(ruta)) Debug.LogWarning("[Sonido] Falta Resources/" + ruta + ": no sonará.");
            sueltos[ruta] = c;
            return c;
        }

        Grupo GrupoDe(string carpeta, string prefijo)
        {
            string clave = carpeta + "|" + prefijo;
            Grupo g;
            if (grupos.TryGetValue(clave, out g)) return g;
            g = new Grupo();
            AudioClip[] todos;
            if (!carpetas.TryGetValue(carpeta, out todos))
            {
                try { todos = Resources.LoadAll<AudioClip>(carpeta); } catch (System.Exception) { todos = null; }
                carpetas[carpeta] = todos;
            }
            string p = prefijo.ToLowerInvariant();
            if (todos != null)
                for (int i = 0; i < todos.Length; i++)
                {
                    var c = todos[i];
                    if (c == null || string.IsNullOrEmpty(c.name)) continue;
                    string n = c.name.ToLowerInvariant();
                    int raya = n.LastIndexOf('_');
                    string pre = raya > 0 ? n.Substring(0, raya) : n;
                    if (pre == p || n == p) g.clips.Add(c);
                }
            if (g.clips.Count == 0 && avisados.Add(clave))
                Debug.LogWarning("[Sonido] No hay clips «" + prefijo + "_N» en Resources/" + carpeta + ": esa capa no sonará.");
            grupos[clave] = g;
            return g;
        }
    }
}
