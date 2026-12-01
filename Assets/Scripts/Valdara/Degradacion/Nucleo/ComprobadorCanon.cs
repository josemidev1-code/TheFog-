using System;
using System.Collections.Generic;
using TheFog.Partida;

namespace TheFog.Valdara.Degradacion
{
    /// <summary>
    /// Hilo degradación: lo que un pueblo generado NO puede hacer nunca, sea cual sea la semilla y la partida.
    /// Lo usa la prueba de fuera (cientos de pueblos) y también Unity al aplicar el pueblo (avisa en la consola).
    ///
    /// Canon y guion que vigila:
    ///   · El jueves 12 el pueblo está entero: nadie ha muerto, nadie se ha ido, no hay precintos ni soldados.
    ///   · Cuerpos: nunca antes de la primera noche con cazadores; pocos; tapados o dentro y en sombra, pegados a su
    ///     portal; nunca al lado de una luz viva (CALIDAD.md §3: casi nunca enteros ni a plena luz).
    ///   · Monos blancos vaciando casas, precintos y soldados: no antes de su día.
    ///   · Lo caído, caído está: de un día al siguiente ninguna casa mejora, el corte no retrocede, la humedad no baja
    ///     y no vuelve ninguna farola.
    ///   · A los sitios con algo que hacer siempre se puede llegar, y la calle de entrada nunca se corta.
    /// </summary>
    public static class ComprobadorCanon
    {
        /// <summary>Faltas del pueblo de hoy (y, si se da el de ayer, de un día para otro). Lista vacía = bien.</summary>
        public static List<string> Comprobar(DatosDegradacion datos, CensoPueblo censo, EstadoPueblo hoy, EstadoPueblo ayer)
        {
            var f = new List<string>();
            if (datos == null || censo == null || hoy == null) { f.Add("faltan datos, censo o pueblo"); return f; }
            string p = "día " + hoy.dia + ": ";
            var cd = datos.cuerpos ?? new CuerposDatos();
            var dd = datos.Dia(hoy.dia);
            if (dd == null) { f.Add(p + "no hay datos del día"); return f; }

            if (hoy.casas.Count != censo.casas.Count) f.Add(p + "hay " + hoy.casas.Count + " casas y el censo tiene " + censo.casas.Count);

            int anonimas = 0, anonimasCaidas = 0;
            foreach (var c in hoy.casas)
            {
                if (!EstadoCasa.Existe(c.estado)) f.Add(p + c.id + ": estado desconocido «" + c.estado + "»");
                if (censo.Casa(c.id) == null) f.Add(p + c.id + ": no está en el censo");
                if (Texto.Vacio(c.sitio)) { anonimas++; if (c.Rango > 0) anonimasCaidas++; }
                if (c.Rango > 0 && (c.diaEstado < 1 || c.diaEstado > hoy.dia || c.diaCaida < 1 || c.diaCaida > c.diaEstado))
                    f.Add(p + c.id + ": fechas imposibles (cayó el " + c.diaCaida + ", estado desde el " + c.diaEstado + ")");
                if (c.estado == EstadoCasa.Cuerpo && c.diaEstado < cd.diaMinimo) f.Add(p + c.id + ": un cuerpo antes del día " + cd.diaMinimo);
                if (c.estado == EstadoCasa.Monte && c.diaEstado < cd.diaMinimo) f.Add(p + c.id + ": una casa abandonada antes del día " + cd.diaMinimo);
                if ((c.estado == EstadoCasa.Vaciando || c.estado == EstadoCasa.Vaciada) && c.diaEstado < datos.diaVaciado) f.Add(p + c.id + ": vaciada antes del día " + datos.diaVaciado);
                if (c.estado == EstadoCasa.Precintada && c.diaEstado < datos.diaEjercito) f.Add(p + c.id + ": precintada antes del día " + datos.diaEjercito);
                if (c.estado == EstadoCasa.Vaciando && c.diaEstado != hoy.dia && Texto.Vacio(c.sitio)) f.Add(p + c.id + ": un equipo no tarda dos días en la misma casa");
                if (c.humedad < 0 || c.humedad > 3) f.Add(p + c.id + ": humedad fuera de 0–3");
                if (c.Rango > 0 && !c.trasCordon && Texto.Vacio(c.variante)) f.Add(p + c.id + ": caída («" + c.estado + "») y sin variante con la que verse");
                if (!Texto.Vacio(c.variante))
                {
                    var v = datos.Variante(c.variante);
                    if (v == null) f.Add(p + c.id + ": variante desconocida «" + c.variante + "»");
                    else
                    {
                        if (c.estado == EstadoCasa.Cuerpo && !v.cubierto && !v.interior) f.Add(p + c.id + ": cuerpo entero y a la vista");
                        if (c.estado == EstadoCasa.Cuerpo && !v.interior && GeneradorPueblo.CercaDeLuz(datos, censo.Casa(c.id))) f.Add(p + c.id + ": cuerpo junto a una luz encendida");
                        if (c.puertaGrados < v.puertaMin - 0.01f || c.puertaGrados > v.puertaMax + 0.01f) f.Add(p + c.id + ": la puerta se abre más de lo que dice su variante");
                    }
                }
            }

            // El jueves, entero.
            if (hoy.dia == 1)
            {
                foreach (var c in hoy.casas) if (c.Rango > 1) f.Add(p + c.id + ": el jueves no puede estar «" + c.estado + "»");
                if (hoy.cuerpos.Count > 0) f.Add(p + "el jueves no ha muerto nadie");
                if (hoy.ejercito) f.Add(p + "el jueves no hay soldados");
                foreach (var s in hoy.sitios)
                {
                    var casa = Texto.Vacio(s.casa) ? null : hoy.Casa(s.casa);
                    if (casa != null && casa.Rango > 1) f.Add(p + "sitio " + s.id + ": el jueves su casa no puede estar «" + casa.estado + "»");
                }
            }
            if (hoy.ejercito && hoy.dia < datos.diaEjercito) f.Add(p + "soldados antes del día " + datos.diaEjercito);

            // Topes del día (con un margen de una casa por el redondeo).
            if (anonimas > 0 && anonimasCaidas > Math.Ceiling(dd.caidasMax * anonimas) + 1 + TrasCorte(hoy))
                f.Add(p + anonimasCaidas + " casas sin nombre caídas de " + anonimas + ": más de lo que admite el día");
            if (hoy.CuerposVisibles() > cd.maxVisibles) f.Add(p + hoy.CuerposVisibles() + " cuerpos a la vista (tope " + cd.maxVisibles + ")");
            int primeros = 0;
            foreach (var c in hoy.cuerpos)
            {
                if (c.primero) primeros++;
                if (c.dia < cd.diaMinimo) f.Add(p + "cuerpo del día " + c.dia + " en " + c.casa);
                if (hoy.Casa(c.casa) == null) f.Add(p + "cuerpo en una casa que no existe: " + c.casa);
            }
            if (primeros > 1) f.Add(p + "hay " + primeros + " «primeros muertos»");
            if (hoy.Cuantas(EstadoCasa.Vaciando) > Math.Max(dd.equiposVertice, 0) + SitiosEn(hoy, EstadoCasa.Vaciando))
                f.Add(p + "más casas vaciándose que equipos hay");
            if (hoy.farolas.Count > 4 || hoy.siluetas.Count > 5) f.Add(p + "más farolas o siluetas de las que existen");

            // Piezas: modelo conocido, cuerpos pegados a su portal, nada en el aire.
            foreach (var el in hoy.elementos)
            {
                if (datos.Modelo(el.modelo) == null) f.Add(p + "pieza con modelo desconocido «" + el.modelo + "»");
                if (float.IsNaN(el.x) || float.IsNaN(el.z) || float.IsInfinity(el.x) || float.IsInfinity(el.z)) f.Add(p + "pieza sin sitio: " + el.modelo);
                if (!el.origen.StartsWith("casa:")) continue;
                var cc = censo.Casa(el.origen.Substring(5));
                var casa = hoy.Casa(el.origen.Substring(5));
                if (cc == null || casa == null) { f.Add(p + "pieza de una casa que no existe: " + el.origen); continue; }
                float dx = el.x - cc.x, dz = el.z - cc.z;
                float fuera = dx * cc.fx + dz * cc.fz;          // + hacia la calle, − dentro de la casa
                float lado = Math.Abs(dx * -cc.fz + dz * cc.fx);
                if (el.lugar == "portal" && fuera > -0.2f) f.Add(p + el.origen + ": «" + el.modelo + "» debía quedar dentro del portal y asoma a la calle");
                if (el.lugar == "umbral" && (fuera < 0f || fuera > 1.0f)) f.Add(p + el.origen + ": «" + el.modelo + "» debía quedar pegado a la fachada");
                if (casa.estado == EstadoCasa.Cuerpo && EsCuerpo(el.modelo) && (fuera > 1.0f || lado > 1.6f))
                    f.Add(p + el.origen + ": el cuerpo está fuera de su portal (en mitad de la calle no se pone nunca)");
                if (fuera > datos.trazado.calleMedia * 2f + 1f) f.Add(p + el.origen + ": «" + el.modelo + "» cae en la fachada de enfrente");
            }
            if (hoy.elementos.Count > 220) f.Add(p + hoy.elementos.Count + " piezas: demasiadas para una escena");

            // Cortes: solo en calles que se pueden cortar, y nunca la de entrada.
            foreach (var co in hoy.cordones)
            {
                var calle = datos.Calle(co.calle);
                if (calle == null) { f.Add(p + "corte en una calle que no existe: " + co.calle); continue; }
                if (calle.entrada || !calle.cordonable) f.Add(p + "la calle «" + co.calle + "» no se puede cortar");
                if (co.distancia < Math.Min(calle.cordonMinimo, calle.cordonInicial) - 0.01f) f.Add(p + "el corte de «" + co.calle + "» está demasiado cerca de la plaza");
                if (co.distancia > DatosDegradacion.Largo(calle) + 0.01f) f.Add(p + "el corte de «" + co.calle + "» está fuera de la calle");
            }

            // Sitios: a los que tienen algo se puede llegar.
            int abiertos = 0;
            foreach (var s in hoy.sitios)
            {
                if (s.ausente) { if (s.abierto) f.Add(p + "sitio " + s.id + ": ausente y abierto a la vez"); continue; }
                if (s.abierto) abiertos++;
                if (s.abierto && Lista.Vacia(s.enganches)) f.Add(p + "sitio " + s.id + ": abierto y sin nada que lanzar");
                var casa = Texto.Vacio(s.casa) ? null : hoy.Casa(s.casa);
                if (casa != null && casa.trasCordon && s.abierto) f.Add(p + "sitio " + s.id + ": tiene algo y ha quedado detrás del corte");
                foreach (var g in Lista.De(s.enganches))
                    if (g != null && g.paradas > 2) f.Add(p + "sitio " + s.id + ": ninguna parada cuesta más de dos");
            }
            if (hoy.dia <= 3 && hoy.sitios.Count > 0 && abiertos < 5) f.Add(p + "solo " + abiertos + " sitios con algo (el guion pide de cinco a siete)");

            if (ayer != null) DeUnDiaParaOtro(datos, hoy, ayer, f);
            return f;
        }

        static int TrasCorte(EstadoPueblo e)
        {
            int n = 0;
            foreach (var c in e.casas) if (c.trasCordon && Texto.Vacio(c.sitio)) n++;
            return n;
        }

        static int SitiosEn(EstadoPueblo e, string estado)
        {
            int n = 0;
            foreach (var c in e.casas) if (c.estado == estado && !Texto.Vacio(c.sitio)) n++;
            return n;
        }

        /// <summary>Los modelos que son un cuerpo (por convenio, su clave empieza por «cuerpo»).</summary>
        public static bool EsCuerpo(string modelo) { return modelo != null && modelo.StartsWith("cuerpo"); }

        static void DeUnDiaParaOtro(DatosDegradacion datos, EstadoPueblo hoy, EstadoPueblo ayer, List<string> f)
        {
            string p = "del día " + ayer.dia + " al " + hoy.dia + ": ";
            if (hoy.semilla != ayer.semilla) { f.Add(p + "semillas distintas"); return; }
            foreach (var a in ayer.casas)
            {
                var h = hoy.Casa(a.id);
                if (h == null) { f.Add(p + a.id + " ha desaparecido"); continue; }
                if (h.Rango < a.Rango) f.Add(p + a.id + " mejora de «" + a.estado + "» a «" + h.estado + "»");
                if (h.Rango == a.Rango && h.estado != a.estado) f.Add(p + a.id + " cambia de «" + a.estado + "» a «" + h.estado + "» sin empeorar");
                if (h.humedad < a.humedad) f.Add(p + a.id + ": la humedad baja");
                if (a.trasCordon && !h.trasCordon) f.Add(p + a.id + " vuelve de detrás del corte");
                if (a.diaCaida > 0 && h.diaCaida != a.diaCaida) f.Add(p + a.id + ": cambia el día en que cayó");
                if (h.estado == a.estado && h.Rango > 0 && Texto.Vacio(h.sitio) && h.variante != a.variante && !h.trasCordon && !a.trasCordon)
                    f.Add(p + a.id + ": sigue «" + a.estado + "» pero se ve de otra manera (" + a.variante + " → " + h.variante + ")");
            }
            foreach (var a in ayer.cordones)
            {
                var h = hoy.Cordon(a.calle);
                if (h == null) f.Add(p + "desaparece el corte de «" + a.calle + "»");
                else if (h.distancia > a.distancia + 0.01f) f.Add(p + "el corte de «" + a.calle + "» retrocede");
            }
            foreach (int i in hoy.farolas) if (!ayer.farolas.Contains(i)) f.Add(p + "vuelve la farola " + i);
            foreach (int i in ayer.siluetas) if (!hoy.siluetas.Contains(i)) f.Add(p + "desaparece la silueta " + i);
            if (ayer.ejercito && !hoy.ejercito) f.Add(p + "el ejército se ha ido");
            foreach (var a in ayer.cuerpos)
                if (!hoy.cuerpos.Exists(x => x.casa == a.casa && x.quien == a.quien && x.dia == a.dia)) f.Add(p + "se olvida el cuerpo de " + a.casa);
        }
    }
}
