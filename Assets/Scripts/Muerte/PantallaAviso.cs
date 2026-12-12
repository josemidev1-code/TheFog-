using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheFog.Muerte
{
    /// <summary>
    /// Pantalla de texto sobrio sobre negro: el aviso de contenido del principio del juego y la tarjeta de ayuda que va
    /// después del final P4. Los textos están en Resources/Finales/finales.json (lista «avisos»).
    /// Sin efectos, sin sonido, sin pixelado: letra legible, centrada. Se cierra con BARRA ESPACIADORA, INTRO o el botón
    /// A del mando, nunca antes de segundosMinimos. Congela el tiempo mientras está.
    /// Paso de integración: el motor llama a PantallaAviso.Mostrar("aviso_contenido", ...) antes del primer fundido de la
    /// partida, y a PantallaAviso.Mostrar(resultado.avisoDespues, ...) tras las tarjetas de un final que lo tenga.
    /// </summary>
    [DisallowMultipleComponent]
    public class PantallaAviso : MonoBehaviour
    {
        public static bool Activa => instancia != null;
        static PantallaAviso instancia;

        Aviso aviso;
        Action alTerminar;
        float reloj, escalaAnterior;
        bool cerrando;
        GUIStyle sTitulo, sTexto, sPie;
        int altoHecho;

        public static void Mostrar(string idAviso, Action alTerminar)
        {
            var cat = CargaDatos.Finales;
            var a = cat != null ? cat.BuscarAviso(idAviso) : null;
            if (a == null || instancia != null)
            {
                if (a == null) Debug.LogWarning("[Muerte] No hay ningún aviso «" + idAviso + "» en finales.json.");
                if (alTerminar != null) alTerminar();
                return;
            }
            var go = new GameObject("PantallaAviso");
            instancia = go.AddComponent<PantallaAviso>();
            instancia.aviso = a;
            instancia.alTerminar = alTerminar;
            instancia.escalaAnterior = Time.timeScale;
            Time.timeScale = 0f;
        }

        void Update()
        {
            reloj += Time.unscaledDeltaTime;
            if (cerrando || reloj < Mathf.Max(1f, aviso.segundosMinimos)) return;
            var k = Keyboard.current; var g = Gamepad.current;
            // También Esc, E, clic y B del mando: desde la pausa nadie adivinaba que solo valía la barra (partida del 7/12/2026).
            var m = Mouse.current;
            bool pulsa = (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame
                                        || k.escapeKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame))
                      || (g != null && (g.buttonSouth.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame))
                      || (m != null && m.leftButton.wasPressedThisFrame);
            if (!pulsa) return;
            cerrando = true;
            Time.timeScale = escalaAnterior > 0f ? escalaAnterior : 1f;
            var fin = alTerminar;
            Destroy(gameObject);
            if (fin != null) fin();
        }

        void OnDestroy()
        {
            if (!cerrando) Time.timeScale = escalaAnterior > 0f ? escalaAnterior : 1f;
            if (instancia == this) instancia = null;
        }

        void OnGUI()
        {
            GUI.depth = -10001;
            float W = Screen.width, H = Screen.height;
            if (sTexto == null || altoHecho != Screen.height)
            {
                altoHecho = Screen.height;
                var cuerpo = Resources.Load<Font>("Fuentes/BarlowCondensed-Medium");
                var titulo = Resources.Load<Font>("Fuentes/BarlowCondensed-SemiBold");
                sTexto = new GUIStyle(GUI.skin.label) { font = cuerpo, fontSize = Mathf.Max(18, Mathf.RoundToInt(H / 30f)), wordWrap = true, alignment = TextAnchor.UpperCenter, richText = false };
                sTexto.normal.textColor = new Color(0.86f, 0.85f, 0.81f);
                sTitulo = new GUIStyle(sTexto) { font = titulo, fontSize = Mathf.Max(22, Mathf.RoundToInt(H / 20f)) };
                sPie = new GUIStyle(sTexto) { fontSize = Mathf.Max(14, Mathf.RoundToInt(H / 48f)) };
                sPie.normal.textColor = new Color(0.6f, 0.6f, 0.57f);
            }
            var previo = GUI.color;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(reloj / 0.8f));
            float ancho = Mathf.Min(W * 0.7f, H * 1.1f), x = (W - ancho) * 0.5f;
            float hT = string.IsNullOrEmpty(aviso.titulo) ? 0f : sTitulo.CalcHeight(new GUIContent(aviso.titulo), ancho);
            float hX = sTexto.CalcHeight(new GUIContent(aviso.texto ?? ""), ancho);
            float y = (H - hT - hX - H * 0.06f) * 0.5f;
            if (hT > 0f) { GUI.Label(new Rect(x, y, ancho, hT), aviso.titulo, sTitulo); y += hT + H * 0.04f; }
            GUI.Label(new Rect(x, y, ancho, hX), aviso.texto ?? "", sTexto);
            if (!string.IsNullOrEmpty(aviso.pie) && reloj >= Mathf.Max(1f, aviso.segundosMinimos))
                GUI.Label(new Rect(0, H * 0.88f, W, H * 0.06f), aviso.pie, sPie);
            GUI.color = previo;
        }
    }
}
