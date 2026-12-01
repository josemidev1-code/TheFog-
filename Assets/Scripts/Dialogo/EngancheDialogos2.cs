using System;
using TheFog.Dialogo;
using TheFog.Integracion;
using TheFog.Partida;
using UnityEngine;

namespace TheFog.Entorno
{
    /// <summary>
    /// Hilo diálogos 2: lo que este hilo engancha en la partida por días del bosque. Es parte de BosqueJuego (clase
    /// parcial), como EngancheFred.cs y EnganchePartida.cs, para tocar lo mínimo de los archivos compartidos
    /// (EnganchePartida lleva cinco líneas marcadas que llaman aquí).
    ///
    /// · Cartas que son conversaciones. Una carta del motor con «dialogo» (Resources/Cartas/dlg_*.json) no se enseña en
    ///   papel: se juega la conversación de Resources/Dialogos/«dialogo».json sobre su imagen, sus efectos van al estado
    ///   por el contrato en el momento, y al acabar la carta se resuelve con su opción 0 (que no hace nada más). Así el
    ///   motor decide cuándo sale (fase, día, condiciones, obligatoria) y el simulador la ve como una carta normal.
    /// · MarcarDialogosEscritos: al empezar los días pone «bandera:dlg_«id»» por cada diálogo de este hilo que existe.
    ///   Las cartas antiguas que un diálogo sustituye (fred_julian_1, fred_julian_2, fred_valla, eco_salcedo_llamo) llevan
    ///   «!bandera:dlg_«id»» y dejan de salir; las cartas dlg_* llevan «bandera:dlg_«id»» y solo salen si existe su diálogo.
    ///   Sin el JSON del diálogo, todo sigue como antes.
    /// · La puerta de noche (D17 puerta_hablar): con la bombilla del porche encendida, «Hablar por la puerta» abre la
    ///   conversación de ese visitante (Resources/Dialogos/puerta_hablar_«vecino»), que cabe en una pregunta; al acabar
    ///   se vuelve a la puerta para decidir. Con la bombilla apagada no hay conversación (noche_mirilla).
    /// · La imagen del visitante en la mirilla: «mirilla_«vecino»», y su versión «_infectado» / «_infectada» si lo está.
    ///
    /// Contexto de estas conversaciones («contexto:«clave»»): infectado / expuesto (el visitante de la puerta),
    /// bajo_hoy (Daniel ha bajado hoy a Valdara), en_puerta (se habla a través de la puerta de noche), sin_motor.
    /// </summary>
    public partial class BosqueJuego
    {
        /// <summary>Diálogos de este hilo que sustituyen cartas antiguas o se enganchan desde Valdara.</summary>
        static readonly string[] Dialogos2Escritos = { "fred_julian", "fred_plan", "fred_valla", "salcedo_manana", "mara_llegada" };
        public const string PrefijoPuerta = "puerta_hablar_";

        DialogoReproductor dlg2;
        bool dlg2EnPuerta, habloEnPuerta;
        string dlg2Dialogo;

        /// <summary>Hay una conversación de este hilo en pantalla (Daniel quieto, el resto espera).</summary>
        public bool Dialogos2Activo { get { return dlg2 != null && dlg2.Activo; } }
        /// <summary>Lo que leen las pruebas: el último diálogo de este hilo que se ha empezado.</summary>
        public string Dialogos2Ultimo { get { return dlg2Dialogo; } }

        DialogoReproductor Dlg2
        {
            get
            {
                if (dlg2 != null) return dlg2;
                // En un objeto aparte: el reproductor del bosque escucha el final de Fred, y este no debe disparar aquello.
                var go = new GameObject("Dialogos2");
                go.transform.SetParent(transform, false);
                dlg2 = DialogoReproductor.Crear(go);
                dlg2.AlTerminar += AlTerminarDialogos2;
                dlg2.AlAmbiente += AlAmbienteDialogo;
                return dlg2;
            }
        }

        // ------------------------------------------------------------ Banderas de lo escrito

        /// <summary>bandera:dlg_«id» por cada diálogo escrito de este hilo y por cada carta dlg_* cuyo diálogo existe.</summary>
        void MarcarDialogosEscritos()
        {
            var e = ServicioPartida.Estado;
            if (e == null) return;
            foreach (string id in Dialogos2Escritos)
                if (Resources.Load<TextAsset>(DialogoDatos.Carpeta + id) != null) e.Aplicar("bandera:dlg_" + id);
            if (arranque == null || arranque.Catalogo == null) return;
            foreach (var c in arranque.Catalogo.cartas)
                if (c != null && !string.IsNullOrEmpty(c.dialogo) && Resources.Load<TextAsset>(DialogoDatos.Carpeta + c.dialogo) != null)
                    e.Aplicar("bandera:dlg_" + c.dialogo);
        }

        // ------------------------------------------------------------ Cartas que son conversaciones

        /// <summary>Si la carta trae «dialogo» y existe, lo empieza. false = enseñar la carta como siempre.</summary>
        bool JugarCartaComoDialogo(PasoDias p)
        {
            var c = p != null ? p.carta : null;
            if (c == null || string.IsNullOrEmpty(c.dialogo)) return false;
            var datos = DialogoDatos.Cargar(c.dialogo);
            if (datos == null) return false;
            if (!EmpezarDialogos2(datos, false)) return false;
            estadoDias = EstadoDias.Dialogo;
            tEstadoDias = Time.time;
            return true;
        }

        bool EmpezarDialogos2(DialogoDatos datos, bool enPuerta)
        {
            if (Dialogos2Activo) return false;
            if (monitor != null) CerrarMonitor();
            if (ui.Abierto != BosqueInterfaz.Modal.Ninguno) ui.Cerrar();
            QuitarMision();
            ui.aviso = null;
            dlg2EnPuerta = enPuerta;
            dlg2Dialogo = datos.id;
            if (walker != null) walker.congelado = true;
            return Dlg2.Empezar(datos, ContextoDialogos2);
        }

        /// <summary>Con la conversación ya terminada, la partida sigue. La llama ActualizarDias en el estado Dialogo.</summary>
        void AtenderDialogos2()
        {
            if (Dialogos2Activo) return;
            // Red: si algo dejó el estado así sin conversación, se sigue igual.
            if (dlg2EnPuerta) { VolverALaPuerta(); return; }
            ResolverCartaDialogo();
        }

        void AlTerminarDialogos2(DialogoResultado r)
        {
            if (r != null && r.cortado) Debug.LogWarning("[Diálogos 2] «" + r.dialogo + "» ha acabado sin rama.");
            if (fase != Fase.Dias || estadoDias != EstadoDias.Dialogo) return;
            if (dlg2EnPuerta) VolverALaPuerta();
            else ResolverCartaDialogo();
        }

        void ResolverCartaDialogo()
        {
            Seguro(() =>
            {
                // La carta que llevaba la conversación se resuelve con su opción 0: no hace nada más (los efectos ya los puso
                // el diálogo). Si su resultado trae texto, se dice como pensamiento.
                string r = flujo.Elegir(0);
                if (r == null) r = flujo.AgotarTiempo();
                if (!string.IsNullOrEmpty(r)) Decir(r, 4f);
            });
            TrasUnPaso();
        }

        // ------------------------------------------------------------ La puerta de noche (D17)

        /// <summary>Hablar por la puerta: una vez por visita, con la bombilla del porche encendida y si existe el diálogo.</summary>
        bool PuedeHablarEnLaPuerta(Visitante v)
        {
            if (habloEnPuerta || v == null || v.datos == null || flujo == null) return false;
            if (!flujo.Estado.Bandera("luz_porche")) return false;      // con la bombilla apagada no hay conversación
            return Resources.Load<TextAsset>(DialogoDatos.Carpeta + PrefijoPuerta + v.datos.id) != null;
        }

        void HablarEnLaPuerta()
        {
            var v = pasoDias != null ? pasoDias.visitante : null;
            if (v == null) return;
            var datos = DialogoDatos.Cargar(PrefijoPuerta + v.datos.id);
            if (datos == null) { RefrescarPuerta(); return; }
            habloEnPuerta = true;
            pantalla.Cerrar();
            if (!EmpezarDialogos2(datos, true)) { RefrescarPuerta(); return; }
            estadoDias = EstadoDias.Dialogo;
        }

        void VolverALaPuerta()
        {
            dlg2EnPuerta = false;
            estadoDias = EstadoDias.Puerta;
            miroMirilla = true;                       // ya le ha visto por el agujero mientras hablaba
            tGolpes = Time.time + datosInt.golpesEnPuertaCada * 0.5f;     // y enseguida vuelven a llamar
            RefrescarPuerta();
        }

        // ------------------------------------------------------------ Contexto e imagen

        bool ContextoDialogos2(string clave)
        {
            switch (clave)
            {
                case "sin_motor": return ServicioPartida.Estado == null;
                case "en_puerta": return dlg2EnPuerta;
                case "bajo_hoy": return cabBajoHoy;
                case "infectado":
                case "expuesto":
                    var v = pasoDias != null ? pasoDias.visitante : null;
                    return dlg2EnPuerta && v != null && v.estado != null && v.estado.estado == clave;
                default:
                    Debug.LogWarning("[Diálogos 2] Condición de contexto desconocida: " + clave);
                    return false;
            }
        }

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
