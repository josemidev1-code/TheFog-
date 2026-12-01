// Hilo infectados: esbozos que faltan en tools/integracion/ComprobarUnity/Esbozos*.cs para compilar los componentes del
// sistema de infectados sin Unity. Copian la FIRMA real (no el comportamiento) de lo que se usa.
using System;

namespace TheFog.Muerte
{
    // Firma real en Assets/Scripts/Muerte/PantallaMuerte.cs y CargaDatos.cs (aquí no se compilan: necesitan medio UnityEngine).
    public class PantallaMuerte : UnityEngine.MonoBehaviour
    {
        public static event Action<string> AlMostrar;
        public static event Action<string> AlContinuar;
        public static bool Activa => false;
        public static void Mostrar(string idMuerte) { }
    }

    public static class CargaDatos
    {
        public static CatalogoMuertes Muertes { get { return null; } }
        public static void Recargar() { }
    }
}
