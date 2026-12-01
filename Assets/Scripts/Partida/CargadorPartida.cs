using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TheFog.Partida
{
    /// <summary>
    /// Carga los datos del motor desde Resources con JsonUtility y guarda / carga la partida en Application.persistentDataPath.
    ///   Assets/Resources/Cartas/*.json      una carta por archivo (los que empiezan por «_» no son cartas)
    ///   Assets/Resources/Cartas/_motor.json reglas, textos del motor y entradas de diario
    ///   Assets/Resources/Cartas/_memoria.json rasgos de semilla, piezas, hechos con testigo y banderas derivadas (hilo caminos)
    ///   Assets/Resources/Vecinos/*.json     un vecino por archivo
    /// </summary>
    public static class CargadorPartida
    {
        public const string CarpetaCartas = "Cartas";
        public const string CarpetaVecinos = "Vecinos";
        public const string ArchivoMotor = "_motor";
        // Hilo caminos: Cartas/_memoria.json (rasgos de semilla, piezas, hechos con testigo y banderas derivadas).
        public const string ArchivoMemoria = "_memoria";
        public const string RanuraPorDefecto = "partida";

        public class SerializadorUnity : ISerializadorJson
        {
            public T Leer<T>(string json) where T : class
            {
                try { return JsonUtility.FromJson<T>(json); }
                catch (Exception ex) { Debug.LogWarning("[Partida] JSON no válido: " + ex.Message); return null; }
            }

            public string Escribir(object datos) { return JsonUtility.ToJson(datos, true); }
        }

        static readonly SerializadorUnity json = new SerializadorUnity();

        public static CatalogoPartida CargarCatalogo()
        {
            var cat = new CatalogoPartida();
            TextAsset[] cartas = Resources.LoadAll<TextAsset>(CarpetaCartas);
            bool hayMotor = false;
            foreach (var ta in cartas)
            {
                if (ta.name == ArchivoMotor) { cat.PonerMotor(json.Leer<DatosMotor>(ta.text), ta.name); hayMotor = true; continue; }
                if (ta.name == ArchivoMemoria) { cat.PonerMemoria(json.Leer<DatosMemoria>(ta.text), ta.name); continue; }   // Hilo caminos
                if (ta.name.StartsWith("_")) continue;
                cat.AgregarCarta(json.Leer<CartaDatos>(ta.text), CarpetaCartas + "/" + ta.name);
            }
            if (!hayMotor) cat.erroresCarga.Add("Falta Resources/" + CarpetaCartas + "/" + ArchivoMotor + ".json: se usan reglas por defecto y sin textos");
            foreach (var ta in Resources.LoadAll<TextAsset>(CarpetaVecinos))
                cat.AgregarVecino(json.Leer<VecinoDatos>(ta.text), CarpetaVecinos + "/" + ta.name);
            cat.Ordenar();
            return cat;
        }

        public static string RutaGuardado(string ranura = RanuraPorDefecto)
        {
            return Path.Combine(Application.persistentDataPath, "thefog_" + ranura + ".json");
        }

        public static bool ExisteGuardado(string ranura = RanuraPorDefecto) { return File.Exists(RutaGuardado(ranura)); }

        public static bool Guardar(PartidaGuardada g, string ranura, out string error)
        {
            error = null;
            try
            {
                string ruta = RutaGuardado(ranura);
                string tmp = ruta + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.WriteAllText(tmp, json.Escribir(g));
                    try { File.Move(tmp, ruta); }
                    catch (IOException) when (File.Exists(ruta)) { File.Replace(tmp, ruta, null); }
                }
                finally { if (File.Exists(tmp)) File.Delete(tmp); }
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        public static PartidaGuardada Leer(string ranura, out string error)
        {
            error = null;
            string ruta = RutaGuardado(ranura);
            if (!File.Exists(ruta)) { error = "no hay partida guardada en " + ruta; return null; }
            try
            {
                var g = json.Leer<PartidaGuardada>(File.ReadAllText(ruta));
                if (g == null) error = "archivo de guardado ilegible";
                return g;
            }
            catch (Exception ex) { error = ex.Message; return null; }
        }

        /// <summary>Lista de errores de datos, para el menú de editor y el arranque.</summary>
        public static List<string> Validar()
        {
            return CargarCatalogo().Validar();
        }
    }
}
