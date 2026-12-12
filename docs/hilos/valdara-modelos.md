# Hilo: casas, pisos, coches y mobiliario de Tripo en Valdara

12/12/2026. Rama `claude/desarrollo`. Modelos que subió Jose el 10/12: 12 casas (dos son bloques de pisos), 4 coches,
un banco, una papelera, una farola y la «carretera corregida».

## Estado
- **12/12, primera prueba en Unity (en el PC de Josemi):** compila; las fachadas dan a la calle (`GiroFachada` se
  queda en 180); escala, color y los cuatro coches, bien. Salieron cinco fallos, arreglados en la segunda tanda (abajo).
- **Segunda tanda: escrita, sin compilar ni probar.**

### Segunda tanda (arreglos tras la prueba)
1. **Carretera girada, suelta del camino y hundida** (solo se veían los bordillos): ahora sigue el camino de tierra
   que entra en la calle Real (`EntornoLayout.Senderos[1]`), con tres tramos de 24 m que se solapan 1,5 m. Cada tramo
   lleva el rumbo del camino, la pendiente y el peralte del terreno, y se sube lo justo para que el asfalto quede
   3 cm por encima del terreno en 15 puntos. La furgoneta y Daniel se apoyan en la carretera (`SueloFirme`).
2. **Farola delante del portal de los pisos:** ninguna farola de calle queda a menos de 2,2 m de una puerta (de piezas,
   de modelo, la del bar o un portón). Si cae cerca, se corre por la acera hasta 4 m.
3. **Farola de Valdara tumbada y flotando sobre el banco, y cartel de entrada tumbado** (ya pasaba antes): glTFast deja
   en la raíz del prefab el giro del nodo (+90° en X, de Blender), y `Modelo()` lo pisaba con el rumbo. Ahora, en
   `.glb`/`.gltf`, se conservan el giro y la escala de la raíz del prefab. Los modelos que ya salían bien tenían la
   raíz sin giro, así que no cambian.
4. **Solo 6 casas cambiadas y 4 modelos usados:** el ancho se mide ahora en el muro de fachada (antes contaba el vuelo
   del tejado). La escala admitida va de 0,85 a 1,2, y en los huecos anchos se ponen **dos modelos adosados**. Se
   cambian 3 de cada 4 casas, y entre los modelos que caben se elige el menos usado. En la consola sale cuántas casas
   se han cambiado y qué modelos no han tenido sitio.
5. **Pisos al final de la calle, sobre la tierra:** ahora van en el tramo empedrado. Empiezan dos casas después de la
   casa reservada de la fila, hacia el fondo, sin llegar al final de la calle.

### Tercera tanda (12/12, tarde): ambientación del pueblo y lo que quedaba de la segunda prueba
Segunda prueba en el PC (fda87b8): la carretera, las farolas de la plaza, la farola de los pisos y el empedrado,
bien. Seguían saliendo pocas casas (7 y los 2 bloques), y el bordillo de la carretera hacía escalón. Jose pidió además
ambientar el pueblo: árboles, fuentes, parques, carreteras, bosque, vegetación, iglesia, cuartel y ayuntamiento.
**Escrito, sin compilar ni probar.**
- **Más casas:** ya no se reserva la primera casa de cada fila, solo las cuatro que usa el guion (vecino,
  dispensario, radio y tele), y se cambian todas las demás habitadas (`ParteDeCasasTripo = 1`). Las abandonadas se
  quedan de piezas, con sus tablas.
- **Carretera:** se aplasta en alto al 35 %, así que el bordillo pasa de 30 a 10 cm, y el asfalto queda a ras (1,5 cm).
- **Cuartel viejo de la Guardia Civil** (plano, 19): las primeras casas de la calle de abajo, lado oeste, pasan a ser
  una casa grande de Tripo, con el todoterreno delante. No es llamable (está cerrado desde 1980). Le falta el letrero.
- **Monte alrededor del pueblo** (`ValdaraBuilder.Ambiente.cs`), con el kit del bosque:
  - Pinos y árboles de hoja en manchas, más secos hacia el sur (la mina). No hay nada a menos de 7 m de las casas,
    es claro hasta 25 m y espeso más allá, hasta 115 m de la plaza. Nada en caminos ni en la carretera.
  - Rocas, troncos caídos, tocones, arbustos y una orla de hierba.
  - Se copia además de TorreDaniel el «ENTORNO TRIPO» (encinas, pinos y postes de luz del camino): es el mismo monte
    que se ve desde la torre.
- **Paseo de árboles** a los dos lados de la carretera de entrada (casi todos sin hoja: es noviembre) y **el nogal**
  donde aparca Daniel. Como no hay modelo de nogal, va un árbol del kit.
- **Hierba en el pueblo:** malas hierbas al pie de las fachadas, y hierba seca, ortigas y arbustos en los patios y
  solares de detrás de las casas.
- **Corrales** con la valla de Josemi: dos detrás de la calle de abajo (plano, 21) y el del abuelo (plano, 16), con
  leña, bidón, hierba y, en el del abuelo, el gallinero.
- La iglesia, el ayuntamiento, el bar y la fuente ya los levanta PuebloBuilder con piezas. No hay modelos para
  cambiarlos (ver la lista).

**Modelos que faltan** (no se ha puesto nada en su lugar; salen también en la consola, en «faltan»):
| Qué | Tamaño | Para qué |
|---|---|---|
| Lavadero cubierto | 8 × 4 m, tejadillo y dos pilas de piedra | Calle de la Fuente (plano, 18) |
| Surtidor de manivela y caseta | 1,8 m; 3 × 2,5 m | Gasolinera (plano, 1) |
| Poste de parada con horario de chapa y banco de piedra | 2,4 m; 1,6 m | Parada del coche de línea (plano, 2) |
| Cabina de Telefónica de los 80 | 1 × 1 × 2,3 m | Calle Mayor (plano, 15) |
| Jaulas de conejos | 1 × 0,6 × 0,8 m | Corral del abuelo |
| Letrero «CASA CUARTEL / TODO POR LA PATRIA» | 2,5 × 0,6 m | Cuartel viejo |
| Nogal | 12 m, copa ancha | Donde aparca Daniel |
| Chopos o álamos | 15–20 m | Río y entrada |
| Iglesia, ayuntamiento y bar como modelos | — | Hoy son de piezas (PuebloBuilder) |

**Qué mirar en Unity (tercera tanda):** cuántas casas salen («Puesto:» en la consola), que el monte no tape caminos,
la carretera ni la furgoneta, que no haya hierba dentro de las casas ni en mitad de la calle, que los corrales no
pisen casas, el cuartel en la calle de abajo y el rendimiento (unos 500 árboles más, con LOD que los quita de lejos).
(El suelo se cambia en la cuarta tanda.)

### Cuarta tanda (12/12): suelo de Valdara y pino en la carretera
Prueba de 4b427df en el PC: compila y la comprobación de Valdara pasa. **Esta tanda está escrita, sin compilar ni probar.**
- **Suelo** (`ValdaraBuilder.Suelo.cs`): la escena usaba el terreno de TorreDaniel, con su tierra seca anaranjada.
  Ahora Valdara tiene su propio `SueloValdara.asset`: el mismo relieve (se copian las alturas, así que no se mueve
  nada), pintado con texturas que ya estaban en el proyecto. Hojarasca oscura en el monte, prado alrededor del pueblo,
  tierra pisada con manchas de hierba en patios y corrales, y el mismo empedrado y los mismos caminos.
  `SueloDaniel.asset` no se toca. Unity creará cinco capas `Valdara_*.terrainlayer` y el asset al construir: hay que
  subirlos con sus `.meta`.
- **Pino en el borde de la carretera:** el monte copiado de la torre respetaba un sendero de 1 m, no una carretera de
  8,4 m. Ahora se quita lo que ese monte tenga a menos de 9,5 m del eje del asfalto, y el monte nuevo guarda la misma
  distancia. Los árboles del paseo siguen a 6,8 m del eje, a propósito.
- **Fachada del cuartel:** usa el mismo código y el mismo giro que el resto de casas de Tripo, que ya dan a la calle.
  Falta verlo de frente en una captura desde la calle de abajo.

### Quinta tanda (12/12): el suelo seguía pareciendo arena
Prueba de b43002c: compila, las cinco capas se crean, la carretera queda limpia y el cuartel da a la calle de abajo.
Pero desde arriba el suelo nuevo se veía como un cuadrado de bordes rectos, y más allá de los árboles seguía la «arena».
**Escrito, sin compilar ni probar.**
- **Por qué:** todas las texturas de suelo del proyecto son de tierra clara y seca (también la del suelo del bosque),
  así que pintar con ellas no quitaba el aspecto de desierto. No se ha descargado nada: `tools/valdara_suelos.py` saca
  cuatro texturas de color de las que ya hay (CC0), graduadas a hojarasca oscura, prado verde apagado, barro y camino
  gris, en `Assets/Art/Retro/Suelo/Valdara/`. Las normales son las originales.
- **Sin bordes rectos:** la tierra pisada sale de la distancia a las calles y el prado de la distancia al pueblo, las
  dos con ruido. El prado se pierde en el monte entre 25 y 60 m. La hojarasca oscura cubre todo el terreno, también
  más allá de los árboles.
- **Casas negras en la vista aérea desde el norte:** en la captura `01_suelo_aereo.png` las que salen negras son las
  casas de piezas de PuebloBuilder y algunas rocas del kit. Los modelos de Tripo (los marrones) se ven bien. No parece
  un fallo de las normales de los modelos de Tripo. Falta mirar en Unity qué luz y qué material tienen esas piezas
  desde ese lado. No se ha cambiado nada por esto.

## Estado de la primera tanda (antes de la prueba)
- **Modelos preparados (comprobado aquí):** se prepararon con Blender (bpy 5.3) en la nube. Se renderizaron antes y
  después para comprobar la forma, el tamaño y el color.
- **Código del constructor (escrito, sin compilar):** en esta nube no hay .NET ni Unity, y `tools/integracion` no compila
  el código de Editor. Hay que pasar `bash tools/compilar_sin_unity.sh` en el PC antes de nada.
- **En Play:** nada probado.

## Qué se ha hecho

### 1. Preparar los modelos (`tools/valdara_preparar.py`, `tools/valdara_texturas.py`, `tools/valdara_preparar_tanda.sh`)
Todos son de Tripo, de la cuenta del equipo. La licencia es la de Tripo para el contenido propio, igual que los demás
modelos de `Retro/Tripo`. La carretera la hizo Jose (trimesh). Los `.glb` vienen a escala 1 (el lado mayor mide 1 m),
y se ha cambiado esto:
- **Tamaño real y pivote** en el centro de la base, con la fachada (o el morro) mirando hacia delante. Las farolas
  llevan el pivote en el pie del poste.
- **Casas planas ensanchadas:** a 9 de las 12, Tripo les da de fondo un tercio de lo que miden de ancho. Se estira solo
  el fondo, hasta el 60 % del ancho (el 75 % en `casa_estrecha` y el 55 % en los pisos). El estiramiento va de ×1,13 a ×1,87.
- **La casa grande** («stone cottage (2)», 154 MB y 5 millones de triángulos) baja a 24.000 triángulos, con el relieve
  de la original horneado en un mapa de normales. Las demás tenían ya unos 9.000 triángulos y se quedan así.
- **Color hacia la paleta:** saturación al 72 %, brillo al 90 % y un poco más frío (los ocres y las tejas de Tripo eran
  demasiado vivos para noviembre). Las texturas se guardan a 1024 px como mucho. Las casas llevan `_Grande` (1024 en
  Unity) y el resto queda a 512.
- Se exportan a `.gltf` + `.bin` + `_Color`/`_Normal`/`_Rugosidad`, igual que los demás modelos de Tripo del proyecto.

| Carpeta (`Assets/Models/Retro/Tripo/Valdara/`) | Original | Medidas (ancho × fondo × alto) |
|---|---|---|
| `casa_estrecha` | stone cottage | 6,5 × 4,9 × 8,2 m |
| `casa_alta` | old stone house | 8,0 × 4,8 × 8,4 |
| `casa_balcon` | stone house | 8,1 × 4,8 × 7,2 |
| `casa_rejas` | old house | 8,4 × 5,0 × 7,0 |
| `casa_porche` | rustic cottage | 8,5 × 6,5 × 5,6 |
| `casa_dos_plantas` | old stone cottage | 9,0 × 5,4 × 7,0 |
| `casa_baja` | small stone house | 9,1 × 5,4 × 4,6 |
| `casa_piedra_grande` | stone cottage (2) | 9,9 × 5,9 × 7,0 |
| `casa_anexo` | stone cottage (1) | 10,2 × 6,1 × 6,6 |
| `casa_tejadillos` | old stone cottage (1) | 11,9 × 7,2 × 6,4 |
| `pisos_balcones` | old apartment building | 18,9 × 10,4 × 13,5 |
| `pisos_portal` | old apartment building (1) | 19,0 × 10,5 × 13,5 |
| `coche_berlina` (azul) | 8cde00a3… | 4,4 m de largo |
| `coche_utilitario` (rojo) | vintage car | 3,7 |
| `coche_compacto` (blanco) | vintage car (1) | 4,0 |
| `todoterreno` | vintage suv | 4,0 |
| `banco`, `papelera`, `farola_calle` | park bench, trash can, street lamp | 1,8 / 1,05 / 4,2 m |

Carretera: `Assets/Models/Retro/Valdara/carretera/carretera_corregida.glb`, tal cual (ya estaba en metros: 24 × 8,4 × 0,3 m).
Se ha apuntado en `docs/asset-inventory.json`.

Para rehacerlos: `bash tools/valdara_preparar_tanda.sh <carpeta con los .glb originales> [nombre…]`. Por defecto usa
python con `bpy`; con Blender instalado, `BLENDER="blender -b --factory-startup -P"`. Los originales están en los
archivos del proyecto. Las láminas de antes y después están en `valdara_modelos/` de los archivos del proyecto.

### 2. Colocarlos (`Assets/Editor/Valdara/ValdaraBuilder.Tripo.cs`, `ValdaraBuilder` ahora es `partial`)
Corre justo después de `PuebloBuilder.Build()` y antes del apagón, la humedad y las puertas. Usa su propio
`System.Random` (1987 + 11), así que todo lo que ya colocaba ValdaraBuilder sale igual. Solo afecta a `Valdara.unity`:
TorreDaniel y el bosque no cambian.
- **Casas:** en cada fila, unas 3 de cada 4 casas de piezas pasan a ser un modelo (o dos adosados si el hueco es ancho),
  con una escala de entre 0,85 y 1,2 (ver la segunda tanda). La raíz `Casa N` se queda con el mismo nombre, sitio y giro, así que **el id de la puerta llamable no cambia**.
  La puerta del modelo está pintada: se le pone una `Puerta` sin malla (solo colisión) encima de la pintada. No se
  tocan las casas abandonadas (las usa la humedad) ni la primera casa habitada de cada fila: ahí están el vecino, el
  dispensario, la casa de la radio y la de la tele, que necesitan una hoja de puerta de verdad.
- **Pisos (PROPUESTA, sin canon):** dos bloques en la calle Mayor, uno a cada lado, como viviendas de la Compañía,
  en el tramo empedrado. El lore no habla de pisos, así que hace falta el visto bueno de
  Josemi. Si no los quiere, se pone `PisosActivos = false`.
- **Coches:** el utilitario rojo en la calle Real, la berlina azul en la plaza ante el ayuntamiento, el compacto blanco
  en la calle Mayor y el todoterreno en la calle de abajo, frente al cuartel viejo. El todoterreno sería el «Land Rover
  de Vértice» del plano, que es propuesta. Se quita de «faltan» el «coche de época».
- **Plaza:** dos bancos a los lados de la fuente, mirándola, cada uno con su papelera.
- **Farolas de calle:** una cada 16 m, alternando acera, con el brazo hacia la calle. No llevan luz porque hay apagón;
  con `Apagon = false` se les pone una. Si una choca con una fachada, se quita.
- **Carretera:** tres tramos de 24 m sobre el camino de tierra que entra por la calle Real, con MeshCollider (ver la
  segunda tanda). Ojo: el lore dice que la carretera del puerto entra por el norte. Aquí sigue el camino por el que
  llega la furgoneta, que es el que se ve en la escena.

## Cómo probarlo en Unity
1. `bash tools/compilar_sin_unity.sh`: tiene que salir sin errores.
2. Abrir Unity y esperar a que importe `Assets/Models/Retro/Tripo/Valdara/` (glTFast). Comprobar que las texturas
   salen con filtro Point (ajuste retro).
3. Menú `THE FOG → Valdara → 1. Construir escena de Valdara`. En la consola, la línea «Puesto:» tiene que decir cuántas
   casas de Tripo, coches, farolas y tramos de carretera se han puesto. La comprobación de Valdara tiene que salir bien
   (puertas del vecino, dispensario y radio).
4. Recorrer el pueblo y mirar:
   - Que las casas den la **fachada a la calle**. Si dan la espalda, poner `GiroFachada = 0` (y lo mismo vale para
     coches, bancos y farolas, que usan el mismo giro).
   - Que el brazo de las farolas apunte a la calle y no a la pared.
   - Que la `Puerta` invisible quede sobre la puerta pintada (con el rótulo «llamar»).
   - Huecos o solapes entre casas de modelo y casas de piezas. Las de modelo tienen menos fondo, así que por detrás
     puede verse hueco desde las bocacalles.
   - Que la carretera no flote ni se hunda, y que no tape la furgoneta ni a Daniel al aparecer.
5. Tras la segunda tanda, mirar en concreto: la carretera encima del camino (sin hundirse ni flotar en las curvas), la
   furgoneta y Daniel sobre el asfalto, la farola de la plaza y el cartel de pie, ninguna farola ante un portal, los
   pisos sobre el empedrado y las casas de dos modelos adosados (que no se solapen).
6. `THE FOG → Bosque → 4` (la prueba automática) para comprobar que no se ha roto nada del resto.

## Lo que no se ha podido comprobar o queda pendiente
- No se ha compilado ni probado en Play (ver arriba).
- **El giro de los modelos** (`GiroFachada`) se ha razonado (glTF tiene el frente en +Z), pero no se ha visto en Unity.
- **Puertas que se abren o se precintan** (degradación): en las casas de modelo la hoja es invisible, así que si un día
  una de ellas tiene la puerta abierta, no se verá. Habría que dejarlas fuera del generador de degradación o ponerles
  una hoja de puerta de verdad (falta modelo).
- Las casas de modelo no se apagan ni se humedecen (no tienen ventanas encendidas ni cal de PuebloBuilder).
- Los pisos y el todoterreno de Vértice dependen de que Josemi apruebe la propuesta.
- La farola de Tripo es de forja, como la de Josemi. Sigue faltando la farola de sodio de los 80.

## Archivos
- Nuevos: `Assets/Editor/Valdara/ValdaraBuilder.Tripo.cs`, `Assets/Editor/Valdara/ValdaraBuilder.Ambiente.cs`,
  `Assets/Editor/Valdara/ValdaraBuilder.Suelo.cs`, `Assets/Models/Retro/Tripo/Valdara/**` (19 modelos),
  `Assets/Models/Retro/Valdara/carretera/carretera_corregida.glb`, `tools/valdara_preparar.py`,
  `tools/valdara_texturas.py`, `tools/valdara_preparar_tanda.sh`, este informe.
- Cambiados: `Assets/Editor/Valdara/ValdaraBuilder.cs` (`partial`, la llamada, `Modelo()` conserva el giro y la escala
  de la raíz de los glTF, y la furgoneta y Daniel usan `SueloFirme`), `docs/asset-inventory.json`.
- Sin `.meta`: Unity los genera al abrir.
