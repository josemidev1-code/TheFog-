using System.Collections.Generic;
using TheFog.Interfaz;
using UnityEngine;

namespace TheFog.Entorno
{
    public struct EntradaDiario
    {
        public string fecha, texto;
        public EntradaDiario(string fecha, string texto) { this.fecha = fecha; this.texto = texto; }
    }

    public struct CanalWalkie
    {
        public string nombre, estado, texto;
        public bool alerta;   // estado en rojo y parpadeando (llamada entrante, sin repetidor)
        public CanalWalkie(string nombre, string estado, string texto, bool alerta = false)
        { this.nombre = nombre; this.estado = estado; this.texto = texto; this.alerta = alerta; }
    }

    /// <summary>Un aviso de la tablet de cámaras, con la hora de la partida en que llegó. alerta = algo que mirar (se pinta en ámbar).</summary>
    public struct AvisoTablet
    {
        public string hora, texto;
        public bool alerta;
        public AvisoTablet(string hora, string texto, bool alerta) { this.hora = hora; this.texto = texto; this.alerta = alerta; }
    }

    /// <summary>
    /// Toda la pantalla del bosque, en IMGUI: brújula y hora arriba, misión, aviso de interacción, accesos de mapa, diario,
    /// walkie y tablet abajo, pensamientos, subtítulos con hablante, fundidos y tarjetas, y las pantallas modales (nota,
    /// diario, mapa, walkie, tele y tablet de cámaras). La referencia visual del HUD es interfaz.jpeg (25/11/2026) y la de
    /// la tablet, la guía de interfaces de Josemi (17/11/2026, páginas 3, 7 y 9).
    /// No decide nada de la partida: BosqueJuego le dice qué enseñar. No reproduce sonido.
    /// Solo lee el teclado dentro de ProcesarEntrada().
    /// (Este archivo: API, estado, teclas, HUD, tarjeta, pensamientos y subtítulos. Las pantallas, en BosqueInterfazPantallas.cs.)
    /// Hilo interfaz (VISTAS_E_INTERFAZ.md, apartado 4): se acaban los recuadros. «[E] acción» con la tecla de máquina de
    /// escribir y una línea fina; subtítulos sin caja, con el hablante en versalitas; opciones a mano, sin panel, la marcada
    /// subrayada; la misión, una nota a lápiz (tachada al cumplirla); el reloj y los accesos sin caja; las pistas, una
    /// esquina de papel con clip; la tarjeta de día y hora, rótulo de telediario viejo. Letra de máquina (SpecialElite) y
    /// manuscrita para lo de Daniel; VT323 solo en la emisora y el monitor. Teclas y comportamiento, como estaban.
    /// </summary>
    public partial class BosqueInterfaz : MonoBehaviour
    {
        /// <summary>Monitor = la tablet de cámaras (conserva el nombre de cuando era el monitor de la cabina).</summary>
        public enum Modal { Ninguno, Nota, Diario, Mapa, Walkie, Tele, Monitor }

        [System.Flags]
        public enum NotaMapa { Nada = 0, SinLuz = 1, LucesFuncionan = 2, ValdaraSinLuz = 4, Explosion = 8, CaminoCerrado = 16, Atajo = 32 }

        /// <summary>Añade el componente al anfitrión (Daniel) o devuelve el que ya tenga. Nunca devuelve null.</summary>
        public static BosqueInterfaz Crear(GameObject anfitrion)
        {
            var i = anfitrion.GetComponent<BosqueInterfaz>();
            return i != null ? i : anfitrion.AddComponent<BosqueInterfaz>();
        }

        // Fuentes: la que llegue null se busca en Resources/Fuentes/ y, si tampoco está, se usa la de GUI.skin.
        public Font fuenteHud, fuenteTitulo, fuenteNota, fuenteMonitor;
        /// <summary>Para marcar la posición y el rumbo en el mapa.</summary>
        public Transform jugador;

        // ---- HUD
        /// <summary>
        /// Rótulo de lo que se tiene delante («abrir», «coger la linterna»); null o vacío = nada. Se pinta como la tecla E
        /// en un recuadro y, a su lado, el rótulo con mayúscula inicial (guía de interfaces, página 5).
        /// </summary>
        public string aviso;
        /// <summary>
        /// Dónde está el objeto en pantalla: borde derecho y media altura, en coordenadas de vista (0-1, origen abajo a la
        /// izquierda). Con avisoEnObjeto la tecla se pinta ahí, pegada al objeto; sin él, en el centro de la pantalla.
        /// </summary>
        public bool avisoEnObjeto;
        public Vector2 avisoPunto;
        /// <summary>Rumbo de Daniel en grados (0 = norte = +z del mundo, 90 = este): mueve la brújula de arriba.</summary>
        public float rumbo;
        /// <summary>Hora de la partida («04:17»): reloj ámbar arriba a la derecha (guía, página 6); null = sin hora.</summary>
        public string hora;
        /// <summary>Accesos de mapa [M], diario [J] y walkie [T], abajo a la derecha.</summary>
        public bool accesos;
        /// <summary>Resaltan su acceso: hay una entrada del diario sin leer; alguien llama por el walkie.</summary>
        public bool diarioNuevo, walkieLlama;
        /// <summary>Daniel lleva la tablet de cámaras: sale su acceso [C]. tabletAviso = hay avisos sin ver (lo resalta).</summary>
        public bool tablet, tabletAviso;
        // ---- Tablet de cámaras (lo actualiza BosqueJuego mientras está abierta)
        /// <summary>Pilas de 0 a 1; hay señal de las cámaras; avisos sin ver (número junto a la pestaña).</summary>
        public float tabletPilas = 1f;
        public bool tabletSenal = true;
        public int tabletSinVer;
        /// <summary>Indicación en un recuadro sobre la tablet («Busca el camino de Valdara y reporta lo que veas.»); null = nada.</summary>
        public string tabletGuia;
        /// <summary>El botón de reportar, encendido y latiendo: es el paso que toca (primera vigilancia, sin parte del camino).</summary>
        public bool tabletResalta;
        /// <summary>Fundido a negro, de 0 a 1. Tapa el mundo y el HUD; no tapa tarjeta, subtítulos ni pensamientos.</summary>
        public float negro;
        /// <summary>Rótulos de la pantalla de la tele cuando no hay vídeo; teleCabecera null = nieve sin señal.</summary>
        public string teleCabecera, teleSubcabecera, telePie;

        // ------------------------------------------------------------ Colores (5.3)
        static Color Hex(int rgb, float alfa = 1f)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alfa);
        }

        static readonly Color cTexto = Hex(0xD4CEC0), cResaltado = Hex(0xE3DFD6), cPensamiento = Hex(0xDBD4B3), cApagado = Hex(0x92929A),
                              cRojo = Hex(0xD63929), cAmbar = Hex(0xE8B565), cSombra = Hex(0x0A0A09, 0.85f), cTinta = Hex(0x392921),
                              cLapiz = Hex(0x842921), cFosforo = Hex(0xB8F2B8), cVelo = new Color(0f, 0f, 0f, 0.72f),
                              cLocutor = Hex(0xC6AD94), cRelevo = Hex(0xA5947B), cRespaldo = Hex(0x181810, 0.9f), cFilete = Hex(0xC6AD94),
                              cPapel = Hex(0xDECEA5), cFred = Hex(0xCFA27A);


        // ------------------------------------------------------------ Estado
        struct Pensamiento { public string texto; public float entra, sale; }
        readonly List<Pensamiento> pensamientos = new List<Pensamiento>(4);

        string subHabla, subTexto, subOrigen;
        float subEntra, subSale;

        string misTitulo, misDetalle, antTitulo, antDetalle;
        float misEntra, antHasta;

        string pistaTexto;
        float pistaSale, pistaDura = 1f;

        string tarTitulo, tarCuerpo, tarPie;
        float tarAlfa, tarObjetivo;

        Modal abierto = Modal.Ninguno;
        int frameAbierto = -1;
        System.Action alCerrar;

        /// <summary>Pensamiento de Daniel, sin caja. Se apilan hasta tres; el cuarto echa al más viejo.</summary>
        public void Pensar(string texto, float segundos)
        {
            if (string.IsNullOrEmpty(texto)) return;
            float ahora = Time.time;
            pensamientos.Add(new Pensamiento { texto = texto, entra = ahora, sale = ahora + Mathf.Max(0.5f, segundos) });
            while (pensamientos.Count > 3) pensamientos.RemoveAt(0);
        }

        /// <summary>
        /// Subtítulo en caja con el nombre de quien habla. Sustituye al que hubiera. origen = etiqueta pequeña sobre la caja
        /// («TELE · CADENA REGIONAL», «WALKIE · CANAL 5»); null = sin etiqueta. hablante null o vacío = solo el texto.
        /// </summary>
        public void Subtitulo(string hablante, string texto, float segundos, string origen = null)
        {
            if (string.IsNullOrEmpty(texto)) { QuitarSubtitulo(); return; }
            float ahora = Time.time;
            bool habia = subTexto != null && ahora < subSale;
            subHabla = hablante; subTexto = texto; subOrigen = origen;
            subEntra = habia ? ahora - 0.15f : ahora;   // si ya había caja en pantalla, la nueva no parpadea
            subSale = ahora + Mathf.Max(0.3f, segundos);
        }

        /// <summary>Hilo vistas 2: el subtítulo que hay ahora (para repetirlo dentro de una vista abierta encima). false = ninguno.</summary>
        public bool SubtituloAhora(out string hablante, out string texto, out string origen)
        {
            hablante = subHabla; texto = subTexto; origen = subOrigen;
            return subTexto != null && Time.time < subSale;
        }

        public void QuitarSubtitulo()
        {
            if (subTexto != null) subSale = Mathf.Min(subSale, Time.time + 0.25f);
        }

        // ---- Opciones de una conversación
        string[] opTextos;
        int opElegida;
        string opPie;
        float opEntra;

        /// <summary>
        /// Lista de opciones de una conversación, en el sitio del subtítulo. Solo dibuja: las teclas las lleva BosqueJuego.
        /// La marcada lleva un triángulo, fondo y letra más clara (no se distingue solo por el color). pie = renglón de
        /// teclas bajo la lista. Sustituye a la que hubiera. No es una pantalla modal: Daniel sigue pudiendo mirar.
        /// </summary>
        public void Opciones(string[] textos, int marcada, string pie)
        {
            opTextos = textos != null && textos.Length > 0 ? textos : null;
            opElegida = marcada; opPie = pie; opEntra = Time.time;
        }

        public void OpcionMarcada(int marcada) { opElegida = marcada; }

        public void QuitarOpciones() { opTextos = null; }

        public bool HayOpciones { get { return opTextos != null; } }

        // ---- Pausa y confirmación de salida
        int pausaPantalla, pausaMarcada;
        float pausaEntra;

        /// <summary>
        /// La pausa, por encima de todo: 0 = nada, 1 = menú (Reanudar / Salir del juego), 2 = «¿Salir del juego?»
        /// (Cancelar / Salir). Solo dibuja: las teclas y el tiempo los lleva BosqueJuego. Usa el reloj sin escalar.
        /// </summary>
        public void Pausa(int pantalla, int marcada)
        {
            if (pantalla != 0 && pausaPantalla == 0) pausaEntra = Time.unscaledTime;
            pausaPantalla = pantalla; pausaMarcada = marcada;
        }

        public int PausaAbierta { get { return pausaPantalla; } }

        /// <summary>
        /// Misión en pantalla. Título distinto del actual: la anterior se marca «HECHO» 1,2 s y entra la nueva con «NUEVA MISIÓN».
        /// Mismo título: solo cambia el detalle. Título null o vacío: se retira la que haya (con su «HECHO»).
        /// </summary>
        public void Mision(string titulo, string detalle)
        {
            bool vacio = string.IsNullOrEmpty(titulo);
            if (!vacio && titulo == misTitulo) { misDetalle = detalle; return; }
            if (vacio && misTitulo == null) return;
            float ahora = Time.time;
            // Solo se despide con «HECHO» la que ya estaba a la vista (no una que esperaba turno ni mientras se despide otra).
            if (misTitulo != null && ahora >= misEntra && (antTitulo == null || ahora >= antHasta))
            {
                antTitulo = misTitulo; antDetalle = misDetalle; antHasta = ahora + 1.2f;
            }
            misTitulo = vacio ? null : titulo;
            misDetalle = vacio ? null : detalle;
            misEntra = antTitulo != null && antHasta > ahora ? antHasta : ahora;
        }

        /// <summary>Aviso pequeño y pasajero, arriba a la derecha («Nueva entrada en el diario», «[F] linterna»). El nuevo sustituye al anterior.</summary>
        public void Pista(string texto, float segundos)
        {
            if (string.IsNullOrEmpty(texto)) { pistaTexto = null; return; }
            pistaTexto = texto;
            pistaSale = Time.time + Mathf.Max(0.5f, segundos);
            pistaDura = Mathf.Max(0.5f, segundos);          // Hilo interfaz: para que entre deslizándose
        }

        /// <summary>Tarjeta de texto centrada, por encima del negro; entra con un fundido de 1 s. Cualquier parte puede ser null.</summary>
        public void Tarjeta(string titulo, string cuerpo, string pie)
        {
            tarTitulo = titulo; tarCuerpo = cuerpo; tarPie = pie;
            tarObjetivo = 1f;
        }

        /// <summary>Retira la tarjeta con un fundido de 0,6 s.</summary>
        public void QuitarTarjeta()
        {
            tarObjetivo = 0f;
        }

        // ---- Pantallas modales
        public Modal Abierto { get { return abierto; } }
        static BosqueInterfaz ultima;
        /// <summary>Coordinador, 2/12/2026: la interfaz del bosque en escena (para cerrar su pantalla si se abre otra).</summary>
        public static BosqueInterfaz Actual { get { return ultima; } }

        /// <summary>
        /// Lo llama BosqueJuego una vez por frame, al principio de su Update. Atiende las teclas de la pantalla abierta
        /// (pasar página, cambiar de canal, cerrar) y devuelve true si había una pantalla abierta al entrar, aunque se haya
        /// cerrado en esta misma llamada: en ese caso BosqueJuego no procesa nada más ese frame.
        /// Con Modal.Monitor devuelve true sin leer teclas (las lleva BosqueJuego). Sin pantalla devuelve false.
        /// </summary>
        public bool ProcesarEntrada()
        {
            if (abierto == Modal.Ninguno) return false;
            if (abierto == Modal.Monitor) return true;
            if (Time.frameCount == frameAbierto) return true;   // la tecla que la abrió no la cierra

            var k = UnityEngine.InputSystem.Keyboard.current;
            bool usar = TheFog.Puesto.PInput.Interact;
            bool salir = TheFog.Puesto.PInput.Pause;
            bool izq = k != null && (k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame);
            bool der = k != null && (k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame);

            switch (abierto)
            {
                case Modal.Nota:
                case Modal.Tele:
                    if (usar || salir) Cerrar();
                    break;
                case Modal.Diario:
                    if (usar || salir || (k != null && k.jKey.wasPressedThisFrame)) { Cerrar(); break; }
                    int total = diario != null ? diario.Count : 0;
                    int destino = diarioPagina + (der ? 1 : 0) - (izq ? 1 : 0);
                    if (destino != diarioPagina && destino >= 0 && destino < total)   // sin dar la vuelta
                    {
                        diarioPagina = destino;
                        papelClave = null;
                        var pasar = alPasar;
                        if (pasar != null) Llamar(() => pasar(destino));
                    }
                    break;
                case Modal.Mapa:
                    if (usar || salir || (k != null && k.mKey.wasPressedThisFrame)) Cerrar();
                    break;
                case Modal.Walkie:
                    if (usar || salir || (k != null && k.tKey.wasPressedThisFrame)) { Cerrar(); break; }
                    int n = canales != null ? canales.Length : 0;
                    int paso = (der ? 1 : 0) - (izq ? 1 : 0);
                    if (paso != 0 && n > 1)   // da la vuelta
                    {
                        canal = ((canal + paso) % n + n) % n;
                        int elegido = canal;
                        var sintonizar = alSintonizar;
                        if (sintonizar != null) Llamar(() => sintonizar(elegido));
                    }
                    break;
            }
            return true;
        }

        /// <summary>Cierra la pantalla abierta: primero Abierto pasa a Ninguno y después se llama a su «alCerrar» (que puede abrir otra).</summary>
        public void Cerrar()
        {
            if (abierto == Modal.Ninguno) return;
            var fin = alCerrar;
            abierto = Modal.Ninguno;
            alCerrar = null; alPasar = null; alSintonizar = null;
            diario = null; canales = null; imagen = null;
            notaTitulo = null; notaTexto = null; papelClave = null;
            if (fin != null) Llamar(fin);
        }

        /// <summary>Hoja de papel con título y texto. Abrir una pantalla con otra abierta cierra antes la anterior (con su alCerrar).</summary>
        public void AbrirNota(string titulo, string texto, System.Action alCerrar = null)
        {
            Abrir(Modal.Nota, alCerrar);
            notaTitulo = titulo; notaTexto = texto ?? string.Empty;
        }

        /// <summary>
        /// Una entrada por página. «pagina» = índice con el que se abre (se acota al rango).
        /// alPasar recibe el índice de la página que se acaba de enseñar (también la primera, al abrir).
        /// </summary>
        public void AbrirDiario(IList<EntradaDiario> entradas, int pagina, System.Action<int> alPasar, System.Action alCerrar)
        {
            Abrir(Modal.Diario, alCerrar);
            diario = entradas;
            int total = entradas != null ? entradas.Count : 0;
            diarioPagina = Mathf.Clamp(pagina, 0, Mathf.Max(0, total - 1));
            this.alPasar = alPasar;
            if (total > 0 && alPasar != null)
            {
                int primera = diarioPagina;
                Llamar(() => alPasar(primera));
            }
        }

        /// <summary>objetivo: posición de mundo del destino de la misión (marca roja que parpadea) si hayObjetivo.</summary>
        public void AbrirMapa(NotaMapa notas, bool hayObjetivo, Vector3 objetivo, System.Action alCerrar)
        {
            Abrir(Modal.Mapa, alCerrar);
            mapaNotas = notas; mapaHayObjetivo = hayObjetivo; mapaObjetivo = objetivo;
        }

        /// <summary>Se guarda una copia de «canales». alSintonizar recibe el índice del canal al cambiar (no al abrir).</summary>
        public void AbrirWalkie(CanalWalkie[] canales, int canal, System.Action<int> alSintonizar, System.Action alCerrar)
        {
            Abrir(Modal.Walkie, alCerrar);
            this.canales = canales != null ? (CanalWalkie[])canales.Clone() : new CanalWalkie[0];
            this.canal = Mathf.Clamp(canal, 0, Mathf.Max(0, this.canales.Length - 1));
            this.alSintonizar = alSintonizar;
        }

        /// <summary>imagen = RenderTexture del vídeo; null = se pintan los rótulos teleCabecera/teleSubcabecera/telePie sobre ruido.</summary>
        public void AbrirTele(Texture imagen, System.Action alCerrar)
        {
            Abrir(Modal.Tele, alCerrar);
            this.imagen = imagen;
        }

        /// <summary>
        /// Tablet de cámaras: solo dibuja. Las teclas las lleva BosqueJuego, que cierra con Cerrar().
        /// imagen = lo que ve la cámara elegida; nombres = la lista de la izquierda; actual = la elegida.
        /// </summary>
        public void AbrirMonitor(Texture imagen, string[] nombres, int actual)
        {
            Abrir(Modal.Monitor, null);
            this.imagen = imagen;
            tabNombres = nombres ?? new string[0];
            tabCamara = actual; tabPestana = 0;
            tabEstado = null; tabVibra = -10f;
        }

        public void TabletCamara(int actual) { tabCamara = actual; }

        /// <summary>0 = Cámaras, 1 = Avisos.</summary>
        public void TabletPestana(int pestana) { tabPestana = pestana; }

        /// <summary>La lista de avisos (el más nuevo, el primero) y cuántos de arriba se pintan como recién llegados.</summary>
        public void TabletAvisos(IList<AvisoTablet> lista, int nuevos) { tabAvisos = lista; tabNuevos = nuevos; }

        /// <summary>
        /// Lo que dice el botón de reportar durante «segundos»: «ANOTANDO…» con su barra (progreso = true) y, después, el
        /// resultado. alerta = en rojo (sin confirmar).
        /// </summary>
        public void TabletEstado(string texto, bool alerta, float segundos, bool progreso = false)
        {
            tabEstado = texto; tabEstadoAlerta = alerta; tabEstadoBarra = progreso;
            tabEstadoEntra = Time.time; tabEstadoSale = Time.time + Mathf.Max(0.2f, segundos);
        }

        /// <summary>La tablet vibra un momento: ha llegado un aviso con ella en la mano.</summary>
        public void TabletVibra() { tabVibra = Time.unscaledTime; }

        // ------------------------------------------------------------ Interno: abrir, llamar, tiempos

        void Abrir(Modal m, System.Action fin)
        {
            // Cerrar la anterior puede abrir otra desde su alCerrar: se insiste unas pocas veces y, si no, se pisa.
            for (int i = 0; i < 4 && abierto != Modal.Ninguno; i++) Cerrar();
            abierto = m;
            alCerrar = fin;
            alPasar = null; alSintonizar = null;
            diario = null; canales = null; imagen = null;
            notaTitulo = null; notaTexto = null; papelClave = null;
            frameAbierto = Time.frameCount;
        }

        /// <summary>Un delegado de BosqueJuego que falle no puede dejar la interfaz a medias.</summary>
        static void Llamar(System.Action a)
        {
            try { a(); }
            catch (System.Exception ex) { Debug.LogWarning("[Bosque] Un aviso de la interfaz ha fallado: " + ex); }
        }

        void Update()
        {
            float ahora = Time.time;
            for (int i = pensamientos.Count - 1; i >= 0; i--) if (ahora >= pensamientos[i].sale) pensamientos.RemoveAt(i);
            if (subTexto != null && ahora >= subSale) { subTexto = null; subHabla = null; subOrigen = null; }
            if (antTitulo != null && ahora >= antHasta) { antTitulo = null; antDetalle = null; }
            if (pistaTexto != null && ahora >= pistaSale) pistaTexto = null;

            float dt = Time.unscaledDeltaTime;
            tarAlfa = Mathf.MoveTowards(tarAlfa, tarObjetivo, dt / (tarObjetivo > tarAlfa ? 1f : 0.6f));
            if (tarAlfa <= 0f && tarObjetivo <= 0f) { tarTitulo = null; tarCuerpo = null; tarPie = null; }

            // Nieve de la tele: un desplazamiento nuevo por frame (aquí, no en OnGUI, que se llama varias veces).
            ruidoU = (float)azar.NextDouble(); ruidoV = (float)azar.NextDouble();
        }

        void OnDestroy()
        {
            estilosHechos = false;
            UiFog.Vaciar();
            LaminasFog.Vaciar();   // Hilo interfaces 2
            barrido = null; ruido = null; flecha = null; iconos = null; bruma = null;
            if (matCamara != null) { Destroy(matCamara); matCamara = null; }
            matCamaraBuscado = false;
        }

        // ------------------------------------------------------------ Estilos y medidas

        int e = 1;                       // escala entera del kit: 4 a 1080p, 3 a 720p
        int anchoHecho, altoHecho;
        bool estilosHechos;
        GUIStyle sHud, sMisTitulo, sPeq, sSub, sSubHabla, sVtG, sVtP, sTarTitulo, sTarCuerpo, sTarPie, sPapel, sPapelCuerpo, sMapa, sBarra;
        GUIStyle sPausaTitulo, sPausaOpcion, sPregunta, sLectura;
        GUIStyle sPensar, sMano, sManoPeq, sVersalita, sOrigenSub;                 // Hilo interfaz
        readonly OpcionesFog escritas = new OpcionesFog();                          // Hilo interfaz
        Font serif;                      // del sistema (Georgia o Times): la guía pide serif cursiva y el proyecto no trae ninguna
        Texture2D bruma;
        int tamPapel;
        Texture2D barrido, ruido, flecha;
        readonly System.Random azar = new System.Random(1987);
        float ruidoU, ruidoV;
        readonly GUIContent medida = new GUIContent();

        /// <summary>Hilo menú: tamaño de los subtítulos (Ajustes → Subtítulos: 1 = normales, 1,3 = grandes).</summary>
        public static float EscalaSubtitulos = 1f;
        float escalaSubHecha = 1f;

        void Preparar()
        {
            if (estilosHechos && anchoHecho == Screen.width && altoHecho == Screen.height && sHud != null && escalaSubHecha == EscalaSubtitulos) return;
            anchoHecho = Screen.width; altoHecho = Screen.height; escalaSubHecha = EscalaSubtitulos;   // Hilo menú: escala
            UiFog.Vaciar();
            barrido = null; ruido = null; flecha = null; iconos = null; bruma = null;
            float h = Screen.height;
            e = Mathf.Max(1, Mathf.FloorToInt(h / 240f));

            Font nota = UiFog.Fuente(fuenteNota, "SpecialElite-Regular");
            // Hilo interfaz: dos fuentes (máquina y manuscrita) y VT323 solo para la emisora y el monitor.
            Font hud = nota != null ? nota : UiFog.Fuente(fuenteHud, "BarlowCondensed-Medium");
            Font tit = hud;
            Font mon = UiFog.Fuente(fuenteMonitor, "VT323-Regular");

            int tSub = Mathf.Max(17, Mathf.RoundToInt(h / 32f * EscalaSubtitulos));   // Hilo menú: Ajustes → Subtítulos
            int vtG = 16 * Mathf.Max(1, Mathf.RoundToInt(h / 24f / 16f));
            int vtP = 16 * Mathf.Max(1, Mathf.RoundToInt(h / 45f / 16f));
            while (vtP > 16 && vtP > tSub) vtP -= 16;   // la etiqueta de origen nunca mayor que el texto del subtítulo
            tamPapel = Mathf.Max(15, Mathf.RoundToInt(h / 40f));

            sHud = Estilo(hud, Mathf.Max(16, Mathf.RoundToInt(h / 36f)));
            sMisTitulo = Estilo(tit, Mathf.Max(16, Mathf.RoundToInt(h / 36f)));
            sBarra = Estilo(tit, Mathf.Max(14, Mathf.RoundToInt(h / 40f)));
            sPeq = Estilo(hud, Mathf.Max(13, Mathf.RoundToInt(h / 50f)));
            sSub = Estilo(hud, tSub);
            sSubHabla = Estilo(tit, Mathf.Max(14, Mathf.RoundToInt(h / 40f * EscalaSubtitulos)));   // Hilo menú
            sVtG = Estilo(mon, vtG);
            sVtP = Estilo(mon, vtP);
            sTarTitulo = Estilo(tit, Mathf.Max(28, Mathf.RoundToInt(h / 13f)));
            sTarCuerpo = Estilo(nota, Mathf.Max(18, Mathf.RoundToInt(h / 30f)));
            sTarPie = Estilo(hud, Mathf.Max(12, Mathf.RoundToInt(h / 60f)));
            sPapel = Estilo(nota, tamPapel);
            sPapelCuerpo = Estilo(nota, tamPapel);
            sMapa = Estilo(nota, Mathf.Max(11, Mathf.RoundToInt(h / 60f)));
            // Pausa: serif cursiva del sistema para el título y las opciones (si no la hay, la de títulos del proyecto).
            if (serif == null)
            {
                try { serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Times New Roman", "Liberation Serif", "DejaVu Serif" }, 32); }
                catch (System.Exception) { serif = null; }
            }
            sPausaTitulo = Estilo(serif != null ? serif : tit, Mathf.Max(30, Mathf.RoundToInt(h / 11f)));
            sPausaTitulo.fontStyle = FontStyle.Italic;
            sPausaOpcion = Estilo(serif != null ? serif : tit, Mathf.Max(15, Mathf.RoundToInt(h / 30f)));
            sPregunta = Estilo(hud, Mathf.Max(20, Mathf.RoundToInt(h / 20f)));
            sLectura = Estilo(hud, Mathf.Max(16, Mathf.RoundToInt(h / 34f)));
            // Hilo interfaz: la letra de Daniel (pensamientos, misión), versalitas del hablante y etiqueta de origen.
            Font mano = PapelFog.Manuscrita;
            sPensar = Estilo(mano, Mathf.Max(17, Mathf.RoundToInt(h / 31f * PapelFog.Tam(Letra.Daniel))));
            sMano = Estilo(mano, Mathf.Max(16, Mathf.RoundToInt(h / 34f * PapelFog.Tam(Letra.Daniel))));
            sManoPeq = Estilo(mano, Mathf.Max(13, Mathf.RoundToInt(h / 46f * PapelFog.Tam(Letra.Daniel))));
            sVersalita = Estilo(hud, Mathf.Max(12, Mathf.RoundToInt(h / 46f * EscalaSubtitulos)));
            sOrigenSub = Estilo(hud, Mathf.Max(11, Mathf.RoundToInt(h / 54f)));
            sTarTitulo.fontSize = Mathf.Max(22, Mathf.RoundToInt(h / 17f));
            escritas.escala = EscalaSubtitulos;
            papelClave = null; lecturaClave = null;
            estilosHechos = true;
        }

        static GUIStyle Estilo(Font fuente, int tam)
        {
            var s = new GUIStyle(GUI.skin.label);
            if (fuente != null) s.font = fuente;
            s.fontSize = tam;
            s.fontStyle = FontStyle.Normal;
            s.richText = false;
            s.wordWrap = false;
            s.clipping = TextClipping.Overflow;
            s.alignment = TextAnchor.UpperLeft;
            s.padding = new RectOffset(0, 0, 0, 0);
            s.margin = new RectOffset(0, 0, 0, 0);
            s.border = new RectOffset(0, 0, 0, 0);
            s.normal.background = null;
            return s;
        }

        float Renglon(GUIStyle s) { return Mathf.Ceil(s.lineHeight); }

        float Alto(GUIStyle s, string t, float ancho)
        {
            if (string.IsNullOrEmpty(t)) return 0f;
            s.wordWrap = true;
            medida.text = t;
            return Mathf.Ceil(s.CalcHeight(medida, ancho));
        }

        float Ancho(GUIStyle s, string t)
        {
            if (string.IsNullOrEmpty(t)) return 0f;
            s.wordWrap = false;
            medida.text = t;
            return Mathf.Ceil(s.CalcSize(medida).x);
        }

        static Rect R(float x, float y, float w, float h)
        {
            return new Rect(Mathf.Round(x), Mathf.Round(y), Mathf.Round(w), Mathf.Round(h));
        }

        // ------------------------------------------------------------ Primitivas de dibujo

        void Caja(Rect r, Color c)
        {
            if (c.a <= 0.003f) return;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void Texto(Rect r, string t, GUIStyle s, Color c, float alfa, TextAnchor ancla, bool envolver, bool sombra)
        {
            if (string.IsNullOrEmpty(t) || alfa <= 0.003f || s == null) return;
            s.alignment = ancla;
            s.wordWrap = envolver;
            if (sombra)
            {
                // La sombra se separa según el tamaño de la letra (con letra pequeña, «e» píxeles la dejaban doble) y
                // se va antes que el texto al fundirse, para que no quede un fantasma.
                float d = Mathf.Clamp(Mathf.Round(s.fontSize / 18f), 1f, e);
                s.normal.textColor = new Color(cSombra.r, cSombra.g, cSombra.b, cSombra.a * alfa * alfa);
                GUI.Label(new Rect(r.x + d, r.y + d, r.width, r.height), t, s);
            }
            s.normal.textColor = new Color(c.r, c.g, c.b, c.a * alfa);
            GUI.Label(r, t, s);
        }

        /// <summary>Marco de 9 cortes del kit; si falta la pieza, rectángulo liso con filete.</summary>
        void Marco(string ruta, int izq, int arr, int der, int aba, Rect r, float alfa)
        {
            if (alfa <= 0.003f) return;
            var estilo = UiFog.Marco(ruta, izq, arr, der, aba, e);
            if (estilo != null)
            {
                GUI.color = new Color(1f, 1f, 1f, alfa);
                GUI.Box(r, GUIContent.none, estilo);
                GUI.color = Color.white;
            }
            else Respaldo(r, cRespaldo, alfa);
        }

        void Respaldo(Rect r, Color fondo, float alfa)
        {
            Caja(r, new Color(fondo.r, fondo.g, fondo.b, fondo.a * alfa));
            Color f = new Color(cFilete.r, cFilete.g, cFilete.b, alfa);
            Caja(new Rect(r.x, r.y, r.width, e), f);
            Caja(new Rect(r.x, r.yMax - e, r.width, e), f);
            Caja(new Rect(r.x, r.y, e, r.height), f);
            Caja(new Rect(r.xMax - e, r.y, e, r.height), f);
        }

        /// <summary>Pieza suelta u horneada, de un solo golpe. Devuelve false si falta (quien llama pinta el respaldo).</summary>
        bool Pieza(string ruta, Rect r, float alfa)
        {
            var t = UiFog.Textura(ruta);
            if (t == null) return false;
            GUI.color = new Color(1f, 1f, 1f, alfa);
            GUI.DrawTexture(r, t, ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
            return true;
        }

        // ------------------------------------------------------------ Dibujo

        void OnGUI()
        {
            ultima = this;
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            Preparar();
            float w = Screen.width, h = Screen.height;
            float ahora = Time.time;
            Matrix4x4 matriz = GUI.matrix;
            Color color = GUI.color;
            GUI.color = Color.white;

            // Con papel o con la tablet delante no se pintan pensamientos, y el subtítulo va compacto, pegado abajo.
            bool lectura = abierto == Modal.Nota || abierto == Modal.Diario || abierto == Modal.Mapa || abierto == Modal.Monitor;
            // Coordinador, 2/12/2026: una sola pantalla con texto a la vez. Con una vista 2D (ventana, tele, calendario…) o una
            // hoja del escritorio delante, el HUD no pinta nada (sus textos se solapaban); solo el negro y la pausa.
            if (TheFog.Vistas.VistaFog.Visible || TheFog.Cabana.HojaCabana.AlgunaAbierta)
            {
                if (negro > 0f) Caja(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, Mathf.Clamp01(negro)));
                if (pausaPantalla != 0) DibujaPausa(w, h);
                GUI.matrix = matriz; GUI.color = color;
                return;
            }

            // 1. HUD
            if (negro <= 0.01f && (abierto == Modal.Ninguno || abierto == Modal.Walkie)) DibujaHud(w, h, ahora);

            // 2. Pantalla modal
            switch (abierto)
            {
                case Modal.Nota: DibujaNota(w, h); break;
                case Modal.Diario: DibujaDiario(w, h); break;
                case Modal.Mapa: DibujaMapa(w, h, ahora); break;
                case Modal.Walkie: DibujaWalkie(w, h, ahora); break;
                case Modal.Tele: DibujaTele(w, h, ahora); break;
                case Modal.Monitor: DibujaTablet(w, h, ahora); break;
            }

            // 3. Negro
            if (negro > 0f) Caja(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, Mathf.Clamp01(negro)));

            // 4. Tarjeta
            if (tarAlfa > 0.003f) DibujaTarjeta(w, h);

            // Con el walkie abierto, pensamientos y subtítulos se centran en el hueco que deja el aparato a su izquierda.
            float zonaX = 0f, zonaAncho = w;
            if (abierto == Modal.Walkie) zonaAncho = Mathf.Max(w * 0.4f, RectWalkie(w, h).x - 4 * e);

            bool haySub = subTexto != null && ahora < subSale;

            // La caja del subtítulo se mide antes: los pensamientos se apoyan encima de ella (y de la lista de opciones).
            float techoSub = h;
            if (haySub) techoSub = MideSubtitulo(w, h, lectura, zonaX, zonaAncho);
            bool hayOp = opTextos != null && negro < 0.99f && abierto == Modal.Ninguno;
            if (hayOp) techoSub = Mathf.Min(techoSub, RectOpciones(w, h).y);

            // 5. Pensamientos
            if (!lectura && pensamientos.Count > 0) DibujaPensamientos(w, h, ahora, haySub || hayOp, techoSub, zonaX, zonaAncho);

            // 6. Subtítulo
            if (haySub) DibujaSubtitulo(ahora);

            // 7. Opciones de la conversación
            if (hayOp) DibujaOpciones(w, h, ahora);

            // 8. Pausa y confirmación de salida, por encima de todo
            if (pausaPantalla != 0) DibujaPausa(w, h);

            GUI.matrix = matriz;
            GUI.color = color;
        }

        void DibujaHud(float w, float h, float ahora)
        {
            // ---- Misión
            if (antTitulo != null && ahora < antHasta)
                DibujaMision(w, antTitulo, antDetalle, BosqueGuion.MisionHecha, cAmbar, Mathf.Clamp01((antHasta - ahora) / 0.3f));
            else if (misTitulo != null && ahora >= misEntra)
            {
                bool nueva = ahora - misEntra < 4f;
                DibujaMision(w, misTitulo, misDetalle, nueva ? BosqueGuion.MisionNueva : BosqueGuion.MisionCabecera,
                             nueva ? cRojo : cApagado, Mathf.Clamp01((ahora - misEntra) / 0.6f));
            }

            // ---- Aviso: la tecla E en su recuadro, junto al objeto, y el rótulo al lado (no mientras se elige en una conversación)
            if (!string.IsNullOrEmpty(aviso) && opTextos == null) DibujaAviso(w, h);

            // ---- Reloj ámbar, arriba a la derecha; la pista pasajera va debajo
            float bajoReloj = DibujaReloj(w);
            if (pistaTexto != null && ahora < pistaSale)
            {
                float a = Mathf.Clamp01((pistaSale - ahora) / 0.5f);
                // Hilo interfaz: una esquina de cuartilla con clip que asoma por el borde, con la palabra a lápiz.
                float entra = Mathf.Clamp01((ahora - (pistaSale - pistaDura)) / 0.3f);
                RotulosFog.Notificacion(w, bajoReloj + 8 * e, pistaTexto, sManoPeq, Mathf.Min(a, entra));
            }

            // ---- Brújula, arriba en el centro
            DibujaBrujula(w, ahora);

            // ---- Accesos (con el walkie abierto no: el aparato ocupa esa esquina)
            if (accesos && abierto == Modal.Ninguno) DibujaAccesos(w, h, ahora);
        }

        string avisoDe, avisoMayus;      // el rótulo con mayúscula inicial (se rehace solo cuando cambia)

        /// <summary>
        /// La tecla de usar en un recuadro fino, pegada al borde derecho del objeto que se mira, y el rótulo a su lado
        /// («Coger la linterna»). Si el objeto no cabe en pantalla o no se sabe dónde está, en el centro, donde iba antes.
        /// </summary>
        void DibujaAviso(float w, float h)
        {
            if (!ReferenceEquals(avisoDe, aviso))
            {
                avisoDe = aviso;
                avisoMayus = aviso;
            }
            // Hilo interfaz: la tecla de máquina de escribir y la acción en minúscula, sin caja, con una línea fina.
            float lado = PapelFog.LadoTecla(sHud);
            float total = RotulosFog.AnchoAccion(avisoMayus, sHud);
            float x, y;
            if (avisoEnObjeto)
            {
                x = Mathf.Clamp(avisoPunto.x * w + 5 * e, w * 0.30f, w * 0.72f - total * 0.5f);
                y = Mathf.Clamp((1f - avisoPunto.y) * h - lado * 0.5f, h * 0.30f, h * 0.68f);
            }
            else { x = w * 0.5f - total * 0.5f; y = h * 0.60f - lado * 0.5f; }
            RotulosFog.Accion(Mathf.Round(x), Mathf.Round(y), BosqueGuion.TeclaUsar, avisoMayus, sHud, 1f);
        }

        /// <summary>Reloj digital ámbar arriba a la derecha (guía, página 6). Devuelve la y donde acaba.</summary>
        float DibujaReloj(float w)
        {
            if (string.IsNullOrEmpty(hora)) return 6 * e;
            // Hilo interfaces 2: reloj de dígitos ámbar tras un cristal ahumado (guía, página 6). Si faltan las láminas o la
            // hora no es «HH:MM», la hora a máquina de antes.
            float bajo = RelojDigital(w);
            if (bajo > 0f) return bajo;
            // Hilo interfaz: la hora a máquina, sin caja, con sombra fina (VT323 queda para la emisora y el monitor).
            float tw = Ancho(sMisTitulo, hora), th = Renglon(sMisTitulo);
            Rect r = R(w - 8 * e - tw, 6 * e, tw + 2 * e, th);
            Texto(r, hora, sMisTitulo, cPensamiento, 0.95f, TextAnchor.MiddleLeft, false, true);
            Caja(R(r.x, r.yMax, tw, Mathf.Max(1f, Mathf.Round(e * 0.5f))), new Color(cPensamiento.r, cPensamiento.g, cPensamiento.b, 0.35f));
            return r.yMax + e;
        }

        /// <summary>Dígitos de siete segmentos (lámina «reloj_digitos»: 12 celdas de 44 × 72) en su ventanilla. 0 si no se pudo.</summary>
        float RelojDigital(float w)
        {
            var tira = LaminasFog.Textura("reloj_digitos");
            if (tira == null || !LaminasFog.Hay("reloj_caja")) return 0f;
            for (int i = 0; i < hora.Length; i++)
                if (!(hora[i] >= '0' && hora[i] <= '9') && hora[i] != ':') return 0f;
            float k = LaminasFog.Escala;
            Rect caja = new Rect(Mathf.Round(w - 8 * e - 196f * k), Mathf.Round(4 * e), Mathf.Round(196f * k), Mathf.Round(84f * k));
            LaminasFog.Encajada("reloj_caja", caja, 24f, 24f, 24f, 24f);
            const float CeldaW = 44f, CeldaH = 72f, Puntos = 18f;      // de los dos puntos solo se pinta el centro de su celda
            float alto = 58f * k, kd = alto / CeldaH;
            float total = 0f;
            for (int i = 0; i < hora.Length; i++) total += (hora[i] == ':' ? Puntos : CeldaW - 6f) * kd;
            float x = caja.center.x - total * 0.5f, y = caja.center.y - alto * 0.5f;
            Color encendido = new Color(1f, 0.66f, 0.22f, 0.96f), apagado = new Color(1f, 0.66f, 0.22f, 0.13f);
            for (int i = 0; i < hora.Length; i++)
            {
                char c = hora[i];
                if (c == ':')
                {
                    LaminasFog.Trozo("reloj_digitos", new Rect(x, y, Puntos * kd, alto), new Rect(10 * CeldaW + (CeldaW - Puntos) * 0.5f, 0f, Puntos, CeldaH), encendido);
                    x += Puntos * kd;
                    continue;
                }
                // Cada cifra se dibuja sin los 3 px de aire de cada lado de su celda, para que queden juntas.
                Rect dst = new Rect(x, y, (CeldaW - 6f) * kd, alto);
                LaminasFog.Trozo("reloj_digitos", dst, new Rect(11 * CeldaW + 3f, 0f, CeldaW - 6f, CeldaH), apagado);        // el «8» fantasma
                LaminasFog.Trozo("reloj_digitos", dst, new Rect((c - '0') * CeldaW + 3f, 0f, CeldaW - 6f, CeldaH), encendido);
                x += (CeldaW - 6f) * kd;
            }
            return caja.yMax + e;
        }

        /// <summary>
        /// Cinta de rumbos: se ven 150 grados, con una marca cada 15 y letra cada 45 (N, NE, E…). El norte es +z del mundo,
        /// igual que en el mapa. No señala objetivos: orientarse es cosa del sendero, los postes y las luces.
        /// </summary>
        void DibujaBrujula(float w, float ahora)
        {
            float ancho = Mathf.Round(Mathf.Min(140 * e, 0.34f * w));
            float cx = Mathf.Round(w * 0.5f), x0 = cx - ancho * 0.5f;
            float yLinea = 8 * e;
            float fino = Mathf.Max(1f, Mathf.Round(e * 0.5f));
            const float Vista = 75f;                               // grados a cada lado
            float pxGrado = ancho * 0.5f / Vista;
            float r = Mathf.Repeat(rumbo, 360f);

            // Hilo interfaces 2: la cinta va tras una ventanilla de cristal ahumado con marco de latón gastado y su índice.
            bool ventanilla = LaminasFog.Encajada("brujula_caja", new Rect(x0 - 5 * e, 3 * e, ancho + 10 * e, 18 * e), 24f, 24f, 24f, 24f);
            Caja(new Rect(x0, yLinea, ancho, fino), new Color(cTexto.r, cTexto.g, cTexto.b, 0.28f));
            float hPeq = Renglon(sPeq), hHud = Renglon(sHud);
            for (int k = Mathf.CeilToInt((r - Vista) / 15f); k * 15f <= r + Vista; k++)
            {
                float g = k * 15f;
                float x = Mathf.Round(cx + (g - r) * pxGrado);
                float borde = Mathf.Clamp01((Vista - Mathf.Abs(g - r)) / 20f);   // se desvanece hacia los extremos
                int i = ((k % 24) + 24) % 24;                      // 0…23, de 15 en 15 grados
                bool letra = i % 3 == 0, cardinal = i % 6 == 0;
                float alto = (cardinal ? 4 : letra ? 3 : 2) * fino;
                Caja(new Rect(x - fino * 0.5f, yLinea - alto, fino, alto), new Color(cTexto.r, cTexto.g, cTexto.b, (cardinal ? 0.9f : 0.5f) * borde));
                if (!letra) continue;
                string t = BosqueGuion.Rumbos[i / 3];
                if (cardinal) Texto(R(x - 20 * e, yLinea + e, 40 * e, hHud), t, sHud, cResaltado, borde, TextAnchor.UpperCenter, false, true);
                else Texto(R(x - 20 * e, yLinea + e + (hHud - hPeq) * 0.5f, 40 * e, hPeq), t, sPeq, cApagado, borde, TextAnchor.UpperCenter, false, true);
            }
            // El índice: una muesca fija en el centro, por encima de la cinta.
            if (!ventanilla) Caja(R(cx - e * 0.5f, yLinea - 5 * e, e, 3 * e), cResaltado);
        }

        // Iconos de 11×11, dibujados por código (el kit no trae): mapa plegado, cuaderno, walkie de antena y tablet.
        static readonly string[][] IconoFilas =
        {
            new[] { "###########", "#..#...#..#", "#..#...#..#", "#..#.#.#..#", "#..#...#..#", "#..#...#..#", "#.##...#..#", "#..#...##.#", "#..#...#..#", "#..#...#..#", "###########" },
            new[] { "..########.", ".#########.", ".##......#.", ".##.####.#.", ".##......#.", ".##.####.#.", ".##......#.", ".##......#.", ".##......#.", ".#########.", ".########.." },
            new[] { "...#.......", "...#.......", "...#.......", "..#######..", "..#.....#..", "..#.###.#..", "..#.....#..", "..#.###.#..", "..#.....#..", "..#######..", "..#######.." },
            new[] { "...........", ".#########.", "###########", "##.......##", "##.......##", "##...#...##", "##.......##", "##.......##", "###########", ".#########.", "..........." },
        };
        Texture2D[] iconos;

        Texture2D Icono(int cual)
        {
            if (iconos == null) iconos = new Texture2D[IconoFilas.Length];
            if (iconos[cual] != null) return iconos[cual];
            var filas = IconoFilas[cual];
            var px = new Color32[121];
            Color32 tinta = new Color32(255, 255, 255, 255), nada = new Color32(0, 0, 0, 0);
            for (int j = 0; j < 11; j++)
                for (int i = 0; i < 11; i++)
                    px[(10 - j) * 11 + i] = filas[j][i] == '#' ? tinta : nada;   // las texturas van de abajo arriba
            iconos[cual] = UiFog.Nueva(11, 11, px, TextureWrapMode.Clamp);
            return iconos[cual];
        }

        /// <summary>
        /// Accesos discretos abajo a la derecha: icono, tecla y nombre. Se avivan si hay algo nuevo que ver. El de la
        /// tablet sale cuando Daniel ya la lleva.
        /// </summary>
        void DibujaAccesos(float w, float h, float ahora)
        {
            // Hilo interfaz: sin iconos ni cajas: la tecla de máquina y la palabra, abajo a la derecha. Lo que tiene algo
            // nuevo se aviva (la palabra en ocre de bombilla y la tecla que late).
            bool late = Mathf.Repeat(ahora * 2f, 1f) < 0.5f;
            float lado = PapelFog.LadoTecla(sPeq);
            float y = h - 3 * e - lado;
            float x = w - 8 * e;
            if (tablet) x = Acceso(x, y, lado, "C", BosqueGuion.HudTablet, tabletAviso, late);
            x = Acceso(x, y, lado, "T", BosqueGuion.HudWalkie, walkieLlama, late);
            x = Acceso(x, y, lado, "J", BosqueGuion.HudDiario, diarioNuevo, late);
            Acceso(x, y, lado, "M", BosqueGuion.HudMapa, false, late);
        }

        /// <summary>Un acceso pintado de derecha a izquierda: devuelve la x donde acaba por la izquierda.</summary>
        float Acceso(float xDer, float y, float lado, string tecla, string nombre, bool aviso, bool late)
        {
            string t = nombre.ToLower(System.Globalization.CultureInfo.GetCultureInfo("es-ES"));
            float tw = Ancho(sPeq, t);
            float x = xDer - tw - 3 * e - lado;
            float alfa = aviso ? (late ? 1f : 0.6f) : 0.6f;
            PapelFog.Tecla(R(x, y, lado, lado), tecla, sPeq, aviso ? alfa : 0.75f);
            Texto(R(x + lado + 3 * e, y + (lado - Renglon(sPeq)) * 0.5f, tw + 2 * e, Renglon(sPeq)), t, sPeq, aviso ? cAmbar : cTexto, alfa, TextAnchor.UpperLeft, false, true);
            return x - 9 * e;
        }

        /// <summary>
        /// Hilo interfaz: la misión es una nota a lápiz en un trozo de cuartilla, arriba a la izquierda: la cabecera pequeña
        /// («nueva misión», «misión»), lo que hay que hacer con la letra de Daniel y el detalle debajo. Al cumplirla, se tacha.
        /// </summary>
        void DibujaMision(float w, string titulo, string detalle, string cabecera, Color colorCabecera, float alfa)
        {
            if (alfa <= 0.003f) return;
            float ancho = Mathf.Round(Mathf.Min(124 * e, 0.36f * w));
            float m = 7 * e;
            float dentro = ancho - 2 * m;
            float hCab = Renglon(sManoPeq);
            float hTit = Alto(sMano, titulo, dentro);
            float hDet = Alto(sManoPeq, detalle, dentro);
            float alto = m + hCab + hTit + (hDet > 0f ? e + hDet : 0f) + m;
            Rect r = R(6 * e, 6 * e, ancho, alto);
            bool hecho = cabecera == BosqueGuion.MisionHecha;
            Matrix4x4 antes = PapelFog.Hoja(r, TipoPapel.Cuartilla, PapelFog.Semilla(titulo), -1.1f, alfa, Color.white);
            float x = r.x + m, y = r.y + m - e;
            bool nueva = cabecera == BosqueGuion.MisionNueva;
            string cab = cabecera.ToLower(System.Globalization.CultureInfo.GetCultureInfo("es-ES"));
            PapelFog.Escribir(new Rect(x, y, dentro, hCab), cab, sManoPeq, Letra.Daniel, nueva ? PapelFog.Hex(0x7A2E22) : PapelFog.GrafitoClaro, alfa, TextAnchor.UpperLeft, false);
            y += hCab;
            PapelFog.Escribir(new Rect(x, y, dentro, hTit), titulo, sMano, Letra.Daniel, PapelFog.Grafito, alfa, TextAnchor.UpperLeft, true);
            if (hecho)
            {
                float wt = Mathf.Min(dentro, Ancho(sMano, titulo));
                float avance = Mathf.Clamp01((1.2f - (antHasta - Time.time)) / 0.4f);
                PapelFog.Trazo(new Vector2(x - e, y + Renglon(sMano) * 0.55f), new Vector2(x - e + (wt + 2 * e) * avance, y + Renglon(sMano) * 0.5f), PapelFog.Grosor * 1.3f, PapelFog.Grafito, alfa);
            }
            y += hTit + e;
            if (hDet > 0f) PapelFog.Escribir(new Rect(x, y, dentro, hDet), detalle, sManoPeq, Letra.Daniel, PapelFog.GrafitoClaro, alfa, TextAnchor.UpperLeft, true);
            GUI.matrix = antes;
        }

        void DibujaTarjeta(float w, float h)
        {
            float a = Mathf.Clamp01(tarAlfa);
            // Hilo interfaz: rótulo de telediario viejo (fecha y hora en blanco sobre negro, con la línea de barrido).
            bool pieLargo = !string.IsNullOrEmpty(tarPie) && tarPie.IndexOf('\n') >= 0;
            RotulosFog.Telediario(w, h, tarTitulo, tarCuerpo, pieLargo ? null : tarPie, a, sTarTitulo, sTarCuerpo, sTarPie);
            if (pieLargo)
                Texto(R(w * 0.1f, h * 0.70f, w * 0.8f, h * 0.27f), tarPie, sTarPie, cApagado, a, TextAnchor.MiddleCenter, true, true);
        }

        void DibujaPensamientos(float w, float h, float ahora, bool haySub, float techoSub, float zonaX, float zonaAncho)
        {
            float ancho = Mathf.Min(0.7f * w, zonaAncho - 12 * e);
            float x = zonaX + (zonaAncho - ancho) * 0.5f;
            // Borde inferior del más reciente (los viejos, encima): su renglón empieza en 0,80h; con subtítulo se apoya
            // justo encima de la caja (y de su etiqueta), que según los renglones que tenga cae entre 0,70h y 0,80h.
            float y = h * 0.80f + Renglon(sHud);
            if (haySub) y = Mathf.Min(y, techoSub - 2 * e);
            for (int i = pensamientos.Count - 1; i >= 0; i--)
            {
                var p = pensamientos[i];
                float a = Mathf.Min(Mathf.Clamp01((ahora - p.entra) / 0.2f), Mathf.Clamp01((p.sale - ahora) / 0.2f));
                float alto = Alto(sPensar, p.texto, ancho);     // Hilo interfaz: con la letra de Daniel
                y -= alto;
                Texto(R(x, y, ancho, alto), p.texto, sPensar, cPensamiento, a, TextAnchor.UpperCenter, true, true);
                y -= e;
            }
        }

        Color ColorHablante(string hablante)
        {
            if (hablante == BosqueGuion.Locutor) return cLocutor;
            if (hablante == BosqueGuion.Municipal || hablante == BosqueGuion.Cabo) return cAmbar;
            if (hablante == BosqueGuion.Relevo) return cRelevo;
            if (hablante == BosqueGuion.Daniel) return cTexto;
            if (hablante == BosqueGuion.Voz) return cRojo;
            if (hablante == BosqueGuion.Fred) return cFred;
            if (hablante == BosqueGuion.UnHombre) return cApagado;
            return cResaltado;
        }

        // ------------------------------------------------------------ Opciones de una conversación

        /// <summary>La caja de la lista: centrada, apoyada donde se apoya el subtítulo (a 22e del borde inferior).</summary>
        Rect RectOpciones(float w, float h)
        {
            // Hilo interfaz: sin panel; el mismo sitio que antes (apoyadas a 22e del borde inferior).
            float ancho = Mathf.Round(Mathf.Min(240 * e, 0.66f * w));
            float alto = escritas.Medir(opTextos, ancho);
            return R((w - ancho) * 0.5f, h - 22 * e - alto, ancho, alto);
        }

        /// <summary>Hilo interfaz: líneas a mano, sin panel, la marcada subrayada a lápiz; el pie con las teclas dibujadas.</summary>
        void DibujaOpciones(float w, float h, float ahora)
        {
            float a = Mathf.Clamp01((ahora - opEntra) / 0.2f);
            if (a <= 0.003f) return;
            Rect r = RectOpciones(w, h);
            PapelFog.Penumbra(r, 0.42f * a);
            escritas.Dibujar(r, opTextos, null, opElegida, -1, -1f, a, true, 2711);
            if (!string.IsNullOrEmpty(opPie))
                PapelFog.Pie(R(r.x - 40 * e, r.yMax + 3 * e, r.width + 80 * e, PapelFog.LadoTecla(sPeq)), opPie, sPeq, cTexto, 0.85f * a, TextAnchor.MiddleCenter, true);
        }

        // ------------------------------------------------------------ Pausa y confirmación de salida

        static readonly Color cPausa = Hex(0xD9B58E);
        static readonly Dictionary<string, string> espaciados = new Dictionary<string, string>();

        /// <summary>«PAUSA» → «P A U S A»: las mayúsculas espaciadas de la guía (IMGUI no tiene interletrado).</summary>
        static string Espaciado(string t)
        {
            string r;
            if (espaciados.TryGetValue(t, out r)) return r;
            var sb = new System.Text.StringBuilder(t.Length * 2);
            for (int i = 0; i < t.Length; i++) { if (i > 0) sb.Append(' '); if (t[i] == ' ') sb.Append("  "); else sb.Append(t[i]); }
            r = sb.ToString();
            espaciados[t] = r;
            return r;
        }

        /// <summary>Niebla que entra desde las esquinas: una textura pequeña, suavizada, más cerrada cuanto más lejos del centro.</summary>
        Texture2D Bruma()
        {
            if (bruma != null) return bruma;
            const int bw = 48, bh = 27;
            var px = new Color32[bw * bh];
            var rnd = new System.Random(12);
            for (int j = 0; j < bh; j++)
                for (int i = 0; i < bw; i++)
                {
                    float u = (i + 0.5f) / bw * 2f - 1f, v = (j + 0.5f) / bh * 2f - 1f;
                    float d = Mathf.Clamp01(Mathf.Sqrt(u * u * 0.85f + v * v * 0.95f));
                    float a = Mathf.Clamp01(0.10f + 0.80f * d * d + ((float)rnd.NextDouble() - 0.5f) * 0.10f);
                    px[j * bw + i] = new Color32(52, 62, 70, (byte)(a * 255f));
                }
            bruma = UiFog.Nueva(bw, bh, px, TextureWrapMode.Clamp);
            bruma.filterMode = FilterMode.Bilinear;
            return bruma;
        }

        void DibujaBruma(float w, float h, float alfa)
        {
            GUI.color = new Color(1f, 1f, 1f, alfa);
            GUI.DrawTexture(new Rect(0, 0, w, h), Bruma(), ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
        }

        /// <summary>Una opción de menú: letra beige; la marcada, dentro de un marco fino y con un triángulo delante.</summary>
        void OpcionDeMenu(Rect r, string texto, GUIStyle estilo, bool marcada, float a)
        {
            float fino = Mathf.Max(1f, Mathf.Round(e * 0.5f));
            if (marcada)
            {
                // Hilo interfaz: sin marco ni triángulo: la marcada, subrayada a lápiz.
                float tw = Mathf.Min(r.width, Ancho(estilo, texto));
                PapelFog.Subrayado(r.center.x - tw * 0.5f, r.center.x + tw * 0.5f, r.center.y + Renglon(estilo) * 0.5f, cPausa, a, texto.Length);
            }
            Texto(r, texto, estilo, cPausa, a * (marcada ? 1f : 0.85f), TextAnchor.MiddleCenter, false, true);
        }

        void DibujaPausa(float w, float h)
        {
            float a = Mathf.Clamp01((Time.unscaledTime - pausaEntra) / 0.25f);
            Caja(new Rect(0, 0, w, h), new Color(0.03f, 0.04f, 0.05f, 0.45f * a));
            DibujaBruma(w, h, a);
            if (pausaPantalla == 1)
            {
                // Menú de pausa (página 2 de la guía). En el bosque no hay opciones ni menú principal: Reanudar y Salir.
                float ht = Renglon(sPausaTitulo);
                Texto(R(0, h * 0.37f - ht * 0.5f, w, ht), Espaciado(BosqueGuion.PausaTitulo), sPausaTitulo, cPausa, a, TextAnchor.MiddleCenter, false, true);
                float ancho = Mathf.Round(Mathf.Min(0.42f * w, 190 * e)), alto = Renglon(sPausaOpcion) + 6 * e, x = (w - ancho) * 0.5f;
                OpcionDeMenu(R(x, h * 0.50f - alto * 0.5f, ancho, alto), Espaciado(BosqueGuion.PausaReanudar), sPausaOpcion, pausaMarcada == 0, a);
                OpcionDeMenu(R(x, h * 0.50f - alto * 0.5f + alto + 4 * e, ancho, alto), Espaciado(BosqueGuion.PausaSalir), sPausaOpcion, pausaMarcada == 1, a);
                Texto(R(0, h - 10 * e - Renglon(sPeq), w, Renglon(sPeq)), BosqueGuion.PausaPie, sPeq, cTexto, 0.8f * a, TextAnchor.MiddleCenter, false, true);
            }
            else
            {
                // «¿Salir del juego?» (página 12): Cancelar, marcada al abrir, y Salir; debajo, Esc vuelve.
                float hq = Renglon(sPregunta);
                Texto(R(0, h * 0.40f - hq * 0.5f, w, hq), BosqueGuion.SalirPregunta, sPregunta, cResaltado, a, TextAnchor.MiddleCenter, false, true);
                float alto = Renglon(sPregunta) + 5 * e, ancho = Mathf.Round(Mathf.Max(Ancho(sPregunta, BosqueGuion.SalirCancelar), Ancho(sPregunta, BosqueGuion.SalirSi)) + 28 * e);
                float y = h * 0.50f - alto * 0.5f, hueco = 8 * e;
                OpcionDeMenu(R(w * 0.5f - hueco * 0.5f - ancho, y, ancho, alto), BosqueGuion.SalirCancelar, sPregunta, pausaMarcada == 0, a);
                OpcionDeMenu(R(w * 0.5f + hueco * 0.5f, y, ancho, alto), BosqueGuion.SalirSi, sPregunta, pausaMarcada == 1, a);
                // «Esc  Volver»
                float th = Renglon(sHud), lado = th + 2 * e, tw = Ancho(sHud, BosqueGuion.TeclaEsc) + 4 * e, vw = Ancho(sHud, BosqueGuion.SalirVolver);
                float fino = Mathf.Max(1f, Mathf.Round(e * 0.5f));
                Rect t = R(w * 0.5f - (tw + 4 * e + vw) * 0.5f, h * 0.60f, tw, lado);
                Color c = new Color(cResaltado.r, cResaltado.g, cResaltado.b, 0.9f * a);
                Caja(new Rect(t.x, t.y, t.width, fino), c); Caja(new Rect(t.x, t.yMax - fino, t.width, fino), c);
                Caja(new Rect(t.x, t.y + fino, fino, t.height - 2 * fino), c); Caja(new Rect(t.xMax - fino, t.y + fino, fino, t.height - 2 * fino), c);
                Texto(t, BosqueGuion.TeclaEsc, sHud, cResaltado, a, TextAnchor.MiddleCenter, false, false);
                Texto(R(t.xMax + 4 * e, t.y, vw + 2 * e, lado), BosqueGuion.SalirVolver, sHud, cResaltado, a, TextAnchor.MiddleLeft, false, true);
            }
        }

        static readonly string[] Cifras = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };
        static string Cifra(int n) { return n >= 0 && n < Cifras.Length ? Cifras[n] : n.ToString(); }

        const string Separador = "  ·  ";

        // Hilo interfaz: el blanco roto de los subtítulos y las versalitas del hablante («F R E D»).
        static readonly Color cBlancoRoto = Hex(0xD8D2C4);
        static readonly Dictionary<string, string> versalitas = new Dictionary<string, string>();

        static string Versalita(string t)
        {
            if (string.IsNullOrEmpty(t)) return t;
            string r;
            if (versalitas.TryGetValue(t, out r)) return r;
            r = Espaciado(t.ToUpper(System.Globalization.CultureInfo.GetCultureInfo("es-ES")));
            versalitas[t] = r;
            return r;
        }

        // Medidas de la caja del subtítulo (las calcula MideSubtitulo en cada repintado y las usa DibujaSubtitulo).
        Rect subCaja;
        float subPad, subAltoHabla, subAltoTexto;
        bool subCompacto;

        /// <summary>Mide la caja del subtítulo y devuelve la y más alta que ocupa (contando la etiqueta de origen de fuera).</summary>
        float MideSubtitulo(float w, float h, bool compacto, float zonaX, float zonaAncho)
        {
            bool hayHabla = !string.IsNullOrEmpty(subHabla), hayOrigen = !string.IsNullOrEmpty(subOrigen);
            float ancho = Mathf.Round(Mathf.Min(Mathf.Min(300 * e, 0.72f * w), zonaAncho - 8 * e));
            subCompacto = compacto;
            subPad = (compacto ? 3 : 4) * e;                    // el filete de la caja ocupa las dos primeras filas
            subAltoTexto = Alto(sSub, subTexto, ancho - 24 * e);
            subAltoHabla = hayHabla ? Renglon(sVersalita) + e : 0f;          // Hilo interfaz: versalitas
            if (compacto && hayOrigen) subAltoHabla = Mathf.Max(subAltoHabla, Renglon(sOrigenSub));
            float alto = subPad + subAltoHabla + subAltoTexto + subPad;
            float y1 = h - (compacto ? 3 : 22) * e;
            subCaja = R(zonaX + (zonaAncho - ancho) * 0.5f, y1 - alto, ancho, alto);
            return subCaja.y - (hayOrigen && !compacto ? Renglon(sOrigenSub) : 0f);
        }

        void DibujaSubtitulo(float ahora)
        {
            float a = Mathf.Min(Mathf.Clamp01((ahora - subEntra) / 0.15f), Mathf.Clamp01((subSale - ahora) / 0.25f));
            if (a <= 0.003f) return;
            bool hayHabla = !string.IsNullOrEmpty(subHabla), hayOrigen = !string.IsNullOrEmpty(subOrigen);
            bool compacto = subCompacto;
            Rect r = subCaja;
            float mx = 12 * e;
            float pad = subPad;
            float anchoTexto = r.width - 2 * mx;
            float hTexto = subAltoTexto;
            bool origenDentro = compacto && hayOrigen;
            float hHabla = subAltoHabla;

            // Hilo interfaz: sin caja. Texto blanco roto con sombra fina; el hablante en versalitas pequeñas.
            PapelFog.Penumbra(r, 0.42f * a);              // oscurece sin bordes: se lee sobre la niebla clara del día

            float y = r.y + pad;
            if (origenDentro)
            {
                // «LOCUTOR  ·  TELE · CADENA REGIONAL» en un renglón, centrado como grupo.
                string vh = hayHabla ? Versalita(subHabla) : null;
                float wh = hayHabla ? Ancho(sVersalita, vh) : 0f;
                float ws = hayHabla ? Ancho(sVersalita, Separador) : 0f;
                float wo = Ancho(sOrigenSub, subOrigen);
                float x = r.x + (r.width - (wh + ws + wo)) * 0.5f;
                if (hayHabla)
                {
                    Texto(R(x, y, wh, hHabla), vh, sVersalita, ColorHablante(subHabla), a, TextAnchor.MiddleLeft, false, true);
                    Texto(R(x + wh, y, ws, hHabla), Separador, sVersalita, cApagado, a, TextAnchor.MiddleLeft, false, true);
                }
                Texto(R(x + wh + ws, y, wo, hHabla), subOrigen, sOrigenSub, cApagado, a, TextAnchor.MiddleLeft, false, true);
            }
            else if (hayHabla)
                Texto(R(r.x + mx, y, anchoTexto, hHabla), Versalita(subHabla), sVersalita, ColorHablante(subHabla), a, TextAnchor.MiddleCenter, false, true);

            Texto(R(r.x + mx, y + hHabla, anchoTexto, hTexto), subTexto, sSub, cBlancoRoto, a, TextAnchor.UpperCenter, true, true);

            if (hayOrigen && !compacto)
            {
                float ho = Renglon(sOrigenSub);
                Texto(R(r.x + 2 * e, r.y - ho, r.width, ho), subOrigen, sOrigenSub, cApagado, a, TextAnchor.LowerCenter, false, true);
            }
        }
    }
}
