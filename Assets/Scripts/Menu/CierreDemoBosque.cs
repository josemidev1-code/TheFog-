using System.Collections;
using TheFog.Menu;
using TheFog.Partida;
using UnityEngine;

namespace TheFog.Entorno
{
    /// <summary>
    /// Hilo menú: el cierre de la demo en el bosque (EVENTOS.md, grupo G, `demo_cierre`). Parte de BosqueJuego (clase
    /// parcial). Lo llama EnganchePartida.FinDias tras la madrugada del sábado, con la partida ya guardada y a negro:
    ///   tarjeta con lo que Daniel lleva encima → posdata de Sofía (si la hay) → la emisora: Varela → fundido a negro →
    ///   «Continuará.» → menú principal.
    /// Los textos son del guion (Resources/Menu/cierre.json); qué se enseña lo decide CierreDemo (núcleo, probado con .NET).
    /// Sin cierre.json, o si la partida terminó entera (lunes 16), sigue la tarjeta de siempre del hilo integración.
    /// </summary>
    public partial class BosqueJuego
    {
        public const string RecursoCierre = "Menu/cierre";

        /// <summary>Se está enseñando el cierre de la demo (para las pruebas).</summary>
        public bool EnCierreDeLaDemo { get; private set; }

        partial void CierreDeLaDemo(bool partidaTerminada, ref IEnumerator secuencia)
        {
            if (partidaTerminada || ServicioPartida.Estado == null) return;
            var ta = Resources.Load<TextAsset>(RecursoCierre);
            if (ta == null) return;
            DatosCierre d = null;
            try { d = JsonUtility.FromJson<DatosCierre>(ta.text); } catch (System.Exception ex) { Debug.LogWarning("[Menú] cierre.json no se puede leer: " + ex.Message); }
            if (d == null) return;
            foreach (string e in CierreDemo.Validar(d)) Debug.LogWarning("[Menú] cierre.json: " + e);
            secuencia = SecuenciaCierre(d);
        }

        IEnumerator SecuenciaCierre(DatosCierre d)
        {
            EnCierreDeLaDemo = true;
            TheFog.Sonido.DirectorMusica.PedirCierreDemo();     // Hilo música: «cierre_demo» bajo la tarjeta y Varela (si existe)
            var r = CierreDemo.Componer(d, ServicioPartida.Cumple);
            string fecha = flujo != null && pasoDias != null ? flujo.TituloDia(pasoDias.dia, "madrugada") : "";
            fase = Fase.Fin;                 // desde aquí, Update solo atiende la pausa
            ui.aviso = null; ui.accesos = false; ui.hora = null;
            ui.QuitarTarjeta();
            sonido.ApagarTodo(2f);
            sonido.Escena(BosqueSonido.Momento.Silencio, 3f);
            yield return Espera(1.5f);
            var p = PantallaCierre.Crear();

            // 1. Lo que Daniel lleva encima.
            if (r.lineas.Count > 0)
            {
                p.MostrarTarjeta(fecha, r.lineas, d.pieSeguir);
                while (!p.TomarSeguir()) yield return null;
            }

            // 2. La posdata de esta partida.
            if (r.HayPosdata)
            {
                sonido.Sonar(BosqueSonido.Efecto.Papel, 0.5f);
                p.MostrarPosdata(r.posdata, r.lineaCarta, d.pieSeguir);
                while (!p.TomarSeguir()) yield return null;
            }

            // 3. La emisora: una voz nueva, educada, que no es la del turno de noche.
            p.MostrarEmisora(d.origenEmisora, null);
            Vector3 radio = radioCasa != null ? radioCasa.transform.position : transform.position;
            sonido.Emisor("cierre_estatica", BosqueSonido.Bucle.EstaticaRadio, radio, 0.10f, 30f, 1.5f);
            yield return new WaitForSecondsRealtime(2.2f);
            p.MostrarEmisora(d.origenEmisora, r.varela);
            sonido.Emisor("cierre_voz", BosqueSonido.Bucle.VozRadio, radio, 0.35f, 30f, 0.1f);
            yield return new WaitForSecondsRealtime(Mathf.Clamp(1.5f + r.varela.Length * 0.06f, 4f, 8f));
            sonido.Apagar("cierre_voz", 0.2f);
            yield return new WaitForSecondsRealtime(1.6f);
            sonido.ApagarTodo(2.5f);
            yield return new WaitForSecondsRealtime(2.5f);

            // 4. Fundido a negro y «Continuará».
            TheFog.Sonido.DirectorSilencio.MusicaCierre(sonido);     // Hilo sonido: la única música del juego, en el cierre
            p.MostrarFinal(d.continuara, d.creditos, d.pieFinal);
            while (!p.TomarSeguir()) yield return null;
            Destroy(p.gameObject);
            if (Application.CanStreamedLevelBeLoaded(GestorGuardado.EscenaMenu)) GestorGuardado.IrAlMenu();
            else ui.Tarjeta(d.continuara, null, datosInt != null ? datosInt.T("fin_pie") : null);
        }
    }
}
