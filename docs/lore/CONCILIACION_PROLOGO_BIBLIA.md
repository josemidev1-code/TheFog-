<!-- Propuesta escrita por Claude (Opus 5.5) el 4/12/2026. PENDIENTE DE APROBACIÓN DE JOSEMI. No toca código ni escenas. -->

# THE FOG — Conciliar el prólogo con la biblia narrativa

**Estado:** aplicada el 4/12/2026 por orden de Josemi («arregla todos los fallos»). Lo hecho, en el apartado 6.

**Fuentes comparadas:**

- La biblia narrativa, propuesta 1.0 (`docs/lore/biblia_narrativa_propuesta_1.md`, ChatGPT, 19/11). Abre así:
  *Daniel despierta en su casa a las afueras de Valdara; el generador de la torre no tiene combustible.*
- El prólogo tal como está construido (`Assets/Scripts/Entorno/BosqueGuion.cs`, `docs/entorno/PRIMERA_ENTREGA.md`),
  que sale del relevo de Josemi del 25/11 y del Twine. Abre así: *Daniel vuelve a Valdara tras catorce años, con el
  título de guarda forestal recién sacado, y lee su diario.*
- El canon resumido (`docs/coordinacion/CANON_Y_MOTOR.md`), el guion maestro (`GUION_MAESTRO.md`) y el pasado de
  Daniel (`guion/PASADO_DANIEL.md`).

**Orden de mando que sigue esta propuesta** (es el que ya fijan RELEVO.md y PRIMERA_ENTREGA.md): canon y decisiones de
Josemi → relevo del 25/11 → guion maestro → biblia 1.0. La biblia no se tira: se usa como cantera de tono, reglas y
escenas, adaptadas a 1987.

---

## 1. La respuesta corta

Las dos aperturas no se excluyen: son **dos mitades de la misma noche**. El regreso tras catorce años es el *antes*
(lo que el jugador lee en el diario la noche del miércoles 11). El despertar sin combustible es el *después* (las
04:17 del jueves 12). El prólogo construido ya las encadena así; lo que falta es:

1. **Explicar por qué el depósito está seco.** Ahora no se explica, y es justo lo que la biblia daba por hecho.
2. **Quitar dos roces del diario** con lo que el guion hace después (la furgoneta que «no arranca» y el «mañana iré
   andando», cuando el jueves Daniel ya conduce hasta Valdara).
3. **Retirar de la biblia lo que contradice el canon** (año, edades, el abuelo vivo, Elena, Fred, la OAN, los actos)
   y quedarse con lo que encaja, que es mucho.

---

## 2. Qué dice cada fuente sobre la apertura

| Elemento | Biblia 1.0 | Prólogo construido (relevo 25/11) | Versión coherente |
|---|---|---|---|
| Año | 1991 | Noviembre de 1987 | **1987** (canon) |
| Quién es Daniel | Vigilante de seguridad de 32 años que vuelve al pueblo de su infancia | Guarda forestal y vigilante, ~24 años, primer trabajo, catorce años fuera (1973–1987) | **Guarda forestal recién titulado.** De la biblia se queda «el hombre que volvió demasiado tarde» |
| Por qué vuelve | Aceptó la plaza en parte para investigar a su familia, y lo oculta | Le salió la plaza; no la pidió nadie más. No ha entrado en casa del abuelo | **Vuelve por el trabajo y evita la casa.** El secreto se invierte: no es Daniel quien oculta algo, es el abuelo quien pidió la plaza para él (`p_elegido`) |
| Dónde despierta | En su casa, a las afueras | En el cuartel (la casa del guarda), a 110 m de la torre | **El cuartel.** Es «su casa» desde hace diez días |
| El generador | «El generador de la torre», sin combustible | En el costado del cuartel, alimenta la torre por el tendido; depósito seco sin explicar | **Generador del cuartel, depósito seco por una razón contada en el diario** (apartado 3) |
| La radio | Funciona mal | La emisora de la torre: Salcedo, cortado a media frase | Igual que el prólogo |
| La voz | «...mantenga la corriente... no interrumpan...»: instrucción técnica que el jugador toma por auxilio | Igual; en el canon, es el turno de noche de Vértice. El Twine decía que pronunciaba el nombre de Daniel (pendiente) | **Igual, y sin decir el nombre de Daniel** (apartado 3.3) |
| La figura de la cámara | Cerca de la casa; resulta ser un operario | Cámara 03, pista de la mina: alguien parado que descarga una pierna. Es Fred | **Fred** (canon). La revelación retrospectiva de la biblia se conserva para la torre, no para la figura |
| Cuándo explota la mina | Antes del juego (años atrás) | La tarde del miércoles 11 (informativo); apagón a las 04:00 | Prólogo y canon |

---

## 3. El prólogo, en su versión coherente

Es el recorrido que ya existe en `Bosque.unity`. Se marca con ★ lo que esta propuesta añade o cambia.

### 3.1 Miércoles 11, noche: el regreso (el diario)

El diario lleva cuatro entradas del 2 al 11 de noviembre. Cuentan, sin explicarlo, que Daniel ha vuelto tras catorce
años, que el título tiene «el sello todavía fresco», que la plaza la firma una contrata de la mina, que el abuelo
Manuel ha muerto y nadie sabe de qué, que la llave de su casa sigue en el bolsillo y que Sofía ya no llama.

★ **Cambio en la entrada del lunes 9** (el guarda que se jubila). Añadir la regla del depósito. Texto propuesto
(sustituye al segundo párrafo):

> Solo insistió en una cosa: si se va la luz, lo primero es el generador. Antes que avisar a nadie. Está aquí, a un
> lado de la cabaña, y alimenta la torre por el tendido. El depósito, siempre vacío: la gasolina parada se pudre y
> atasca el carburador. El bidón, siempre lleno y siempre al lado. La torre no puede quedarse sin corriente.

★ **Cambio en la entrada del miércoles 11** (la furgoneta). Sustituye al párrafo de la furgoneta:

> La furgoneta se me caló dos veces en la cuesta del puerto. Le eché gasolina del bidón por si iba justa. Iba justa,
> y el bidón se quedó allí al lado, junto a la furgoneta. Mañana lo devuelvo a su sitio.

Así:

- **El despertar sin combustible queda explicado y es culpa pequeña de Daniel.** El depósito está seco porque así
  debe estar; lo que falla es que el bidón no está donde debía, porque Daniel lo movió para otra cosa y lo dejó «para
  mañana». Es la misma grieta que `d_puesto` (el puesto abandonado en la harinera) y que Sofía le echa en cara: deja
  las cosas a medias. No castiga al jugador, pero el que lea el diario entiende que el primer susto del juego empieza
  con un descuido suyo.
- **Desaparece «la furgoneta no arranca desde ayer» y «mañana iré andando»**, que chocaban con el jueves de `DIAS.md`
  (furgoneta, «arranque a la segunda»). Calarse en la cuesta encaja con un motor viejo y con el frío.
- **Las líneas del juego que ya existen siguen valiendo:** «El depósito está seco. El bidón de gasolina se quedó
  junto a la furgoneta.» y «El bidón de gasolina. Queda más de medio.»

### 3.2 Jueves 12, 04:17: el despertar

Igual que ahora. Daniel despierta por el silencio de la tele, comprueba el apagón (interruptor o ventana), coge la
linterna, sale, recoge el bidón junto a la furgoneta, llena el generador y lo arranca al tercer tirón. Vuelven las diez
luces, poste a poste, hasta la torre. Hay niebla, y huele a tierra mojada sin haber llovido.

Lo que el jugador no sabe y la biblia ya planteaba bien: **al arrancar el generador reactiva los extractores de debajo
de la torre**. La primera acción del juego es necesaria y su significado está escondido (biblia, «Revelación final»;
canon, 12/11 04:00). No se castiga por haberlo hecho.

### 3.3 En la torre: Salcedo, la voz y las cámaras

Igual que ahora: Salcedo cuenta el apagón y encarga mirar el camino de Valdara; la emisora se corta; en la cámara 03
la niebla cruza la pista de la mina y, si el jugador aguanta, una figura que descarga una pierna (Fred).

★ **La voz no dice el nombre de Daniel** (decisión 7 del 25/11, pendiente). Propuesta: en el prólogo la voz se dirige
al puesto por su indicativo, «03» («...mantenga la corriente, 03... no interrumpan...»). Motivos:

- Si dice «Daniel» la primera noche, gasta de golpe `p_elegido` (el abuelo pidió la plaza para él), que el guion
  reparte en cuatro caminos a lo largo de los días.
- «03» ya es como habla la voz en el guion («doce minutos sin depresión, 03»), y prepara el documento de la biblia que
  se conserva: la hoja de mantenimiento del Puesto Forestal 03.
- Lo de «su abuelo respondió por usted» queda para cuando la voz quiera apretar (guion, `p_elegido`).

### 3.4 Vuelta al cuartel y Fred en el porche

Igual que ahora y que el Twine: dos golpes, «¿Todavía le quitas la corteza al pan?», «El mismo. Con catorce años más
encima». La frase de Fred es la que cose las dos aperturas: **los catorce años los dice otro**, no el diario.

---

## 4. La biblia frente al canon: qué se cambia

| Tema | Biblia 1.0 | Canon / guion | Propuesta |
|---|---|---|---|
| Estructura | Tres actos (35–40 min, 40–90 min, 90+) | Días, del miércoles 11 al lunes 16; sin actos | Días. Los tres actos sirven como **curva de tono**: jueves y viernes = «el pueblo que cierra las puertas»; sábado = «lo que nunca se enterró» (casa del abuelo, Mara); domingo y lunes = «los que se quedan» |
| El incidente | Explosión industrial años antes, presentada como escape químico | 1979: accidente de la galería 7, declarado grisú. 11/11/1987: Varela vuela la galería para enterrar pruebas | Canon. Se aprovecha la idea de la biblia de la **versión oficial falsa**, que ya existe dos veces (grisú en 1979, «incidencia» en 1987) |
| El abuelo | Vivo o desaparecido; destino abierto | Murió en octubre de 1987 | Canon: muerto. Presente solo por registros, como ya recomendaba la propia biblia |
| Daniel | 32 años, vigilante de seguridad | Nacido hacia 1963, guarda forestal | Canon. Su «herida» de la biblia (creció oyendo que el abuelo estaba obsesionado con la mina) encaja con `d_respira` y las postales |
| Fred | 55 años, ex trabajador municipal; transportó material de la empresa por dinero | ~50, ex minero, cojo desde 1979, busca a su hijo Julián | Canon. Lo de haber callado a cambio de algo pasa a Matías (firmó el papel) y a Remedios (el sobre de 1979) |
| Elena | 29 años, auxiliar sanitaria o farmacéutica | Médica del dispensario; firmó los certificados de 1979 y trató a Manuel | Canon. Por los certificados de 1979, debería rondar los 45–55. Su ficha de la biblia (oculta pacientes, «no sé qué estamos midiendo») encaja y se conserva |
| Documento 01 | «Julián quiso romper un trozo con el pico» (1978) | Julián es el hijo de Fred, de la edad de Daniel: en 1978 tenía unos quince años | Cambiar el nombre por **Anselmo** (el marido de Remedios, que «ya en el 79 decía cosas») |
| La OAN y Mara | Organización creada después del incidente | Mara Ríos llega el sábado con el convoy y un control; lealtad «gobierno» | Mara se queda. **La OAN, no:** una organización nueva montada en tres días no es creíble en 1987. Propuesta: Mara es técnica de **Protección Civil** (Ley de Protección Civil de 1985) que llega con el Gobierno Civil y el ejército. Si Josemi quiere las siglas, que sean de un gabinete de crisis, no de una organización |
| La torre | Estación auxiliar de filtrado; el giro central | Extractores bajo la torre que aspiran el aire de las galerías (`p_torre`) | Coinciden. La biblia aporta la lista retrospectiva (ruido bajo la torre, cámaras que apuntan por razones técnicas, la luz que restauró Daniel) |
| La figura de la cámara | Un operario | Fred | Canon |
| Laboratorio del abuelo | Segundo foco, fugas | Sótano, fragmento robado, fuga en 1984 (`p_fuga`) | Coinciden |
| Infección | Partículas de un mineral astronómico | Polvo de la veta, parásito; entra por el aire, arraiga con exposición larga o herida; empieza por una pierna; la luz cálida la frena | Canon. «Origen astronómico» no se dice nunca en el juego; si Josemi lo quiere, queda como verdad de fondo sin confirmar |
| Finales | Cuatro | Cinco desenlaces × cuatro variantes, más los de perdición | Canon (tabla del apartado 5) |

---

## 5. Lo que se salva de la biblia

**El tema y la promesa.** «Cuando el miedo convierte a todos en sospechosos, ¿a quién estamos dispuestos a
sacrificar?» y «el pasado es estable; el presente cambia» (biblia, §8) son exactamente el motor de partida. Propongo
copiarlos tal cual en el documento vivo del canon.

**Las diez reglas del terror** (biblia, §5) son compatibles con el canon salvo en un punto: la regla 3 dice «la noche
es más peligrosa por razones observables»; el canon añade las dos fases (de día hablan, de noche cazan). Se puede
quedar como explicación de fondo. La regla 7 (sin amnesia) y la 10 (nada de tiradas invisibles) deberían pasar a
`CALIDAD.md`.

**Los documentos encontrables**, adaptados:

| Doc. | Qué hacer |
|---|---|
| 01 Cuaderno del abuelo | Usar, con Anselmo en vez de Julián y fechado en 1978 |
| 02 Parte interno de Vértice | Usar en el expediente 7/79 (`valdara_expediente`) |
| 03 Radio municipal | Usar como parte de Salcedo o bando del jueves |
| 04 Segundo cuaderno | Es la página de 1984 de `p_fuga`. Usar |
| 05 Hoja del Puesto Forestal 03 | Usar en el archivador de la cabina desde el prólogo: «mantener la alimentación de emergencia mientras se evalúa el estado de los filtros». El jugador la puede leer la primera noche sin entenderla |
| 06 Notas de Elena | Usar en el dispensario |
| 07 Comunicación de la OAN | Reescribir como comunicado de Protección Civil del sábado |
| 08 Último registro del abuelo | Es la carta del sótano (`p_elegido`). Usar; encaja «Daniel, no creas que por ser mi nieto tienes obligación de perdonarme» |

Ojo: los documentos son textos de juego. Según CLAUDE.md, los construye el hilo dueño de cada escena cuando el
coordinador los pase al guion; esta propuesta no los mete en ningún sitio.

**Los finales**, sobre la tabla del guion maestro:

| Biblia | Canon | Qué aporta la biblia |
|---|---|---|
| I · Aire limpio | A · Aire limpio | La escena: amanecer, la radio de un pueblo vecino, «No volvió a ser como antes. Pero hubo un después» |
| II · El pueblo cerrado | B · Pueblo cerrado | La barrera de hormigón y la luz encendida en la torre |
| III · Carretera abierta | La niebla que sale del valle (variante de C con expuestos fuera, el epílogo de Pilar, el final de referencia «Lo que llevamos») | La gasolinera lejos y «¿por qué huele a tierra mojada?» |
| IV · Turno de noche | Perdición por transformación (D, «Turno de noche», es otra cosa: quedarse solo en la torre) | La cabina, la radio preguntando quién ocupa el puesto, «La torre seguía vigilada» |
| — | E · Ceniza | Nada; es nuevo del canon |

**Las escenas de identidad** (biblia, §9) ya están todas en el guion con otro nombre: la puerta del vecino (la noche),
la fotografía minera (el expediente), la cabina iluminada (`p_torre`), la llamada de Elena y el registro del abuelo.

---

## 6. Cambios aplicados (4/12/2026)

1. `BosqueGuion.cs`, entrada del lunes 9: la regla del depósito vacío y el bidón al lado. **Hecho.**
2. `BosqueGuion.cs`, entrada del miércoles 11: la furgoneta se cala; fuera «no arranca» y «mañana iré andando».
   **Hecho.** También la nota al mirar la furgoneta (`BosqueAsentamiento.cs`): «Se me caló dos veces en la cuesta del
   puerto. Con este frío, arranca a la segunda.»
3. La voz no dice «Daniel». **Ya lo cumplía:** la voz se quitó del prólogo el 27/11, y en `voz_canal5` llama al puesto
   «torre». No hacía falta tocar nada.
4. La hoja de mantenimiento del Puesto Forestal 03. **Ya estaba** en el archivador de la cabina
   (`BosqueAsentamiento.cs`), con el texto del documento 05.
5. Cabecera de `biblia_narrativa_propuesta_1.md`: aviso de que manda el canon y enlace a este documento. **Hecho.**
   Documento 01 con Anselmo en vez de Julián. **Hecho.**
6. `CANON_Y_MOTOR.md`: apartado «Conciliación del prólogo con la biblia 1.0» con la edad de Elena, Mara en Protección
   Civil (como ya dice `d15_mara_torre.json`) y sin OAN. **Hecho.**

Sin hacer, porque son contenido nuevo que reparte el coordinador: meter los documentos 01, 02, 03, 04, 06, 07 y 08 en
sus escenas y pasar las reglas 7 y 10 a `CALIDAD.md`.

## 7. Lo que Josemi decidió (4/12: aplicar todo, con lo recomendado)

1. **El depósito vacío por norma y el bidón movido por Daniel** como explicación del despertar sin combustible.
2. **Que la voz no diga el nombre de Daniel** en el prólogo, solo «03».
3. **La furgoneta que se cala** en lugar de la que no arranca.
4. **La OAN:** quitarla y que Mara sea de Protección Civil, o mantener las siglas para un gabinete de crisis.
5. **La edad de Elena** (45–55), que se deduce de los certificados de 1979.
6. **«Origen astronómico» de la veta:** decirlo nunca, insinuarlo o descartarlo.
7. **Qué documentos de la biblia entran** en el guion (apartado 5) y qué finales toman sus escenas.
