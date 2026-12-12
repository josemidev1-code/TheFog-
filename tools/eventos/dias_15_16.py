#!/usr/bin/env python3
"""
THE FOG — domingo 15 y lunes 16: las anclas de los dos últimos días (coordinador, 4/12/2026).

Encargo de Josemi: «sigue preparando diálogos y eventos… analiza todo el juego en profundidad y hazle todas las mejoras
que puedas». El análisis (simulador) decía que 18 de los 20 finales eran inalcanzables: nadie ponía final_purga,
final_cuarentena, final_se_van, daniel_infectado ni las muertes de Elena, Fred y Salcedo. DIAS.md dejaba el domingo y
el lunes «en esquema; se diseñan en la versión 2». Esto es esa versión 2.

Fuente única: escribe las cartas en Assets/Resources/Cartas/<id>.json y el guion en
docs/coordinacion/guion/DIAS_15_16.md.

    python3 tools/eventos/dias_15_16.py

TODO LO DE AQUÍ ES PROPUESTA PENDIENTE DE APROBAR POR JOSEMI, sobre todo: que Julián es la voz del turno de noche y
está bajo la torre (d15_trampilla); cómo mueren Elena, Fred y Salcedo; y las condiciones de cada opción de la palanca.
"""
import json
import os

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
CARTAS = os.path.join(RAIZ, "Assets", "Resources", "Cartas")


def O(texto, efectos=(), resultado="", condiciones=(), abre="", retraso=0, visible=(), variantes=()):
    o = {"texto": texto, "condiciones": list(condiciones), "efectos": list(efectos), "resultado": resultado,
         "abre": abre, "retraso": retraso}
    if visible:
        o["visibleSi"] = list(visible)
    if variantes:
        o["variantes"] = list(variantes)
    return o


def OV(condiciones, resultado, efectos=(), texto=None, sustituye=False):
    v = {"condiciones": list(condiciones), "resultado": resultado, "efectos": list(efectos), "sustituyeEfectos": sustituye,
         "abre": "", "retraso": 0}
    if texto:
        v["texto"] = texto
    return v


def M(condiciones, texto):
    return {"condiciones": list(condiciones), "texto": texto}


def V(condiciones, texto, opciones=None, matices=(), titulo=None, por_defecto=None):
    v = {"condiciones": list(condiciones), "texto": texto, "matices": list(matices)}
    if titulo:
        v["titulo"] = titulo
    if opciones:
        v["opciones"] = opciones
        v["opcionPorDefecto"] = por_defecto if por_defecto is not None else len(opciones) - 1
    return v


BARAJA = []


def C(id, tipo, titulo, decision, fases, dias, texto, opciones, condiciones=(), peso=0, matices=(), sonido="",
      ambiente="", nota="", encadenada=False, obligatoria=False, variantes=(), presion=0, por_defecto=None, dia_txt=""):
    BARAJA.append({
        "id": id, "tipo": tipo, "titulo": titulo, "tipoDecision": decision, "fases": list(fases), "dias": list(dias),
        "condiciones": list(condiciones), "peso": 0 if (encadenada or obligatoria) else peso, "modificadores": [],
        "unaVez": True, "obligatoria": obligatoria, "soloEncadenada": encadenada, "texto": texto,
        "matices": list(matices), "opciones": opciones, "presionSegundos": presion,
        "opcionPorDefecto": por_defecto if por_defecto is not None else len(opciones) - 1,
        "sonido": sonido, "ambiente": ambiente, "alucinacion": False,
        "nota": "DIAS_15_16.md · " + dia_txt + " · " + id + ". PROPUESTA pendiente de aprobar." + (" " + nota if nota else ""),
        "variantes": list(variantes)})


D15 = "domingo 15"
D16 = "lunes 16"
FRED_VIVO = ["!vecino:fred:ido", "!bandera:fred_muerto"]

# ======================================================================================================== DOMINGO 15
# «Precio». Todos le ponen precio a algo: Varela a lo del abuelo, Mara a la torre, el pueblo a la salida, Fred a su
# hijo, Elena a la luz. Lo que el jugador debe sentir: que mañana a las diez se acaba el plazo y que cada uno de los que
# hoy le piden algo va a estar esa noche al pie de la torre.

C("d15_varela", "personaje", "El coche limpio", "identidad", ["manana", "dia"], [4],
  "Domingo. Un coche gris en el claro, limpio hasta los tapacubos. Aquí no sube nadie con un coche limpio.\n\n"
  "El hombre espera de pie junto al pozo, con el abrigo abrochado y un sobre en la mano. «Usted es el nieto de Manuel. Soy Varela.» "
  "No me da la mano: mira la bombilla del porche, encendida a pleno día. «Su abuelo se llevaba trabajo a casa. Yo no reclamo nada. Compro.»\n\n"
  "«Mañana a las diez de la noche la empresa se hace cargo del Puesto 03. Preferiría que me lo entregase usted.»",
  [O("«¿Cuánto por el cuaderno?»",
     ["bandera:cuaderno_vendido", "bandera:!cuaderno_daniel", "medida:lealtad_vertice+3", "recurso:gasolina+4",
      "medida:animo-2", "bandera:varela_visto", "testigo:t_cuaderno"],
     "Dice una cifra. Es lo que gano en dos años. Cuenta los billetes sobre el brocal del pozo, sin prisa, y encima deja un vale por cuatro bidones. "
     "El cuaderno se lo guarda sin abrirlo. «Su abuelo tenía muy buena letra.»",
     visible=["bandera:cuaderno_daniel"]),
   O("Darle el frasco",
     ["bandera:fragmento_vertice", "bandera:!tiene_fragmento", "medida:lealtad_vertice+2", "medida:exposicion-1",
      "bandera:varela_visto"],
     "Lo coge con un pañuelo y lo levanta contra la bombilla del porche. Dentro, el polvo se aparta de la luz. «Seis años en un sótano.» "
     "Por primera vez parece cansado. «Y decían que no servía para nada.»",
     visible=["bandera:tiene_fragmento"]),
   O("«Aquí no hay nada suyo»",
     ["bandera:nego_varela", "medida:lealtad_pueblo+1", "si(bandera:cuaderno_daniel):cuenta:c_mintio+1", "bandera:varela_visto"],
     "«Claro.» Deja el sobre en el brocal y le pone una piedra encima, para el aire. «A las diez vuelvo a por la respuesta. A por la torre vuelvo de todas formas.»"),
   O("«¿Dónde está el turno de noche?»",
     ["pieza:p_voladura", "bandera:varela_turno", "bandera:varela_visto"],
     "Tarda. «En su puesto. Hay gente que no deja el puesto ni cuando se le dice.» Mira al suelo, entre las patas de la torre. Solo un momento. Luego se sube al coche limpio.",
     visible=["bandera:pregunto_turno|bandera:fred_dijo_nombre|bandera:pista_julian_1"]),
   O("[No decir nada]",
     ["bandera:tarjeta_varela", "cuenta:c_callo+1", "bandera:varela_visto"],
     "Espera lo que dura un cigarro que no enciende. Luego deja una tarjeta en el brocal: un nombre y un teléfono de Madrid. «La torre cambia de manos o cambia de dueño. Usted elige cuál de las dos cosas firma.»")],
  obligatoria=True, dia_txt=D15,
  matices=[M(["bandera:cuaderno_daniel"], "«Un cuaderno de tapas de hule, por ejemplo. Cuarenta y tantas páginas.» Sabe las páginas."),
           M(["bandera:tiene_fragmento"], "«Y un frasco. No lo agite.» Lo dice como quien pide que no se pise lo fregado."),
           M(["bandera:cinta_guardada"], "«Las cintas del jueves también tienen precio. Las cintas se estropean solas, con la humedad.»"),
           M(["bandera:trato_vertice"], "«Los bidones llegaron bien, espero.» No lo pregunta."),
           M(["bandera:rechazo_trato"], "«Por la emisora fue usted poco hablador. En persona la gente se entiende.»"),
           M(["bandera:sobre_vertice"], "El sobre es igual que el del parabrisas. Más gordo."),
           M(["!bandera:cuaderno_daniel", "!bandera:tiene_fragmento", "!bandera:cinta_guardada"],
             "«¿Nada? Entonces le compro lo que ha visto. Eso también se estropea solo.»")],
  sonido="Un motor que se enfría: tic, tic. El generador. Ni un pájaro.",
  ambiente="El claro a media mañana. Niebla baja, sucia; el coche gris demasiado limpio. La bombilla del porche encendida de día.",
  nota="Varela en persona (DIAS.md, domingo). Educado, eufemismos, no levanta la voz. Pone el plazo: lunes a las diez. "
       "Vender el cuaderno abre B y cierra A (ruta E3). «Seis años en un sótano» apunta a que la empresa quiere la veta.")

C("d15_salcedo_lista", "radio", "Diecisiete", "confianza", ["manana"], [4],
  "Salcedo, a las ocho. Lee despacio, como en misa. «Me faltan diecisiete. Te los digo y tú me dices si alguno ha dormido ahí arriba.» "
  "Los nombres salen de dos en dos, por casas.\n\nAl acabar no dice cambio. «Esta noche bajo a la calle sur con la linterna. Casa por casa. A contarlos.»",
  [O("«Espera a que amanezca. Solo no»", ["bandera:salcedo_espero", "medida:lealtad_pueblo+1", "medida:animo+1"],
     "«Recibido.» Un silencio. «Mi mujer dice lo mismo.» Es la primera vez que nombra a su mujer."),
   O("«Bajo contigo»", ["bandera:salcedo_espero", "bandera:bajo_calle_sur", "medida:exposicion+2", "medida:pueblo+1"],
     "Bajamos a las seis, con la última luz. Once puertas abiertas, ninguna forzada. En la mesa de los Peña, cuatro platos y la sopa con telilla. Salcedo apunta sin mirar lo que escribe."),
   O("Decirle quién duerme aquí", ["bandera:conto_salcedo", "medida:lealtad_pueblo+1", "bandera:salcedo_bajo_solo"],
     "Se los digo. Los tacha uno a uno; oigo el lápiz. «Quince, entonces.» Parece que le doy una alegría. «A las seis bajo. Corto.»",
     visible=["dentro:alguien>=1"], abre="d16_salcedo_canal", retraso=1),
   O("«Recibido»", ["bandera:salcedo_bajo_solo"],
     "«Recibido», digo. Es lo que dice él cuando no sabe qué decir. Corta.", abre="d16_salcedo_canal", retraso=1),
   O("[No decir nada]", ["bandera:salcedo_bajo_solo", "cuenta:c_callo+1", "medida:pueblo-1"],
     "Dejo que la portadora sople. «Ya.» Corta él.", abre="d16_salcedo_canal", retraso=1)],
  condiciones=["!bandera:salcedo_muerto"], peso=55, dia_txt=D15,
  matices=[M(["bandera:lista_nombres"], "Varios los tengo apuntados yo también. No en el mismo orden."),
           M(["dentro:alguien>=1"], "Dos de los suyos le están oyendo desde mi cocina. Ninguno levanta la cabeza."),
           M(["bandera:mintio_salcedo"], "Después de cada nombre espera un segundo de más. A la segunda mentira aprendió a esperar."),
           M(["bandera:conto_salcedo"], "«A ti te lo puedo decir: los de los monos tienen otra lista. Más larga.»")],
  sonido="La emisora. Un lápiz sobre papel, del otro lado. La estufa.",
  ambiente="Cocina, primera luz. El piloto verde del dial.",
  nota="Siembra la muerte de Salcedo (d16_salcedo_canal): baja solo si Daniel no se lo impide. Rastreable: «no le dije que no bajara».")

C("d16_salcedo_canal", "radio", "Canal ocupado", "silenciosa", ["manana", "dia"], [5],
  "Lunes. A las ocho no llama nadie.\n\nA las ocho y diez recorro el dial. Lo encuentro en el cinco, donde habla la voz: una portadora abierta, alguien con el pulsador apretado. "
  "Se oye la fuente de la plaza. Se oye una linterna rodar por el empedrado, de un lado a otro, con el aire.",
  [O("«Salcedo. Cambio»", ["bandera:salcedo_muerto", "medida:animo-2"],
     "Lo digo once veces. A la doce contesta otra voz, joven, con la máscara puesta: «Canal ocupado. Despeje.» La fuente se sigue oyendo por debajo."),
   O("Bajar a la plaza", ["bandera:salcedo_muerto", "bandera:vio_salcedo", "bandera:lista_salcedo", "medida:exposicion+2",
                          "medida:animo-2", "medida:lealtad_pueblo+1"],
     "Está sentado en el pilón, con la libreta en la rodilla y el walkie en la mano, apretado. Diecisiete nombres y, debajo, con peor letra, el suyo. Me llevo la libreta. El walkie no consigo quitárselo."),
   O("[Apagar la emisora]", ["bandera:salcedo_muerto", "medida:animo-3", "cuenta:c_callo+1"],
     "La apago. El piloto verde tarda en irse. Esta noche a las diez nadie va a preguntar si hay corriente.")],
  condiciones=["niebla>=3"], encadenada=True, dia_txt=D16,
  sonido="Portadora. Agua de fuente. Una linterna metálica rodando sobre piedra.",
  ambiente="La emisora. Fuera, la niebla quieta a media ladera.",
  nota="Solo con niebla 3 o más: con menos, Salcedo vuelve de la calle sur y el lunes a las diez pregunta por la corriente (matiz de d16_palanca). Pone salcedo_muerto (epílogo: «sentado en el pilón de la fuente, con el walkie encendido en el canal cinco»).")

C("d15_mara_torre", "personaje", "Relevo", "confianza", ["dia", "tarde"], [4],
  "Al pie de la torre, dos soldados con una cinta métrica y un tercero apuntando. Mara Ríos mira hacia arriba con las carpetas contra el pecho, como quien mira un piso.\n\n"
  "«Mañana a las veintidós horas Protección Civil se hace cargo del puesto. Usted firma el relevo, baja al pueblo y duerme. ¿Cuánto hace que no duerme?»",
  [O("«¿Y Valdara qué gana?»", ["medida:lealtad_gobierno+1", "bandera:oferta_gobierno"],
     "«Una valla con médicos al otro lado.» Lo piensa. «Y un nombre para lo que tienen que no sea grisú. Aunque no se va a poder decir en voz alta.»"),
   O("Contarle todo lo que sé", ["medida:lealtad_gobierno+2", "bandera:trato_gobierno", "bandera:mara_sabe_todo", "bandera:oferta_gobierno"],
     "Hablo veinte minutos. Ella no apunta: el soldado sí. Cuando acabo, cierra la carpeta. «Su abuelo lo dejó mejor explicado que mis ingenieros.» No da las gracias. Se le nota que no sabe darlas.",
     visible=["medida:verdad>=4"]),
   O("«La torre no se entrega»", ["medida:lealtad_pueblo+1", "bandera:nego_torre_mara", "bandera:oferta_gobierno"],
     "«No se la pido. Le aviso de la hora.» Mide con los ojos la escalera, peldaño a peldaño. «A las diez subo yo. Usted verá si subo sola.»"),
   O("[No decir nada]", ["bandera:acta_relevo", "cuenta:c_callo+1", "bandera:oferta_gobierno"],
     "Espera. Luego saca un folio con membrete y lo sujeta en la puerta del cuartel con una chincheta suya, de cabeza roja. «Léalo esta noche. Es corto.»")],
  obligatoria=True, dia_txt=D15,
  matices=[M(["bandera:varela_visto"], "«Ya ha subido el del coche limpio, me dicen. Él le ofrece dinero. Yo le ofrezco una firma debajo de la suya, para que no sea usted solo.»"),
           M(["bandera:engano_mara"], "«Y esta vez me lo cuenta sin adornos. Ya sé cómo adorna.»"),
           M(["bandera:nego_cuaderno_mara"], "«El cuaderno sigue sin interesarme. Se lo digo para que vea que yo también sé mentir.»"),
           M(["bandera:soldado_torre"], "Uno de los soldados es el de la otra noche. No me saluda. Se mira las botas."),
           M(["bandera:daniel_pierna"], "Me mira la pierna. Solo los ojos.")],
  sonido="La cinta métrica al recogerse. El generador. Un motor diésel al ralentí, abajo.",
  ambiente="El pie de la torre a mediodía sin sol. Uniformes verdes contra la niebla ocre.",
  nota="El Gobierno pide la torre (DIAS.md: «los dos bandos se disputan la torre»). Pone oferta_gobierno en todas las salidas: Mara estará el lunes a las diez.")

C("d15_iglesia", "exterior", "Misa de doce", "dilema", ["dia", "tarde"], [4],
  "Las doce. La campana la toca alguien que no sabe: tres golpes, uno, dos. Dentro no hay cura. Hay treinta y tantos, con la manta puesta, repartidos por los bancos como en un velatorio sin muerto.\n\n"
  "Tomás se vuelve desde el primer banco. «Tú que lo ves desde arriba. ¿Por el monte se sale?»\n\nSe vuelven todos.",
  [O("«Por los postes, hasta el collado»", ["bandera:camino_postes", "medida:pueblo+2", "medida:lealtad_pueblo+1"],
     "Lo explico con el dedo en el polvo del banco: los postes del tendido, uno detrás de otro, hasta el collado. Cuatro horas con críos. "
     "«¿Y se ve?», pregunta una mujer. «El primer tramo os lo alumbro yo, desde la torre. Mientras no corte la corriente.» Nadie pregunta por qué iba a cortarla."),
   O("«Arriba es peor que aquí»", ["bandera:dijo_no_salir", "medida:pueblo-1", "si(pieza:p_niebla):medida:lealtad_pueblo+1"],
     "«La niebla sale de arriba», digo. Tomás asiente despacio, como si le devolviera algo suyo. Los demás miran las vidrieras. Alguien empieza un padrenuestro y lo deja a medias."),
   O("Decirles lo que hay bajo la torre", ["bandera:pueblo_sabe_torre", "bandera:camino_postes", "medida:pueblo+1", "medida:lealtad_pueblo+2"],
     "Se lo digo. Los extractores, el aire, el generador. Remedios lo entiende la primera: «O sea, que si tú apagas, salimos. Y si apagas, baja todo.» Nadie me pide nada. Es peor.",
     visible=["pieza:p_torre"]),
   O("[Quedarme al fondo y callar]", ["cuenta:c_callo+1", "medida:pueblo-1"],
     "No contesto. Tomás espera lo justo para que no sea un desprecio y se vuelve hacia el altar vacío. A la salida nadie me cede el paso. Nadie me lo quita.")],
  obligatoria=True, dia_txt=D15,
  matices=[M(["cuenta:c_abrio>=3"], "Remedios se corre en el banco y da dos palmadas en la madera, a su lado."),
           M(["cuenta:c_no_abrio>=2"], "Nadie se corre en el banco. Me quedo de pie, junto a la pila."),
           M(["bandera:no_freno"], "Alguien dice bajo, sin volverse: «Ese es el que no para la furgoneta.»"),
           M(["bandera:eusebio_delatado"], "Maruja está sola en el último banco. No se vuelve."),
           M(["bandera:lena_maruja", "!bandera:eusebio_delatado"], "Maruja me hace un gesto con la cabeza. La leña."),
           M(["bandera:tienda_abierta_todos"], "En el banco de la epístola hay un saco de la tienda, abierto. Cada uno coge un puñado al pasar."),
           M(["bandera:fred_conto_barrera"] + FRED_VIVO, "Fred, de pie al fondo: «Por La Carbonera. La niebla no la pisa. No sé por qué.»"),
           M(["vecino:tomas==infectado"], "El perro de Tomás se ha quedado en el atrio. No ha querido entrar con él.")],
  sonido="Toses. Un banco que cruje. La campana, mal tocada, todavía vibrando.",
  ambiente="La nave fría, vidrieras sucias, velas de cumpleaños en los candelabros. Todas las cabezas vueltas.",
  nota="Siembra C (camino_postes). El pueblo recuerda: a quién abrió Daniel, si paró la furgoneta, Maruja y Eusebio.")

C("d15_trampilla", "casa", "El turno de noche", "identidad", ["tarde", "noche"], [4],
  "Bajo la torre, entre las cuatro patas, la trampilla con la placa de Vértice. Hoy está tibia. La escarcha se ha retirado un palmo alrededor.\n\n"
  "Pego la oreja. Los extractores. Y por debajo, flojo, a destiempo, alguien que tararea. Luego una voz que conozco de la emisora: «…no interrumpan.» No sale de ningún altavoz.",
  [O("«¿Julián?»", ["bandera:julian_encontrado", "bandera:llamo_julian", "medida:exposicion+1", "medida:animo-1"],
     "El tarareo se para. Los extractores no. Luego, del otro lado de la chapa, dos golpes. Espaciados, con educación. Como en una puerta."),
   O("Subir a por Fred", ["bandera:julian_encontrado", "bandera:fred_sabe_juli", "medida:fred+2", "medida:animo-1"],
     "Fred tarda en arrodillarse, por la pierna. Pone la mano abierta en la chapa y no dice el nombre. Dice: «Soy yo.» Del otro lado, el tarareo cambia de canción. "
     "Fred la conoce. Se queda con la mano ahí hasta que se le duerme.",
     visible=FRED_VIVO),
   O("Echarle el candado", ["bandera:trampilla_candado", "medida:lealtad_vertice+1", "medida:animo-1"],
     "El candado de la leñera vale. Lo cierro y me guardo la llave con la del abuelo. Al levantarme, la voz dice, sin altavoz y sin prisa: «Gracias, torre.»"),
   O("[Escuchar y no decir nada]", ["bandera:oyo_trampilla", "cuenta:c_callo+1"],
     "Me quedo hasta que se me enfría la oreja. Sé contar turnos: el de noche lleva cinco noches sin relevo. Me levanto sin hacer ruido, como si fuera a despertarle.")],
  condiciones=["pieza:p_torre|bandera:varela_turno|bandera:pista_julian_3|bandera:pregunto_turno"],
  peso=60, dia_txt=D15,
  matices=[M(["bandera:varela_turno"], "Varela miró aquí esta mañana. Solo un momento."),
           M(["bandera:pista_julian_3"], "La fiambrera estaba llena. No salió a comer. No ha salido."),
           M(["bandera:hablo_con_voz"], "La primera noche le contesté. Le dije «recibido».")],
  sonido="Extractores, graves. Un tarareo humano medio compás por detrás. Dos golpes en chapa.",
  ambiente="Debajo de la torre: cuatro patas de hierro, la chapa con la placa, un cerco de tierra sin escarcha.",
  nota="CANON ABIERTO: propone que la voz del turno de noche es Julián y que sigue en el cuarto de los extractores, bajo la torre "
       "(lo apuntan los epílogos de finales.json). Pone julian_encontrado. Si Josemi no lo aprueba, esta carta se retira sin tocar nada más.")

C("d15_dos_llaves", "casa", "A la vez", "identidad", ["tarde", "noche"], [4],
  "Extiendo sobre la mesa lo que hay del abuelo. Los números no los entiendo. Los dibujos sí: el extractor de la torre con una flecha, y la misma flecha tachada y vuelta del revés. "
  "Al margen, dos cerraduras pequeñas unidas por una raya. Debajo, subrayado dos veces: «A LA VEZ.»\n\nUn hombre solo no llega con los brazos de una a otra. Lo midió él: hay una cota. Dos metros diez.",
  [O("Llamar a Elena", ["bandera:plan_purga", "medida:elena-1"],
     "«¿A la torre, de noche, a girar una llave que dibujó Manuel?» Se ríe sin ganas. «Pídeselo a alguien a quien no le hayas dicho que no.»",
     visible=["!bandera:elena_muerta"],
     variantes=[OV(["medida:elena>=2"],
                   "Se lo leo por la emisora. Tarda. «En el 79 también me dijeron una hora y un sitio.» Oigo que apunta. «A las diez. Esta vez voy sabiendo a qué.»",
                   ["bandera:plan_purga", "bandera:mano_elena", "medida:elena+1"], sustituye=True)]),
   O("Aprenderme la válvula de memoria", ["bandera:plan_purga", "bandera:sabe_valvula"],
     "La buena está rodeada con un círculo. La de al lado, tachada con tanta fuerza que el lápiz rompió el papel. Me la apunto en la mano, como en el colegio.",
     visible=["bandera:cuaderno_daniel"]),
   O("«Esto no lo toca nadie»", ["bandera:plan_purga", "bandera:nego_purga"],
     "Lo digo en voz alta, en una cocina vacía. Es lo que dijo él durante ocho años."),
   O("[Doblarlo todo y guardarlo]", ["bandera:plan_purga", "cuenta:c_callo+1"],
     "Doblo los planos por donde estaban doblados. Las dos cerraduras quedan una encima de la otra. Así sí llegaría un hombre solo.")],
  condiciones=["bandera:planos_abuelo|bandera:cuaderno_daniel|bandera:cuaderno_elena|bandera:sotano_abierto"],
  obligatoria=True, dia_txt=D15,
  variantes=[
      V(FRED_VIVO + ["bandera:fred_sabe_sotano|vecino:fred:dentro"],
        "Fred pasa el dedo por el plano sin tocar el papel, como se lee una veta. «Esto no es para sacar aire. Es un tiro. Y a un tiro se le da la vuelta.» "
        "Golpea la caldera dibujada en la galería dos. «Con esto encendido lo barres todo hasta el fondo. Lo que haya dentro también.»\n\n"
        "Señala las dos cerraduras del margen. «Dos llaves, a la vez. Tu abuelo no tenía con quién.»",
        [O("«Mañana a las diez. Tú y yo»", ["bandera:plan_purga", "bandera:mano_fred", "medida:fred+2"],
           "«A las diez.» Dobla el plano por donde estaba doblado. En la puerta se para. «Si lo de dentro también se quema…» No acaba. Le doy fuego y no lo usa."),
         O("«¿Y lo que haya dentro?»", ["bandera:plan_purga", "bandera:mano_fred", "bandera:pregunto_dentro", "medida:animo-1"],
           "Fred se guarda el mechero. «Lo que haya dentro lleva cinco noches sin subir a cenar.» Se levanta. «Mañana me lo preguntas otra vez. A las diez.»"),
         O("«Esto no lo toca nadie»", ["bandera:plan_purga", "bandera:nego_purga", "medida:fred-1"],
           "Fred mira el plano un rato más. «Eso mismo dijo tu abuelo. Ocho años lo estuvo diciendo.»"),
         O("[No decir nada]", ["bandera:plan_purga", "cuenta:c_callo+1"],
           "Recojo los planos. Fred no ayuda. Al irse deja la lámpara de carburo en el escalón, encendida. No sé si es un olvido.")],
        titulo="A la vez"),
      V(["bandera:cuaderno_elena", "!bandera:elena_muerta"],
        "Elena, por la emisora, con el cuaderno delante. Oigo pasar las hojas. «Página cuarenta. Hay dos cerraduras dibujadas y pone “a la vez”. "
        "Y una válvula rodeada con un círculo; la de al lado está tachada.»\n\nPasa otra hoja. «Daniel, ¿tu abuelo te habló alguna vez de limpiar algo?»",
        [O("«Mañana a las diez, en la torre»", ["bandera:plan_purga", "bandera:mano_elena", "medida:elena+1"],
           "«A las diez.» Tarda. «En el 79 también me dijeron una hora. Esta vez voy sabiendo a qué.»"),
         O("«Dime cuál es la válvula buena»", ["bandera:plan_purga", "bandera:sabe_valvula", "medida:elena-1"],
           "Me la dice. La apunto en la mano, como en el colegio. «¿Y la otra llave quién la gira, Daniel?» No contesto. «Ya.»"),
         O("«Olvídalo. Guarda el cuaderno»", ["bandera:plan_purga", "bandera:nego_purga"],
           "«Ya está guardado. Lleva guardado desde el 79, solo que entonces no tenía tapas.»"),
         O("[No decir nada]", ["bandera:plan_purga", "cuenta:c_callo+1"],
           "«¿Daniel?» Oigo cómo cierra el cuaderno. No cuelga. Se queda al otro lado, respirando, hasta que cuelgo yo.")],
        titulo="Página cuarenta")],
  sonido="Papel viejo. La estufa. Debajo de todo, el generador.",
  ambiente="La mesa de la cocina con los planos abiertos, sujetos con la azucarera y un tazón.",
  nota="El plan de la purga (cinta del abuelo: tiro invertido, caldera de la galería 2, dos llaves a la vez, la válvula de la página 40). "
       "Pone plan_purga en todas las salidas: quien no entró en casa del abuelo no ve esta carta y no puede purgar (ruta D1).")

C("d15_fred_lampara", "personaje", "Para que lo sepa alguien", "dilema", ["tarde"], [4],
  "Fred, en el porche, con la lámpara de carburo ya cargada. No entra.\n\n«Esta noche bajo por la dos. No vengo a pedirte nada.» Mira la lámpara, no a mí. «Vengo a que lo sepa alguien.»",
  [O("«Voy contigo»", ["bandera:entro_galeria", "bandera:pista_julian_3", "medida:exposicion+3", "medida:fred+2", "vecino:fred=expuesto", "pieza:p_torre"],
     "Bajamos con la llama por delante. A cien metros la llama se tumba hacia dentro, contra nosotros. Abajo se oye aspirar. "
     "Encontramos un casco con el nombre a punzón y una fiambrera llena. Fred la sopesa. «No ha comido.» Subimos sin hablar."),
   O("«Mañana hay otra manera»", ["bandera:fred_espera_lunes", "bandera:mano_fred", "medida:fred+1"],
     "Le enseño la raya entre las dos cerraduras. La mira mucho. «¿Y si mañana ya no está?» «¿Y si está, y lo quemas tú esta noche con una lámpara?» Apaga el carburo con dos dedos. No se quema, o no lo dice.",
     visible=["bandera:plan_purga"]),
   O("Quitarle la lámpara", ["bandera:tengo_lampara", "bandera:fred_sin_lampara", "medida:fred-2"],
     "Se la quito de la mano. Me deja. «Sin luz no bajo, eso es verdad.» Se sienta en el escalón. «Sin luz tampoco subo.» Duerme en el porche, por fuera, con la espalda en la puerta.",
     condiciones=["medida:fred>=2"]),
   O("«Dime por dónde. Por si no subes»", ["bandera:fred_bajo_domingo", "medida:animo-2"],
     "«Por la dos hasta el cruce, y a mano izquierda donde gotea.» Me lo hace repetir. Luego baja el sendero con la luz a la altura de la rodilla mala. La veo media hora. Luego hay niebla.",
     abre="d16_fred_casco", retraso=1),
   O("[No decir nada]", ["bandera:fred_bajo_domingo", "medida:animo-2", "cuenta:c_callo+1"],
     "Asiente, como si callar fuera la respuesta que traía apuntada. La luz baja el sendero a la altura de la rodilla mala.",
     abre="d16_fred_casco", retraso=1)],
  condiciones=FRED_VIVO + ["!bandera:entro_galeria", "vecino:fred!=infectado", "bandera:fred_dijo_nombre|bandera:fred_julian_hecho|carta:fred_julian_1|carta:fred_julian_2"],
  peso=50, presion=30, dia_txt=D15,
  matices=[M(["bandera:mano_fred"], "«A las diez de mañana estoy aquí. Si no estoy, es que no hacía falta.»"),
           M(["bandera:fred_manta"], "Lleva la manta al hombro, doblada a lo largo, como una cuerda."),
           M(["bandera:fred_arrastrado"], "«Y esta vez no me agarres.»"),
           M(["bandera:julian_encontrado", "bandera:fred_sabe_juli"], "«Ya sé dónde está. Por eso bajo por la dos: por abajo se llega.»")],
  sonido="El siseo del carburo. El generador. Fred respira por la boca.",
  ambiente="El porche a última luz. La llama de la lámpara, la única cosa cálida fuera de la bombilla.",
  nota="Siembra la muerte de Fred (d16_fred_casco) si Daniel le deja bajar solo. Con el plan de la purga se le puede retener: es la otra mano de A.")

C("d16_fred_casco", "casa", "La boquilla limpia", "silenciosa", ["manana", "dia"], [5],
  "Lunes. En el escalón del porche, la lámpara de carburo. Apagada, fría, con la boquilla limpia.\n\n"
  "Fred no limpia la boquilla. Alguien la ha subido hasta aquí y la ha dejado bien puesta, de pie, mirando a la puerta.",
  [O("Bajar a la bocamina de la dos", ["bandera:fred_muerto", "bandera:vio_fred", "medida:exposicion+2", "medida:animo-2"],
     "Está sentado contra la entibación, a veinte metros de la boca, con el casco de otro en las rodillas. El nombre a punzón lo tapa con la mano. No hay golpe ni sangre. Tiene la boca llena de ese polvo gris, como harina."),
   O("Preguntar por la emisora quién la ha subido", ["bandera:fred_muerto", "medida:animo-2"],
     "Nadie de Valdara. Al rato, el canal cinco, sin que yo lo ponga: «Torre. Un hombre mayor. Se le ha devuelto lo suyo.» La voz tarda. «Cojeaba de antes.»"),
   O("[Meter la lámpara en casa]", ["bandera:fred_muerto", "bandera:tengo_lampara", "medida:animo-3", "cuenta:c_callo+1"],
     "La pongo en la repisa, junto a la foto. No la enciendo. A mediodía ya sé que no va a subir, y sigo sin encenderla.")],
  encadenada=True, dia_txt=D16,
  sonido="Nada. Ni el siseo. El generador, lejos.",
  ambiente="El escalón del porche con escarcha, y en medio un redondel seco donde está la lámpara.",
  nota="Pone fred_muerto (epílogo: «alguien dejó encima una lámpara de carburo, apagada»).")

C("d15_elena_estufa", "radio", "Te informo", "recursos", ["tarde", "noche"], [4],
  "Elena, por la emisora, sin saludar. «Se me ha parado el generador a las cuatro. Tengo a siete con la pierna fría en la sala de espera y una estufa de butano con media bombona.»\n\n"
  "De fondo, alguien tararea. Ella sube la voz para taparlo. «No te pido nada, Daniel. Te informo.»",
  [O("Bajarle un bidón", ["recurso:gasolina-1", "medida:elena+2", "medida:pueblo+1", "bandera:gasolina_elena_d15"],
     "Lo bajo yo, con la niebla por la cintura. Elena lo echa al depósito sin embudo, sin tirar una gota. Cuando arranca, los siete de la sala giran la cabeza hacia la bombilla, a la vez. Ella hace como que no lo ve.",
     condiciones=["recurso:gasolina>=1"]),
   O("«Súbelos aquí. Hay estufa»", ["bandera:dispensario_arriba", "medida:pueblo+2", "medida:elena+1", "medida:exposicion+2", "recurso:comida-2"],
     "Suben en fila, despacio, con Elena detrás, contando. No caben: duermen sentados, espalda con espalda, alrededor de la estufa. A las tres uno se levanta y se queda de pie frente a la ventana. Elena le pone la mano en el hombro y lo sienta. Tres veces."),
   O("«No me llega ni para la torre»", ["bandera:elena_a_oscuras", "medida:elena-2"],
     "«Recibido.» Es la palabra de Salcedo; en ella suena a otra cosa. «Entonces esta noche, velas. Las velas no sé si cuentan.» Corta antes de que pueda decirle que yo tampoco.",
     abre="d16_dispensario", retraso=1),
   O("[No contestar]", ["bandera:elena_a_oscuras", "medida:elena-3", "cuenta:c_callo+1"],
     "«Te informo», repite, más bajo. El tarareo de fondo ya son dos. Corta ella.", abre="d16_dispensario", retraso=1)],
  condiciones=["!bandera:elena_muerta"], peso=50, presion=40, dia_txt=D15,
  variantes=[V(["bandera:dio_gasolina_elena"],
               "Elena, por la emisora. «El bidón que me diste se acaba esta noche. Lo he estirado con aceite de la freidora del bar; no te rías.»\n\n"
               "De fondo, respiraciones, y alguien que tararea. «Tengo a siete con la pierna fría. Con luz están quietos. Te informo, nada más.»")],
  matices=[M(["bandera:nego_gasolina_elena"], "No dice «otra vez». No hace falta."),
           M(["bandera:trato_vertice"], "Tengo tres bidones rojos al pie del poste cuatro. Ella no lo sabe. O sí."),
           M(["recurso:gasolina<=1"], "Miro el nivel del bidón. Un dedo y medio.")],
  sonido="La emisora. Un tarareo tapado por una voz. Una bombona que silba, casi vacía.",
  ambiente="El dial verde. Por la ventana, abajo, la única ventana de Valdara que debería tener luz y no la tiene.",
  nota="El dilema de la gasolina, por última vez. A oscuras, los siete de la sala de espera pasan a fase cazadora (CALIDAD §3): "
       "siembra la muerte de Elena (d16_dispensario).")

C("d16_dispensario", "exterior", "De nueve a una", "silenciosa", ["manana", "dia"], [5],
  "Lunes. El dispensario tiene la puerta abierta y la persiana a medio bajar. Dentro huele a cera y a butano acabado.\n\n"
  "En la sala de espera, siete sillas vacías, bien arrimadas a la pared. Los cabos de las velas, en el suelo, en fila, hasta la puerta de la consulta. La consulta está cerrada por dentro.",
  [O("Llamar: dos golpes", ["bandera:elena_muerta", "medida:animo-2"],
     "No contesta nadie. Por debajo de la puerta asoma el borde de una bata. Está seca. Lo demás del suelo, no."),
   O("Echar la puerta abajo", ["bandera:elena_muerta", "bandera:vio_elena", "medida:exposicion+1", "medida:animo-3",
                               "si(bandera:cuaderno_elena):bandera:cuaderno_daniel"],
     "Está en su mesa, con la cabeza sobre los brazos, como quien echa una cabezada entre dos pacientes. Encima del secante, los certificados del 79, a la vista. La pluma, sin capuchón. Las siete sillas las contó antes de cerrar: está apuntado.",
     variantes=[OV(["bandera:cuaderno_elena"],
                   "Está en su mesa, con la cabeza sobre los brazos y, debajo, el cuaderno del abuelo abierto por la cuarenta. En el margen, con su letra de receta, una sola palabra: «Sí.» Me lo llevo. Me cuesta sacarlo de debajo.")]),
   O("[Bajar la persiana del todo y volver]", ["bandera:elena_muerta", "medida:animo-2", "cuenta:c_callo+1"],
     "La bajo. Es lo que haría ella. En la puerta queda el papel del horario: «Lunes a viernes, de nueve a una. Urgencias, llamar.»")],
  condiciones=["!bandera:dio_gasolina_elena|niebla>=4", "niebla>=2"], encadenada=True, dia_txt=D16,
  sonido="Una gota. La persiana, que golpea con el aire. Ningún generador.",
  ambiente="La sala de espera en penumbra: sillas de escay contra la pared, cera en las baldosas, la puerta de la consulta.",
  nota="Con niebla 1 las velas bastan y no pasa nada. Si Daniel le dio gasolina el viernes, su generador aguanta esa noche (salvo con niebla 4 o más): lo que se dio entonces la salva ahora. Pone elena_muerta. Si Elena tenía el cuaderno y Daniel entra, lo recupera (A sigue abierta con Fred vivo).")

C("d15_noche_larga", "puerta", "La noche larga", "dilema", ["noche", "madrugada"], [4],
  "A las once hay nueve en el porche. No llaman: están. Los críos, sentados en el escalón; los demás, de pie, de cara a la puerta, sin apartarse de la bombilla.\n\n"
  "Tengo cuatro camas en el cuartel y dos catres en la torre. Alguien, detrás, dice lo que piensan todos: «Con la luz nos vale. Pero dentro hay estufa.»",
  [O("Abrir. Que quepan como puedan",
     ["bandera:noche_larga_todos", "medida:pueblo+3", "medida:exposicion+2", "medida:animo+1", "recurso:comida-2", "cuenta:c_abrio+1"],
     "Entran sin empujarse. Diecinueve pies alrededor de una estufa: uno va descalzo de un lado. Nadie se tumba. A las cuatro, el más pequeño pregunta si mañana también, y nadie le dice que mañana es lunes."),
   O("Solo los críos y los viejos",
     ["bandera:noche_larga_eligio", "medida:pueblo+1", "medida:animo-1", "cuenta:c_abrio+1", "testigo:t_echo_a_alguien"],
     "Señalo yo. Cinco dentro, cuatro fuera. Los de fuera no protestan: se arriman a la pared, debajo de la bombilla, y se reparten el sitio por turnos de espalda. A una madre le toca fuera. Mira por el ventanuco toda la noche. No a su hijo. A mí."),
   O("Sacarles mantas y lumbre al porche", ["bandera:noche_larga_porche", "recurso:mantas-1", "recurso:lena-1", "medida:pueblo+1"],
     "Hago lumbre en el bidón viejo, bajo la bombilla. Se sientan alrededor, por fuera, como en San Martín. Del otro lado de la luz, en la linde, cuento tres que están de pie y no se acercan a calentarse. A las seis ya no están.",
     condiciones=["recurso:mantas>=1", "recurso:lena>=1"]),
   O("[Apagar la bombilla y no abrir]",
     ["bandera:noche_larga_cerro", "medida:pueblo-3", "medida:animo-2", "cuenta:c_no_abrio+1"],
     "La apago. Tardan en entender que es la respuesta. Bajan a oscuras, despacio, agarrados de la ropa del de delante. Abajo, en el primer recodo, alguien corre. No sé contar cuántos pies eran.")],
  obligatoria=True, presion=45, dia_txt=D15,
  matices=[M(["bandera:remedios_fuera"], "Remedios no ha subido. La segunda vez ya no se sube."),
           M(["bandera:fiado_remedios", "!bandera:remedios_fuera"], "Remedios trae la libreta de lo fiado. No la abre. La trae."),
           M(["bandera:pilar_retenida"], "Pilar tiene de la mano a dos críos que no son suyos."),
           M(["cuenta:c_no_abrio>=2"], "Han subido de todas formas. Eso es lo que no sé contar."),
           M(["dentro:infectado>=1"], "Dentro, uno de los míos se ha levantado y mira la puerta desde este lado."),
           M(["bandera:camino_postes"], "Dos traen ya el hato hecho, para mañana."),
           M(["bandera:dispensario_arriba"], "Dentro ya están los siete de Elena. Ella mira la puerta y luego me mira a mí. No dice nada: es mi casa.")],
  sonido="Nueve respiraciones del otro lado de la madera. Un crío que sorbe. Nadie llama.",
  ambiente="La mirilla: caras de abajo arriba, amarillas de bombilla; detrás, negro.",
  nota="La noche larga (DIAS.md): más gente que camas. Abrir a todos es una de las rutas a C. Apagar la bombilla tiene el precio del canon: a oscuras, alguien corre.")

# ========================================================================================================== LUNES 16
# «La palanca». Las tres decisiones de giro: el cuaderno, la última dosis y la palanca. Lo que el jugador debe sentir:
# que todo lo que hizo en cinco días está al pie de la torre a las diez menos cinco, mirando hacia arriba.

C("d16_cinta", "casa", "Para el chico. Al final", "identidad", ["manana", "dia"], [5],
  "La TDK 60 del sótano. Cara B. En la etiqueta, la letra del abuelo: «Para el chico. Al final.»\n\n"
  "El radiocasete es el de la cocina, el de los partidos. Llevo tres días sin encontrar el momento. Hoy es lunes: ya no hay otro.",
  [O("Oírla hasta el final", ["bandera:cinta_abuelo_oida", "bandera:plan_purga", "pieza:p_elegido", "medida:animo-1", "testigo:t_cinta"],
     "Explica lo de las dos llaves como explicaba cómo se ceba un sifón. Al final carraspea. «Pedí la plaza para ti porque no le debes nada a nadie en Valdara.» Luego la estufa, un rato largo. «Abrígate.» La cinta sigue girando sin nada."),
   O("Pararla cuando dice mi nombre", ["bandera:cinta_parada", "medida:animo+1"],
     "«Daniel», dice, y paro. Me quedo con el dedo en la tecla. Es la primera vez en cinco días que alguien me llama sin pedirme nada. Lo demás puede esperar. No tiene adónde ir."),
   O("Grabar encima", ["bandera:cinta_grabada", "medida:animo-1"],
     "Aprieto las dos teclas a la vez. La cinta corre en limpio. Tardo en saber qué decir. Digo: «Si estás oyendo esto, es que has entrado en casa.» Me sale su voz. Paro. Ya hay un minuto del abuelo borrado, y no sé cuál."),
   O("[No ponerla]", ["cuenta:c_callo+1"],
     "La dejo sobre el radiocasete, sin meterla. «Al final», pone. Todavía no se ha acabado nada.")],
  condiciones=["bandera:sotano_abierto"], obligatoria=True, dia_txt=D16,
  matices=[M(["bandera:oyo_cinta"], "La cara A ya me la sé. Esta no la he puesto nunca."),
           M(["medida:verdad<=3"], "No sé si voy a entender ni la mitad."),
           M(["dentro:alguien>=1"], "Los de dentro se callan cuando ven la cinta. Nadie sale de la cocina.")],
  sonido="El clic de la tecla. Ruido de sala. Una estufa que ya no existe.",
  ambiente="La cocina. El radiocasete entre el pan y la caja de las pilas.",
  nota="La última cinta del abuelo (DIAS.md, lunes). Pone cinta_abuelo_oida (la leía el umbral y nadie la ponía) y abre la purga a quien no vio los planos.")

C("d16_cuaderno", "casa", "Cuarenta y seis páginas", "dilema", ["dia", "tarde"], [5],
  "El cuaderno del abuelo ya no cabe debajo del colchón: todo el mundo sabe que existe, o lo va a saber esta noche.\n\n"
  "Hule negro, esquinas comidas. La página cuarenta se abre sola. Antes de las diez tiene que estar en unas manos. Las mías cuentan.",
  [O("Bajárselo a Elena", ["bandera:cuaderno_elena", "bandera:!cuaderno_daniel", "medida:elena+2"],
     "Lo abre por la cuarenta sin buscarla. Lee de pie. «Tu abuelo me pidió una vez que le mirase la pierna y le dije que era la ciática.» Lo cierra. «A las diez lo subo yo. Así sé que me esperas.»",
     visible=["!bandera:elena_muerta"]),
   O("Dárselo a Salcedo", ["bandera:cuaderno_salcedo", "bandera:cuaderno_entregado", "bandera:!cuaderno_daniel", "medida:lealtad_pueblo+2", "medida:lealtad_gobierno+1"],
     "Lo coge con las dos manos, como un misal. «Esto lo llevo yo al Gobierno Civil. En persona. Aunque me tengan en un banco.» Me hace firmar un recibí en una hoja de multas. Es el único papel con mi firma que no me da vergüenza.",
     visible=["!bandera:salcedo_muerto"]),
   O("Dárselo a Mara Ríos", ["bandera:cuaderno_gobierno", "bandera:trato_gobierno", "bandera:!cuaderno_daniel", "medida:lealtad_gobierno+3"],
     "Pasa las hojas deprisa hasta una que no es la cuarenta. Se para en la del 84. «Esto es lo que buscábamos.» Dice buscábamos. Lo mete en la carpeta de abajo, la que no abre delante de nadie.",
     visible=["bandera:oferta_gobierno"]),
   O("Echarlo a la estufa", ["bandera:cuaderno_quemado", "bandera:!cuaderno_daniel", "medida:animo-1", "medida:lealtad_vertice+1"],
     "Arde mal. El hule huele a goma. La cuarenta se queda un segundo entera, negra, con las dos cerraduras en blanco. Lo que sabía el abuelo ya solo lo sé yo, y yo lo sé a medias."),
   O("[Quedármelo]", ["bandera:cuaderno_conmigo"],
     "Lo meto en el forro del chaquetón, del lado de la pierna mala. Pesa poco. A cada paso me da en la cadera, como una mano que avisa.")],
  condiciones=["bandera:cuaderno_daniel"], obligatoria=True, dia_txt=D16,
  matices=[M(["bandera:callo_cuaderno"], "Nadie me lo ha pedido porque a nadie se lo he dicho. Hasta hoy eso parecía una ventaja."),
           M(["bandera:cuaderno_para_autoridades"], "Sigue envuelto en el periódico, con el «Para entregar» encima. Sigo sin saber a quién."),
           M(["bandera:varela_visto"], "Varela dijo cuarenta y tantas. Las he contado: cuarenta y seis."),
           M(["testigo:t_cuaderno:infectado"], "Anoche alguien lo cambió de sitio. Poco: un palmo, hacia la ventana."),
           M(["bandera:sabe_valvula"], "La válvula buena la llevo apuntada en la mano. Se está borrando con el sudor.")],
  sonido="Las hojas. La estufa. Abajo, muy lejos, un camión que maniobra.",
  ambiente="El cuaderno sobre la mesa, abierto solo por la cuarenta.",
  nota="Decisión de giro 1 (DIAS.md). El cuaderno es la válvula buena (A) y es la prueba (verdad_sale por Salcedo). No se puede usar para las dos cosas.")

C("d16_ultima_dosis", "puerta", "La del pañuelo", "dilema", ["tarde", "noche"], [5],
  "Queda una ampolla. La del pañuelo con la M.\n\n"
  "La de los Peña sube a media tarde con la pequeña en brazos. La cría arrastra el pie izquierdo desde el desayuno. La madre no pide: me enseña el pie, descalzo, gris hasta el tobillo, y me lo deja mirar todo el tiempo que quiera.",
  [O("Para la cría", ["recurso:dosis-1", "bandera:dosis_a_la_cria", "bandera:dosis_a_otro", "medida:pueblo+2", "medida:animo+1", "testigo:t_dosis"],
     "Se la pongo yo, en el muslo, con la aguja hervida. No llora. La madre me coge la muñeca un segundo, fuerte, y la suelta como si quemara. A la hora, la cría pide pan."),
   O("Para Fred", ["recurso:dosis-1", "bandera:dosis_a_fred", "bandera:dosis_a_otro", "vecino:fred=expuesto", "medida:fred+3", "medida:pueblo-1", "testigo:t_dosis"],
     "Le hago subir a la luz. Se resiste dos pasos, como un perro al veterinario. Con la aguja dentro dice «Julián», y luego, al rato, con su voz de siempre: «¿Qué hago yo aquí con esta pinta?» "
     "La de los Peña baja el sendero sin volverse. La cría me mira por encima del hombro de su madre.",
     visible=["vecino:fred==infectado"] + FRED_VIVO),
   O("Para mí", ["recurso:dosis-1", "bandera:dosis_para_mi", "bandera:dosis_ultima_mia", "medida:exposicion-4", "medida:pueblo-2", "medida:animo-2", "testigo:t_dosis"],
     "«No queda», digo. Miento mal y da igual. Me la pongo de noche, a oscuras, para no verme. El dolor se retira de la pierna como el agua de una acequia. Esta noche hacen falta dos manos y dos piernas. Eso me digo.",
     visible=["bandera:daniel_pierna|medida:exposicion>=6"]),
   O("Bajársela a Elena. Que decida ella", ["recurso:dosis-1", "bandera:dosis_elena_decide", "bandera:dosis_a_otro", "medida:elena+2", "medida:lealtad_pueblo+1"],
     "Elena mira la ampolla al trasluz. «¿Sabes lo que me pides?» «Sí.» «No. Me pides que firme otra vez.» Se la guarda en el bolsillo de la bata. No me dice a quién. No se lo pregunto.",
     visible=["!bandera:elena_muerta"]),
   O("[Guardarla]", ["bandera:dosis_guardada", "medida:animo-2", "cuenta:c_callo+1"],
     "La madre espera a que yo diga algo. Luego calza a la cría, despacio, primero el pie bueno. La ampolla sigue en la caja de las pilas. Es lo único de esta casa que todavía puede servir para algo.")],
  condiciones=["recurso:dosis>=1"], obligatoria=True, presion=50, dia_txt=D16,
  variantes=[V(["vecino:fred==infectado"] + FRED_VIVO,
               "Queda una ampolla. La del pañuelo con la M.\n\n"
               "La de los Peña sube con la pequeña en brazos: la cría arrastra el pie izquierdo desde el desayuno. Detrás, sin pisar el porche, Fred. Hoy cojea de la otra. De la buena.\n\n"
               "No pide nada. Se queda donde la bombilla no le da de lleno y dice que Julián está arriba, bien, y que de día no se le ve.")],
  matices=[M(["bandera:dosis_al_crio"], "Al mayor le di la otra. Come. Dos de la misma casa ya es elegir familia."),
           M(["bandera:dosis_para_mi"], "La otra me la puse yo. La madre lo sabe: en Valdara se sabe."),
           M(["bandera:no_contesto_dosis"], "La otra vez no contesté. Por eso ha subido en persona."),
           M(["bandera:daniel_pierna"], "Me duele la mía. Cargo el peso en la otra para que no se note. Se nota.")],
  sonido="Un zapato pequeño que arrastra por la tarima. El cristal de la ampolla contra las pilas.",
  ambiente="El porche bajo la bombilla. Un pie de niña, descalzo, gris hasta el tobillo.",
  nota="Decisión de giro 2 (DIAS.md; CALIDAD §2: «la última dosis: Fred o la niña del vecino»). A Fred lo devuelve (otra mano para A). A Daniel le baja la exposición y deja de estar infectado.")

C("d16_emisora", "radio", "Canal dieciséis", "identidad", ["tarde"], [5],
  "La emisora tiene un canal que no uso: el dieciséis, el de socorro. Lo oyen la Guardia Civil de tres provincias, los camioneros del puerto y cualquier pastor con un walkie.\n\n"
  "Sé lo que sé. Tengo el micro en la mano y el generador en marcha.",
  [O("Contarlo todo, con nombres", ["bandera:conto_emisora", "medida:lealtad_pueblo+2", "medida:lealtad_vertice-2", "medida:animo+1"],
     "Hablo once minutos. La galería siete, los extractores, la voladura, Manuel. Mi apellido lo digo dos veces, para que conste. Al soltar el pulsador, una voz de camionero, lejos: «Compañero, ¿eso es de broma?» No contesto. Que lo decida él."),
   O("Leer solo los nombres de los que faltan", ["bandera:leyo_nombres", "medida:pueblo+1", "medida:lealtad_pueblo+1"],
     "Los leo despacio, por casas. No digo de qué. Al acabar, silencio, y luego un pastor de la otra vertiente: «Recibido, Valdara. ¿Los rezamos o los buscamos?»"),
   O("[Dejar el micro]", ["cuenta:c_callo+1"],
     "Lo cuelgo. El canal dieciséis sigue ahí, limpio, con su soplido de mar. Fuera nadie sabe que hoy es distinto de ayer.")],
  condiciones=["medida:verdad>=3"], peso=45, dia_txt=D16,
  matices=[M(["medida:verdad>=6"], "Sé casi todo. Me falta por qué a mí, y eso fuera no le importa a nadie."),
           M(["medida:verdad<=3"], "Sé poco. Lo bastante para que no me crean."),
           M(["bandera:trato_vertice"], "La gasolina que me deja hablar es de ellos."),
           M(["bandera:lista_salcedo"], "Tengo la libreta de Salcedo. Diecisiete nombres y el suyo.")],
  sonido="El soplido del canal de socorro. El pulsador del micro.",
  ambiente="El dial, por primera vez en el 16. El micro pesa más que otros días.",
  nota="Otra ruta a verdad_sale (la deriva _memoria.json de conto_emisora): contarlo sin saber bastante (verdad < 4) sigue contando como enterrarla.")

C("d16_palanca", "casa", "Las diez menos cinco", "dilema", ["noche", "madrugada"], [5],
  "Las diez menos cinco. Desde la cabina se ve todo.\n\n"
  "En el claro, el coche limpio de Varela con las luces cortas. Al pie de la escalera, Mara Ríos y un soldado con un folio. Por el sendero suben faroles, despacio: Valdara.\n\n"
  "Delante de mí, el seccionador. Aquí lo llaman la palanca. Debajo, tras la trampilla, las dos cerraduras del abuelo. El generador zumba igual que la primera noche.",
  [O("«Las dos llaves. A la vez»", ["bandera:final_purga", "medida:exposicion+2"],
     "Bajo a la trampilla. Dos cerraduras a dos metros diez. Cuento hasta tres en voz alta, como el abuelo no pudo. Los extractores callan un segundo entero. Luego arrancan al revés.",
     visible=["bandera:plan_purga|bandera:cinta_abuelo_oida"]),
   O("Firmarle el relevo a Varela", ["bandera:final_cuarentena", "bandera:torre_vertice", "medida:lealtad_vertice+2"],
     "Varela sube sin agarrarse a la barandilla. Trae su pluma. Firmo donde ya hubo una firma a lápiz, borrada: la del guarda anterior. «El generador no lo toque», dice. «Ya no es suyo.»",
     condiciones=["medida:lealtad_vertice>=2|bandera:trato_vertice|bandera:cuaderno_vendido|bandera:fragmento_vertice|bandera:trampilla_candado|recurso:gasolina<=0"],
     visible=["bandera:varela_visto"]),
   O("Firmarle el relevo a Mara Ríos", ["bandera:final_cuarentena", "bandera:torre_gobierno", "medida:lealtad_gobierno+2"],
     "El soldado sujeta el folio contra la pared para que firme. Mara mira el reloj y apunta la hora con los minutos. «Baje a dormir.» Abajo, alguien desenrolla alambre desde un camión. Suena como una persiana.",
     condiciones=["medida:lealtad_gobierno>=1|bandera:trato_gobierno|bandera:cuaderno_gobierno|bandera:cuaderno_salcedo|bandera:conto_salcedo|recurso:gasolina<=0"],
     visible=["bandera:oferta_gobierno"]),
   O("Bajar la palanca y sacarlos por los postes", ["bandera:final_se_van", "medida:pueblo+2"],
     "La bajo con las dos manos. El zumbido se va muriendo desde abajo, como un pozo que se vacía. Se apaga la torre. Los postes se quedan donde estaban, negros, uno detrás de otro, hasta el collado. Abajo, los faroles echan a andar. Yo cojo el mío.",
     visible=["bandera:camino_postes|medida:pueblo>=3|cuenta:c_abrio>=4|bandera:noche_larga_todos"]),
   O("[Quedarme en la silla]", ["bandera:final_me_quedo"],
     "No toco nada. A las diez y un minuto, la emisora: nadie. Varela arranca el coche y no se va. Mara sigue al pie de la escalera. Los faroles, quietos. El generador es mío otra noche. Eso es todo lo que he decidido.")],
  obligatoria=True, presion=75, dia_txt=D16,
  matices=[M(["bandera:mano_fred"] + FRED_VIVO, "Fred está junto a la trampilla, con la lámpara encendida y una llave en la mano. No me mete prisa. Mira la hora en mi cara."),
           M(["bandera:cuaderno_elena", "!bandera:elena_muerta"], "Elena sube la escalera con el cuaderno contra el pecho. Se queda en el último peldaño, sin entrar, como en casa ajena."),
           M(["bandera:fred_muerto"], "La lámpara de Fred está en el escalón. Apagada."),
           M(["bandera:elena_muerta"], "Abajo, el dispensario no tiene luz."),
           M(["bandera:salcedo_muerto"], "A las diez nadie pregunta por la emisora si hay corriente."),
           M(["bandera:salcedo_bajo_solo", "!bandera:salcedo_muerto"], "A las diez, la emisora: «¿Hay corriente, Daniel?» Ha vuelto de la calle sur. No dice cuántos ha contado."),
           M(["bandera:camino_postes"], "Los faroles se paran en el primer poste. Esperan a que yo haga algo con la luz."),
           M(["bandera:julian_encontrado"], "Bajo la trampilla, el tarareo. Esta noche sé cómo se llama."),
           M(["bandera:daniel_pierna"], "Estoy de pie, con el peso en una pierna. Como el de la cámara 03."),
           M(["recurso:gasolina<=0"], "El bidón está en la reserva. Decida lo que decida, la torre se para de madrugada.")],
  sonido="El generador. Un motor al ralentí. Faroles que tintinean, lejos. A las diez en punto, la emisora no dice nada.",
  ambiente="La cabina de noche: la palanca roja, el monitor en la cámara 03, y abajo tres luces distintas esperando.",
  nota="Decisión de giro 3: la palanca. Pone final_purga, final_cuarentena (+ torre_vertice o torre_gobierno) o final_se_van; no decidir (o dejar que pase el tiempo) es D. "
       "Cada salida pide algo sembrado antes, por tres rutas o más (GUION_MAESTRO §8).")


# -------------------------------------------------------------------------------------------------------------- ecos
# Lo que Daniel hizo del jueves al sábado vuelve en estos dos días. El simulador contaba 135 banderas que alguien ponía y
# nadie leía: aquí se leen las que tienen sentido al final. Una línea cada una, sin efecto: solo que el jugador piense
# «fue por aquello» (CALIDAD §2).
ECOS = {
    "d15_varela": [
        M(["bandera:apunto_matricula"], "Detrás, entre los pinos, la furgoneta blanca sin rótulo. La matrícula ya la llevo apuntada. Él lo sabe: me mira la mano."),
        M(["bandera:julian_vivo_pista"], "«Y no pregunte más por nombres en el canal cinco. Pone nervioso al personal.»")],
    "d15_salcedo_lista": [
        M(["bandera:copia_nombres"], "Cuatro de sus diecisiete tienen los apellidos que copié del expediente del 79. Las mismas casas."),
        M(["bandera:salcedo_sabe_cajas"], "«Lo de las cajas lo subí arriba, como te dije. No me han contestado. Tampoco me han dicho que no.»"),
        M(["bandera:salcedo_nego_llave"], "«Y lo de la llave del archivo, olvídalo. Ya no queda archivo.»")],
    "d15_mara_torre": [
        M(["bandera:rechazo_gobierno"], "«El sábado me dijo que la torre era suya. Por eso hoy traigo la cinta métrica.»"),
        M(["bandera:expediente_entregado"], "«El expediente llegó a Madrid. Me encargan que le dé las gracias. No me han dicho por qué.»"),
        M(["bandera:registro_cabana"], "El cajón del escritorio cierra hoy mejor que ayer. Alguien lo ha arreglado al volver a mirarlo.")],
    "d15_iglesia": [
        M(["bandera:secreto_maruja", "!bandera:eusebio_delatado"], "Maruja me sostiene la mirada un momento de más. Sigo sin decírselo a nadie. Ella sigue sin creer que dure."),
        M(["bandera:eusebio_con_elena"], "Maruja se sienta lejos. Eusebio está con la médica desde que hablé."),
        M(["bandera:remedios_trato_justo"], "Remedios me guarda el sitio con el bolso.")],
    "d15_trampilla": [
        M(["bandera:noto_aire_tibio"], "Es el aire templado de la alcantarilla y de la tabla suelta del porche. Venía de aquí."),
        M(["bandera:dos_golpes"], "Los dos golpes de las tres y diez. Empiezo a saber desde dónde subían."),
        M(["bandera:julian_vivo_pista"], "Cuando pregunté por Julián en el canal cinco contestó otra voz, más joven. Esta."),
        M(["bandera:oyo_pitidos"], "Y los pitidos de la otra madrugada, los de cuatro minutos. Abajo siguen sonando, sin radio.")],
    "d15_noche_larga": [
        M(["bandera:gato_dentro"], "El gato sale de debajo de la estufa, mira la puerta y bufa. A uno solo. No sé a cuál."),
        M(["bandera:echo_gato"], "El gato está con ellos, en brazos de un crío. A él sí le abrieron."),
        M(["bandera:paso_hambre"], "Ya pasamos hambre el otro día, y éramos menos.")],
    "d16_cinta": [
        M(["bandera:oyo_danielito|bandera:oyo_misa_abuelo"], "Esta semana ya le he oído: en la radio de la furgoneta, en la boca de uno que dormía. Aquí, por lo menos, sé que es él.")],
    "d16_cuaderno": [
        M(["bandera:elena_certificados"], "Elena firmó tres certificados en el 79. Aquí pone qué había debajo de la palabra."),
        M(["bandera:carta_sin_abrir"], "La carta del sótano sigue cerrada, dentro, de marcapáginas.")],
    "d16_emisora": [
        M(["bandera:posdata_escrita"], "A Sofía le escribí dos caras del tiempo y de la niebla. De esto, nada."),
        M(["bandera:apunto_matricula"], "Tengo una matrícula apuntada. Las matrículas se entienden bien por radio."),
        M(["bandera:copia_nombres"], "Y los nombres del 79, copiados a mano.")],
    "d16_palanca": [
        M(["bandera:pajaro_enterrado"], "Junto a la leñera, la piedra del pájaro sigue en su sitio."),
        M(["bandera:posdata_escrita"], "La carta para Sofía salió el viernes. Llegará cuando esto ya esté decidido."),
        M(["bandera:trampilla_candado"], "La llave del candado pesa en el bolsillo, junto a la del abuelo.")],
}
for _c in BARAJA:
    _c["matices"] += ECOS.get(_c["id"], [])
assert all(k in [c["id"] for c in BARAJA] for k in ECOS)


# ------------------------------------------------------------------------------------------------------------ salida
def escribir_cartas():
    for c in BARAJA:
        with open(os.path.join(CARTAS, c["id"] + ".json"), "w", encoding="utf-8") as f:
            json.dump(c, f, ensure_ascii=False, indent=2)
            f.write("\n")


CABECERA = """# THE FOG — Guion maestro · Domingo 15 y lunes 16

Parte de `docs/coordinacion/GUION_MAESTRO.md`. Completa `DIAS.md`, que dejaba estos dos días «en esquema». Lo genera
`tools/eventos/dias_15_16.py` junto con las cartas: si se retoca un texto, se retoca allí.

**Todo es propuesta del coordinador (4/12/2026), pendiente de aprobar por Josemi.** Lo que más pide su visto bueno:

1. **Julián es la voz del turno de noche** y sigue en el cuarto de los extractores, bajo la torre (`d15_trampilla`). Lo
   apuntaban ya las tarjetas de epílogo; aquí se hace jugable. Si no se aprueba, se retira esa carta y nada más cambia.
2. **Cómo mueren Elena, Fred y Salcedo.** Los tres por algo que Daniel hizo o calló el domingo, y los tres se pueden evitar.
3. **Qué pide cada salida de la palanca** (tabla del final).

## Por qué hacía falta

El simulador decía que **18 de los 20 finales eran inalcanzables**: nadie ponía `final_purga`, `final_cuarentena`,
`final_se_van` ni `daniel_infectado`, y nadie podía morir. Estos dos días son los que deciden.

## Domingo 15 · «Precio»

**El pueblo:** lo que queda de Valdara cabe en la iglesia. **Lo que el jugador debe sentir:** que todos le ponen precio
a algo suyo y que mañana a las diez se acaba el plazo. Cada uno de los que hoy le piden algo estará esa noche al pie de
la torre.

| Fase | Siempre | Si… |
|---|---|---|
| Mañana | **`d15_varela`** (Varela en persona: compra lo del abuelo y pone el plazo) | `d15_salcedo_lista` (los diecisiete que faltan; Salcedo quiere bajar solo a la calle sur) |
| Día | **`d15_mara_torre`** (el Gobierno pide la torre) · **`d15_iglesia`** (misa sin cura: «¿por el monte se sale?») | — |
| Tarde | **`d15_dos_llaves`** (el plan de la purga; solo si se entró en casa del abuelo) | `d15_fred_lampara` (Fred baja esta noche por la dos) · `d15_elena_estufa` (el dispensario sin luz) · `d15_trampilla` (el turno de noche, bajo la torre) |
| Noche | **`d15_noche_larga`** (nueve en el porche, seis camas) | las cartas de noche de siempre |

## Lunes 16 · «La palanca»

**Lo que el jugador debe sentir:** que todo lo que hizo en cinco días está al pie de la torre a las diez menos cinco,
mirando hacia arriba.

| Fase | Siempre | Si… |
|---|---|---|
| Mañana | **`d16_cinta`** (la última cinta; solo con el sótano abierto) | Lo que dejó el domingo: `d16_salcedo_canal` · `d16_fred_casco` · `d16_dispensario` |
| Día | **`d16_cuaderno`** (giro 1: en qué manos queda) | — |
| Tarde | **`d16_ultima_dosis`** (giro 2; solo si queda ampolla) | `d16_emisora` (contarlo por el canal de socorro) |
| Noche | **`d16_palanca`** (giro 3) | — |
| Madrugada | `cierre_parte` (ya existía) y el final | — |

## Quién muere y por qué (rastreable y evitable)

| Quién | Qué lo siembra el domingo | Cómo se evita | Carta del lunes |
|---|---|---|---|
| Salcedo | Baja solo de noche a contar la calle sur (`salcedo_bajo_solo`) | «Espera a que amanezca» o «Bajo contigo» | `d16_salcedo_canal` → `salcedo_muerto` |
| Fred | Baja solo por la galería 2 (`fred_bajo_domingo`) | Ir con él, quitarle la lámpara o enseñarle el plan de la purga | `d16_fred_casco` → `fred_muerto` |
| Elena | El dispensario se queda a oscuras con siete enfermos (`elena_a_oscuras`) | Un bidón, o subirlos al cuartel | `d16_dispensario` → `elena_muerta` |

## La palanca: qué pide cada salida

| Salida | Se enseña si… | Además exige | Final |
|---|---|---|---|
| «Las dos llaves. A la vez» | Daniel conoce la purga (`plan_purga` o la cinta oída) | — (si falta verdad ≥ 6, el cuaderno o la otra mano, sale E) | A o E |
| Firmar a Varela | Varela vino (`varela_visto`) | lealtad a Vértice ≥ 2, o el trato de los bidones, o el cuaderno o el frasco vendidos, o el candado en la trampilla, o no queda gasolina | B (`torre_vertice`) |
| Firmar a Mara | Mara vino (`oferta_gobierno`) | lealtad al Gobierno ≥ 1, o trato con ella, o el cuaderno entregado (a ella o a Salcedo), o haberle contado todo a Salcedo, o no queda gasolina | B (`torre_gobierno`) |
| Bajar la palanca | Hay camino o hay pueblo: `camino_postes`, `pueblo` ≥ 3, abrió 4 veces o abrió a todos la noche larga | — | C |
| [Quedarme en la silla] | Siempre. También si se acaba el tiempo | — | D |

## Daniel infectado

Lo deriva `_memoria.json` de la exposición (no hay carta: Daniel no se entera de golpe). La última ampolla, puesta a él,
lo devuelve. Los umbrales están en ese archivo y los mide el simulador.

## Las cartas
"""


def markdown():
    out = [CABECERA]
    for c in BARAJA:
        cuando = "encadenada (la abre otra carta)" if c["soloEncadenada"] else ("obligatoria" if c["obligatoria"] else "peso %g" % c["peso"])
        conds = " · ".join("`" + x + "`" for x in c["condiciones"]) or "ninguna"
        out.append("\n### `%s` — %s (%s)\n" % (c["id"], c["titulo"], c["tipoDecision"]))
        out.append("Día %s · %s · %s. Condiciones: %s.%s\n" % (", ".join(map(str, c["dias"])), ", ".join(c["fases"]), cuando, conds,
                                                           (" Presión: %d s." % c["presionSegundos"]) if c["presionSegundos"] else ""))
        out.append("> " + c["texto"].replace("\n\n", "\n>\n> ") + "\n")
        for v in c["variantes"]:
            out.append("- **Variante** si `%s`: «%s»" % (" & ".join(v["condiciones"]), v["texto"].replace("\n\n", " ")))
        for m in c["matices"]:
            out.append("- Si `%s`: «%s»" % (" & ".join(m["condiciones"]), m["texto"]))

        def tabla(opciones):
            out.append("\n| Opción | Efectos | Lo que pasa |\n|---|---|---|")
            for o in opciones:
                ef = " · ".join("`" + e + "`" for e in o["efectos"]) or "—"
                if o.get("visibleSi"):
                    ef += " (solo se enseña con " + ", ".join("`" + x + "`" for x in o["visibleSi"]) + ")"
                if o["condiciones"]:
                    ef += " (pide " + ", ".join("`" + x + "`" for x in o["condiciones"]) + ")"
                if o["abre"]:
                    ef += " · abre `" + o["abre"] + "` al día siguiente"
                out.append("| %s | %s | %s |" % (o["texto"], ef.replace("|", "\\|"), o["resultado"]))
        tabla(c["opciones"])
        for v in c["variantes"]:
            if v.get("opciones"):
                out.append("\nOpciones de la variante `%s`:" % " & ".join(v["condiciones"]))
                tabla(v["opciones"])
        out.append("\n_Nota:_ " + c["nota"].split(c["id"] + ". ", 1)[-1] + "\n")
    return "\n".join(out) + "\n"


def main():
    ids = [c["id"] for c in BARAJA]
    assert len(ids) == len(set(ids)), "ids repetidos"
    for c in BARAJA:
        for o in c["opciones"]:
            assert len(o["texto"].replace("«", "").replace("»", "").split()) <= 8, c["id"] + ": opción larga: " + o["texto"]
            if o["abre"]:
                assert o["abre"] in ids, c["id"] + " abre una carta que no existe: " + o["abre"]
    escribir_cartas()
    ruta = os.path.join(RAIZ, "docs", "coordinacion", "guion", "DIAS_15_16.md")
    with open(ruta, "w", encoding="utf-8") as f:
        f.write(markdown())
    print(len(BARAJA), "cartas ·", ruta)


if __name__ == "__main__":
    main()
