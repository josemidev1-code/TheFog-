using System;
using System.Collections.Generic;
using TheFog.Partida;
using TheFog.Puesto;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheFog.Dialogo
{
    /// <summary>Lo que necesita el reproductor para enseñar una conversación. DialogoPantalla es la de serie.</summary>
    public interface IDialogoVista
    {
        /// <summary>pensamiento = línea de Daniel sin caja. origen vacío = sin etiqueta.</summary>
        void MostrarLinea(string hablante, string texto, string origen, bool pensamiento, float segundos);
        void QuitarLinea();
        /// <summary>textos en orden; marcada = la resaltada; pie = teclas (de los datos).</summary>
        void MostrarOpciones(IList<string> textos, int marcada, string pie);
        void QuitarOpciones();
        /// <summary>Opciones con tiempo: fracción que queda (1 → 0). Negativo = sin tiempo.</summary>
        void TiempoOpciones(float queda);
    }

    /// <summary>
    /// Hilo diálogos 2: una vista que además sabe enseñar la imagen 2D estática del diálogo (guion maestro, apartado 6).
    /// Es aparte de IDialogoVista para no romper otras vistas: si la vista no la implementa, la imagen no se enseña.
    /// </summary>
    public interface IDialogoVistaImagen
    {
        /// <summary>Pone (o cambia) la imagen. id = Resources/Retratos/«id»; lugar = nombre del sitio para la tarjeta
        /// oscura si falta el archivo. La primera vez entra desde negro; las siguientes, con fundido cruzado.</summary>
        void PonerImagen(string id, string lugar);
        /// <summary>Fin de la conversación: la imagen se va a negro y vuelve el mundo.</summary>
        void QuitarImagen();
    }

    /// <summary>Cómo acabó una conversación.</summary>
    public class DialogoResultado
    {
        public string dialogo;
        /// <summary>Id de la rama («abrir», «manta», «rechazado»…); null si se cortó antes de llegar a un final.</summary>
        public string final;
        public DialogoAnotacion anotacion;
        public DialogoTarjeta tarjeta;
        public bool cortado;
        public readonly List<string> efectos = new List<string>();
        public readonly List<string> elecciones = new List<string>();
    }

    /// <summary>
    /// Reproduce una conversación de Resources/Dialogos/: dice cada línea, ofrece las opciones cuyas condiciones se cumplen,
    /// aplica los efectos con ServicioPartida y avisa al terminar. No mueve a nadie ni sabe nada de la escena: quien abre la
    /// conversación escucha AlAccion y AlTerminar, y es quien deja quieto a Daniel mientras Activo.
    /// Teclas (PInput): 1-4 elige directamente; flechas arriba/abajo, W/S o la cruceta mueven la marca; E, Intro, Espacio
    /// o el botón A confirman. Durante una línea, E/Intro/Espacio/A la pasan; si no, pasa sola.
    /// Funciona sin ServicioPartida.Estado: los efectos no hacen nada y las banderas se recuerdan solo durante la conversación.
    /// Opciones con «tiempo»: si no se elige a tiempo, se elige «porDefecto» (normalmente «[No decir nada]»).
    /// </summary>
    public class DialogoReproductor : MonoBehaviour
    {
        enum Paso { Parado, Linea, Eligiendo }

        /// <summary>Añade el reproductor (y, si no hay otra vista, DialogoPantalla) al anfitrión, o devuelve el que tenga.</summary>
        public static DialogoReproductor Crear(GameObject anfitrion)
        {
            var r = anfitrion.GetComponent<DialogoReproductor>();
            if (r == null) r = anfitrion.AddComponent<DialogoReproductor>();
            if (r.vista == null) r.vista = DialogoPantalla.Crear(anfitrion);
            return r;
        }

        public IDialogoVista vista;
        /// <summary>Un nodo con «accion»: quien abrió la conversación hace lo que toque en la escena.</summary>
        public event Action<string> AlAccion;
        /// <summary>Un nodo con «ambiente»: cada etiqueta (respiracion, tarareo, golpe…), para la capa de sonido.</summary>
        public event Action<string> AlAmbiente;
        /// <summary>Fin de la conversación (también si se corta).</summary>
        public event Action<DialogoResultado> AlTerminar;

        const float PausaTeclas = 0.35f;     // una línea o unas opciones recién salidas no se saltan sin querer
        const int MaxSaltos = 64;

        DialogoDatos datos;
        DialogoNodo nodo;
        Paso paso = Paso.Parado;
        float tEntra, tFin, tLimite, tiempoElegir;
        int frameInicio = -10;
        int marcada;
        Func<string, bool> contexto;
        DialogoResultado resultado;
        readonly List<DialogoOpcion> visibles = new List<DialogoOpcion>();
        readonly List<string> textos = new List<string>();
        readonly HashSet<string> banderasLocales = new HashSet<string>();
        string imagenActual;                 // Hilo diálogos 2: la imagen 2D que se ve ahora (null = ninguna)

        /// <summary>Hilo diálogos 2: id de la imagen 2D que se está enseñando (null = ninguna).</summary>
        public string ImagenActual { get { return imagenActual; } }

        public bool Activo { get { return paso != Paso.Parado; } }
        public bool EsperandoEleccion { get { return paso == Paso.Eligiendo; } }
        public int OpcionesVisibles { get { return paso == Paso.Eligiendo ? visibles.Count : 0; } }
        public string NodoActual { get { return nodo != null ? nodo.id : null; } }

        /// <summary>Carga Resources/Dialogos/«recurso».json y empieza. false si no se puede (o ya hay una en marcha).</summary>
        public bool Empezar(string recurso, Func<string, bool> contexto = null)
        {
            if (Activo) return false;
            return Empezar(DialogoDatos.Cargar(recurso), contexto);
        }

        /// <summary>contexto responde a las condiciones «contexto:id» (puede ser null: entonces ninguna se cumple).</summary>
        public bool Empezar(DialogoDatos d, Func<string, bool> contexto = null)
        {
            if (d == null || Activo) return false;
            var primero = d.Nodo(d.inicio);
            if (primero == null) { Debug.LogWarning("[Dialogo] " + d.id + ": no existe el nodo de inicio «" + d.inicio + "»."); return false; }
            if (vista == null) vista = DialogoPantalla.Crear(gameObject);
            datos = d;
            this.contexto = contexto;
            banderasLocales.Clear();
            resultado = new DialogoResultado { dialogo = d.id };
            frameInicio = Time.frameCount;     // la tecla que la abrió no cuenta
            imagenActual = null;
            CambiarImagen(d.imagen);           // Hilo diálogos 2: la imagen sale antes que la primera línea
            Entrar(primero);
            return true;
        }

        /// <summary>Elige la opción i (0 = la primera de las visibles). false si no hay opciones a la vista.</summary>
        public bool Elegir(int i)
        {
            if (paso != Paso.Eligiendo || i < 0 || i >= visibles.Count) return false;
            var o = visibles[i];
            resultado.elecciones.Add(!string.IsNullOrEmpty(o.id) ? o.id : o.texto);
            visibles.Clear();
            Vista(v => v.QuitarOpciones());
            Vista(v => v.QuitarLinea());
            paso = Paso.Linea;                // de paso: Entrar lo deja como toque
            Aplicar(o.efectos);
            if (string.IsNullOrEmpty(o.siguiente)) { Terminar(false); return true; }
            var s = Buscar(o.siguiente);
            if (s == null) Terminar(true); else Entrar(s);
            return true;
        }

        /// <summary>Pasa la línea actual (lo mismo que E). No hace nada mientras se elige.</summary>
        public void Avanzar() { if (paso == Paso.Linea) Seguir(); }

        /// <summary>Termina ya, sin rama (resultado.cortado = true).</summary>
        public void Cortar() { if (Activo) Terminar(true); }

        // ------------------------------------------------------------ Recorrido

        void Entrar(DialogoNodo n)
        {
            for (int saltos = 0; n != null; saltos++)
            {
                if (saltos >= MaxSaltos)
                {
                    Debug.LogWarning("[Dialogo] " + datos.id + ": demasiados saltos seguidos sin texto (¿un bucle?). Se corta.");
                    Terminar(true);
                    return;
                }
                nodo = n;

                // Línea condicionada (un recuerdo, una consecuencia): si no toca, ni se dice ni aplica nada.
                if (!CumpleTodas(n.condiciones, true))
                {
                    if (string.IsNullOrEmpty(n.siguiente)) { Terminar(false); return; }
                    n = Buscar(n.siguiente);
                    if (n == null) { Terminar(true); return; }
                    continue;
                }

                DialogoNodo desvio = null;
                if (n.desvios != null)
                    foreach (var d in n.desvios)
                        if (d != null && CumpleTodas(d.condiciones, true)) { desvio = Buscar(d.siguiente); if (desvio != null) break; }
                if (desvio != null) { n = desvio; continue; }

                Aplicar(n.efectos);
                if (!string.IsNullOrEmpty(n.accion))
                    foreach (var a in n.accion.Split(','))     // varias, separadas por comas, en orden
                        if (a.Trim().Length > 0) Avisar(AlAccion, a.Trim());
                if (!string.IsNullOrEmpty(n.ambiente))
                    foreach (var am in n.ambiente.Split(','))
                        if (am.Trim().Length > 0) Avisar(AlAmbiente, am.Trim());
                bool esFinal = !string.IsNullOrEmpty(n.final);
                if (esFinal)
                {
                    resultado.final = n.final;
                    resultado.anotacion = n.anotacion;
                    resultado.tarjeta = n.tarjeta;
                }

                visibles.Clear();
                if (!esFinal && n.opciones != null)
                    foreach (var o in n.opciones)
                        if (o != null && !string.IsNullOrEmpty(o.texto) && CumpleTodas(o.condiciones, true)) visibles.Add(o);
                if (!esFinal && n.opciones != null && n.opciones.Length > 0 && visibles.Count == 0)
                    Debug.LogWarning("[Dialogo] " + datos.id + "/" + n.id + ": ninguna opción cumple sus condiciones; se sigue por «siguiente».");

                // Variante según medidas o banderas: la primera que se cumpla. Sin motor, las de medidas no cuentan.
                string texto = n.texto, hablante = n.hablante, imagenNodo = n.imagen;
                if (n.variantes != null)
                    foreach (var va in n.variantes)
                        if (va != null && !string.IsNullOrEmpty(va.texto) && CumpleTodas(va.condiciones, false))
                        {
                            texto = va.texto;
                            if (!string.IsNullOrEmpty(va.hablante)) hablante = va.hablante;
                            if (!string.IsNullOrEmpty(va.imagen)) imagenNodo = va.imagen;
                            break;
                        }
                CambiarImagen(imagenNodo);     // Hilo diálogos 2: la del nodo (o la de su variante) se queda puesta

                bool hayTexto = !string.IsNullOrEmpty(texto);
                tEntra = Time.time;
                if (hayTexto)
                {
                    float s = Duracion(n, texto);
                    tFin = Time.time + s;
                    // Con opciones, la pregunta se queda en pantalla hasta que se elige (salvo los pensamientos, que se van solos).
                    float enPantalla = visibles.Count > 0 && !n.pensamiento ? 3600f : s;
                    Vista(v => v.MostrarLinea(hablante, texto, n.origen, n.pensamiento, enPantalla));
                }
                if (visibles.Count > 0)
                {
                    paso = Paso.Eligiendo;
                    marcada = 0;
                    tiempoElegir = n.tiempo;
                    tLimite = Time.time + n.tiempo;
                    EnsenarOpciones();
                    Vista(v => v.TiempoOpciones(tiempoElegir > 0f ? 1f : -1f));
                    return;
                }
                if (hayTexto) { paso = Paso.Linea; return; }

                // Nodo sin texto: sigue en el acto.
                if (esFinal || string.IsNullOrEmpty(n.siguiente)) { Terminar(false); return; }
                n = Buscar(n.siguiente);
                if (n == null) { Terminar(true); return; }
            }
        }

        /// <summary>Fin de la línea actual.</summary>
        void Seguir()
        {
            var n = nodo;
            if (n == null || !string.IsNullOrEmpty(n.final) || string.IsNullOrEmpty(n.siguiente)) { Terminar(false); return; }
            var s = Buscar(n.siguiente);
            if (s == null) { Terminar(true); return; }
            if (!n.pensamiento) Vista(v => v.QuitarLinea());
            Entrar(s);
        }

        void Terminar(bool cortado)
        {
            paso = Paso.Parado;
            visibles.Clear();
            Vista(v => v.QuitarOpciones());
            Vista(v => v.QuitarLinea());
            if (imagenActual != null) { imagenActual = null; VistaImagen(v => v.QuitarImagen()); }
            var r = resultado ?? new DialogoResultado { dialogo = datos != null ? datos.id : null };
            r.cortado = cortado || string.IsNullOrEmpty(r.final);
            resultado = null; nodo = null; datos = null; contexto = null;
            var fin = AlTerminar;
            if (fin == null) return;
            try { fin(r); }
            catch (Exception ex) { Debug.LogWarning("[Dialogo] Al terminar ha fallado: " + ex); }
        }

        DialogoNodo Buscar(string idNodo)
        {
            var n = datos != null ? datos.Nodo(idNodo) : null;
            if (n == null) Debug.LogWarning("[Dialogo] " + (datos != null ? datos.id : "?") + ": no existe el nodo «" + idNodo + "».");
            return n;
        }

        static float Duracion(DialogoNodo n, string texto)
        {
            if (n.segundos > 0f) return n.segundos;
            return Mathf.Clamp(1.4f + 0.06f * texto.Length, 2.2f, 7f);
        }

        /// <summary>La opción que se elige si se acaba el tiempo: «porDefecto» si está a la vista; si no, la última.</summary>
        int IndicePorDefecto()
        {
            string id = nodo != null ? nodo.porDefecto : null;
            if (!string.IsNullOrEmpty(id))
                for (int i = 0; i < visibles.Count; i++) if (visibles[i].id == id) return i;
            return visibles.Count - 1;
        }

        void EnsenarOpciones()
        {
            textos.Clear();
            foreach (var o in visibles) textos.Add(o.texto);
            string pie = datos != null ? datos.pieOpciones : null;
            int m = marcada;
            Vista(v => v.MostrarOpciones(textos, m, pie));
        }

        // ------------------------------------------------------------ Condiciones y efectos

        /// <summary>desconocidaVale: sin motor de partida, ¿una condición de medida/recurso/día se da por cumplida? (sí para
        /// líneas y opciones, como dice el contrato; no para variantes, para que salga el texto base).</summary>
        bool CumpleTodas(string[] condiciones, bool desconocidaVale)
        {
            if (condiciones == null) return true;
            foreach (var c in condiciones) if (!Cumple(c, desconocidaVale)) return false;
            return true;
        }

        bool Cumple(string condicion, bool desconocidaVale)
        {
            if (string.IsNullOrEmpty(condicion)) return true;
            string c = condicion.Trim();
            if (c.Length == 0) return true;
            if (c.StartsWith("!contexto:", StringComparison.Ordinal)) return !Contexto(c.Substring(10));
            if (c.StartsWith("contexto:", StringComparison.Ordinal)) return Contexto(c.Substring(9));
            if (ServicioPartida.Estado == null)
            {
                // Sin motor de partida: las banderas que pone esta misma conversación sí se recuerdan; lo demás se cumple.
                if (c.StartsWith("!bandera:", StringComparison.Ordinal)) return !banderasLocales.Contains(c.Substring(9));
                if (c.StartsWith("bandera:", StringComparison.Ordinal)) return banderasLocales.Contains(c.Substring(8));
                return desconocidaVale;
            }
            try { return ServicioPartida.Cumple(c); }
            catch (Exception ex) { Debug.LogWarning("[Dialogo] La condición «" + c + "» ha fallado: " + ex.Message); return false; }
        }

        bool Contexto(string clave)
        {
            if (contexto == null) return false;
            try { return contexto(clave); }
            catch (Exception ex) { Debug.LogWarning("[Dialogo] El contexto «" + clave + "» ha fallado: " + ex.Message); return false; }
        }

        void Aplicar(string[] efectos)
        {
            if (efectos == null) return;
            foreach (var bruto in efectos)
            {
                if (string.IsNullOrEmpty(bruto)) continue;
                string e = bruto.Trim();
                if (e.Length == 0) continue;
                if (resultado != null) resultado.efectos.Add(e);
                if (e.StartsWith("bandera:!", StringComparison.Ordinal)) banderasLocales.Remove(e.Substring(9));
                else if (e.StartsWith("bandera:", StringComparison.Ordinal)) banderasLocales.Add(e.Substring(8));
                try { ServicioPartida.Aplicar(e); }
                catch (Exception ex) { Debug.LogWarning("[Dialogo] El efecto «" + e + "» ha fallado: " + ex.Message); }
            }
        }

        static void Avisar(Action<string> a, string clave)
        {
            if (a == null) return;
            try { a(clave); }
            catch (Exception ex) { Debug.LogWarning("[Dialogo] «" + clave + "» ha fallado: " + ex.Message); }
        }

        /// <summary>Hilo diálogos 2: cambia la imagen si el id trae algo y es otro; la tarjeta oscura lleva el «lugar».</summary>
        void CambiarImagen(string id)
        {
            if (string.IsNullOrEmpty(id) || id == imagenActual) return;
            imagenActual = id;
            string lugar = datos != null && !string.IsNullOrEmpty(datos.lugar) ? datos.lugar : RetratosFog.Lugar(id);
            VistaImagen(v => v.PonerImagen(id, lugar));
        }

        void VistaImagen(Action<IDialogoVistaImagen> hacer)
        {
            var vi = vista as IDialogoVistaImagen;
            if (vi == null) return;
            try { hacer(vi); }
            catch (Exception ex) { Debug.LogWarning("[Dialogo] La imagen ha fallado: " + ex.Message); }
        }

        void Vista(Action<IDialogoVista> hacer)
        {
            if (vista == null) return;
            try { hacer(vista); }
            catch (Exception ex) { Debug.LogWarning("[Dialogo] La pantalla ha fallado: " + ex.Message); }
        }

        // ------------------------------------------------------------ Teclas

        void Update()
        {
            if (paso == Paso.Parado) return;
            if (Time.frameCount <= frameInicio + 1) return;
            bool listo = Time.time - tEntra > PausaTeclas;

            if (paso == Paso.Linea)
            {
                if (Time.time >= tFin || (listo && PInput.Confirm)) Seguir();
                return;
            }

            // Eligiendo: una sola tecla por frame.
            int n = visibles.Count;
            if (n == 0) { paso = Paso.Linea; Seguir(); return; }
            if (tiempoElegir > 0f)
            {
                float queda = Mathf.Clamp01((tLimite - Time.time) / tiempoElegir);
                Vista(v => v.TiempoOpciones(queda));
                if (queda <= 0f) { Elegir(IndicePorDefecto()); return; }      // no elegir también es elegir
            }
            int numero = PInput.NumberPressed();
            if (numero >= 0)
            {
                if (listo && numero < n) Elegir(numero);
                return;
            }
            int paso_ = PInput.AdjustY;                       // flecha arriba / cruceta arriba = +1
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.wKey.wasPressedThisFrame) paso_ += 1;
                if (k.sKey.wasPressedThisFrame) paso_ -= 1;
            }
            if (paso_ != 0)
            {
                marcada = ((marcada - paso_) % n + n) % n;    // arriba sube en la lista; da la vuelta
                EnsenarOpciones();
            }
            else if (listo && PInput.Confirm) Elegir(marcada);
        }

        void OnDisable()
        {
            // Un reproductor que se apaga a media conversación no deja a nadie esperando.
            if (Activo) Terminar(true);
        }
    }
}
