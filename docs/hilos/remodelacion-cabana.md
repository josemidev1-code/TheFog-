# Remodelación de la cabaña de Daniel (5/12/2026)

Pedido por Josemi: sala de estar, baño, un cuarto, mejor distribución y no repetir el mismo modelo (la silla del pack
salía cinco veces).

## Qué se ha hecho

La cabaña (`CASA DE DANIEL`, 9,4 × 4,6 m por dentro) deja de ser una sola estancia. Coordenadas locales de la casa
(x hacia la puerta):

| Zona | Dónde | Qué hay |
|---|---|---|
| Sala de estar | x de −2,4 a 1,66 | Estufa, mecedora, sofá de Josemi contra la pared z+, mesa baja de Josemi con el quinqué, alfombra, cajonera con la tele bajo la ventana z−, escritorio de la radio con su silla |
| Cocina-comedor | x de −4,8 a −2,4 | Encimera y cocina de gas (corridas 1,45 m hacia el fondo), nevera de Josemi entre las dos puertas, mesa con banco y dos sillas de comedor de Josemi |
| Dormitorio | x < −4,9, z > −0,7 | Cama, mesilla y linterna (sin mover), librería, armario de Josemi, mochila, calendario y foto |
| Baño | x < −4,9, z < −0,7 | Solo cubo y lejía: faltan las piezas (ver abajo) |

- Tabiques de troncos hechos por código (`Tabiques` en `BosqueAsentamiento.cs`, con `ArquiKit`): material
  `Tabique_Troncos.mat`, copia de `Wood_03` del pack con repetición en metros. La textura de la cabaña no se toca.
- Dormitorio y baño no tienen ventana: cada uno lleva una luz (`Luz dormitorio`, `Luz bano`) que sigue a la
  `Luz interior` con el componente nuevo `LuzSigue`. No entran en la lista de diez luces del generador.
- `MundoBosque.LocalTele` pasa a la cajonera de la sala. `LocalDespertar` y `LocalMesilla` no cambian.
- Ya no se usa en la casa la silla del pack (`Prop_Cube.fbx`). Asientos: sofá, mecedora, banco, dos sillas de comedor
  de Josemi y la silla pintada del escritorio.

## Archivos tocados

- `Assets/Editor/Entorno/BosqueAsentamiento.cs` (colocación nueva, `Pieza`, `Hacia`, `Tabiques`)
- `Assets/Scripts/Entorno/MundoBosque.cs` (`LocalTele`)
- `Assets/Scripts/Entorno/LuzSigue.cs` (nuevo)
- `Assets/Scenes/Bosque.unity` (reconstruida)
- Modelos nuevos en `Assets/Models/Retro/PolyHaven/` y capturas en `docs/capturas/remodelacion/`

## Modelos externos añadidos

Todos de Poly Haven, glTF a 1k, licencia CC0 (uso comercial libre, sin atribución):

| Modelo | Enlace | Uso |
|---|---|---|
| Rockingchair_01 | https://polyhaven.com/a/Rockingchair_01 | Mecedora frente a la estufa |
| painted_wooden_bench | https://polyhaven.com/a/painted_wooden_bench | Banco de la mesa |
| vintage_wooden_drawer_01 | https://polyhaven.com/a/vintage_wooden_drawer_01 | Cajonera de la tele (escalada a 0,76 m de alto) |
| vintage_oil_lamp | https://polyhaven.com/a/vintage_oil_lamp | Quinqué sobre la mesa baja (escalado a 0,36 m) |
| wooden_bucket_01 | https://polyhaven.com/a/wooden_bucket_01 | Cubo del baño |
| bleach_bottle | https://polyhaven.com/a/bleach_bottle | Lejía del baño |

Ya estaba en el proyecto y ahora se usa: `painted_wooden_chair_01` (silla del escritorio).
Probados y descartados (borrados): `ArmChair_01` (sillón de estilo francés, no encaja) y `CoffeeTable_01` (sale negra).

De Josemi (`Assets/Models/Optimized/`, escalados al colocarlos): sofá, mesa rural (hace de mesa baja), silla de
comedor, nevera y armario cerrado.

## Pedido a Josemi

| # | Modelo | Tamaño | Para qué |
|---|---|---|---|
| 1 | Retrete antiguo con cisterna | 40 × 65 × 80 cm | Baño |
| 2 | Lavabo de pared o de pie, loza gastada | 55 × 45 × 85 cm | Baño |
| 3 | Bañera corta de hierro esmaltado, con patas | 130 × 65 × 55 cm | Baño |
| 4 | Espejo de baño con repisa | 45 × 60 cm | Sobre el lavabo |
| 5 | Puerta interior de tablas con marco | 80 × 200 cm | Dormitorio y baño (hoy los huecos están abiertos) |

## Estado

- Código escrito y compilado por Unity.
- Escena reconstruida en modo batch (menú 2 + menú 3): «RESULTADO: todo lo necesario está».
- Comprobado con fotos del editor (`docs/capturas/remodelacion/`).
- **No probado en Play.** A mirar: que Daniel pasa bien por los dos huecos (0,78 y 0,80 m), que el despertar junto a
  la cama y el camino hasta la puerta funcionan, la luz de la tele en su sitio nuevo, y que Fred y la puerta de
  entrada siguen igual (no se han tocado).

## Cómo probarlo

1. Abrir el proyecto y la escena `Assets/Scenes/Bosque.unity`.
2. Play. Recorrer sala, cocina, dormitorio y baño.
3. Prueba automática: `THE FOG → Bosque → 4`.

## Segunda pasada (5/12/2026, tarde): que los muebles peguen y se puedan abrir

Josemi: «muchos muebles no pegan con la cabaña y la nevera lo mismo; deberíamos poder abrirla y ver cosas dentro».

- **Por qué desentonaban sus muebles:** se cargaban de `Assets/Models/Optimized/`, fuera del ajuste retro de texturas.
  Ahora pasan por `tools/tripo_prepare.py` (modo ligero) a `Assets/Models/Retro/Tripo/`: `sofa`, `silla_comedor`,
  `mesa_baja`, `armario`, `armario_abierto`, `armario_cocina`, `armario_cocina_abierto`, `nevera`. Se deja solo la
  textura de color (con las otras dos salían manchas negras).
- **Fuera la cajonera azul de Poly Haven:** la tele va sobre la cómoda del pack (`Prop_drawer_01`), de la misma
  familia que la cabaña. `MundoBosque.LocalTele` a su altura.
- **Muebles que se abren:** componente nuevo `Abrible` (`Assets/Scripts/Entorno/Abrible.cs`) y `SeAbre`/`Guardado`
  en el constructor. Cambia la versión cerrada por la abierta con la E. Rótulos en `BosqueGuion` (`RotArmario…`,
  `RotAlacena…`, `RotNevera…`). Hoy se abren el **armario** del dormitorio (vacío por dentro) y el **armario de
  cocina**, colgado sobre la encimera (con latas, taza y platos del pack). La **nevera** queda preparada: se abrirá
  sola en cuanto exista `Assets/Models/Retro/Tripo/nevera_abierta/`.
- Fotos con los muebles abiertos: `BOSQUE_ABIERTOS=1` en `BosqueInforme.Capturas`.
- Sin sonido al abrir y **sin probar en Play**.

Pedido nuevo a Josemi: nevera en versión abierta con comida dentro (y, si quiere cambiarla, una nevera más de
cabaña, en las dos versiones); ropa colgada para el armario.

## Tercera pasada (5/12/2026): cabaña más grande

Josemi, tras probarlo en Play: falta el retrete y el baño es pequeño; la nevera y la silla no dejaban pasar por la
puerta del dormitorio («quítala»); la cabaña, más grande.

- La cabaña se alarga **7 m** en vez de 4 (`tools/bosque_cuartel.py … 7`, `FondoCuartel = 7`, `MundoBosque.Fondo = 7`).
  Interior: 12,2 × 4,6 m. Las coordenadas de la segunda tabla de arriba ya no valen: ahora el tabique está en
  x = −6,9 y el que separa baño y dormitorio en z = −0,3. Baño de 3,6 × 2,0 m; dormitorio de 3,6 × 2,6 m.
- Fuera la nevera. La cocina y el comedor se corren hacia el fondo; delante de las dos puertas no queda nada.
- Librería contra el tabique, dentro del dormitorio; armario contra el tabique del baño.
- Reconstruida y comprobada con fotos (menú 3: «todo lo necesario está»). **Sin probar en Play.**
- El baño sigue sin piezas: no hay retrete en Poly Haven y no se sustituye por otra cosa.

## Cuarta pasada (5/12/2026): todos los muebles de una misma familia

Josemi: «que los modelos 3D sean de la misma familia; la estufa es retro y otras cosas están muy detalladas» y
«busca todos los gratis y vamos a implementarlos lo máximo que podamos; los que no, los haremos a mano».

Packs gratis revisados (itch.io):

| Pack | Enlace | Licencia | Decisión |
|---|---|---|---|
| PSX modular house interior pack (DissonantVoid), 165 objetos + 138 piezas de casa, .glb | https://dissonantvoid.itch.io/psx-retro-interior-pack | Gratis (precio libre). Uso comercial, sin atribución, se puede modificar. **No redistribuir** ni usar para entrenar IA | **Elegido**: un solo autor, tiene retrete, lavabo, bañera, nevera con puertas, puertas interiores |
| PSX Derelict Furniture (Daniel Jurys), 6 muebles rotos | https://daniel-jurys.itch.io/psx-derelict-furniture | CC0 | Bajado, sin usar todavía (para una casa abandonada) |
| PS1 Kitchen Assets (Peach Pit Games) | https://peachpitgames.itch.io/ps1-kitchen | Gratis con atribución obligatoria | No hace falta |
| Retro Furniture (swickster) | — | Página retirada por el autor | Descartado |
| Old Interior Pack / Cabin in the Woods (CrimsongCat) | https://crimsongcat.itch.io/ps1-old-interior-pack | Solo la demo es gratis; el pack, 15 € | De pago |
| Home Furniture Kit (sourpickledev), Public Restroom (Jashi PSX) | — | 4,99 $ y 4 € | De pago |

**Ojo con la licencia del pack elegido:** prohíbe redistribuir los modelos. En un repositorio privado no hay problema;
si el repositorio se hace público, la carpeta `Assets/Models/Retro/PSXInterior/` no puede ir dentro.

**9/12/2026 — la carpeta no va en el repositorio.** El repositorio de GitHub es público, así que
`Assets/Models/Retro/PSXInterior/` y su `PSXInterior.meta` están en `.gitignore` y solo existen en el ordenador de
Josemi. Quien clone el proyecto verá la cabaña sin esos muebles (el constructor los busca por ruta) hasta regenerarla:

1. Bajar el pack de https://dissonantvoid.itch.io/psx-retro-interior-pack (gratis, precio libre) y descomprimirlo.
2. Por cada modelo que usa la cabaña (los 38 nombres de carpeta: `bed3`, `fridge`, `toilet`, `bathtub`, `doorWood2`…;
   la lista completa son las llamadas a `Psx(...)`, `SeAbrePsx(...)` y `PuertaInterior(...)` de `BosqueAsentamiento.cs`):
   `blender -b --factory-startup -P tools/psx_a_gltf.py -- Assets/Models/Retro/PSXInterior <ruta>/<nombre>.glb …`
3. Abrir Unity para que importe la carpeta y reconstruir la escena (`THE FOG → Bosque → 2`).

Los `.meta` de esa carpeta tampoco se suben, así que cada copia tendrá sus propios GUID: por eso la escena no debe
depender de ellos más que a través del constructor.

Qué se ha hecho:

- `tools/psx_a_gltf.py`: pasa los `.glb` del pack a `.gltf` con solo la textura de color, a
  `Assets/Models/Retro/PSXInterior/<nombre>/`. Conserva las puertas como hijas con el origen en la bisagra.
- `tools/rebaja_detalle.py`: rebaja un modelo detallado a pocos triángulos y textura de 256 px. Quedan en
  `Assets/Models/Retro/Bajo/` los que no tienen sustituto en el pack: alfombra, corcho, ventana con cortinas,
  linterna y el armario alto de cocina (cerrado y abierto). `Tripo(nombre)` usa la versión de `Bajo/` si existe.
- En `BosqueAsentamiento.cs`, del pack: cama, mesilla, librería, escritorio, radiador, silla del escritorio, butaca,
  sofá, mesa baja, lámpara de mesa, tele, radio, mesa redonda y dos sillas, **nevera que se abre con comida**
  (`SeAbrePsx`), **armario que se abre**, **retrete, lavabo, espejo y bañera**, cubo, jabón, escoba y las **dos
  puertas interiores** (`PuertaInterior`, abiertas). Huecos del tabique ensanchados a 0,95 m.
- Ya no se usa en la cabaña ningún modelo de Poly Haven ni los muebles detallados de Tripo.

**Estado:** compilado por Unity, escena reconstruida en modo batch (menú 3: «todo lo necesario está») y comprobada
con fotos (`docs/capturas/remodelacion/psx_*.png`). **Sin probar en Play**: mirar que se pasa por las dos puertas con
la hoja abierta, que la nevera y el armario se abren con la E y que el despertar junto a la cama sigue bien.

Ajustes tras las fotos: la alfombra pasa a ser la del pack (la rebajada salía arrugada), el corcho vuelve a ser el
original de Tripo (el rebajado salía roto) y el espejo lleva la textura oscurecida.

Falta (para Josemi, a mano, con el estilo del pack): ropa colgada para el armario, libros o trastos para la librería
(está vacía), un quinqué o farol de mesa si se quiere en vez de la lámpara, y toallas para el baño.
