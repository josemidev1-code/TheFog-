using UnityEngine;

/// <summary>
/// Coordinador, 2/12/2026 (Josemi: «los textos de la tele, la ventana y el diario se solapan»). Regla de una sola pantalla
/// con texto a la vez:
///   · Una vista 2D (ventana, tele, calendario, espejo, bidón) manda sobre todo lo demás: al abrirse cierra el papel del
///     escritorio y la pantalla modal del bosque (diario, nota, mapa, walkie, tele antigua, tablet), y mientras se ve ni el
///     HUD ni las hojas pintan nada.
///   · Con una vista o una hoja delante, J, M, T y C no abren otra pantalla encima.
/// Va en el espacio de nombres global para que lo usen Entorno, Cabana y Vistas sin dependencias cruzadas.
/// </summary>
public static class PantallaUnica
{
    /// <summary>Hay una pantalla a pantalla completa delante (vista 2D u hoja del escritorio).</summary>
    public static bool Ocupada
    {
        get { return TheFog.Vistas.VistaFog.Visible || TheFog.Cabana.HojaCabana.AlgunaAbierta; }
    }

    /// <summary>Cierra lo que esté abierto para dejar sitio a una vista.</summary>
    public static void CerrarOtras(UnityEngine.Object quien)
    {
        TheFog.Cabana.HojaCabana.CerrarTodas();
        var ui = TheFog.Entorno.BosqueInterfaz.Actual;
        if (ui != null && ui.Abierto != TheFog.Entorno.BosqueInterfaz.Modal.Ninguno) ui.Cerrar();
    }
}
