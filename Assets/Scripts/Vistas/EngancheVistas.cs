using System.Collections;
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
        }

        // ------------------------------------------------------------ Enganches (los llama el código compartido)

        /// <summary>Rótulo «[E] …» de un objeto durante los días; null = el de siempre.</summary>
        string RotuloVistas(Interactuable i)
        {
            if (i == null || fase != Fase.Dias) return null;
            if (i == ventana) { var d = CargadorVistas.Ventana; return d != null ? d.rotulo : null; }
            return null;
        }

        /// <summary>E sobre un objeto durante los días. true = lo atiende el hilo vistas y el objeto no hace lo suyo.</summary>
        bool UsarVistas(Interactuable i)
        {
            if (i == null || fase != Fase.Dias || bloqueado) return false;
            PrepararVistas();
            if (TransicionNegro.EnCurso || cruzandoPuerta) return true;
            if (i == puertaCasa && PuedeCruzarPuerta()) { StartCoroutine(CruzarPuerta()); return true; }
            if (VistaFog.Abierta) return true;
            if (i == ventana && CargadorVistas.Ventana != null) { MirarPorLaVentana(); return true; }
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

        void MirarPorLaVentana()
        {
            var d = CargadorVistas.Ventana;
            var ctx = ContextoJuego.Ahora();
            string clave = ctx.semilla + ":" + ctx.dia + ":" + ctx.hora;
            if (clave != vtnClave) { vtnClave = clave; vtnMiradas = 0; vtnFigura = null; }
            vtnMiradas++;
            var comp = CompositorVentana.Componer(d, ctx, vtnMiradas, vtnFigura, vtnLinea);
            vtnFigura = comp.figura;
            if (!string.IsNullOrEmpty(comp.linea)) vtnLinea = comp.linea;
            var p = new PeticionVista { titulo = d.titulo, fondo = comp.fondo, linea = comp.linea, pie = d.pie,
                                        bucle = "Audio/Real/viento_interior_bucle", volumenBucle = 0.22f };
            p.capas.AddRange(comp.capas);
            Debug.Log("[Vistas] Ventana (" + vtnMiradas + "ª mirada): " + comp.Firma());
            AbrirVista(p);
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
