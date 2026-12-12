# Hilo: casas, pisos, coches y mobiliario de Tripo en Valdara

12/12/2026. Rama `claude/desarrollo`. Modelos que subió Jose el 10/12: 12 casas (dos son bloques de pisos), 4 coches,
un banco, una papelera, una farola y la «carretera corregida».

## Estado: código escrito, sin compilar y sin probar en Unity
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
- **Casas:** en cada fila, más o menos el 60 % de las casas de piezas pasan a ser un modelo. Se elige el de ancho más
  parecido (sin escalarlo más de un ±15 %, para que las plantas no cambien de altura) y, entre los que valen, el menos
  usado. La raíz `Casa N` se queda con el mismo nombre, sitio y giro, así que **el id de la puerta llamable no cambia**.
  La puerta del modelo está pintada: se le pone una `Puerta` sin malla (solo colisión) encima de la pintada. No se
  tocan las casas abandonadas (las usa la humedad) ni la primera casa habitada de cada fila: ahí están el vecino, el
  dispensario, la casa de la radio y la de la tele, que necesitan una hoja de puerta de verdad.
- **Pisos (PROPUESTA, sin canon):** dos bloques al fondo de la calle Mayor, uno a cada lado, como viviendas de la
  Compañía. Juntan las últimas casas de la fila. El lore no habla de pisos, así que hace falta el visto bueno de
  Josemi. Si no los quiere, se pone `PisosActivos = false`.
- **Coches:** el utilitario rojo en la calle Real, la berlina azul en la plaza ante el ayuntamiento, el compacto blanco
  en la calle Mayor y el todoterreno en la calle de abajo, frente al cuartel viejo. El todoterreno sería el «Land Rover
  de Vértice» del plano, que es propuesta. Se quita de «faltan» el «coche de época».
- **Plaza:** dos bancos a los lados de la fuente, mirándola, cada uno con su papelera.
- **Farolas de calle:** una cada 16 m, alternando acera, con el brazo hacia la calle. No llevan luz porque hay apagón;
  con `Apagon = false` se les pone una. Si una choca con una fachada, se quita.
- **Carretera:** dos tramos de 24 m desde la boca de la calle Real hacia el norte, por el lado de la gasolinera,
  inclinados según el terreno, con MeshCollider. El firme queda a 4 cm sobre el terreno en el centro del tramo.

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
5. `THE FOG → Bosque → 4` (la prueba automática) para comprobar que no se ha roto nada del resto.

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
- Nuevos: `Assets/Editor/Valdara/ValdaraBuilder.Tripo.cs`, `Assets/Models/Retro/Tripo/Valdara/**` (19 modelos),
  `Assets/Models/Retro/Valdara/carretera/carretera_corregida.glb`, `tools/valdara_preparar.py`,
  `tools/valdara_texturas.py`, `tools/valdara_preparar_tanda.sh`, este informe.
- Cambiados: `Assets/Editor/Valdara/ValdaraBuilder.cs` (`partial` y una llamada), `docs/asset-inventory.json`.
- Sin `.meta`: Unity los genera al abrir.
