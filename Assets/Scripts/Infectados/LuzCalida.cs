using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Infectados
{
    /// <summary>
    /// Una luz cálida o un calor que frena a los infectados (canon: «la luz cálida y el calor la frenan»): la bombilla de
    /// filamento, la estufa, una vela, el quinqué, el brasero, las velas de la iglesia. Se puede poner a mano en cualquier
    /// objeto; si lleva una Light, solo cuenta mientras esté encendida.
    ///
    /// Además, sin poner nada, cuentan las luces puntuales y focos encendidos de color cálido (rojo ≥ verde ≥ azul y
    /// bastante más rojo que azul), salvo: las que lleve Daniel encima (la linterna no salva: hace pared en la niebla) y las
    /// que se llamen «Sodio», «Farola» o «Fria» (el sodio de Valdara es naranja pero es luz de calle, no calor). Se puede
    /// apagar esta detección con DetectarPorColor = false.
    /// </summary>
    [DisallowMultipleComponent]
    public class LuzCalida : MonoBehaviour
    {
        [Tooltip("Radio (m) en el que frena. 0 = el de infectados.json (radioLuzCalida).")]
        public float radio = 0f;
        [Tooltip("Si el objeto tiene una Light, solo cuenta con ella encendida (la bombilla sin corriente no frena).")]
        public bool soloConLuzEncendida = true;

        static readonly List<LuzCalida> todas = new List<LuzCalida>();
        public static bool DetectarPorColor = true;
        static readonly string[] Excluidas = { "sodio", "farola", "fria", "fría" };

        Light luz;

        void Awake() { luz = GetComponent<Light>(); }
        void OnEnable() { if (!todas.Contains(this)) todas.Add(this); }
        void OnDisable() { todas.Remove(this); }

        public bool Activa
        {
            get
            {
                if (!isActiveAndEnabled) return false;
                if (luz == null || !soloConLuzEncendida) return true;
                return luz.enabled && luz.intensity > 0.05f;
            }
        }

        // ------------------------------------------------------------ Consulta

        static Light[] luces = new Light[0];
        static float refresco = -100f;
        const float CadaSegundos = 2f;

        /// <summary>¿Hay luz cálida o calor que frene en este punto?</summary>
        public static bool En(Vector3 p, float radioPorDefecto)
        {
            for (int i = 0; i < todas.Count; i++)
            {
                var l = todas[i];
                if (l == null || !l.Activa) continue;
                float r = l.radio > 0f ? l.radio : radioPorDefecto;
                if ((l.transform.position - p).sqrMagnitude <= r * r) return true;
            }
            if (!DetectarPorColor) return false;
            Refrescar();
            for (int i = 0; i < luces.Length; i++)
            {
                var l = luces[i];
                if (l == null || !l.enabled || !l.gameObject.activeInHierarchy || l.intensity <= 0.05f) continue;
                float r = Mathf.Min(l.range, radioPorDefecto);
                if ((l.transform.position - p).sqrMagnitude <= r * r) return true;
            }
            return false;
        }

        /// <summary>¿Hay alguna luz encendida (cálida o fría) que alumbre este punto? Para la «oscuridad total».</summary>
        public static bool AlgunaLuzEn(Vector3 p)
        {
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l == null || !l.enabled || !l.gameObject.activeInHierarchy || l.intensity <= 0.05f) continue;
                if (l.type == LightType.Directional) continue;   // la luna no alumbra dentro
                if ((l.transform.position - p).sqrMagnitude <= l.range * l.range) return true;
            }
            return false;
        }

        static void Refrescar()
        {
            if (Time.unscaledTime - refresco < CadaSegundos) return;
            refresco = Time.unscaledTime;
            var l = new List<Light>();
            Transform daniel = Camera.main != null ? Camera.main.transform.root : null;
            foreach (var x in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (x == null || (x.type != LightType.Point && x.type != LightType.Spot)) continue;
                if (daniel != null && x.transform.IsChildOf(daniel)) continue;   // la linterna de Daniel no frena
                if (x.GetComponent<LuzCalida>() != null) continue;                // ya cuenta por su marca
                if (!Calida(x.color)) continue;
                string n = (x.name ?? "").ToLowerInvariant();
                bool fuera = false;
                foreach (string e in Excluidas) if (n.Contains(e)) { fuera = true; break; }
                if (!fuera) l.Add(x);
            }
            luces = l.ToArray();
        }

        /// <summary>Color de bombilla, vela o brasa: rojo ≥ verde ≥ azul, y el rojo bastante por encima del azul.</summary>
        public static bool Calida(Color c)
        {
            return c.r >= 0.5f && c.r >= c.g && c.g >= c.b && (c.r - c.b) >= 0.22f;
        }

        /// <summary>Fuerza a volver a buscar las luces (tras reconstruir la escena o cambiar de escena).</summary>
        public static void Olvidar() { refresco = -100f; }
    }
}
