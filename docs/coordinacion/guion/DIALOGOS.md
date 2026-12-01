# THE FOG — Guion maestro · Fichas de diálogo

Parte de `docs/coordinacion/GUION_MAESTRO.md`. Cada ficha dice qué busca la escena y de qué depende. El texto completo
(JSON, con el formato de `Assets/Resources/Dialogos/fred_porche.json`) se escribe a partir de la ficha y vuelve al
coordinador para revisarlo. Todas están en estado `diseñado`, salvo `fred_porche` y las cartas ya existentes.

**Cómo leer una ficha**

- **Trato:** QUIERE · ESCONDE · PALANCA · PRECIO · SI CALLAS (apartado 2 del guion maestro).
- **Apertura:** qué recuerdos mira y cómo cambia la primera frase. Se mira de arriba abajo y gana la primera que se cumple.
- **Fondo:** lo que puede salir, y con qué. Las piezas de la verdad van como `p_…`.
- **Decisión:** opciones → efectos (gramática del motor). ⏱ = con tiempo límite; la opción por defecto es callar.
- **Hoy / Eco:** lo que se nota el mismo día y lo que vuelve más adelante.
- **Infectado:** cómo cambia si la otra persona lo está.
- **Línea ancla:** una frase que fija la voz. No es el texto final.
- **Imagen:** cada diálogo ocurre sobre una imagen 2D estática (decisión de Josemi). Lo que cada ficha describe como «se ve…» es lo que enseña su imagen; los ids están en `IMAGENES.md` y van en el campo `"imagen"` del JSON.

Regla de todas: cada ficha lee al menos dos recuerdos y escribe al menos uno. Opciones de ocho palabras como mucho.

Además, cada diálogo lleva las pistas del pasado de Daniel que le tocan: su manera de hablar con ese personaje y la opción que aparece si el jugador examinó el objeto correspondiente en la cabaña (`PASADO_DANIEL.md`, apartado 5).

---

## Fred

### D01 · `fred_porche` — El porche (hecho; no se toca)

Cuatro salidas: abrir, pasar la manta, no abrir, no ir a la puerta. **Deja:** `fred_dentro_d1`, `fred_manta`,
`dejo_fuera_fred`, `fred_espero`, y dentro de la conversación `fred_encargo`, `fred_dijo_nombre`, `fred_sabe_sotano`,
`fred_conto_barrera`. Es la raíz de D02, D03, D04, `valdara_bar` y de cómo recibe a Daniel medio pueblo.

### D02 · `fred_julian` — Las cámaras

Sustituye y amplía la carta `fred_julian_1`. **Jueves 12.** Se ve a Fred (tiene modelo).

- **QUIERE** ver la cinta de la cámara 03 de la noche del miércoles: busca a Julián en la pista de la mina.
- **ESCONDE** que la figura de la 03 era él.
- **PALANCA** no mirarle la pierna; no decir «Julián» antes que él.
- **PRECIO** enseñar la cinta es enseñar que Daniel graba la pista, y que le vio.
- **SI CALLAS** Fred se va sin pedir nada más y mañana ya no cuenta con Daniel.

**Apertura** (dónde ocurre y cómo empieza):

| Si… | Dónde | Empieza así |
|---|---|---|
| `fred_dentro_d1` | Cocina, al amanecer. No ha dormido. La silla, girada hacia el monitor apagado | «Eso de ahí. ¿Guarda lo que ve?» |
| `fred_manta` | En el escalón, sentado en la manta doblada en cuatro. Habla sin girarse | «No me voy hasta que no me digas una cosa.» |
| `dejo_fuera_fred` y Daniel para en el bar | En la barra, a oscuras. No se levanta | «El de la torre. El que no abre.» (Lo oye todo el bar: `pueblo` −1 si Daniel no contesta.) |
| `dejo_fuera_fred` y Daniel no pasa por el bar | No hay conversación de día. Vuelve a la puerta por la noche y es él quien hace la pregunta, desde fuera (D17) | — |

**Fondo** (segunda capa, según la cámara 03):

- `miro_03`: aparece la opción «Te vi bajar por la pista». Fred: «Entonces ya sabes que cojeo. Y de cuándo.» Se afloja (`fred` +1) y, si `fred` ≥ 3, da `p_grisu` en una frase: «Yo sé cómo anda uno cuando se va al monte. Lo vi en el 79.»
- `no_miro_03`: ven la cinta juntos por primera vez. Fred se reconoce en la pantalla y no dice nada. Daniel puede decirlo o no.
- `borro_03`: no hay cinta. Solo quedan mentir o decir «La borré». Si además `hablo_con_voz`, Fred pregunta: «¿Quién te lo mandó?»

**Decisión** ⏱ 20 s

| Opción | Efectos |
|---|---|
| «Mírala tú mismo» (enseñar la cinta; no sale con `borro_03`) | `bandera:fred_vio_cinta` · `medida:fred+1` · `bandera:pista_julian_1` (en la cinta, a las 03:10, baja un Land Rover sin luces) · `testigo:t_cinta` |
| «Aquí no se graba nada» | `bandera:mintio_fred` · `medida:fred-1` · `cuenta:c_mintio+1` |
| «Te vi bajar por la pista» (solo con `miro_03`) | `medida:fred+1` · `si(medida:fred>=3):pieza:p_grisu` · `bandera:fred_dijo_nombre` |
| «La borré» (solo con `borro_03`) | `medida:fred-1` · `bandera:fred_sabe_borrado` (no es mentira: no suma a `c_mintio`) |
| [No decir nada] | `bandera:callo_fred` · `medida:fred-1` · `cuenta:c_callo+1` |

**Hoy:** si vio la cinta, Fred deja el Ducados sin encender en la mesa «para luego» y se va; vuelve. Si se le mintió,
se lleva la manta. **Eco:** D03 cambia entero; en los finales, quién está para la segunda llave.
**Infectado:** no puede estarlo el jueves.
**Línea ancla:** «Tú tienes cámaras. —¿Y? —Que miran para donde yo no puedo.»

### D03 · `fred_plan` — La lámpara de carburo

Amplía la carta `fred_julian_2`. **Viernes 13**, de día. No sale si Fred se ha ido al monte.

- **QUIERE** subir a la valla de la mina mañana, por el camino de pastores, y quiere otra mano.
- **ESCONDE** que ya subió anoche y no pasó de la valla: le falló la pierna.
- **PALANCA** haberle enseñado la cinta; que Matías esté cerca (conoce el agujero de la valla).
- **PRECIO** acompañarle es bajar a la galería el sábado. Avisar a Salcedo le protege y le pierde.
- **SI CALLAS** va solo.

**Apertura** (lee tres cosas: la cinta, lo que sabe Salcedo y quién hay en la cabaña):

| Si… | Empieza así |
|---|---|
| `fred_vio_cinta` y `conto_salcedo` (Daniel contó lo de la figura) | Llega enfadado: «Me ha venido el cabo a preguntar qué hacía yo en la pista.» Hay que arreglar eso antes de hablar de nada |
| `fred_vio_cinta` y `matias_acogido` | Escena a tres en la cocina. Matías dibuja la valla con el dedo en el hule |
| `fred_vio_cinta` | «Mañana subo. Con lámpara, que las pilas se mueren con esta humedad.» |
| `mintio_fred` o `callo_fred` | No pide compañía. Pide pilas: «Tú no grabas. Ya. Pues déjame pilas.» El trato es más pobre |
| `fred_sabe_borrado` | «Dime al menos a qué hora la borraste.» Quiere saber cuánto había en la cinta |

**Fondo:** con `fred` ≥ 3 cuenta lo del 79 (`p_grisu`) si no lo hizo ya. Si Daniel tiene `p_pierna`, puede avisarle de
lo que es bajar con esa pierna; Fred: «Esta pierna es del 79. La otra es la que me preocupa.»

**Decisión**

| Opción | Efectos |
|---|---|
| «Mañana subo contigo» | `bandera:fred_valla` · `medida:fred+1` |
| «Esto lo tiene que saber Salcedo» | `bandera:salcedo_sabe_lampara` · `medida:fred-1` · `medida:lealtad_pueblo+1` |
| «Déjame la lámpara. Subo yo» (solo con `fred` ≥ 2) | `bandera:tengo_lampara` · `medida:fred-2` · `pieza:p_niebla` (la llama se inclina hacia la mina, contra el viento) |
| «Toma. Pilas» (solo en la apertura pobre) | `recurso:pilas-1` · `bandera:fred_va_solo` |
| [No decir nada] | `bandera:fred_va_solo` · `cuenta:c_callo+1` |

**Hoy:** si Daniel sube mañana, Fred deja la lámpara en el porche esta noche: una luz cálida más (cuenta como bombilla
encendida aunque el generador falle). **Eco:** D04. **Infectado** (si se expuso): ya no dice «a ver si lo encuentro»;
dice «Julián está arriba, bien. Hay que subir de noche, que de día no se le ve.»
**Línea ancla:** «No te pido que entres. Te pido que estés.»

### D04 · `fred_valla` — La valla

Amplía la carta `fred_valla`. **Sábado 14**, de día. Cuesta una parada. Solo con `fred_valla`, `tengo_lampara` o
`fred_va_solo` (en este último caso Daniel llega tarde y lo encuentra ya en el agujero).

- **QUIERE** bajar por la galería 2.
- **ESCONDE** que sabe que no va a encontrar a Julián vivo, y que baja igual.
- **PALANCA** la confianza acumulada: solo con `fred` ≥ 4 acepta que baje otro por él.
- **PRECIO** exposición. Y si Fred baja solo, una mano menos para la purga.

**Apertura:** con `trato_vertice`, el hombre del cordón los deja acercarse «cinco minutos» y lo apunta. Con
`salcedo_sabe_lampara`, Salcedo está allí y hay que decidir delante de él. Con `matias_acogido`, Matías abre el agujero.

**Decisión** ⏱ 25 s

| Opción | Efectos |
|---|---|
| «Bajo contigo» | `bandera:entro_galeria` · `medida:exposicion+3` · `medida:fred+2` · `vecino:fred=expuesto` · `pieza:p_torre` (abajo se oye aspirar) · `bandera:pista_julian_3` |
| «Bajo yo. Tú no puedes con esa pierna» (solo con `fred` ≥ 4) | `bandera:entro_galeria` · `medida:exposicion+3` · `medida:fred+2` · `bandera:pista_julian_3` · `pieza:p_voladura` (la entibación está cortada a sierra) |
| «Baja. Te espero aquí» | `bandera:fred_bajo_solo` · `medida:animo-2` · `vecino:fred:ido` |
| Sacarle de allí a la fuerza | `bandera:fred_arrastrado` · `medida:fred-3` · `medida:animo-1` |
| [No decir nada] | Igual que «Baja. Te espero aquí», y `cuenta:c_callo+1` |

**Lo que se encuentra** (`pista_julian_3`): el casco de Julián, con el nombre a punzón, y la fiambrera llena. No salió
a comer. En la demo no se encuentra a Julián.
**Eco:** la noche larga del domingo y los finales A y E. **Línea ancla:** «La fiambrera pesa. No ha comido.»

---

## Salcedo

### D05 · `salcedo_parte` — El primer parte (carta existente; se mantiene)

**Jueves 12**, mañana, por la emisora. Tres opciones: contarle lo del apagón, «Sin novedad», preguntar por el coche de
línea. **Deja:** `salcedo_sabe_apagon`, `dije_sin_novedad`, `pregunto_linea`. Es la primera medida de qué clase de
vigilante es Daniel. Se añade un matiz: si `fred_dentro_d1`, Salcedo oye toser a alguien de fondo y pregunta «¿Estás
solo?»; lo que conteste Daniel es una decisión de identidad más.

### D06 · `salcedo_manana` — El parte de cada mañana

Nuevo; absorbe `eco_salcedo_llamo`. **Viernes 13 y sábado 14**, mañana, por la emisora.

- **QUIERE** saber qué se ve desde la torre y quién ha pasado por la cabaña: lleva una lista de los que faltan.
- **ESCONDE** nada. El sábado, que tiene miedo.
- **PALANCA** una verdad dicha a tiempo.
- **PRECIO** lo que sabe Salcedo lo sabrá Mara Ríos el sábado.
- **SI CALLAS** apunta el silencio en su lista, al lado del nombre de Daniel.

**Apertura:**

| Si… | Empieza así |
|---|---|
| La emisora estuvo apagada de noche (`!emisora_noche`) | «Te llamé a las tres. Cambio.» Hay que contestar a eso primero («Me dormí» · «La emisora falla» · callar) |
| `cuenta:c_mintio>=2` o `mintio_salcedo` | Hace la misma pregunta de ayer con otras palabras. Está comprobando |
| `salcedo_sabe_apagon` o `conto_salcedo` | Tutea antes de tiempo: «Daniel. ¿Has dormido algo?» |
| `dije_sin_novedad` | Formal: «Puesto 03, aquí Policía Municipal. Parte de la noche. Cambio.» |

**Fondo — la señal del día** (la emisora enseña una señal nueva cada mañana):

- Viernes: la pierna. «Si alguien cojea y no es de los de siempre, me lo dices. Me lo ha pedido la médica.» Si Daniel tiene a Fred dentro: «Fred no cuenta. Fred cojea desde antes que tú nacieras… bueno, casi.»
- Sábado: el calor. «Que no se arriman a la lumbre, dice. Yo qué sé, Daniel. Yo qué sé.» Ya no dice «cambio». Da media `p_pierna`: la suma solo si Daniel no la tiene ya.

**Decisión**

| Opción | Efectos |
|---|---|
| «Te cuento lo que he visto» | `bandera:conto_salcedo` · `medida:lealtad_pueblo+1` · `medida:animo+1`. Si Daniel vio las cajas o la figura, Salcedo lo apunta (lo sabrá Mara) |
| «Niebla. Solo niebla» | `bandera:mintio_salcedo` · `cuenta:c_mintio+1` · `medida:lealtad_vertice+1` |
| «¿Quién falta en el pueblo?» | Lee la lista. Los nombres son los de esta partida: quien se fue al monte, quien Daniel dejó fuera. `medida:animo-1` si hay alguno por su mano |
| [No decir nada] | `bandera:callo_salcedo` · `medida:pueblo-1` · `cuenta:c_callo+1` |

**Eco:** D07 (si abre el archivo), D16 (lo que sabe Mara), `umbral_radio` (si contesta él).
**Línea ancla:** «Tú dime lo que ves. Lo que sea ya lo decido yo. Cambio.»

### D07 · `salcedo_ventanilla` — El cabo en persona

**Jueves a sábado**, en Valdara. Ventanilla del ayuntamiento, con reja: se ven unas manos, una gorra de plato y una
libreta de hule.

- **QUIERE** poner cara al de la torre y que le firme el parte de anoche.
- **ESCONDE** nada. Tiene la llave del archivo.
- **PALANCA** haberle dicho la verdad por la emisora.
- **PRECIO** firmar es dejar por escrito lo que Daniel dijo.

**Apertura:** con `conto_salcedo` o `salcedo_sabe_apagon`, saca la mano por la reja para dársela. Con `dije_sin_novedad`
o mentiras, pone el parte delante: «Fírmame esto. "Sin novedad", pone.» Con `no_freno`: «Me han dicho que la Avia del
guarda no para por nadie.»

**Fondo:** si la confianza es buena, `p_elegido`: «La plaza venía con tu nombre desde el verano. La trajo tu abuelo
en mano. No lo sabías.» Si Daniel pregunta por el turno de noche, enseña la lista: once nombres. Julián es el cuarto.

**Decisión — el archivo** («¿Para qué quieres tú papeles del 79?»)

| Opción | Efectos |
|---|---|
| «Por mi abuelo» | Abre si no hay mentiras (`cuenta:c_mintio==0`): `bandera:llave_archivo`. Si las hay: «Vuelve cuando me cuentes lo de anoche» |
| «Me lo ha pedido Elena» | Mentira, salvo que sea verdad (`elena` ≥ 3). Abre igual, pero se lo preguntará a Elena: `cuenta:c_mintio+1` · eco en D09 |
| Firmar el parte tal cual | `bandera:firmo_parte`. Si era «sin novedad» y Daniel vio algo: `medida:lealtad_vertice+1`, y Mara lo tendrá en la mano |
| [No decir nada] | No hay llave. Quedan los otros caminos al expediente |

**Línea ancla:** «Yo aquí apunto a los que faltan. A ti te tengo apuntado arriba. Que no te tenga que cambiar de hoja.»

---

## Valdara

### D08 · `valdara_tienda` — Remedios en la tienda

**Jueves a sábado.** La reja del mostrador, una vela, un transistor. De Remedios se ven las manos y el humo.

- **QUIERE** no pasar la noche sola, y saber si esta vez también van a decir que fue grisú.
- **ESCONDE** el sobre de 1979: cobró de la empresa y firmó callar. Se lo llevó Manuel.
- **PALANCA** pagar lo justo, aceptarle las galletas, y nombrar a Anselmo solo si ella lo nombró antes.
- **PRECIO** fía; y lo fiado lo cobra en cama, llamando a la puerta.
- **SI CALLAS** despacha y nada más.

**Apertura:**

| Si… | Empieza así |
|---|---|
| `remedios_acogido` | La tienda está cerrada, con una nota. Remedios está en la cabaña y le ha dado las llaves a Daniel. La decisión es otra: llevarse lo que quiera · dejar la tienda abierta para todos (`pueblo` +2) · cerrar y no tocar |
| `remedios_fuera` | «Tu abuelo me habría abierto.» Vende al doble y no cuenta nada |
| `no_freno` | «La furgoneta del guarda tiene prisa, por lo visto.» |
| `fred_dentro_d1` (se sabe en el pueblo) | «Me han dicho que tienes a Fred arriba. Bien hecho, hijo.» Fía sin que se lo pidan |
| Ninguna | «¿El nieto de Manuel? A ver que te vea.» Acerca la vela a la reja |

**Fondo:** con trato justo o si Daniel le abrió, `p_grisu`: «A Anselmo no lo sacaron. Se fue andando. Yo le vi la
espalda.» Si Daniel ya tiene `p_grisu` o enseña el expediente, `p_firma`: «El sobre de la empresa me lo trajo tu abuelo.
No me miró.» El sábado, si aún está: `p_fuga`: «En el 84 se le murieron los conejos a media calle de la Fuente. Tu
abuelo vivía en la Fuente.» Semilla: puede guardar ella la copia del expediente de Anselmo (camino a D12).

**Decisión — el trato**

| Opción | Efectos |
|---|---|
| Pagar con dinero (solo el jueves; después «eso ya no vale») | `recurso:comida+2` · `recurso:pilas+1` · `medida:pueblo+1` |
| «Apúntemelo» (fiado) | `recurso:comida+3` · `recurso:pilas+2` · `bandera:fiado_remedios` (vendrá a la puerta) |
| Trueque: leña por pilas | `recurso:lena-1` · `recurso:pilas+2` |
| «Solo venía a verla» | `medida:pueblo+1` · abre el fondo sin comprar |

**Hoy:** si aceptó las galletas, salen en la cena. **Eco:** D17 (Remedios a la puerta), `valdara_iglesia`.
**Infectada:** la vela está apagada. Habla de Anselmo en presente y pide que Daniel la acompañe a Las Peñas «a subirle
la cena». No vende nada caliente.
**Línea ancla:** «Aquí se fía a los de casa. Tú no sé todavía si eres de casa.»

### D09 · `valdara_dispensario` — Elena

Absorbe las cartas `elena_dispensario` y `elena_manuel`. **Jueves a sábado.** La consulta tiene un biombo y una
lámpara de gas detrás: Elena es una silueta, hasta que sale a mirar a Daniel de cerca.

- **QUIERE** gasolina para el generador del dispensario y que nadie abra sus papeles del 79.
- **ESCONDE** que firmó los certificados y que trató a Manuel este verano.
- **PALANCA** dejarse examinar; dar antes de pedir; no preguntar por Manuel la primera vez.
- **PRECIO** sacarle la verdad a la fuerza cuesta su confianza, y su confianza vale una dosis, una segunda llave y una voz en la emisora de noche.
- **SI CALLAS** ella tampoco pregunta. Lo agradece (`elena` +1) y no se avanza.

Tiene **tres temas**. Sale uno por visita, el primero que toque:

**1 · La primera consulta** (primera visita, cualquier día). Elena no saluda: le mira las pupilas con una linternita
y le pide que ande hasta la puerta y vuelva. Le está mirando la pierna.

| Opción | Efectos |
|---|---|
| Dejarse mirar | `bandera:elena_te_miro` · `medida:elena+1`. Si `exposicion` ≥ 2, Elena lo nota y lo dice |
| «Estoy bien» | `medida:elena-1` |
| «¿Qué busca?» | Contesta con otra pregunta. Si `elena` ≥ 2 o Daniel ya vio a Eusebio: `pieza:p_pierna` |

**2 · La gasolina** (viernes y sábado, con gasolina ≥ 1). El generador del dispensario tose. Dentro hay tres camas.

| Opción | Efectos |
|---|---|
| «Le bajo dos bidones» | `recurso:gasolina-2` · `medida:elena+3` · `medida:pueblo+2` · `medida:animo+1` · `bandera:dio_gasolina_elena` |
| «Uno. No más» | `recurso:gasolina-1` · `medida:elena+1` · `bandera:medio_dispensario` |
| «Súbalos al cuartel. Hay camas» (solo con `plazas>=2`) | `medida:elena+2` · `medida:pueblo+2` · `bandera:enfermos_arriba`: entran hasta dos enfermos, con estado de semilla. No gasta gasolina; gasta camas, leña y tranquilidad |
| «La torre no puede parar» | `medida:elena-2` · `medida:pueblo-1` · `medida:animo-1` · `bandera:nego_gasolina_elena` |

**3 · Manuel** (con `elena` ≥ 1, o si Daniel trae el expediente).

- Apertura con `tiene_expediente`: Daniel puede dejarlo encima de la mesa. Elena no puede negarlo. Con `elena` ≥ 3 lo cuenta todo (`p_grisu`, `p_firma`, `p_fuga`) y se queda vacía y aliada. Con menos, cierra la consulta: `medida:elena-3`, y deja de contestar a la emisora.
- Apertura con `llave_archivo` conseguida diciendo «me lo ha pedido Elena»: «¿Qué le has dicho tú al cabo que yo te he pedido?»

| Opción | Efectos |
|---|---|
| «¿De qué murió?» | `pieza:p_fuga` · `medida:elena-1` |
| «¿Y en el 79?» | `pieza:p_grisu` · `si(pieza:p_grisu):pieza:p_firma` · `medida:elena-2` · `bandera:elena_certificados` |
| «¿Tiene algo para una pierna?» | `recurso:dosis+1` · `medida:elena+1` · `bandera:elena_dosis`. Ella entiende para quién es antes que Daniel |
| [No preguntar] | `medida:elena+1` · `bandera:no_pregunto_elena` |

**Eco:** D15 (si acompaña a Daniel a casa del abuelo), `dilema_dosis`, `umbral_radio`, y la segunda llave del lunes.
**Infectada** (nunca en la demo, salvo que Daniel la exponga): receta frío.
**Línea ancla:** «¿Y tú qué harías con un papel que ya está firmado?»

### D10 · `valdara_vecino` — Maruja y Eusebio (propuesta)

**Viernes 13** (ancla del canon: «la puerta del vecino»). Calle Real. Se habla con Maruja a través de la puerta; a
Eusebio, si se llega a él, a través de la puerta de la alcoba.

- **QUIERE** (ella) leña o carbón para el brasero, y que nadie sepa que él está en casa.
- **ESCONDE** a Eusebio, artillero de Vértice, que volvió el miércoles de noche con una pierna «mojada». Tiene el brasero encendido día y noche debajo de la cama: ha descubierto sola que el calor le calma.
- **PALANCA** no pedirle que abra.
- **PRECIO** leña; y cargar con saberlo.
- **SI CALLAS** no abre y no pide.

**Apertura:** con `pueblo` alto o si Daniel abrió a alguien anoche (`cuenta:c_abrio>=1`): «Tú eres el que abre.» Con
`cuenta:c_no_abrio>=1`: «Tú tampoco abres. Pues ya somos dos.» Si Daniel viene de hablar con Elena: «¿Te manda la
médica?» Por la gatera sale calor.

**Decisión**

| Opción | Efectos |
|---|---|
| «Ábrame. Puedo traer a la médica» | Solo abre con `pueblo` ≥ 2 o `elena_te_miro`. `bandera:maruja_abrio` · `medida:exposicion+1` · sigue la escena de Eusebio |
| «No le abra a nadie. Tampoco a mí» (y dejar leña en el escalón) | `recurso:lena-1` · `bandera:lena_maruja` · `medida:pueblo+1` · `pieza:p_pierna` (ella lo explica desde dentro: «con el brasero se le pasa») |
| [Irse] | `cuenta:c_callo+1` |

**Eusebio, tras la puerta de la alcoba** (solo si abrió). De día está lúcido. Cuenta lo del miércoles: `pieza:p_voladura`
(«Carga doble. Sin entibar. Y que saliéramos por la dos, que la siete se iba a venir entera. Eso no es abrir una
galería, eso es cerrarla.»). Si la semilla lo tiene en etapa 2 o más, dice además algo que no puede saber: «Tu abuelo
decía que la mina respira. ¿A ti también te lo decía, Danielito?» **Es la primera lección de «lo que saben»**, dada a
plena luz y con una puerta por medio. Entonces, segunda decisión:

| Opción | Efectos |
|---|---|
| Decírselo a Elena | `medida:elena+1` · Elena baja con una estufa. `bandera:eusebio_con_elena` |
| Decírselo a Salcedo | `bandera:eusebio_delatado` · `medida:lealtad_pueblo-1` (entra en la lista; el sábado se lo llevan) |
| No decírselo a nadie | `bandera:secreto_maruja` · `medida:animo-1` |

**Eco (sábado), y debe poder rastrearse:**

- `eusebio_delatado`, o trato con la voz: la casa está precintada, el brasero frío en la calle. Maruja llama esa noche a la puerta de Daniel: «¿Dónde se lo han llevado?»
- `lena_maruja`: la puerta entornada y el brasero aún templado. Por la gatera, Maruja le pasa la cartilla de artillero de Eusebio, con la carga apuntada de su mano: una prueba (`bandera:cartilla_artillero`, vale para `verdad_sale`).
- Ni abrió ni dejó leña: es una de las casas vacías. El cuerpo bajo la manta del portal es el de Maruja (`valdara_cuerpo`). Se acabó la leña, se apagó el brasero y él cambió a oscuras. Fue por la leña.

**Línea ancla:** «Con el brasero se le pasa. Mientras haya brasa, es él.»

### D11 · `valdara_acordonada` — La zona acordonada

**Jueves a sábado**, calle sur. Los hombres se ven a contraluz de unos faros.

- **QUIERE** (el del cordón) que nadie pase y que el del Puesto 03 siga a lo suyo.
- **ESCONDE** que el turno de noche no ha salido.
- **PALANCA** ser «el del 03»; o no serlo y dar la vuelta por los corrales.
- **PRECIO** identificarse es acercarse a Vértice. Rodear es una parada y exposición.

**Versión por día:**

| Día | Lo que hay | Apertura |
|---|---|---|
| Jueves | Un Land Rover cruzado y un hombre con cazadora de empresa | «Gas. Media hora.» |
| Viernes | Cinta, dos hombres, uno con la máscara colgada del cuello | Con `hablo_con_voz` o `trato_vertice`: «El del 03. Usted a lo suyo, que lo suyo es lo importante.» (`p_torre`, a medias: suma si Daniel pregunta «¿lo mío?») |
| Sábado | Soldados. Los de Vértice están ahora del lado de fuera de la cinta | El hombre del jueves se acerca a Daniel y le pide a él un favor: pasar un mensaje al turno de noche por la emisora |

**Decisión**

| Opción | Efectos |
|---|---|
| Obedecer y dar media vuelta | Nada. No gasta parada |
| «Soy el del Puesto 03» | `medida:lealtad_vertice+1` · le dejan ver la calle de abajo: persianas con una cruz de tiza. Casas contadas. `bandera:vio_cruces` |
| Rodear por los corrales | Cuesta la parada · `medida:exposicion+1` · `pieza:p_niebla` (la niebla sale de la pista hacia arriba, contra el viento) · con niebla 2 o más, una silueta quieta al fondo |
| «¿Ha salido el turno de noche?» (solo con `fred_dijo_nombre` o tras ver la lista de Salcedo) | El hombre mira a otro lado: `bandera:pista_julian_2` |
| Sábado: «Deme el mensaje» | `medida:lealtad_vertice+1` · `bandera:mensaje_turno`: esa noche, por el canal 5, alguien contesta al mensaje (D18) |

**Línea ancla:** «Gas, he dicho. ¿O huele usted a otra cosa?»

### D12 · `valdara_expediente` — El expediente 7/79

**Viernes 13** (ancla del canon). Archivo del ayuntamiento: planta alta, legajos, humedad. Daniel está solo, o con
Salcedo en la puerta.

**Cómo se entra** (cuatro caminos):

| Camino | Qué hace falta | Coste |
|---|---|---|
| La llave de Salcedo | `llave_archivo` (D07) | Ninguno; pero Salcedo sabe que Daniel estuvo |
| La copia de Remedios | Rasgo de semilla, y confianza en D08 | No es el expediente entero: solo lo de Anselmo |
| La ventana del corral, al atardecer | Nada | Una parada · `bandera:entro_a_escondidas` · `medida:pueblo-1` si le ven |
| El sábado, del montón | Los de los monos blancos lo están cargando en una furgoneta; mientras están dentro, se puede coger una carpeta ⏱ | `medida:lealtad_vertice-2` si le pillan; solo da tiempo a una |

**Lo que hay:** tres certificados de defunción con la misma hora y la misma letra, firmados por Elena. Dos nombres
tachados a regla: los que «se fueron». Y el informe de ventilación, «conforme», firmado por Manuel. Faltan páginas:
alguien las arrancó en octubre. → `pieza:p_grisu` · `pieza:p_firma`. Daniel reconoce la letra antes de leer el nombre
(`medida:animo-1`).

**Decisión** (identidad)

| Opción | Efectos |
|---|---|
| Llevárselo | `bandera:tiene_expediente`. Si entró con la llave, Salcedo lo echará en falta (`cuenta:c_mintio+1` si luego lo niega) |
| Copiar los nombres a mano | Cuesta otra parada · `bandera:vio_expediente` · `bandera:copia_nombres` |
| Dejarlo donde estaba | `bandera:vio_expediente`. Sabe, pero no puede probarlo |
| Enseñárselo a Salcedo allí mismo (si está) | `bandera:conto_salcedo` · `medida:lealtad_pueblo+2` · `bandera:salcedo_leyo_expediente`. Salcedo lee la mentira de su pueblo. Desde hoy es aliado, y es alguien más que sabe |

**Eco:** D09 (ponerlo en la mesa de Elena), D16 (Mara lo pide si sabe que existe), los finales con la verdad fuera.
**Línea ancla:** (Daniel, para sí) «Tres muertos a las once y diez. Ni en eso se esmeraron.»

### D13 · `valdara_escuela` — Pilar

**Jueves a sábado.** Jueves: en la parada del coche de línea, con los cuadernos contra el pecho. Viernes: en la puerta
de la escuela, con una maleta. Se la ve a media distancia, de espaldas a la carretera.

- **QUIERE** irse. El coche de línea de las siete no ha venido.
- **ESCONDE** nada. Trae sin saberlo los dibujos de los niños: llevan semanas pintando a «el señor que mira desde el camino», y hay un crío que cojea desde septiembre.
- **PALANCA** tratarla de usted el jueves y de tú el viernes. Es la otra forastera.
- **PRECIO** sacarla cuesta dos paradas. Y nadie sabe qué sale con ella.

**Apertura:** con `pregunto_linea` (Daniel preguntó a Salcedo por el coche): «¿Usted también lo espera?» Con
`pilar_acogido`: ya está en la cabaña y la escena no ocurre. Con `pilar_fuera`: «Ya. El de la torre. Buenos días.»

**Fondo:** si Daniel mira los cuadernos, `p_fuga` (a medias: había enfermos antes de la explosión; suma si ya tiene
`p_pierna`) y `bandera:sabe_crio` (da sentido a `dilema_dosis`).

**Decisión**

| Opción | Efectos |
|---|---|
| «Sube. Te saco yo por la carretera» | Jueves y viernes: cuesta dos paradas · `bandera:pilar_salio` · `medida:pueblo+1` · `medida:animo+1` · sale del juego (si la semilla la tenía expuesta, la niebla sale del valle con ella: se verá en la tele del sábado y en un epílogo). Sábado: el control la baja de la furgoneta: `bandera:pilar_retenida` (Mara sabrá por ella lo que haya visto) |
| «En el cuartel hay cama» | `vecino:pilar:entra` · `bandera:pilar_acogido` |
| «Espera al coche de línea» | Espera. Esa noche llama a la puerta; si no se le abre, el sábado está en la escuela, peor |
| [No decir nada] | Igual que esperar · `cuenta:c_callo+1` |

**Opción añadida** (si Daniel no ha quemado el sobre de Sofía y la saca del valle): «¿Me echas esto en un buzón?» → `bandera:carta_sale` · `medida:animo+1` (`CARTAS_SOFIA.md`).
**Infectada:** «No se preocupe, Danielito. Si en el fondo aquí se está bien.» Ya no quiere irse.
**Línea ancla:** «A las siete. Pone a las siete. Lo pone en el cartel.»

### D14 · `matias_surtidor` — Matías en la gasolinera

**Jueves y viernes**, en la carretera (cuenta como parada). Sale si la semilla no lo ha subido ya a la mina. Se le ve
de espaldas, agachado junto a una Montesa, bombeando a mano.

- **QUIERE** gasolina: para subir a por Julián, o para largarse. Lo decide lo que le diga Daniel.
- **ESCONDE** que el miércoles les hicieron firmar un papel: que el turno de noche «abandonó el tajo a las diez».
- **PALANCA** ser de fuera, como él; venir de parte de Fred.
- **PRECIO** medio bidón.

**Apertura:** con `fred_vio_cinta` o `fred_dentro_d1`: «¿Tú eres el que tiene a Fred? Entonces contigo sí hablo.» Con
`trato_vertice` o si le han visto con los del cordón (`vio_cruces`): se calla y sigue bombeando; hay que ganárselo.
Con `no_freno`: «Tú eres el que no para.»

**Fondo:** con confianza, `pieza:p_voladura` (el papel) y `bandera:pista_julian_2`. Si Daniel pregunta por el olor:
`pieza:p_niebla` («Así olía abajo, en la siete. A sótano.»).

**Decisión**

| Opción | Efectos |
|---|---|
| «Toma. Medio bidón» | `recurso:gasolina-1` · `bandera:matias_subio`: esta noche llama a la puerta con noticias, en el estado que digan la semilla y la niebla |
| «Sube conmigo. Fred está en mi casa» (solo con Fred dentro) | `vecino:matias:entra` · `bandera:matias_acogido` · abre D03 a tres |
| «Vete a León mientras puedas» | `bandera:matias_salio` · un visitante menos; el sábado, una noticia pequeña en la tele |
| [No decir nada] | Sigue bombeando · `cuenta:c_callo+1` |

**Opción añadida** (al mandarle a León, si Daniel no ha quemado el sobre de Sofía): «¿Me echas esto en un buzón?» → `bandera:carta_sale` · `medida:animo+1`.
**Línea ancla:** «Firmé. No sé leer tan deprisa como ellos pasan las hojas.»

### D15 · `casa_abuelo` — La casa del abuelo

Ancla del canon. **Sábado 14**, o antes si Daniel dijo «Ir hoy» en `abuelo_llave`. **Cuesta dos paradas.** Absorbe
`abuelo_sotano` y `abuelo_cuaderno`. No habla nadie, salvo quien acompañe.

- **QUIERE** (el abuelo, desde lo que dejó) que alguien de su sangre termine lo que él tapó.
- **ESCONDE** la fuga de 1984. Está en el cuaderno, pero no en la carta.
- **PRECIO** exposición, ánimo y casi todo el día.

**Con quién** (cambia qué se entiende y cuánto se puede sacar):

| Compañía | Hace falta | Qué cambia |
|---|---|---|
| Solo | — | Carga una cosa del sótano. Lo entiende a medias |
| Con Fred | `fred` ≥ 3 y Fred disponible | Carga dos. Fred lee los planos: «Esto no es ventilación. Esto chupa.» → `pieza:p_torre` · `bandera:fred_sabe_sotano` |
| Con Elena | `elena` ≥ 3 | Carga dos. Elena lee las páginas médicas: `pieza:p_pierna` · `pieza:p_fuga` · `recurso:dosis+1`. Puede quedarse el cuaderno (`cuaderno_elena`) |

**Secuencia:**

1. **La puerta.** La llave que lleva once días en el bolsillo. *Entrar* · *Llamar primero* (llama a la puerta de un muerto: `medida:animo-1`, pero la casa «contesta»: dentro, la radio está encendida, bajita) · *Dar la vuelta por el corral*.
2. **La cocina.** Un plato, el calendario de la caja de ahorros en octubre, y la radio puesta en el canal 5: el abuelo escuchaba al turno de noche. Si Daniel `hablo_con_voz`, reconoce el dial.
3. **El sótano.** Jaulas vacías, la lata sellada, el aparato de la aguja, el cuaderno, los planos. No cabe todo:

| Se lleva | Efectos |
|---|---|
| El cuaderno | `bandera:cuaderno_daniel` (con Elena al lado, Daniel puede dárselo allí mismo: entonces `bandera:cuaderno_elena`) · `pieza:p_fuga` · `pieza:p_pierna` · `recurso:dosis+1` · `medida:animo-1` · `testigo:t_cuaderno` cuando lo abra en la cabaña |
| El aparato de la aguja | `bandera:detector`: comprobar a un visitante sin luz ni pilas, con lecturas ambiguas |
| Los planos | `pieza:p_torre` |
| La lata sellada | `bandera:lata_abuelo` · `medida:exposicion+1`. Dentro va el fragmento |

4. **La carta.** Siempre se encuentra, encima del cuaderno, con su nombre: *Leerla ahora* (`pieza:p_elegido` · `medida:animo-1`) · *Guardarla sin abrir* (`bandera:carta_sin_abrir`: saldrá de noche, a solas).
5. **El fragmento** (solo si abrió la lata): *Llevárselo* (`bandera:tiene_fragmento` · `medida:exposicion+2`: lo querrán Mara y Varela) · *Dejarlo* · *Echarlo a la estufa del sótano* (`bandera:fragmento_destruido` · `medida:exposicion+1`).

**Si hay prisa:** con `trato_vertice`, `eusebio_delatado` o `vio_cruces`, los de los monos blancos ya están en la
calle de la Fuente y el sótano va con tiempo ⏱.
**Eco:** todo el final. **Línea ancla** (la carta): «Daniel: si lees esto es que te dieron la plaza. La pedí yo.»

### D16 · `mara_llegada` — Mara Ríos

**Sábado 14**, tarde. En el control de la carretera, o en la puerta de la cabaña antes de anochecer si Daniel no bajó.
Se la ve a contraluz de los focos del convoy. Voz tranquila, carpetas.

- **QUIERE** la torre, las comunicaciones y lo que dejó Manuel.
- **ESCONDE** que su organismo quiere las muestras para sí.
- **PALANCA** no hay: las palancas las trae ella. Bidones del ejército, médicos para el dispensario, y no mirarle la pierna a Daniel.
- **PRECIO** un soldado al pie de la torre desde mañana.
- **SI CALLAS** lo toma por un no, y lo apunta.

**Apertura** — sabe de Daniel exactamente lo que Daniel dejó saber (lee cuatro recuerdos o más):

| Si… | Empieza así |
|---|---|
| `conto_salcedo` | «El cabo Salcedo habla bien de usted. Eso aquí no es poco.» |
| `dije_sin_novedad` o `firmo_parte` | Abre una carpeta: «Sus partes dicen "sin novedad". Los dos sabemos que no.» |
| `cinta_guardada` | Pide la cinta por su hora: «La del jueves, de las tres a las cuatro.» |
| `trato_vertice` o `sobre_vertice` | «Sé de quién son esos bidones. No me importa. Me importa que no vuelva a pasar.» |
| `pilar_retenida` | «La maestra dice que tiene usted gente arriba.» |
| `medida:exposicion>=3` | Le mira la pierna, y no dice nada |
| `pilar_retenida` y `carta_sale` | Tiene la carta de Daniel a Sofía en la carpeta: «Sitio para dos hay. Qué bien escribe usted cuando quiere.» |
| Siempre, en algún momento | Lee su ficha sin levantar la vista: «Servicio en transmisiones. Un despido por abandono de puesto. Curioso, para un vigilante.» (`PASADO_DANIEL.md`) |

**Decisión**

| Opción | Efectos |
|---|---|
| Aceptar | `recurso:gasolina+4` · `medida:lealtad_gobierno+3` · `bandera:trato_gobierno` · médicos al dispensario (`medida:elena+1` si Elena vive) · entrega las cintas |
| Rechazar | `medida:lealtad_pueblo+1` · `bandera:rechazo_gobierno` · desde mañana, control en cada viaje |
| Engañarla (negar el sótano, dar una cinta grabada encima) | **Sale bien solo si nadie que sepa la verdad está en sus manos.** Falla si `pilar_retenida`, `eusebio_delatado`, `salcedo_leyo_expediente` o `firmo_parte` con algo distinto de lo que ahora dice. Si sale: `bandera:engano_mara` · `recurso:gasolina+2`. Si falla: `bandera:mara_sabe_mentira` · `medida:lealtad_gobierno-2` · registran la cabaña mañana |
| [No decir nada] | Igual que rechazar · `cuenta:c_callo+1` |

Con `tiene_fragmento`, `cuaderno_daniel` o `tiene_expediente`, ella pregunta por «papeles o muestras del señor Manuel»,
y cada cosa es una respuesta aparte: entregar, negar o callar.
**Eco:** el domingo entero. **Línea ancla:** «No vengo a quitarle nada. Vengo a que no tenga que decidirlo usted solo.»

---

## La puerta, la emisora y el umbral

### D17 · `puerta_hablar` — Hablar antes de abrir

Cada noche, con cada visitante, antes de decidir. Se ve un círculo: la mirilla.

**Mecánica.** Hablar es gratis, pero solo cabe **una pregunta** antes de que vuelvan a llamar. Las señales se siguen
comprobando como hasta ahora (pilas, detector). Con la bombilla del porche encendida hay una cuarta acción, que cuesta
la gasolina de tenerla encendida: «Ponte en la luz.» Un sano se pone. Un infectado da una razón para no ponerse.

**Las tres preguntas** (se elige una): «¿Qué quieres?» (el trato) · «¿De dónde vienes?» (el fondo) · «¿Quién sabe que
estás aquí?» (lo que el pueblo sabe; a veces, la verdad sobre quién le manda).

**Cada visitante**

| Quién | Pide | Ofrece | Si está sano | Si está infectado (con la bombilla encendida) | Lo que recuerda |
|---|---|---|---|---|---|
| **Remedios** | Cama, «una noche» | Comida y lo que sabe del 79 | Pregunta si Daniel ha cenado | «Anselmo no ha vuelto del turno.» Quiere que salga él: «acompáñame, que está oscuro» | `fiado_remedios`: «Vengo a cobrar, hijo.» · `remedios_fuera`: no vuelve a llamar; se sienta en el escalón |
| **Tomás** | Nada: avisa. «No subas al Collado.» | Cecina y el perro, que gruñe a los infectados antes de que llamen | El perro entra el primero y huele a todos los de dentro | Viene sin perro, o el perro se queda a veinte metros | `no_freno` o `furgo_bulto`: «Era mi oveja.» |
| **Matías** | Gasolina o cama | El papel que firmó; el agujero de la valla | Nervioso, habla de más | «Nos dijeron que no bajáramos», dos veces igual. «Julián está arriba. Ven y lo ves.» | `matias_subio`: trae lo que vio arriba |
| **Pilar** | Cama | Los cuadernos de los niños | Le trata de usted | «Danielito» | Si la dejó esperando: «El coche no ha venido. Usted ya lo sabía.» |
| **Elena** | Gasolina, o manos para subir a un enfermo | Una dosis | Ella examina a Daniel antes que él a ella | (No en la demo) | `nego_gasolina_elena`: no sube; manda a otro |
| **Maruja** (sábado) | Saber dónde está Eusebio | La cartilla de artillero | Rota | — | Solo si `eusebio_delatado` o trato con la voz |
| **Fred** (jueves, si quedó fuera) | Una respuesta: «¿Me viste por la cámara?» | Nada todavía | — | — | Es D02, hecho desde fuera y más caro |

**«Lo que saben», en la puerta.** Si hay un hecho con testigo infectado (`testigo:<hecho>:infectado`), un visitante
infectado lo deja caer aunque no estuviera: «Has hecho bien dándole la ampolla al crío.» Un sano nunca lo sabe.

**Decisión:** la del motor (abrir · manta · no abrir · no hacer nada), más las banderas por vecino. Con la bombilla
apagada no hay conversación: ver `noche_mirilla`.

### D18 · `voz_canal5` y `voz_trato` — La voz (cartas existentes; se añaden dependencias)

- **QUIERE** que Daniel no apague nada y no apunte nada. **ESCONDE** quiénes son y quién está con ellos.
- Se mantiene la cadena: contestar · apuntarlo · bajar el volumen → el trato (aceptar · preguntar por el turno · rechazar · silencio).

**Dependencias nuevas:**

| Si… | Cambia |
|---|---|
| La torre se paró alguna noche | La voz lo sabe y lo dice en su idioma: «Anoche tuvimos doce minutos sin depresión, 03.» Si Daniel pregunta qué es la depresión: `pieza:p_torre` |
| `fred_dijo_nombre` y Daniel pregunta por el turno | Puede preguntar por Julián. Silencio. Luego otra voz, más joven, dice «Está en la dos» y se corta. `bandera:julian_vivo_pista` (no es seguro que sea verdad) |
| `apunto_voz` | La voz deja de dar horas |
| `mensaje_turno` (el favor del cordón, el sábado) | Alguien contesta al mensaje con una sola palabra. Varela lo citará el domingo |
| `conto_salcedo` sobre la voz | Cambia de canal. Hay que buscarla (`recurso:pilas-1`), o no vuelve |
| Daniel quiere apretar | La voz aprieta antes: «Su abuelo respondió por usted.» → `pieza:p_elegido` |

Aceptar el trato delante de alguien que esté dentro: `testigo:t_trato_voz`.

### D19 · `umbral_radio` — Coger la emisora

Tratamiento **pendiente de aprobar** (lo exige el canon). Solo existe si aparece la escena del umbral: ánimo muy bajo,
de noche, Daniel solo, nunca al empezar la partida. Esta ficha diseña **la otra opción**, la de hablar con alguien, que
tiene que ser una salida de verdad. No se describe ni se muestra ningún acto ni ningún método, en ninguna rama.

- **QUIERE** (quien contesta) que Daniel siga en la línea. Nada más.
- **PALANCA** las relaciones que Daniel haya cuidado. Pero **siempre contesta alguien**.

**Quién contesta** (gana el primero):

| Si… | Contesta |
|---|---|
| `elena` ≥ 2 y Elena vive | Elena. No pregunta qué le pasa. Le pide que le lea el nivel del bidón, y luego la hora |
| Salcedo vive (en la demo, siempre) | Salcedo. «Yo tampoco duermo. Quédate en el canal hasta que amanezca, y así nos vigilamos.» |
| Hay alguien dentro de la cabaña | No hace falta la emisora: quien esté dentro se sienta en la otra silla |

**Cómo es:** cosas pequeñas y concretas. Si ha cenado. Si la estufa tiene leña. Que cuente lo que ve por la ventana.
Nadie le convence de nada ni dice frases grandes. Se quedan en la línea hasta que cambia la luz.

**Efectos:** `bandera:umbral_hablo` · `medida:animo+2`. **Hoy:** por la mañana, quien contestó sube en persona o manda
a alguien con un termo. **Eco:** esa persona recuerda la noche y lo dice una sola vez, más adelante, sin nombrarla.
El juego lleva aviso de contenido al empezar; el final que cuelga de la otra opción muestra los recursos de ayuda
(024 y 112) y no usa la pantalla de muerte.
**Línea ancla:** «No cuelgues. No hace falta que hables. Tú no cuelgues.»
