<!-- Propuesta escrita por Claude (Fable 5.2) el 9/12/2026, hilo «historia-lore». PENDIENTE DE APROBACIÓN. No se ha tocado ningún JSON ni ningún .cs: aquí solo están los textos, listos para que el coordinador los pase al guion. -->

# THE FOG — Textos que el guion pedía y no tenía

El hilo de medios dejó apuntados cuatro textos que el guion no escribe (`docs/hilos/medios.md`, apartado 5) y un
choque de canon. Aquí están los cinco, medidos contra `CALIDAD.md`: cada línea hace dos cosas, nadie dice lo que
siente, y lo que da miedo es lo casi bien. Además, los documentos de la biblia adaptados a 1987, que la conciliación
del 4/12 dejó «sin hacer».

Los nombres de archivo siguen el formato de `VOCES_ELEVENLABS.md` para que se puedan grabar tal cual.

---

## 1. Lo que dice Varela en la tele (viernes 13, telediario de la mañana)

**Lo que ya fijaba el guion:** es la primera vez que se oye su nombre; «traje gris, voz de sala de espera»; dice
«incidencia» **tres veces** y «explosión», **ninguna**; educado, eufemismos técnicos, no levanta la voz.

**Lo que busca el texto.** Varela no miente con torpeza: dice cosas que son verdad en un sentido que el espectador no
puede entender todavía. Cada frase suena a comunicado y, cuando el jugador sepa más, resulta que lo estaba diciendo
todo. Es el personaje que se presenta dando la clave del juego por la tele, a las ocho de la mañana, delante de
todo el mundo.

### El texto

Da paso el locutor de siempre (la misma voz del prólogo), sin la palabra «incidencia», para que la cuenta de tres
sea solo de Varela:

| Archivo | Máx. | Quién | Texto | Indicación |
|---|---|---|---|---|
| `tele_v13` (sustituye al actual) | 7,0 s | Locutor | Normalidad en Valdara. Sobre lo ocurrido el miércoles en la mina ha hablado esta mañana el director técnico de la empresa, don Arturo Varela. | Plano, de trámite |
| `varela_tele_01` | 7,5 s | Varela | Buenos días. Quiero trasladar tranquilidad a los vecinos. Lo del miércoles fue una incidencia en una galería que lleva años fuera de servicio. | Amable, sin prisa. Como quien explica una factura |
| `varela_tele_02` | 5,0 s | Varela | No hay que lamentar heridos. El personal del turno de noche se encuentra en su puesto. | Igual de plano. No hace pausa antes de «en su puesto» |
| `varela_tele_03` | 6,0 s | Varela | La incidencia está localizada, y los trabajos de ventilación siguen su curso normal. | «Ventilación» dicho como «mantenimiento»: sin peso |
| `varela_tele_04` | 8,0 s | Varela | El corte de luz es ajeno a la empresa. Aun así, hemos puesto medios para que las instalaciones esenciales de la comarca no se queden sin corriente. | Aquí, por primera vez, mira a la cámara |
| `varela_tele_05` | 8,5 s | Varela | Pedimos a los vecinos que dejen libre la pista de la mina y que no suban al monte mientras dure la incidencia. Por la niebla. [pause] Es una cuestión de visibilidad. | La pausa es la única de todo el texto |
| `varela_tele_06` | 3,5 s | Varela | Y abríguense. Vienen noches frías. | Casi con afecto. Es lo único que dice de verdad |

Unos 39 segundos de Varela. Tres veces «incidencia»: en la 01, la 03 y la 05.

### Lo que hace cada frase (para quien lo grabe, lo monte o lo traduzca)

- **«Una galería que lleva años fuera de servicio».** Verdad: la sellaron en 1979. Lo que calla es por qué.
- **«El personal del turno de noche se encuentra en su puesto».** Es la frase que la voz del canal 5 dirá por la
  emisora («El turno de noche está en su puesto») y la que Varela repetirá el domingo en persona («En su puesto. Hay
  gente que no deja el puesto ni cuando se le dice»). La primera vez que se oye es en la tele y parece una buena
  noticia. Están en su puesto porque no pueden salir.
- **«Los trabajos de ventilación».** Los extractores. Lo dice por televisión.
- **«Las instalaciones esenciales de la comarca».** En toda la comarca solo hay una cosa con corriente, y los
  «medios» son los bidones al pie del poste cuatro. **Varela le está hablando a Daniel** por la tele, y de paso le
  dice al resto que no hay luz para nadie más.
- **«Mientras dure la incidencia».** Diez segundos antes ha dicho que está «localizada». Si dura, no ha terminado.
- **«Por la niebla. Es una cuestión de visibilidad».** La primera vez que alguien de la empresa nombra la niebla. La
  nombra para quitarle importancia.
- **«Y abríguense».** Es el consejo bueno: el calor frena la infección, y Varela lo sabe. También es la última
  palabra de la primera cinta del abuelo («Abrígate»). Dos hombres que saben lo mismo dicen lo mismo, y uno de los
  dos lo dice para que nadie pregunte. Varela no es un monstruo: quiere que no se muera nadie y que no se sepa nada,
  las dos cosas a la vez. Esa frase es el personaje entero.

### Lo que piensa Daniel (texto de la carta)

Hoy la carta `tele_dia` (día 2) lo cuenta en narración. Propuesta para sustituir ese matiz, con las palabras de
Varela a la vista y sin alargar (dos frases suyas, las que más trabajan, y Daniel debajo):

> «Normalidad en Valdara.»
>
> Luego sale un señor de la empresa de la mina, un tal Varela. Traje gris, voz de sala de espera. «El personal del
> turno de noche se encuentra en su puesto.» Y más tarde: «Hemos puesto medios para que las instalaciones esenciales
> de la comarca no se queden sin corriente.»
>
> Dice «incidencia» tres veces. «Explosión», ninguna.
>
> Instalaciones esenciales. En toda la comarca solo hay una cosa con luz. La tengo encima.

**Matices por lo que haya hecho el jugador** (una línea más al final, solo si se cumple; el orden es el de prioridad):

| Si… | Línea de Daniel |
|---|---|
| `trato_vertice` | Los medios son tres bidones. Los tengo en la leñera. |
| `hablo_con_voz` y no hay trato | «En su puesto.» Esa frase ya la he oído. No en la tele. |
| `apunto_voz` | Apunto la hora al lado de lo de la emisora. La letra me sale peor que ayer. |
| `fred_dentro_d1` o Fred está en la cabaña | Fred no mira la tele. Mira el suelo, entre sus botas, hasta que acaba. |
| Ninguna | Por la ventana que tiene detrás hace sol. Desde dónde habla no lo dicen. |

**El plano** (para Higgsfield, con el bloque de estilo de `VIDEO_TELE_HIGGSFIELD.md`; imagen `tele_v13_varela`):

```
A Spanish mining company executive in his late forties gives a short statement to a regional TV camera in a
plain office. Grey suit, grey tie, grey overcoat folded over the chair, thinning hair neatly combed, rimless
glasses, hands flat on an empty desk. Behind him a rolled-up technical plan and a window with bright sunlight
and a city street. He is calm and polite, almost kind. Static medium shot.
```

El detalle casi bien: **en su ventana hace sol.** Habla de Valdara desde León. No ha subido.

**La voz** (Voice Design de ElevenLabs):

```
Spanish man, about 50, Castilian accent from Madrid, a mining engineer and company director in 1987. Soft,
educated, unhurried voice, like a doctor giving routine results in a waiting room. Never raises his voice,
no emotion, slight warmth at the end of sentences. Speaking to a TV reporter's microphone in a quiet office.
```

Estabilidad alta (70–80 %). Es la misma voz que dirá «Buenos días. Soy Arturo Varela» en el cierre de la demo y la
del domingo: conviene crearla una vez y guardarla.

---

## 2. El hombre del tiempo del viernes

La carta ya dice: «pone soles en toda la provincia. Uno, justo encima de donde estoy.» Faltaba la frase. Otra voz,
de hombre joven y simpático; es el único de toda la tele que sonríe.

| Archivo | Máx. | Texto | Indicación |
|---|---|---|---|
| `tele_v13_tiempo` | 8,0 s | Y para el fin de semana, buenas noticias: anticiclón. Cielos despejados en toda la provincia y heladas débiles en la montaña. Aprovechen para tender la ropa. | Risueño, de carrerilla. La última frase, con una sonrisa que se oye |

«Aprovechen para tender la ropa»: en Valdara la ropa tendida lleva dos días empapada y no se va a secar
(`CALIDAD.md`: «ropa tendida empapada que nunca se seca»). Cuadra con el parte de radio que ya existe («Cielos
despejados en toda la provincia de León. Heladas débiles»): la tele y la radio dicen lo mismo, y la ventana, otra cosa.

```
Young Spanish TV weatherman, about 30, 1987, cheerful and quick, Castilian accent, light and friendly voice,
smiling while he talks, regional TV studio.
```

## 3. La señorita de la nube (jueves 12, caso «nube»)

La carta ya tiene el rótulo («Una nube tóxica, descartada») y lo que recomienda («ventilar las casas»). Faltaba la
frase. Voz de mujer, locutora de continuidad: la única voz de mujer que sale por la tele.

| Archivo | Máx. | Texto | Indicación |
|---|---|---|---|
| `tele_j12_nube` | 9,5 s | Las autoridades sanitarias descartan que el humo de la mina de Valdara sea tóxico. Se trata, según el parte, de polvo en suspensión, sin riesgo para la población. De todos modos, se recomienda ventilar bien las viviendas. | Clara, amable, de anuncio. No sabe lo que lee |

«Ventilar bien las viviendas» es lo que quiere la niebla: frío y ventanas abiertas. Es la primera vez que el juego
enseña su regla más cruel, **el consejo oficial es exactamente lo que no hay que hacer**, y lo hace con la voz más
agradable de toda la partida. Los dos días siguientes ya están escritos y encajan («los niveles del aire son
normales», «recogida rutinaria de muestras»).

```
Spanish woman, about 28, 1987 regional TV continuity announcer, clear warm Castilian voice, pleasant and
reassuring, reads a short notice from a card, slight smile.
```

## 4. El abuelo, de usted (la noche de la muerte `voz_abuelo`)

Lo que ya está: con exposición alta, la radio pone la voz del abuelo («Danielito. No dejes que pare»), «como una
cinta». La muerte dice: «Cortaste la corriente porque te lo pidió el abuelo por la emisora. El abuelo no te había
hablado de usted en la vida.» Faltaba lo que dice esa otra noche.

| Archivo | Texto | Indicación |
|---|---|---|
| `abuelo_radio_usted` | Daniel. [pause] Corte la corriente. [pause] Ya no hace falta que vigile usted nada. [long pause] Salga, que aquí fuera no hace frío. | La misma voz y la misma ese entre los dientes. Más despacio que la cinta. Sin cariño |

Cómo está hecho:

- **Tres fallos, de menos a más**, para que el jugador que escucha se salve y el que no, no. Dice «Daniel» y no
  «Danielito». Le habla de usted. Y lo que pide es justo lo contrario de lo que el abuelo pidió siempre.
- **«Corte la corriente»** es «Mantenga la corriente» dado la vuelta: la niebla ha aprendido la frase de Vértice y la
  voz de Manuel, y las junta mal. Es «lo que supo Manuel, lo sabe la niebla» hecho sonido.
- **«Aquí fuera no hace frío»** es lo que quiere el parásito (frío, oscuridad, el monte), dicho como lo diría alguien
  que te espera en la puerta.
- La cinta completa del abuelo ya avisa («no te fíes de nada que oigas con mi voz después de octubre»). Quien la
  haya oído, lo sabe. Quien no, tiene los tres fallos.

**Texto de carta** (si se quiere enseñar además de oírse; primera persona de Daniel, como las demás):

> Canal 5. Otra vez él.
>
> «Daniel. Corte la corriente. Ya no hace falta que vigile usted nada.»
>
> La ese es la suya. Lo demás no sé de quién es.

## 5. El choque de canon de `voz_trato`: la voz dice «Daniel»

La carta `voz_trato`, con `hablo_con_voz`, dice dos veces: *«Daniel.» Sabe mi nombre. «Su abuelo también mantenía la
corriente.»* La conciliación del 4/12 fijó que **la voz no dice nunca el nombre de Daniel** (lo llama «torre» o
«03»), para no gastar de golpe la pieza `p_elegido`. Propuesta de sustitución, que conserva el escalofrío (sabe
quién es) sin el nombre:

> «Usted es el nieto.» No dice de quién. «Su abuelo también mantenía la corriente.»

Es más frío que el nombre: para la voz, Daniel no es Daniel, es un parentesco con alguien que ya hizo el trabajo.

---

## 6. Los documentos de la biblia, adaptados a 1987

La conciliación del 4/12 aprobó usar los documentos encontrables de la biblia y dejó sin hacer la adaptación. Aquí
están los siete que faltaban, ya con los nombres, las fechas y los sitios del canon. El 05 (la hoja del Puesto
Forestal 03) ya está en el juego. Son textos de papel: cortos, para leerse de una vez en la vista de hoja.

### Documento 01 · Cuaderno de Manuel, 1978 (sótano; primera página)

> **Martes, 3 de octubre de 1978**
>
> La hemos encontrado a cuarenta metros de la galería vieja, la de los moros. No parece una veta. Tampoco parece
> una piedra.
>
> Anselmo ha querido partir un trozo con el pico. Le he dicho que esperara. No ha esperado. No ha pasado nada.
>
> Esta mañana han parado la siete. Dicen que volvemos el lunes. Nadie ha dicho qué van a sacar mientras tanto.
>
> En el corte hacía calor. En octubre, a doscientos metros, calor.

(La última línea es nueva: prepara que el aire de la boca del Collado saliera templado, `d_respira`.)

### Documento 02 · Parte interno de Vértice (expediente 7/79, hoja suelta)

> **VÉRTICE PROSPECCIONES S.A. — USO INTERNO**
> Muestra V-04. Observación.
>
> Los dos animales expuestos presentan cambios de conducta a las 72 horas. Sin lesiones externas. Uno apoya mal la
> pata trasera izquierda. Los dos rehúyen la lámpara.
>
> El responsable de ventilación (M. Arintero) solicita suspender las pruebas hasta conocer la vía de exposición.
>
> **Resolución:** continuar bajo supervisión. No comunicar resultados fuera del departamento.
> Madrid, 19 de febrero de 1979.

(Dos semanas antes del accidente. Dice que Manuel avisó: complica su culpa en lugar de limpiarla, porque avisó por
escrito y luego firmó «conforme». Refuerza `p_firma` y `p_pierna`.)

### Documento 03 · Bando por megáfono (jueves 12; lo dice Salcedo desde el Land Rover, o se lee en la fachada)

> Atención, vecinos de Valdara.
>
> Se recomienda permanecer en los domicilios hasta nuevo aviso.
>
> El dispensario ruega que no se traslade a los enfermos por cuenta propia.
>
> Se ruega dejar libre la pista de la mina.
>
> Repito: la pista de la mina debe quedar libre.

(Es lo mismo que pedirá Varela por la tele al día siguiente. Salcedo lo lee porque se lo han dado escrito.)

### Documento 04 · Cuaderno de Manuel, 1984 (la página de la fuga)

> **Jueves, 15 de marzo de 1984**
>
> Tuve que traerme un trozo. Llevaban dos años mintiendo con los resultados. Los animales no se morían del gas.
>
> Anoche encontré la jaula abierta. El cierre no estaba roto: estaba abierto.
>
> Hoy se le han muerto los conejos a la de enfrente. Los suyos, que no han pisado mi corral.
>
> He puesto otra cerradura en el sótano y una bombilla de cien. No vuelvo a bajar a oscuras.
>
> No se lo voy a decir a nadie. Lo escribo aquí para que conste que lo sabía.

### Documento 06 · Fichas de Elena (dispensario, noviembre de 1987)

> Tres con lo mismo.
>
> Uno no ha salido de casa desde el miércoles. Otro estuvo en la pista. El tercero dice que se encuentra
> perfectamente.
>
> Los tres andan distinto.
>
> No sé qué estoy mirando. Y me da miedo que alguien decida encerrarlos antes de que yo lo sepa.
>
> (Al margen, a lápiz:) *En el 84 fueron cuatro. Los cuatro de la calle de la Fuente.*

### Documento 07 · Comunicado de Protección Civil (sábado 14; megafonía del convoy, o una hoja en el control)

> Protección Civil. Gobierno Civil de la provincia.
>
> A cualquier puesto del valle con comunicaciones: necesitamos datos comprobados del estado de los accesos.
>
> No autoricen ninguna salida sin una ruta establecida.
>
> Repito: hay que confirmar que quien sale no lleva nada encima.
>
> No tenemos medios para comprobarlo en carretera.

(«No lleva nada encima» sirve para un contrabandista y para un enfermo. Mara no dice «infectados» nunca.)

### Documento 08 · La carta del sótano (el sobre con el nombre «Daniel»)

> Daniel:
>
> Si lees esto, has encontrado lo que guardé.
>
> Muchos años pensé que bastaba con demostrar que yo tenía razón. Ahora sé que también hay que demostrar dónde me
> equivoqué. Está todo en el cuaderno. Lo malo también.
>
> Los planos de la torre están en la carpeta gris.
>
> No apagues nada sin saber para qué sirve.
>
> La plaza la pedí yo. No te lo dije porque no habrías venido.
>
> Y no creas que por ser mi nieto tienes obligación de perdonarme.
>
> Manuel

(Firma «Manuel», no «tu abuelo». En las postales firmaba «tu abuelo». Daniel puede notarlo: «Firmó con el nombre.
Como en los partes.»)

---

## 7. Dos líneas que conviene corregir

| Dónde | Dice | Problema | Propuesta |
|---|---|---|---|
| Diario del 3 de noviembre (`BosqueGuion.cs`) | «Mi primer trabajo, y me toca donde empecé.» | `PASADO_DANIEL` le da un trabajo anterior: guarda de noche en la harinera, de donde le echaron por abandono de puesto. Es el hecho que explica por qué no soporta dejar la torre | «Mi primer destino, y me toca donde empecé.» |
| `Vecinos/elena.json`, biografía | «Treinta y tantos. Firma los partes de defunción del valle desde el 78.» | El canon conciliado dice 45–55. Ver `PERSONAJES.md` | Decidir la edad y dejar los dos sitios iguales |

---

## 8. El canon sin postes en el sendero

El hilo del sendero quitó los postes, los cables y las cinco luces del camino a la torre (`5fb93ce`,
`docs/hilos/sendero.md`). La torre se alimenta ahora por un cable enterrado. El sendero queda a oscuras, que es lo
que pidió Josemi el 9/12. Pero **60 textos de 23 archivos** siguen hablando de postes, y no son textos de relleno:

- los bidones de Vértice aparecen «al pie del poste cuatro» (`voz_trato`, y lo repiten seis diálogos de puerta, el
  parte, Elena y un vecino);
- la niebla se mide en postes («ha llegado al tercer poste antes de las doce») y las huellas de la mañana se
  siguen «hasta el tercer poste»;
- la ventana de la cocina tiene un sitio entero, `poste`, a 16 m: el moho que sube un palmo cada día, la chaqueta
  colgada a la altura de un hombre, la cinta, el búho, las grajillas mirando todas para el mismo lado;
- y el **final C** entero es esa imagen: el pueblo sale del valle a pie, de noche, «siguiendo los postes del tendido
  hasta el collado», y Daniel deja su farol «en el último poste».

Había dos maneras de arreglarlo. **Josemi eligió la opción A el 9/12/2026** («Línea muerta fuera del sendero»). Las
cinco frases de 8.1 ya están cambiadas en los datos; lo que pide al constructor está encargado al hilo del sendero.
La opción B se deja escrita por si algún día se quitan todos los postes.

### 8.1 Opción A (aprobada): la línea muerta

**El sendero se queda como está ahora: sin postes y sin luces.** Los postes de los que hablan los textos son otros:
los de **la línea del Collado** ★, el tendido viejo de la Compañía que entra al valle por el collado, baja por una
calle abierta entre los pinos, pasa por detrás de la torre y muere en un último poste al borde del claro del
cuartel. Desde el apagón de las cuatro no lleva corriente. No alumbra nada y no se recorre: se ve.

Por qué me parece la buena:

1. **Es lo que Josemi apuntó el 7/12**: «quitar las torres con cables de donde están y ponerlas en otro sitio,
   apuntando hacia la torre de control».
2. **El apagón pasa a verse.** Hoy es una frase de la tele. Con una fila de postes negros y un vano de cable caído,
   es un sitio.
3. **Convierte el cable enterrado en una pista.** La torre tiene una línea al lado y, además, un cable escondido bajo
   el sendero que llega del generador del guarda. Daniel, delante de la arqueta: «¿Quién entierra un cable teniendo
   la línea a veinte pasos?» Es `p_torre` sin decirlo: alguien quiso que esa torre no se quedara nunca sin corriente.
4. **El final C no pierde su imagen**, y gana: el pueblo sale del valle agarrado a lo único que la empresa dejó
   muerto.
5. **Solo hay que cambiar cinco frases.** Todo lo demás sigue siendo verdad.

Cómo se numeran, para que todos los textos cuadren: se cuenta **desde el cuartel**. El uno, al borde del claro, a
16 m de la ventana de la cocina (el sitio `poste` de las vistas). El dos y el tres, en la calle del tendido. El
cuatro, donde la línea pasa por detrás de la torre: ahí aparecen los bidones. A partir del cuatro, monte arriba,
«se pierden».

**Las cinco frases que cambian** (las demás no se tocan). Hechas el 9/12 en los JSON, en sus generadores
(`tools/eventos/dias_15_16.py`, `tools/ventana/mundo_ventana.py`) y en `docs/coordinacion/guion/DIAS_15_16.md`:

| Archivo | Dice | Por qué deja de valer | Propuesta |
|---|---|---|---|
| `Cartas/d15_iglesia.json`, resultado de «Por los postes, hasta el collado» | «¿Y la luz de los postes?», pregunta una mujer. «Mientras yo no la corte, hay.» Nadie pregunta por qué iba a cortarla. | Los postes ya no tienen luz | «¿Y se ve?», pregunta una mujer. «El primer tramo os lo alumbro yo, desde la torre. Mientras no corte la corriente.» Nadie pregunta por qué iba a cortarla. |
| `Cartas/d16_palanca.json`, resultado de «Bajar la palanca y sacarlos por los postes» | Se apaga la torre; se apagan los postes, uno a uno, hasta el collado. | Igual | Se apaga la torre. Los postes se quedan donde estaban, negros, uno detrás de otro, hasta el collado. |
| `Cartas/tarea_generador.json`, resultado de mirar de dónde viene el zumbido | Lo sigo hasta la torre, con la mano en cada poste. | El sendero no tiene postes | Lo sigo por el sendero hasta la torre. Donde va el cable enterrado, se nota en las botas. |
| `Cartas/camaras_niebla.json` | La veleta del poste marca viento del norte. | Un poste de la luz con veleta ya era raro | La veleta de la torre marca viento del norte. |
| `Vistas/mundo_ventana.json`, `ambiente_14` (con corriente) | El tendido zumba hasta la torre. Si se calla, me entero antes por el oído que por la vista. | La línea está muerta: lo que zumba es el generador | El generador zumba y la torre le contesta. Si se callan, me entero antes por el oído que por la vista. |

Y una nota de diseño, no un texto de juego (también cambiada): en `Finales/finales.json`, el final C decía que seguir los postes es el
«eco invertido de las luces del sendero que se encendían poste a poste la primera noche». Ese eco ya no existe.
El nuevo: **la primera noche, Daniel cruza solo un sendero a oscuras hacia una luz; la última, es el pueblo el que
lleva las luces y él quien apaga la suya.**

**Lo que pide la opción A al constructor** (encargo para el hilo del sendero, con el modelo de poste que ya existe;
nada nuevo que comprar):

- Cinco o seis postes **sin luz**, fuera del sendero: uno al borde del claro del cuartel, donde lo espera la ventana
  de la cocina, y el resto en línea recta por detrás de la torre y monte arriba.
- Los cables, muertos: tensos entre el uno y el dos, **caído al suelo el vano del dos al tres**.
- Un punto con nombre para «el poste cuatro» en `MundoBosque`, como ya tienen la encina y el cercado.
- La comprobación del menú 3 pasaría de «0 postes» a «ningún poste en el sendero y ninguno con luz».
- En el mapa de papel, una línea fina con el rótulo «LÍNEA DEL COLLADO · sin servicio».

### 8.2 Opción B (descartada): ni un poste

Es la que propone el hilo del sendero en su apartado 5.1, y es limpia: los sitios pasan a llamarse por lo que hay
ahora en el camino.

| Lo que decían los textos | Pasa a ser | Ejemplo |
|---|---|---|
| «el primer poste» | **la encina del recodo** | «Se ve hasta la encina. Hoy eso es mucho.» · «Los faroles se paran en la encina.» |
| «el tercer poste» | **el cercado** | «Hoy ha llegado al cercado antes de las doce.» · «Las sigo hasta el cercado.» |
| «el poste cuatro» | **el árbol seco del rincón** | «Hay tres bidones al pie del árbol seco.» Título de la carta: «Un bidón al pie del árbol seco» |
| «por los postes, hasta el collado» (final C) | **por la senda de los pastores** | Opción de la iglesia: «Por la senda de los pastores, hasta el collado». En el final, «poste a poste» pasa a «recodo a recodo», y Daniel deja el farol **en la reja del collado**, la boca de ventilación vieja |
| El sitio `poste` de la ventana | **el árbol seco de la recta** | «Hay una chaqueta colgada del árbol seco, a la altura de un hombre.» · «Grajillas en las ramas, todas mirando para el mismo lado.» |

Lo que cuesta: reescribir **unas sesenta frases en 23 archivos**, rehacer la composición de la ventana de la cocina,
y perder dos cosas que no tienen sustituto. Una es **el moho del poste**: daba miedo porque «los postes están
creosotados; no les sale nada», y moho en un árbol seco no asusta a nadie. La otra es la fila de postes muertos del
final C, que es la imagen del final.

El nombre interno `camino_postes` se puede quedar en las dos opciones: no lo ve el jugador.

### 8.3 Los ocho textos que cambió el hilo del sendero en `BosqueGuion.cs`

Los he leído contra `CALIDAD.md` y **valen los ocho**: son cortos, concretos y no explican de más. Valen con
cualquiera de las dos opciones. Dos retoques pequeños, opcionales:

| Texto nuevo del hilo | Retoque que propongo | Por qué |
|---|---|---|
| Diario, generador: «…alimenta la torre por un cable enterrado a lo largo del sendero.» | «…alimenta la torre por un cable enterrado. Lo dice el acta de relevo; yo no lo he visto.» | Si Daniel lo da por sabido el primer día, la arqueta deja de ser una pista. Así lo sabe de oídas, y el día que la ve se lo pregunta |
| Daniel, al volver la luz: «La torre también. El sendero, entre medias, sigue a oscuras.» | «La torre también. Lo de en medio sigue a oscuras.» | Más corto y más suyo. «Lo de en medio» es como lo va a llamar el jugador |

«No veo dónde piso.» está muy bien y no hay que tocarlo.
