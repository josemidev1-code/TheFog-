# El vídeo de la tele con Higgsfield (9/12/2026)

Prompts listos para copiar en Higgsfield, el plan de tomas y cómo montarlo. Lo genera Josemi (nosotros no tenemos
acceso a Higgsfield) y luego se mete en Unity sin tocar código.

## 0. Qué hay que hacer y en qué orden

| Prioridad | Qué | Dónde va | ¿Hace falta código? |
|---|---|---|---|
| **1** | **El informativo del prólogo** (miércoles 11, noche): 65,1 s, 11 tomas, la voz del locutor | `Assets/StreamingAssets/Video/noticia_valdara.mp4` | **No.** El hueco ya existe (`VideoHueco.cs`): si el archivo está, la tele lo reproduce; si no, rótulos y subtítulos |
| 2 | Las fotos fijas de la tele de cada día (telediario, concurso, película…), unas 12 | `Assets/Resources/Retratos/tele_*.png`, 960 × 540 | **No.** `Vistas/tele.json` ya las busca por nombre |
| 3 | Vídeos cortos en bucle para esos programas (en vez de fotos) | — | **Sí**: hoy las vistas de la tele son imágenes. Se deja para después de probar la 1 |

Empieza por la 1: es la única que se ve en la primera entrega y ya está todo preparado para recibirla.

## 1. Reglas para todo lo que salga en la tele

- **Sin texto, sin logotipos, sin marcas.** El juego ya pinta encima «CADENA REGIONAL», los rótulos (FERIA DE SAN
  MARTÍN, VALDARA, EL TIEMPO…) y los subtítulos. Si el vídeo trae letras, se pisan con las del juego y se nota la IA.
  La cadena es inventada: nada que recuerde a TVE ni a ninguna cadena real (canon: nombres de programas inventados,
  sin presentadores reales).
- **1987, España rural, tele de provincias pobre.** Plató pequeño, madera, luz de tungsteno, corbata ancha, papeles.
- **Mal rollo por estética, no por sustos** (`CALIDAD.md` §3). El informativo es normal; lo inquietante son detalles
  casi bien: el locutor tiene la corbata torcida siempre hacia el mismo lado (lo dice `tele_dia`), en la mina las
  luces están encendidas y no hay nadie, la niebla del mapa del tiempo está justo encima del valle.
- **Formato:** el juego lo enseña en 4:3 a 320 × 240. Genera en 16:9 (o 4:3 si el modelo lo ofrece) con el sujeto
  **en el centro**: el guion de montaje recorta los lados.
- **Sonido:** apaga el audio de Higgsfield o da igual; el montaje lo quita. La voz sale de ElevenLabs
  (`VOCES_ELEVENLABS.md`, apartado 1) y la sintonía de Suno.

### Bloque de estilo (pégalo al final de cada prompt de vídeo)

```
1987 Spanish provincial TV news broadcast, recorded off-air onto a worn VHS tape, 4:3 composition centered,
soft focus, analog video noise, chroma bleed, slight tracking wobble, desaturated colors, warm tungsten light,
low resolution, static or slow camera, no text, no letters, no logos, no captions, no watermark
```

### Prompt negativo (si el modelo lo admite)

```
text, letters, subtitles, captions, logos, watermark, channel bug, modern clothing, smartphone, flat screen,
LED lights, 4K sharpness, widescreen graphics, cartoon, CGI look, gore, blood
```

## 2. El informativo del prólogo, toma a toma

Los tiempos salen del código (`BosqueJuegoFases.cs`: 3,6 s de cabecera y luego, por cada frase de
`BosqueGuion.Noticia`, su duración + 0,35 s). **No se pueden mover** sin cambiar el código: el guion de montaje los
respeta solo. Genera cada toma un poco más larga (5 o 10 s) y él la corta.

| Toma | Tramo | Dura | Qué se ve | Qué dice el locutor (frase) |
|---|---|---|---|---|
| T01 | 0,00 – 3,60 | 3,60 | Cabecera abstracta | — (sintonía) |
| T02 | 3,60 – 8,95 | 5,35 | Locutor, plano medio | L01 «Buenas noches. Cadena Regional, última edición del informativo.» |
| T03 | 8,95 – 15,80 | 6,85 | Feria de ganado | L02 «La feria de ganado de San Martín ha cerrado hoy con más de mil reses vendidas.» |
| T04 | 15,80 – 22,15 | 6,35 | Ganaderos y terneros | L03 «Los ganaderos se quejan del precio: el ternero se pagó peor que hace un año.» |
| T05 | 22,15 – 29,00 | 6,85 | Coche de línea en la sierra | L04 «El coche de línea de la sierra cambia de horario el lunes. Saldrá a las siete.» |
| T06 | 29,00 – 35,85 | 6,85 | Locutor, más cerca, serio | L05 «Última hora. Esta tarde se ha registrado una explosión en la mina de Valdara.» |
| T07 | 35,85 – 42,20 | 6,35 | La mina de noche | L06 «Se investigan las causas. Por el momento no hay más datos oficiales.» |
| T08 | 42,20 – 49,05 | 6,85 | El camino cortado | L07 «La mina queda cerrada temporalmente y el acceso, cortado hasta nuevo aviso.» |
| T09 | 49,05 – 54,90 | 5,85 | Mapa del tiempo | L08 «El tiempo. Nieblas densas en los valles a partir de la medianoche.» |
| T10 | 54,90 – 60,75 | 5,85 | Carretera de montaña con niebla | L09 «Se recomienda no circular de madrugada por las carreteras de montaña.» |
| T11 | 60,75 – 65,10 | 4,35 | Locutor, despedida | L10 «Es todo por hoy. Que tengan ustedes buenas noches.» |

Con 65,10 s el juego para el vídeo y pone la nieve de «Despedida y cierre».

### Paso 1 · La foto del locutor (imagen, no vídeo)

Para que sea el mismo hombre en las tres tomas, primero se hace **una imagen** y luego se anima tres veces desde ella
(imagen a vídeo). Guárdala como `locutor_ref.png`.

```
Photo still from a 1987 Spanish regional TV news studio. A Spanish newsreader in his fifties sits at a plain
wooden desk, medium shot, facing the camera. Thinning combed-back dark hair, heavy-framed glasses, brown suit
slightly too big, wide brown tie knotted crooked to his left, a few typed sheets of paper in his hands.
Behind him, dark wood paneling and a blurred, out-of-focus regional map pinned to a board. Warm tungsten key
light, dim background, small cheap studio. Captured from a CRT on worn VHS: soft, desaturated, analog noise,
4:3 composition centered. No text, no logos.
```

### Paso 2 · Las tomas (vídeo)

Cada bloque es el prompt completo de una toma; pégale el bloque de estilo al final.

**T01 · Cabecera** (texto a vídeo, 5 s)
```
Abstract 1980s TV news opening ident: a slowly rotating low-poly metallic globe made of thin lines over a deep
blue gradient background, simple video-synth light streaks sweeping across, cheap analog broadcast graphics.
```

**T02 · Locutor, «Buenas noches»** (imagen a vídeo desde `locutor_ref.png`, 5–10 s)
```
The newsreader looks up from his papers to the camera and starts speaking calmly, small natural head movements,
blinks, lowers the papers onto the desk. Static camera, medium shot.
```

**T03 · Feria de ganado** (texto a vídeo, 10 s)
```
Late-afternoon cattle fair in a muddy fairground of a small mountain town in northern Spain, overcast November
sky. Brown and black cows tied to iron rails, farmers in flat caps and dark wool jackets holding wooden walking
sticks, breath steaming in the cold. Handheld news camera slowly panning left to right at shoulder height.
```

**T04 · Ganaderos y terneros** (texto a vídeo, 10 s)
```
Close shot inside a wooden cattle pen at a rural livestock fair: a young brown calf pressed against the boards,
two old farmers in berets arguing quietly beside it, one shaking his head, hands in jacket pockets. Grey
daylight, mud, straw. Handheld camera, slight zoom in.
```

**T05 · Coche de línea** (texto a vídeo, 10 s)
```
An old 1970s Spanish intercity coach bus, two-tone cream and faded green, no lettering, driving slowly up a
narrow winding mountain road at dawn, bare oak trees, stone walls, low clouds over the hills. Long static shot
from the roadside, the bus approaches and passes.
```

**T06 · Locutor, «Última hora»** (imagen a vídeo desde `locutor_ref.png`, 10 s)
```
Slow push-in on the newsreader. He takes a new sheet handed from off-screen, reads it, his face becomes serious
and he speaks to camera without smiling. The crooked tie stays the same. Static then slow zoom.
```

**T07 · La mina de noche** (texto a vídeo, 10 s)
```
Night, the entrance of an old lead mine in a mountainside in rural Spain: a stone portal with rusted iron
gates, a small brick building beside it, two floodlights on poles lighting thin grey smoke drifting out of the
tunnel mouth. Wet ground, puddles reflecting the lights. Nobody in sight. Handheld news camera from a distance
behind a fence, slightly unsteady, slow zoom towards the tunnel.
```

**T08 · El camino cortado** (texto a vídeo, 10 s)
```
Night, a dirt road leading up to a mine, blocked by a red-and-white striped metal barrier. Behind it, a white
1980s off-road vehicle with no markings, headlights on, engine running, exhaust in the cold air. A low yellowish
mist starts to creep across the road at ankle height. A man in a dark coat stands with his back to the camera
beside the vehicle, completely still. Static camera.
```

**T09 · El tiempo** (texto a vídeo, 10 s)
```
1980s TV weather segment: a hand-painted map of a mountainous Spanish province on a board, no names or letters,
with simple magnetic weather symbols: grey cloud shapes and wavy fog-line symbols clustered over one narrow
valley. A man's hand in a suit sleeve slowly places one more fog symbol on the same valley. Static frontal shot,
studio light.
```

**T10 · Carretera con niebla** (texto a vídeo, 10 s)
```
Night, a narrow mountain road with a rusty guardrail, thick dirty grey-yellow fog, the headlights of a single
car crawling around a bend and almost disappearing into the fog. Seen from a high roadside position, static
camera, long exposure feeling.
```

**T11 · Locutor, despedida** (imagen a vídeo desde `locutor_ref.png`, 5 s)
```
The newsreader says goodnight to the camera with a small nod, then taps his papers together on the desk and
looks down. Static medium shot, the studio lights dim slightly at the end.
```

### Paso 3 · Que se le muevan los labios

Las tomas del locutor son T02, T06 y T11 (unos 16,5 s en total). Dos maneras:

1. **Con sincronización de labios:** genera primero las frases L01, L05 y L10 en ElevenLabs y pásalas, con su toma,
   por la herramienta de lipsync de Higgsfield. Recorta cada audio a la duración de su tramo antes de subirlo.
2. **Sin ella:** a 320 × 240 y con ruido de VHS apenas se nota; vale que hable sin coincidir del todo. Si canta,
   regenera la toma con «he reads from the paper, face partly lowered» para que se le vea menos la boca.

### Paso 4 · Montarlo

Pon en una carpeta, con estos nombres exactos:

- `T01.mp4` … `T11.mp4` (las tomas)
- `L01.mp3` … `L10.mp3` (las frases del locutor, de `VOCES_ELEVENLABS.md`)
- `sintonia.mp3` (opcional: 3,5 s de sintonía de informativo de los 80 hecha con Suno)

Y lanza, con Git Bash en Windows o cualquier terminal con ffmpeg:

```
bash tools/medios/montar_informativo.sh "C:/ruta/a/la/carpeta" noticia_valdara.mp4
```

El guion corta cada toma a su tramo (si una se queda corta, congela el último fotograma y avisa), la pasa a 4:3 y
320 × 240, le pone el aspecto de VHS grabado de la tele (color lavado, ruido, sangrado de color), coloca cada frase al
principio de su tramo y saca un MP4 H.264 + AAC de 65,1 s. **Avisa si una frase dura más que su subtítulo**: hay que
regenerarla un poco más rápida (en ElevenLabs, velocidad 1,05–1,1) o recortarle el silencio del final.

Copia el resultado a `Assets/StreamingAssets/Video/noticia_valdara.mp4` y prueba en Unity (ver
`docs/hilos/medios.md`, apartado 4).

¿Prefieres montarlo a mano (CapCut, DaVinci Resolve)? Respeta los tramos de la tabla al milisegundo y exporta en 4:3.

## 3. Las fotos de la tele de cada día (prioridad 2)

`Vistas/tele.json` enseña una imagen fija por programa y hora, con la noticia escrita encima como rótulo. Las busca
en `Assets/Resources/Retratos/<id>.png`, **960 × 540**. Se generan como **imagen** en Higgsfield (no vídeo). Mismas
reglas: sin texto, sin logotipos, sin personajes reales. Encuadra la imagen de la tele «a pantalla completa» (lo que
emite el canal), no el televisor: el juego ya pone el cristal curvo y las rayas.

Bloque de estilo para imágenes:
```
frame grab from a 1987 Spanish TV broadcast seen on a CRT, soft, desaturated, analog noise, scanlines,
16:9 frame with the subject centered, no text, no logos, no captions
```

| Id (nombre del PNG) | Cuándo sale | Prompt (+ bloque de estilo) |
|---|---|---|
| `tele_primera_telediario` | Mañana, la Primera | `The same newsreader at his wooden desk in the morning edition, paler light, a coffee cup at the edge of the desk, papers in hand, tie crooked to the left.` (usa `locutor_ref.png` como referencia) |
| `tele_primera_noche` | Noche, la Primera | `The same newsreader at night, darker studio, a single warm key light, he looks tired, a pinned regional map blurred behind him.` |
| `tele_primera_deportes` | Sábado por la mañana | `Muddy provincial football pitch in light rain, a few spectators under umbrellas behind a low wall, players in plain kits without badges or numbers, wide shot from the stand.` |
| `tele_primera_concurso` | Día, la Primera | `Cheap 1980s TV quiz show set: three contestants behind plywood desks with round buzzer lights, a host seen from behind, sparse audience, garish orange and brown set, no text on any panel.` |
| `tele_primera_dibujos` | Tarde, la Primera | `Generic simple 1980s hand-drawn cartoon frame: a small round animal character walking through a flat painted forest, limited animation look, faded cel colors. No recognizable character.` |
| `tele_segunda_documental` | Día, la Segunda | `Nature documentary shot: a flock of sheep crossing a high mountain pass in northern Spain, a lone shepherd with a dog far away, low clouds over grey rocks.` |
| `tele_segunda_ingles` | Tarde, la Segunda | `1980s distance-learning English lesson: a teacher in a cardigan beside a blank blackboard pointing at a drawing of a house, plain studio. No writing on the board.` |
| `tele_segunda_pelicula` | Noche, la Segunda | `Black and white 1940s melodrama film still: a woman in a dark coat standing at the end of a long corridor of an old house, looking back at the camera, deep shadows.` |
| `tele_segunda_pelicula_1`, `_2`, `_3`… (una por día, `{dia}` en `tele.json`) | La misma película, una noche cada una | Mismo prompt que `tele_segunda_pelicula`, la misma mujer, y cada noche **un paso más cerca de la cámara**: el primer día al fondo del pasillo, luego a mitad, luego cerca, y al final su cara llenando el plano, sin expresión. (La película «que avanza cada noche» del guion; que se acerque es nuestra propuesta, que la apruebe Josemi) |
| `tele_carta` | Madrugada, a deshora | `Invented TV test card: a circle divided into grey scale steps over vertical color bars and a fine grid, a simple drawn clock face at the center stopped at 4:17, no letters, no channel names.` (Inventada: no copiar la carta de ajuste de ninguna cadena real) |
| `tele_fin` | Fin de la emisión | `Night shot of a flag-less concrete transmitter mast on a mountain top against a dark sky, slow red lights, a little snow of video noise.` |

`tele_nieve` y `tele_apagada` no hacen falta de Higgsfield: la nieve la pinta el juego, y la tele apagada es mejor
sacarla de una captura del propio juego (el cristal negro reflejando la cocina).

## 4. Si se quiere vídeo también en los programas de cada día (prioridad 3)

Se puede: tomas de 5–10 s en bucle con los mismos prompts de arriba (concurso, documental, película…), y el
telediario de cada mañana con el locutor diciendo la noticia del día (los textos están en
`VOCES_ELEVENLABS.md`, apartado 2). Pero hoy la tele de las vistas solo enseña imágenes: hay que añadir al hilo
`vistas` un reproductor de vídeo como el de `VideoHueco`. Se decide después de ver el del prólogo en el juego.
