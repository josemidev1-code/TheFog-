# EVENTOS 3 — el arco en tres tramos

> Hilo **eventos-2** (coordinador-diseñador), 2/12/2026. Encargo de Josemi: «invéntate eventos para el early game, el mid game y el end game, muchísimos y de gran calidad».
> Generado por `tools/eventos/eventos3.py` (fuente única: no se edita a mano). Sigue a `EVENTOS_2.md` (68 eventos del hilo «eventos») sin repetirlos.
> Contrato `IEstadoPartida` sin tocar; ritmo de `_motor.json` sin tocar (2 mañana · 2 Valdara · 2 tarde · 1 noche · 1 madrugada).

## 1. El arco

| Tramo | Días | Lo que siente el jugador | Lo que está prohibido |
|---|---|---|---|
| **Early** | jueves 12 (día 1), algún evento hasta el viernes | Rutina, naturaleza, el polvo de la explosión, frío, un pueblo que se lame las heridas. Pequeñas rarezas sin significado todavía: hormigas en noviembre, una grieta en el cristal, aire tibio que sale del suelo. | Ni un infectado ni sus señales (pierna, respiración, luz). Lo raro es del monte y de la mina, no de las personas. |
| **Mid** | viernes y sábado (días 2–3) | El pueblo se degrada, la confianza se rompe, aparecen rastros. Lo raro ya es de las personas: falta comida, una venda tendida, alguien que no duerme. Siempre de lejos, a medias, contado por otros. | Sustos baratos. Nada salta; todo se queda quieto demasiado rato. |
| **End** | sábado noche → lunes 16 (días 3–5 del motor; el juego completo cierra el lunes con los finales) | Presencias, pérdidas, decisiones sin vuelta. Lo pequeño del jueves vuelve cambiado: la fecha en el polvo, la grieta que llega al marco, la vela, el perro, la gorra de Fred. | Explicar el misterio: las piezas solo se dan donde el canon lo permite (aquí, solo `p_elegido` por el camino «Danielito»). |

**Días 6–7.** El motor llega al día 5 (lunes 16), que es donde el juego completo se cierra con los finales. No se amplía: el end vive en sábado noche, domingo y lunes.

## 2. Cadenas (se abren días después)

- **El cristal:** `e_man_grieta` (jueves) → `m_man_grieta_crece` (+1 día) → `m_noc_grieta_silba` (esa noche) → `f_mad_grieta` (+1 día).
- **La hoguera:** `m_man_humo` → `m_dia_hoguera` (esa mañana) → `f_dia_quema_animales` (domingo/lunes; la manta de la vieja enlaza con el entierro y la viuda).
- **El perro de Tomás:** `m_man_perro_solo` → `m_noc_perro_pared` (esa noche) → `f_mad_perro` (+1 día).
- **La vela:** `m_noc_vela` → `m_mad_vela` (esa madrugada) → `f_man_cera` (+1 día).
- **El agua:** `m_man_agua_cortada` → `f_tar_alambre` (+1 día).
- **El mozo:** `e_via_autostop` (viaje del jueves) → `m_dia_mozo_papel` (+1 día).
- **Fred:** `f_noc_golpes_fred` → `f_man_gorra` (+1 día).
- **Memoria sin cadena explícita** (se sembró una bandera y otra carta la lee días después): `fecha_en_polvo` → `f_man_fecha_polvo`; `conto_crujidos` → `m_noc_crujidos`; `piso_nieve` → matiz de `f_man_huellas_cuatro`; `busco_r12` → `f_dia_guante`; `anillo_manantial` / `cartel_ramiro` / `salvo_manta` → `f_dia_viuda`; `ayudo_bar` → matiz de `f_dia_ultima_ronda`.

## 3. Lo que depende de propuestas sin aprobar

- `f_mad_recuerdo` y `f_tar_fotos` (el abuelo, la foto delante de la torre): `PASADO_DANIEL`.
- `f_mad_dormido`, variante de Pilar infectada: da `p_elegido` por el camino canon «un infectado que le llama Danielito» (GUION_MAESTRO). Canon aprobado, pero conviene que Josemi lo vea: es la única pieza que da esta baraja.

## 4. Los eventos


## Early: el jueves, después de la explosión y antes de que nada se tuerza


### Mañana (cabaña) (8)

#### `e_man_polvo` — Polvo gris (silenciosa)

Cuándo: días 1 · peso 6. Condiciones: ninguna.

> En el alféizar, en el capó de la furgoneta, en la barandilla del porche: una capa de polvo gris, finísimo, como harina sucia.
>
> Ayer no estaba. Viene de la mina.

- Si `rasgo:tiempo==llovizna`: «La llovizna lo ha convertido en barro en las esquinas: regueros grises que bajan por el cristal como si el cristal llorase ceniza.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Limpiarlo con un trapo» | `bandera:limpio_polvo` | El trapo queda negro. El polvo no huele a nada. Lo sacudo lejos del porche. |
| «Escribir la fecha con el dedo» | `bandera:fecha_en_polvo` | Escribo «12-XI» en el capó. Las letras se quedan muy limpias, como un sitio por donde no ha pasado el tiempo. |
| «Dejarlo» | — | Que lo limpie la lluvia. No llueve. |

_Nota:_ Siembra fecha_en_polvo (la lee f_man_fecha_polvo)

#### `e_man_grieta` — Una grieta en el cristal (recursos)

Cuándo: días 1 · peso 6. Condiciones: ninguna.

> Con la luz de la mañana la veo: una grieta en el cristal de la ventana del cuartel, de la esquina hasta casi el centro. Fina como un pelo.
>
> Anoche no estaba. El estampido del miércoles llegó hasta aquí.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Tapar la grieta con esparadrapo» | `bandera:grieta_tapada` · abre `m_man_grieta_crece` al día siguiente | Dos tiras de esparadrapo en cruz. Queda feo. Queda. |
| «Dejarla» | `bandera:grieta_abierta` · abre `m_man_grieta_crece` al día siguiente | Paso el dedo por encima. No corta. Todavía. |

_Nota:_ Cadena del cristal: e_man_grieta → m_man_grieta_crece → m_noc_grieta_silba → f_mad_grieta

#### `e_man_estorninos` — Estorninos (silenciosa)

Cuándo: días 1, 2 · peso 5. Condiciones: ninguna.

> Pasa una bandada de estorninos tan grande que oscurece el porche. Van hacia el sur, todos a la vez, cambiando de forma como humo.
>
> No hacen ruido. Una bandada así siempre hace ruido.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Mirar hasta que se van» | `medida:animo+1` | Tardan casi un minuto en pasar. Cuando se van, el cielo se queda más grande. |
| «Apuntarlo en el parte» | `bandera:parte_estorninos` | «09:15. Bandada de estorninos hacia el S. Numerosa. Sin incidencias.» Sin incidencias. |
#### `e_man_agua_te` — Agua color té (recursos)

Cuándo: días 1, 2 · peso 5. Condiciones: `!bandera:bebio_fuente`.

> Abro el grifo y sale agua turbia, de color té. Dejo correr. Sigue saliendo así.
>
> El depósito se llena del manantial de arriba. El manantial sale del monte.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Hervirla antes de usarla» | `recurso:lena-1` · `bandera:hierve_agua` | La hiervo en la olla grande. Al enfriarse deja un poso gris en el fondo, como arena muy fina. |
| «Usarla así» | `medida:exposicion+1` · `bandera:bebio_agua_turbia` | Sabe a hierro y a piedra mojada. Bebo medio vaso y tiro el resto. |
| «Tirar de las botellas» | `recurso:comida-1` | Abro una de las botellas de agua de la despensa. Las cuento: quedan menos de las que creía. |
#### `e_man_hormigas` — Hormigas en noviembre (silenciosa)

Cuándo: días 1 · peso 3. Condiciones: ninguna.

> Una fila de hormigas entra por la rendija del zócalo y cruza el suelo del cuartel en diagonal. En noviembre no hay hormigas.
>
> Van todas al mismo rincón: el que da al monte.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Seguir la fila» | `bandera:siguio_hormigas` | En el rincón no hay comida, ni agua, ni nada. Se amontonan contra la pared, quietas, como si escucharan. |
| «Echar agua caliente» | `recurso:lena-1` | Echo un cazo de agua hirviendo. La fila se deshace. Al rato, otra fila, por otro sitio, al mismo rincón. |
| «Dejarlas» | — | Que vayan donde quieran. Yo también me iría. |
#### `e_man_carta_sofia` — El sobre de la mesa (identidad)

Cuándo: días 1, 2 · peso 4. Condiciones: `!bandera:carta_quemada`.

> El sobre para Sofía sigue de pie contra el flexo. Con el sello puesto. Sin echar.
>
> Lo cojo. Pesa lo mismo que una hoja.

- Si `bandera:carta_sofia`: «Ahora lleva también la posdata. Por eso pesa un poco más.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Releer lo que puse» | `bandera:releyo_carta_daniel` · `medida:animo-1` | No la abro. No hace falta: me la sé. La vuelvo a dejar contra el flexo, un poco más torcida. |
| «Meterla en el bolsillo de la chaqueta» | `bandera:carta_en_bolsillo` | Si bajo al pueblo, igual alguien sabe cuándo abren el puente. |
| «Dejarla donde está» | — | Ahí lleva dos semanas. Le queda bien. |
#### `e_man_desayuno` — Huevos (cotidiana)

Cuándo: días 1, 2 · peso 4. Condiciones: ninguna.

> Quedan cuatro huevos en la despensa. Las yemas, al freírlos, salen muy pálidas, casi blancas.
>
> Las gallinas de abajo no comen bien desde hace días, me dijo alguien en el pueblo.

- Si `vecino:fred:dentro`: «Fred se come el suyo de pie, mirando la ventana. Dice que en el cuartel, de chaval, los huevos eran amarillos. Que los de aquí son de otra cosa.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Freírlos todos» | `recurso:comida-1` · `medida:animo+1` | Los mojo con pan duro. Por primera vez en días, como sentado. |
| «Freír uno y guardar tres» | — | Uno. Con sal. Los otros tres, al fondo, como si fueran de otro. |
#### `e_man_campana_viento` — Las campanillas del porche (silenciosa)

Cuándo: días 1 · peso 3. Condiciones: ninguna.

> Las campanillas de latón del porche, las que dejó el vigilante de antes, se mueven solas. No hay viento.
>
> Bueno: hay un poco. Sale de abajo, del suelo, tibio.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Descolgarlas» | `bandera:quito_campanillas` | Las guardo en un cajón, envueltas en un trapo para que no suenen. Suenan igual cuando cierro el cajón. |
| «Ponerme donde sale el aire» | `bandera:noto_aire_tibio` | Me agacho junto a la tabla suelta del porche. Sale aire templado, que huele a sótano. Huele a mina. |

_Nota:_ Pista de p_niebla sin dar la pieza


### Viaje (la furgoneta, en el negro) (3)

#### `e_via_vacas` — Vacas en la carretera (cotidiana)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> En el negro, la furgoneta frena en seco. Un mugido, otro, cencerros. Vacas: un rebaño entero cruzando sin prisa.
>
> Nadie las guía. Una se para delante del parachoques y me mira con los ojos muy abiertos.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Tocar la bocina» | — | La bocina suena enorme en el valle. Se apartan despacio, como ofendidas. |
| «Esperar a que pasen» | `medida:animo+1` | Paso el tiempo contando cencerros. Diecinueve. Ni un pastor. |
#### `e_via_piedras` — Piedras en la calzada (recursos)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> Un golpe seco debajo de la furgoneta. Luego otro. Freno. Al bajar, a tientas: la calzada llena de piedras del talud, sueltas desde el miércoles.
>
> Algunas son del tamaño de una cabeza.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Quitarlas a mano» | `bandera:quito_piedras` · `medida:pueblo+1` | Tardo un cuarto de hora. Me sangra un nudillo. Si mañana pasa alguien, pasará. |
| «Esquivarlas despacio» | — | Paso rozando el borde. Algo rasca los bajos. Sigo. |
#### `e_via_autostop` — Un mozo en la cuneta (confianza)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> En el negro: la furgoneta frena, un portazo, una voz joven, sin aliento. Un mozo de la mina, dice, de los de la limpieza. Que le baje hasta el cruce.
>
> Huele a gasoil y a sudor. Habla todo el rato.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Llevarle hasta el cruce» | `bandera:llevo_mozo` · `medida:pueblo+1` · abre `m_dia_mozo_papel` al día siguiente | Me cuenta que los de arriba les hicieron firmar un papel antes de bajar. Que él no sabe leer bien. Se baja en el cruce sin dar las gracias. |
| «Decirle que no puedo» | — | Se queda en la cuneta. Por el espejo, nada: negro. Pero lo oigo andar detrás un rato. |

_Nota:_ Pista de p_voladura (el papel que les hicieron firmar) sin dar la pieza; abre m_dia_mozo_papel


### Día (Valdara) (9)

#### `e_dia_campanas` — Toque de difuntos (silenciosa)

Cuándo: días 1 · peso 5. Condiciones: ninguna.

> Las campanas de la iglesia tocan a muerto. Lento, una y otra, con mucho hueco entre medias.
>
> En la plaza la gente se para a escuchar. Nadie sabe decirme por quién.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Preguntar en el atrio» | `bandera:pregunto_difuntos` | «Por los de la mina, por quién va a ser.» «¿Cuántos?» La mujer se encoge de hombros: «Los que no han bajado.» |
| «Quitarme la gorra y seguir» | `medida:pueblo+1` | Un viejo me ve quitármela y asiente. Aquí eso basta. |
#### `e_dia_cola_tienda` — La cola de la tienda (recursos)

Cuándo: días 1 · peso 5. Condiciones: ninguna.

> Hay cola en la tienda de Remedios hasta la esquina. La gente compra velas, pilas, latas, cerillas. Lo que compra la gente cuando no sabe qué va a pasar.
>
> Una vieja con bastón no se tiene en pie.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Cederle mi sitio» | `medida:pueblo+1` · `bandera:cedio_sitio` | Me lo agradece con un apretón de mano que no esperaba de unos dedos tan finos. Me toca esperar veinte minutos más. |
| «Coger pilas y salir» | `recurso:pilas+1` · `recurso:comida-1` (pide `recurso:comida>=1`) | Pago lo que me piden sin mirar el cambio. Alguien murmura detrás de mí. |
| «Irme sin comprar» | — | Ya volveré cuando haya menos gente. No habrá menos gente. |
#### `e_dia_escaparate` — El escaparate del bar (confianza)

Cuándo: días 1 · peso 5. Condiciones: ninguna.

> El escaparate del bar reventó con el estampido del miércoles. El dueño barre los cristales a la acera, con una colilla apagada en la boca.
>
> Me mira sin decir nada.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Ayudarle a barrer» | `medida:pueblo+1` · `bandera:ayudo_bar` | Barremos sin hablar. Al acabar me pone un café con coñac y no me deja pagarlo. |
| «Preguntarle qué oyó» | `bandera:pregunto_estampido` | «Dos golpes», dice. «Uno abajo y uno arriba. Como cuando se carga doble.» Luego se calla, como si hubiera hablado de más. |
| «Seguir» | — | Sus cristales; su acera. |

_Nota:_ «Como cuando se carga doble»: pista de p_voladura sin dar la pieza

#### `e_dia_alcantarilla` — Aire caliente (silenciosa)

Cuándo: días 1, 2 · peso 4. Condiciones: ninguna.

> Tres niños echan piedras por la rejilla de una alcantarilla. De la rejilla sale vaho, en noviembre, como de una boca.
>
> Uno acerca la mano y la retira riéndose: «¡Quema!»


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Mandarlos a casa» | `bandera:echo_ninos_rejilla` | Se van corriendo y riéndose. Me quedo yo. El vaho huele a carbón mojado. |
| «Acercar la mano yo también» | `bandera:noto_aire_tibio` | No quema: templa. Sale con un ritmo lento, como una respiración muy grande. |

_Nota:_ Pista de p_niebla sin dar la pieza

#### `e_dia_matanza` — Matanza (cotidiana)

Cuándo: días 1 · peso 4. Condiciones: ninguna.

> En un corral de la calle de abajo están de matanza. San Martín ya pasó, pero la mataron igual. Huele a sangre caliente y a cebolla.
>
> Una mujer con mandil me ve mirar y me ofrece una morcilla envuelta en papel de periódico.

- Si `bandera:se_sento_bar`: «Me conoce del bar. «El que se sentó en la silla de Anselmo», dice, y se ríe sola.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Aceptarla» | `recurso:comida+1` · `medida:pueblo+1` | Está caliente todavía. «Para el de la torre», le dice a otra. «Que está muy flaco.» |
| «Darle las gracias y no cogerla» | — | Insiste dos veces. A la tercera se encoge de hombros y se la da al perro. |
#### `e_dia_polvo_lata` — La mujer del polvo (silenciosa)

Cuándo: días 1 · peso 3. Condiciones: ninguna.

> En un portal, una mujer barre el polvo gris del escalón. No lo tira. Lo recoge con la mano y lo mete en una lata de pimentón vacía.
>
> Cierra la tapa con cuidado, como quien guarda algo de un muerto.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Preguntarle para qué» | `bandera:pregunto_lata_polvo` | «En el setenta y nueve también cayó», dice. «Y luego nadie se acordaba. Yo me acuerdo.» Me enseña un estante con más latas. |
| «Pasar de largo» | — | La oigo cerrar la puerta con dos vueltas de llave. |

_Nota:_ Pista de p_grisu (el 79) sin dar la pieza

#### `e_dia_nieto` — Las manos de Manuel (identidad)

Cuándo: días 1, 2 · peso 4. Condiciones: ninguna.

> Un viejo con boina me para a la puerta del estanco. Me coge la mano sin pedir permiso y la gira.
>
> «Tú eres el nieto de Manuel. Tienes sus manos. Manos de no haber picado nunca.»


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Preguntarle por el abuelo» | `bandera:pregunto_abuelo_viejo` | «Manuel subía cuando los demás bajaban», dice. «Siempre al revés.» No dice más. Me suelta la mano. |
| «Decirle que se confunde» | `bandera:nego_abuelo` | «Eso dijo él también, una vez», contesta, y se va riéndose sin dientes. |
#### `e_dia_guardia_civil` — El Land Rover (silenciosa)

Cuándo: días 1 · peso 3. Condiciones: ninguna.

> Un Land Rover de la Guardia Civil cruza la plaza despacio, sin parar. Dentro, dos tricornios y uno de paisano que mira las ventanas una por una.
>
> Sigue hacia la pista de la mina.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Apuntar la matrícula» | `bandera:apunto_land_rover` | PM-, y luego un número que no me da tiempo a ver entero. Lo apunto igual. |
| «Meterme en el bar» | — | Desde el bar, por el cristal que queda, lo veo perderse en la niebla de la pista. |
#### `e_dia_cartero` — El cartero (cotidiana)

Cuándo: días 1, 2 · peso 3. Condiciones: ninguna.

> El cartero está sentado en el poyo de correos, con la cartera vacía en las rodillas.
>
> «No hay correo. Ni entra ni sale. El puente.»


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Preguntar cuándo abren» | `bandera:hablo_cartero` | «Dicen que el lunes. Dijeron el martes que el miércoles.» Escupe a un lado. |
| «Darle la carta por si acaso» | `bandera:carta_al_cartero` (pide `bandera:carta_en_bolsillo`, `!bandera:carta_sale`) | La mira, la gira, ve la dirección de Zamora. «La guardo yo. En cuanto abran.» La mete en la cartera vacía. |

_Nota:_ carta_al_cartero: otra forma de que la carta salga, sin cambiar la línea del cierre (que sigue leyendo carta_sale)


### Tarde (cabaña) (7)

#### `e_tar_lena` — Partir leña (cotidiana)

Cuándo: días 1, 2 · peso 5. Condiciones: `!bandera:hacha_dentro`.

> Me paso la tarde partiendo leña detrás del cuartel. El hacha se hunde, se atasca, se suelta. Al rato tengo las manos ardiendo y la cabeza vacía.
>
> Es lo mejor que me ha pasado en días.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Seguir hasta que oscurezca» | `recurso:lena+1` · `medida:animo+1` | Apilo la leña contra la pared. Huele a resina. Por la noche me duelen hasta los dientes. |
| «Parar a mitad» | `recurso:lena+1` | Suficiente para dos noches. Me siento en el tajo a mirar cómo cae la luz. |
#### `e_tar_carta_ajuste` — La carta de ajuste (silenciosa)

Cuándo: días 1 · peso 4. Condiciones: `!bandera:torre_sin_corriente`.

> La tele no da nada. Solo la carta de ajuste, con su pitido, a toda la tarde.
>
> Me siento delante igual, con el café, como si fuera a empezar algo.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Quedarme mirando» | `medida:animo-1` · `bandera:miro_carta_ajuste` | Al rato los colores de la carta se me quedan en los ojos aunque cierre. El pitido se me mete en la cabeza. |
| «Apagarla» | — | El punto blanco tarda en apagarse. Luego, el silencio, que es peor. |
#### `e_tar_prismaticos` — La columna (identidad)

Cuándo: días 1 · peso 5. Condiciones: ninguna.

> Desde la barandilla de la torre, con los prismáticos: sobre la mina sigue habiendo una columna de polvo, quieta, como pintada en el cielo.
>
> Un día y medio después. El polvo no se queda quieto un día y medio.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Apuntarlo en el parte con hora» | `bandera:parte_columna` | «16:40. Columna de polvo persistente sobre la explotación. Sin dispersión.» Lo leo tres veces. No sé a quién se lo mando. |
| «Bajar los prismáticos» | — | A simple vista no se ve. Solo se ve si se mira. |
#### `e_tar_berrea` — Un ciervo tarde (silenciosa)

Cuándo: días 1, 2 · peso 4. Condiciones: ninguna.

> Desde el monte, un bramido largo, ronco. Un ciervo en berrea, en noviembre, cuando la berrea ya pasó hace un mes.
>
> Otro le contesta más abajo. Luego, nada.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Escuchar a ver si vuelve» | `bandera:oyo_berrea` | No vuelve. Pero el monte se queda escuchando conmigo. |
| «Volver a lo mío» | — | Cosas del monte. El monte tiene muchas. |
#### `e_tar_puesta` — Rojo (cotidiana)

Cuándo: días 1 · peso 4. Condiciones: ninguna.

> El sol se pone rojo, de un rojo que no he visto nunca, por el polvo que hay en el aire. Durante cinco minutos el monte entero parece de cobre.
>
> Desde la cocina se ve todo.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Salir al porche a verlo» | `medida:animo+1` | Me quedo hasta que se apaga. Durante cinco minutos se me olvida para qué estoy aquí. |
| «Seguir con la cena» | — | Lo veo por la ventana, a trozos, entre la sartén y el plato. |
#### `e_tar_lentejas` — Lentejas (recursos)

Cuándo: días 1, 2 · peso 4. Condiciones: ninguna.

> Pongo lentejas a remojo desde la mañana y a la tarde las cocino con lo que hay: media cebolla, un hueso de jamón, pimentón.
>
> La cocina se llena de vapor y de algo parecido a una casa.

- Si `dentro:alguien>=1`: «Los de dentro rondan la olla como gatos. Nadie pregunta. Todos esperan.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Hacer olla para dos días» | `recurso:comida-1` · `medida:animo+1` · `bandera:olla_lentejas` | Me sale demasiado. Mejor. Mañana sabrán mejor. |
| «Hacer solo un plato» | — | Un plato justo. Lo como de pie. |
#### `e_tar_radio_pilas` — La radio de pilas (cotidiana)

Cuándo: días 1, 2 · peso 3. Condiciones: ninguna.

> La radio de pilas del cajón, la pequeña, se ha quedado sin voz. Le doy golpes. Le quito y le pongo las pilas.
>
> Quiero oír un partido, un parte, una canción. Lo que sea que no sea esto.

- Si `vecino:fred:dentro`: «Fred me la quita de las manos, le saca las pilas, las calienta un rato con el aliento y vuelve a ponerlas. Funciona. «Truco de cuartel», dice.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Gastar pilas nuevas» | `recurso:pilas-1` · `medida:animo+1` (pide `recurso:pilas>=1`) | Sale un locutor de Radio Nacional hablando de fútbol. Nunca me ha gustado el fútbol. Me lo escucho entero. |
| «Dejarla» | — | La guardo en el cajón. Tarde de silencio. |

### Noche (7)

#### `e_noc_lechuza` — La lechuza (silenciosa)

Cuándo: días 1, 2 · peso 5. Condiciones: ninguna.

> Encima del tejado, un chillido largo, áspero. Una lechuza. Otro, más cerca de la chimenea.
>
> De crío me dijeron que cuando una lechuza chilla encima de una casa es que alguien dentro se va a morir.

- Si `dentro:alguien>=1`: «Alguien en el cuartel se da la vuelta en el catre y dice, en sueños o no: «Lechuza.» Nada más.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Salir con la linterna a espantarla» | `recurso:pilas-1` (pide `recurso:pilas>=1`) | La veo un segundo, blanca, enorme, en el canalón. Se va sin ruido. Las alas no hacen ningún ruido. |
| «Quedarme dentro» | — | Chilla dos veces más. Luego, se va o se calla. |
#### `e_noc_estrellas` — Estrellas (cotidiana)

Cuándo: días 1 · peso 5. Condiciones: `niebla<=1`.

> La noche ha salido limpia. Sin niebla, sin nubes. Desde el porche se ve la Vía Láctea entera, como un brochazo de cal.
>
> Hace un frío que corta.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Quedarme un rato con la manta» | `medida:animo+1` | Cuento siete estrellas fugaces. No pido nada. No sé a quién. |
| «Entrar» | — | Echo un último vistazo desde la puerta. El monte, negro, más negro que el cielo. |
#### `e_noc_jabalies_cubo` — Jabalíes en la basura (recursos)

Cuándo: días 1, 2 · peso 5. Condiciones: ninguna.

> Un estruendo detrás del cuartel. El cubo de la basura, por el suelo. Gruñidos, cosas que ruedan. Jabalíes: una piara.
>
> Comen de todo. Y se llevan lo que no comen.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Salir con la linterna y gritar» | `recurso:pilas-1` · `bandera:espanto_jabalies` (pide `recurso:pilas>=1`) | La linterna les pilla los ojos verdes. Se van al trote, sin prisa, como quien sabe que va a volver. |
| «Dejarlos» | `recurso:comida-1` | Por la mañana falta un saco de patatas que estaba fuera. Y hay hoyos por todas partes. |

_Nota:_ Naturaleza del early (Josemi: «al principio, animales»)

#### `e_noc_solitario` — Un solitario (cotidiana)

Cuándo: días 1, 2 · peso 4. Condiciones: ninguna.

> Saco la baraja española del cajón y hago un solitario en la mesa de la cocina, como hacía mi madre los domingos.
>
> Si sale, mañana será un buen día. Eso decía ella.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Jugar hasta que salga» | `medida:animo+1` · `bandera:solitario_salio` | A la cuarta sale. Lo dejo puesto en la mesa, para que lo vea el que se levante. |
| «Hacer trampa» | `bandera:solitario_trampa` | Muevo un caballo donde no va. Sale. No sirve de nada y lo sé. |
| «Recogerlo a medias» | — | Se queda el as de espadas boca arriba. Lo dejo así. |
#### `e_noc_brasas` — Avivar o ahorrar (recursos)

Cuándo: días 1, 2 · peso 4. Condiciones: `recurso:lena>=2`.

> La estufa baja. Si echo dos troncos, estaremos calientes hasta el alba. Si echo uno, a las cuatro hará frío.
>
> El montón de leña es más pequeño de lo que era el lunes.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Echar dos» | `recurso:lena-1` · `medida:animo+1` | La chapa se pone roja. Me duermo con la cara caliente. |
| «Echar uno y abrigarme» | — | Me pongo la chaqueta encima de la manta. A las cuatro me despierta el frío, puntual. |
#### `e_noc_calcetines` — Calcetines (cotidiana)

Cuándo: días 1 · peso 3. Condiciones: ninguna.

> Pongo los calcetines mojados a secar en la barra de la estufa. El vapor huele a lana y a pies.
>
> Es lo más doméstico que he hecho desde que llegué.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Darles la vuelta cada rato» | `medida:animo+1` | Por la mañana están tiesos y calientes. Me los pongo como si fueran un regalo. |
| «Olvidarlos» | `bandera:calcetin_quemado` | Huele a quemado a medianoche. Uno tiene un agujero con el borde negro. |
#### `e_noc_crujidos` — La casa se enfría (silenciosa)

Cuándo: días 1 · peso 3. Condiciones: ninguna.

> Apago el quinqué. Al enfriarse, la cabaña cruje: un tronco, otro, la viga del techo. Cada noche igual, a esta misma hora.
>
> Esta noche cuento.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Contar los crujidos» | `bandera:conto_crujidos` | Diecisiete. Los apunto en el margen del diario. Mañana veré si son diecisiete otra vez. |
| «Taparme y no contar» | — | Uno, dos… Me duermo antes del cinco. |

_Nota:_ Siembra conto_crujidos (la lee m_noc_crujidos)


### Madrugada (6)

#### `e_mad_galeria` — Un sueño con galería (identidad)

Cuándo: días 1, 2 · peso 4. Condiciones: `noche en vela (rasgo vela)`.

> Sueño que ando por una galería con la lámpara de carburo de mi abuelo. El techo baja cada vez más. Al final hay una puerta de madera con un número pintado: 7.
>
> Me despierto con el olor del carburo en la nariz.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Apuntarlo antes de que se me olvide» | `bandera:sueno_siete` | «Galería. Puerta. 7.» Por la mañana no recuerdo haberlo escrito. |
| «Levantarme a por agua» | — | El olor se va con el agua. El número no. |

_Nota:_ «La siete»: Matías dice que la niebla olía así abajo, en la siete. Sueño, no pieza

#### `e_mad_raton` — El ratón (cotidiana)

Cuándo: días 1, 2 · peso 4. Condiciones: `noche en vela (rasgo vela)`.

> Algo roe en la despensa. Rasca, roe, para, roe. Un ratón. O una rata grande.
>
> Si se come el pan no hay pan.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Poner la trampa» | `bandera:trampa_raton` | Por la mañana la trampa está saltada y vacía. Ni ratón ni queso. |
| «Meter el pan en la lata» | — | La lata de galletas de mi madre, la de los dibujos de Toledo. El ratón sigue royendo otra cosa. |
#### `e_mad_gotera` — Gotera (recursos)

Cuándo: días 1, 2 · peso 3. Condiciones: `noche en vela (rasgo vela)` · `rasgo:tiempo!=calma`.

> Plic. Plic. Una gotera en el techo del cuartel, justo encima de la mesa. La escarcha del tejado se derrite con el calor de la estufa.
>
> El estampido del miércoles movió alguna teja.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Poner un cubo y apuntarlo» | `bandera:gotera_cubo` | El plic cambia de nota al caer en el cubo. Me duermo con un metrónomo. |
| «Subir al tejado con la linterna» | `recurso:pilas-1` · `bandera:subio_tejado_noche` (pide `recurso:pilas>=1`) | Recoloco la teja a tientas, con las manos heladas. El monte, desde arriba, de noche, es un animal dormido. |
#### `e_mad_frio` — La estufa apagada (recursos)

Cuándo: días 1, 2 · peso 4. Condiciones: `noche en vela (rasgo vela)` · `recurso:lena>=1`.

> Me despierta el frío. La estufa se ha apagado del todo. El aliento me sale blanco dentro de casa.
>
> Son las cinco. Falta una hora para el alba.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Encenderla otra vez» | `recurso:lena-1` | Tardo veinte minutos y tres cerillas. Cuando prende, me quedo en cuclillas delante, como un perro. |
| «Aguantar con todas las mantas» | `medida:animo-1` | Me echo encima todo lo que hay. A las seis no siento los pies. |
#### `e_mad_aullido` — Aullidos (silenciosa)

Cuándo: días 1, 2 · peso 4. Condiciones: `noche en vela (rasgo vela)`.

> Lejos, en la sierra, un aullido. Otro le contesta. Lobos: hacía años que no bajaban tanto.
>
> Luego se callan a la vez, de golpe, como si alguien los hubiera llamado.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Abrir la ventana para oír mejor» | `bandera:oyo_lobos` | Solo el frío. Ni un aullido más. Cierro. |
| «Quedarme quieto» | — | Espero el siguiente. No llega. |
#### `e_mad_nieve` — La primera nevada (cotidiana)

Cuándo: días 1, 2 · peso 3. Condiciones: `noche en vela (rasgo vela)` · `rasgo:tiempo==escarcha|rasgo:tiempo==llovizna`.

> Me despierta una luz rara, azul. Ha nevado. Poco: un dedo, lo justo para que el monte entero se vuelva blanco y callado.
>
> Ni una huella en el porche.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Salir a pisarla» | `medida:animo+1` · `bandera:piso_nieve` | Dejo mis huellas hasta la caseta del generador. Las únicas. |
| «Mirarla desde la cama» | — | La luz azul me deja dormir otra hora. |

_Nota:_ Siembra piso_nieve (la lee f_man_huellas_cuatro)


## Mid: viernes y sábado; el pueblo se degrada y la confianza se rompe


### Mañana (cabaña) (9)

#### `m_man_grieta_crece` — La grieta ha crecido (silenciosa)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> La grieta del cristal ha llegado al centro. Ha echado una rama hacia abajo, como un río en un mapa.
>
> Nadie ha tocado la ventana.

- Si `bandera:grieta_tapada`: «Ha salido por debajo del esparadrapo. Las tiras están levantadas en una esquina, como si alguien las hubiera rascado con la uña.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Medirla con el dedo» | `bandera:midio_grieta` · abre `m_noc_grieta_silba` ese mismo día | Un palmo y dos dedos. Ayer, menos de un palmo. Lo apunto como si importara. |
| «Correr la cortina» | — · abre `m_noc_grieta_silba` ese mismo día | Con la cortina corrida no hay grieta. |
#### `m_man_camisa` — La camisa helada (silenciosa)

Cuándo: días 2, 3 · peso 4. Condiciones: `rasgo:tiempo==escarcha|rasgo:tiempo==viento`.

> La ropa que tendí ayer se ha helado en la cuerda. Una camisa mía se ha quedado tiesa con los brazos levantados, como alguien a quien apuntan.
>
> No la tendí así.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Descolgarla» | `bandera:descolgo_camisa` | Cruje al doblarla. Dentro de casa, al deshelarse, gotea sobre la estufa toda la mañana. |
| «Dejarla al sol» | — | A mediodía baja los brazos sola, despacio. |
#### `m_man_gallo` — El gallo (silenciosa)

Cuándo: días 2, 3 · peso 4. Condiciones: ninguna.

> Todas las mañanas, el gallo de la casa de abajo canta a las siete menos diez. Lo odio desde el primer día.
>
> Hoy no ha cantado.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Bajar a ver» | `bandera:bajo_gallo` | El gallinero tiene la puerta abierta. Ni gallo, ni gallinas, ni plumas. La paja está ordenada, como barrida. |
| «Darme cuenta de que lo echo de menos» | `medida:animo-1` | Espero hasta las siete y cuarto con el café enfriándose. Nada. |
#### `m_man_despensa` — Falta comida (confianza)

Cuándo: días 2, 3 · peso 5. Condiciones: `dentro:alguien>=1`.

> En la despensa falta una lata de sardinas y media barra de pan. Lo sé porque las cuento cada noche.
>
> Dormimos todos en el mismo cuartel.

- Si `dentro:infectado>=1`: «En una esquina, migas. Muchas. Como si alguien hubiera comido allí mismo, a oscuras, muy deprisa, y con hambre de mucho tiempo.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Preguntar en voz alta» | `medida:pueblo-1` · `bandera:pregunto_despensa` | Silencio. Luego, cada uno mira a otro. Nadie me mira a mí. |
| «Callarme y echar el candado» | `bandera:candado_despensa` | Pongo el candado del generador en la despensa. Esa misma tarde alguien me pregunta por qué. No contesto. |
| «Hacer como que no lo he visto» | — | Ya aparecerá. No aparece. |
#### `m_man_renault` — Un Renault 12 en el camino (dilema)

Cuándo: días 2, 3 · peso 4. Condiciones: ninguna.

> En el camino de la cabaña hay un Renault 12 parado, con las ruedas en la cuneta y las llaves puestas. El depósito tiene gasolina.
>
> En el asiento de atrás, una sillita de niño. Vacía.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Sacarle la gasolina con una goma» | `recurso:gasolina+1` · `bandera:robo_gasolina_r12` | Me llevo la boca de gasolina en el primer sorbo. Lleno medio bidón. Nadie viene. |
| «Dejarlo como está» | `bandera:dejo_r12` | Cierro la puerta. Dejo las llaves puestas, por si vuelven. Me llevo la sillita de la cabeza todo el día. |
| «Buscar a alguien por el monte» | `medida:exposicion+1` · `bandera:busco_r12` | Grito un rato. Solo me contesta el eco. En una zarza hay un guante pequeño, de lana roja. |

_Nota:_ busco_r12 lo lee f_dia_guante

#### `m_man_perro_solo` — El perro de Tomás (confianza)

Cuándo: días 2, 3 · peso 6. Condiciones: `bandera:tomas_fuera|vecino:tomas:ido|bandera:perro_dejado|bandera:perro_suelto`.

> El perro de Tomás está sentado en el porche, solo, sin collar. Me mira como si hubiéramos quedado.
>
> Tomás no va a ningún sitio sin ese perro.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Dejarle entrar y darle algo» | `recurso:comida-1` · `bandera:perro_en_casa` · abre `m_noc_perro_pared` ese mismo día | Se come lo que le doy sin masticar y se tumba junto a la estufa como si fuera suya. |
| «Darle agua y que se vaya» | `bandera:perro_agua_porche` | Bebe todo el cuenco. Se queda en el porche, mirando hacia el pueblo, hasta la tarde. |
| «Espantarlo» | `medida:pueblo-1` | Se va al monte, despacio, mirando atrás. |

_Nota:_ Cadena del perro: m_man_perro_solo → m_noc_perro_pared → f_mad_perro

#### `m_man_agua_cortada` — El grifo seco (recursos)

Cuándo: días 2, 3 · peso 4. Condiciones: ninguna.

> El grifo no da agua. Ni turbia ni clara. Tose una vez y se calla.
>
> Arriba, en el manantial, alguien ha cerrado la llave. O algo la ha tapado.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Subir al manantial» | `medida:exposicion+1` · `bandera:subio_manantial` · abre `f_tar_alambre` al día siguiente | La llave está cerrada. Con un alambre. Nuevo. La abro. Abajo, el grifo vuelve a toser. |
| «Fundir escarcha en la olla» | `recurso:lena-1` | Rasco la escarcha de la barandilla con un cuchillo. Sabe a madera. |

_Nota:_ Cadena del agua: m_man_agua_cortada → f_tar_alambre

#### `m_man_humo` — Humo en Valdara (silenciosa)

Cuándo: días 2, 3 · peso 5. Condiciones: ninguna.

> Desde la torre, una columna de humo negro sale de Valdara. No es una chimenea: es demasiado gorda, demasiado negra.
>
> Huele, incluso desde aquí, a lana quemada.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Apuntarlo y bajar a ver» | `bandera:vio_humo_pueblo` · abre `m_dia_hoguera` ese mismo día | «10:20. Humo negro, casco urbano, sector era.» En el pueblo sabré qué es. |
| «No apuntarlo» | `bandera:callo_humo` | Salcedo lo verá mejor que yo. |

_Nota:_ Cadena de la hoguera: m_man_humo → m_dia_hoguera → f_dia_quema_animales

#### `m_man_huellas_porche` — Barro en el felpudo (confianza)

Cuándo: días 2, 3 · peso 4. Condiciones: `dentro:alguien>=1`.

> En el felpudo de dentro, barro. Unas pisadas que entran y salen. De noche. De zapato pequeño.
>
> La puerta tenía la tranca puesta. Lo comprobé.

- Si `bandera:noche_fuera|bandera:inf_salir_generador`: «O no: el barro es el de la caseta del generador. El mío. Y no recuerdo haber entrado por aquí.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Comparar con los zapatos de los de dentro» | `bandera:comparo_pisadas` | Ninguno coincide del todo. Uno casi. |
| «Fregarlo» | — | El barro tiene briznas de algo que no crece por aquí. |

### Viaje (la furgoneta, en el negro) (3)

#### `m_via_mujer_maleta` — La mujer de la maleta (confianza)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> En el negro: freno. Por la ventanilla, una voz de mujer, muy educada. Va a Valdara, a pie, con una maleta. Que no, que no hace falta que la lleve.
>
> La carretera va hacia el otro lado.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Insistir en llevarla» | `bandera:insistio_maleta` | «No, gracias, de verdad.» La oigo alejarse. Los tacones suenan en el asfalto mucho después de que ya debería estar lejos. |
| «Seguir» | — | Arranco. Por el retrovisor no hay nada que ver: negro. |
#### `m_via_corzo_abierto` — Un corzo en la calzada (silenciosa)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> En el negro: un golpe blando contra la rueda. Freno. Bajo con la linterna: un corzo en la calzada. No lo he atropellado yo.
>
> Está abierto de arriba abajo. Muy limpio.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Apartarlo a la cuneta» | `medida:exposicion+1` · `bandera:aparto_corzo` | Pesa menos de lo que debería. Le falta casi todo lo de dentro. |
| «Rodearlo» | — | La rueda pisa algo blando al pasar. Sigo sin mirar. |
#### `m_via_niebla_parada` — Niebla en la curva (dilema)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> En el negro: la furgoneta va cada vez más despacio. La niebla es tan espesa que no se ve el capó, dice el ruido: el motor casi al ralentí, el limpiaparabrisas a tope.
>
> Paro.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Esperar a que levante» | `medida:exposicion+1` | Veinte minutos con el motor en marcha. Algo roza el costado de la furgoneta, de delante a atrás, despacio. La niebla levanta. Sigo. |
| «Seguir a ciegas» | `bandera:conduce_ciego` | Asomo la cabeza por la ventanilla para ver la raya. Llego. No sé cómo. |

### Día (Valdara) (13)

#### `m_dia_hoguera` — La era (dilema)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> En la era arden colchones, mantas, ropa, sillas. Los de los monos blancos echan más con horcas. Un guardia mantiene a la gente lejos.
>
> Una vieja se ha colado y tira de una manta de lana que aún no ha prendido.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Ayudar a la vieja a sacarla» | `medida:pueblo+1` · `medida:exposicion+1` · `bandera:salvo_manta` | La sacamos entre los dos. El guardia nos grita. La vieja se aprieta la manta contra el pecho: «Era de mi Ramiro.» |
| «Llevármela del brazo» | `bandera:aparto_vieja` | No pesa nada. Llora sin ruido hasta la esquina. |
| «Mirar desde lejos» | — | Uno de los monos blancos me mira dos segundos y sigue echando. |

_Nota:_ «Ramiro» enlaza con m_dia_cartel

#### `m_dia_cruces_cal` — Cruces de cal (silenciosa)

Cuándo: días 2, 3 · peso 4. Condiciones: `!bandera:vio_cruces`.

> En tres puertas de la calle Real alguien ha pintado una cruz con cal. Grande, chorreando. Debajo, un número: 2, 3, 1.
>
> Las puertas están cerradas por dentro.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Llamar a una» | `bandera:llamo_puerta_cruz` | Nadie abre. Dentro, alguien deja de moverse en cuanto llamo. |
| «Preguntar quién las pinta» | `bandera:pregunto_cruces` | «Los de blanco», me dice uno sin pararse. «Por las personas que hay dentro. O las que había.» |
#### `m_dia_trueque` — Trueque en la plaza (recursos)

Cuándo: días 2, 3 · peso 5. Condiciones: ninguna.

> En los soportales, una mesa plegable: un hombre cambia cosas. No acepta dinero. Pilas por gasolina, latas por mantas, velas por lo que tengas.
>
> «El dinero ya no calienta», dice.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Cambiar comida por pilas» | `recurso:comida-1` · `recurso:pilas+2` (pide `recurso:comida>=2`) | Me da dos pilas de petaca por una lata de fabada. Me parece un robo. Para uno de los dos. |
| «Cambiar pilas por leña» | `recurso:pilas-1` · `recurso:lena+1` (pide `recurso:pilas>=1`) | Me da un saco de leña seca que no sé de dónde ha sacado. |
| «No cambiar nada» | — | Me mira irme como se mira a alguien que se va a arrepentir. |
#### `m_dia_entierro` — Cuatro hombres y una caja (dilema)

Cuándo: días 2, 3 · peso 4. Condiciones: ninguna.

> Por la calle del cementerio bajan cuatro hombres con una caja de pino a hombros. Sin cura, sin acompañamiento. Uno cojea y la caja va torcida.
>
> Me miran. Necesitan a otro.

- Si `bandera:salvo_manta`: «Uno es el hijo de la vieja de la manta. Me reconoce y me hace sitio sin decir nada.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Cargar con ellos» | `medida:pueblo+1` · `medida:exposicion+1` · `bandera:cargo_caja` | Pesa mucho para lo que es. Al dejarla en el hoyo, uno dice: «No la abráis.» Nadie la abre. |
| «Apartarme» | `medida:pueblo-1` | Pasan rozándome. El que cojea me escupe a los pies, sin rabia, como un trámite. |
#### `m_dia_nino_tos` — Un niño que tose (confianza)

Cuándo: días 2, 3 · peso 4. Condiciones: ninguna.

> En un portal, una mujer con un niño en brazos. El niño tose, una tos seca, de perro. La mujer me para: «¿Usted es médico? Tiene pinta de médico.»
>
> No soy médico.

- Si `bandera:elena_aliada`: «Elena me lo agradecerá luego, de pasada, con una mano en el hombro que dura un segundo.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Llevarla al dispensario» | `medida:pueblo+1` · `bandera:llevo_nino_elena` | Elena los mira desde la puerta y nos hace pasar. A mí me echa una mirada que no sé si es gracias o reproche. |
| «Decirle la verdad y seguir» | — | «Ah.» Se queda en el portal. La tos me sigue media calle. |
#### `m_dia_cartel` — SE BUSCA (silenciosa)

Cuándo: días 2, 3 · peso 4. Condiciones: ninguna.

> En la puerta del ayuntamiento, en las farolas, en la fuente: carteles escritos a mano. «SE BUSCA. Ramiro Ferrero, 58 años, salió el miércoles.» Una foto de carnet, un hombre con bigote.
>
> Algunos carteles tienen debajo, a lápiz: «Lo vi el jueves en la pista.»


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Llevarme uno» | `bandera:cartel_ramiro` | Lo doblo en cuatro. El bigote se me queda mirando desde el bolsillo. |
| «Preguntar en el bar por él» | `bandera:pregunto_ramiro` | «Barrenista», dice el dueño. «De los de la carga.» Y ya no dice más. |

_Nota:_ Ramiro, barrenista: pista hacia p_voladura sin dar la pieza

#### `m_dia_arcon` — El arcón del bar (silenciosa)

Cuándo: días 2, 3 · peso 4. Condiciones: `dia>=2`.

> En el bar, el dueño ha subido el volumen de la radio más de la cuenta. Debajo de la música, desde la trastienda, un golpe. Otro. Como alguien dando con el puño dentro de un arcón.
>
> El dueño seca un vaso que ya está seco.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Preguntar qué hay atrás» | `bandera:pregunto_arcon` | «Mi suegro», dice sin mirarme. «Que no está bien.» Sube un poco más la radio. |
| «Pagar e irme» | — | Al salir, los golpes paran. Prefiero cuando sonaban. |
#### `m_dia_furgo_forzada` — La furgoneta, forzada (confianza)

Cuándo: días 2, 3 · peso 4. Condiciones: `recurso:gasolina>=1`.

> Al volver a la furgoneta, la cerradura del depósito está rayada, como trabajada con un destornillador. No han podido abrirla.
>
> Alguien del pueblo. Alguien que me conoce el coche.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Quedarme vigilando un rato» | `bandera:vigilo_furgo` | Veo pasar a medio pueblo. Todos miran la furgoneta. Ninguno me mira a mí. |
| «Contárselo a Salcedo por radio» | `bandera:conto_furgo_salcedo` | «Lo apunto, chaval.» Y luego, más bajo: «Tú no dejes la furgo sola de noche.» |
| «No darle importancia» | — | Si hubieran querido de verdad, la habrían abierto. |
#### `m_dia_vela_monte` — La vela de la vieja (silenciosa)

Cuándo: días 2, 3 · peso 3. Condiciones: ninguna.

> En la curva desde donde se ve la mina, una vieja de luto ha puesto una vela en un vaso. Reza mirando a la boca de la galería.
>
> La vela no se apaga con el viento.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Preguntarle por quién reza» | `bandera:pregunto_vieja_vela` | «Por los que están dentro», dice. «Que todavía están dentro. Que les dé la luz.» |
| «Dejarle algo de dinero» | `medida:pueblo+1` | No lo coge. Señala la vela: «Esto es lo que hace falta.» |

_Nota:_ «Que les dé la luz»: eco de p_pierna (la luz cálida) sin dar la pieza

#### `m_dia_soldado` — Un soldado de reemplazo (confianza)

Cuándo: días 3 · peso 5. Condiciones: ninguna.

> Junto al camión militar, un soldado joven, con la cara llena de granos, me pide un cigarro. Me lo fuma en cuatro caladas.
>
> No tendrá veinte años. Le tiemblan las manos.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Darle conversación» | `bandera:hablo_soldado` | «Nos han dicho que no toquemos a nadie que lleve la pierna vendada», susurra. «Ni aunque nos lo pida.» Luego lo llaman y se va corriendo. |
| «Darle el paquete entero» | `bandera:dio_tabaco_soldado` | Se lo guarda en la guerrera. «Si vuelve usted por aquí, no venga de noche», dice. |
| «Seguir» | — | Me mira irme como si yo pudiera irme a algún sitio. |

_Nota:_ Pista hacia p_pierna sin dar la pieza

#### `m_dia_escuela` — La escuela (silenciosa)

Cuándo: días 2, 3 · peso 3. Condiciones: ninguna.

> La escuela está cerrada con candado. En las ventanas siguen pegados los dibujos de los niños: casas, árboles, un sol con cara.
>
> En casi todos hay una nube negra encima de una montaña. En uno, la nube tiene ojos.

- Si `bandera:pilar_espera|bandera:viaja_pilar|bandera:pilar_acogido`: «Son de los niños de Pilar. Ella me dijo que pintaban la montaña así desde antes de que llegara la niebla. Desde el verano.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Mirarlos uno a uno» | `bandera:vio_dibujos_escuela` | En el último, alguien ha pintado una casa pequeña en la ladera con una luz amarilla. Debajo pone, con letra de niño: «el señor de la torre». |
| «Seguir» | — | El sol con cara me sigue con la mirada hasta la esquina. |
#### `m_dia_campanada` — Una campanada (silenciosa)

Cuándo: días 2, 3 · peso 3. Condiciones: `niebla>=2|dia==3`.

> Una sola campanada, a deshora. Las cuatro y veinte. La gente se para en la plaza y mira la torre de la iglesia.
>
> En el campanario no hay nadie. La cuerda está atada a su gancho.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Subir al campanario» | `medida:exposicion+1` · `bandera:subio_campanario` | Arriba, solo palomas muertas y viento. La campana todavía vibra si le pones la mano. |
| «Seguir con lo mío» | — | La gente vuelve a moverse. Nadie lo comenta. |
#### `m_dia_mozo_papel` — El mozo del cruce (confianza)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> En la plaza vuelvo a ver al mozo que llevé hasta el cruce. Está sentado en el bordillo, muy pálido, con el papel que les hicieron firmar en la mano.
>
> Me lo tiende sin decir nada.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Leérselo en voz alta» | `bandera:leyo_papel_mozo` | «El abajo firmante se compromete a no comentar con terceros…» Me para con la mano. «Ya está. Ya sé lo que pone. Quería oírlo.» |
| «Decirle que lo queme» | `bandera:quemar_papel_mozo` | Me mira como si le hubiera dicho que se pegara un tiro. Lo dobla y se lo guarda. |

_Nota:_ Final de la cadena del mozo (e_via_autostop). Pista hacia p_voladura; Matías tiene el otro camino


### Tarde (cabaña) (8)

#### `m_tar_racion` — Hacer cuentas (recursos)

Cuándo: días 2, 3 · peso 5. Condiciones: `recurso:comida<=4`.

> Saco todo lo que queda de comida y lo pongo en la mesa: latas, legumbre, un trozo de tocino. Lo cuento. Lo divido por días. Lo divido por bocas.
>
> No sale.

- Si `dentro:alguien>=2`: «Divido por cuatro y luego, sin querer, por tres. Me miro la mano como si la mano hubiera decidido.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Racionar a la mitad» | `medida:animo-1` · `bandera:racionado` | Lo apunto en un papel y lo clavo en la despensa. Nadie protesta. Todos lo leen dos veces. |
| «Seguir como hasta ahora» | — | Ya veremos. Mañana igual bajo al pueblo. |
#### `m_tar_venda` — Una venda tendida (confianza)

Cuándo: días 2, 3 · peso 6. Condiciones: `dentro:expuesto>=1|dentro:infectado>=1`.

> En la cuerda de detrás del cuartel, alguien de dentro ha tendido una venda lavada. Larga. Con una mancha que no se ha ido, marrón, del tamaño de una mano.
>
> Nadie de dentro me ha dicho que esté herido.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Preguntar de quién es» | `bandera:pregunto_venda` · `medida:pueblo-1` | «Mía», dice uno demasiado rápido. «De una rozadura.» Lleva el pantalón por fuera de las botas. |
| «Quitarla y quemarla» | `bandera:quemo_venda` | Huele raro al arder. Dulce. Nadie pregunta por ella. |
| «No decir nada» | — | Por la noche la venda ya no está en la cuerda. |
#### `m_tar_tablas` — Clavar tablas (dilema)

Cuándo: días 2, 3 · peso 4. Condiciones: `recurso:lena>=2` · `dia>=2`.

> Con tablas de la leñera podría tapiar la ventana del cuartel por fuera. Nadie podría mirar dentro. Nadie podría entrar.
>
> Tampoco entraría la luz.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Clavarlas» | `recurso:lena-1` · `bandera:ventana_tapiada` · `medida:animo-1` | Al acabar, el cuartel a mediodía parece de noche. Encendemos el quinqué a las cuatro. |
| «Clavar solo la mitad de abajo» | `recurso:lena-1` · `bandera:ventana_media` | Arriba queda una franja de cielo. Basta para saber si es de día. |
| «No clavar nada» | — | La luz es lo único que tenemos que no se gasta. |
#### `m_tar_lengua` — La lengua de niebla (identidad)

Cuándo: días 2, 3 · peso 5. Condiciones: `niebla>=2|dia==3`.

> Desde la torre la veo bajar: una lengua de niebla que sale de la boca de la mina y baja por la ladera, despacio, siguiendo la vaguada como el agua.
>
> Pero va cuesta arriba al final. Hacia nosotros.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Cronometrarla con el reloj» | `bandera:cronometro_niebla` | Un metro cada cuatro segundos. No hay viento. Lo apunto: «Avanza sin viento.» |
| «Bajar a cerrar las rendijas» | `recurso:mantas-1` · `bandera:tapo_rendijas` (pide `recurso:mantas>=1`) | Meto una manta enrollada bajo la puerta del cuartel. Por si acaso. Por si acaso qué. |

_Nota:_ Pista hacia p_niebla sin dar la pieza

#### `m_tar_coche_pista` — Un coche en la pista (silenciosa)

Cuándo: días 2, 3 · peso 4. Condiciones: ninguna.

> Un coche sube por la pista hacia la cabaña. Se para a mitad de la cuesta, con el motor en marcha. Nadie baja.
>
> Cinco minutos después, da la vuelta y se va.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Apuntar el color y la hora» | `bandera:apunto_coche_pista` | «17:10. Turismo oscuro, pista de acceso. Se detiene cinco minutos. Retrocede.» Como un parte de verdad. |
| «Salir al porche a que me vea» | `bandera:se_dejo_ver` | Me quedo de pie en el porche, con los brazos cruzados. El coche se va justo entonces. |
#### `m_tar_boletin` — Boletín del Gobierno Civil (silenciosa)

Cuándo: días 2, 3 · peso 4. Condiciones: ninguna.

> La radio corta la música para un boletín. Una voz de locutor de los de antes: «Se recomienda a los vecinos de la comarca no abandonar sus domicilios salvo causa justificada.»
>
> No dice de qué.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Esperar a que lo repitan» | `bandera:oyo_boletin` | Lo repiten tres veces, palabra por palabra. Entre medias, una sardana. |
| «Apagar» | — | «Causa justificada.» Miro alrededor, buscando una. |
#### `m_tar_damas` — Damas (confianza)

Cuándo: días 2, 3 · peso 4. Condiciones: `dentro:alguien>=1`.

> Uno de los de dentro ha dibujado un tablero de damas en un cartón y usa garbanzos y alubias de fichas. Me ofrece la partida.
>
> Hace días que nadie me ofrece nada.

- Si `vecino:fred:dentro`: «Es Fred. Juega como en el cuartel: deprisa, riéndose, comiendo dos fichas de golpe y diciendo «¡Eso no vale!» cuando se las como yo.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Jugar» | `medida:animo+1` · `bandera:jugo_damas` | Me gana tres veces. A la cuarta me deja ganar y los dos hacemos como que no. |
| «Decir que tengo cosas que hacer» | — | Se pone a jugar solo, moviendo las dos fichas, en voz baja. |
#### `m_tar_cubo` — El cubo del manantial (recursos)

Cuándo: días 2, 3 · peso 3. Condiciones: ninguna.

> Subo al manantial con dos cubos. El agua sale fría, clara. Al llenar el segundo, veo en el fondo una cosa que brilla.
>
> Un anillo. De casado.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Cogerlo» | `bandera:anillo_manantial` | Por dentro tiene grabado: «R. y C., 1952». Me lo guardo. No sé por qué. |
| «Volver a echarlo al agua» | — | Se hunde despacio, girando. |

_Nota:_ R. de Ramiro. Lo lee f_dia_viuda


### Noche (8)

#### `m_noc_grieta_silba` — La grieta silba (silenciosa)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> Con el viento de la noche, la grieta del cristal silba. Una nota fina, aguda, como alguien que sopla muy bajito por un hueco.
>
> Cuando el viento para, el silbido sigue un poco más.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Taparla con cera» | `bandera:grieta_cera` · abre `f_mad_grieta` al día siguiente | Paso una vela por la grieta. El silbido se calla. Al rato, otro, en otro sitio del cristal. |
| «Escucharla» | `medida:animo-1` · abre `f_mad_grieta` al día siguiente | Me duermo con la nota en el oído. Sueño que alguien silba mi nombre. |
#### `m_noc_faros` — Faros sin motor (silenciosa)

Cuándo: días 2, 3 · peso 4. Condiciones: ninguna.

> Por la rendija de la puerta, unos faros barren el bosque, de izquierda a derecha, despacio. Como un coche que gira en la pista.
>
> No se oye ningún motor.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Mirar por la mirilla» | `bandera:vio_faros_mudos` | Los faros se apagan justo cuando pego el ojo. Luego, nada. |
| «Apagar el quinqué» | — | A oscuras, los faros pasan otra vez. Sin ruido. Luego no vuelven. |
#### `m_noc_vigila` — No duerme (confianza)

Cuándo: días 2, 3 · peso 5. Condiciones: `dentro:alguien>=1`.

> Uno de los de dentro no duerme. Está sentado en el catre, con la manta por los hombros, mirando la puerta.
>
> Me mira cuando lo miro.

- Si `dentro:infectado>=1`: «No parpadea. Lo cuento: un minuto entero sin parpadear.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Preguntarle qué pasa» | `bandera:pregunto_insomne` | «Nada. Que no me fío de dormir.» Al rato, más bajo: «Ni de ti.» |
| «Hacer guardia con él» | `medida:animo-1` · `bandera:guardia_compartida` | Pasamos la noche sentados, sin hablar. A las cinco se duerme sentado y yo le pongo la manta. |
| «Hacer como que duermo» | — | Lo oigo levantarse dos veces y acercarse a la puerta. Ninguna la abre. |
#### `m_noc_perro_pared` — El perro gruñe a la pared (silenciosa)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> El perro de Tomás se levanta de la estufa y se queda mirando la pared del norte. Gruñe bajito, con los dientes fuera.
>
> Al otro lado de esa pared está el monte. Y nada más.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Salir con la linterna» | `recurso:pilas-1` · `medida:exposicion+1` (pide `recurso:pilas>=1`) · abre `f_mad_perro` al día siguiente | Detrás del cuartel, pisadas en la escarcha, recientes. Llegan hasta la pared y se van. No vuelven al bosque: se van hacia arriba. |
| «Acariciarlo hasta que se calme» | — · abre `f_mad_perro` al día siguiente | No se calma. Se tumba otra vez con el hocico apuntando a la pared, sin dormir. |
#### `m_noc_luz` — La luz encendida (dilema)

Cuándo: días 2, 3 · peso 5. Condiciones: `dentro:alguien>=2`.

> Uno de los de dentro quiere apagar el quinqué para dormir. Otro quiere dejarlo encendido toda la noche. Discuten en voz baja, muy rápido.
>
> Los dos me miran a mí.

- Si `dentro:infectado>=1`: «El que quiere apagarla no mira la llama. Ni una vez. Como quien no mira el sol.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Dejarla encendida» | `bandera:luz_toda_noche` · `recurso:comida-1` | El que quería apagarla se tapa la cabeza con la manta. Por la mañana tiene los ojos rojos, como si no hubiera dormido nada. |
| «Apagarla» | `bandera:apago_luz_noche` | En la oscuridad, alguien suspira, muy hondo, como aliviado. No sé cuál de los dos. |

_Nota:_ Pista hacia p_pierna (la luz cálida) sin dar la pieza

#### `m_noc_disparos` — Dos disparos (silenciosa)

Cuándo: días 2, 3 · peso 4. Condiciones: ninguna.

> Desde el pueblo, un disparo de escopeta. Seco, rebotando en el valle. Al minuto, otro.
>
> Después, los perros de todo Valdara ladrando a la vez. Después, nada.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Llamar a Salcedo por radio» | `bandera:pregunto_disparos` | «Lo hemos oído», dice, sin decir «cambio». «No salgas.» Corta. |
| «Contar hasta que vuelva el silencio» | — | Llego a trescientos. El silencio vuelve antes que el sueño. |
#### `m_noc_vela` — Una vela en el porche (identidad)

Cuándo: días 2, 3 · peso 4. Condiciones: `niebla>=2|dia==3`.

> Mi abuela ponía una vela en la ventana las noches de niebla, para los que estaban fuera.
>
> Tengo una vela en el cajón.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Ponerla en el porche» | `bandera:vela_porche` · `medida:animo+1` · abre `m_mad_vela` ese mismo día | La meto en un bote de cristal y la dejo en la barandilla. Desde dentro, la luz amarilla en la niebla parece otra casa. |
| «Guardarla para cuando haga falta» | — | Cuando haga falta. Como si eso no fuera ya. |

_Nota:_ Cadena de la vela: m_noc_vela → m_mad_vela → f_man_cera

#### `m_noc_crujidos` — Dieciocho (silenciosa)

Cuándo: días 2, 3 · peso 6. Condiciones: `bandera:conto_crujidos`.

> Vuelvo a contar los crujidos de la cabaña al enfriarse, como la primera noche.
>
> Dieciocho.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Volver a contarlos» | `bandera:crujidos_de_mas` | Dieciocho otra vez. El último no es de madera. Es como un nudillo, muy suave, en algún sitio del techo. |
| «Dejarlo estar» | — | Uno más. La madera se mueve. Eso es todo. |

### Madrugada (5)

#### `m_mad_pomo` — El pomo (silenciosa)

Cuándo: días 2, 3 · peso 4. Condiciones: `noche en vela (rasgo vela)` · `dia>=2`.

> En el silencio, un ruido metálico pequeño. Miro hacia la puerta. El pomo está girando, despacio, hasta el tope.
>
> La tranca aguanta. El pomo vuelve a su sitio, despacio también.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «No moverme» | `medida:animo-1` · `bandera:vio_pomo` | No vuelve a girar. Me quedo mirándolo hasta que la luz de la ventana lo pone gris. |
| «Decir en voz alta «¿Quién es?»» | `bandera:pregunto_pomo` | Nadie contesta. Pero los pasos, al irse, son de alguien que se va despacio, sin miedo a que le oigan. |
#### `m_mad_pasos` — Pasos que paran (silenciosa)

Cuándo: días 2, 3 · peso 4. Condiciones: `noche en vela (rasgo vela)` · `dia>=2`.

> Pasos en el porche. Lentos, de madera vieja que cruje. Llegan justo delante de la puerta y se paran.
>
> No llaman. Están ahí.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Esperar a que se vayan» | `medida:animo-1` | Se van al cabo de un rato largo, con el mismo paso. No bajan los escalones. No sé por dónde se van. |
| «Acercarme a la mirilla» | `medida:exposicion+1` · `bandera:mirilla_pasos` | Por la mirilla, el porche vacío. La escarcha de las tablas tiene dos manchas oscuras, de pie, delante de la puerta. |
#### `m_mad_diario` — Las cuatro (identidad)

Cuándo: días 2, 3 · peso 4. Condiciones: `noche en vela (rasgo vela)`.

> A las cuatro enciendo el flexo y escribo en el diario. No sé qué. Lo que sea. Escribo para oír el lápiz.
>
> A las cinco leo lo escrito.

- Si `bandera:daniel_no_fiable`: «La letra es mía. La frase, también. Lo que no es mío es la hora: el diario dice las tres y doce.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Leerlo entero» | `bandera:leyo_diario_cuatro` | Hay una frase que no recuerdo haber escrito, con mi letra: «No dejes que bajen la luz.» |
| «Arrancar la hoja sin leerla» | `bandera:arranco_hoja_cuatro` | La quemo en la estufa. El papel se curva como si quisiera leerse a sí mismo. |
#### `m_mad_olor` — Olor a carbón (silenciosa)

Cuándo: días 2, 3 · peso 4. Condiciones: `noche en vela (rasgo vela)` · `niebla>=2`.

> Me despierta un olor: carbón húmedo, piedra recién partida, aire de túnel. Dentro del cuartel.
>
> La estufa está encendida y no huele así.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Buscar de dónde sale» | `bandera:busco_olor` | Del suelo, de entre las tablas, junto a la puerta. Una franja blanca, finísima, que se deshace al tocarla. |
| «Abrir un poco la ventana» | `medida:exposicion+1` | Fuera huele igual. Peor. Cierro. |

_Nota:_ Pista hacia p_niebla sin dar la pieza

#### `m_mad_vela` — La vela, apagada (silenciosa)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> La vela del porche se ha apagado. Desde dentro se ve el bote, a oscuras, en la barandilla.
>
> No hay viento.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Salir a encenderla otra vez» | `medida:exposicion+1` · `bandera:reencendio_vela` · abre `f_man_cera` al día siguiente | La cera está fría. En la cera, cinco marcas pequeñas en fila, como de dedos que han apretado. |
| «Dejarla apagada» | `medida:animo-1` | Por la ventana, el bote negro. Me parece que ya no hay otra casa en la niebla. |

## End: del sábado por la noche al lunes 16; presencias, pérdidas, decisiones sin vuelta


### Mañana (cabaña) (10)

#### `f_man_huellas_cuatro` — Manos y pies (silenciosa)

Cuándo: días 4, 5 · peso 6. Condiciones: `niebla>=2|bandera:noche_puerta_caza|bandera:noche_puerta_infectado`.

> En la escarcha alrededor del cuartel hay huellas. De manos y de pies, mezcladas, como de alguien que anda a cuatro patas.
>
> Dan tres vueltas a la cabaña. Se paran bajo la ventana del cuartel.

- Si `bandera:piso_nieve`: «Pasan por encima de las mías del jueves, que seguían ahí. Las pisan una por una, como si las midieran.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Seguirlas» | `medida:exposicion+1` · `bandera:siguio_cuatro` | Desde la ventana suben al monte, rectas, sin rodear ni una piedra. Me vuelvo a mitad de la cuesta. |
| «Borrarlas antes de que las vean los de dentro» | `bandera:borro_cuatro` | Las barro con la escoba de brezo. Tardo media hora. Nadie me pregunta qué hacía. |
| «Contárselo a los de dentro» | `medida:pueblo-1` · `bandera:conto_cuatro` (pide `dentro:alguien>=1`) | Nadie dice nada. Uno se levanta y comprueba la tranca. Otro empieza a rezar. |
#### `f_man_gorra` — La gorra (identidad)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> La gorra de Fred se ha secado junto a la estufa. Dentro del forro hay algo doblado: un papel de cuaderno, escrito a lápiz con la letra torcida de Fred.
>
> Pone: «No me abras.»


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Guardarla en el cajón con la carta» | `bandera:guardo_gorra` | Junto al sobre de Sofía. Las dos cosas que no he sabido devolver. |
| «Quemarla» | `medida:animo-1` · `bandera:quemo_gorra` | Arde mal, como arde la lana. Huele a Fred. |
#### `f_man_ultima_lata` — La última lata (dilema)

Cuándo: días 4, 5 · peso 6. Condiciones: `recurso:comida<=2`.

> Queda una lata. Melocotón en almíbar. La guardaba para algo, no sé para qué.
>
> Para esto, supongo.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Abrirla y repartirla» | `recurso:comida-1` · `medida:animo+1` · `si(dentro:alguien>=1):medida:pueblo+1` | Medio melocotón para cada uno. El almíbar, para el que tenga más frío. Nadie dice nada. Nadie deja ni una gota. |
| «Guardarla» | `bandera:guardo_ultima_lata` | La meto al fondo de la despensa, detrás de todo. Ahora hay algo que guardar. |
#### `f_man_camion` — Un camión en el camino (confianza)

Cuándo: días 4, 5 · peso 6. Condiciones: `dia>=4`.

> Un camión militar sube por el camino y para delante del porche. Baja un sargento con una lista. Pregunta cuántos viven aquí.
>
> Detrás de él, en la caja del camión, hay gente sentada con mantas. No se les ve la cara.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Decir la verdad» | `bandera:dijo_cuantos` · `si(dentro:alguien>=1):testigo:t_echo_a_alguien` | Lo apunta. «Volveremos a por ustedes.» No dice cuándo. No dice adónde. |
| «Decir que vivo solo» | `bandera:mintio_sargento` · `medida:pueblo+1` | Me mira por encima de la lista, mira la ventana del cuartel, apunta algo. «Solo», repite. Y se va. |
| «No abrir la puerta» | `bandera:no_abrio_sargento` | Golpea dos veces con la culata. Espera. Se va. Desde la ventana veo que apunta la cabaña igual. |
#### `f_man_calendario` — Un día de más (identidad)

Cuándo: días 4, 5 · peso 5. Condiciones: ninguna.

> Voy a tachar el día en el calendario de la pared, como cada mañana. Ya está tachado. Y el siguiente también.
>
> Con mi lápiz. Con mi aspa.

- Si `bandera:daniel_no_fiable`: «La letra del aspa es mía. Lo que no es mío es el lápiz: rojo. Yo no tengo lápiz rojo.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Contar los días con los dedos» | `bandera:conto_dias` | Miércoles, jueves, viernes, sábado… Me sale un día menos de los que hay tachados. |
| «Arrancar la hoja» | `medida:animo-1` · `bandera:arranco_calendario` | Debajo, el mes que viene. En blanco. Me quedo mirándolo como a un hueco. |
#### `f_man_fecha_polvo` — La fecha (silenciosa)

Cuándo: días 4, 5 · peso 7. Condiciones: `bandera:fecha_en_polvo`.

> En el capó de la furgoneta sigue la fecha que escribí con el dedo en el polvo del jueves: «12-XI».
>
> Debajo, en el polvo nuevo, alguien ha escrito otra, con letra torpe: «16-XI».


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Borrarlas las dos» | `bandera:borro_fechas` | Con la manga. Queda una mancha limpia en forma de nada. |
| «Dejarlas» | `medida:animo-1` | El lunes 16. Mañana, o hoy, o cuando sea. |
#### `f_man_cera` — Cera (silenciosa)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> Por la mañana, en el bote de la vela, la cera tiene otra forma. Alguien la ha moldeado mientras estaba blanda: una figurita pequeña, de pie, sin cara.
>
> Está vuelta hacia la puerta.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Guardarla» | `bandera:guardo_figura_cera` | Pesa menos que una cerilla. La meto en el bolsillo del pecho. Está templada. |
| «Tirarla al monte» | — | La tiro tan lejos como puedo. No la oigo caer. |
#### `f_man_luz` — Sin niebla (identidad)

Cuándo: días 5 · peso 5. Condiciones: `niebla<=2`.

> El lunes amanece sin niebla. Por primera vez desde el miércoles se ve todo: el valle, Valdara, la carretera, la mina.
>
> Se ve tan claro que da miedo, como una habitación cuando encienden la luz de golpe.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Subir a la torre a mirarlo todo» | `medida:animo+1` · `bandera:vio_valle_limpio` | Con los prismáticos: el pueblo, quieto. Ni humo. En la boca de la mina, gente pequeña, en fila, entrando. |
| «Quedarme dentro» | — | Por la ventana entra un sol que no calienta. |
#### `f_man_bolsa` — Una bolsa (identidad)

Cuándo: días 5 · peso 5. Condiciones: ninguna.

> Sin decidirlo, me encuentro haciendo una bolsa: dos mudas, el diario, la linterna, la carta de Sofía, la foto.
>
> La dejo junto a la puerta. No sé si es para irme o para que la encuentren.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Dejarla junto a la puerta» | `bandera:preparo_bolsa` | Pasa la mañana ahí. Cada vez que paso, la miro como a un perro que espera el paseo. |
| «Deshacerla» | `bandera:deshizo_bolsa` | Vuelvo a poner cada cosa en su sitio. Tardo mucho más en deshacerla que en hacerla. |
#### `f_man_ultimo_cafe` — El último café (cotidiana)

Cuándo: días 5 · peso 4. Condiciones: ninguna.

> Queda café para una cafetera. La pongo. El olor llena el cuartel como el jueves.
>
> Es raro lo que se parece una mañana a otra cuando todo lo demás ha cambiado.

- Si `vecino:fred:dentro`: «Fred lo sopla como en el cuartel, con los ojos cerrados. «A esto me refería», dice. No sé a qué se refiere. Sí lo sé.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Tomarlo en el porche» | `medida:animo+1` | Me quema la lengua. Me da igual. |
| «Ofrecérselo a quien quede» | `medida:pueblo+1` · `medida:animo+1` (pide `dentro:alguien>=1`) | Lo bebemos en silencio, pasándonos la única taza buena. |

### Día (Valdara) (12)

#### `f_dia_mesas` — Mesas puestas (silenciosa)

Cuándo: días 4, 5 · peso 5. Condiciones: ninguna.

> Media Valdara está vacía. Las puertas abiertas. En una cocina, por la ventana, una mesa puesta para cuatro, con la sopa en los platos.
>
> La sopa tiene nata. De días.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Entrar» | `medida:exposicion+1` · `bandera:entro_casa_vacia` | Las sillas están retiradas como si se hubieran levantado todos a la vez. En el suelo, una servilleta y una dentadura. |
| «Cerrar la puerta y seguir» | `bandera:cerro_puertas` | Cierro esa. Y la de al lado. Y la otra. Me paso media mañana cerrando puertas de gente que no está. |
#### `f_dia_coche_linea` — El coche de línea (silenciosa)

Cuándo: días 4, 5 · peso 4. Condiciones: ninguna.

> Por la carretera baja el coche de línea. El de las siete, el que no llegaba. Viene a mediodía, despacio, con las cortinillas echadas.
>
> No para. No lleva conductor que yo vea.

- Si `bandera:pilar_espera|bandera:viaja_pilar`: «Pilar llevaba días esperando este coche. Pienso en ella, en la parada, con la maleta, hace tres días. Ojalá no lo esté viendo.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Correr detrás» | `medida:exposicion+1` · `bandera:corrio_coche_linea` | Lo alcanzo en la curva. Golpeo la puerta. Una cortinilla se mueve un dedo. Sigue. |
| «Quedarme mirando» | — | Se pierde hacia el puente cortado. No se oye que pare. |
#### `f_dia_censo` — El censo (confianza)

Cuándo: días 4, 5 · peso 6. Condiciones: ninguna.

> Dos soldados y un hombre de paisano van casa por casa con una carpeta. Me paran en la plaza.
>
> «Nombre. Domicilio. Si convive con alguien. Si alguien de su domicilio presenta lesiones en las extremidades inferiores.»

- Si `bandera:trato_gobierno`: «El de paisano me trata de usted y me llama por mi apellido. Mara Ríos le ha hablado de mí.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Contestar todo» | `bandera:contesto_censo` · `si(dentro:etapa2>=1):testigo:t_echo_a_alguien` | El de paisano apunta «torre» al lado de mi nombre y subraya dos veces. |
| «Mentir sobre los de dentro» | `bandera:mintio_censo` · `medida:pueblo+1` | «Nadie.» El de paisano ni levanta la vista. «Nadie», repite, apuntando. |
| «Preguntar para qué es» | `bandera:pregunto_censo` | «Para que nadie se quede atrás», dice el de paisano, con una sonrisa que no le sube a los ojos. |
#### `f_dia_cordon_nino` — Un niño al otro lado (dilema)

Cuándo: días 4, 5 · peso 5. Condiciones: ninguna.

> Al otro lado de la cinta del cordón, un niño de seis o siete años me señala algo en el suelo, de este lado. Un coche de juguete, de metal, azul.
>
> Los soldados miran hacia otra parte.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Pasárselo por debajo de la cinta» | `medida:exposicion+1` · `bandera:paso_juguete` | Lo coge sin rozarme. Me mira con unos ojos muy serios. Detrás de él, una mujer lo coge del brazo y se lo lleva sin mirarme. |
| «Dejarlo» | — | El niño se queda mirando el coche hasta que un soldado lo aparta con el fusil, sin violencia, como a una oveja. |
#### `f_dia_quema_animales` — La era, otra vez (silenciosa)

Cuándo: días 4, 5 · peso 6. Condiciones: `bandera:vio_humo_pueblo|carta:m_dia_hoguera`.

> En la era ya no queman colchones. Queman animales: perros, gallinas, un mulo. Amontonados con cal viva.
>
> Uno de los perros tiene un collar con chapita.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Leer la chapita» | `medida:exposicion+1` · `bandera:leyo_chapita` | «Canelo. Casa de Tomás.» El nombre del perro de Tomás no era Canelo. O sí. |
| «Darme la vuelta» | — | El olor me sigue hasta la cabaña. Me lo noto en la ropa por la noche. |

_Nota:_ Final de la cadena de la hoguera

#### `f_dia_elena_fuma` — Elena fuma (confianza)

Cuándo: días 4, 5 · peso 6. Condiciones: `!bandera:elena_cerro_consulta` · `medida:elena>=1|bandera:elena_aliada`.

> Elena sale del dispensario y se sienta en el escalón. Enciende un cigarro con las manos temblando. No me ve hasta que me siento a su lado.
>
> No dice nada. Yo tampoco.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Quedarme callado con ella» | `medida:elena+1` · `bandera:silencio_elena` | Fuma el cigarro entero. Al acabar, me pone la mano en la rodilla un segundo y se levanta. Ni una palabra. No hacía falta. |
| «Preguntarle cuántos quedan» | `bandera:pregunto_elena_cuantos` | Levanta tres dedos. Luego dobla uno. Luego tira el cigarro y entra. |
#### `f_dia_ultima_ronda` — La última ronda (cotidiana)

Cuándo: días 4, 5 · peso 5. Condiciones: ninguna.

> El dueño del bar ha abierto con la persiana a medias. Dentro hay cuatro hombres y una botella de orujo. Me ve en la puerta.
>
> «Pasa, el de la torre. Invita la casa. Por si acaso.»

- Si `bandera:ayudo_bar`: ««El que me ayudó con los cristales», le dice a los otros. Me sirve el primero y el más lleno.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Entrar y beber» | `medida:animo+1` · `medida:pueblo+1` · `bandera:ultima_ronda` | Brindamos sin decir por qué. Uno empieza a cantar una jota y se para a la mitad. Nadie la termina. |
| «Dar las gracias y seguir» | — | «Tú te lo pierdes», dice. Baja la persiana del todo. |
#### `f_dia_viuda` — La viuda de Ramiro (identidad)

Cuándo: días 4, 5 · peso 6. Condiciones: `bandera:cartel_ramiro|bandera:pregunto_ramiro|bandera:anillo_manantial|bandera:salvo_manta`.

> La mujer del cartel de Ramiro barre su portal. Me ve y se para. Mira mi mano.
>
> Lleva un anillo de casada. Uno solo.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Devolverle el anillo del manantial» | `bandera:devolvio_anillo` · `medida:pueblo+1` (pide `bandera:anillo_manantial`) | Lo coge con dos dedos. Lee la inscripción por dentro. Se lo pone en el mismo dedo, encima del suyo. «Gracias», dice. Y entra sin cerrar la puerta. |
| «Darle el pésame» | `medida:pueblo+1` | «Todavía no está muerto», dice. Y sigue barriendo, más fuerte. |
| «Seguir» | — | Barre detrás de mí, como si borrara mis pasos. |
#### `f_dia_guante` — El guante rojo (silenciosa)

Cuándo: días 4, 5 · peso 8. Condiciones: `bandera:busco_r12`.

> En el tablón de la iglesia hay un guante pequeño de lana roja, clavado con una chincheta. Debajo: «¿De quién es? Preguntar en la casa del cura.»
>
> Es igual que el de la zarza del camino.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Ir a la casa del cura» | `bandera:fue_casa_cura` | Abre una mujer mayor. «Ya no hace falta», dice antes de que hable. «Ya apareció.» No dice quién. No dice cómo. |
| «Dejarlo» | — | El guante se mueve con el viento, como si saludara. |
#### `f_dia_conforme` — CONFORME (identidad)

Cuándo: días 4, 5 · peso 5. Condiciones: ninguna.

> En la puerta de la casa de mi abuelo, alguien ha escrito con cal, en mayúsculas torcidas: «CONFORME».
>
> La palabra le ocupa toda la puerta.

- Si `bandera:sabe_p_firma`: «Ventilación conforme. Lo que firmó en el setenta y nueve. Alguien más lo sabe. Alguien quiere que yo sepa que lo sabe.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Borrarla» | `bandera:borro_conforme` | Con el agua de la fuente y la manga. La cal no sale del todo. Se queda una sombra blanca. |
| «Preguntar a la vecina quién fue» | `bandera:pregunto_conforme` | «Los de aquí no», dice, sin abrir más que una rendija. «Los de aquí sabemos leer.» |

_Nota:_ Eco de p_firma; no da la pieza

#### `f_dia_rebato` — A rebato (silenciosa)

Cuándo: días 5 · peso 5. Condiciones: ninguna.

> Las campanas tocan a rebato. Rápido, desordenado, como cuando hay fuego. La gente sale a la plaza y mira a todas partes.
>
> No hay fuego. No hay nada.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Subir a la torre de la iglesia» | `medida:exposicion+1` · `bandera:subio_rebato` | Arriba hay un crío de doce años tocando como un loco, llorando. «Para que se vayan», dice. No sé quiénes. |
| «Esperar en la plaza» | — | Paran de golpe. Nadie vuelve a casa enseguida. |
#### `f_dia_curva` — Desde la curva (identidad)

Cuándo: días 5 · peso 4. Condiciones: ninguna.

> Paro la furgoneta en la curva desde donde se ve todo Valdara. Me bajo. Me quedo mirando.
>
> El lunes que llegué, el pueblo me pareció feo.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Mirar hasta memorizarlo» | `medida:animo+1` · `bandera:memorizo_valdara` | La iglesia, la plaza, el bar, la tienda, el tejado de mi abuelo. Lo repaso dos veces, como quien estudia. |
| «Seguir sin mirar» | — | No miro. Ya lo veré cuando cierre los ojos. |

### Tarde (cabaña) (8)

#### `f_tar_alambre` — El alambre (confianza)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> La llave del manantial vuelve a estar cerrada. El mismo alambre, más vueltas. Y, colgada del alambre, una medalla de la Virgen del Carmen.
>
> La de los mineros.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Quitar el alambre y la medalla» | `bandera:quito_medalla` · `medida:exposicion+1` | Abro. Me guardo la medalla. Esa noche, el agua sale clara y fría y sabe a hierro. |
| «Dejarlo cerrado» | `recurso:lena-1` | Si alguien quiere que el agua no baje, tendrá sus razones. Vuelvo a fundir escarcha. |
#### `f_tar_despedida` — Por si acaso (identidad)

Cuándo: días 4, 5 · peso 5. Condiciones: ninguna.

> Saco una hoja del parte y empiezo a escribir. No un parte: lo que ha pasado de verdad, para quien suba a relevarme. Por si acaso.
>
> Me sale una página. Me sale otra.

- Si `bandera:hizo_cronologia`: «Copio la cronología de la madrugada. Sigue faltando el viernes. Pongo «viernes: ?» y sigo.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Dejarla en el cajón de la emisora» | `bandera:escribio_relevo` | La doblo en tres y la meto debajo del manual de la emisora. Quien lo abra, la encontrará. |
| «Romperla» | `medida:animo-1` | No sé contarlo sin que parezca que estoy loco. La rompo en trozos muy pequeños. |
#### `f_tar_silla` — La silla (recursos)

Cuándo: días 4, 5 · peso 7. Condiciones: `recurso:lena<=0`.

> Ya no queda leña. Queda la mesa, dos sillas, el banco del porche y las tablas de la leñera.
>
> La silla de la cocina es la que cojea.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Romper la silla» | `recurso:lena+1` · `bandera:quemo_silla` | Se rompe con un ruido de hueso. Arde muy bien. Ahora cenamos de pie. |
| «Aguantar el frío» | `medida:animo-1` · `medida:exposicion+1` | Nos ponemos toda la ropa encima, uno al lado de otro, como animales. |
#### `f_tar_luz_torre` — La luz roja (silenciosa)

Cuándo: días 3, 4, 5 · peso 5. Condiciones: `!bandera:torre_sin_corriente`.

> La luz roja de la torre, la que avisa a los aviones, parpadea fuera de su ritmo. Tres rápidas, una larga. Tres rápidas, una larga.
>
> Nunca ha hecho eso.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Apuntar el ritmo» | `bandera:apunto_ritmo_torre` | Lo apunto con rayas y puntos. Cuando lo leo, me doy cuenta de que es el mismo ritmo que los pitidos de la radio. |
| «Subir a mirar la caja» | `medida:exposicion+1` · `bandera:subio_caja_luz` | La caja está precintada. El precinto es nuevo, con el sello de una empresa que no conozco: un triángulo dentro de un círculo. |

_Nota:_ El triángulo dentro de un círculo: logotipo de Vértice; eco de p_torre sin dar la pieza

#### `f_tar_sol` — El último rato de sol (cotidiana)

Cuándo: días 4, 5 · peso 4. Condiciones: `niebla<=3`.

> Entre dos nieblas, media hora de sol. Me siento en el banco del porche con los ojos cerrados y la cara levantada.
>
> Calienta. Calienta de verdad.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Quedarme hasta que se vaya» | `medida:animo+1` | Cuando se va, la piel de la cara me sigue caliente un rato. Lo guardo, como el melocotón. |
| «Llamar a los de dentro» | `medida:pueblo+1` · `medida:animo+1` (pide `dentro:alguien>=1`) | Salen uno a uno, guiñando los ojos. Nos quedamos los cuatro en el banco, sin hablar, como viejos en una plaza. |
#### `f_tar_fotos` — Las fotos (identidad)

Cuándo: días 4, 5 · peso 5. Condiciones: `!bandera:rompio_foto`.

> En el fondo de la mochila, las fotos que traje. Mi madre en la playa de Gijón. Sofía en el portal. Yo con el abuelo, de crío, delante de una torre que no reconozco.
>
> La estufa está encendida.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Quemarlas» | `medida:animo-1` · `bandera:quemo_fotos` | Las echo de una en una. La del abuelo tarda más en arder. |
| «Clavarlas en la pared del cuartel» | `medida:animo+1` · `bandera:fotos_pared` | Tres chinchetas. Ahora alguien me mira desde la pared mientras ceno. |
| «Mirar la torre de la foto» | `bandera:miro_torre_foto` | Es esta torre. Con otra pintura, sin la antena nueva. Yo tendría cinco años. |

_Nota:_ La foto con el abuelo delante de la torre depende de PASADO_DANIEL (propuesta sin aprobar); se cruza con tar_vaho de EVENTOS_2

#### `f_tar_radio_muda` — Nadie contesta (silenciosa)

Cuándo: días 5 · peso 5. Condiciones: ninguna.

> Llamo a Salcedo por la emisora a la hora de siempre. No contesta. Llamo al canal del turno de noche. No contesta.
>
> Pruebo todos los canales. En todos, el mismo soplido de nada.

- Si `bandera:conto_salcedo`: «Salcedo siempre contestaba al segundo intento. Siempre. Le dejo dicho al vacío lo que no le dije en persona.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Seguir llamando cada media hora» | `bandera:llamo_todos_canales` | A las ocho, por fin, un clic, como alguien que aprieta el botón para hablar. No habla. Suelta. |
| «Dejar el micro colgado» | `medida:animo-1` | Lo cuelgo en su gancho. Por primera vez desde que llegué, no tengo a quién dar parte. |
#### `f_tar_camiones_bajan` — Los camiones bajan (silenciosa)

Cuándo: días 5 · peso 4. Condiciones: ninguna.

> Por la carretera del valle bajan camiones militares en fila, con las luces encendidas aunque es de día. Doce. Los cuento.
>
> Ninguno sube.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Contarlos otra vez con los prismáticos» | `bandera:conto_camiones_bajan` | En la caja del último, alguien me mira. Levanta la mano. No sé si saluda o si pide algo. |
| «Darles la espalda» | — | El ruido tarda mucho en irse del valle. |

### Noche (7)

#### `f_noc_mirilla_espalda` — De espaldas (silenciosa)

Cuándo: días 3, 4, 5 · peso 5. Condiciones: `niebla>=2|dia>=4`.

> Por la mirilla: alguien en el porche, de espaldas a la puerta. Quieto. Mirando el bosque.
>
> No llama. No se va. Lleva ropa de pueblo, de domingo.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Esperar» | `medida:animo-1` · `bandera:espero_espalda` | Una hora. Luego baja los escalones, despacio, y se mete entre los árboles sin volverse nunca. |
| «Decirle algo a través de la puerta» | `medida:exposicion+1` · `bandera:hablo_espalda` | «¿Quiere algo?» Gira la cabeza un poco, solo un poco. Lo justo para que yo sepa que me ha oído. |
#### `f_noc_pierna_peor` — Peor (dilema)

Cuándo: días 3, 4, 5 · peso 7. Condiciones: `dentro:etapa2>=1`.

> La pierna de uno de los de dentro ha empeorado. Lo sé porque ya no la esconde. La tiene estirada hacia la estufa, como quien la ofrece.
>
> No se queja. Sonríe un poco cuando le miro.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Darle mi manta y acercarlo al fuego» | `recurso:mantas-1` · `recurso:lena-1` · `bandera:acerco_al_fuego` (pide `recurso:mantas>=1`, `recurso:lena>=1`) | La sonrisa se le va. Respira mejor. Por la mañana, la piel de la pierna está menos gris, o eso quiero ver. |
| «Dormir con la linterna en la mano» | `bandera:linterna_en_mano` | No duermo. Él tampoco. A las tres me pregunta, muy amable, si puedo apagar la linterna. No la apago. |
| «Hacer como si no lo viera» | `medida:animo-1` | Por la noche oigo un ruido como de arrastrar. Por la mañana su catre está más cerca del mío. |

_Nota:_ Pista hacia p_pierna (el calor la frena) sin dar la pieza

#### `f_noc_incendio` — Valdara arde (silenciosa)

Cuándo: días 3, 4, 5 · peso 4. Condiciones: ninguna.

> Desde el porche se ve un resplandor naranja en el valle. Valdara. No es una casa: son varias.
>
> No se oyen sirenas. No hay sirenas que puedan llegar.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Llamar por radio» | `bandera:llamo_incendio` | Contesta una voz que no es la de Salcedo. «Recibido. No es asunto suyo. Siga con su servicio.» |
| «Mirarlo hasta que se apague» | `medida:animo-1` · `bandera:vio_arder` | Tarda tres horas. Por la mañana, sobre el valle, una nube marrón en lugar de niebla. |
#### `f_noc_golpes_fred` — El ritmo de Fred (confianza)

Cuándo: días 3, 4, 5 · peso 8. Condiciones: `!vecino:fred:dentro` · `bandera:dejo_fuera_fred|bandera:fred_rechazado|vecino:fred:ido|bandera:fred_va_solo`.

> Llaman a la puerta: dos golpes, pausa, tres. El ritmo de Fred. El mismo con que llamó el miércoles.
>
> Fred no está.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Abrir» | `medida:exposicion+2` · `bandera:abrio_ritmo_fred` · abre `f_man_gorra` al día siguiente | No hay nadie en el porche. En la barandilla, la gorra de Fred, mojada de niebla. La meto dentro y la dejo junto a la estufa. |
| «Preguntar el santo y seña del cuartel» | `bandera:pregunto_sena` | Silencio. Luego, otra vez: dos golpes, pausa, tres. Exactamente igual. Como una grabación. |
| «No abrir» | `medida:animo-1` | Llaman una tercera vez. La tercera, más despacio, como quien se cansa de esperar a alguien que sabe que está. |

_Nota:_ Cadena de Fred: f_noc_golpes_fred → f_man_gorra

#### `f_noc_linterna` — Las pilas (recursos)

Cuándo: días 4, 5 · peso 5. Condiciones: ninguna.

> La linterna parpadea. Se pone amarilla. Se pone naranja. Le doy golpes y vuelve, débil.
>
> Si se apaga, la noche entera es de la niebla.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Cambiarle las pilas» | `recurso:pilas-1` (pide `recurso:pilas>=1`) | Vuelve el blanco. Cuento las que quedan. Las vuelvo a contar. |
| «Dejarla apagada y fiarme del quinqué» | `bandera:sin_linterna` | El quinqué no llega a las esquinas. Las esquinas, esta noche, se hacen más grandes. |
#### `f_noc_organo` — El órgano (silenciosa)

Cuándo: días 4, 5 · peso 3. Condiciones: `niebla>=2`.

> A medianoche, desde el valle, se oye un órgano. Una música de iglesia, larga, llena de notas bajas.
>
> La iglesia de Valdara no tiene órgano. Tiene un armonio que no funciona desde el setenta y nueve.

- Si `rasgo:radio_noche==verbena`: «Es el mismo pasodoble de la radio. Tocado muy despacio, como un funeral.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Salir al porche a escuchar» | `medida:exposicion+1` · `bandera:oyo_organo` | Dura lo que dura una misa. Al acabar, aplausos, muy pocos, como en la emisora. Luego, nada. |
| «Cerrar los postigos» | — | Con los postigos cerrados se sigue oyendo. Más bajo. Más cerca. |
#### `f_noc_odio_luz` — Que la apague (dilema)

Cuándo: días 4, 5 · peso 7. Condiciones: `dentro:etapa2>=1`.

> El de dentro me pide que apague el quinqué. Por favor. Lo pide sin mirarlo, con la cara vuelta a la pared.
>
> Lleva todo el día sin comer.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «No apagarlo» | `bandera:no_apago_por_el` | Se queda de cara a la pared toda la noche. Hacia las tres, oigo que llora. O algo que suena como llorar. |
| «Bajarla hasta casi nada» | `bandera:bajo_luz_por_el` · `medida:exposicion+1` | Suspira. Se da la vuelta. A la luz mínima, sus ojos brillan un poco, como los de un gato. |
| «Pasar la noche fuera, en la torre» | `medida:exposicion+1` · `bandera:noche_torre_sola` | Subo con la manta. Desde arriba, la ventana del cuartel es un cuadrado rojo pequeño. A las cuatro se apaga. |

### Madrugada (8)

#### `f_mad_suelo` — Golpes bajo el suelo (silenciosa)

Cuándo: días 3, 4, 5 · peso 4. Condiciones: `noche en vela (rasgo vela)`.

> Golpes. No en la puerta: abajo, debajo de la torre. Metálicos, espaciados, como alguien que da con un martillo en una tubería muy lejos.
>
> Cuento los segundos entre uno y otro: doce.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Bajar a la caseta del generador» | `medida:exposicion+1` · `bandera:bajo_golpes` | En la caseta los golpes se oyen más. Vienen del suelo de hormigón, de debajo de la placa que nunca he levantado. |
| «Contar hasta que paren» | `bandera:conto_golpes` | Paran a los doce minutos. Justo a los doce. |

_Nota:_ «Doce minutos»: eco de p_torre sin dar la pieza

#### `f_mad_dormido` — Habla dormido (silenciosa)

Cuándo: días 3, 4, 5 · peso 5. Condiciones: `dentro:alguien>=1`.

> Uno de los de dentro habla en sueños. Murmullos sin sentido, luego, de golpe, una frase entera, muy clara.
>
> No es su voz de siempre.

- Variante si `vecino:matias:dentro&vecino:matias==infectado`: «Matías habla en sueños. Murmullos, y luego, muy claro, con voz de capataz: «Nos dijeron que no bajáramos.» Una y otra vez. Como si alguien se lo dijera a él y él lo repitiera.»
- Variante si `vecino:remedios:dentro&vecino:remedios==infectado`: «Remedios habla en sueños. «Anselmo, que te subo la cena. Anselmo. Que se enfría.» Se sienta en el catre, con los ojos cerrados, y estira los brazos como quien lleva una bandeja.»
- Variante si `vecino:pilar:dentro&vecino:pilar==infectado`: «Pilar habla en sueños, con una voz que no es la suya, más vieja, más cariñosa: «Danielito. Danielito, ven.» Nadie me ha llamado así desde que murió mi abuelo.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Escuchar» | `bandera:escucho_dormido` | Repite la frase tres veces y se calla. Se da la vuelta. Ronca. |
| «Despertarle» | `medida:pueblo-1` | Abre los ojos de golpe y me mira como si no supiera quién soy. Luego sí. «¿Qué?» No le digo nada. |

_Nota:_ Variante de Pilar infectada: canon (GUION_MAESTRO §3, p_elegido: «un infectado que le llama Danielito»)

#### `f_mad_silencio` — Todo se para (silenciosa)

Cuándo: días 3, 4, 5 · peso 4. Condiciones: `noche en vela (rasgo vela)`.

> De golpe, todo se para. El generador. El viento. El tic de la estufa. Hasta mi reloj, juraría.
>
> Un silencio tan entero que oigo la sangre en los oídos.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Contar» | `bandera:conto_silencio` | Cuarenta segundos. Luego, todo vuelve a la vez, como si alguien hubiera soltado un botón. |
| «Contener la respiración» | `medida:animo-1` | No la suelto hasta que vuelve el ruido. Cuando vuelve, me doy cuenta de que no era el único que la contenía. |

_Nota:_ Pide al director de silencio un hueco largo

#### `f_mad_grieta` — El cristal (silenciosa)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> Un chasquido seco. La grieta del cristal ha llegado al marco. El cristal aguanta, entero, partido en dos por una línea que brilla.
>
> Al otro lado de la línea, la noche parece un poco más cerca.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Clavar una tabla por dentro» | `recurso:lena-1` · `bandera:cristal_tablas` | Ya no hay ventana en el cuartel. Solo la madera, y por las rendijas, a ratos, un hilo de aire frío. |
| «Dejarlo» | `medida:animo-1` | Duermo de cara a la ventana. Si se rompe, quiero verlo. |
#### `f_mad_perro` — El perro, en la puerta (silenciosa)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> El perro de Tomás se levanta, va a la puerta y mueve el rabo. Gime bajito, contento, como cuando llega alguien conocido.
>
> Fuera no se oye nada.

- Si `vecino:tomas:ido|bandera:tomas_fuera`: «Así movía el rabo cuando llegaba Tomás. Exactamente así.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Abrir una rendija» | `medida:exposicion+1` · `bandera:abrio_al_perro` | El perro sale disparado a la niebla. Lo oigo correr, ladrar dos veces, contento. Luego, nada. No vuelve. |
| «Sujetarlo» | `bandera:sujeto_perro` | Tiembla entero entre mis brazos. Sigue moviendo el rabo. Hasta el alba no deja de mirar la puerta. |
#### `f_mad_cuenta` — Alguien cuenta (silenciosa)

Cuándo: días 4, 5 · peso 4. Condiciones: `noche en vela (rasgo vela)` · `niebla>=2`.

> Desde fuera, junto a la pared, una voz baja cuenta. «Uno. Dos. Tres.» Despacio. Como quien cuenta bultos.
>
> Se para en el número de los que estamos dentro. Luego empieza otra vez.

- Si `ocupantes==0`: «Se para en el uno. Siempre en el uno.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Gritar que se vaya» | `medida:exposicion+1` | La voz se calla. Al rato, más cerca de la puerta: «Uno.» |
| «No respirar» | `medida:animo-1` · `bandera:oyo_contar` | Cuenta hasta el alba. En voz baja. Sin equivocarse nunca. |
#### `f_mad_pulsador` — La luz del pulsador (silenciosa)

Cuándo: días 4, 5 · peso 4. Condiciones: `noche en vela (rasgo vela)` · `!bandera:torre_sin_corriente`.

> En la emisora parpadea la luz roja del pulsador de llamada. Alguien quiere hablar por el canal.
>
> A las cuatro de la madrugada.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Contestar» | `bandera:contesto_pulsador` | Solo respiración. Larga. Luego, una voz de mujer, muy cerca del micrófono: «¿Sigue ahí?» Y se corta. |
| «Desenchufar la emisora» | `bandera:desenchufo_emisora` | La luz se apaga. La de la torre, no. |
#### `f_mad_recuerdo` — La última noche (identidad)

Cuándo: días 4, 5 · peso 4. Condiciones: `noche en vela (rasgo vela)`.

> No duermo. Me pongo a recordar, por orden, todo lo que ha pasado desde el miércoles. No me sale por orden.
>
> Me sale el abuelo, que no tiene nada que ver.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Dejarme ir con el recuerdo» | `medida:animo+1` · `bandera:recuerda_abuelo` | El abuelo enseñándome a hacer nudos en el porche de su casa. «Este no se suelta nunca.» Me quedo dormido haciendo el nudo con la sábana. |
| «Apuntar todo lo que ha pasado» | `bandera:hizo_cronologia` | Una página entera, por días. Al acabar, veo que me he saltado el viernes. No sé qué hice el viernes. |

_Nota:_ Recuerdo del abuelo: depende de PASADO_DANIEL (propuesta sin aprobar)


## 5. Familias nuevas del viaje (`Cabana/cabana.json`)

| Familia | Cuándo | Probabilidad | Señal |
|---|---|---|---|
| `e_via_vacas` | ida, vuelta · días 1, 2 | 0.14 | bulto |
| `e_via_piedras` | ida · días 1 | 0.2 | bulto |
| `e_via_autostop` | ida · días 1 | 0.18 | voz |
| `m_via_mujer_maleta` | vuelta · días 2, 3 | 0.12 | voz |
| `m_via_corzo_abierto` | ida, vuelta · días 2, 3 | 0.12 | bulto |
| `m_via_niebla_parada` | ida, vuelta · días 2, 3 | 0.15 (+0.05 por niebla) | bulto |
