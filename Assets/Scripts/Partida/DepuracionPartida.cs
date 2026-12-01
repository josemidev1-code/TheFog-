using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Partida
{
    /// <summary>
    /// Visualización MÍNIMA de depuración del motor de partida, con IMGUI. No es la interfaz del juego: sirve para jugar
    /// las cartas y la puerta en Play sin nada más. Se abre y se cierra con F9 (o marcando «visible»).
    /// Con el panel abierto: [Espacio] continuar, [1]–[4] elegir opción, [G] guardar, [L] cargar.
    /// Los textos de este panel son de depuración (no los ve el jugador), por eso están aquí y no en datos.
    /// </summary>
    public class DepuracionPartida : MonoBehaviour
    {
        public bool visible = true;
        [Tooltip("Suelta el ratón mientras el panel está abierto (el control en primera persona lo bloquea).")]
        public bool liberarRaton = true;
        public KeyCode teclaPanel = KeyCode.F9;

        MotorPartida motor;
        readonly List<string> registro = new List<string>();
        Vector2 scroll, scrollResumen;
        bool verOculto;
        GUIStyle estiloTexto, estiloTitulo;
        CursorLockMode bloqueoPrevio;
        bool cursorPrevio;

        void Update()
        {
            Cronometro();
            var m = ArranquePartida.Motor;
            if (m == motor) return;
            Desuscribir();
            motor = m;
            if (motor == null) return;
            motor.FaseEmpezada += AlEmpezarFase;
            motor.CartaResuelta += AlResolverCarta;
            motor.PuertaResuelta += AlResolverPuerta;
            motor.PartidaTerminada += AlTerminar;
            Anota("Motor conectado (semilla " + motor.Estado.Azar.Semilla + ")");
        }

        /// <summary>Presión de tiempo: la cuenta corre aquí (no en OnGUI, para no cambiar el estado entre Layout y Repaint).</summary>
        void Cronometro()
        {
            var c = motor != null ? motor.CartaActual : null;
            if (c == null || c.presionSegundos <= 0f) { cartaCronometrada = null; return; }
            if (cartaCronometrada != c) { cartaCronometrada = c; limite = Time.unscaledTime + c.presionSegundos; return; }
            if (Time.unscaledTime >= limite) { cartaCronometrada = null; motor.AgotarTiempo(); }
        }

        void OnDisable() { Desuscribir(); motor = null; }

        void Desuscribir()
        {
            if (motor == null) return;
            motor.FaseEmpezada -= AlEmpezarFase;
            motor.CartaResuelta -= AlResolverCarta;
            motor.PuertaResuelta -= AlResolverPuerta;
            motor.PartidaTerminada -= AlTerminar;
        }

        void AlEmpezarFase(int dia, string fase) { Anota("— Día " + dia + " · " + fase); }
        void AlResolverCarta(CartaDatos c, OpcionCarta o, string r) { Anota(c.id + " → " + o.texto); }
        void AlResolverPuerta(Visitante v, string t) { Anota("Puerta: " + v.datos.nombre + " → " + v.decision); }
        void AlTerminar() { Anota("FIN DE LA PARTIDA"); }

        void Anota(string s)
        {
            registro.Add(s);
            if (registro.Count > 40) registro.RemoveAt(0);
        }

        void Mostrar(bool v)
        {
            if (v == visible) return;
            visible = v;
            if (!liberarRaton) return;
            if (visible)
            {
                bloqueoPrevio = Cursor.lockState; cursorPrevio = Cursor.visible;
                Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            }
            else { Cursor.lockState = bloqueoPrevio; Cursor.visible = cursorPrevio; }
        }

        void Teclas()
        {
            Event ev = Event.current;
            if (ev == null || ev.type != EventType.KeyDown) return;
            if (ev.keyCode == teclaPanel) { Mostrar(!visible); ev.Use(); return; }
            if (!visible || motor == null) return;
            switch (ev.keyCode)
            {
                case KeyCode.Space: if (!motor.Esperando) motor.Continuar(); ev.Use(); break;
                case KeyCode.Alpha1: motor.ElegirOpcion(0); ev.Use(); break;
                case KeyCode.Alpha2: motor.ElegirOpcion(1); ev.Use(); break;
                case KeyCode.Alpha3: motor.ElegirOpcion(2); ev.Use(); break;
                case KeyCode.Alpha4: motor.ElegirOpcion(3); ev.Use(); break;
                case KeyCode.G: if (ArranquePartida.Instancia != null) ArranquePartida.Instancia.GuardarPartida(); ev.Use(); break;
                case KeyCode.L: if (ArranquePartida.Instancia != null) ArranquePartida.Instancia.CargarPartida(); ev.Use(); break;
            }
        }

        void OnGUI()
        {
            Teclas();
            if (!visible) return;
            if (estiloTexto == null)
            {
                estiloTexto = new GUIStyle(GUI.skin.label) { wordWrap = true, richText = false, fontSize = 13 };
                estiloTitulo = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 15, wordWrap = true };
            }
            float ancho = Mathf.Min(520f, Screen.width * 0.45f);
            GUILayout.BeginArea(new Rect(Screen.width - ancho - 10f, 10f, ancho, Screen.height - 20f), GUI.skin.box);
            if (motor == null)
            {
                GUILayout.Label("Motor de partida: no hay ArranquePartida en la escena.", estiloTexto);
                GUILayout.EndArea();
                return;
            }
            var e = motor.Estado;
            GUILayout.Label("MOTOR DE PARTIDA · día " + e.dia + " · " + e.fase + " · niebla " + e.niebla + (motor.Terminada ? " · FIN" : ""), estiloTitulo);
            GUILayout.Label(Recursos(e), estiloTexto);

            scroll = GUILayout.BeginScrollView(scroll);
            if (motor.CartaActual != null) DibujaCarta(motor.CartaActual);
            else if (motor.VisitanteActual != null) DibujaVisitante(motor.VisitanteActual);
            else
            {
                if (!string.IsNullOrEmpty(motor.UltimoTexto)) GUILayout.Label(motor.UltimoTexto, estiloTexto);
                if (e.fase == "madrugada" && motor.InformeMadrugada != null)
                    foreach (string l in motor.InformeMadrugada) GUILayout.Label("· " + l, estiloTexto);
                if (!motor.Terminada && GUILayout.Button(motor.Empezada ? "Continuar [Espacio]" : "Empezar")) { if (motor.Empezada) motor.Continuar(); else motor.Empezar(); }
            }

            GUILayout.Space(8f);
            verOculto = GUILayout.Toggle(verOculto, "Ver estado oculto (medidas, vecinos, banderas)");
            if (verOculto)
            {
                scrollResumen = GUILayout.BeginScrollView(scrollResumen, GUILayout.Height(170f));
                GUILayout.Label(motor.Resumen(), estiloTexto);
                GUILayout.EndScrollView();
            }
            GUILayout.Label("Registro:", estiloTitulo);
            for (int i = Mathf.Max(0, registro.Count - 8); i < registro.Count; i++) GUILayout.Label(registro[i], estiloTexto);
            GUILayout.EndScrollView();

            var arranque = ArranquePartida.Instancia;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Guardar [G]") && arranque != null) arranque.GuardarPartida();
            if (GUILayout.Button("Cargar [L]") && arranque != null) arranque.CargarPartida();
            if (GUILayout.Button("Nueva") && arranque != null) { registro.Clear(); arranque.NuevaPartida(0); }
            if (GUILayout.Button("Saltar fase") && !motor.Terminada) motor.SaltarFase();
            GUILayout.EndHorizontal();
            if (arranque != null && !string.IsNullOrEmpty(arranque.UltimoError)) GUILayout.Label("Error: " + arranque.UltimoError, estiloTexto);
            GUILayout.EndArea();
        }

        static string Recursos(EstadoPartida e)
        {
            var sb = new System.Text.StringBuilder();
            foreach (string r in Gramatica.Recursos) sb.Append(r).Append(' ').Append(e.Recurso(r)).Append("   ");
            sb.Append("dentro ").Append(e.Ocupantes()).Append(" (libres ").Append(e.PlazasLibres()).Append(')');
            return sb.ToString();
        }

        CartaDatos cartaCronometrada;
        float limite;

        void DibujaCarta(CartaDatos c)
        {
            GUILayout.Label("[" + c.tipo + " · " + c.tipoDecision + (c.alucinacion ? " · ALUCINACIÓN" : "") + "] " + c.titulo + "   (" + c.id + ")", estiloTitulo);
            if (!string.IsNullOrEmpty(c.ambiente)) GUILayout.Label("Ambiente: " + c.ambiente, estiloTexto);
            if (!string.IsNullOrEmpty(c.sonido)) GUILayout.Label("Sonido: " + c.sonido, estiloTexto);
            GUILayout.Label(motor.CartaActualTexto, estiloTexto);
            if (c.presionSegundos > 0f)
            {
                float queda = cartaCronometrada == c ? limite - Time.unscaledTime : c.presionSegundos;
                GUILayout.Label("Tiempo: " + Mathf.Max(0f, queda).ToString("0") + " s", estiloTitulo);
            }
            for (int i = 0; i < c.opciones.Count; i++)
            {
                var o = c.opciones[i];
                bool ok = motor.Baraja.OpcionDisponible(o);
                GUI.enabled = ok;
                if (GUILayout.Button((i + 1) + ". " + o.texto)) motor.ElegirOpcion(i);
                GUI.enabled = true;
            }
        }

        void DibujaVisitante(Visitante v)
        {
            GUILayout.Label("[puerta] " + v.datos.nombre, estiloTitulo);
            GUILayout.Label(v.datos.llegada, estiloTexto);
            if (v.senales.Count == 0) GUILayout.Label(v.datos.sinSenales, estiloTexto);
            for (int i = 0; i < v.senales.Count; i++)
            {
                var s = v.senales[i];
                GUILayout.Label("· " + s.texto, estiloTexto);
                if (v.comprobadas.Contains(i)) continue;
                GUI.enabled = motor.Puerta.PuedeComprobar(v, i);
                string coste = s.comprobar != null && s.comprobar.coste != null ? string.Join(", ", s.comprobar.coste.ToArray()) : "";
                if (GUILayout.Button("   " + (s.comprobar != null ? s.comprobar.metodo : "?") + "  (" + coste + ")")) motor.Comprobar(i);
                GUI.enabled = true;
            }
            foreach (string h in v.hallazgos) GUILayout.Label("> " + h, estiloTexto);
            GUILayout.BeginHorizontal();
            GUI.enabled = motor.Puerta.PuedeAbrir(v);
            if (GUILayout.Button("Abrir")) motor.Abrir();
            GUI.enabled = motor.Puerta.PuedeDarManta(v);
            if (GUILayout.Button("Manta sin abrir")) motor.DarManta();
            GUI.enabled = true;
            if (GUILayout.Button("No abrir")) motor.NoAbrir();
            GUILayout.EndHorizontal();
        }
    }
}
