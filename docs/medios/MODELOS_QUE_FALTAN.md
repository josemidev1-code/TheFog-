# Modelos 3D que le faltan a THE FOG (lista única, 9/12/2026)

Hasta hoy los modelos pedidos estaban repartidos en seis sitios (`RELEVO.md` §5, `docs/entorno/MODELOS_PEDIDOS.md`,
`docs/hilos/cabana-furgoneta.md`, `valdara.md`, `valdara-degrada.md`, `infectados.md`, `vistas.md`). Esta es la lista
unida, comprobada contra lo que hay en `Assets/Models/` el 9/12, y **ordenada por cuánto cambia el juego**. Cada ficha
de detalle (tamaño exacto, sitio, prompt de Tripo) sigue en su documento de origen: aquí se dice cuál.

Normas que mandan (`CLAUDE.md`): todo lo que se ve es un modelo 3D; si falta, no se sustituye por una primitiva; no
se gastan créditos de Tripo ni se compra nada sin permiso de Josemi; de cada asset externo, enlace, formato, licencia,
uso comercial y atribución.

## 0. Cómo conseguir cada uno (de más barato a más caro)

| Vía | Cuándo | Coste |
|---|---|---|
| **Ya en el proyecto** | Hay modelos en `Assets/Models/Interiors/` y `Optimized/` que algunas fichas no tenían en cuenta (armario rural, sofá, radio, monitor CRT, linterna…) | 0 |
| **Gratis, CC0 o equivalente** | Muebles y objetos de casa genéricos | 0 (comprobar licencia y apuntarla en `docs/entorno/ASSETS_EXTERNOS.md`) |
| **Blender a mano** (o con el MCP de Blender del estudio) | Objetos simples de papel y cajas: sobres, postales, libreta, casete, cinta de balizar, precintos | 0, tiempo |
| **Tripo / Hunyuan3D / TRELLIS** | Lo que es de época y muy concreto: furgoneta Avia, Land Rover Santana, ropa tendida, perro, bicicleta BH | Créditos (Tripo) o tarjeta gráfica (locales) |
| **De pago** | Solo si ahorra mucho | Necesita el sí de Josemi |

### Fuentes gratuitas comprobadas hoy

| Pack | Qué trae que nos sirva | Licencia | Uso comercial | Atribución | Formato |
|---|---|---|---|---|---|
| [Retro Furniture – FREE PSX Style](https://swickster.itch.io/retro-furniture-psx-style-asset-pack) (Swickster) | 26 muebles PSX: **TV**, radiador, lámpara de pie y de mesa, **reloj de pie**, **butaca**, cómoda, cocina de leña/estufa, mesa | Propia: libre para proyectos personales y comerciales, se puede modificar; no se puede revender | Sí | No (se agradece) | No lo dice la página; comprobar al bajar |
| [PSX Style Cars](https://opengameart.org/content/psx-style-cars) (GGBotNet) | 8 coches PS1: ranchera, berlina, utilitario de 3 puertas, **monovolumen**, **furgoneta de reparto**, **coche quemado** | CC0 | Sí | No | .blend, .obj, .png |
| [Poly Haven](https://polyhaven.com/license) | Ya usado en el proyecto; taburete de bar `bar_chair_round_01`, mesa `WoodenTable_03` (fichas en `valdara.md`) | CC0 | Sí | No | glTF, FBX, Blend |
| [PS1 Kitchen](https://dazedcrow.itch.io/ps1-kitchen) (Dazed Crow) | 15 objetos de cocina PS1 (nevera con puertas que se abren) | Propia, versión gratis | Sí | **Sí**: «Assets by Tyler at (Dazed Crow Games)» | .zip (sin detallar) |
| [PSX Derelict Furniture](https://daniel-jurys.itch.io/psx-derelict-furniture) | **Ya descargado** el 19/11 y sin usar: silla, sofá, nevera, colchón, estante, jarrón | CC0 | Sí | No | glb, fbx, blend |
| Pack de las capturas `pack_psx_1.png` y `pack_psx_2.png` | Trae **cuadro eléctrico** (breakerBox), **bombilla colgante** (ceilingLight), **interruptor** (lightSwitch), **espejo**, **perchero** (hanger2), reloj, radio, teléfono, flexo (tableLamp) | **Sin confirmar**: en el repo no consta de dónde es. Si es libre, cubre seis fichas | ? | ? | ? |

De pago, **solo con permiso**: [PSX Mega Pack](https://pizzadoggy.itch.io/psx-mega-pack) (Pizza Doggy, 9,97 $ en oferta,
licencia CC0 según la ficha más un PDF propio que hay que leer; muebles, roperos, relojes de pared, linterna…) y su
[Kidnapper's Van](https://pizzadoggy.itch.io/kidnappers-van) (1,45 €, licencia en PDF sin leer): una furgoneta PSX
siniestra, buena base para la furgoneta blanca sin rótulo de Vértice.

## 1. Prioridad 1 — sin esto el juego no se entiende

| # | Modelo | Tamaño | Para qué | Cómo | Ficha |
|---|---|---|---|---|---|
| 1 | **Infectado** con esqueleto y 6 animaciones (quieto, andar cojeando, mirar, pasar a cuatro patas, carrera a cuatro patas, retroceder) | 1,75 m de pie; 0,9 × 1,6 m a cuatro patas | El cazador. Hoy solo se oye | Tripo (malla) + Mixamo o Blender (esqueleto); las animaciones a cuatro patas, a mano en Blender. Es el más caro de la lista | `infectados.md` §7 |
| 2 | **Furgoneta Avia** de época | 4,8 × 2 × 2,3 m | La de Daniel: se sube cada día. Hoy hace de furgoneta el `Coche.fbx` del kit | Tripo. Alternativa gratis para probar: la furgoneta de reparto de PSX Style Cars, retocada | `cabana-furgoneta.md` §5 |
| 3 | **Televisor de tubo de los 80** con una pieza llamada `Pantalla…` | ≤ 40 × 40 × 35 cm | Que el vídeo del informativo se vea en la tele de lejos (hoy solo en la vista de cerca, `LEEME.txt` del vídeo) | Gratis: la TV de Retro Furniture (Swickster), renombrando la malla de la pantalla. Si no encaja, Tripo | `RELEVO.md` §5 n.º 2 (`televisor_80`) |
| 4 | **Emisora de base con micrófono** | 35 × 15 × 30 cm | La voz de Vértice, Salcedo, el abuelo: el objeto más importante de la cabina | Tripo (no hay gratis de época) | `RELEVO.md` §5 n.º 10 (`emisora`) |
| 5 | **Radiocasete** y **casete con etiqueta a mano** | 40 × 15 × 12 cm; 10 × 6,5 × 1,2 cm | Las cintas del abuelo y la de Sofía (ahora con voz de ElevenLabs) | Radiocasete: Tripo. Casete: Blender (una caja con dos bobinas) | `cabana-furgoneta.md` §5 |
| 6 | **Manta doblada** | 45 × 35 × 12 cm | La decisión de Fred en el porche | Tripo o Blender (tela simple) | `MODELOS_PEDIDOS.md` ASSET-003 |
| 7 | **Bulto bajo una manta de cuadros con una mano fuera** | 1,8 × 0,6 × 0,3 m | El primer muerto de Valdara | Tripo | `valdara-degrada.md` P1 |
| 8 | **Puerta de casa rural con aldaba** | hoja 1,0 × 2,15 m; aldaba 15 cm | Llamar a las puertas es la mecánica central del pueblo; hoy la hoja es una caja | Tripo. Mientras, textura CC0 `wooden_gate` de Poly Haven | `valdara.md` §6 n.º 4 |

## 2. Prioridad 2 — dan el mal rollo del pueblo y la casa

| Modelo | Para qué | Cómo | Ficha |
|---|---|---|---|
| Ropa tendida empapada | Lo más reconocible de un pueblo parado | Tripo | `valdara.md` n.º 2 |
| Perro atado sin dueño (cadena y argolla) | Casa con perro y sin gente | Tripo | `valdara.md` n.º 3 |
| Persiana de lamas, bajada y a medio bajar | Casas que se cerraron a medias | Blender (modular, simple) | `valdara.md` n.º 6, `valdara-degrada.md` P1 |
| Furgoneta blanca sin rótulo, puerta de atrás abierta | Los monos blancos de Vértice | Gratis: furgoneta de PSX Style Cars en blanco. O Kidnapper's Van (de pago) | `valdara-degrada.md` P1 |
| Land Rover Santana corto de empresa | El corte de la calle sur | Tripo | `valdara-degrada.md` P1 |
| Cinta de balizar entre caballetes y precinto de puerta en aspa | El cordón y las casas precintadas | Blender | `valdara-degrada.md` P1 |
| Brasero de picón | Casa de Maruja | Tripo | `valdara-degrada.md` P1 |
| Coche de época abandonado con una puerta abierta | Vida interrumpida | Gratis: berlina o utilitario de PSX Style Cars | `valdara.md` n.º 15 |
| Bicicleta de paseo tirada | Alguien la dejó caer | Tripo | `valdara.md` n.º 5 |
| Farola de sodio de los 80 | La luz naranja que parpadea | Tripo | `valdara.md` n.º 9 |
| Farola de camino (sendero de la torre) | Las luces del sendero | Tripo | `RELEVO.md` n.º 1 |
| Bombilla colgante, interruptor, cuadro eléctrico, aplique | El apagón y la luz cálida que frena a los infectados | Pack de las capturas si su licencia vale; si no, Tripo (el interruptor provisional de Blender ya está) | `RELEVO.md` n.º 6–9 |
| Butaca de escay junto a la estufa | Donde se sienta Fred | Gratis: butaca de Retro Furniture | `MODELOS_PEDIDOS.md` ASSET-005 |
| Quinqué de petróleo / vela en palmatoria | La luz cálida durante el apagón | Tripo | ASSET-009, `valdara.md` n.º 10 |
| Espejo de baño (y su sitio en la cabaña) | `noche_sola_espejo` y la vista del espejo | Pack de las capturas, o Blender | `vistas.md` |
| Tablet de cámaras | Lo que se coge en la cabina | Tripo | ASSET-001 |
| Walkie, mapa de pared, diario | Objetos de la interfaz de la primera entrega | Tripo (walkie), Blender (mapa y diario: planos con textura) | `RELEVO.md` n.º 3–5 |

## 3. Prioridad 3 — el pasado de Daniel y el detalle

Objetos pequeños del escritorio y la casa (las cartas de Sofía y los *easter eggs* de `PASADO_DANIEL.md`). Casi todos
son papel o cajas: **Blender a mano**, sin créditos.

- Lata de galletas sin tapa, libreta de campo abierta, sobre cerrado con sello, flexo, foto de la feria
  (`cabana-furgoneta.md` §5).
- Petate verde, taco de postales con goma, manual del capataz, cartilla militar, postal con chincheta, cartera, tubo
  del título, maleta a medio deshacer, despertador de cuerda (mismo sitio).
- Arcón, reloj de pared de péndulo, perchero con anorak de guarda (`MODELOS_PEDIDOS.md` 006, 008, 010; el reloj de
  pie de Retro Furniture y el perchero del pack de las capturas pueden servir).
- Retrete exterior, palanganero, palomilla de acometida (`RELEVO.md` n.º 11–13: aún sin sitio en la escena).
- Pueblo: esquelas y bando (texturas), espejo tapado con sábana, macetas muertas, barra de bar, velador, fuente,
  campana, placa del dispensario, valla militar, camión militar con lona, colchón de lana, surtidor de manivela,
  Montesa, poste del coche de línea, jaula con canario, maleta de cartón (`valdara.md` §6 y `valdara-degrada.md`).

## 4. Ya hay en el proyecto y no hace falta pedir

- `INT_Armario-ARMARIO DE MADERA RURAL` (abierto y cerrado) en `Assets/Models/Interiors/`: cubre el **armario ropero**
  (ASSET-004) salvo la luna del espejo. Que Josemi decida si vale.
- `PROP_Radio_Analogica_01`, `PROP_Monitor_CRT_01`, `OBJ_Linterna`, `PROP_Radar_Parasitos_01` en `Optimized/`.
- El calendario colgado (`Prop_calendar`, `vistas2.md`).
- Personajes: solo hace falta modelo para **Fred** (ya está) y el **infectado**. Los demás salen en imágenes 2D.

## 5. Si se quiere ahorrar créditos de Tripo

El estudio de Claude tiene el MCP de Blender y la skill `blender-game-skills` (modelo a partir de imágenes de
referencia, todo con código, sin pago). Propuesta: hacer en Blender todo el bloque 3 y los objetos de papel y cinta
del 2, y gastar Tripo solo en lo orgánico o muy de época (infectado, Avia, Santana, perro, ropa tendida, bicicleta,
emisora, radiocasete).
