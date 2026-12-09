// Visor de interfaz: lo poco del resto del juego que la interfaz del bosque nombra, reducido a lo que el visor necesita.
using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Vistas
{
    public static class VistaFog { public static bool Visible, Abierta; }
}

namespace TheFog.Cabana
{
    public static class HojaCabana { public static bool AlgunaAbierta; public static void CerrarTodas() { } }
}

namespace TheFog.Puesto
{
    public static class PInput { public static bool Interact, Pause; }
}

namespace TheFog.Visor
{
    /// <summary>Estado de partida de mentira: solo banderas, para ver los detalles del diario que dependen de ellas.</summary>
    public class EstadoFalso : TheFog.Partida.IEstadoPartida
    {
        public readonly HashSet<string> banderas = new HashSet<string>();
        public void Aplicar(string efecto) { }
        public bool Cumple(string condicion)
        {
            if (condicion != null && condicion.StartsWith("bandera:")) return banderas.Contains(condicion.Substring(8));
            return false;
        }
    }
}
