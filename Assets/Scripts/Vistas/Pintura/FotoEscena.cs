using System;
using System.Collections;
using UnityEngine;

namespace TheFog.Vistas
{
    /// <summary>
    /// Hilo vistas 2: una foto de la escena tal como está ahora (hora, niebla, luces, lo que haya en el claro), hecha con
    /// una cámara de paso que copia la del jugador, a la altura interna del juego (la de PixelArtCamera, 180 px) y pasada
    /// por la misma paleta con tramado (shader TheFog/PixelPaleta). Así la foto tiene el mismo píxel que el mundo.
    ///
    /// Es una corrutina: la cámara renderiza un fotograma (vale para URP y para cualquier pipeline, como la toma fija de
    /// PantallaMuerte) y se lee a la CPU como Lienzo, para pintar encima las capas del guion. Mientras se hace, la vista
    /// está en negro (el fundido de entrada). Si algo falla, devuelve null y quien llama usa su respaldo.
    /// </summary>
    public static class FotoEscena
    {
        static Material matPaleta;
        static Texture2D lut;
        static bool sinShader;

        /// <summary>Altura interna del juego (la de PixelArtCamera si la hay).</summary>
        public static int AlturaJuego
        {
            get
            {
                var p = UnityEngine.Object.FindAnyObjectByType<TheFog.Pixel.PixelArtCamera>();
                return p != null ? p.altura : 180;
            }
        }

        /// <summary>
        /// Hace la foto y llama a listo(lienzo, cámara) con la cámara aún viva (para proyectar puntos del mundo sobre la
        /// foto); después la destruye. antes/despues: lo que haya que poner y quitar de la escena solo para la foto.
        /// </summary>
        public static IEnumerator Tomar(Vector3 pos, Quaternion rot, float campo, int alto, float aspecto,
                                        Action<Lienzo, Camera> listo, Action antes = null, Action despues = null, bool paleta = true)
        {
            int h = Mathf.Clamp(alto > 0 ? alto : AlturaJuego, 60, 540);
            int w = Mathf.Max(16, Mathf.RoundToInt(h * Mathf.Max(0.5f, aspecto)));
            RenderTexture cruda = null, final = null;
            Texture2D leida = null;
            GameObject go = null;
            Camera cam = null;
            bool hecho = false;
            try
            {
                cruda = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
                cruda.filterMode = FilterMode.Point;
                cruda.hideFlags = HideFlags.HideAndDontSave;
                cruda.Create();
                go = new GameObject("VISTAS · CÁMARA DE FOTO");
                go.hideFlags = HideFlags.DontSave;
                cam = go.AddComponent<Camera>();
                var principal = Camera.main;
                if (principal != null) cam.CopyFrom(principal);
                else { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = RenderSettings.fogColor; }
                cam.transform.SetPositionAndRotation(pos, rot);
                cam.fieldOfView = campo;
                cam.nearClipPlane = 0.05f;
                cam.targetTexture = cruda;
                cam.depth = -90f;
                cam.enabled = true;
                if (antes != null) antes();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Vistas] No se pudo preparar la foto: " + ex.Message);
                Limpiar(cruda, null, null, go);
                Avisar(listo, null, null);
                yield break;
            }

            // Un fotograma de render, y se congela.
            yield return new WaitForEndOfFrame();

            Lienzo l = null;
            try
            {
                cam.enabled = false;
                cam.targetTexture = null;
                if (despues != null) { try { despues(); } catch (Exception ex) { Debug.LogWarning("[Vistas] Al recoger la foto: " + ex.Message); } }
                final = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32);
                final.hideFlags = HideFlags.HideAndDontSave;
                final.Create();
                var m = paleta ? Paleta() : null;
                if (m != null) Graphics.Blit(cruda, final, m); else Graphics.Blit(cruda, final);
                var antesRt = RenderTexture.active;
                RenderTexture.active = final;
                leida = new Texture2D(w, h, TextureFormat.RGBA32, false);
                leida.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                leida.Apply(false, false);
                RenderTexture.active = antesRt;
                l = Lienzo.DePixeles(leida.GetPixels(), w, h);
                for (int i = 0; i < l.px.Length; i++) { var c = l.px[i]; c.a = 1f; l.px[i] = c; }
                hecho = true;
            }
            catch (Exception ex) { Debug.LogWarning("[Vistas] La foto ha fallado: " + ex.Message); l = null; }

            Avisar(listo, hecho ? l : null, cam);
            Limpiar(cruda, final, leida, go);
        }

        static void Avisar(Action<Lienzo, Camera> listo, Lienzo l, Camera cam)
        {
            if (listo == null) return;
            try { listo(l, cam); } catch (Exception ex) { Debug.LogWarning("[Vistas] Al componer la foto: " + ex); }
        }

        static void Limpiar(RenderTexture a, RenderTexture b, Texture2D t, GameObject go)
        {
            if (a != null) Lienzo.Soltar(a);
            if (b != null) Lienzo.Soltar(b);
            if (t != null) Lienzo.Soltar(t);
            if (go != null) UnityEngine.Object.Destroy(go);
        }

        /// <summary>Punto del mundo en la foto: x e y de 0 a 1 (0,0 arriba a la izquierda) y z = distancia (negativa, detrás).</summary>
        public static Vector3 EnFoto(Camera cam, Vector3 mundo)
        {
            if (cam == null) return new Vector3(-1f, -1f, -1f);
            Vector3 v = cam.WorldToViewportPoint(mundo);
            return new Vector3(v.x, 1f - v.y, v.z);
        }

        /// <summary>El suelo bajo un punto (para colocar cosas pintadas sobre la foto). Si no hay nada, el punto tal cual.</summary>
        public static Vector3 Suelo(Vector3 p)
        {
            RaycastHit hit;
            if (Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out hit, 80f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return hit.point;
            return p;
        }

        /// <summary>El mismo material de paleta que PixelArtCamera, con la tabla de su paleta (si se puede leer).</summary>
        static Material Paleta()
        {
            if (matPaleta != null || sinShader) return matPaleta;
            var pixel = UnityEngine.Object.FindAnyObjectByType<TheFog.Pixel.PixelArtCamera>();
            Shader sh = pixel != null && pixel.shader != null ? pixel.shader : Shader.Find("TheFog/PixelPaleta");
            if (sh == null) { sinShader = true; return null; }
            matPaleta = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            lut = Tabla(pixel != null ? pixel.paleta : null);
            matPaleta.SetTexture("_Lut", lut);
            matPaleta.SetFloat("_Tramado", pixel != null ? pixel.tramado : 0.3f);
            matPaleta.SetFloat("_Brillo", pixel != null ? pixel.brillo : 1.05f);
            matPaleta.SetFloat("_Contraste", pixel != null ? pixel.contraste : 1.05f);
            matPaleta.SetFloat("_Vineta", 0f);                  // la viñeta la pone cada vista (cristal, tubo)
            matPaleta.SetFloat("_Fidelidad", pixel != null ? pixel.fidelidad : 0f);
            return matPaleta;
        }

        /// <summary>Tabla 32 × 32 × 32 aplanada (como PixelArtCamera): para cada color, el más cercano de la paleta.</summary>
        static Texture2D Tabla(Texture2D paleta)
        {
            Color32[] pal;
            if (paleta != null && paleta.isReadable) pal = paleta.GetPixels32();
            else
            {
                pal = new Color32[16];
                for (int i = 0; i < 16; i++) { byte v = (byte)(i * 17); pal[i] = new Color32(v, v, v, 255); }
            }
            var t = new Texture2D(1024, 32, TextureFormat.RGB24, false, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[1024 * 32];
            for (int b = 0; b < 32; b++)
                for (int g = 0; g < 32; g++)
                    for (int r = 0; r < 32; r++)
                    {
                        float fr = r * 255f / 31f, fg = g * 255f / 31f, fb = b * 255f / 31f;
                        float mejor = float.MaxValue; Color32 bc = pal[0];
                        foreach (var p in pal)
                        {
                            float dr = fr - p.r, dg = fg - p.g, db = fb - p.b;
                            float d = dr * dr * 0.3f + dg * dg * 0.59f + db * db * 0.11f;
                            if (d < mejor) { mejor = d; bc = p; }
                        }
                        px[g * 1024 + b * 32 + r] = bc;
                    }
            t.SetPixels32(px);
            t.Apply(false, false);
            return t;
        }
    }
}
