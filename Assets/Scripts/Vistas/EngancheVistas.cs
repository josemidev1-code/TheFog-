using System.Collections;
using TheFog.Dialogo;
using TheFog.Integracion;
using TheFog.Vistas;
using UnityEngine;

namespace TheFog.Entorno
{
    /// <summary>
    /// Hilo vistas: lo que el hilo engancha en el bosque durante los días. Es parte de BosqueJuego (clase parcial), como
    /// EngancheCabana.cs y EnganchePartida.cs, para tocar lo mínimo de los archivos compartidos.
    ///
    /// · Transiciones en negro con sonido (TransicionNegro): cruzar la puerta de la cabaña (Daniel aparece al otro lado),
    ///   dormir → despertar (la fase «mañana» del motor), y lo que siga a una carta (noche_generador → salir a arrancarlo).
    /// · Vistas 2D (VistaFog): la ventana, el calendario y la tele, en los pasos siguientes del hilo.
    /// Solo en los días (después del prólogo): el prólogo y su prueba automática no cambian.
    /// </summary>
    public partial class BosqueJuego
    {
        bool vistasPreparadas;
        bool cruzandoPuerta;

        /// <summary>Lo que ContextoJuego necesita del bosque: el puente de gramática de la cabaña y la corriente.</summary>
        void PrepararVistas()
        {
            if (vistasPreparadas) return;
            vistasPreparadas = true;
            ContextoJuego.Cumple = c => cabCartas != null ? cabCartas.Cumple(c) : TheFog.Partida.ServicioPartida.Cumple(c);
            ContextoJuego.HayCorriente = () => hayCorriente;
            Seguro(PonerCalendario);
        }

        Accionable calendarioPunto, espejoPunto;

        /// <summary>
        /// El calendario y el espejo no tienen modelo todavía: un punto sin malla (caja de colisión) con las coordenadas de
        /// la casa de su JSON, como las cosas del escritorio del hilo cabaña. Sin coordenadas, no se pone.
        /// </summary>
        void PonerCalendario()
        {
            var d = CargadorVistas.Calendario;
            // Hilo vistas 2: si ya cuelga el calendario de la cabaña (su modelo, con su Examinable), se usa ese.
            if (d != null && calendarioPunto == null && CalendarioModelo() == null) calendarioPunto = PonerPunto("calendario", d.local, d.caja, d.rotulo);
            var e = CargadorVistas.Espejo;
            if (e != null && espejoPunto == null) espejoPunto = PonerPunto("espejo", e.local, e.caja, e.rotulo);
        }

        Accionable PonerPunto(string clave, System.Collections.Generic.List<float> local, System.Collections.Generic.List<float> caja, string rotulo)
        {
            if (casa == null || local == null || local.Count != 3 || caja == null || caja.Count != 3) return null;
            var go = new GameObject("Vistas · " + clave);
            go.transform.SetParent(casa, false);
            go.transform.localPosition = new Vector3(local[0], local[1], local[2]);
            go.transform.localRotation = Quaternion.identity;
            var bc = go.AddComponent<BoxCollider>();          // sin malla: falta el modelo (lista del informe)
            bc.size = new Vector3(caja[0], caja[1], caja[2]);
            var a = go.AddComponent<Accionable>();
            a.clave = "vistas_" + clave;
            a.rotulo = rotulo;
            return a;
        }

        // ------------------------------------------------------------ Enganches (los llama el código compartido)

        /// <summary>Rótulo «[E] …» de un objeto durante los días; null = el de siempre.</summary>
        string RotuloVistas(Interactuable i)
        {
            if (i == null || fase != Fase.Dias) return null;     // Hilo vistas 2: en el prólogo, los rótulos de siempre
            PrepararVistas();
            if (EsCalendario(i)) { var dc = CargadorVistas.Calendario; return dc != null ? dc.rotulo : null; }
            if (i == ventana) { var d = CargadorVistas.Ventana; return d != null ? d.rotulo : null; }
            if (i == tele) { var d = CargadorVistas.Tele; return d != null ? d.rotulo : null; }
            var g = i as GeneradorBosque;
            if (g != null && g.enMarcha) { var d = CargadorVistas.Bidon; return d != null ? d.rotulo : null; }
            return null;
        }

        /// <summary>E sobre un objeto durante los días. true = lo atiende el hilo vistas y el objeto no hace lo suyo.</summary>
        bool UsarVistas(Interactuable i)
        {
            if (i == null || bloqueado) return false;
            PrepararVistas();
            if (fase != Fase.Dias) return UsarVistasPrologo(i);       // Hilo vistas 2: también en el prólogo
            if (TransicionNegro.EnCurso || cruzandoPuerta) return true;
            if (i == puertaCasa && PuedeCruzarPuerta()) { StartCoroutine(CruzarPuerta()); return true; }
            if (VistaFog.Abierta) return true;
            if (i == ventana && CargadorVistas.Ventana != null) { MirarPorLaVentana(); return true; }
            if (EsCalendario(i) && CargadorVistas.Calendario != null) { MirarElCalendario(); return true; }
            if (i == tele && CargadorVistas.Tele != null) { VerLaTele(); return true; }
            if (espejoPunto != null && i == espejoPunto) { VistaSimple(CargadorVistas.Espejo, "espejo"); return true; }
            var gen = i as GeneradorBosque;
            if (gen != null && gen.enMarcha && CargadorVistas.Bidon != null) { VistaSimple(CargadorVistas.Bidon, "bidon"); return true; }
            return false;
        }

        // ------------------------------------------------------------ Vistas 2D

        /// <summary>Abre una vista con Daniel quieto; al cerrarla vuelve a andar.</summary>
        void AbrirVista(PeticionVista p, System.Func<int, PeticionVista> girar = null)
        {
            bloqueado = true;
            QuitarAvisoVistas();
            VistaFog.Abrir(p, girar, () => { bloqueado = false; });
        }

        void QuitarAvisoVistas() { ui.aviso = null; mirando = null; }

        // ---- La ventana (apartado 2.1). Lo que recuerda entre miradas sobrevive a la vuelta del pueblo (estático).
        static string vtnClave;
        static int vtnMiradas;
        static bool? vtnFigura;
        static string vtnLinea;

        // ---- El espejo y el bidón (apartado 2.4)
        static readonly System.Collections.Generic.Dictionary<string, string> lineasSimples = new System.Collections.Generic.Dictionary<string, string>();

        void VistaSimple(DatosVistaSimple d, string nombre)
        {
            var ctx = ContextoJuego.Ahora();
            string antes;
            lineasSimples.TryGetValue(nombre, out antes);
            var comp = CompositorSimple.Componer(d, ctx, nombre, antes);
            if (!string.IsNullOrEmpty(comp.linea)) lineasSimples[nombre] = comp.linea;
            var p = new PeticionVista { titulo = d.titulo, fondo = comp.fondo, linea = comp.linea, pie = d.pie, bucle = d.bucle, volumenBucle = d.volumen };
            p.capas.AddRange(comp.capas);
            if (nombre == "bidon" && !RetratosFog.Existe(comp.fondo))
            {
                // Hilo vistas 2: sin imagen pintada, la boca del bidón con la gasolina real (4 = lleno).
                int gas;
                if (!ctx.numeros.TryGetValue("gasolina", out gas)) gas = 2;
                var t = PintorBidon.Pintar(gas / 4f, ctx.hora == "noche" || ctx.hora == "madrugada");
                p.imagen = t; p.propias.Add(t);
                p.capas.Clear();
            }
            AbrirVista(p);
        }

        // ---- La tele (apartado 2.3). El canal se queda donde lo dejó (también tras volver del pueblo).
        static int teleRuleta;

        void VerLaTele()
        {
            var d = CargadorVistas.Tele;
            if (d.ruleta == null || d.ruleta.Count == 0) return;
            teleRuleta = Mathf.Clamp(teleRuleta, 0, d.ruleta.Count - 1);
            var p = Tele(d, false);
            AbrirVista(p, paso =>
            {
                int n = d.ruleta.Count;
                teleRuleta = ((teleRuleta + paso) % n + n) % n;
                return Tele(d, true);
            });
        }

        PeticionVista Tele(DatosTele d, bool girando)
        {
            var ctx = ContextoJuego.Ahora();
            string canal = d.ruleta[teleRuleta];
            var prog = ProgramacionTele.Elegir(d, canal, ctx);
            var p = new PeticionVista { titulo = d.titulo, pie = d.pie, tubo = true, tele = true };     // Hilo vistas 2: tele = el mueble
            if (prog == null) TheFog.Sonido.MusicaMundo.Tele(null);     // Hilo música: sin programa, sin canción
            if (prog == null) { if (RetratosFog.Existe(d.nieve)) p.fondo = d.nieve; else p.imagenViva = () => PintorTele.Nieve(Time.unscaledTime); return p; }
            string img = ctx.Rellenar(prog.imagen);
            if (!RetratosFog.Existe(img) && !string.IsNullOrEmpty(prog.respaldo) && RetratosFog.Existe(ctx.Rellenar(prog.respaldo))) img = ctx.Rellenar(prog.respaldo);
            p.tubo = !prog.apagada;
            // Hilo vistas 2: si no hay imagen pintada, la pinta el juego (o la saca de una foto de la escena).
            if (RetratosFog.Existe(img)) p.fondo = img;
            else ImagenTeleGenerada(p, img, ctx.dia);
            p.pie = prog.apagada && !string.IsNullOrEmpty(d.pieApagada) ? d.pieApagada : d.pie;
            p.canal = prog.apagada ? null : d.Nombre(canal);
            float nieve = ProgramacionTele.Nieve(d, prog, ctx);
            if (nieve > 0f) { if (RetratosFog.Existe(d.nieve)) { p.capas.Add(d.nieve); p.alfas.Add(nieve); } else p.nieve = nieve; }
            p.rotulo = prog.rotuloDeCartas ? ProgramacionTele.Rotulo(d, ctx, MaticesCarta) : prog.rotulo;
            p.linea = prog.linea;
            p.bucle = prog.apagada ? null : prog.bucle;
            p.volumenBucle = prog.volumen;
            // Hilo música: la canción del programa (concurso, dibujos, película, himno) por el altavoz de la tele; la voz de fondo baja.
            if (TheFog.Sonido.MusicaMundo.Tele(prog.apagada ? null : prog.id)) p.volumenBucle *= TheFog.Sonido.MusicaMundo.FactorVozTele;
            if (girando) { p.golpe = d.golpeRuleta; p.volumenGolpe = 0.45f; }
            foreach (string e in prog.efectos) TheFog.Partida.ServicioPartida.Aplicar(e);
            Debug.Log("[Vistas] Tele: canal «" + canal + "», " + prog.id + " (" + img + ")" + (p.rotulo != null ? " · «" + p.rotulo + "»" : ""));
            return p;
        }

        /// <summary>Los matices de una carta del motor (para el rótulo de la noticia).</summary>
        System.Collections.Generic.IList<System.Collections.Generic.KeyValuePair<System.Collections.Generic.IList<string>, string>> MaticesCarta(string id)
        {
            var l = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<System.Collections.Generic.IList<string>, string>>();
            var cat = arranque != null ? arranque.Catalogo : null;
            var c = cat != null ? cat.Carta(id) : null;
            if (c == null || c.matices == null) return l;
            foreach (var m in c.matices)
                if (m != null) l.Add(new System.Collections.Generic.KeyValuePair<System.Collections.Generic.IList<string>, string>(m.condiciones, m.texto));
            return l;
        }

        // ---- El calendario (apartado 2.2)
        static string calLinea;

        void MirarElCalendario() { CalendarioVista(false, null); }     // Hilo vistas 2: con la hoja pintada si no hay imagen

        void MirarPorLaVentana()
        {
            var d = CargadorVistas.Ventana;
            var mundo = CargadorVistas.MundoVentana;
            var ctx = ContextoJuego.Ahora();
            int reloj = RelojMinutos();
            bool prologo = ctx.claves.Contains("prologo");
            // Sin motor (el prólogo) la franja sale del reloj; con motor, de la fase.
            if (prologo || ContextoJuego.Estado == null) ctx.hora = MundoVentana.Franja(MundoVentana.Minuto(1, null, reloj, true));
            // Josemi, 2/12/2026: de noche, por la ventana, siempre hay niebla.
            if ((ctx.hora == "noche" || ctx.hora == "madrugada") && ctx.niebla < 2) ctx.niebla = 2;
            MiradaVentana mv = null;
            if (mundo != null)
            {
                ctx.claves.Add("mundo_ventana");
                bool corriente = ctx.claves.Contains("corriente");
                if (corriente && (prologo || ctx.Cumple("bandera:luz_porche"))) ctx.claves.Add("luz_porche");
                int minuto = MundoVentana.Minuto(ctx.dia, ctx.hora, reloj, prologo);
                mv = MundoVentana.Mirar(mundo, ctx, minuto, MemoriaVentana());
                if (ContextoJuego.Estado != null) foreach (string e in mv.efectos) TheFog.Partida.ServicioPartida.Aplicar(e);
                if (!string.IsNullOrEmpty(mv.susto) && mv.hueco > 0f) TheFog.Sonido.Silencio.HuecoAntes(mv.hueco, "ventana");
            }
            string clave = ctx.semilla + ":" + ctx.dia + ":" + ctx.hora;
            if (clave != vtnClave) { vtnClave = clave; vtnMiradas = 0; vtnFigura = null; }
            vtnMiradas++;
            bool? figuraAntes = vtnFigura;
            var comp = CompositorVentana.Componer(d, ctx, vtnMiradas, vtnFigura, vtnLinea);
            vtnFigura = comp.figura;
            // Hilo vistas 2: si «Alguien» aparece o se va, antes se hace el hueco de silencio (director de silencio).
            // (Con el mundo de la ventana, «Alguien» no sale: ventana.json lo condiciona a «!contexto:mundo_ventana».)
            if ((comp.figura && figuraAntes != true) || comp.figuraIda)
                TheFog.Sonido.Silencio.HuecoAntes(2.5f, "ventana");
            if (mv != null)
            {
                // La línea del mundo manda salvo que la del guion pese más y no sea la que ya dijo la vez anterior.
                int pGuion = TheFog.Vistas.GanchosVentana.PrioridadDe(d, comp.linea);
                if (!string.IsNullOrEmpty(mv.linea) && (mv.prioridad >= pGuion || comp.linea == vtnLinea)) comp.linea = mv.linea;
            }
            else
            {
                // Hilo fauna: los animales del claro (FAUNA.md 3), solo en la foto real; su línea manda si pesa más.
                var fauna = TheFog.Vistas.GanchosVentana.Animales;
                if (fauna != null && !RetratosFog.Existe(comp.fondo))
                {
                    int prioridadFauna;
                    string lineaFauna = fauna.Preparar(ctx, vtnMiradas, comp.figura || comp.figuraIda, out prioridadFauna);
                    if (!string.IsNullOrEmpty(lineaFauna) && prioridadFauna > TheFog.Vistas.GanchosVentana.PrioridadDe(d, comp.linea)) comp.linea = lineaFauna;
                }
            }
            if (!string.IsNullOrEmpty(comp.linea)) vtnLinea = comp.linea;
            var capas = new System.Collections.Generic.List<string>(comp.capas);
            if (mv != null && mv.tipo == "tapiada")
            {
                // La ventana tapiada con tablas por fuera (m_tar_tablas, f_mad_grieta): solo se ven las tablas.
                capas.Clear();
                capas.Add("ventana_tablas");
            }
            else if (mv != null)
            {
                PiezasMundo(mundo, mv, capas, ctx.hora == "noche" || ctx.hora == "madrugada");
                if (mv.media) capas.Add("ventana_tablas_media");
            }
            var p = new PeticionVista { titulo = d.titulo, fondo = comp.fondo, linea = comp.linea, pie = d.pie,
                                        bucle = "Audio/Real/viento_interior_bucle", volumenBucle = 0.22f };
            if (mv != null && !string.IsNullOrEmpty(mv.susto)) { p.golpe = mv.susto; p.volumenGolpe = 0.9f; }
            // Hilo vistas 2: sin la imagen pintada, una foto real desde la ventana con las capas del guion encima.
            if (RetratosFog.Existe(comp.fondo)) p.capas.AddRange(capas);
            else { p.fondo = null; p.preparar = FotoVentana(p, capas, ctx.semilla + ctx.dia * 31); }
            Debug.Log("[Vistas] Ventana (" + vtnMiradas + "ª mirada): " + comp.Firma() + (mv != null ? " · mundo: " + mv.Firma() : ""));
            AbrirVista(p);
        }

        // ---- El mundo de la ventana (coordinador, 2/12/2026): memoria y piezas.
        static readonly System.Collections.Generic.Dictionary<string, int> memoriaPrologo = new System.Collections.Generic.Dictionary<string, int>();

        /// <summary>
        /// Dónde apunta el mundo de la ventana: los contadores de la partida (se guardan con ella). Sin motor (el prólogo),
        /// una memoria propia que pasa a la partida la primera vez que hay motor.
        /// </summary>
        static System.Collections.Generic.IDictionary<string, int> MemoriaVentana()
        {
            var e = ContextoJuego.Estado;
            if (e == null) return memoriaPrologo;
            if (memoriaPrologo.Count > 0)
            {
                foreach (var kv in memoriaPrologo) if (!e.contadores.ContainsKey(kv.Key)) e.contadores[kv.Key] = kv.Value;
                memoriaPrologo.Clear();
            }
            return e.contadores;
        }

        /// <summary>Minutos del reloj de la partida (el de arriba a la derecha).</summary>
        int RelojMinutos()
        {
            string h = HoraTexto();
            int hh = 0, mm = 0;
            if (!string.IsNullOrEmpty(h))
            {
                string[] t = h.Split(':');
                if (t.Length == 2) { int.TryParse(t[0], out hh); int.TryParse(t[1], out mm); }
            }
            return hh * 60 + mm;
        }

        /// <summary>
        /// Las piezas de lo que hay fuera, como capas (Resources/Retratos/vm_&lt;pieza&gt;_&lt;sitio&gt;, con «_noche» si la hay):
        /// de lejos a cerca, por debajo de la niebla; lo del cristal, encima de todo. Las que aún no están pintadas no se ponen.
        /// </summary>
        static void PiezasMundo(DatosMundoVentana d, MiradaVentana mv, System.Collections.Generic.List<string> capas, bool noche)
        {
            var piezas = new System.Collections.Generic.List<PiezaVisible>(mv.piezas);
            piezas.Sort((a, b) =>
            {
                var sa = d.Sitio(a.sitio); var sb = d.Sitio(b.sitio);
                return (sb != null ? sb.dist : 0f).CompareTo(sa != null ? sa.dist : 0f);
            });
            int niebla = capas.FindIndex(c => c != null && c.StartsWith("ventana_niebla_"));
            if (niebla < 0) niebla = capas.Count;
            foreach (var pz in piezas)
            {
                if (string.IsNullOrEmpty(pz.pieza)) continue;
                string nombre = "vm_" + pz.pieza + "_" + pz.sitio;
                if (noche && RetratosFog.Existe(nombre + "_noche")) nombre += "_noche";
                else if (!RetratosFog.Existe(nombre)) continue;
                if (pz.sitio == "cristal") capas.Add(nombre);
                else capas.Insert(niebla++, nombre);
            }
        }

        /// <summary>Dentro del fundido de una fase (ya en negro). La mañana es despertar: el negro de dormir.</summary>
        IEnumerator NegroFaseVistas(PasoDias p)
        {
            if (p == null || p.fase != "manana" || !TransicionNegro.Hay("dormir")) yield break;
            PrepararVistas();
            yield return TransicionNegro.Esperar("dormir", null, null, null, true);
            ui.negro = 1f;                       // la fase sigue en negro: la tarjeta del día y su fundido
        }

        /// <summary>Tras elegir en una carta del motor: si los datos dicen que sigue una transición, el negro tapa el resultado.</summary>
        void NegroTrasCartaVistas(string carta, int opcion)
        {
            var d = TransicionNegro.Datos;
            string id = d != null ? d.TrasCarta(carta, opcion) : null;
            if (string.IsNullOrEmpty(id)) return;
            PrepararVistas();
            TransicionNegro.Empezar(id);
        }

        // ------------------------------------------------------------ La puerta de la cabaña

        bool PuedeCruzarPuerta()
        {
            var d = TransicionNegro.Datos;
            if (d == null || !d.puertaCabana || puertaCasa == null || casa == null || walker == null) return false;
            if (puertaCasa.bloqueada || puertaCasa.EnMovimiento) return false;
            return TransicionNegro.Hay("cabana_salir") && TransicionNegro.Hay("cabana_entrar");
        }

        /// <summary>
        /// La puerta no se ve abrirse: negro, la mano en el picaporte, la bisagra, el porche, y Daniel ya está al otro lado
        /// con la puerta cerrada detrás. El jugador no sabe qué hay fuera hasta que vuelve la imagen.
        /// </summary>
        IEnumerator CruzarPuerta()
        {
            cruzandoPuerta = true;
            bloqueado = true;
            bool dentro = MundoBosque.DentroDeCasa(casa, transform.position);
            string id = dentro ? "cabana_salir" : "cabana_entrar";
            yield return TransicionNegro.Esperar(id, () => Seguro(() => PonerAlOtroLado(dentro)));
            bloqueado = false;
            cruzandoPuerta = false;
        }

        void PonerAlOtroLado(bool estabaDentro)
        {
            if (puertaCasa != null) puertaCasa.Poner(false);
            // Coordenadas de la casa: x hacia la puerta (LocalPuerta, x = 1,96). Dentro, a más de un paso de la hoja
            // (BienDentroDeCasa pide x < 0,75); fuera, en el porche, mirando al claro.
            float x = estabaDentro ? 3.1f : 0.45f;
            Vector3 alto = casa.TransformPoint(new Vector3(x, 2.2f, MundoBosque.LocalPuerta.z));
            Vector3 sitio = casa.TransformPoint(new Vector3(x, 0.15f, MundoBosque.LocalPuerta.z));
            RaycastHit hit;
            if (Physics.Raycast(alto, Vector3.down, out hit, 4.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                sitio = hit.point + Vector3.up * 0.05f;
            walker.Teleport(sitio);
            Vector3 mira = estabaDentro ? casa.TransformPoint(new Vector3(9f, 1.5f, 0f)) : casa.TransformPoint(new Vector3(-2f, 1.5f, 0f));
            walker.LookAtPoint(mira);
        }
    }
}
