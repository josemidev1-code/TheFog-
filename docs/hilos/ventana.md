# Hilo ventana — el mundo de fuera, por horas

Coordinador, 2/12/2026. Encargo de Josemi: muchos eventos en la ventana, aleatorios, que vayan por horas; que lo que
aparece no desaparezca «por la cara» al cerrar y volver a mirar; nada de infectados antes de la explosión, solo
naturaleza; después señales, restos (el jabalí destripado) y presencias (el infectado mirando de noche, con susto);
Daniel comenta siempre lo que ve; a menudo no pasa nada; de noche, siempre con niebla.

## Qué hay

**Un mundo con reloj** (`Assets/Scripts/Vistas/Nucleo/MundoVentana.cs`, núcleo puro, sin UnityEngine):

- Cada hora de juego se tira una vez, con la semilla y la hora (sin gastar tiradas del motor), si empieza un suceso:
  cuál, en qué sitio libre del claro, a qué minuto y cuánto dura. Se simulan también las horas en que Daniel no miraba
  (hasta 18 hacia atrás): lo que pasó mientras estaba en el pueblo puede seguir ahí cuando vuelve.
- Lo que aparece se queda su duración en horas de juego y **cambia por etapas**. El jabalí destripado dura de 40 a 70 h:
  abierto → con cuervos (5 h) → hinchado (20 h) → huesos (38 h) → y al irse deja un surco hacia la linde.
- Cerrar y volver a abrir la ventana no cambia nada: solo cambia lo que el reloj ha hecho pasar.
- Algunas presencias pueden **empezar justo al mirar** (el que está al otro lado del cristal, unos ojos, dos golpes en el
  cristal). Después se quedan su rato: si vuelves a mirar, sigue ahí.
- **Ver no es estar.** La niebla acorta lo que se ve (500, 120, 45, 25, 12 y 6 metros según el nivel); de noche, solo
  hasta donde llega la bombilla del porche (12 m), o casi nada sin ella (5 m). Lo que brilla (ojos, una linterna, la
  lámpara de carburo, una luz en el monte) se ve más lejos. Daniel solo comenta lo que ve, y solo nota que algo
  «ya no está» si ese sitio se ve ahora.
- **De noche, por la ventana, siempre hay niebla** (al menos nivel 2), como pidió Josemi.
- Fases: 0 naturaleza (prólogo y jueves), 1 señales (viernes), 2 restos (sábado; viernes con niebla 3+),
  3 presencias (sábado de noche, domingo; viernes de noche con niebla 4+). La prueba comprueba que en la fase 0 no
  sale nunca nada de las otras.
- Daniel **siempre** dice una línea, por este orden: lo nuevo (lo más importante si hay varias cosas; un susto manda),
  lo que ha cambiado de etapa, lo que se ha ido, lo que sigue (no siempre: a veces una línea de ambiente), un recuerdo
  («el corzo de ayer no ha vuelto»), o lo vacío. Ninguna línea se repite en una partida mientras queden otras.
  Las líneas que nombran un sitio («junto al pozo», «en el árbol seco») solo valen cuando la cosa está ahí.
- Memoria: en los **contadores de la partida** (se guardan y cargan con ella). En el prólogo, sin motor, una memoria
  propia que pasa a la partida en cuanto hay motor. Al ver algo por primera vez se enciende la bandera `vv_<id>`, para
  que cartas y diálogos puedan acordarse (por ejemplo, `bandera:vv_jabali_destripado`).

**Los eventos** (`Assets/Resources/Vistas/mundo_ventana.json`, generado por `tools/ventana/mundo_ventana.py`):
97 sucesos y 542 líneas de Daniel.

- Naturaleza (37): corzo en la linde, junto a la furgoneta, corza con cría, jabalíes hozando (y el claro levantado
  después), jabalina con rayones, zorro, ojos de zorro en la luz, tejón, liebre, lobo en la loma (una vez), búho y
  cárabo, cuervos, urracas, pito real, petirrojo en el alféizar, ratonera, vaca de los Arias, caballo suelto, perro de
  caza perdido, cazadores, polilla, araña del marco, sapo, erizo, garduña, murciélago, toperas, arrendajo, mirlo,
  grajillas en el tendido, niebla bajando por las lomas, humo de la mina (el jueves), helicóptero, la bandada que huye,
  escarcha, la baliza de la torre, el arco blanco de niebla.
- Señales (24): corzos huyendo, corzos quietos mirando la mina, pájaros muertos (y en fila hacia la mina), jabalíes que
  ya no huyen, perro con la cadena arrancada, gallina de Valdara, huellas descalzas, bota, chaqueta de mina colgada,
  tapa del pozo movida, marcas en el árbol seco, moho en las cajas, charco verde, luz en la mina, linternas en el ramal,
  Land Rover de la Guardia Civil, hombre con traje NBQ (deja un banderín), cinta de balizar, un hombre que sube sin mirar
  la casa, cuervo comiendo algo con tela, niebla rastrera, faros parados, una sábana en la rama.
- Restos (20): el jabalí destripado (con sus etapas y el surco), corzo comido, el perro de caza muerto (solo si lo
  viste vivo), plumas de la gallina (solo si la viste), sangre en el pozo, zapatilla de niño, abrigo de mujer, bulto en
  plástico, zorro muerto (solo si lo viste vivo), el carro movido, moho en el poste, huellas debajo de la ventana, vaho
  por fuera del cristal, arañazos en el marco, mano de barro en el cristal, velas en el ramal, cuervos callados mirando la
  casa.
- Presencias (16): el que mira desde el otro lado del cristal (susto), la silueta de la linde (que a veces aparece luego
  en mitad del claro), los que suben al monte en fila, el asomado al pozo, lo que cruza a cuatro patas (susto), la mujer
  del árbol seco que mece nada, el sentado en el carro, la fila de la linde, la lámpara de carburo, ojos a la altura de
  los de un hombre, alguien con la manta que Daniel dio (si la manta acabó en un infectado), el niño de la zapatilla
  (solo si viste la zapatilla), los dos golpes en el cristal (susto), alguien dentro de la furgoneta, soldados tendiendo
  una cinta.

**Qué da la prueba** (300 partidas del miércoles por la noche al domingo, unas 60 miradas cada una):

| Fase | Miradas con algo fuera |
|---|---|
| 0 · naturaleza | 38 % (lo demás, vacío) |
| 1 · señales | 70 % |
| 2 · restos | 88 % (los restos se quedan días: así se ve cómo se va todo a la mierda) |
| 3 · presencias | 88 % |

Unos 0,8 sustos por partida, siempre de noche y desde el sábado. Líneas repetidas en una misma partida: 0,1 %.
Ninguna cosa desaparece sin que le toque irse (6199 pares de miradas seguidas comprobados). Guardar y cargar a mitad da
exactamente lo mismo. 94 de los 97 sucesos salen alguna vez; los que no, son rarísimos a propósito (el arco de niebla,
el niño).

## Cómo encaja con lo que ya había

- `EngancheVistas.MirarPorLaVentana` llama al mundo antes de componer la ventana. La línea del mundo manda, salvo que
  una línea del guion de `ventana.json` pese más **y** no sea la que Daniel acaba de decir (así las capas de historia,
  como la manta en el sendero o el soldado de la torre, siguen saliendo, pero no se repiten mirada tras mirada).
- «Alguien», la figura antigua de `ventana.json`, ya no sale con el mundo de la ventana (su condición pide
  `!contexto:mundo_ventana`): las presencias son ahora del mundo.
- La capa de animales del hilo fauna (siluetas 3D puestas en la foto) no se pone en la ventana si está el mundo: los
  animales de la ventana salen de él. En el bosque, al pasear, fauna sigue igual.
- El susto suena con el golpe de la vista (`Audio/Sustos/golpe_1`, `golpe_2`, `Audio/Inquietante/Puertas/golpe_doble_1`),
  con el hueco de silencio del director antes.
- `ContextoJuego` marca el prólogo (`contexto:prologo`), traído del hilo ventana que se paró.

## Las imágenes (pendiente: Josemi decide cómo se hacen)

Cada cosa visible es una **pieza** pintada en un **sitio**. Capa: `Resources/Retratos/vm_<pieza>_<sitio>` (960 × 540,
PNG con transparencia), con variante `_noche` opcional. Mientras no exista una pieza, simplemente no se pinta (Daniel
la comenta igual). `tools/ventana/piezas_ventana.json` lista las **104 piezas** (176 combinaciones con su sitio), si
salen de día, de noche y si brillan. Los sitios, su distancia y su posición en la imagen salen del mapa real
(`tools/ventana/composicion_ventana.json`, de `composicion.py`): el árbol seco de la izquierda a 11 m, el pozo a la
derecha, el primer poste del tendido, la linde, el ramal de la torre, las lomas y la torre al fondo. Con eso, si Daniel
sale y ve un árbol delante de la ventana, ese árbol está en la imagen.

## Archivos

- Nuevos: `Assets/Scripts/Vistas/Nucleo/MundoVentana.cs`, `Assets/Resources/Vistas/mundo_ventana.json`,
  `tools/ventana/mundo_ventana.py`, `tools/ventana/piezas_ventana.json`, `tools/ventana/composicion.py`,
  `tools/ventana/composicion_ventana.json`, `tools/vistas/PruebaVistas/MundoVentana.cs`, este informe.
- Cambiados: `Assets/Scripts/Vistas/EngancheVistas.cs` (la mirada), `EngancheVistas2.cs` (fauna fuera de la foto si hay
  mundo), `CargadorVistas.cs`, `ContextoJuego.cs` (prólogo), `Assets/Resources/Vistas/ventana.json` (la figura antigua),
  `tools/valdara_degrada/ComprobarUnity/Externos.cs` (esbozo de `Mezcla`, para que vuelva a compilar).

## Cómo probarlo en Unity

1. Abrir `Bosque.unity` y darle a Play. En el prólogo, mirar por la ventana varias veces seguidas: de noche, siempre
   niebla; casi siempre nada, y Daniel dice algo distinto cada vez.
2. En la consola, cada mirada deja `[Vistas] Ventana (…) · mundo: fase N · <lo que hay> · <tipo> «línea»`. Lo que
   aparece lleva `*` la primera vez.
3. Mirar, cerrar y volver a mirar enseguida: lo que había sigue (en el registro, el mismo `suceso@sitio`).
4. Avanzar días (o cargar una partida del sábado) y mirar de noche con la bombilla del porche encendida: tarde o
   temprano, alguien al otro lado del cristal, con hueco de silencio y golpe.
5. Guardar con algo fuera (por ejemplo, el jabalí), salir, cargar y mirar: sigue ahí, en la misma etapa o en la siguiente
   si ha pasado el tiempo.

Sin Unity: `bash tools/vistas/comprobar.sh 300` (compila y juega las 300 partidas). `VM_TRAZA=1` enseña una partida
mirada a mirada; `VM_DEPURAR=1`, lo que más se ve en las fases 2 y 3.

## Lo que no está comprobado

- **Código escrito y compilado contra esbozos de Unity. No está probado en Play.**
- Sin imágenes, la ventana sigue siendo la foto real de la escena: se oyen y se leen las cosas, pero no se ven.
- La hora del reloj en los días sale de `HoraTexto()`; si una fase empieza a una hora rara, las franjas del mundo (que
  van por el reloj) y la fase del motor pueden no coincidir del todo.
- Los textos los he escrito yo como coordinador; Josemi y el equipo deben leerlos (sobre todo los de las fases 2 y 3).
- El comprobador de integración sigue dando «errores de datos» por los rasgos de `_memoria.json`, que no lee (límite
  suyo, no del juego). Con las cartas nuevas el número ha subido a 297; ninguno viene de la ventana.

## 2/12/2026 (tarde) · Imágenes con ChatGPT, ventana pegada a la pared

- **Prompts.** `tools/ventana/prompts_ventana.py` escribe `tools/ventana/prompts_ventana.md` (113 prompts, uno por pieza y
  sitio propio), a partir de `piezas_ventana.json`. Están también, listos para copiar, en el documento
  «THE FOG — Prompts de la ventana para ChatGPT», junto con las 3 bases y las 14 imágenes de la tele. Cada pieza se pide
  editando la base, en su sitio más cercano; yo la recorto comparándola con la base y la llevo a los demás sitios.
- **Foto base.** Menú `THE FOG → Ventana → Foto base para pintar` (`Assets/Editor/Vistas/FotoBaseVentana.cs`): la misma
  cámara que la ventana del juego, a 1920 × 1080, con y sin niebla, en `tools/ventana/base/`.
- **Pendiente de comprobar con la foto:** según la proyección del mapa, el carro y las cajas quedan fuera del encuadre.
  Si es así, los sucesos que los nombran (urracas en el carro, el carro movido, el sentado en el carro, la garduña y el
  moho de las cajas) se mueven de sitio o se quitan.
- **La ventana, pegada a la pared.** `BosqueAsentamiento.PegarALaPared`: después de colocar y escalar el modelo de la
  ventana, se mide en su malla hasta dónde llega por detrás y se lanzan rayos hacia la pared justo por fuera del marco
  (por el centro pasarían por el hueco del cristal); el modelo se desplaza hasta tocar los troncos (como mucho 0,6 m).
  Hace falta reconstruir el bosque (`THE FOG → Bosque → 2`). Escrito, no compilado (el editor no entra en los
  comprobadores) ni probado.

## 3/12/2026 · Ecos y ventana tapiada

- `MundoVentana`: lista `ecos` (líneas con la bandera de una decisión en sus condiciones; salen con `probEco` cuando no hay
  nada nuevo fuera, después de «lo que se fue» y antes de «lo que sigue»), y ventana tapiada (`condicionesTapiada`,
  `condicionesMedia`, `sitiosTapadosMedia`, `tapiada`). Tapiada: el mundo sigue corriendo pero no se ve nada; a medias,
  lo que está a ras de suelo queda oculto y no se nota si se va. `MiradaVentana.media` → capa `ventana_tablas_media`;
  tipo `tapiada` → solo la capa `ventana_tablas`.
- Prueba: activa al azar banderas de ecos y, en el 10 % de las partidas, la ventana tapiada entera o a medias.
