# Hilo «Valdara que se degrada» (`claude/valdara-degrada`)

Estado a 1/12/2026. Rama `claude/valdara-degrada`, sobre `main`. Sin PR todavía.

## Estado de verdad

| Qué | Escrito | Compilado | Probado en Unity |
|---|---|---|---|
| Núcleo del pueblo por día (censo, generador con semilla, canon, selector de enganches) | Sí | Sí, con .NET 8, y simulado: 500 partidas de mentira y 125 del motor real (3.125 pueblos), sin faltas de canon | **No** |
| Escena: `DirectorPueblo`, `AplicadorPueblo`, `EnganchesPueblo`, `PlantillasPueblo`, historial, menús del editor | Sí | Solo contra esbozos de UnityEngine (0 errores) | **No** |
| Diálogos y cartas del guion (lista abajo) | Ver tabla de textos | El comprobador de textos los pasa | **No** |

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

| Pieza | Estado |
|---|---|
| D10 `valdara_vecino` (Maruja y Eusebio) | Escrito |
| D09 `valdara_dispensario` | Pendiente |
| D12 `valdara_expediente` | Pendiente |
| D11 `valdara_acordonada` | Pendiente |
| D08 `valdara_tienda` | Pendiente |
| D07 `salcedo_ventanilla` | Pendiente |
| D13 `valdara_escuela` | Pendiente |
| D14 `matias_surtidor` | Pendiente |
| D15 `casa_abuelo` | Pendiente |
| Cartas `valdara_bar`, `valdara_bar_viernes`, `valdara_iglesia`, `valdara_iglesia_esquelas`, `valdara_bando`, `valdara_perro`, `valdara_cuerpo`, `valdara_trajes`, `valdara_casa_puesta`, `valdara_sobre` | Pendientes |

**Gramática nueva.** Los datos usan ya `pieza:`, `cuenta:`, `si(...)`, `rasgo:` y `testigo:` del hilo `caminos`
(rama `claude/caminos`, commit `810ac03`). El motor de `main` todavía no la entiende: hasta que se fusione `caminos`,
esos efectos no hacen nada y esas condiciones pueden no cumplirse. El comprobador de este hilo sí la conoce.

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
   bar, iglesia, bando, perro. Lo que no esté escrito se salta y se dice en la consola.
9. Con la demo entera (motor de partida en marcha), comprobar en el estado que `paradas_hoy` sube y que la cuarta
   parada pone `noche_fuera` (necesita la rama `caminos`).

## Archivos tocados

- `Assets/Scripts/Valdara/Degradacion/` (todo es de este hilo): `Nucleo/` (censo, generador, canon, selector, foto de
  la partida, datos), `DirectorPueblo.cs`, `AplicadorPueblo.cs`, `EnganchesPueblo.cs`, `PlantillasPueblo.cs`,
  `HistorialArchivo.cs`, `Editor/DegradacionEscena.cs`.
- `Assets/Resources/Valdara/degradacion.json`.
- `Assets/Resources/Dialogos/valdara_vecino.json` (y los que se vayan escribiendo).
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

## Lo que pido al coordinador

- La casa del abuelo: el guion la pone en «la calle de la Fuente», que el trazado no tiene. Está colocada a mitad de la
  calle oeste (propuesta). ¿Es la misma que la «casa de la radio» del constructor?
