# THE FOG — Guion maestro · El pasado de Daniel

Parte de `docs/coordinacion/GUION_MAESTRO.md`. **Decisión de Josemi (1/12/2026):** el pasado de Daniel se averigua
mediante *easter eggs*: frases sueltas, su forma de hablar con ciertos personajes y cosas repartidas por su casa.

Estado: `diseñado`. Los hechos nuevos del pasado son **propuesta**: respetan el canon (nació hacia 1963, creció con
el abuelo, se fue de Valdara con su madre en 1973, catorce años fuera, guarda forestal recién titulado, Sofía, volvió
el 2/11/1987 y no ha entrado en la casa) y solo rellenan lo que el canon no dice.

---

## 1. Las reglas

1. **El juego nunca lo cuenta.** No hay escena, ni página de diario, ni personaje que resuma el pasado de Daniel.
   Solo hay piezas sueltas, y el jugador las junta. Lo que se junta entre varios (foros, vídeos, edits) da más
   visibilidad que lo que se explica.
2. **Cada hecho explica algo que el jugador ya está haciendo.** Por qué Daniel maneja bien la emisora, por qué no
   puede dejar la torre sola, por qué no contesta. El pasado no es adorno: es el motivo.
3. **Cada hecho tiene pistas en dos canales o más** (un objeto, una frase, una manera de hablar), para que no dependa
   de mirar en un solo sitio.
4. **Mirar tiene premio pequeño.** Quien examina un objeto en la cabaña gana una opción nueva en una conversación
   (regla 2 + 1 del guion). Nunca cambia un final: cambia una apertura, una frase, un punto de confianza.
5. **Una pista es una cosa pequeña.** Un objeto, una línea, una reacción. Si hace falta un párrafo, sobra.
6. Cada hecho descubierto pone `bandera:d_<hecho>`. En la última página del diario hay una hoja, «Cosas que no cuento»,
   con diez renglones en blanco que se van rellenando con una sola frase. Sirve para que el jugador sepa que hay más.

## 2. Los diez hechos

| Hecho | Lo que es verdad (propuesta) | Lo que explica del juego |
|---|---|---|
| `d_padre` | Su padre era barrenero en la mina de plomo. Se fue a Alemania en 1968, mandó dos giros y dejó de escribir | Daniel hace lo mismo que su padre: se va y no contesta. Es lo que le dice Sofía |
| `d_marcha` | En 1973 la mina de plomo cerró y su madre se lo llevó a Valladolid. Se fue en el coche de línea, sin despedirse del abuelo: «vuelvo en verano». No volvió ningún verano | Por qué no ha entrado en la casa |
| `d_postales` | El abuelo le mandó una postal cada Navidad, de 1973 a 1986. Daniel dejó de contestar a los dieciséis. Solo el abuelo le llamaba «Danielito» | Por qué hiela que un infectado diga «Danielito» |
| `d_juli` | Julián, el hijo de Fred, fue su compañero de pupitre en la escuela de Valdara. «Juli» | Por qué la búsqueda de Fred le pesa, aunque no lo diga |
| `d_madre` | Su madre le prohibió la mina: «bajo tierra, nunca». Por eso eligió el monte | Por qué es guarda forestal. Y la ironía: el abuelo le consiguió una plaza que es de la mina |
| `d_mili` | Hizo la mili en transmisiones | Por qué maneja la emisora y reconoce que la voz de Vértice «ha hecho guardias» |
| `d_puesto` | En 1984 era guarda de noche en una harinera. Una noche dejó la garita para llamar a una chica desde una cabina. Esa noche entraron a robar. Le echaron por abandono de puesto. La chica era Sofía | Por qué no soporta dejar la torre sin corriente. Y que lo suyo con Sofía empezó con un puesto abandonado |
| `d_noche` | Siempre ha sido el que se queda despierto: guardias en la mili, la harinera, estudiar de noche | El desenlace D, «Turno de noche», le espera desde antes de llegar |
| `d_titulo` | Sacó el título de capataz forestal en junio de 1987. No lo ha colgado. La maleta sigue a medio deshacer | No ha decidido quedarse. Tampoco irse |
| `d_respira` | De crío, el abuelo le llevaba a la boca de ventilación del Collado: en invierno salía aire templado. «La mina respira» | Daniel tuvo la pista del misterio a los ocho años y creyó que eran cosas de viejo |

## 3. Cosas repartidas por la cabaña

Daniel llegó hace nueve días con poco. Cada objeto se puede examinar; el texto es de Daniel, de una o dos frases, y
nunca explica: mira hacia otro lado.

| Objeto | Dónde | Lo que dice Daniel al mirarlo | Hecho |
|---|---|---|---|
| Un petate verde, con letras a plantilla: «TRANSMISIONES» | Detrás de la puerta | «Catorce meses hablando por un aparato con gente a la que no veía. Se me daba bien.» | `d_mili` |
| Un taco de postales de Navidad, con una goma. Catorce. Todas empiezan «Danielito:» | En el cajón del escritorio | «Las tengo todas. Contestadas, cinco.» La de 1979 dice solo: «Este año no vengas.» La de 1986: «La mina respira peor. Tú no hagas caso.» | `d_postales` · `d_respira` |
| Una foto escolar: «Valdara, curso 1971–72». Detrás, a lápiz, los nombres. Junto al suyo: «Juli» | Dentro del manual del capataz, de marcapáginas | «El de al lado me copiaba las cuentas. Yo a él, los mapas.» | `d_juli` |
| Un giro postal de 1969, de Stuttgart, doblado en cuatro. El hueco del mensaje, en blanco | Dentro de la cartilla militar | «Dos mil pesetas y ni una palabra. De alguien he salido yo.» | `d_padre` |
| Una postal de su madre, desde Valladolid | Clavada con una chincheta junto a la ventana | (La postal) «Me alegro de que sea al aire. Bajo tierra ya tuvimos bastante. Y escribe, que tu padre tampoco escribía.» | `d_madre` · `d_padre` |
| Un papel doblado: «Harinera del Pisuerga. Finiquito. Causa: abandono de puesto» | En la cartera, detrás del carné | «Lo llevo encima para acordarme. Funciona.» | `d_puesto` |
| El título, dentro de su tubo de cartón | Encima del armario | «Capataz forestal. Apto. Aún no le he buscado clavo.» | `d_titulo` |
| La maleta, a medio deshacer | Debajo de la cama | «Lo de abajo no lo he sacado. Tampoco lo he guardado.» | `d_titulo` |
| Un despertador de cuerda, puesto a las cuatro menos diez | En la mesilla | «Me despierto diez minutos antes de que pase algo. Costumbre de garita.» | `d_noche` |
| Un billete del coche de línea, picado: «Valdara – Valladolid, 3 de septiembre de 1973» | Dentro de la tapa del despertador | «Asiento de ventanilla. No miré.» | `d_marcha` |

Las cartas de Sofía, la casete y la foto de la feria (ver `CARTAS_SOFIA.md`) están en el mismo escritorio y dan otra
pista de `d_puesto`: en la carta 1, Daniel llama «desde la cabina».

## 4. Frases sueltas

Una línea de Daniel dentro de un evento que ya existe. Cada una sale una sola vez en la partida.

| Dónde | Frase | Hecho |
|---|---|---|
| Al arrancar el generador (prólogo, `noche_generador`) | «Tres tirones. Así arrancábamos el grupo de la emisora en maniobras.» | `d_mili` |
| La primera vez que oye a la voz (`voz_canal5`) | «Eso no es un radioaficionado. Eso es alguien que ha hecho guardias.» | `d_mili` · `d_noche` |
| Ante la esquela del abuelo (`valdara_iglesia`) | «"Sus vecinos." Catorce veranos sin venir dan para eso.» | `d_marcha` |
| En la parada del coche de línea (`valdara_escuela`, jueves) | «En ese coche me fui yo. A las siete también.» | `d_marcha` |
| Al pasar junto a la escuela | «La tercera ventana era la mía.» | `d_juli` |
| Con niebla 2 o más, mirando al monte (`camaras_niebla`) | «El abuelo decía que la mina respira. Yo decía que eran cosas de viejo.» | `d_respira` |
| Cuando el generador se queda justo (`tarea_generador`, «aguantar hasta la noche») | «He dejado un puesto una vez. Una.» | `d_puesto` |
| Cena solo (`noche_sola_cena`) | «Guardias de noche he hecho unas cuantas. En ninguna pasaba nada. Menos en una.» | `d_noche` · `d_puesto` |
| Si sube al Collado (`exterior_lena`) | «Aquí salía aire templado en enero. Me ponía delante con las manos abiertas.» | `d_respira` |
| En la furgoneta, la primera vez (`furgo_voz`, si va solo) | «Mi madre dice que conduzco como él. No sé cómo conducía él.» | `d_padre` |

## 5. Cómo habla con cada uno

Su manera de hablar cambia con quien le conoció de crío. Nadie lo comenta: se nota.

| Con quién | Qué se nota | La opción que aparece si el jugador miró el objeto |
|---|---|---|
| **Fred** | Le tutea desde la primera frase y usa palabras de mina que un forastero no sabría («el relevo», «la lampistería») | Con la foto escolar (`d_juli`), cuando Fred dice el nombre de su hijo, Daniel puede decir: «¿El Juli?» Fred: «Hace quince años que nadie le llama así.» `medida:fred+1` · `bandera:fred_sabe_juli` |
| **Remedios** | Le sale el crío: «señora Remedios». Ella le reconoce antes de que diga quién es | Sin objeto: si paga lo justo, ella dice «Tú me debes un duro de regaliz desde el 72.» Pone `d_marcha` |
| **Salcedo** | Daniel es el que habla bien por radio; Salcedo, no. Al segundo día, Salcedo: «¿Tú dónde has aprendido a hablar por esto?» | Con el petate (`d_mili`): «En transmisiones. Catorce meses.» Salcedo le pide que le enseñe a cambiar de canal: gana una vía para volver a encontrar a la voz si esta se muda (D18) |
| **Elena** | Esconde la tos y cambia de tema. Ella, al auscultarle: «¿De pequeño tosías?» «En mi casa tosía todo el mundo.» | Con el giro (`d_padre`): Daniel puede añadir «Mi padre era barrenero.» Elena deja de tratarle como a uno de fuera: `medida:elena+1` |
| **Pilar** | Le dice «yo también soy de fuera». Es media mentira | Con el billete o la foto (`d_marcha` o `d_juli`): puede decir «Yo nací aquí.» Pilar: «Entonces usted sabe por qué nadie me mira.» |
| **Tomás** | Usa las palabras del monte que le enseñó el abuelo. Tomás: «Tú no eres de fuera del todo.» | Con `d_respira`: Daniel pregunta por la boca del Collado. Tomás da `p_niebla` sin que se lo pidan: «De ahí sale ahora. Y ya no sale templado.» |
| **Los infectados** | Le llaman «Danielito» | Con las postales (`d_postales`), el jugador sabe que solo una persona le llamaba así, y que está muerta |
| **Mara Ríos** | Lee su ficha en voz alta, sin levantar la vista: «Servicio en transmisiones. Un despido por abandono de puesto. Curioso, para un vigilante.» | Lo dice siempre: es la manera de enterarse de `d_mili` y `d_puesto` de quien no miró nada en casa |
| **La voz de Vértice** | Si Daniel contesta con procedimiento de radio correcto, la voz baja la guardia una frase | Con `d_mili`: opción «Identifíquese. Indicativo y unidad.» La voz, por costumbre, empieza a decirlo y se corta: media `p_voladura` |

## 6. Cómo se enlaza con lo demás

- **Con Sofía:** el padre que no escribía (`d_padre`), el puesto abandonado por llamarla (`d_puesto`) y la maleta sin
  deshacer (`d_titulo`) son la otra mitad de sus cartas. Quien lee las dos cosas entiende que ella llevaba razón desde
  antes de conocerle.
- **Con el misterio:** las postales de 1979 y 1986 y la boca del Collado (`d_respira`) dicen que Daniel tuvo delante la
  verdad de la mina toda su vida.
- **Con los finales:** `d_noche` y `d_puesto` dan sentido a «Turno de noche»; `d_juli`, al casco con el nombre a punzón
  que aparece en la valla (D04): si el jugador lo sabe, Daniel lee el nombre y dice «Juli» en vez de «Julián».
- **Con la segunda partida:** casi todo esto se ve mejor a la segunda vuelta. Está hecho para eso.

## 7. Lo que hace falta

| Qué | Quién |
|---|---|
| Los diez objetos examinables en la cabaña y la hoja «Cosas que no cuento» del diario | Hilo `cabana-furgoneta` |
| Las frases sueltas, dentro de sus eventos | El hilo dueño de cada evento |
| Las opciones nuevas en los diálogos | Los hilos de diálogos, al escribir cada ficha |
| Modelos pequeños que falten (petate, postales, tubo, despertador, maleta): comprobar `docs/asset-inventory.json` | Una persona, los que falten |

## 8. Lo que Josemi tiene que aprobar

1. Que **Julián fue compañero de pupitre de Daniel**. Es lo que más cambia: une a Daniel con la búsqueda de Fred.
2. El padre que se fue a Alemania y dejó de escribir.
3. Valladolid, la mili en transmisiones y el despido de la harinera por abandono de puesto.
4. Las postales del abuelo, y que solo él le llamaba «Danielito».
