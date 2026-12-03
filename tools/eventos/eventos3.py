#!/usr/bin/env python3
"""
THE FOG — baraja de eventos 3: el arco en tres tramos (hilo eventos-2, coordinador, 2/12/2026).

Encargo de Josemi: «invéntate eventos para el early game, el mid game y el end game, muchísimos y de gran calidad».
Fuente única de los eventos de docs/coordinacion/guion/EVENTOS_3.md: escribe las cartas en
Assets/Resources/Cartas/<id>.json, añade las familias del viaje a Assets/Resources/Cabana/cabana.json y escribe el guion.

    python3 tools/eventos/eventos3.py

Prefijos: e_ (early: el jueves, después de la explosión, antes de que nada se tuerza), m_ (mid: viernes y sábado),
f_ (end: del sábado por la noche al lunes 16). El segundo trozo dice el momento: man, dia (Valdara), tar, noc, mad, via.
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


def C(id, tipo, titulo, decision, fases, dias, texto, opciones, condiciones=(), peso=4, matices=(), sonido="",
      ambiente="", nota="", encadenada=False, variantes=(), alucinacion=False, tramo=""):
    BARAJA.append({
        "id": id, "tipo": tipo, "titulo": titulo, "tipoDecision": decision, "fases": list(fases), "dias": list(dias),
        "condiciones": list(condiciones), "peso": 0 if encadenada else peso, "modificadores": [],
        "unaVez": True, "obligatoria": False, "soloEncadenada": encadenada, "texto": texto, "matices": list(matices),
        "opciones": opciones, "presionSegundos": 0, "opcionPorDefecto": 0, "sonido": sonido, "ambiente": ambiente,
        "alucinacion": alucinacion, "nota": "EVENTOS_3.md · " + tramo + " · " + id + (". " + nota if nota else ""),
        "variantes": list(variantes)})


# Madrugadas en vela (rasgo «vela» de EVENTOS_2): solo esas madrugadas traen algo en los días 1–3; del 4 en adelante,
# siempre puede.
VELA = ("rasgo:vela==d1&dia==1|rasgo:vela==d12&dia==1|rasgo:vela==d13&dia==1|rasgo:vela==d2&dia==2|rasgo:vela==d12&dia==2|"
        "rasgo:vela==d23&dia==2|rasgo:vela==d3&dia==3|rasgo:vela==d23&dia==3|rasgo:vela==d13&dia==3|dia>=4")
E = "early"
MI = "mid"
F = "end"

# ============================================================================================================ EARLY
# El jueves. La explosión fue ayer y todavía parece un accidente. Lo que se siente: rutina, naturaleza, polvo, frío,
# un pueblo que se lame las heridas como siempre. Pequeñas rarezas que no significan nada todavía. NI UN infectado,
# ni una pierna, ni una respiración que no casa. Lo raro es de la mina y del monte, no de las personas.

# ---------------------------------------------------------------------------------------------------- mañana (cabaña)
C("e_man_polvo", "casa", "Polvo gris", "silenciosa", ["manana"], [1],
  "En el alféizar, en el capó de la furgoneta, en la barandilla del porche: una capa de polvo gris, finísimo, como harina sucia.\n\nAyer no estaba. Viene de la mina.",
  [O("Limpiarlo con un trapo", ["bandera:limpio_polvo"], "El trapo queda negro. El polvo no huele a nada. Lo sacudo lejos del porche."),
   O("Escribir la fecha con el dedo", ["bandera:fecha_en_polvo"], "Escribo «12-XI» en el capó. Las letras se quedan muy limpias, como un sitio por donde no ha pasado el tiempo."),
   O("Dejarlo", [], "Que lo limpie la lluvia. No llueve.")],
  peso=6, sonido="Viento suave. Algún pájaro.", ambiente="Mañana blanca. Todo con una película gris.", tramo=E,
  matices=[M(["rasgo:tiempo==llovizna"], "La llovizna lo ha convertido en barro en las esquinas: regueros grises que bajan por el cristal como si el cristal llorase ceniza.")],
  nota="Siembra fecha_en_polvo (la lee f_man_fecha_polvo)")

C("e_man_grieta", "casa", "Una grieta en el cristal", "recursos", ["manana"], [1],
  "Con la luz de la mañana la veo: una grieta en el cristal de la ventana del cuartel, de la esquina hasta casi el centro. Fina como un pelo.\n\nAnoche no estaba. El estampido del miércoles llegó hasta aquí.",
  [O("Tapar la grieta con esparadrapo", ["bandera:grieta_tapada"], "Dos tiras de esparadrapo en cruz. Queda feo. Queda.",
     abre="m_man_grieta_crece", retraso=1),
   O("Dejarla", ["bandera:grieta_abierta"], "Paso el dedo por encima. No corta. Todavía.", abre="m_man_grieta_crece", retraso=1)],
  peso=6, sonido="El cristal hace un tic minúsculo cuando le da el sol.", ambiente="La ventana, la grieta brillando.", tramo=E,
  nota="Cadena del cristal: e_man_grieta → m_man_grieta_crece → m_noc_grieta_silba → f_mad_grieta")

C("e_man_estorninos", "exterior", "Estorninos", "silenciosa", ["manana"], [1, 2],
  "Pasa una bandada de estorninos tan grande que oscurece el porche. Van hacia el sur, todos a la vez, cambiando de forma como humo.\n\nNo hacen ruido. Una bandada así siempre hace ruido.",
  [O("Mirar hasta que se van", ["medida:animo+1"], "Tardan casi un minuto en pasar. Cuando se van, el cielo se queda más grande."),
   O("Apuntarlo en el parte", ["bandera:parte_estorninos"], "«09:15. Bandada de estorninos hacia el S. Numerosa. Sin incidencias.» Sin incidencias.")],
  peso=5, sonido="Un rumor de alas, muy bajo. Ni un chillido.", ambiente="Cielo lechoso; la nube negra de pájaros cambiando de forma.", tramo=E)

C("e_man_agua_te", "casa", "Agua color té", "recursos", ["manana"], [1, 2],
  "Abro el grifo y sale agua turbia, de color té. Dejo correr. Sigue saliendo así.\n\nEl depósito se llena del manantial de arriba. El manantial sale del monte.",
  [O("Hervirla antes de usarla", ["recurso:lena-1", "bandera:hierve_agua"], "La hiervo en la olla grande. Al enfriarse deja un poso gris en el fondo, como arena muy fina."),
   O("Usarla así", ["medida:exposicion+1", "bandera:bebio_agua_turbia"], "Sabe a hierro y a piedra mojada. Bebo medio vaso y tiro el resto."),
   O("Tirar de las botellas", ["recurso:comida-1"], "Abro una de las botellas de agua de la despensa. Las cuento: quedan menos de las que creía.")],
  peso=5, condiciones=["!bandera:bebio_fuente"], sonido="El grifo, que tose.", ambiente="La pila de piedra; el chorro marrón.", tramo=E)

C("e_man_hormigas", "casa", "Hormigas en noviembre", "silenciosa", ["manana"], [1],
  "Una fila de hormigas entra por la rendija del zócalo y cruza el suelo del cuartel en diagonal. En noviembre no hay hormigas.\n\nVan todas al mismo rincón: el que da al monte.",
  [O("Seguir la fila", ["bandera:siguio_hormigas"], "En el rincón no hay comida, ni agua, ni nada. Se amontonan contra la pared, quietas, como si escucharan."),
   O("Echar agua caliente", ["recurso:lena-1"], "Echo un cazo de agua hirviendo. La fila se deshace. Al rato, otra fila, por otro sitio, al mismo rincón."),
   O("Dejarlas", [], "Que vayan donde quieran. Yo también me iría.")],
  peso=3, sonido="Nada.", ambiente="Tablas del suelo; el hilo negro de las hormigas.", tramo=E)

C("e_man_carta_sofia", "casa", "El sobre de la mesa", "identidad", ["manana"], [1, 2],
  "El sobre para Sofía sigue de pie contra el flexo. Con el sello puesto. Sin echar.\n\nLo cojo. Pesa lo mismo que una hoja.",
  [O("Releer lo que puse", ["bandera:releyo_carta_daniel", "medida:animo-1"], "No la abro. No hace falta: me la sé. La vuelvo a dejar contra el flexo, un poco más torcida."),
   O("Meterla en el bolsillo de la chaqueta", ["bandera:carta_en_bolsillo"], "Si bajo al pueblo, igual alguien sabe cuándo abren el puente."),
   O("Dejarla donde está", [], "Ahí lleva dos semanas. Le queda bien.")],
  condiciones=["!bandera:carta_quemada"], peso=4, sonido="La estufa.", ambiente="El escritorio, el flexo, el sobre blanco.", tramo=E,
  matices=[M(["bandera:carta_sofia"], "Ahora lleva también la posdata. Por eso pesa un poco más.")])

C("e_man_desayuno", "casa", "Huevos", "cotidiana", ["manana"], [1, 2],
  "Quedan cuatro huevos en la despensa. Las yemas, al freírlos, salen muy pálidas, casi blancas.\n\nLas gallinas de abajo no comen bien desde hace días, me dijo alguien en el pueblo.",
  [O("Freírlos todos", ["recurso:comida-1", "medida:animo+1"], "Los mojo con pan duro. Por primera vez en días, como sentado."),
   O("Freír uno y guardar tres", [], "Uno. Con sal. Los otros tres, al fondo, como si fueran de otro.")],
  peso=4, sonido="El aceite en la sartén.", ambiente="La cocina; la sartén negra; la yema blanca.", tramo=E,
  matices=[M(["vecino:fred:dentro"], "Fred se come el suyo de pie, mirando la ventana. Dice que en el cuartel, de chaval, los huevos eran amarillos. Que los de aquí son de otra cosa.")])

C("e_man_campana_viento", "exterior", "Las campanillas del porche", "silenciosa", ["manana"], [1],
  "Las campanillas de latón del porche, las que dejó el vigilante de antes, se mueven solas. No hay viento.\n\nBueno: hay un poco. Sale de abajo, del suelo, tibio.",
  [O("Descolgarlas", ["bandera:quito_campanillas"], "Las guardo en un cajón, envueltas en un trapo para que no suenen. Suenan igual cuando cierro el cajón."),
   O("Ponerme donde sale el aire", ["bandera:noto_aire_tibio"], "Me agacho junto a la tabla suelta del porche. Sale aire templado, que huele a sótano. Huele a mina.")],
  peso=3, sonido="Tintineo suelto, sin ritmo.", ambiente="Porche, barandilla, tres tubos de latón.", tramo=E,
  nota="Pista de p_niebla sin dar la pieza")

# ---------------------------------------------------------------------------------------------------- viaje (familias)
C("e_via_vacas", "exterior", "Vacas en la carretera", "cotidiana", ["dia", "tarde"], [1, 2, 3],
  "En el negro, la furgoneta frena en seco. Un mugido, otro, cencerros. Vacas: un rebaño entero cruzando sin prisa.\n\nNadie las guía. Una se para delante del parachoques y me mira con los ojos muy abiertos.",
  [O("Tocar la bocina", [], "La bocina suena enorme en el valle. Se apartan despacio, como ofendidas."),
   O("Esperar a que pasen", ["medida:animo+1"], "Paso el tiempo contando cencerros. Diecinueve. Ni un pastor.")],
  encadenada=True, sonido="Cencerros, mugidos, el motor al ralentí.", ambiente="Negro. Solo el sonido.", tramo=E)

C("e_via_piedras", "exterior", "Piedras en la calzada", "recursos", ["dia", "tarde"], [1, 2, 3],
  "Un golpe seco debajo de la furgoneta. Luego otro. Freno. Al bajar, a tientas: la calzada llena de piedras del talud, sueltas desde el miércoles.\n\nAlgunas son del tamaño de una cabeza.",
  [O("Quitarlas a mano", ["bandera:quito_piedras", "medida:pueblo+1"], "Tardo un cuarto de hora. Me sangra un nudillo. Si mañana pasa alguien, pasará."),
   O("Esquivarlas despacio", [], "Paso rozando el borde. Algo rasca los bajos. Sigo.")],
  encadenada=True, sonido="Golpe metálico. Piedras que ruedan.", ambiente="Negro. El sonido de las piedras.", tramo=E)

C("e_via_autostop", "exterior", "Un mozo en la cuneta", "confianza", ["dia", "tarde"], [1],
  "En el negro: la furgoneta frena, un portazo, una voz joven, sin aliento. Un mozo de la mina, dice, de los de la limpieza. Que le baje hasta el cruce.\n\nHuele a gasoil y a sudor. Habla todo el rato.",
  [O("Llevarle hasta el cruce", ["bandera:llevo_mozo", "medida:pueblo+1"], "Me cuenta que los de arriba les hicieron firmar un papel antes de bajar. Que él no sabe leer bien. Se baja en el cruce sin dar las gracias.",
     abre="m_dia_mozo_papel", retraso=1),
   O("Decirle que no puedo", [], "Se queda en la cuneta. Por el espejo, nada: negro. Pero lo oigo andar detrás un rato.")],
  encadenada=True, sonido="Portazo, respiración agitada, voz joven.", ambiente="Negro.", tramo=E,
  nota="Pista de p_voladura (el papel que les hicieron firmar) sin dar la pieza; abre m_dia_mozo_papel")

# ---------------------------------------------------------------------------------------------------- Valdara (día)
C("e_dia_campanas", "exterior", "Toque de difuntos", "silenciosa", ["dia"], [1],
  "Las campanas de la iglesia tocan a muerto. Lento, una y otra, con mucho hueco entre medias.\n\nEn la plaza la gente se para a escuchar. Nadie sabe decirme por quién.",
  [O("Preguntar en el atrio", ["bandera:pregunto_difuntos"], "«Por los de la mina, por quién va a ser.» «¿Cuántos?» La mujer se encoge de hombros: «Los que no han bajado.»"),
   O("Quitarme la gorra y seguir", ["medida:pueblo+1"], "Un viejo me ve quitármela y asiente. Aquí eso basta.")],
  peso=5, sonido="Campana grave, lentísima.", ambiente="Plaza, atrio, cabezas giradas hacia la torre.", tramo=E)

C("e_dia_cola_tienda", "exterior", "La cola de la tienda", "recursos", ["dia"], [1],
  "Hay cola en la tienda de Remedios hasta la esquina. La gente compra velas, pilas, latas, cerillas. Lo que compra la gente cuando no sabe qué va a pasar.\n\nUna vieja con bastón no se tiene en pie.",
  [O("Cederle mi sitio", ["medida:pueblo+1", "bandera:cedio_sitio"], "Me lo agradece con un apretón de mano que no esperaba de unos dedos tan finos. Me toca esperar veinte minutos más."),
   O("Coger pilas y salir", ["recurso:pilas+1", "recurso:comida-1"], "Pago lo que me piden sin mirar el cambio. Alguien murmura detrás de mí.",
     condiciones=["recurso:comida>=1"]),
   O("Irme sin comprar", [], "Ya volveré cuando haya menos gente. No habrá menos gente.")],
  peso=5, sonido="Murmullo, la campanilla de la puerta.", ambiente="Calle estrecha; la cola de abrigos oscuros.", tramo=E)

C("e_dia_escaparate", "exterior", "El escaparate del bar", "confianza", ["dia"], [1],
  "El escaparate del bar reventó con el estampido del miércoles. El dueño barre los cristales a la acera, con una colilla apagada en la boca.\n\nMe mira sin decir nada.",
  [O("Ayudarle a barrer", ["medida:pueblo+1", "bandera:ayudo_bar"], "Barremos sin hablar. Al acabar me pone un café con coñac y no me deja pagarlo."),
   O("Preguntarle qué oyó", ["bandera:pregunto_estampido"], "«Dos golpes», dice. «Uno abajo y uno arriba. Como cuando se carga doble.» Luego se calla, como si hubiera hablado de más."),
   O("Seguir", [], "Sus cristales; su acera.")],
  peso=5, sonido="Escoba sobre cristales.", ambiente="Fachada de cal; el hueco del escaparate tapado con cartón.", tramo=E,
  nota="«Como cuando se carga doble»: pista de p_voladura sin dar la pieza")

C("e_dia_alcantarilla", "exterior", "Aire caliente", "silenciosa", ["dia"], [1, 2],
  "Tres niños echan piedras por la rejilla de una alcantarilla. De la rejilla sale vaho, en noviembre, como de una boca.\n\nUno acerca la mano y la retira riéndose: «¡Quema!»",
  [O("Mandarlos a casa", ["bandera:echo_ninos_rejilla"], "Se van corriendo y riéndose. Me quedo yo. El vaho huele a carbón mojado."),
   O("Acercar la mano yo también", ["bandera:noto_aire_tibio"], "No quema: templa. Sale con un ritmo lento, como una respiración muy grande.")],
  peso=4, sonido="Piedras que caen lejos, risas.", ambiente="Calle empinada; la rejilla echando vapor.", tramo=E,
  nota="Pista de p_niebla sin dar la pieza")

C("e_dia_matanza", "exterior", "Matanza", "cotidiana", ["dia"], [1],
  "En un corral de la calle de abajo están de matanza. San Martín ya pasó, pero la mataron igual. Huele a sangre caliente y a cebolla.\n\nUna mujer con mandil me ve mirar y me ofrece una morcilla envuelta en papel de periódico.",
  [O("Aceptarla", ["recurso:comida+1", "medida:pueblo+1"], "Está caliente todavía. «Para el de la torre», le dice a otra. «Que está muy flaco.»"),
   O("Darle las gracias y no cogerla", [], "Insiste dos veces. A la tercera se encoge de hombros y se la da al perro.")],
  peso=4, sonido="Cuchillos, risas, un caldero hirviendo.", ambiente="Corral de piedra, vapor, el cerdo abierto en la puerta.", tramo=E,
  matices=[M(["bandera:se_sento_bar"], "Me conoce del bar. «El que se sentó en la silla de Anselmo», dice, y se ríe sola.")])

C("e_dia_polvo_lata", "exterior", "La mujer del polvo", "silenciosa", ["dia"], [1],
  "En un portal, una mujer barre el polvo gris del escalón. No lo tira. Lo recoge con la mano y lo mete en una lata de pimentón vacía.\n\nCierra la tapa con cuidado, como quien guarda algo de un muerto.",
  [O("Preguntarle para qué", ["bandera:pregunto_lata_polvo"], "«En el setenta y nueve también cayó», dice. «Y luego nadie se acordaba. Yo me acuerdo.» Me enseña un estante con más latas."),
   O("Pasar de largo", [], "La oigo cerrar la puerta con dos vueltas de llave.")],
  peso=3, sonido="Una escoba de brezo.", ambiente="Portal con la puerta azul; la lata roja en las manos.", tramo=E,
  nota="Pista de p_grisu (el 79) sin dar la pieza")

C("e_dia_nieto", "personaje", "Las manos de Manuel", "identidad", ["dia"], [1, 2],
  "Un viejo con boina me para a la puerta del estanco. Me coge la mano sin pedir permiso y la gira.\n\n«Tú eres el nieto de Manuel. Tienes sus manos. Manos de no haber picado nunca.»",
  [O("Preguntarle por el abuelo", ["bandera:pregunto_abuelo_viejo"], "«Manuel subía cuando los demás bajaban», dice. «Siempre al revés.» No dice más. Me suelta la mano."),
   O("Decirle que se confunde", ["bandera:nego_abuelo"], "«Eso dijo él también, una vez», contesta, y se va riéndose sin dientes.")],
  peso=4, sonido="La campanilla del estanco.", ambiente="Calle Real; la boina; los dedos nudosos.", tramo=E)

C("e_dia_guardia_civil", "exterior", "El Land Rover", "silenciosa", ["dia"], [1],
  "Un Land Rover de la Guardia Civil cruza la plaza despacio, sin parar. Dentro, dos tricornios y uno de paisano que mira las ventanas una por una.\n\nSigue hacia la pista de la mina.",
  [O("Apuntar la matrícula", ["bandera:apunto_land_rover"], "PM-, y luego un número que no me da tiempo a ver entero. Lo apunto igual."),
   O("Meterme en el bar", [], "Desde el bar, por el cristal que queda, lo veo perderse en la niebla de la pista.")],
  peso=3, sonido="Motor diésel, despacio.", ambiente="Plaza; el verde oscuro del coche.", tramo=E)

C("e_dia_cartero", "personaje", "El cartero", "cotidiana", ["dia"], [1, 2],
  "El cartero está sentado en el poyo de correos, con la cartera vacía en las rodillas.\n\n«No hay correo. Ni entra ni sale. El puente.»",
  [O("Preguntar cuándo abren", ["bandera:hablo_cartero"], "«Dicen que el lunes. Dijeron el martes que el miércoles.» Escupe a un lado."),
   O("Darle la carta por si acaso", ["bandera:carta_al_cartero"], "La mira, la gira, ve la dirección de Zamora. «La guardo yo. En cuanto abran.» La mete en la cartera vacía.",
     condiciones=["bandera:carta_en_bolsillo", "!bandera:carta_sale"])],
  peso=3, sonido="Nada en la plaza. Un perro.", ambiente="Fachada de correos; el buzón amarillo.", tramo=E,
  nota="carta_al_cartero: otra forma de que la carta salga, sin cambiar la línea del cierre (que sigue leyendo carta_sale)")

# ---------------------------------------------------------------------------------------------------- tarde (cabaña)
C("e_tar_lena", "casa", "Partir leña", "cotidiana", ["tarde"], [1, 2],
  "Me paso la tarde partiendo leña detrás del cuartel. El hacha se hunde, se atasca, se suelta. Al rato tengo las manos ardiendo y la cabeza vacía.\n\nEs lo mejor que me ha pasado en días.",
  [O("Seguir hasta que oscurezca", ["recurso:lena+1", "medida:animo+1"], "Apilo la leña contra la pared. Huele a resina. Por la noche me duelen hasta los dientes."),
   O("Parar a mitad", ["recurso:lena+1"], "Suficiente para dos noches. Me siento en el tajo a mirar cómo cae la luz.")],
  condiciones=["!bandera:hacha_dentro"], peso=5, sonido="Golpes de hacha, el eco en el monte.", ambiente="Tajo, astillas, la pared de troncos.", tramo=E)

C("e_tar_carta_ajuste", "casa", "La carta de ajuste", "silenciosa", ["tarde"], [1],
  "La tele no da nada. Solo la carta de ajuste, con su pitido, a toda la tarde.\n\nMe siento delante igual, con el café, como si fuera a empezar algo.",
  [O("Quedarme mirando", ["medida:animo-1", "bandera:miro_carta_ajuste"], "Al rato los colores de la carta se me quedan en los ojos aunque cierre. El pitido se me mete en la cabeza."),
   O("Apagarla", [], "El punto blanco tarda en apagarse. Luego, el silencio, que es peor.")],
  condiciones=["!bandera:torre_sin_corriente"], peso=4, sonido="El pitido continuo de la carta de ajuste.", ambiente="La tele con la carta; la taza humeando.", tramo=E)

C("e_tar_prismaticos", "exterior", "La columna", "identidad", ["tarde"], [1],
  "Desde la barandilla de la torre, con los prismáticos: sobre la mina sigue habiendo una columna de polvo, quieta, como pintada en el cielo.\n\nUn día y medio después. El polvo no se queda quieto un día y medio.",
  [O("Apuntarlo en el parte con hora", ["bandera:parte_columna"], "«16:40. Columna de polvo persistente sobre la explotación. Sin dispersión.» Lo leo tres veces. No sé a quién se lo mando."),
   O("Bajar los prismáticos", [], "A simple vista no se ve. Solo se ve si se mira.")],
  peso=5, sonido="Viento en la barandilla.", ambiente="Monte, la boca de la mina, la columna gris.", tramo=E)

C("e_tar_berrea", "exterior", "Un ciervo tarde", "silenciosa", ["tarde"], [1, 2],
  "Desde el monte, un bramido largo, ronco. Un ciervo en berrea, en noviembre, cuando la berrea ya pasó hace un mes.\n\nOtro le contesta más abajo. Luego, nada.",
  [O("Escuchar a ver si vuelve", ["bandera:oyo_berrea"], "No vuelve. Pero el monte se queda escuchando conmigo."),
   O("Volver a lo mío", [], "Cosas del monte. El monte tiene muchas.")],
  peso=4, sonido="Bramido de ciervo, lejos; luego otro, más lejos.", ambiente="Atardecer, las crestas en sombra.", tramo=E)

C("e_tar_puesta", "exterior", "Rojo", "cotidiana", ["tarde"], [1],
  "El sol se pone rojo, de un rojo que no he visto nunca, por el polvo que hay en el aire. Durante cinco minutos el monte entero parece de cobre.\n\nDesde la cocina se ve todo.",
  [O("Salir al porche a verlo", ["medida:animo+1"], "Me quedo hasta que se apaga. Durante cinco minutos se me olvida para qué estoy aquí."),
   O("Seguir con la cena", [], "Lo veo por la ventana, a trozos, entre la sartén y el plato.")],
  peso=4, sonido="Nada. Algún grajo.", ambiente="Cielo rojo cobre; la cabaña recortada.", tramo=E)

C("e_tar_lentejas", "casa", "Lentejas", "recursos", ["tarde"], [1, 2],
  "Pongo lentejas a remojo desde la mañana y a la tarde las cocino con lo que hay: media cebolla, un hueso de jamón, pimentón.\n\nLa cocina se llena de vapor y de algo parecido a una casa.",
  [O("Hacer olla para dos días", ["recurso:comida-1", "medida:animo+1", "bandera:olla_lentejas"], "Me sale demasiado. Mejor. Mañana sabrán mejor."),
   O("Hacer solo un plato", [], "Un plato justo. Lo como de pie.")],
  peso=4, sonido="El hervor, la tapa que baila.", ambiente="Cocina con vapor; la olla de porcelana desconchada.", tramo=E,
  matices=[M(["dentro:alguien>=1"], "Los de dentro rondan la olla como gatos. Nadie pregunta. Todos esperan.")])

C("e_tar_radio_pilas", "casa", "La radio de pilas", "cotidiana", ["tarde"], [1, 2],
  "La radio de pilas del cajón, la pequeña, se ha quedado sin voz. Le doy golpes. Le quito y le pongo las pilas.\n\nQuiero oír un partido, un parte, una canción. Lo que sea que no sea esto.",
  [O("Gastar pilas nuevas", ["recurso:pilas-1", "medida:animo+1"], "Sale un locutor de Radio Nacional hablando de fútbol. Nunca me ha gustado el fútbol. Me lo escucho entero.",
     condiciones=["recurso:pilas>=1"]),
   O("Dejarla", [], "La guardo en el cajón. Tarde de silencio.")],
  peso=3, sonido="Ruido de pilas, golpes, estática.", ambiente="La radio Sanyo, la tapa de las pilas.", tramo=E,
  matices=[M(["vecino:fred:dentro"], "Fred me la quita de las manos, le saca las pilas, las calienta un rato con el aliento y vuelve a ponerlas. Funciona. «Truco de cuartel», dice.")])

# ---------------------------------------------------------------------------------------------------- noche (cabaña)
C("e_noc_lechuza", "exterior", "La lechuza", "silenciosa", ["noche"], [1, 2],
  "Encima del tejado, un chillido largo, áspero. Una lechuza. Otro, más cerca de la chimenea.\n\nDe crío me dijeron que cuando una lechuza chilla encima de una casa es que alguien dentro se va a morir.",
  [O("Salir con la linterna a espantarla", ["recurso:pilas-1"], "La veo un segundo, blanca, enorme, en el canalón. Se va sin ruido. Las alas no hacen ningún ruido.",
     condiciones=["recurso:pilas>=1"]),
   O("Quedarme dentro", [], "Chilla dos veces más. Luego, se va o se calla.")],
  peso=5, sonido="Chillido de lechuza en el tejado.", ambiente="Techo de troncos; la oscuridad arriba.", tramo=E,
  matices=[M(["dentro:alguien>=1"], "Alguien en el cuartel se da la vuelta en el catre y dice, en sueños o no: «Lechuza.» Nada más.")])

C("e_noc_estrellas", "exterior", "Estrellas", "cotidiana", ["noche"], [1],
  "La noche ha salido limpia. Sin niebla, sin nubes. Desde el porche se ve la Vía Láctea entera, como un brochazo de cal.\n\nHace un frío que corta.",
  [O("Quedarme un rato con la manta", ["medida:animo+1"], "Cuento siete estrellas fugaces. No pido nada. No sé a quién."),
   O("Entrar", [], "Echo un último vistazo desde la puerta. El monte, negro, más negro que el cielo.")],
  condiciones=["niebla<=1"], peso=5, sonido="Silencio de helada.", ambiente="Cielo inmenso; el aliento en blanco.", tramo=E)

C("e_noc_jabalies_cubo", "exterior", "Jabalíes en la basura", "recursos", ["noche"], [1, 2],
  "Un estruendo detrás del cuartel. El cubo de la basura, por el suelo. Gruñidos, cosas que ruedan. Jabalíes: una piara.\n\nComen de todo. Y se llevan lo que no comen.",
  [O("Salir con la linterna y gritar", ["recurso:pilas-1", "bandera:espanto_jabalies"], "La linterna les pilla los ojos verdes. Se van al trote, sin prisa, como quien sabe que va a volver.",
     condiciones=["recurso:pilas>=1"]),
   O("Dejarlos", ["recurso:comida-1"], "Por la mañana falta un saco de patatas que estaba fuera. Y hay hoyos por todas partes.")],
  peso=5, sonido="Metal que rueda, gruñidos, pezuñas.", ambiente="Detrás del cuartel; el cubo volcado.", tramo=E,
  nota="Naturaleza del early (Josemi: «al principio, animales»)")

C("e_noc_solitario", "casa", "Un solitario", "cotidiana", ["noche"], [1, 2],
  "Saco la baraja española del cajón y hago un solitario en la mesa de la cocina, como hacía mi madre los domingos.\n\nSi sale, mañana será un buen día. Eso decía ella.",
  [O("Jugar hasta que salga", ["medida:animo+1", "bandera:solitario_salio"], "A la cuarta sale. Lo dejo puesto en la mesa, para que lo vea el que se levante."),
   O("Hacer trampa", ["bandera:solitario_trampa"], "Muevo un caballo donde no va. Sale. No sirve de nada y lo sé."),
   O("Recogerlo a medias", [], "Se queda el as de espadas boca arriba. Lo dejo así.")],
  peso=4, sonido="Cartas sobre la madera; la estufa.", ambiente="Mesa de cocina, la baraja gastada, el quinqué.", tramo=E)

C("e_noc_brasas", "casa", "Avivar o ahorrar", "recursos", ["noche"], [1, 2],
  "La estufa baja. Si echo dos troncos, estaremos calientes hasta el alba. Si echo uno, a las cuatro hará frío.\n\nEl montón de leña es más pequeño de lo que era el lunes.",
  [O("Echar dos", ["recurso:lena-1", "medida:animo+1"], "La chapa se pone roja. Me duermo con la cara caliente."),
   O("Echar uno y abrigarme", [], "Me pongo la chaqueta encima de la manta. A las cuatro me despierta el frío, puntual.")],
  condiciones=["recurso:lena>=2"], peso=4, sonido="El tiro de la estufa.", ambiente="La boca de la estufa; las brasas.", tramo=E)

C("e_noc_calcetines", "casa", "Calcetines", "cotidiana", ["noche"], [1],
  "Pongo los calcetines mojados a secar en la barra de la estufa. El vapor huele a lana y a pies.\n\nEs lo más doméstico que he hecho desde que llegué.",
  [O("Darles la vuelta cada rato", ["medida:animo+1"], "Por la mañana están tiesos y calientes. Me los pongo como si fueran un regalo."),
   O("Olvidarlos", ["bandera:calcetin_quemado"], "Huele a quemado a medianoche. Uno tiene un agujero con el borde negro.")],
  peso=3, sonido="El chisporroteo de la lana húmeda.", ambiente="La barra de la estufa; dos calcetines grises.", tramo=E)

C("e_noc_crujidos", "casa", "La casa se enfría", "silenciosa", ["noche"], [1],
  "Apago el quinqué. Al enfriarse, la cabaña cruje: un tronco, otro, la viga del techo. Cada noche igual, a esta misma hora.\n\nEsta noche cuento.",
  [O("Contar los crujidos", ["bandera:conto_crujidos"], "Diecisiete. Los apunto en el margen del diario. Mañana veré si son diecisiete otra vez."),
   O("Taparme y no contar", [], "Uno, dos… Me duermo antes del cinco.")],
  peso=3, sonido="Crujidos de madera, separados.", ambiente="Oscuro. Vigas.", tramo=E,
  nota="Siembra conto_crujidos (la lee m_noc_crujidos)")

# ---------------------------------------------------------------------------------------------------- madrugada
C("e_mad_galeria", "casa", "Un sueño con galería", "identidad", ["madrugada"], [1, 2],
  "Sueño que ando por una galería con la lámpara de carburo de mi abuelo. El techo baja cada vez más. Al final hay una puerta de madera con un número pintado: 7.\n\nMe despierto con el olor del carburo en la nariz.",
  [O("Apuntarlo antes de que se me olvide", ["bandera:sueno_siete"], "«Galería. Puerta. 7.» Por la mañana no recuerdo haberlo escrito."),
   O("Levantarme a por agua", [], "El olor se va con el agua. El número no.")],
  condiciones=[VELA], peso=4, sonido="Nada. Mi respiración.", ambiente="Oscuro; el catre; la sábana húmeda.", tramo=E,
  nota="«La siete»: Matías dice que la niebla olía así abajo, en la siete. Sueño, no pieza")

C("e_mad_raton", "casa", "El ratón", "cotidiana", ["madrugada"], [1, 2],
  "Algo roe en la despensa. Rasca, roe, para, roe. Un ratón. O una rata grande.\n\nSi se come el pan no hay pan.",
  [O("Poner la trampa", ["bandera:trampa_raton"], "Por la mañana la trampa está saltada y vacía. Ni ratón ni queso."),
   O("Meter el pan en la lata", [], "La lata de galletas de mi madre, la de los dibujos de Toledo. El ratón sigue royendo otra cosa.")],
  condiciones=[VELA], peso=4, sonido="Roer, rascar, silencio, roer.", ambiente="Despensa a oscuras.", tramo=E)

C("e_mad_gotera", "casa", "Gotera", "recursos", ["madrugada"], [1, 2],
  "Plic. Plic. Una gotera en el techo del cuartel, justo encima de la mesa. La escarcha del tejado se derrite con el calor de la estufa.\n\nEl estampido del miércoles movió alguna teja.",
  [O("Poner un cubo y apuntarlo", ["bandera:gotera_cubo"], "El plic cambia de nota al caer en el cubo. Me duermo con un metrónomo."),
   O("Subir al tejado con la linterna", ["recurso:pilas-1", "bandera:subio_tejado_noche"], "Recoloco la teja a tientas, con las manos heladas. El monte, desde arriba, de noche, es un animal dormido.",
     condiciones=["recurso:pilas>=1"])],
  condiciones=[VELA, "rasgo:tiempo!=calma"], peso=3, sonido="Gotas, regulares.", ambiente="El techo; la mancha oscura en la madera.", tramo=E)

C("e_mad_frio", "casa", "La estufa apagada", "recursos", ["madrugada"], [1, 2],
  "Me despierta el frío. La estufa se ha apagado del todo. El aliento me sale blanco dentro de casa.\n\nSon las cinco. Falta una hora para el alba.",
  [O("Encenderla otra vez", ["recurso:lena-1"], "Tardo veinte minutos y tres cerillas. Cuando prende, me quedo en cuclillas delante, como un perro."),
   O("Aguantar con todas las mantas", ["medida:animo-1"], "Me echo encima todo lo que hay. A las seis no siento los pies.")],
  condiciones=[VELA, "recurso:lena>=1"], peso=4, sonido="Silencio frío.", ambiente="La estufa negra; la escarcha por dentro del cristal.", tramo=E)

C("e_mad_aullido", "exterior", "Aullidos", "silenciosa", ["madrugada"], [1, 2],
  "Lejos, en la sierra, un aullido. Otro le contesta. Lobos: hacía años que no bajaban tanto.\n\nLuego se callan a la vez, de golpe, como si alguien los hubiera llamado.",
  [O("Abrir la ventana para oír mejor", ["bandera:oyo_lobos"], "Solo el frío. Ni un aullido más. Cierro."),
   O("Quedarme quieto", [], "Espero el siguiente. No llega.")],
  condiciones=[VELA], peso=4, sonido="Aullidos lejanos; silencio brusco.", ambiente="Oscuro; la sierra adivinada.", tramo=E)

C("e_mad_nieve", "exterior", "La primera nevada", "cotidiana", ["madrugada"], [1, 2],
  "Me despierta una luz rara, azul. Ha nevado. Poco: un dedo, lo justo para que el monte entero se vuelva blanco y callado.\n\nNi una huella en el porche.",
  [O("Salir a pisarla", ["medida:animo+1", "bandera:piso_nieve"], "Dejo mis huellas hasta la caseta del generador. Las únicas."),
   O("Mirarla desde la cama", [], "La luz azul me deja dormir otra hora.")],
  condiciones=[VELA, "rasgo:tiempo==escarcha|rasgo:tiempo==llovizna"], peso=3, sonido="Silencio de nieve.", ambiente="Todo blanco; la cabaña oscura en medio.", tramo=E,
  nota="Siembra piso_nieve (la lee f_man_huellas_cuatro)")

# ============================================================================================================== MID
# Viernes y sábado. Lo que se siente: el pueblo se degrada, la confianza se rompe, empiezan los rastros. Lo raro ya es
# de las personas. Ya puede haber infectados y sus señales, pero de lejos, a medias, contadas por otros o vistas sin
# certeza. Nadie salta.

# ---------------------------------------------------------------------------------------------------- mañana
C("m_man_grieta_crece", "casa", "La grieta ha crecido", "silenciosa", ["manana"], [2, 3, 4],
  "La grieta del cristal ha llegado al centro. Ha echado una rama hacia abajo, como un río en un mapa.\n\nNadie ha tocado la ventana.",
  [O("Medirla con el dedo", ["bandera:midio_grieta"], "Un palmo y dos dedos. Ayer, menos de un palmo. Lo apunto como si importara.",
     abre="m_noc_grieta_silba", retraso=0),
   O("Correr la cortina", [], "Con la cortina corrida no hay grieta.", abre="m_noc_grieta_silba", retraso=0)],
  encadenada=True, sonido="Un tic del cristal.", ambiente="La ventana; la rama nueva de la grieta.", tramo=MI,
  matices=[M(["bandera:grieta_tapada"], "Ha salido por debajo del esparadrapo. Las tiras están levantadas en una esquina, como si alguien las hubiera rascado con la uña.")])

C("m_man_camisa", "exterior", "La camisa helada", "silenciosa", ["manana"], [2, 3],
  "La ropa que tendí ayer se ha helado en la cuerda. Una camisa mía se ha quedado tiesa con los brazos levantados, como alguien a quien apuntan.\n\nNo la tendí así.",
  [O("Descolgarla", ["bandera:descolgo_camisa"], "Cruje al doblarla. Dentro de casa, al deshelarse, gotea sobre la estufa toda la mañana."),
   O("Dejarla al sol", [], "A mediodía baja los brazos sola, despacio.")],
  condiciones=["rasgo:tiempo==escarcha|rasgo:tiempo==viento"], peso=4, sonido="La cuerda, que cruje.", ambiente="Tendedero; la camisa blanca con los brazos arriba.", tramo=MI)

C("m_man_gallo", "exterior", "El gallo", "silenciosa", ["manana"], [2, 3],
  "Todas las mañanas, el gallo de la casa de abajo canta a las siete menos diez. Lo odio desde el primer día.\n\nHoy no ha cantado.",
  [O("Bajar a ver", ["bandera:bajo_gallo"], "El gallinero tiene la puerta abierta. Ni gallo, ni gallinas, ni plumas. La paja está ordenada, como barrida."),
   O("Darme cuenta de que lo echo de menos", ["medida:animo-1"], "Espero hasta las siete y cuarto con el café enfriándose. Nada.")],
  peso=4, sonido="Silencio donde tendría que haber un gallo.", ambiente="La ladera; el tejado del gallinero abajo.", tramo=MI)

C("m_man_despensa", "casa", "Falta comida", "confianza", ["manana"], [2, 3],
  "En la despensa falta una lata de sardinas y media barra de pan. Lo sé porque las cuento cada noche.\n\nDormimos todos en el mismo cuartel.",
  [O("Preguntar en voz alta", ["medida:pueblo-1", "bandera:pregunto_despensa"], "Silencio. Luego, cada uno mira a otro. Nadie me mira a mí."),
   O("Callarme y echar el candado", ["bandera:candado_despensa"], "Pongo el candado del generador en la despensa. Esa misma tarde alguien me pregunta por qué. No contesto."),
   O("Hacer como que no lo he visto", [], "Ya aparecerá. No aparece.")],
  condiciones=["dentro:alguien>=1"], peso=5, sonido="La puerta de la despensa.", ambiente="Estantes contados; un hueco donde había una lata.", tramo=MI,
  matices=[M(["dentro:infectado>=1"], "En una esquina, migas. Muchas. Como si alguien hubiera comido allí mismo, a oscuras, muy deprisa, y con hambre de mucho tiempo.")])

C("m_man_renault", "exterior", "Un Renault 12 en el camino", "dilema", ["manana"], [2, 3],
  "En el camino de la cabaña hay un Renault 12 parado, con las ruedas en la cuneta y las llaves puestas. El depósito tiene gasolina.\n\nEn el asiento de atrás, una sillita de niño. Vacía.",
  [O("Sacarle la gasolina con una goma", ["recurso:gasolina+1", "bandera:robo_gasolina_r12"], "Me llevo la boca de gasolina en el primer sorbo. Lleno medio bidón. Nadie viene."),
   O("Dejarlo como está", ["bandera:dejo_r12"], "Cierro la puerta. Dejo las llaves puestas, por si vuelven. Me llevo la sillita de la cabeza todo el día."),
   O("Buscar a alguien por el monte", ["medida:exposicion+1", "bandera:busco_r12"], "Grito un rato. Solo me contesta el eco. En una zarza hay un guante pequeño, de lana roja.")],
  peso=4, sonido="El monte. Un cuervo.", ambiente="Camino de tierra; el coche beige; la sillita.", tramo=MI,
  nota="busco_r12 lo lee f_dia_guante")

C("m_man_perro_solo", "exterior", "El perro de Tomás", "confianza", ["manana"], [2, 3],
  "El perro de Tomás está sentado en el porche, solo, sin collar. Me mira como si hubiéramos quedado.\n\nTomás no va a ningún sitio sin ese perro.",
  [O("Dejarle entrar y darle algo", ["recurso:comida-1", "bandera:perro_en_casa"], "Se come lo que le doy sin masticar y se tumba junto a la estufa como si fuera suya.",
     abre="m_noc_perro_pared", retraso=0),
   O("Darle agua y que se vaya", ["bandera:perro_agua_porche"], "Bebe todo el cuenco. Se queda en el porche, mirando hacia el pueblo, hasta la tarde."),
   O("Espantarlo", ["medida:pueblo-1"], "Se va al monte, despacio, mirando atrás.")],
  condiciones=["bandera:tomas_fuera|vecino:tomas:ido|bandera:perro_dejado|bandera:perro_suelto"], peso=6,
  sonido="Jadeo de perro.", ambiente="Porche; el perro canela; las orejas atentas.", tramo=MI,
  nota="Cadena del perro: m_man_perro_solo → m_noc_perro_pared → f_mad_perro")

C("m_man_agua_cortada", "casa", "El grifo seco", "recursos", ["manana"], [2, 3],
  "El grifo no da agua. Ni turbia ni clara. Tose una vez y se calla.\n\nArriba, en el manantial, alguien ha cerrado la llave. O algo la ha tapado.",
  [O("Subir al manantial", ["medida:exposicion+1", "bandera:subio_manantial"], "La llave está cerrada. Con un alambre. Nuevo. La abro. Abajo, el grifo vuelve a toser.",
     abre="f_tar_alambre", retraso=1),
   O("Fundir escarcha en la olla", ["recurso:lena-1"], "Rasco la escarcha de la barandilla con un cuchillo. Sabe a madera.")],
  peso=4, sonido="El grifo tosiendo en vacío.", ambiente="La pila seca; un hilo de herrumbre.", tramo=MI,
  nota="Cadena del agua: m_man_agua_cortada → f_tar_alambre")

C("m_man_humo", "exterior", "Humo en Valdara", "silenciosa", ["manana"], [2, 3],
  "Desde la torre, una columna de humo negro sale de Valdara. No es una chimenea: es demasiado gorda, demasiado negra.\n\nHuele, incluso desde aquí, a lana quemada.",
  [O("Apuntarlo y bajar a ver", ["bandera:vio_humo_pueblo"], "«10:20. Humo negro, casco urbano, sector era.» En el pueblo sabré qué es.",
     abre="m_dia_hoguera", retraso=0),
   O("No apuntarlo", ["bandera:callo_humo"], "Salcedo lo verá mejor que yo.")],
  peso=5, sonido="Viento del valle.", ambiente="La torre; el humo negro sobre los tejados.", tramo=MI,
  nota="Cadena de la hoguera: m_man_humo → m_dia_hoguera → f_dia_quema_animales")

C("m_man_huellas_porche", "exterior", "Barro en el felpudo", "confianza", ["manana"], [2, 3],
  "En el felpudo de dentro, barro. Unas pisadas que entran y salen. De noche. De zapato pequeño.\n\nLa puerta tenía la tranca puesta. Lo comprobé.",
  [O("Comparar con los zapatos de los de dentro", ["bandera:comparo_pisadas"], "Ninguno coincide del todo. Uno casi."),
   O("Fregarlo", [], "El barro tiene briznas de algo que no crece por aquí.")],
  condiciones=["dentro:alguien>=1"], peso=4, sonido="El cepillo en el felpudo.", ambiente="Felpudo de esparto; el barro rojo.", tramo=MI,
  matices=[M(["bandera:noche_fuera|bandera:inf_salir_generador"], "O no: el barro es el de la caseta del generador. El mío. Y no recuerdo haber entrado por aquí.")])

# ---------------------------------------------------------------------------------------------------- viaje
C("m_via_mujer_maleta", "exterior", "La mujer de la maleta", "confianza", ["dia", "tarde"], [2, 3],
  "En el negro: freno. Por la ventanilla, una voz de mujer, muy educada. Va a Valdara, a pie, con una maleta. Que no, que no hace falta que la lleve.\n\nLa carretera va hacia el otro lado.",
  [O("Insistir en llevarla", ["bandera:insistio_maleta"], "«No, gracias, de verdad.» La oigo alejarse. Los tacones suenan en el asfalto mucho después de que ya debería estar lejos."),
   O("Seguir", [], "Arranco. Por el retrovisor no hay nada que ver: negro.")],
  encadenada=True, sonido="Tacones en asfalto; una voz amable.", ambiente="Negro.", tramo=MI)

C("m_via_corzo_abierto", "exterior", "Un corzo en la calzada", "silenciosa", ["dia", "tarde"], [2, 3],
  "En el negro: un golpe blando contra la rueda. Freno. Bajo con la linterna: un corzo en la calzada. No lo he atropellado yo.\n\nEstá abierto de arriba abajo. Muy limpio.",
  [O("Apartarlo a la cuneta", ["medida:exposicion+1", "bandera:aparto_corzo"], "Pesa menos de lo que debería. Le falta casi todo lo de dentro."),
   O("Rodearlo", [], "La rueda pisa algo blando al pasar. Sigo sin mirar.")],
  encadenada=True, sonido="Golpe sordo; el motor al ralentí; mi respiración.", ambiente="Negro.", tramo=MI)

C("m_via_niebla_parada", "exterior", "Niebla en la curva", "dilema", ["dia", "tarde"], [2, 3],
  "En el negro: la furgoneta va cada vez más despacio. La niebla es tan espesa que no se ve el capó, dice el ruido: el motor casi al ralentí, el limpiaparabrisas a tope.\n\nParo.",
  [O("Esperar a que levante", ["medida:exposicion+1"], "Veinte minutos con el motor en marcha. Algo roza el costado de la furgoneta, de delante a atrás, despacio. La niebla levanta. Sigo."),
   O("Seguir a ciegas", ["bandera:conduce_ciego"], "Asomo la cabeza por la ventanilla para ver la raya. Llego. No sé cómo.")],
  encadenada=True, sonido="Limpiaparabrisas, motor bajo, un roce largo en la chapa.", ambiente="Negro.", tramo=MI)

# ---------------------------------------------------------------------------------------------------- Valdara
C("m_dia_hoguera", "exterior", "La era", "dilema", ["dia"], [2, 3, 4],
  "En la era arden colchones, mantas, ropa, sillas. Los de los monos blancos echan más con horcas. Un guardia mantiene a la gente lejos.\n\nUna vieja se ha colado y tira de una manta de lana que aún no ha prendido.",
  [O("Ayudar a la vieja a sacarla", ["medida:pueblo+1", "medida:exposicion+1", "bandera:salvo_manta"], "La sacamos entre los dos. El guardia nos grita. La vieja se aprieta la manta contra el pecho: «Era de mi Ramiro.»"),
   O("Llevármela del brazo", ["bandera:aparto_vieja"], "No pesa nada. Llora sin ruido hasta la esquina."),
   O("Mirar desde lejos", [], "Uno de los monos blancos me mira dos segundos y sigue echando.")],
  encadenada=True, sonido="Fuego grande; voces; el crujido de los muelles.", ambiente="La era; humo negro; los monos blancos.", tramo=MI,
  nota="«Ramiro» enlaza con m_dia_cartel")

C("m_dia_cruces_cal", "exterior", "Cruces de cal", "silenciosa", ["dia"], [2, 3],
  "En tres puertas de la calle Real alguien ha pintado una cruz con cal. Grande, chorreando. Debajo, un número: 2, 3, 1.\n\nLas puertas están cerradas por dentro.",
  [O("Llamar a una", ["bandera:llamo_puerta_cruz"], "Nadie abre. Dentro, alguien deja de moverse en cuanto llamo."),
   O("Preguntar quién las pinta", ["bandera:pregunto_cruces"], "«Los de blanco», me dice uno sin pararse. «Por las personas que hay dentro. O las que había.»")],
  condiciones=["!bandera:vio_cruces"], peso=4, sonido="Calle vacía.", ambiente="Fachadas; tres cruces blancas chorreando.", tramo=MI)

C("m_dia_trueque", "exterior", "Trueque en la plaza", "recursos", ["dia"], [2, 3],
  "En los soportales, una mesa plegable: un hombre cambia cosas. No acepta dinero. Pilas por gasolina, latas por mantas, velas por lo que tengas.\n\n«El dinero ya no calienta», dice.",
  [O("Cambiar comida por pilas", ["recurso:comida-1", "recurso:pilas+2"], "Me da dos pilas de petaca por una lata de fabada. Me parece un robo. Para uno de los dos.",
     condiciones=["recurso:comida>=2"]),
   O("Cambiar pilas por leña", ["recurso:pilas-1", "recurso:lena+1"], "Me da un saco de leña seca que no sé de dónde ha sacado.",
     condiciones=["recurso:pilas>=1"]),
   O("No cambiar nada", [], "Me mira irme como se mira a alguien que se va a arrepentir.")],
  peso=5, sonido="Murmullo bajo los soportales.", ambiente="Soportales; la mesa plegable; latas, pilas, velas.", tramo=MI)

C("m_dia_entierro", "exterior", "Cuatro hombres y una caja", "dilema", ["dia"], [2, 3],
  "Por la calle del cementerio bajan cuatro hombres con una caja de pino a hombros. Sin cura, sin acompañamiento. Uno cojea y la caja va torcida.\n\nMe miran. Necesitan a otro.",
  [O("Cargar con ellos", ["medida:pueblo+1", "medida:exposicion+1", "bandera:cargo_caja"], "Pesa mucho para lo que es. Al dejarla en el hoyo, uno dice: «No la abráis.» Nadie la abre."),
   O("Apartarme", ["medida:pueblo-1"], "Pasan rozándome. El que cojea me escupe a los pies, sin rabia, como un trámite.")],
  peso=4, sonido="Pasos lentos; la caja que cruje.", ambiente="Calle empinada; la tapia blanca del cementerio.", tramo=MI,
  matices=[M(["bandera:salvo_manta"], "Uno es el hijo de la vieja de la manta. Me reconoce y me hace sitio sin decir nada.")])

C("m_dia_nino_tos", "personaje", "Un niño que tose", "confianza", ["dia"], [2, 3],
  "En un portal, una mujer con un niño en brazos. El niño tose, una tos seca, de perro. La mujer me para: «¿Usted es médico? Tiene pinta de médico.»\n\nNo soy médico.",
  [O("Llevarla al dispensario", ["medida:pueblo+1", "bandera:llevo_nino_elena"], "Elena los mira desde la puerta y nos hace pasar. A mí me echa una mirada que no sé si es gracias o reproche."),
   O("Decirle la verdad y seguir", [], "«Ah.» Se queda en el portal. La tos me sigue media calle.")],
  peso=4, sonido="Tos seca de niño.", ambiente="Portal oscuro; una toquilla de lana.", tramo=MI,
  matices=[M(["bandera:elena_aliada"], "Elena me lo agradecerá luego, de pasada, con una mano en el hombro que dura un segundo.")])

C("m_dia_cartel", "exterior", "SE BUSCA", "silenciosa", ["dia"], [2, 3],
  "En la puerta del ayuntamiento, en las farolas, en la fuente: carteles escritos a mano. «SE BUSCA. Ramiro Ferrero, 58 años, salió el miércoles.» Una foto de carnet, un hombre con bigote.\n\nAlgunos carteles tienen debajo, a lápiz: «Lo vi el jueves en la pista.»",
  [O("Llevarme uno", ["bandera:cartel_ramiro"], "Lo doblo en cuatro. El bigote se me queda mirando desde el bolsillo."),
   O("Preguntar en el bar por él", ["bandera:pregunto_ramiro"], "«Barrenista», dice el dueño. «De los de la carga.» Y ya no dice más.")],
  peso=4, sonido="Papel que se mueve con el viento.", ambiente="Fachada del ayuntamiento; carteles a mano.", tramo=MI,
  nota="Ramiro, barrenista: pista hacia p_voladura sin dar la pieza")

C("m_dia_arcon", "exterior", "El arcón del bar", "silenciosa", ["dia"], [2, 3],
  "En el bar, el dueño ha subido el volumen de la radio más de la cuenta. Debajo de la música, desde la trastienda, un golpe. Otro. Como alguien dando con el puño dentro de un arcón.\n\nEl dueño seca un vaso que ya está seco.",
  [O("Preguntar qué hay atrás", ["bandera:pregunto_arcon"], "«Mi suegro», dice sin mirarme. «Que no está bien.» Sube un poco más la radio."),
   O("Pagar e irme", [], "Al salir, los golpes paran. Prefiero cuando sonaban.")],
  condiciones=["dia>=2"], peso=4, sonido="Radio alta; golpes sordos debajo.", ambiente="Barra de zinc; la puerta de la trastienda cerrada con silla.", tramo=MI)

C("m_dia_furgo_forzada", "exterior", "La furgoneta, forzada", "confianza", ["dia"], [2, 3],
  "Al volver a la furgoneta, la cerradura del depósito está rayada, como trabajada con un destornillador. No han podido abrirla.\n\nAlguien del pueblo. Alguien que me conoce el coche.",
  [O("Quedarme vigilando un rato", ["bandera:vigilo_furgo"], "Veo pasar a medio pueblo. Todos miran la furgoneta. Ninguno me mira a mí."),
   O("Contárselo a Salcedo por radio", ["bandera:conto_furgo_salcedo"], "«Lo apunto, chaval.» Y luego, más bajo: «Tú no dejes la furgo sola de noche.»"),
   O("No darle importancia", [], "Si hubieran querido de verdad, la habrían abierto.")],
  condiciones=["recurso:gasolina>=1"], peso=4, sonido="Calle; un perro lejos.", ambiente="La furgoneta; los arañazos en la tapa.", tramo=MI)

C("m_dia_vela_monte", "exterior", "La vela de la vieja", "silenciosa", ["dia"], [2, 3],
  "En la curva desde donde se ve la mina, una vieja de luto ha puesto una vela en un vaso. Reza mirando a la boca de la galería.\n\nLa vela no se apaga con el viento.",
  [O("Preguntarle por quién reza", ["bandera:pregunto_vieja_vela"], "«Por los que están dentro», dice. «Que todavía están dentro. Que les dé la luz.»"),
   O("Dejarle algo de dinero", ["medida:pueblo+1"], "No lo coge. Señala la vela: «Esto es lo que hace falta.»")],
  peso=3, sonido="Viento; un murmullo de rezo.", ambiente="La curva; la vela en un vaso; la mina abajo.", tramo=MI,
  nota="«Que les dé la luz»: eco de p_pierna (la luz cálida) sin dar la pieza")

C("m_dia_soldado", "personaje", "Un soldado de reemplazo", "confianza", ["dia"], [3],
  "Junto al camión militar, un soldado joven, con la cara llena de granos, me pide un cigarro. Me lo fuma en cuatro caladas.\n\nNo tendrá veinte años. Le tiemblan las manos.",
  [O("Darle conversación", ["bandera:hablo_soldado"], "«Nos han dicho que no toquemos a nadie que lleve la pierna vendada», susurra. «Ni aunque nos lo pida.» Luego lo llaman y se va corriendo."),
   O("Darle el paquete entero", ["bandera:dio_tabaco_soldado"], "Se lo guarda en la guerrera. «Si vuelve usted por aquí, no venga de noche», dice."),
   O("Seguir", [], "Me mira irme como si yo pudiera irme a algún sitio.")],
  peso=5, sonido="Motor de camión al ralentí; órdenes lejos.", ambiente="Plaza; un camión con lona; el soldado con la mano en el bolsillo.", tramo=MI,
  nota="Pista hacia p_pierna sin dar la pieza")

C("m_dia_escuela", "exterior", "La escuela", "silenciosa", ["dia"], [2, 3],
  "La escuela está cerrada con candado. En las ventanas siguen pegados los dibujos de los niños: casas, árboles, un sol con cara.\n\nEn casi todos hay una nube negra encima de una montaña. En uno, la nube tiene ojos.",
  [O("Mirarlos uno a uno", ["bandera:vio_dibujos_escuela"], "En el último, alguien ha pintado una casa pequeña en la ladera con una luz amarilla. Debajo pone, con letra de niño: «el señor de la torre»."),
   O("Seguir", [], "El sol con cara me sigue con la mirada hasta la esquina.")],
  peso=3, sonido="Nada. Un columpio que cruje.", ambiente="Escuela de una planta; dibujos en el cristal.", tramo=MI,
  matices=[M(["bandera:pilar_espera|bandera:viaja_pilar|bandera:pilar_acogido"], "Son de los niños de Pilar. Ella me dijo que pintaban la montaña así desde antes de que llegara la niebla. Desde el verano.")])

C("m_dia_campanada", "exterior", "Una campanada", "silenciosa", ["dia"], [2, 3],
  "Una sola campanada, a deshora. Las cuatro y veinte. La gente se para en la plaza y mira la torre de la iglesia.\n\nEn el campanario no hay nadie. La cuerda está atada a su gancho.",
  [O("Subir al campanario", ["medida:exposicion+1", "bandera:subio_campanario"], "Arriba, solo palomas muertas y viento. La campana todavía vibra si le pones la mano."),
   O("Seguir con lo mío", [], "La gente vuelve a moverse. Nadie lo comenta.")],
  condiciones=["niebla>=2|dia==3"], peso=3, sonido="Una campanada grave, larga.", ambiente="La plaza; la torre de la iglesia.", tramo=MI)

C("m_dia_mozo_papel", "personaje", "El mozo del cruce", "confianza", ["dia"], [2, 3],
  "En la plaza vuelvo a ver al mozo que llevé hasta el cruce. Está sentado en el bordillo, muy pálido, con el papel que les hicieron firmar en la mano.\n\nMe lo tiende sin decir nada.",
  [O("Leérselo en voz alta", ["bandera:leyo_papel_mozo"], "«El abajo firmante se compromete a no comentar con terceros…» Me para con la mano. «Ya está. Ya sé lo que pone. Quería oírlo.»"),
   O("Decirle que lo queme", ["bandera:quemar_papel_mozo"], "Me mira como si le hubiera dicho que se pegara un tiro. Lo dobla y se lo guarda.")],
  encadenada=True, sonido="Plaza; un camión que arranca.", ambiente="Bordillo; el papel arrugado.", tramo=MI,
  nota="Final de la cadena del mozo (e_via_autostop). Pista hacia p_voladura; Matías tiene el otro camino")

# ---------------------------------------------------------------------------------------------------- tarde
C("m_tar_racion", "casa", "Hacer cuentas", "recursos", ["tarde"], [2, 3],
  "Saco todo lo que queda de comida y lo pongo en la mesa: latas, legumbre, un trozo de tocino. Lo cuento. Lo divido por días. Lo divido por bocas.\n\nNo sale.",
  [O("Racionar a la mitad", ["medida:animo-1", "bandera:racionado"], "Lo apunto en un papel y lo clavo en la despensa. Nadie protesta. Todos lo leen dos veces."),
   O("Seguir como hasta ahora", [], "Ya veremos. Mañana igual bajo al pueblo.")],
  condiciones=["recurso:comida<=4"], peso=5, sonido="Latas sobre la mesa.", ambiente="La mesa de la cocina llena; un lápiz.", tramo=MI,
  matices=[M(["dentro:alguien>=2"], "Divido por cuatro y luego, sin querer, por tres. Me miro la mano como si la mano hubiera decidido.")])

C("m_tar_venda", "personaje", "Una venda tendida", "confianza", ["tarde"], [2, 3],
  "En la cuerda de detrás del cuartel, alguien de dentro ha tendido una venda lavada. Larga. Con una mancha que no se ha ido, marrón, del tamaño de una mano.\n\nNadie de dentro me ha dicho que esté herido.",
  [O("Preguntar de quién es", ["bandera:pregunto_venda", "medida:pueblo-1"], "«Mía», dice uno demasiado rápido. «De una rozadura.» Lleva el pantalón por fuera de las botas."),
   O("Quitarla y quemarla", ["bandera:quemo_venda"], "Huele raro al arder. Dulce. Nadie pregunta por ella."),
   O("No decir nada", [], "Por la noche la venda ya no está en la cuerda.")],
  condiciones=["dentro:expuesto>=1|dentro:infectado>=1"], peso=6, sonido="Viento en la cuerda.", ambiente="Detrás del cuartel; la venda blanca con la mancha.", tramo=MI)

C("m_tar_tablas", "casa", "Clavar tablas", "dilema", ["tarde"], [2, 3],
  "Con tablas de la leñera podría tapiar la ventana del cuartel por fuera. Nadie podría mirar dentro. Nadie podría entrar.\n\nTampoco entraría la luz.",
  [O("Clavarlas", ["recurso:lena-1", "bandera:ventana_tapiada", "medida:animo-1"], "Al acabar, el cuartel a mediodía parece de noche. Encendemos el quinqué a las cuatro."),
   O("Clavar solo la mitad de abajo", ["recurso:lena-1", "bandera:ventana_media"], "Arriba queda una franja de cielo. Basta para saber si es de día."),
   O("No clavar nada", [], "La luz es lo único que tenemos que no se gasta.")],
  condiciones=["recurso:lena>=2", "dia>=2"], peso=4, sonido="Martillazos; el eco en el monte.", ambiente="La ventana desde fuera; tablas grises.", tramo=MI)

C("m_tar_lengua", "exterior", "La lengua de niebla", "identidad", ["tarde"], [2, 3],
  "Desde la torre la veo bajar: una lengua de niebla que sale de la boca de la mina y baja por la ladera, despacio, siguiendo la vaguada como el agua.\n\nPero va cuesta arriba al final. Hacia nosotros.",
  [O("Cronometrarla con el reloj", ["bandera:cronometro_niebla"], "Un metro cada cuatro segundos. No hay viento. Lo apunto: «Avanza sin viento.»"),
   O("Bajar a cerrar las rendijas", ["recurso:mantas-1", "bandera:tapo_rendijas"], "Meto una manta enrollada bajo la puerta del cuartel. Por si acaso. Por si acaso qué.",
     condiciones=["recurso:mantas>=1"])],
  condiciones=["niebla>=2|dia==3"], peso=5, sonido="Viento que no se mueve.", ambiente="La ladera; la lengua blanca; la torre.", tramo=MI,
  nota="Pista hacia p_niebla sin dar la pieza")

C("m_tar_coche_pista", "exterior", "Un coche en la pista", "silenciosa", ["tarde"], [2, 3],
  "Un coche sube por la pista hacia la cabaña. Se para a mitad de la cuesta, con el motor en marcha. Nadie baja.\n\nCinco minutos después, da la vuelta y se va.",
  [O("Apuntar el color y la hora", ["bandera:apunto_coche_pista"], "«17:10. Turismo oscuro, pista de acceso. Se detiene cinco minutos. Retrocede.» Como un parte de verdad."),
   O("Salir al porche a que me vea", ["bandera:se_dejo_ver"], "Me quedo de pie en el porche, con los brazos cruzados. El coche se va justo entonces.")],
  peso=4, sonido="Motor lejos que no se acerca.", ambiente="La pista; un coche oscuro quieto.", tramo=MI)

C("m_tar_boletin", "radio", "Boletín del Gobierno Civil", "silenciosa", ["tarde"], [2, 3],
  "La radio corta la música para un boletín. Una voz de locutor de los de antes: «Se recomienda a los vecinos de la comarca no abandonar sus domicilios salvo causa justificada.»\n\nNo dice de qué.",
  [O("Esperar a que lo repitan", ["bandera:oyo_boletin"], "Lo repiten tres veces, palabra por palabra. Entre medias, una sardana."),
   O("Apagar", [], "«Causa justificada.» Miro alrededor, buscando una.")],
  peso=4, sonido="Sintonía, voz de locutor, sardana.", ambiente="La radio en la repisa.", tramo=MI)

C("m_tar_damas", "casa", "Damas", "confianza", ["tarde"], [2, 3],
  "Uno de los de dentro ha dibujado un tablero de damas en un cartón y usa garbanzos y alubias de fichas. Me ofrece la partida.\n\nHace días que nadie me ofrece nada.",
  [O("Jugar", ["medida:animo+1", "bandera:jugo_damas"], "Me gana tres veces. A la cuarta me deja ganar y los dos hacemos como que no."),
   O("Decir que tengo cosas que hacer", [], "Se pone a jugar solo, moviendo las dos fichas, en voz baja.")],
  condiciones=["dentro:alguien>=1"], peso=4, sonido="Garbanzos sobre cartón.", ambiente="La mesa; el tablero de cartón.", tramo=MI,
  matices=[M(["vecino:fred:dentro"], "Es Fred. Juega como en el cuartel: deprisa, riéndose, comiendo dos fichas de golpe y diciendo «¡Eso no vale!» cuando se las como yo.")])

C("m_tar_cubo", "exterior", "El cubo del manantial", "recursos", ["tarde"], [2, 3],
  "Subo al manantial con dos cubos. El agua sale fría, clara. Al llenar el segundo, veo en el fondo una cosa que brilla.\n\nUn anillo. De casado.",
  [O("Cogerlo", ["bandera:anillo_manantial"], "Por dentro tiene grabado: «R. y C., 1952». Me lo guardo. No sé por qué."),
   O("Volver a echarlo al agua", [], "Se hunde despacio, girando.")],
  peso=3, sonido="El agua; los cubos de zinc.", ambiente="El manantial entre helechos; el anillo en el fondo.", tramo=MI,
  nota="R. de Ramiro. Lo lee f_dia_viuda")

# ---------------------------------------------------------------------------------------------------- noche
C("m_noc_grieta_silba", "casa", "La grieta silba", "silenciosa", ["noche"], [2, 3, 4],
  "Con el viento de la noche, la grieta del cristal silba. Una nota fina, aguda, como alguien que sopla muy bajito por un hueco.\n\nCuando el viento para, el silbido sigue un poco más.",
  [O("Taparla con cera", ["bandera:grieta_cera"], "Paso una vela por la grieta. El silbido se calla. Al rato, otro, en otro sitio del cristal.",
     abre="f_mad_grieta", retraso=1),
   O("Escucharla", ["medida:animo-1"], "Me duermo con la nota en el oído. Sueño que alguien silba mi nombre.", abre="f_mad_grieta", retraso=1)],
  encadenada=True, sonido="Silbido agudo, intermitente.", ambiente="La ventana negra; la grieta.", tramo=MI)

C("m_noc_faros", "exterior", "Faros sin motor", "silenciosa", ["noche"], [2, 3],
  "Por la rendija de la puerta, unos faros barren el bosque, de izquierda a derecha, despacio. Como un coche que gira en la pista.\n\nNo se oye ningún motor.",
  [O("Mirar por la mirilla", ["bandera:vio_faros_mudos"], "Los faros se apagan justo cuando pego el ojo. Luego, nada."),
   O("Apagar el quinqué", [], "A oscuras, los faros pasan otra vez. Sin ruido. Luego no vuelven.")],
  peso=4, sonido="Silencio. Solo la luz.", ambiente="La rendija de la puerta; los troncos iluminados un segundo.", tramo=MI)

C("m_noc_vigila", "personaje", "No duerme", "confianza", ["noche"], [2, 3],
  "Uno de los de dentro no duerme. Está sentado en el catre, con la manta por los hombros, mirando la puerta.\n\nMe mira cuando lo miro.",
  [O("Preguntarle qué pasa", ["bandera:pregunto_insomne"], "«Nada. Que no me fío de dormir.» Al rato, más bajo: «Ni de ti.»"),
   O("Hacer guardia con él", ["medida:animo-1", "bandera:guardia_compartida"], "Pasamos la noche sentados, sin hablar. A las cinco se duerme sentado y yo le pongo la manta."),
   O("Hacer como que duermo", [], "Lo oigo levantarse dos veces y acercarse a la puerta. Ninguna la abre.")],
  condiciones=["dentro:alguien>=1"], peso=5, sonido="Respiración despierta.", ambiente="Cuartel a oscuras; una silueta sentada.", tramo=MI,
  matices=[M(["dentro:infectado>=1"], "No parpadea. Lo cuento: un minuto entero sin parpadear.")])

C("m_noc_perro_pared", "casa", "El perro gruñe a la pared", "silenciosa", ["noche"], [2, 3, 4],
  "El perro de Tomás se levanta de la estufa y se queda mirando la pared del norte. Gruñe bajito, con los dientes fuera.\n\nAl otro lado de esa pared está el monte. Y nada más.",
  [O("Salir con la linterna", ["recurso:pilas-1", "medida:exposicion+1"], "Detrás del cuartel, pisadas en la escarcha, recientes. Llegan hasta la pared y se van. No vuelven al bosque: se van hacia arriba.",
     condiciones=["recurso:pilas>=1"], abre="f_mad_perro", retraso=1),
   O("Acariciarlo hasta que se calme", [], "No se calma. Se tumba otra vez con el hocico apuntando a la pared, sin dormir.", abre="f_mad_perro", retraso=1)],
  encadenada=True, sonido="Gruñido grave, continuo.", ambiente="La estufa; el perro rígido mirando la pared.", tramo=MI)

C("m_noc_luz", "personaje", "La luz encendida", "dilema", ["noche"], [2, 3],
  "Uno de los de dentro quiere apagar el quinqué para dormir. Otro quiere dejarlo encendido toda la noche. Discuten en voz baja, muy rápido.\n\nLos dos me miran a mí.",
  [O("Dejarla encendida", ["bandera:luz_toda_noche", "recurso:comida-1"], "El que quería apagarla se tapa la cabeza con la manta. Por la mañana tiene los ojos rojos, como si no hubiera dormido nada."),
   O("Apagarla", ["bandera:apago_luz_noche"], "En la oscuridad, alguien suspira, muy hondo, como aliviado. No sé cuál de los dos.")],
  condiciones=["dentro:alguien>=2"], peso=5, sonido="Susurros rápidos; el siseo del quinqué.", ambiente="El quinqué en la mesa; dos caras a la luz.", tramo=MI,
  matices=[M(["dentro:infectado>=1"], "El que quiere apagarla no mira la llama. Ni una vez. Como quien no mira el sol.")],
  nota="Pista hacia p_pierna (la luz cálida) sin dar la pieza")

C("m_noc_disparos", "exterior", "Dos disparos", "silenciosa", ["noche"], [2, 3],
  "Desde el pueblo, un disparo de escopeta. Seco, rebotando en el valle. Al minuto, otro.\n\nDespués, los perros de todo Valdara ladrando a la vez. Después, nada.",
  [O("Llamar a Salcedo por radio", ["bandera:pregunto_disparos"], "«Lo hemos oído», dice, sin decir «cambio». «No salgas.» Corta."),
   O("Contar hasta que vuelva el silencio", [], "Llego a trescientos. El silencio vuelve antes que el sueño.")],
  peso=4, sonido="Disparo lejano; eco; perros.", ambiente="Oscuro; el valle adivinado.", tramo=MI)

C("m_noc_vela", "casa", "Una vela en el porche", "identidad", ["noche"], [2, 3],
  "Mi abuela ponía una vela en la ventana las noches de niebla, para los que estaban fuera.\n\nTengo una vela en el cajón.",
  [O("Ponerla en el porche", ["bandera:vela_porche", "medida:animo+1"], "La meto en un bote de cristal y la dejo en la barandilla. Desde dentro, la luz amarilla en la niebla parece otra casa.",
     abre="m_mad_vela", retraso=0),
   O("Guardarla para cuando haga falta", [], "Cuando haga falta. Como si eso no fuera ya.")],
  condiciones=["niebla>=2|dia==3"], peso=4, sonido="Cerilla; la llama pequeña.", ambiente="La barandilla; la vela en el bote; la niebla.", tramo=MI,
  nota="Cadena de la vela: m_noc_vela → m_mad_vela → f_man_cera")

C("m_noc_crujidos", "casa", "Dieciocho", "silenciosa", ["noche"], [2, 3],
  "Vuelvo a contar los crujidos de la cabaña al enfriarse, como la primera noche.\n\nDieciocho.",
  [O("Volver a contarlos", ["bandera:crujidos_de_mas"], "Dieciocho otra vez. El último no es de madera. Es como un nudillo, muy suave, en algún sitio del techo."),
   O("Dejarlo estar", [], "Uno más. La madera se mueve. Eso es todo.")],
  condiciones=["bandera:conto_crujidos"], peso=6, sonido="Crujidos; el último distinto.", ambiente="Oscuro; las vigas.", tramo=MI)

# ---------------------------------------------------------------------------------------------------- madrugada
C("m_mad_pomo", "casa", "El pomo", "silenciosa", ["madrugada"], [2, 3],
  "En el silencio, un ruido metálico pequeño. Miro hacia la puerta. El pomo está girando, despacio, hasta el tope.\n\nLa tranca aguanta. El pomo vuelve a su sitio, despacio también.",
  [O("No moverme", ["medida:animo-1", "bandera:vio_pomo"], "No vuelve a girar. Me quedo mirándolo hasta que la luz de la ventana lo pone gris."),
   O("Decir en voz alta «¿Quién es?»", ["bandera:pregunto_pomo"], "Nadie contesta. Pero los pasos, al irse, son de alguien que se va despacio, sin miedo a que le oigan.")],
  condiciones=[VELA, "dia>=2"], peso=4, sonido="El chasquido del pestillo; nada más.", ambiente="La puerta; el pomo de latón; la tranca.", tramo=MI)

C("m_mad_pasos", "exterior", "Pasos que paran", "silenciosa", ["madrugada"], [2, 3],
  "Pasos en el porche. Lentos, de madera vieja que cruje. Llegan justo delante de la puerta y se paran.\n\nNo llaman. Están ahí.",
  [O("Esperar a que se vayan", ["medida:animo-1"], "Se van al cabo de un rato largo, con el mismo paso. No bajan los escalones. No sé por dónde se van."),
   O("Acercarme a la mirilla", ["medida:exposicion+1", "bandera:mirilla_pasos"], "Por la mirilla, el porche vacío. La escarcha de las tablas tiene dos manchas oscuras, de pie, delante de la puerta.")],
  condiciones=[VELA, "dia>=2"], peso=4, sonido="Crujidos de porche; silencio largo.", ambiente="La puerta desde dentro; la mirilla.", tramo=MI)

C("m_mad_diario", "casa", "Las cuatro", "identidad", ["madrugada"], [2, 3],
  "A las cuatro enciendo el flexo y escribo en el diario. No sé qué. Lo que sea. Escribo para oír el lápiz.\n\nA las cinco leo lo escrito.",
  [O("Leerlo entero", ["bandera:leyo_diario_cuatro"], "Hay una frase que no recuerdo haber escrito, con mi letra: «No dejes que bajen la luz.»"),
   O("Arrancar la hoja sin leerla", ["bandera:arranco_hoja_cuatro"], "La quemo en la estufa. El papel se curva como si quisiera leerse a sí mismo.")],
  condiciones=[VELA], peso=4, sonido="El lápiz; la estufa.", ambiente="El flexo; el diario de hule negro.", tramo=MI,
  matices=[M(["bandera:daniel_no_fiable"], "La letra es mía. La frase, también. Lo que no es mío es la hora: el diario dice las tres y doce.")])

C("m_mad_olor", "casa", "Olor a carbón", "silenciosa", ["madrugada"], [2, 3],
  "Me despierta un olor: carbón húmedo, piedra recién partida, aire de túnel. Dentro del cuartel.\n\nLa estufa está encendida y no huele así.",
  [O("Buscar de dónde sale", ["bandera:busco_olor"], "Del suelo, de entre las tablas, junto a la puerta. Una franja blanca, finísima, que se deshace al tocarla."),
   O("Abrir un poco la ventana", ["medida:exposicion+1"], "Fuera huele igual. Peor. Cierro.")],
  condiciones=[VELA, "niebla>=2"], peso=4, sonido="Nada. El olfato despierto.", ambiente="Oscuro; la franja blanca junto a la puerta.", tramo=MI,
  nota="Pista hacia p_niebla sin dar la pieza")

C("m_mad_vela", "exterior", "La vela, apagada", "silenciosa", ["madrugada"], [2, 3, 4],
  "La vela del porche se ha apagado. Desde dentro se ve el bote, a oscuras, en la barandilla.\n\nNo hay viento.",
  [O("Salir a encenderla otra vez", ["medida:exposicion+1", "bandera:reencendio_vela"], "La cera está fría. En la cera, cinco marcas pequeñas en fila, como de dedos que han apretado.",
     abre="f_man_cera", retraso=1),
   O("Dejarla apagada", ["medida:animo-1"], "Por la ventana, el bote negro. Me parece que ya no hay otra casa en la niebla.")],
  encadenada=True, sonido="Nada.", ambiente="La barandilla; el bote oscuro.", tramo=MI)

# =============================================================================================================== END
# Del sábado por la noche al lunes 16 (el motor llega al día 5; el juego completo se cierra el lunes con los finales).
# Lo que se siente: presencias, pérdidas, decisiones sin vuelta. Lo que se sembró vuelve. Las cosas pequeñas del jueves
# (el polvo, la grieta, la vela, el perro) regresan cambiadas.

# ---------------------------------------------------------------------------------------------------- noche (sábado en adelante)
C("f_noc_mirilla_espalda", "puerta", "De espaldas", "silenciosa", ["noche"], [3, 4, 5],
  "Por la mirilla: alguien en el porche, de espaldas a la puerta. Quieto. Mirando el bosque.\n\nNo llama. No se va. Lleva ropa de pueblo, de domingo.",
  [O("Esperar", ["medida:animo-1", "bandera:espero_espalda"], "Una hora. Luego baja los escalones, despacio, y se mete entre los árboles sin volverse nunca."),
   O("Decirle algo a través de la puerta", ["medida:exposicion+1", "bandera:hablo_espalda"], "«¿Quiere algo?» Gira la cabeza un poco, solo un poco. Lo justo para que yo sepa que me ha oído.")],
  condiciones=["niebla>=2|dia>=4"], peso=5, sonido="Viento; nada más.", ambiente="La mirilla: un abrigo oscuro de espaldas, la niebla delante.", tramo=F)

C("f_noc_pierna_peor", "personaje", "Peor", "dilema", ["noche"], [3, 4, 5],
  "La pierna de uno de los de dentro ha empeorado. Lo sé porque ya no la esconde. La tiene estirada hacia la estufa, como quien la ofrece.\n\nNo se queja. Sonríe un poco cuando le miro.",
  [O("Darle mi manta y acercarlo al fuego", ["recurso:mantas-1", "recurso:lena-1", "bandera:acerco_al_fuego"], "La sonrisa se le va. Respira mejor. Por la mañana, la piel de la pierna está menos gris, o eso quiero ver.",
     condiciones=["recurso:mantas>=1", "recurso:lena>=1"]),
   O("Dormir con la linterna en la mano", ["bandera:linterna_en_mano"], "No duermo. Él tampoco. A las tres me pregunta, muy amable, si puedo apagar la linterna. No la apago."),
   O("Hacer como si no lo viera", ["medida:animo-1"], "Por la noche oigo un ruido como de arrastrar. Por la mañana su catre está más cerca del mío.")],
  condiciones=["dentro:etapa2>=1"], peso=7, sonido="La estufa; una respiración demasiado tranquila.", ambiente="El catre; la pierna gris a la luz roja.", tramo=F,
  nota="Pista hacia p_pierna (el calor la frena) sin dar la pieza")

C("f_noc_incendio", "exterior", "Valdara arde", "silenciosa", ["noche"], [3, 4, 5],
  "Desde el porche se ve un resplandor naranja en el valle. Valdara. No es una casa: son varias.\n\nNo se oyen sirenas. No hay sirenas que puedan llegar.",
  [O("Llamar por radio", ["bandera:llamo_incendio"], "Contesta una voz que no es la de Salcedo. «Recibido. No es asunto suyo. Siga con su servicio.»"),
   O("Mirarlo hasta que se apague", ["medida:animo-1", "bandera:vio_arder"], "Tarda tres horas. Por la mañana, sobre el valle, una nube marrón en lugar de niebla.")],
  peso=4, sonido="Nada. Lejos, algo que podría ser una campana.", ambiente="El valle negro; el resplandor naranja.", tramo=F)

C("f_noc_golpes_fred", "puerta", "El ritmo de Fred", "confianza", ["noche"], [3, 4, 5],
  "Llaman a la puerta: dos golpes, pausa, tres. El ritmo de Fred. El mismo con que llamó el miércoles.\n\nFred no está.",
  [O("Abrir", ["medida:exposicion+2", "bandera:abrio_ritmo_fred"], "No hay nadie en el porche. En la barandilla, la gorra de Fred, mojada de niebla. La meto dentro y la dejo junto a la estufa.",
     abre="f_man_gorra", retraso=1),
   O("Preguntar el santo y seña del cuartel", ["bandera:pregunto_sena"], "Silencio. Luego, otra vez: dos golpes, pausa, tres. Exactamente igual. Como una grabación."),
   O("No abrir", ["medida:animo-1"], "Llaman una tercera vez. La tercera, más despacio, como quien se cansa de esperar a alguien que sabe que está.")],
  condiciones=["!vecino:fred:dentro", "bandera:dejo_fuera_fred|bandera:fred_rechazado|vecino:fred:ido|bandera:fred_va_solo"], peso=8,
  sonido="Dos golpes, pausa, tres.", ambiente="La puerta; la tranca; la mirilla negra.", tramo=F,
  nota="Cadena de Fred: f_noc_golpes_fred → f_man_gorra")

C("f_noc_linterna", "casa", "Las pilas", "recursos", ["noche"], [4, 5],
  "La linterna parpadea. Se pone amarilla. Se pone naranja. Le doy golpes y vuelve, débil.\n\nSi se apaga, la noche entera es de la niebla.",
  [O("Cambiarle las pilas", ["recurso:pilas-1"], "Vuelve el blanco. Cuento las que quedan. Las vuelvo a contar.",
     condiciones=["recurso:pilas>=1"]),
   O("Dejarla apagada y fiarme del quinqué", ["bandera:sin_linterna"], "El quinqué no llega a las esquinas. Las esquinas, esta noche, se hacen más grandes.")],
  peso=5, sonido="El clic del interruptor; el zumbido débil.", ambiente="La linterna amarilla; la mano.", tramo=F)

C("f_noc_organo", "exterior", "El órgano", "silenciosa", ["noche"], [4, 5],
  "A medianoche, desde el valle, se oye un órgano. Una música de iglesia, larga, llena de notas bajas.\n\nLa iglesia de Valdara no tiene órgano. Tiene un armonio que no funciona desde el setenta y nueve.",
  [O("Salir al porche a escuchar", ["medida:exposicion+1", "bandera:oyo_organo"], "Dura lo que dura una misa. Al acabar, aplausos, muy pocos, como en la emisora. Luego, nada."),
   O("Cerrar los postigos", [], "Con los postigos cerrados se sigue oyendo. Más bajo. Más cerca.")],
  condiciones=["niebla>=2"], peso=3, sonido="Órgano lejano, notas graves.", ambiente="Porche; el valle negro.", tramo=F,
  matices=[M(["rasgo:radio_noche==verbena"], "Es el mismo pasodoble de la radio. Tocado muy despacio, como un funeral.")])

C("f_noc_odio_luz", "personaje", "Que la apague", "dilema", ["noche"], [4, 5],
  "El de dentro me pide que apague el quinqué. Por favor. Lo pide sin mirarlo, con la cara vuelta a la pared.\n\nLleva todo el día sin comer.",
  [O("No apagarlo", ["bandera:no_apago_por_el"], "Se queda de cara a la pared toda la noche. Hacia las tres, oigo que llora. O algo que suena como llorar."),
   O("Bajarla hasta casi nada", ["bandera:bajo_luz_por_el", "medida:exposicion+1"], "Suspira. Se da la vuelta. A la luz mínima, sus ojos brillan un poco, como los de un gato."),
   O("Pasar la noche fuera, en la torre", ["medida:exposicion+1", "bandera:noche_torre_sola"], "Subo con la manta. Desde arriba, la ventana del cuartel es un cuadrado rojo pequeño. A las cuatro se apaga.")],
  condiciones=["dentro:etapa2>=1"], peso=7, sonido="El siseo del quinqué; nada más.", ambiente="El quinqué; una espalda.", tramo=F)

# ---------------------------------------------------------------------------------------------------- madrugada
C("f_mad_suelo", "casa", "Golpes bajo el suelo", "silenciosa", ["madrugada"], [3, 4, 5],
  "Golpes. No en la puerta: abajo, debajo de la torre. Metálicos, espaciados, como alguien que da con un martillo en una tubería muy lejos.\n\nCuento los segundos entre uno y otro: doce.",
  [O("Bajar a la caseta del generador", ["medida:exposicion+1", "bandera:bajo_golpes"], "En la caseta los golpes se oyen más. Vienen del suelo de hormigón, de debajo de la placa que nunca he levantado."),
   O("Contar hasta que paren", ["bandera:conto_golpes"], "Paran a los doce minutos. Justo a los doce.")],
  condiciones=[VELA], peso=4, sonido="Golpes metálicos lejanos, cada doce segundos.", ambiente="Oscuro; el suelo.", tramo=F,
  nota="«Doce minutos»: eco de p_torre sin dar la pieza")

BARAJA.append({
    "id": "f_mad_dormido", "tipo": "personaje", "titulo": "Habla dormido", "tipoDecision": "silenciosa", "fases": ["madrugada"],
    "dias": [3, 4, 5], "condiciones": ["dentro:alguien>=1"], "peso": 5, "modificadores": [], "unaVez": True, "obligatoria": False,
    "soloEncadenada": False,
    "texto": "Uno de los de dentro habla en sueños. Murmullos sin sentido, luego, de golpe, una frase entera, muy clara.\n\nNo es su voz de siempre.",
    "matices": [],
    "opciones": [O("Escuchar", ["bandera:escucho_dormido"], "Repite la frase tres veces y se calla. Se da la vuelta. Ronca."),
                 O("Despertarle", ["medida:pueblo-1"], "Abre los ojos de golpe y me mira como si no supiera quién soy. Luego sí. «¿Qué?» No le digo nada.")],
    "presionSegundos": 0, "opcionPorDefecto": 0, "sonido": "Murmullo; una frase clara; ronquido.", "ambiente": "Cuartel a oscuras.",
    "alucinacion": False,
    "nota": "EVENTOS_3.md · end · f_mad_dormido. Variante de Pilar infectada: canon (GUION_MAESTRO §3, p_elegido: «un infectado que le llama Danielito»)",
    "variantes": [
        V(["vecino:matias:dentro&vecino:matias==infectado"], "Matías habla en sueños. Murmullos, y luego, muy claro, con voz de capataz: «Nos dijeron que no bajáramos.»\n\nUna y otra vez. Como si alguien se lo dijera a él y él lo repitiera."),
        V(["vecino:remedios:dentro&vecino:remedios==infectado"], "Remedios habla en sueños. «Anselmo, que te subo la cena. Anselmo. Que se enfría.»\n\nSe sienta en el catre, con los ojos cerrados, y estira los brazos como quien lleva una bandeja."),
        V(["vecino:pilar:dentro&vecino:pilar==infectado"], "Pilar habla en sueños, con una voz que no es la suya, más vieja, más cariñosa: «Danielito. Danielito, ven.»\n\nNadie me ha llamado así desde que murió mi abuelo.",
          opciones=[O("Escuchar", ["pieza:p_elegido", "bandera:oyo_danielito"], "«Danielito, que la plaza es tuya. Que ya lo he arreglado.» Se calla. Me quedo despierto hasta el alba."),
                    O("Taparme los oídos", ["medida:animo-1"], "La oigo igual. La oigo dentro.")])]})

C("f_mad_silencio", "casa", "Todo se para", "silenciosa", ["madrugada"], [3, 4, 5],
  "De golpe, todo se para. El generador. El viento. El tic de la estufa. Hasta mi reloj, juraría.\n\nUn silencio tan entero que oigo la sangre en los oídos.",
  [O("Contar", ["bandera:conto_silencio"], "Cuarenta segundos. Luego, todo vuelve a la vez, como si alguien hubiera soltado un botón."),
   O("Contener la respiración", ["medida:animo-1"], "No la suelto hasta que vuelve el ruido. Cuando vuelve, me doy cuenta de que no era el único que la contenía.")],
  condiciones=[VELA], peso=4, sonido="SILENCIO TOTAL durante cuarenta segundos.", ambiente="Oscuro.", tramo=F,
  nota="Pide al director de silencio un hueco largo")

C("f_mad_grieta", "casa", "El cristal", "silenciosa", ["madrugada"], [3, 4, 5],
  "Un chasquido seco. La grieta del cristal ha llegado al marco. El cristal aguanta, entero, partido en dos por una línea que brilla.\n\nAl otro lado de la línea, la noche parece un poco más cerca.",
  [O("Clavar una tabla por dentro", ["recurso:lena-1", "bandera:cristal_tablas"], "Ya no hay ventana en el cuartel. Solo la madera, y por las rendijas, a ratos, un hilo de aire frío."),
   O("Dejarlo", ["medida:animo-1"], "Duermo de cara a la ventana. Si se rompe, quiero verlo.")],
  encadenada=True, sonido="Chasquido de cristal; luego nada.", ambiente="La ventana partida; la línea brillante.", tramo=F)

C("f_mad_perro", "exterior", "El perro, en la puerta", "silenciosa", ["madrugada"], [3, 4, 5],
  "El perro de Tomás se levanta, va a la puerta y mueve el rabo. Gime bajito, contento, como cuando llega alguien conocido.\n\nFuera no se oye nada.",
  [O("Abrir una rendija", ["medida:exposicion+1", "bandera:abrio_al_perro"], "El perro sale disparado a la niebla. Lo oigo correr, ladrar dos veces, contento. Luego, nada. No vuelve."),
   O("Sujetarlo", ["bandera:sujeto_perro"], "Tiembla entero entre mis brazos. Sigue moviendo el rabo. Hasta el alba no deja de mirar la puerta.")],
  encadenada=True, sonido="Gemido alegre de perro; nada fuera.", ambiente="La puerta; el perro con el rabo moviéndose.", tramo=F,
  matices=[M(["vecino:tomas:ido|bandera:tomas_fuera"], "Así movía el rabo cuando llegaba Tomás. Exactamente así.")])

C("f_mad_cuenta", "exterior", "Alguien cuenta", "silenciosa", ["madrugada"], [4, 5],
  "Desde fuera, junto a la pared, una voz baja cuenta. «Uno. Dos. Tres.» Despacio. Como quien cuenta bultos.\n\nSe para en el número de los que estamos dentro. Luego empieza otra vez.",
  [O("Gritar que se vaya", ["medida:exposicion+1"], "La voz se calla. Al rato, más cerca de la puerta: «Uno.»"),
   O("No respirar", ["medida:animo-1", "bandera:oyo_contar"], "Cuenta hasta el alba. En voz baja. Sin equivocarse nunca.")],
  condiciones=[VELA, "niebla>=2"], peso=4, sonido="Una voz que cuenta, en susurro.", ambiente="Oscuro; la pared de troncos.", tramo=F,
  matices=[M(["ocupantes==0"], "Se para en el uno. Siempre en el uno.")])

C("f_mad_pulsador", "radio", "La luz del pulsador", "silenciosa", ["madrugada"], [4, 5],
  "En la emisora parpadea la luz roja del pulsador de llamada. Alguien quiere hablar por el canal.\n\nA las cuatro de la madrugada.",
  [O("Contestar", ["bandera:contesto_pulsador"], "Solo respiración. Larga. Luego, una voz de mujer, muy cerca del micrófono: «¿Sigue ahí?» Y se corta."),
   O("Desenchufar la emisora", ["bandera:desenchufo_emisora"], "La luz se apaga. La de la torre, no.")],
  condiciones=[VELA, "!bandera:torre_sin_corriente"], peso=4, sonido="El zumbido de la emisora; una respiración.", ambiente="La luz roja parpadeando en la oscuridad.", tramo=F)

C("f_mad_recuerdo", "casa", "La última noche", "identidad", ["madrugada"], [4, 5],
  "No duermo. Me pongo a recordar, por orden, todo lo que ha pasado desde el miércoles. No me sale por orden.\n\nMe sale el abuelo, que no tiene nada que ver.",
  [O("Dejarme ir con el recuerdo", ["medida:animo+1", "bandera:recuerda_abuelo"], "El abuelo enseñándome a hacer nudos en el porche de su casa. «Este no se suelta nunca.» Me quedo dormido haciendo el nudo con la sábana."),
   O("Apuntar todo lo que ha pasado", ["bandera:hizo_cronologia"], "Una página entera, por días. Al acabar, veo que me he saltado el viernes. No sé qué hice el viernes.")],
  condiciones=[VELA], peso=4, sonido="La estufa.", ambiente="Techo; la oscuridad; los ojos abiertos.", tramo=F,
  nota="Recuerdo del abuelo: depende de PASADO_DANIEL (propuesta sin aprobar)")

# ---------------------------------------------------------------------------------------------------- mañana (domingo y lunes)
C("f_man_huellas_cuatro", "exterior", "Manos y pies", "silenciosa", ["manana"], [4, 5],
  "En la escarcha alrededor del cuartel hay huellas. De manos y de pies, mezcladas, como de alguien que anda a cuatro patas.\n\nDan tres vueltas a la cabaña. Se paran bajo la ventana del cuartel.",
  [O("Seguirlas", ["medida:exposicion+1", "bandera:siguio_cuatro"], "Desde la ventana suben al monte, rectas, sin rodear ni una piedra. Me vuelvo a mitad de la cuesta."),
   O("Borrarlas antes de que las vean los de dentro", ["bandera:borro_cuatro"], "Las barro con la escoba de brezo. Tardo media hora. Nadie me pregunta qué hacía."),
   O("Contárselo a los de dentro", ["medida:pueblo-1", "bandera:conto_cuatro"], "Nadie dice nada. Uno se levanta y comprueba la tranca. Otro empieza a rezar.",
     condiciones=["dentro:alguien>=1"])],
  condiciones=["niebla>=2|bandera:noche_puerta_caza|bandera:noche_puerta_infectado"], peso=6, sonido="Escarcha que cruje.", ambiente="La escarcha blanca; las huellas grises.", tramo=F,
  matices=[M(["bandera:piso_nieve"], "Pasan por encima de las mías del jueves, que seguían ahí. Las pisan una por una, como si las midieran.")])

C("f_man_gorra", "casa", "La gorra", "identidad", ["manana"], [4, 5],
  "La gorra de Fred se ha secado junto a la estufa. Dentro del forro hay algo doblado: un papel de cuaderno, escrito a lápiz con la letra torcida de Fred.\n\nPone: «No me abras.»",
  [O("Guardarla en el cajón con la carta", ["bandera:guardo_gorra"], "Junto al sobre de Sofía. Las dos cosas que no he sabido devolver."),
   O("Quemarla", ["medida:animo-1", "bandera:quemo_gorra"], "Arde mal, como arde la lana. Huele a Fred.")],
  encadenada=True, sonido="La estufa.", ambiente="La gorra de Fred en la mano; el papel doblado.", tramo=F)

C("f_man_ultima_lata", "casa", "La última lata", "dilema", ["manana"], [4, 5],
  "Queda una lata. Melocotón en almíbar. La guardaba para algo, no sé para qué.\n\nPara esto, supongo.",
  [O("Abrirla y repartirla", ["recurso:comida-1", "medida:animo+1", "si(dentro:alguien>=1):medida:pueblo+1"], "Medio melocotón para cada uno. El almíbar, para el que tenga más frío. Nadie dice nada. Nadie deja ni una gota."),
   O("Guardarla", ["bandera:guardo_ultima_lata"], "La meto al fondo de la despensa, detrás de todo. Ahora hay algo que guardar.")],
  condiciones=["recurso:comida<=2"], peso=6, sonido="El abrelatas.", ambiente="La lata en la mesa; la etiqueta descolorida.", tramo=F)

C("f_man_camion", "personaje", "Un camión en el camino", "confianza", ["manana"], [4, 5],
  "Un camión militar sube por el camino y para delante del porche. Baja un sargento con una lista. Pregunta cuántos viven aquí.\n\nDetrás de él, en la caja del camión, hay gente sentada con mantas. No se les ve la cara.",
  [O("Decir la verdad", ["bandera:dijo_cuantos", "si(dentro:alguien>=1):testigo:t_echo_a_alguien"], "Lo apunta. «Volveremos a por ustedes.» No dice cuándo. No dice adónde."),
   O("Decir que vivo solo", ["bandera:mintio_sargento", "medida:pueblo+1"], "Me mira por encima de la lista, mira la ventana del cuartel, apunta algo. «Solo», repite. Y se va."),
   O("No abrir la puerta", ["bandera:no_abrio_sargento"], "Golpea dos veces con la culata. Espera. Se va. Desde la ventana veo que apunta la cabaña igual.")],
  condiciones=["dia>=4"], peso=6, sonido="Motor diésel; botas en la grava.", ambiente="Porche; el camión con lona; la lista.", tramo=F)

C("f_man_calendario", "casa", "Un día de más", "identidad", ["manana"], [4, 5],
  "Voy a tachar el día en el calendario de la pared, como cada mañana. Ya está tachado. Y el siguiente también.\n\nCon mi lápiz. Con mi aspa.",
  [O("Contar los días con los dedos", ["bandera:conto_dias"], "Miércoles, jueves, viernes, sábado… Me sale un día menos de los que hay tachados."),
   O("Arrancar la hoja", ["medida:animo-1", "bandera:arranco_calendario"], "Debajo, el mes que viene. En blanco. Me quedo mirándolo como a un hueco.")],
  peso=5, sonido="El lápiz.", ambiente="El calendario de una gasolinera con una rubia de los setenta.", tramo=F,
  matices=[M(["bandera:daniel_no_fiable"], "La letra del aspa es mía. Lo que no es mío es el lápiz: rojo. Yo no tengo lápiz rojo.")])

C("f_man_fecha_polvo", "exterior", "La fecha", "silenciosa", ["manana"], [4, 5],
  "En el capó de la furgoneta sigue la fecha que escribí con el dedo en el polvo del jueves: «12-XI».\n\nDebajo, en el polvo nuevo, alguien ha escrito otra, con letra torpe: «16-XI».",
  [O("Borrarlas las dos", ["bandera:borro_fechas"], "Con la manga. Queda una mancha limpia en forma de nada."),
   O("Dejarlas", ["medida:animo-1"], "El lunes 16. Mañana, o hoy, o cuando sea.")],
  condiciones=["bandera:fecha_en_polvo"], peso=7, sonido="Viento suave.", ambiente="El capó gris; las dos fechas.", tramo=F)

C("f_man_cera", "exterior", "Cera", "silenciosa", ["manana"], [3, 4, 5],
  "Por la mañana, en el bote de la vela, la cera tiene otra forma. Alguien la ha moldeado mientras estaba blanda: una figurita pequeña, de pie, sin cara.\n\nEstá vuelta hacia la puerta.",
  [O("Guardarla", ["bandera:guardo_figura_cera"], "Pesa menos que una cerilla. La meto en el bolsillo del pecho. Está templada."),
   O("Tirarla al monte", [], "La tiro tan lejos como puedo. No la oigo caer.")],
  encadenada=True, sonido="Nada.", ambiente="La barandilla; el bote; la figurita blanca.", tramo=F)

C("f_man_luz", "exterior", "Sin niebla", "identidad", ["manana"], [5],
  "El lunes amanece sin niebla. Por primera vez desde el miércoles se ve todo: el valle, Valdara, la carretera, la mina.\n\nSe ve tan claro que da miedo, como una habitación cuando encienden la luz de golpe.",
  [O("Subir a la torre a mirarlo todo", ["medida:animo+1", "bandera:vio_valle_limpio"], "Con los prismáticos: el pueblo, quieto. Ni humo. En la boca de la mina, gente pequeña, en fila, entrando."),
   O("Quedarme dentro", [], "Por la ventana entra un sol que no calienta.")],
  condiciones=["niebla<=2"], peso=5, sonido="Pájaros. Por primera vez en días.", ambiente="El valle limpio, frío, brillante.", tramo=F)

C("f_man_bolsa", "casa", "Una bolsa", "identidad", ["manana"], [5],
  "Sin decidirlo, me encuentro haciendo una bolsa: dos mudas, el diario, la linterna, la carta de Sofía, la foto.\n\nLa dejo junto a la puerta. No sé si es para irme o para que la encuentren.",
  [O("Dejarla junto a la puerta", ["bandera:preparo_bolsa"], "Pasa la mañana ahí. Cada vez que paso, la miro como a un perro que espera el paseo."),
   O("Deshacerla", ["bandera:deshizo_bolsa"], "Vuelvo a poner cada cosa en su sitio. Tardo mucho más en deshacerla que en hacerla.")],
  peso=5, sonido="Una cremallera.", ambiente="La bolsa de lona junto a la puerta.", tramo=F)

C("f_man_ultimo_cafe", "casa", "El último café", "cotidiana", ["manana"], [5],
  "Queda café para una cafetera. La pongo. El olor llena el cuartel como el jueves.\n\nEs raro lo que se parece una mañana a otra cuando todo lo demás ha cambiado.",
  [O("Tomarlo en el porche", ["medida:animo+1"], "Me quema la lengua. Me da igual."),
   O("Ofrecérselo a quien quede", ["medida:pueblo+1", "medida:animo+1"], "Lo bebemos en silencio, pasándonos la única taza buena.",
     condiciones=["dentro:alguien>=1"])],
  peso=4, sonido="La cafetera que borbotea.", ambiente="La cafetera italiana; el vapor.", tramo=F,
  matices=[M(["vecino:fred:dentro"], "Fred lo sopla como en el cuartel, con los ojos cerrados. «A esto me refería», dice. No sé a qué se refiere. Sí lo sé.")])

# ---------------------------------------------------------------------------------------------------- Valdara (domingo y lunes)
C("f_dia_mesas", "exterior", "Mesas puestas", "silenciosa", ["dia"], [4, 5],
  "Media Valdara está vacía. Las puertas abiertas. En una cocina, por la ventana, una mesa puesta para cuatro, con la sopa en los platos.\n\nLa sopa tiene nata. De días.",
  [O("Entrar", ["medida:exposicion+1", "bandera:entro_casa_vacia"], "Las sillas están retiradas como si se hubieran levantado todos a la vez. En el suelo, una servilleta y una dentadura."),
   O("Cerrar la puerta y seguir", ["bandera:cerro_puertas"], "Cierro esa. Y la de al lado. Y la otra. Me paso media mañana cerrando puertas de gente que no está.")],
  peso=5, sonido="Una puerta que golpea con el viento.", ambiente="Calle vacía; ventanas abiertas; una mesa puesta.", tramo=F)

C("f_dia_coche_linea", "exterior", "El coche de línea", "silenciosa", ["dia"], [4, 5],
  "Por la carretera baja el coche de línea. El de las siete, el que no llegaba. Viene a mediodía, despacio, con las cortinillas echadas.\n\nNo para. No lleva conductor que yo vea.",
  [O("Correr detrás", ["medida:exposicion+1", "bandera:corrio_coche_linea"], "Lo alcanzo en la curva. Golpeo la puerta. Una cortinilla se mueve un dedo. Sigue."),
   O("Quedarme mirando", [], "Se pierde hacia el puente cortado. No se oye que pare.")],
  peso=4, sonido="Motor de autobús viejo, lento.", ambiente="La carretera; el autocar con las cortinillas echadas.", tramo=F,
  matices=[M(["bandera:pilar_espera|bandera:viaja_pilar"], "Pilar llevaba días esperando este coche. Pienso en ella, en la parada, con la maleta, hace tres días. Ojalá no lo esté viendo.")])

C("f_dia_censo", "personaje", "El censo", "confianza", ["dia"], [4, 5],
  "Dos soldados y un hombre de paisano van casa por casa con una carpeta. Me paran en la plaza.\n\n«Nombre. Domicilio. Si convive con alguien. Si alguien de su domicilio presenta lesiones en las extremidades inferiores.»",
  [O("Contestar todo", ["bandera:contesto_censo", "si(dentro:etapa2>=1):testigo:t_echo_a_alguien"], "El de paisano apunta «torre» al lado de mi nombre y subraya dos veces."),
   O("Mentir sobre los de dentro", ["bandera:mintio_censo", "medida:pueblo+1"], "«Nadie.» El de paisano ni levanta la vista. «Nadie», repite, apuntando."),
   O("Preguntar para qué es", ["bandera:pregunto_censo"], "«Para que nadie se quede atrás», dice el de paisano, con una sonrisa que no le sube a los ojos.")],
  peso=6, sonido="Botas; papel; la plaza en silencio.", ambiente="Soportales; la carpeta de anillas.", tramo=F,
  matices=[M(["bandera:trato_gobierno"], "El de paisano me trata de usted y me llama por mi apellido. Mara Ríos le ha hablado de mí.")])

C("f_dia_cordon_nino", "exterior", "Un niño al otro lado", "dilema", ["dia"], [4, 5],
  "Al otro lado de la cinta del cordón, un niño de seis o siete años me señala algo en el suelo, de este lado. Un coche de juguete, de metal, azul.\n\nLos soldados miran hacia otra parte.",
  [O("Pasárselo por debajo de la cinta", ["medida:exposicion+1", "bandera:paso_juguete"], "Lo coge sin rozarme. Me mira con unos ojos muy serios. Detrás de él, una mujer lo coge del brazo y se lo lleva sin mirarme."),
   O("Dejarlo", [], "El niño se queda mirando el coche hasta que un soldado lo aparta con el fusil, sin violencia, como a una oveja.")],
  peso=5, sonido="Viento en la cinta de plástico.", ambiente="La cinta roja y blanca; el niño; el coche azul.", tramo=F)

C("f_dia_quema_animales", "exterior", "La era, otra vez", "silenciosa", ["dia"], [4, 5],
  "En la era ya no queman colchones. Queman animales: perros, gallinas, un mulo. Amontonados con cal viva.\n\nUno de los perros tiene un collar con chapita.",
  [O("Leer la chapita", ["medida:exposicion+1", "bandera:leyo_chapita"], "«Canelo. Casa de Tomás.» El nombre del perro de Tomás no era Canelo. O sí."),
   O("Darme la vuelta", [], "El olor me sigue hasta la cabaña. Me lo noto en la ropa por la noche.")],
  condiciones=["bandera:vio_humo_pueblo|carta:m_dia_hoguera"], peso=6, sonido="Fuego; nadie habla.", ambiente="La era; humo blanco de cal; formas amontonadas.", tramo=F,
  nota="Final de la cadena de la hoguera")

C("f_dia_elena_fuma", "personaje", "Elena fuma", "confianza", ["dia"], [4, 5],
  "Elena sale del dispensario y se sienta en el escalón. Enciende un cigarro con las manos temblando. No me ve hasta que me siento a su lado.\n\nNo dice nada. Yo tampoco.",
  [O("Quedarme callado con ella", ["medida:elena+1", "bandera:silencio_elena"], "Fuma el cigarro entero. Al acabar, me pone la mano en la rodilla un segundo y se levanta. Ni una palabra. No hacía falta."),
   O("Preguntarle cuántos quedan", ["bandera:pregunto_elena_cuantos"], "Levanta tres dedos. Luego dobla uno. Luego tira el cigarro y entra.")],
  condiciones=["!bandera:elena_cerro_consulta", "medida:elena>=1|bandera:elena_aliada"], peso=6, sonido="El mechero; el silencio del pueblo.", ambiente="El escalón del dispensario; el humo.", tramo=F)

C("f_dia_ultima_ronda", "exterior", "La última ronda", "cotidiana", ["dia"], [4, 5],
  "El dueño del bar ha abierto con la persiana a medias. Dentro hay cuatro hombres y una botella de orujo. Me ve en la puerta.\n\n«Pasa, el de la torre. Invita la casa. Por si acaso.»",
  [O("Entrar y beber", ["medida:animo+1", "medida:pueblo+1", "bandera:ultima_ronda"], "Brindamos sin decir por qué. Uno empieza a cantar una jota y se para a la mitad. Nadie la termina."),
   O("Dar las gracias y seguir", [], "«Tú te lo pierdes», dice. Baja la persiana del todo.")],
  peso=5, sonido="Vasos; una jota a medias.", ambiente="Bar en penumbra; persiana a media altura.", tramo=F,
  matices=[M(["bandera:ayudo_bar"], "«El que me ayudó con los cristales», le dice a los otros. Me sirve el primero y el más lleno.")])

C("f_dia_viuda", "personaje", "La viuda de Ramiro", "identidad", ["dia"], [4, 5],
  "La mujer del cartel de Ramiro barre su portal. Me ve y se para. Mira mi mano.\n\nLleva un anillo de casada. Uno solo.",
  [O("Devolverle el anillo del manantial", ["bandera:devolvio_anillo", "medida:pueblo+1"], "Lo coge con dos dedos. Lee la inscripción por dentro. Se lo pone en el mismo dedo, encima del suyo. «Gracias», dice. Y entra sin cerrar la puerta.",
     condiciones=["bandera:anillo_manantial"]),
   O("Darle el pésame", ["medida:pueblo+1"], "«Todavía no está muerto», dice. Y sigue barriendo, más fuerte."),
   O("Seguir", [], "Barre detrás de mí, como si borrara mis pasos.")],
  condiciones=["bandera:cartel_ramiro|bandera:pregunto_ramiro|bandera:anillo_manantial|bandera:salvo_manta"], peso=6,
  sonido="La escoba.", ambiente="Portal; la mujer de luto; el anillo.", tramo=F)

C("f_dia_guante", "exterior", "El guante rojo", "silenciosa", ["dia"], [4, 5],
  "En el tablón de la iglesia hay un guante pequeño de lana roja, clavado con una chincheta. Debajo: «¿De quién es? Preguntar en la casa del cura.»\n\nEs igual que el de la zarza del camino.",
  [O("Ir a la casa del cura", ["bandera:fue_casa_cura"], "Abre una mujer mayor. «Ya no hace falta», dice antes de que hable. «Ya apareció.» No dice quién. No dice cómo."),
   O("Dejarlo", [], "El guante se mueve con el viento, como si saludara.")],
  condiciones=["bandera:busco_r12"], peso=8, sonido="Viento; la chincheta que vibra.", ambiente="El tablón de anuncios; el guante rojo.", tramo=F)

C("f_dia_conforme", "exterior", "CONFORME", "identidad", ["dia"], [4, 5],
  "En la puerta de la casa de mi abuelo, alguien ha escrito con cal, en mayúsculas torcidas: «CONFORME».\n\nLa palabra le ocupa toda la puerta.",
  [O("Borrarla", ["bandera:borro_conforme"], "Con el agua de la fuente y la manga. La cal no sale del todo. Se queda una sombra blanca."),
   O("Preguntar a la vecina quién fue", ["bandera:pregunto_conforme"], "«Los de aquí no», dice, sin abrir más que una rendija. «Los de aquí sabemos leer.»")],
  peso=5, sonido="Calle vacía.", ambiente="La puerta de la casa del abuelo; la cal chorreando.", tramo=F,
  matices=[M(["bandera:sabe_p_firma"], "Ventilación conforme. Lo que firmó en el setenta y nueve. Alguien más lo sabe. Alguien quiere que yo sepa que lo sabe.")],
  nota="Eco de p_firma; no da la pieza")

C("f_dia_rebato", "exterior", "A rebato", "silenciosa", ["dia"], [5],
  "Las campanas tocan a rebato. Rápido, desordenado, como cuando hay fuego. La gente sale a la plaza y mira a todas partes.\n\nNo hay fuego. No hay nada.",
  [O("Subir a la torre de la iglesia", ["medida:exposicion+1", "bandera:subio_rebato"], "Arriba hay un crío de doce años tocando como un loco, llorando. «Para que se vayan», dice. No sé quiénes."),
   O("Esperar en la plaza", [], "Paran de golpe. Nadie vuelve a casa enseguida.")],
  peso=5, sonido="Campanas a rebato.", ambiente="La plaza llena de gente mirando al cielo.", tramo=F)

C("f_dia_curva", "exterior", "Desde la curva", "identidad", ["dia"], [5],
  "Paro la furgoneta en la curva desde donde se ve todo Valdara. Me bajo. Me quedo mirando.\n\nEl lunes que llegué, el pueblo me pareció feo.",
  [O("Mirar hasta memorizarlo", ["medida:animo+1", "bandera:memorizo_valdara"], "La iglesia, la plaza, el bar, la tienda, el tejado de mi abuelo. Lo repaso dos veces, como quien estudia."),
   O("Seguir sin mirar", [], "No miro. Ya lo veré cuando cierre los ojos.")],
  peso=4, sonido="Viento; un perro.", ambiente="La curva; el pueblo entero abajo.", tramo=F)

# ---------------------------------------------------------------------------------------------------- tarde (domingo y lunes)
C("f_tar_alambre", "exterior", "El alambre", "confianza", ["tarde"], [3, 4, 5],
  "La llave del manantial vuelve a estar cerrada. El mismo alambre, más vueltas. Y, colgada del alambre, una medalla de la Virgen del Carmen.\n\nLa de los mineros.",
  [O("Quitar el alambre y la medalla", ["bandera:quito_medalla", "medida:exposicion+1"], "Abro. Me guardo la medalla. Esa noche, el agua sale clara y fría y sabe a hierro."),
   O("Dejarlo cerrado", ["recurso:lena-1"], "Si alguien quiere que el agua no baje, tendrá sus razones. Vuelvo a fundir escarcha.")],
  encadenada=True, sonido="El agua quieta.", ambiente="El manantial; el alambre; la medalla.", tramo=F)

C("f_tar_despedida", "casa", "Por si acaso", "identidad", ["tarde"], [4, 5],
  "Saco una hoja del parte y empiezo a escribir. No un parte: lo que ha pasado de verdad, para quien suba a relevarme. Por si acaso.\n\nMe sale una página. Me sale otra.",
  [O("Dejarla en el cajón de la emisora", ["bandera:escribio_relevo"], "La doblo en tres y la meto debajo del manual de la emisora. Quien lo abra, la encontrará."),
   O("Romperla", ["medida:animo-1"], "No sé contarlo sin que parezca que estoy loco. La rompo en trozos muy pequeños.")],
  peso=5, sonido="El lápiz; la estufa.", ambiente="La mesa de la emisora; las hojas del parte.", tramo=F,
  matices=[M(["bandera:hizo_cronologia"], "Copio la cronología de la madrugada. Sigue faltando el viernes. Pongo «viernes: ?» y sigo.")])

C("f_tar_silla", "casa", "La silla", "recursos", ["tarde"], [4, 5],
  "Ya no queda leña. Queda la mesa, dos sillas, el banco del porche y las tablas de la leñera.\n\nLa silla de la cocina es la que cojea.",
  [O("Romper la silla", ["recurso:lena+1", "bandera:quemo_silla"], "Se rompe con un ruido de hueso. Arde muy bien. Ahora cenamos de pie."),
   O("Aguantar el frío", ["medida:animo-1", "medida:exposicion+1"], "Nos ponemos toda la ropa encima, uno al lado de otro, como animales.")],
  condiciones=["recurso:lena<=0"], peso=7, sonido="Madera que se rompe.", ambiente="La cocina; la silla patas arriba.", tramo=F)

C("f_tar_luz_torre", "exterior", "La luz roja", "silenciosa", ["tarde"], [3, 4, 5],
  "La luz roja de la torre, la que avisa a los aviones, parpadea fuera de su ritmo. Tres rápidas, una larga. Tres rápidas, una larga.\n\nNunca ha hecho eso.",
  [O("Apuntar el ritmo", ["bandera:apunto_ritmo_torre"], "Lo apunto con rayas y puntos. Cuando lo leo, me doy cuenta de que es el mismo ritmo que los pitidos de la radio."),
   O("Subir a mirar la caja", ["medida:exposicion+1", "bandera:subio_caja_luz"], "La caja está precintada. El precinto es nuevo, con el sello de una empresa que no conozco: un triángulo dentro de un círculo.")],
  condiciones=["!bandera:torre_sin_corriente"], peso=5, sonido="El zumbido de la torre.", ambiente="La torre; la luz roja contra el gris.", tramo=F,
  nota="El triángulo dentro de un círculo: logotipo de Vértice; eco de p_torre sin dar la pieza")

C("f_tar_sol", "exterior", "El último rato de sol", "cotidiana", ["tarde"], [4, 5],
  "Entre dos nieblas, media hora de sol. Me siento en el banco del porche con los ojos cerrados y la cara levantada.\n\nCalienta. Calienta de verdad.",
  [O("Quedarme hasta que se vaya", ["medida:animo+1"], "Cuando se va, la piel de la cara me sigue caliente un rato. Lo guardo, como el melocotón."),
   O("Llamar a los de dentro", ["medida:pueblo+1", "medida:animo+1"], "Salen uno a uno, guiñando los ojos. Nos quedamos los cuatro en el banco, sin hablar, como viejos en una plaza.",
     condiciones=["dentro:alguien>=1"])],
  condiciones=["niebla<=3"], peso=4, sonido="Pájaros; el banco que cruje.", ambiente="El porche; un sol pálido.", tramo=F)

C("f_tar_fotos", "casa", "Las fotos", "identidad", ["tarde"], [4, 5],
  "En el fondo de la mochila, las fotos que traje. Mi madre en la playa de Gijón. Sofía en el portal. Yo con el abuelo, de crío, delante de una torre que no reconozco.\n\nLa estufa está encendida.",
  [O("Quemarlas", ["medida:animo-1", "bandera:quemo_fotos"], "Las echo de una en una. La del abuelo tarda más en arder."),
   O("Clavarlas en la pared del cuartel", ["medida:animo+1", "bandera:fotos_pared"], "Tres chinchetas. Ahora alguien me mira desde la pared mientras ceno."),
   O("Mirar la torre de la foto", ["bandera:miro_torre_foto"], "Es esta torre. Con otra pintura, sin la antena nueva. Yo tendría cinco años.")],
  condiciones=["!bandera:rompio_foto"], peso=5, sonido="La estufa.", ambiente="Tres fotos en la mano, con las esquinas dobladas.", tramo=F,
  nota="La foto con el abuelo delante de la torre depende de PASADO_DANIEL (propuesta sin aprobar); se cruza con tar_vaho de EVENTOS_2")

C("f_tar_radio_muda", "radio", "Nadie contesta", "silenciosa", ["tarde"], [5],
  "Llamo a Salcedo por la emisora a la hora de siempre. No contesta. Llamo al canal del turno de noche. No contesta.\n\nPruebo todos los canales. En todos, el mismo soplido de nada.",
  [O("Seguir llamando cada media hora", ["bandera:llamo_todos_canales"], "A las ocho, por fin, un clic, como alguien que aprieta el botón para hablar. No habla. Suelta."),
   O("Dejar el micro colgado", ["medida:animo-1"], "Lo cuelgo en su gancho. Por primera vez desde que llegué, no tengo a quién dar parte.")],
  peso=5, sonido="Estática uniforme.", ambiente="La emisora; el micro en la mano.", tramo=F,
  matices=[M(["bandera:conto_salcedo"], "Salcedo siempre contestaba al segundo intento. Siempre. Le dejo dicho al vacío lo que no le dije en persona.")])

C("f_tar_camiones_bajan", "exterior", "Los camiones bajan", "silenciosa", ["tarde"], [5],
  "Por la carretera del valle bajan camiones militares en fila, con las luces encendidas aunque es de día. Doce. Los cuento.\n\nNinguno sube.",
  [O("Contarlos otra vez con los prismáticos", ["bandera:conto_camiones_bajan"], "En la caja del último, alguien me mira. Levanta la mano. No sé si saluda o si pide algo."),
   O("Darles la espalda", [], "El ruido tarda mucho en irse del valle.")],
  peso=4, sonido="Motores en fila, lejos.", ambiente="La carretera del valle; la fila de faros.", tramo=F)

# ---------------------------------------------------------------------------------------------- familias del viaje
FAMILIAS = [
    {"id": "e_via_vacas", "variantes": ["e_via_vacas"], "momentos": ["ida", "vuelta"], "dias": [1, 2], "probabilidad": 0.14, "unaVezPartida": True, "sonido": "bulto"},
    {"id": "e_via_piedras", "variantes": ["e_via_piedras"], "momentos": ["ida"], "dias": [1], "probabilidad": 0.2, "unaVezPartida": True, "sonido": "bulto"},
    {"id": "e_via_autostop", "variantes": ["e_via_autostop"], "momentos": ["ida"], "dias": [1], "probabilidad": 0.18, "unaVezPartida": True, "sonido": "voz"},
    {"id": "m_via_mujer_maleta", "variantes": ["m_via_mujer_maleta"], "momentos": ["vuelta"], "dias": [2, 3], "probabilidad": 0.12, "unaVezPartida": True, "sonido": "voz"},
    {"id": "m_via_corzo_abierto", "variantes": ["m_via_corzo_abierto"], "momentos": ["ida", "vuelta"], "dias": [2, 3], "probabilidad": 0.12, "unaVezPartida": True, "sonido": "bulto"},
    {"id": "m_via_niebla_parada", "variantes": ["m_via_niebla_parada"], "momentos": ["ida", "vuelta"], "dias": [2, 3], "condiciones": ["niebla>=2"], "probabilidad": 0.15,
     "porNiebla": 0.05, "unaVezPartida": True, "sonido": "bulto"},
]

TRAMOS = [("e_", "early", "Early: el jueves, después de la explosión y antes de que nada se tuerza"),
          ("m_", "mid", "Mid: viernes y sábado; el pueblo se degrada y la confianza se rompe"),
          ("f_", "end", "End: del sábado por la noche al lunes 16; presencias, pérdidas, decisiones sin vuelta")]


def main():
    hechas = []
    for c in BARAJA:
        c.pop("tramo_n", None)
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
    print(len(hechas), "cartas;", len(FAMILIAS), "familias del viaje")
    print(escribir_guion())


CABECERA = """# EVENTOS 3 — el arco en tres tramos

> Hilo **eventos-2** (coordinador-diseñador), 2/12/2026. Encargo de Josemi: «invéntate eventos para el early game, el mid game y el end game, muchísimos y de gran calidad».
> Generado por `tools/eventos/eventos3.py` (fuente única: no se edita a mano). Sigue a `EVENTOS_2.md` (68 eventos del hilo «eventos») sin repetirlos.
> Contrato `IEstadoPartida` sin tocar; ritmo de `_motor.json` sin tocar (2 mañana · 2 Valdara · 2 tarde · 1 noche · 1 madrugada).

## 1. El arco

| Tramo | Días | Lo que siente el jugador | Lo que está prohibido |
|---|---|---|---|
| **Early** | jueves 12 (día 1), algún evento hasta el viernes | Rutina, naturaleza, el polvo de la explosión, frío, un pueblo que se lame las heridas. Pequeñas rarezas sin significado todavía: hormigas en noviembre, una grieta en el cristal, aire tibio que sale del suelo. | Ni un infectado ni sus señales (pierna, respiración, luz). Lo raro es del monte y de la mina, no de las personas. |
| **Mid** | viernes y sábado (días 2–3) | El pueblo se degrada, la confianza se rompe, aparecen rastros. Lo raro ya es de las personas: falta comida, una venda tendida, alguien que no duerme. Siempre de lejos, a medias, contado por otros. | Sustos baratos. Nada salta; todo se queda quieto demasiado rato. |
| **End** | sábado noche → lunes 16 (días 3–5 del motor; el juego completo cierra el lunes con los finales) | Presencias, pérdidas, decisiones sin vuelta. Lo pequeño del jueves vuelve cambiado: la fecha en el polvo, la grieta que llega al marco, la vela, el perro, la gorra de Fred. | Explicar el misterio: las piezas solo se dan donde el canon lo permite (aquí, solo `p_elegido` por el camino «Danielito»). |

**Días 6–7.** El motor llega al día 5 (lunes 16), que es donde el juego completo se cierra con los finales. No se amplía: el end vive en sábado noche, domingo y lunes.

## 2. Cadenas (se abren días después)

- **El cristal:** `e_man_grieta` (jueves) → `m_man_grieta_crece` (+1 día) → `m_noc_grieta_silba` (esa noche) → `f_mad_grieta` (+1 día).
- **La hoguera:** `m_man_humo` → `m_dia_hoguera` (esa mañana) → `f_dia_quema_animales` (domingo/lunes; la manta de la vieja enlaza con el entierro y la viuda).
- **El perro de Tomás:** `m_man_perro_solo` → `m_noc_perro_pared` (esa noche) → `f_mad_perro` (+1 día).
- **La vela:** `m_noc_vela` → `m_mad_vela` (esa madrugada) → `f_man_cera` (+1 día).
- **El agua:** `m_man_agua_cortada` → `f_tar_alambre` (+1 día).
- **El mozo:** `e_via_autostop` (viaje del jueves) → `m_dia_mozo_papel` (+1 día).
- **Fred:** `f_noc_golpes_fred` → `f_man_gorra` (+1 día).
- **Memoria sin cadena explícita** (se sembró una bandera y otra carta la lee días después): `fecha_en_polvo` → `f_man_fecha_polvo`; `conto_crujidos` → `m_noc_crujidos`; `piso_nieve` → matiz de `f_man_huellas_cuatro`; `busco_r12` → `f_dia_guante`; `anillo_manantial` / `cartel_ramiro` / `salvo_manta` → `f_dia_viuda`; `ayudo_bar` → matiz de `f_dia_ultima_ronda`.

## 3. Lo que depende de propuestas sin aprobar

- `f_mad_recuerdo` y `f_tar_fotos` (el abuelo, la foto delante de la torre): `PASADO_DANIEL`.
- `f_mad_dormido`, variante de Pilar infectada: da `p_elegido` por el camino canon «un infectado que le llama Danielito» (GUION_MAESTRO). Canon aprobado, pero conviene que Josemi lo vea: es la única pieza que da esta baraja.

## 4. Los eventos
"""

GRUPOS = [("man", "Mañana (cabaña)"), ("via", "Viaje (la furgoneta, en el negro)"), ("dia", "Día (Valdara)"),
          ("tar", "Tarde (cabaña)"), ("noc", "Noche"), ("mad", "Madrugada")]


def markdown():
    out = [CABECERA]
    for pre, tramo, titulo in TRAMOS:
        out.append("\n## " + titulo + "\n")
        for g, gt in GRUPOS:
            cs = [c for c in BARAJA if c["id"].startswith(pre + g + "_")]
            if not cs:
                continue
            out.append("\n### " + gt + " (" + str(len(cs)) + ")\n")
            for c in cs:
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
                        ef += " · abre `" + o["abre"] + "`" + (" al día siguiente" if o["retraso"] == 1 else " ese mismo día")
                    out.append("| «%s» | %s | %s |" % (o["texto"], ef, (o["resultado"] or "").replace("\n", " ")))
                extra = c["nota"].split(" · " + c["id"], 1)[-1].lstrip(". ")
                if extra:
                    out.append("\n_Nota:_ " + extra + "\n")
    out.append("\n## 5. Familias nuevas del viaje (`Cabana/cabana.json`)\n\n| Familia | Cuándo | Probabilidad | Señal |\n|---|---|---|---|")
    for f in FAMILIAS:
        out.append("| `%s` | %s · días %s | %s | %s |" % (f["id"], ", ".join(f["momentos"]), ", ".join(map(str, f["dias"])),
                                                    ("%g" % f["probabilidad"]) + (" (+%g por niebla)" % f["porNiebla"] if f.get("porNiebla") else ""), f["sonido"]))
    return "\n".join(out) + "\n"


def escribir_guion():
    ruta = os.path.join(RAIZ, "docs", "coordinacion", "guion", "EVENTOS_3.md")
    with open(ruta, "w", encoding="utf-8") as f:
        f.write(markdown())
    return ruta


if __name__ == "__main__":
    main()
