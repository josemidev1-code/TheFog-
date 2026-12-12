#!/usr/bin/env python3
"""
Prompts para pintar con ChatGPT las piezas del mundo de la ventana (coordinador, 2/12/2026).

Lee tools/ventana/piezas_ventana.json (lo escribe mundo_ventana.py) y escribe tools/ventana/prompts_ventana.md:
un prompt por pieza, listo para copiar y pegar. Cada pieza se pide editando la imagen base (de día o de noche), en el
sitio más cercano en que sale (de ahí se reduce a los demás sitios; ampliar se nota, reducir no). Lo que cuelga o se
posa (una chaqueta, un búho) tiene un prompt por sitio: no se puede trasladar de una rama a un poste.

Archivo de cada pieza: vm_<pieza>_<sitio>.png (como lo busca el juego: Resources/Retratos).
Uso: python3 tools/ventana/prompts_ventana.py
"""
import json
import os

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
PIEZAS = os.path.join(RAIZ, "tools", "ventana", "piezas_ventana.json")
SALIDA = os.path.join(RAIZ, "tools", "ventana", "prompts_ventana.md")

DONDE = {
    "cristal": "por fuera del cristal de la ventana, pegado a él (en el cristal de abajo a la derecha)",
    "cerca": "en el barro y la hierba de justo delante de la casa, a unos 5 metros, abajo y hacia el centro de la imagen",
    "pozo": "junto al pozo de piedra que se ve a la derecha, a unos 10 metros",
    "centro": "en mitad del claro, a unos 10 metros, en el centro de la imagen",
    "arbol": "en el árbol seco de la izquierda, a unos 11 metros",
    "poste": "en el primer poste del tendido eléctrico, el de la derecha, a unos 16 metros",
    "linde": "en la linde del bosque, al fondo y un poco a la izquierda del centro, a unos 23 metros, entre los primeros árboles",
    "linde_lejos": "en la linde del bosque, al fondo a la derecha del centro, a unos 28 metros",
    "ramal": "en el camino de tierra que sube hacia la torre, al fondo a la derecha, a unos 27 metros",
    "monte": "en las lomas del fondo, por encima de los árboles, muy lejos",
    "torre": "en lo alto de la torre de vigilancia que se ve pequeña en el horizonte",
}
ORDEN_CERCA = ["cristal", "cerca", "pozo", "centro", "arbol", "poste", "linde", "ramal", "linde_lejos", "monte", "torre"]

# pieza → (qué se añade, alto real aproximado, {sitio: dónde, si cambia}, sitios con prompt propio, base forzada)
P = {
    # ---------------------------------------------------------------- naturaleza
    "corzo": ("un corzo adulto de pie, quieto, de perfil, con la cabeza levantada y las orejas hacia la casa", "1 m de alto"),
    "corza_cria": ("una corza con su cría del año, caminando despacio por la hierba, la cría detrás", "la madre, 0,9 m de alto"),
    "corzo_cerca": ("un corzo olisqueando la rueda delantera de la furgoneta, con el hocico casi en el barro", "1 m de alto",
                    {"cerca": "junto a la furgoneta, delante de la casa, a unos 5 metros"}),
    "jabalies": ("tres jabalíes hozando la tierra con el hocico, uno grande algo apartado vigilando, la tierra removida a su alrededor", "el grande, 0,9 m de alto"),
    "jabalina_rayones": ("una jabalina caminando con cinco crías rayadas en fila detrás de ella", "la madre, 0,8 m de alto"),
    "zorro": ("un zorro rojo cruzando bajo, pegado al suelo, con algo pequeño en la boca", "0,4 m de alto"),
    "ojos_suelo": ("solo dos ojos verdes brillantes a ras de suelo, devolviendo la luz de la bombilla, en el borde de la oscuridad; del animal no se ve nada más", "a 30 cm del suelo", None, None, "noche"),
    "tejon": ("un tejón hozando, gris con la cara blanca y negra, iluminado de lado por la bombilla del porche", "0,3 m de alto", None, None, "noche"),
    "liebre": ("una liebre sentada sobre las patas traseras, quieta, con las orejas levantadas", "0,4 m de alto"),
    "lobo": ("un lobo ibérico gris de pie, recortado, mirando hacia la casa", "0,8 m de alto",
             {"monte": "en lo alto de una de las lomas del fondo, recortado contra el cielo, muy pequeño",
              "linde_lejos": "en la linde del bosque, al fondo a la derecha, a unos 28 metros"}, ["monte", "linde_lejos"]),
    "buho": ("un búho real con las plumas ahuecadas y los ojos naranjas abiertos", "0,6 m de alto",
             {"arbol": "posado en una rama del árbol seco de la izquierda, a unos 11 metros",
              "poste": "posado en lo alto del primer poste del tendido, el de la derecha, a unos 16 metros"}, ["arbol", "poste"], "noche"),
    "cuervos": ("cuatro cuervos negros", "0,5 m cada uno",
                {"arbol": "posados en las ramas del árbol seco de la izquierda, a unos 11 metros",
                 "centro": "andando a saltitos por la hierba en mitad del claro, a unos 10 metros",
                 "poste": "posados en el cable y en lo alto del primer poste del tendido, a la derecha"}, ["arbol", "centro", "poste"]),
    "urracas": ("dos urracas blanquinegras peleándose por algo brillante, sobre la hierba", "0,4 m cada una"),
    "pito": ("un pito real (pájaro carpintero verde con la cabeza roja) agarrado al tronco del árbol seco, picoteándolo", "0,3 m"),
    "petirrojo": ("un petirrojo ahuecado por el frío, mirando hacia dentro", "12 cm",
                  {"cristal": "posado por fuera, al pie del cristal de abajo a la izquierda, pegado al borde de la imagen, muy cerca"}),
    "ratonera": ("un águila ratonera posada, mirando hacia abajo", "0,5 m",
                 {"poste": "en lo alto del primer poste del tendido, el de la derecha"}),
    "vaca": ("una vaca parda de montaña con cencerro, pastando", "1,4 m de alto"),
    "caballo": ("un caballo castaño sin montura, con la cabezada puesta y una cuerda que arrastra, sudado, con espuma en el pecho", "1,6 m de alto"),
    "perro_caza": ("un sabueso de caza tricolor con collar de cascabel, con el hocico pegado al suelo, rastreando", "0,6 m de alto"),
    "cazadores": ("dos cazadores con chaleco naranja descolorido y escopeta abierta al hombro, con dos perros atados, caminando", "1,8 m de alto"),
    "polilla": ("una polilla grande y parda con las alas abiertas, iluminada desde dentro", "6 cm", None, None, "noche"),
    "arana": ("una telaraña grande con gotitas de agua en los hilos y una araña en el centro", "40 cm de ancho",
              {"cristal": "en la esquina de arriba a la derecha de la imagen, por fuera del cristal, cogida a la cruz de madera"}),
    "sapo": ("un sapo gordo en el barro, quieto, iluminado por la bombilla del porche", "12 cm", None, None, "noche"),
    "erizo": ("un erizo hozando entre la hierba, iluminado por la bombilla del porche", "15 cm", None, None, "noche"),
    "garduna": ("una garduña (marta) mirando hacia la luz", "0,25 m", {"cerca": "sobre las cajas de madera que hay delante de la casa, a unos 4 metros, a la derecha"}, None, "noche"),
    "murcielago": ("un murciélago en pleno vuelo, un poco borroso por el movimiento, iluminado por la bombilla del porche", "25 cm de envergadura", {"cerca": "en el aire, arriba a la izquierda, a unos 4 metros, donde llega la luz de la bombilla"}, None, "noche"),
    "toperas": ("una hilera de montoncitos de tierra fresca (toperas), en línea, cruzando la hierba hacia la casa", "15 cm cada una"),
    "tierra_hozada": ("tierra recién removida a trozos, como arada, con terrones negros y hierba arrancada", "manchas de 1 a 2 m"),
    "arrendajo": ("un arrendajo (pájaro pardo rosado con una mancha azul en el ala) con el pico abierto, gritando", "0,35 m",
                  {"arbol": "posado en una rama del árbol seco de la izquierda, a unos 11 metros"}, ["arbol"]),
    "mirlo": ("un mirlo negro de pico amarillo tirando de una lombriz en el barro", "0,25 m"),
    "grajillas": ("una fila de ocho grajillas posadas, todas mirando hacia el mismo lado", "0,3 m cada una",
                  {"poste": "en el cable del tendido eléctrico que sale del primer poste, a la derecha"}),
    "niebla_lomas": ("un banco de niebla densa bajando por las laderas, tapando las cimas, como leche derramada", "toda la loma"),
    "humo_mina": ("una columna de humo pardo, recta, que sube desde detrás (de una mina que no se ve)", "muy alta, muy lejos"),
    "helicoptero": ("un helicóptero militar verde oliva, pequeño, en vuelo", "diminuto, muy lejos"),
    "bandada": ("una bandada enorme de pájaros pequeños, cientos, volando todos hacia el mismo lado", "una nube de puntos en el cielo"),
    "escarcha": ("escarcha blanca formando dibujos de helechos y plumas, desde las esquinas hacia el centro", "todo el cristal",
                 {"cristal": "en los cuatro cristales de la ventana, por fuera, más espesa en las esquinas de abajo"}),
    "luz_torre": ("una lucecita roja encendida (la baliza), pequeña y nítida, con un halo en la niebla", "un punto de luz", None, None, "noche"),
    "arco_niebla": ("un arco iris blanco, sin colores, muy pálido", "un arco grande y tenue",
                    {"linde_lejos": "sobre la niebla del fondo, por encima de la linde del bosque"}),
    # ---------------------------------------------------------------- señales
    "corzos_corriendo": ("tres corzos corriendo a la carrera en fila, de izquierda a derecha, con las patas en el aire", "1 m de alto"),
    "corzos_mirando": ("dos corzos quietos, de espaldas a la casa, con la cabeza girada hacia el monte, rígidos", "1 m de alto"),
    "pajaros_muertos": ("seis gorriones muertos esparcidos por el suelo, boca arriba, con las patas encogidas", "pequeños, de 12 cm"),
    "pajaros_muertos_hormigas": ("seis gorriones muertos en el suelo, boca arriba, ennegrecidos y aplastados por la lluvia", "pequeños, de 12 cm"),
    "pajaros_fila": ("tres pájaros muertos colocados en el suelo en fila perfecta, todos con el pico apuntando hacia las lomas", "pequeños, de 15 cm"),
    "jabalies_cerca": ("dos jabalíes comiendo muy cerca de la casa, uno con la cabeza levantada mirando directamente a la ventana", "0,9 m de alto"),
    "perro_cadena": ("un mastín grande con un trozo de cadena colgando del cuello y la estaca arrancada arrastrando, con el rabo entre las patas", "0,8 m de alto"),
    "gallina": ("una gallina roja picoteando, con media cola arrancada", "0,4 m"),
    "huellas_descalzas": ("una hilera de huellas de pies descalzos en el barro, profundas, que se alejan hacia el fondo", "pies de adulto, 28 cm"),
    "bota": ("una bota de minero de cuero negro con puntera de hierro, sola, de pie, con los cordones atados", "30 cm",
             {"ramal": "de pie en mitad del camino de tierra que sube hacia la torre, al fondo a la derecha"}, ["linde", "ramal"]),
    "chaqueta": ("una chaqueta azul de mono de mina, colgada por el cuello como en una percha, empapada", "0,8 m",
                 {"arbol": "colgada de una rama baja del árbol seco de la izquierda, a la altura de un hombre",
                  "poste": "colgada de un clavo del primer poste del tendido, a la derecha, a la altura de un hombre"}, ["arbol", "poste"]),
    "pozo_abierto": ("la tapa de madera del pozo apartada a un lado, medio caída, y el pozo abierto, negro por dentro", "la tapa, 1 m",
                     {"pozo": "en el pozo de piedra de la derecha (cambia solo la tapa)"}),
    "marcas_corteza": ("la corteza del tronco arrancada a tiras en cinco rayas paralelas, a la altura del pecho de una persona, la madera clara debajo", "1 m de largo",
                       {"arbol": "en el tronco del árbol seco de la izquierda"}),
    "moho_cajas": ("manchas redondas de moho negro en un costado de las cajas de madera", "manchas de 10 a 20 cm",
                   {"cerca": "en las cajas de madera que hay delante de la casa, a la derecha, a unos 4 metros"}),
    "moho_cajas_mas": ("moho negro cubriendo media caja de madera, con forma de mapa, con bordes como raíces", "media caja",
                       {"cerca": "en las cajas de madera que hay delante de la casa, a la derecha, a unos 4 metros"}),
    "charco_verde": ("un charco en el barro con una película verdosa y aceitosa que no refleja el cielo", "2 m de ancho"),
    "luz_monte": ("una luz pequeña, amarilla, quieta, en mitad de las lomas oscuras, con un halo en la niebla", "un punto de luz", None, None, "noche"),
    "linternas": ("cuatro haces de linterna entre los árboles, barriendo el suelo, sin que se vea a quien las lleva", "puntos de luz con su haz", None, None, "noche"),
    "land_rover": ("un Land Rover verde de la Guardia Civil parado con los faros apagados y el motor en marcha (algo de humo del tubo de escape)", "2 m de alto",
                   {"ramal": "parado en el camino de tierra que sube hacia la torre, al fondo a la derecha"}),
    "traje_nbq": ("un hombre con traje amarillo de protección química y máscara de gas, agachado, pasando un aparato con un cable por el suelo", "1,8 m de alto"),
    "banderin": ("un banderín naranja pequeño clavado en la tierra con una varilla", "0,6 m",
                 {"ramal": "clavado en el borde del camino de tierra que sube hacia la torre, al fondo a la derecha"}),
    "cinta": ("una cinta de balizar blanca y roja atada al poste, colgando floja", "1 m",
              {"poste": "atada al primer poste del tendido, el de la derecha, a la altura de la cintura"}),
    "hombre_andando": ("un hombre de espaldas, con boina y chaqueta oscura, las manos en los bolsillos, caminando cuesta arriba", "1,75 m de alto"),
    "cuervo_bulto": ("un cuervo picoteando un bulto oscuro en el suelo, del que asoma un trozo de tela", "el bulto, 0,6 m"),
    "niebla_rastrera": ("una capa de niebla blanca pegada al suelo, a la altura de las rodillas, cubriendo el claro; por encima, todo despejado", "medio metro de alto",
                        {"centro": "cubriendo el claro desde delante de la casa hasta la linde"}),
    "faros": ("dos faros de coche encendidos, quietos, entre los árboles, con los haces cortados por la niebla", "a 70 cm del suelo", None, None, "noche"),
    "sabana": ("una sábana blanca enganchada en una rama, colgando, movida apenas", "2 m",
               {"arbol": "enganchada en lo alto del árbol seco de la izquierda",
                "linde": "enganchada en una rama baja de la linde del bosque, al fondo un poco a la izquierda, a unos 23 metros"}, ["arbol", "linde"]),
    # ---------------------------------------------------------------- restos
    "jabali_abierto": ("un jabalí grande muerto tumbado de lado, abierto en canal de arriba abajo, con las tripas fuera sobre la hierba y sangre oscura, los ojos abiertos", "1,5 m de largo"),
    "jabali_cuervos": ("un jabalí muerto abierto en canal tumbado de lado, con siete cuervos encima picoteando", "1,5 m de largo"),
    "jabali_hinchado": ("un jabalí muerto tumbado de lado, hinchado, con la piel tirante y el vientre abierto ennegrecido", "1,5 m de largo"),
    "jabali_huesos": ("los restos de un jabalí: costillas blancas al aire, el pellejo hundido y la calavera, sobre la hierba", "1,5 m de largo"),
    "rastro": ("un surco en la hierba aplastada, como si hubieran arrastrado algo pesado, con manchas oscuras, que va hacia el fondo", "10 m de largo"),
    "corzo_muerto": ("un corzo muerto tumbado de lado, sin las patas traseras (cortes limpios), con los ojos abiertos", "1,1 m de largo"),
    "corzo_muerto_cuervos": ("un corzo muerto tumbado de lado, sin las patas traseras, con cuatro cuervos encima", "1,1 m de largo"),
    "perro_muerto": ("un sabueso muerto tumbado de lado, con el collar de cascabel puesto, mojado", "0,9 m de largo"),
    "plumas": ("un círculo de plumas rojizas de gallina pegadas al barro, sin la gallina", "1,5 m de ancho"),
    "sangre_brocal": ("una mancha de sangre oscura en el brocal del pozo que baja hacia dentro, y la huella de una mano entera con los dedos hacia el agua", "la mano, de adulto",
                      {"pozo": "en el borde de piedra del pozo de la derecha"}),
    "zapatilla": ("una zapatilla de niño azul de velcro, sola, puesta derecha sobre el barro", "18 cm"),
    "abrigo": ("un abrigo de paño de mujer, gris, empapado", "1,1 m",
               {"centro": "tirado en mitad del claro, extendido con los brazos abiertos, a unos 10 metros",
                "arbol": "colgado de una rama baja del árbol seco de la izquierda, abierto, con los brazos caídos"}, ["centro", "arbol"]),
    "bulto_plastico": ("un bulto largo envuelto en plástico negro y atado con cuerda de empacar, en el suelo, brillante de humedad", "1,6 m de largo",
                       {"arbol": "en el suelo, al pie del árbol seco de la izquierda"}),
    "zorro_muerto": ("un zorro rojo muerto tumbado de lado, sin heridas, con la boca abierta", "0,9 m de largo"),
    "carro_movido": ("las marcas de arrastre de las ruedas del carro en el barro, de medio metro, hacia la casa (el carro, igual que en la base pero medio metro más cerca)", "el carro igual",
                     {"centro": "en el carro de madera del claro y el barro a su lado"}),
    "moho_poste": ("moho negro subiendo por el poste de madera desde el suelo hasta la altura de un hombre, en manchas que se juntan", "1,8 m",
                   {"poste": "en el primer poste del tendido, el de la derecha"}),
    "moho_poste_alto": ("moho negro cubriendo el poste de madera desde el suelo hasta los aisladores de arriba", "todo el poste",
                        {"poste": "en el primer poste del tendido, el de la derecha"}),
    "huellas_ventana": ("muchas pisadas de pies descalzos en el barro justo debajo de la ventana, dando vueltas, superpuestas", "pies de adulto",
                        {"cerca": "en el barro de justo debajo de la ventana, abajo de la imagen, a 1 o 2 metros"}),
    "vaho_fuera": ("un redondel de vaho en el cristal, por fuera, a la altura de una cara, como de alguien que ha respirado contra él", "30 cm",
                   {"cristal": "en el cristal de arriba a la derecha, por fuera, a la altura de los ojos"}, None, "noche"),
    "aranazos_marco": ("once arañazos finos y paralelos en la madera de la cruz de la ventana, por fuera, como hechos con uñas", "20 cm",
                       {"cristal": "en el travesaño horizontal de la cruz, en su mitad derecha"}),
    "mano_cristal": ("la huella de una mano pequeña de barro en el cristal, por fuera, con los dedos abiertos y churretes hacia abajo", "mano pequeña",
                     {"cristal": "en el cristal de abajo a la izquierda, por fuera"}),
    "velas": ("tres velas encendidas en fila dentro de botes de cristal, en el suelo", "20 cm cada una",
              {"ramal": "en el borde del camino de tierra que sube hacia la torre, al fondo a la derecha"}, None, "noche"),
    "cuervos_quietos": ("muchos cuervos posados, quietos, todos mirando hacia la ventana", "0,5 m cada uno",
                        {"arbol": "en todas las ramas del árbol seco de la izquierda",
                         "poste": "en el cable y en lo alto del primer poste del tendido, a la derecha"}, ["arbol", "poste"]),
    # ---------------------------------------------------------------- presencias
    "infectado_cerca": ("un hombre de pie, quieto, mirando directamente a la ventana con la cabeza un poco ladeada; ropa de campo sucia y mojada, piel grisácea, boca entreabierta; iluminado de lado por la bombilla del porche, medio en sombra; inquietante, sin sangre ni heridas exageradas", "1,75 m",
                        {"cerca": "en el barro de justo delante de la casa, a unos 4 metros, en el centro de la imagen"}, None, "noche"),
    "silueta_linde": ("una figura humana de pie, inmóvil, oscura, entre dos árboles, medio tapada por la niebla, mirando hacia la casa", "1,75 m"),
    "silueta_centro": ("una figura humana de pie, inmóvil, en mitad del claro, con los brazos colgando, mirando a la ventana; ropa oscura y mojada", "1,75 m"),
    "procesion": ("cinco personas caminando en fila cuesta arriba, despacio, de espaldas, sin llevar nada; una va descalza, otra en zapatillas de casa y bata", "1,7 m de alto",
                  {"linde": "en la linde del bosque, al fondo un poco a la izquierda, a unos 23 metros, subiendo entre los primeros árboles"}, ["linde"]),
    "asomado_pozo": ("una persona doblada sobre el brocal del pozo, con la cabeza metida hacia dentro, mirando el agua", "1,7 m",
                     {"pozo": "en el pozo de piedra de la derecha"}),
    "cuatro_patas": ("una figura humana moviéndose a cuatro patas muy rápido, pegada al suelo, con ropa, un poco borrosa por el movimiento, en el borde de la luz", "0,8 m de alto", None, None, "noche"),
    "mujer_arbol": ("una mujer en camisón blanco sucio, descalza, de pie bajo el árbol, meciendo los brazos vacíos como si llevara un bebé", "1,65 m",
                    {"arbol": "de pie al pie del árbol seco de la izquierda"}),
    "sentado_carro": ("un hombre sentado de espaldas en el carro de madera, con gorra, quieto, como esperando", "sentado, 1,3 m",
                      {"centro": "sentado en el carro de madera del claro"}),
    "fila_linde": ("siete personas de pie, separadas, inmóviles, de espaldas a la casa, mirando todas hacia el monte", "1,7 m de alto"),
    "lampara_carburo": ("una lámpara de carburo de minero encendida, con su llama blanca, sostenida a la altura del pecho por alguien que casi no se ve", "la llama, un punto blanco", None, None, "noche"),
    "ojos_altos": ("solo dos ojos que devuelven la luz de la bombilla, a la altura de los ojos de un hombre (1,70 m), en el borde de la oscuridad; del cuerpo no se ve casi nada", "a 1,7 m del suelo", None, None, "noche"),
    "figura_manta": ("una persona de pie con una manta de cuadros rojos y verdes por los hombros, quieta, mirando hacia la casa", "1,75 m"),
    "nino": ("un niño de unos seis años de pie, quieto, con un pie descalzo y en el otro una zapatilla azul de velcro, saludando con la mano", "1,15 m"),
    "dedos_cristal": ("dos dedos con las uñas sucias apoyados en el cristal por fuera, a la altura de los nudillos, sin que se vea a quién pertenecen", "dedos de adulto",
                      {"cristal": "en el cristal de abajo a la derecha, por fuera, a la altura del pecho"}, None, "noche"),
    "junto_furgoneta": ("una persona sentada en el asiento del conductor de la furgoneta, con las manos en el volante, inmóvil, mirando al frente", "se ve de la cintura para arriba",
                        {"cerca": "dentro de la furgoneta que está delante de la casa"}),
    "soldados": ("tres soldados con uniforme verde y casco, tendiendo una cinta de un árbol a otro; uno apunta con el fusil hacia el monte", "1,8 m"),
}


def principal(pieza, sitios):
    for s in ORDEN_CERCA:
        if s in sitios: return s
    return sitios[0]


def main():
    piezas = json.load(open(PIEZAS, encoding="utf-8"))
    faltan = [k for k in piezas if k not in P]
    if faltan: raise SystemExit("Sin prompt: " + ", ".join(faltan))
    fases = {}
    datos = json.load(open(os.path.join(RAIZ, "Assets", "Resources", "Vistas", "mundo_ventana.json"), encoding="utf-8"))
    for s in datos["sucesos"]:
        for e in s["etapas"]:
            if e.get("pieza"): fases[e["pieza"]] = min(fases.get(e["pieza"], 9), s["faseMin"])
    grupos = {0: [], 1: [], 2: [], 3: []}
    for k, v in piezas.items():
        d = P[k]
        que, alto = d[0], d[1]
        donde = d[2] if len(d) > 2 and d[2] else {}
        propios = d[3] if len(d) > 3 and d[3] else [principal(k, v["sitios"])]
        base = d[4] if len(d) > 4 and d[4] else ("noche" if (v["brilla"] or not v["dia"]) else "dia")
        for si in propios:
            lugar = donde.get(si, DONDE[si])
            otros = [x for x in v["sitios"] if x != si and x not in propios]
            texto = (f"Edita esta imagen. Añade SOLO esto: {que}, {lugar}. Tamaño real para esa distancia ({alto}). "
                     f"Que encaje con la luz, la niebla, la pincelada y el estilo de la imagen, como si siempre hubiera estado ahí. "
                     f"No cambies nada más: ni el encuadre, ni la ventana, ni los árboles, ni la luz, ni los colores. Sin texto.")
            grupos[fases.get(k, 0)].append((f"vm_{k}_{si}.png", base, texto, otros))
    with open(SALIDA, "w", encoding="utf-8") as f:
        for fz in range(4):
            for archivo, base, texto, otros in grupos[fz]:
                f.write(f"{fz}\t{archivo}\t{base}\t{','.join(otros)}\t{texto}\n")
    print(sum(len(g) for g in grupos.values()), "prompts →", os.path.relpath(SALIDA, RAIZ))


if __name__ == "__main__":
    main()
