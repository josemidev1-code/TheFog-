using UnityEngine;

namespace TheFog.Vistas
{
    /// <summary>
    /// Hilo fauna: una capa más para la foto de la ventana, puesta por otro sistema (los animales del claro, FAUNA.md 3).
    /// La foto (EngancheVistas2.FotoVentana) llama a Poner justo antes del fotograma y a Quitar justo después, como hace con
    /// la figura; y a Pintar debajo y encima de las capas del guion. Sin nadie enganchado, la ventana no cambia.
    /// </summary>
    public interface ICapaVentana
    {
        /// <summary>
        /// Antes de abrir la vista (días): decide qué sale en esta mirada. Devuelve la línea de Daniel que propone (o null)
        /// y su prioridad, para compararla con la de ventana.json. figura = esta foto lleva la figura o acaba de irse.
        /// </summary>
        string Preparar(ContextoVista ctx, int mirada, bool figura, out int prioridad);
        /// <summary>Coloca en la escena lo que tiene que salir en la foto (se llama dentro del fotograma de la foto).</summary>
        void Poner(EscenaVentana e, Vector3 posCamara);
        /// <summary>Lo quita (justo después de la foto).</summary>
        void Quitar();
        /// <summary>Pinta sobre la foto: debajo (encima = false) o encima (true) de las capas del guion.</summary>
        void Pintar(Lienzo l, EscenaVentana e, bool encima);
    }

    public static class GanchosVentana
    {
        /// <summary>La capa de animales (la pone TheFog.Fauna.VidaDelLugar al arrancar).</summary>
        public static ICapaVentana Animales;

        /// <summary>La prioridad que tiene en ventana.json una línea ya elegida (0 si no está).</summary>
        public static int PrioridadDe(DatosVentana d, string linea)
        {
            if (d == null || d.lineas == null || string.IsNullOrEmpty(linea)) return 0;
            foreach (var l in d.lineas) if (l != null && l.texto == linea) return l.prioridad;
            return 0;
        }
    }
}
