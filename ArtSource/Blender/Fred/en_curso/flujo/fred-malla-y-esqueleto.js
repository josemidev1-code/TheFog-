export const meta = {
  name: 'fred-malla-y-esqueleto',
  description: 'Reduce el modelo de Fred a malla de juego con texturas horneadas, ajusta el esqueleto a su cuerpo y revisa ambos',
  phases: [
    { title: 'Construir', detail: 'malla ligera con texturas horneadas; marcas del esqueleto' },
    { title: 'Verificar', detail: 'dos revisiones independientes de la malla, una del esqueleto' },
    { title: 'Corregir', detail: 'arreglar en la malla lo que las revisiones encuentren' },
  ],
}

const S = 'C:/Users/josem/AppData/Local/Temp/claude/072d44f7432aa2db/069abe8e-792a-4fee-be7c-871767e42e0d/scratchpad'
const SH = '/c/Users/josem/AppData/Local/Temp/claude/072d44f7432aa2db/069abe8e-792a-4fee-be7c-871767e42e0d/scratchpad'
const REPO = 'C:/Users/josem/Desktop/Proyectos/TheFogJuego/THE FOG/ProyectoUnity'

const CTX = `
CONTEXTO COMUN (leelo entero)
- Proyecto: THE FOG, juego en Unity 6 (URP) de aspecto retro. La imagen final del juego mide 180 px de alto y usa una paleta de 32 colores; las texturas de personajes se importan a 512 px sin suavizar. Fred es un personaje: un hombre de unos 55 anos, 1,74 m, que llega andando a una puerta, llama dos veces con la mano derecha y espera. Se le ve de noche, a unos metros.
- Tenemos su modelo 3D original (generado con Tripo): una sola malla cerrada de 4,9 millones de triangulos con texturas de 4096 px, de pie en pose en "A". Hay que convertirlo en un personaje de juego.
- Convenio de coordenadas (Blender, metros): Fred esta de pie en el origen, pies en z = 0, mide 1,74 m, mira hacia -Y, su derecha es -X y su izquierda +X. Z es arriba.
- Carpeta de trabajo (scratchpad): ${S}   (en Bash: ${SH})
- Archivos de partida, SOLO LECTURA (no los modifiques ni los sobrescribas):
    ${S}/fred_base/Fred_ref.blend     objeto "Fred_original": el original entero ya a escala (4.906.418 triangulos, superficie cerrada: 0 aristas de borde, 0 aristas no variedad). Material con cuatro texturas de 4096 px empaquetadas (color base, normales, rugosidad, metal). UV "UVMap". Pesa 177 MB y tarda en abrirse.
    ${S}/fred_base/Fred_media.blend   objeto "Fred_media": lo mismo reducido a 250.000 triangulos, mismas UV, material y texturas. Para trabajar deprisa.
    ${S}/fred_base/Fred_Rig.blend     el esqueleto de partida (armature "Fred_Rig", 20 huesos, sin malla).
    ${S}/fred_base/vistas/ref_cuerpo.png, ref_detalle.png, ref_retro.png   vistas del ORIGINAL, de referencia.
    ${S}/fred_util/vistas.py          herramienta de vistas comunes. Lee su docstring. Uso:
        "/c/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --factory-startup --disable-autoexec <archivo.blend> -P "${SH}/fred_util/vistas.py" -- <carpeta_salida> <prefijo> [--objeto N] [--motor cycles|workbench] [--huesos] [--retro] [--solo cuerpo|detalle]
      Deja <prefijo>_cuerpo.png (frente, tres cuartos, perfil derecho, espalda, perfil izquierdo) y <prefijo>_detalle.png (cabeza x2, mano derecha, mano izquierda, pies); con --retro, ademas <prefijo>_retro.png (como se vera en el juego). Mira las imagenes con la herramienta Read.
- Blender 5.2.3, siempre en segundo plano desde Bash:
    "/c/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --factory-startup --disable-autoexec [archivo.blend] -P script.py -- argumentos
  numpy esta disponible dentro de Blender. Es Blender 5.x: si una llamada de la API falla, mira el error y consulta los valores validos (lee los enum en vez de escribirlos de memoria). Filtra la salida con grep por tus propias etiquetas para no llenarte de registro.
- Escribe los scripts con la herramienta Write y ejecutalos despues: los heredoc de Bash con comillas se rompen en este equipo.
- Los scripts que entregues llevan docstring y comentarios en espanol, en el estilo de ${REPO}/tools/tripo_prepare.py (puedes leerlo).
- LIMITES: escribe solo dentro de TU carpeta de salida (te la digo abajo). No toques el repositorio ${REPO} (solo lectura) ni nada fuera del scratchpad. No uses el Blender abierto del usuario (herramientas mcp__blender__*). No envies nada a servicios externos ni descargues nada. Nada de git.
- Informa con verdad: si algo no lo has comprobado o no ha salido, dilo.
`

const HUESOS = `
ESQUELETO DE PARTIDA (Fred_Rig.blend, armature en el origen, sin giro ni escala). Hueso: padre, cabeza -> cola, en metros:
  root         -            (0,0,0) -> (0,0,0.150)
  hips         root         (0,0,0.900) -> (0,0,1.020)
  spine        hips         (0,0,1.020) -> (0,0,1.220)
  chest        spine        (0,0,1.220) -> (0,0,1.440)
  neck         chest        (0,0,1.440) -> (0,0,1.540)
  head         neck         (0,0,1.540) -> (0,0,1.780)
  upper_arm.L  chest        (0.200,0,1.390) -> (0.350,0,1.160)
  forearm.L    upper_arm.L  (0.350,0,1.160) -> (0.460,-0.012,0.960)
  hand.L       forearm.L    (0.460,-0.012,0.960) -> (0.500,-0.018,0.855)
  thigh.L      hips         (0.095,0,0.900) -> (0.112,-0.014,0.490)
  shin.L       thigh.L      (0.112,-0.014,0.490) -> (0.116,0,0.100)
  foot.L       shin.L       (0.116,0,0.100) -> (0.116,-0.120,0.055)
  toe.L        foot.L       (0.116,-0.120,0.055) -> (0.116,-0.195,0.045)
  (los .R son el espejo en x). Ningun hueso esta conectado (use_connect = False) y todos deforman.
En Unity sera un Avatar humanoide: hips=Hips, spine=Spine, chest=Chest, neck=Neck, head=Head, upper_arm=UpperArm (cuelga del pecho, no hay clavicula), forearm=LowerArm, hand=Hand, thigh=UpperLeg, shin=LowerLeg, foot=Foot, toe=Toes. No hay huesos de dedos.
`

const APROX = `
Posiciones APROXIMADAS de las articulaciones en este modelo, medidas a ojo sobre una vista de frente (compruebalas en la malla, no te fies): hombros (+-0.19, 0, 1.40), codos (+-0.31, 0.02, 1.13), munecas (+-0.40, -0.03, 0.89), puntas de los dedos hacia z = 0.71, caderas (+-0.09, 0, 0.92), entrepierna hacia z = 0.80, rodillas (+-0.13, 0, 0.50), tobillos (+-0.17, 0.02, 0.09). Los brazos cuelgan unos 22 grados respecto a la vertical; las piernas estan algo abiertas.
`

const MALLA_SCHEMA = {
  type: 'object',
  properties: {
    blend: { type: 'string', description: 'ruta de Fred_Malla.blend' },
    color: { type: 'string' }, normal: { type: 'string' }, script: { type: 'string' },
    triangulos: { type: 'integer' }, vertices: { type: 'integer' },
    desviacion_media_mm: { type: 'number' }, desviacion_max_mm: { type: 'number' },
    resumen: { type: 'string', description: 'que metodo has usado y que has comprobado, en 5-10 lineas' },
    problemas_conocidos: { type: 'array', items: { type: 'string' } },
  },
  required: ['blend', 'color', 'normal', 'script', 'triangulos', 'resumen', 'problemas_conocidos'],
}
const REV_SCHEMA = {
  type: 'object',
  properties: {
    veredicto: { type: 'string', enum: ['apta', 'apta_con_arreglos', 'no_apta'] },
    defectos: { type: 'array', items: { type: 'object', properties: {
      titulo: { type: 'string' }, gravedad: { type: 'string', enum: ['alta', 'media', 'baja'] },
      evidencia: { type: 'string', description: 'medida o imagen (ruta) que lo demuestra' },
      arreglo_propuesto: { type: 'string' } }, required: ['titulo', 'gravedad', 'evidencia', 'arreglo_propuesto'] } },
    resumen: { type: 'string' },
  },
  required: ['veredicto', 'defectos', 'resumen'],
}
const RIG_SCHEMA = {
  type: 'object',
  properties: {
    marcas_json: { type: 'string' }, script: { type: 'string' }, blend: { type: 'string' },
    medidas: { type: 'string', description: 'angulo de los brazos respecto a la vertical (plano frontal y hacia delante), apertura de las piernas, anchura de hombros y de caderas, direccion de los pies, etc.' },
    resumen: { type: 'string' }, dudas: { type: 'array', items: { type: 'string' } },
  },
  required: ['marcas_json', 'script', 'blend', 'resumen', 'dudas'],
}
const RIGREV_SCHEMA = {
  type: 'object',
  properties: {
    marcas_json_final: { type: 'string' }, blend_final: { type: 'string' },
    correcciones: { type: 'array', items: { type: 'object', properties: {
      articulacion: { type: 'string' }, antes: { type: 'string' }, despues: { type: 'string' }, motivo: { type: 'string' } },
      required: ['articulacion', 'antes', 'despues', 'motivo'] } },
    medidas: { type: 'string', description: 'con las marcas finales: angulo de los brazos respecto a la vertical (frontal y hacia delante), apertura de cada pierna, anchura entre hombros y entre caderas, direccion de los pies, y posicion de nudillos y puntas de dedos de la mano derecha' },
    resumen: { type: 'string' }, dudas: { type: 'array', items: { type: 'string' } },
  },
  required: ['marcas_json_final', 'blend_final', 'correcciones', 'resumen', 'dudas'],
}

const pMalla = (out, extra) => `${CTX}
TU TAREA: convertir el original de Fred en la MALLA DE JUEGO, ligera, con sus texturas horneadas. Tu carpeta de salida: ${S}/${out}/  (creala; en Bash ${SH}/${out}/).

ENTREGA (todo en tu carpeta):
  aligerar.py        script reproducible:  blender -b --factory-startup -P aligerar.py -- <Fred_ref.blend> <carpeta_salida> [triangulos]
                     Parte SIEMPRE del original entero (Fred_ref.blend) y deja todo lo de abajo. Sin pasos a mano.
  Fred_Malla.blend   un solo objeto, la malla "Fred" (datos "Fred"), con un solo material "Fred" y un solo mapa UV "UVMap". Nada mas en el archivo (ni luces, ni camaras, ni la malla original).
  Fred_Color.png     1024 x 1024, sRGB: el color del original horneado sobre la malla ligera.
  Fred_Normal.png    1024 x 1024, Non-Color: relieve en espacio tangente (convenio de Blender/OpenGL, Y+), horneado del original (su forma y su mapa de normales).
                     El .blend las referencia como archivos externos con ruta relativa (//Fred_Color.png), sin empaquetar.
  informe.json       triangulos, vertices, aristas de borde, aristas no variedad, piezas sueltas, islas de UV, solapes de UV, desviacion respecto al original (media y maxima, en mm), y triangulos por zona (cabeza, cada mano, cada brazo, tronco, cada pierna, cada pie).
  vistas/            ligera_cuerpo.png, ligera_detalle.png y ligera_retro.png hechas con vistas.py (motor cycles y --retro) sobre Fred_Malla.blend.

REQUISITOS
1. Presupuesto: entre 8.000 y 9.000 triangulos (nunca mas de 9.000). Todas las caras, triangulos.
2. NO muevas, gires ni escales a Fred: la malla ligera ocupa exactamente el mismo sitio que Fred_original (otra persona esta ajustando el esqueleto sobre el original a la vez). Transformaciones del objeto en identidad, origen en (0,0,0).
3. La malla se va a deformar con un esqueleto (andar, levantar el brazo derecho para llamar a una puerta, cargar el peso en una pierna). Por eso:
   - Nada de miembros fundidos: las mangas siguen separadas del cuerpo de la chaqueta (se conserva el hueco de la axila y entre brazo y costado), las piernas separadas hasta la entrepierna, las manos separadas del muslo, los dedos como en el original mientras quepan en el presupuesto (si hay que simplificar las manos, que sigan pareciendo manos: pulgar distinguible). No sueldes superficies cercanas pero distintas (cuidado con los umbrales de "merge by distance").
   - Reparte los triangulos con criterio: mas densidad donde dobla (hombros, codos, rodillas, munecas -la derecha sobre todo-, caderas/entrepierna, tobillos, cuello) y donde se mira (cara, manos); menos en los panos lisos (espalda y faldones de la chaqueta, perneras entre articulaciones). Una reduccion uniforme deja las articulaciones sin geometria y la cara hecha un bloque: usa reduccion ponderada por grupo de vertices, por zonas, o lo que veas mejor, y COMPRUEBA el reparto. Evita triangulos largos y finos que crucen una articulacion.
   - Que se lea la silueta: cuello y solapas de la chaqueta, nariz, orejas, nudillos, bolsillos, punteras de las botas.
4. Superficie limpia: cerrada (0 aristas de borde), variedad, una sola pieza (o di por que no), sin caras de area nula ni duplicadas, normales hacia fuera. Sombreado suave con aristas vivas donde toque (sin normales personalizadas heredadas).
5. UV nuevas para la malla ligera (las del original son un atlas automatico muy troceado y no sobreviven a una reduccion de 500 a 1): sin solapes, pocas costuras y en sitios discretos, margen de 8 px o mas entre islas a 1024, y MAS densidad de textura en la cabeza (al menos el doble que la media) y en las manos.
6. Horneado desde el ORIGINAL (Fred_original de Fred_ref.blend), con Cycles en CPU, "selected to active":
   - Color: hornealo como EMISION (lleva temporalmente la textura de color del original a un nodo Emission y hornea tipo EMIT): asi no se cuela la iluminacion ni se oscurece lo que el mapa de metal marque como metalico.
   - Relieve: tipo NORMAL, espacio tangente, con el mapa de normales del original conectado.
   - Ajusta la jaula/distancia de rayo para que no haya errores donde hay superficies proximas (entre los dedos, axilas, entrepierna, faldon de la chaqueta sobre el pantalon, cuello de la camisa): un rayo que acierta en la superficie vecina deja manchas. Margen de sangrado de 8 a 16 px. tools/tripo_prepare.py del repositorio tiene los ajustes que ya funcionaron con otros modelos de este proyecto (cage_extrusion 1 % y max_ray_distance 3 % del tamano; 1 muestra).
   - Mira las dos texturas con Read cuando esten: sin manchas negras, sin zonas sin hornear, sin trozos de una parte en otra.
7. Material "Fred": Principled con la textura de color, el mapa de normales (nodo Normal Map), rugosidad fija 0,85, metal 0, opaco.
${APROX}
COMO COMPROBARLO (hazlo, no lo supongas)
- Compara tus vistas con las de referencia del original (${S}/fred_base/vistas/ref_*.png): mira las dos con Read. A tamano normal debe reconocerse el mismo personaje sin agujeros, picos ni manchas; en la vista retro deben ser casi indistinguibles.
- Desviacion geometrica: distancia de puntos de la malla ligera a la superficie de Fred_media (mathutils.bvhtree), media y maxima. Orientativo: media por debajo de 2 mm y maxima por debajo de 15 mm salvo en los dedos.
- Huecos que deben seguir abiertos: axilas, entre brazo y costado, entre las piernas, entre mano y muslo. Compruebalo con rayos o cortes, no a ojo.
- Itera lo que haga falta (para probar deprisa puedes trabajar con Fred_media, pero el resultado final y el horneado salen del original).
${extra || ''}
Devuelve las rutas, las cifras y los problemas que sepas que quedan.`

const pRevMalla = (carpeta, lente, out) => `${CTX}
TU TAREA: REVISAR, con animo de encontrarle fallos, la malla de juego de Fred que ha hecho otra persona. No des nada por bueno sin medirlo o verlo. Tu carpeta de salida (para tus scripts e imagenes): ${S}/${out}/

LO QUE REVISAS (solo lectura): ${S}/${carpeta}/Fred_Malla.blend (objeto "Fred"), ${S}/${carpeta}/Fred_Color.png, ${S}/${carpeta}/Fred_Normal.png, y el script ${S}/${carpeta}/aligerar.py.
El original con el que comparar: Fred_ref.blend / Fred_media.blend y sus vistas de referencia.

LO QUE SE LE PIDIO: entre 8.000 y 9.000 triangulos, todo triangulos; en el mismo sitio exacto que el original (sin mover ni escalar); una sola pieza cerrada y variedad; mangas separadas del cuerpo de la chaqueta, piernas separadas hasta la entrepierna, manos separadas del muslo; mas geometria en articulaciones (hombros, codos, rodillas, munecas, caderas, tobillos, cuello), cara y manos, y menos en panos lisos; UV nuevas sin solapes, con margen, y mas densidad en cabeza y manos; color y relieve de 1024 px horneados desde el original, sin manchas; material unico "Fred" opaco. Se va a deformar con un esqueleto de 20 huesos (sin dedos) para andar, levantar el brazo derecho y llamar a una puerta, y cargar el peso en una pierna.
${APROX}
${lente}

Clasifica cada defecto: alta = impide usarla o se vera mal en el juego; media = conviene arreglarlo antes de ponerle esqueleto; baja = detalle. Para cada uno da la evidencia (cifra o ruta de imagen que tu hayas generado y mirado) y un arreglo concreto. Si esta bien, dilo: no inventes defectos. Veredicto: apta, apta_con_arreglos o no_apta.`

const LENTE_TOPO = `TU LENTE: GEOMETRIA Y PREPARACION PARA EL ESQUELETO. Mide con scripts de Blender (bmesh, numpy, bvhtree):
- Recuento de triangulos y vertices; caras que no sean triangulos; aristas de borde y no variedad; piezas sueltas; caras degeneradas (area casi nula) o duplicadas; normales invertidas; vertices sin usar.
- Que ocupa el mismo sitio que el original: caja envolvente y desviacion de superficie contra Fred_media (media, percentil 99 y maxima; di DONDE estan las peores).
- Miembros fundidos: comprueba con cortes horizontales y conectividad que a la altura de la axila, del codo y de la muneca el brazo es un contorno separado del tronco; que las piernas son dos contornos separados por debajo de la entrepierna; que la mano no esta unida al muslo; cuantos dedos se distinguen en cada mano.
- Reparto de triangulos: densidad (triangulos por dm2 o longitud media de arista) en cada articulacion (esfera de 8-10 cm alrededor de hombros, codos, munecas, caderas, rodillas, tobillos, cuello) frente a los panos lisos; en la cabeza y en las manos. Senala las articulaciones que se han quedado sin geometria para doblar (menos de 2-3 anillos de vertices cruzando la articulacion) y los triangulos largos y finos (relacion de aspecto > 8) que crucen una articulacion.
- UV: solapes, islas, margen entre islas en pixeles a 1024, estiramiento, proporcion de textura dedicada a cabeza y manos frente a su superficie.
Saca tambien un par de vistas en alambre o con sombreado plano de las zonas dudosas y miralas.`

const LENTE_VISUAL = `TU LENTE: COMO SE VE. Saca vistas con vistas.py (motor cycles, con --retro) y comparalas con las del original; mira ademas las dos texturas tal cual (Read sobre los PNG).
- Compara una a una las vistas de cuerpo y de detalle con ref_cuerpo.png y ref_detalle.png: forma (cara, nariz, orejas, pelo, solapas y cuello de la chaqueta, bolsillos, manos y dedos, botas), color, y relieve. Busca agujeros, picos, caras negras, costuras visibles, colores corridos, trozos de textura de una parte en otra, zonas emborronadas o estiradas, sombreado raro (facetas donde el original es liso o al reves).
- En las texturas: manchas negras o de color plano, zonas sin hornear, sangrado insuficiente en los bordes de las islas, relieve con ruido o invertido (en espacio tangente el fondo debe ser el azul violaceo (128,128,255) y el relieve suave).
- Ilumina desde otro lado (hazte tu propia toma con la luz de lado o desde atras) para cazar errores del mapa de normales que con la luz de frente no se ven.
- Vista retro (como en el juego, 180 px de alto): debe ser casi indistinguible de ref_retro.png. Di si a ese tamano se le reconoce: cara, chaqueta azul, jersey, manos.
- Mide una diferencia objetiva entre tus vistas y las de referencia (por ejemplo, diferencia media de color por vista y coincidencia de siluetas) y di donde se concentra.`

const pArreglaMalla = (carpeta, defectos, out) => `${pMalla(out, `
PUNTO DE PARTIDA: ya hay una primera version en ${S}/${carpeta}/ (script aligerar.py y resultados; solo lectura). Dos revisiones independientes han encontrado estos defectos:
${defectos}
Tu trabajo es entregar en TU carpeta una version corregida completa (aligerar.py, Fred_Malla.blend, texturas, informe.json, vistas/), partiendo del script anterior. Comprueba primero cada defecto (alguno puede ser una falsa alarma: dilo con la medida que lo desmiente), arregla los reales en el script, vuelve a generar y vuelve a medir. No rompas lo que ya estaba bien: repite todas las comprobaciones al final.

AVISO SOBRE TU CARPETA: un intento anterior de esta misma correccion se corto a medias (se acabo el cupo de uso). En ${S}/${out}/ esta su aligerar.py a medio editar (NO esta comprobado que funcione entero; iba por el segundo ensayo de reparto en rodillas) y en ${S}/${out}/_trabajo/ sus ensayos (e1, e2, cache, medir_art.py, densidad2_v1.json). Puedes seguir desde ahi o volver a partir de ${S}/${carpeta}/aligerar.py: decide rapido mirando las diferencias entre los dos scripts, y no des nada por hecho sin medirlo.
ATAJOS QUE YA EXISTEN (usalos en vez de rehacerlos): el revisor de geometria dejo una variante probada del arreglo en ${S}/fred_malla_rev_geo/prueba_arreglo/ (aligerar_prueba.py, resultados completos, densidad2.json y registro.txt) y sus scripts de medida en ${S}/fred_malla_rev_geo/ (rev_densidad2.py para la densidad por tramos, rev_topologia.py, rev_cortes.py, rev_uv.py, rev_desviacion.py, rev_doblar.py), todos con su modo de uso en la cabecera. Mide con ellos antes y despues.
DE PASO, SOLO SI ES BARATO (la malla se vuelve a generar y hornear de todas formas, y despues de pesar el esqueleto ya no se podra tocar): (a) las dos esquirlas negras del pelo que vio la otra revision (un pico de unos 16 mm en lo alto del pelo por delante y otro en la sien izquierda; aristas convexas de mas de 150 grados entre caras en la cabeza, fuera de las orejas); (b) los 8 triangulos largos y finos junto a las munecas y en la entrepierna (arista mayor al cuadrado / (2 x area) > 8 a menos de 10 cm de la articulacion); (c) hornear con 16 muestras en vez de 1. Si alguno se complica, dejalo y dilo en problemas_conocidos.
ECONOMIA: ve al grano. El resultado se ve a 180 px de alto; no persigas mejoras que no se puedan medir ni ver. Pocas ejecuciones largas, bien pensadas, mejor que muchas.`)}`

const pRig = `${CTX}
${HUESOS}
TU TAREA: AJUSTAR EL ESQUELETO AL CUERPO DE FRED. El esqueleto de partida tiene las proporciones de otro personaje; hay que llevar cada articulacion a su sitio dentro del modelo de Fred. De esto depende que doble bien. Tu carpeta de salida: ${S}/fred_rig/

ENTREGA (en tu carpeta):
  marcas.json        la posicion de cabeza y cola de los 20 huesos, en metros, en el convenio de Fred:
                       { "unidades": "...", "huesos": { "hips": {"cabeza": [x,y,z], "cola": [x,y,z]}, ... }, "extras": { "nudillos_R": [x,y,z], "punta_dedos_R": [x,y,z], "nudillos_L": [...], "punta_dedos_L": [...], "entrepierna": [x,y,z] } }
  ajustar_rig.py     blender -b --factory-startup <Fred_Rig.blend> -P ajustar_rig.py -- <marcas.json> <salida.blend>
                     Abre el esqueleto de partida, lleva cada hueso a sus marcas en modo edicion y guarda. Conserva nombres, jerarquia, use_connect = False y use_deform. Tras mover cada hueso, deja su giro propio (roll) lo mas parecido posible al que tenia: guarda antes el eje Z de cada hueso y usa EditBone.align_roll(ese vector). El armature se queda en el origen, sin giro ni escala. Renombra objeto y datos a "Fred_Rig".
  Fred_Rig_Ajustado.blend   el resultado (solo el armature).
  vistas/            el esqueleto sobre la malla translucida: junta en un .blend temporal el esqueleto ajustado y Fred_media y usa vistas.py con --huesos (tiras de cuerpo y de detalle). Miralas.

DONDE VA CADA ARTICULACION (anatomia, no la superficie de la ropa)
- La regla general: el centro de la articulacion va DENTRO del volumen, centrado en la seccion del miembro a esa altura (el centroide del corte del miembro), no en la superficie. La ropa es holgada: razona donde esta el cuerpo debajo.
- root: no se toca, (0,0,0) -> (0,0,0.15).
- hips: cabeza en el centro de la pelvis, a la altura de las articulaciones de la cadera, x = 0. La cadena hips -> spine -> chest -> neck -> head es continua (la cola de cada uno es la cabeza del siguiente), con x = 0 y la y siguiendo el centro del tronco a cada altura (el centroide del corte, no la espalda). spine empieza hacia el ombligo/cintura; chest, hacia la base del esternon; neck, en la base del cuello (donde el cuello sale de los hombros, a la altura del cuello de la camisa); head, en la union del craneo con el cuello (hacia el lobulo de la oreja, centrado en el cuello); la cola de head, en lo alto del craneo (sin contar el volumen del pelo si sobresale mucho).
- upper_arm: cabeza en el centro de la articulacion del hombro (bajo el acromion: unos 4-5 cm hacia dentro de la superficie exterior del hombro de la chaqueta y unos 3-5 cm por debajo de lo alto del hombro), no en el borde de la chaqueta. Cola = codo = cabeza de forearm: en el centro de la manga a la altura del codo (las coderas cosidas por detras de las mangas marcan la altura del codo). Cola de forearm = muneca = cabeza de hand: centro de la muneca, donde acaba el puno del jersey y empieza la mano. Cola de hand = nudillos (articulacion de la base del dedo corazon), centrada en el grosor de la mano.
- thigh: cabeza en el centro de la articulacion de la cadera: mas o menos a 8-10 cm por encima de la entrepierna (mide donde se separan las piernas) y a 8-10 cm del eje del cuerpo, dentro del muslo. Cola = rodilla = cabeza de shin: centro de la pernera a la altura de la rodilla (para 1,74 m, en torno a 0,48-0,51 m; busca en el pantalon la arruga o el ligero cambio de direccion). Cola de shin = tobillo = cabeza de foot: centro del tobillo dentro de la bota (hacia 0,08-0,11 m). Cola de foot = base de los dedos del pie (la parte mas ancha de la suela, a la altura del suelo mas 3-5 cm) = cabeza de toe. Cola de toe: la puntera de la bota.
- Simetria: el modelo es casi simetrico. Entrega marcas simetricas (promedia |x|, y, z de los dos lados) salvo que un lado difiera mas de 2 cm del otro: entonces dilo y deja cada lado donde esta.
- extras: nudillos y puntas de los dedos de cada mano (el punto medio de las cuatro puntas) y el punto de la entrepierna. Hacen falta para saber con que parte de la mano toca la puerta.
${APROX}
COMO HACERLO Y COMPROBARLO
- Trabaja con Fred_media.blend (250.000 triangulos, misma forma). Corta la malla con planos (horizontales para tronco y piernas; perpendiculares al eje del miembro para brazos), separa los contornos de cada corte (tronco, cada brazo, cada pierna) y usa sus centroides y anchuras. Los cambios bruscos de anchura te dan cuello, hombros, munecas, entrepierna y tobillos.
- Para cada articulacion comprueba numericamente que esta DENTRO de la malla (paridad de rayos en varias direcciones) y a que distancia de la superficie mas cercana queda; y cuanto se desvia del centroide del corte del miembro. Da la tabla.
- Mira las vistas con --huesos (frente, perfil, tres cuartos y los detalles de manos y pies) y corrige lo que se vea fuera de sitio: un codo que no cae a la altura de la codera, un hombro en el borde de la chaqueta, una rodilla descentrada en la pernera, la muneca fuera del puno. Itera hasta que este bien.
- Mide y devuelve en "medidas": angulo de cada brazo respecto a la vertical en el plano frontal y hacia delante/atras (hombro -> muneca), angulo del antebrazo respecto al brazo, apertura de cada pierna respecto a la vertical (cadera -> tobillo), distancia entre tobillos, anchura entre hombros y entre caderas, y hacia donde apuntan los pies (grados hacia fuera).
Devuelve rutas, medidas, y las articulaciones de las que tengas dudas.`

const pRevRig = (r) => `${CTX}
${HUESOS}
TU TAREA: COMPROBAR Y CORREGIR, con animo de encontrar errores, el ajuste del esqueleto de Fred a su cuerpo que ha hecho otra persona. Tu carpeta de salida: ${S}/fred_rig_rev/

LO QUE REVISAS (solo lectura): ${S}/fred_rig/marcas.json (posiciones de cabeza y cola de los 20 huesos, mas extras), ${S}/fred_rig/ajustar_rig.py (aplica las marcas al esqueleto de partida) y ${S}/fred_rig/Fred_Rig_Ajustado.blend. La malla: Fred_media.blend (250.000 triangulos).

CRITERIO: cada articulacion va en el centro ANATOMICO, dentro del volumen y centrada en la seccion del miembro (no en la superficie de la ropa, que es holgada):
- root fijo (0,0,0)->(0,0,0.15). Cadena hips -> spine -> chest -> neck -> head continua, x = 0, la y por el centro del tronco a cada altura. hips a la altura de las articulaciones de la cadera; neck en la base del cuello; head en la union craneo-cuello (hacia el lobulo de la oreja); cola de head en lo alto del craneo.
- Hombro: bajo el acromion, unos 4-5 cm hacia dentro del borde exterior del hombro de la chaqueta. Codo: centro de la manga a la altura de las coderas. Muneca: centro, donde el puno del jersey da paso a la mano. Cola de hand: nudillos (base del dedo corazon).
- Cadera: 8-10 cm por encima de la entrepierna y 8-10 cm a cada lado del eje, dentro del muslo. Rodilla: centro de la pernera, hacia 0,48-0,51 m. Tobillo: centro, dentro de la bota, hacia 0,08-0,11 m. Cola de foot: base de los dedos del pie. Cola de toe: la puntera.
- Simetrico salvo que el modelo no lo sea (mas de 2 cm de diferencia entre lados).
${APROX}
QUE HACER
1. Obten tu PROPIA estimacion de cada articulacion por un metodo independiente (cortes de la malla, centroides de los contornos, cambios de anchura) ANTES de mirar las cifras del otro, y despues compara: lista las articulaciones que difieran mas de 1,5 cm y decide cual tiene razon mirando la malla.
2. Comprueba numericamente cada marca: dentro de la malla (paridad de rayos), distancia a la superficie, desviacion respecto al centroide del corte del miembro, continuidad de la cadena del tronco, simetria.
3. Mira el esqueleto sobre la malla translucida con vistas.py --huesos (junta esqueleto y Fred_media en un .blend temporal en tu carpeta): frente, perfiles, tres cuartos y detalles de manos y pies. Hazte tomas mas cercanas de hombros, codos, caderas y rodillas si lo necesitas (escribe tu propio script de camara). Busca: hombro en el borde de la chaqueta o demasiado alto, codo que no cae en la codera, muneca fuera del puno, cadera demasiado baja o abierta, rodilla descentrada, tobillo fuera de la bota, cabeza que pivota desde la barbilla o desde la coronilla.
4. Prueba de fuego: enlaza provisionalmente la malla al esqueleto con pesos automaticos (bpy.ops.object.parent_set(type="ARMATURE_AUTO") sobre una copia de Fred_media reducida a unos 20.000 triangulos), dobla codo 90 grados, rodilla 90, hombro 60 hacia delante, muslo 40 hacia delante, y mira si el miembro dobla por donde debe (por la codera, por la rodilla) o si el pliegue cae desplazado. Un pliegue desplazado delata una articulacion mal puesta.
5. Escribe ${S}/fred_rig_rev/marcas_final.json (las marcas corregidas, mismo formato, con los extras) y genera ${S}/fred_rig_rev/Fred_Rig_Ajustado.blend ejecutando el ajustar_rig.py del otro con tus marcas (si el script tiene un fallo, copialo a tu carpeta, arreglalo y di cual era). Comprueba en el resultado: 20 huesos, nombres y jerarquia intactos, armature en identidad, root sin tocar. Saca las vistas finales con --huesos en ${S}/fred_rig_rev/vistas/ y miralas.
Devuelve cada correccion con su motivo, las medidas con las marcas finales, y las dudas que queden. Si una marca del otro estaba bien, dejala: no cambies por cambiar.`

// ---------------------------------------------------------------- Ejecucion

const cadenaMalla = async () => {
  const m = await agent(pMalla('fred_malla'), { label: 'malla: reducir y hornear', phase: 'Construir', schema: MALLA_SCHEMA })
  if (!m) return { error: 'el agente de la malla no devolvio nada' }
  const revs = (await parallel([
    () => agent(pRevMalla('fred_malla', LENTE_TOPO, 'fred_malla_rev_geo'), { label: 'revision: geometria', phase: 'Verificar', schema: REV_SCHEMA }),
    () => agent(pRevMalla('fred_malla', LENTE_VISUAL, 'fred_malla_rev_vis'), { label: 'revision: como se ve', phase: 'Verificar', schema: REV_SCHEMA }),
  ])).filter(Boolean)
  const serios = revs.flatMap(r => r.defectos).filter(d => d.gravedad === 'alta' || d.gravedad === 'media')
  log(`malla v1: ${m.triangulos} triangulos; revisiones: ${revs.map(r => r.veredicto).join(', ')}; defectos altos o medios: ${serios.length}`)
  if (!serios.length) return { final: m, carpeta: 'fred_malla', revisiones: revs, corregida: false }
  const lista = serios.map((d, i) => `${i + 1}. [${d.gravedad}] ${d.titulo}\n   Evidencia: ${d.evidencia}\n   Arreglo propuesto: ${d.arreglo_propuesto}`).join('\n')
  const m2 = await agent(pArreglaMalla('fred_malla', lista, 'fred_malla2'), { label: 'malla: corregir', phase: 'Corregir', schema: MALLA_SCHEMA })
  if (!m2) return { final: m, carpeta: 'fred_malla', revisiones: revs, corregida: false, nota: 'la correccion no devolvio nada; queda la v1 con sus defectos' }
  const rev2 = await agent(pRevMalla('fred_malla2', LENTE_TOPO + '\n\nADEMAS: revisa tambien lo visual con vistas.py (cycles y --retro) comparando con ref_cuerpo.png, ref_detalle.png y ref_retro.png, y mira las dos texturas con Read: manchas, costuras, zonas sin hornear.\n\nECONOMIA: la version anterior (' + S + '/fred_malla/) ya paso dos revisiones; sus scripts de medida estan en ' + S + '/fred_malla_rev_geo/ (rev_topologia.py, rev_densidad2.py, rev_cortes.py, rev_uv.py, rev_desviacion.py, rev_doblar.py, con sus .json de la version anterior al lado) y en ' + S + '/fred_malla_rev_vis/ (comparar.py, silueta_mm.py, color3d.py). Reutilizalos sobre la nueva malla (copiandolos a tu carpeta si hay que tocarlos) y compara cifra a cifra con la anterior: lo que importa es (1) que el defecto medio (densidad en rodillas, caderas y detras del hombro) este arreglado, (2) que nada de lo que estaba bien se haya roto (variedad, genero 0, sin cruces, miembros separados, UV sin solapes, texturas sin manchas ni zonas sin hornear, misma silueta) y (3) que siga entre 8.000 y 9.000 triangulos. No repitas trabajo que ya este hecho.', 'fred_malla2_rev'), { label: 'revision de la malla corregida', phase: 'Corregir', schema: REV_SCHEMA })
  return { final: m2, carpeta: 'fred_malla2', revisiones: revs, revision_final: rev2, corregida: true, primera: m }
}

const cadenaRig = async () => {
  const r = await agent(pRig, { label: 'esqueleto: marcas', phase: 'Construir', schema: RIG_SCHEMA })
  if (!r) return { error: 'el agente del esqueleto no devolvio nada' }
  const v = await agent(pRevRig(r), { label: 'revision: esqueleto', phase: 'Verificar', schema: RIGREV_SCHEMA })
  return { primera: r, final: v }
}

const [malla, rig] = await parallel([cadenaMalla, cadenaRig])
return { malla, rig }
