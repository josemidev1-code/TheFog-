namespace TheFog.Entorno
{
    /// <summary>
    /// Todos los textos de la primera entrega jugable (el prólogo: la noche del incidente). Solo datos, sin lógica.
    /// Fechas: llegada el lunes 2/11/1987; la partida empieza la noche del miércoles 11 y acaba la madrugada del jueves 12.
    /// Cronología aprobada (relevo del 25/11/2026): la explosión de la mina ya ha ocurrido cuando sale la noticia (tarde
    /// del 11); el apagón se descubre al despertar, sobre las cuatro; la causa y el vínculo entre ambos se investigan después.
    /// La entrega acaba con la conversación con Fred en la puerta del cuartel y lo que Daniel decide: abrirle, pasarle
    /// una manta sin abrir o no abrir (borrador del 27/11 para que lo corrija Josemi: docs/entorno/CONVERSACION_FRED.md).
    /// No usar aquí los caracteres ● ■ ► ← → ↑ ↓: las fuentes del proyecto no los tienen.
    /// </summary>
    public static class BosqueGuion
    {
        public struct Linea
        {
            public string hablante, texto;
            public float segundos;
            public bool corte;   // la señal se corta a media frase (donde está el «… …»)
            public Linea(string hablante, string texto, float segundos, bool corte = false)
            { this.hablante = hablante; this.texto = texto; this.segundos = segundos; this.corte = corte; }
        }

        public const string Locutor = "LOCUTOR", Cabo = "CABO SALCEDO", Daniel = "DANIEL", Voz = "VOZ", Relevo = "RELEVO";
        /// <summary>Fred, y cómo sale mientras no se ha dado a conocer.</summary>
        public const string Fred = "FRED", UnHombre = "UN HOMBRE";
        /// <summary>El cabo, mientras no ha dicho quién es (el aviso por el walkie y el principio de la llamada).</summary>
        public const string Municipal = "MUNICIPAL";
        // Etiqueta pequeña sobre la caja del subtítulo: de dónde sale la voz.
        public const string OrigenTele = "TELE · CADENA REGIONAL", OrigenWalkie3 = "WALKIE · CANAL 3",
                            OrigenWalkie5 = "WALKIE · CANAL 5", OrigenEmisora = "EMISORA · CANAL 5",
                            OrigenPuerta = "AL OTRO LADO DE LA PUERTA";

        // ------------------------------------------------------------ Tarjetas sobre negro
        public const string InicioTitulo = "VALDARA";
        public const string InicioCuerpo = "Miércoles, 11 de noviembre de 1987";
        public const string MadrugadaTitulo = "Jueves, 12 de noviembre";
        public const string MadrugadaCuerpo = "04:17";
        public const string FinTitulo = "THE FOG";
        /// <summary>{0} = la hora de la partida en el momento del corte.</summary>
        public const string FinCuerpo = "Jueves, 12 de noviembre de 1987 · {0}\n\nDos golpes en la puerta.\n\nQuien ha llamado sigue en el porche, esperando.";
        /// <summary>Las tres tarjetas del final, según lo decidido con Fred. {0} = la hora de la partida.</summary>
        public const string FinAcogido = "Jueves, 12 de noviembre de 1987 · {0}\n\nFred se calienta las manos en la estufa.\n\nEn el reverso del mapa hay un atajo que no sale en ningún plano.";
        public const string FinManta = "Jueves, 12 de noviembre de 1987 · {0}\n\nFred se ha ido hacia la carretera con la manta.\n\nSus pasos han tardado en dejar de oírse.";
        public const string FinRechazado = "Jueves, 12 de noviembre de 1987 · {0}\n\nEl porche está vacío.\n\nNadie sabe por dónde ha tirado.";
        public const string FinPie = "Fin de la primera entrega · Continuará\n\n"
            + "Interfaz: PSX Horror UI Free, heyheythere (CC BY 4.0) · Música: Distant Screams, Rest! (CC BY-SA 4.0)\n\n"
            + "[ESC] salir";

        // ------------------------------------------------------------ Diario (fecha, texto). Las cuatro primeras están desde el principio.
        public const string DiarioTitulo = "DIARIO";
        public const string DiarioSubtitulo = "Daniel · Valdara, 1987";
        public const string DiarioPie = "[A] [D] pasar página     [E] cerrar";
        public const string DiarioNueva = "Nueva entrada en el diario   [J]";
        public const string DiarioRecuerda = "[J] abrir el diario";

        public static readonly string[][] Diario =
        {
            new[] { "Lunes, 2 de noviembre de 1987",
                "He vuelto a Valdara. Catorce años fuera y la carretera sigue igual de mala.\n\n"
                + "El pueblo es más pequeño de lo que recordaba. O hay menos gente: media calle Mayor tiene las persianas bajadas.\n\n"
                + "En el bar me han mirado como se mira a alguien que se parece a otro. Uno me ha dado el pésame por el abuelo Manuel. De qué murió no me lo ha sabido decir nadie.\n\n"
                + "Llevo la llave de su casa en el bolsillo. No he ido." },
            new[] { "Martes, 3 de noviembre",
                "Guarda forestal y vigilante. Eso pone en el título, con el sello todavía fresco. Mi primer trabajo, y me toca donde empecé.\n\n"
                + "La plaza salió en septiembre: vigilante en la torre de control del monte de Valdara. Puesto Forestal 03, según los papeles. No la pidió nadie más.\n\n"
                + "Con la plaza va la casa del guarda, el cuartel, como le dicen en el pueblo: una cabaña de troncos al otro extremo del sendero, con estufa de leña y sitio de sobra para uno.\n\n"
                + "El contrato no lo firma el Servicio Forestal. Lo firma una contrata de la mina. No pregunté por qué." },
            new[] { "Lunes, 9 de noviembre",
                "Tres noches en la torre con el guarda que se jubila. Cámaras, emisora y el parte de incidencias. No hay mucho más que aprender.\n\n"
                + "Solo insistió en una cosa: si se va la luz, lo primero es el generador. Antes que avisar a nadie. Está aquí, a un lado de la cabaña, y alimenta la torre por un cable enterrado a lo largo del sendero. El depósito, siempre vacío: la gasolina parada se pudre y atasca el carburador. El bidón, siempre lleno y siempre al lado. La torre no puede quedarse sin corriente.\n\n"
                + "Le pregunté por qué. Me dijo que eran órdenes, y que él tampoco lo había preguntado nunca.\n\n"
                + "El jueves entro solo, a las seis de la mañana." },
            new[] { "Miércoles, 11 de noviembre",
                "San Martín. En casa se mataba el cerdo este día y el abuelo nunca estaba: tenía turno en la mina, o decía que lo tenía.\n\n"
                + "Murió en su casa, eso me dicen. De qué, nadie lo tiene claro. Llevo la llave desde que llegué y cada día encuentro otra cosa que hacer antes de entrar.\n\n"
                + "He sacado la foto de Sofía de la cartera y la he vuelto a guardar. Ya no llama. Hace bien.\n\n"
                + "La furgoneta se me caló dos veces en la cuesta del puerto. Le eché gasolina del bidón por si iba justa. Iba justa, y el bidón se quedó allí, junto a la furgoneta. Mañana lo devuelvo a su sitio.\n\n"
                + "De crío el abuelo me subía a este monte y decía que la mina respiraba. Ahora, cuando para el viento, me quedo escuchando sin querer." },
        };

        /// <summary>Se añade al dar por comprobado el apagón.</summary>
        public static readonly string[] DiarioApagon =
        {
            "Jueves, 12 de noviembre. De madrugada",
            "Me he despertado sin saber por qué. Creo que ha sido el silencio: me dormí con la tele puesta y ya no sonaba.\n\n"
            + "No hay luz. Ni la bombilla, ni la tele, ni la radio. Solo anda el despertador, que es de cuerda.\n\n"
            + "No es cosa de la casa: por la ventana no se ve la luz de la torre, y esa no se apaga nunca.\n\n"
            + "Hay niebla. Anoche no la había.\n\n"
            + "Lo primero, el generador. Linterna y gasolina. El bidón sigue junto a la furgoneta."
        };

        /// <summary>Se añade cuando han vuelto todas las luces.</summary>
        public static readonly string[] DiarioGenerador =
        {
            "Jueves, 12 de noviembre. Antes de amanecer",
            "Depósito lleno. Arrancó al tercer tirón.\n\n"
            + "Ha vuelto la luz a la cabaña y, al fondo, la de la torre. El sendero, entre las dos, sigue a oscuras.\n\n"
            + "Hacia Valdara no se ve nada. Ni una ventana. Y huele a tierra mojada sin que haya llovido.\n\n"
            + "Subo a la torre a llamar al pueblo."
        };

        /// <summary>Se añade al acabar la llamada.</summary>
        public static readonly string[] DiarioLlamada =
        {
            "Jueves, 12 de noviembre. En la torre",
            "Ha llamado el cabo Salcedo, el municipal. Valdara entera sin luz y sin teléfono desde las cuatro. De la mina sabe lo mismo que yo: lo que dijo anoche el informativo. Arriba no dejan subir a nadie.\n\n"
            + "Me ha pedido que mire por las cámaras si el camino del pueblo sigue abierto, y que luego espere en el cuartel.\n\n"
            + "Iba a decirme algo más y la emisora se cortó a media frase. Desde entonces, solo ruido."
        };

        /// <summary>Se añade al dejar el monitor con el camino comprobado. DiarioCamarasFigura, solo si se fijó en la pista de la mina.</summary>
        public static readonly string[] DiarioCamaras =
        {
            "Jueves, 12 de noviembre. Las cámaras",
            "El camino de Valdara no se ve. La niebla lo tapa desde el primer recodo: no sé si sigue abierto, sé que yo no lo cruzaría.\n\n"
            + "Por la pista de la mina también baja. La cruza de lado a lado, despacio."
        };
        public const string DiarioCamarasFigura =
            "\n\nHabía alguien en la pista. Parado, con el peso en una pierna, como quien espera a que se le pase un dolor. No le he visto la cara.";
        public const string DiarioCamarasFin = "\n\nVuelvo al cuartel.";

        // ------------------------------------------------------------ La conversación con Fred, en la puerta del cuartel
        // BORRADOR del 27/11 (Claude) para que lo corrija Josemi: docs/entorno/CONVERSACION_FRED.md lleva estas mismas frases
        // con su nombre de aquí. De Twine solo vienen la frase del pan, el recuerdo y las tres decisiones con su diario.
        // Fred tutea a Daniel; Daniel le trata de usted. Fred miente: dice que viene del pueblo y baja por la pista de la mina.

        /// <summary>Siempre, al ir Daniel a la puerta con Fred esperando. Antes de FredAperturaRecuerdo Daniel piensa FredRecuerdo.</summary>
        public static readonly Linea[] FredApertura =
        {
            new Linea(Daniel, "¿Quién es?", 2.2f),
            new Linea(UnHombre, "Abre, anda. Que vengo helado.", 3.4f),
            new Linea(Daniel, "Dígame quién es.", 2.4f),
            new Linea(UnHombre, "¿Todavía le quitas la corteza al pan?", 4.0f),
            new Linea(Daniel, "¿Fred?", 2.0f),
            new Linea(Fred, "El mismo. Con catorce años más encima.", 3.8f),
        };
        public const int FredAperturaRecuerdo = 4;
        public const string FredRecuerdo = "Bocadillos de chocolate. Al salir del colegio esperaba en su casa hasta que venían a buscarme.";

        /// <summary>
        /// La lista de opciones, por este orden. Las dos primeras son preguntas y se gastan al usarlas (la segunda solo sale si
        /// Daniel reportó con la tablet a quien estaba parado en la pista); las tres últimas son las decisiones y están siempre.
        /// </summary>
        public static readonly string[] FredOpciones =
        {
            "«¿De dónde viene a estas horas?»",
            "«Había alguien en la pista de la mina. ¿Era usted?»",
            "Abrirle la puerta",
            "Pasarle una manta sin abrir",
            "No abrir",
        };
        public const int OpDeDonde = 0, OpLaPista = 1, OpAbrir = 2, OpManta = 3, OpNoAbrir = 4;
        public const string FredPie = "[W] [S] elegir     [E] decidir";

        public static readonly Linea[] FredDeDonde =
        {
            new Linea(Daniel, "¿De dónde viene a estas horas?", 3.0f),
            new Linea(Fred, "Del pueblo. Abajo está todo a oscuras.", 3.8f),
            new Linea(Daniel, "El camino de Valdara está cerrado. No se ve ni el firme.", 4.4f),
            new Linea(Fred, "Yo me lo sé de memoria.", 3.0f),
        };

        public static readonly Linea[] FredLaPista =
        {
            new Linea(Daniel, "Hace un rato había alguien parado en la pista de la mina. ¿Era usted?", 5.0f),
            new Linea(Fred, "Con esta niebla, cualquier pino parece un hombre.", 4.2f),
            new Linea(Daniel, "Descargaba el peso en una pierna.", 3.2f),
            new Linea(Fred, "La rodilla. De eso no tengo yo la culpa.", 3.8f),
        };
        public const string FredLaPistaPiensa = "No me ha dicho que no.";

        /// <summary>Decisión A, abrir. FredAbrirFuera: con la puerta aún cerrada y al abrirse. FredAbrirDentro: ya junto a la estufa.</summary>
        public static readonly Linea[] FredAbrirFuera =
        {
            new Linea(Daniel, "Espere. Ya abro.", 2.4f),
            new Linea(Fred, "Gracias, Daniel.", 2.6f),
        };
        public static readonly Linea[] FredAbrirDentro =
        {
            new Linea(Daniel, "Siéntese. Ahí tiene la silla.", 3.0f),
            new Linea(Fred, "Ahora. Deja que entre en calor.", 3.4f),
            new Linea(Daniel, "¿Qué ha pasado en la mina?", 2.8f),
            new Linea(Fred, "No he subido por el camino del pueblo. He venido por el de servicio.", 5.2f),
            new Linea(Fred, "Trae ese mapa. Por aquí hay un atajo. No sale en ningún plano.", 5.0f),
            new Linea(Fred, "Si cortan la carretera, búscame cerca del control.", 4.4f),
        };
        /// <summary>Índice de FredAbrirDentro antes del cual Daniel piensa FredMiraElMapa.</summary>
        public const int FredAbrirMapa = 3;
        public const string FredMiraElMapa = "Mira el mapa antes de contestar.";
        public const string FredAtajoPista = "Nueva anotación en el mapa   [M]";

        /// <summary>Decisión B, la manta por la ventana. Entre las dos partes, un fundido corto y el sonido de la ventana.</summary>
        public static readonly Linea[] FredMantaAntes =
        {
            new Linea(Daniel, "No le voy a abrir, Fred. Esta noche no.", 3.6f),
            new Linea(Daniel, "Espere ahí. Le paso una manta por la ventana.", 3.8f),
        };
        public static readonly Linea[] FredMantaDespues =
        {
            new Linea(Fred, "Se agradece.", 2.4f),
            new Linea(Fred, "Si ves a Salcedo, dile que voy hacia la carretera.", 4.4f),
        };
        public const string FredMantaPiensa = "Tarda en irse. Me quedo oyendo sus pasos.";

        /// <summary>Decisión C, no abrir. Después Fred vuelve a llamar una vez y se marcha.</summary>
        public static readonly Linea[] FredNoAbrir =
        {
            new Linea(Daniel, "No puedo abrirle, Fred. Lo siento.", 3.2f),
            new Linea(Fred, "Ya.", 2.0f),
        };
        public const string FredOtraVez = "Vuelve a llamar. La radio: a ver si contesta Salcedo.";
        public const string FredPorcheVacio = "El porche está vacío. No sé por dónde ha tirado.";
        /// <summary>Si Daniel no va a la puerta: al volver a llamar Fred y al marcharse.</summary>
        public const string FredSinContestar1 = "Otra vez. No se va.", FredSinContestar2 = "Pasos. Se va.";
        public const string PuertaYaEsta = "Ya está. Mejor cerrada.";

        // La entrada del diario se compone con lo que haya pasado (cabecera única: una repetida se descarta en silencio).
        public const string DiarioPuertaFecha = "Jueves, 12 de noviembre. La puerta";
        public const string DiarioPuertaInicio = "Han llamado a la puerta del cuartel. Dos golpes. Era Fred.\n\n"
            + "Al salir del colegio esperaba en su casa hasta que venían a buscarme. Me hacía bocadillos de chocolate.";
        public const string DiarioPuertaDeDonde = "\n\nDice que viene del pueblo, por el camino de Valdara. Con esta niebla.";
        public const string DiarioPuertaPista = "\n\nLe pregunté si era él quien estaba en la pista de la mina. No me dijo que no.";
        public const string DiarioPuertaAbrir = "\n\nLe he dado la silla. Cuando le pregunté por la mina, miró el mapa antes de responder.\n\n"
            + "Ha dibujado un atajo en el reverso. Si cortan la carretera, que lo busque cerca del control.";
        public const string DiarioPuertaManta = "\n\nLe he pasado la manta. Me he quedado un rato delante de la puerta.\n\n"
            + "Si veo a Salcedo, que le diga que va hacia la carretera.";
        public const string DiarioPuertaNoAbrir = "\n\nNo le he abierto. He vuelto al porche tarde. No sé por dónde ha tirado.";
        public const string DiarioPuertaSinContestar = "Han llamado a la puerta del cuartel. Dos golpes, y al rato otros dos. No he abierto ni he preguntado quién era.\n\n"
            + "He vuelto al porche tarde. No sé por dónde ha tirado.";

        // ------------------------------------------------------------ Informativo de la tele (cadena inventada)
        public const string TeleCadena = "CADENA REGIONAL";
        public const string TelePrograma = "INFORMATIVO · ÚLTIMA EDICIÓN";
        public const string TeleFin = "DESPEDIDA Y CIERRE";
        public const string TelePieTeclas = "[E] dejar de mirar";
        /// <summary>Rótulo inferior que acompaña a cada línea de Noticia (mismo índice); null = sin rótulo.</summary>
        public static readonly string[] TeleRotulos = { null, "FERIA DE SAN MARTÍN", "FERIA DE SAN MARTÍN", "TRANSPORTE", "VALDARA", "VALDARA", "VALDARA", "EL TIEMPO", "EL TIEMPO", null };

        public static readonly Linea[] Noticia =
        {
            new Linea(Locutor, "Buenas noches. Cadena Regional, última edición del informativo.", 5.0f),
            new Linea(Locutor, "La feria de ganado de San Martín ha cerrado hoy con más de mil reses vendidas.", 6.5f),
            new Linea(Locutor, "Los ganaderos se quejan del precio: el ternero se pagó peor que hace un año.", 6.0f),
            new Linea(Locutor, "El coche de línea de la sierra cambia de horario el lunes. Saldrá a las siete.", 6.5f),
            new Linea(Locutor, "Última hora. Esta tarde se ha registrado una explosión en la mina de Valdara.", 6.5f),
            new Linea(Locutor, "Se investigan las causas. Por el momento no hay más datos oficiales.", 6.0f),
            new Linea(Locutor, "La mina queda cerrada temporalmente y el acceso, cortado hasta nuevo aviso.", 6.5f),
            new Linea(Locutor, "El tiempo. Nieblas densas en los valles a partir de la medianoche.", 5.5f),
            new Linea(Locutor, "Se recomienda no circular de madrugada por las carreteras de montaña.", 5.5f),
            new Linea(Locutor, "Es todo por hoy. Que tengan ustedes buenas noches.", 4.0f),
        };
        /// <summary>Índice de Noticia tras el que Daniel piensa PiensaValdara.</summary>
        public const int NoticiaValdara = 4;
        /// <summary>Índice de Noticia a partir del cual ya se puede acostar (empieza «El tiempo»).</summary>
        public const int NoticiaTiempo = 7;

        // ------------------------------------------------------------ Llamada final por la emisora
        public static readonly Linea[] Llamada =
        {
            new Linea(Municipal, "Puesto Forestal Tres, aquí la Municipal de Valdara. ¿Me recibe? Cambio.", 5.5f),
            new Linea(Daniel, "Aquí Forestal Tres. Le recibo con mucho ruido. Cambio.", 4.5f),
            new Linea(Cabo, "Menos mal. Soy el cabo Salcedo. Llevo una hora llamando desde el coche, Daniel.", 6.0f),
            new Linea(Daniel, "Estaba sin corriente. Acabo de arrancar el generador. ¿Qué ha pasado?", 5.5f),
            new Linea(Cabo, "Se ha ido la luz en todo Valdara. A eso de las cua… …ni teléfono nos queda.", 6.5f, true),
            new Linea(Daniel, "Se le ha cortado. ¿Es por lo de la mina? Anoche lo dieron en el informativo.", 5.5f),
            new Linea(Cabo, "No lo sé. Arriba están la Guardia Civil y unos de la empresa. No dejan subir a nadie.", 7.0f),
            new Linea(Daniel, "¿Y el pueblo? Desde aquí no se ve ni una luz.", 4.0f),
            new Linea(Cabo, "La gente está en la plaza, a oscuras. Y sube una niebla del valle que no… …no se ve ni la fuente.", 7.5f, true),
            new Linea(Daniel, "Aquí también ha entrado. Dígame qué hago.", 4.0f),
            new Linea(Cabo, "Tú tienes las cámaras. Mira si el camino de Valdara sigue abierto. Necesito saberlo.", 6.5f),
            // La llamada se corta sola a media frase. (Aquí se metía una voz desconocida en el canal: quitada el 27/11.)
            new Linea(Cabo, "Luego vuelve al cuartel y quédate dentro. Si sube alguien, llamará ahí. Y otra cosa, Daniel… …", 7.0f, true),
            new Linea(Daniel, "¿Cabo? Se ha cortado. ¿Cabo, me recibe?", 4.5f),
        };
        /// <summary>Índice de Llamada en el que la niebla empieza a espesar.</summary>
        public const int LlamadaNiebla = 8;

        // ------------------------------------------------------------ Walkie
        public const string WalkieTitulo = "WALKIE";
        public const string WalkieAparato = "PORTÁTIL · PUESTO FORESTAL 03";
        public const string WalkiePie = "[A] [D] canal     [E] guardar";
        public static readonly string[] WalkieCanales = { "CANAL 3 · PUESTO 03", "CANAL 5 · VALDARA", "CANAL 9 · EMERGENCIAS" };
        public const string WalkieSenal = "SEÑAL", WalkieSinSenal = "SIN SEÑAL", WalkieSinRepetidor = "REPETIDOR SIN CORRIENTE",
                            WalkieLlamada = "LLAMADA ENTRANTE";
        public const string WalkieTardePuesto = "Relevo fuera de servicio hasta las seis.";
        public const string WalkieTardeValdara = "Ayuntamiento de Valdara. Sin servicio hasta las ocho.";
        public const string WalkieTardeEmergencias = "Canal de emergencias. En escucha. Nadie habla.";
        public const string WalkieMudo = "Nadie. Solo ruido.";
        public const string WalkieNadie = "Nadie en el canal.";
        public const string WalkieConteste = "…conteste desde la torre… …con el portátil no le oigo…";
        public const string WalkiePortadora = "Portadora abierta. No habla nadie.";
        public const string WalkieAviso = "WALKIE · llamada entrante por el canal 5   [T]";
        public const string WalkieMapaTeclas = "[T] walkie     [M] mapa";

        /// <summary>Tarde-noche, canal 3: llega sola al cerrar el diario, antes del informativo.</summary>
        public static readonly Linea[] WalkieRelevo =
        {
            new Linea(Relevo, "Portátil Tres, aquí Relevo. Te dejo la torre cerrada y el parte en la mesa.", 6.0f),
            new Linea(Relevo, "Mañana a las seis es tuya. Y lo dicho: que no se quede sin corriente. Corto.", 6.5f),
        };
        /// <summary>Nada más volver la luz: llega rota por el canal 5. La segunda línea se repite como recordatorio si Daniel no sube a la torre.</summary>
        public static readonly Linea[] WalkieCabo =
        {
            new Linea(Municipal, "…restal Tres… aquí la Municip… …¿me recibe?…", 5.0f, true),
            new Linea(Municipal, "…conteste desde la torre… …con el portátil no le oigo…", 5.5f, true),
        };

        // ------------------------------------------------------------ Misiones (título, detalle)
        public const string MisionCabecera = "MISIÓN", MisionNueva = "NUEVA MISIÓN", MisionHecha = "HECHO";
        public static readonly string[] MDiario = { "Abre el diario", "Está en el escritorio. También se abre con [J]." };
        public static readonly string[] MDiarioTecla = { "Abre el diario", "Pulsa [J]. Lo llevas siempre encima." };
        public static readonly string[] MLeer = { "Lee lo que escribiste al llegar", "[A] [D] pasan página. La última entrada es la de hoy." };
        public static readonly string[] MInformativo = { "Escucha el informativo", "La tele está puesta de fondo. Mientras, mira lo que quieras por la cabaña." };
        public static readonly string[] MAcostarse = { "Acuéstate. Mañana entras a las seis", "La cama está junto a la ventana." };
        public static readonly string[] MAcostarseTecla = { "Acuéstate. Mañana entras a las seis", "Pulsa [INTRO] para acostarte." };
        public static readonly string[] MComprobar = { "Comprueba por qué no hay luz", "Prueba el interruptor de la puerta, la tele o la radio. Mira por la ventana." };
        public static readonly string[] MLinterna = { "Coge la linterna", "Está en la mesilla, junto al despertador." };
        public static readonly string[] MBidon = { "Sal y busca el bidón de gasolina", "Lo dejaste fuera, junto a la furgoneta." };
        /// <summary>Escena sin reconstruir: la garrafa sigue dentro de la cabaña.</summary>
        public static readonly string[] MBidonDentro = { "Coge la garrafa de gasolina", "Está en la cabaña, junto a la puerta." };
        public static readonly string[] MRepostar = { "Llena el generador de gasolina", "Está en el costado del cuartel, junto a la leñera." };
        public static readonly string[] MRepostarLejos = { "Llena el generador de gasolina", "Está al pie de la torre. Sigue el sendero." };
        public static readonly string[] MArrancar = { "Arranca el generador", "Tira del arranque hasta que prenda." };
        public static readonly string[] MTorre = { "Ve a la torre de control", "El sendero está a oscuras: llévate la linterna. Sube a la cabina." };
        public static readonly string[] MEmisora = { "Contesta a la emisora", "Alguien llama por el canal de Valdara." };
        /// <summary>El encargo del cabo. El detalle cambia al coger la tablet (mismo título: no suena «misión nueva»).</summary>
        public static readonly string[] MCamaras = { "Comprueba el camino de Valdara", "Coge la tablet de las cámaras: está en el banco de la cabina." };
        public static readonly string[] MCamarasTablet = { "Comprueba el camino de Valdara", "Abre la tablet con [C], busca la cámara del camino y reporta lo que veas." };
        public static readonly string[] MVolver = { "Vuelve al cuartel", "Salcedo te quiere dentro. Vuelve por el sendero, con la linterna." };
        public static readonly string[] MPuerta = { "Llaman a la puerta", "Hay alguien en el porche." };
        public static readonly string[] MRadio = { "Prueba la radio", "Está en el escritorio. A ver si contesta Salcedo." };

        // ------------------------------------------------------------ Pensamientos de Daniel: tarde-noche
        public const string Inicio1 = "Ya es de noche. Mañana, a las seis, la torre.";
        public const string Inicio2 = "El diario. Hace días que no escribo.";
        public const string DiarioCerrado = "Ya está escrito.";
        public const string DiarioSinLeer = "Ya lo leeré despacio.";
        public const string PiensaValdara = "La mina. Valdara en el informativo, y por esto.";
        public const string FinEmision = "Despedida y cierre. Es tarde.";
        public const string CamaPronto = "Todavía no. Antes, el diario.";
        public const string CamaInformativo = "Aún no. Que acabe el informativo.";
        public const string CamaDormir = "Dejo la tele puesta. Me duermo con el ruido.";
        public const string CamaDormirSinTele = "Me duermo enseguida.";
        public const string CamaSueno = "Se me cierran los ojos.";
        public const string CamaDespierto = "Ya no hay quien duerma.";
        public const string RadioNoche = "Radio comarcal. Coplas y los precios de la lonja. La apago: ya está la tele.";
        public const string VentanaNoche = "Noche cerrada. Al fondo del sendero se ve la luz de la torre.";
        public const string GeneradorRed = "No hace falta. Hay luz de la red.";
        public const string EmisoraCalla = "La emisora zumba. Nadie llama.";

        // ------------------------------------------------------------ Pensamientos: despertar y apagón
        public const string Despertar1 = "Qué silencio.";
        public const string Despertar2 = "Está todo oscuro. Me dormí con la tele puesta.";
        public const string Despertar2SinTele = "Está todo oscuro.";
        public const string Interruptor1 = "Clic. Nada.";
        public const string Interruptor2 = "Arriba, abajo. Nada. No es la bombilla.";
        public const string CuadroBien = "Los plomos están bien. No es la casa.";
        public const string CuadroLuz = "Todo en su sitio.";
        public const string TeleMuerta = "Ni el punto blanco del centro. Muerta.";
        public const string RadioMuerta = "Enchufada y muda. Ni un zumbido.";
        public const string VentanaApagon = "No se ve la luz de la torre. Esa no se apaga nunca.";
        public const string Apagon1 = "No es la casa. Se ha ido la luz en todo el monte.";
        public const string Apagon2 = "El generador. Lo primero, el generador.";

        // ------------------------------------------------------------ Pensamientos: linterna, salida, bidón, generador
        public const string Linterna = "Linterna de petaca. Aún alumbra.";
        public const string LinternaTecla = "[F] linterna";
        public const string SinLinterna = "A oscuras no veo nada. La linterna está en la mesilla.";
        /// <summary>Hilo sendero: Daniel anda a tientas por el bosque de noche, sin luz. PENDIENTE DE REVISAR.</summary>
        public const string SenderoAOscuras = "No veo dónde piso.";
        public const string Salir1 = "Niebla. Anoche no la había.";
        public const string Salir2 = "Huele a tierra mojada. No ha llovido.";
        public const string Salir3 = "Ni un grillo. Anoche los había.";
        public const string WalkieSinCorriente = "El walkie solo da ruido. Sin corriente en la torre no hay repetidor.";
        public const string Bidon = "El bidón de gasolina. Queda más de medio.";
        public const string PuertaCerrada = "La puerta. La dejé abierta.";
        public const string GeneradorSeco = "El depósito está seco. El bidón de gasolina se quedó junto a la furgoneta.";
        public const string GeneradorSecoDentro = "El depósito está seco. La garrafa de gasolina se quedó en casa, junto a la puerta.";
        public const string GeneradorSinBidon = "Queda un resto de gasolina en la lata de reserva. Sirve.";
        public const string Repostar = "Vacío el bidón en el depósito. Huele a gasolina y a tierra mojada.";
        public const string Tiron1 = "Tiro del arranque. Nada.";
        public const string Tiron2 = "Tose. Se cala.";
        public const string Arranca = "Arranca.";
        public const string GeneradorBien = "Ronronea. Mientras tenga gasolina, hay luz.";
        // Hilo sendero, 9/12/2026 (Josemi: sin postes; el sendero se recorre con la linterna). Antes: «Las luces del sendero.
        // Una detrás de otra, hasta la torre.» Los textos de este hilo están PENDIENTES DE REVISAR por el coordinador.
        public const string Luces1 = "La torre también. El sendero, entre medias, sigue a oscuras.";
        public const string Luces2 = "Hacia el pueblo, nada. Ni una ventana.";
        public const string WalkieLlamando = "El walkie. Alguien llama, pero no llega entero.";
        public const string WalkieNoOye = "No me oye. Hay que contestar desde la emisora de la torre.";
        public const string TeleVuelve = "Ha vuelto sola. Nieve. La cadena ya no emite.";
        public const string RadioVuelve = "Solo estática. Ni la comarcal.";
        public const string VentanaLuz = "Vuelve a verse la luz de la torre.";
        public const string Silueta = "Ahí había alguien.";

        // ------------------------------------------------------------ Pensamientos: torre
        public const string PieTorre = "Aquí ya no llega el motor. Y algo zumba. Viene de debajo de la torre.";
        /// <summary>Escena sin reconstruir: el generador sigue al pie de la torre y el motor se oye.</summary>
        public const string PieTorreConMotor = "Debajo del motor zumba otra cosa. Viene de debajo de la torre.";
        public const string Cabina = "La emisora está encendida. Alguien llama por el canal de Valdara.";
        public const string EmisoraSinLuz = "Muerta. Sin el generador aquí arriba no funciona nada.";
        public const string EmisoraCoges = "Cojo el micrófono.";
        public const string MonitorSinLuz = "Sin corriente las cámaras no dan imagen. Antes, el generador.";
        /// <summary>La tablet de las cámaras no se coge hasta que el cabo hace el encargo.</summary>
        public const string TabletTarde = "Las cámaras del puesto. Hasta las seis no entro de turno.";
        public const string TabletAntes = "Antes, la emisora. Alguien llama.";
        public const string TrasLlamada = "Solo ruido. Las cámaras: el camino de Valdara.";
        public const string EmisoraRuido = "Solo ruido. Nadie contesta.";

        // ------------------------------------------------------------ Pensamientos: las cámaras, la vuelta y la puerta
        // (Daniel ya no dice lo que se ve por las cámaras: lo mira el jugador y lo reporta. Lo anotado queda en Avisos.)
        public const string CamSinMirar = "Aún no he dado parte del camino de Valdara.";
        public const string TrasCamaras = "Por ahí no baja nadie esta noche. Al cuartel.";
        public const string TrasCamarasFigura = "Había alguien en la pista de la mina. Al cuartel.";
        public const string EsperaDentro = "Salcedo dijo dentro. Mejor espero en casa.";
        public const string VueltaCerrar = "Cierro. Fuera, la niebla ya llega al porche.";
        public const string VueltaEspera = "Aquí dentro solo se oye el motor.";
        public const string PuertaAun = "Mejor cerrada. No sé qué hay ahí fuera.";
        public const string FredPasos = "Pasos. En las tablas del porche.";
        public const string FredGolpes = "Dos golpes. Alguien llama.";
        public const string FredSigue = "No se va. Sigue ahí.";

        // ------------------------------------------------------------ Indicaciones breves del apagón (arriba a la derecha)
        public const string PistaLuz = "Comprueba la luz: el interruptor, junto a la puerta";
        public const string PistaLinterna = "La linterna está en la mesilla";
        public const string PistaGasolina = "La gasolina quedó fuera, junto a la furgoneta";
        public const string PistaGenerador = "Rellena el generador: costado del cuartel";
        public const string PistaArranque = "Tira del arranque hasta que prenda";

        // ------------------------------------------------------------ Rótulos de interacción (van detrás de «[E]  »)
        public const string RotTeleMirar = "mirar la tele", RotTeleEncender = "encender la tele";
        public const string RotRadioEscuchar = "escuchar la radio", RotRadioEncender = "encender la radio";
        public const string RotEmisoraUsar = "usar la emisora", RotEmisoraContestar = "contestar a la emisora";
        public const string RotCama = "acostarse", RotVentana = "mirar por la ventana", RotInterruptor = "dar al interruptor",
                            RotCuadro = "abrir el cuadro", RotDiario = "abrir el diario", RotMapa = "mirar el mapa", RotWalkie = "coger el walkie",
                            RotLinterna = "coger la linterna", RotBidon = "coger el bidón";
        // Los tres papeles de la casa (antes estaban escritos en el constructor; hilo cabaña, 9/12/2026: mismo texto, aquí).
        public const string RotCartaIncorporacion = "leer la carta", TituloCartaIncorporacion = "Carta de incorporación";
        public const string TextoCartaIncorporacion =
            "SERVICIO FORESTAL · COMARCA DE VALDARA\n\nSe comunica a D. Daniel su incorporación como guarda forestal y vigilante del Puesto Forestal 03, monte de Valdara, con efectos del jueves 12 de noviembre de 1987, a las 06:00 horas.\n\nCon la plaza se le cede el uso del cuartel del guarda y de la torre de control.\n\nEl servicio de vigilancia se presta por cuenta de la contrata de la mina.\n\nAl margen, a lápiz, con tu letra:\n«Primer trabajo. No lo estropees.»";
        public const string RotCalendario = "mirar el calendario", TituloCalendario = "Calendario",
                            TextoCalendario = "Las últimas noches están tachadas. La de hoy, todavía no.";
        public const string RotFotoMina = "mirar la foto", TituloFotoMina = "Fotografía";
        public const string TextoFotoMina =
            "Mina de Valdara. Nueve hombres en la bocamina, con los cascos en la mano. El abuelo es el segundo por la izquierda.\n\nDetrás, a lápiz:\n«Galería vieja. El último día que bajamos todos.»";
        public const string RotArmarioAbrir = "abrir el armario", RotArmarioCerrar = "cerrar el armario",
                            RotAlacenaAbrir = "abrir el armario de la cocina", RotAlacenaCerrar = "cerrar el armario de la cocina",
                            RotNeveraAbrir = "abrir la nevera", RotNeveraCerrar = "cerrar la nevera";
        public const string RotGenRepostar = "repostar", RotGenArrancar = "tirar del arranque", RotGenerador = "generador";
        public const string RotTabletCoger = "coger la tablet de las cámaras", RotTabletMirar = "mirar las cámaras";

        // ------------------------------------------------------------ Pies de pantalla y ayuda
        public const string NotaPie = "[ESC] dejar de leer";
        // Pausa y confirmación de salida (guía de interfaces, páginas 2 y 12). En el bosque no hay opciones ni menú principal.
        public const string PausaTitulo = "PAUSA", PausaReanudar = "REANUDAR", PausaSalir = "SALIR DEL JUEGO";
        public const string PausaPie = "[W] [S] elegir     [E] aceptar     [ESC] reanudar";
        public const string SalirPregunta = "¿Salir del juego?", SalirCancelar = "Cancelar", SalirSi = "Salir", SalirVolver = "Volver", TeclaEsc = "Esc";
        /// <summary>La tecla de usar, en su recuadro junto al objeto.</summary>
        public const string TeclaUsar = "E";
        /// <summary>Nombre de una cámara que no trae el suyo (va seguido de su número).</summary>
        public const string MonitorCamara = "CAM";
        public const string Ayuda = "WASD  andar     RATÓN  mirar     MAYÚS  correr     E  usar     F  linterna     J  diario     M  mapa     T  walkie     C  cámaras     F1  ayuda";
        // Accesos de la esquina inferior derecha (nombre bajo la tecla) y rumbos de la brújula, de 45 en 45 grados desde el norte.
        public const string HudMapa = "Mapa", HudDiario = "Diario", HudWalkie = "Walkie", HudTablet = "Cámaras";

        // ------------------------------------------------------------ Tablet de cámaras (guía de interfaces, páginas 3, 7 y 9)
        /// <summary>Las cámaras del puesto, en el orden en que las crea el constructor (BosqueAsentamiento): la segunda es el encargo del cabo.</summary>
        public static readonly string[] CamarasNombres = { "SENDERO", "CAMINO DE VALDARA", "PISTA DE LA MINA", "CASA DE DANI" };
        public const string TabletCamaras = "CÁMARAS", TabletAvisos = "AVISOS", TabletDirecto = "EN DIRECTO", TabletPilas = "PILAS",
                            TabletReportar = "REPORTAR ANOMALÍA", TabletSinSenal = "SIN SEÑAL", TabletSinAvisos = "Sin avisos.";
        // Lo que dice el botón mientras se anota un parte y al resolverse.
        public const string TabletAnotando = "ANOTANDO…", TabletAnotado = "ANOMALÍA ANOTADA", TabletSinConfirmar = "SIN CONFIRMAR",
                            TabletYaAnotado = "YA ESTÁ ANOTADO";
        public const string TabletPie = "[W] [S] cámara     [A] [D] pestaña     [ESPACIO] reportar     [ESC] guardar";
        public const string TabletPieAvisos = "[A] [D] pestaña     [ESC] guardar";
        /// <summary>Arriba a la derecha, al guardar la tablet por primera vez y cuando llega un aviso con ella guardada.</summary>
        public const string TabletTecla = "[C] tablet de cámaras";
        public const string TabletAvisoNuevo = "Tablet: aviso nuevo   [C]";
        /// <summary>Indicación sobre la tablet durante la primera vigilancia (el tutorial de la guía).</summary>
        public const string TabletGuia = "Busca el camino de Valdara y reporta lo que veas.";
        public const string TabletGuiaHecho = "Parte anotado. Guarda la tablet y vuelve al cuartel.";
        // Avisos (pestaña Avisos, cada uno con su hora). {0} = nombre de la cámara.
        public const string TabletMovimiento = "Algo ha cambiado en una cámara. Revísalas.";
        public const string TabletParteCamino = "Camino de Valdara: niebla cerrada, no se ve el firme. Anotado en el parte.";
        public const string TabletPartePista = "Pista de la mina: una persona parada en la pista. Anotado en el parte.";
        public const string TabletParteNada = "{0}: sin confirmar. Nada que anotar.";
        public static readonly string[] Rumbos = { "N", "NE", "E", "SE", "S", "SO", "O", "NO" };

        // ------------------------------------------------------------ Mapa
        public const string MapaTitulo = "MONTE DE VALDARA";
        public const string MapaPuesto = "PUESTO 03";
        public const string MapaPie = "[M] cerrar";
        public const string MapaCasa = "CUARTEL DEL GUARDA", MapaTorre = "TORRE DE CONTROL", MapaCruce = "CRUCE", MapaSendero = "SENDERO DE LA TORRE",
                            MapaCarbonera = "LA CARBONERA", MapaPenas = "LAS PEÑAS", MapaValdara = "VALDARA (sur) · 4 km",
                            MapaPista = "PISTA DE LA MINA (norte)", MapaCortada = "CORTADA", MapaYo = "yo";
        // Anotaciones a lápiz de Daniel, según avanza la noche.
        // La línea del Collado, sin corriente desde el apagón (Josemi, 9/12/2026; rótulo de docs/lore/TEXTOS_PROPUESTOS.md,
        // 8.1: «LÍNEA DEL COLLADO · sin servicio»). En el plano va en dos renglones porque en uno no cabe.
        public const string MapaLinea = "LÍNEA DEL COLLADO", MapaLineaEstado = "sin servicio";
        public const string MapaNotaSinLuz = "sin luz", MapaNotaLuces = "luz: ha vuelto",
                            MapaNotaValdara = "Valdara: sin luz, sin teléfono", MapaNotaExplosion = "explosión. cerrada",
                            MapaNotaCamino = "camino: niebla cerrada", MapaNotaAtajo = "al dorso: el atajo de Fred";

        // ------------------------------------------------------------ Reservado para la versión siguiente (no se usa en el prólogo)
        public const string RadioMunicipal = "«Atención a los vecinos de Valdara.\n\nSe recomienda permanecer en los domicilios hasta recibir nuevas indicaciones.\n\nEl personal sanitario solicita que no se traslade a los enfermos por cuenta propia.\n\nRogamos que dejen libre la carretera de la mina.\n\nRepetimos: la carretera de la mina debe permanecer libre.»";
    }
}
