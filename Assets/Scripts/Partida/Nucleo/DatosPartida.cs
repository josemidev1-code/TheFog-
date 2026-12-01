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
        // Hilo caminos: opciones que aparecen o no según el pasado, y variantes por estado (guion maestro, apartado 10.8).
        /// <summary>Si no se cumplen, la opción NO se enseña (no es lo mismo que «condiciones», que la enseña apagada).
        /// «El jugador que no miró la cámara 03 no puede decir "te vi".»</summary>
        public List<string> visibleSi = new List<string>();
        /// <summary>La primera cuyas condiciones se cumplan cambia el texto, el resultado, los efectos o la carta que abre.</summary>
        public List<VarianteOpcion> variantes = new List<VarianteOpcion>();

        // Hilo caminos: copia superficial (para resolver variantes sin tocar los datos cargados).
        public OpcionCarta Copia() { return (OpcionCarta)MemberwiseClone(); }
    }

    // Hilo caminos: variante de una opción según el estado.
    /// <summary>Lo que cambia de una opción si se cumplen sus condiciones. Lo que va vacío se queda como en la opción.</summary>
    [Serializable]
    public class VarianteOpcion
    {
        public List<string> condiciones = new List<string>();
        /// <summary>Vacío = el texto de la opción.</summary>
        public string texto;
        /// <summary>Vacío = el resultado de la opción.</summary>
        public string resultado;
        /// <summary>Se AÑADEN a los de la opción (o los sustituyen si sustituyeEfectos).</summary>
        public List<string> efectos = new List<string>();
        public bool sustituyeEfectos;
        /// <summary>Vacío = la carta que abre la opción (con su retraso).</summary>
        public string abre;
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
        // Hilo diálogos 2: imagen 2D de la carta y diálogo que la sustituye en la escena (guion maestro, apartado 6).
        /// <summary>Id de Resources/Retratos/ que se enseña detrás de la hoja (vacío = sin imagen). El motor no lo usa.</summary>
        public string imagen;
        // Hilo interfaz: papel en que se enseña la carta (VISTAS_E_INTERFAZ.md, apartado 3). El motor no lo usa.
        /// <summary>cuartilla, hueso, membrete, cebolla o cartulina. Vacío = según el id (PapelFog.PapelDeCarta).</summary>
        public string papel;
        /// <summary>Id de Resources/Dialogos/: en la escena, la carta se juega como esa conversación (sus efectos los pone
        /// el diálogo) y luego se resuelve con su opción 0. Fuera de la escena (simulador) es una carta normal. El motor no lo usa.</summary>
        public string dialogo;
        // Hilo caminos: variantes de la carta entera según el estado (guion maestro, apartado 10.8).
        /// <summary>Gana la PRIMERA cuyas condiciones se cumplan: cambia el título, el texto y, si trae opciones, las opciones.
        /// Si la variante trae texto, lleva sus propios matices; si no, se siguen añadiendo los de la carta.
        /// Sin variantes (o si ninguna cumple), la carta sale como está.</summary>
        public List<VarianteCarta> variantes = new List<VarianteCarta>();

        // Hilo caminos: copia superficial (la carta «efectiva» que se enseña no toca los datos cargados).
        public CartaDatos Copia() { return (CartaDatos)MemberwiseClone(); }
    }

    // Hilo caminos: variante de una carta entera.
    /// <summary>Otra versión de la carta para un estado concreto. Lo que va vacío se queda como en la carta.</summary>
    [Serializable]
    public class VarianteCarta
    {
        public List<string> condiciones = new List<string>();
        public string titulo;
        /// <summary>Si trae texto, es otra escena: sustituye al de la carta y los matices de la carta ya no se añaden
        /// (se añaden los de la variante).</summary>
        public string texto;
        /// <summary>Matices propios de la variante. Solo cuentan si la variante trae texto.</summary>
        public List<MatizTexto> matices = new List<MatizTexto>();
        /// <summary>Si trae alguna, sustituyen a las opciones de la carta.</summary>
        public List<OpcionCarta> opciones = new List<OpcionCarta>();
        /// <summary>Opción por defecto (tiempo agotado) dentro de las opciones de la variante. Solo cuenta si la variante trae opciones.</summary>
        public int opcionPorDefecto;
        public string sonido;
        public string ambiente;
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

        // Hilo caminos: paradas de Valdara con luz (guion maestro, apartado 1). Al pasar de aquí el contador
        // «paradas_hoy», el motor pone la bandera «noche_fuera». Cada mañana vuelve a cero.
        public int paradasConLuz = 3;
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

    // ------------------------------------------------------------ Hilo caminos: el libro de memoria en datos
    // Cartas/_memoria.json: rasgos de semilla, piezas de la verdad, hechos con testigo y banderas derivadas
    // (equivalencias entre las banderas del diálogo de Fred, las del motor y las de finales). Guion maestro, apartados 3, 4 y 10.

    /// <summary>Uno de los valores que puede tomar un rasgo de semilla.</summary>
    [Serializable]
    public class ValorRasgo
    {
        public string valor;
        public float peso = 1f;
        /// <summary>Si no se cumplen al empezar la partida (con los vecinos ya repartidos), este valor no entra en el sorteo.</summary>
        public List<string> condiciones = new List<string>();
        /// <summary>Efectos que se aplican al empezar si sale este valor (recursos, niebla, estado de un vecino…).</summary>
        public List<string> efectos = new List<string>();
        public string nota;
    }

    /// <summary>Rasgo de la partida que decide la semilla (qué noticia sigue la tele, qué día cae el primer muerto…).
    /// Sale un valor, y solo uno, por partida. Se lee con la condición «rasgo:&lt;id&gt;==&lt;valor&gt;»; además queda la bandera
    /// «rasgo_&lt;id&gt;_&lt;valor&gt;».</summary>
    [Serializable]
    public class RasgoDatos
    {
        public string id;
        /// <summary>false = no se sortea (borrador). Si falta el campo, cuenta como activo.</summary>
        public bool activo = true;
        public List<ValorRasgo> valores = new List<ValorRasgo>();
        public string nota;
    }

    /// <summary>Id reconocido (pieza de la verdad o hecho con testigo) con su nota. Sirve para que el validador cace erratas.</summary>
    [Serializable]
    public class IdConNota
    {
        public string id;
        public string nota;
    }

    /// <summary>Bandera que el motor mantiene sola a partir del estado: equivalencias de nombres y hechos del estado
    /// (quién está infectado, quién se fue) que los finales y los diálogos leen como bandera.</summary>
    [Serializable]
    public class BanderaDerivada
    {
        public string bandera;
        /// <summary>Todas deben cumplirse (cada una admite «|»).</summary>
        public List<string> condiciones = new List<string>();
        /// <summary>true = una vez puesta ya no se quita (un recuerdo). false = sigue al estado: se pone y se quita con la condición.</summary>
        public bool fija;
        public string nota;
    }

    /// <summary>Raíz de Cartas/_memoria.json.</summary>
    [Serializable]
    public class DatosMemoria
    {
        public int version = 1;
        public string nota;
        public List<RasgoDatos> rasgos = new List<RasgoDatos>();
        /// <summary>Las ocho piezas de la verdad (guion maestro, apartado 3). Si la lista va vacía, vale cualquier id.</summary>
        public List<IdConNota> piezas = new List<IdConNota>();
        /// <summary>Hechos que alguien puede haber visto desde dentro (apartado 5). Si va vacía, vale cualquier id.</summary>
        public List<IdConNota> hechos = new List<IdConNota>();
        public List<BanderaDerivada> derivadas = new List<BanderaDerivada>();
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
