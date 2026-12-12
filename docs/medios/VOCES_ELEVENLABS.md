# Las voces con ElevenLabs (9/12/2026)

Guiones listos para pegar en ElevenLabs, con la voz de cada personaje y las indicaciones de interpretación. **Todos los
textos salen del guion y del código** (`BosqueGuion.cs`, las cartas de `Assets/Resources/Cartas/`,
`docs/hilos/finales.md`, `CARTAS_SOFIA.md`): aquí no se inventa ninguna frase. Donde falta texto, se dice.

## 0. Qué se pone voz y qué no

El juego cuenta las conversaciones **con texto sobre una imagen 2D fija** (decisión de Josemi, `IMAGENES.md`), como
*No, I'm Not a Human* y *MOLDRISE*. Por eso lo que gana más con ElevenLabs son las **voces grabadas dentro del mundo**:
lo que sale por la tele, la radio, la emisora y las cintas. Ahí una voz de verdad es lo que da miedo, y el jugador no
espera leerla.

| Bloque | Qué | ¿Entra solo? |
|---|---|---|
| **A** | **Locutor del informativo del prólogo** (10 frases) | **Sí**: va dentro del vídeo (`VIDEO_TELE_HIGGSFIELD.md`) |
| **B** | **La voz de Vértice** por el canal 5 | Falta engancharla: hoy suena `voz_intrusa_bucle`, sin palabras |
| **C** | **Las cintas del abuelo** (4 versiones) y su voz en la radio | Falta engancharla en el final |
| **D** | Sofía en la casete (6 s) y Daniel en su cinta del final | Falta engancharla |
| **E** | Telediario de cada mañana y parte de radio | Falta engancharla en la vista de la tele y la carta del parte |
| **F** | Fred, Salcedo y el relevo en el prólogo (diálogo) | **Descartado** (Josemi, 9/12/2026: solo voces del mundo). Ver apartado 7 |

Lo que no se hace con ElevenLabs: **efectos de sonido** (clics, soplido de cinta, estática, carraspeos sueltos sin
frase). La norma 10 de `CLAUDE.md` pide grabaciones reales CC0. Los carraspeos y pausas que van *dentro* de una frase sí
los hace la voz.

## 1. Cómo generarlas

- **Modelo:** Eleven v3 (el más expresivo; entiende las etiquetas entre corchetes como `[pause]` o `[clears throat]`).
  Si alguna frase sale teatral, prueba la misma con Multilingual v2, que es más plano.
- **Voces:** créalas con **Voice Design** pegando la descripción de cada personaje (en inglés, que lo entiende mejor) y
  guarda la que convenza con el nombre del personaje. Usa siempre la misma para todas sus frases.
- **Ajustes de partida:** estabilidad alta (60–75 %) para locutor y la voz de Vértice (tienen que sonar iguales cada
  vez); media (40–50 %) para el abuelo, Sofía y Daniel. Velocidad 1,0; el locutor, 1,05 si no cabe en su tramo.
- **Una frase por archivo.** Exporta en WAV (o MP3 de 192 kbps si tu plan no da WAV). Nombres exactos de la tabla.
- **Sin efecto de radio.** Exporta la voz limpia: el filtro de emisora o de tele se le pone después (apartado 8), así
  se puede reutilizar.
- **Licencia:** para un juego que se va a vender hace falta un plan de pago de ElevenLabs (el gratuito no da uso
  comercial). Compruébalo en su página de precios antes de generar lo definitivo.
- **Pronunciación:** «Valdara» = val-DA-ra. «03» se lee «cero tres». «Vértice» con acento en la ve.

## 2. Bloque A · El locutor (Cadena Regional)

**Voice Design:**
```
Male Spanish TV newsreader from 1987, about 55 years old, Castilian Spanish accent from northern Spain.
Deep, slightly nasal broadcast voice, formal and measured, reads from paper with no emotion,
a provincial TV station, close microphone, calm and tired.
```

**Prólogo** (miércoles 11, noche). Va en el vídeo; cada frase tiene que caber en su tiempo máximo. Si se pasa, el guion
de montaje avisa.

| Archivo | Máx. | Texto | Indicación |
|---|---|---|---|
| `L01` | 5,0 s | Buenas noches. Cadena Regional, última edición del informativo. | Rutina, sin sonrisa |
| `L02` | 6,5 s | La feria de ganado de San Martín ha cerrado hoy con más de mil reses vendidas. | Plano |
| `L03` | 6,0 s | Los ganaderos se quejan del precio: el ternero se pagó peor que hace un año. | Plano |
| `L04` | 6,5 s | El coche de línea de la sierra cambia de horario el lunes. Saldrá a las siete. | Plano |
| `L05` | 6,5 s | Última hora. [pause] Esta tarde se ha registrado una explosión en la mina de Valdara. | Leyendo un papel que le acaban de dar; un pelo más serio |
| `L06` | 6,0 s | Se investigan las causas. Por el momento no hay más datos oficiales. | Igual de plano que lo del ternero: ahí está el mal rollo |
| `L07` | 6,5 s | La mina queda cerrada temporalmente y el acceso, cortado hasta nuevo aviso. | Plano |
| `L08` | 5,5 s | El tiempo. Nieblas densas en los valles a partir de la medianoche. | Plano |
| `L09` | 5,5 s | Se recomienda no circular de madrugada por las carreteras de montaña. | Plano |
| `L10` | 4,0 s | Es todo por hoy. Que tengan ustedes buenas noches. | Despedida de siempre |

**Bloque E · Telediario de cada mañana** (misma voz; textos de `tele_dia` y `tele_dia_resto`). Archivos para
`Assets/Resources/Audio/Voces/Tele/`.

| Archivo | Día | Texto |
|---|---|---|
| `tele_j12` | Jueves 12 | Explosión controlada en la antigua mina de plomo de Valdara, sin heridos. Una avería en la línea deja sin luz la comarca. |
| `tele_v13` | Viernes 13 | Normalidad en Valdara. |
| `tele_j12_ganado` | Jueves · caso ganado | Aparecen muertas once ovejas en el paraje de Las Peñas, en el término de Valdara. Los servicios veterinarios lo atribuyen a un rayo. |
| `tele_j12_desaparecido` | Jueves · caso vecino | La Guardia Civil busca a un vecino de Valdara, de cincuenta y ocho años, que no ha vuelto a su domicilio desde el miércoles. Se recuerda que el monte es extenso. |
| `tele_v13_ganado` | Viernes · ganado | Se investiga un posible ataque de perros asilvestrados. |
| `tele_v13_desaparecido` | Viernes · vecino | La familia agradece que no se difundan rumores. |
| `tele_v13_nube` | Viernes · nube | Los niveles del aire en la comarca son normales. |
| `tele_s14_ganado` | Sábado · ganado | Sacrificadas por precaución las reses de tres explotaciones de la zona de Las Peñas. |
| `tele_s14_desaparecido` | Sábado · vecino | Suspendida la búsqueda en el monte de Valdara por las condiciones meteorológicas. |
| `tele_s14_nube` | Sábado · nube | Recogida rutinaria de muestras de aire en la comarca. |
| `tele_s14_pilar` | Sábado · si sacó a Pilar | Una joven ingresada en Zamora con un cuadro sin filiar. |
| `tele_s14_matias` | Sábado · si sacó a Matías | Un motorista accidentado en la nacional. |

**Faltan textos (pedidos al coordinador):** lo que dice **Varela** en la tele el viernes (el guion solo dice que repite
«incidencia» tres veces y nunca «explosión»), el hombre del tiempo del viernes y la nube del jueves (la carta solo
tiene el rótulo «Una nube tóxica, descartada», dicho por una señorita delante de un mapa: haría falta una voz de mujer
y su frase).

**Parte de radio** (`man_parte_radio`), otra voz de hombre, de radio y no de tele:
```
Male Spanish radio weather announcer, 1987, about 45, warm AM-radio voice, quick and routine, Castilian accent.
```
| Archivo | Texto |
|---|---|
| `radio_parte` | Cielos despejados en toda la provincia de León. Heladas débiles. |

## 3. Bloque B · La voz de Vértice (canal 5)

El personaje que más miedo tiene que dar sin levantar la voz. `CALIDAD.md`: «frases de protocolo, sin indicativo,
demasiado tranquila». Las cartas: «tranquila como quien lee la lista de la compra», «la misma respiración en el mismo
sitio». **Canon: no dice nunca el nombre de Daniel**; le llama «torre» o «03».

**Voice Design:**
```
Calm middle-aged Spanish man, Castilian accent, speaking over a two-way radio in 1987. Flat, polite, unhurried,
almost gentle, like reading a shopping list; a security night-shift supervisor. Very even breathing,
no emotion at all, too calm for the situation. Close microphone, quiet.
```
Estabilidad al máximo que no suene a robot (75–85 %): tiene que repetir igual. Para «se repite igual, con la misma
respiración», **no generes dos veces**: usa el mismo archivo dos veces.

| Archivo | Carta | Texto |
|---|---|---|
| `vertice_mantenga` | `voz_canal5` | Torre. [pause] Mantenga la corriente. [pause] No interrumpan. |
| `vertice_gracias` | `voz_canal5` · contestar | Gracias, torre. |
| `vertice_turno_corte` | `voz_canal5` · «Identifíquese» | Aquí Vértice, turno de no— *(cortar en seco a mitad de «noche»)* |
| `vertice_mantenga_torre` | `voz_canal5` · después del corte | Mantenga la corriente, torre. |
| `vertice_bidones` | `voz_trato` | Torre. Hay tres bidones al pie del poste cuatro. Son suyos. La torre no puede parar. [long pause] No suba a nadie más a la torre. No hable con la municipal. |
| `vertice_abuelo` | `voz_trato` · `hablo_con_voz` | Su abuelo también mantenía la corriente. |
| `vertice_doce_min_anoche` | `voz_trato` | Anoche tuvimos doce minutos sin depresión, cero tres. [pause] No vuelva a pasar. |
| `vertice_doce_min_otra` | `voz_trato` | La otra noche tuvimos doce minutos sin depresión, cero tres. [pause] No vuelva a pasar. |
| `vertice_doce_min` | `voz_trato` · `apunto_voz` | Tuvimos doce minutos sin depresión, cero tres. No vuelva a pasar. |
| `vertice_no_contesto` | `voz_trato` · `ignoro_voz` | Anoche no contestó, torre. |
| `vertice_bien` | aceptar | Bien. |
| `vertice_turno` | preguntar por el turno | [pause] El turno de noche está en su puesto. |
| `vertice_como_quiera` | rechazar | [pause] Como quiera, torre. |
| `vertice_torre` | silencio | Torre. *(usarlo dos veces, con espera entre medias)* |
| `vertice_depresion` | «¿Qué depresión?» | [pause] La de las galerías, cero tres. La mantiene usted. |
| `vertice_su_abuelo` | D18 · apretar | Su abuelo respondió por usted. |
| `vertice_confirme` | `furgo_radio_sola` | Cero tres, confirme posición. |
| `vertice_anotado` | `furgo_radio_sola` · contestar | [pause] Recibido, cero tres. Anotado. |

**Otra voz, más joven** (D18, solo si Fred dijo el nombre de su hijo):
```
Young Spanish man, about 25, tired and scared, whispering into a radio microphone, Castilian accent.
```
| `vertice_joven_dos` | D18 · Julián | Está en la dos. *(cortar justo después)* |

**Aviso de canon:** el matiz de `voz_trato` con `bandera:hablo_con_voz` empieza con «Daniel.» y «Sabe mi nombre». Eso
choca con la conciliación del 4/12 («la voz no dice el nombre de Daniel»). Aquí se graba solo la segunda frase. Que el
coordinador decida si se corrige la carta.

El tarareo que se oye detrás en «preguntar por el turno» no es voz de ElevenLabs: es una grabación de alguien
tarareando (pendiente, apuntado en sonido).

## 4. Bloque C · El abuelo Manuel

Capataz de ventilación de la mina, unos 75 años, muerto en octubre de 1987. En las cartas: «cálida, con un siseo
propio», «su forma de decir la ese, con la lengua entre los dientes». No se disculpa: se explica. En la cinta, habla
solo en el sótano, con la estufa al lado; despacio, como quien ha pensado cada frase muchas noches.

**Voice Design:**
```
Old Spanish man, about 75, retired mine foreman from a mountain village in León, Spain. Warm, rough, tired
voice, slow and plain speech, a slight lisp on the S (tongue between the teeth). Recording himself alone at
night on a cheap cassette recorder, close to the microphone, sometimes pausing to breathe. Not dramatic.
```

Las cuatro versiones de la cinta (`docs/hilos/finales.md`, apartado 6). Lo que va entre corchetes en el guion (clic,
ruido de sala, estufa) **no se genera**: se monta encima con grabaciones reales. Genera **cada párrafo como un archivo**
(`_01`, `_02`…) y se juntan con las pausas que marca el guion: queda más natural que de una tirada.

**`abuelo_cinta_reserva`** (el principio de la cinta)
1. [clears throat] Si estás oyendo esto, es que has entrado en casa. Bien. Ya era hora.
2. No te voy a contar mucho, que tú siempre te aburrías cuando hablaba de la mina.
3. Solo una cosa. La torre no se apaga. No es por los incendios. Es por lo de debajo.
4. Si se va la luz, lo primero es el generador. Antes que avisar a nadie.
5. Lo demás está en el sótano. La llave ya la tienes.
6. *(tras una pausa larga en el montaje)* [softly] Abrígate.

**`abuelo_cinta_a`** (cara A)
1. [clears throat] Si estás oyendo esto, ya sabes lo de la galería siete. O una parte. La que se cuenta.
2. Yo era capataz de ventilación. Mi trabajo era que el aire fuera de donde estaba la gente a donde no estaba. Treinta años lo hice bien.
3. En el setenta y nueve me pidieron otra cosa: que el aire de la siete no saliera nunca. Les hice el tiro. Los extractores de la torre son míos. Los dibujé en la mesa de la cocina.
4. Funcionan. Esa es la parte que no me deja dormir: que funcionan, y que mientras funcionen nadie tiene que contar nada.
5. Grisú, puso la médica. Yo estaba delante y no dije que no.
6. No te lo cuento para que me perdones. Te lo cuento porque ahora la torre es tuya, y tienes que saber lo que estás sujetando.

**`abuelo_cinta_b`** (cara B)
1. Si has bajado al sótano, ya has visto el frasco. No lo abras. Y no lo dejes a oscuras: con la bombilla encendida está quieto.
2. Lo saqué de la siete en el ochenta y uno, en el bolsillo del mono. Sé lo que le gusta: el frío, la humedad, la gente quieta. Sé lo que no le gusta.
3. Hay una manera de limpiar las galerías. Está en el cuaderno. Hace falta corriente, dos llaves a la vez y no equivocarse de válvula.
4. Yo no lo hice. Me faltó una mano. Me faltaron otras cosas.
5. Pedí la plaza para ti. Porque no le debes nada a nadie en Valdara, y porque si te lo pedía un muerto ibas a venir.
6. *(pausa)* Has venido.

**`abuelo_cinta_b_completa`** (cara B hasta el final)
1. Si has bajado al sótano, ya has visto el frasco. No lo abras. Y no lo dejes a oscuras: con la bombilla encendida está quieto.
2. Lo saqué de la siete en el ochenta y uno, en el bolsillo del mono. Llevo seis años mirándolo. Sé lo que le gusta: el frío, la humedad, la gente quieta.
3. Con el tiro al revés y la caldera de la galería dos encendida, el aire caliente barre las galerías viejas hasta el fondo. Una noche entera. Hace falta corriente para todo, dos llaves a la vez y saber cuál es la válvula buena. Está en el cuaderno. Página cuarenta.
4. Yo no lo hice. Me faltó una mano. Me faltaron otras cosas.
5. Pedí la plaza para ti. No porque seas el mejor. Porque no le debes nada a nadie en Valdara, y porque si te lo pedía un muerto ibas a venir.
6. *(pausa)* Una cosa más, que no está en el cuaderno.
7. La pierna me duele desde agosto. La izquierda. Elena dice que es la ciática y me pone una inyección los martes. Elena sabe que no es la ciática. Y yo sé que ella lo sabe.
8. Así estamos todos aquí: sabiendo, y poniéndonos inyecciones.
9. No voy a llegar a Navidad. No te lo digo para que te dé pena. Te lo digo para que no te fíes de nada que oigas con mi voz después de octubre.
10. *(pausa larga)* [quietly] Ni de esto.

**La voz del abuelo en la radio** (`alu_voz_abuelo`, alucinación con exposición alta). La misma voz, pero «como una
cinta»: se genera una vez y se repite idéntica.

| Archivo | Texto |
|---|---|
| `abuelo_radio` | Danielito. No dejes que pare. |
| `abuelo_radio_corto` | No dejes que pare. |

La muerte `voz_abuelo` dice que esa noche el abuelo le habla «de usted» y pide cortar la corriente; **esa frase no
está escrita en el guion**. Pedida al coordinador.

## 5. Bloque D · Sofía y Daniel

**Sofía** (la ex de Daniel, unos 30 años). Seis segundos grabados sin querer al principio de una casete de música.

```
Spanish woman, about 30, Castilian accent, recording a cassette at home in 1987, slightly embarrassed and
playful, not sure if the tape is recording, close to a cheap cassette microphone.
```
| Archivo | Texto |
|---|---|
| `sofia_casete` | [hesitant] ¿Está grabando ya? Vale. [pause] Daniel: esta es para— *(cortar en seco)* |

**Daniel** (unos 35, seco, irónico consigo mismo; `CALIDAD.md`). Solo habla en voz alta en la cinta del final «la
verdad se entierra» (`docs/hilos/finales.md`), justo antes de que suene la del abuelo: dos voces, la misma frase.

```
Spanish man, about 35, Castilian accent, dry and quiet voice, a bit hoarse, tired, talking alone into a
cassette recorder in a cellar at night. Understated, no drama.
```
| Archivo | Texto |
|---|---|
| `daniel_cinta` | [clears throat] Si estás oyendo esto, es que has entrado en casa. Bien. Ya era hora. |

## 6. Orden de trabajo recomendado

1. **Locutor L01–L10** (bloque A) → con él se monta el vídeo del prólogo. Es lo único que entra sin código.
2. **La voz de Vértice** (bloque B): es el personaje que más gana con voz.
3. **El abuelo** (bloque C): el final y la alucinación de la radio.
4. Sofía y Daniel (D), y los telediarios de cada mañana y el parte (E).

Dónde dejar los archivos para que otro hilo los enganche: `Assets/Resources/Audio/Voces/<Tele|Vertice|Abuelo|Sofia|Daniel>/<archivo>.wav`
(los nombres de la tabla, sin acentos). Los del vídeo (L01–L10) no van al proyecto: solo al montaje.

## 7. Bloque F · Fred, Salcedo y el relevo (descartado)

**Decisión de Josemi (9/12/2026): solo se pone voz a lo que suena dentro del mundo** (tele, radio, emisora, cintas y
casete). Los diálogos siguen en texto sobre imagen 2D. Lo que sigue se guarda solo como referencia.

Hoy los diálogos del prólogo suenan con «voces sintetizadas sin palabras» y el texto en subtítulos
(`BosqueGuion.cs`: `FredApertura`, `FredDeDonde`, `FredLaPista`, `FredAbrir*`, `FredManta*`, `FredNoAbrir`,
`Llamada`, `WalkieRelevo`, `WalkieCabo`; unas 45 frases). Doblarlos se puede, pero cambia la decisión de diálogos
en texto, obliga a doblar a Daniel y, si se hace, debería hacerse en todo el juego (cientos de frases en las cartas).
Si Josemi lo quiere, estas son las voces:

- **Fred** — `Spanish man, about 50, former coal miner from León, rough low voice, few words, speaks through a closed door in the cold, holding back, a little out of breath.` (Frases cortas de minero, `CALIDAD.md`.)
- **Cabo Salcedo** — `Spanish local police corporal, about 40, Castilian accent, formal radio procedure voice that cracks a little under stress, over a car radio.` (Formal por radio, «cambio», se le escapa el tú cuando se asusta.)
- **El relevo** — `Spanish forest ranger, about 60, relaxed rural voice over a handheld walkie-talkie, friendly and brief.`
- **Daniel** — la de su cinta (apartado 5).

## 8. El filtro de emisora, tele y cinta (después de generar)

Si no lo hace el juego, se le pone a cada archivo con ffmpeg:

- **Emisora / walkie:** `ffmpeg -i entrada.wav -af "highpass=f=350,lowpass=f=3000,acompressor=threshold=-20dB:ratio=6,volume=1.5" salida.wav`
- **Tele:** `ffmpeg -i entrada.wav -af "highpass=f=180,lowpass=f=6500,acompressor=threshold=-18dB:ratio=3" salida.wav` (el guion de montaje del vídeo ya lo hace)
- **Cinta de casete:** `ffmpeg -i entrada.wav -af "highpass=f=120,lowpass=f=7000,vibrato=f=0.6:d=0.02" salida.wav`, y encima el soplido de cinta real (grabación CC0, no generado).
