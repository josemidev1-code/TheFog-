#!/usr/bin/env python3
"""
LA VENTANA — el mundo de fuera (coordinador, 2/12/2026).

Escribe Assets/Resources/Vistas/mundo_ventana.json, que lee Assets/Scripts/Vistas/Nucleo/MundoVentana.cs.
Cada suceso dura horas de juego y cambia por etapas; lo que aparece se queda aunque se cierre la ventana.

  S(id, nombre, fases, horas, sitios, dur, etapas, ida=..., ...)
  E(desde_horas, pieza, [líneas al verla], [líneas si sigue igual], brilla=False, susto=None)

Fases: 0 naturaleza (prólogo y jueves), 1 señales (viernes), 2 restos (sábado), 3 presencias (sábado noche en adelante).
Antes del viernes no hay infectados ni rastros de ellos (decisión de Josemi).
Las piezas son las imágenes que faltan: Resources/Retratos/vm_<pieza>_<sitio>[_noche] (ver docs/hilos/ventana.md).

Uso: python3 tools/ventana/mundo_ventana.py   (escribe el JSON y la lista de piezas)
"""
import json
import os

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SALIDA = os.path.join(RAIZ, "Assets", "Resources", "Vistas", "mundo_ventana.json")
PIEZAS = os.path.join(RAIZ, "tools", "ventana", "piezas_ventana.json")

# Sitios: distancias de tools/ventana/composicion_ventana.json (proyección del mapa real desde la ventana).
SITIOS = [
    ("cristal", 0.0, "en el propio cristal o el alféizar"),
    ("cerca", 4.7, "la hierba de delante de la casa, a cinco pasos, junto a la furgoneta"),
    ("pozo", 9.6, "junto al pozo, a la derecha"),
    ("centro", 10.1, "el centro de la explanada, entre la ventana y el carro"),
    ("arbol", 11.0, "el árbol seco de la izquierda (en el mapa, a once metros, el primero del cono)"),
    ("poste", 16.0, "al pie del primer poste del tendido, y el poste mismo"),
    ("linde", 23.3, "la linde del claro, al pie de los primeros árboles"),
    ("ramal", 26.7, "el ramal hacia la torre, entre el primer y el segundo poste"),
    ("linde_lejos", 28.5, "la linde por el lado del ramal"),
    ("monte", 90.0, "las lomas del fondo, por encima de los árboles"),
    ("torre", 100.0, "la torre, a lo lejos, al final del tendido"),
]

SUCESOS = []
_lid = {}


# Frases que nombran un sitio: solo valen cuando el suceso está ahí («sitio:» en sus condiciones). Trozo exacto → sitio.
EN = [
    ("Un hombre con traje amarillo entre los pinos de la linde", "linde_lejos"), ("Un hombre andando por la linde", "linde_lejos"),
    ("Una sábana blanca enganchada en el árbol seco", "arbol"), ("Una zapatilla de niño en mitad del claro", "centro"),
    ("Un abrigo de mujer colgado de una rama del árbol seco", "arbol"), ("En la linde hay un bulto envuelto", "linde"),
    ("Alguien de pie en mitad del claro con una manta", "centro"), ("Un niño en mitad del claro", "centro"),
    ("Un cuervo en mitad del claro", "centro"), ("Una bota de mina en la linde", "linde"),
    ("Un arrendajo chillando en la linde", "linde"),
    ("Un búho en lo alto del poste", "poste"), ("Un cárabo en una rama del árbol seco", "arbol"), ("La chaqueta del árbol chorrea", "arbol"),
    ("Jabalíes en la linde, hozando", "linde"), ("Al final de la linde, un perro gris", "linde_lejos"),
    ("junto al pozo", "pozo"), ("al pie del pozo", "pozo"), ("en la explanada", "centro"), ("en el árbol seco", "arbol"),
    ("del árbol seco", "arbol"), ("Al pie del árbol seco", "arbol"), ("en el poste de la luz", "poste"),
    ("colgada del poste", "poste"), ("La chaqueta del poste", "poste"), ("en el tendido", "poste"), ("Cuervos en el tendido", "poste"),
    ("junto a la furgoneta", "cerca"), ("delante de la furgoneta", "cerca"), ("casi en el porche", "cerca"),
    ("en el barro, delante de la casa", "cerca"), ("delante de la casa. Boca arriba", "cerca"),
    ("cruzando la explanada", "centro"), ("en el ramal", "ramal"), ("por el ramal", "ramal"), ("en el camino de la torre", "ramal"),
    ("por el camino de la torre", "ramal"), ("En la loma", "monte"), ("Arriba, recortado", "monte"),
    ("debajo del carro", "centro"), ("al borde de la luz", "centro"),
    ("al otro lado del cristal", "cerca"), ("delante de la ventana", "cerca"),
    ("tirado en la explanada", "centro"), ("Un corzo tumbado en el claro", "centro"), ("Un caballo en el claro", "centro"),
    ("Un caballo sin montura en la linde", "linde"), ("Un corzo muerto en la linde", "linde"), ("tumbado en la linde", "linde"),
    ("en la linde. Desde aquí", "linde"), ("junto a la linde", "linde"), ("en una rama, en la linde", "linde"),
    ("Dos cazadores en la linde", "linde_lejos"), ("Una lámpara de carburo encendida en la linde", "linde_lejos"),
    ("Un abrigo de paño en la linde", "linde"), ("Alguien en la linde con una manta", "linde"), ("Un niño en la linde", "linde"),
    ("El niño sigue en la linde", "linde"), ("Un arrendajo en el árbol seco", "arbol"),
    ("Un tejón olisqueando al pie del pozo", "pozo"), ("Ha dejado un agujero al pie del pozo", "pozo"),
    ("hocicando al pie del pozo", "pozo"), ("Hay un búho en el poste", "poste"), ("El poste parece más alto sin él", "poste"),
    ("Un cárabo en el árbol seco", "arbol"), ("Una piara entera en la explanada", "centro"), ("Una liebre en la explanada", "centro"),
    ("en el retrovisor", "cerca|centro"), ("Una bandada de cuervos en la explanada", "centro"),
    ("Pájaros muertos en la explanada", "centro"), ("Hay gorriones muertos delante de la casa", "cerca"),
    ("Huellas en el barro, delante de la casa", "cerca"), ("Una bota en el ramal", "ramal"), ("Hay una bota de agua en el camino", "ramal"),
    ("La bota sigue en el ramal", "ramal"), ("Hay una chaqueta colgada del poste", "poste"), ("Una chaqueta en una rama baja", "arbol"),
    ("Un cuervo comiendo algo en la linde", "linde"), ("Un cuervo picotea un bulto oscuro junto a la linde", "linde"),
    ("Un hombre con un traje amarillo y careta, en el ramal", "ramal"), ("Uno con traje de goma y mascarilla de gas, en el camino", "ramal"),
    ("Un hombre sube por el ramal", "ramal"), ("Alguien camina por el camino de la torre", "ramal"), ("El hombre ya no está en el ramal", "ramal"),
    ("Hay un jabalí abierto en la explanada", "centro"), ("Un jabalí muerto junto al pozo", "pozo"), ("El jabalí grande, el de la piara, tumbado en la linde", "linde"),
    ("Hay un perro muerto delante de la furgoneta", "cerca"), ("Un perro muerto en la explanada", "centro"),
    ("Una zapatilla de niño en el barro, delante de la casa", "cerca"), ("Un abrigo de mujer tirado en la explanada", "centro"),
    ("El árbol seco está lleno de cuervos", "arbol"), ("Hay alguien al otro lado del cristal", "cerca"),
    ("Alguien de pie en el barro, delante de la ventana", "cerca"), ("Un hombre al borde de la luz", "centro"),
    ("Alguien con una lámpara de minero en el ramal", "ramal"), ("Un zorro cruza bajo, pegado al suelo, junto a la furgoneta", "cerca"),
    ("Hay un corzo junto a la furgoneta", "cerca"), ("Jabalíes hozando junto al pozo", "pozo"),
    ("Jabalíes junto a la furgoneta", "cerca"), ("Dos jabalíes casi en el porche", "cerca"),
    ("Una corza y su cría cruzan el claro", "centro"), ("Un sabueso con collar", None),
    ("Una sábana enganchada en una rama, en la linde", "linde"), ("Al pie del árbol seco hay un bulto", "arbol"),
    ("El bulto del árbol sigue ahí", "arbol"), 
    ("Pisadas descalzas, profundas, cruzando la explanada", "centro"), ("El perro de la cadena sigue ahí. Se ha tumbado debajo del carro", "centro"),
]


def sitio_de(texto):
    for trozo, sitio in EN:
        if sitio and trozo in texto: return "sitio:" + sitio
    return None


def L(base, textos, cond=None):
    """Líneas con id propio. Un texto puede ser (texto, [condiciones]) o (texto, [condiciones], peso)."""
    out = []
    for t in textos:
        c, p = [], 1.0
        if isinstance(t, tuple):
            if len(t) > 1: c = list(t[1])
            if len(t) > 2: p = t[2]
            t = t[0]
        n = _lid.get(base, 0)
        _lid[base] = n + 1
        d = {"id": f"{base}_{n}", "texto": t}
        cc = list(cond or []) + c
        si = sitio_de(t) if not base.startswith(("vacio", "ambiente", "recuerdo", "comun")) else None
        if si and si not in cc: cc.append(si)
        if cc: d["condiciones"] = cc
        if p != 1.0: d["peso"] = p
        out.append(d)
    return out


def E(desde, pieza, lineas, sigue=(), brilla=False, susto=None, hueco=0.0):
    return {"desde": desde, "pieza": pieza, "brilla": brilla, "susto": susto, "hueco": hueco,
            "_lineas": list(lineas), "_sigue": list(sigue)}


def S(id, nombre, fases, horas, sitios, dur, etapas, ida=(), peso=1.0, pesos=None, cond=None, descanso=12.0,
      una_vez=False, importancia=1, susto=None, hueco=0.0, efectos=None, despues=None, prob_despues=0.0, al_mirar=0.0):
    s = {"id": id, "nombre": nombre, "faseMin": fases[0], "faseMax": fases[1],
         "horas": horas.split() if horas else [], "condiciones": list(cond or []), "peso": peso,
         "pesos": list(pesos or []), "sitios": sitios.split(), "durMin": dur[0], "durMax": dur[1],
         "unaVez": una_vez, "descanso": descanso, "importancia": importancia, "susto": susto, "hueco": hueco,
         "efectos": list(efectos or []), "despues": despues, "probDespues": prob_despues, "alMirar": al_mirar}
    et = []
    for k, e in enumerate(etapas):
        x = {kk: vv for kk, vv in e.items() if not kk.startswith("_")}
        x["lineas"] = L(f"{id}_{k}", e["_lineas"])
        x["sigue"] = L(f"{id}_{k}s", e["_sigue"])
        et.append(x)
    s["etapas"] = et
    s["ida"] = L(f"{id}_ida", ida)
    SUCESOS.append(s)


NAT = [1.0, 0.7, 0.35, 0.12]      # la naturaleza se va retirando
NAT_POCO = [1.0, 0.5, 0.15, 0.0]

# =====================================================================================================================
# FASE 0 · NATURALEZA (y sigue después, cada vez menos)
# =====================================================================================================================

S("corzo_linde", "el corzo", (0, 2), "manana tarde", "linde linde_lejos", (0.3, 1.2), [
    E(0, "corzo", [
        "Un corzo en la linde. Hace como que no me ve. Yo hago lo mismo.",
        "Un corzo, quieto, con las orejas hacia la casa. Si respiro fuerte, se va.",
        "Hay un corzo comiendo en la linde. Levanta la cabeza cada tres bocados. Cuenta algo.",
        ("Un corzo en la linde. Cojea de la mano izquierda. Los perros de algún cazador, seguramente.", ["fase>=1"]),
    ], [
        "El corzo sigue. Ya no levanta la cabeza: ha decidido que no soy nada.",
        "Sigue ahí el corzo. Mastica mirando hacia el monte, no hacia mí.",
    ])], ida=[
        "El corzo se ha ido. No lo he visto irse. Nunca se les ve irse.",
        "Donde estaba el corzo solo queda la hierba aplastada.",
    ], pesos=NAT, descanso=8)

S("corzos_cria", "la corza y la cría", (0, 1), "manana dia", "linde centro", (0.4, 1.0), [
    E(0, "corza_cria", [
        "Una corza con la cría del año. La cría mira la casa. La madre mira a la cría.",
        "Una corza y su cría cruzan el claro, despacio. En noviembre ya no deberían ir juntas.",
    ], [
        "La corza y la cría siguen. La cría ha aprendido a no mirar.",
    ])], ida=["La corza y la cría ya no están. Mejor para ellas."], pesos=NAT_POCO, descanso=30)

S("corzo_furgoneta", "el corzo", (0, 1), "manana", "cerca", (0.2, 0.6), [
    E(0, "corzo_cerca", [
        "Hay un corzo junto a la furgoneta. Me mira como si el intruso fuera yo.",
        "Un corzo olisqueando la rueda de la furgoneta. Le gusta el gasoil o la sal del barro.",
    ], [
        "El corzo no se va de la furgoneta. Si me la raya, le cobro.",
    ])], ida=["El corzo se ha ido. Ha dejado una huella perfecta en el barro de la rueda."], pesos=NAT_POCO, descanso=24,
    importancia=2, al_mirar=0.04)

S("jabalies_hozando", "los jabalíes", (0, 2), "tarde noche", "centro linde pozo", (0.5, 1.5), [
    E(0, "jabalies", [
        "Jabalíes hozando junto al pozo. Cuando tienen hambre, bajan. Cuando tienen miedo, también.",
        "Jabalíes en la linde, hozando entre los primeros pinos. Se oyen los resoplidos desde aquí.",
        "Tres jabalíes levantando el claro. El grande hace guardia mientras los otros comen.",
        "Una piara entera en la explanada. Hacen ruido de cerdos de casa, que es lo que son con más pelo.",
        ("Jabalíes hozando. No paran aunque dé golpes en el cristal. Antes paraban.", ["fase>=1"]),
    ], [
        "Siguen los jabalíes. Ya han hecho media explanada.",
        "Los jabalíes siguen a lo suyo. El grande me ha mirado una vez y ha decidido que no.",
    ])], ida=[
        "Se han ido los jabalíes. Han dejado la explanada como si la hubieran arado.",
        "Ni rastro de los jabalíes, salvo la tierra vuelta. Huele a tierra desde aquí.",
    ], pesos=NAT, descanso=10, despues="claro_levantado", prob_despues=0.8)

S("claro_levantado", "la tierra levantada", (0, 3), "", "centro linde pozo", (6.0, 16.0), [
    E(0, "tierra_hozada", [
        "Han levantado el claro esta noche. Jabalíes. Espero que fueran jabalíes.",
        "La explanada, hozada a trozos. Parece que la ha bombardeado alguien pequeño.",
    ], [
        "La tierra hozada sigue ahí. Con la humedad se ha puesto negra.",
    ])], ida=["La tierra levantada ya ni se nota. La hierba vuelve a todo."], peso=0.0, descanso=0)

S("jabalina_rayones", "la jabalina", (0, 1), "tarde", "linde centro", (0.4, 1.0), [
    E(0, "jabalina_rayones", [
        "Una jabalina con rayones detrás. Cinco, seis. Van en fila como a misa.",
        "Jabalina con crías rayadas. Tarde para rayones; algo ha ido mal este año en el monte.",
    ], [
        "La jabalina sigue con los rayones. Uno se queda atrás y vuelve corriendo.",
    ])], ida=["La jabalina se ha llevado a sus rayones. Han dejado la linde temblando."], pesos=NAT_POCO, descanso=40)

S("zorro_cruza", "el zorro", (0, 2), "tarde noche madrugada", "cerca centro", (0.15, 0.5), [
    E(0, "zorro", [
        "Un zorro cruza bajo, pegado al suelo, junto a la furgoneta. Lleva algo en la boca.",
        "El zorro. Para en mitad del claro, me mira, sigue. Él también tiene trabajo.",
        ("Un zorro cruza la luz de la bombilla y vuelve a cruzarla al revés. Como si se le hubiera olvidado algo.", ["luz"]),
    ], [
        "El zorro sigue ahí, sentado, como un perro que espera que le abran.",
    ])], ida=["El zorro se ha ido. Seguramente con algo mío."], pesos=NAT, descanso=10, al_mirar=0.02)

S("zorro_ojos", "los ojos", (0, 2), "noche madrugada", "centro linde", (0.2, 0.7), [
    E(0, "ojos_suelo", [
        "Dos ojos verdes a ras de suelo, justo donde acaba la luz. Un zorro. Seguramente.",
        "Unos ojos que devuelven la luz, bajos, quietos. Parpadean. Los zorros parpadean.",
    ], [
        "Los ojos siguen ahí. A ras de suelo. Eso es lo importante: a ras de suelo.",
    ], brilla=True)], ida=["Ya no están los ojos. Ojalá fueran los de antes, no otros."], pesos=NAT, descanso=10,
    cond=["luz"], al_mirar=0.05)

S("tejon", "el tejón", (0, 1), "noche madrugada", "cerca pozo", (0.2, 0.6), [
    E(0, "tejon", [
        "Un tejón olisqueando al pie del pozo. Anda como un viejo con las manos atrás.",
        "Un tejón. Hace años que no veía uno. Antes los mataban en la carretera de La Carbonera.",
    ], ["El tejón sigue cavando. Paciente. Los tejones no tienen prisa ni por morirse."])],
    ida=["El tejón se ha ido. Ha dejado un agujero al pie del pozo como un puño."], pesos=NAT_POCO, descanso=30,
    cond=["luz"])

S("liebre", "la liebre", (0, 1), "manana tarde madrugada", "centro linde", (0.1, 0.4), [
    E(0, "liebre", [
        "Una liebre en la explanada, sentada, con las orejas como antenas. Escucha algo que yo no oigo.",
        "Una liebre. Se para cada dos saltos a escuchar. No se fía de nada. Hace bien.",
    ], ["La liebre sigue quieta. Tanto, que parece un terrón."])],
    ida=["La liebre se ha ido. Sin carrera, sin nada. Estaba y no está."], pesos=NAT_POCO, descanso=16, al_mirar=0.02)

S("lobo_loma", "el lobo", (0, 1), "madrugada manana", "monte linde_lejos", (0.2, 0.6), [
    E(0, "lobo", [
        "En la loma, un perro grande y gris que no es un perro. Mira hacia aquí. Se va sin prisa.",
        "Un lobo. Arriba, recortado. El abuelo decía que si lo ves tú primero, ganas tú. No sé qué se gana.",
        "Al final de la linde, un perro gris, grande, sentado. Mira la casa. Los perros del pueblo no suben solos hasta aquí.",
    ], ["El lobo sigue en la loma. No viene, no se va. Espera algo que no soy yo."])],
    ida=["El lobo ya no está en la loma. No lo voy a contar en el pueblo: me dirían que fue un perro."],
    pesos=[1.0, 0.6, 0.0, 0.0], una_vez=True, importancia=4, al_mirar=0.015)

S("buho_poste", "el búho", (0, 2), "noche madrugada", "poste arbol", (0.4, 2.0), [
    E(0, "buho", [
        "Hay un búho en el poste de la luz. Gira la cabeza cada vez que me muevo.",
        "Un búho en lo alto del poste, quieto como una pieza más. Solo se mueve cuando yo me muevo.",
        "Un cárabo en una rama del árbol seco. Hincha las plumas. Parece un viejo con abrigo.",
        "Un cárabo en el árbol seco. Lo he oído antes de verlo. Lo he oído toda la noche.",
    ], [
        "El búho sigue. Me mira mejor de lo que yo le miro a él.",
        "Sigue el búho. Si se va el búho, me preocupo.",
    ])], ida=["Se ha ido el búho. El poste parece más alto sin él."], pesos=NAT, descanso=6, cond=["luz"])

S("cuervos_claro", "los cuervos", (0, 3), "manana dia tarde", "centro arbol poste", (0.3, 1.5), [
    E(0, "cuervos", [
        "Cuervos en el árbol seco. Cuatro. Hablan entre ellos como en la puerta de la iglesia.",
        "Una bandada de cuervos en la explanada, andando a saltitos. Buscan algo. No lo encuentran aquí.",
        ("Cuervos. Más que ayer. No hacen ruido: eso es nuevo.", ["fase>=1"]),
    ], [
        "Los cuervos siguen. Uno se ha puesto en la furgoneta, en el retrovisor. Me ve en él.",
        "Siguen los cuervos. Callados.",
    ])], ida=["Los cuervos se han ido todos a la vez, hacia el monte. Como si los hubieran llamado."],
    pesos=[1.0, 1.0, 0.7, 0.4], descanso=6)

S("urracas_carro", "las urracas", (0, 1), "manana dia", "centro", (0.3, 1.0), [
    E(0, "urracas", [
        "Dos urracas en el carro, discutiendo. Una tiene algo que brilla. La otra lo quiere.",
        "Urracas en el carro. Se llevan todo lo que brilla. En casa no les dejo nada a mano.",
    ], ["Siguen las urracas. Han ganado la discusión las dos."])],
    ida=["Se han ido las urracas. Han dejado el carro con cara de saqueado."], pesos=NAT_POCO, descanso=20)

S("pito_arbol", "el pito real", (0, 1), "manana dia", "arbol", (0.3, 1.0), [
    E(0, "pito", [
        "Un pito real en el árbol seco, verde y rojo como un payaso. Picotea el tronco. Algo vive dentro.",
        "Un pájaro carpintero dándole al árbol seco. Sabe lo que hace: ese árbol está hueco desde hace años.",
    ], ["Sigue el pito real con el árbol. Lo va a tirar él solo."])],
    ida=["El pito real se ha ido. El árbol tiene un agujero más."], pesos=NAT_POCO, descanso=20)

S("petirrojo_alfeizar", "el petirrojo", (0, 1), "manana dia", "cristal", (0.1, 0.4), [
    E(0, "petirrojo", [
        "Un petirrojo en el alféizar, a un palmo de mi cara. Me mira de lado. Los petirrojos no tienen miedo.",
        "Un petirrojo se ha posado fuera, en el alféizar. Se infla con el frío. Parece una manzana con patas.",
    ], ["El petirrojo sigue ahí. Le he puesto nombre. No lo voy a decir."])],
    ida=["Se ha ido el petirrojo. El alféizar se ha quedado más frío."], pesos=NAT_POCO, descanso=24, importancia=2, al_mirar=0.05)

S("aguila_poste", "la ratonera", (0, 1), "dia tarde", "poste", (0.3, 1.2), [
    E(0, "ratonera", [
        "Un águila ratonera en el poste, mirando la explanada. Si yo fuera ratón, me mudaría.",
        "Una ratonera en el poste. Se lanza, falla, vuelve al poste con cara de que no ha pasado nada.",
    ], ["La ratonera sigue en el poste, esperando su ratón."])],
    ida=["Se ha ido la ratonera. Algún ratón ha tenido peor tarde que yo."], pesos=NAT_POCO, descanso=20)

S("vaca_suelta", "la vaca", (0, 1), "manana dia tarde", "centro linde", (1.0, 3.0), [
    E(0, "vaca", [
        "Una vaca en el claro. Parda, con cencerro. De alguien de Valdara que no ha subido a por ella.",
        "Hay una vaca comiendo en la explanada como si fuera suya. Lleva la marca de los Arias en la oreja.",
        ("Una vaca suelta. Nadie ha subido a buscarla. En Valdara una vaca no se pierde: se busca hasta debajo de las piedras.", ["fase>=1"]),
    ], [
        "La vaca sigue. El cencerro suena cada vez que arranca hierba.",
        "Sigue la vaca. Si se queda a dormir, le cobro.",
    ])], ida=["Se ha ido la vaca. Se oye el cencerro, cada vez más lejos, hacia el monte."], pesos=[0.6, 0.8, 0.3, 0.0],
    descanso=36, importancia=2)

S("caballo_suelto", "el caballo", (0, 1), "manana tarde", "linde centro", (0.6, 2.0), [
    E(0, "caballo", [
        "Un caballo sin montura en la linde. Lleva la cabezada puesta y la cuerda arrastrando. Se ha soltado de algún sitio.",
        "Un caballo en el claro. Sudado, con espuma en el pecho. Ha corrido mucho y desde lejos.",
    ], ["El caballo no se va. Tiembla. Cada poco mira hacia el monte."])],
    ida=["El caballo se ha ido. La cuerda ha dejado una raya en el barro."], pesos=[0.3, 0.6, 0.0, 0.0], una_vez=True,
    importancia=3)

S("perro_caza_perdido", "el perro de caza", (0, 1), "manana dia tarde", "centro linde cerca", (0.5, 2.0), [
    E(0, "perro_caza", [
        "Un perro de caza, perdido. Lleva cascabel. Va de un lado a otro con el hocico en el suelo.",
        "Un sabueso con collar de cascabel. Se ha despistado de la cuadrilla del domingo. Hoy no es domingo.",
    ], ["El perro sigue buscando a alguien que no soy yo."])],
    ida=["Se ha ido el perro. Se oye el cascabel un rato, luego nada."], pesos=[0.6, 0.6, 0.0, 0.0], descanso=48)

S("cazadores_linde", "los cazadores", (0, 0), "manana", "linde_lejos ramal", (0.3, 1.0), [
    E(0, "cazadores", [
        "Dos cazadores en la linde, con los perros atados. Van hacia Las Peñas. Ninguno mira la casa.",
        "Cazadores. Chaleco naranja, escopeta abierta al hombro. Me saluda uno con la mano. Le saludo.",
    ], ["Los cazadores siguen hablando en la linde. Uno se ríe muy alto."])],
    ida=["Se han ido los cazadores. A esta hora ya estarán en las Peñas, o en el bar."], peso=0.6, descanso=48)

S("polilla_cristal", "la polilla", (0, 3), "noche madrugada", "cristal", (0.3, 1.5), [
    E(0, "polilla", [
        "Una polilla grande contra el cristal, por fuera. Quiere entrar. Todo quiere entrar.",
        "Una polilla da golpecitos en el cristal. Toc. Toc. Paciente.",
    ], ["La polilla sigue. Ya no da golpes: solo está, pegada, con las alas abiertas."])],
    ida=["Se ha ido la polilla. Ha dejado un polvillo gris en el cristal, como un dedo."], pesos=[1.0, 1.0, 0.6, 0.6],
    descanso=8, cond=["luz"], al_mirar=0.05)

S("arana_marco", "la araña", (0, 3), "", "cristal", (4.0, 14.0), [
    E(0, "arana", [
        "Una araña ha tejido en la esquina del marco, por fuera. Con el vaho se ve cada hilo.",
        "Hay una telaraña nueva en la cruz de la ventana. Gotitas en cada hilo. Bonita, la cabrona.",
    ], ["La araña sigue en su esquina. Ha cazado algo pequeño. Lo envuelve sin prisa."]),
    E(3, "arana", ["La telaraña tiene ya tres bultos envueltos. La araña no se ha movido."],
      ["La araña de la esquina. Me ha visto más días que nadie."])],
    ida=["La telaraña está rota. La araña ya no está. Algo grande ha pasado pegado a la casa."],
    pesos=[0.8, 0.8, 0.8, 0.8], descanso=40)

S("sapo_escalon", "el sapo", (0, 1), "noche madrugada", "cerca", (0.3, 1.5), [
    E(0, "sapo", [
        "Un sapo en el barro, delante de la casa. Gordo, quieto, con cara de alcalde.",
        "Un sapo junto a la rueda de la furgoneta. En noviembre deberían estar enterrados. A lo mejor él tampoco puede dormir.",
    ], ["Sigue el sapo. Ni pestañea."])],
    ida=["El sapo se ha ido. O lo ha pisado alguien. No, no ha venido nadie."], pesos=NAT_POCO, descanso=30, cond=["luz"])

S("erizo", "el erizo", (0, 1), "noche madrugada", "cerca pozo", (0.2, 0.8), [
    E(0, "erizo", [
        "Un erizo atraviesa la luz de la bombilla, deprisa, como si llegara tarde a algo.",
        "Un erizo hocicando al pie del pozo. Hace ruido de viejo sorbiendo sopa.",
    ], ["El erizo sigue a lo suyo. Se ha hecho una bola cuando ha crujido la casa."])],
    ida=["Se ha ido el erizo."], pesos=NAT_POCO, descanso=30, cond=["luz"], al_mirar=0.02)

S("garduna_cajas", "la garduña", (0, 1), "noche madrugada", "cerca", (0.1, 0.4), [
    E(0, "garduna", [
        "Una garduña sobre las cajas. Mira la luz, mira la casa, se escurre. Son como agua con pelo.",
    ], ["La garduña sigue en las cajas. Me desafía."])],
    ida=["Ya no está la garduña. Las gallinas de Valdara pueden respirar."], pesos=NAT_POCO, descanso=30, cond=["luz"], al_mirar=0.02)

S("murcielago", "el murciélago", (0, 1), "tarde noche", "cerca", (0.2, 0.6), [
    E(0, "murcielago", [
        "Un murciélago dando vueltas a la bombilla. En noviembre. Este año todo va fuera de su sitio.",
    ], ["El murciélago sigue con su vuelta. Como un pensamiento que no se va."])],
    ida=["El murciélago se ha ido. La bombilla se ha quedado sola."], pesos=NAT_POCO, descanso=24, cond=["luz"], al_mirar=0.02)

S("topera", "las toperas", (0, 3), "", "centro", (10.0, 30.0), [
    E(0, "toperas", [
        "Han salido toperas en la explanada, en fila, como puntadas. Algo cose el claro por debajo.",
        "Montoncitos de tierra fresca en hilera. Un topo. Va hacia la casa.",
    ], ["Las toperas siguen ahí. Ayer eran seis. No las he contado hoy. No las voy a contar."]),
    E(6, "toperas", [("Las toperas llegan ya casi a la furgoneta. En línea recta. Los topos no van en línea recta.", ["fase>=1"]),
                      "Más toperas. El topo trabaja de noche. Como yo."], [])],
    ida=["Las toperas se han aplastado con la lluvia. Ya no se sabe hacia dónde iban."], pesos=[0.5, 0.5, 0.3, 0.1],
    descanso=60)

S("arrendajo", "el arrendajo", (0, 1), "manana dia", "arbol linde", (0.2, 0.6), [
    E(0, "arrendajo", [
        "Un arrendajo en el árbol seco, gritando como un loco. Avisa al monte entero de que estoy aquí.",
        "Un arrendajo chillando en la linde, de rama en rama. Le molesto yo, o le molesta algo detrás de él.",
    ], ["Sigue el arrendajo chillando. Ya lo sabemos todos."])],
    ida=["El arrendajo se ha callado y se ha ido. Ahora el silencio es más silencio."], pesos=NAT_POCO, descanso=16)

S("mirlo", "el mirlo", (0, 1), "manana tarde", "cerca centro", (0.2, 0.6), [
    E(0, "mirlo", [
        "Un mirlo picoteando el barro delante de la casa. Saca una lombriz larga como un cordón.",
    ], ["El mirlo sigue sacando lombrices. Hoy come él."])],
    ida=["El mirlo se ha ido."], pesos=NAT_POCO, descanso=16)

S("grajillas_tendido", "las grajillas", (0, 1), "manana dia tarde", "poste", (0.3, 1.0), [
    E(0, "grajillas", [
        "Grajillas en el tendido, todas mirando para el mismo lado. Hacia la mina. Será el viento.",
        "Una fila de grajillas en el cable. Si el cable cayera, ninguna se daría cuenta.",
    ], ["Las grajillas siguen en el cable. Ninguna se ha movido un pelo."])],
    ida=["Las grajillas se han ido todas de golpe. El cable aún se balancea."], pesos=[1.0, 0.8, 0.3, 0.0], descanso=10)

# ---- El paisaje: el monte, el tiempo, la torre

S("niebla_baja_monte", "la niebla de las lomas", (0, 3), "manana dia tarde", "monte", (1.0, 4.0), [
    E(0, "niebla_lomas", [
        "La niebla baja por las lomas como leche derramada. Despacio, pero no para.",
        "La niebla se ha comido las lomas de arriba. Ahora va a por los pinos.",
        ("La niebla baja por las lomas contra el viento. Las nubes van para un lado y ella para el otro.", ["fase>=1"]),
    ], ["La niebla sigue bajando. Ya no se ve dónde acaba el monte."])],
    ida=["La niebla ha vuelto a subir. Las lomas tienen otra vez su sitio."], peso=1.0, descanso=8)

S("humo_mina", "el humo de la mina", (0, 0), "manana dia", "monte", (2.0, 8.0), [
    E(0, "humo_mina", [
        "Por detrás de las lomas, un humo pardo, recto, sin viento que lo tuerza. Ahí está la mina.",
        "El humo de la mina sigue saliendo. Explosión controlada, dijeron. Lo controlado no echa humo un día entero.",
    ], ["Sigue el humo. Ahora es más claro. Casi blanco. No sé si eso es mejor."])],
    ida=["Ya no sale humo por detrás de las lomas. Lo que fuera se ha apagado. O ha terminado de arder."],
    cond=["dia<=1"], peso=3.0, una_vez=True, importancia=4)

S("helicoptero_lomas", "el helicóptero", (0, 2), "manana dia", "monte", (0.2, 0.6), [
    E(0, "helicoptero", [
        "Un helicóptero sobre las lomas, pequeño, verde. Va y vuelve sobre la mina. Busca algo o lo vigila.",
        "Un helicóptero militar por encima de La Carbonera. No se oye desde aquí. Solo se ve, como un mosquito.",
    ], ["El helicóptero sigue dando vueltas. Siempre la misma vuelta."])],
    ida=["El helicóptero se ha ido hacia el sur. Hacia León, o hacia quien manda."], pesos=[0.5, 0.8, 0.5, 0.0],
    cond=["niebla<=1"], descanso=20)

S("bandada_huye", "la bandada", (0, 0), "madrugada manana", "monte", (0.1, 0.3), [
    E(0, "bandada", [
        "Una bandada enorme sale del monte de golpe, cientos, todos hacia el sur. Ningún pájaro se queda.",
        "Pájaros. Muchos. Del monte hacia el valle, sin parar. Como cuando va a haber tormenta. No hay tormenta.",
    ], ["Siguen pasando pájaros. Hacia abajo. Todos hacia abajo."])],
    ida=["Ya no pasan pájaros. El cielo está limpio y eso es lo que da miedo."], cond=["dia<=1"], una_vez=True,
    importancia=3, peso=2.0, al_mirar=0.04)

S("escarcha_helechos", "la escarcha", (0, 3), "madrugada manana", "cristal", (2.0, 5.0), [
    E(0, "escarcha", [
        "El cristal se ha llenado de escarcha. Helechos blancos, como siempre.",
        "Escarcha en el cristal, en hojas y plumas. De pequeño creía que la dibujaba alguien por la noche.",
        ("Escarcha en el cristal. Los helechos crecen todos desde la misma esquina. Desde la de la mina.", ["fase>=2"]),
    ], ["La escarcha no se va. El sol no llega a esta ventana hasta el mediodía."])],
    ida=["Se ha derretido la escarcha. El cristal llora hacia abajo."], descanso=14)

S("luz_torre", "la luz de la torre", (0, 1), "noche madrugada", "torre", (1.0, 4.0), [
    E(0, "luz_torre", [
        "La luz roja de la torre, arriba, parpadeando. Desde aquí es lo único que se ve del mundo.",
        "La baliza de la torre. Mientras parpadee, hay corriente allí arriba. Mientras haya corriente, hay alguien que la paga.",
    ], ["La baliza sigue con su parpadeo. La cuento sin querer: uno, dos. Uno, dos."], brilla=True)],
    ida=["La luz de la torre se ha apagado. O la niebla se la ha tragado. Desde aquí es lo mismo."],
    cond=["contexto:corriente"], peso=0.7, descanso=10)

S("arcoiris_niebla", "el arco blanco", (0, 1), "manana", "linde_lejos", (0.2, 0.6), [
    E(0, "arco_niebla", [
        "Un arco blanco en la niebla, sin colores. Un arco iris de niebla. El abuelo lo llamaba el arco de los muertos.",
    ], ["El arco sigue ahí, pálido. No se mueve aunque yo me mueva."])],
    ida=["Se ha deshecho el arco. Mejor."], cond=["niebla>=1", "niebla<=2"], una_vez=True, importancia=3, peso=0.5)

# =====================================================================================================================
# FASE 1 · SEÑALES (viernes en adelante, al_mirar=0.06)
# =====================================================================================================================

S("corzos_huyen", "los corzos", (1, 2), "manana dia tarde", "linde centro", (0.05, 0.25), [
    E(0, "corzos_corriendo", [
        "Tres corzos cruzan el claro a la carrera, del monte hacia el valle. No me miran. No miran nada.",
        "Corzos corriendo, en fila, hacia abajo. Nadie los persigue. O nadie que yo vea.",
    ], ["Pasa otro corzo, solo, detrás de los demás. Corre igual."])],
    ida=["Ya han pasado los corzos. Todos iban hacia el mismo sitio: lejos de la mina."], peso=1.2, descanso=10,
    importancia=2, al_mirar=0.02)

S("animales_quietos_mina", "los corzos quietos", (1, 3), "manana dia tarde", "linde_lejos linde", (0.5, 2.0), [
    E(0, "corzos_mirando", [
        "Dos corzos en la linde, quietos, mirando hacia la mina. No comen. Llevan así desde que he mirado.",
        "Un corzo en la linde, mirando monte arriba. Le tiro un trozo de leña: no se inmuta.",
    ], ["Siguen los corzos mirando hacia arriba. Ninguno se ha movido. Ni las orejas."])],
    ida=["Los corzos ya no están. Se habrán ido hacia donde miraban."], peso=1.0, descanso=20, importancia=3)

S("pajaros_muertos", "los pájaros muertos", (1, 3), "", "centro cerca", (12.0, 36.0), [
    E(0, "pajaros_muertos", [
        "Pájaros muertos en la explanada. Cinco, seis. Sin heridas. Como si se hubieran caído del aire.",
        "Hay gorriones muertos delante de la casa. Boca arriba, con las patas encogidas. Ninguno está comido.",
    ], ["Los pájaros siguen ahí. Ni los zorros los quieren."]),
    E(10, "pajaros_muertos_hormigas", ["Los pájaros muertos se han puesto negros. Ni las moscas. En noviembre no hay moscas, pero ni las moscas."],
      ["Siguen los pájaros. Me tendría que acercar. No me acerco."])],
    ida=["Ya no están los pájaros muertos. Alguien o algo los ha recogido."], peso=1.0, una_vez=True, importancia=3)

S("pajaros_fila", "los pájaros en fila", (2, 3), "", "centro", (8.0, 30.0), [
    E(0, "pajaros_fila", [
        "Tres pájaros muertos en la explanada, en fila, con el pico hacia la mina. Así no se cae nada del cielo.",
    ], ["La fila de pájaros sigue. Ordenada. Alguien la ha ordenado."])],
    ida=["La fila de pájaros ha desaparecido. Entera. Ni una pluma."], peso=0.6, una_vez=True, importancia=5)

S("jabalies_no_huyen", "los jabalíes", (1, 2), "tarde noche", "cerca centro", (0.5, 1.5), [
    E(0, "jabalies_cerca", [
        "Jabalíes junto a la furgoneta. Golpeo el cristal y no se van. Me miran. Siguen comiendo.",
        "Dos jabalíes casi en el porche. Ya no tienen miedo de la casa. Algo les da más miedo que yo.",
        "Jabalíes en mitad del claro, a plena luz. Golpeo el cristal. Uno levanta la cabeza, me mira y sigue comiendo.",
    ], ["Los jabalíes siguen. Han perdido el miedo a esta casa; eso no se recupera."])],
    ida=["Se han ido los jabalíes. Han tardado en irse más que nunca."], peso=0.8, descanso=16, importancia=2)

S("perro_cadena", "el perro con cadena", (1, 2), "manana dia tarde", "centro linde cerca", (0.5, 2.0), [
    E(0, "perro_cadena", [
        "Un perro del pueblo arrastrando la cadena. Con la estaca todavía. Ha tirado hasta arrancarla.",
        "Un mastín con media cadena colgando del cuello. No ladra. Busca sitio donde esconderse.",
    ], ["El perro de la cadena sigue ahí. Se ha tumbado debajo del carro, temblando."])],
    ida=["El perro se ha ido arrastrando la cadena. Se oye un rato, como un preso."], peso=0.8, una_vez=True,
    importancia=3)

S("gallina_sola", "la gallina", (1, 2), "manana dia", "centro cerca", (1.0, 4.0), [
    E(0, "gallina", [
        "Una gallina sola en el claro. De Valdara, a seis kilómetros. Ha subido andando. Las gallinas no suben.",
        "Una gallina picoteando delante de la casa, como si siempre hubiera vivido aquí. Le falta media cola.",
    ], ["La gallina sigue. Se ha hecho la dueña del claro."])],
    ida=["La gallina ya no está. Han quedado plumas junto a la linde."], peso=0.7, una_vez=True)

S("huellas_descalzas", "las huellas", (1, 3), "", "cerca centro", (8.0, 24.0), [
    E(0, "huellas_descalzas", [
        "Huellas en el barro, delante de la casa. De pie descalzo. Van hacia el monte. No vuelven.",
        "Pisadas descalzas, profundas, cruzando la explanada. El que las dejó iba sin prisa. Con este frío.",
    ], ["Las huellas siguen ahí. Me he puesto la bota al lado, por dentro del cristal. Son más grandes que mi pie."])],
    ida=["La lluvia ha borrado las huellas. Como si no hubiera pasado nadie. Ha pasado alguien."], peso=1.0,
    descanso=30, importancia=3)

S("bota_ramal", "la bota", (1, 3), "", "ramal linde", (12.0, 48.0), [
    E(0, "bota", [
        "Una bota en el ramal, sola, de pie. Bota de mina, de las de puntera de hierro.",
        "Hay una bota de agua en el camino de la torre. Una. La otra la sigue llevando alguien, o no.",
        "Una bota de mina en la linde, de pie, entre las raíces. Con los cordones atados. Atados.",
    ], ["La bota sigue en el ramal. De pie. Como si estuviera esperando el pie.", "La bota sigue ahí. Nadie deja una bota con los cordones atados."])],
    ida=["Alguien se ha llevado la bota. O ha vuelto a por ella."], peso=0.7, una_vez=True, importancia=2)

S("chaqueta_poste", "la chaqueta", (1, 3), "", "poste arbol", (12.0, 36.0), [
    E(0, "chaqueta", [
        "Hay una chaqueta colgada del poste, a la altura de un hombre. Azul, de mono de mina. No estaba ayer.",
        "Una chaqueta en una rama baja del árbol seco, colgada con cuidado, como en una percha.",
    ], ["La chaqueta sigue colgada. Con la humedad pesa más; se le ha estirado la forma de los hombros."]),
    E(10, "chaqueta", ["La chaqueta del poste chorrea. Nadie viene a por ella. Nadie se deja una chaqueta en noviembre.", "La chaqueta del árbol chorrea. Nadie viene a por ella. Nadie se deja una chaqueta en noviembre."],
      ["La chaqueta. Me da la espalda."])],
    ida=["La chaqueta ya no está. Se la ha llevado alguien que no ha llamado a la puerta."], peso=0.7, una_vez=True,
    importancia=3)

S("tapa_pozo", "la tapa del pozo", (1, 3), "", "pozo", (10.0, 40.0), [
    E(0, "pozo_abierto", [
        "La tapa del pozo está movida. Medio fuera. Pesa como un hombre; no la mueve el viento.",
        "Han apartado la tapa del pozo. La dejé puesta. Siempre la dejo puesta.",
    ], ["El pozo sigue abierto. Desde aquí parece una boca."])],
    ida=["La tapa del pozo está otra vez en su sitio. No la he puesto yo."], peso=0.8, una_vez=True, importancia=4)

S("arañazos_arbol", "las marcas del árbol", (1, 3), "", "arbol", (18.0, 48.0), [
    E(0, "marcas_corteza", [
        "El árbol seco tiene la corteza arrancada a tiras, a la altura de una persona. No son de oso: no hay osos.",
        "Marcas en el árbol seco. Cinco rayas juntas. Más bajas que la mano de un hombre de pie. Más altas que un perro.",
    ], ["Las marcas del árbol siguen ahí. Con la humedad se han puesto rojizas."])],
    ida=["No consigo ver las marcas del árbol. Es la luz. Es la luz."], peso=0.6, una_vez=True, importancia=3)

S("moho_cajas", "el moho", (1, 3), "", "cerca", (16.0, 40.0), [
    E(0, "moho_cajas", [
        "Las cajas de fuera tienen moho negro por un lado. Ayer eran madera. Hoy son madera con lunares.",
        "Moho en las cajas, negro, en manchas redondas. Huele a sótano hasta aquí, o eso me parece.",
    ], ["El moho de las cajas ha crecido. No mucho. Lo justo para notarlo."]),
    E(20, "moho_cajas_mas", ["El moho ya cubre media caja. Tiene forma de mapa. De un sitio que no conozco."],
      ["El moho sigue. Las manchas se han juntado."])],
    ida=["Las cajas están limpias. Alguien las ha frotado. No he sido yo."], peso=0.6, una_vez=True, importancia=3)

S("charco_verde", "el charco", (1, 3), "", "centro", (10.0, 40.0), [
    E(0, "charco_verde", [
        "El charco de la explanada tiene una película verdosa, como aceite. No hay aceite en esta casa.",
        "Un charco verde delante del carro. No refleja nada. El agua refleja. Este no.",
    ], ["El charco verde sigue ahí. No se seca."])],
    ida=["El charco se ha secado. Ha dejado un cerco oscuro en la tierra, como una quemadura."], peso=0.6, descanso=40)

S("luz_mina_noche", "la luz del monte", (1, 3), "noche madrugada", "monte", (0.5, 3.0), [
    E(0, "luz_monte", [
        "Por la ventana, monte arriba, una luz. Pequeña, amarilla, quieta. Donde está la mina no vive nadie.",
        "Una luz en las lomas, donde la bocamina. Se apaga. Se enciende un poco más a la izquierda.",
    ], ["La luz del monte sigue ahí. No se mueve. Las linternas se mueven."], brilla=True)],
    ida=["Se ha apagado la luz del monte. Ahora el monte es todo igual de negro."], peso=1.0, descanso=14,
    importancia=3)

S("linternas_ramal", "las linternas", (1, 2), "noche madrugada", "ramal linde_lejos", (0.2, 0.8), [
    E(0, "linternas", [
        "Linternas en el ramal. Tres, cuatro. Suben hacia la torre sin hablar. No han pedido permiso.",
        "Luces de linterna entre los árboles, del lado del ramal. Barren el suelo como si buscaran una moneda.",
    ], ["Las linternas siguen subiendo. Despacio. Paran. Siguen."], brilla=True)],
    ida=["Ya no se ven las linternas. Habrán llegado a la torre. O se habrán apagado todas a la vez."], peso=0.8,
    descanso=20, importancia=3)

S("guardia_civil_ramal", "el Land Rover", (1, 2), "manana dia tarde", "ramal", (0.3, 1.5), [
    E(0, "land_rover", [
        "Un Land Rover de la Guardia Civil parado en el ramal. Nadie se baja. El motor en marcha.",
        "El Land Rover verde en el camino de la torre. Salcedo no dijo que fueran a subir.",
    ], ["El Land Rover sigue en el ramal. Con el motor encendido. Echan gasolina al aire como si les sobrara."])],
    ida=["El Land Rover se ha ido. Sin subir a la torre. Sin bajar a verme."], peso=0.6, descanso=24, importancia=3)

S("traje_nbq", "el hombre del traje", (1, 3), "manana dia", "ramal linde_lejos", (0.3, 1.0), [
    E(0, "traje_nbq", [
        "Un hombre con un traje amarillo y careta, en el ramal. Lleva un aparato con un cable. Lo pasa por el suelo.",
        "Uno con traje de goma y mascarilla de gas, en el camino de la torre. Toma muestras de tierra. Me ve. Apunta algo.",
        "Un hombre con traje amarillo entre los pinos de la linde. Careta de gas. Pasa un aparato por el suelo como quien siega.",
    ], ["El del traje sigue ahí, agachado. Ha llenado tres botes."])],
    ida=["Se ha ido el del traje. Ha dejado un banderín clavado en el suelo."], peso=0.6, una_vez=True, importancia=4,
    despues="banderin_ramal", prob_despues=1.0)

S("banderin_ramal", "el banderín", (1, 3), "", "ramal", (20.0, 60.0), [
    E(0, "banderin", [
        "Un banderín naranja clavado en el ramal, donde estuvo el del traje. Tiene un número escrito. El catorce.",
    ], ["El banderín sigue en el ramal. No ondea: no hace viento."])],
    ida=["Han quitado el banderín. Ha quedado el agujero."], peso=0.0, descanso=0)

S("cinta_poste", "la cinta", (1, 3), "", "poste", (12.0, 40.0), [
    E(0, "cinta", [
        "Alguien ha atado una cinta blanca y roja al poste. De balizar. Nadie me ha dicho que esto sea zona de nada.",
    ], ["La cinta del poste sigue ahí, colgando floja."])],
    ida=["La cinta se ha soltado. Está en el barro, hacia el monte."], peso=0.5, una_vez=True, importancia=2)

S("hombre_ramal", "el hombre del ramal", (1, 2), "manana dia tarde", "ramal linde_lejos", (0.2, 0.7), [
    E(0, "hombre_andando", [
        "Un hombre sube por el ramal, despacio, con las manos en los bolsillos. No sé quién es.",
        "Alguien camina por el camino de la torre. Boina, chaqueta oscura. No mira la casa. Nadie de por aquí pasa sin mirar la casa.",
        "Un hombre andando por la linde, entre los pinos, hacia arriba. Boina, chaqueta oscura. No mira la casa. Aquí todo el mundo mira la casa.",
    ], ["El hombre sigue subiendo. Ha parado una vez a mirar el monte. Una vez, mucho rato."])],
    ida=["El hombre ya no está en el ramal. No ha llegado a la torre: lo habría visto.", "El hombre se ha perdido entre los pinos. Hacia arriba. Hacia la mina."], peso=0.8, descanso=16,
    importancia=3)

S("cuervo_comiendo", "el cuervo", (1, 3), "manana dia tarde", "linde centro", (0.5, 2.0), [
    E(0, "cuervo_bulto", [
        "Un cuervo comiendo algo en la linde. Desde aquí no se distingue qué. Algo con tela.",
        "Un cuervo picotea un bulto oscuro junto a la linde. Tira de algo largo. Lo suelta. Vuelve a tirar.",
        "Un cuervo en mitad del claro, comiendo algo. Desde aquí no se distingue qué. Algo con tela.",
    ], ["El cuervo no se va del bulto. Ha venido otro."])],
    ida=["Se ha ido el cuervo. El bulto también. Lo que fuera, se lo ha llevado algo más grande."], peso=0.7,
    descanso=30, importancia=3)

S("niebla_suelo", "la niebla del claro", (1, 3), "madrugada manana", "centro", (1.0, 3.0), [
    E(0, "niebla_rastrera", [
        "La niebla se ha quedado en el claro, a la altura de las rodillas. Por encima, todo claro. Por debajo, nada.",
        "Niebla pegada al suelo, como un río que no corre. Si hubiera algo tumbado ahí, no lo vería.",
    ], ["La niebla del claro no sube ni baja. Ahí se queda, tapando el suelo."])],
    ida=["La niebla del suelo se ha ido. Debajo no había nada. Esta vez."], peso=0.8, descanso=10)

S("radio_lejos", "la luz del coche", (1, 2), "noche", "linde_lejos ramal", (0.2, 0.6), [
    E(0, "faros", [
        "Unos faros parados entre los árboles, del lado del ramal. Encendidos, sin motor. Nadie apaga unos faros así.",
    ], ["Siguen los faros encendidos. La batería se acabará antes que la noche."], brilla=True)],
    ida=["Se han apagado los faros. No he oído el motor."], peso=0.5, una_vez=True, importancia=3)

S("ropa_tendida_rama", "la sábana", (1, 2), "", "linde arbol", (8.0, 30.0), [
    E(0, "sabana", [
        "Una sábana enganchada en una rama, en la linde. Blanca. Se ha volado de algún tendedero. De qué tendedero, a seis kilómetros.",
        "Una sábana blanca enganchada en el árbol seco, en lo alto. Se ha volado de algún tendedero. De qué tendedero, a seis kilómetros.",
    ], ["La sábana sigue en la rama. Con la niebla detrás parece que alguien está de pie dentro."])],
    ida=["La sábana ya no está en la rama. Se habrá volado otra vez. Hoy no hay viento."], peso=0.5, una_vez=True,
    importancia=2)

# =====================================================================================================================
# FASE 2 · RESTOS (sábado; el viernes con niebla espesa)
# =====================================================================================================================

S("jabali_destripado", "el jabalí", (2, 3), "", "centro linde pozo", (40.0, 70.0), [
    E(0, "jabali_abierto", [
        "Hay un jabalí abierto en la explanada. De arriba abajo, como en la matanza. Pero esto no lo ha hecho nadie con un cuchillo.",
        "Un jabalí muerto junto al pozo, con la tripa fuera. Le han comido lo de dentro y nada más. Lo blando.",
        "El jabalí grande, el de la piara, tumbado en la linde. Abierto. Los ojos abiertos también.",
    ], [
        "El jabalí sigue ahí. Humea un poco con el frío. Eso quiere decir que es reciente.",
        "Sigue el jabalí. No me acostumbro. No me quiero acostumbrar.",
    ], susto=None),
    E(5, "jabali_cuervos", ["Los cuervos han encontrado al jabalí. Seis, siete. Se pelean por la cabeza.",
                            "El jabalí lleno de cuervos. Desde aquí parece que se mueve."],
      ["Los cuervos siguen con el jabalí. Hacen turnos."]),
    E(20, "jabali_hinchado", ["El jabalí se ha hinchado. Con la humedad, tiene la piel tirante como un tambor. Los cuervos ya no quieren."],
      ["El jabalí hinchado sigue ahí. El viento trae el olor si sopla de cara."]),
    E(38, "jabali_huesos", ["Del jabalí ya solo quedan las costillas y el pellejo. Como una barca vuelta del revés."],
      ["Los huesos del jabalí siguen en la explanada. Blancos de más."]),
], ida=["El jabalí ya no está. Ni los huesos. Alguien lo ha arrastrado: hay un surco hacia la linde."], peso=1.6,
    una_vez=True, importancia=6, hueco=1.5, despues="rastro_arrastre", prob_despues=0.8)

S("rastro_arrastre", "el surco", (2, 3), "", "centro linde", (10.0, 40.0), [
    E(0, "rastro", [
        "Un surco en la hierba, desde donde estaba el jabalí hasta la linde. Algo lo ha arrastrado. Algo que no ha tenido que pararse a descansar.",
    ], ["El surco sigue ahí. La hierba aplastada no se levanta."])],
    ida=["El surco ya no se ve. La hierba se ha levantado."], peso=0.0, descanso=0)

S("corzo_comido", "el corzo muerto", (2, 3), "", "linde centro", (24.0, 60.0), [
    E(0, "corzo_muerto", [
        "Un corzo muerto en la linde. Le faltan las patas de atrás. Se las han llevado. Limpias.",
        "Un corzo tumbado en el claro. Desde aquí parece dormido. Los corzos no duermen tumbados en mitad del claro.",
    ], ["El corzo muerto sigue ahí. Le han cerrado los ojos. No, eso no puede ser."]),
    E(12, "corzo_muerto_cuervos", ["El corzo muerto tiene cuervos encima. Le han dejado la cara para el final."],
      ["Los cuervos siguen con el corzo."])],
    ida=["El corzo muerto ya no está. Ha quedado una mancha oscura en la hierba."], peso=1.2, una_vez=True, importancia=5)

S("perro_muerto", "el perro muerto", (2, 3), "", "centro cerca", (24.0, 60.0), [
    E(0, "perro_muerto", [
        "Hay un perro muerto delante de la furgoneta. El sabueso del cascabel. El cascabel sigue en el collar.",
        "Un perro muerto en la explanada, con el collar puesto. Alguien lo quería. Alguien le compró ese collar.",
    ], ["El perro sigue ahí. Debería enterrarlo. Habría que salir."]),
    E(14, "perro_muerto", ["El perro muerto ya no parece un perro. Parece una cosa con collar."], [])],
    ida=["El perro ya no está. Alguien se lo ha llevado. Ojalá alguien que lo quisiera."], peso=0.9, una_vez=True,
    importancia=5, cond=["visto:perro_caza_perdido"])

S("plumas_gallina", "las plumas", (2, 3), "", "centro cerca linde", (10.0, 30.0), [
    E(0, "plumas", [
        "Plumas por toda la explanada. La gallina. Las plumas están mojadas y pegadas al barro en círculo.",
        "Un círculo de plumas en el claro. La cabeza no está. Los zorros se llevan la gallina entera.",
    ], ["Las plumas siguen. Con el viento se mueven todas a la vez, hacia el monte."])],
    ida=["Las plumas se han ido. El claro está limpio, como barrido."], peso=0.8, una_vez=True, importancia=3,
    cond=["visto:gallina_sola"])

S("sangre_pozo", "la sangre del pozo", (2, 3), "", "pozo", (20.0, 60.0), [
    E(0, "sangre_brocal", [
        "El brocal del pozo tiene una mancha oscura que baja hacia dentro. Como cuando se echa un cubo de algo.",
        "Hay sangre en el pozo. En el borde. Una mano entera marcada, con los dedos hacia el agua.",
    ], ["La mancha del pozo sigue ahí. Del agua de ese pozo bebo yo."])],
    ida=["La mancha del pozo ya no se ve. La ha lavado la lluvia, o alguien con un cubo."], peso=0.7, una_vez=True,
    importancia=6)

S("zapatilla_nino", "la zapatilla", (2, 3), "", "cerca centro", (16.0, 40.0), [
    E(0, "zapatilla", [
        "Una zapatilla de niño en el barro, delante de la casa. Azul, de velcro. Del treinta, como mucho.",
        "Una zapatilla de niño en mitad del claro. Azul, de velcro, del treinta como mucho. Puesta derecha, como en la puerta de casa.",
    ], ["La zapatilla sigue ahí. Llena de agua. No la voy a mirar más.", "La zapatilla. Sigo mirándola."])],
    ida=["La zapatilla ya no está. Alguien ha venido a por ella. Alguien pequeño."], peso=0.6, una_vez=True,
    importancia=7)

S("abrigo_empapado", "el abrigo", (2, 3), "", "linde centro arbol", (20.0, 60.0), [
    E(0, "abrigo", [
        "Un abrigo de mujer tirado en la explanada, empapado, con los brazos abiertos. Como si alguien se hubiera salido de él.",
        "Un abrigo de paño en la linde, extendido. Lleva un broche. Esos broches se compran en la feria de Ponferrada.",
        "Un abrigo de mujer colgado de una rama del árbol seco, abierto, con los brazos caídos. Como si siguiera puesto.",
    ], ["El abrigo sigue ahí. La lluvia lo ha aplastado contra la hierba."])],
    ida=["El abrigo ya no está. Ha dejado su forma en la hierba, con los brazos abiertos."], peso=0.7, una_vez=True,
    importancia=4)

S("bulto_plastico", "el bulto", (2, 3), "", "arbol linde", (20.0, 70.0), [
    E(0, "bulto_plastico", [
        "Al pie del árbol seco hay un bulto envuelto en plástico negro, atado con cuerda de empacar. Del tamaño de un perro. Más largo que un perro.",
        "En la linde hay un bulto envuelto en plástico negro, atado con cuerda de empacar. Del tamaño de un perro. Más largo que un perro.",
    ], ["El bulto del árbol sigue ahí. No pienso salir a ver qué es.", "El bulto sigue ahí. No pienso salir a ver qué es.", "El plástico del bulto brilla con la humedad. Ha cambiado de forma. No. No ha cambiado."])],
    ida=["El bulto ya no está. Ni la cuerda."], peso=0.6, una_vez=True, importancia=6)

S("zorro_muerto", "el zorro muerto", (2, 3), "", "centro cerca", (20.0, 50.0), [
    E(0, "zorro_muerto", [
        "El zorro, muerto, delante de la casa. Sin una herida. Con la boca abierta y la lengua gris.",
    ], ["El zorro muerto sigue ahí. Ni los cuervos lo tocan. Los cuervos lo tocan todo."])],
    ida=["El zorro muerto ya no está."], peso=0.6, una_vez=True, importancia=4, cond=["visto:zorro_cruza"])

S("carro_movido", "el carro", (2, 3), "", "centro", (18.0, 48.0), [
    E(0, "carro_movido", [
        "El carro está movido. Medio metro, hacia la casa. Pesa trescientos kilos y tiene las ruedas comidas de óxido.",
    ], ["El carro sigue donde lo han dejado. Más cerca."])],
    ida=["El carro vuelve a estar en su sitio de siempre. Eso es peor."], peso=0.5, una_vez=True, importancia=5)

S("moho_poste", "el moho del poste", (2, 3), "", "poste", (24.0, 72.0), [
    E(0, "moho_poste", [
        "El poste del tendido tiene moho negro hasta la altura de un hombre. Sube. Los postes están creosotados; no les sale nada.",
    ], ["El moho del poste ha subido otro palmo."]),
    E(16, "moho_poste_alto", ["El moho llega ya a los aisladores del poste. Si llega al cable, a ver qué pasa."], [])],
    ida=["No veo el moho del poste. Con esta luz no veo nada. Mañana."], peso=0.5, una_vez=True, importancia=3)

S("huellas_ventana", "las huellas de la ventana", (2, 3), "", "cerca", (8.0, 20.0), [
    E(0, "huellas_ventana", [
        "Hay pisadas en el barro justo debajo de la ventana. Muchas. Alguien ha estado aquí de pie, mirando hacia dentro, mucho rato.",
        "Huellas descalzas debajo de la ventana. Dan vueltas. Como quien no se decide a llamar.",
    ], ["Las pisadas de debajo de la ventana siguen ahí. Las de ayer y otras. No sé cuáles son de hoy."])],
    ida=["La lluvia ha borrado las pisadas de debajo de la ventana. Esta noche habrá otras o no."], peso=0.8,
    descanso=30, importancia=6)

S("vaho_cristal_fuera", "el vaho", (2, 3), "noche madrugada", "cristal", (0.3, 2.0), [
    E(0, "vaho_fuera", [
        "Hay vaho en el cristal. Por fuera. A la altura de mi cara. Como si alguien hubiera estado respirando contra él.",
        "Un redondel de vaho en el cristal, por fuera, a la altura de la boca de un hombre. Se va borrando mientras lo miro.",
    ], ["El vaho de fuera no se va. Se renueva. Despacio. Como una respiración."])],
    ida=["Ya no hay vaho fuera. Quien respiraba se ha cansado o se ha ido a otra ventana."], peso=0.7, descanso=20,
    importancia=7, hueco=1.2, al_mirar=0.06)

S("arañazos_marco", "los arañazos", (2, 3), "", "cristal", (12.0, 30.0), [
    E(0, "aranazos_marco", [
        "El marco de la ventana tiene arañazos por fuera. Finos, paralelos. De uñas. Las uñas de alguien que no corta las uñas.",
    ], ["Los arañazos del marco siguen ahí. Los cuento. Siempre salen once."])],
    ida=["No veo los arañazos del marco. Los he mirado tanto que ya no los veo."], peso=0.5, una_vez=True, importancia=5)

S("mano_barro_cristal", "la mano", (2, 3), "", "cristal", (6.0, 30.0), [
    E(0, "mano_cristal", [
        "Una mano de barro en el cristal, por fuera. Los dedos abiertos. Pequeña. No es la mía.",
    ], ["La mano de barro sigue en el cristal. Cuando me pongo detrás, encaja con la mía. Casi."])],
    ida=["Ha llovido y la mano de barro se ha ido en churretes, hacia abajo."], peso=0.5, una_vez=True, importancia=7)

S("velas_ramal", "las velas", (2, 3), "noche madrugada", "ramal", (1.0, 4.0), [
    E(0, "velas", [
        "Velas en el ramal. Tres, en fila, encendidas, protegidas con botes. Como las que se ponen en los nichos el día de Difuntos.",
    ], ["Las velas del ramal siguen encendidas. Alguien las cuida. No veo a nadie cuidarlas."], brilla=True)],
    ida=["Las velas del ramal se han apagado. Han quedado los botes."], peso=0.4, una_vez=True, importancia=5)

S("cuervos_silencio", "los cuervos", (2, 3), "manana dia tarde", "arbol poste", (0.5, 3.0), [
    E(0, "cuervos_quietos", [
        "El árbol seco está lleno de cuervos, quietos, todos mirando hacia la casa. Ni uno grazna.",
        "Cuervos en el tendido, uno junto a otro, todos de cara a la ventana. Como un jurado.",
    ], ["Los cuervos siguen mirando hacia aquí. Si me aparto del cristal, sé que siguen mirando."])],
    ida=["Los cuervos se han ido. Sin ruido. Ni un graznido. Esa es la parte rara."], peso=0.8, descanso=16,
    importancia=4)

# =====================================================================================================================
# FASE 3 · PRESENCIAS (sábado de noche en adelante; nunca antes del viernes)
# =====================================================================================================================

S("infectado_mirando", "el que mira", (3, 3), "noche madrugada", "cerca centro", (0.2, 0.7), [
    E(0, "infectado_cerca", [
        "Hay alguien al otro lado del cristal. Quieto. Mirándome. No parpadea. Yo tampoco puedo.",
        "Alguien de pie en el barro, delante de la ventana. Con la cabeza un poco ladeada. Como un perro que oye su nombre.",
        "Un hombre al borde de la luz. Mira la ventana. Me mira a mí, no a la ventana.",
    ], [
        "Sigue ahí. No se ha movido. Ni el vaho de la boca: no echa vaho.",
        "No se mueve. Yo tampoco. No sé cuál de los dos aguanta más.",
    ])], ida=[
        "Ya no está. No lo he visto irse. Estaba. Ya no está.",
        "Se ha ido. O se ha agachado. No pienso acercarme al cristal para saber cuál de las dos.",
    ], peso=2.5, descanso=8, importancia=9, susto="Audio/Sustos/golpe_1", hueco=2.5, al_mirar=0.10)

S("silueta_linde", "la silueta", (2, 3), "manana dia tarde madrugada", "linde linde_lejos", (1.0, 4.0), [
    E(0, "silueta_linde", [
        "Hay alguien en la linde. De pie, entre los dos primeros pinos. No se mueve. Lleva así desde que he mirado.",
        "Una figura en la linde, medio tapada por la niebla. Podría ser un tocón. Los tocones no tienen hombros.",
        ("Alguien en la linde, quieto, de espaldas al monte. Mirando la casa. No hace nada. Eso es lo que hace.", ["fase>=3"]),
    ], [
        "Sigue en la linde. Ni un paso. La niebla le pasa por delante y él sigue ahí cuando se va.",
        "La figura de la linde. He hecho café. He vuelto. Sigue.",
    ])], ida=["La linde está vacía. Entre los dos pinos se ve el monte. Antes no se veía."], pesos=[0, 0, 0.5, 1.2],
    descanso=12, importancia=8, despues="silueta_centro", prob_despues=0.25)

S("silueta_centro", "la figura", (3, 3), "", "centro", (0.3, 1.5), [
    E(0, "silueta_centro", [
        "La figura de la linde está ahora en mitad del claro. No la he visto andar. Nadie la ha visto andar.",
    ], ["Sigue en el claro. Más cerca que antes. Igual de quieta."])],
    ida=["El claro está vacío. Sé exactamente dónde estaba. Hay una marca en la hierba con la forma de dos pies."],
    peso=0.0, descanso=0, importancia=9, hueco=2.0)

S("procesion_monte", "los que suben", (3, 3), "manana dia tarde", "linde ramal linde_lejos", (0.3, 1.0), [
    E(0, "procesion", [
        "Gente subiendo hacia el monte. Cuatro, cinco, en fila, despacio, sin hablar. Uno va descalzo. Otra en zapatillas de casa.",
        "Una fila de personas cruzando hacia arriba, por detrás de los primeros pinos. No llevan nada en las manos. Ni bolsas, ni linternas. Van como se va a misa.",
    ], ["Siguen pasando. Todos al mismo paso. Ninguno se gira."])],
    ida=["Ya han pasado. Hacia la mina, todos. Hacia la galería siete."], peso=0.9,
    descanso=14, importancia=8)

S("asomado_pozo", "el del pozo", (3, 3), "manana dia tarde noche madrugada", "pozo", (0.3, 1.5), [
    E(0, "asomado_pozo", [
        "Hay alguien asomado al pozo, doblado sobre el brocal, mirando el agua. Mucho rato. Demasiado para estar viendo su cara.",
        "Una mujer junto al pozo. Mete la mano en el agua y se la lleva a la boca. Una vez. Otra.",
    ], ["Sigue asomado al pozo. Ahora tiene la cabeza más abajo que el borde."])],
    ida=["Ya no hay nadie en el pozo. Me da miedo pensar dónde ha ido. Pienso en el agua."], peso=0.7, descanso=20,
    importancia=8)

S("cuatro_patas", "lo que cruza", (3, 3), "noche madrugada", "centro cerca", (0.05, 0.2), [
    E(0, "cuatro_patas", [
        "Algo cruza el claro a cuatro patas, muy rápido. Demasiado largo para un perro. Con ropa.",
        "Algo pasa corriendo por el borde de la luz, pegado al suelo. Las rodillas le doblan al revés. No. No sé cómo le doblan.",
    ], ["Vuelve a pasar. Hacia el otro lado. Sabe que estoy aquí."])],
    ida=["Ya no pasa nada por el claro. Lo cual no quiere decir nada."], peso=0.6, descanso=24, importancia=9,
    susto="Audio/Sustos/golpe_2", hueco=2.0, al_mirar=0.04)

S("bajo_arbol_tararea", "la mujer del árbol", (3, 3), "tarde noche madrugada", "arbol", (0.5, 2.0), [
    E(0, "mujer_arbol", [
        "Una mujer en camisón debajo del árbol seco. Descalza. Mueve la boca. Desde aquí no oigo nada. Abro un dedo la ventana. Tararea.",
        "Hay una mujer bajo el árbol seco. Mece algo en los brazos. No lleva nada en los brazos.",
    ], ["La mujer del árbol sigue meciendo nada. El mismo ritmo. Exacto."])],
    ida=["La mujer del árbol se ha ido. La canción la sigo oyendo. Debe de ser eso: que la sigo oyendo yo."], peso=0.6,
    descanso=30, importancia=8)

S("sentado_carro", "el del carro", (3, 3), "manana dia tarde", "centro", (0.5, 2.0), [
    E(0, "sentado_carro", [
        "Hay un hombre sentado en el carro, de espaldas, con la gorra puesta. Como quien espera a que le lleven al pueblo.",
    ], ["Sigue sentado en el carro. Si se da la vuelta, voy a saber quién es. No quiero saber quién es."])],
    ida=["El carro está vacío. Ha quedado la marca del culo en el barro del asiento."], peso=0.6, descanso=30, importancia=8)

S("fila_linde", "los de la linde", (3, 3), "manana tarde madrugada", "linde linde_lejos", (0.5, 2.0), [
    E(0, "fila_linde", [
        "En la linde hay gente. Seis, siete, separados, todos de cara al monte. Como esperando el autobús de la mina.",
        "Siete personas en la linde, quietas, mirando hacia la mina. Ninguna mira la casa. Por una vez, prefiero eso.",
    ], ["Siguen en la linde. Uno se ha girado. Solo uno. Hacia aquí."])],
    ida=["La linde está vacía. Siete marcas en la hierba escarchada, todas iguales."], peso=0.6, descanso=36,
    importancia=9)

S("lampara_carburo", "la lámpara de carburo", (3, 3), "noche madrugada", "linde_lejos ramal", (0.5, 2.0), [
    E(0, "lampara_carburo", [
        "Una lámpara de carburo encendida en la linde. Esa luz blanca, temblona, de mina. A la altura del pecho de un hombre.",
        "Alguien con una lámpara de minero en el ramal. Quieto. La llama no se mueve. La llama del carburo siempre se mueve.",
    ], ["La lámpara sigue ahí. No baja, no sube. El carburo dura tres horas. Lleva más."], brilla=True)],
    ida=["Se ha apagado la lámpara. Dicen que en la mina, si se apaga el carburo, es que no hay aire."], peso=0.7,
    descanso=20, importancia=8)

S("ojos_altura", "los ojos", (3, 3), "noche madrugada", "centro linde", (0.2, 0.8), [
    E(0, "ojos_altos", [
        "Dos ojos al borde de la luz, devolviendo el brillo. A la altura de los míos. Los zorros no miden lo que yo.",
        "Unos ojos en la oscuridad, quietos. Altos. No parpadean como los de un zorro. No parpadean.",
    ], ["Los ojos siguen. A la misma altura. Si fuera un corzo, ya habría saltado. Llevan dos minutos."], brilla=True)],
    ida=["Ya no están los ojos. El corzo de la otra noche miraba así, dos segundos. Esto eran más."], peso=0.8,
    descanso=16, importancia=9, hueco=2.0, cond=["luz"], al_mirar=0.06)

S("manta_fred", "el de la manta", (3, 3), "manana tarde noche madrugada", "linde centro", (0.3, 1.5), [
    E(0, "figura_manta", [
        "Alguien en la linde con una manta por los hombros. Mi manta. La de cuadros que le di a Fred.",
        "Alguien de pie en mitad del claro con una manta por los hombros. Mi manta. La de cuadros que le di a Fred.",
    ], ["Sigue ahí con mi manta. No hace frío para él. Se la pone por algo."])],
    ida=["Se ha ido el de la manta. La manta no. La ha dejado en la hierba, doblada."], peso=2.0, una_vez=True,
    importancia=10, cond=["bandera:anoche_manta_infectado"], hueco=2.0)

S("nino_linde", "el niño", (3, 3), "manana dia tarde", "linde centro", (0.2, 1.0), [
    E(0, "nino", [
        "Un niño en la linde. Un pie descalzo. El otro con una zapatilla azul de velcro.",
        "Un niño en mitad del claro. Un pie descalzo. El otro con una zapatilla azul de velcro.",
    ], ["El niño sigue en la linde. Me saluda con la mano. Le falta un dedo, o lo tiene doblado. No sé.", "El niño sigue ahí. Me saluda con la mano. Le falta un dedo, o lo tiene doblado. No sé."])],
    ida=["El niño ya no está. No he contestado al saludo. No sé si ha sido peor."], peso=3.0, una_vez=True,
    importancia=10, cond=["visto:zapatilla_nino"], hueco=2.0)

S("golpes_cristal", "el que llama", (3, 3), "noche madrugada", "cristal", (0.1, 0.3), [
    E(0, "dedos_cristal", [
        "Unos dedos en el cristal, por fuera. Golpean dos veces. Dos. Como se llama en esta casa.",
    ], ["Vuelven los dos golpes. Toc. Toc. No pienso apagar la luz."])],
    ida=["Ya no golpean. El cristal tiene dos marcas grasientas, a la altura de los nudillos."], peso=0.5,
    descanso=40, importancia=10, susto="Audio/Inquietante/Puertas/golpe_doble_1", hueco=3.0, al_mirar=0.04)

S("cerca_furgoneta", "el de la furgoneta", (3, 3), "noche madrugada manana", "cerca", (0.3, 1.5), [
    E(0, "junto_furgoneta", [
        "Hay alguien dentro de la furgoneta. En el asiento del conductor. Con las manos en el volante. Las llaves las tengo yo.",
        "Alguien apoyado en la furgoneta, de espaldas a la casa, con la frente contra el cristal de la puerta. Como si se hubiera dormido de pie.",
    ], ["Sigue en la furgoneta. No se mueve. Por la mañana tengo que bajar al pueblo en ella."])],
    ida=["La furgoneta está vacía. El cristal del conductor tiene una mancha a la altura de una frente."], peso=0.6,
    descanso=40, importancia=9)

S("soldado_cordon", "los soldados", (2, 3), "manana dia", "linde ramal linde_lejos", (1.0, 4.0), [
    E(0, "soldados", [
        "Soldados entre los árboles. Tienden una cinta de un tronco a otro. Nadie viene a decirme si estoy dentro o fuera de ella.",
    ], ["Siguen los soldados. Uno fuma. Otro apunta hacia el monte con el fusil, por si acaso. Por si acaso qué."])],
    ida=["Se han ido los soldados. La cinta se ha quedado. Estoy dentro."], peso=0.5, una_vez=True, importancia=6)


# =====================================================================================================================
# LÍNEAS COMUNES
# =====================================================================================================================

SIGUE_COMUN = [
    "{nombre} sigue ahí.",
    "{nombre}, en el mismo sitio. Lo miro como quien mira el reloj.",
    "Nada ha cambiado ahí fuera. {Nombre}, la niebla, yo.",
    "{nombre} no se ha movido. Yo tampoco, si lo pienso.",
    "Ahí sigue {nombre}. Si dejo de mirar, ¿sigue igual?",
    "{Nombre}, todavía. Aparto la vista un momento y vuelvo. Todavía.",
    "{nombre} sigue en su sitio. Como el pozo, como el carro. Ya es parte del claro.",
    "Todo igual que antes. {Nombre} también.",
    "{nombre}. Ni más cerca ni más lejos. Lo compruebo con la cruz del marco.",
]

RECUERDOS = [
    ("El corzo de ayer no ha vuelto.", ["ido:corzo_linde", "!visto_hace<6:corzo_linde"]),
    ("Los jabalíes no han bajado hoy. Les gustaba el claro.", ["ido:jabalies_hozando", "fase>=1"]),
    ("El búho no está en el poste. Busco el bulto en lo alto aunque sé que no está.", ["ido:buho_poste", "noche"]),
    ("No ha vuelto el petirrojo. A lo mejor se lo ha llevado la garduña. A lo mejor algo peor.", ["ido:petirrojo_alfeizar", "fase>=1"]),
    ("Miro dónde estaba el jabalí. La hierba sigue negra.", ["ido:jabali_destripado"]),
    ("Busco la figura de la linde sin querer. Entre los dos pinos. No está. La sigo buscando.", ["ido:silueta_linde"]),
    ("Donde estuvo el que miraba, el barro tiene dos hoyos. No se rellenan.", ["ido:infectado_mirando"]),
    ("La vaca de los Arias no ha vuelto. Nadie ha subido a buscarla. Nadie va a subir.", ["ido:vaca_suelta", "fase>=1"]),
    ("Pienso en la gente del ramal. En que uno iba descalzo.", ["ido:procesion_monte"]),
    ("Miro dónde estuvo la zapatilla. Ahí no hay nada que mirar. La miro.", ["ido:zapatilla_nino"]),
    ("El lobo no ha vuelto a la loma. No volverá. Ya ha visto lo que quería.", ["ido:lobo_loma"]),
    ("Ya no pasan pájaros. Desde el primer día, ni uno hacia arriba.", ["ido:bandada_huye", "fase>=1"]),
    ("Busco el zorro sin querer. Me había acostumbrado a él.", ["ido:zorro_cruza", "!visto_hace<8:zorro_cruza"]),
    ("Las grajillas no han vuelto al cable. El cable se ha quedado tieso, sin peso.", ["ido:grajillas_tendido", "fase>=1"]),
    ("Los cuervos no han vuelto. Hasta los cuervos se cansan de algo.", ["ido:cuervos_claro", "!visto_hace<10:cuervos_claro"]),
    ("La liebre de la otra mañana. Me acuerdo de cómo escuchaba. Ahora escucho yo.", ["ido:liebre", "fase>=1"]),
    ("Pienso en el caballo. En de dónde vendría corriendo.", ["ido:caballo_suelto"]),
    ("El perro de la cadena no ha vuelto. Ojalá haya encontrado una casa con la puerta abierta. No hay casas con la puerta abierta.", ["ido:perro_cadena"]),
    ("Miro el pozo. La tapa en su sitio. No me fío de la tapa.", ["ido:tapa_pozo"]),
    ("Donde estuvo la chaqueta, el poste tiene una marca de humedad con forma de hombros.", ["ido:chaqueta_poste"]),
    ("Las huellas descalzas ya no están. Me sé el camino que hacían. Hasta el monte.", ["ido:huellas_descalzas"]),
    ("Miro la loma donde estaba el lobo. Ahí ya no queda nada que mire.", ["ido:lobo_loma", "fase>=1"]),
    ("Pienso en la mujer del árbol. En la canción. La sé entera. No sé de qué la sé.", ["ido:bajo_arbol_tararea"]),
    ("El carro. Lo miro para ver si se ha movido. Desde que se movió, lo miro siempre.", ["ido:carro_movido"]),
    ("Miro la linde por si vuelve la gente de la otra mañana. Mirando hacia arriba. Todos hacia arriba.", ["ido:fila_linde"]),
    ("Donde estaba el bulto del árbol, la hierba está amarilla. Con la forma del bulto.", ["ido:bulto_plastico"]),
]

AMBIENTE = [
    "El cristal está tan frío que la frente se me pega un poco.",
    ("Me veo en el cristal antes que el claro. Tengo cara de alguien que no duerme.", ["animo<=-2"]),
    ("Llovizna. Las gotas bajan por el cristal y se juntan en la cruz del marco.", ["!noche"]),
    ("La niebla lo emborrona todo. Lo de fuera parece un recuerdo de lo de fuera.", ["niebla>=2"]),
    ("El vaho de mi boca tapa medio claro. Lo limpio con la manga. Vuelve.", ["noche"]),
    ("La bombilla del porche zumba. Se oye desde aquí, a través del cristal.", ["noche", "luz"]),
    "Miro demasiado rato. Me doy cuenta porque se me ha enfriado el café.",
    "Cuento lo que hay fuera, como cuento los bidones. Por costumbre. Por no pensar.",
    ("El cristal tiene una burbuja vieja, de cuando se hacían a mano. Por ella todo se ve torcido.", ["fase<=1"]),
    ("Afuera huele a monte mojado. Aquí dentro, a leña y a mí.", ["fase<=1"]),
    ("La estufa crepita detrás. Delante, el frío. Yo en medio, como siempre.", []),
    ("No me aparto del cristal. Me parece que si me aparto, algo se va a mover.", ["fase>=2"]),
    ("Se me ha dormido la mano en el marco. No me había dado cuenta de que lo estaba apretando.", ["fase>=2"]),
    ("Pienso en el abuelo mirando por esta misma ventana. En qué vería él. En si veía esto.", ["fase>=1"]),
    ("El generador zumba y la torre le contesta. Si se callan, me entero antes por el oído que por la vista.", ["contexto:corriente"]),
    ("La luz se va yendo. Lo de fuera pierde el color antes que la forma.", ["contexto:hora:tarde"]),
    ("Amanece sin ganas. El gris de la ventana pasa de oscuro a menos oscuro y ahí se queda.", ["contexto:hora:madrugada|manana"]),
    ("Me tiemblan un poco las manos. Del frío. Digo que del frío.", ["fase>=2", "animo<=-1"]),
    ("Desde aquí la furgoneta parece un animal dormido. Mejor que lo siga pareciendo.", ["fase>=2", "!noche"]),
    ("Toco el cristal con un dedo. Está tan frío que parece mojado. No está mojado.", ["fase>=2"]),
]

# Ecos (coordinador, 3/12/2026): una línea por decisión de las cartas nuevas que no tenía eco. Sale cuando fuera no pasa
# nada nuevo («toda decisión tiene un eco más adelante», CALIDAD.md 2). (texto, bandera, condiciones extra)
ECOS = [
    ("Pienso en la rejilla de la alcantarilla, en el vaho. Los niños se reían. Yo no.", "echo_ninos_rejilla"),
    ("«Los que no han bajado.» La mujer del atrio lo dijo como quien dice la hora.", "pregunto_difuntos"),
    ("El puente seguirá cortado. El lunes, dijeron. Siempre es el lunes.", "hablo_cartero"),
    ("Mi carta para Sofía está en la cartera vacía del cartero. Más lejos que en el cajón no está.", "carta_al_cartero"),
    ("Todavía noto el apretón de la vieja de la cola. Dedos de pájaro.", "cedio_sitio"),
    ("«Uno abajo y uno arriba.» Lo dijo el del bar. Como cuando se carga doble.", "pregunto_estampido"),
    ("PM y un número a medias. Lo tengo apuntado. No sé para qué lo quiero.", "apunto_land_rover"),
    ("«Subía cuando los demás bajaban.» El abuelo, siempre al revés. Miro hacia la mina y lo pienso.", "pregunto_abuelo_viejo"),
    ("«Eso dijo él también.» Le dije al viejo que se confundía. Me miro las manos.", "nego_abuelo"),
    ("Una estantería de latas de pimentón llenas de polvo gris. Ella se acuerda. Alguien tiene que acordarse.", "pregunto_lata_polvo"),
    ("Los lobos de la otra madrugada se callaron los dos a la vez. Los lobos no hacen eso.", "oyo_lobos"),
    ("«Galería. Puerta. 7.» Con mi letra. No me acuerdo de haberlo escrito.", "sueno_siete"),
    ("El cubo de la gotera ya va por la mitad. El miércoles sigue entrando por el techo, gota a gota.", "gotera_cubo"),
    ("Desde el tejado, de noche, el monte parecía un animal dormido. Desde aquí parece despierto.", "subio_tejado_noche"),
    ("La trampa saltó y estaba vacía. Ni ratón ni queso. Lo que fuera sabía cómo.", "trampa_raton"),
    ("Hiervo el agua y deja un poso gris. El manantial sale del monte. Todo sale del monte.", "hierve_agua"),
    ("Sigo con el sabor del agua turbia en la boca. Hierro y piedra mojada.", "bebio_agua_turbia"),
    ("Las campanillas del porche están en el cajón, envueltas en un trapo. A veces las oigo igual.", "quito_campanillas"),
    ("El sobre de Sofía, contra el flexo, cada vez más torcido. Lo veo reflejado en el cristal.", "releyo_carta_daniel"),
    ("«Sin incidencias.» Lo escribí de una bandada que no hacía ruido.", "parte_estorninos"),
    ("La grieta del cristal. Paso el dedo. Todavía no corta.", "grieta_abierta"),
    ("Las hormigas del rincón, quietas contra la pared que da al monte, como si escucharan. Ahora escucho yo.", "siguio_hormigas"),
    ("Limpié el polvo del alféizar y el trapo quedó negro. Ha vuelto, más fino.", "limpio_polvo"),
    ("Llevo el calcetín del agujero. El borde quemado me roza el talón.", "calcetin_quemado"),
    ("Los jabalíes se fueron al trote, sin prisa, como quien sabe que va a volver. Van a volver.", "espanto_jabalies"),
    ("Salió el solitario. Mi madre diría que hoy es un buen día. Miro fuera para comprobarlo.", "solitario_salio"),
    ("Hice trampa al solitario. Si el día sale malo, no tengo de qué quejarme.", "solitario_trampa"),
    ("Un ciervo bramando en noviembre. Desde entonces el monte me parece que escucha.", "oyo_berrea"),
    ("Cierro los ojos y todavía veo los colores de la carta de ajuste. Y el pitido.", "miro_carta_ajuste"),
    ("Quedan lentejas en la olla. Mañana saben mejor, decía mi madre.", "olla_lentejas", ["dia<=3"]),
    ("La columna de polvo de la mina no se movía. Lo apunté. Sigo sin saber a quién se lo mando.", "parte_columna"),
    ("El mozo de la mina firmó un papel que no sabía leer. Me acuerdo de su olor a gasoil.", "llevo_mozo"),
    ("Me duele el nudillo de quitar las piedras del talud. Si pasó alguien, pasó.", "quito_piedras"),
    ("Apuntaron «torre» al lado de mi nombre y lo subrayaron dos veces.", "contesto_censo"),
    ("Le dije al de paisano que no vivía nadie conmigo. Lo apuntó sin mirarme. Lo sabía.", "mintio_censo"),
    ("«Para que nadie se quede atrás.» La sonrisa del de paisano no le subía a los ojos.", "pregunto_censo"),
    ("La cortinilla del coche de línea se movió un dedo. Alguien me vio golpear la puerta y siguió.", "corrio_coche_linea"),
    ("La sombra de la cal sigue en la puerta del abuelo. CONFORME. Aunque la borres, se lee.", "borro_conforme"),
    ("«Los de aquí sabemos leer.» Lo dijo la vecina por una rendija. Pienso en quién no sabe.", "pregunto_conforme"),
    ("El niño del cordón cogió el coche azul sin rozarme. Su madre no me miró. Hizo bien.", "paso_juguete"),
    ("Repaso Valdara de memoria: la iglesia, la plaza, el bar, el tejado del abuelo. Por si acaso.", "memorizo_valdara"),
    ("La mano de Elena en mi rodilla, un segundo. Ni una palabra. Me dura todavía.", "silencio_elena"),
    ("Tres dedos. Luego dos. Elena no dijo nada más y no hacía falta.", "pregunto_elena_cuantos"),
    ("«Ya apareció.» No dijo quién, ni cómo. El guante rojo seguirá clavado en el tablón.", "fue_casa_cura"),
    ("Una mesa puesta para cuatro y una dentadura en el suelo. No se me va de la cabeza.", "entro_casa_vacia"),
    ("Me pasé media mañana cerrando puertas de casas vacías. Como si eso las cuidara.", "cerro_puertas"),
    ("«Canelo. Casa de Tomás.» El perro de Tomás no se llamaba Canelo. O sí.", "leyo_chapita"),
    ("El crío del campanario tocaba para que se fueran. No sé quiénes. Él sí lo sabía.", "subio_rebato"),
    ("La jota del bar se quedó a la mitad. Me sé cómo seguía y no la canto.", "ultima_ronda"),
    ("La mujer de Ramiro lleva dos anillos en el mismo dedo. Dejó la puerta abierta.", "devolvio_anillo"),
    ("Contaba hasta el número de los que estamos dentro. Sin equivocarse nunca. Lo sabe.", "oyo_contar"),
    ("La frase del que hablaba en sueños. Tres veces. No era su voz.", "escucho_dormido"),
    ("El perro de Tomás salió contento a la niebla, como a recibir a alguien. No ha vuelto.", "abrio_al_perro"),
    ("El perro de Tomás temblaba moviendo el rabo. Miraba la puerta como se mira a alguien que quieres.", "sujeto_perro"),
    ("«¿Sigue ahí?» Una voz de mujer pegada al micrófono. Sigo aquí.", "contesto_pulsador"),
    ("Desenchufé la emisora y la luz de la torre siguió encendida. Miro la torre por si parpadea.", "desenchufo_emisora"),
    ("El nudo del abuelo. «Este no se suelta nunca.» Lo hago con el cordón de la bota sin darme cuenta.", "recuerda_abuelo"),
    ("Cuarenta segundos sin nada, ni el generador. Ahora cada silencio lo cuento.", "conto_silencio"),
    ("Los golpes venían de debajo de la placa de la caseta. La placa que nunca he levantado.", "bajo_golpes"),
    ("Doce segundos entre golpe y golpe. Doce minutos hasta que pararon. Doce.", "conto_golpes"),
    ("La bolsa sigue junto a la puerta. La miro como a un perro que espera el paseo.", "preparo_bolsa"),
    ("Deshice la bolsa. Cada cosa en su sitio. Ninguna está en su sitio.", "deshizo_bolsa"),
    ("Me sale un día menos de los que hay tachados. Lo cuento otra vez mirando fuera. Me sigue faltando uno.", "conto_dias"),
    ("El mes que viene, en blanco, en la pared. Un hueco con días.", "arranco_calendario"),
    ("«Volveremos a por ustedes.» No dijo cuándo. Miro el camino por si suben.", "dijo_cuantos"),
    ("Le dije al sargento que vivía solo. Miró la ventana antes de apuntarlo.", "mintio_sargento"),
    ("No le abrí al sargento. Apuntó la cabaña igual. Estamos en una lista.", "no_abrio_sargento"),
    ("La figurita de cera sigue en el bolsillo del pecho. Templada. Sin cara.", "guardo_figura_cera"),
    ("Borré las dos fechas del capó, 12-XI y 16-XI. El polvo nuevo ya está cayendo encima.", "borro_fechas"),
    ("La gorra de Fred, en el cajón, con la carta de Sofía. «No me abras.»", "guardo_gorra"),
    ("Quemé la gorra de Fred. La estufa todavía huele a lana.", "quemo_gorra"),
    ("Las huellas subían rectas al monte, sin rodear ni una piedra. Me volví a mitad de cuesta. Sé dónde acababan.", "siguio_cuatro"),
    ("Barrí las huellas antes de que las vieran. Nadie me preguntó. Eso es lo que me preocupa.", "borro_cuatro"),
    ("Desde que les conté lo de las huellas, uno comprueba la tranca cada hora.", "conto_cuatro"),
    ("Gente pequeña, en fila, entrando en la mina. Lo vi con los prismáticos, con el valle limpio.", "vio_valle_limpio"),
    ("Al fondo de la despensa, detrás de todo, el melocotón en almíbar. Algo que guardar.", "guardo_ultima_lata"),
    ("Dos golpes, pausa, tres. Abrí y solo estaba su gorra en la barandilla.", "abrio_ritmo_fred"),
    ("Le pregunté el santo y seña y repitió los golpes. Igual. Como una grabación.", "pregunto_sena"),
    ("«No es asunto suyo.» No era la voz de Salcedo.", "llamo_incendio"),
    ("Valdara ardió tres horas. Donde estaba la niebla ahora hay una nube marrón.", "vio_arder"),
    ("Sin linterna, el quinqué no llega a las esquinas. Las esquinas de esta casa crecen de noche.", "sin_linterna"),
    ("El hombre del porche, de espaldas, vestido de domingo. Se metió entre los árboles sin volverse.", "espero_espalda"),
    ("Giró la cabeza lo justo para que yo supiera que me había oído. Nada más. Bastaba.", "hablo_espalda"),
    ("No apagué el quinqué. Él lloró de cara a la pared. O algo que sonaba a llorar.", "no_apago_por_el"),
    ("Con la luz baja le brillaban los ojos como a un gato. No he vuelto a subirla.", "bajo_luz_por_el"),
    ("Desde la torre, el cuartel era un cuadrado rojo. A las cuatro se apagó. No lo apagué yo.", "noche_torre_sola"),
    ("Un órgano en una iglesia que no tiene órgano. Y después, aplausos. Pocos.", "oyo_organo"),
    ("Le acerqué al fuego y por la mañana la pierna estaba menos gris. O eso quise ver.", "acerco_al_fuego"),
    ("«¿Puedes apagar la linterna?» Me lo pidió muy amable. No la apagué.", "linterna_en_mano"),
    ("La medalla de la Virgen del Carmen, en mi bolsillo. La de los mineros. Alguien la quería en el manantial.", "quito_medalla"),
    ("Doce camiones bajando y ninguno subiendo. En el último, alguien levantó la mano.", "conto_camiones_bajan"),
    ("Debajo del manual de la emisora, dos páginas para quien me releve. Si sube alguien.", "escribio_relevo"),
    ("La foto del abuelo tardó más en arder que las otras.", "quemo_fotos"),
    ("Desde la pared del cuartel me miran mi madre, Sofía y el abuelo. A mí, no a la ventana.", "fotos_pared"),
    ("Estuve aquí con cinco años, delante de esta torre. Nadie me lo dijo nunca.", "miro_torre_foto"),
    ("Tres rápidas, una larga. La luz de la torre y los pitidos de la radio llevan el mismo ritmo.", "apunto_ritmo_torre"),
    ("Un triángulo dentro de un círculo, en el precinto de la caja de la luz. Lo he visto en algún sitio.", "subio_caja_luz"),
    ("Un clic en la emisora, como alguien que aprieta para hablar. No habló. Soltó.", "llamo_todos_canales"),
    ("Quemé la silla que cojeaba. Ahora cenamos de pie.", "quemo_silla"),
    ("«Mi suegro, que no está bien.» El del bar subía la radio. Debajo, los golpes.", "pregunto_arcon"),
    ("Palomas muertas en el campanario y la campana vibrando sin que nadie la tocara.", "subio_campanario"),
    ("Alguien dejó de moverse detrás de la puerta de la cruz en cuanto llamé.", "llamo_puerta_cruz"),
    ("«Por las personas que hay dentro. O las que había.» Cruces de cal con números.", "pregunto_cruces"),
    ("La caja pesaba mucho para lo que era. «No la abráis.» Nadie la abrió.", "cargo_caja"),
    ("En un dibujo de la escuela estaba esta casa, con la luz amarilla. «El señor de la torre.»", "vio_dibujos_escuela"),
    ("Medio pueblo miraba la furgoneta. Ninguno me miraba a mí. Ahora la miro yo.", "vigilo_furgo"),
    ("«No dejes la furgo sola de noche.» Salcedo lo dijo bajando la voz. Ahí fuera está, sola.", "conto_furgo_salcedo"),
    ("La vieja de la hoguera no pesaba nada. Lloraba sin ruido. La manta ardió igual.", "aparto_vieja"),
    ("«Ya sé lo que pone. Quería oírlo.» El mozo del papel.", "leyo_papel_mozo"),
    ("Le dije al mozo que quemara el papel. Me miró como si le hubiera dicho que se pegara un tiro.", "quemar_papel_mozo"),
    ("La mirada de Elena cuando le llevé al niño de la tos. No sé si era gracias.", "llevo_nino_elena"),
    ("«Que no toquemos a nadie con la pierna vendada.» El soldado de los granos no tendría veinte años.", "hablo_soldado"),
    ("«No venga de noche.» Le di el paquete entero al soldado. Me lo pagó con eso.", "dio_tabaco_soldado"),
    ("«Que todavía están dentro.» La vieja de la vela rezaba mirando la boca de la mina.", "pregunto_vieja_vela"),
    ("«No dejes que bajen la luz.» Con mi letra. Miro la bombilla del porche.", "leyo_diario_cuatro"),
    ("Quemé la hoja del diario sin leerla. No sé qué me dije a las cuatro de la madrugada.", "arranco_hoja_cuatro"),
    ("La franja blanca entre las tablas, junto a la puerta. Olía a galería y se deshacía al tocarla.", "busco_olor"),
    ("Dos manchas oscuras en la escarcha del porche, de pie, delante de la puerta. Las he mirado tanto que las veo.", "mirilla_pasos"),
    ("El pomo giró hasta el tope y volvió despacio. Lo miro cada vez que paso.", "vio_pomo"),
    ("Pregunté quién era. Se fue despacio, sin miedo a que le oyera.", "pregunto_pomo"),
    ("Cinco marcas en la cera de la vela del porche, como dedos que aprietan.", "reencendio_vela"),
    ("Un alambre nuevo en la llave del manantial. Alguien no quiere que tengamos agua. O que la bebamos.", "subio_manantial"),
    ("La camisa helada con los brazos en alto, como alguien a quien apuntan. No la tendí así.", "descolgo_camisa"),
    ("Cuando pregunté por las sardinas, cada uno miró a otro. Nadie me miró a mí.", "pregunto_despensa"),
    ("El candado del generador está en la despensa. Me preguntaron por qué. No contesté.", "candado_despensa"),
    ("El gallinero barrido, sin una pluma. Echo de menos al gallo que odiaba.", "bajo_gallo"),
    ("La grieta: un palmo y dos dedos. Lo apunto como si importara. Importa.", "midio_grieta"),
    ("Ningún zapato de los de dentro coincidía con las pisadas. Uno casi.", "comparo_pisadas"),
    ("No apunté el humo negro de Valdara. Olía a lana quemada. Salcedo lo vería mejor que yo, me dije.", "callo_humo"),
    ("El perro de Tomás duerme junto a la estufa como si fuera suyo. Tomás no iba a ningún sitio sin él.", "perro_en_casa"),
    ("El perro de Tomás se quedó en el porche mirando hacia el pueblo. Esperaba a alguien.", "perro_agua_porche"),
    ("Medio bidón de gasolina del Renault de la sillita. Todavía me sabe la boca.", "robo_gasolina_r12"),
    ("Dejé las llaves puestas en el Renault, por si volvían. La sillita vacía no se me va.", "dejo_r12"),
    ("Dieciocho crujidos. El último no era madera. Era un nudillo, muy suave.", "crujidos_de_mas"),
    ("«No salgas.» Salcedo, sin decir cambio. Dos disparos y luego todos los perros.", "pregunto_disparos"),
    ("Faros sin motor. Se apagaron justo cuando pegué el ojo a la mirilla.", "vio_faros_mudos"),
    ("Tapé la grieta con cera y silbó por otro sitio. El cristal aprende.", "grieta_cera"),
    ("Dejé el quinqué encendido toda la noche. El que quería apagarlo amaneció con los ojos rojos.", "luz_toda_noche"),
    ("Apagué el quinqué y alguien suspiró, aliviado. No sé cuál de los dos. Lo pienso cada vez que anochece.", "apago_luz_noche"),
    ("La vela del porche, como hacía la abuela. Para los que están fuera. Fuera hay muchos.", "vela_porche"),
    ("«Ni de ti.» Lo dijo bajito, sin mirarme. Yo tampoco me fío de mí.", "pregunto_insomne"),
    ("Hicimos guardia sin hablar. Se durmió sentado y le puse la manta. Eso también es hacer guardia.", "guardia_compartida"),
    ("«No abandonar sus domicilios.» Tres veces, palabra por palabra, y una sardana entre medias.", "oyo_boletin"),
    ("Turismo oscuro, pista de acceso, cinco minutos parado. Lo apunté como un parte de verdad. Miro la pista.", "apunto_coche_pista"),
    ("Salí al porche para que me viera el del coche. Se fue justo entonces. Me vio.", "se_dejo_ver"),
    ("Me dejó ganar a las damas y los dos hicimos como que no. Los garbanzos siguen en el cartón.", "jugo_damas"),
    ("Un metro cada cuatro segundos, sin viento. La niebla no espera al viento.", "cronometro_niebla"),
    ("La manta enrollada sigue bajo la puerta. Por si acaso. Por si acaso qué.", "tapo_rendijas"),
    ("El papel del racionamiento, clavado en la despensa. Todos lo leen dos veces. Yo tres.", "racionado"),
    ("«De una rozadura.» Lo dijo demasiado rápido. Lleva el pantalón por fuera de las botas.", "pregunto_venda"),
    ("La venda olía dulce al arder. Nadie preguntó por ella. Nadie.", "quemo_venda"),
    ("El corzo de la carretera pesaba menos de lo que debía. Le faltaba lo de dentro.", "aparto_corzo"),
    ("Los tacones de la mujer de la maleta sonaban mucho después de que debiera estar lejos. A veces los oigo.", "insistio_maleta"),
    ("Conduje a ciegas, con la cabeza por la ventanilla. Llegué. No sé cómo. Esa es la parte que me asusta.", "conduce_ciego"),
]

# Ecos de las cartas anteriores (EVENTOS.md, EVENTOS_2.md, guion) que tampoco tenían eco.
ECOS += [
    ("Debajo del colchón, el cuaderno del abuelo. Duermo encima de lo que sé.", "callo_cuaderno"),
    ("El cuaderno del abuelo, envuelto en periódico: «Para entregar». Sigo sin saber a quién.", "cuaderno_para_autoridades"),
    ("Le devolví el saludo al de los monos blancos. Me pregunto de qué lado levanté la mano.", "saludo_monos"),
    ("El corzo que se fue sin prisa. Hacía días que no veía algo vivo sin miedo.", "miro_corzo"),
    ("Saludé a una cortina en la calle Mayor. Detrás había una niña. Sigo sintiéndome mayor.", "saludo_nina"),
    ("«El turno de noche está en su puesto.» Y alguien tarareando detrás. Lo oigo todavía.", "pregunto_turno"),
    ("«Torre.» «Torre.» No contesté y la voz cortó. No sé qué entendió de mi silencio.", "silencio_voz"),
    ("«La de las galerías, 03. La mantiene usted.» La depresión. Miro el suelo antes que el monte.", "pregunto_depresion"),
    ("Fred me pasó la petaca a las cinco y la cogí sin limpiar el gollete. Eso también es una conversación.", "madrugada_con_fred"),
    ("La toalla del quicio amaneció mojada y fría. La niebla entró igual. Huele igual.", "toalla_puerta"),
    ("Barro rojizo en las suelas, con brillos. En el camino de la cabaña la tierra es negra.", "barro_mina"),
    ("Las botas se secan junto a la estufa. El cuartel huele a cuero mojado.", "botas_secando", ["dia<=3"]),
    ("Siete veces comprobé la tranca. Ahora la miro y cuento solo.", "comprueba_tranca"),
    ("El soldado perdido dijo que cerraban la carretera el domingo. Que no se lo dijera a nadie. No se lo he dicho a nadie.", "subio_soldado"),
    ("Un ojo en la mirilla de la casa del tejado. Luego, el ojo ya no estaba.", "llamo_casa_tejado"),
    ("Fregué un escalón limpio con la mujer de la lejía. Todavía me huelen las manos.", "ayudo_lejia"),
    ("La mujer de la lejía me miró como si el escalón lo hubiera manchado yo.", "pregunto_lejia"),
    ("«Chaqueta de pana marrón.» Busco una chaqueta de pana entre los árboles sin querer.", "leyo_cartel"),
    ("Arranqué un cartel del desaparecido. En la persiana quedaban tres iguales. Lo llevo doblado en cuatro.", "arranco_cartel"),
    ("Conté lo del sargento y la cabra. Al final solo me reía yo.", "conto_mili"),
    ("El cuento de la niña que guardaba el fuego. Lo acabé para mí. Sigue sirviendo.", "conto_cuento_madre"),
    ("Fred se dejó ganar a la brisca. No se lo dije. Él sabe que lo sé.", "brisca_fred"),
    ("Mi foto del carné de la Diputación, arañada de lado a lado por el hielo del parabrisas.", "carne_rayado"),
    ("«Sus vecinos.» Catorce veranos sin venir dan para una esquela sin nombre.", "leyo_esquela"),
    ("«No dejes que pare.» La voz del abuelo, como una cinta. Le contesté a una cinta.", "hablo_con_abuelo"),
    ("Un hombre preguntaba por el cuartel de Boñar desde la cabina. Valdara no le sonaba de nada.", "cogio_cabina"),
    ("Siete camiones. Ocho con el último, el que hizo temblar los cristales.", "conto_camiones"),
    ("«Por ahí no sube nadie con luz.» La pista cerrada del 79. Miro hacia allí por si hay luz.", "pregunto_luz"),
    ("El perro atado del pueblo bebió hasta toser y me lamió la mano. ¿Quién le pondrá agua mañana?", "agua_perro_ajeno"),
    ("Solté al perro atado y se fue hacia el monte sin mirar atrás. Todos van hacia el monte.", "solto_perro_ajeno"),
    ("Dos líneas a Sofía en el margen del diario. Nada importante. Me sentó bien igual.", "sueno_sofia"),
    ("El búho se apartó como para dejar pasar a alguien. Ese minuto de silencio sigue aquí.", "escucho_silencio"),
    ("Un sobre de Vértice, Departamento de Personal, en un buzón de Valdara. Dirigido a quien no debía.", "miro_buzon"),
    ("Conté la leña dos veces y me salieron dos números. Ninguno de los dos me gusta.", "conto_lena"),
    ("Las huellas pequeñas de la tiza iban hacia la iglesia. No quedaba ningún niño en la plaza.", "pregunto_tiza"),
    ("La tiza se fue con la bota. El carbón no.", "borro_tiza"),
    ("Lijé la marca de la puerta y ahora se ve más, más clara que la madera vieja.", "lijo_marca"),
    ("«8:05, niebla, cinco metros.» Lo apunté. No sé para quién.", "apunto_parte"),
    ("En la cola del pan hablaban de un tal Anselmo, que ya en el 79 decía cosas.", "cola_pan"),
    ("Cuatro minutos de radio de madrugada y la luz del dial se apagó sola.", "escucho_radio_madrugada"),
    ("Mi ropa olía a tierra en el armario. La leña, apilada distinta. Alguien estuvo aquí.", "reviso_casa"),
    ("Tiré el pájaro muerto al monte y no oí dónde caía. Sigo sin oírlo.", "pajaro_tirado"),
    ("«Aquí Vértice.» La costumbre contestó antes que la cabeza. Lo dijeron ellos, no yo.", "voz_indicativo"),
    ("«Recibido, 03. Anotado.» Les dije adónde iba. Anotado dónde.", "voz_sabe_salidas"),
    ("Una teja rota «de recuerdo», por sujetar una escalera. La tengo en la repisa.", "sujeto_escalera"),
    ("La estufa tibia hasta la madrugada. Tibia. Esa palabra.", "estufa_brasas", ["dia<=3"]),
    ("La venda de la pierna, apretada como en la mili. No la veo, que es lo que quería.", "pierna_vendada"),
    ("A dos centímetros, algo. Lejos, como si la pierna fuera de otro. Me froto la rodilla.", "pincho_pierna"),
    ("Le dije al de la emisora que volviera al coche y cerrara. «Vale.» Luego, nada.", "cb_coche"),
    ("«Sigue la luz de la torre.» «Ya la veo.» No volvió a hablar. Miro la pista.", "cb_sube"),
    ("Apagué la emisora con el del coche al otro lado. Me quedé con la mano en el mando.", "cb_apago"),
    ("«No apagues la torre aunque te lo pida el abuelo.» El abuelo lleva tres años muerto.", "leyo_linea_diario"),
    ("Arranqué la hoja del diario sin leerla. Me arrepiento cada vez que paso por la estufa.", "arranco_hoja_diario"),
    ("Apreté la bombilla con el trapo y dejó de parpadear. Durante un rato.", "apreto_bombilla"),
    ("Media lata cada uno. Nadie dijo nada. Yo tampoco.", "raciona"),
    ("«Daniel. Cambio.» Cuatro veces. No contesté. La ampolla sigue en la caja de las pilas.", "no_contesto_dosis"),
    ("Las llaves del 127, en el bolso, debajo del asiento. Si vuelve, las encontrará.", "apago_127"),
    ("Medio bidón de gasolina del 127. Nadie me vio. Eso creo.", "robo_127"),
    ("Una D torcida y un 72 en el vaho del cristal de la torre. En el 72 yo tenía nueve años.", "leyo_vaho"),
    ("El guardia se llevó dos dedos al tricornio y no paró.", "saludo_guardia"),
    ("Miré al suelo cuando pasó el guardia, como si hubiera hecho algo. Igual lo he hecho.", "miro_suelo_guardia"),
    ("La polilla del parabrisas me miró con los dibujos de las alas hasta Valdara.", "dejo_polilla"),
    ("Di cuerda al reloj hasta el tope. A las tres y trece me dormí. Las tres y trece.", "reloj_cuerda"),
    ("Conté hasta cien respiraciones y me dormí contando. No sé de quién eran las últimas.", "conto_respiraciones"),
    ("«No tengo nada de lo que tienen esos.» Fred, y su vagoneta del 79.", "pregunto_cojera_fred"),
    ("La nana de mi madre, exacta, tarareada fuera. Cerré la ventana. La tengo en la cabeza.", "oyo_tarareo"),
    ("El del coche sin gasolina se rió de alivio cuando le dije que era el de la torre.", "cb_contesto"),
    ("Diez veces la misma pregunta por la emisora. A la undécima ya no dijo «cambio».", "cb_escucho"),
    ("Le dije a Fred que no tocara mis cosas. Ya no me hace café.", "fred_rinyo_cafe"),
    ("Diez vueltas de alambre en el bidón. Si alguien lo quiere, que se corte las manos.", "bidon_atado"),
    ("Un bidón escondido bajo el pino grande. Miro los pinos desde aquí. Todos parecen el grande.", "bidon_escondido"),
    ("Dormí con la mano en el mango del hacha. Soñé con la galería siete.", "duerme_con_hacha"),
    ("Grabé encima de la cinta de las cajas. Ahora la cinta dice niebla. Yo sé lo que decía.", "borro_cajas"),
    ("«Por la pista vieja, cojeando hacia la barrera.» Fred. Miro hacia la pista vieja.", "sabe_donde_fred"),
    ("La canción de la radio de la furgoneta, once veces. Me sé el trozo y no el resto.", "dejo_cancion"),
    ("El perro de lejos se cortó en mitad del aullido, como si le taparan el hocico.", "oyo_perro_lejos"),
    ("La mano en la escarcha del cristal. Por la mañana, más alta. No puede ser.", "dejo_escarcha"),
    ("La figura de la cámara 02, una hora sin moverse. Cuando volví, no estaba.", "miro_02"),
    ("Mi bufanda en el cuello del viejo de la silla. Tenía las manos muy blancas.", "bufanda_viejo"),
    ("«Ya viene. Ya viene.» El viejo de la silla, mirando el monte. No dijo quién.", "pregunto_viejo"),
    ("A la altura de mi cara, en la madera del porche, la marca. La vi por la mirilla.", "miro_golpe"),
    ("Me quedé sentado en el catre hasta que dejó de ser de noche. El golpe no volvió.", "golpe_madrugada"),
    ("Dentro de la iglesia hacía calor de cuerpos y de velas. Si se hace de noche, allí se sobrevive.", "refugio_iglesia"),
    ("Subí los ochenta escalones de noche. Dormía. O estaba tumbado con los ojos abiertos.", "subio_torre_noche"),
    ("Me llevé las pilas del transistor de una casa puesta. Una cortina se movió enfrente.", "cogio_pilas_casa"),
    ("Bajé en camiseta a golpear el filtro del generador. Todavía tengo frío en los brazos.", "bajo_generador_noche"),
    ("Me tapé la cabeza mientras el generador tosía. A la sexta dejé de contar.", "generador_toso"),
    ("«3:40. Una luz en la pista de la mina. Baja.» La letra me salió temblando.", "vio_luz_mina"),
    ("Corrí la cortina y la luz del monte se me quedó en el párpado.", "no_miro_luz"),
    ("«Lo siento, Daniel.» A Salcedo se le escapó el tú. Me acuerdo más de eso que del acta.", "acta_casa_abuelo"),
    ("El gato del bordillo se comió el chorizo sin dejar de mirarme.", "gato_comida"),
    ("Doscientas cuarenta toses. Luego me dormí, o se durmió.", "conto_toses"),
    ("La oveja de la carretera llevaba el hierro de Tomás y una pata mojada hasta arriba.", "paro_por_oveja"),
]

# La ventana tapiada (m_tar_tablas «Clavarlas», f_mad_grieta «Clavar una tabla por dentro»).
TAPIADA = [
    "Tablas. Por las rendijas, una raya gris. Lo que haya fuera, que se quede fuera.",
    "Pego el ojo a una rendija. Niebla, o el claro, o nada. Desde aquí es lo mismo.",
    "La ventana ya no es una ventana. Es una pared que deja pasar un hilo de frío.",
    "Las tablas aguantan. Las miro como si fueran a decirme algo.",
    "Por la rendija de arriba entra un poco de luz. Sé la hora por el color.",
    ("Por las rendijas se cuela el resplandor amarillo de la bombilla. Nada más.", ["noche", "luz"]),
    ("Detrás de las tablas, el claro. Lo imagino entero. Lo imagino lleno.", ["fase>=2"]),
    ("Un roce al otro lado de las tablas. Muy suave. Como una mano que busca la junta.", ["fase>=3", "noche"]),
    ("Clavé las tablas para que nadie mirara dentro. Ahora no sé quién mira.", ["fase>=2"]),
    "Cuento las tablas: cinco. Las clavé yo. Lo digo para acordarme.",
    "Huele a madera húmeda y a resina. Es lo único que me dice la ventana ahora.",
    "Apoyo la frente en las tablas. Están frías. Detrás, el frío de verdad.",
    ("Una franja de luz sucia en el suelo, de la rendija. Se mueve muy despacio con el día.", ["!noche"]),
    ("Por la rendija, a ratos, pasa la niebla. Se ve moverse como agua.", ["niebla>=2"]),
    "Me pregunto si desde fuera se ve que estoy aquí. Una casa tapiada dice que dentro hay alguien.",
    "Ni el claro, ni el pozo, ni la furgoneta. Sigo sabiendo dónde está cada cosa.",
    ("Un golpe seco contra las tablas. Una piña. Digo que una piña.", ["fase>=2"]),
    "El clavo de abajo se ha salido un dedo. Lo vuelvo a meter con el tacón de la bota.",
    ("Con las tablas, la casa ya no tiene cara hacia el monte. Mejor. Que no nos mire.", ["fase>=1"]),
    "Silencio detrás de las tablas. El silencio también se cuela por las rendijas.",
]

VACIO = [
    # Fase 0: la vida del monte, normal.
    ("El claro, la furgoneta, el sendero. Lo de siempre.", ["fase<=0"]),
    ("Nada. Hierba, barro, pinos. Un sitio donde no pasa nada desde hace cuatrocientos años.", ["fase<=0"]),
    ("Nada fuera. Una piña cae del pino más cercano y bota dos veces. Eso es todo el espectáculo.", ["fase<=0", "!noche"]),
    ("El monte respira. Se oyen pájaros que no se ven.", ["fase<=0", "!noche"]),
    ("No hay nada. El abuelo decía que mirar por la ventana sin buscar nada es de viejos. Pues eso.", ["fase<=0"]),
    ("Fuera, nada. La furgoneta tiene barro hasta las puertas. Un día la lavo.", ["fase<=0", "!noche"]),
    ("Fuera no hay nada que ver. Me veo a mí, en el cristal, con cara de vigilante.", ["fase<=0", "noche"]),
    ("Noche cerrada. La bombilla del porche y un círculo de barro. El resto, por fe.", ["noche", "luz", "fase<=1"]),
    ("Sin la bombilla, el cristal es un espejo. El claro está ahí detrás. Supongo.", ["noche", "!luz"]),
    ("La niebla de la noche se ha sentado en el claro como una vaca.", ["noche", "fase<=1"]),
    ("Nada. El viento mueve el pino y el pino mueve la sombra del pino.", ["fase<=1", "!noche"]),
    ("Ni un pájaro. Será el frío.", ["fase<=1", "!noche"]),
    ("La niebla se arrastra por el claro sin prisa. La bombilla le pone un borde amarillo.", ["fase<=0", "noche", "luz"]),
    ("Nada. Un ruido de rama, lejos. Un animal que pasa y no se deja ver. El monte es suyo de noche.", ["fase<=0", "noche"]),
    ("Fuera, la noche y la niebla, una encima de otra. Lo que haya, está debajo.", ["fase<=0", "noche"]),
    ("Nada. Se oye el generador de la torre, o me lo imagino. A estas horas uno se imagina el generador.", ["fase<=0", "noche"]),
    ("El cristal está empañado por dentro. Lo limpio con la manga. Fuera, lo mismo: nada.", ["fase<=0", "noche"]),
    ("Nada. El búho de todas las noches, que se oye y no se ve.", ["fase<=0", "noche"]),
    ("Noche. La furgoneta es un bulto más oscuro que lo oscuro. Lo demás, ni eso.", ["fase<=0", "noche"]),
    ("No se ve nada. A estas horas, en el pueblo, aún habrá luz en el bar. Aquí arriba no hay pueblo.", ["fase<=0", "contexto:hora:noche"]),
    ("Nada. Me quedo mirando la niebla como se mira la lumbre. Hipnotiza igual y calienta menos.", ["fase<=0", "noche"]),
    ("Las cuatro y pico. A estas horas no hay nada fuera. Nada que esté despierto.", ["fase<=0", "contexto:hora:madrugada"]),
    ("Clarea por detrás de las lomas. Primero el monte, luego los pinos, luego el claro. Vacío.", ["fase<=0", "contexto:hora:manana"]),
    ("Nada. Rocío en la hierba. Si hubiera pasado algo esta noche, se vería el rastro. No hay rastro.", ["fase<=0", "contexto:hora:manana"]),
    ("Mediodía gris. El claro tiene la luz de una cocina sin ventanas.", ["fase<=0", "contexto:hora:dia"]),
    ("Nada. Un cuervo lejos, una vez. Luego se calla, como si le hubieran mandado callar.", ["fase<=1", "!noche"]),
    ("El claro, quieto. El tendido, quieto. Hasta la niebla parece que se ha parado a pensar.", ["fase<=1"]),
    ("Nada. El pozo, el carro, el árbol seco. Los mismos tres de siempre, en el mismo sitio.", ["fase<=1"]),
    ("Atardece. Los pinos se juntan en una sola mancha. Nada se mueve en ella.", ["fase<=1", "contexto:hora:tarde"]),
    ("Nada. Ni el humo de una chimenea en todo el valle. El valle no está tan lejos.", ["fase>=1", "!noche", "niebla<=1"]),
    ("El claro vacío. Me doy cuenta de que estoy esperando ver a alguien. No sé a quién.", ["fase>=1"]),
    ("Nada. Ayer a esta hora pasaban pájaros. Hoy no pasa nada que vuele.", ["fase>=1", "!noche"]),
    ("Las lomas, los pinos, el tendido hasta la torre. Desde aquí parece una postal de las de la Caja.", ["fase<=0", "niebla<=1", "!noche"]),
    # Fase 1: el silencio empieza a notarse.
    ("No hay nada. Ni pájaros. Ayer había pájaros.", ["fase>=1", "!noche"]),
    ("El claro está vacío y quieto. Demasiado quieto. Hasta el pino ha dejado de moverse.", ["fase>=1"]),
    ("Nada fuera. Llevo un rato esperando que pase algo. Eso es nuevo: antes no esperaba.", ["fase>=1"]),
    ("Nada. El monte se ha callado. Cuando se calla el monte, hay que callarse también.", ["fase>=1"]),
    ("Ni un ruido. Ni un pájaro, ni el viento. Como cuando en el cine se va a cortar la película.", ["fase>=1", "!noche"]),
    ("El claro, vacío. La niebla le da un color de foto vieja. De foto de alguien que ya no está.", ["fase>=1", "niebla>=2"]),
    ("Nada que ver. Me quedo mirando igual. Por si acaso. Por si acaso qué.", ["fase>=1"]),
    # Fase 2 y 3: lo vacío también da miedo.
    ("Nada. Lo cual, a estas alturas, también es algo.", ["fase>=2"]),
    ("El claro está vacío. Lo repaso entero, de izquierda a derecha, como me enseñaron en la torre. Vacío.", ["fase>=2"]),
    ("No hay nadie. Lo digo en voz alta. No hay nadie. Suena peor en voz alta.", ["fase>=2"]),
    ("Fuera no hay nada. Aun así me aparto del cristal. Que no me vean mirando.", ["fase>=2", "noche"]),
    ("La niebla. Solo la niebla. La miro tanto que empieza a tener formas.", ["fase>=2", "niebla>=2"]),
    ("No se ve nada. Si hubiera alguien ahí fuera, mirando, tampoco lo vería. Él a mí sí.", ["fase>=2", "noche"]),
    ("El claro está vacío. Huele a tierra mojada y a algo más, a algo dulce, como fruta pasada.", ["fase>=2"]),
    ("Nada. El árbol seco, el pozo, el carro. Los cuento. Siguen siendo tres.", ["fase>=2"]),
    ("Vacío. Lo prefiero. Que conste que lo prefiero.", ["fase>=3"]),
    ("Fuera, nada. Dentro, yo. No sé cuál de las dos cosas me tranquiliza menos.", ["fase>=3", "animo<=-1"]),
    ("Nada. No me fío.", ["fase>=3"]),
    ("Con esta niebla, el claro se acaba en la furgoneta. Más allá podría haber cualquier cosa. Hay cualquier cosa.", ["niebla>=3"]),
    ("La niebla pega en el cristal. Si pongo la mano, noto el frío. Si la quito, queda la marca. Fuera no hay nada.", ["niebla>=3"]),
    ("Niebla espesa. Desde aquí, el mundo mide diez metros.", ["niebla>=4"]),
    ("La escarcha ha blanqueado la explanada. Se verían huellas. No hay huellas. Bien.", ["!noche", "fase>=1"]),
    ("El claro de siempre. Lo miro hasta que deja de parecer el de siempre.", []),
    ("Nada. Nada. Bien.", ["fase>=1"]),
]


def escribir():
    datos = {
        "version": 1,
        "nota": "Generado por tools/ventana/mundo_ventana.py (no editar a mano). Lo lee MundoVentana.cs. "
                "Coordinador, 2/12/2026: el mundo de fuera de la ventana va por horas de juego y lo que aparece se queda.",
        "probHora": [0.20, 0.24, 0.28, 0.30],
        "horasAtras": 18,
        "alcanceNiebla": [500, 120, 45, 25, 12, 6],
        "alcanceNocheLuz": 12, "alcanceNocheSinLuz": 5, "factorBrilla": 2.5,
        "probSigue": 0.75, "probRecuerdo": 0.35, "horasRecuerdo": 30,
        "sitios": [{"id": i, "dist": d, "nota": n} for i, d, n in SITIOS],
        "sucesos": SUCESOS,
        "sigueComun": L("comun", SIGUE_COMUN),
        "recuerdos": L("recuerdo", RECUERDOS),
        "vacio": L("vacio", VACIO),
        "ambiente": L("ambiente", AMBIENTE),
        "ecos": [dict(l, condiciones=l.get("condiciones", [])) for l in L("eco", [(t[0], ["bandera:" + t[1]] + (t[2] if len(t) > 2 else [])) for t in ECOS])],
        "probEco": 0.45,
        "tapiada": L("tapiada", TAPIADA),
        "condicionesTapiada": ["bandera:ventana_tapiada", "bandera:cristal_tablas"],
        "condicionesMedia": ["bandera:ventana_media"],
        "sitiosTapadosMedia": ["cristal", "cerca", "pozo", "centro", "linde", "ramal", "linde_lejos"],
    }
    with open(SALIDA, "w", encoding="utf-8") as f:
        json.dump(datos, f, ensure_ascii=False, indent=1)
        f.write("\n")
    # Lista de piezas para hacer las imágenes: pieza → en qué sitios sale, de día o de noche.
    piezas = {}
    for s in SUCESOS:
        noche = not s["horas"] or any(h in ("noche", "madrugada") for h in s["horas"])
        dia = not s["horas"] or any(h in ("manana", "dia", "tarde") for h in s["horas"])
        for e in s["etapas"]:
            if not e.get("pieza"): continue
            p = piezas.setdefault(e["pieza"], {"sitios": set(), "dia": False, "noche": False, "brilla": False, "sucesos": set()})
            p["sitios"].update(s["sitios"]); p["dia"] |= dia; p["noche"] |= noche; p["brilla"] |= bool(e.get("brilla"))
            p["sucesos"].add(s["id"])
    lista = {k: {"sitios": sorted(v["sitios"]), "dia": v["dia"], "noche": v["noche"], "brilla": v["brilla"],
                 "sucesos": sorted(v["sucesos"])} for k, v in sorted(piezas.items())}
    with open(PIEZAS, "w", encoding="utf-8") as f:
        json.dump(lista, f, ensure_ascii=False, indent=1)
        f.write("\n")
    # Cada etapa, en cada sitio del suceso, tiene al menos una línea de «al verla» que vale ahí.
    fallos = []
    for su in SUCESOS:
        for k, e in enumerate(su["etapas"]):
            for si in su["sitios"]:
                vale = [l for l in e["lineas"] if not any(c.startswith("sitio:") and si not in c[6:].split("|") for c in l.get("condiciones", []))]
                if not vale: fallos.append(f"{su['id']} etapa {k} en «{si}»: sin línea que valga ahí")
    todas = [l["texto"] for su in SUCESOS for e in su["etapas"] for l in e["lineas"] + e["sigue"]] + [l["texto"] for su in SUCESOS for l in su["ida"]]
    for trozo, sitio in EN:
        if not any(trozo in t for t in todas): fallos.append(f"EN: «{trozo}» no está en ninguna línea")
    for f_ in fallos: print("FALLO", f_)
    if fallos: raise SystemExit(1)
    nl = sum(len(e["lineas"]) + len(e["sigue"]) for s in SUCESOS for e in s["etapas"]) + sum(len(s["ida"]) for s in SUCESOS)
    print(f"{len(SUCESOS)} sucesos, {len(lista)} piezas, {nl + len(SIGUE_COMUN) + len(RECUERDOS) + len(VACIO) + len(AMBIENTE) + len(ECOS) + len(TAPIADA)} líneas → {os.path.relpath(SALIDA, RAIZ)}")


if __name__ == "__main__":
    escribir()
