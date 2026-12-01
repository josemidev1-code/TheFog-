# Hilo «Valdara que se degrada» (`claude/valdara-degrada`)

Estado a 1/12/2026 (tarde). Rama `claude/valdara-degrada`, sobre `main`. Sin PR todavía.

## Estado de verdad

| Qué | Escrito | Compilado | Probado en Unity |
|---|---|---|---|
| Núcleo del pueblo por día (censo, generador con semilla, canon, selector de enganches) | Sí | Sí, con .NET 8, y simulado: 500 partidas de mentira y 125 del motor real (3.125 pueblos), sin faltas de canon | **No** |
| Escena: `DirectorPueblo`, `AplicadorPueblo`, `EnganchesPueblo`, `PlantillasPueblo`, historial, menús del editor | Sí | Solo contra esbozos de UnityEngine (0 errores) | **No** |
| Diálogos (9) y cartas (10) del guion | Sí, todos | Pasan el comprobador del hilo y el validador y el simulador de `caminos` (0 errores) | **No** |

Nada de este hilo se ha visto en Play. Aquí no hay Unity.

## Qué hace

Valdara cambia de un día a otro según la partida: casas que se cierran, persianas que bajan, cuerpos, hombres de
Vértice con monos blancos, el cordón de la calle sur que avanza y el ejército el sábado. Todo sale de
`Assets/Resources/Valdara/degradacion.json` y de la semilla de la partida, y lo caído se queda caído (el sábado no
reabre lo que el viernes cerró).

Cada sitio con algo (18) tiene una versión por día. Al llamar a su puerta o acercarse a su punto de parada,
`EnganchesPueblo` elige con el estado de ese momento el diálogo (`Resources/Dialogos/`) o la carta
(`Resources/Cartas/`) que toca y lo lanza.

### Las paradas

La regla de las tres paradas (aprobada) se cobra **dentro de cada diálogo y cada carta** con `cuenta:paradas_hoy+1`,
en el nodo o la opción que cuesta tiempo. Así cuenta igual los lance quien los lance. Los enganches de este hilo en
`degradacion.json` van con `paradas: 0` para no cobrarla dos veces (el comprobador lo vigila). La cuarta parada pone
`noche_fuera` (lo hace el motor del hilo `caminos`).

| Escena | Paradas |
|---|---|
| D07 `salcedo_ventanilla`, D08 `valdara_tienda`, D09 `valdara_dispensario`, D14 `matias_surtidor` | 1 |
| D10 `valdara_vecino` | 1 el viernes y en la puerta entornada del sábado; mirar el precinto, 0 |
| D11 `valdara_acordonada` | 0 si se obedece; 1 si se rodea por los corrales o si se identifica y baja a ver la calle |
| D12 `valdara_expediente` | 1 entrar; +1 copiar los nombres a mano |
| D13 `valdara_escuela` | 1; sacar a Pilar cuesta 2 en total |
| D15 `casa_abuelo` | 2 |
| Cartas del grupo D | Solo las que la ficha marca: entrar en el bar, quedarse con el cuerpo, avisar a Salcedo |

### Las imágenes

Decisión de Josemi: los diálogos ocurren sobre una imagen 2D estática. Cada diálogo lleva `"imagen": "<id>"` (ids de
`docs/coordinacion/guion/IMAGENES.md`, rama `claude/guion`) y los nodos que cambian de plano llevan el suyo. No hay
siluetas ni modelos de personas para los diálogos. `JsonUtility` ignora los campos que no conoce, así que
`DialogoDatos` no se ha tocado: el campo está en los datos y lo pintará el hilo `dialogos-2`.

## Textos del guion

Todos escritos a partir de su ficha de `DIALOGOS.md` / `EVENTOS.md` (rama `claude/guion`), con las frases entre
comillas de la ficha tal cual, y las opciones de `CARTAS_SOFIA.md` y `PASADO_DANIEL.md` (apartado 5) que tocan a estos
personajes. Estado: `escrito` (falta que el coordinador los dé por `revisado`). Cada JSON lleva en `_nota` lo que lee,
lo que escribe y lo que es interpretación de este hilo.

| Pieza | Imagen | Qué tiene |
|---|---|---|
| D10 `valdara_vecino` | `puerta_maruja` y variantes | Cuatro aperturas, la leña por la gatera, Eusebio tras la alcoba (con «Danielito» por rasgo de semilla), ecos del sábado |
| D09 `valdara_dispensario` | `dispensario_biombo`, `_cerca` | Tres temas, uno por visita (consulta, gasolina, Manuel); «Mi padre era barrenero» con `d_padre`; infectada: receta frío |
| D12 `valdara_expediente` | `expediente`, `_firma` | Llave de Salcedo, ventana del corral, carpeta del montón el sábado (⏱); llevárselo, copiar, dejar, enseñárselo a Salcedo |
| D11 `valdara_acordonada` | `cordon_j12`, `cordon_v13`, `cordon_s14`, `corrales` | Una versión por día; rodear da `p_niebla`; «¿Lo mío?» da `p_torre`; el recado al turno de noche el sábado |
| D08 `valdara_tienda` | `tienda_remedios`, `_cerrada`, `_infectada` | Cinco aperturas, «señora Remedios» y el duro de regaliz (`d_marcha`), trato, galletas, Anselmo y la copia, el sobre, los conejos del 84; la tienda con las llaves; infectada |
| D07 `salcedo_ventanilla` | `ventanilla_salcedo` | Cuatro aperturas, «En transmisiones. Catorce meses.» con `d_mili`, `p_elegido`, la lista del turno, la llave del archivo |
| D13 `valdara_escuela` | `parada_pilar`, `_escuela`, `_infectada`, `cuadernos` | Jueves de usted, viernes de tú, sábado con control; «Yo nací aquí»; los cuadernos; «¿Me echas esto en un buzón?»; infectada |
| D14 `matias_surtidor` | `surtidor_matias`, `_infectado` | Aperturas, las dos palancas, el papel firmado, el olor de la siete; medio bidón, subir con Fred, León con el buzón; infectado |
| D15 `casa_abuelo` | `casa_abuelo_puerta`, `_cocina`, `_sotano`, `_carta` | Solo, con Fred o con Elena; puerta, cocina, sótano (una cosa o dos), carta, fragmento; ⏱ con prisa |
| Cartas `valdara_bar`, `valdara_bar_viernes`, `valdara_iglesia`, `valdara_iglesia_esquelas`, `valdara_bando`, `valdara_perro`, `valdara_cuerpo`, `valdara_trajes`, `valdara_casa_puesta`, `valdara_sobre` | `bar_velas`, `bar_sillas`, `esquelas`, `cuerpo_portal`, `trajes` (las demás no tienen imagen en `IMAGENES.md`) | Las filas del grupo D, una carta por versión del sitio |

**Gramática nueva.** Los datos usan ya `pieza:`, `cuenta:`, `si(...)`, `a|b`, `rasgo:` y las variantes de opción del
hilo `caminos` (rama `claude/caminos`, commit `810ac03`). No hay en esa rama un `docs/hilos/caminos.md`: la gramática se
ha sacado de su commit y de su código. El motor de `main` todavía no la entiende: hasta que se fusione `caminos`, esos
efectos no hacen nada, esas condiciones pueden fallar y el validador de `main` dará avisos en estas cartas. Comprobado
contra `caminos` sin tocar esa rama (copia en `/tmp`): su validador y su simulador cargan las 45 cartas con 0 errores y
leen 663 condiciones y efectos de los demás datos (diálogos incluidos) con 0 no válidos.

**Sin motor (Valdara suelta).** Las condiciones que no son `bandera:` ni `contexto:` se dan por cumplidas en líneas y
opciones (así lo hace `DialogoReproductor`). Por eso las versiones «infectado» llevan `!contexto:sin_motor`: si no,
saldrían siempre al probar la escena suelta.

## Integración pendiente (lo tiene que hacer otro hilo o quien fusione)

1. **`EnganchesPueblo.LanzarCarta` y la carta efectiva.** Con `caminos` fusionado, debe enseñar y resolver
   `motor.Baraja.Efectiva(c)` en vez de la carta tal cual; si no, no se ven las variantes de opción (quién es el
   muerto en `valdara_cuerpo`, el caso de la tele en `valdara_bar`, la matrícula en `valdara_trajes`). No se ha
   cambiado aquí porque `main` no tiene ese método y no compilaría.
2. **La puerta del motor** tiene que leer banderas que dejan estos diálogos: `pilar_espera` (Pilar llama esa noche),
   `matias_subio` (Matías llama con noticias), `fiado_remedios` (Remedios viene a cobrar), `enfermos_arriba` (suben dos
   enfermos al cuartel con estado de semilla), `cogio_pilas_casa` («Han entrado en mi casa»), `perro_suelto` y la
   comida del perro.
3. **`testigo:t_cuaderno`** se pone «cuando lo abra en la cabaña»: le toca a `cabana-furgoneta`, no a D15.
4. **Imagen.** El campo `imagen` está en los datos (diálogo y nodos; también en las cartas). `JsonUtility` lo ignora,
   así que no ha hecho falta tocar `DialogoDatos`. Lo pintará `dialogos-2`.

## Cómo probarlo en Unity, paso a paso

1. Abrir el proyecto y esperar a que compile. La consola no debe tener errores (estos scripts no han pasado nunca por
   el editor).
2. `THE FOG → Valdara → 1. Construir escena de Valdara`. Al final llama a `3. Preparar la degradación`, que crea
   «VALDARA DEGRADACION» con el director, los enganches y las plantillas.
3. `THE FOG → Valdara → 5. Comprobar la degradación`: lista OK / FALTA en la consola. Lo que falte de modelos es
   normal (lista abajo).
4. `THE FOG → Valdara → 4. Pueblo por días`: ventana para ver cualquier día y semilla sin jugar. Mirar jueves,
   viernes y sábado con dos o tres semillas.
5. Play con `Assets/Scenes/Valdara.unity` abierta (sin motor de partida). En el inspector de «VALDARA DEGRADACION»,
   poner `diaDePrueba` y `banderasDePrueba`. F6 / F7 cambian de día y F8 de semilla.
6. Ir a la calle Real y llamar a la puerta del vecino el viernes (día 2): debe salir D10 sobre la tarjeta oscura (la
   imagen aún no se pinta) y la consola debe decir «Sitio vecino … → dialogo valdara_vecino».
7. Probar el sábado (día 3) con `banderasDePrueba` = `lena_maruja` (puerta entornada y cartilla) y con
   `eusebio_delatado` (precintada).
8. Acercarse a cada punto de parada (rótulo en pantalla) y pulsar E: tienda, dispensario, ventanilla, archivo, cordón,
   bar, iglesia, bando, perro, gasolinera, parada del coche de línea, escuela. Cada uno debe lanzar su diálogo o su
   carta (la consola lo dice). Probar el sábado (día 3) la casa del abuelo con `banderasDePrueba` vacío y con
   `trato_vertice` (el sótano con tiempo).
9. Ojo: sin motor, `banderasDePrueba` decide qué versión de cada sitio sale (precintada, entornada, tienda con llaves…),
   pero dentro de la conversación solo cuentan las banderas que pone ella misma, y las medidas se dan por cumplidas.
   Las aperturas que dependen de recuerdos (`remedios_fuera`, `fred_dentro_d1`, `tiene_expediente`…) solo se pueden
   ver con el motor de partida (la demo entera, o `ServicioPartida` con una partida cargada).
10. Con la demo entera (motor de partida en marcha), comprobar en el estado que `paradas_hoy` sube y que la cuarta
   parada pone `noche_fuera` (necesita la rama `caminos`).

## Archivos tocados

- `Assets/Scripts/Valdara/Degradacion/` (todo es de este hilo): `Nucleo/` (censo, generador, canon, selector, foto de
  la partida, datos), `DirectorPueblo.cs`, `AplicadorPueblo.cs`, `EnganchesPueblo.cs`, `PlantillasPueblo.cs`,
  `HistorialArchivo.cs`, `Editor/DegradacionEscena.cs`.
- `Assets/Resources/Valdara/degradacion.json`.
- `Assets/Resources/Dialogos/`: `valdara_vecino`, `valdara_dispensario`, `valdara_expediente`, `valdara_acordonada`,
  `valdara_tienda`, `salcedo_ventanilla`, `valdara_escuela`, `matias_surtidor`, `casa_abuelo` (`.json`).
- `Assets/Resources/Cartas/valdara_*.json` (10 cartas).
- `Assets/Editor/Valdara/ValdaraBuilder.cs`: una línea marcada, que llama a «Preparar la degradación».
- `tools/valdara_degrada/`: `PruebaPueblos` (pueblos fuera de Unity), `ComprobarUnity` (esbozos), `comprobar_textos.py`,
  `comprobar.sh`.

Comprobar todo sin Unity: `bash tools/valdara_degrada/comprobar.sh` (debe acabar en `TODO BIEN`).

## Objetos de escena que faltan

No se sustituye nada: sin el modelo, el sitio queda como «sitio pendiente» y la escena funciona igual. La lista
completa está en `degradacion.json` (`modelos`).

**Prioridad 1**

| Modelo | Tamaño | Para qué |
|---|---|---|
| Bulto bajo una manta de cuadros, con una mano fuera | 1,8 × 0,6 × 0,3 m | El primer muerto (`valdara_cuerpo`) |
| Furgoneta blanca sin rótulo, puerta de atrás abierta (Ebro o Avia) | 4,8 × 1,9 × 2,2 m | Monos blancos, archivo del sábado, calle del abuelo |
| Land Rover Santana corto, de empresa | 3,9 × 1,7 × 1,95 m | El corte de la calle sur (D11) |
| Cinta de balizar entre dos caballetes | 6,4 × 1 m | El cordón desde el viernes |
| Precinto de puerta: cinta en aspa y papel con sello | 1,0 × 2,1 m | Casas precintadas |
| Persiana de lamas de madera, bajada y a medio bajar | 0,9 × 1,1 m | «Puertas cerradas» |
| Brasero de picón | Ø 0,5 m | La casa de Maruja y lo que sacan los monos blancos |

**Prioridad 2:** valla militar, camión militar con lona, colchón de lana, perro sentado, argolla con cadena y collar,
cruz de tiza (calcomanía), bando y esquela (texturas), nota de puerta, surtidor de manivela, Montesa, legajos, poste de
parada del coche de línea.

**Prioridad 3:** jaula con canario, vela en palmatoria, maleta de cartón, cuadernos, cadena con candado, sobre bajo el
limpiaparabrisas, partículas de moscas.

## Lo que no se ha podido comprobar

- Nada se ha visto en Play: colocaciones, puertas, rótulos, que los diálogos se lancen, la imagen.
- La gramática nueva del motor depende de fusionar `claude/caminos`.
- Las imágenes 2D no existen todavía; el diálogo sale sobre la tarjeta oscura.
- Nadie ha leído los textos en voz alta en contexto, con el ritmo de la pantalla de diálogo.

## Lo que pido al coordinador

Interpretaciones que he tenido que hacer (están también en el `_nota` de cada JSON):

- D09: con el expediente en la mano, el tema de Manuel se adelanta a la gasolina (si no, el expediente del viernes no
  llega nunca a la mesa de Elena el mismo día).
- D07: la pregunta por el coche de línea (`pregunto_linea`, que lee D13) la pongo en la ventanilla; la ficha D13 la da
  por hecha sin decir dónde.
- D11: identificarse cobra la parada (baja a ver la calle); preguntar y aceptar el mensaje, no. El texto del recado
  del sábado («el relevo está pedido; que aguanten en la dos») es mío y lo contesta D18.
- D12: «si le ven» por la ventana = `pueblo` <= 0; «si le pillan» el sábado = niebla 1 o menos. «Al atardecer» no se
  puede medir: la ventana cobra su parada como cualquier otra.
- D13: «sacarla cuesta dos paradas» = dos en total con la visita.
- D08: cantidades de «llevarse lo que quiera» (comida +3, pilas +2) y de la venta «al doble».
- D15: el texto de la carta del abuelo después de su primera frase.
- `valdara_iglesia_esquelas`: Fred se llama «Alfredo» en la esquela.
- `valdara_trajes`: «si alguien mira» = siempre (una cortina enfrente).
- Las aperturas sin recuerdo que la ficha no da (D11 viernes y sábado, D13 jueves sin `pregunto_linea`).

Y además:

- La casa del abuelo: el guion la pone en «la calle de la Fuente», que el trazado no tiene. Está colocada a mitad de la
  calle oeste (propuesta). ¿Es la misma que la «casa de la radio» del constructor?
