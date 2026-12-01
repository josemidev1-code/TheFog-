using System;
using System.Collections.Generic;

namespace TheFog.Partida
{
    // Clases de DATOS del motor de partida: lo que se lee de los JSON de Assets/Resources/Cartas y Assets/Resources/Vecinos.
    // Núcleo puro: sin UnityEngine, para poder compilarlo y simularlo fuera de Unity (tools/simulador_partida).
    // Reglas para que valgan a la vez con JsonUtility (Unity) y System.Text.Json (simulador):
    //   - solo campos públicos, nada de propiedades ni diccionarios;
    //   - cada archivo JSON es UN objeto en la raíz (JsonUtility no admite arrays en la raíz);
    //   - JsonUtility deja los campos ausentes a su valor por defecto y el simulador los deja a null:
    //     el código usa siempre Lista.De(...) / Texto.De(...) para tratar los dos casos igual.
    //   - sin comentarios dentro de los JSON (JsonUtility no los acepta).

    /// <summary>Modificador de peso: si se cumplen sus condiciones, suma (o resta) al peso y, si multiplica &gt; 0, lo multiplica.</summary>
    [Serializable]
    public class ModificadorPeso
    {
        public List<string> condiciones = new List<string>();
        public float suma;
        /// <summary>0 o negativo = no multiplica (JsonUtility pone 0 si el campo falta).</summary>
        public float multiplica;
    }

    /// <summary>Una opción de una carta.</summary>
    [Serializable]
    public class OpcionCarta
    {
        public string texto;
        /// <summary>Si no se cumplen, la opción se muestra apagada y no se puede elegir.</summary>
        public List<string> condiciones = new List<string>();
        /// <summary>Efectos con la gramática del contrato (IEstadoPartida) y las extensiones del motor (ver EstadoPartida).</summary>
        public List<string> efectos = new List<string>();
        /// <summary>Texto que se enseña tras elegir (puede ir vacío).</summary>
        public string resultado;
        /// <summary>Id de la carta que abre esta opción (cadena). Vacío = ninguna.</summary>
        public string abre;
        /// <summary>Días de espera hasta que la carta abierta puede salir (0 = en la próxima fase válida, incluso hoy).</summary>
        public int retraso;
    }

    /// <summary>Párrafo que se añade al texto de una carta si se cumplen sus condiciones (los personajes recuerdan, los detalles cambian).</summary>
    [Serializable]
    public class MatizTexto
    {
        public List<string> condiciones = new List<string>();
        public string texto;
    }

    /// <summary>Una carta de evento. Un archivo JSON por carta.</summary>
    [Serializable]
    public class CartaDatos
    {
        public string id;
        /// <summary>puerta, radio, camaras, casa, exterior, personaje, cadena.</summary>
        public string tipo;
        public string titulo;
        /// <summary>Fases en que puede salir: manana, dia, tarde, noche, madrugada. Vacío = cualquiera.</summary>
        public List<string> fases = new List<string>();
        /// <summary>Días en que puede salir (1–5). Vacío = cualquiera.</summary>
        public List<int> dias = new List<int>();
        public List<string> condiciones = new List<string>();
        public float peso = 10f;
        public List<ModificadorPeso> modificadores = new List<ModificadorPeso>();
        /// <summary>true = sale como mucho una vez por partida.</summary>
        public bool unaVez = true;
        /// <summary>true = si se cumplen sus condiciones, sale antes que las demás (sin sorteo). Para escenas fijas.</summary>
        public bool obligatoria;
        /// <summary>true = solo sale cuando otra carta la abre (eslabón de una cadena); nunca por sorteo.</summary>
        public bool soloEncadenada;
        public string texto;
        /// <summary>Párrafos extra según el estado, en orden; se fijan al sacar la carta.</summary>
        public List<MatizTexto> matices = new List<MatizTexto>();
        public List<OpcionCarta> opciones = new List<OpcionCarta>();
        /// <summary>cotidiana, recursos, confianza, silenciosa, dilema, identidad (CALIDAD.md, sección 2).</summary>
        public string tipoDecision;
        /// <summary>Segundos para decidir. 0 = sin prisa. Si se agota, se aplica opcionPorDefecto (la de «no hacer nada»).</summary>
        public float presionSegundos;
        /// <summary>Índice de la opción que se aplica si se agota el tiempo. Debe ir sin condiciones.</summary>
        public int opcionPorDefecto;
        /// <summary>Descripción del sonido para quien lo implemente (no se reproduce aquí).</summary>
        public string sonido;
        /// <summary>Descripción del ambiente: luz, niebla, música (o su silencio).</summary>
        public string ambiente;
        /// <summary>true = la carta miente: es la exposición de Daniel (o su culpa). La capa visual la trata distinto;
        /// el jugador no debe saberlo por el texto. Suelen pedir «bandera:daniel_no_fiable».</summary>
        public bool alucinacion;
        /// <summary>Nota para el equipo (canon del que depende, etc.). No se enseña al jugador.</summary>
        public string nota;
    }

    /// <summary>Cómo se comprueba una señal en la puerta, cuánto cuesta y qué se descubre según el estado real del vecino.</summary>
    [Serializable]
    public class ComprobacionSenal
    {
        /// <summary>Texto del botón: «Alumbrarle con la linterna», «Preguntar a Elena por la emisora»…</summary>
        public string metodo;
        public List<string> condiciones = new List<string>();
        /// <summary>Efectos que cuesta comprobarla (recurso:pilas-1, medida:elena-1…).</summary>
        public List<string> coste = new List<string>();
        public string resultadoSano;
        public string resultadoExpuesto;
        public string resultadoInfectado;
    }

    /// <summary>Una señal que un vecino puede enseñar en la puerta.</summary>
    [Serializable]
    public class SenalVecino
    {
        /// <summary>cojera, tos, ropa_humeda, olor_tierra, manos_frias, rechazo_luz, habla_monte…</summary>
        public string senal;
        /// <summary>Lo que ve Daniel desde la puerta (primera persona).</summary>
        public string texto;
        /// <summary>Estados en que puede aparecer: sano, expuesto, infectado.</summary>
        public List<string> mostrarSi = new List<string>();
        /// <summary>Probabilidad de que aparezca cuando el estado coincide (0–1).</summary>
        public float probabilidad = 1f;
        /// <summary>Solo para infectados: etapa mínima (1–3) desde la que aparece. 0 = cualquiera.
        /// Etapas (CALIDAD.md §3): 1 cojera, manos frías · 2 ropa húmeda, piel gris, repiten frases, miran a la mina ·
        /// 3 quietos en la niebla, cabeza ladeada, tarareando · 4 se van al monte (ya no llaman).</summary>
        public int etapaMinima;
        /// <summary>true = señal falsa: tiene otra causa (la cojera de Fred es de 1979). Solo informa al equipo y al simulador.</summary>
        public bool falsa;
        public ComprobacionSenal comprobar = new ComprobacionSenal();
    }

    /// <summary>Un vecino que puede llamar a la puerta. Un archivo JSON por vecino.</summary>
    [Serializable]
    public class VecinoDatos
    {
        public string id;
        public string nombre;
        public string biografia;
        /// <summary>Fred y Elena: siempre empiezan sanos, decida lo que decida la semilla.</summary>
        public bool siempreSano;
        /// <summary>Peso para salir de visitante en una noche.</summary>
        public float pesoVisita = 10f;
        /// <summary>No viene a la puerta hasta este día (Fred ya vino la primera madrugada).</summary>
        public int primerDia = 1;
        /// <summary>Cómo llama a la puerta (texto de llegada).</summary>
        public string llegada;
        /// <summary>Si no enseña ninguna señal.</summary>
        public string sinSenales;
        public List<SenalVecino> senales = new List<SenalVecino>();
        public List<string> efectosAbrir = new List<string>();
        public List<string> efectosManta = new List<string>();
        public List<string> efectosNoAbrir = new List<string>();
        public string textoAbrir;
        public string textoManta;
        public string textoNoAbrir;
        public string nota;
    }

    /// <summary>Un texto del motor identificado por clave (la madrugada, la puerta…).</summary>
    [Serializable]
    public class TextoClave
    {
        public string clave;
        public string texto;
    }

    /// <summary>Entrada del diario que se añade con el efecto «diario:&lt;id&gt;».</summary>
    [Serializable]
    public class EntradaDiario
    {
        public string id;
        public string fecha;
        public string texto;
    }

    /// <summary>Números ajustables del motor. Están en Cartas/_motor.json; aquí van los valores por defecto.</summary>
    [Serializable]
    public class ReglasPartida
    {
        public int dias = 5;
        public int capacidadCuartel = 4;
        public int capacidadTorre = 2;

        // Cartas por fase.
        public int cartasManana = 1, cartasDia = 1, cartasTarde = 1, cartasNoche = 1, cartasMadrugada = 0;

        // Recursos y estado al empezar.
        public int gasolina = 3, pilas = 4, lena = 4, comida = 6, mantas = 3, dosis = 1;
        public int dosisMaximas = 2;
        public int nieblaInicial = 1;

        // Semilla: reparto de los vecinos que no son siempreSano.
        public float probSano = 0.45f, probExpuesto = 0.35f;   // el resto, infectado
        public bool alMenosUnInfectado = true;

        // Puerta.
        public int visitantesMin = 1, visitantesMax = 3;
        public string banderaVisitanteExtra = "luz_porche";  // la luz del porche encendida atrae a uno más
        public int diaSegundoVisitante = 3;        // desde este día, un visitante más
        public int nieblaVisitanteExtra = 3;       // con esta niebla o más, un visitante más
        public float probVisitanteAzar = 0.25f;    // probabilidad de uno más por azar
        public int comprobacionesPorVisitante = 2;
        public float factorVisitaEnfermo = 1.5f;   // los expuestos e infectados buscan antes la estufa

        // Madrugada.
        public int gasolinaTorrePorNoche = 1;
        public int lenaPorNoche = 1;
        public int personasPorRacion = 2;          // una ración de comida cada dos personas (Daniel cuenta)
        public float probSanoAExpuesto = 0.08f;    // por punto de niebla, fuera
        public float probExpuestoAInfectado = 0.10f;   // base, fuera
        public float probExpuestoAInfectadoNiebla = 0.06f;  // por punto de niebla
        public float factorManta = 0.5f;
        public float factorRechazado = 1.5f;       // quien se queda en el porche toda la noche
        public float probRecuperarConCalor = 0.5f; // expuesto dentro con leña: vuelve a sano
        public float probEmpeorarConCalor = 0.5f;  // infectado dentro con leña: sube gravedad
        public int gravedadIncidente = 3;          // infectado dentro: incidente al llegar aquí
        public int gravedadSeVa = 3;               // infectado fuera: se va al monte al llegar aquí
        public int exposicionSinLena = 1;
        public int exposicionSalidaNiebla = 1;     // al salir de día con niebla alta
        public int nieblaSalidaPeligrosa = 3;
        public int exposicionSintoma = 7;          // Daniel: a partir de aquí, primer síntoma
        public int exposicionNoFiable = 5;

        // Ánimo de Daniel (0–10). En la madrugada: compañía o noche solo, rechazar a todos, luz y estufa, muertes.
        public int animoInicial = 7;
        public int animoPorNoche = 1;      // la noche pesa: se resta siempre
        public int animoCompania = 1;      // durmió alguien más en el cuartel o la torre
        public int animoSolo = 1;          // noche solo (resta)
        public int animoAislado = 1;       // llamaron y no abrió a nadie (resta, además de la noche solo)
        public int animoLuzYEstufa = 1;    // la torre con corriente y la estufa encendida toda la noche
        public int animoMuerte = 2;        // alguien se fue al monte desde dentro, o tras dejarlo fuera esa noche (resta)
        public int animoMuyBajo = 2;       // a partir de aquí (o menos), bandera animo_muy_bajo         // Daniel: a partir de aquí, bandera daniel_no_fiable (cartas con alucinacion)
    }

    /// <summary>Raíz de Cartas/_motor.json: reglas, textos del motor y entradas de diario.</summary>
    [Serializable]
    public class DatosMotor
    {
        public int version = 1;
        public ReglasPartida reglas = new ReglasPartida();
        public List<TextoClave> textos = new List<TextoClave>();
        public List<EntradaDiario> diario = new List<EntradaDiario>();
    }

    /// <summary>Ayudas para tratar igual un campo ausente con JsonUtility (vacío) y con System.Text.Json (null).</summary>
    public static class Lista
    {
        public static List<T> De<T>(List<T> l) { return l ?? new List<T>(); }
        public static bool Vacia<T>(List<T> l) { return l == null || l.Count == 0; }
    }

    public static class Texto
    {
        public static string De(string s) { return s ?? ""; }
        public static bool Vacio(string s) { return string.IsNullOrEmpty(s); }
    }
}
