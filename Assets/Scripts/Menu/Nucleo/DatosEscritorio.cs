using System;
using System.Collections.Generic;

namespace TheFog.Menu
{
    /// <summary>
    /// Hilo menú 2: lo que se ajusta del menú del escritorio sin tocar código (bloque «escritorio» de
    /// Resources/Menu/menu.json): la secuencia de arranque, la vida del escritorio (lámpara y niebla), la música y los
    /// créditos. Si falta el bloque o algún campo, valen los de aquí.
    /// </summary>
    [Serializable]
    public class DatosEscritorio
    {
        public string fondo = "Menu/menu_fondo";
        public DatosArranque arranque = new DatosArranque();
        public DatosVida vida = new DatosVida();
        public DatosMusica musica = new DatosMusica();
        public DatosSonidosEscritorio sonidos = new DatosSonidosEscritorio();
        public DatosAmbiente ambiente = new DatosAmbiente();
        public List<LineaCredito> creditos = new List<LineaCredito>();
    }

    /// <summary>La secuencia de arranque: negro, LDF (fundido simple), Tronkstudios (se forma en la niebla), negro.</summary>
    [Serializable]
    public class DatosArranque
    {
        public float negroInicial = 1.2f;
        public float entrePantallas = 0.8f;
        public float negroFinal = 0.9f;
        /// <summary>Clave en PlayerPrefs: 1 cuando la secuencia se ha visto entera una vez (desde entonces se puede saltar).</summary>
        public string clavePlayerPrefs = "thefog.arranque.visto";

        // LDF: la imagen sola (ya lleva «GAME BY»), fundido de entrada, quieta y fundido de salida.
        public string logoLdf = "Logos/ldf";
        /// <summary>Recorte de la imagen (x0, y0, x1, y1, de 0 a 1 con el origen arriba a la izquierda): lo que tiene dibujo.</summary>
        public float[] recorteLdf = { 0.375f, 0.065f, 0.63f, 0.845f };
        /// <summary>Alto del logo de LDF, en proporción al alto de la pantalla.</summary>
        public float altoLdf = 0.36f;
        public float ldfEntrada = 1.1f, ldfQuieto = 1.5f, ldfSalida = 1.1f;   // Josemi: fundidos suaves de 1–1,2 s y 1,5 s quieto

        // Tronkstudios: la niebla se junta, el logo se revela desde dentro, la niebla se va, el logo limpio y fundido.
        public string logoTronk = "Logos/tronkstudios";
        public string textoTronk = "with the participation of";
        /// <summary>Ancho del logo de Tronkstudios, en proporción al alto de la pantalla (el logo es apaisado).</summary>
        public float anchoTronk = 0.62f;
        public float tronkNieblaEntra = 1.3f;     // las nubes llegan y se espesan
        public float tronkRevelaDesde = 0.55f;    // segundo en que empieza a asomar el logo
        public float tronkRevela = 2.0f;          // lo que tarda la máscara de ruido en llenarse
        public float tronkTextoUmbral = 0.72f;    // el texto sale cuando el logo ya es legible (progreso de la revelación)
        public float tronkNieblaSale = 1.0f;      // la niebla se disipa alrededor
        public float tronkLimpio = 0.45f;         // el logo solo, nítido
        public float tronkSalida = 0.8f;          // fundido a negro
        public int semillaNiebla = 1987;
    }

    /// <summary>La poca vida del escritorio: la lámpara que falla de vez en cuando y un hilo de niebla. Nunca a la vez.</summary>
    [Serializable]
    public class DatosVida
    {
        public float lamparaCadaMin = 25f, lamparaCadaMax = 70f;
        public float falloDuracionMin = 0.2f, falloDuracionMax = 0.8f;
        public int parpadeosMin = 1, parpadeosMax = 3;
        /// <summary>Probabilidad de que, al final del fallo, la lámpara se quede un instante a media luz.</summary>
        public float probMediaLuz = 0.35f;
        public float mediaLuz = 0.5f, mediaLuzDuracionMin = 0.25f, mediaLuzDuracionMax = 0.6f;
        /// <summary>Cuánto oscurece la zona que alumbra el flexo cuando la lámpara se apaga del todo (0 a 1).</summary>
        public float oscuridadMaxima = 0.86f;
        public float chasquidoVolumen = 0.05f;

        public float nieblaCadaMin = 40f, nieblaCadaMax = 90f;
        public float nieblaDuracionMin = 6f, nieblaDuracionMax = 12f;
        /// <summary>Opacidad de cada bocanada del hilo de niebla (se suman unas pocas: el hilo queda muy tenue).</summary>
        public float nieblaAlfa = 0.055f;
        /// <summary>Segundos mínimos entre un fallo de la lámpara y un hilo de niebla (y al revés).</summary>
        public float separacion = 4f;

        // La pantalla del monitor
        public float barridoAlfa = 0.16f;          // líneas de barrido
        public float bandaAlfa = 0.035f;           // la banda clara que baja despacio
        public float bandaPeriodo = 9f;
        public float parpadeoPantalla = 0.012f;    // casi imperceptible
    }

    [Serializable]
    public class DatosMusica
    {
        /// <summary>Resources/Audio/Menu/musica_menu.ogg (o .wav): la hace Josemi. Si no está, una nota sostenida muy baja.</summary>
        public string recurso = "Audio/Menu/musica_menu";
        public float volumen = 0.22f;
        public float fundidoEntrada = 5f;
        public float fundidoSalida = 0.9f;
    }

    /// <summary>
    /// Una línea de los créditos. tipo: «titulo», «seccion», «linea», «texto», «logo» (con logo, recorte y alto, este en
    /// proporción al alto de la pantalla del monitor) o «hueco».
    /// </summary>
    [Serializable]
    public class LineaCredito
    {
        public string tipo = "linea";
        public string texto = "";
        public string logo = "";
        public float[] recorte;
        public float alto = 0.1f;
    }

    /// <summary>Hilo menú 2: los sonidos de ordenador antiguo del menú (bloque «escritorio.sonidos» de menu.json).</summary>
    [Serializable]
    public class DatosSonidosEscritorio
    {
        // Recursos de Resources/ (vacío: se genera por código). Los de serie son los sintetizados de tools/prepara_audio.py.
        public string teclaRecurso = "Audio/Sint/boton_clic";
        public string teclaFirmeRecurso = "Audio/Sint/interruptor_clic";
        public string siseoRecurso = "Audio/Sint/tele_zumbido_bucle";
        public string ventiladorRecurso = "";
        public string tuboRecurso = "";
        public string estaticaRecurso = "";
        public string pitidoRecurso = "";
        public string chasquidoRecurso = "";

        // Al moverse por las opciones (teclado, mando o ratón al entrar en una opción nueva): un «blip» seco y grave del
        // altavoz interno, de 30–60 ms, con una variación mínima de tono. seleccionRecurso vacío: generado por código.
        public string seleccionRecurso = "";

        // Coordinador, 2/12/2026 (Josemi: «que suene como un ordenador real»): el ordenador es un PC de 1987 (Amstrad
        // PC1512). Teclado: cada tecla suena como una tecla de muelle (varias tomas, una al azar); INTRO, la tecla grande.
        // Ratón: el clic del botón; al moverlo, la bola rodando (sube con la velocidad; quieto no suena). Al empezar
        // partida, la disquetera. Los genera tools/menu/sonidos_ordenador.py. Si faltan, se usa lo de antes.
        public string[] teclaRecursos = new string[0];
        public string[] enterRecursos = new string[0];
        public string[] ratonClicRecursos = new string[0];
        public string ratonRodarRecurso = "";
        public string disqueteraRecurso = "";
        public float teclaOrdenadorVolumen = 0.3f;
        public float enterVolumen = 0.36f;
        public float ratonClicVolumen = 0.3f;
        public float ratonRodarVolumen = 0.05f;
        public float ratonRodarVelocidad = 900f;     // píxeles por segundo a los que la bola suena entera
        public float disqueteraVolumen = 0.22f;
        public float variacionTono = 0.04f;          // ± en el tono de cada toma
        public bool blipAlPasarRaton = false;        // el «blip» del altavoz al pasar el ratón (un PC real no suena)
        public float seleccionVolumen = 0.07f;
        public float seleccionFrecuencia = 240f;
        public float seleccionDuracion = 0.045f;
        public float seleccionVariacion = 0.035f;   // ± en el tono, para que no canse
        public float teclaVolumen = 0.16f;
        public float teclaFirmeVolumen = 0.22f;
        public float volverTono = 0.82f;           // la tecla de volver, un poco más grave
        public float pitidoVolumen = 0.05f;
        public float pitidoFrecuencia = 330f;      // altavoz interno, corto y grave
        public float pitidoDuracion = 0.085f;
        public float tuboVolumen = 0.14f;
        public float estaticaVolumen = 0.06f;
        public float siseoVolumen = 0.012f;        // casi imperceptible
        public float ventiladorVolumen = 0.028f;   // lejano
        public float fondoFundido = 3f;

        // La lámpara: el zumbido de la bombilla, que se corta en cada parpadeo, y el «tink» del filamento al volver.
        public string zumbidoRecurso = "Audio/Sint/zumbido_electrico_bucle";
        public float zumbidoVolumen = 0.012f;
        public float zumbidoTonoMediaLuz = 0.88f;  // a media luz, el zumbido baja de tono un instante
        public string tinkRecurso = "";
        public float tinkVolumen = 0.02f;

        // El hilo de niebla: un soplo de aire frío que entra y sale con él y, a veces, un crujido de la madera.
        public string soploRecurso = "Audio/Inquietante/Aire/niebla_rendija_bucle";
        public float soploVolumen = 0.018f;
        public string[] crujidoRecursos = { "Audio/Real/madera_cruje_1", "Audio/Real/madera_cruje_2", "Audio/Real/madera_cruje_3" };
        public float crujidoVolumen = 0.03f;
        public float crujidoProb = 0.4f;
    }

}
