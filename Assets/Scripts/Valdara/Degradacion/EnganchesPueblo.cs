using System;
using System.Collections.Generic;
using TheFog.Dialogo;
using TheFog.Entorno;
using TheFog.Integracion;
using TheFog.Partida;
using TheFog.Puesto;
using UnityEngine;

namespace TheFog.Valdara.Degradacion
{
    /// <summary>
    /// Hilo degradación: el enganche de Valdara con el guion. Va junto a DirectorPueblo.
    ///
    /// Cuando Daniel llama a una puerta (PuertaLlamable.AlLlamar) o usa un punto de parada (E, de cerca y mirándolo), se
    /// busca el sitio, se elige con SelectorEnganche el primer diálogo o carta de su versión de HOY cuyas condiciones se
    /// cumplen EN ESTE MOMENTO (banderas, medidas, día, vecinos, contadores, el estado del pueblo…) y se lanza:
    ///   · diálogo → DialogoReproductor (Resources/Dialogos/&lt;id&gt;.json);
    ///   · carta   → PantallaPartida, y se resuelve con la baraja del motor (Resources/Cartas/&lt;id&gt;.json).
    /// Cada parada suma «cuenta:paradas_hoy+1»: los diálogos y las cartas de este hilo la cobran en su propio JSON (en la
    /// opción o el nodo que cuesta tiempo), y el campo «paradas» del enganche queda para lo que no la lleve dentro. Mientras dura, Daniel no se mueve. Lo que aún no está escrito se salta y se dice en la consola.
    ///
    /// A los diálogos se les pasa un contexto: «contexto:&lt;condición del pueblo&gt;» (ver CondicionPueblo), p. ej.
    /// «contexto:pueblo:dia==2», «contexto:sitio:vecino==precintada», «contexto:casa:cerrada», «contexto:veces>=1»;
    /// y «contexto:rasgo:&lt;id&gt;==&lt;valor&gt;» para los rasgos de semilla.
    /// </summary>
    public class EnganchesPueblo : MonoBehaviour
    {
        /// <summary>Se ha lanzado algo en un sitio (id del sitio y enganche).</summary>
        public static event Action<string, EngancheDatos> AlLanzar;
        /// <summary>Ha terminado un diálogo lanzado desde un sitio.</summary>
        public static event Action<string, EngancheDatos, DialogoResultado> AlTerminarDialogo;
        /// <summary>Ha terminado una carta lanzada desde un sitio (índice de la opción elegida).</summary>
        public static event Action<string, EngancheDatos, int> AlTerminarCarta;
        /// <summary>Daniel ha llamado a una puerta donde hoy no hay nada que lanzar (id de la puerta).</summary>
        public static event Action<string> AlLlamarSinRespuesta;

        [Tooltip("Hasta qué ángulo respecto a la mirada cuenta un punto de parada.")]
        public float anguloVista = 70f;

        DialogoReproductor reproductor;
        PantallaPartida pantalla;
        EntornoWalker andador;
        Camera camara;

        readonly Dictionary<string, int> veces = new Dictionary<string, int>();
        readonly HashSet<string> hechosHoy = new HashSet<string>();
        readonly List<PuntoParada> paradas = new List<PuntoParada>();
        bool rebuscar = true;
        int frameUso = -10;

        SitioPueblo sitioActual;
        EngancheDatos engancheActual;
        int vecesActual;
        CartaDatos carta;
        float tLimiteCarta;
        int opcionCarta = -1;

        /// <summary>Hay un diálogo o una carta en pantalla.</summary>
        public bool Activo { get { return carta != null || (reproductor != null && reproductor.Activo); } }

        void OnEnable()
        {
            PuertaLlamable.AlLlamar += AlLlamarPuerta;
            DirectorPueblo.AlCambiar += AlCambiarPueblo;
        }

        void OnDisable()
        {
            PuertaLlamable.AlLlamar -= AlLlamarPuerta;
            DirectorPueblo.AlCambiar -= AlCambiarPueblo;
            if (carta != null) CerrarCarta();
        }

        void AlCambiarPueblo(EstadoPueblo p)
        {
            veces.Clear();
            hechosHoy.Clear();
            rebuscar = true;
        }

        // ------------------------------------------------------------------ Entrada

        void Update()
        {
            if (carta != null) { ActualizarCarta(); return; }
            if (reproductor != null && reproductor.Activo) return;
            if (rebuscar)
            {
                paradas.Clear();
                paradas.AddRange(UnityEngine.Object.FindObjectsByType<PuntoParada>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
                rebuscar = false;
            }
            if (!PInput.Interact) return;
            var punto = ParadaALaVista();
            var pueblo = DirectorPueblo.Hoy;
            if (punto != null && pueblo != null) Usar(pueblo.Sitio(punto.sitio));
        }

        PuntoParada ParadaALaVista()
        {
            if (camara == null)
            {
                if (andador == null) andador = UnityEngine.Object.FindAnyObjectByType<EntornoWalker>();
                camara = andador != null && andador.cam != null ? andador.cam : Camera.main;
            }
            if (camara == null) return null;
            Vector3 ojo = camara.transform.position, mira = camara.transform.forward;
            mira.y = 0f;
            PuntoParada mejor = null;
            float mejorD = float.MaxValue;
            foreach (var p in paradas)
            {
                if (p == null) continue;
                Vector3 d = p.transform.position - ojo; d.y = 0f;
                float dist = d.magnitude;
                if (dist > p.radio || dist >= mejorD) continue;
                if (dist > 1.2f && mira.sqrMagnitude > 0.001f && Vector3.Angle(mira, d) > anguloVista) continue;
                mejor = p; mejorD = dist;
            }
            return mejor;
        }

        void OnGUI()
        {
            if (Activo) return;
            var punto = ParadaALaVista();
            var d = DirectorPueblo.Instancia;
            if (punto == null || d == null || d.Datos == null || string.IsNullOrEmpty(punto.rotulo)) return;
            var estilo = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Max(12, Screen.height / 36) };
            GUI.Label(new Rect(0f, Screen.height * 0.62f, Screen.width, Screen.height * 0.06f), d.Datos.T("tecla") + punto.rotulo, estilo);
        }

        void AlLlamarPuerta(PuertaLlamable puerta)
        {
            if (puerta == null || Activo) return;
            // Hilo vistas: llamar, esperar y la puerta que cede o no, en negro con sonido; lo de dentro llega después.
            if (TheFog.Vistas.TransicionNegro.EnCurso) return;
            if (TheFog.Vistas.TransicionNegro.Hay("casa_valdara"))
            {
                var hoy = DirectorPueblo.Hoy;
                var s0 = hoy != null ? hoy.SitioDeCasa(puerta.id) : null;
                int n0 = 0;
                if (s0 != null) veces.TryGetValue(s0.id, out n0);
                bool cede = s0 != null && !s0.ausente && SelectorEnganche.Elegir(s0, hoy, CumpleAhora, n0, hechosHoy, Existe) != null;
                Congelar(true);
                if (TheFog.Vistas.TransicionNegro.Empezar("casa_valdara", null, () => { Congelar(false); LlamarTrasNegro(puerta); }, null, false, cede ? "cede" : null)) return;
                Congelar(false);
            }
            LlamarTrasNegro(puerta);
        }

        /// <summary>Hilo vistas: lo que hacía AlLlamarPuerta, ahora al final del negro (o directamente si no hay transición).</summary>
        void LlamarTrasNegro(PuertaLlamable puerta)
        {
            if (puerta == null || Activo) return;
            var pueblo = DirectorPueblo.Hoy;
            if (pueblo == null) return;
            var sitio = pueblo.SitioDeCasa(puerta.id);
            if (sitio == null || !Usar(sitio))
            {
                var casa = pueblo.Casa(puerta.id);
                Debug.Log("[Valdara] Puerta «" + puerta.id + "» (" + (casa != null ? casa.estado : "?") + "): hoy no hay nada que lanzar aquí.");
                if (AlLlamarSinRespuesta != null) AlLlamarSinRespuesta(puerta.id);
            }
        }

        // ------------------------------------------------------------------ Elegir y lanzar

        /// <summary>Lanza lo que toque en ese sitio ahora. false si no hay nada (o ya hay algo en pantalla).</summary>
        public bool Usar(SitioPueblo sitio)
        {
            if (sitio == null || sitio.ausente || Activo || Time.frameCount == frameUso) return false;
            var pueblo = DirectorPueblo.Hoy;
            int n;
            veces.TryGetValue(sitio.id, out n);
            var g = SelectorEnganche.Elegir(sitio, pueblo, CumpleAhora, n, hechosHoy, Existe);
            if (g == null) return false;

            frameUso = Time.frameCount;
            sitioActual = sitio; engancheActual = g; vecesActual = n;
            bool lanzado = g.tipo == "dialogo" ? LanzarDialogo(g) : LanzarCarta(g);
            if (!lanzado) { sitioActual = null; engancheActual = null; return false; }

            veces[sitio.id] = n + 1;
            hechosHoy.Add(SelectorEnganche.Clave(sitio, g));
            // Guion: cada parada sube el contador de paradas del día (lo añade al motor el hilo caminos).
            for (int i = 0; i < g.paradas; i++) ServicioPartida.Aplicar("cuenta:paradas_hoy+1");
            Debug.Log("[Valdara] Sitio «" + sitio.id + "» (" + sitio.version + ", a través de: " + sitio.aTravesDe + ") → " + g.tipo + " «" + g.id + "»"
                      + (g.paradas > 0 ? " · " + g.paradas + " parada(s)" : ""));
            if (AlLanzar != null) AlLanzar(sitio.id, g);
            return true;
        }

        /// <summary>Condición del motor contestada ahora. Sin motor (escena suelta) contesta la foto de prueba del director.</summary>
        bool CumpleAhora(string condicion)
        {
            if (ServicioPartida.Estado != null) return ServicioPartida.Cumple(condicion);
            var d = DirectorPueblo.Instancia;
            return d != null && d.Foto != null && d.Foto.Cumple(condicion);
        }

        bool Existe(EngancheDatos g)
        {
            if (g.tipo == "dialogo") return Resources.Load<TextAsset>(DialogoDatos.Carpeta + g.id) != null;
            var c = BuscarCarta(g.id);
            if (c == null) return false;
            var motor = ArranquePartida.Motor;
            return !(motor != null && c.unaVez && motor.Estado.CartaVista(c.id));
        }

        void Congelar(bool si)
        {
            if (andador == null) andador = UnityEngine.Object.FindAnyObjectByType<EntornoWalker>();
            if (andador != null) andador.congelado = si;
        }

        // ------------------------------------------------------------------ Diálogos

        bool LanzarDialogo(EngancheDatos g)
        {
            if (reproductor == null)
            {
                reproductor = DialogoReproductor.Crear(gameObject);
                reproductor.AlTerminar += AlTerminar;
            }
            if (!reproductor.Empezar(g.id, Contexto)) return false;
            Congelar(true);
            return true;
        }

        /// <summary>«contexto:&lt;clave&gt;» de los diálogos: condiciones del pueblo, o «sin_motor».</summary>
        bool Contexto(string clave)
        {
            if (clave == "sin_motor") return ServicioPartida.Estado == null;
            // Rasgos de semilla, tal como los tiene la foto de hoy (manda el motor si ya los da; si no, la semilla).
            if (clave.StartsWith("rasgo:")) { var d = DirectorPueblo.Instancia; return d != null && d.Foto != null && d.Foto.Cumple(clave); }
            if (!CondicionPueblo.EsDelPueblo(clave)) return false;
            return CondicionPueblo.Cumple(clave, DirectorPueblo.Hoy, sitioActual != null ? sitioActual.casa : null, vecesActual);
        }

        void AlTerminar(DialogoResultado r)
        {
            Congelar(false);
            var s = sitioActual; var g = engancheActual;
            sitioActual = null; engancheActual = null;
            if (s == null || g == null) return;
            Debug.Log("[Valdara] Fin del diálogo «" + g.id + "»: " + (r != null && !r.cortado ? "rama «" + r.final + "»" : "cortado"));
            if (AlTerminarDialogo != null) AlTerminarDialogo(s.id, g, r);
        }

        // ------------------------------------------------------------------ Cartas

        static CartaDatos BuscarCarta(string id)
        {
            var motor = ArranquePartida.Motor;
            if (motor != null) return motor.Catalogo.Carta(id);
            // Sin motor (escena suelta): se lee la carta tal cual, para poder verla.
            var ta = Resources.Load<TextAsset>(CargadorPartida.CarpetaCartas + "/" + id);
            if (ta == null) return null;
            try { return JsonUtility.FromJson<CartaDatos>(ta.text); }
            catch (Exception) { return null; }
        }

        bool Todas(List<string> condiciones)
        {
            foreach (string c in Lista.De(condiciones)) if (!CumpleAhora(c)) return false;
            return true;
        }

        bool LanzarCarta(EngancheDatos g)
        {
            var c = BuscarCarta(g.id);
            var d = DirectorPueblo.Instancia;
            if (c == null || d == null || Lista.Vacia(c.opciones)) return false;
            var motor = ArranquePartida.Motor;
            if (motor != null) c = motor.Baraja.Efectiva(c);   // Hilo coordinación: carta ya resuelta según el estado (variantes de caminos)

            string texto;
            if (motor != null) texto = motor.Baraja.TextoDe(c);
            else
            {
                texto = Texto.De(c.texto);
                foreach (var m in Lista.De(c.matices)) if (m != null && !Texto.Vacio(m.texto) && Todas(m.condiciones)) texto += "\n\n" + m.texto;
            }
            var textos = new List<string>();
            var libres = new List<bool>();
            foreach (var o in c.opciones)
            {
                textos.Add(o.texto);
                libres.Add(motor != null ? motor.Baraja.OpcionDisponible(o) : Todas(o.condiciones));
            }
            if (pantalla == null) pantalla = PantallaPartida.Crear(gameObject);
            pantalla.PapelDeCarta(c.id, c.papel);     // Hilo interfaz: el papel según el origen de la carta
            pantalla.MostrarCarta(d.Datos.T("origen_carta"), c.titulo, texto, textos, libres, d.Datos.T("pie_opciones"), c.alucinacion, c.imagen);     // Hilo diálogos 2: imagen de la carta
            carta = c;
            opcionCarta = -1;
            tLimiteCarta = c.presionSegundos > 0f ? Time.time + c.presionSegundos : 0f;
            if (c.presionSegundos > 0f) pantalla.Tiempo(1f);
            Congelar(true);
            return true;
        }

        void ActualizarCarta()
        {
            pantalla.LeerEntrada();
            if (pantalla.EsperandoEleccion)
            {
                if (tLimiteCarta > 0f)
                {
                    float queda = (tLimiteCarta - Time.time) / Mathf.Max(0.01f, carta.presionSegundos);
                    pantalla.Tiempo(Mathf.Clamp01(queda));
                    if (queda <= 0f) { ResolverCarta(carta.opcionPorDefecto, true); return; }   // no elegir también es elegir
                }
                int e = pantalla.TomarEleccion();
                if (e >= 0) ResolverCarta(e, false);
                return;
            }
            if (pantalla.TomarSeguir()) CerrarCarta();
        }

        void ResolverCarta(int indice, bool forzar)
        {
            if (indice < 0 || indice >= carta.opciones.Count) { CerrarCarta(); return; }
            var d = DirectorPueblo.Instancia;
            var motor = ArranquePartida.Motor;
            string resultado;
            if (motor != null)
            {
                resultado = motor.Baraja.Resolver(carta, indice, forzar);
                if (resultado == null) return;   // la opción no está disponible: se sigue esperando
                // La carta queda vista para el motor, como si la hubiera sacado su baraja (no se repite si es de una vez).
                if (!motor.Estado.CartaVista(carta.id)) motor.Estado.cartasVistas.Add(carta.id);
            }
            else
            {
                var o = carta.opciones[indice];
                foreach (string ef in Lista.De(o.efectos)) ServicioPartida.Aplicar(ef);
                resultado = Texto.De(o.resultado);
            }
            opcionCarta = indice;
            tLimiteCarta = 0f;
            if (string.IsNullOrEmpty(resultado)) { CerrarCarta(); return; }
            pantalla.MostrarResultado(resultado, d != null && d.Datos != null ? d.Datos.T("pie_seguir") : "");
        }

        void CerrarCarta()
        {
            if (pantalla != null) pantalla.Cerrar();
            var s = sitioActual; var g = engancheActual; int o = opcionCarta;
            carta = null; sitioActual = null; engancheActual = null; opcionCarta = -1;
            Congelar(false);
            if (s != null && g != null && AlTerminarCarta != null) AlTerminarCarta(s.id, g, o);
        }
    }
}
