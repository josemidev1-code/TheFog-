# Hilo `claude/cabana-furgoneta` — la cabaña, la furgoneta y la vuelta

Estado a 1/12/2026. Rama `claude/cabana-furgoneta`, sobre `main` (`9b9fa40`). Sin PR.

**Nada de esto se ha visto en Unity.** El código está escrito y compilado contra los esbozos de UnityEngine
(`tools/cabana/ComprobarUnity`), y el núcleo puro está probado con `tools/cabana/PruebaCabana` (cientos de partidas de
tres días con el motor real). No se ha abierto en Play ni una vez.

| | Escrito | Compilado (esbozos) | Probado sin Unity | Probado en Unity |
|---|---|---|---|---|
| 25 cartas JSON de los grupos B, C y E (`manana_puerta`, `tele_dia`, `tarea_*`, `furgo_*`, `tarde_*`) | sí | — | sí (validación + partidas) | no |
| Núcleo del día (`Cabana/Nucleo/`: CartasCabana, DatosCabana, DiaValdara, GuionViaje, PuenteGramatica, AzarCabana) | sí | sí | sí | no |
| Viaje en furgoneta en negro con sonido (`ViajeFurgoneta`) | sí | sí | composición de 4.500 viajes | no |
| Enganche con el bosque y el motor (`EngancheCabana`, parte de `BosqueJuego`) | sí | sí | — | no |
| Estancia en Valdara (`EstanciaValdara`) | sí | sí | — (su reloj, `DiaValdara`, sí) | no |
| Cartas de Sofía (escritorio: `EscritorioCabana`, `HojaCabana`, `escritorio.json`) | sí | sí | efectos y validación | no |
| Pasado de Daniel (diez objetos, «Cosas que no cuento», frases de `tarea_generador` y `furgo_voz`) | sí | sí | efectos y validación | no |

## 1. Qué hace

Un día entero, como lo pide `DIAS.md`: cabaña → furgoneta en negro → Valdara → furgoneta de vuelta → tarde en la
cabaña → noche encerrado.

- **Mañana en la cabaña.** Al empezar sale el informativo (`tele_dia`, con la sintonía de la tele). Lo demás está en su
  objeto y se abre con E: la puerta (`manana_puerta`: lo que hay en el porche; salta también al salir de casa), el
  generador (`tarea_generador`) y la estufa (`tarea_estufa`). El bidón, si no se miró, sale al ir a subir a la furgoneta.
- **La mañana no se acaba sola.** El paso de fase «día» del motor queda retenido hasta que Daniel sube a la furgoneta:
  E para subir («Si arranco, la mañana se queda aquí.») y E otra vez para arrancar.
- **Furgoneta.** Pantalla en negro de 6 a 10 s con sonido compuesto por día, niebla, sentido y semilla (el jueves
  arranca a la segunda, el viernes tarda, el sábado se cruza un motor grande). Dentro del negro, los eventos del grupo C
  (`furgo_voz`, `furgo_radio_sola`, `furgo_bulto`, `furgo_control`) como texto sobre negro con tiempo límite. Mientras
  carga Valdara, la carretera se alarga; nunca se llega antes de que esté cargada.
- **Valdara.** El reloj de la luz va por paradas: cada parada baja la luz un escalón; a la tercera suena la campana
  (`tarde_campana`; el sábado, el silencio) y, si queda algo, `tarde_ultima_parada`: «A la furgoneta» arranca la vuelta;
  «Una más» deja `noche_fuera`. A los dos minutos de la campana, o con la cuarta parada, es de noche.
  **Puente provisional:** mientras el hilo `valdara-degrada` no apunte las paradas en sus diálogos
  (`cuenta:paradas_hoy+1`), cada puerta distinta a la que Daniel llama cuenta como una parada (`paradaAlLlamar` en
  `cabana.json`; ponerlo a `false` cuando estén los diálogos). Para volver, E dos veces delante de la furgoneta.
- **Vuelta.** La escena del bosque arranca de nuevo, se salta el prólogo y deja a Daniel junto a la furgoneta, mirando
  al porche, con la luz de la hora. Diario, inventario, pilas y avisos se recuerdan entre escenas. La tarde empieza al
  entrar en la cabaña; de noche está encerrado (la puerta es la del hilo de integración). Si llegó con `noche_fuera`, la
  bandera se quita al encerrarse.
- **Sin Valdara en la compilación** (o con `BosqueJuego.CabanaSinViaje = true`, que pone la prueba automática del
  bosque) no se retiene nada: el día sigue en el cuartel como antes y solo quedan los eventos de la cabaña.

## 2. Cómo probarlo en Unity, paso a paso

1. Abrir el proyecto con Unity 6000.6.8f1 y esperar a que compile. Si hay errores en `Assets/Scripts/Cabana/`, son
   míos: el esbozo no era fiel (mandarme el mensaje).
2. `THE FOG → Bosque → 2. Construir escena del bosque` (la furgoneta tiene que llamarse «Coche» o «Furgoneta» y la
   estufa «oven_003»; si no, la consola avisa con `[Cabaña]`).
3. `THE FOG → Valdara → 1` para generar `Assets/Scenes/Valdara.unity`, y **añadir Valdara a Build Settings** (File →
   Build Profiles → escenas). Sin eso no hay viaje: la consola dice «la escena «Valdara» no está en la compilación».
4. Play en `Bosque.unity`. Jugar el prólogo hasta la tarjeta de Fred y pulsar E.
5. Jueves por la mañana: debe salir sola la hoja del informativo. Mirar la puerta, el generador y la estufa: cada uno
   con su rótulo («mirar el bidón», «mirar la estufa») y su carta. Salir al porche: carta del porche.
6. Ir a la furgoneta: «[E] subir a la furgoneta», E, «[E] arrancar · bajar a Valdara», E. Pantalla en negro con
   sonido; quizá un evento con opciones. Debe acabar en Valdara, junto a la furgoneta.
7. En Valdara: llamar a tres puertas distintas. La luz baja con cada una. A la tercera, la campana (texto que piensa
   Daniel) y, si toca, la carta «Una más». Elegir «A la furgoneta»: negro de vuelta.
8. De vuelta: Daniel junto a la furgoneta, misión «El cuartel · Entrar antes de que cierre la noche». Entrar: sigue la
   tarde y luego la noche del motor.
9. Repetir eligiendo «Una más» y esperar dos minutos en el pueblo: «Se ha hecho de noche…», misión «Volver a la
   furgoneta». A la vuelta, «El porche está a cuarenta pasos. De noche son más.»
10. Prueba automática del bosque (`THE FOG → Bosque → 4`): no baja al pueblo (pone `CabanaSinViaje`); debe seguir
    pasando como antes.
11. Escritorio (cualquier mañana, tarde o noche de los días): mirar la lata, la libreta, el sobre y la casete sobre el
    escritorio de la radio; leer una carta (sin imágenes, sale sobre papel; en el borrador se tienen que leer los
    tachados). Leer las tres de Sofía: aviso de entrada nueva en el diario. Echar el sobre a la estufa: desaparece.
    Poner la casete con el generador parado: la opción sale apagada.
12. Cosas de Daniel: petate (detrás de la puerta), cajón del escritorio, manual (librería), mochila, postal junto a la
    ventana, cartera y despertador (mesilla), tubo (encima de la cómoda), maleta (asomando bajo la cama). Cada una dice
    su frase. Abrir el diario (J): la última hoja es «Cosas que no cuento», con renglones rellenos por lo mirado.
    **Comprobar que cada punto queda donde debe y no dentro de otro mueble** (si queda dentro, el rayo coge el mueble):
    las posiciones están en `escritorio.json` (`local`, coordenadas de la cabaña) y se pueden corregir sin tocar código.
13. Sin Unity: `bash tools/cabana/comprobar.sh 300` (debe acabar en `TODO BIEN`).

## 3. Archivos tocados

Propios: `Assets/Scripts/Cabana/` (todo), `Assets/Resources/Cabana/` (`cabana.json`, `viaje.json`, `escritorio.json`), las 25 cartas de
`Assets/Resources/Cartas/` de los grupos B, C y E y `furgo_voz_solo.json`, `tools/cabana/`.

Compartidos, con el comentario `// Hilo cabaña:` y lo mínimo:

| Archivo | Cambio |
|---|---|
| `Assets/Scripts/Entorno/BosqueJuego.cs` | El rótulo y la E de lo que Daniel tiene delante pasan antes por `RotuloCabana` / `UsarCabana` |
| `Assets/Scripts/Entorno/BosqueJuegoFases.cs` | Una línea en el arranque: `ReanudarTrasViaje()` se salta el prólogo al volver del pueblo |
| `Assets/Scripts/Integracion/EnganchePartida.cs` | Una línea en `TomarSiguiente`: `CabanaRetiene(p)` retiene el paso del motor |
| `Assets/Tests/BosquePruebaDriver.cs` | Una línea: `BosqueJuego.CabanaSinViaje = true` (la prueba no baja al pueblo) |
| `tools/integracion/ComprobarUnity/Esbozos.cs` | Esbozos de Unity que faltaban |

Aviso: `tools/integracion/comprobar.sh` no compila en `main` (le falta `Assets/Scripts/Sonido/` en su `.csproj`); no es
de este hilo. `tools/cabana/ComprobarUnity` compila todo lo anterior más la prueba del bosque.

## 4. Sonidos que faltan

| Qué | Para qué | Notas |
|---|---|---|
| La campana de la iglesia tocada a mano, lenta, desigual; después postigos (8-12 s, mono, 3D) | `tarde_campana` en Valdara | Hoy solo sale el texto. Debería sonar desde el campanario (objeto «Campanario» de Valdara) |
| La voz de Sofía, seis segundos: «¿Está grabando ya? Vale. Daniel: esta es para…» y el soplido de cinta | La casete del escritorio | Necesita una persona. Va en `Assets/Resources/Audio/Cabana/cinta_sofia` (si existe, suena; si no, sale como texto) |
| Clic de radiocasete y soplido de cinta (bucle) | La casete | Se puede generar |

Los 70 sonidos que usa el viaje (`viaje.json`) existen todos.

## 5. Modelos que faltan

Comprobado contra `docs/asset-inventory.json` y `Assets/Models/Retro/`. No se ha colocado ninguno sustituto: donde
falta el modelo, el punto de interacción va sobre un mueble que ya existe (collider invisible, sin malla).

| Modelo | Tamaño aproximado | Dónde va | Para qué |
|---|---|---|---|
| Furgoneta Avia de época | 4,8 × 2 × 2,3 m | Junto a la cabaña (hoy hace de furgoneta el `Coche.fbx` del kit) y a la entrada de Valdara | Subir y bajar |
| Lata de galletas danesas, sin tapa | Ø 20 × 8 cm | Escritorio | Cartas 1, 3 y 4 y la foto |
| Libreta de campo abierta | 15 × 21 cm | Escritorio, bajo el flexo | Carta 2 |
| Sobre cerrado con sello | 16 × 11 cm, de pie | Apoyado en el flexo | Carta 5 |
| Flexo | 45 cm de alto | Escritorio | Donde se apoya el sobre |
| Casete con etiqueta escrita a mano | 10 × 6,5 × 1,2 cm | Junto al radiocasete | La cinta de Sofía |
| Radiocasete | 40 × 15 × 12 cm | Escritorio (hoy hay una radio antigua) | Poner la cinta |
| Foto de la feria | 9 × 13 cm | Dentro de la lata | — |
| Petate verde «TRANSMISIONES» | 70 × 35 cm | Detrás de la puerta, en el suelo | `d_mili` |
| Taco de 14 postales con goma | 15 × 10 × 3 cm | Cajón del escritorio | `d_postales`, `d_respira` |
| Manual del capataz con foto escolar | 22 × 15 × 3 cm | Librería | `d_juli` |
| Cartilla militar con giro postal | 15 × 10 cm | En la mochila | `d_padre` |
| Postal con chincheta | 15 × 10 cm | Pared, junto a la ventana | `d_madre` |
| Cartera | 11 × 9 cm | Mesilla | `d_puesto` |
| Tubo de cartón del título | 60 × Ø 7 cm | Encima de la cómoda (hace de armario) | `d_titulo` |
| Maleta a medio deshacer | 65 × 45 × 20 cm | Debajo de la cama, asomando | `d_titulo` |
| Despertador de cuerda | 12 × 12 cm | Mesilla (el modelo de la mesilla ya trae un reloj) | `d_noche`, `d_marcha` |

Imágenes 2D que faltan (`Assets/Resources/Retratos/`, 960 × 540): `carta_sofia_1`, `carta_daniel_2`, `carta_sofia_3`,
`carta_sofia_4`, `carta_daniel_5`, `sobre_sellado`, `casete`. Sin ellas, cada carta se lee sobre la hoja de papel.

## 6. Gramática nueva del motor

Las cartas usan la gramática del apartado 10 del guion maestro, que el hilo `caminos` añade al motor en otra rama. Aquí
el validador del motor aún no la conoce; `PuenteGramatica` la entiende con respaldo (contadores como banderas
`cta_<id>_<n>`, piezas como `sabe_<id>` + `verdad+1`, rasgos sacados de la semilla) y deja de usarse solo el día que el
motor la entienda.

| Gramática | Dónde |
|---|---|
| `pieza:p_torre` | `tarea_generador` («Bajar a mirar de dónde viene el zumbido») |
| `cuenta:<id>+1` / `cuenta:<id>>=N` | `c_apago_tele` (`tele_dia`), `c_mintio` y `c_callo` (`furgo_control*`), `c_paradas_tarde` (`tarde_ultima_parada`), `paradas_hoy` (reloj de Valdara) |
| `rasgo:caso_tele==…` | `tele_dia_resto` (ganado, desaparecido, nube) |
| `si(<condición>):<efecto>` | El escritorio (lo que solo cuenta la primera vez) |
| `testigo:` | No se usa |

Al fusionar con `caminos`: pasar `tools/cabana/comprobar.sh` y el validador del motor; si el motor lleva los contadores
de otra manera, `PuenteGramatica.Cuenta` le pregunta a él primero.

## 7. Cartas de Sofía y pasado de Daniel

Diseño en la rama `claude/guion` (`CARTAS_SOFIA.md`, `PASADO_DANIEL.md`). Datos en
`Assets/Resources/Cabana/escritorio.json`; código en `EscritorioCabana.cs` (parte de `BosqueJuego`), `HojaCabana.cs` y
`Nucleo/DatosEscritorio.cs`. Solo durante los días (después del prólogo, para no tocar su recorrido ni su prueba).

**Las cartas.** El texto de las cinco cartas y de la casete está copiado tal cual del guion (generado desde el
markdown: solo se han juntado los renglones que el markdown partía a 120 columnas). Lo tachado va entre `~~` y en
pantalla se escribe y se raya, así que se lee. Cada carta sale sobre su imagen 2D (`Resources/Retratos/<id>`) con la
transcripción al lado; si falta la imagen, sobre la hoja de papel del juego (`UI/papel`).

| Objeto | Dónde (punto sin malla) | Qué hace |
|---|---|---|
| Lata | Escritorio | Elegir carta 1, 3 o 4 (por su fecha), la foto de la feria o cerrarla. Leer pone `leyo_sofia_<n>`; la 4, `medida:animo-1` solo la primera vez (`si(!bandera:leyo_sofia_4):…`). Con las tres leídas, la línea «Tiene razón en casi todo. En el casi me he venido a vivir.» entra en el diario |
| Foto de la feria | Dentro de la lata | Las opciones de `alu_foto`: «Guardarla con la otra» (`dos_fotos`) · «Romperla» (`rompio_foto`) · «[Dejarla boca abajo]» (`foto_boca_abajo`). Guardada o rota, ya no está en la lata |
| Libreta | Escritorio | El borrador (carta 2): `leyo_borrador` |
| Sobre cerrado | Escritorio, al fondo | «Abrirlo y leerlo» (`abrio_carta5`, `animo+1`; luego se relee) · «Dejarlo donde está» (sigue ahí cada mañana) · «Echarlo a la estufa» (`carta_quemada`, `animo-1`; desaparece) |
| Casete | Junto a la radio | La etiqueta y «Poner la casete» (solo con corriente): `oyo_cinta`, `animo+1` la primera vez; la voz de Sofía si existe `Audio/Cabana/cinta_sofia`, y si no, su frase escrita |

La posdata (apartado 5) es de los hilos `animo` y `guardado-menu`: quedan puestas las banderas que lee
(`abrio_carta5`, `carta_quemada`, `leyo_sofia_*`, `oyo_cinta`…). Las opciones «¿Me echas esto en un buzón?» de D13 y
D14 son de `valdara-degrada`; deben comprobar `!bandera:carta_quemada`.

**El pasado de Daniel.** Los diez objetos del apartado 3, cada uno con su frase exacta (lo que dice Daniel, como
pensamiento) y, si es un papel, la hoja con lo que pone. Banderas: petate `d_mili` · postales `d_postales` y
`d_respira` (hoja con las de 1979 y 1986) · foto escolar en el manual `d_juli` · giro en la cartilla `d_padre` ·
postal de su madre `d_madre` y `d_padre` · finiquito en la cartera `d_puesto` · tubo del título `d_titulo` · maleta
`d_titulo` · despertador `d_noche`; mirado una vez, el mismo punto abre la tapa: billete `d_marcha`.
Frases sueltas de mis eventos: «He dejado un puesto una vez. Una.» (`tarea_generador`, «Aguantar hasta la noche»,
`d_puesto`) y «Mi madre dice que conduzco como él. No sé cómo conducía él.» (`furgo_voz` cuando va solo, la primera vez,
`d_padre`). Cada una sale una sola vez.

**«Cosas que no cuento».** Hoja al final del diario (se mantiene la última aunque entren entradas nuevas), con diez
renglones en blanco. Cuando se sabe un hecho, su renglón se rellena y la hoja queda como no leída. El guion no dice qué
frase va en cada renglón; he puesto una frase del propio guion para cada hecho (la del objeto o la frase suelta; para
`d_madre`, «Bajo tierra ya tuvimos bastante.», de la postal). **Pido al coordinador que lo revise.**

**Decisiones de sitio que el guion no fija** (para revisar): la cartilla militar va en la mochila; la cartera, en la
mesilla (ojo: `alu_foto` dice que Daniel la lleva encima); el título, encima de la cómoda que hace de ropero mientras
no haya armario; la maleta asoma por el lado del cuarto de la cama. Las dos hojas «que empiezan igual» bajo el
borrador no tienen texto en el guion: no se enseñan.

## 8. Lo que no he podido comprobar y lo que queda

- **Nada en Play.** Ni la luz de Valdara, ni que la furgoneta del bosque se encuentre por nombre, ni el cambio de escena
  con el motor viajando (`DontDestroyOnLoad`), ni la vuelta saltándose el prólogo.
- Las cartas del motor de la fase «día» no salen en Valdara (`cartasDelMotorEnPueblo` queda sin usar): las enseña la
  cabaña a la vuelta. Lo correcto es que las reparta el director del pueblo del hilo `valdara-degrada`.
- Valdara no tiene interfaz propia: `EstanciaValdara` pinta lo mínimo (misión, rótulo de la furgoneta, lo que piensa
  Daniel) y las cartas con la pantalla del hilo de integración.
- Textos de servicio nuevos que pido al coordinador que revise: «Todavía no.» (`furgo_aun_no`, la furgoneta antes de
  tiempo), los rótulos «[E] …» de los objetos, los títulos pequeños de las hojas («Postales», «Finiquito», «Coche de
  línea»…) y las opciones de la lata, que son las fechas de las cartas.
- Los puntos del escritorio y de las cosas de Daniel son cajas de colisión sin malla colocadas a ojo con las
  coordenadas del constructor: nadie las ha visto. Si una cae dentro de un mueble con su propia acción (la cama, la
  radio), el jugador no podrá mirarla.
