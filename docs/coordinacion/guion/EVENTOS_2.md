# THE FOG — Guion maestro · Eventos 2 (la baraja grande)

Parte de `docs/coordinacion/GUION_MAESTRO.md`, al lado de `EVENTOS.md`. Diseño del coordinador (hilo eventos,
2/12/2026), por encargo de Josemi: **«millones de posibilidades, no hay dos partidas iguales»**.

**Fuente única:** este documento lo escribe `tools/eventos/eventos2.py` a partir de los mismos datos que generan las
cartas (`Assets/Resources/Cartas/<id>.json`). Para cambiar un evento se cambia el script y se vuelve a ejecutar.

## 1. Estrategia

1. **Rellenar los ratos que siempre eran iguales.** La medida de variedad (informe `docs/hilos/eventos.md`) enseñaba
   que la madrugada no traía nunca nada (98 % de las veces) y que la mañana y la tarde de la cabaña eran casi siempre
   las mismas. Ahí va la mayoría de los eventos nuevos.
2. **Pequeños, raros y con motivo.** Casi todos son cotidianos o silenciosos: un vaso de agua, un pájaro muerto en el
   porche, una partida de brisca. Cada uno pide algo concreto para salir (quién duerme dentro, la pierna, el rasgo de
   la partida, lo que se vio ayer), así que dos partidas no los juntan igual. Todos salen **una sola vez** por partida.
3. **Se encadenan.** Un evento abre otro días después (`abre`/`retraso`): el pájaro que se tira al monte vuelve; la
   luz de la mina se pregunta en el bar; el gato del pueblo sube a la cabaña; la voz de la banda ciudadana vuelve de
   noche; la escalera del tejado se queda sin nadie. Y siembran banderas que leen otros (el reloj parado, la hoja del
   diario, el hacha debajo del catre).
4. **La semilla pone el tiempo, la radio y el sueño.** Tres rasgos nuevos en `_memoria.json`: `tiempo` (escarcha,
   llovizna, viento, calma), `radio_noche` (rosario, pitidos, verbena) y `vela` (qué noches de la demo pasa Daniel en
   vela; solo esas madrugadas traen algo, salvo un motivo fuerte). Con los rasgos que ya había, el punto de partida
   pasa de unas 2.000 combinaciones a más de 9.600 distintas en 10.000 semillas.
5. **Terror por estética, nunca susto barato.** Nadie salta. La niebla entra por debajo de la puerta; una nana que
   cantaba su madre; un viejo que mira a la mina; la escarcha con el hueco de una mano. Ningún evento da piezas de la
   verdad (apartado 3 del guion maestro): solo pistas que empujan hacia los caminos que ya existen.
6. **Ritmo.** Para que lo nuevo no quite sitio a la historia (la llave del abuelo, Elena, la gasolinera…), el motor
   saca ahora **dos cartas por la mañana, dos en Valdara y dos por la tarde** (antes una) y **una en la madrugada**
   (antes ninguna). Pendiente de aprobar por Josemi: una partida de tres días pasa de unas 17 cartas a unas 29.

## 2. Los eventos


### A. Madrugada

#### `madr_reloj` — Las tres y doce (silenciosa)

Cuándo: días 1, 2, 3 · peso 7. Condiciones: `noche en vela (rasgo vela)` · `dia>=2`.

> Me despierto sin saber por qué. El reloj de la muñeca marca las tres y doce.
>
> Lo miro un rato. La aguja larga no se mueve.

- Si `bandera:daniel_no_fiable`: «Tengo la sensación de haberme despertado ya otras veces a esta misma hora. No me acuerdo de ninguna.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Darle cuerda» | `bandera:reloj_cuerda` | Doy cuerda hasta que hace tope. Vuelve a andar. A las tres y trece me duermo. |
| «Dejarlo así» | `bandera:reloj_parado` | Que se quede en las tres y doce. Por la mañana sigo sin saber qué hora es. |

_Nota:_ Siembra reloj_parado (lo lee man_diario)

#### `madr_respiraciones` — Respiraciones (silenciosa)

Cuándo: días 1, 2, 3 · peso 9. Condiciones: `dentro:infectado>=1|noche en vela (rasgo vela)` · `dentro:alguien>=1`.

> En el cuartel duermen. Desde mi catre oigo respirar a todos, cada uno a su ritmo.
>
> Sin querer, empiezo a contarlas.

- Si `dentro:infectado>=1`: «Una de ellas no va al ritmo de nadie. Coge aire muy despacio, mucho rato, y lo suelta de golpe, como quien ha estado mucho tiempo debajo del agua.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Contarlas hasta el final» | `bandera:conto_respiraciones` · `si(dentro:infectado>=1):bandera:respiracion_rara` | Cuento hasta cien. Me duermo contando. |
| «Darme la vuelta» | — | Me pongo de cara a la pared. Las sigo oyendo igual. |

_Nota:_ Informa sin decir quién: si hay un infectado dentro, una respiración no casa (respiracion_rara)

#### `madr_cocina` — Un vaso de agua (cotidiana)

Cuándo: días 1, 2, 3 · peso 8. Condiciones: `noche en vela (rasgo vela)` · `ocupantes==0` · `medida:animo<=6`.

> No puedo dormir. Me levanto a por agua. La cocina está helada y el grifo tarda en dar.
>
> Me quedo de pie, descalzo, con el vaso en la mano.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Beber y volver a la cama» | — | El agua sabe a cañería. Vuelvo a la cama y me tapo hasta la nariz. |
| «Sentarme a esperar que amanezca» | `medida:animo-1` · `bandera:espero_amanecer` | Me siento en la silla de la cocina. A las seis, la ventana se pone gris. Nadie me ha visto. |

_Nota:_ 

#### `madr_generador` — El generador tose (recursos)

Cuándo: días 1, 2, 3 · peso 5. Condiciones: `noche en vela (rasgo vela)` · `!bandera:torre_sin_corriente` · `recurso:gasolina<=1`.

> Abajo, el generador cambia de ruido. Tose dos veces, se recupera, vuelve a toser.
>
> Si se para, se para la torre.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Bajar con la linterna» | `recurso:pilas-1` · `bandera:bajo_generador_noche` (pide `recurso:pilas>=1`) | Bajo en camiseta. El filtro estaba medio tapado. Lo golpeo con la mano hasta que el ruido se endereza. |
| «Taparme la cabeza» | `bandera:generador_toso` · `si(recurso:gasolina<=0):bandera:torre_paro_noche` | Me tapo. Cuento las toses. A la sexta dejo de contar. |

_Nota:_ Con el bidón vacío, taparse deja torre_paro_noche (la usa el guion de la torre)

#### `madr_luz_monte` — Una luz en el monte (identidad)

Cuándo: días 2, 3 · peso 8. Condiciones: `noche en vela (rasgo vela)`.

> Por la ventana, monte arriba, una luz. Pequeña, amarilla, quieta. Donde está la mina no vive nadie.
>
> Se apaga. Se vuelve a encender un poco más abajo.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Apuntarlo en el diario» | `bandera:vio_luz_mina` · abre `dia_luz_pregunta` al día siguiente | «3:40. Una luz en la pista de la mina. Baja.» La letra me sale temblando. |
| «Correr la cortina» | `bandera:no_miro_luz` | Corro la cortina. La luz se queda en el párpado un buen rato. |

_Nota:_ Siembra vio_luz_mina; abre dia_luz_pregunta al día siguiente en Valdara

#### `madr_radio` — La emisora sola (silenciosa)

Cuándo: días 1, 2, 3 · peso 5. Condiciones: `noche en vela (rasgo vela)` · `!bandera:torre_sin_corriente` · `dia>=2|bandera:hablo_con_voz`.

> La emisora se enciende sola con un chasquido. No hay voz en el canal.
>
> Hay otra cosa.

- Variante si `rasgo:radio_noche==rosario`: «La emisora se enciende sola con un chasquido. Una mujer reza el rosario, muy lejos, en una frecuencia que no es la nuestra. Va por el cuarto misterio. Al final de cada avemaría hay un silencio un poco más largo de lo normal.»
- Variante si `rasgo:radio_noche==pitidos`: «La emisora se enciende sola con un chasquido. Pitidos. Tres cortos, uno largo. Otra vez. Otra vez. No es morse. O no es un morse que yo sepa.»
- Variante si `rasgo:radio_noche==verbena`: «La emisora se enciende sola con un chasquido. Música de verbena, un pasodoble con mucho eco, como grabado en un pabellón vacío. Cuando acaba, aplauden. Muy pocas manos.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Escuchar hasta el final» | `bandera:escucho_radio_madrugada` · `si(rasgo:radio_noche==pitidos):bandera:oyo_pitidos` | Dura cuatro minutos. Luego, estática, y la luz del dial se apaga sola. |
| «Apagarla» | — | Giro el mando hasta el tope. El chasquido me deja los oídos zumbando. |

_Nota:_ Rasgo nuevo radio_noche (rosario, pitidos, verbena): la misma noche suena distinta en cada partida

#### `madr_pierna` — La pierna fría (identidad)

Cuándo: días 1, 2, 3 · peso 10. Condiciones: `medida:exposicion>=7|noche en vela (rasgo vela)` · `bandera:daniel_pierna|medida:exposicion>=4`.

> La pierna derecha me despierta. No duele. Está fría, de dentro afuera, como si la hubiera tenido metida en el río.
>
> La toco. No la noto del todo.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Acercarla a la estufa» | `recurso:lena-1` · `medida:exposicion-1` (pide `recurso:lena>=1`) | Echo un leño y me siento con la pierna estirada hacia el fuego. A la media hora vuelve el hormigueo. Nunca me había alegrado de un hormigueo. |
| «No mirarla» | `medida:exposicion+1` · `bandera:no_miro_pierna` | Me tapo. Mañana. Mañana la miro. |

_Nota:_ El calor frena (canon p_pierna): acercarla baja exposición

#### `madr_sofia` — El teléfono (identidad)

Cuándo: días 1, 2, 3 · peso 8. Condiciones: `noche en vela (rasgo vela)` · `medida:animo<=5` · `!bandera:carta_rota`.

> Sueño que suena el teléfono del piso de Valladolid. Sé que es Sofía. Sé que no lo voy a coger.
>
> Me despierto con la mano estirada hacia una mesilla que aquí no existe.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Levantarme a escribirle» | `bandera:sueno_sofia` · `medida:animo+1` | Escribo dos líneas en el margen del diario. No digo nada importante. Me sienta bien igual. |
| «Quedarme quieto» | `medida:animo-1` | Me quedo con la mano fuera de la manta hasta que se me enfría. |

_Nota:_ 

#### `madr_fred` — Fred no duerme (confianza)

Cuándo: días 1, 2, 3 · peso 9. Condiciones: `noche en vela (rasgo vela)` · `vecino:fred:dentro`.

> Fred está sentado junto a la estufa, con la gorra puesta, mirando las brasas. No me ha oído levantarme.
>
> —Las noches de antes eran más cortas —dice, sin volverse.

- Si `bandera:fred_sabe_juli`: «—A Julián le daban miedo las brasas —dice luego—. Decía que se parecían a la galería siete.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Sentarme con él» | `medida:fred+1` · `bandera:madrugada_con_fred` | No hablamos. A las cinco me pasa la petaca. Bebo. Me la devuelve sin limpiar el gollete. |
| «Hacerme el dormido» | — | Vuelvo al catre despacio. Le oigo tararear algo muy bajo. Una jota, creo. |

_Nota:_ 

#### `madr_golpe` — Un golpe (silenciosa)

Cuándo: días 2, 3 · peso 7. Condiciones: `noche en vela (rasgo vela)` · `niebla>=2|!bandera:luz_porche`.

> Un golpe en la puerta. Uno solo. No es una llamada: es como si alguien hubiera apoyado el hombro.
>
> Espero el segundo. No llega.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Mirar por la mirilla» | `bandera:miro_golpe` · abre `man_marca_puerta` al día siguiente | El porche, la niebla, la tabla floja que cruje sola cuando hiela. Nadie. En la madera, a la altura de mi cara, una marca húmeda. |
| «Quedarme sentado» | `bandera:golpe_madrugada` | Me quedo sentado en el borde del catre hasta que deja de ser de noche. |

_Nota:_ Abre man_marca_puerta la mañana siguiente

#### `madr_perro_lejos` — Un perro, lejos (cotidiana)

Cuándo: días 2, 3 · peso 8. Condiciones: `noche en vela (rasgo vela)` · `bandera:perro_dejado|vecino:tomas:ido|bandera:tomas_fuera`.

> Muy lejos, hacia el pueblo, aúlla un perro. Para. Vuelve a empezar, más cerca de la mina.
>
> Pienso en el de Tomás. Pienso que no tengo por qué pensar en el de Tomás.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Seguir escuchando» | `bandera:oyo_perro_lejos` | Al cuarto aullido se corta en mitad, como si le hubieran tapado el hocico. |
| «Taparme los oídos» | — | Me duermo con las manos en las orejas. |

_Nota:_ 

#### `madr_escarcha` — La escarcha (silenciosa)

Cuándo: días 1, 2, 3 · peso 9. Condiciones: `noche en vela (rasgo vela)` · `rasgo:tiempo==escarcha`.

> El cristal de la ventana se ha llenado de escarcha. Helechos blancos, como siempre.
>
> En el centro hay un trozo sin helar. Del tamaño de una mano abierta.

- Si `bandera:daniel_no_fiable`: «Pongo mi mano encima, por dentro. Es igual que la mía.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Limpiarla con la manga» | — | Froto. Detrás, el porche vacío. La escarcha vuelve a cerrarse sobre el trozo limpio en un minuto. |
| «Dejarla» | `bandera:dejo_escarcha` | No la toco. Por la mañana la mano sigue ahí. Más alta, me parece. No puede ser. |

_Nota:_ 

#### `madr_torre_luz` — La luz de la torre (confianza)

Cuándo: días 1, 2, 3 · peso 9. Condiciones: `noche en vela (rasgo vela)` · `torre:alguien>=1`.

> Arriba, en la torre, la luz de la caseta se enciende y se apaga. Tres veces. Luego se queda encendida.
>
> Allí duerme alguien a quien subí yo.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Subir a ver» | `recurso:pilas-1` · `bandera:subio_torre_noche` · `si(torre:infectado>=1):medida:exposicion+1` (pide `recurso:pilas>=1`) | Subo los ochenta escalones con la linterna. Duerme. O está tumbado con los ojos abiertos. Desde la puerta no lo distingo. |
| «Esperar a que se apague» | — | No se apaga. Me duermo antes que ella. |

_Nota:_ 

#### `madr_niebla_puerta` — Por debajo de la puerta (silenciosa)

Cuándo: días 1, 2, 3 · peso 10. Condiciones: `noche en vela (rasgo vela)` · `niebla>=2|bandera:torre_paro_noche|bandera:ventana_abierta`.

> La niebla entra por debajo de la puerta. Muy despacio, pegada al suelo, como leche derramada.
>
> Huele a sótano.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Poner una toalla» | `bandera:toalla_puerta` | Enrollo la toalla y la pego al quicio. Por la mañana está mojada y fría, y huele igual. |
| «Mirarla avanzar» | `medida:exposicion+1` | Llega hasta la pata de la mesa. Ahí se queda, como si esperara permiso. |

_Nota:_ Niebla aire de la mina (canon p_niebla): el olor a sótano es pista, no pieza


### B. Mañana (cabaña)

#### `man_parabrisas` — El cristal de la furgoneta (cotidiana)

Cuándo: días 1, 2, 3 · peso 2. Condiciones: `rasgo:tiempo==escarcha|rasgo:tiempo==llovizna`.

> El parabrisas de la furgoneta amanece blanco. Hay que verlo antes de bajar al pueblo.

- Variante si `rasgo:tiempo==llovizna`: «Ha llovido fino toda la noche y se ha helado al amanecer. El parabrisas de la furgoneta es una sola lámina, lisa como un espejo sucio. Me veo en él, con la cara de no haber dormido.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Rascarlo con el carné de la Diputación» | `bandera:carne_rayado` | Rasco con el carné hasta que se ve la carretera. Mi foto queda arañada, de lado a lado. |
| «Echarle agua de la estufa» | `recurso:lena-1` (pide `recurso:lena>=1`) | El agua templada abre dos ríos negros en el hielo. El cristal cruje pero aguanta. |

_Nota:_ Rasgo nuevo tiempo (escarcha, llovizna, viento, calma)

#### `man_pajaro` — Un pájaro en el porche (silenciosa)

Cuándo: días 2, 3 · peso 2. Condiciones: ninguna.

> En el porche hay un arrendajo muerto. Entero, sin una marca, con las alas pegadas al cuerpo como si se hubiera dormido al vuelo.
>
> Está helado.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Enterrarlo junto a la leñera» | `bandera:pajaro_enterrado` | La tierra está dura. Hago un agujero pequeño con la pala. No sé por qué me tomo tantas molestias. |
| «Tirarlo al monte» | `bandera:pajaro_tirado` · abre `man_pajaro_otro` al día siguiente | Lo cojo por una pata y lo lanzo lejos. No oigo dónde cae. |
| «Dejarlo» | — | Lo dejo donde está. Al volver por la tarde ya no está. No han quedado plumas. |

_Nota:_ 

#### `man_pajaro_otro` — Otro (silenciosa)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> Otro arrendajo en el porche. En el mismo sitio. En la misma postura.
>
> No es el de ayer. El de ayer lo tiré al monte.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Enterrarlo esta vez» | `bandera:pajaro_enterrado` | Lo entierro. Pongo una piedra encima. Me siento estúpido y no quito la piedra. |
| «Mirar hacia el monte» | `medida:animo-1` | Entre los pinos no se mueve nada. Ni una rama. |

_Nota:_ Encadenada desde man_pajaro (tirarlo)

#### `man_botas` — Las botas (identidad)

Cuándo: días 2, 3 · peso 3. Condiciones: `bandera:daniel_no_fiable|bandera:no_miro_pierna|bandera:bebio_fuente`.

> Las botas están junto a la puerta, donde las dejé. Mojadas. Por dentro también.
>
> Anoche no salí. Estoy casi seguro de que anoche no salí.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Mirar la suela» | `bandera:barro_mina` · `medida:exposicion+1` | Barro en las suelas. Rojizo, con brillos, pegajoso. En el camino de la cabaña la tierra es negra. |
| «Ponerlas junto a la estufa» | `bandera:botas_secando` | Las pongo a secar. El cuartel huele a cuero mojado toda la mañana. |

_Nota:_ Barro rojizo de la mina: Daniel anda de noche hacia la mina (etapa de la infección, canon). No es alucinación

#### `man_lena` — La leña (recursos)

Cuándo: días 2, 3 · peso 2. Condiciones: ninguna.

> La leña de la leñera no está como la dejé. Yo apilo a la manera del abuelo, cruzada. Esta está en fila.
>
> Faltan troncos. O me lo parece.

- Si `vecino:matias:dentro|bandera:matias_confia`: «Matías apila así. En fila, como en los almacenes de la empresa.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Contarla» | `bandera:conto_lena` · `si(medida:pueblo<=3):recurso:lena-1` | Cuento dos veces. Me salen dos números distintos. |
| «Volver a apilarla cruzada» | `medida:animo+1` | Media hora de apilar. Me quita el frío y las ganas de pensar. |
| «Dejarlo» | `bandera:lena_movida` | Será el viento. No hay viento. |

_Nota:_ Con el pueblo en contra (pueblo<=3), sí falta leña

#### `man_diario` — Una línea en el diario (identidad)

Cuándo: días 2, 3 · peso 2.5. Condiciones: `bandera:daniel_no_fiable|bandera:espero_amanecer|bandera:reloj_parado`.

> Abro el diario para apuntar el parte. En la página de ayer, debajo de lo último que escribí, hay una línea más.
>
> Es mi letra.

- Si `bandera:reloj_parado`: «Al lado, una hora apuntada: 3:12.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Leerla» | `bandera:leyo_linea_diario` | «No apagues la torre aunque te lo pida el abuelo.» No recuerdo haberla escrito. El abuelo lleva tres años muerto. |
| «Arrancar la hoja» | `bandera:arranco_hoja_diario` · `medida:animo-1` | La arranco y la meto en la estufa sin leerla. Durante el resto del día me arrepiento. |

_Nota:_ Alucinación: la escribió Daniel de madrugada (exposición). Liga con p_torre sin darla

#### `man_cafe_fred` — El café de Fred (confianza)

Cuándo: días 2, 3 · peso 2.5. Condiciones: `vecino:fred:dentro`.

> Fred ha hecho café antes de que me levante. Ha usado mi cazo, mi café, mi taza.
>
> Está tan cargado que se queda pegado a la loza.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Tomármelo» | `medida:fred+1` · `medida:animo+1` | —Así lo hacíamos abajo —dice—. Para no dormirse en el relevo. No vuelvo a dormir hasta la noche. |
| «Decirle que no toque mis cosas» | `medida:fred-1` · `bandera:fred_rinyo_cafe` | Asiente. Lava la taza. No vuelve a tocar nada mío. Tampoco me vuelve a hacer café. |

_Nota:_ 

#### `man_parte_radio` — El parte del tiempo (silenciosa)

Cuándo: días 1, 2, 3 · peso 2. Condiciones: ninguna.

> En la radio de pilas, el parte de Radio Nacional: «Cielos despejados en toda la provincia de León. Heladas débiles.»
>
> Por la ventana no se ve la leñera.

- Si `niebla>=2|dia>=3`: «Dicen el nombre de los pueblos uno por uno. Valdara no lo dicen. Ni para bien ni para mal.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Apuntar la hora del parte» | `bandera:apunto_parte` | 8:05. Apunto también: niebla, cinco metros. No sé para quién lo apunto. |
| «Apagarla» | — | La apago. El silencio de después es peor que el parte. |

_Nota:_ 

#### `man_corzo` — El corzo (cotidiana)

Cuándo: días 1, 2, 3 · peso 2. Condiciones: `niebla<=2`.

> En el linde, un corzo. Quieto, mirando la cabaña. No come, no mueve las orejas.
>
> Nos miramos un rato largo.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Quedarme mirando» | `medida:animo+1` · `bandera:miro_corzo` | Al final se da la vuelta y se va sin prisa. Hacía días que no veía algo vivo que no tuviera miedo. |
| «Dar una palmada» | — | Se va de un salto. Me queda la palmada en las manos, picando. |

_Nota:_ Fauna (FAUNA.md): siempre lejos y en silueta

#### `man_foto` — La foto (identidad)

Cuándo: días 2, 3 · peso 2.5. Condiciones: `!bandera:foto_boca_abajo` · `rasgo:tiempo==viento|bandera:ventana_abierta`.

> La foto de Sofía se ha caído de la repisa. Boca abajo, en el suelo, con el cristal entero.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Levantarla» | `medida:animo-1` | Sale riéndose de algo que dije yo en el 85. No me acuerdo de qué. |
| «Dejarla así» | `bandera:foto_boca_abajo` | La dejo boca abajo. Paso por encima todo el día. |

_Nota:_ 

#### `man_bidon` — La marca del bidón (recursos)

Cuándo: días 2, 3 · peso 2. Condiciones: `dentro:alguien>=1|bandera:lena_movida`.

> Ayer hice una raya con la navaja en el bidón, a la altura de la gasolina. Hoy la gasolina está dos dedos más abajo.
>
> El generador no gasta tanto.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Atar la tapa con alambre» | `bandera:bidon_atado` | Doy diez vueltas de alambre. Si alguien lo quiere, que se corte las manos. |
| «Esconder un bidón en el monte» | `bandera:bidon_escondido` | Lo escondo bajo las ramas del pino grande. Ahora tengo que acordarme de qué pino es el grande. |

_Nota:_ 

#### `man_marca_puerta` — La marca (silenciosa)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> La marca de anoche sigue en la puerta. A la altura de mi cara. Se ha secado en un cerco blanquecino, como de sal.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Lijarla» | `bandera:lijo_marca` | Lijo hasta que sale madera nueva. Queda una mancha más clara. Ahora se ve más. |
| «Tocarla» | `medida:exposicion+1` | Está fría. Más fría que el resto de la puerta. Huele a la niebla de dentro de la mina. |

_Nota:_ Encadenada desde madr_golpe (mirar por la mirilla)


### C. Día (Valdara, entre parada y parada)

#### `dia_nina_ventana` — Una niña en la ventana (silenciosa)

Cuándo: días 1, 2, 3 · peso 2. Condiciones: ninguna.

> En un primer piso de la calle Real, una niña con el pelo muy corto pega la cara al cristal. Me saluda con la mano.
>
> Un brazo de mujer la aparta y corre la cortina.

- Variante si `dia==3`: «En el primer piso de la calle Real ya no hay cortina. Han clavado una manta por dentro. En una esquina de la manta asoma un dedo. Da tres golpecitos en el cristal.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Saludar» | `bandera:saludo_nina` | Saludo a una cortina. Me siento mayor de lo que soy. |
| «Seguir andando» | — | Sigo. Noto la cortina detrás de mí toda la calle. |

_Nota:_ 

#### `dia_coche` — Un coche en marcha (dilema)

Cuándo: días 1, 2, 3 · peso 2. Condiciones: `dia>=2`.

> Un Seat 127 aparcado en la cuneta, con el motor en marcha y la puerta del conductor abierta. Dentro no hay nadie. En el asiento, un bolso de mujer.
>
> El depósito está casi lleno.

- Si `dia>=3`: «En el cristal de atrás, con el dedo en el vaho, alguien ha escrito una fecha: 11-11-87.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Apagarlo y dejar las llaves en el bolso» | `medida:pueblo+1` · `bandera:apago_127` | Lo apago. Dejo las llaves en el bolso y el bolso debajo del asiento. Si vuelve, lo encontrará. |
| «Sacarle gasolina con la goma» | `recurso:gasolina+1` · `medida:pueblo-1` · `bandera:robo_127` | La gasolina sabe a lo que sabe. Lleno medio bidón. Nadie me ve. Eso creo. |
| «Dejarlo» | — | Lo dejo con el motor en marcha. Cuando vuelvo a pasar, se ha calado solo. |

_Nota:_ 

#### `dia_viejo_silla` — Un viejo en su puerta (confianza)

Cuándo: días 2, 3 · peso 2. Condiciones: ninguna.

> Un viejo sentado en una silla de enea en la puerta de su casa, con la boina puesta. Mira hacia el monte, hacia donde está la mina.
>
> Le doy los buenos días. No me contesta. No parpadea.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Ponerle mi bufanda» | `bandera:bufanda_viejo` · `medida:pueblo+1` | Le pongo la bufanda. Ni se mueve. Tiene las manos encima de las rodillas, abiertas, muy blancas. |
| «Preguntarle si está bien» | `bandera:pregunto_viejo` | —Ya viene —dice, sin dejar de mirar el monte—. Ya viene. No me dice quién. |
| «Seguir» | — | Sigo. Cuando miro atrás, la silla está vacía. |

_Nota:_ Infectado en etapa 3 sin nombre: quieto, mirando a la mina (CALIDAD §3). No es del reparto

#### `dia_buzon` — El buzón de Correos (silenciosa)

Cuándo: días 1, 2, 3 · peso 1.5. Condiciones: ninguna.

> El buzón amarillo de la plaza está lleno hasta la boca. Las cartas asoman por la ranura, mojadas de niebla. Desde que cortaron el puente no viene el cartero.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Mirar los remitentes» | `bandera:miro_buzon` | Facturas. Una postal de Benidorm. Un sobre con membrete: «Vértice, S. A. — Departamento de Personal». Dirigido a un muerto de la lista del 79. |
| «Empujarlas hacia dentro» | — | Las empujo con dos dedos. Caen al fondo con un ruido blando. |

_Nota:_ Pista de p_voladura/p_grisu sin cobrarla: el sobre de Vértice a un muerto del 79

#### `dia_gato` — Un gato (cotidiana)

Cuándo: días 1, 2, 3 · peso 1.5. Condiciones: ninguna.

> Un gato pardo me sigue de parada en parada, a diez metros. Si me paro, se para. Si le miro, se lava.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Darle algo de comer» | `recurso:comida-1` · `medida:animo+1` · `bandera:gato_comida` (pide `recurso:comida>=1`) · abre `noc_gato` | Le dejo un trozo de chorizo en el bordillo. Se lo come sin dejar de mirarme. |
| «Echarlo» | — | Pateo el suelo. Se va. Al rato está otra vez a diez metros. |

_Nota:_ Abre noc_gato esa misma noche si se le da de comer

#### `dia_cartel` — Se busca (silenciosa)

Cuándo: días 1, 2, 3 · peso 1.5. Condiciones: ninguna.

> Pegado en la persiana de la mercería, un papel escrito a mano: «SE BUSCA». Debajo, una foto de carné fotocopiada.

- Variante si `rasgo:caso_tele==desaparecido`: «Pegado en la persiana de la mercería, el mismo hombre del telediario. «SE BUSCA.» Han pegado diez carteles iguales, uno al lado de otro, hasta tapar la persiana entera.»
- Variante si `rasgo:caso_tele==ganado`: «Pegado en la persiana de la mercería: «SE BUSCA PERRO MASTÍN. NO MUERDE.» Alguien ha tachado «NO MUERDE» con bolígrafo.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Leerlo entero» | `bandera:leyo_cartel` | «Salió el miércoles a ver el ganado y no ha vuelto. Lleva chaqueta de pana marrón.» Y un teléfono que ya no da señal. |
| «Arrancar uno» | `bandera:arranco_cartel` | Lo arranco y lo doblo en cuatro. En la persiana quedan otros tres iguales. |

_Nota:_ Cambia con el rasgo caso_tele (la noticia de la tele)

#### `dia_mujer_cubo` — Lejía (confianza)

Cuándo: días 2, 3 · peso 2. Condiciones: ninguna.

> Una mujer friega el escalón de su casa a las doce del mediodía, de rodillas, con un cubo de lejía. Friega el mismo sitio una y otra vez.
>
> —Aquí no ha pasado nada —me dice, antes de que yo diga nada.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Ofrecerme a ayudarla» | `medida:pueblo+1` · `bandera:ayudo_lejia` | Me da el cepillo. El escalón está limpio desde hace rato. Friego igual. |
| «Preguntarle qué limpia» | `medida:pueblo-1` · `bandera:pregunto_lejia` | Deja de fregar. Me mira como si yo fuera el que ha manchado el escalón. Entra y cierra. |

_Nota:_ 

#### `dia_tiza` — Tiza (silenciosa)

Cuándo: días 1, 2, 3 · peso 1.5. Condiciones: ninguna.

> En el suelo de la plaza, unos niños han dibujado con tiza una rayuela. En la última casilla, en vez del «cielo», una torre.
>
> Debajo de la torre, una mancha negra hecha con carbón.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Preguntar quién lo ha dibujado» | `bandera:pregunto_tiza` | No queda ningún niño en la plaza. Solo la tiza, y unas huellas pequeñas que van hacia la iglesia. |
| «Borrarlo con la bota» | `bandera:borro_tiza` | Froto con la suela. La tiza se va. El carbón no. |

_Nota:_ No es la pieza de los dibujos de los niños de Pilar (p_fuga): es su eco en la calle

#### `dia_furgoneta_blanca` — Los del bocadillo (identidad)

Cuándo: días 2, 3 · peso 2. Condiciones: ninguna.

> Una furgoneta blanca aparcada detrás del ayuntamiento. Dentro, cuatro hombres con el mono blanco bajado hasta la cintura comen bocadillos.
>
> Uno me ve y levanta la mano. Normal. Como un albañil.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Devolverle el saludo» | `medida:lealtad_vertice+1` · `bandera:saludo_monos` | Levanto la mano. Vuelve a su bocadillo. Me pregunto de qué lado he levantado la mano. |
| «Apuntar la matrícula» | `bandera:apunto_matricula` | LE-7213-M. La apunto en la palma de la mano con el bolígrafo. El que saludó deja de masticar. |
| «Mirar a otro lado» | — | Miro a otro lado. Me fastidia haberlo hecho. |

_Nota:_ Los de los monos no hablan (canon): este solo saluda. apunto_matricula es la misma bandera de valdara_trajes

#### `dia_fuente` — La fuente (recursos)

Cuándo: días 1, 2, 3 · peso 2. Condiciones: `dia>=2`.

> El caño de la fuente de la plaza corre más fuerte que nunca. El agua sale turbia, con un brillo de aceite.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Llenar la cantimplora» | `recurso:comida+1` · `medida:exposicion+1` | La lleno. En casa la hiervo dos veces. Sabe a lápiz. |
| «Beber un trago» | `medida:exposicion+1` · `bandera:bebio_fuente` | Fría hasta doler. Sabe a hierro y a algo dulce, como el aire de un sótano. |
| «No tocarla» | — | Sigo. Una paloma bebe en el pilón y no se va volando cuando paso. |

_Nota:_ El agua viene de la sierra: pista de p_niebla sin cobrarla

#### `dia_pan` — La cola del pan (confianza)

Cuándo: días 2 · peso 2. Condiciones: ninguna.

> Seis mujeres esperan en la puerta de la panadería con la bolsa de tela en la mano. La furgoneta del pan de La Robla no ha venido.
>
> Hablan bajo. Cuando llego, se callan.

- Si `rasgo:caso_tele==ganado`: «Una dice que en Las Peñas los animales no se murieron: se fueron al monte, todos juntos, como en procesión.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Ponerme a la cola» | `medida:pueblo+1` · `bandera:cola_pan` | Espero con ellas veinte minutos. Vuelven a hablar. De la niebla no. De un tal Anselmo, que ya en el 79 decía cosas. |
| «Seguir» | — | Sigo. Detrás de mí, vuelven a hablar. |

_Nota:_ Nombra a Anselmo sin dar p_grisu (la pieza la dan Remedios, Fred, el expediente y Elena)

#### `dia_cabina` — La cabina (silenciosa)

Cuándo: días 1, 2, 3 · peso 1.5. Condiciones: ninguna.

> Cuando paso al lado, suena el teléfono de la cabina de la plaza.
>
> Suena cinco veces. Seis.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Cogerlo» | `bandera:cogio_cabina` | Un hombre pregunta por el cuartel de la Guardia Civil de Boñar. Le digo que esto es Valdara. —¿Valdara? —dice—. ¿Todavía contesta alguien en Valdara? Cuelga. |
| «Dejarlo sonar» | — | A la duodécima, para. El silencio de después lo oye toda la plaza. |

_Nota:_ 

#### `dia_perro_atado` — Un perro atado (dilema)

Cuándo: días 2, 3 · peso 1.5. Condiciones: ninguna.

> Atado a la reja de una ventana, un perro de caza tiembla sin ladrar. El cuenco está vacío y volcado. La casa, cerrada.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Darle agua» | `bandera:agua_perro_ajeno` · `medida:animo+1` | Le lleno el cuenco en la fuente. Bebe hasta toser. Me lame la mano. |
| «Soltarlo» | `bandera:solto_perro_ajeno` | Le quito el nudo. Se va corriendo calle abajo, hacia el monte, sin mirar atrás. |
| «Seguir» | `medida:animo-1` | Sigo. El perro me mira irme sin ladrar. |

_Nota:_ 

#### `dia_tejado` — El del tejado (cotidiana)

Cuándo: días 1, 2 · peso 1.5. Condiciones: ninguna.

> Un hombre arregla tejas subido a un tejado, en mitad de la niebla, con una escalera de madera apoyada en la fachada. Canta una jota, bajito.
>
> —¡Que no se le caiga, que esto sube rápido! —me grita, riéndose.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Sujetarle la escalera» | `medida:pueblo+1` · `bandera:sujeto_escalera` · abre `dia_escalera` al día siguiente | Le sujeto la escalera diez minutos. Baja, me da las gracias y una teja rota «de recuerdo». |
| «Saludar y seguir» | — · abre `dia_escalera` al día siguiente | Le saludo. Sigue cantando hasta que dejo de oírle. |

_Nota:_ 

#### `dia_escalera` — La escalera (silenciosa)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> La misma casa. La escalera sigue apoyada en la fachada. Arriba no hay nadie.
>
> En el tejado, las tejas nuevas, bien puestas. Y una gorra.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Subir a mirar» | `medida:exposicion+1` | Desde arriba se ve el monte por encima de la niebla. Huele a la boca de una cueva. La gorra está mojada por dentro. |
| «Llamar a la puerta» | `bandera:llamo_casa_tejado` | Nadie. En la mirilla, un ojo. Luego, el ojo ya no está. |

_Nota:_ Encadenada desde dia_tejado

#### `dia_guardia` — El Land Rover (identidad)

Cuándo: días 1, 2, 3 · peso 1.5. Condiciones: ninguna.

> Un Land Rover de la Guardia Civil cruza la plaza al paso. El guardia del volante me mira. Luego mira mi furgoneta. Luego otra vez a mí.

- Si `dia>=3`: «Detrás, en la caja, van dos soldados de reemplazo con mascarilla. Uno no tendrá ni veinte años.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Saludar» | `bandera:saludo_guardia` | Se lleva dos dedos al tricornio. No para. |
| «Mirar al suelo» | `bandera:miro_suelo_guardia` · `medida:animo-1` | Miro al suelo como si hubiera hecho algo. Igual lo he hecho. |

_Nota:_ 

#### `dia_ropa` — La ropa tendida (silenciosa)

Cuándo: días 3 · peso 1.5. Condiciones: ninguna.

> En el balcón de la casa de la esquina, la misma ropa tendida desde el jueves. Camisas, una sábana, un pantalón de niño.
>
> Se ha helado. Está tiesa, en la postura de quien la llevaba puesta.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Seguir» | — | Sigo. La sábana cruje con el viento como una vela. |

_Nota:_ 

#### `dia_luz_pregunta` — La luz de la pista (confianza)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> Un hombre del pueblo carga leña en la puerta del bar. Le pregunto por la luz que vi anoche en la pista de la mina.
>
> Deja de cargar.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Insistir» | `medida:pueblo-1` · `bandera:pregunto_luz` | —Esa pista está cerrada desde el 79 —dice—. Por ahí no sube nadie con luz. Entra en el bar. Cierra la puerta con el pie. |
| «Dejarlo estar» | — | —Será un coche —digo yo. Él no dice nada. |

_Nota:_ Encadenada desde madr_luz_monte


### D. Tarde (cabaña)

#### `tar_brisca` — Una partida (cotidiana)

Cuándo: días 2, 3 · peso 2. Condiciones: `vecino:fred:dentro`.

> Fred saca una baraja española grasienta del bolsillo de la cazadora.
>
> —¿Sabe jugar a la brisca, vigilante?


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Jugar» | `medida:fred+1` · `medida:animo+1` · `bandera:brisca_fred` | Me gana tres veces. A la cuarta creo que se deja ganar, y no se lo digo. |
| «Decirle que estoy cansado» | — | Guarda la baraja. Hace un solitario en la mesa, despacio, hasta que oscurece. |

_Nota:_ 

#### `tar_hacha` — El hacha (identidad)

Cuándo: días 1, 2, 3 · peso 2. Condiciones: ninguna.

> Afilo el hacha en el porche con la piedra del abuelo. Nadie me ha dicho que lo haga.
>
> Cuando acabo, corta el aire.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Guardarla en la leñera» | — | La clavo en el tocón, donde siempre. |
| «Meterla debajo del catre» | `bandera:hacha_catre` | La meto debajo del catre, con el mango hacia la mano. No pienso en por qué. |

_Nota:_ 

#### `tar_cb` — Alguien en la banda ciudadana (confianza)

Cuándo: días 2, 3 · peso 2. Condiciones: `!bandera:torre_sin_corriente`.

> En la emisora pequeña, la de la banda ciudadana, una voz de hombre joven: «¿Alguien me copia? ¿Alguien en Valdara me copia? Cambio.»
>
> No es Salcedo. No es la voz de la empresa.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Contestar» | `bandera:cb_contesto` · abre `noc_cb` | Le digo que soy el de la torre. Se ríe de alivio. Dice que está en un coche, sin gasolina, en la carretera vieja. Que mañana intentará llegar. Cambio. |
| «Escuchar sin contestar» | `bandera:cb_escucho` | Repite la pregunta diez veces. A la undécima ya no dice «cambio». |

_Nota:_ Abre noc_cb esa misma noche si se contesta

#### `tar_camiones` — Los camiones (silenciosa)

Cuándo: días 1, 2, 3 · peso 2. Condiciones: ninguna.

> Con la última luz, por la carretera de la mina, sube una fila de camiones con los faros apagados. Los cuento por el ruido.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Contarlos» | `bandera:conto_camiones` | Siete. Ocho con el que va el último, más pesado, que hace temblar los cristales del cuartel. |
| «No mirar» | — | Pongo la radio para no oírlos. Igual los oigo. |

_Nota:_ Pista de p_voladura (están enterrando pruebas); no la cobra

#### `tar_cubo` — El cubo (recursos)

Cuándo: días 1, 2, 3 · peso 1.5. Condiciones: `rasgo:tiempo==escarcha|rasgo:tiempo==viento`.

> El agua del cubo de la puerta se ha helado entera. Dentro se ha quedado atrapada una hoja.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Romper el hielo con el hacha» | — | Tres golpes. El hielo salta en trozos que parecen cristal de botella. |
| «Calentar agua en la estufa» | `recurso:lena-1` · `medida:animo+1` (pide `recurso:lena>=1`) | Me lavo la cara con agua caliente. Por primera vez hoy me noto la cara. |

_Nota:_ 

#### `tar_comida` — Lo que queda (recursos)

Cuándo: días 2, 3 · peso 2. Condiciones: `recurso:comida<=5`.

> Cuento lo que queda en la alacena: latas, un trozo de tocino, pan duro. Para cuántos días depende de para cuántas bocas.

- Si `ocupantes>=2`: «Desde la mesa, los que duermen aquí me miran contar.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Racionar desde hoy» | `medida:animo-1` · `bandera:raciona` | Media lata cada uno. Nadie dice nada. Yo tampoco. |
| «Cenar como siempre» | `recurso:comida-1` · `medida:animo+1` | Cenamos como si fuéramos a seguir cenando. Mañana se verá. |

_Nota:_ 

#### `tar_lista` — Los nombres (identidad)

Cuándo: días 2, 3 · peso 2. Condiciones: ninguna.

> Escribo en la última hoja del diario los nombres de toda la gente que he visto desde el miércoles. Con la fecha y la hora.
>
> Me salen más de los que creía.

- Si `bandera:dejo_fuera_alguien`: «Hay uno que escribo y borro dos veces. Le dejé fuera.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Subrayar los que siguen bien» | `bandera:lista_nombres` | Subrayo. Me quedo con el bolígrafo encima de algunos, sin decidirme. |
| «Tachar los que no he vuelto a ver» | `bandera:lista_nombres` · `medida:animo-1` | Tacho. Las rayas me salen rectas, como de contable. |

_Nota:_ 

#### `tar_pierna` — La venda (identidad)

Cuándo: días 2, 3 · peso 2.5. Condiciones: `bandera:daniel_pierna`.

> Me quito el pantalón para mirarme la pierna con luz. Desde la rodilla hacia abajo, la piel está gris, como la de un pescado al día siguiente.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Vendarla fuerte» | `bandera:pierna_vendada` | La vendo como me enseñaron en la mili. Apretada. No la veo, que es lo que quería. |
| «Calentarla con agua» | `recurso:lena-1` · `medida:exposicion-1` (pide `recurso:lena>=1`) | Media hora con la pierna en un barreño de agua caliente. Vuelve el rosa, a trozos. |
| «Pincharla con una aguja» | `bandera:pincho_pierna` | Clavo la aguja de coser un centímetro. Nada. A dos centímetros, algo. Lejos, como si fuera de otro. |

_Nota:_ El calor frena (canon)

#### `tar_cojera_fred` — La cojera de Fred (confianza)

Cuándo: días 2, 3 · peso 2. Condiciones: `vecino:fred:dentro`.

> Fred cojea más que esta mañana. O yo lo miro más. Se sienta y se frota la rodilla derecha despacio.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Preguntarle» | `bandera:pregunto_cojera_fred` · `si(medida:fred>=6):medida:fred+1` · `si(medida:fred<=4):medida:fred-1` | —Del 79 —dice—. Una vagoneta. Si me quiere mirar la pierna, mírela. No tengo nada de lo que tienen esos. |
| «Callar» | — | No digo nada. Él sabe que lo he mirado. |

_Nota:_ La cojera de Fred es señal falsa (canon, vecinos/fred.json)

#### `tar_vaho` — El vaho (silenciosa)

Cuándo: días 2, 3 · peso 1.5. Condiciones: `bandera:entro_casa_abuelo|bandera:cuaderno_daniel|dia>=3`.

> Al encender la estufa, los cristales se empañan. En el del cuarto, en el vaho, se marcan rayas finas. Dedos.
>
> Alguien escribió en este cristal hace mucho, y el vaho lo saca.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Leerlo» | `bandera:leyo_vaho` | Una D. torcida y un número: 72. En el 72 yo tenía nueve años. No recuerdo haber subido nunca a la torre. |
| «Pasar la mano» | — | Paso la mano. El cristal queda limpio, y frío. |

_Nota:_ PROPUESTA (PASADO_DANIEL es propuesta): sugiere que el abuelo subió a Daniel a la torre de niño, antes de 1973, y él no lo recuerda. Si no se aprueba, quitar la variante del 72


### E. Noche (después de la puerta)

#### `noc_bombilla` — La bombilla (silenciosa)

Cuándo: días 1, 2, 3 · peso 1.5. Condiciones: `!bandera:torre_sin_corriente`.

> La bombilla del cuartel parpadea. Se queda a media luz un segundo, como si alguien hubiera abierto la puerta de un frigorífico enorme en otra parte, y vuelve.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Apretarla» | `bandera:apreto_bombilla` | Quema. La aprieto con el trapo. Deja de parpadear. Durante un rato. |
| «Dejarla» | — | La dejo. Me acostumbro al parpadeo como uno se acostumbra a todo. |

_Nota:_ La luz cálida es refugio (canon): cuando parpadea, el cuarto se queda sin defensa medio segundo

#### `noc_gato` — El gato (confianza)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> Algo araña la ventana. Es el gato pardo del pueblo. Ha subido hasta aquí, seis kilómetros, detrás de la furgoneta.
>
> Maúlla sin voz.

- Variante si `dentro:infectado>=1`: «Algo araña la ventana. Es el gato pardo del pueblo. Ha subido hasta aquí detrás de la furgoneta. Cuando le abro, entra, da dos pasos y se queda tieso, con el lomo erizado, mirando a uno de los que duermen aquí.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Abrirle» | `medida:animo+1` · `bandera:gato_dentro` · `si(dentro:infectado>=1):bandera:gato_bufa` | Entra, se sacude la niebla y se mete debajo de la estufa. |
| «No abrir» | `medida:animo-1` | Araña un rato más. Luego se sienta en el alféizar, de espaldas, mirando el monte. |

_Nota:_ Encadenada desde dia_gato. El gato, como el perro de Tomás, nota al infectado

#### `noc_cb` — La voz de la carretera vieja (dilema)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> La banda ciudadana otra vez. La voz joven de esta tarde, más bajito: «Torre, ¿me copia? Me he bajado del coche. Hay alguien en la carretera. No se mueve. Cambio.»


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Decirle que vuelva al coche y cierre» | `bandera:cb_coche` | «Vuelve al coche, echa el seguro, no abras a nadie hasta que sea de día.» Silencio. Luego: «Vale.» Luego, nada. |
| «Decirle que suba hacia la torre» | `bandera:cb_sube` · `medida:exposicion+1` | «Sube por la pista, sigue la luz de la torre.» «Ya la veo», dice. No vuelve a hablar. Por la mañana, en el camino, no hay nadie. |
| «Apagar» | `medida:animo-1` · `bandera:cb_apago` | Apago. Me quedo con la mano en el mando un buen rato. |

_Nota:_ Encadenada desde tar_cb. Quien hay en la carretera no se dice nunca

#### `noc_tarareo` — Alguien tararea (silenciosa)

Cuándo: días 1, 2, 3 · peso 1.5. Condiciones: `dia>=2`.

> Fuera, en la niebla, alguien tararea. Una canción de cuna, siempre los mismos cuatro compases. No se acerca ni se aleja.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Abrir un poco la ventana para oír mejor» | `medida:exposicion+1` · `bandera:oyo_tarareo` | Es una nana que me cantaba mi madre. La misma. Exacta. Cierro. |
| «Subir la radio» | — | Pongo la radio de pilas fuerte. Debajo de la música sigue habiendo cuatro compases. |

_Nota:_ Etapa 3 de los infectados: tararean (CALIDAD §3). No hay susto: no aparece nadie

#### `noc_cuento` — Para dormir (confianza)

Cuándo: días 1, 2, 3 · peso 2. Condiciones: `ocupantes>=2`.

> Ya a oscuras, alguien en los catres dice:
>
> —Vigilante, ¿por qué no cuenta algo? Para dormir.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Contar lo de la mili» | `medida:animo+1` · `bandera:conto_mili` | Cuento lo del sargento y la cabra en el cuartel de transmisiones. Se ríen bajito. Al final solo me río yo. |
| «Contar un cuento de mi madre» | `medida:animo+1` · `bandera:conto_cuento_madre` | El de la niña que guardaba el fuego. A la mitad ya duermen. Lo acabo igual, para mí. |
| «Decir que se duerman» | — | —A dormir. —Nadie protesta. |

_Nota:_ 

#### `noc_tranca` — La tranca (identidad)

Cuándo: días 1, 2, 3 · peso 2. Condiciones: `medida:animo<=4`.

> Ya en el catre, me levanto a comprobar la tranca de la puerta. Está echada.
>
> Vuelvo al catre. Me vuelvo a levantar.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Una vez más» | `medida:animo-1` · `bandera:comprueba_tranca` | Siete veces. La séptima me quedo de pie junto a la puerta hasta que me duelen los pies. |
| «Dejarlo» | — | Me obligo a quedarme en el catre. Cuento los nudos de la madera del techo. |

_Nota:_ 

#### `noc_mantas` — Frío (recursos)

Cuándo: días 1, 2, 3 · peso 2. Condiciones: `ocupantes>=1` · `rasgo:tiempo==escarcha|rasgo:tiempo==viento|niebla>=2`.

> La temperatura cae de golpe a medianoche. El cristal cruje. En los catres alguien tirita tan fuerte que oigo los dientes.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Darle mi manta» | `recurso:mantas-1` · `medida:animo+1` · `medida:exposicion+1` (pide `recurso:mantas>=1`) | Se la echo encima sin decir nada. Tiembla menos. Yo, más. |
| «Echar otro leño» | `recurso:lena-1` (pide `recurso:lena>=1`) | La estufa ruge. El cuartel deja de crujir. |
| «Aguantar» | — | Tirita hasta las tres. Luego deja de tiritar. No sé si eso es bueno. |

_Nota:_ 

#### `noc_hacha` — Debajo del catre (identidad)

Cuándo: días 1, 2, 3 · peso 2. Condiciones: `bandera:hacha_catre`.

> Con la mano colgando del catre toco el mango del hacha. Está ahí.
>
> No sé si me tranquiliza.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Dejar la mano en el mango» | `bandera:duerme_con_hacha` | Me duermo así. Sueño con la galería siete, que no he visto nunca. |
| «Sacarla a la leñera» | `bandera:!hacha_catre` | La saco a la leñera en camiseta, a la una de la mañana. Al volver, el catre está frío. |

_Nota:_ 

#### `noc_tos` — Toda la noche (confianza)

Cuándo: días 1, 2, 3 · peso 2. Condiciones: `dentro:expuesto>=1|dentro:infectado>=1`.

> Alguien tose en el cuartel. Una tos seca, pequeña, constante, como un reloj.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Darle agua caliente» | `recurso:lena-1` · `medida:pueblo+1` (pide `recurso:lena>=1`) | Le pongo el vaso en las manos. Las tiene heladas. Bebe y se queda dormido sentado. |
| «Pedirle que tosa más bajo» | `medida:pueblo-1` | Lo intenta. Tose en la manga. Sigue sonando como un reloj. |
| «Contar las toses» | `bandera:conto_toses` | Doscientas cuarenta. Luego me duermo, o se duerme. |

_Nota:_ 

#### `noc_bosque_calla` — El bosque se calla (silenciosa)

Cuándo: días 1, 2, 3 · peso 1.5. Condiciones: ninguna.

> De repente, el bosque se calla. El búho, las ramas, el agua del canalón. Todo a la vez.
>
> Como cuando se va la luz y se oye que no hay nevera.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Escuchar» | `bandera:escucho_silencio` | Un minuto entero. Luego el búho, otra vez, más lejos. Como si se hubiera apartado para dejar pasar a alguien. |
| «Hablar en voz alta» | `medida:animo+1` | Digo «bueno» en voz alta. Suena ridículo y me sienta bien. |

_Nota:_ Silencio como evento (SONIDO_Y_SILENCIO.md)


### F. Viaje (la furgoneta, en el negro)

#### `furgo_faros` — Unos faros (silenciosa)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> En una curva, unos faros de frente, muy despacio. Me echo a la cuneta para dejarles sitio.
>
> No llegan nunca. Siguen ahí, a la misma distancia, hasta que la carretera gira y desaparecen.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «[Seguir]» | `bandera:faros_curva` |  |

_Nota:_ Familia nueva del viaje (cabana.json). Sin opción real: es una imagen

#### `furgo_cancion` — Una canción (silenciosa)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> La radio de la furgoneta, que no coge nada en el valle, coge una canción. Una de cuando yo era niño, de las que ponían en las fiestas.
>
> Se corta a la mitad del estribillo, siempre en el mismo sitio, y vuelve a empezar.

- Variante si `rasgo:radio_noche==rosario`: «La radio de la furgoneta coge una misa. Un cura joven, con mucho eco, pide por los mineros. Dice nombres. Los dice despacio. El último es el de mi abuelo.»

| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Apagarla» | — | La apago. La sigo oyendo en la cabeza hasta Valdara. |
| «Dejarla» | `bandera:dejo_cancion` | La dejo. Once veces. Me sé el trozo de memoria y no me acuerdo del resto. |

_Nota:_ Familia nueva del viaje; cambia con el rasgo radio_noche

#### `furgo_soldado` — Un soldado (confianza)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> En el cruce de la carretera vieja, un soldado de reemplazo hace autostop. Mascarilla bajada, el fusil al hombro, un macuto.
>
> No será mayor que mi primo.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Pararle» | `bandera:subio_soldado` · `medida:lealtad_gobierno+1` | Sube. Dice que se ha perdido del camión. Que van a cerrar la carretera del todo el domingo. Que no se lo diga a nadie. Le dejo en la plaza. |
| «Pasar de largo» | — | Por el retrovisor le veo bajar el brazo despacio. |

_Nota:_ Familia nueva del viaje. Siembra lo del cierre del domingo (fuera de la demo)

#### `furgo_polilla` — El parabrisas (silenciosa)

Cuándo: encadenada (sale solo si la abre otra). Condiciones: ninguna.

> Algo golpea el parabrisas. Blando. Una polilla grande, gris, aplastada contra el cristal a la altura de mis ojos.
>
> En noviembre no hay polillas.


| Opción | Efectos | Lo que pasa |
|---|---|---|
| «Poner el limpiaparabrisas» | — | El limpia la arrastra y deja una raya de polvo plateado de lado a lado. |
| «Dejarla» | `bandera:dejo_polilla` | La dejo. Me mira con los dibujos de las alas hasta Valdara. |

_Nota:_ Familia nueva del viaje


## 3. Familias nuevas del viaje (`Cabana/cabana.json`)

| Familia | Cuándo | Probabilidad | Señal de sonido |
|---|---|---|---|
| `furgo_faros` | ida, vuelta | 0.12 (+0.05 por niebla) | bulto |
| `furgo_cancion` | vuelta | 0.15 | radio |
| `furgo_soldado` | ida · días 2, 3 | 0.18 | voz |
| `furgo_polilla` | ida, vuelta | 0.12 | bulto |

## 4. Rasgos nuevos de semilla (`Cartas/_memoria.json`)

- `vela`: Hilo eventos (EVENTOS_2.md): qué noches de la demo pasa Daniel en vela (d1 = jueves…). Solo esas madrugadas traen algo (madr_*), salvo motivo fuerte. — valores: d1, d2, d3, d12, d23, d13, nunca.
- `tiempo`: Hilo eventos (EVENTOS_2.md): qué tiempo hace en esta partida. Lo leen man_parabrisas, madr_escarcha, man_foto, tar_cubo y noc_mantas. — valores: escarcha, llovizna, viento, calma.
- `radio_noche`: Hilo eventos (EVENTOS_2.md): lo que coge la radio cuando se enciende sola (madr_radio, furgo_cancion). — valores: rosario, pitidos, verbena.
