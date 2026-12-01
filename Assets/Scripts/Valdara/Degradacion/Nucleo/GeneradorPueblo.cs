using System;
using System.Collections.Generic;
using TheFog.Partida;

namespace TheFog.Valdara.Degradacion
{
    /// <summary>
    /// Hilo degradación: decide cómo está Valdara un día de una partida. Función pura: datos + censo + las fotos de la
    /// partida (una por día) → EstadoPueblo. Con las mismas entradas sale idéntico; con otra semilla o con otras
    /// decisiones, otro pueblo.
    ///
    /// El pueblo se calcula día a día desde el jueves: cada paso parte de cómo quedó la víspera y solo puede empeorarlo
    /// (una casa precintada el viernes lo sigue estando el sábado). Cada paso mira la foto de SU día, así que lo que Daniel
    /// hace hoy se ve mañana y se queda.
    ///
    /// Dos capas:
    ///   · Los sitios con nombre (la casa de Maruja, la tienda, el dispensario, el corte de la calle sur…): cada día
    ///     enseñan la primera versión de su ficha del guion que se cumple (docs/coordinacion/guion/).
    ///   · Las casas sin nombre: caen por sorteo con semilla, más deprisa cuanto peor va la partida (niebla, la medida
    ///     «pueblo», vecinos infectados sueltos o idos al monte) y antes las que miran a la mina.
    /// </summary>
    public static class GeneradorPueblo
    {
        const float Rad = (float)(Math.PI / 180.0);

        /// <summary>El pueblo del último día de «fotos». fotos = una por día, en cualquier orden; si falta alguna se usa la más cercana.</summary>
        public static EstadoPueblo Generar(DatosDegradacion datos, CensoPueblo censo, IList<FotoPartida> fotos)
        {
            var e = new EstadoPueblo();
            if (datos == null || censo == null) return e;
            FotoPartida hoy = null;
            if (fotos != null) foreach (var f in fotos) if (f != null && (hoy == null || f.dia > hoy.dia)) hoy = f;
            if (hoy == null) hoy = new FotoPartida { dia = 1 };
            int dia = Math.Max(1, Math.Min(DatosDegradacion.DiasPartida, hoy.dia));
            e.semilla = hoy.semilla;
            e.dia = dia;
            foreach (var r in Lista.De(hoy.rasgos)) e.rasgos.Add(new ParTexto { clave = r.clave, valor = r.valor });

            // Qué casa es de qué sitio (no depende del día).
            var casaDeSitio = new Dictionary<string, CasaCenso>();
            var sitioDeCasa = new Dictionary<string, string>();
            foreach (var s in Lista.De(datos.sitios))
            {
                if (s == null || s.lugar == null || !Texto.Vacio(s.lugar.dinamico)) continue;
                var c = censo.Resolver(s.lugar);
                if (c == null || sitioDeCasa.ContainsKey(c.id)) continue;   // una casa, un sitio: gana el primero de los datos
                casaDeSitio[s.id] = c;
                sitioDeCasa[c.id] = s.id;
            }

            foreach (var c in censo.casas)
            {
                string sitio;
                e.casas.Add(new CasaPueblo { id = c.id, sitio = sitioDeCasa.TryGetValue(c.id, out sitio) ? sitio : "" });
            }
            foreach (var c in Lista.De(datos.trazado.calles))
                if (c != null && c.cordonable && c.cordonInicial > 0f) e.cordones.Add(new CordonPueblo { calle = c.id, distancia = c.cordonInicial });

            // Si el primer muerto es un vecino del motor, desde ese día el pueblo lo da por ido (su tienda, su escuela…).
            var muertos = new List<string>();
            for (int k = 1; k <= dia; k++)
                Paso(datos, censo, e, k, SinLos(FotoDe(fotos, k, hoy), muertos), casaDeSitio, muertos);

            Cerrar(datos, censo, e, SinLos(hoy.ConDia(dia), muertos), casaDeSitio);
            return e;
        }

        /// <summary>El pueblo de cada día hasta el último de las fotos (para pruebas y para la ventana de previsualización).</summary>
        public static List<EstadoPueblo> GenerarTodos(DatosDegradacion datos, CensoPueblo censo, IList<FotoPartida> fotos)
        {
            var l = new List<EstadoPueblo>();
            int ultimo = 0;
            if (fotos != null) foreach (var f in fotos) if (f != null && f.dia > ultimo) ultimo = f.dia;
            for (int d = 1; d <= Math.Min(ultimo, DatosDegradacion.DiasPartida); d++)
            {
                var hasta = new List<FotoPartida>();
                foreach (var f in fotos) if (f != null && f.dia <= d) hasta.Add(f);
                l.Add(Generar(datos, censo, hasta));
            }
            return l;
        }

        /// <summary>La foto con esos vecinos dados por idos (copia; la original no se toca).</summary>
        static FotoPartida SinLos(FotoPartida f, List<string> muertos)
        {
            if (muertos.Count == 0) return f;
            var c = f.ConDia(f.dia);
            foreach (var v in c.vecinos) if (muertos.Contains(v.id)) { v.ido = true; v.dentro = false; }
            return c;
        }

        static FotoPartida FotoDe(IList<FotoPartida> fotos, int dia, FotoPartida hoy)
        {
            FotoPartida mejor = null;
            if (fotos != null)
                foreach (var f in fotos)
                {
                    if (f == null) continue;
                    if (f.dia == dia) return f;
                    // Si falta la de ese día: la anterior más cercana; si no hay, la posterior más cercana.
                    if (mejor == null) mejor = f;
                    else if (f.dia < dia && (mejor.dia > dia || f.dia > mejor.dia)) mejor = f;
                    else if (f.dia > dia && mejor.dia > dia && f.dia < mejor.dia) mejor = f;
                }
            return (mejor ?? hoy).ConDia(dia);
        }

        // ------------------------------------------------------------------ Presión

        /// <summary>0–1: cuánto aprieta la partida ese día.</summary>
        public static float Presion(DatosDegradacion datos, FotoPartida f)
        {
            var p = datos.presion ?? new PresionDatos();
            int pueblo = f.Medida("pueblo");
            float t = p.porNiebla * f.niebla
                    + (pueblo < 0 ? -pueblo * p.porPuebloNegativo : -pueblo * p.porPuebloPositivo)
                    + p.porInfectadoSuelto * f.EtapasSueltas()
                    + p.porIdo * f.Idos();
            foreach (var m in Lista.De(p.modificadores))
                if (m != null && f.CumpleTodas(m.condiciones)) t += m.suma;
            t += (float)(Azar.Fijo(f.semilla, "dia" + f.dia, "presion") * 2.0 - 1.0) * p.azar;
            return t < 0f ? 0f : (t > 1f ? 1f : t);
        }

        // ------------------------------------------------------------------ Un día

        static void Paso(DatosDegradacion datos, CensoPueblo censo, EstadoPueblo e, int k, FotoPartida f, Dictionary<string, CasaCenso> casaDeSitio, List<string> muertos)
        {
            var dd = datos.Dia(k) ?? new DiaDatos { dia = k };
            var rng = Azar.De(e.semilla, k, "paso");
            float presion = Presion(datos, f);
            e.presion = presion;
            e.lema = Texto.De(dd.lema);
            e.nieblaDesde = dd.nieblaDesde;
            if (dd.ejercito && k >= datos.diaEjercito) e.ejercito = true;
            var cd = datos.cuerpos ?? new CuerposDatos();

            // a) El primer muerto del guion (evento valdara_cuerpo): el día que diga el rasgo de semilla.
            if (k == DiaPrimerMuerto(datos, f) && k >= cd.diaMinimo && !e.cuerpos.Exists(x => x.primero))
            {
                foreach (var q in Lista.De(cd.quien))
                {
                    if (q == null) continue;
                    if (!Lista.Vacia(q.dias) && !q.dias.Contains(k)) continue;
                    if (!f.CumpleTodas(q.condiciones)) continue;
                    var cc = censo.Resolver(q.lugar);
                    CasaPueblo casa = cc != null ? e.Casa(cc.id) : null;
                    if (casa != null && (casa.trasCordon || casa.Rango > EstadoCasa.Rango(EstadoCasa.Cuerpo))) casa = null;
                    if (casa == null) casa = PortalLibre(datos, censo, e, k, rng);
                    if (casa == null) break;
                    Subir(casa, EstadoCasa.Cuerpo, k, "primer_muerto:" + q.quien);
                    e.cuerpos.Add(new CuerpoPueblo { casa = casa.id, quien = q.quien, dia = k, primero = true });
                    if (f.Vecino(q.quien) != null)
                    {
                        muertos.Add(q.quien);
                        f = SinLos(f, muertos);
                    }
                    break;
                }
            }

            // a bis) Los sitios con nombre: la versión del día fija el estado de su casa.
            foreach (var s in Lista.De(datos.sitios))
            {
                CasaCenso c;
                if (s == null || !casaDeSitio.TryGetValue(s.id, out c)) continue;
                var v = VersionDe(s, k, f);
                if (v != null && !Texto.Vacio(v.casa)) Subir(e.Casa(c.id), v.casa, k, "sitio:" + s.id);
            }

            // b) Las casas caídas otros días siguen su camino: los monos blancos, luego el precinto.
            foreach (var c in e.casas)
                if (c.estado == EstadoCasa.Vaciando && c.diaEstado < k && Texto.Vacio(c.sitio)) Subir(c, EstadoCasa.Vaciada, k, c.motivo);

            if (k >= datos.diaEjercito && dd.sellos > 0)
            {
                var paraSello = Ordenadas(e, censo, c => Texto.Vacio(c.sitio) && !c.trasCordon && c.diaEstado < k
                    && (c.estado == EstadoCasa.Vaciada || (c.estado == EstadoCasa.Cuerpo && c.diaEstado <= k - 2)), "sello", k);
                for (int i = 0; i < paraSello.Count && i < dd.sellos; i++) Subir(paraSello[i], EstadoCasa.Precintada, k, "precinto");
            }

            int equipos = k >= datos.diaVaciado ? dd.equiposVertice : 0;
            if (equipos > 0)
            {
                // Primero donde hubo un cuerpo o se fue alguien; si sobran manos, casas cerradas (hay que tapar más de lo que se ve).
                var paraVaciar = Ordenadas(e, censo, c => Texto.Vacio(c.sitio) && !c.trasCordon && c.diaEstado < k
                    && (c.estado == EstadoCasa.Cuerpo || c.estado == EstadoCasa.Monte), "equipo", k);
                var cerradas = Ordenadas(e, censo, c => Texto.Vacio(c.sitio) && !c.trasCordon && c.estado == EstadoCasa.Cerrada && c.diaEstado < k, "equipo", k);
                paraVaciar.AddRange(cerradas);
                if (paraVaciar.Count == 0)
                    paraVaciar = Ordenadas(e, censo, c => Texto.Vacio(c.sitio) && !c.trasCordon && c.Rango == 0, "equipo", k);
                for (int i = 0; i < paraVaciar.Count && i < equipos; i++) Subir(paraVaciar[i], EstadoCasa.Vaciando, k, "equipo");
            }

            // d) Las casas sin nombre que caen hoy.
            var anonimas = new List<CasaPueblo>();
            foreach (var c in e.casas) if (Texto.Vacio(c.sitio)) anonimas.Add(c);
            int caidas = 0;
            foreach (var c in anonimas) if (c.Rango > 0) caidas++;
            int objetivo = (int)Math.Round((dd.caidasMin + (dd.caidasMax - dd.caidasMin) * presion) * anonimas.Count, MidpointRounding.AwayFromZero);
            int nuevas = Math.Max(0, objetivo - caidas);

            if (k >= cd.diaMinimo)
            {
                // Otros cuerpos de esa noche: más con infectados sueltos y con niebla; nunca más de los que el día admite.
                float esperados = cd.porNoche + cd.porInfectadoSuelto * f.EtapasSueltas() + cd.porNiebla * f.niebla;
                int otros = (int)Math.Floor(esperados) + (rng.NextDouble() < esperados - Math.Floor(esperados) ? 1 : 0);
                otros = Math.Min(otros, dd.cuerposOtros);
                otros = Math.Max(otros, dd.cuerposMin - e.CuerposVisibles());   // el día pide al menos estos a la vista
                for (int i = 0; i < otros && e.CuerposVisibles() < cd.maxVisibles; i++)
                {
                    var casa = PortalLibre(datos, censo, e, k, rng);
                    if (casa == null) break;
                    if (casa.Rango == 0) nuevas--;
                    Subir(casa, EstadoCasa.Cuerpo, k, "noche");
                    e.cuerpos.Add(new CuerpoPueblo { casa = casa.id, quien = "otro", dia = k });
                }
                // Casas cuyos dueños se han ido: la puerta abierta y la cena servida.
                int monte = dd.monteMax > 0 ? (int)Math.Round(dd.monteMax * Math.Min(1.0, 0.35 + presion * 0.5 + rng.NextDouble() * 0.4)) : 0;
                var paraMonte = Ordenadas(e, censo, c => Texto.Vacio(c.sitio) && !c.trasCordon && c.Rango <= 1, "monte", k);
                for (int i = 0; i < paraMonte.Count && i < monte; i++)
                {
                    if (paraMonte[i].Rango == 0) nuevas--;
                    Subir(paraMonte[i], EstadoCasa.Monte, k, "se_fue");
                }
            }

            var paraCerrar = Ordenadas(e, censo, c => Texto.Vacio(c.sitio) && c.Rango == 0, "cierre", 0);
            for (int i = 0; i < paraCerrar.Count && i < nuevas; i++) Subir(paraCerrar[i], EstadoCasa.Cerrada, k, "presion");

            // Tope de cuerpos a la vista: los más viejos se los llevaron de noche.
            while (e.CuerposVisibles() > cd.maxVisibles)
            {
                CasaPueblo vieja = null;
                foreach (var c in e.casas)
                    if (c.estado == EstadoCasa.Cuerpo && Texto.Vacio(c.sitio) && (vieja == null || c.diaEstado < vieja.diaEstado)) vieja = c;
                if (vieja == null) break;
                Subir(vieja, k >= datos.diaVaciado ? EstadoCasa.Vaciada : EstadoCasa.Cerrada, k, "se_lo_llevaron");
                if (vieja.estado == EstadoCasa.Cuerpo) break;
            }

            // e) El corte de la calle: avanza hacia la plaza, pero nunca deja detrás un sitio con nombre.
            foreach (var co in e.cordones)
            {
                var calle = datos.Calle(co.calle);
                if (calle == null) continue;
                if (dd.avanceCordonMax > 0f)
                {
                    float avance = dd.avanceCordonMin + (dd.avanceCordonMax - dd.avanceCordonMin) * (float)rng.NextDouble();
                    float minimo = calle.cordonMinimo;
                    foreach (var par in casaDeSitio)
                        if (par.Value.calle == co.calle) minimo = Math.Max(minimo, par.Value.distancia + 4f);
                    co.distancia = Math.Max(Math.Min(co.distancia, minimo), co.distancia - avance);
                }
                foreach (var cc in censo.casas)
                {
                    if (cc.calle != co.calle || cc.distancia <= co.distancia) continue;
                    var casa = e.Casa(cc.id);
                    if (casa.trasCordon) continue;
                    casa.trasCordon = true;
                    if (casa.Rango == 0 && k >= 2) Subir(casa, EstadoCasa.Cerrada, k, "tras_el_corte");
                }
            }

            // Todo cuerpo a la vista tiene su apunte (también el que pone la versión de un sitio: el portal de Maruja).
            foreach (var c in e.casas)
            {
                if (c.estado != EstadoCasa.Cuerpo || e.cuerpos.Exists(x => x.casa == c.id)) continue;
                e.cuerpos.Add(new CuerpoPueblo { casa = c.id, quien = Texto.Vacio(c.sitio) ? "otro" : c.sitio, dia = c.diaEstado, primero = !e.cuerpos.Exists(x => x.primero) });
            }

            // f) La humedad negra: sube desde el lado de la mina. No retrocede.
            foreach (var cc in censo.casas)
            {
                var casa = e.Casa(cc.id);
                float nivel = dd.humedad * cc.haciaMina * (0.35f + 0.65f * cc.lejos) + (float)Azar.Fijo(e.semilla, cc.id, "humedad") * 0.9f - 0.45f;
                int n = (int)Math.Round(nivel);
                n = n < 0 ? 0 : (n > 3 ? 3 : n);
                if (n > casa.humedad) casa.humedad = n;
            }
        }

        static int DiaPrimerMuerto(DatosDegradacion datos, FotoPartida f)
        {
            var cd = datos.cuerpos;
            if (cd == null) return 0;
            string valor = f.Rasgo(cd.rasgoPrimero);
            if (Texto.Vacio(valor))
            {
                var r = datos.Rasgo(cd.rasgoPrimero);
                if (r == null || Lista.Vacia(r.valores)) return 0;
                valor = Azar.PorPeso(r, f.semilla);
            }
            foreach (var p in Lista.De(cd.diaPorValor)) if (p != null && p.clave == valor) return p.valor;
            return 0;
        }

        /// <summary>La primera versión de un sitio que vale ese día con esa foto.</summary>
        public static VersionSitio VersionDe(SitioDatos s, int dia, FotoPartida f)
        {
            foreach (var v in Lista.De(s.versiones))
            {
                if (v == null) continue;
                if (!Lista.Vacia(v.dias) && !v.dias.Contains(dia)) continue;
                if (f != null && !f.CumpleTodas(v.condiciones)) continue;
                return v;
            }
            return null;
        }

        /// <summary>Sube una casa de estado. Nunca la baja: lo caído, caído está.</summary>
        static void Subir(CasaPueblo c, string estado, int dia, string motivo)
        {
            if (c == null || !EstadoCasa.Existe(estado)) return;
            int nuevo = EstadoCasa.Rango(estado);
            if (nuevo < c.Rango || (nuevo == c.Rango && c.estado == estado)) return;
            if (nuevo == c.Rango && nuevo != 0) return;   // cuerpo y monte comparten rango: no se cambia uno por otro
            if (c.diaCaida == 0 && nuevo > 0) c.diaCaida = dia;
            c.estado = estado;
            c.diaEstado = dia;
            c.motivo = motivo ?? "";
            c.variante = "";
        }

        /// <summary>
        /// Casas que cumplen un filtro, de la que antes cae a la que más aguanta. El orden es de la partida (semilla) y
        /// tira hacia la mina: la calle sur y los finales de calle caen antes; la plaza es lo último.
        /// </summary>
        static List<CasaPueblo> Ordenadas(EstadoPueblo e, CensoPueblo censo, Func<CasaPueblo, bool> filtro, string asunto, int dia)
        {
            var l = new List<CasaPueblo>();
            var nota = new Dictionary<string, double>();
            foreach (var c in e.casas)
            {
                if (!filtro(c)) continue;
                var cc = censo.Casa(c.id);
                double u = Azar.Fijo(e.semilla, c.id, asunto + (dia > 0 ? dia.ToString() : ""));
                double sesgo = cc != null ? 0.40 * cc.haciaMina * (0.4 + 0.6 * cc.lejos) + 0.12 * cc.lejos - (cc.calle == "plaza" ? 0.20 : 0.0) : 0.0;
                nota[c.id] = u - sesgo;
                l.Add(c);
            }
            l.Sort((a, b) =>
            {
                int r = nota[a.id].CompareTo(nota[b.id]);
                return r != 0 ? r : string.CompareOrdinal(a.id, b.id);
            });
            return l;
        }

        /// <summary>Un portal para un cuerpo: casa sin nombre, a este lado del corte, lejos de otro cuerpo y de cualquier luz viva.</summary>
        static CasaPueblo PortalLibre(DatosDegradacion datos, CensoPueblo censo, EstadoPueblo e, int dia, Random rng)
        {
            var cd = datos.cuerpos ?? new CuerposDatos();
            var candidatas = Ordenadas(e, censo, c => Texto.Vacio(c.sitio) && !c.trasCordon && c.Rango <= 1, "portal", dia);
            foreach (var c in candidatas)
            {
                var cc = censo.Casa(c.id);
                if (cc == null || cc.calle == "plaza") continue;   // la plaza es lo más abierto y lo más alumbrado
                if (CercaDeLuz(datos, cc)) continue;
                bool junto = false;
                foreach (var otra in e.casas)
                {
                    if (otra.estado != EstadoCasa.Cuerpo) continue;
                    var oc = censo.Casa(otra.id);
                    if (oc != null && CensoPueblo.Distancia(cc, oc) < cd.separacion) { junto = true; break; }
                }
                if (!junto) return c;
            }
            return null;
        }

        public static bool CercaDeLuz(DatosDegradacion datos, CasaCenso cc)
        {
            foreach (var l in Lista.De(datos.trazado.luces))
            {
                if (l == null) continue;
                float dx = cc.x - l.x, dz = cc.z - l.z;
                if (dx * dx + dz * dz < l.radio * l.radio) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ Lo que se ve hoy

        static void Cerrar(DatosDegradacion datos, CensoPueblo censo, EstadoPueblo e, FotoPartida hoy, Dictionary<string, CasaCenso> casaDeSitio)
        {
            var dd = datos.Dia(e.dia) ?? new DiaDatos { dia = e.dia };
            var t = datos.trazado;

            // Farolas y siluetas: un orden fijo por partida; cada día quedan menos farolas y se ven más siluetas.
            e.farolas = Primeros(e.semilla, "farola", 4, dd.farolasVivas);
            e.siluetas = Primeros(e.semilla, "silueta", 5, dd.siluetas);

            // Sitios con nombre: versión de hoy y dónde se para Daniel.
            foreach (var s in Lista.De(datos.sitios))
            {
                if (s == null) continue;
                var v = VersionDe(s, e.dia, hoy);
                var sp = new SitioPueblo { id = s.id, radio = s.radio, rotulo = Texto.De(s.rotulo) };
                CasaCenso cc = null;
                if (!Texto.Vacio(s.lugar.dinamico))
                {
                    // El sitio va donde hoy haya una casa en ese estado (el cuerpo, el equipo, la cena servida).
                    CasaPueblo elegida = null;
                    if (s.lugar.dinamico == EstadoCasa.Cuerpo)
                        foreach (var cu in e.cuerpos)
                        {
                            var c = e.Casa(cu.casa);
                            if (c != null && c.estado == EstadoCasa.Cuerpo && (elegida == null || cu.primero)) elegida = c;
                        }
                    else
                        foreach (var c in e.casas)
                            if (c.estado == s.lugar.dinamico && !c.trasCordon && Texto.Vacio(c.sitio) && (elegida == null || string.CompareOrdinal(c.id, elegida.id) < 0)) elegida = c;
                    if (elegida != null) cc = censo.Casa(elegida.id);
                    else if (s.lugar.x == 0f && s.lugar.z == 0f) sp.ausente = true;
                }
                else casaDeSitio.TryGetValue(s.id, out cc);

                if (cc != null)
                {
                    bool propia = Texto.Vacio(s.lugar.dinamico);
                    if (propia) sp.casa = cc.id;
                    sp.x = cc.x + cc.fx * 1.4f; sp.z = cc.z + cc.fz * 1.4f;
                    sp.mira = Rumbo(-cc.fx, -cc.fz);
                    if (!propia) { sp.x = cc.x + cc.fx * 2.2f; sp.z = cc.z + cc.fz * 2.2f; }
                }
                else { sp.x = s.lugar.x; sp.z = s.lugar.z; sp.mira = s.lugar.mira; }

                if (v == null || sp.ausente) { sp.abierto = false; sp.version = v != null ? Texto.De(v.id) : ""; }
                else
                {
                    sp.version = Texto.De(v.id);
                    sp.aTravesDe = Texto.De(v.aTravesDe);
                    sp.abierto = v.abierto && !Lista.Vacia(v.enganches);
                    sp.enganches = new List<EngancheDatos>(Lista.De(v.enganches));
                    var casa = Texto.Vacio(sp.casa) ? null : e.Casa(sp.casa);
                    if (casa != null && !Texto.Vacio(v.variante)) casa.variante = v.variante;
                }
                e.sitios.Add(sp);
            }

            // El sitio «acordonada» (y cualquiera sin casa en una calle con corte) se queda siempre delante del corte.
            foreach (var co in e.cordones)
            {
                var calle = datos.Calle(co.calle);
                if (calle == null) continue;
                float largo = DatosDegradacion.Largo(calle);
                float ux = (calle.x1 - calle.x0) / largo, uz = (calle.z1 - calle.z0) / largo;
                co.x = calle.x0 + ux * co.distancia; co.z = calle.z0 + uz * co.distancia;
                co.px = -ux; co.pz = -uz; co.ax = -uz; co.az = ux;
                var vc = ElegirVariante(datos, "cordon", e.dia, e.dia, hoy, co.calle, e.semilla, "cordon:" + co.calle, false);
                co.variante = vc != null ? vc.id : "";
                foreach (var sp in e.sitios)
                {
                    var sd = datos.Sitio(sp.id);
                    if (sd == null || !Texto.Vacio(sp.casa) || sd.lugar.cordon != co.calle) continue;
                    sp.x = co.x + co.px * 3.5f; sp.z = co.z + co.pz * 3.5f; sp.mira = Rumbo(-co.px, -co.pz);
                }
                if (vc != null) Piezas(datos, e, vc, "cordon:" + co.calle, co.x, co.z, co.ax, co.az, -co.px, -co.pz, 0, t.calleMedia);
            }

            // Casas: variante con la que se ve cada una y sus piezas.
            // Sitios que no son una casa (el surtidor, el bando, el perro…): las piezas de su versión, en su punto.
            foreach (var sp in e.sitios)
            {
                if (sp.ausente || !Texto.Vacio(sp.casa)) continue;
                var sd = datos.Sitio(sp.id);
                var ver = sd != null ? VersionDe(sd, e.dia, hoy) : null;
                var vs = ver != null && !Texto.Vacio(ver.variante) ? datos.Variante(ver.variante) : null;
                if (vs == null || !Texto.Vacio(sd.lugar.dinamico) || !Texto.Vacio(sd.lugar.cordon)) continue;
                float mx = (float)Math.Sin(sp.mira * Rad), mz = (float)Math.Cos(sp.mira * Rad);   // hacia donde mira Daniel
                // El sitio está 1,4 m delante de lo que se mira: las piezas se cuentan desde ahí, «fuera» hacia Daniel.
                Piezas(datos, e, vs, "sitio:" + sp.id, sp.x + mx * 1.4f, sp.z + mz * 1.4f, mz, -mx, -mx, -mz, 0, t.calleMedia);
            }

            foreach (var casa in e.casas)
            {
                if (casa.Rango == 0 && Texto.Vacio(casa.variante)) continue;
                var cc = censo.Casa(casa.id);
                if (cc == null) continue;
                VarianteDatos v = !Texto.Vacio(casa.variante) ? datos.Variante(casa.variante) : null;
                // Un cuerpo siempre se ve como cuerpo (tapado o dentro), aunque la casa sea un sitio con su propia variante.
                if (v != null && casa.estado == EstadoCasa.Cuerpo && (v.estado != EstadoCasa.Cuerpo || (!v.interior && CercaDeLuz(datos, cc)))) v = null;
                if (v == null)
                {
                    bool soloDentro = casa.estado == EstadoCasa.Cuerpo && CercaDeLuz(datos, cc);
                    v = ElegirVariante(datos, casa.estado, casa.diaEstado, e.dia, hoy, cc.calle, e.semilla, casa.id, soloDentro);
                }
                if (v == null) continue;
                casa.variante = v.id;
                casa.puertaGrados = v.puertaMin + (v.puertaMax - v.puertaMin) * (float)Azar.Fijo(e.semilla, casa.id, "puerta" + casa.estado);
                casa.sinLlamar = v.sinLlamar;
                casa.rotulo = Texto.De(v.rotulo);
                if (casa.trasCordon) continue;   // no se llega: no se gasta nada en ella
                Piezas(datos, e, v, "casa:" + casa.id, cc.x, cc.z, -cc.fz, cc.fx, cc.fx, cc.fz, e.dia - casa.diaEstado, t.calleMedia);
            }
        }

        static List<int> Primeros(int semilla, string asunto, int total, int cuantos)
        {
            var orden = new List<int>();
            for (int i = 0; i < total; i++) orden.Add(i);
            orden.Sort((a, b) => Azar.Fijo(semilla, asunto + a, "orden").CompareTo(Azar.Fijo(semilla, asunto + b, "orden")));
            var l = new List<int>();
            for (int i = 0; i < total && i < cuantos; i++) l.Add(orden[i]);
            l.Sort();
            return l;
        }

        /// <summary>Variante por peso entre las que valen. La elección es de la casa para toda la partida: la misma persiana mañana.</summary>
        static VarianteDatos ElegirVariante(DatosDegradacion datos, string estado, int diaEstado, int hoyDia, FotoPartida hoy, string calle, int semilla, string clave, bool soloInterior)
        {
            var validas = new List<VarianteDatos>();
            double total = 0;
            foreach (var v in Lista.De(datos.variantes))
            {
                if (v == null || v.estado != estado || v.peso <= 0f) continue;
                if (diaEstado < v.diaMin || diaEstado > v.diaMax) continue;
                if (soloInterior && !v.interior) continue;
                if (!Lista.Vacia(v.calles) && !v.calles.Contains(calle)) continue;
                if (hoy != null && !hoy.CumpleTodas(v.condiciones)) continue;
                validas.Add(v);
                total += v.peso;
            }
            if (validas.Count == 0) return soloInterior ? PrimeraInterior(datos, estado) : null;
            double r = Azar.Fijo(semilla, clave, "variante:" + estado) * total, suma = 0;
            foreach (var v in validas)
            {
                suma += v.peso;
                if (r < suma) return v;
            }
            return validas[validas.Count - 1];
        }

        static VarianteDatos PrimeraInterior(DatosDegradacion datos, string estado)
        {
            foreach (var v in Lista.De(datos.variantes)) if (v != null && v.estado == estado && v.interior) return v;
            return null;
        }

        /// <summary>
        /// Coloca las piezas de una variante. Origen (ox, oz); «lado» a lo largo de la fachada o del corte; «fuera» hacia
        /// la calle (en un corte, hacia fuera del pueblo).
        /// </summary>
        static void Piezas(DatosDegradacion datos, EstadoPueblo e, VarianteDatos v, string origen, float ox, float oz,
                           float ladoX, float ladoZ, float fueraX, float fueraZ, int diasEnEstado, float calleMedia)
        {
            int i = 0;
            foreach (var p in Lista.De(v.piezas))
            {
                i++;
                if (p == null) continue;
                if (p.trasDias > diasEnEstado) continue;
                string clave = origen + "/" + v.id + "/" + i;
                if (p.prob < 1f && Azar.Fijo(e.semilla, clave, "prob") >= p.prob) continue;
                int n = p.cantidadMin + (int)(Azar.Fijo(e.semilla, clave, "cantidad") * (p.cantidadMax - p.cantidadMin + 1));
                if (n > p.cantidadMax) n = p.cantidadMax;
                for (int j = 0; j < n; j++)
                {
                    string cj = clave + "#" + j;
                    float dx = p.dx + (j - (n - 1) * 0.5f) * p.paso + ((float)Azar.Fijo(e.semilla, cj, "x") * 2f - 1f) * p.azarPos;
                    float dz = p.dz + ((float)Azar.Fijo(e.semilla, cj, "z") * 2f - 1f) * p.azarPos;
                    // Lo de dentro se queda dentro y lo del umbral no se va a la calle, por mucho azar que haya.
                    if (p.lugar == "portal") dz = Math.Min(dz, -0.25f);
                    else if (p.lugar == "umbral") dz = Math.Max(0.05f, Math.Min(dz, 0.95f));
                    else if (p.lugar == "acera") dz = Math.Max(0.3f, Math.Min(dz, calleMedia - 0.9f));
                    float giro = Rumbo(fueraX, fueraZ) + p.giro + ((float)Azar.Fijo(e.semilla, cj, "giro") * 2f - 1f) * p.giroAzar;
                    e.elementos.Add(new ElementoPueblo
                    {
                        modelo = p.modelo, origen = origen, lugar = p.lugar,
                        x = ox + ladoX * dx + fueraX * dz, z = oz + ladoZ * dx + fueraZ * dz,
                        giro = Normaliza(giro), sonido = Texto.De(p.sonido), encima = p.encima, nota = Texto.De(p.nota)
                    });
                }
            }
        }

        /// <summary>Rumbo en grados como en Unity: 0 = +Z, 90 = +X.</summary>
        public static float Rumbo(float x, float z)
        {
            return Normaliza((float)(Math.Atan2(x, z) / Rad));
        }

        static float Normaliza(float g)
        {
            g %= 360f;
            return g < 0f ? g + 360f : g;
        }
    }
}
