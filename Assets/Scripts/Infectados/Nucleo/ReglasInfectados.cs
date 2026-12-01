using System;
using System.Collections.Generic;

namespace TheFog.Infectados
{
    /// <summary>
    /// Todo lo ajustable del sistema de infectados. Se lee de Assets/Resources/Infectados/infectados.json (JsonUtility en
    /// Unity, System.Text.Json en la prueba de fuera); si falta el archivo, valen estos valores por defecto.
    /// Núcleo puro: sin UnityEngine.
    /// </summary>
    [Serializable]
    public class ReglasInfectados
    {
        // ------------------------------------------------------------ Etapas (GUION_MAESTRO §5; propuesta pendiente de aprobar, §11.5)

        /// <summary>Etapa desde la que caza en un interior a oscuras (sin ninguna luz). Guion: 2.</summary>
        public int etapaCazaInterior = 2;
        /// <summary>Etapa desde la que caza de noche en cualquier sitio sin luz cálida. Guion: 3.</summary>
        public int etapaCazaNoche = 3;
        /// <summary>Etapa desde la que, con la bombilla del porche apagada, llega como cazador y no llama.
        /// Por coherencia con las etapas (el porche es fuera), 3. Con 1 o 2 se aplica la regla de la bombilla a secas.</summary>
        public int etapaCazadorPorche = 3;

        // ------------------------------------------------------------ Cruces (CANON_Y_MOTOR: «Encuentros con cazadores»)

        /// <summary>Máximo de cazadores sueltos a la vez en la escena. Unos pocos, nunca decenas.</summary>
        public int topeSueltos = 3;
        /// <summary>Probabilidad de que haya cruce en una ocasión (salir de noche, quedarse fuera…) el primer día y sin niebla.</summary>
        public float probBase = 0.10f;
        /// <summary>Lo que sube cada día que pasa (jueves = día 1).</summary>
        public float probPorDia = 0.10f;
        /// <summary>Lo que sube con cada punto de niebla global (0–5).</summary>
        public float probPorNiebla = 0.06f;
        /// <summary>Techo de la probabilidad. Nunca es seguro: siempre puede no haber nadie.</summary>
        public float probMax = 0.85f;
        /// <summary>Cuántos pueden salir en un mismo cruce como mucho (antes del tope). Más de uno, solo con niebla alta.</summary>
        public int maxPorCruce = 2;
        /// <summary>Niebla a partir de la cual un cruce puede traer a más de uno.</summary>
        public int nieblaVarios = 3;
        /// <summary>Probabilidad de que venga uno más (si cabe) cuando la niebla llega a nieblaVarios.</summary>
        public float probOtroMas = 0.35f;
        /// <summary>Si no hay ningún vecino infectado suelto, ¿puede haber un cazador sin nombre (alguien de Vértice, del
        /// turno de noche, de los que se fueron en el 79)? false: solo cazan los que el motor ha infectado.</summary>
        public bool permitirSinNombre = true;
        /// <summary>Etapa que se da al cazador sin nombre (los del monte: 4).</summary>
        public int etapaSinNombre = 4;
        /// <summary>Ocasiones (contexto del cruce) y lo que suman o restan a la probabilidad. Vacío = las de por defecto.</summary>
        public List<AjusteOcasion> ocasiones = new List<AjusteOcasion>();

        // ------------------------------------------------------------ Cazador (CALIDAD §3, «Fase cazadora»)

        /// <summary>Segundos que se queda quieto mirando antes de correr (unos dos).</summary>
        public float segundosMirada = 2.0f;
        /// <summary>Variación de la mirada, ± (con la semilla del cazador). Que no sea un reloj.</summary>
        public float variacionMirada = 0.35f;
        /// <summary>Si deja de ver a Daniel durante la mirada más de esto, no arranca: pierde el rastro.</summary>
        public float toleranciaMiradaSinVer = 0.8f;
        /// <summary>Segundos corriendo sin ver a Daniel hasta perder el rastro.</summary>
        public float segundosSinVerHastaPerder = 3.0f;
        /// <summary>Segundos que busca donde le vio por última vez antes de volver a lo suyo.</summary>
        public float segundosBuscando = 6.0f;
        /// <summary>Segundos que retrocede ante la luz cálida o el calor.</summary>
        public float segundosRetroceso = 4.0f;
        /// <summary>Tras retroceder o perder el rastro, segundos en los que no vuelve a fijarse en Daniel.</summary>
        public float segundosEnfriamiento = 5.0f;
        /// <summary>Distancia (m) a la que alcanza a Daniel.</summary>
        public float distanciaAlcance = 1.1f;
        /// <summary>Distancia (m) a la que puede ver a Daniel sin niebla. La niebla la recorta (ver distanciaVista).</summary>
        public float distanciaVistaMax = 28f;
        /// <summary>Distancia (m) mínima de vista con la niebla más espesa.</summary>
        public float distanciaVistaMin = 9f;
        /// <summary>Ángulo total (grados) del campo de visión. Lo de atrás no lo ve, pero lo oye (distanciaOido).</summary>
        public float anguloVista = 140f;
        /// <summary>Distancia (m) a la que oye a Daniel correr (andando, la mitad; quieto, nada).</summary>
        public float distanciaOido = 10f;
        /// <summary>Velocidad andando, en pie (m/s). Despacio.</summary>
        public float velocidadAndar = 0.7f;
        /// <summary>Velocidad de la carrera a cuatro patas (m/s). Más que Daniel corriendo (4,5): no se le gana corriendo,
        /// se le gana con luz, con una puerta o en la furgoneta.</summary>
        public float velocidadCarrera = 6.2f;
        /// <summary>Segundos que tarda en pasar de pie a cuatro patas al arrancar (la transición).</summary>
        public float segundosTransicion = 0.45f;
        /// <summary>Radio (m) alrededor de una luz cálida en el que no entra.</summary>
        public float radioLuzCalida = 4.5f;

        // ------------------------------------------------------------ Aparición (que se le vea poco)

        /// <summary>Distancia (m) a Daniel a la que aparece: media distancia, dentro de la niebla.</summary>
        public float distanciaAparicionMin = 22f;
        public float distanciaAparicionMax = 34f;
        /// <summary>Nunca aparece dentro de este ángulo (grados, a cada lado) delante de la cámara.</summary>
        public float anguloFueraDeVista = 70f;
        /// <summary>Segundos máximos entre que se decide el cruce y aparece (silencio de antes).</summary>
        public float retrasoMaxAparicion = 25f;

        // ------------------------------------------------------------ Lo que deja al alcanzar a Daniel

        /// <summary>Bandera que queda cuando un cazador alcanza a Daniel (la lee el sistema de muertes y el motor).</summary>
        public string banderaAlcanzado = "alcanzado_cazador";
        /// <summary>Muertes de muertes.json que pueden servir, por orden: la primera cuyas condiciones se cumplan.
        /// La primera (cazador_noche) está pedida al hilo de finales y aún no existe: hasta entonces se usan las demás.</summary>
        public List<string> muertesCandidatas = new List<string> { "cazador_noche", "exposicion_noche", "niebla_sin_linterna", "tarareo_monte", "camara03" };
        /// <summary>La que se enseña si ninguna candidata cumple sus condiciones.</summary>
        public string muertePorDefecto = "cazador_noche";
        /// <summary>Lo mismo cuando le alcanza un infectado DENTRO de la cabaña (noche_ventana, «Esperar a que sea de día»).</summary>
        public List<string> muertesDentro = new List<string> { "infectado_dentro" };
        public string muerteDentroPorDefecto = "infectado_dentro";
        /// <summary>Si es false, «Salir a echar gasolina» con un cazador en la puerta no mata (solo deja la bandera).</summary>
        public bool luzBajaAlcanza = true;

        public float ProbabilidadOcasion(string ocasion)
        {
            foreach (var o in Ocasiones())
                if (o != null && o.id == ocasion) return o.ajuste;
            return 0f;
        }

        public bool OcasionConocida(string ocasion)
        {
            foreach (var o in Ocasiones()) if (o != null && o.id == ocasion) return true;
            return false;
        }

        public List<AjusteOcasion> Ocasiones()
        {
            return ocasiones != null && ocasiones.Count > 0 ? ocasiones : PorDefecto;
        }

        /// <summary>Ocasiones del guion en que el sistema de infectados decide si hay algo fuera.</summary>
        public static readonly List<AjusteOcasion> PorDefecto = new List<AjusteOcasion>
        {
            new AjusteOcasion { id = Ocasion.NocheFuera, ajuste = 0.15f, nota = "tarde_ultima_parada «Una más» o quedarse en Valdara al irse la luz" },
            new AjusteOcasion { id = Ocasion.Generador, ajuste = 0f, nota = "noche_generador «Salir a arrancarlo» (desde el viernes y con niebla)" },
            new AjusteOcasion { id = Ocasion.LuzBaja, ajuste = 0f, nota = "noche_luz_baja «Salir a echar gasolina»: decide la etapa del que está en la puerta" },
            new AjusteOcasion { id = Ocasion.Puerta, ajuste = 0f, nota = "noche con la bombilla apagada y niebla 2 o más: ¿llega un cazador a la puerta? (noche_mirilla)" },
            new AjusteOcasion { id = Ocasion.InteriorOscuro, ajuste = 0f, nota = "un interior sin luz (sótano, casa a oscuras, apagón)" },
        };
    }

    /// <summary>Ajuste de probabilidad de una ocasión de cruce.</summary>
    [Serializable]
    public class AjusteOcasion
    {
        public string id;
        public float ajuste;
        public string nota;
    }

    /// <summary>Ocasiones conocidas (los ids de AjusteOcasion).</summary>
    public static class Ocasion
    {
        public const string NocheFuera = "noche_fuera";
        public const string Generador = "generador";
        public const string LuzBaja = "luz_baja";
        public const string Puerta = "puerta";
        public const string InteriorOscuro = "interior_oscuro";
    }

    /// <summary>Raíz de Resources/Infectados/infectados.json.</summary>
    [Serializable]
    public class DatosInfectados
    {
        public int version = 1;
        public string nota;
        public ReglasInfectados reglas = new ReglasInfectados();
        public SonidosCazador sonidos = new SonidosCazador();
    }

    /// <summary>
    /// Rutas de Resources de los sonidos del cazador. Los que hay ahora son provisionales, sacados de los 82 WAV del hilo
    /// de sonido (Audio/Inquietante); los que faltan están pedidos en docs/hilos/infectados.md. Si una lista va vacía o
    /// sus rutas no existen, esa capa se calla (nunca se sustituye por un pitido).
    /// </summary>
    [Serializable]
    public class SonidosCazador
    {
        /// <summary>Respiración baja mientras anda o espera (bucle o sueltas).</summary>
        public List<string> respiracion = new List<string>();
        /// <summary>Tarareo lejano (etapa 3 o más, en la niebla), muy de vez en cuando.</summary>
        public List<string> tarareo = new List<string>();
        /// <summary>Pasos en pie, arrastrando un pie (la cojera).</summary>
        public List<string> pasosPie = new List<string>();
        /// <summary>Apoyos a cuatro patas: se encadenan en grupos de cuatro, rápidos y desiguales.</summary>
        public List<string> apoyos = new List<string>();
        /// <summary>Ropa húmeda al moverse (al arrancar y en la carrera).</summary>
        public List<string> ropa = new List<string>();
        /// <summary>Uñas en madera (la puerta, el tejado).</summary>
        public List<string> unas = new List<string>();
        /// <summary>La carga contra la puerta.</summary>
        public List<string> golpePuerta = new List<string>();
        /// <summary>Lo que se oye al retroceder ante la luz (un roce, una respiración que se corta).</summary>
        public List<string> retroceso = new List<string>();
        /// <summary>Volumen general (0–1).</summary>
        public float volumen = 0.85f;
        /// <summary>Distancia (m) a la que se oye del todo y a la que deja de oírse.</summary>
        public float distanciaMin = 2.5f;
        public float distanciaMax = 40f;
    }
}
