# THE FOG — Guion maestro · Eventos

Parte de `docs/coordinacion/GUION_MAESTRO.md`. Un evento es todo lo que ocurre sin ser una conversación larga: lo que
hay en el porche al amanecer, la tele, la furgoneta, lo que se ve en Valdara, lo que pasa de noche. Técnicamente son
cartas del motor (JSON en `Assets/Resources/Cartas/`).

Reglas de todos: el texto es de Daniel, en primera persona y seco. Opciones de ocho palabras como mucho. Cada evento
lee algo del pasado (regla 2 + 1 cuando es una decisión) y deja algo. ⏱ = con tiempo límite.

---

## A. Las 35 cartas que ya existen

Ninguna se tira. Unas se quedan igual, otras ganan dependencias y otras pasan a ser el final de un diálogo.

| Carta | Qué se hace | Dependencias que se añaden |
|---|---|---|
| `fred_porche` | Se queda (la da por vista el prólogo) | — |
| `fred_julian_1` · `fred_julian_2` · `fred_valla` | Pasan a diálogos: `fred_julian`, `fred_plan`, `fred_valla` | Ver fichas D02–D04 |
| `salcedo_parte` | Se queda | Si Fred está dentro, Salcedo le oye toser: «¿Estás solo?» |
| `eco_salcedo_llamo` | Se absorbe en `salcedo_manana` (su apertura) | — |
| `salcedo_jeeps` | Se queda (sábado, tarde o noche) | Lo que Daniel cuente lo sabe Mara. Con `trato_gobierno`: «¿Son de los tuyos?» |
| `radio_noche` | Se queda (silenciosa) | Decide la apertura de Salcedo por la mañana |
| `voz_canal5` · `voz_trato` | Se quedan | Ver ficha D18 |
| `camaras_figura_03` | Se queda | Con `fred_vio_cinta`, Daniel sabe cómo se planta Fred: esta figura carga el peso en la otra pierna. No es Fred |
| `eco_figura_03` | Se queda | — |
| `camaras_cajas` | Se queda | «Apuntar hora y matrícula» ya no da la pieza sola: la da cuando Daniel ve la misma matrícula en `valdara_trajes` (regla del peso). `testigo:t_cinta` si guarda la cinta con alguien delante |
| `camaras_niebla` | Se queda | Con niebla 3 o más, opción nueva: «Mirar de dónde sale» → `pieza:p_niebla` |
| `casa_luz_porche` | Se queda. **Pasa a ser la decisión silenciosa más importante** (guion maestro, apartado 5) | El texto cambia con la gasolina que queda. Nunca se explica lo que está en juego |
| `casa_ventana` | Se queda | Si hay dentro alguien infectado, la ventana se abrió desde dentro: enlaza con `noche_ventana` |
| `manana_huellas` | Se absorbe en `manana_puerta` | — |
| `abuelo_llave` | Se queda | El texto cambia con las veces que se aplazó: la llave pesa más cada día |
| `abuelo_sotano` | Se absorbe en `casa_abuelo` (D15) | — |
| `abuelo_cuaderno` | Se queda, como la noche siguiente a traer el cuaderno | Condición `cuaderno_daniel`. `testigo:t_cuaderno` |
| `abuelo_casa_vaciada` | Se queda (días 4 y 5, fuera de la demo) | — |
| `alu_camara` · `alu_foto` · `alu_voz_abuelo` | Se quedan | La voz del abuelo queda ambigua a propósito: culpa, fiebre, o la niebla hablando con lo que supo Manuel |
| `dilema_dosis` | Se queda | Con `sabe_crio` (los cuadernos de Pilar), Daniel sabe quién es el crío y el texto lo nombra. `testigo:t_dosis` |
| `elena_dispensario` · `elena_manuel` | Se absorben en `valdara_dispensario` (D09) | — |
| `exterior_gasolinera` | Se queda | Si Matías está, primero D14 |
| `exterior_lena` | Se queda | Si Tomás avisó («No subas al Collado») y Daniel sube: `medida:exposicion+2` y ve por qué |
| `exterior_pueblo` | Se recoloca como `valdara_casa_puesta` (grupo D) | — |
| `noche_sola_cena` · `noche_sola_espejo` | Se quedan | Las cartas de pensamientos se rediseñan en la versión 2. `noche_sola_cena` lleva una frase del pasado (`PASADO_DANIEL.md`) |
| `noche_sola_sofia` | Se queda y pasa a ser **la posdata**: lo que Daniel añade a la carta sin echar sale de las decisiones del jugador | Ver `CARTAS_SOFIA.md`, apartado 5 |
| `puerta_dos_golpes` | Se queda | Dos golpes es como llama Fred. Si Fred está dentro cuando suenan, mira la puerta: «Así llamo yo.» Si Fred se fue al monte, puede ser él |
| `cierre_parte` | Se queda (lunes, fuera de la demo) | — |

---

## B. La cabaña

### `manana_puerta` — Lo que hay en el porche (cada mañana)

Daniel abre la puerta. Lo que encuentra es la respuesta a lo que hizo anoche. Gana la primera variante que se cumple.

| Si… | Lo que hay | Opciones → efectos |
|---|---|---|
| Bombilla apagada, niebla 2 o más, desde el viernes | Arañazos en la madera, a la altura de la rodilla. Cuatro juntos | «Pasar el dedo» → `bandera:vio_aranazos` · «Lijarlos» → `medida:animo+1` · [No mirar] |
| Jueves, y `fred_manta` | Fred en el escalón, sentado en la manta | Sigue D02 |
| Alguien se quedó fuera con manta, y estaba sano | La manta doblada en cuatro, con una piedra encima | «Recogerla» → `recurso:mantas+1` · «Dejarla ahí» → quien la dejó la ve al volver: `medida:pueblo+1` |
| Alguien se quedó fuera con manta, y estaba infectado | La manta en el sendero del monte, empapada | «Recogerla» → `recurso:mantas+1` · `medida:exposicion+1` · «Dejarla» |
| Alguien se quedó fuera sin nada | Huellas que salen del porche | «Seguirlas con la linterna» → `recurso:pilas-1` · `medida:exposicion+1` · `medida:verdad+0` y sabe hacia dónde fue · «Barrer el porche» · [No hacer nada] → `bandera:dejo_las_huellas` |
| Nada de lo anterior | Escarcha limpia. «Nadie. Eso también es una noticia.» | — |

### `tele_dia` — El informativo (cada mañana)

No es una decisión; es la versión oficial, que cada día encaja peor con la ventana.

| Día | Dice |
|---|---|
| Jueves 12 | «Explosión controlada en la antigua mina de plomo de Valdara, sin heridos. Una avería en la línea deja sin luz la comarca.» |
| Viernes 13 | «Normalidad en Valdara.» Un portavoz de Vértice Prospecciones, el señor Varela (primera vez que se oye el nombre), habla de «incidencia». El mapa del tiempo da sol en toda la provincia |
| Sábado 14 | Valdara no sale. Fútbol. A deshora, la carta de ajuste |

- **Rasgo de semilla `caso_tele`:** la noticia pequeña que la tele sigue los tres días (ganado muerto en Las Peñas · un vecino desaparecido · «una nube tóxica, descartada»). El bar cuenta el mismo caso de otra manera.
- **Eco de las decisiones, el sábado:** con `pilar_salio`, «una joven ingresada en Zamora con un cuadro sin filiar». Con `matias_salio`, «un motorista accidentado en la nacional». Lo que Daniel sacó del valle sale en la tele.
- **Silenciosa:** «Verla entera» · «Apagarla a medias» (`cuenta:c_apago_tele+1`; a la tercera, Daniel ya no la enciende y el jugador pierde el eco).

### `tarea_generador` — El bidón (mañana y tarde)

| Opción | Efectos |
|---|---|
| «Echar un bidón ahora» | `recurso:gasolina-1` · la noche está cubierta |
| «Aguantar hasta la noche» | `bandera:generador_justo`: si Daniel vuelve tarde o no se acuerda, `noche_generador` o `noche_luz_baja` |
| «Bajar a mirar de dónde viene el zumbido» (una sola vez) | Cuesta una parada de hoy · bajo la torre, una trampilla con candado y una placa: VÉRTICE PROSPECCIONES S.A. Vibra. `pieza:p_torre` |

### `tarea_estufa` — La estufa (si hay poca leña o hay alguien dentro)

| Opción | Efectos |
|---|---|
| «Cargarla hasta arriba» | `recurso:lena-1` · quien esté expuesto dentro no empeora esta noche |
| «Dejar solo brasas» | Ahorra. Si hay dentro un infectado de etapa 2: `noche_cama_vacia` |

---

## C. La furgoneta

La pantalla en negro es la carga del pueblo y un momento de tensión. Solo sonido: puerta, arranque, motor, carretera,
freno, puerta. De 6 a 10 segundos. El sonido cambia con el día y la niebla (el jueves arranca a la segunda; el viernes
tarda; el sábado se cruza un motor más grande). Estos eventos ocurren dentro del negro.

### `furgo_voz` — Quien va al lado

Si alguien viaja con Daniel, dice una frase a oscuras. No es una decisión.

| Quién | Sano | Infectado |
|---|---|---|
| Fred | El mechero que no prende. Con `fred` ≥ 3: «Tu abuelo conducía peor.» | «Quita la calefacción, anda.» |
| Pilar | «¿Usted sabe volver?» | «Baje la ventanilla. Se está bien fuera.» |
| Matías | Silba algo y se calla solo | Silba lo mismo, sin callarse |
| Elena | «Para. Para un momento.» (da paso a `furgo_bulto`) | — |

### `furgo_radio_sola` — «03, confirme posición» (una vez, si `hablo_con_voz`)

En el negro, la emisora portátil. Saben que ha dejado la torre. ⏱ 5 s

| Opción | Efectos |
|---|---|
| «Contestar» | `medida:lealtad_vertice+1` · `bandera:voz_sabe_salidas` |
| [Dejarla sonar] | La voz no vuelve a llamar de día |

### `furgo_bulto` — Algo en la carretera (semilla; con niebla)

En el negro: el motor, y un golpe sordo o una sombra en los faros. ⏱ 3 s

| Opción | Lo que era (rasgo de semilla) | Efectos |
|---|---|---|
| «Frenar» | Una oveja de Tomás, con una pata mojada | `bandera:paro_por_oveja`: Tomás lo sabrá |
| | Un hombre de pie en la cuneta, de espaldas. Daniel le habla; solo gira la cabeza | `medida:exposicion+1` · `bandera:vio_quieto` |
| | Nada. Niebla | — |
| [Seguir] | No se sabe | `bandera:no_freno` (mañana lo sabe el pueblo: `medida:pueblo-1`) · por la mañana, una marca en el parachoques: `medida:animo-1` |

### `furgo_control` — «Papeles» (sábado, a la vuelta)

Frenazo. Una linterna en la cara. Botas. ⏱ 8 s

| Opción | Efectos |
|---|---|
| «Del Puesto 03» | Pasa. Lo apuntan |
| «De casa de mi abuelo» (solo si fue) | Pasa. Mara preguntará por «papeles o muestras» (D16) |
| «De por leña» | Mentira: `cuenta:c_mintio+1`. Falla con `medida:exposicion>=3` o si lleva la lata: `bandera:registro_furgoneta`, y Mara abre con eso |
| [No decir nada] | Le bajan de la furgoneta. Diez minutos de pie bajo un foco. `medida:animo-1` · `cuenta:c_callo+1` |

---

## D. Valdara

Cada uno ocupa un sitio del pueblo. Algunos cuestan parada (se indica); los demás se ven al pasar.

### `valdara_bar` — El bar

| Día | Lo que hay | Opciones → efectos |
|---|---|---|
| Jueves | Velas, un transistor, cinco voces. Con `fred_dentro_d1` le hacen sitio; con `dejo_fuera_fred` se callan cuando entra | «Un café» → `medida:pueblo+1` y oye el `caso_tele` contado por el pueblo, que no coincide con la tele · «¿Alguien ha visto a Fred?» (si no está arriba) → le dicen por dónde anda · [Quedarse en la puerta] → `cuenta:c_callo+1` |
| Viernes | El dueño, solo. Todas las sillas miran a la puerta. «Hoy cierro a las cinco.» | «Sentarse en una» → `bandera:se_sento_bar` · `medida:animo-1`: entiende que esperan a los que se fueron · «Darles la vuelta» → el dueño: «Déjalas.» `medida:pueblo-1` · [Irse] |
| Sábado | Cerrado. La cena servida. Un vaso volcado | Pasa a `valdara_casa_puesta` |

Cuesta parada solo si entra.

### `valdara_iglesia` — La puerta de la iglesia

| Día | Lo que hay | Opciones → efectos |
|---|---|---|
| Jueves | La esquela del abuelo, de octubre. Pone «sus vecinos». No pone «su nieto» | «Leerla entera» → `bandera:leyo_esquela` · `medida:animo-1` · «Arrancarla» → `bandera:arranco_esquela` (Remedios lo comentará) · [Pasar de largo] |
| Viernes y sábado | Esquelas nuevas, sin fecha de entierro. **Los nombres son los de esta partida:** quien Daniel dejó fuera y se fue, quien murió. Dentro, velas y gente | «Leer los nombres» → `medida:animo-1` por cada uno que fue por su mano · «Entrar» → `bandera:refugio_iglesia`: calor y gente; si se hace de noche, aquí se sobrevive. Pero la torre pasa la noche sola: `niebla+1` |

### `valdara_bando` — El bando

Jueves: «corte de suministro». Viernes: «se ruega no salir de noche». Sábado: encima, otro papel con membrete del
Gobierno Civil: «evacuación voluntaria». El control no deja salir a nadie. Opción única el sábado: «Arrancar el de
arriba» → `medida:lealtad_gobierno-1` · `medida:pueblo+1`.

### `valdara_perro` — El perro de la argolla

Un perro atado junto a la primera casa. No hay dueño.

| Opción | Efectos |
|---|---|
| «Soltarlo» | `bandera:perro_suelto`: esa noche está en el porche. Si se le da de comer (`recurso:comida-1` al día), gruñe antes de que llame un infectado (`noche_perro`) |
| «Darle agua» | `medida:animo+1`. El sábado sigue ahí, más flaco |
| [Dejarlo] | El sábado, el collar vacío en la argolla |

### `valdara_cuerpo` — El primer muerto (viernes o sábado, según el rasgo de semilla `primer_muerto`)

Un portal. Una manta. Asoma una mano. Cuesta parada solo si se queda.

**Quién es** (gana la primera): Maruja, si Daniel ni abrió ni dejó leña (solo el sábado) · un vecino al que Daniel
dejó fuera y que estaba avanzado · el dueño del bar.

| Opción | Efectos |
|---|---|
| «Destaparle la cara» | Sabe quién es: `medida:animo-1` (−2 si fue por su mano) · `medida:exposicion+1` · marcas a la altura de la pierna, y un rastro: lo arrastraron. `bandera:sabe_cazan` |
| «Taparle la mano» | Nada más. Es lo que hace Daniel cuando no sabe qué hacer |
| «Avisar a Salcedo» | Cuesta parada · `bandera:conto_salcedo` · `medida:lealtad_pueblo+1` |
| [Seguir andando] | `cuenta:c_callo+1` |

### `valdara_trajes` — Los monos blancos (sábado)

Sacan de una casa un colchón, un brasero y una jaula con un canario. Uno mira a Daniel dos segundos y sigue cargando.

| Opción | Efectos |
|---|---|
| «Apuntar la matrícula» | `bandera:apunto_matricula` · `si(bandera:apunto_cajas):pieza:p_voladura` (es la furgoneta de las cajas) |
| «¿A quién se llevan?» | «Desinfección. Circule.» Nada más |
| «Echar una mano» | `recurso:gasolina+1` · `medida:lealtad_vertice+1` · `medida:exposicion+1` · dentro, en la pared, una mancha negra con la forma de una cama · `medida:pueblo-1` si alguien mira |
| [Irse] | — |

### `valdara_casa_puesta` — La casa con la cena servida (antes `exterior_pueblo`)

Mismas opciones y efectos que la carta original (coger y dejar dinero · llevarse también las pilas · no tocar nada).
Eco nuevo: si Daniel se llevó las pilas, una noche llama alguien: «Han entrado en mi casa.»

### `valdara_sobre` — El sobre en el parabrisas (viernes o sábado; si `hablo_con_voz` o `dije_sin_novedad`)

Cinco mil pesetas y una nota a máquina: «Gratificación. Servicio nocturno.»

| Opción | Efectos |
|---|---|
| «Guardárselo» | `bandera:sobre_vertice` · `medida:lealtad_vertice+1` |
| «Dejarlo en la ventanilla de Salcedo» | `medida:lealtad_pueblo+1` · `bandera:conto_salcedo` |
| «Romperlo» | `medida:lealtad_vertice-1` |

---

## E. La tarde

### `tarde_campana` — La campana

Alguien toca a mano la campana de la iglesia cuando se va la luz. Es el aviso: quedan dos minutos de día. Jueves, a
las seis. Viernes, a las cinco y media. El sábado no suena, y ese silencio es el aviso. No es una decisión.

### `tarde_ultima_parada` — Una más

Si queda un sitio por ver cuando suena la campana.

| Opción | Efectos |
|---|---|
| «A la furgoneta» | Vuelta normal |
| «Una más» | `cuenta:c_paradas_tarde+1` · `medida:exposicion+1` · `bandera:noche_fuera`: la vuelta es de noche. Lo que pase lo decide el sistema de infectados. Hay tres maneras de librarse: la furgoneta, la iglesia y una luz cálida |

---

## F. La noche

Daniel está encerrado. Estos eventos se suman a la puerta y a las cartas de noche que ya existen.

### `noche_mirilla` — Sin llamar (bombilla apagada, niebla 2 o más)

Nadie llama. Algo respira al otro lado, bajo, a la altura de la rodilla.

| Opción | Efectos |
|---|---|
| «Mirar por la mirilla» | Un ojo demasiado húmedo, muy cerca. Dos segundos. Luego, el golpe contra la puerta ⏱ → «Aguantar la puerta» (aguanta: `medida:animo-1`) o «Dar la luz del porche» (si hay gasolina: se va, a cuatro apoyos; `bandera:sabe_cazan` · `bandera:luz_porche`) |
| «Dar la luz del porche» | Solo si el generador anda; si no anda, no hay luz que dar. Se va. `bandera:luz_porche` |
| [No hacer nada] | Se queda hasta el alba. Por la mañana, arañazos (`manana_puerta`) |

Con la puerta cerrada no se muere. Es la lección de la bombilla.

### `noche_luz_baja` — La bombilla tiembla (hay alguien en la puerta y `generador_justo` o poca gasolina)

La bombilla del porche baja. Quien estaba hablando al otro lado deja de hablar.

| Opción | Efectos |
|---|---|
| «Salir a echar gasolina» | Hay que pasar a su lado. Si está sano, sujeta el bidón. Si está infectado, depende de la etapa (guion maestro, apartado 5) · `recurso:gasolina-1` |
| «Seguir hablándole» | Gana un minuto. No sube la luz |
| «Echar la tranca y apagar» | Pasa a `noche_mirilla` si estaba infectado. Si estaba sano, se va sin entender: `<vecino>_fuera` |

### `noche_generador` — El generador se para (no se echó el bidón)

El zumbido baja y se acaba. La torre deja de aspirar.

| Opción | Efectos |
|---|---|
| «Salir a arrancarlo» | Los tres tirones, a oscuras. `recurso:gasolina-1` · `medida:exposicion+1` · desde el viernes y con niebla, el sistema de infectados decide si hay algo fuera |
| «Esperar al alba» | `niebla+1` · `bandera:torre_sin_corriente` · los de dentro empeoran · la voz lo dirá mañana: «doce minutos sin depresión» |

### `noche_tejado` — El tejado (desde el viernes, niebla 2 o más)

Pasos en el tejado. No son dos pies.

| Opción | Efectos |
|---|---|
| «Avivar la estufa» | `recurso:lena-1`. Se va |
| «Apagarlo todo y esperar» | Se va. Pero dentro queda a oscuras: si hay un infectado de etapa 2 o más, `noche_cama_vacia` |
| «Salir al porche con la linterna» | `recurso:pilas-1` · `medida:exposicion+1`. No ve nada. Por la mañana, tejas movidas |

### `noche_perro` — El perro gruñe (si hay un perro dentro o en el porche)

Gruñe **antes** de que nadie llame: el visitante que viene está infectado. O gruñe hacia dentro, a alguien que duerme
en la cabaña. No es una decisión: es información, y lo que Daniel haga con ella se decide en la puerta o en
`noche_ventana`.

### `noche_cama_vacia` — No está en su cama (hay dentro alguien expuesto o infectado)

La manta está doblada. La tranca sigue puesta por dentro.

| Opción | Efectos |
|---|---|
| «Buscarle con la linterna» | `recurso:pilas-1`. Está en la despensa, de pie, a oscuras, de cara a la pared. Si se le da luz, vuelve a ser él y no recuerda |
| «Esperar a que vuelva» | Vuelve. Tiene las manos heladas |
| «Atrancar también la ventana» | `bandera:atranco_ventana`. Por la mañana, él pregunta por qué |

### `noche_ventana` — «Aquí hace mucho calor» (hay dentro alguien infectado)

Alguien de dentro ha abierto la ventana, o ha bajado la estufa. Lo dice con toda naturalidad.

| Opción | Efectos |
|---|---|
| «Cerrarla sin decir nada» | Silenciosa. Mañana estará abierta otra vez |
| «Siéntate aquí, junto a la estufa» | La prueba de la luz cálida, dentro de casa. Un sano se sienta. Un infectado busca una razón para no hacerlo: `bandera:sabe_de_<vecino>` |
| Después, si lo sabe: «Vete. Ahora» | `vecino:<id>:sale` · `testigo:t_echo_a_alguien` · `medida:animo-2` · de noche, echarle es saber lo que le espera |
| Después, si lo sabe: «A la torre. Hay dos camas» | Cuarentena: sube a la torre, con luz. `medida:pueblo+1`. Vale mientras haya gasolina |
| Después, si lo sabe: «Esperar a que sea de día» | Pasa la noche. Si falta leña o luz, lo decide la etapa |

Es el dilema de tener dentro a alguien a quien ya se abrió.

---

## G. El cierre de la demo

### `demo_cierre` — Lo que llevas encima (madrugada del sábado al domingo)

Una tarjeta con tres líneas, escogidas entre estas por orden: quién duerme en la cabaña · qué sabe Daniel (número de
piezas, dicho con palabras: «Sé por qué no puede pararse», «Sé quién firmó») · a quién le debe algo · qué lleva del
abuelo · con quién ha tratado.

Después, la emisora. Una voz nueva, educada, que no es la del turno de noche:

| Si… | Dice Varela |
|---|---|
| `cuaderno_daniel` o `tiene_fragmento` | «Buenos días. Soy Arturo Varela. Creo que tiene usted algo de su abuelo.» |
| `trato_gobierno` | «Buenos días. Soy Arturo Varela. Me dicen que ha conocido usted a la señorita Ríos.» |
| `trato_vertice` | «Buenos días, Daniel. Soy Arturo Varela. Ya iba siendo hora de que habláramos sin intermediarios.» |
| Ninguna | «Buenos días. Soy Arturo Varela. Usted no me conoce. Yo a su abuelo sí.» |

Fundido a negro. «Continuará.»

---

## H. Cuotas por tipo de decisión

Cada día de la demo debe ofrecer al menos una de cada tipo (listón de calidad, apartado 2).

| Tipo | Jueves | Viernes | Sábado |
|---|---|---|---|
| Confianza | Fred y las cámaras · la puerta | Maruja · Salcedo y el archivo | Mara |
| Recursos | La tienda · el bidón | La gasolina de Elena · leña para el brasero | Qué se saca del sótano |
| Identidad | El parte · la esquela | La firma del abuelo | La carta · el control |
| Dilema | Camas para los que llaman | La gasolina de Elena | La galería · el fragmento · a quién se echa |
| Silenciosa | La bombilla · parar o no la furgoneta | Qué anclas se quedan sin visitar | Leer o no la carta |
| Cotidiana | El café del bar · el perro | Sentarse en una silla del bar | Taparle la mano |
