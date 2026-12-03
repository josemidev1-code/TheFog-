# THE FOG — Guion maestro: estrategia de diálogos y eventos

Versión 1 · 1/12/2026 · Lo diseña el coordinador por encargo de Josemi. **Estado: propuesta pendiente de aprobar.**

Este documento manda sobre el contenido del juego. Ningún hilo inventa diálogos ni eventos: se construye lo que está
aquí. Si a un hilo le falta algo, lo pide; no lo improvisa. El pasado (canon) sigue mandando sobre este guion: aquí no
se cambia nada de lo ocurrido antes de las 04:00 del 12/11/1987.

| Archivo | Qué contiene |
|---|---|
| `GUION_MAESTRO.md` (este) | La estrategia: qué busca cada escena, las piezas de la verdad, la memoria del juego, cómo hablan los infectados, las fichas de los personajes y los caminos a los finales |
| `guion/DIAS.md` | El mapa de cada día, fase a fase: qué ocurre siempre, qué puede ocurrir y de qué depende |
| `guion/DIALOGOS.md` | La ficha de cada diálogo: qué quiere cada uno, de qué decisiones anteriores depende, opciones, efectos, reacción y eco |
| `guion/EVENTOS.md` | Cada evento: revisión de las 35 cartas que ya existen y los eventos nuevos |
| `guion/CARTAS_SOFIA.md` | Las cartas entre Daniel y Sofía que hay en el escritorio de la cabaña, enteras, y la posdata que escribe cada partida |
| `guion/PASADO_DANIEL.md` | El pasado de Daniel en diez hechos y los *easter eggs* que lo dejan averiguar: objetos de la cabaña, frases sueltas y su forma de hablar con cada uno |
| `guion/VISTAS_E_INTERFAZ.md` | Las transiciones en negro con sonido, las vistas 2D que cambian (ventana, calendario, tele), el diario, las hojas y la interfaz |
| `guion/SONIDO_Y_SILENCIO.md` | El terror se hace con lo que no suena: reglas del sonido |
| `guion/BANDA_SONORA.md` | La banda sonora con Suno: pistas, dónde suenan y sus prompts |
| `guion/FAUNA.md` | Los sonidos de cada lugar y los animales que se ven de lejos, como sombras en la niebla |
| `guion/IMAGENES.md` | Las imágenes 2D sobre las que ocurren los diálogos: qué se ve en cada una, variantes y prioridad |

**Alcance de esta versión.** Diseñado entero: del miércoles 11 por la noche a la madrugada del domingo 15 (la demo del
14 de diciembre). Domingo 15 y lunes 16: solo el esquema (apartado 8). Se diseñarán con el mismo método cuando la demo
esté probada.

**Estados de cada pieza:** `diseñado` (está aquí) → `escrito` (texto completo en JSON) → `revisado` (el coordinador lo
ha comparado con su ficha) → `probado` (una persona lo ha visto en Unity).

---

## 1. Qué busca el guion

**Tres preguntas.** Toda escena alimenta al menos una. Si no alimenta ninguna, sobra.

1. **¿Qué está pasando?** La verdad, en ocho piezas (apartado 3).
2. **¿De quién me fío?** Quién está infectado, quién miente y quién me necesita.
3. **¿Qué hago con lo poco que tengo?** Gasolina, luz del día, camas, mantas, una dosis.

**Tres relojes.** Aprietan a la vez y nunca se enseñan como número.

| Reloj | Cómo se nota | Qué obliga a elegir |
|---|---|---|
| La gasolina | El zumbido del generador, la bombilla del porche, el nivel del bidón por la mañana | Torre, dispensario o trueque. Cada litro que se da es un litro que no aspira |
| La luz del día | El color del cielo, la campana que alguien toca a mano al atardecer | **En Valdara hay cada día de cinco a siete sitios con algo y da tiempo a tres paradas.** La cuarta es de noche |
| El pueblo | Lo que falta de un día para otro: una persiana, una voz en el bar, un nombre en la puerta de la iglesia | A quién se llega a tiempo |

La regla de las tres paradas es la que hace que dos partidas no vean lo mismo: no se puede hablar con todos. Lo que no
se visita también avanza, y se nota al día siguiente.

**Ritmo de la demo** (unos 40 minutos, tres días): mañana en la cabaña 2 min · pueblo 5 min (tres paradas) · tarde 1 min ·
noche 4 min (uno a tres visitantes, una o dos cartas). Una partida ve unas 8 conversaciones de pueblo, 5 visitas a la
puerta y 12 eventos. El guion tiene unas tres veces eso.

## 2. Toda conversación es un trato

Nadie habla con Daniel por hablar. Cada ficha de `DIALOGOS.md` empieza por cinco líneas:

- **QUIERE:** lo que el otro necesita de Daniel (las cámaras, gasolina, una cama, silencio, una firma, que abra).
- **ESCONDE:** lo que no va a decir si no se le obliga o no se le gana.
- **PALANCA:** lo que le abre. Nunca es «elegir la opción amable»: es algo que Daniel hizo antes, sabe o tiene.
- **PRECIO:** lo que le cuesta a Daniel conseguirlo (un recurso, una parada, exposición, la confianza de otro).
- **SI CALLAS:** qué pasa si Daniel no dice nada. Callar siempre es una jugada.

**Tres capas que cambian.** Cada diálogo se escribe en tres capas, y cada capa depende de cosas distintas:

| Capa | Qué es | De qué depende |
|---|---|---|
| **Apertura** | Cómo te recibe: la primera frase y el tono | De lo que Daniel le hizo a esa persona **y a otras** (el pueblo es pequeño: lo que pasó en tu porche se sabe en el bar) |
| **Fondo** | Lo que está dispuesto a contar | De la confianza y de lo que Daniel ya sabe (quien ya tiene una pieza pregunta mejor) |
| **Trato** | Lo que pide y lo que ofrece | Del día, de los recursos, de quién hay en la cabaña y del estado del otro (sano, expuesto, infectado) |

**Regla 2 + 1.** Cada diálogo **lee al menos dos recuerdos** de decisiones o sucesos anteriores (no vale leer solo el
día) y **escribe al menos uno** que otro diálogo leerá. Así las conversaciones dependen unas de otras y no hay dos
partidas con las mismas frases.

**Regla del peso.** Ninguna decisión suelta decide un final. Las consecuencias gordas piden dos o tres decisiones que
apunten al mismo sitio (ejemplo: engañar a Mara Ríos el sábado solo sale bien si nadie que sepa la verdad está en sus
manos, y eso depende de lo que Daniel hizo con Salcedo, con Pilar y con Maruja).

**Opciones.** Son actitudes de ocho palabras como mucho, ninguna marcada como buena, y siempre que tenga sentido hay
«[No decir nada]». Las que dependen del pasado **aparecen o no**: el jugador que no miró la cámara 03 no puede decir
«te vi». Las opciones que faltan son parte de la variedad.

## 3. Las ocho piezas de la verdad

La medida `verdad` (0–8) son ocho piezas concretas. **Cada pieza se puede conseguir por tres caminos o más**, con
personas y lugares distintos, de modo que ninguna muerte ni ninguna puerta cerrada deja al jugador sin entender. Cada
pieza se cobra una sola vez (efecto `pieza:<id>`, apartado 10); quien la oye por segunda vez no suma, pero el otro
personaje nota que Daniel ya lo sabía y la escena cambia.

| Pieza | Lo que Daniel entiende | Caminos (dónde sale) |
|---|---|---|
| `p_grisu` | Lo de 1979 no fue grisú: dos hombres «se fueron al monte» | Fred cuando se fía (`fred_julian`, `fred_plan`) · Remedios y su Anselmo (`valdara_tienda`) · el expediente 7/79: tres certificados con la misma hora y la misma letra (`valdara_expediente`) · Elena, «¿Y en el 79?» (`valdara_dispensario`) |
| `p_pierna` | Hay una enfermedad que empieza por una pierna, y el calor y la luz cálida la frenan | Elena en consulta · el brasero de Maruja debajo de la cama de Eusebio (`valdara_vecino`) · el cuaderno del abuelo (`casa_abuelo`) · tarde y a medias, Salcedo por la emisora el sábado |
| `p_niebla` | La niebla no es tiempo: es aire de la mina | Tomás: «va contra el aire» (`puerta_hablar`) · rodear el cordón y verla salir de la pista (`valdara_acordonada`) · Matías: «olía así abajo, en la siete» · el cuaderno |
| `p_torre` | La torre no vigila: contiene. Debajo hay extractores | Los planos del sótano, sobre todo si Fred los lee (`casa_abuelo`) · la voz de Vértice: «doce minutos sin depresión, 03» (`voz_trato`) · el hombre del cordón: «usted a lo suyo, que lo suyo es lo importante» · la trampilla con la placa de Vértice bajo la torre (`tarea_generador`) |
| `p_firma` | El abuelo estuvo dentro: firmó «ventilación conforme» en 1979 | El expediente · Remedios: «el sobre de la empresa lo trajo tu abuelo» · Elena: «él estaba en la sala cuando firmé» · Eusebio, que lo sabe sin haberlo vivido (apartado 5) |
| `p_elegido` | Daniel no llegó por casualidad: el abuelo pidió la plaza para él | La carta del sótano · Salcedo: «la plaza venía con tu nombre desde el verano» (`salcedo_ventanilla`) · la voz, cuando quiere apretar: «su abuelo respondió por usted» · un infectado que le llama «Danielito» |
| `p_fuga` | El abuelo se llevó un trozo de la veta, tuvo una fuga en 1984 y murió de esto | La página de 1984 del cuaderno · Elena: «¿De qué murió?» · las jaulas vacías y la lata sellada · Remedios: «en el 84 se le murieron los conejos a media calle de la Fuente» · los dibujos de los niños de Pilar |
| `p_voladura` | La explosión del miércoles fue para enterrar pruebas, y la voz de la emisora es Vértice | Eusebio, artillero: «carga doble, sin entibar, y salir por la dos» · Matías y el papel que les hicieron firmar · la cinta de las cajas y la matrícula (`camaras_cajas`, `valdara_trajes`) · la voz, si se le pregunta por el turno de noche |

Para los finales: con 4 piezas, contar la verdad sirve (variantes 1 y 3); con 6, además, la purga puede salir bien.
En la demo se pueden reunir como mucho 6 (las dos últimas piden la casa del abuelo). Lo normal en una primera partida
son 3 o 4.

## 4. El libro de memoria

Lo que el juego recuerda y los diálogos leen. Los nombres de bandera que ya existen se respetan; los nuevos van con ★.
(La tabla de equivalencias entre las banderas del diálogo de Fred, las del motor y las de finales la cierra el hilo
`caminos`; manda esta lista.)

| Grupo | Recuerdos |
|---|---|
| El porche de Fred | `fred_dentro_d1` · `fred_manta` · `dejo_fuera_fred` · `fred_espero` (no fue a la puerta) |
| Las cámaras | `miro_03` · `no_miro_03` · `borro_03` · `apunto_cajas` · `borro_cajas` · `cinta_guardada` · `vio_cajas` |
| Salcedo | `salcedo_sabe_apagon` · `dije_sin_novedad` · `conto_salcedo` · `mintio_salcedo` · `callo_salcedo` · `emisora_noche` |
| La voz | `hablo_con_voz` · `apunto_voz` · `ignoro_voz` · `trato_vertice` · `rechazo_trato` · `pregunto_turno` |
| Fred y Julián | `fred_vio_cinta` · `mintio_fred` · `callo_fred` · `fred_dijo_nombre` · `tengo_lampara` · `fred_valla` · ★`pista_julian_1…3` |
| Elena | ★`elena_te_miro` · `dio_gasolina_elena` · `medio_dispensario` · `nego_gasolina_elena` · `elena_certificados` · `elena_dosis` |
| La casa del abuelo | `abuelo_decidido` · `abuelo_aplazado` · `detector` · `lata_abuelo` · `cuaderno_daniel` · `cuaderno_elena` · ★`carta_sin_abrir` · ★`tiene_fragmento` · ★`fragmento_destruido` |
| La puerta, por vecino ★ | `<vecino>_acogido` · `<vecino>_manta` · `<vecino>_fuera` (lo pone el motor al resolver la puerta) · `luz_porche` |
| El pueblo ★ | `fiado_remedios` · `lena_maruja` · `maruja_abrio` · `eusebio_delatado` · `tiene_expediente` · `vio_expediente` · `entro_a_escondidas` · `pilar_salio` · `pilar_retenida` · `matias_salio` · `no_freno` · `perro_suelto` · `sobre_vertice` |
| Contadores ★ | `c_abrio` (veces que abrió) · `c_no_abrio` (noches sin abrir a nadie) · `c_mintio` · `c_callo` · `c_paradas_tarde` (veces que apuró la luz) |
| Testigos ★ | Seis hechos que alguien puede haber visto desde dentro de la cabaña (apartado 5): `t_dosis`, `t_cuaderno`, `t_cinta`, `t_trato_voz`, `t_echo_a_alguien`, `t_fragmento` |

**Cómo se usa.** La apertura de cada ficha dice qué recuerdos mira y en qué orden. Cuando coinciden varios, gana el más
reciente y el más grave (una mentira pesa más que un silencio; dejar a alguien fuera pesa más que una mentira).

**El pueblo habla.** Tres recuerdos corren solos de boca en boca y cambian las aperturas de personas que no estaban:
a quién abrió Daniel la primera noche, si la furgoneta paró o no (`no_freno`) y si se le ha visto con los de Vértice.
Con `pueblo` alto le abren los postigos; con `pueblo` bajo le hablan a través de la puerta cerrada.

## 5. Los infectados hablan

Canon de Josemi (1/12/2026): de día el infectado es una persona normal, manejada por el parásito, con sus recuerdos y
su voz; de noche o a oscuras caza. Esto es lo que eso significa para el guion.

**Qué quiere el parásito.** Tres cosas, siempre las mismas, y las pide con la voz de la persona: **frío, oscuridad y
el monte**. Un infectado, de día, hablando con toda normalidad, empuja hacia una de ellas: que Daniel apague la estufa
(«aquí hace un calor que no se aguanta»), que no encienda la luz del porche («gastas gasolina para nada»), que le abra
de noche, que suba con él hacia Las Peñas, que deje parar la torre. Nunca lo pide dos veces seguidas. Es la versión
«infectado» de cada ficha.

**Tres señales, de menos a más segura** (propuesta para la «señal que permite saberlo»):

| Señal | Cómo se ve | Por qué no basta |
|---|---|---|
| **El cuerpo** | Cojera, manos frías, ropa húmeda, piel gris en la pierna | Tiene falsos positivos a propósito: Fred cojea desde el 79, Tomás va mojado porque es pastor, Matías huele a mina porque trabaja allí |
| **La luz cálida** | No cruzan el cuadro de luz del porche, no se arriman a la estufa, no cogen nada caliente con las manos | Comprobarlo cuesta: tener la bombilla encendida toda la noche es gasolina; invitar a alguien a la estufa es tenerlo dentro |
| **Lo que saben** | Saben cosas que no han podido vivir | Es la única segura, pero solo aparece si Daniel escucha y recuerda quién estaba delante de qué |

**«Lo que supo Manuel, lo sabe la niebla»** (propuesta). El abuelo murió infectado. Por eso los infectados saben cosas
de Daniel y de su abuelo: le llaman «Danielito», saben que «la mina respira», saben dónde escondía la segunda llave.
Y lo que ve un infectado lo saben los demás. Si Daniel hace algo delante de alguien infectado dentro de la cabaña (dar
la dosis, enseñar el cuaderno, hablar con la voz, echar a alguien), **otro** infectado puede mencionarlo días después
sin haber estado. Un sano nunca lo hace. El jugador que lo descubre tiene un método; el que no, tiene miedo. Los seis
hechos con testigo están en el libro de memoria.

La primera lección se da en un sitio seguro: a plena luz, con una puerta por medio, en casa de Maruja (`valdara_vecino`).

**De noche: la bombilla del porche decide.** La decisión silenciosa de cada tarde (`casa_luz_porche`) pasa a ser la
más importante del juego sin que nadie lo diga:

- **Con la bombilla encendida**, un infectado llega a la puerta **como persona**: habla, pide, miente y empuja. Se
  queda un paso fuera del cuadro de luz.
- **Con la bombilla apagada** (por ahorrar, o porque el generador se paró), llega **como cazador**: no llama. Respira
  a la altura de la rodilla. Si Daniel mira por la mirilla, hay un ojo demasiado húmedo que le mira dos segundos, y
  luego la carga contra la puerta (`noche_mirilla`).

**Etapas y caza** (para alinear el hilo de infectados): etapa 1 (cojera, manos frías) nunca caza; etapa 2 solo en
oscuridad total y en interior; etapa 3 o más, de noche y en cualquier sitio sin luz cálida. Así el riesgo de abrir se
puede leer en las señales, y un infectado de etapa 2 acogido en la cabaña es seguro mientras haya estufa y luz, y deja
de serlo la noche que falte la leña.

**Regla de estética.** Se oye más de lo que se ve. Cuatro apoyos en el tejado, una respiración baja, uñas en la madera
a la altura de la rodilla. De día, en las conversaciones, lo que inquieta es lo cerca que están de ser ellos mismos.

## 6. Los diálogos ocurren sobre una imagen 2D

**Decisión de Josemi (1/12/2026).** Solo Fred tiene modelo 3D. En vez de modelar a todo el pueblo, **cada diálogo
ocurre sobre una imagen 2D estática**, como en *No, I'm Not a Human* y *MOLDRISE*. El jugador anda por Valdara en 3D;
al llamar a una puerta o acercarse a alguien, la pantalla pasa a la imagen y se habla sobre ella.

- La imagen enseña al otro **a través de algo**: la reja del mostrador, un biombo con una lámpara detrás, la gatera
  de una puerta, el círculo de la mirilla, el contraluz de unos faros. Encaja con el listón («casi nunca se les ve
  enteros») y hace que la única cara que se ve de cerca pese.
- La versión «infectado» es la misma imagen con dos o tres cambios pequeños: la vela apagada, un paso fuera de la
  luz, la cabeza ladeada hacia el monte. Es la señal del cuerpo y de la luz cálida, puesta donde el jugador puede
  mirarla con calma.
- Solo voz, sin imagen de persona: Salcedo por la emisora, la voz de Vértice, Varela, y quien vaya en la furgoneta
  durante el negro.
- Si falta una imagen, el diálogo funciona igual sobre una tarjeta oscura: la demo no depende de tenerlas todas.

La lista de imágenes, con qué se ve en cada una, sus variantes y su prioridad, está en `guion/IMAGENES.md`: 26 imágenes
base, 15 de ellas imprescindibles. Las hace una persona.

## 7. Personajes: ficha estratégica

Cómo juega cada uno. La versión «infectado» solo se aplica si la semilla o la partida lo han infectado.

**Fred** — *QUIERE* a Julián; para eso necesita las cámaras de Daniel y, luego, a Daniel en la valla. *ESCONDE* que
la figura de la cámara 03 era él y lo que vio en el 79. *PALANCA*: no mirarle la pierna, no decir «Julián» antes que
él, darle la razón en que las cámaras «miran para donde él no puede». *PRECIO*: seguirle es exposición; mentirle se
paga el día que haga falta otra mano para las dos llaves. *Cambia con*: el porche (cuatro aperturas), la cámara 03,
lo que Daniel le contó a Salcedo, si Matías está cerca. *Infectado*: deja de buscar a Julián y empieza a decir que
está «arriba, bien» y que hay que subir a por él de noche.

**Elena** — *QUIERE* gasolina para el generador del dispensario y que nadie mire sus papeles del 79. *ESCONDE* los
certificados y que trató al abuelo. *PALANCA*: dejarse examinar, dar antes de pedir, no preguntar por Manuel la primera
vez. *PRECIO*: lo que sabe cuesta su confianza si se le saca a la fuerza; la confianza vale más (dosis, una segunda
llave, alguien que conteste a la emisora de noche). *Cambia con*: la gasolina, el expediente en la mano de Daniel,
lo que Daniel hizo con Maruja. Contesta con preguntas cuando se la acorrala. *Infectada* (tarde, nunca al principio):
receta frío, «que le dé el aire».

**Salcedo** — *QUIERE* partes verdaderos y saber quién falta; lleva una lista. *ESCONDE* nada: es la medida de lo
honrado. *PALANCA*: decirle la verdad una vez basta para que tutee y abra el archivo. *PRECIO*: lo que sabe Salcedo
lo acaba sabiendo Mara Ríos, porque él da parte hacia arriba sin malicia. *Cambia con*: el primer parte, la emisora
encendida o no de noche, las mentiras (a la segunda te pregunta lo mismo de otra manera). Se le escapa el tú cuando
se asusta: el sábado ya no dice «cambio».

**Remedios** — *QUIERE* no pasar la noche sola y saber si esta vez también van a decir que fue grisú. *ESCONDE* el
sobre de 1979: cobró y firmó callar; se lo llevó Manuel. *PALANCA*: pagar lo justo, aceptarle las galletas, nombrar a
Anselmo solo si ella lo nombró antes. *PRECIO*: fía, y lo fiado se cobra en cama. *Cambia con*: si Daniel le abrió, si
la furgoneta paró, si le debe. *Infectada*: habla de Anselmo en presente y quiere «subirle la cena».

**Tomás** — *QUIERE* nada para él: avisa. Es el único que no pide. *ESCONDE* que ha visto a los del 79 en el monte
todos estos años y nunca dijo nada. *PALANCA*: el perro. Quien trata bien al perro tiene a Tomás. *PRECIO*: acogerle
es acoger al perro, que come, y que gruñe a los infectados antes de que llamen (un detector vivo que también gruñe a
los de dentro). *Infectado*: llega sin perro, o con el perro a veinte metros, sin querer acercarse.

**Matías** — *QUIERE* gasolina: para subir a por Julián o para largarse, según lo que le diga Daniel. *ESCONDE* que
firmó el papel de la empresa. *PALANCA*: ser forastero como él; venir de parte de Fred. *PRECIO*: medio
bidón. *Cambia con*: si Fred se fía de Daniel, si hay trato con Vértice. *Infectado*: repite «nos dijeron que no
bajáramos» y quiere que Daniel suba con él.

**Pilar** — *QUIERE* irse: el coche de línea de las siete no llega. Es el espejo de Daniel, la otra forastera.
*ESCONDE* nada; trae sin saberlo una pista: los dibujos de los niños. *PALANCA*: tratarla de usted el primer día y de
tú el segundo. *PRECIO*: sacarla del valle cuesta dos paradas y puede sacar la niebla con ella. *Infectada*: le llama
«Danielito».

**Maruja y Eusebio** (propuesta) — Ella *QUIERE* leña para el brasero y que nadie sepa que él está en casa. *ESCONDE*
a Eusebio, artillero de la voladura, con la pierna mala desde el miércoles. *PALANCA*: no pedirle que abra. *PRECIO*:
leña, y cargar con saberlo. Él, de día, es la primera lección de «lo que saben».

**La voz de Vértice** — *QUIERE* que Daniel no apague nada y no apunte nada. *ESCONDE* quiénes son y quién está con
ellos. *PALANCA*: la tiene ella (bidones). *PRECIO*: cada favor es `lealtad_vertice`. Protocolo, demasiado tranquila;
se le escapa un dato técnico cuando la torre ha fallado.

**Los de los monos blancos** — no hablan. Uno mira dos segundos y sigue cargando.

**Mara Ríos** (sábado) — *QUIERE* la torre, las comunicaciones y lo que dejó Manuel. *ESCONDE* que quieren las
muestras para ellos. *PALANCA*: no hay; las palancas las trae ella (bidones, médicos, no mirar la pierna de Daniel).
Sabe de Daniel exactamente lo que Daniel haya dejado saber a otros.

**Varela** (domingo, fuera de la demo; en la demo, solo su nombre en la tele y su voz al final).

## 8. Caminos a los finales

Los finales son del lunes 16; la demo siembra. Cada desenlace tiene tres caminos o más y ninguna decisión lo abre sola.

| Desenlace | Lo que pide | Caminos que se siembran en la demo |
|---|---|---|
| **A · Aire limpio** | 6 piezas, el cuaderno en manos de Daniel o de Elena, y Elena o Fred vivos | (1) Casa del abuelo con Fred, que lee los planos · (2) casa del abuelo con Elena, que se queda el cuaderno · (3) solo, eligiendo el cuaderno y juntando piezas por el pueblo: expediente, Eusebio, Tomás. En los tres, además: no dejar que Fred baje solo a la valla, o haber ganado a Elena |
| **B · Pueblo cerrado** | Lealtad a Vértice o al Gobierno, o el cuaderno entregado | (1) Vértice: contestar a la voz, borrar cintas, el sobre, el trato de los bidones · (2) Gobierno: guardar la cinta de las cajas, contar todo a Salcedo, aceptar a Mara · (3) por necesidad: quedarse sin gasolina y aceptar la de quien la ofrezca |
| **C · Los que se van** | `pueblo` alto | (1) Abrir la puerta noche tras noche · (2) dar: gasolina a Elena, leña a Maruja, la tienda abierta para todos · (3) sacar gente: llevar a Pilar, subir enfermos al cuartel |
| **D · Turno de noche** | No decidir, o lealtad al pueblo con el cuaderno guardado o quemado | (1) No bajar a casa del abuelo · (2) guardarlo todo y no contar nada a nadie · (3) rechazar los dos tratos y quedarse solo en la torre |
| **E · Ceniza** | Purgar sin cumplir lo de A | (1) Saber poco y actuar igual · (2) haber perdido a Fred y a Elena · (3) haber destruido o entregado el cuaderno |

Finales de perdición: la transformación (exposición alta por apurar la luz y bajar a la galería), el asesinato por una
decisión propia (abrir con la bombilla apagada, tener dentro a un infectado la noche que falta la leña) y el umbral
(ánimo hundido por aislarse; ver `umbral_radio`).

**Días 15 y 16, en esquema.** Domingo 15: Varela se presenta y pone precio a todo lo que Daniel tenga del abuelo; la
noche larga, con más gente pidiendo cama que camas hay (quién llama depende de a quién se abrió, se fió, se sacó o se
dejó en los tres días anteriores). Lunes 16: las tres decisiones de giro (cuaderno, última dosis, palanca).

## 9. Cuentas honradas de variedad

Sin inflar. En los tres días de la demo:

- Reparto de salud de 6 vecinos decidido por la semilla (Fred y Elena fijos al empezar): 3⁴ = **81** repartos.
- Rasgos de semilla (qué noticia sigue la tele, qué día aparece el primer muerto, quién guarda la copia del expediente, qué recurso escasea): unas **36** combinaciones.
- El porche de Fred: **4** salidas.
- Qué tres paradas se hacen cada día, entre seis: 20 por día, **8.000** en tres días.
- Unas 25 decisiones con tres opciones de media que una partida llega a tomar.

Multiplicado sale un número con más de veinte cifras, pero eso es aritmética, no juego: muchas combinaciones se
parecen. Lo que importa es cuántas partidas **se sienten** distintas, y eso lo dan las capas: cada conversación de
pueblo tiene de 3 a 5 aperturas, 2 o 3 fondos y 2 o 3 tratos (de 12 a 45 versiones reconocibles cada una), y cada
partida ve 8 de unas 20. Con eso, que dos jugadores vean la misma partida es imposible en la práctica, y que un jugador
repita la suya también: en la segunda vuelta elegirá otras paradas y sabrá cosas que cambian lo que pregunta. El hilo
`caminos` lo medirá con el simulador (partidas distintas por huella, cartas vistas por partida, caminos por final) y
los números reales sustituirán a esta estimación.

## 10. Lo que necesita el motor

Para el hilo `caminos`, con cambios mínimos y marcados. No se toca el contrato `IEstadoPartida`.

1. **`pieza:<id>`**: pone `sabe_<id>` y suma 1 a `verdad` solo la primera vez. Condición `pieza:<id>` y `!pieza:<id>`.
2. **Contadores**: efecto `cuenta:<id>+1`; condición `cuenta:<id>>=N`.
3. **Efectos condicionales**: `si(<condición>):<efecto>`, para no duplicar opciones.
4. **Banderas de la puerta por vecino**: al resolver una visita, `<vecino>_acogido`, `<vecino>_manta` o `<vecino>_fuera`, y `c_abrio` o `c_no_abrio`.
5. **Testigos**: efecto `testigo:<hecho>`; guarda si en ese momento había dentro alguien infectado. Condición `testigo:<hecho>:infectado`.
6. **Paradas**: contador de paradas del día en Valdara (tres con luz; la cuarta activa `noche_fuera`). Algunas escenas cuestan dos.
7. **Rasgos de semilla**: `rasgo:<id>==<valor>` como condición.
8. **Variantes de texto y de opciones** por condición en cartas, igual que ya tienen los diálogos.

## 11. Lo que Josemi tiene que aprobar

**Aprobado el 1/12/2026:**

1. Las tres paradas por día en Valdara.
2. La señal del infectado en tres niveles (el cuerpo, la luz cálida, lo que saben) y «lo que supo Manuel, lo sabe la niebla».
3. La bombilla del porche como lo que decide si un infectado llega hablando o cazando.
4. Los diálogos sobre una imagen 2D estática (apartado 6), en lugar de modelar a los personajes.

**Pendiente:**

5. Las etapas: quién caza y cuándo (apartado 5).
6. Maruja y Eusebio como «el vecino» del viernes, y Eusebio como artillero de la voladura.
7. Que Mara Ríos cierre la demo y que la última voz sea la de Varela.
8. El tratamiento de `umbral_radio` (lo exige el canon; ya estaba pendiente en el hilo de finales).
9. El pasado de Daniel (`guion/PASADO_DANIEL.md`, apartado 8): sobre todo, que Julián fue su compañero de pupitre.
10. El texto de las cartas de Sofía (`guion/CARTAS_SOFIA.md`).

## 12. Quién construye qué

| Hilo | Del guion le toca |
|---|---|
| `caminos` | El apartado 10, las cartas de `EVENTOS.md` y la medición de variedad |
| `cabana-furgoneta` | `tele_dia`, `manana_puerta`, `tarea_generador`, `tarea_estufa`, los eventos `furgo_*`, `tarde_campana`, `tarde_ultima_parada` |
| `valdara-degrada` | Los diálogos `valdara_*`, `salcedo_ventanilla`, `matias_surtidor`, `casa_abuelo` y los eventos `valdara_*` |
| `infectados` | El apartado 5 (etapas, bombilla, mirilla) y los eventos `noche_tejado`, `noche_mirilla`, `noche_luz_baja`, `noche_generador` |
| `animo` | `umbral_radio`, `noche_ventana`, `noche_cama_vacia` y las cartas de pensamientos (se diseñan en la versión 2) |
| `guardado-menu` | `demo_cierre` y el aviso de contenido |
| `dialogos-2` (hilo nuevo, por lanzar) | Que la pantalla de diálogo enseñe la imagen 2D (campo `imagen`, `Assets/Resources/Retratos/`), y los diálogos `fred_julian`, `fred_plan`, `fred_valla`, `salcedo_manana`, `puerta_hablar`, `mara_llegada` y la voz |

Cada texto escrito vuelve al coordinador, que lo compara con su ficha antes de darlo por `revisado`.
