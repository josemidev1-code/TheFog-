#!/usr/bin/env python3
"""
THE FOG — baraja de eventos 2 (hilo eventos, coordinador, 2/12/2026).

Fuente única de los eventos nuevos de docs/coordinacion/guion/EVENTOS_2.md: escribe las cartas en
Assets/Resources/Cartas/<id>.json, añade las familias del viaje a Assets/Resources/Cabana/cabana.json y los rasgos de
semilla nuevos a Assets/Resources/Cartas/_memoria.json. Ejecutar desde la raíz del proyecto:

    python3 tools/eventos/eventos2.py

Los textos son del guion (EVENTOS_2.md): si se cambian aquí, se cambian allí.
"""
import json
import os

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
CARTAS = os.path.join(RAIZ, "Assets", "Resources", "Cartas")


def O(texto, efectos=(), resultado="", condiciones=(), abre="", retraso=0):
    return {"texto": texto, "condiciones": list(condiciones), "efectos": list(efectos), "resultado": resultado,
            "abre": abre, "retraso": retraso}


def M(condiciones, texto):
    return {"condiciones": list(condiciones), "texto": texto}


def V(condiciones, texto, titulo=None, opciones=None, matices=()):
    v = {"condiciones": list(condiciones), "texto": texto, "matices": list(matices)}
    if titulo:
        v["titulo"] = titulo
    if opciones:
        v["opciones"] = opciones
    return v


BARAJA = []


def C(id, tipo, titulo, decision, fases, dias, texto, opciones, condiciones=(), peso=8, matices=(), sonido="",
      ambiente="", nota="", encadenada=False, variantes=(), alucinacion=False, modificadores=()):
    BARAJA.append({
        "id": id, "tipo": tipo, "titulo": titulo, "tipoDecision": decision, "fases": list(fases), "dias": list(dias),
        "condiciones": list(condiciones), "peso": 0 if encadenada else peso, "modificadores": list(modificadores),
        "unaVez": True, "obligatoria": False, "soloEncadenada": encadenada, "texto": texto, "matices": list(matices),
        "opciones": opciones, "presionSegundos": 0, "opcionPorDefecto": 0, "sonido": sonido, "ambiente": ambiente,
        "alucinacion": alucinacion, "nota": "EVENTOS_2.md · " + id + (". " + nota if nota else ""),
        "variantes": list(variantes)})


D3 = [1, 2, 3]
# Madrugadas en vela: el rasgo «vela» decide qué noches de la partida no se duerme bien (unas tres de cada siete). Solo
# esas madrugadas pueden traer algo, salvo que haya un motivo fuerte (un infectado dentro, la pierna muy fría).
VELA = ("rasgo:vela==d1&dia==1|rasgo:vela==d12&dia==1|rasgo:vela==d13&dia==1|rasgo:vela==d2&dia==2|rasgo:vela==d12&dia==2|"
        "rasgo:vela==d23&dia==2|rasgo:vela==d3&dia==3|rasgo:vela==d23&dia==3|rasgo:vela==d13&dia==3|dia>=4")
D23 = [2, 3]

# ===================================================================================================== A. MADRUGADA
# La madrugada era siempre igual (nada). Ahora sale algo pequeño SOLO si hay motivo: compañía, niebla, ánimo bajo, la
# pierna, lo que se vio. Casi la mitad de las madrugadas siguen en silencio.

C("madr_reloj", "casa", "Las tres y doce", "silenciosa", ["madrugada"], D3,
  "Me despierto sin saber por qué. El reloj de la muñeca marca las tres y doce.\n\nLo miro un rato. La aguja larga no se mueve.",
  [O("Darle cuerda", ["bandera:reloj_cuerda"], "Doy cuerda hasta que hace tope. Vuelve a andar. A las tres y trece me duermo."),
   O("Dejarlo así", ["bandera:reloj_parado"], "Que se quede en las tres y doce. Por la mañana sigo sin saber qué hora es.")],
  condiciones=[VELA, "dia>=2"], peso=7,
  matices=[M(["bandera:daniel_no_fiable"], "Tengo la sensación de haberme despertado ya otras veces a esta misma hora. No me acuerdo de ninguna.")],
  sonido="Nada. Ni siquiera el tic del reloj.", ambiente="Oscuro. El quinqué apagado. La esfera, apenas.",
  nota="Siembra reloj_parado (lo lee man_diario)")

C("madr_respiraciones", "casa", "Respiraciones", "silenciosa", ["madrugada"], D3,
  "En el cuartel duermen. Desde mi catre oigo respirar a todos, cada uno a su ritmo.\n\nSin querer, empiezo a contarlas.",
  [O("Contarlas hasta el final", ["bandera:conto_respiraciones", "si(dentro:infectado>=1):bandera:respiracion_rara"],
     "Cuento hasta cien. Me duermo contando."),
   O("Darme la vuelta", [], "Me pongo de cara a la pared. Las sigo oyendo igual.")],
  condiciones=["dentro:infectado>=1|"+VELA+"", "dentro:alguien>=1"], peso=9,
  matices=[M(["dentro:infectado>=1"], "Una de ellas no va al ritmo de nadie. Coge aire muy despacio, mucho rato, y lo suelta de golpe, como quien ha estado mucho tiempo debajo del agua.")],
  sonido="Respiraciones. Una más lenta que las demás, si la hay.", ambiente="Cuartel a oscuras, bultos en los catres, la estufa en brasas.",
  nota="Informa sin decir quién: si hay un infectado dentro, una respiración no casa (respiracion_rara)")

C("madr_cocina", "casa", "Un vaso de agua", "cotidiana", ["madrugada"], D3,
  "No puedo dormir. Me levanto a por agua. La cocina está helada y el grifo tarda en dar.\n\nMe quedo de pie, descalzo, con el vaso en la mano.",
  [O("Beber y volver a la cama", [], "El agua sabe a cañería. Vuelvo a la cama y me tapo hasta la nariz."),
   O("Sentarme a esperar que amanezca", ["medida:animo-1", "bandera:espero_amanecer"],
     "Me siento en la silla de la cocina. A las seis, la ventana se pone gris. Nadie me ha visto.")],
  condiciones=[VELA, "ocupantes==0", "medida:animo<=6"], peso=8,
  sonido="El grifo, que tose antes de dar agua. Después, el frigorífico.", ambiente="La cocina sin luz; la ventana, un rectángulo negro.")

C("madr_generador", "casa", "El generador tose", "recursos", ["madrugada"], D3,
  "Abajo, el generador cambia de ruido. Tose dos veces, se recupera, vuelve a toser.\n\nSi se para, se para la torre.",
  [O("Bajar con la linterna", ["recurso:pilas-1", "bandera:bajo_generador_noche"],
     "Bajo en camiseta. El filtro estaba medio tapado. Lo golpeo con la mano hasta que el ruido se endereza.",
     condiciones=["recurso:pilas>=1"]),
   O("Taparme la cabeza", ["bandera:generador_toso", "si(recurso:gasolina<=0):bandera:torre_paro_noche"],
     "Me tapo. Cuento las toses. A la sexta dejo de contar.")],
  condiciones=[VELA, "!bandera:torre_sin_corriente", "recurso:gasolina<=1"], peso=5,
  sonido="El generador: ronroneo, una tos, silencio de medio segundo, ronroneo.", ambiente="Oscuro; desde la ventana, la caseta del generador con su bombilla.",
  nota="Con el bidón vacío, taparse deja torre_paro_noche (la usa el guion de la torre)")

C("madr_luz_monte", "casa", "Una luz en el monte", "identidad", ["madrugada"], D23,
  "Por la ventana, monte arriba, una luz. Pequeña, amarilla, quieta. Donde está la mina no vive nadie.\n\nSe apaga. Se vuelve a encender un poco más abajo.",
  [O("Apuntarlo en el diario", ["bandera:vio_luz_mina"], "«3:40. Una luz en la pista de la mina. Baja.» La letra me sale temblando.",
     abre="dia_luz_pregunta", retraso=1),
   O("Correr la cortina", ["bandera:no_miro_luz"], "Corro la cortina. La luz se queda en el párpado un buen rato.")],
  condiciones=[VELA], peso=8,
  sonido="Nada. El frío del cristal en la frente.", ambiente="Monte negro, niebla en la falda, un punto amarillo.",
  nota="Siembra vio_luz_mina; abre dia_luz_pregunta al día siguiente en Valdara")

C("madr_radio", "radio", "La emisora sola", "silenciosa", ["madrugada"], D3,
  "La emisora se enciende sola con un chasquido. No hay voz en el canal.\n\nHay otra cosa.",
  [O("Escuchar hasta el final", ["bandera:escucho_radio_madrugada", "si(rasgo:radio_noche==pitidos):bandera:oyo_pitidos"],
     "Dura cuatro minutos. Luego, estática, y la luz del dial se apaga sola."),
   O("Apagarla", [], "Giro el mando hasta el tope. El chasquido me deja los oídos zumbando.")],
  condiciones=[VELA, "!bandera:torre_sin_corriente", "dia>=2|bandera:hablo_con_voz"], peso=5,
  variantes=[
      V(["rasgo:radio_noche==rosario"], "La emisora se enciende sola con un chasquido. Una mujer reza el rosario, muy lejos, en una frecuencia que no es la nuestra.\n\nVa por el cuarto misterio. Al final de cada avemaría hay un silencio un poco más largo de lo normal."),
      V(["rasgo:radio_noche==pitidos"], "La emisora se enciende sola con un chasquido. Pitidos. Tres cortos, uno largo. Otra vez. Otra vez.\n\nNo es morse. O no es un morse que yo sepa."),
      V(["rasgo:radio_noche==verbena"], "La emisora se enciende sola con un chasquido. Música de verbena, un pasodoble con mucho eco, como grabado en un pabellón vacío.\n\nCuando acaba, aplauden. Muy pocas manos.")],
  sonido="Chasquido. Luego, lo que diga la variante. Debajo, estática fina.", ambiente="La luz verde del dial en la pared.",
  nota="Rasgo nuevo radio_noche (rosario, pitidos, verbena): la misma noche suena distinta en cada partida")

C("madr_pierna", "casa", "La pierna fría", "identidad", ["madrugada"], D3,
  "La pierna derecha me despierta. No duele. Está fría, de dentro afuera, como si la hubiera tenido metida en el río.\n\nLa toco. No la noto del todo.",
  [O("Acercarla a la estufa", ["recurso:lena-1", "medida:exposicion-1"], "Echo un leño y me siento con la pierna estirada hacia el fuego. A la media hora vuelve el hormigueo. Nunca me había alegrado de un hormigueo.",
     condiciones=["recurso:lena>=1"]),
   O("No mirarla", ["medida:exposicion+1", "bandera:no_miro_pierna"], "Me tapo. Mañana. Mañana la miro.")],
  condiciones=["medida:exposicion>=7|" + VELA, "bandera:daniel_pierna|medida:exposicion>=4"], peso=10,
  sonido="La estufa, si hay brasas. Si no, nada.", ambiente="Catre, manta, la pierna fuera de la manta, más pálida que la otra.",
  nota="El calor frena (canon p_pierna): acercarla baja exposición")

C("madr_sofia", "casa", "El teléfono", "identidad", ["madrugada"], D3,
  "Sueño que suena el teléfono del piso de Valladolid. Sé que es Sofía. Sé que no lo voy a coger.\n\nMe despierto con la mano estirada hacia una mesilla que aquí no existe.",
  [O("Levantarme a escribirle", ["bandera:sueno_sofia", "medida:animo+1"], "Escribo dos líneas en el margen del diario. No digo nada importante. Me sienta bien igual."),
   O("Quedarme quieto", ["medida:animo-1"], "Me quedo con la mano fuera de la manta hasta que se me enfría.")],
  condiciones=[VELA, "medida:animo<=5", "!bandera:carta_rota"], peso=8,
  sonido="El timbre del sueño se apaga antes de abrir los ojos.", ambiente="Oscuridad completa, luego la ventana gris.")

C("madr_fred", "personaje", "Fred no duerme", "confianza", ["madrugada"], D3,
  "Fred está sentado junto a la estufa, con la gorra puesta, mirando las brasas. No me ha oído levantarme.\n\n—Las noches de antes eran más cortas —dice, sin volverse.",
  [O("Sentarme con él", ["medida:fred+1", "bandera:madrugada_con_fred"], "No hablamos. A las cinco me pasa la petaca. Bebo. Me la devuelve sin limpiar el gollete."),
   O("Hacerme el dormido", [], "Vuelvo al catre despacio. Le oigo tararear algo muy bajo. Una jota, creo.")],
  condiciones=[VELA, "vecino:fred:dentro"], peso=9,
  matices=[M(["bandera:fred_sabe_juli"], "—A Julián le daban miedo las brasas —dice luego—. Decía que se parecían a la galería siete.")],
  sonido="Brasas. Una respiración ronca.", ambiente="Solo la luz de la estufa en la cara de Fred.")

C("madr_golpe", "puerta", "Un golpe", "silenciosa", ["madrugada"], D23,
  "Un golpe en la puerta. Uno solo. No es una llamada: es como si alguien hubiera apoyado el hombro.\n\nEspero el segundo. No llega.",
  [O("Mirar por la mirilla", ["bandera:miro_golpe"], "El porche, la niebla, la tabla floja que cruje sola cuando hiela. Nadie. En la madera, a la altura de mi cara, una marca húmeda.",
     abre="man_marca_puerta", retraso=1),
   O("Quedarme sentado", ["bandera:golpe_madrugada"], "Me quedo sentado en el borde del catre hasta que deja de ser de noche.")],
  condiciones=[VELA, "niebla>=2|!bandera:luz_porche"], peso=7,
  sonido="Un golpe sordo, de cuerpo, no de nudillos. Después, el crujido de la tabla del porche.", ambiente="La puerta atrancada; la mirilla, un punto gris.",
  nota="Abre man_marca_puerta la mañana siguiente")

C("madr_perro_lejos", "exterior", "Un perro, lejos", "cotidiana", ["madrugada"], D23,
  "Muy lejos, hacia el pueblo, aúlla un perro. Para. Vuelve a empezar, más cerca de la mina.\n\nPienso en el de Tomás. Pienso que no tengo por qué pensar en el de Tomás.",
  [O("Seguir escuchando", ["bandera:oyo_perro_lejos"], "Al cuarto aullido se corta en mitad, como si le hubieran tapado el hocico."),
   O("Taparme los oídos", [], "Me duermo con las manos en las orejas.")],
  condiciones=[VELA, "bandera:perro_dejado|vecino:tomas:ido|bandera:tomas_fuera"], peso=8,
  sonido="Un aullido largo con mucho eco de valle; el último, cortado.", ambiente="Nada que ver. Solo oír.")

C("madr_escarcha", "casa", "La escarcha", "silenciosa", ["madrugada"], D3,
  "El cristal de la ventana se ha llenado de escarcha. Helechos blancos, como siempre.\n\nEn el centro hay un trozo sin helar. Del tamaño de una mano abierta.",
  [O("Limpiarla con la manga", [], "Froto. Detrás, el porche vacío. La escarcha vuelve a cerrarse sobre el trozo limpio en un minuto."),
   O("Dejarla", ["bandera:dejo_escarcha"], "No la toco. Por la mañana la mano sigue ahí. Más alta, me parece. No puede ser.")],
  condiciones=[VELA, "rasgo:tiempo==escarcha"], peso=9, alucinacion=False,
  matices=[M(["bandera:daniel_no_fiable"], "Pongo mi mano encima, por dentro. Es igual que la mía.")],
  sonido="El cristal crujiendo al enfriarse.", ambiente="Luz azul de antes del alba a través del hielo.")

C("madr_torre_luz", "casa", "La luz de la torre", "confianza", ["madrugada"], D3,
  "Arriba, en la torre, la luz de la caseta se enciende y se apaga. Tres veces. Luego se queda encendida.\n\nAllí duerme alguien a quien subí yo.",
  [O("Subir a ver", ["recurso:pilas-1", "bandera:subio_torre_noche", "si(torre:infectado>=1):medida:exposicion+1"],
     "Subo los ochenta escalones con la linterna. Duerme. O está tumbado con los ojos abiertos. Desde la puerta no lo distingo.",
     condiciones=["recurso:pilas>=1"]),
   O("Esperar a que se apague", [], "No se apaga. Me duermo antes que ella.")],
  condiciones=[VELA, "torre:alguien>=1"], peso=9,
  sonido="El zumbido de la torre. Nada más.", ambiente="La torre negra contra el cielo menos negro; arriba, un cuadrado de luz.")

C("madr_niebla_puerta", "casa", "Por debajo de la puerta", "silenciosa", ["madrugada"], D3,
  "La niebla entra por debajo de la puerta. Muy despacio, pegada al suelo, como leche derramada.\n\nHuele a sótano.",
  [O("Poner una toalla", ["bandera:toalla_puerta"], "Enrollo la toalla y la pego al quicio. Por la mañana está mojada y fría, y huele igual."),
   O("Mirarla avanzar", ["medida:exposicion+1"], "Llega hasta la pata de la mesa. Ahí se queda, como si esperara permiso.")],
  condiciones=[VELA, "niebla>=2|bandera:torre_paro_noche|bandera:ventana_abierta"], peso=10,
  sonido="Nada. La niebla no suena.", ambiente="El suelo de madera, una franja blanca que entra del porche.",
  nota="Niebla aire de la mina (canon p_niebla): el olor a sótano es pista, no pieza")

# ===================================================================================================== B. MAÑANA
C("man_parabrisas", "casa", "El cristal de la furgoneta", "cotidiana", ["manana"], D3,
  "El parabrisas de la furgoneta amanece blanco. Hay que verlo antes de bajar al pueblo.",
  [O("Rascarlo con el carné de la Diputación", ["bandera:carne_rayado"], "Rasco con el carné hasta que se ve la carretera. Mi foto queda arañada, de lado a lado."),
   O("Echarle agua de la estufa", ["recurso:lena-1"], "El agua templada abre dos ríos negros en el hielo. El cristal cruje pero aguanta.",
     condiciones=["recurso:lena>=1"])],
  condiciones=["rasgo:tiempo==escarcha|rasgo:tiempo==llovizna"], peso=2,
  variantes=[V(["rasgo:tiempo==llovizna"], "Ha llovido fino toda la noche y se ha helado al amanecer. El parabrisas de la furgoneta es una sola lámina, lisa como un espejo sucio.\n\nMe veo en él, con la cara de no haber dormido.")],
  sonido="Plástico contra hielo.", ambiente="Mañana gris, la furgoneta blanca de escarcha junto a la leñera.",
  nota="Rasgo nuevo tiempo (escarcha, llovizna, viento, calma)")

C("man_pajaro", "casa", "Un pájaro en el porche", "silenciosa", ["manana"], D23,
  "En el porche hay un arrendajo muerto. Entero, sin una marca, con las alas pegadas al cuerpo como si se hubiera dormido al vuelo.\n\nEstá helado.",
  [O("Enterrarlo junto a la leñera", ["bandera:pajaro_enterrado"], "La tierra está dura. Hago un agujero pequeño con la pala. No sé por qué me tomo tantas molestias."),
   O("Tirarlo al monte", ["bandera:pajaro_tirado"], "Lo cojo por una pata y lo lanzo lejos. No oigo dónde cae.", abre="man_pajaro_otro", retraso=1),
   O("Dejarlo", [], "Lo dejo donde está. Al volver por la tarde ya no está. No han quedado plumas.")],
  peso=2,
  sonido="Nada en el monte. Ni un pájaro.", ambiente="Las tablas del porche con escarcha, el pájaro azul y pardo en el centro.")

C("man_pajaro_otro", "casa", "Otro", "silenciosa", ["manana"], D23,
  "Otro arrendajo en el porche. En el mismo sitio. En la misma postura.\n\nNo es el de ayer. El de ayer lo tiré al monte.",
  [O("Enterrarlo esta vez", ["bandera:pajaro_enterrado"], "Lo entierro. Pongo una piedra encima. Me siento estúpido y no quito la piedra."),
   O("Mirar hacia el monte", ["medida:animo-1"], "Entre los pinos no se mueve nada. Ni una rama.")],
  encadenada=True, sonido="Nada.", ambiente="Igual que ayer, exactamente.",
  nota="Encadenada desde man_pajaro (tirarlo)")

C("man_botas", "casa", "Las botas", "identidad", ["manana"], D23,
  "Las botas están junto a la puerta, donde las dejé. Mojadas. Por dentro también.\n\nAnoche no salí. Estoy casi seguro de que anoche no salí.",
  [O("Mirar la suela", ["bandera:barro_mina", "medida:exposicion+1"], "Barro en las suelas. Rojizo, con brillos, pegajoso. En el camino de la cabaña la tierra es negra."),
   O("Ponerlas junto a la estufa", ["bandera:botas_secando"], "Las pongo a secar. El cuartel huele a cuero mojado toda la mañana.")],
  condiciones=["bandera:daniel_no_fiable|bandera:no_miro_pierna|bandera:bebio_fuente"], peso=3,
  sonido="La estufa. Una gota que cae de una bota.", ambiente="Dos botas militares junto a la puerta, oscuras de agua.",
  nota="Barro rojizo de la mina: Daniel anda de noche hacia la mina (etapa de la infección, canon). No es alucinación")

C("man_lena", "casa", "La leña", "recursos", ["manana"], D23,
  "La leña de la leñera no está como la dejé. Yo apilo a la manera del abuelo, cruzada. Esta está en fila.\n\nFaltan troncos. O me lo parece.",
  [O("Contarla", ["bandera:conto_lena", "si(medida:pueblo<=3):recurso:lena-1"], "Cuento dos veces. Me salen dos números distintos."),
   O("Volver a apilarla cruzada", ["medida:animo+1"], "Media hora de apilar. Me quita el frío y las ganas de pensar."),
   O("Dejarlo", ["bandera:lena_movida"], "Será el viento. No hay viento.")],
  peso=2, sonido="Troncos que se golpean.", ambiente="La leñera bajo el alero, troncos en fila donde ayer estaban cruzados.",
  matices=[M(["vecino:matias:dentro|bandera:matias_confia"], "Matías apila así. En fila, como en los almacenes de la empresa.")],
  nota="Con el pueblo en contra (pueblo<=3), sí falta leña")

C("man_diario", "casa", "Una línea en el diario", "identidad", ["manana"], D23,
  "Abro el diario para apuntar el parte. En la página de ayer, debajo de lo último que escribí, hay una línea más.\n\nEs mi letra.",
  [O("Leerla", ["bandera:leyo_linea_diario"], "«No apagues la torre aunque te lo pida el abuelo.» No recuerdo haberla escrito. El abuelo lleva tres años muerto."),
   O("Arrancar la hoja", ["bandera:arranco_hoja_diario", "medida:animo-1"], "La arranco y la meto en la estufa sin leerla. Durante el resto del día me arrepiento.")],
  condiciones=["bandera:daniel_no_fiable|bandera:espero_amanecer|bandera:reloj_parado"], peso=2.5, alucinacion=True,
  matices=[M(["bandera:reloj_parado"], "Al lado, una hora apuntada: 3:12.")],
  sonido="Papel.", ambiente="El diario de hule negro abierto sobre la mesa, la línea con la tinta más fresca que las demás.",
  nota="Alucinación: la escribió Daniel de madrugada (exposición). Liga con p_torre sin darla")

C("man_cafe_fred", "personaje", "El café de Fred", "confianza", ["manana"], D23,
  "Fred ha hecho café antes de que me levante. Ha usado mi cazo, mi café, mi taza.\n\nEstá tan cargado que se queda pegado a la loza.",
  [O("Tomármelo", ["medida:fred+1", "medida:animo+1"], "—Así lo hacíamos abajo —dice—. Para no dormirse en el relevo.\nNo vuelvo a dormir hasta la noche."),
   O("Decirle que no toque mis cosas", ["medida:fred-1", "bandera:fred_rinyo_cafe"], "Asiente. Lava la taza. No vuelve a tocar nada mío. Tampoco me vuelve a hacer café.")],
  condiciones=["vecino:fred:dentro"], peso=2.5,
  sonido="El cazo en la chapa. Fred sorbiendo.", ambiente="La cocina con vaho, Fred de espaldas, la gorra en la mesa.")

C("man_parte_radio", "radio", "El parte del tiempo", "silenciosa", ["manana"], D3,
  "En la radio de pilas, el parte de Radio Nacional: «Cielos despejados en toda la provincia de León. Heladas débiles.»\n\nPor la ventana no se ve la leñera.",
  [O("Apuntar la hora del parte", ["bandera:apunto_parte"], "8:05. Apunto también: niebla, cinco metros. No sé para quién lo apunto."),
   O("Apagarla", [], "La apago. El silencio de después es peor que el parte.")],
  peso=2,
  matices=[M(["niebla>=2|dia>=3"], "Dicen el nombre de los pueblos uno por uno. Valdara no lo dicen. Ni para bien ni para mal.")],
  sonido="Radio de pilas con poca señal; la sintonía del parte.", ambiente="Blanco en la ventana, de arriba abajo.")

C("man_corzo", "exterior", "El corzo", "cotidiana", ["manana"], D3,
  "En el linde, un corzo. Quieto, mirando la cabaña. No come, no mueve las orejas.\n\nNos miramos un rato largo.",
  [O("Quedarme mirando", ["medida:animo+1", "bandera:miro_corzo"], "Al final se da la vuelta y se va sin prisa. Hacía días que no veía algo vivo que no tuviera miedo."),
   O("Dar una palmada", [], "Se va de un salto. Me queda la palmada en las manos, picando.")],
  condiciones=["niebla<=2"], peso=2, sonido="Nada. Luego, ramas.", ambiente="Niebla baja entre los pinos; un corzo en el borde, gris como ella.",
  nota="Fauna (FAUNA.md): siempre lejos y en silueta")

C("man_foto", "casa", "La foto", "identidad", ["manana"], D23,
  "La foto de Sofía se ha caído de la repisa. Boca abajo, en el suelo, con el cristal entero.",
  [O("Levantarla", ["medida:animo-1"], "Sale riéndose de algo que dije yo en el 85. No me acuerdo de qué."),
   O("Dejarla así", ["bandera:foto_boca_abajo"], "La dejo boca abajo. Paso por encima todo el día.")],
  condiciones=["!bandera:foto_boca_abajo", "rasgo:tiempo==viento|bandera:ventana_abierta"], peso=2.5,
  sonido="Viento en la chapa del tejado.", ambiente="La repisa con el hueco del marco y una línea de polvo.")

C("man_bidon", "casa", "La marca del bidón", "recursos", ["manana"], D23,
  "Ayer hice una raya con la navaja en el bidón, a la altura de la gasolina. Hoy la gasolina está dos dedos más abajo.\n\nEl generador no gasta tanto.",
  [O("Atar la tapa con alambre", ["bandera:bidon_atado"], "Doy diez vueltas de alambre. Si alguien lo quiere, que se corte las manos."),
   O("Esconder un bidón en el monte", ["bandera:bidon_escondido"], "Lo escondo bajo las ramas del pino grande. Ahora tengo que acordarme de qué pino es el grande.")],
  condiciones=["dentro:alguien>=1|bandera:lena_movida"], peso=2,
  sonido="El bidón metálico, hueco, cuando lo golpeo.", ambiente="La caseta del generador, el bidón rojo con una raya brillante.")

C("man_marca_puerta", "casa", "La marca", "silenciosa", ["manana"], D23,
  "La marca de anoche sigue en la puerta. A la altura de mi cara. Se ha secado en un cerco blanquecino, como de sal.",
  [O("Lijarla", ["bandera:lijo_marca"], "Lijo hasta que sale madera nueva. Queda una mancha más clara. Ahora se ve más."),
   O("Tocarla", ["medida:exposicion+1"], "Está fría. Más fría que el resto de la puerta. Huele a la niebla de dentro de la mina.")],
  encadenada=True, sonido="Lija contra madera.", ambiente="La puerta por fuera, de día, la marca a metro setenta.",
  nota="Encadenada desde madr_golpe (mirar por la mirilla)")

# ===================================================================================================== C. DÍA (Valdara)
# Encuentros de calle entre parada y parada (el motor saca una carta de «dia» en Valdara). Ninguno es una persona del
# reparto: son el pueblo. Muchos cambian del jueves al sábado.

C("dia_nina_ventana", "exterior", "Una niña en la ventana", "silenciosa", ["dia"], D3,
  "En un primer piso de la calle Real, una niña con el pelo muy corto pega la cara al cristal. Me saluda con la mano.\n\nUn brazo de mujer la aparta y corre la cortina.",
  [O("Saludar", ["bandera:saludo_nina"], "Saludo a una cortina. Me siento mayor de lo que soy."),
   O("Seguir andando", [], "Sigo. Noto la cortina detrás de mí toda la calle.")],
  peso=2,
  variantes=[V(["dia==3"], "En el primer piso de la calle Real ya no hay cortina. Han clavado una manta por dentro.\n\nEn una esquina de la manta asoma un dedo. Da tres golpecitos en el cristal.",
               opciones=[O("Dar tres golpecitos en la farola", ["bandera:golpecitos_nina"], "Doy tres golpes en la farola con el nudillo. El dedo se va."),
                         O("No mirar", [], "Cruzo a la otra acera.")])],
  sonido="Calle vacía. Un cristal.", ambiente="Fachada de cal sucia, un balcón de hierro, la niña detrás del vidrio.")

C("dia_coche", "exterior", "Un coche en marcha", "dilema", ["dia"], D3,
  "Un Seat 127 aparcado en la cuneta, con el motor en marcha y la puerta del conductor abierta. Dentro no hay nadie. En el asiento, un bolso de mujer.\n\nEl depósito está casi lleno.",
  [O("Apagarlo y dejar las llaves en el bolso", ["medida:pueblo+1", "bandera:apago_127"], "Lo apago. Dejo las llaves en el bolso y el bolso debajo del asiento. Si vuelve, lo encontrará."),
   O("Sacarle gasolina con la goma", ["recurso:gasolina+1", "medida:pueblo-1", "bandera:robo_127"], "La gasolina sabe a lo que sabe. Lleno medio bidón. Nadie me ve. Eso creo."),
   O("Dejarlo", [], "Lo dejo con el motor en marcha. Cuando vuelvo a pasar, se ha calado solo.")],
  condiciones=["dia>=2"], peso=2,
  matices=[M(["dia>=3"], "En el cristal de atrás, con el dedo en el vaho, alguien ha escrito una fecha: 11-11-87.")],
  sonido="El motor del 127 al ralentí, irregular.", ambiente="Un coche beige con la puerta abierta en la niebla, el piloto de dentro encendido.")

C("dia_viejo_silla", "exterior", "Un viejo en su puerta", "confianza", ["dia"], D23,
  "Un viejo sentado en una silla de enea en la puerta de su casa, con la boina puesta. Mira hacia el monte, hacia donde está la mina.\n\nLe doy los buenos días. No me contesta. No parpadea.",
  [O("Ponerle mi bufanda", ["bandera:bufanda_viejo", "medida:pueblo+1"], "Le pongo la bufanda. Ni se mueve. Tiene las manos encima de las rodillas, abiertas, muy blancas."),
   O("Preguntarle si está bien", ["bandera:pregunto_viejo"], "—Ya viene —dice, sin dejar de mirar el monte—. Ya viene.\nNo me dice quién."),
   O("Seguir", [], "Sigo. Cuando miro atrás, la silla está vacía.")],
  peso=2, sonido="Nada. El viento en la boina.", ambiente="Puerta azul, silla de enea, el viejo de perfil hacia el monte.",
  nota="Infectado en etapa 3 sin nombre: quieto, mirando a la mina (CALIDAD §3). No es del reparto")

C("dia_buzon", "exterior", "El buzón de Correos", "silenciosa", ["dia"], D3,
  "El buzón amarillo de la plaza está lleno hasta la boca. Las cartas asoman por la ranura, mojadas de niebla. Desde que cortaron el puente no viene el cartero.",
  [O("Mirar los remitentes", ["bandera:miro_buzon"], "Facturas. Una postal de Benidorm. Un sobre con membrete: «Vértice, S. A. — Departamento de Personal». Dirigido a un muerto de la lista del 79."),
   O("Empujarlas hacia dentro", [], "Las empujo con dos dedos. Caen al fondo con un ruido blando.")],
  peso=1.5, sonido="Papel mojado.", ambiente="Buzón amarillo de los de antes, cartas saliendo como lenguas.",
  nota="Pista de p_voladura/p_grisu sin cobrarla: el sobre de Vértice a un muerto del 79")

C("dia_gato", "exterior", "Un gato", "cotidiana", ["dia"], D3,
  "Un gato pardo me sigue de parada en parada, a diez metros. Si me paro, se para. Si le miro, se lava.",
  [O("Darle algo de comer", ["recurso:comida-1", "medida:animo+1", "bandera:gato_comida"], "Le dejo un trozo de chorizo en el bordillo. Se lo come sin dejar de mirarme.",
     condiciones=["recurso:comida>=1"], abre="noc_gato", retraso=0),
   O("Echarlo", [], "Pateo el suelo. Se va. Al rato está otra vez a diez metros.")],
  peso=1.5, sonido="Nada. Las uñas del gato en el empedrado.", ambiente="Un gato pardo flaco en la acera de enfrente.",
  nota="Abre noc_gato esa misma noche si se le da de comer")

C("dia_cartel", "exterior", "Se busca", "silenciosa", ["dia"], D3,
  "Pegado en la persiana de la mercería, un papel escrito a mano: «SE BUSCA». Debajo, una foto de carné fotocopiada.",
  [O("Leerlo entero", ["bandera:leyo_cartel"], "«Salió el miércoles a ver el ganado y no ha vuelto. Lleva chaqueta de pana marrón.» Y un teléfono que ya no da señal."),
   O("Arrancar uno", ["bandera:arranco_cartel"], "Lo arranco y lo doblo en cuatro. En la persiana quedan otros tres iguales.")],
  peso=1.5,
  variantes=[V(["rasgo:caso_tele==desaparecido"], "Pegado en la persiana de la mercería, el mismo hombre del telediario. «SE BUSCA.» Han pegado diez carteles iguales, uno al lado de otro, hasta tapar la persiana entera."),
             V(["rasgo:caso_tele==ganado"], "Pegado en la persiana de la mercería: «SE BUSCA PERRO MASTÍN. NO MUERDE.» Alguien ha tachado «NO MUERDE» con bolígrafo.")],
  sonido="Papel pegado que se despega con el viento.", ambiente="Persiana metálica bajada, papeles con cinta.",
  nota="Cambia con el rasgo caso_tele (la noticia de la tele)")

C("dia_mujer_cubo", "exterior", "Lejía", "confianza", ["dia"], D23,
  "Una mujer friega el escalón de su casa a las doce del mediodía, de rodillas, con un cubo de lejía. Friega el mismo sitio una y otra vez.\n\n—Aquí no ha pasado nada —me dice, antes de que yo diga nada.",
  [O("Ofrecerme a ayudarla", ["medida:pueblo+1", "bandera:ayudo_lejia"], "Me da el cepillo. El escalón está limpio desde hace rato. Friego igual."),
   O("Preguntarle qué limpia", ["medida:pueblo-1", "bandera:pregunto_lejia"], "Deja de fregar. Me mira como si yo fuera el que ha manchado el escalón. Entra y cierra.")],
  peso=2, sonido="Cepillo de raíces contra piedra. El chapoteo del cubo.", ambiente="Olor a lejía en la niebla; una mujer con bata y pañuelo.")

C("dia_tiza", "exterior", "Tiza", "silenciosa", ["dia"], D3,
  "En el suelo de la plaza, unos niños han dibujado con tiza una rayuela. En la última casilla, en vez del «cielo», una torre.\n\nDebajo de la torre, una mancha negra hecha con carbón.",
  [O("Preguntar quién lo ha dibujado", ["bandera:pregunto_tiza"], "No queda ningún niño en la plaza. Solo la tiza, y unas huellas pequeñas que van hacia la iglesia."),
   O("Borrarlo con la bota", ["bandera:borro_tiza"], "Froto con la suela. La tiza se va. El carbón no.")],
  peso=1.5, sonido="Nada.", ambiente="Empedrado mojado, colores de tiza deslavados.",
  nota="No es la pieza de los dibujos de los niños de Pilar (p_fuga): es su eco en la calle")

C("dia_furgoneta_blanca", "exterior", "Los del bocadillo", "identidad", ["dia"], D23,
  "Una furgoneta blanca aparcada detrás del ayuntamiento. Dentro, cuatro hombres con el mono blanco bajado hasta la cintura comen bocadillos.\n\nUno me ve y levanta la mano. Normal. Como un albañil.",
  [O("Devolverle el saludo", ["medida:lealtad_vertice+1", "bandera:saludo_monos"], "Levanto la mano. Vuelve a su bocadillo. Me pregunto de qué lado he levantado la mano."),
   O("Apuntar la matrícula", ["bandera:apunto_matricula"], "LE-7213-M. La apunto en la palma de la mano con el bolígrafo. El que saludó deja de masticar."),
   O("Mirar a otro lado", [], "Miro a otro lado. Me fastidia haberlo hecho.")],
  peso=2, sonido="Una radio de furgoneta con fútbol.", ambiente="Cuatro hombres normales comiendo; los trajes blancos colgando del respaldo.",
  nota="Los de los monos no hablan (canon): este solo saluda. apunto_matricula es la misma bandera de valdara_trajes")

C("dia_fuente", "exterior", "La fuente", "recursos", ["dia"], D3,
  "El caño de la fuente de la plaza corre más fuerte que nunca. El agua sale turbia, con un brillo de aceite.",
  [O("Llenar la cantimplora", ["recurso:comida+1", "medida:exposicion+1"], "La lleno. En casa la hiervo dos veces. Sabe a lápiz."),
   O("Beber un trago", ["medida:exposicion+1", "bandera:bebio_fuente"], "Fría hasta doler. Sabe a hierro y a algo dulce, como el aire de un sótano."),
   O("No tocarla", [], "Sigo. Una paloma bebe en el pilón y no se va volando cuando paso.")],
  condiciones=["dia>=2"], peso=2, sonido="El caño, fuerte, regular.", ambiente="La fuente de cuatro caños; el agua con reflejos de colores.",
  nota="El agua viene de la sierra: pista de p_niebla sin cobrarla")

C("dia_pan", "exterior", "La cola del pan", "confianza", ["dia"], [2],
  "Seis mujeres esperan en la puerta de la panadería con la bolsa de tela en la mano. La furgoneta del pan de La Robla no ha venido.\n\nHablan bajo. Cuando llego, se callan.",
  [O("Ponerme a la cola", ["medida:pueblo+1", "bandera:cola_pan"], "Espero con ellas veinte minutos. Vuelven a hablar. De la niebla no. De un tal Anselmo, que ya en el 79 decía cosas."),
   O("Seguir", [], "Sigo. Detrás de mí, vuelven a hablar.")],
  peso=2,
  matices=[M(["rasgo:caso_tele==ganado"], "Una dice que en Las Peñas los animales no se murieron: se fueron al monte, todos juntos, como en procesión.")],
  sonido="Murmullo que se corta.", ambiente="Una panadería cerrada, seis bolsas de tela.",
  nota="Nombra a Anselmo sin dar p_grisu (la pieza la dan Remedios, Fred, el expediente y Elena)")

C("dia_cabina", "exterior", "La cabina", "silenciosa", ["dia"], D3,
  "Cuando paso al lado, suena el teléfono de la cabina de la plaza.\n\nSuena cinco veces. Seis.",
  [O("Cogerlo", ["bandera:cogio_cabina"], "Un hombre pregunta por el cuartel de la Guardia Civil de Boñar. Le digo que esto es Valdara.\n—¿Valdara? —dice—. ¿Todavía contesta alguien en Valdara?\nCuelga."),
   O("Dejarlo sonar", [], "A la duodécima, para. El silencio de después lo oye toda la plaza.")],
  peso=1.5, sonido="Timbre de cabina de Telefónica, muy fuerte en la plaza vacía.", ambiente="Cabina con el cristal rajado, el auricular colgando de su cordón.")

C("dia_perro_atado", "exterior", "Un perro atado", "dilema", ["dia"], D23,
  "Atado a la reja de una ventana, un perro de caza tiembla sin ladrar. El cuenco está vacío y volcado. La casa, cerrada.",
  [O("Darle agua", ["bandera:agua_perro_ajeno", "medida:animo+1"], "Le lleno el cuenco en la fuente. Bebe hasta toser. Me lame la mano."),
   O("Soltarlo", ["bandera:solto_perro_ajeno"], "Le quito el nudo. Se va corriendo calle abajo, hacia el monte, sin mirar atrás."),
   O("Seguir", ["medida:animo-1"], "Sigo. El perro me mira irme sin ladrar.")],
  peso=1.5, sonido="La cadena contra la reja.", ambiente="Un perro blanco y canela, la reja verde, el cuenco del revés.")

C("dia_tejado", "exterior", "El del tejado", "cotidiana", ["dia"], [1, 2],
  "Un hombre arregla tejas subido a un tejado, en mitad de la niebla, con una escalera de madera apoyada en la fachada. Canta una jota, bajito.\n\n—¡Que no se le caiga, que esto sube rápido! —me grita, riéndose.",
  [O("Sujetarle la escalera", ["medida:pueblo+1", "bandera:sujeto_escalera"], "Le sujeto la escalera diez minutos. Baja, me da las gracias y una teja rota «de recuerdo».", abre="dia_escalera", retraso=1),
   O("Saludar y seguir", [], "Le saludo. Sigue cantando hasta que dejo de oírle.", abre="dia_escalera", retraso=1)],
  peso=1.5, sonido="La jota, desafinada; tejas.", ambiente="Un hombre en el tejado, medio borrado por la niebla.")

C("dia_escalera", "exterior", "La escalera", "silenciosa", ["dia"], D23,
  "La misma casa. La escalera sigue apoyada en la fachada. Arriba no hay nadie.\n\nEn el tejado, las tejas nuevas, bien puestas. Y una gorra.",
  [O("Subir a mirar", ["medida:exposicion+1"], "Desde arriba se ve el monte por encima de la niebla. Huele a la boca de una cueva. La gorra está mojada por dentro."),
   O("Llamar a la puerta", ["bandera:llamo_casa_tejado"], "Nadie. En la mirilla, un ojo. Luego, el ojo ya no está.")],
  encadenada=True, sonido="Nada. Ni la jota.", ambiente="La escalera, la gorra, la niebla más alta que ayer.",
  nota="Encadenada desde dia_tejado")

C("dia_guardia", "exterior", "El Land Rover", "identidad", ["dia"], D3,
  "Un Land Rover de la Guardia Civil cruza la plaza al paso. El guardia del volante me mira. Luego mira mi furgoneta. Luego otra vez a mí.",
  [O("Saludar", ["bandera:saludo_guardia"], "Se lleva dos dedos al tricornio. No para."),
   O("Mirar al suelo", ["bandera:miro_suelo_guardia", "medida:animo-1"], "Miro al suelo como si hubiera hecho algo. Igual lo he hecho.")],
  peso=1.5, sonido="Motor de Land Rover en segunda.", ambiente="Verde oscuro y blanco en la niebla.",
  matices=[M(["dia>=3"], "Detrás, en la caja, van dos soldados de reemplazo con mascarilla. Uno no tendrá ni veinte años.")])

C("dia_ropa", "exterior", "La ropa tendida", "silenciosa", ["dia"], [3],
  "En el balcón de la casa de la esquina, la misma ropa tendida desde el jueves. Camisas, una sábana, un pantalón de niño.\n\nSe ha helado. Está tiesa, en la postura de quien la llevaba puesta.",
  [O("Seguir", [], "Sigo. La sábana cruje con el viento como una vela.")],
  peso=1.5, sonido="Tela helada que cruje.", ambiente="Un balcón, ropa blanca rígida.")

C("dia_luz_pregunta", "exterior", "La luz de la pista", "confianza", ["dia"], D23,
  "Un hombre del pueblo carga leña en la puerta del bar. Le pregunto por la luz que vi anoche en la pista de la mina.\n\nDeja de cargar.",
  [O("Insistir", ["medida:pueblo-1", "bandera:pregunto_luz"], "—Esa pista está cerrada desde el 79 —dice—. Por ahí no sube nadie con luz.\nEntra en el bar. Cierra la puerta con el pie."),
   O("Dejarlo estar", [], "—Será un coche —digo yo. Él no dice nada.")],
  encadenada=True, sonido="Leña que cae al suelo.", ambiente="La puerta del bar, un montón de leña.",
  nota="Encadenada desde madr_luz_monte")

# ===================================================================================================== D. TARDE (cabaña)
C("tar_brisca", "personaje", "Una partida", "cotidiana", ["tarde"], D23,
  "Fred saca una baraja española grasienta del bolsillo de la cazadora.\n\n—¿Sabe jugar a la brisca, vigilante?",
  [O("Jugar", ["medida:fred+1", "medida:animo+1", "bandera:brisca_fred"], "Me gana tres veces. A la cuarta creo que se deja ganar, y no se lo digo."),
   O("Decirle que estoy cansado", [], "Guarda la baraja. Hace un solitario en la mesa, despacio, hasta que oscurece.")],
  condiciones=["vecino:fred:dentro"], peso=2, sonido="Naipes contra la mesa de madera.", ambiente="El cuartel con la última luz, la baraja, las manos grandes de Fred.")

C("tar_hacha", "casa", "El hacha", "identidad", ["tarde"], D3,
  "Afilo el hacha en el porche con la piedra del abuelo. Nadie me ha dicho que lo haga.\n\nCuando acabo, corta el aire.",
  [O("Guardarla en la leñera", [], "La clavo en el tocón, donde siempre."),
   O("Meterla debajo del catre", ["bandera:hacha_catre"], "La meto debajo del catre, con el mango hacia la mano. No pienso en por qué.")],
  peso=2, sonido="Piedra contra acero, rítmico.", ambiente="Atardecer, el porche, chispas pequeñas.")

C("tar_cb", "radio", "Alguien en la banda ciudadana", "confianza", ["tarde"], D23,
  "En la emisora pequeña, la de la banda ciudadana, una voz de hombre joven: «¿Alguien me copia? ¿Alguien en Valdara me copia? Cambio.»\n\nNo es Salcedo. No es la voz de la empresa.",
  [O("Contestar", ["bandera:cb_contesto"], "Le digo que soy el de la torre. Se ríe de alivio. Dice que está en un coche, sin gasolina, en la carretera vieja. Que mañana intentará llegar. Cambio.", abre="noc_cb", retraso=0),
   O("Escuchar sin contestar", ["bandera:cb_escucho"], "Repite la pregunta diez veces. A la undécima ya no dice «cambio».")],
  condiciones=["!bandera:torre_sin_corriente"], peso=2, sonido="Estática de CB; una voz joven, nerviosa.", ambiente="La emisora con su luz roja.",
  nota="Abre noc_cb esa misma noche si se contesta")

C("tar_camiones", "exterior", "Los camiones", "silenciosa", ["tarde"], D3,
  "Con la última luz, por la carretera de la mina, sube una fila de camiones con los faros apagados. Los cuento por el ruido.",
  [O("Contarlos", ["bandera:conto_camiones"], "Siete. Ocho con el que va el último, más pesado, que hace temblar los cristales del cuartel."),
   O("No mirar", [], "Pongo la radio para no oírlos. Igual los oigo.")],
  peso=2, sonido="Motores diésel en fila, sin faros, marchas cortas.", ambiente="Crepúsculo; el valle lleno de niebla; ruido sin luz.",
  nota="Pista de p_voladura (están enterrando pruebas); no la cobra")

C("tar_cubo", "casa", "El cubo", "recursos", ["tarde"], D3,
  "El agua del cubo de la puerta se ha helado entera. Dentro se ha quedado atrapada una hoja.",
  [O("Romper el hielo con el hacha", [], "Tres golpes. El hielo salta en trozos que parecen cristal de botella."),
   O("Calentar agua en la estufa", ["recurso:lena-1", "medida:animo+1"], "Me lavo la cara con agua caliente. Por primera vez hoy me noto la cara.",
     condiciones=["recurso:lena>=1"])],
  condiciones=["rasgo:tiempo==escarcha|rasgo:tiempo==viento"], peso=1.5, sonido="Hielo que se parte.", ambiente="Un cubo de zinc en el porche.")

C("tar_comida", "casa", "Lo que queda", "recursos", ["tarde"], D23,
  "Cuento lo que queda en la alacena: latas, un trozo de tocino, pan duro. Para cuántos días depende de para cuántas bocas.",
  [O("Racionar desde hoy", ["medida:animo-1", "bandera:raciona"], "Media lata cada uno. Nadie dice nada. Yo tampoco."),
   O("Cenar como siempre", ["recurso:comida-1", "medida:animo+1"], "Cenamos como si fuéramos a seguir cenando. Mañana se verá.")],
  condiciones=["recurso:comida<=5"], peso=2,
  matices=[M(["ocupantes>=2"], "Desde la mesa, los que duermen aquí me miran contar.")],
  sonido="Latas que se tocan.", ambiente="La alacena abierta, las baldas medio vacías.")

C("tar_lista", "casa", "Los nombres", "identidad", ["tarde"], D23,
  "Escribo en la última hoja del diario los nombres de toda la gente que he visto desde el miércoles. Con la fecha y la hora.\n\nMe salen más de los que creía.",
  [O("Subrayar los que siguen bien", ["bandera:lista_nombres"], "Subrayo. Me quedo con el bolígrafo encima de algunos, sin decidirme."),
   O("Tachar los que no he vuelto a ver", ["bandera:lista_nombres", "medida:animo-1"], "Tacho. Las rayas me salen rectas, como de contable.")],
  peso=2,
  matices=[M(["bandera:dejo_fuera_alguien"], "Hay uno que escribo y borro dos veces. Le dejé fuera.")],
  sonido="Bolígrafo.", ambiente="El diario, la lámpara, una lista que se alarga.")

C("tar_pierna", "casa", "La venda", "identidad", ["tarde"], D23,
  "Me quito el pantalón para mirarme la pierna con luz. Desde la rodilla hacia abajo, la piel está gris, como la de un pescado al día siguiente.",
  [O("Vendarla fuerte", ["bandera:pierna_vendada"], "La vendo como me enseñaron en la mili. Apretada. No la veo, que es lo que quería."),
   O("Calentarla con agua", ["recurso:lena-1", "medida:exposicion-1"], "Media hora con la pierna en un barreño de agua caliente. Vuelve el rosa, a trozos.",
     condiciones=["recurso:lena>=1"]),
   O("Pincharla con una aguja", ["bandera:pincho_pierna"], "Clavo la aguja de coser un centímetro. Nada. A dos centímetros, algo. Lejos, como si fuera de otro.")],
  condiciones=["bandera:daniel_pierna"], peso=2.5, sonido="La estufa; un barreño.", ambiente="Luz de lámpara sobre una pierna desnuda.",
  nota="El calor frena (canon)")

C("tar_cojera_fred", "personaje", "La cojera de Fred", "confianza", ["tarde"], D23,
  "Fred cojea más que esta mañana. O yo lo miro más. Se sienta y se frota la rodilla derecha despacio.",
  [O("Preguntarle", ["bandera:pregunto_cojera_fred", "si(medida:fred>=6):medida:fred+1", "si(medida:fred<=4):medida:fred-1"],
     "—Del 79 —dice—. Una vagoneta. Si me quiere mirar la pierna, mírela. No tengo nada de lo que tienen esos."),
   O("Callar", [], "No digo nada. Él sabe que lo he mirado.")],
  condiciones=["vecino:fred:dentro"], peso=2,
  sonido="La silla al sentarse.", ambiente="Fred con la pernera subida, la rodilla vieja, cicatrices de hace años.",
  nota="La cojera de Fred es señal falsa (canon, vecinos/fred.json)")

C("tar_vaho", "casa", "El vaho", "silenciosa", ["tarde"], D23,
  "Al encender la estufa, los cristales se empañan. En el del cuarto, en el vaho, se marcan rayas finas. Dedos.\n\nAlguien escribió en este cristal hace mucho, y el vaho lo saca.",
  [O("Leerlo", ["bandera:leyo_vaho"], "Una D. torcida y un número: 72. En el 72 yo tenía nueve años. No recuerdo haber subido nunca a la torre."),
   O("Pasar la mano", [], "Paso la mano. El cristal queda limpio, y frío.")],
  condiciones=["bandera:entro_casa_abuelo|bandera:cuaderno_daniel|dia>=3"], peso=1.5,
  sonido="La estufa al prender.", ambiente="Cristal empañado, letras infantiles.",
  nota="PROPUESTA (PASADO_DANIEL es propuesta): sugiere que el abuelo subió a Daniel a la torre de niño, antes de 1973, y él no lo recuerda. Si no se aprueba, quitar la variante del 72")

# ===================================================================================================== E. NOCHE
C("noc_bombilla", "casa", "La bombilla", "silenciosa", ["noche"], D3,
  "La bombilla del cuartel parpadea. Se queda a media luz un segundo, como si alguien hubiera abierto la puerta de un frigorífico enorme en otra parte, y vuelve.",
  [O("Apretarla", ["bandera:apreto_bombilla"], "Quema. La aprieto con el trapo. Deja de parpadear. Durante un rato."),
   O("Dejarla", [], "La dejo. Me acostumbro al parpadeo como uno se acostumbra a todo.")],
  condiciones=["!bandera:torre_sin_corriente"], peso=1.5, sonido="El zumbido de la bombilla cambia de tono.", ambiente="Luz amarilla que respira.",
  nota="La luz cálida es refugio (canon): cuando parpadea, el cuarto se queda sin defensa medio segundo")

C("noc_gato", "exterior", "El gato", "confianza", ["noche"], D3,
  "Algo araña la ventana. Es el gato pardo del pueblo. Ha subido hasta aquí, seis kilómetros, detrás de la furgoneta.\n\nMaúlla sin voz.",
  [O("Abrirle", ["medida:animo+1", "bandera:gato_dentro", "si(dentro:infectado>=1):bandera:gato_bufa"], "Entra, se sacude la niebla y se mete debajo de la estufa."),
   O("No abrir", ["medida:animo-1"], "Araña un rato más. Luego se sienta en el alféizar, de espaldas, mirando el monte.")],
  encadenada=True,
  variantes=[V(["dentro:infectado>=1"], "Algo araña la ventana. Es el gato pardo del pueblo. Ha subido hasta aquí detrás de la furgoneta.\n\nCuando le abro, entra, da dos pasos y se queda tieso, con el lomo erizado, mirando a uno de los que duermen aquí.",
               opciones=[O("Mirar a quién mira", ["bandera:gato_bufa", "bandera:gato_dentro"], "Bufa. A uno solo. Luego se mete debajo de la estufa y no sale en toda la noche."),
                         O("Echarlo otra vez", ["bandera:echo_gato"], "Lo saco por la ventana. Se va sin protestar. Él sabe algo que yo prefiero no saber.")])],
  sonido="Uñas en el cristal; un maullido sin voz.", ambiente="Unos ojos verdes en la ventana negra.",
  nota="Encadenada desde dia_gato. El gato, como el perro de Tomás, nota al infectado")

C("noc_cb", "radio", "La voz de la carretera vieja", "dilema", ["noche"], D3,
  "La banda ciudadana otra vez. La voz joven de esta tarde, más bajito: «Torre, ¿me copia? Me he bajado del coche. Hay alguien en la carretera. No se mueve. Cambio.»",
  [O("Decirle que vuelva al coche y cierre", ["bandera:cb_coche"], "«Vuelve al coche, echa el seguro, no abras a nadie hasta que sea de día.» Silencio. Luego: «Vale.» Luego, nada."),
   O("Decirle que suba hacia la torre", ["bandera:cb_sube", "medida:exposicion+1"], "«Sube por la pista, sigue la luz de la torre.» «Ya la veo», dice. No vuelve a hablar. Por la mañana, en el camino, no hay nadie."),
   O("Apagar", ["medida:animo-1", "bandera:cb_apago"], "Apago. Me quedo con la mano en el mando un buen rato.")],
  encadenada=True, sonido="CB con estática; una respiración entre frases.", ambiente="La luz roja de la emisora; la ventana negra.",
  nota="Encadenada desde tar_cb. Quien hay en la carretera no se dice nunca")

C("noc_tarareo", "exterior", "Alguien tararea", "silenciosa", ["noche"], D3,
  "Fuera, en la niebla, alguien tararea. Una canción de cuna, siempre los mismos cuatro compases. No se acerca ni se aleja.",
  [O("Abrir un poco la ventana para oír mejor", ["medida:exposicion+1", "bandera:oyo_tarareo"], "Es una nana que me cantaba mi madre. La misma. Exacta. Cierro."),
   O("Subir la radio", [], "Pongo la radio de pilas fuerte. Debajo de la música sigue habiendo cuatro compases.")],
  condiciones=["dia>=2"], peso=1.5, sonido="Una voz sin edad tarareando muy lejos.", ambiente="Ventana negra; la niebla pegada al cristal.",
  nota="Etapa 3 de los infectados: tararean (CALIDAD §3). No hay susto: no aparece nadie")

C("noc_cuento", "casa", "Para dormir", "confianza", ["noche"], D3,
  "Ya a oscuras, alguien en los catres dice:\n\n—Vigilante, ¿por qué no cuenta algo? Para dormir.",
  [O("Contar lo de la mili", ["medida:animo+1", "bandera:conto_mili"], "Cuento lo del sargento y la cabra en el cuartel de transmisiones. Se ríen bajito. Al final solo me río yo."),
   O("Contar un cuento de mi madre", ["medida:animo+1", "bandera:conto_cuento_madre"], "El de la niña que guardaba el fuego. A la mitad ya duermen. Lo acabo igual, para mí."),
   O("Decir que se duerman", [], "—A dormir. —Nadie protesta.")],
  condiciones=["ocupantes>=2"], peso=2, sonido="La estufa; voces bajas.", ambiente="Oscuridad, bultos en los catres, el reflejo de las brasas.")

C("noc_tranca", "casa", "La tranca", "identidad", ["noche"], D3,
  "Ya en el catre, me levanto a comprobar la tranca de la puerta. Está echada.\n\nVuelvo al catre. Me vuelvo a levantar.",
  [O("Una vez más", ["medida:animo-1", "bandera:comprueba_tranca"], "Siete veces. La séptima me quedo de pie junto a la puerta hasta que me duelen los pies."),
   O("Dejarlo", [], "Me obligo a quedarme en el catre. Cuento los nudos de la madera del techo.")],
  condiciones=["medida:animo<=4"], peso=2, sonido="La tranca de madera en sus abrazaderas.", ambiente="Puerta atrancada; mis pies descalzos en el suelo frío.")

C("noc_mantas", "casa", "Frío", "recursos", ["noche"], D3,
  "La temperatura cae de golpe a medianoche. El cristal cruje. En los catres alguien tirita tan fuerte que oigo los dientes.",
  [O("Darle mi manta", ["recurso:mantas-1", "medida:animo+1", "medida:exposicion+1"], "Se la echo encima sin decir nada. Tiembla menos. Yo, más.",
     condiciones=["recurso:mantas>=1"]),
   O("Echar otro leño", ["recurso:lena-1"], "La estufa ruge. El cuartel deja de crujir.", condiciones=["recurso:lena>=1"]),
   O("Aguantar", [], "Tirita hasta las tres. Luego deja de tiritar. No sé si eso es bueno.")],
  condiciones=["ocupantes>=1", "rasgo:tiempo==escarcha|rasgo:tiempo==viento|niebla>=2"], peso=2, sonido="Dientes que castañetean; el cristal.", ambiente="Vaho de las bocas a la luz de la estufa.")

C("noc_hacha", "casa", "Debajo del catre", "identidad", ["noche"], D3,
  "Con la mano colgando del catre toco el mango del hacha. Está ahí.\n\nNo sé si me tranquiliza.",
  [O("Dejar la mano en el mango", ["bandera:duerme_con_hacha"], "Me duermo así. Sueño con la galería siete, que no he visto nunca."),
   O("Sacarla a la leñera", ["bandera:!hacha_catre"], "La saco a la leñera en camiseta, a la una de la mañana. Al volver, el catre está frío.")],
  condiciones=["bandera:hacha_catre"], peso=2, sonido="Nada.", ambiente="Oscuridad; el filo, un hilo de luz.")

C("noc_tos", "casa", "Toda la noche", "confianza", ["noche"], D3,
  "Alguien tose en el cuartel. Una tos seca, pequeña, constante, como un reloj.",
  [O("Darle agua caliente", ["recurso:lena-1", "medida:pueblo+1"], "Le pongo el vaso en las manos. Las tiene heladas. Bebe y se queda dormido sentado.",
     condiciones=["recurso:lena>=1"]),
   O("Pedirle que tosa más bajo", ["medida:pueblo-1"], "Lo intenta. Tose en la manga. Sigue sonando como un reloj."),
   O("Contar las toses", ["bandera:conto_toses"], "Doscientas cuarenta. Luego me duermo, o se duerme.")],
  condiciones=["dentro:expuesto>=1|dentro:infectado>=1"], peso=2, sonido="Una tos seca, regular.", ambiente="La estufa; un bulto que se mueve un poco con cada tos.")

C("noc_bosque_calla", "exterior", "El bosque se calla", "silenciosa", ["noche"], D3,
  "De repente, el bosque se calla. El búho, las ramas, el agua del canalón. Todo a la vez.\n\nComo cuando se va la luz y se oye que no hay nevera.",
  [O("Escuchar", ["bandera:escucho_silencio"], "Un minuto entero. Luego el búho, otra vez, más lejos. Como si se hubiera apartado para dejar pasar a alguien."),
   O("Hablar en voz alta", ["medida:animo+1"], "Digo «bueno» en voz alta. Suena ridículo y me sienta bien.")],
  peso=1.5, sonido="Todo el ambiente se corta a la vez (director de silencio).", ambiente="Nada cambia en la imagen. Solo el sonido.",
  nota="Silencio como evento (SONIDO_Y_SILENCIO.md)")

# ===================================================================================================== F. VIAJE (furgoneta, en el negro)
C("furgo_faros", "exterior", "Unos faros", "silenciosa", ["dia", "tarde"], D3,
  "En una curva, unos faros de frente, muy despacio. Me echo a la cuneta para dejarles sitio.\n\nNo llegan nunca. Siguen ahí, a la misma distancia, hasta que la carretera gira y desaparecen.",
  [O("[Seguir]", ["bandera:faros_curva"], "")],
  encadenada=True, sonido="Mi motor. Ningún otro.", ambiente="Pantalla en negro; solo el texto.",
  nota="Familia nueva del viaje (cabana.json). Sin opción real: es una imagen")

C("furgo_cancion", "radio", "Una canción", "silenciosa", ["dia", "tarde"], D3,
  "La radio de la furgoneta, que no coge nada en el valle, coge una canción. Una de cuando yo era niño, de las que ponían en las fiestas.\n\nSe corta a la mitad del estribillo, siempre en el mismo sitio, y vuelve a empezar.",
  [O("Apagarla", [], "La apago. La sigo oyendo en la cabeza hasta Valdara."),
   O("Dejarla", ["bandera:dejo_cancion"], "La dejo. Once veces. Me sé el trozo de memoria y no me acuerdo del resto.")],
  encadenada=True,
  variantes=[V(["rasgo:radio_noche==rosario"], "La radio de la furgoneta coge una misa. Un cura joven, con mucho eco, pide por los mineros. Dice nombres. Los dice despacio.\n\nEl último es el de mi abuelo.",
               opciones=[O("Apagarla", ["bandera:oyo_misa_abuelo"], "La apago. Aparco en el arcén y espero a que me dejen de temblar las manos.")])],
  sonido="Radio de coche con interferencias.", ambiente="Pantalla en negro.",
  nota="Familia nueva del viaje; cambia con el rasgo radio_noche")

C("furgo_soldado", "personaje", "Un soldado", "confianza", ["dia", "tarde"], D23,
  "En el cruce de la carretera vieja, un soldado de reemplazo hace autostop. Mascarilla bajada, el fusil al hombro, un macuto.\n\nNo será mayor que mi primo.",
  [O("Pararle", ["bandera:subio_soldado", "medida:lealtad_gobierno+1"], "Sube. Dice que se ha perdido del camión. Que van a cerrar la carretera del todo el domingo. Que no se lo diga a nadie. Le dejo en la plaza."),
   O("Pasar de largo", [], "Por el retrovisor le veo bajar el brazo despacio.")],
  encadenada=True, sonido="Motor que frena; una puerta.", ambiente="Pantalla en negro.",
  nota="Familia nueva del viaje. Siembra lo del cierre del domingo (fuera de la demo)")

C("furgo_polilla", "exterior", "El parabrisas", "silenciosa", ["dia", "tarde"], D3,
  "Algo golpea el parabrisas. Blando. Una polilla grande, gris, aplastada contra el cristal a la altura de mis ojos.\n\nEn noviembre no hay polillas.",
  [O("Poner el limpiaparabrisas", [], "El limpia la arrastra y deja una raya de polvo plateado de lado a lado."),
   O("Dejarla", ["bandera:dejo_polilla"], "La dejo. Me mira con los dibujos de las alas hasta Valdara.")],
  encadenada=True, sonido="Un golpe blando en el cristal.", ambiente="Pantalla en negro.",
  nota="Familia nueva del viaje")

# Familias del viaje para cabana.json (el hilo cabaña las reparte en el negro de la furgoneta).
FAMILIAS = [
    {"id": "furgo_faros", "variantes": ["furgo_faros"], "momentos": ["ida", "vuelta"], "condiciones": ["niebla>=2"], "probabilidad": 0.12,
     "porNiebla": 0.05, "unaVezPartida": True, "sonido": "bulto"},
    {"id": "furgo_cancion", "variantes": ["furgo_cancion"], "momentos": ["vuelta"], "probabilidad": 0.15, "unaVezPartida": True, "sonido": "radio"},
    {"id": "furgo_soldado", "variantes": ["furgo_soldado"], "momentos": ["ida"], "dias": [2, 3], "probabilidad": 0.18, "unaVezPartida": True, "sonido": "voz"},
    {"id": "furgo_polilla", "variantes": ["furgo_polilla"], "momentos": ["ida", "vuelta"], "probabilidad": 0.12, "unaVezPartida": True, "sonido": "bulto"},
]

RASGOS = [
    {"id": "vela", "activo": True, "nota": "Hilo eventos (EVENTOS_2.md): qué noches de la demo pasa Daniel en vela (d1 = jueves…). Solo esas madrugadas traen algo (madr_*), salvo motivo fuerte.",
     "valores": [{"valor": v, "peso": 1, "condiciones": [], "efectos": [], "nota": n} for v, n in
                 (("d1", "La primera noche."), ("d2", "La del viernes."), ("d3", "La del sábado."), ("d12", "Jueves y viernes."),
                  ("d23", "Viernes y sábado."), ("d13", "Jueves y sábado."), ("nunca", "Duerme como un tronco, las tres."))]},
    {"id": "tiempo", "activo": True, "nota": "Hilo eventos (EVENTOS_2.md): qué tiempo hace en esta partida. Lo leen man_parabrisas, madr_escarcha, man_foto, tar_cubo y noc_mantas.",
     "valores": [{"valor": v, "peso": 1, "condiciones": [], "efectos": [], "nota": n} for v, n in
                 (("escarcha", "Heladas cada noche."), ("llovizna", "Llovizna fina que se hiela al amanecer."), ("viento", "Viento del norte a rachas."), ("calma", "Ni una hoja se mueve."))]},
    {"id": "radio_noche", "activo": True, "nota": "Hilo eventos (EVENTOS_2.md): lo que coge la radio cuando se enciende sola (madr_radio, furgo_cancion).",
     "valores": [{"valor": v, "peso": 1, "condiciones": [], "efectos": [], "nota": n} for v, n in
                 (("rosario", "Una mujer reza el rosario."), ("pitidos", "Pitidos que no son morse."), ("verbena", "Un pasodoble en un pabellón vacío."))]},
]


def main():
    hechas = []
    for c in BARAJA:
        ruta = os.path.join(CARTAS, c["id"] + ".json")
        with open(ruta, "w", encoding="utf-8") as f:
            json.dump(c, f, ensure_ascii=False, indent=2)
            f.write("\n")
        hechas.append(c["id"])
    cab = os.path.join(RAIZ, "Assets", "Resources", "Cabana", "cabana.json")
    d = json.load(open(cab, encoding="utf-8"))
    ids = {f["id"] for f in FAMILIAS}
    d["familias"] = [f for f in d["familias"] if f["id"] not in ids] + FAMILIAS
    with open(cab, "w", encoding="utf-8") as f:
        json.dump(d, f, ensure_ascii=False, indent=1)
        f.write("\n")
    mem = os.path.join(CARTAS, "_memoria.json")
    t = open(mem, encoding="utf-8").read()
    for r in RASGOS:
        if '"id": "%s"' % r["id"] in t:
            continue
        vals = ",\n".join("        " + json.dumps(v, ensure_ascii=False).replace('{"', '{ "').replace('"}', '" }').replace('": ', '": ').replace(', "', ', "') for v in r["valores"])
        bloque = ('    {\n      "id": "%s",\n      "activo": true,\n      "nota": %s,\n      "valores": [\n%s\n      ]\n    }'
                  % (r["id"], json.dumps(r["nota"], ensure_ascii=False), vals))
        i = t.index('\n  ],\n  "piezas"')
        t = t[:i] + ",\n" + bloque + t[i:]
    json.loads(t)
    with open(mem, "w", encoding="utf-8") as f:
        f.write(t)
    print(len(hechas), "cartas;", len(FAMILIAS), "familias del viaje;", len(RASGOS), "rasgos")


if __name__ == "__main__":
    main()


# ----------------------------------------------------------------------------------------------- el guion en Markdown
CABECERA = """# THE FOG — Guion maestro · Eventos 2 (la baraja grande)

Parte de `docs/coordinacion/GUION_MAESTRO.md`, al lado de `EVENTOS.md`. Diseño del coordinador (hilo eventos,
2/12/2026), por encargo de Josemi: **«millones de posibilidades, no hay dos partidas iguales»**.

**Fuente única:** este documento lo escribe `tools/eventos/eventos2.py` a partir de los mismos datos que generan las
cartas (`Assets/Resources/Cartas/<id>.json`). Para cambiar un evento se cambia el script y se vuelve a ejecutar.

## 1. Estrategia

1. **Rellenar los ratos que siempre eran iguales.** La medida de variedad (informe `docs/hilos/eventos.md`) enseñaba
   que la madrugada no traía nunca nada (98 % de las veces) y que la mañana y la tarde de la cabaña eran casi siempre
   las mismas. Ahí va la mayoría de los eventos nuevos.
2. **Pequeños, raros y con motivo.** Casi todos son cotidianos o silenciosos: un vaso de agua, un pájaro muerto en el
   porche, una partida de brisca. Cada uno pide algo concreto para salir (quién duerme dentro, la pierna, el rasgo de
   la partida, lo que se vio ayer), así que dos partidas no los juntan igual. Todos salen **una sola vez** por partida.
3. **Se encadenan.** Un evento abre otro días después (`abre`/`retraso`): el pájaro que se tira al monte vuelve; la
   luz de la mina se pregunta en el bar; el gato del pueblo sube a la cabaña; la voz de la banda ciudadana vuelve de
   noche; la escalera del tejado se queda sin nadie. Y siembran banderas que leen otros (el reloj parado, la hoja del
   diario, el hacha debajo del catre).
4. **La semilla pone el tiempo, la radio y el sueño.** Tres rasgos nuevos en `_memoria.json`: `tiempo` (escarcha,
   llovizna, viento, calma), `radio_noche` (rosario, pitidos, verbena) y `vela` (qué noches de la demo pasa Daniel en
   vela; solo esas madrugadas traen algo, salvo un motivo fuerte). Con los rasgos que ya había, el punto de partida
   pasa de unas 2.000 combinaciones a más de 9.600 distintas en 10.000 semillas.
5. **Terror por estética, nunca susto barato.** Nadie salta. La niebla entra por debajo de la puerta; una nana que
   cantaba su madre; un viejo que mira a la mina; la escarcha con el hueco de una mano. Ningún evento da piezas de la
   verdad (apartado 3 del guion maestro): solo pistas que empujan hacia los caminos que ya existen.
6. **Ritmo.** Para que lo nuevo no quite sitio a la historia (la llave del abuelo, Elena, la gasolinera…), el motor
   saca ahora **dos cartas por la mañana, dos en Valdara y dos por la tarde** (antes una) y **una en la madrugada**
   (antes ninguna). Pendiente de aprobar por Josemi: una partida de tres días pasa de unas 17 cartas a unas 29.

## 2. Los eventos
"""


def markdown():
    grupos = [("madr_", "A. Madrugada"), ("man_", "B. Mañana (cabaña)"), ("dia_", "C. Día (Valdara, entre parada y parada)"),
              ("tar_", "D. Tarde (cabaña)"), ("noc_", "E. Noche (después de la puerta)"), ("furgo_", "F. Viaje (la furgoneta, en el negro)")]
    out = [CABECERA]
    for pre, titulo in grupos:
        out.append("\n### " + titulo + "\n")
        for c in [c for c in BARAJA if c["id"].startswith(pre)]:
            cuando = "encadenada (sale solo si la abre otra)" if c["soloEncadenada"] else ("días " + ", ".join(map(str, c["dias"])) + " · peso " + ("%g" % c["peso"]))
            conds = " · ".join("`" + x.replace(VELA, "noche en vela (rasgo vela)") + "`" for x in c["condiciones"]) or "ninguna"
            out.append("#### `%s` — %s (%s)\n" % (c["id"], c["titulo"], c["tipoDecision"]))
            out.append("Cuándo: %s. Condiciones: %s.\n" % (cuando, conds))
            out.append("> " + c["texto"].replace("\n\n", "\n>\n> ") + "\n")
            for m in c["matices"]:
                out.append("- Si `%s`: «%s»" % (" & ".join(m["condiciones"]), m["texto"]))
            for v in c["variantes"]:
                out.append("- Variante si `%s`: «%s»" % (" & ".join(v["condiciones"]), v["texto"].replace("\n\n", " ")))
            out.append("\n| Opción | Efectos | Lo que pasa |\n|---|---|---|")
            for o in c["opciones"]:
                ef = " · ".join("`" + e + "`" for e in o["efectos"]) or "—"
                if o["condiciones"]:
                    ef += " (pide " + ", ".join("`" + x + "`" for x in o["condiciones"]) + ")"
                if o["abre"]:
                    ef += " · abre `" + o["abre"] + "`" + (" al día siguiente" if o["retraso"] == 1 else "")
                out.append("| «%s» | %s | %s |" % (o["texto"], ef, (o["resultado"] or "").replace("\n", " ")))
            if c["nota"]:
                out.append("\n_Nota:_ " + c["nota"].replace("EVENTOS_2.md · " + c["id"], "").lstrip(". ") + "\n")
    out.append("\n## 3. Familias nuevas del viaje (`Cabana/cabana.json`)\n\n| Familia | Cuándo | Probabilidad | Señal de sonido |\n|---|---|---|---|")
    for f in FAMILIAS:
        out.append("| `%s` | %s%s | %s | %s |" % (f["id"], ", ".join(f["momentos"]), (" · días " + ", ".join(map(str, f["dias"]))) if f.get("dias") else "",
                                               ("%g" % f["probabilidad"]) + (" (+%g por niebla)" % f["porNiebla"] if f.get("porNiebla") else ""), f["sonido"]))
    out.append("\n## 4. Rasgos nuevos de semilla (`Cartas/_memoria.json`)\n")
    for r in RASGOS:
        out.append("- `%s`: %s — valores: %s." % (r["id"], r["nota"], ", ".join(v["valor"] for v in r["valores"])))
    return "\n".join(out) + "\n"


def escribir_guion():
    ruta = os.path.join(RAIZ, "docs", "coordinacion", "guion", "EVENTOS_2.md")
    with open(ruta, "w", encoding="utf-8") as f:
        f.write(markdown())
    return ruta


if __name__ == "__main__":
    print(escribir_guion())
