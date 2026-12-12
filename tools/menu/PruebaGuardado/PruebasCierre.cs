using System;
using System.IO;
using System.Linq;
using TheFog.Menu;
using TheFog.Partida;

/// <summary>
/// Hilo menú: pruebas del cierre de la demo con cierre.json y la carta noche_sola_sofia reales: la posdata se congela al
/// escribir, sale en el orden del guion (máximo tres), se pierde al romper la carta, y Varela y la tarjeta eligen bien.
/// </summary>
static class PruebasCierre
{
    public static void Ejecutar(string raiz, CatalogoPartida cat, ISerializadorJson json, Action<bool, string> comprueba)
    {
        var d = json.Leer<DatosCierre>(File.ReadAllText(Path.Combine(raiz, "Assets", "Resources", "Menu", "cierre.json")));
        comprueba(d != null, "cierre.json se lee");
        if (d == null) return;
        foreach (string e in CierreDemo.Validar(d)) comprueba(false, "cierre.json: " + e);
        var carta = cat.cartas.FirstOrDefault(c => c.id == "noche_sola_sofia");
        comprueba(carta != null, "existe noche_sola_sofia");
        if (carta == null) return;

        // Todas las banderas posdata_* que lee el cierre las puede poner la carta.
        var efectos = string.Join(" ", carta.opciones[0].efectos);
        foreach (var p in d.posdata) comprueba(efectos.Contains("bandera:" + p.bandera), "la carta puede poner " + p.bandera);

        // 1. Sin escribir: sin posdata; Varela de la fila «Ninguna».
        var e0 = Nuevo(cat);
        var r = CierreDemo.Componer(d, e0.Cumple);
        comprueba(!r.HayPosdata && r.varela.Contains("Usted no me conoce"), "sin carta no hay posdata y Varela dice la de «Ninguna»");
        comprueba(r.lineas.Count >= 1 && r.lineas[0].StartsWith("Duermo solo"), "la tarjeta dice quién duerme (solo)");

        // 2. Escribe sin nada que contar: «Sin novedad. Es broma. No es broma.»
        var e1 = Nuevo(cat);
        Escribir(e1, carta);
        r = CierreDemo.Componer(d, e1.Cumple);
        comprueba(r.posdata.Count == 1 && r.posdata[0] == d.posdataNinguna, "escribir sin nada: la posdata de «Ninguna»");
        comprueba(r.lineaCarta.StartsWith("La carta sigue en la mesa"), "la carta sigue en la mesa");

        // 3. Varias cosas: orden del guion y como mucho tres.
        var e2 = Nuevo(cat);
        e2.Aplicar("cuenta:c_abrio+2"); e2.Aplicar("bandera:dije_sin_novedad"); e2.Aplicar("cuenta:c_callo+4");
        e2.Aplicar("bandera:fred_dentro_d1"); e2.Aplicar("cuenta:c_aplazo_llave+2");
        Escribir(e2, carta);
        r = CierreDemo.Componer(d, e2.Cumple);
        comprueba(r.posdata.Count == 3, "como mucho tres líneas de posdata (" + r.posdata.Count + ")");
        comprueba(r.posdata.Count == 3 && r.posdata[0].StartsWith("Sigo sin entrar") && r.posdata[1].StartsWith("Aquí llama gente de noche. Abro") && r.posdata[2].StartsWith("He dado un parte"), "la posdata sale en el orden de la tabla");

        // 4. La posdata se congela: lo que pase después de escribirla no la cambia.
        var e3 = Nuevo(cat);
        Escribir(e3, carta);
        e3.Aplicar("bandera:dio_gasolina_elena");
        r = CierreDemo.Componer(d, e3.Cumple);
        comprueba(r.posdata.Count == 1 && r.posdata[0] == d.posdataNinguna, "lo que pasa después de escribir no entra en la posdata");

        // 5. Romper la carta: se pierde.
        var e4 = Nuevo(cat);
        e4.AplicarTodos(carta.opciones[1].efectos);
        r = CierreDemo.Componer(d, e4.Cumple);
        comprueba(!r.HayPosdata && r.lineaCarta.Length == 0, "escribir y romperla: no hay posdata");

        // 6. La carta sale con Pilar.
        var e5 = Nuevo(cat);
        Escribir(e5, carta);
        e5.Aplicar("bandera:carta_sale"); e5.Aplicar("bandera:pilar_salio");
        r = CierreDemo.Componer(d, e5.Cumple);
        comprueba(r.lineaCarta.Contains("Zamora"), "la carta va camino de Zamora con la maestra");
        e5.Aplicar("bandera:pilar_retenida");
        r = CierreDemo.Componer(d, e5.Cumple);
        comprueba(r.lineaCarta.Contains("carpeta de Mara"), "si el control retiene a Pilar, la carta está en la carpeta de Mara");

        // 7. Esquela: alguien que dejó fuera se fue.
        var e6 = Nuevo(cat);
        e6.Aplicar("bandera:tomas_fuera"); e6.Aplicar("vecino:tomas:ido");
        Escribir(e6, carta);
        r = CierreDemo.Componer(d, e6.Cumple);
        comprueba(r.posdata.Count == 1 && r.posdata[0].Contains("puerta de la iglesia"), "la esquela entra en la posdata");

        // 8. Varela: por orden de su tabla.
        var e7 = Nuevo(cat);
        e7.Aplicar("bandera:trato_vertice");
        comprueba(CierreDemo.Componer(d, e7.Cumple).varela.StartsWith("Buenos días, Daniel"), "Varela con trato_vertice");
        e7.Aplicar("bandera:trato_gobierno");
        comprueba(CierreDemo.Componer(d, e7.Cumple).varela.Contains("señorita Ríos"), "trato_gobierno va antes que trato_vertice");
        e7.Aplicar("bandera:tiene_fragmento");
        comprueba(CierreDemo.Componer(d, e7.Cumple).varela.Contains("algo de su abuelo"), "el fragmento o el cuaderno van primero");

        // 9. Tarjeta: piezas con las frases del guion; Fred dentro.
        var e8 = Nuevo(cat);
        e8.Aplicar("pieza:p_torre"); e8.Aplicar("pieza:p_firma"); e8.Aplicar("vecino:fred:entra");
        r = CierreDemo.Componer(d, e8.Cumple);
        comprueba(r.lineas.Count == 3 && r.lineas[0].StartsWith("Fred duerme") && r.lineas[1] == "Sé por qué no puede pararse. Sé quién firmó." && r.lineas[2].StartsWith("Del abuelo"), "tarjeta: quién duerme, qué sabe y qué lleva del abuelo (" + string.Join(" | ", r.lineas) + ")");
        comprueba(r.lineas.Count <= d.maxLineas, "la tarjeta no pasa de " + d.maxLineas + " líneas");
    }

    static EstadoPartida Nuevo(CatalogoPartida cat)
    {
        var e = EstadoPartida.Nueva(cat.Reglas, cat.vecinos, 4242);
        e.PonerMemoria(cat.memoria);
        e.RepartirRasgos();
        foreach (var v in e.vecinos) { v.refugio = ""; v.ido = false; }
        e.ActualizarDerivadas();
        return e;
    }

    static void Escribir(EstadoPartida e, CartaDatos carta) { e.AplicarTodos(carta.opciones[0].efectos); }
}
