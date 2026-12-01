using TheFog.Dialogo;
using TheFog.Partida;
using UnityEngine;

namespace TheFog.Entorno
{
    /// <summary>
    /// Hilo diálogos 2: lo que este hilo engancha en la partida por días del bosque. Es parte de BosqueJuego (clase
    /// parcial), como EngancheFred.cs y EnganchePartida.cs, para tocar lo mínimo de los archivos compartidos.
    /// · La imagen del visitante en la mirilla: «mirilla_«vecino»», y su versión «_infectado» / «_infectada» si lo está
    ///   (IMAGENES.md: la misma imagen con dos o tres cambios pequeños; quien no se fije no lo ve).
    /// </summary>
    public partial class BosqueJuego
    {
        /// <summary>Id de la imagen de la mirilla para ese visitante (la versión infectada si existe y lo está).</summary>
        static string ImagenMirillaDe(Visitante v)
        {
            if (v == null || v.datos == null || string.IsNullOrEmpty(v.datos.id)) return null;
            string id = "mirilla_" + v.datos.id;
            if (v.estado != null && v.estado.estado == "infectado")
            {
                if (RetratosFog.Existe(id + "_infectada")) return id + "_infectada";
                if (RetratosFog.Existe(id + "_infectado")) return id + "_infectado";
            }
            return id;
        }
    }
}
