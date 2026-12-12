using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Vistas
{
    /// <summary>Hilo vistas: lee una vez los JSON de Resources/Vistas y avisa de lo que esté mal escrito. Nunca lanza.</summary>
    public static class CargadorVistas
    {
        public const string Carpeta = "Vistas/";
        static readonly Dictionary<string, object> leidos = new Dictionary<string, object>();

        public static T Cargar<T>(string nombre) where T : class
        {
            object o;
            if (leidos.TryGetValue(nombre, out o)) return o as T;
            T d = null;
            try
            {
                var ta = Resources.Load<TextAsset>(Carpeta + nombre);
                if (ta != null) d = JsonUtility.FromJson<T>(ta.text);
                if (d == null) Debug.LogWarning("[Vistas] Falta o no se puede leer Resources/" + Carpeta + nombre + ".json.");
            }
            catch (Exception ex) { Debug.LogWarning("[Vistas] " + nombre + ".json: " + ex.Message); }
            leidos[nombre] = d;
            return d;
        }

        public static DatosCalendario Calendario
        {
            get
            {
                bool nuevo = !leidos.ContainsKey("calendario");
                var d = Cargar<DatosCalendario>("calendario");
                if (nuevo && d != null) foreach (string e in d.Validar()) Debug.LogWarning("[Vistas] calendario.json: " + e);
                return d;
            }
        }

        public static DatosTele Tele
        {
            get
            {
                bool nuevo = !leidos.ContainsKey("tele");
                var d = Cargar<DatosTele>("tele");
                if (nuevo && d != null) foreach (string e in d.Validar()) Debug.LogWarning("[Vistas] tele.json: " + e);
                return d;
            }
        }

        public static DatosVistaSimple Simple(string nombre)
        {
            bool nuevo = !leidos.ContainsKey(nombre);
            var d = Cargar<DatosVistaSimple>(nombre);
            if (nuevo && d != null) foreach (string e in d.Validar(nombre)) Debug.LogWarning("[Vistas] " + nombre + ".json: " + e);
            return d;
        }

        public static DatosVistaSimple Espejo { get { return Simple("espejo"); } }
        public static DatosVistaSimple Bidon { get { return Simple("bidon"); } }

        public static DatosVentana Ventana
        {
            get
            {
                bool nuevo = !leidos.ContainsKey("ventana");
                var d = Cargar<DatosVentana>("ventana");
                if (nuevo && d != null) foreach (string e in d.Validar()) Debug.LogWarning("[Vistas] ventana.json: " + e);
                return d;
            }
        }

        /// <summary>Coordinador, 2/12/2026: el mundo de fuera de la ventana, por horas (MundoVentana). Null si no está.</summary>
        public static DatosMundoVentana MundoVentana
        {
            get
            {
                bool nuevo = !leidos.ContainsKey("mundo_ventana");
                var d = Cargar<DatosMundoVentana>("mundo_ventana");
                if (nuevo && d != null) foreach (string e in d.Validar()) Debug.LogWarning("[Vistas] mundo_ventana.json: " + e);
                return d;
            }
        }
    }
}
