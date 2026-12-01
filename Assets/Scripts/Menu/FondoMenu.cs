using UnityEngine;

namespace TheFog.Menu
{
    /// <summary>
    /// Hilo menú: lo que se mueve detrás del menú principal. La cámara respira muy despacio (no hay nadie sujetándola con
    /// pulso firme), la luz cálida de la cabina de la torre tiembla como una bombilla con poca corriente y la niebla se
    /// espesa y aclara. Lo pone el constructor de la escena del menú (Assets/Editor/Build/ConstructorMenu.cs).
    /// </summary>
    public class FondoMenu : MonoBehaviour
    {
        public Light luzCalida;
        public float amplitudGiro = 0.6f, amplitudPaso = 0.12f;
        public float nieblaBase = 0.035f;

        Vector3 posicion0;
        Quaternion giro0;
        float intensidad0;

        void Start()
        {
            posicion0 = transform.position;
            giro0 = transform.rotation;
            if (luzCalida != null) intensidad0 = luzCalida.intensity;
            if (nieblaBase <= 0f) nieblaBase = RenderSettings.fogDensity;
        }

        void Update()
        {
            float t = Time.unscaledTime;
            transform.position = posicion0 + new Vector3(Mathf.Sin(t * 0.07f), Mathf.Sin(t * 0.11f) * 0.4f, Mathf.Sin(t * 0.05f + 1f) * 0.6f) * amplitudPaso;
            transform.rotation = giro0 * Quaternion.Euler(Mathf.Sin(t * 0.09f) * amplitudGiro * 0.5f, Mathf.Sin(t * 0.06f + 2f) * amplitudGiro, 0f);
            if (luzCalida != null)
            {
                float n = Mathf.PerlinNoise(t * 1.3f, 0.3f) * 0.7f + Mathf.PerlinNoise(t * 9f, 4.1f) * 0.3f;
                // De vez en cuando la bombilla casi se va, sin llegar a apagarse.
                float bajon = Mathf.PerlinNoise(t * 0.4f, 8.8f) > 0.78f ? 0.35f : 1f;
                luzCalida.intensity = intensidad0 * Mathf.Lerp(0.7f, 1.05f, n) * bajon;
            }
            RenderSettings.fogDensity = nieblaBase * Mathf.Lerp(0.85f, 1.2f, Mathf.PerlinNoise(t * 0.05f, 2.2f));
        }
    }
}
