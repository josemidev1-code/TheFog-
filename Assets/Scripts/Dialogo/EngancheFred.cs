using System.Collections;
using TheFog.Dialogo;
using UnityEngine;

namespace TheFog.Entorno
{
    /// <summary>
    /// Hilo diálogos: la conversación con Fred en el porche, enganchada al final de la primera entrega.
    /// Con Fred esperando, al ir a abrir (PuertaBloqueada) arranca Resources/Dialogos/fred_porche.json en lugar de la
    /// tarjeta final. Mientras dura, Daniel no se mueve ni usa nada (BosqueJuego.Update). Al acabar cualquier rama:
    /// fundido a negro, la anotación del diario de esa rama (se enseña la página) y la tarjeta final de esa rama.
    /// Si falta el JSON, todo sigue como antes (tarjeta de siempre).
    /// Es parte de BosqueJuego (clase parcial) para tocar lo mínimo de BosqueJuego.cs y BosqueJuegoFases.cs.
    /// Canon de Fred (propuesta pendiente de Josemi): ex minero, cojo desde 1979, busca a su hijo Julián.
    /// Acciones que entiende: cerrojo, abrir_puerta, cerrar_puerta, ventana, golpes, negro, ocultar_fred.
    /// </summary>
    public partial class BosqueJuego
    {
        public const string DialogoFred = "fred_porche";

        DialogoReproductor dialogo;
        bool conversando, cerrandoConversacion;
        float tConversacion;
        string ramaFred;

        /// <summary>Hay una conversación en marcha (o su cierre: diario y tarjeta). Daniel no se mueve.</summary>
        public bool Conversando { get { return conversando; } }
        public DialogoReproductor Dialogo { get { return dialogo; } }
        /// <summary>Rama elegida con Fred («abrir», «manta», «rechazado», «silencio»); null hasta que acaba la conversación.</summary>
        public string RamaFred { get { return ramaFred; } }

        /// <summary>Empieza la conversación con Fred. false si no se puede (falta el JSON): entonces sigue el final de siempre.</summary>
        bool HablarConFred()
        {
            if (conversando) return true;
            if (finalizando) return false;
            DialogoDatos datos = DialogoDatos.Cargar(DialogoFred);
            if (datos == null) return false;
            if (dialogo == null) dialogo = DialogoReproductor.Crear(gameObject);
            dialogo.AlAccion -= AlAccionDialogo;
            dialogo.AlAccion += AlAccionDialogo;
            dialogo.AlAmbiente -= AlAmbienteDialogo;
            dialogo.AlAmbiente += AlAmbienteDialogo;
            dialogo.AlTerminar -= AlTerminarDialogo;
            dialogo.AlTerminar += AlTerminarDialogo;
            if (monitor != null) CerrarMonitor();
            if (ui.Abierto != BosqueInterfaz.Modal.Ninguno) ui.Cerrar();
            conversando = true; cerrandoConversacion = false;
            tConversacion = Time.time;
            QuitarMision();
            ui.aviso = null;
            if (walker != null) walker.congelado = true;
            if (!dialogo.Empezar(datos, ContextoDialogo))
            {
                conversando = false;
                return false;
            }
            return true;
        }

        /// <summary>Las condiciones «contexto:…» de los diálogos del bosque.</summary>
        bool ContextoDialogo(string clave)
        {
            switch (clave)
            {
                case "vio_pista": return observoPista;          // se fijó en la figura de la cámara 03
                case "camino_visto": return caminoComprobado;
                case "hay_corriente": return hayCorriente;
                default:
                    Debug.LogWarning("[Bosque] Condición de contexto desconocida en un diálogo: " + clave);
                    return false;
            }
        }

        /// <summary>Lo que piden los nodos con «accion». Cada una con su guarda: una que falle no corta la conversación.</summary>
        void AlAccionDialogo(string accion)
        {
            switch (accion)
            {
                case "cerrojo":
                    sonido.Sonar(BosqueSonido.Efecto.Interruptor, 0.6f);
                    break;
                case "abrir_puerta":
                    Seguro(() => { if (puertaCasa != null) { puertaCasa.bloqueada = false; puertaCasa.abierta = true; } });
                    sonido.SonarEn(BosqueSonido.Efecto.PuertaAbrir, posPuerta, 0.8f, 20f);
                    break;
                case "cerrar_puerta":
                    Seguro(CerrarPorDentro);
                    break;
                case "ventana":
                    Vector3 donde = posPuerta;
                    Seguro(() => { if (ventana != null) donde = ventana.transform.position; });
                    sonido.SonarEn(BosqueSonido.Efecto.PuertaAbrir, donde, 0.4f, 15f);
                    break;
                case "golpes":                                   // los mismos dos golpes de antes, otra vez
                    StartCoroutine(DosGolpes());
                    break;
                case "negro":
                    StartCoroutine(Fundido(Mathf.Clamp01(ui.negro), 1f, 1.5f));
                    break;
                case "ocultar_fred":
                    Seguro(() => { if (fred != null) fred.gameObject.SetActive(false); });
                    break;
                default:
                    Debug.LogWarning("[Bosque] Acción de diálogo desconocida: " + accion);
                    break;
            }
        }

        /// <summary>
        /// Ambiente de las líneas. De momento solo suena lo que ya existe (el golpe en la hoja); respiracion, tarareo,
        /// ropa_humeda, niebla_rendija, pasos_cojos y silencio_largo quedan para la capa de sonido (BosqueSonido no
        /// tiene esos sonidos todavía) y se apuntan en la consola del editor para poder revisarlos.
        /// </summary>
        void AlAmbienteDialogo(string ambiente)
        {
            if (ambiente == "golpe") { sonido.SonarEn(BosqueSonido.Efecto.GolpePuerta, posPuerta, 0.8f, 40f); return; }
            if (Application.isEditor) Debug.Log("[Bosque] Ambiente de diálogo sin sonido todavía: " + ambiente);
        }

        IEnumerator DosGolpes()
        {
            sonido.SonarEn(BosqueSonido.Efecto.GolpePuerta, posPuerta, 1f, 40f);
            yield return Espera(0.45f);
            sonido.SonarEn(BosqueSonido.Efecto.GolpePuerta, posPuerta, 1f, 40f);
        }

        void AlTerminarDialogo(DialogoResultado r)
        {
            if (cerrandoConversacion) return;
            cerrandoConversacion = true;
            StartCoroutine(TrasHablarConFred(r));
        }

        /// <summary>Negro, la página del diario de la rama (hasta que la cierre, o 45 s) y la tarjeta final de la rama.</summary>
        IEnumerator TrasHablarConFred(DialogoResultado r)
        {
            ramaFred = r != null ? r.final : null;
            if (r == null || r.cortado) Debug.LogWarning("[Bosque] La conversación con Fred ha acabado sin rama: tarjeta de siempre.");
            yield return Espera(1.2f);
            if (ui.negro < 0.99f) yield return Fundido(Mathf.Clamp01(ui.negro), 1f, 1.5f);

            int pagina = -1;
            Seguro(() => pagina = AnotarRama(r));
            if (pagina >= 0)
            {
                yield return Espera(0.8f);
                bool cerrado = false;
                Seguro(() =>
                {
                    ui.negro = 0f;           // el diario lleva su velo; el negro lo taparía
                    ui.AbrirDiario(diario, pagina, AlPasarPagina, () => cerrado = true);
                });
                for (float t = 0f; t < 45f && !cerrado && ui.Abierto == BosqueInterfaz.Modal.Diario; t += Time.deltaTime) yield return null;
                if (ui.Abierto != BosqueInterfaz.Modal.Ninguno) ui.Cerrar();
                ui.negro = 1f;
                yield return Espera(0.6f);
            }

            // Final() marca «finalizando» antes de su primera espera: el final por tiempo ya no puede colarse.
            StartCoroutine(Final(r != null && !r.cortado ? r : null));
            conversando = false;
        }

        /// <summary>Añade la entrada del diario de la rama. Devuelve su página, o -1 si no hay.</summary>
        int AnotarRama(DialogoResultado r)
        {
            if (r == null || r.cortado || r.anotacion == null || r.anotacion.Vacia) return -1;
            int antes = diario.Count;
            NuevaEntrada(new[] { r.anotacion.fecha ?? string.Empty, r.anotacion.texto });
            return diario.Count > antes ? diario.Count - 1 : -1;
        }

        /// <summary>Red: si la conversación se queda colgada (o su cierre muere), se pasa al final de siempre.</summary>
        void VigilarConversacion()
        {
            if (!conversando || finalizando) return;
            float t = Time.time - tConversacion;
            bool colgada = !cerrandoConversacion && (dialogo == null || !dialogo.Activo) && t > 3f;
            if (colgada || t > 900f)
            {
                Debug.LogWarning("[Bosque] La conversación con Fred se ha quedado colgada: se pasa al final.");
                if (dialogo != null && dialogo.Activo) { cerrandoConversacion = true; dialogo.Cortar(); }
                conversando = false;
                StartCoroutine(Final());
            }
        }

        // ---- Textos de la tarjeta final: los de la rama si los trae; si no, los de siempre (BosqueGuion).

        static string TituloFinal(DialogoResultado r)
        {
            return r != null && r.tarjeta != null && !string.IsNullOrEmpty(r.tarjeta.titulo) ? r.tarjeta.titulo : BosqueGuion.FinTitulo;
        }

        static string CuerpoFinal(DialogoResultado r, string hora)
        {
            if (r != null && r.tarjeta != null && !string.IsNullOrEmpty(r.tarjeta.cuerpo)) return r.tarjeta.cuerpo.Replace("{hora}", hora);
            return string.Format(BosqueGuion.FinCuerpo, hora);
        }

        static string PieFinal(DialogoResultado r)
        {
            return r != null && r.tarjeta != null && !string.IsNullOrEmpty(r.tarjeta.pie) ? r.tarjeta.pie : BosqueGuion.FinPie;
        }
    }
}
