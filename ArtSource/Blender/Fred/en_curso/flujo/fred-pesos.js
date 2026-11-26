export const meta = {
  name: 'fred-pesos',
  description: 'Une la malla de Fred a su esqueleto con pesos, y dos revisiones independientes comprueban como dobla',
  phases: [
    { title: 'Pesos', detail: 'enlazar malla y esqueleto, limpiar los pesos, probar poses' },
    { title: 'Revisar', detail: 'articulaciones al limite y las cuatro animaciones del juego' },
    { title: 'Corregir', detail: 'arreglar lo que las revisiones encuentren y volver a mirar' },
  ],
}

const S = 'C:/Users/josem/AppData/Local/Temp/claude/072d44f7432aa2db/069abe8e-792a-4fee-be7c-871767e42e0d/scratchpad'
const SH = '/c/Users/josem/AppData/Local/Temp/claude/072d44f7432aa2db/069abe8e-792a-4fee-be7c-871767e42e0d/scratchpad'
const REPO = 'C:/Users/josem/Desktop/Proyectos/TheFogJuego/THE FOG/ProyectoUnity'
const MALLA = args.malla      // carpeta (dentro del scratchpad) con Fred_Malla.blend, Fred_Color.png y Fred_Normal.png
const RIG = args.rig          // ruta (dentro del scratchpad) del esqueleto ajustado
const NOTAS = args.notas || ''

const CTX = `
CONTEXTO COMUN (leelo entero)
- Proyecto: THE FOG, juego en Unity 6 (URP) de aspecto retro: la imagen final mide 180 px de alto con paleta de 32 colores. Fred es un personaje: un hombre de unos 55 anos, 1,74 m, con chaqueta de faena holgada, jersey, pantalon de pana y botas. En el juego llega andando a una puerta, llama dos veces con la mano derecha y espera cargando el peso en una pierna. Se le ve de noche, a unos metros.
- Convenio (Blender, metros): Fred de pie en el origen, pies en z = 0, mira hacia -Y, su derecha es -X y su izquierda +X. Z arriba. Esta en pose en "A" (brazos abiertos unos 22 grados, piernas algo abiertas).
- Carpeta de trabajo (scratchpad): ${S}   (en Bash: ${SH})
- Archivos de partida, SOLO LECTURA:
    ${S}/${MALLA}/Fred_Malla.blend   la malla de juego: objeto "Fred", unos 9.000 triangulos, material "Fred" con ${S}/${MALLA}/Fred_Color.png y Fred_Normal.png (rutas relativas).
    ${S}/${RIG}   el esqueleto ya ajustado al cuerpo de Fred: armature "Fred_Rig", 20 huesos: root; hips > spine > chest > neck > head; chest > upper_arm.L/R > forearm.L/R > hand.L/R; hips > thigh.L/R > shin.L/R > foot.L/R > toe.L/R. No hay clavicula ni huesos de dedos. En Unity sera un Avatar humanoide.
    ${S}/fred_base/Fred_media.blend  el modelo original a 250.000 triangulos (objeto "Fred_media"), por si quieres comparar la forma.
    ${S}/fred_base/vistas/ref_cuerpo.png, ref_detalle.png   vistas del original en reposo.
    ${S}/fred_util/vistas.py   herramienta de vistas comunes (lee su docstring):
        "/c/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --factory-startup --disable-autoexec <archivo.blend> -P "${SH}/fred_util/vistas.py" -- <carpeta_salida> <prefijo> [--objeto N] [--motor cycles|workbench] [--huesos] [--accion NOMBRE] [--fotograma N] [--solo cuerpo|detalle]
      Deja <prefijo>_cuerpo.png (frente, tres cuartos, perfil derecho, espalda, perfil izquierdo) y <prefijo>_detalle.png. Usa --motor workbench para ir deprisa. Mira las imagenes con Read. Para poses o encuadres propios, escribe tu propio script de camara.
    ${S}/fred_util/montaje.py  pega varias imagenes en una rejilla: python montaje.py <salida.png> <columnas> <escala> <imagenes...>
    ${REPO}/tools/fred_animaciones.py   (del repositorio, solo lectura; NO lo modifiques) crea las cuatro acciones del juego sobre el esqueleto y mide cosas. Lee su docstring. Uso:
        "/c/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --factory-startup --disable-autoexec <Fred.blend con malla y pesos> -P "${REPO}/tools/fred_animaciones.py" -- <salida.blend> [carpeta_de_vistas]
      Acciones: Fred_Andar (32 f), Fred_Parado (30 f), Fred_Llamar (66 f; la mano toca la puerta en los fotogramas 20 y 33) y Fred_Esperar (225 f). Imprime lineas "[fred] ..." con medidas. Con la carpeta de vistas deja fotogramas sueltos de cada accion (workbench).
- Blender 5.2.3, siempre en segundo plano desde Bash: "/c/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --factory-startup --disable-autoexec [archivo.blend] -P script.py -- argumentos. numpy esta disponible. Es Blender 5.x: si una llamada de la API falla, mira el error y consulta los valores validos. Filtra la salida con grep por tus etiquetas.
- Escribe los scripts con la herramienta Write y ejecutalos despues: los heredoc de Bash con comillas se rompen en este equipo.
- Los scripts que entregues llevan docstring y comentarios en espanol, en el estilo de ${REPO}/tools/tripo_prepare.py.
- LIMITES: escribe solo dentro de TU carpeta de salida. No toques el repositorio ${REPO} (solo lectura) ni nada fuera del scratchpad. No uses el Blender abierto del usuario (herramientas mcp__blender__*). No envies nada a servicios externos ni descargues nada. Nada de git.
- Informa con verdad: si algo no lo has comprobado o no ha salido, dilo.
${NOTAS ? '- NOTAS DE QUIEN COORDINA: ' + NOTAS : ''}
`

const QUE_HARA = `
LO QUE VA A HACER ESTE CUERPO EN EL JUEGO (lo que tiene que aguantar la malla):
- Andar: muslos unos 25 grados adelante y atras, rodillas hasta 60 grados, tobillos +-20, cadera que gira y se ladea unos 5 grados, brazos que se balancean unos 17 grados, tronco algo inclinado. Los pies se plantan mas juntos que en la pose de reposo: cada pierna se cierra unos 4 grados hacia dentro.
- Los brazos caen junto al cuerpo: de los 22 grados de la pose en "A" bajan hasta unos 11 grados de la vertical. La manga no debe hundirse en el costado de la chaqueta ni arrastrarlo.
- Llamar a la puerta con la derecha: el brazo sube hacia delante 55-65 grados, el codo se dobla unos 95-100 grados, y LA MANO GIRA SOBRE EL EJE DEL ANTEBRAZO MAS DE 100 GRADOS respecto a la manga (da con el dorso, los nudillos por delante, la palma hacia el). Ese giro tiene que resolverse en la muneca, como la mano de un muneco que gira dentro del puno de la manga: por eso el corte de pesos entre mano y manga tiene que ser SECO en el borde del puno del jersey (la piel de la mano, entera con hand; el puno y la manga, sin nada de hand). Si los pesos se mezclan ahi, la muneca se estrangula como un caramelo.
- Esperar: la cadera se desplaza 4-5 cm a un lado y se ladea 5 grados, una rodilla se afloja unos 35-40 grados con el talon alzado, la cabeza gira un poco.
`

const PESOS_SCHEMA = {
  type: 'object',
  properties: {
    blend: { type: 'string' }, script: { type: 'string' },
    resumen: { type: 'string', description: 'metodo y comprobaciones, en 5-10 lineas' },
    medidas_animaciones: { type: 'string', description: 'las lineas [fred] que imprime fred_animaciones.py sobre tu archivo, tal cual' },
    problemas_conocidos: { type: 'array', items: { type: 'string' } },
    avisos_para_las_animaciones: { type: 'array', items: { type: 'string' }, description: 'cosas que no son de pesos sino de las animaciones (fred_animaciones.py): una mano que entra en el cuerpo, un pie que flota, etc., con accion y fotograma' },
  },
  required: ['blend', 'script', 'resumen', 'problemas_conocidos', 'avisos_para_las_animaciones'],
}
const REV_SCHEMA = {
  type: 'object',
  properties: {
    veredicto: { type: 'string', enum: ['apto', 'apto_con_arreglos', 'no_apto'] },
    defectos_de_pesos: { type: 'array', items: { type: 'object', properties: {
      titulo: { type: 'string' }, gravedad: { type: 'string', enum: ['alta', 'media', 'baja'] }, donde: { type: 'string', description: 'zona de la malla y huesos implicados' },
      evidencia: { type: 'string', description: 'pose o accion y fotograma, y la ruta de la imagen que lo ensena (o la cifra)' }, arreglo_propuesto: { type: 'string' } },
      required: ['titulo', 'gravedad', 'donde', 'evidencia', 'arreglo_propuesto'] } },
    avisos_para_las_animaciones: { type: 'array', items: { type: 'string' }, description: 'problemas que son de la animacion y no de los pesos, con accion, fotograma y que se ve' },
    resumen: { type: 'string' },
  },
  required: ['veredicto', 'defectos_de_pesos', 'avisos_para_las_animaciones', 'resumen'],
}

const pPesos = (out, extra) => `${CTX}
${QUE_HARA}
TU TAREA: UNIR LA MALLA DE FRED A SU ESQUELETO, con unos pesos con los que doble bien. Tu carpeta de salida: ${S}/${out}/

ENTREGA (en tu carpeta):
  montar.py     blender -b --factory-startup -P montar.py -- <Fred_Malla.blend> <Fred_Rig_Ajustado.blend> <salida Fred.blend>
                Reproducible y sin pasos a mano: trae la malla y el esqueleto, los enlaza, calcula y limpia los pesos y guarda.
  Fred.blend    el armature "Fred_Rig" y la malla "Fred" hija suya, con modificador Armature (sin "preserve volume") y un grupo de vertices por hueso (mismos nombres que los huesos). Ambos objetos en el origen, sin giro ni escala. El esqueleto, tal cual llega (mismos huesos, nombres, posiciones y use_deform). El material y las texturas siguen funcionando: copia Fred_Color.png y Fred_Normal.png a tu carpeta y deja las rutas relativas (//Fred_Color.png). Nada mas en el archivo.
  pesos.json    por hueso: cuantos vertices mueve y cuantos sobre todo (peso > 0,5); el maximo de huesos por vertice; vertices sin peso (deben ser 0).
  vistas/       las imagenes de tus pruebas (poses al limite y fotogramas de las cuatro acciones).

REQUISITOS DE LOS PESOS
1. Cada vertice: como mucho 4 huesos, pesos normalizados (suman 1), ninguno sin peso. Nada pesa sobre "root". Nada de un lado pesa sobre un hueso del otro (ni thigh.L en la pierna derecha, ni un brazo en el otro).
2. Punto de partida razonable: pesos automaticos de Blender (bpy.ops.object.parent_set(type="ARMATURE_AUTO"); si falla en algun hueso por la forma de la malla, calcula los pesos sobre una copia mas regular -remallada por voxeles- y transfierelos por cercania con el modificador Data Transfer). Despues hay que LIMPIARLOS con reglas, porque los automaticos fallan justo donde este modelo es dificil:
   - Cabeza: todo lo que hay por encima de la base del cuello (cara, pelo, orejas) va con head, rigido; la transicion a neck y chest, en el cuello y el cuello de la camisa. La barbilla no se estira al girar la cabeza.
   - Manos: corte SECO en el borde del puno del jersey (mira arriba por que). Toda la piel de la mano y los dedos, peso 1 con hand.L / hand.R. El puno del jersey y la manga, sin nada de hand. Los dedos no llevan peso del antebrazo ni, sobre todo, del muslo o la cadera (cuelgan cerca).
   - Mangas y costado: la manga va con upper_arm y forearm (mezcla en el codo, a lo largo de varios centimetros para que doble redondo, no en un solo anillo). El costado y el faldon de la chaqueta van con el tronco (chest, spine, hips), sin peso de los brazos mas alla de la zona del hombro y la axila. Al bajar el brazo junto al cuerpo la manga no arrastra el costado, y al levantarlo no se lleva media chaqueta.
   - Hombros: no hay clavicula: la hombrera de la chaqueta reparte entre chest y upper_arm para que al subir el brazo 60 grados no salga un pico ni se hunda la axila.
   - Faldon de la chaqueta (lo que cuelga por debajo de la cintura, por encima de los muslos): sobre todo hips y spine. Un poco de muslo en la parte de delante esta bien (el muslo empuja la tela al andar), pero no tanto que el faldon se rompa o se abra en abanico con cada paso.
   - Piernas: entrepierna repartida entre hips y los dos muslos sin que al separar o juntar las piernas salgan picos; rodilla con mezcla a lo largo de varios centimetros; el bajo del pantalon con shin; la bota con foot y la puntera con toe (el corte entre foot y toe, en la base de los dedos). La bota es rigida: que no se deforme como goma al girar el tobillo.
3. Pesos suaves donde hay mezcla (sin vertices sueltos con pesos disparatados: busca valores atipicos respecto a sus vecinos) y simetria razonable entre un lado y otro.
${extra || ''}
COMO COMPROBARLO (hazlo; mirando imagenes, no solo cifras)
- Poses de prueba, una articulacion cada vez, con tu propio script (giros alrededor de los ejes del cuerpo; cuidado con los ejes locales de cada hueso): brazo adelante 60 y 90, abrir 45, caer hasta 11 grados de la vertical; codo 90 y 120; mano girada sobre su eje 110 grados y doblada 40; muslo adelante 40 y atras 20, abrir 20 y cerrar 5; rodilla 60 y 90; tobillo +-20; columna inclinada 15 adelante y 10 a un lado; cabeza girada 40 y cabeceo 20. Saca vistas (vistas.py o tus camaras) y miralas: busca picos, hundimientos, estrangulamientos, tela que se rompe, partes que arrastran a otras, manos o botas deformadas, caras que se atraviesan.
- Las cuatro acciones del juego: pasa ${REPO}/tools/fred_animaciones.py a tu Fred.blend (dale una carpeta de vistas) y mira los fotogramas de cada accion (pegalos en rejillas con montaje.py). Copia en tu respuesta las lineas "[fred]" que imprime. Mira en particular: Fred_Andar (faldon, entrepierna, rodillas, botas), Fred_Llamar (hombro derecho, codo, y la muneca girada: hazte tomas de cerca de la mano en los fotogramas 20 y 33) y Fred_Esperar (cadera, rodilla derecha, tobillo).
- Lo que veas mal y sea de PESOS, arreglalo e itera. Lo que sea de la ANIMACION (una mano que entra en el muslo o en la chaqueta, un pie que flota, un brazo que cruza el cuerpo) no es tuyo: no toques fred_animaciones.py; apuntalo en "avisos_para_las_animaciones" con accion y fotograma.
Devuelve rutas, lo comprobado, y lo que quede.`

const pRev = (carpeta, lente, out) => `${CTX}
${QUE_HARA}
TU TAREA: REVISAR, con animo de encontrarle fallos, como dobla el personaje de Fred que otra persona ha enlazado a su esqueleto. No des nada por bueno sin haberlo visto en una imagen que tu hayas generado. Tu carpeta de salida: ${S}/${out}/

LO QUE REVISAS (solo lectura): ${S}/${carpeta}/Fred.blend (armature "Fred_Rig" y malla "Fred" con sus grupos de vertices) y el script ${S}/${carpeta}/montar.py.

LO QUE SE PIDIO DE LOS PESOS: maximo 4 huesos por vertice, normalizados, ninguno sin peso, nada sobre "root", nada cruzado de lado. Cabeza rigida con head desde la base del cuello. Corte seco entre la piel de la mano (peso 1 con hand) y el puno del jersey y la manga (sin hand). Dedos sin peso de antebrazo, muslo ni cadera. Manga con upper_arm y forearm, mezcla redonda en el codo; costado y faldon de la chaqueta con el tronco, sin que los brazos los arrastren. Hombrera repartida entre chest y upper_arm. Faldon sobre todo con hips y spine. Entrepierna, rodillas y tobillos sin picos; bota rigida con foot, puntera con toe.

${lente}

Separa bien dos cosas: DEFECTOS DE PESOS (la malla se deforma mal: picos, hundimientos, estrangulamientos, tela rota, partes arrastradas) y AVISOS PARA LAS ANIMACIONES (la malla dobla bien pero la pose la mete en otra parte del cuerpo, o un pie flota, o la mano no llega). Clasifica los defectos: alta = se vera mal en el juego; media = conviene arreglarlo; baja = detalle que a 180 px de alto no se vera. Da para cada uno la zona, los huesos, la pose o el fotograma, la ruta de la imagen que lo ensena y un arreglo concreto (que grupo de vertices subir o bajar y donde). Si dobla bien, dilo: no inventes defectos.`

const LENTE_LIMITE = `TU LENTE: ARTICULACIONES AL LIMITE Y LIMPIEZA DE LOS PESOS.
- Cifras, con un script: huesos por vertice (maximo y reparto), suma de pesos, vertices sin peso, peso sobre root, pesos cruzados de lado (vertices con x > 2 cm que pesan en huesos .R y al reves), simetria, y valores atipicos (vertices cuyo peso en un hueso difiere mucho del de sus vecinos). Comprueba el corte de la muneca: lista los vertices con peso de hand entre 0,02 y 0,98 y di donde estan; y los de los dedos con peso de otro hueso.
- Poses propias, una articulacion cada vez, llevadas algo mas alla de lo que hara el juego: brazo adelante 60 y 100, abrir 60, caer a 5 grados de la vertical, cruzar delante del pecho; codo 100 y 130; mano girada 120 grados sobre su eje (a un lado y a otro) y doblada 50; muslo adelante 50, atras 25, abrir 25, cerrar 8; rodilla 70 y 100; tobillo +-25; columna 20 adelante, 12 a un lado y 15 de giro; cabeza 50 de giro y 25 de cabeceo. Para cada una, vistas desde donde mejor se vea (escribe tu script de camaras: de cerca la articulacion, mas una de cuerpo entero) con sombreado que ensene la forma (workbench con textura, y otra con color liso y cavidad si ayuda). Miralas todas.
- Mide tambien lo que se pueda: cambio de volumen o de perimetro de la seccion en codo, rodilla, muneca y hombro al doblar (un estrangulamiento es una seccion que pierde mas de un tercio); vertices que se alejan mas de 3 cm de donde los llevaria su hueso principal.`

const LENTE_JUEGO = `TU LENTE: LAS CUATRO ANIMACIONES DEL JUEGO.
- Pasa ${REPO}/tools/fred_animaciones.py al archivo (guardando el resultado en TU carpeta, con carpeta de vistas) y anota las lineas "[fred]" que imprime.
- Mira cada accion fotograma a fotograma (no solo los que deja la herramienta: saca tu los que hagan falta, con tus camaras): Fred_Andar, los 32, de lado, de frente, de espaldas y tres cuartos; Fred_Llamar, de los 66 al menos uno de cada dos, desde detras de Fred, desde su izquierda y de cerca la mano y el codo derechos (en los fotogramas 20 y 33 la mano tiene que estar vertical, con el dorso hacia la puerta, que le queda en diagonal a la derecha y delante); Fred_Esperar, uno de cada diez, de frente, de espaldas y de lado; Fred_Parado. Pegalos en rejillas con montaje.py y miralos con Read.
- Busca en la malla: faldon de la chaqueta que se rompe, se abre o atraviesa los muslos al andar; entrepierna con picos; rodillas y codos que se estrangulan; hombro derecho al subir el brazo (pico, hundimiento, axila); la muneca derecha girada (se estrangula?, la mano se deforma?, el puno de la manga gira con ella?); botas que se doblan como goma; cuello y barbilla; manos que arrastran la chaqueta.
- Y en las poses (avisos para las animaciones, no defectos de pesos): manos o brazos que entran en el cuerpo o en la chaqueta, piernas que se cruzan o se atraviesan, pies que flotan o se hunden, la mano que no queda como debe al llamar, posturas que se ven antinaturales o rigidas. Di accion, fotograma y que se ve.
- Juzga tambien el conjunto como lo vera el jugador: saca algunos fotogramas a 180 px de alto (el tamano del juego) y di si Fred se lee como un hombre cansado que anda con una leve cojera, llama y espera.`

const pArregla = (carpeta, defectos, out) => `${pPesos(out, `
PUNTO DE PARTIDA: ya hay una primera version en ${S}/${carpeta}/ (montar.py, Fred.blend; solo lectura). Dos revisiones independientes han encontrado estos defectos de pesos:
${defectos}
Entrega en TU carpeta una version corregida completa (montar.py, Fred.blend, pesos.json, vistas/), partiendo del script anterior. Comprueba primero cada defecto reproduciendo la pose o el fotograma (alguno puede ser una falsa alarma: dilo con la imagen que lo desmiente), arregla los reales en el script, vuelve a generar y vuelve a mirar. No rompas lo que ya estaba bien: repite al final todas las comprobaciones.`)}`

// ---------------------------------------------------------------- Ejecucion
const v1 = await agent(pPesos('fred_pesos'), { label: 'pesos: enlazar y limpiar', phase: 'Pesos', schema: PESOS_SCHEMA })
if (!v1) return { error: 'el agente de los pesos no devolvio nada' }
const revs = (await parallel([
  () => agent(pRev('fred_pesos', LENTE_LIMITE, 'fred_pesos_rev_limite'), { label: 'revision: articulaciones al limite', phase: 'Revisar', schema: REV_SCHEMA }),
  () => agent(pRev('fred_pesos', LENTE_JUEGO, 'fred_pesos_rev_juego'), { label: 'revision: las animaciones del juego', phase: 'Revisar', schema: REV_SCHEMA }),
])).filter(Boolean)
const serios = revs.flatMap(r => r.defectos_de_pesos).filter(d => d.gravedad === 'alta' || d.gravedad === 'media')
const avisos = [...(v1.avisos_para_las_animaciones || []), ...revs.flatMap(r => r.avisos_para_las_animaciones || [])]
log(`pesos v1: revisiones ${revs.map(r => r.veredicto).join(', ')}; defectos altos o medios: ${serios.length}; avisos para las animaciones: ${avisos.length}`)
if (!serios.length) return { final: v1, carpeta: 'fred_pesos', revisiones: revs, avisos_animaciones: avisos, corregida: false }
const lista = serios.map((d, i) => `${i + 1}. [${d.gravedad}] ${d.titulo} (${d.donde})\n   Evidencia: ${d.evidencia}\n   Arreglo propuesto: ${d.arreglo_propuesto}`).join('\n')
const v2 = await agent(pArregla('fred_pesos', lista, 'fred_pesos2'), { label: 'pesos: corregir', phase: 'Corregir', schema: PESOS_SCHEMA })
if (!v2) return { final: v1, carpeta: 'fred_pesos', revisiones: revs, avisos_animaciones: avisos, corregida: false, nota: 'la correccion no devolvio nada; queda la v1 con sus defectos' }
const rev2 = await agent(pRev('fred_pesos2', LENTE_JUEGO + '\n\nADEMAS: estos son los defectos que se pidieron corregir en esta version; comprueba uno por uno si siguen ahi:\n' + lista, 'fred_pesos2_rev'), { label: 'revision de los pesos corregidos', phase: 'Corregir', schema: REV_SCHEMA })
return { final: v2, carpeta: 'fred_pesos2', primera: v1, revisiones: revs, revision_final: rev2, avisos_animaciones: [...avisos, ...(v2.avisos_para_las_animaciones || []), ...((rev2 && rev2.avisos_para_las_animaciones) || [])], corregida: true }
