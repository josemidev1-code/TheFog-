# La conversación con Fred — borrador para que Josemi lo corrija

**Redactado por Claude el 27/11/2026.** Josemi decidió que el texto lo escribe Claude y él lo corrige.
Corrige aquí encima (tacha, cambia, añade): cada frase lleva el nombre con el que está guardada en
`Assets/Scripts/Entorno/BosqueGuion.cs`, que es donde vive el texto del juego.

**Estado: texto y estructura propuestos; nada de esto está aprobado.** Está programado tal cual (27/11) y compila,
pero **no se ha visto en Play**. Cambiar una frase es cambiarla en `BosqueGuion.cs` (apartado «La conversación con
Fred») y volver a compilar; no hay que tocar nada más.

## De dónde sale

De Twine (`Documents\Twine\Stories\THE FOG _ Playthrough de decisiones.html`, fuera del repositorio) solo hay:

- una frase de Fred: «¿Todavía le quitas la corteza al pan?»;
- el recuerdo de Daniel: «Al salir del colegio esperaba en su casa hasta que venían a buscarme. Me hacía bocadillos
  de chocolate»;
- las tres decisiones con su línea de diario (transcritas al final de este documento).

Todo lo demás es nuevo. He procurado que Fred hable poco, cansado y con cautela (su ficha), que tutee a Daniel y
que Daniel le trate de usted. Fred **miente**: dice que viene del pueblo y baja por la pista de la mina. Daniel solo
puede señalárselo si reportó con la tablet a quien estaba parado en la pista.

## Cómo se juega

1. Fred da dos golpes y espera en el porche (ya está hecho). La puerta está cerrada por dentro.
2. Daniel va a la puerta y pulsa **E**: empieza la conversación, **con la puerta cerrada**. Daniel puede mirar, no
   andar. El rótulo del que habla es «UN HOMBRE» hasta que se da a conocer; después, «FRED». Encima de la caja,
   «AL OTRO LADO DE LA PUERTA».
3. La **apertura** es fija (seis frases). Después sale la lista de opciones: dos preguntas, que se gastan al
   usarlas, y las tres decisiones, que están siempre. Se elige con **W/S** y **E** (o con **1–5**). Mientras hablan,
   **E pasa a la frase siguiente** sin esperar.
4. La decisión cierra la conversación, pasa lo que le toca, Daniel lo apunta en el diario y la entrega termina con
   una tarjeta distinta según lo decidido.
5. **Si Daniel no va a la puerta**, Fred vuelve a llamar a los 40 segundos y, 40 segundos después, se marcha. Cuenta
   como no abrir (en Twine: «Fred se marcha»).

## El texto

### Apertura (siempre)

| Quién | Frase | Nombre en el guion |
|---|---|---|
| DANIEL | ¿Quién es? | `FredApertura[0]` |
| UN HOMBRE | Abre, anda. Que vengo helado. | `FredApertura[1]` |
| DANIEL | Dígame quién es. | `FredApertura[2]` |
| UN HOMBRE | ¿Todavía le quitas la corteza al pan? | `FredApertura[3]` |
| *(Daniel piensa)* | Bocadillos de chocolate. Al salir del colegio esperaba en su casa hasta que venían a buscarme. | `FredRecuerdo` |
| DANIEL | ¿Fred? | `FredApertura[4]` |
| FRED | El mismo. Con catorce años más encima. | `FredApertura[5]` |

### Las opciones

| # | Lo que se lee en la lista | Cuándo sale |
|---|---|---|
| 1 | «¿De dónde viene a estas horas?» | hasta que se pregunta |
| 2 | «Había alguien en la pista de la mina. ¿Era usted?» | solo si Daniel reportó a la figura con la tablet; hasta que se pregunta |
| 3 | Abrirle la puerta | siempre |
| 4 | Pasarle una manta sin abrir | siempre |
| 5 | No abrir | siempre |

### Pregunta 1 — «¿De dónde viene a estas horas?» (`FredDeDonde`)

| Quién | Frase |
|---|---|
| DANIEL | ¿De dónde viene a estas horas? |
| FRED | Del pueblo. Abajo está todo a oscuras. |
| DANIEL | El camino de Valdara está cerrado. No se ve ni el firme. |
| FRED | Yo me lo sé de memoria. |

### Pregunta 2 — la pista de la mina (`FredLaPista`; solo si se reportó la figura)

| Quién | Frase |
|---|---|
| DANIEL | Hace un rato había alguien parado en la pista de la mina. ¿Era usted? |
| FRED | Con esta niebla, cualquier pino parece un hombre. |
| DANIEL | Descargaba el peso en una pierna. |
| FRED | La rodilla. De eso no tengo yo la culpa. |
| *(Daniel piensa)* | No me ha dicho que no. |

### Decisión A — Abrirle la puerta (`FredAbrirFuera` y `FredAbrirDentro`; en Twine, «acogido»)

Daniel descorre el cerrojo. Fred, que ahora llama plantado delante de la hoja, **da unos pasos atrás** (la puerta abre
hacia fuera) y la puerta se abre: es la primera vez que se le ve de cerca, y la vista de Daniel se vuelve hacia él.
Un fundido corto y Fred está dentro, **de pie junto a la estufa** (no hay animación de sentarse), con la puerta otra
vez cerrada.

| Quién | Frase |
|---|---|
| DANIEL | Espere. Ya abro. |
| FRED | Gracias, Daniel. |
| *(fundido; Fred, junto a la estufa)* | |
| DANIEL | Siéntese. Ahí tiene la silla. |
| FRED | Ahora. Deja que entre en calor. |
| DANIEL | ¿Qué ha pasado en la mina? |
| *(Daniel piensa)* | Mira el mapa antes de contestar. |
| FRED | No he subido por el camino del pueblo. He venido por el de servicio. |
| FRED | Trae ese mapa. Por aquí hay un atajo. No sale en ningún plano. |
| FRED | Si cortan la carretera, búscame cerca del control. |

Queda una **anotación nueva en el mapa** de Daniel: «atajo de Fred».

### Decisión B — Pasarle una manta sin abrir (`FredMantaAntes` y `FredMantaDespues`; en Twine, «manta»)

No hay modelo de manta ni forma de pasarla con la hoja cerrada: Daniel se la da **por la ventana**, y se resuelve
con un fundido corto y el sonido de la ventana. Luego Fred tarda en irse y se le oye alejarse: se va **por el camino
de Valdara** (pasa por delante de la cámara del camino: quien abra la tablet lo ve perderse en la niebla).

| Quién | Frase |
|---|---|
| DANIEL | No le voy a abrir, Fred. Esta noche no. |
| DANIEL | Espere ahí. Le paso una manta por la ventana. |
| *(fundido; la ventana)* | |
| FRED | Se agradece. |
| FRED | Si ves a Salcedo, dile que voy hacia la carretera. |
| *(Daniel piensa, mientras se alejan los pasos)* | Tarda en irse. Me quedo oyendo sus pasos. |

### Decisión C — No abrir (`FredNoAbrir`; en Twine, «rechazado»)

Fred vuelve a llamar una vez y Daniel ya puede andar. Sale la misión «Prueba la radio» (solo da estática). En
cuanto Daniel se aparta de la puerta o prueba la radio, Fred se marcha por el camino de Valdara.

| Quién | Frase |
|---|---|
| DANIEL | No puedo abrirle, Fred. Lo siento. |
| FRED | Ya. |
| *(Fred vuelve a dar dos golpes)* | |
| *(Daniel piensa)* | Vuelve a llamar. La radio: a ver si contesta Salcedo. |
| *(Daniel piensa, cuando Fred ya se ha ido)* | El porche está vacío. No sé por dónde ha tirado. |

### Si Daniel no va a la puerta (`FredSinContestar1`, `FredSinContestar2`)

| Cuándo | Daniel piensa |
|---|---|
| A los 40 s, Fred vuelve a dar dos golpes | Otra vez. No se va. |
| A los 40 s más, se marcha | Pasos. Se va. |
| Cuando ya no se le oye | El porche está vacío. No sé por dónde ha tirado. |

## El diario

Una entrada nueva, **«Jueves, 12 de noviembre. La puerta»**, que se compone con lo que haya pasado:

- **Principio** (si se habló con él): «Han llamado a la puerta del cuartel. Dos golpes. Era Fred. Al salir del
  colegio esperaba en su casa hasta que venían a buscarme. Me hacía bocadillos de chocolate.»
- **Si le preguntó de dónde venía:** «Dice que viene del pueblo, por el camino de Valdara. Con esta niebla.»
- **Si le preguntó por la pista:** «Le pregunté si era él quien estaba en la pista de la mina. No me dijo que no.»
- **A, abrir:** «Le he dado la silla. Cuando le pregunté por la mina, miró el mapa antes de responder. Ha dibujado
  un atajo en el reverso. Si cortan la carretera, que lo busque cerca del control.»
- **B, manta:** «Le he pasado la manta. Me he quedado un rato delante de la puerta. Si veo a Salcedo, que le diga
  que va hacia la carretera.»
- **C, no abrir:** «No le he abierto. He vuelto al porche tarde. No sé por dónde ha tirado.»
- **Sin contestar** (entrada entera): «Han llamado a la puerta del cuartel. Dos golpes, y al rato otros dos. No he
  abierto ni he preguntado quién era. He vuelto al porche tarde. No sé por dónde ha tirado.»

## Las tarjetas del final

Todas empiezan por «Jueves, 12 de noviembre de 1987 · *hora*».

- **A:** «Fred se calienta las manos en la estufa. En el reverso del mapa hay un atajo que no sale en ningún plano.»
- **B:** «Fred se ha ido hacia la carretera con la manta. Sus pasos han tardado en dejar de oírse.»
- **C y sin contestar:** «El porche está vacío. Nadie sabe por dónde ha tirado.»

## Lo que he decidido yo y puedes cambiar

1. **La apertura es fija.** En las notas anteriores «¿Quién es?» era una pregunta opcional; la he hecho obligatoria
   para que la frase del pan (la única que escribiste tú) salga en todas las partidas.
2. **Fred entra con un fundido**, no andando: se le ve apartarse y la puerta abrirse, pero cruzar el vano con Daniel
   delante, sin haberlo podido ver en Play, es fácil que salga mal. Si prefieres verle entrar, se hace después.
3. **Fred se queda de pie junto a la estufa.** Sentarse pide una animación nueva en Blender.
4. **La manta va por la ventana y con fundido.** Si haces el modelo de la manta, se puede enseñar.
5. **La entrega acaba tras la decisión**, con su tarjeta. No se sigue jugando.
6. **Fred no tiene voz** (solo subtítulos, como Daniel): las voces están apagadas por decisión tuya del 20/11.
7. He dejado fuera una frase que me gustaba para la decisión C, por si la quieres: Fred, tras el «Ya»: «Tu abuelo
   me habría abierto.»

## Lo que dice Twine (transcrito tal cual, para que quede en el repositorio)

- **Fred llama:** «Desde la torre has visto a alguien salir del sendero de la mina. Cuando bajas, Fred llama a la
  puerta del pequeño cuartel. Dice que viene del pueblo. Trae barro en los bajos y, antes de que le preguntes por el
  camino, te dice: «¿Todavía le quitas la corteza al pan?». Diario de Daniel. «Al salir del colegio esperaba en su
  casa hasta que venían a buscarme. Me hacía bocadillos de chocolate».» Opciones: «Abrir y ofrecerle la silla junto a
  la estufa», «Pasarle una manta y mantener la puerta cerrada», «Cerrar la puerta y regresar a la radio».
- **Fred dentro** (`$fred = "acogido"`): «Fred reconoce que venía por el camino de servicio y dibuja un atajo en el
  reverso del mapa. Te dice que, si se corta la carretera, lo busques cerca del control. Diario. «Le he dado la
  silla. Cuando le pregunté por la mina, miró el mapa antes de responder».»
- **Fred fuera** (`$fred = "manta"`): «Fred acepta la manta. «Si ves a Salcedo, dile que voy hacia la carretera».
  Tarda un rato en irse. Te quedas oyendo sus pasos. Diario. «Le he pasado la manta. Me he quedado un rato delante de
  la puerta».»
- **Fred se marcha** (`$fred = "rechazado"`): «Fred vuelve a llamar una vez. Cuando regresas de la radio, el porche
  está vacío. Diario. «He vuelto al porche tarde. No sé por dónde ha tirado».»
