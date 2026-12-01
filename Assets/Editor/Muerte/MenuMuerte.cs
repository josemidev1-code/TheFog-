using System.Collections.Generic;
using System.Text;
using TheFog.Muerte;
using UnityEditor;
using UnityEngine;

namespace TheFog.EditorTools
{
    /// <summary>
    /// Menús para probar las pantallas de muerte y comprobar los datos de muertes y finales sin jugar.
    ///   THE FOG → Muerte → Probar pantalla            entra en Play (si hace falta) y muestra una muerte de ejemplo.
    ///   THE FOG → Muerte → Probar la siguiente muerte  recorre todas las del archivo, una por vez.
    ///   THE FOG → Muerte → Probar aviso de contenido   muestra el aviso del principio del juego.
    ///   THE FOG → Muerte → Comprobar datos             revisa muertes.json y finales.json y lo cuenta en la consola.
    /// En las pruebas, AlContinuar solo escribe en la consola: no recarga la escena.
    /// </summary>
    public static class MenuMuerte
    {
        const string ClavePendiente = "TheFog.Muerte.pendiente";
        const string ClaveIndice = "TheFog.Muerte.indice";
        const string Ejemplo = "hueco_escalera";
        static double esperarHasta;

        [MenuItem("THE FOG/Muerte/Probar pantalla")]
        static void Probar() { Lanzar(Ejemplo); }

        [MenuItem("THE FOG/Muerte/Probar la siguiente muerte")]
        static void ProbarSiguiente()
        {
            CargaDatos.Recargar();
            var cat = CargaDatos.Muertes;
            if (cat == null || cat.muertes == null || cat.muertes.Length == 0) { Debug.LogWarning("[Muerte] No hay muertes en Resources/Muertes/muertes.json."); return; }
            int i = SessionState.GetInt(ClaveIndice, -1) + 1;
            if (i >= cat.muertes.Length) i = 0;
            SessionState.SetInt(ClaveIndice, i);
            Lanzar(cat.muertes[i].id);
        }

        [MenuItem("THE FOG/Muerte/Probar aviso de contenido")]
        static void ProbarAviso() { Lanzar("aviso:aviso_contenido"); }

        static void Lanzar(string que)
        {
            if (EditorApplication.isPlaying) { Ejecutar(que); return; }
            SessionState.SetString(ClavePendiente, que);
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        static void Enganchar()
        {
            EditorApplication.playModeStateChanged += cambio =>
            {
                if (cambio != PlayModeStateChange.EnteredPlayMode) return;
                if (string.IsNullOrEmpty(SessionState.GetString(ClavePendiente, ""))) return;
                Application.runInBackground = true;   // sin foco, Unity no avanza fotogramas (RELEVO, sección 6)
                esperarHasta = EditorApplication.timeSinceStartup + 1.5;   // que la escena arranque antes
                EditorApplication.update += Esperar;
            };
        }

        static void Esperar()
        {
            if (EditorApplication.timeSinceStartup < esperarHasta) return;
            EditorApplication.update -= Esperar;
            string que = SessionState.GetString(ClavePendiente, "");
            SessionState.EraseString(ClavePendiente);
            if (EditorApplication.isPlaying && !string.IsNullOrEmpty(que)) Ejecutar(que);
        }

        static void Ejecutar(string que)
        {
            CargaDatos.Recargar();
            if (que.StartsWith("aviso:"))
            {
                PantallaAviso.Mostrar(que.Substring(6), () => Debug.Log("[Muerte] Aviso cerrado."));
                return;
            }
            PantallaMuerte.AlContinuar -= SoloAvisar;
            PantallaMuerte.AlContinuar += SoloAvisar;
            Debug.Log("[Muerte] Probando la muerte «" + que + "».");
            PantallaMuerte.Mostrar(que);
        }

        static void SoloAvisar(string id)
        {
            Debug.Log("[Muerte] Continuar tras «" + id + "». En el juego, aquí el motor carga el último guardado.");
        }

        // ------------------------------------------------------------ Comprobación de datos

        [MenuItem("THE FOG/Muerte/Comprobar datos")]
        static void Comprobar()
        {
            CargaDatos.Recargar();
            var sb = new StringBuilder();
            int problemas = 0;

            var m = CargaDatos.Muertes;
            if (m == null) { sb.AppendLine("FALTA  Resources/Muertes/muertes.json (o no se puede leer)"); problemas++; }
            else
            {
                var avisos = m.Comprobar(130);
                sb.AppendLine((avisos.Count == 0 ? "OK     " : "REVISA ") + "muertes.json: " + (m.muertes != null ? m.muertes.Length : 0) + " muertes");
                foreach (var a in avisos) sb.AppendLine("       - " + a);
                problemas += avisos.Count;
            }

            var f = CargaDatos.Finales;
            if (f == null) { sb.AppendLine("FALTA  Resources/Finales/finales.json (o no se puede leer)"); problemas++; }
            else
            {
                var avisos = ComprobarFinales(f);
                int n = 0;
                if (f.desenlaces != null) foreach (var d in f.desenlaces) if (d != null && d.finales != null) n += d.finales.Length;
                sb.AppendLine((avisos.Count == 0 ? "OK     " : "REVISA ") + "finales.json: " + n + " finales, "
                    + (f.perdiciones != null ? f.perdiciones.Length : 0) + " de perdición, " + (f.cintas != null ? f.cintas.Length : 0) + " cintas");
                foreach (var a in avisos) sb.AppendLine("       - " + a);
                problemas += avisos.Count;
            }

            if (problemas == 0) Debug.Log("[Muerte] Datos correctos.\n" + sb);
            else Debug.LogWarning("[Muerte] " + problemas + " cosas que revisar.\n" + sb);
        }

        static List<string> ComprobarFinales(CatalogoFinales f)
        {
            var avisos = new List<string>();
            var ids = new HashSet<string>();
            int total = 0;
            if (f.desenlaces == null) { avisos.Add("No hay desenlaces."); return avisos; }
            foreach (var d in f.desenlaces)
            {
                if (d == null) continue;
                if (d.finales == null || d.finales.Length != 4) avisos.Add("Desenlace " + d.id + ": debería tener 4 variantes.");
                if (d.finales == null) continue;
                for (int i = 0; i < d.finales.Length; i++)
                {
                    var fi = d.finales[i];
                    total++;
                    ComprobarEscena(fi, avisos, ids);
                    if (i == d.finales.Length - 1 && fi.condiciones != null && fi.condiciones.Length > 0)
                        avisos.Add(fi.id + ": la última variante de un desenlace no debería tener condiciones (si no, puede no salir ninguna).");
                }
            }
            if (total != 20) avisos.Add("Hay " + total + " finales; el diseño aprobado tiene 20.");
            if (f.perdiciones != null)
                foreach (var p in f.perdiciones) if (p != null) ComprobarEscena(p.escena, avisos, ids);
            if (f.cintas == null || f.cintas.Length == 0) avisos.Add("No hay cintas del abuelo.");
            else if (f.cintas[f.cintas.Length - 1].condiciones != null && f.cintas[f.cintas.Length - 1].condiciones.Length > 0)
                avisos.Add("La última cinta debería no tener condiciones (la de reserva).");
            if (f.BuscarAviso("aviso_contenido") == null) avisos.Add("Falta el aviso de contenido (aviso_contenido).");
            if (f.BuscarAviso("ayuda_024") == null) avisos.Add("Falta la tarjeta de ayuda (ayuda_024).");
            return avisos;
        }

        static void ComprobarEscena(Final fi, List<string> avisos, HashSet<string> ids)
        {
            if (fi == null) { avisos.Add("Final vacío."); return; }
            if (!ids.Add(fi.id)) avisos.Add("Id repetido: " + fi.id);
            int np = fi.planos != null ? fi.planos.Length : 0;
            if (np < 5 || np > 8) avisos.Add(fi.id + ": tiene " + np + " planos (entre 5 y 8).");
            if (fi.ultimaFrase == null || string.IsNullOrEmpty(fi.ultimaFrase.texto)) avisos.Add(fi.id + ": sin última frase.");
            if (string.IsNullOrEmpty(fi.diario)) avisos.Add(fi.id + ": sin entrada de diario.");
        }
    }
}
