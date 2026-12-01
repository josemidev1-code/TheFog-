# Entorno de Daniel — diario de construcción

Escena: `Assets/Scenes/TorreDaniel.unity`. Objetivo: la torre de vigilancia, la casa de Daniel y el monte que las rodea, apartados del pueblo, **todo con modelos de Tripo** y la estética común ([../retro/README.md](../retro/README.md)): España rural de finales de los 80, realista, gastado, desaturado, nada de cartoon.

Las entradas van de la más reciente a la más antigua.

## 27/11/2026 (tarde) — Interfaz según la guía (lo que cabe sin sistemas nuevos) y dos muebles

Misma sesión. Referencia: la guía de interfaces de Josemi (páginas 2, 5, 6, 8 y 12).

**Implementado**

- **Reloj ámbar arriba a la derecha** (`DibujaReloj`); la hora ya no va bajo la brújula. La pista pasajera («Nueva
  entrada en el diario [J]») baja a debajo del reloj.
- **La tecla E en un recuadro, junto al objeto** (`DibujaAviso`): `BosqueJuego` le dice a la interfaz dónde queda en
  pantalla el borde derecho del objeto que se ofrece usar (`avisoPunto`, en coordenadas de vista, porque la cámara
  pinta en una textura) y el rótulo va al lado con mayúscula inicial («Coger la linterna»). Si el objeto no cabe en
  pantalla, en el centro, donde iba antes. `ui.aviso` no cambia: la prueba lo sigue comparando.
- **Contorno blanco del objeto que se mira** (`Resources/Shaders/Contorno.shader` y `SenalarLoQueMira` en
  `BosqueJuegoMundo.cs`): de cada malla del objeto cuelga una copia que crece desde el centro lo mismo por cada lado y
  enseña solo las caras de dentro, así que asoma alrededor de la silueta. No usa normales (vale para cantos vivos) y
  su grosor depende de la distancia. No se pone en mallas fundidas en lotes estáticos.
- **Pausa** (Esc sin ninguna pantalla abierta): para el tiempo y el sonido, niebla desde las esquinas, «PAUSA» en
  serif cursiva y dos opciones, **Reanudar** y **Salir del juego**. «Opciones» y «Volver al menú principal» de la guía
  no están: en el bosque no hay opciones ni menú principal. **Confirmación de salida**: «¿Salir del juego?», con
  Cancelar marcado al abrir; Esc vuelve. En la tarjeta final, Esc o Q abren esa misma pregunta (antes la Q cerraba el
  juego sin preguntar). Código: `BosqueJuego.AbrirPausa/ActualizarPausa`, `BosqueInterfaz.Pausa/DibujaPausa`.
- **Lectura de notas:** la hoja mecanografiada a la izquierda, algo ladeada; a la derecha, sobre niebla, el mismo
  texto en letra clara que baja de tamaño hasta que cabe. Pie: «[ESC] dejar de leer» (la E también cierra).
- **Muebles** con modelos que ya estaban en el proyecto, los dos contra la pared de la ventana: el aparador de Poly
  Haven (`painted_wooden_cabinet`) entre la mesa y el radiador, y la cómoda del pack del bosque (`Prop_drawer_01`)
  entre la mesa y la mesilla. Llevan colisión. La cómoda hace de ropero hasta que exista el armario pedido.
- **Lista de modelos que hay que pedirle a Josemi:** [MODELOS_PEDIDOS.md](MODELOS_PEDIDOS.md), con el formato de fichas
  de `/asset-spec`: tablet de cámaras, señal del camino de Valdara y manta (para lo hecho hoy), armario y butaca, y
  cinco más en corto.

**Probado**

- `bash tools/compilar_sin_unity.sh`: COMPILA.
- Unity sin ventana: los dos sombreadores se importan sin errores; escena reconstruida y menú 3 con «RESULTADO: todo lo
  necesario está» (línea nueva: `Shaders/Contorno`).
- Fotos del editor de los dos muebles (`BosqueInforme.Capturas`): contra la pared, el aparador con el frente hacia la
  habitación, sin pisar la mesa, las sillas ni el radiador. De la cómoda no se distingue qué cara es el frente.

**Sin probar**

- **Nada de la interfaz nueva se ha visto en Play**: ni el contorno (el sombreador compila, pero no se sabe cómo
  queda), ni dónde cae la tecla junto a cada objeto, ni la pausa, ni la nota. La serif de la pausa es la del sistema
  (Georgia o Times): el proyecto no trae ninguna serif cursiva; para dejarla fija habría que añadir una fuente libre.
- La prueba de Play tiene un tramo nuevo para la pausa (abre, pide confirmación, cancela, reanuda); sin pasar.
- Que Daniel pase bien junto a los muebles nuevos (la prueba anda a 0,4 m de la cómoda al ir a la cama).

**Queda de este bloque:** el mapa a lápiz y el diario como cuaderno (los dos piden dibujo nuevo y, el diario, una
letra manuscrita). Mochila, guardado, contador eléctrico, resistencia y sigilo son sistemas que no existen.

## 27/11/2026 (tarde) — Fred llama de frente y con el puño; la conversación con opciones

Misma sesión que la tablet. Josemi, al ver las primeras imágenes de la postura corregida: «la animación tiene que ser
mejor, que Fred coja mejor la puerta».

**Implementado**

- **La llamada, rehecha** (detalle y medidas en `ArtSource/Blender/Fred/LEEME.md`). Fred se planta de frente a la
  hoja, casi en su centro, y da con los nudillos a 0,40 m del canto del pomo, a 1,32 m de alto, con el puño cerrado
  (forma «Puno» de la malla, `tools/fred_puno.py`) y el tronco casi derecho. Antes esperaba al lado del pomo y daba de
  revés, con la mano abierta, a 7 cm del canto. Cambian `tools/fred_animaciones.py`, `tools/fred_exportar.py`,
  `FredLlegada` (cierra el puño mientras llama), `FredPersonaje` (importa las formas) y `BosqueAsentamiento.Fred()`
  (dónde espera y dónde toca; el contacto va sobre la cara de fuera de la madera).
- **Fred sabe hacer más cosas** (`FredLlegada`): `LlamarOtraVez`, `Apartarse` (unos pasos atrás sin volverse, con el
  ciclo de andar al revés), `Marcharse` (por «salida»: del porche al camino de Valdara, por delante de la cámara del
  camino; avisa con `AlMarcharse`) y `PonerDentro` (aparece de pie ante la estufa). Estados nuevos: `Apartado`,
  `Marchando`, `Dentro`. El constructor le da las referencias «Fred salida 1-4» y «Fred dentro».
- **La conversación** (texto: [CONVERSACION_FRED.md](CONVERSACION_FRED.md), borrador de Claude para que lo corrija
  Josemi). Con Fred esperando, E en la puerta ya no acaba la partida: empieza la conversación, **con la hoja
  cerrada**. Apertura fija (la frase del pan y el recuerdo), y después una lista con dos preguntas que se gastan
  («¿De dónde viene a estas horas?» y, solo si Daniel reportó a la figura con la tablet, la de la pista de la mina) y
  las tres decisiones. W/S y E (o 1-5); E pasa a la frase siguiente. Daniel mira y no anda (`walker.sinMover`; no se
  usa `bloqueado`).
- **Las tres decisiones** (`BosqueJuego.Decision`: Acogido, Manta, Rechazado):
  - *Abrir:* Fred se aparta, la puerta se abre y se le ve; fundido corto y está dentro, junto a la estufa, con la
    puerta cerrada. Cuenta lo del camino de servicio y deja un atajo «al dorso» del mapa (anotación nueva).
  - *Manta sin abrir:* fundido corto y sonido de ventana (no hay modelo de manta); Fred deja el recado para Salcedo,
    tarda y se marcha.
  - *No abrir:* Fred vuelve a llamar; misión «Prueba la radio»; en cuanto Daniel se aparta de la puerta, Fred se va.
  - *Sin ir a la puerta:* a los 40 s vuelve a llamar y a los 80 s se marcha. Cuenta como Rechazado.
- **Diario y final:** entrada «Jueves, 12 de noviembre. La puerta», compuesta con lo que se haya preguntado y
  decidido; si Daniel la abre se le espera; después, fundido lento y una tarjeta por decisión. El corte seco de antes
  solo queda para la red por tiempo.
- **Interfaz:** `BosqueInterfaz.Opciones` (lista en el sitio del subtítulo, con triángulo y número), color propio para
  Fred, etiqueta «AL OTRO LADO DE LA PUERTA».
- **Prueba de Play:** el final ya no pulsa E y espera el fin: habla con Fred, comprueba la lista (la pregunta de la
  pista sale solo si se reportó), pregunta y decide. Por defecto abre; con la variable de entorno `BOSQUE_FRED`
  (`manta`, `no`, `nada`) prueba las otras salidas, también en la variante corta `EjecutarFinal`.

**Probado**

- `bash tools/compilar_sin_unity.sh`: COMPILA.
- Blender sin ventana: puño, animaciones y exportación sin errores; miradas las tiras de la llamada y las fotos del
  puño.
- Unity sin ventana: `FredPersonaje.Preparar` (Avatar válido; la mano a -1 mm de la madera en los dos golpes),
  `BosqueBuilder.Build` y menú 3 con «RESULTADO: todo lo necesario está» (líneas nuevas: el puño, «sabe por dónde
  marcharse y dónde quedarse», contacto a 0,0 cm y 0,0 grados).
- Fotos desde el editor (`BosqueInforme.Capturas`): el sitio de Fred ante la estufa es suelo libre, entre la silla y
  la alfombra; el porche tiene fondo para que dé los pasos atrás.

**Sin probar**

- **Nada de esto se ha visto en Play**: ni la llamada nueva contra la puerta de verdad, ni el puño cerrándose, ni Fred
  apartándose con el ciclo al revés, ni la puerta abriéndose con él delante, ni el fundido, ni la lista de opciones en
  pantalla, ni las cuatro salidas.
- El texto no está aprobado.

## 27/11/2026 (tarde) — La tablet de cámaras sustituye al monitor con filtro

Segunda tanda del día, en otra sesión. Lo decidió Josemi: tablet portátil como en su guía de interfaces (páginas 3,
7 y 9), sin filtro CRT, con «Reportar anomalía», pestaña de avisos y pilas.

**Implementado**

- **Se coge y se lleva.** El puesto de cámaras sigue en el banco de la cabina (`MonitorCamaras`, hoy sobre el
  televisor: falta el modelo de la tablet). Daniel no se la lleva hasta que el cabo le hace el encargo: antes dice
  «Las cámaras del puesto. Hasta las seis no entro de turno», «Sin corriente las cámaras no dan imagen» o «Antes, la
  emisora». Desde que la lleva se abre con **C** en cualquier sitio (y sale su acceso en el HUD, que late si hay
  avisos sin ver).
- **Dentro:** W/S (o flechas) cambian de cámara, A/D de pestaña, **Espacio reporta**, Esc o C la guardan. Con mando:
  cruceta, gatillos de arriba, X y B. La E ya no pasa de cámara ni la Q cierra.
- **Es una mecánica.** Mirar la cámara ya no cumple el encargo: hay que **reportar** en la del camino de Valdara
  (tarda 1,1 s en anotarse). Reportar en la de la pista con alguien parado en ella marca `ObservoLaPista`. Reportar
  donde no hay nada es un parte en falso («SIN CONFIRMAR», se cuenta en `PartesEnFalso`). Todo queda en la pestaña
  **Avisos** con su hora. Daniel ya no dice lo que se ve por la cámara: fuera `CamValdara`, `CamMina1` y `CamMina2`.
- **La tablet avisa.** Cuatro segundos después de cortarse la llamada anota «Algo ha cambiado en una cámara.
  Revísalas» y zumba en el banco (cada 20 s hasta que Daniel la coge): desde ese momento hay alguien parado en la
  pista de la mina. Con la tablet en la mano, vibra (se mueve en pantalla) y suena.
- **Fred en la pista ya no depende de la pantalla.** Antes aparecía al abrir el monitor y desaparecía al cerrarlo.
  Ahora está en el mundo desde el aviso hasta que Daniel guarda la tablet con el parte dado (`FredEnLaPista`, que se
  mira en `Redes()`); si Daniel se acerca a menos de 24 m de la pista, ya no está.
- **Pilas:** empiezan al 94 % y bajan un 1 % cada 24 s con la pantalla encendida; no pasan del 5 % en el prólogo.
- **Imagen limpia.** Fuera el tinte verde, las rayas, la banda y el «03:1X REC» falso; hora de verdad
  (`HoraTexto`). El mundo se ve alrededor, oscurecido un 36 %. La textura de la cámara sube de 320 × 180 a 392 × 220
  (un punto de cámara = un punto del mundo a 1080p). Como de madrugada la imagen sale casi negra, pasa por un
  sombreador nuevo, `Assets/Resources/Shaders/TabletCamara.shader`, que la aclara como una cámara de baja luz
  (ganancia 3,2 con hombro suave), le quita el 70 % del color y la enfría un poco. Si falta, se pinta sin tocar.
- **Marco en 2D** (primera versión): carcasa con cantos, cantoneras de goma con tornillo y agarres, dibujados con
  cajas en `BosqueInterfazPantallas.MarcoTablet`. `Barrido()` y `Nieve()` se quedan: los usa la tele.
- **Textos** en `BosqueGuion` (apartado «Tablet de cámaras»): los nombres de las cámaras pasan del constructor al
  guion (`CamarasNombres`: SENDERO, CAMINO DE VALDARA, PISTA DE LA MINA, CASA DE DANI). El parte de incidencias decía
  «Figura en CAM 03, junto a la casa» y la 03 es la pista: ahora dice «en la cámara de la casa, junto al porche».
- **Sonidos de la tablet** (`tools/prepara_audio_tablet.py`, sintetizados): zumbido de vibración en dos pulsos
  (−24 dBFS de media), aviso de dos tonos y error grave (−27). Una grabación en `Audio/Real/` con el mismo nombre los
  sustituye.
- **Volcado de las cámaras a PNG, sin interfaz:** desde el editor, `BosqueInforme.Camaras` (1280 × 720, en
  `docs/capturas/camaras/edit_cam*.png`; con la luz de la escena, no la de la madrugada); en la prueba de Play,
  `VolcarCamaras` (960 × 540, `cam1_sendero.png`… junto a las demás capturas, con la noche y la niebla de verdad).
- **Atajo F8** (solo editor): deja a Daniel en la cabina con la llamada hecha. Con él, variante corta de la prueba:
  `BosquePrueba.EjecutarCamaras` (menú 6, unos 2 minutos, escribe `primera_entrega_prueba_camaras.json`).
- **Hueco para el modelo:** si existe `Assets/Models/Retro/Tripo/tablet_camaras/tablet_camaras.gltf`, el constructor
  la pone tumbada en el banco, delante del monitor, y es ella lo que se coge (desaparece al llevársela). Sitio escrito
  a ciegas: (0,22; −2,58) locales de la torre.

**Probado**

- `bash tools/compilar_sin_unity.sh`: COMPILA.
- Unity sin ventana, `BosqueBuilder.Build`: escena reconstruida, sombreador importado sin errores y menú 3 con
  «RESULTADO: todo lo necesario está» (cuatro líneas nuevas: tablet con 4 cámaras, un nombre por cámara, el puesto
  ofrece «coger la tablet de las cámaras», `Shaders/TabletCamara`).
- Unity sin ventana, `BosqueInforme.Camaras`: cuatro PNG. **En la del camino de Valdara no se distingue un camino**:
  se ve la ladera con pinos. Una señal de camino («Valdara 4 km») lo arreglaría; va en la lista de modelos.

**Sin probar**

- **Nada de la tablet se ha visto en Play.** No se ha pasado ni la prueba entera ni la corta. En concreto no se
  sabe: cómo queda el marco dibujado, si el sombreador aclara lo justo (los números salen de una captura antigua), si
  el texto cabe a 720p, ni si a Fred se le distingue en la pista.
- Los tres sonidos no los ha oído nadie.
- El mando.

**Dudas para Josemi**

- ¿Daniel puede andar con la tablet levantada? Ahora se queda quieto.
- La cuarta cámara se llama «CASA DE DANI», como en tu guía; en el resto del juego la casa es «el cuartel».
- ¿Las pilas se cambian o se recargan en algún sitio? Ahora solo bajan.

## 27/11/2026 — La puerta, que se abría como un portón, y el sonido rehecho con medidas

Josemi jugó la entrega y pidió arreglarlo todo. Esta tanda: puerta y sonido. El estado y lo decidido con él, en
[RELEVO.md](../../RELEVO.md), sección 0.

**Implementado**

- **Puerta del cuartel.** Giraba sobre el dintel y se levantaba como un portón: `BosqueAsentamiento.Puerta()` daba por
  hecho que el eje Y de la hoja era el vertical y las piezas de la cabaña ampliada llegan giradas 90 grados. Ahora
  mide la hoja en el mundo: bisagra derecha, a ras de suelo, en la esquina de la cara de fuera; 90 grados en la casa
  (la hoja llena el hueco sin holgura) y 100 en la torre. `PuertaAbatible` gira sobre la vertical del mundo, lleva
  Rigidbody cinemático, aparta a Daniel con `CharacterController.Move` si lo encuentra en el arco (y, si no puede,
  espera), y tiene `Abrir`, `Cerrar`, `CerrarDeGolpe` (portazo de la que se cierra sola) y `Poner` (sin movimiento).
  Suena el pestillo al abrir, la madera cuando la hoja encaja y el cerrojo al encerrarse (`EcharCerrojo`).
- **Comprobaciones nuevas:** menú 3, una línea por puerta (bisagra vertical y a ras del borde inferior); prueba de
  Play, la hoja abierta mide de alto lo mismo que cerrada, con foto `10b_puerta_abierta`.
- **Sonido.** `tools/mide_audio.py` mide cada archivo. Resultado: nieve de la tele, ruido 0,73 de planitud a
  −16,1 dBFS (a 0,28 de volumen dentro de la casa hasta el final de la partida); estática de radio, 0,60 a −19,8;
  pisadas sobre hojas, 0,66 con el 74 % de la energía por encima de 3 kHz; tono de llamada de la emisora, −13,5 dBFS;
  todas las pisadas con pico a −3 dBFS y volumen 0,4–0,52. En `BosqueSonido`: «nivel» por sonido en las tablas
  `ClipDe`, lechos más bajos (viento 0,22 de tarde y 0,40 de madrugada), tres fuentes de pasos por turnos, filtro
  paso bajo en las fuentes 3D, emisores y lechos de fuera según `BajoTecho` (1,1 kHz y ×0,6 tras una pared),
  volúmenes por familia (`VolumenAmbiente`, `VolumenEfectos`, `VolumenPasos`) para el futuro menú de opciones.
- **Grabaciones reales:** `tools/prepara_audio_real.py` (con Blender, por el decodificador) deja 51 WAV en
  `Assets/Resources/Audio/Real/`: `paso_madera` (8), `paso_tierra` (5), `puerta_pestillo` (3), `puerta_cerrar` (5),
  `portazo` (3), `cerrojo` (2), `nudillos` (6, partidos de una llamada real a una puerta), `madera_cruje` (3),
  `rama` (4), `arbol_cruje`, `interruptor`, `papel` (3), `perro_lejano` (2), `viento_bosque_bucle` (57 s),
  `viento_interior_bucle` (41 s) y `racha` (3). Origen y licencia: [ASSETS_EXTERNOS.md](ASSETS_EXTERNOS.md).
- **Ambiente:** cada 28–70 s de madrugada cruje la casa (dentro) o un árbol, o ladra un perro lejos (fuera).
- **Guion:** fuera la voz desconocida de la llamada (`BosqueGuion.Llamada` acaba cortándose; el diario ya no la
  cuenta) y la voz sintetizada lejana tras arrancar el generador (ahora, el perro).

**Probado**

- Compila sin Unity. `BosqueBuilder.Build` sin ventana: escena reconstruida, menú 3 «todo lo necesario está».

**Sin probar**

- La prueba de Play entera con estos cambios. Nadie ha oído nada: las grabaciones se eligieron por título y medida.

**Tropiezos**

- Freesound y Kenney rechazan las descargas automáticas (Freesound pide cuenta). Lo bajado es de OpenGameArt y
  Wikimedia Commons. Quedan apuntados 35 sonidos de Freesound por si Josemi los baja a mano.
- Dos flujos de agentes en paralelo agotaron el cupo de uso de la cuenta a media sesión.

## 26/11/2026 (noche) — Fred, con su modelo, en el juego (probado en Play); sonido retocado

Guía con el detalle y las medidas: [ArtSource/Blender/Fred/LEEME.md](../../ArtSource/Blender/Fred/LEEME.md).

- **Malla: se elige la `v2`** (8.818 triángulos). La corrección que se había cortado funcionó a la primera y pasa sus
  14 comprobaciones. Con los guiones del revisor: rodilla 36–39 triángulos por dm² y 4,1–4,4 anillos (la
  `v1_rodillas`, 28–29 y 3,2–3,6), glúteo 26 (17–19), detrás de la axila 25 (13). Cerrada, de una pieza, sin cruces.
- **Pesos:** `tools/fred_montar.py` une malla y esqueleto y deja `ArtSource/Blender/Fred/Fred.blend`. Reglas sobre
  las zonas del modelo (piel de la mano con la mano y corte seco en el puño; tronco y brazo en una rampa de 12 cm
  sobre el plano de la sisa; faldón de la chaqueta con la cadera; bota y cabeza rígidas) y rampas a lo largo de cada
  hueso. De los pesos automáticos solo se usa el reparto entre cadera y piernas. Primer intento con una aleta de tela
  en la axila derecha al llamar: parte de la manga contaba como costado; arreglado separando la manga suelta por
  conexión con la mano.
- **Animaciones:** `tools/fred_animaciones.py` sobre la malla real, sin cambios: la mano toca a 6,3 mm del contacto
  acordado, no atraviesa la hoja y la manga no roza la madera al esperar.
- **Exportado** `Assets/Models/Retro/Personajes/Fred/Fred.fbx` con sus dos texturas al lado. `tools/fred_exportar.py`
  dejaba las texturas en una carpeta `Fred.fbm`; ahora las copia junto al FBX, donde las busca `FredPersonaje.cs`.
- **Guiones nuevos:** `tools/fred_montar.py`, `tools/fred_comprobar.py` (cruces y estiramientos por fotograma) y
  `tools/fred_foto.py` (fotos de cerca). Pasan a `tools/` `fred_aligerar.py`, `fred_ajustar_rig.py` y
  `fred_vistas.py`, que estaban en `en_curso/`.
- **Unity:** `THE FOG → Fred → 1` (Avatar humanoide válido, cuatro tomas, material, `Fred.prefab`), escena
  reconstruida y menú 3 con 43 líneas en OK. `FredPersonaje.MedirTomas` dejaba de medir en cuanto una toma salía mal
  y contaba como fallo el braceo al andar contra el plano de la puerta: corregido.
- **Sonido (lo pide Josemi al oír la prueba):** fuera los chirridos de las puertas (los cuatro sonidos de puerta
  eran chirridos de bisagra; ahora, un golpe sordo de madera); música un 80 % más alta
  (`BosqueSonido.GananciaMusica`); pasos de Daniel por zancada: 2 por segundo andando y 3 corriendo (antes, un paso
  cada 80 cm: más de 5 por segundo corriendo).
- **La prueba automática ya no depende de que nadie toque el ordenador:** apaga teclado, ratón y mando de verdad
  mientras dura. Dos pasadas se perdieron antes de verlo: una por actualizar los drivers de la gráfica (Unity se
  cerró) y otra porque el ratón y el teclado de Josemi desviaban a Daniel. `BosqueComprobacion.ComprobarBosque`: el
  menú 3 para el modo sin ventana.
- **Probado en Play:** la prueba entera sin atajos, dos veces. Con la silueta (código del 26/11 y sonido nuevo):
  superada, 45 comprobaciones. Con Fred: superada, 50 comprobaciones, 104 pasos, 503 s. Fred pasa por Parado →
  Andar → Parado → Llamar → Esperar, da dos golpes separados 0,43 s con la mano a 15 mm de la hoja, sin atravesarla,
  y espera con los pies entre 0,0 y 0,3 cm sobre las tablas. Capturas 27, 27b, 27c, 28, 28b y 29 miradas.
- **Sin probar:** el sonido nuevo no lo ha oído nadie; la mano se queda a 15 mm de la madera (no la toca); cómo se
  ve Fred por la cámara 03; una partida a mano.

## 26/11/2026 — Fred: llega el modelo; malla ligera y esqueleto ajustado, a medias

Josemi pasa el modelo de Fred (Tripo: 4.906.418 triángulos, 141 MB, texturas de 4096 px). Guía con todo el detalle:
[ArtSource/Blender/Fred/en_curso/LEEME.md](../../ArtSource/Blender/Fred/en_curso/LEEME.md).

- **Malla de juego:** de 4,9 millones a 8.868 triángulos, cerrada y de una pieza, con UV nuevas y el color y el
  relieve del original horneados a 1024 px. Desviación media respecto al original, 0,6 mm. A 180 px de alto la
  vista del juego es casi indistinguible de la del original (cambian 62 de 7.036 píxeles).
- **Dos revisiones independientes:** aspecto, apta; geometría, apta con un arreglo de gravedad media (rodillas,
  caderas y detrás del hombro, con pocos triángulos). La corrección se cortó a medias.
- **Esqueleto:** los 20 huesos llevados al cuerpo del modelo; un segundo agente lo midió por su cuenta y solo
  movió 1,7 cm la unión del cráneo con el cuello.
- **Animaciones rehechas** (`tools/fred_animaciones.py`): al medirlas, el pie de apoyo patinaba y la mano
  atravesaba 3 cm la puerta al bajar el brazo. Ahora las piernas van por cinemática inversa con los pies plantados
  y la llamada se resuelve contra la hoja, que Fred tiene en diagonal (55,7° de su frente): llama con el dorso.
- **Unity:** material, medida de las tomas y medidas del personaje en la prueba de Play. Compila; sin ejecutar.
- **Sin hacer:** pesos, exportación, prefab, escena y prueba en Play. **En el juego sigue la silueta.**
- **Commit** de esta tanda y de la del 25/11, autorizado por Josemi. Sin subir a GitHub.

## 25/11/2026 — Bosque: primera entrega, del diario a Fred en el porche (construida y probada en Play)

Relevo de diseño y producción de Josemi (manda sobre la biblia antigua y el prólogo de Twine). Detalle en
[PRIMERA_ENTREGA.md](PRIMERA_ENTREGA.md); estado y registro de pruebas en [RELEVO.md](../../RELEVO.md).

- **Qué hay:** la noche del 11 (diario, informativo con la explosión de la mina, a dormir), el apagón de las
  cuatro (interruptor o ventana, linterna, gasolina, generador), la torre a pie, la llamada de Salcedo, las cuatro
  cámaras (camino de Valdara y alguien parado en la pista de la mina), la vuelta al cuartel y Fred, que llega, da
  dos golpes y espera en el porche. Ahí acaba.
- **Cuartel ampliado:** la cabaña del pack alargada 4 m por detrás con `tools/bosque_cuartel.py` (mismas texturas,
  UV prolongadas). Mesa y sillas, rincón de dormir al fondo, sitio libre para refugiados. El bosque no se mueve.
- **Torre:** hueco de la escalera alargado 0,8 m; sin eso no se podía bajar.
- **Código nuevo:** `FredLlegada`, `FredEventos`; fases `Vigilancia`, `Vuelta` y `Fred` en `BosqueJuego`;
  `PuertaAbatible.bloqueada`; brújula, hora y accesos en `BosqueInterfaz`; `FredPersonaje` (editor).
  Herramientas: `bosque_cuartel.py`, `bosque_interruptor.py`, `prepara_golpe_puerta.py`, `fred_animaciones.py`,
  `fred_exportar.py`.
- **Fred:** en la escena, la silueta estática. Esqueleto, cuatro animaciones y montaje en Unity, hechos y ensayados.
  Falta la malla (la pasa Josemi).
- **Probado:** prueba automática sin atajos, partida entera andando: superada, 45 comprobaciones, 0 fallos.
  Encontró y se corrigieron la bajada de la torre y la figura de la cámara 03, que no se distinguía.
- **Sin probar:** el sonido (nadie lo ha oído), una partida a mano, Fred con su malla.

## 20/11/2026 (madrugada) — Bosque: primera versión jugable, construida y probada en Unity

Encargo de Josemi (19/11 noche): el prólogo completo. Detalle en [PRIMERA_VERSION.md](PRIMERA_VERSION.md).

- **Qué hay:** Daniel aparece en la cabaña de tarde, abre el diario (J), oye el informativo de la «Cadena Regional» con
  subtítulos, se acuesta, despierta a las 04:17 con apagón, lo comprueba (tele, radio, ventana), coge linterna y bidón
  (ahora fuera, junto a la furgoneta), reposta y arranca el generador (ahora junto a la cabaña), se encienden casa,
  porche, cinco postes del sendero, pie de torre y cabina, sube a la torre y el cabo Salcedo, policía municipal, le
  cuenta por la emisora la explosión de la mina. Tarjeta final. Misiones en pantalla, mapa (M), walkie (T), subtítulos
  con nombre del que habla.
- **Código nuevo** (`Assets/Scripts/Entorno/`): `BosqueJuego` partido en tres (`BosqueJuego`, `BosqueJuegoFases`,
  `BosqueJuegoMundo`), `BosqueInterfaz` + `BosqueInterfazPantallas` + `UiFog` (interfaz), `BosqueSonido` +
  `SintesisBosque` (sonido), `BosqueGuion` (todos los textos), `MundoBosque`, `Accionable`, `VideoHueco`.
  Editor: `BosqueComprobacion` (menú 3), `RecursosFogPostprocessor`. Prueba: `Assets/Tests/BosquePruebaDriver.cs` (menú 4).
- **Recursos** en `Assets/Resources/`: 95 clips de audio (pasos, viento, grillos, puertas, música y sintetizados),
  interfaz PSX tema «fog», mapa dibujado y fuentes. Guiones: `tools/prepara_audio.py`, `prepara_ui.py`, `genera_mapa.py`,
  `maqueta_ui.py`. Licencias: [ASSETS_EXTERNOS.md](ASSETS_EXTERNOS.md) (la música es CC BY-SA: decide Josemi si se queda).
- **`tools/compilar_sin_unity.sh`**: comprueba que todo compila sin abrir Unity (usa el compilador del editor).
- **Probado de verdad** (Unity ya tiene licencia: Josemi instaló Unity Hub): escena construida, comprobación del menú 3
  todo OK, y partida completa con la prueba automática: superada, 0 fallos ([informe](primera_version_prueba.json)).
  Capturas: [inicio](../capturas/primera_version/juego_01_inicio.png), [diario](../capturas/primera_version/juego_02_diario.png),
  [mapa](../capturas/primera_version/juego_04_mapa.png), [walkie](../capturas/primera_version/juego_05_walkie.png),
  [informativo](../capturas/primera_version/juego_08_informativo_subtitulo.png), [apagón](../capturas/primera_version/juego_10_madrugada_apagon.png),
  [llamada](../capturas/primera_version/juego_15_llamada_1.png), [final](../capturas/primera_version/juego_17_final.png),
  [cabaña con los muebles de Josemi](../capturas/primera_version/pv_01_cama.png).
- **Sin comprobar:** una partida a mano (la prueba usa atajos F9/F10/F11) y cómo suena (nadie lo ha oído).
- **Corregido después de la primera pasada:** cristales blancos vistos desde dentro y texto que salía doble (sombra demasiado separada). Comprobado en capturas de otras dos pasadas, 0 fallos.
- **Mando:** hay un mando conectado y Daniel se movía solo; añadida zona muerta de 0,3 a las palancas (sin verificar con números).
- **Tras oírlo Josemi:** voces de fondo apagadas y música más alta. Pendiente una banda sonora mejor.
- **Discord:** publicado en `#avances` (texto + diez capturas).
- **Falta de Josemi:** el vídeo del informativo (`Assets/StreamingAssets/Video/noticia_valdara.mp4`) y los modelos de
  Tripo (tabla en PRIMERA_VERSION.md). Retrete exterior, palanganero y palomilla no tienen sitio escrito todavía.
- **Subido a GitHub** a petición de Josemi: `main`, commit `82e0fb0`. Audio en Git LFS.

## 19/11/2026 (tarde-noche) — Bosque: los muebles de Josemi, en la casa (SIN CONSTRUIR TODAVÍA EN UNITY)

Josemi dejó 15 modelos suyos de Tripo en `Desktop/thefogjuego/ModelosTheFog` (fuera del proyecto). Hoja de todos: [modelos_josemi_19nov.png](modelos_josemi_19nov.png).
El proyecto ahora está en `Desktop/thefogjuego/THE FOG/ProyectoUnity` (antes `Desktop/THE FOG/ProyectoUnity`).

- **Preparados con Blender** (`bash tools/tripo_prepare_usuario.sh`, la tabla dice qué archivo es cada uno): alfombra, radiador, escritorio, planta_colgante, mesita_noche, cama, libreria, corcho, ventana_cortinas y libros (de ~1,9 M de triángulos a 2–12 k con el relieve horneado), y bidon, linterna, generador_daniel y radio_antigua (ya venían ligeros: modo nuevo `ligero` de `tools/tripo_prepare.py`, que solo escala y centra). Están en `Assets/Models/Retro/Tripo/<nombre>/`.
- **Colocación escrita en `BosqueAsentamiento.cs`** (función nueva `Mueble`): la cama de hierro y la mesita con despertador sustituyen a las del pack; la librería va en la pared del fondo donde estaba la cómoda (la cómoda del pack se quita) con la maceta encima; el escritorio sustituye a la mesa de la radio, con el corcho en la pared, y sobre él la radio antigua (es la radio de casa), el cuaderno, la taza y el detector del abuelo; radiador bajo la ventana del lado de la cama y la ventana con cortinas por dentro tapando la del pack; alfombra en el centro. La linterna y el bidón de Josemi son ahora los objetos que se recogen; su generador sustituye al anterior al pie de la torre (escala 1,3). Se recolocan la mochila (pared del fondo), el calendario y el cubo; se quita un montón de leña.
- **Comprobado solo en maqueta de Blender**, no en Unity: [planta](maqueta_casa_planta.png), [cama y ventana](maqueta_casa_cama.png), [escritorio](maqueta_casa_escritorio.png), [librería](maqueta_casa_libreria.png). La maqueta se rehace con `tools/maqueta/maqueta_cabana.py` y `cabana_layout.json` (mismas coordenadas locales que el constructor).
- **Por qué no en Unity:** el editor no pasa del aviso de licencia («No valid Unity Editor license found») y Unity Hub no está en este equipo. **Falta**: abrir Unity con licencia, dejar que importe, ejecutar `THE FOG → Bosque → 2. Construir escena del bosque`, mirar la casa y el generador y repetir la prueba completa en Play. `Bosque.unity` sigue siendo la del commit e28e22e hasta entonces.
- `Assets/Editor/Entorno/BosqueInforme.cs` (nuevo): informe de piezas y capturas con luz de trabajo en modo batch (`-executeMethod TheFog.EditorTools.Entorno.BosqueInforme.Informe` / `.Capturas`). Sin probar, ni siquiera compilado, por lo mismo.
- **Avisos de estética**: el radiador de hierro no cuadra del todo con una cabaña calentada por estufa de leña (no hay caldera ni tubos); la pila es de litio («Lithium-ion», rótulo moderno y en inglés) y no se ha colocado; el modelo «libros» trae piezas flotando en el aire (radio pequeña, taza, lapicero, cenicero) y no se ha colocado; la planta «colgante» no trae colgador, por eso va apoyada sobre la librería.
- Ninguno de los 15 es de la lista pendiente (bombilla, aplique, retrete, palanganero, palomilla, cuadro eléctrico). De la bombilla hay foto de referencia en `Desktop/thefogjuego/fotosmodelosthefog/`.

## Dónde lo dejamos (19/11/2026, mañana) — escena del bosque

- **Para jugar el bosque:** abrir `Assets/Scenes/Bosque.unity` y pulsar Play (con esa escena abierta, Play arranca en ella; con cualquier otra sigue arrancando `TorreDaniel`). WASD, ratón, Mayús correr, **E usar**, **F linterna**, Esc suelta el ratón.
- **Qué hay:** Daniel despierta en su casa sin luz → coge la linterna de la mesilla y la garrafa junto a la puerta → sendero entre la niebla (hay una silueta que desaparece al alumbrarla o acercarse) → generador al pie de la torre (repostar y tres tirones) → vuelven las luces → cabina → monitor con tres cámaras (en la de la casa hay alguien; al cambiar de cámara ya no está y la puerta queda abierta) → emisora → rótulo de «continuará».
- **Reconstruir la escena:** `THE FOG → Bosque → 1. Importar kit de modelos` (solo si cambian modelos o texturas) y `2. Construir escena del bosque`. Rehace todo con semilla fija.
- **Lore:** la propuesta de biblia narrativa escrita por ChatGPT está en [../lore/biblia_narrativa_propuesta_1.md](../lore/biblia_narrativa_propuesta_1.md). **Pendiente de que Josemi la apruebe**; los textos del juego (cuaderno, radio municipal, hoja de mantenimiento, transmisión) salen de ahí.
- **Subido a GitHub el 19/11 por la tarde.** Resumen para quien continúe: [RELEVO.md](../../RELEVO.md). Pendientes: [PENDIENTE_BOSQUE.md](PENDIENTE_BOSQUE.md).
- **Norma de Josemi (19/11, mediodía):** si falta un modelo, **no se inventa ni se sustituye: se le pide** y lo hace él en Tripo. La lista de lo que falta está en PENDIENTE_BOSQUE.md.

---

## 19/11/2026 (mediodía) — Bosque: interior recolocado y cables en los postes

**Por qué:** Josemi vio el interior y avisó de que las sillas, el tronco y la estufa («puesta hacia una pared») estaban mal colocados, y de que a los postes les faltaba el cable.

**Casa de Daniel** (`BosqueAsentamiento.cs`):
- La estufa va en la esquina, en diagonal, con la boca hacia la habitación (`Recolocar`, que gira y mueve una pieza que el pack trae ya colocada). La tetera apoya en la plancha (antes estaba medio hundida).
- Dos sillas: una sentada a la mesa de la radio y otra frente a la boca de la estufa (`Silla(sitio, mira)`). La silla suelta del pack se quita.
- Leña apilada contra la pared al lado de la estufa; mochila apoyada junto a la mesilla; cubo en el suelo entre la mesa y la cómoda.
- Estantería con contenido del mismo pack (libros, papeles, latas, botellas, cantimplora, cerillas, cazo, sartén, platos, taza, caja) y la mochila pequeña encima.
- Los enseres apoyan en el suelo de tablas (`SueloCasa`); antes flotaban 3 cm.

**Tendido** (`BosqueTendido.cs`, nuevo):
- Los postes giran 90°: el travesaño queda perpendicular a la línea. Cuatro hilos, uno por aislador (medidos en la malla del poste), con comba entre poste y poste.
- Acometida a la casa (los hilos acaban en la cumbrera del porche), bajada a una pata de la torre, cable por la pata hasta el suelo y manguera por el suelo hasta el generador.
- El cable es lo único que no es un modelo: cada vano mide distinto, así que es una malla de tubo fino calculada entre aisladores (`Assets/Models/Retro/Bosque/Tendido/Cables.asset`).
- Calle sin árboles de 7,5 m a cada lado de la línea (se quitan 10 árboles; el resto del bosque no cambia).

**Piezas del pack con las caras del revés** (`CarasDelDerecho`): la caja de herramientas (se veía como una chapa gris junto al generador), la linterna, el hacha y varios marcos de ventana vienen espejados. Se detectan por el volumen con signo de la malla y se sustituyen por una copia corregida en `Assets/Models/Retro/Bosque/Corregidos/` (18 mallas; la carpeta se rehace en cada construcción).

**Otros:** silla de la cabina a la mesita auxiliar (estaba de espaldas a la cómoda); emisora y monitor metidos hacia las ventanas; pala apoyada en la pared de la casa; fuera el tronco suelto de delante del porche; la hierba ya no crece atravesando bidones y cajas.

**Cómo se revisó:** capturas con luz de trabajo y sin niebla, revisadas por agentes independientes antes (búsqueda de fallos) y después (verificación de cada arreglo). En Play: Daniel llega andando a la mesilla, la mesa, la cómoda, la garrafa y la puerta; 15 objetos con E; sin errores en consola.

**Capturas:** [tendido de noche](../capturas/bosque_21_tendido_noche.png), [estufa y silla](../capturas/bosque_20_estufa_y_silla.png).

### Misma tarde — la cocina pasa de la torre a la casa

**Por qué:** Josemi: «la casa tiene más sentido que tenga cocina, ¿no?, y un baño… reconsidera eso y la torre». La cabina de la torre traía del pack una cocina entera y la casa ninguna.

- `tools/bosque_cocina.py` (Blender, sin interfaz) parte la encimera en L de la cabina por sus juntas (es una sola malla, pero modular) y saca tres piezas a `Assets/Models/Retro/Bosque/Edificios`: `Prop_Cocina.fbx` (fregadero + módulo estrecho + cajones, 2,46 m), `Prop_Banco_Torre.fbx` (dos módulos sin fregadero, 2,46 m) y `Prop_Cocina_Gas.fbx`. Los cantos al aire se tapan copiando las caras del canto original. Después hay que pasar `THE FOG → Bosque → 1. Importar kit`.
- **Casa:** encimera con fregadero y cocina de gas en la pared de la ventana, con los cacharros y la comida encima. La estantería se quita; la cómoda del detector pasa a la pared del fondo, entre la cocina y la cama, con el calendario encima; la mesa de la radio se corre hacia la puerta. El cuaderno del abuelo va tumbado sobre la mesa (el modelo viene de canto).
- **Torre:** fuera la encimera en L, la cocina de gas y los platos. Queda un banco de trabajo de dos módulos con la emisora, el monitor, los partes y la linterna. La cama, la estufa de leña y los archivadores siguen (la cama, a decidir).
- **Baño:** sin hacer. La cabaña es una habitación de 5 × 4,7 m; propuesta: retrete exterior detrás de la casa y palanganero dentro. Faltan los modelos (lista en PENDIENTE_BOSQUE.md).

**Arreglos de la segunda revisión independiente:** los cuatro hilos de la acometida se recogen en la punta de la cumbrera del porche (antes acababan en dos sitios); la bajada sigue una arista de la pata de la torre (se busca en la malla la arista larga casi vertical más cercana); el cable pasa a material con sombreado y normales radiales (antes se veía como una cinta plana); los marcos de ventana «mezclados» llevan caras por los dos lados; `heightmapPixelError` del terreno a 1.

**Ojo con las capturas en Play:** si Unity no tiene el foco, el juego no avanza y `manage_camera screenshot` deja en consola «PlayerLoop called recursively» y estados raros (rótulo de inicio atascado). Poner `Application.runInBackground = true` por `execute_code` nada más entrar en Play y esperar a que pase el fundido.

**Capturas:** [cocina en la casa](../capturas/bosque_32_cocina_casa.png), [banco de la torre](../capturas/bosque_33_banco_torre.png), [casa con luz de trabajo](../capturas/bosque_34_casa_con_cocina_luz_de_trabajo.png), [acometida](../capturas/bosque_36_acometida_cumbrera.png), [bajada a la torre](../capturas/bosque_37_bajada_torre.png).

---

## 19/11/2026 — Bosque: escena propia, casa, torre, generador e inicio jugable

**Por qué:** el bosque no va en el terreno de Valdara (ese es el pueblo). Va en una escena aparte, y todo lo que se coloca tiene que ser un modelo 3D con la estética MOLDRISE + No, I'm Not a Human, menos pixelada.

**Modelos** (un solo origen para que todo pegue): pack «Vegetation» de Elbolilloduro (itch.io, CC0, estilo PSX). Original en `ArtSource/Elbolilloduro/`.
- `tools/bosque_split_pack.py` → 65 piezas de vegetación (pinos, árboles de hoja, arbustos, hierba, rocas, troncos, tocones) en `Assets/Models/Retro/Bosque/Modelos`.
- `tools/bosque_split_edificios.py` → `Torre_Vigia.fbx` (torre de 24 m con cabina amueblada), `Cabana.fbx` (casa con interior, estufa, cama, puerta), `Coche.fbx` y 35 objetos sueltos (`Prop_*.fbx`) en `.../Edificios`.
- `tools/bosque_silueta.py` → `Figura/Silueta.fbx`, la figura humana (hecha en Blender; fuente en `ArtSource/Blender/Silueta.blend`).
- De lo que ya había: generador, pozo, leña, carro y postes de Tripo; radio, televisor y garrafa de Poly Haven.
- **Modelo exclusivo nuevo:** el detector del abuelo. Imagen pedida a ChatGPT (`ArtSource/Tripo/ref/detector_abuelo.png`) → Tripo v3.1 imagen-a-3D por CLI (30 créditos; quedan 70) → `tools/tripo_prepare.py` (4 998 triángulos, 25 cm) → `Assets/Models/Retro/Tripo/detector`. Está sobre la cómoda de la casa y se puede examinar. [Captura](../capturas/bosque_18_detector_abuelo.png).

**Escena** (`BosqueBuilder.cs` + `BosqueAsentamiento.cs`): terreno de 500 × 500 m con tres capas, sendero principal y ramal, tres claros, 2 161 árboles, 322 rocas, 290 troncos/tocones/ramas, 520 arbustos y 3 160 matas de hierba. Casa de Daniel en el claro central (11, −8), torre en el claro del oeste (−100, −8), generador con bidones al pie, postes siguiendo el ramal, explanadas llanas bajo los edificios. La estructura de la torre va con material de **metal oxidado** (la cabina sigue de madera); se quita con `TorreDeMetal = false`.

**Juego** (`Assets/Scripts/Entorno/`): `BosqueJuego` (en Daniel: E, linterna, textos, sonido generado por código, sucesos), `Interactuable`, `Examinable`, `Recogible`, `GeneradorBosque`, `RadioBosque`, `MonitorCamaras`, `PuertaAbatible`, `LuzParpadeo`.

**Filtro:** `PixelArtCamera` tiene un parámetro nuevo, `fidelidad` (0 = solo paleta). En el bosque va a 0,45 con tramado 0,25: la paleta tiñe, pero la niebla y el haz de la linterna ya no se rompen en manchas planas. Valdara no cambia (sigue a 0).

**Comprobado en Play:** se sale de la casa por la puerta, se sube la torre entera andando (el paso de escalón de Daniel sube a 0,45 m en esta escena), la E detecta objetos, las notas y el monitor se ven bien, sin errores en consola.

**Avisos de estética:**
- La casa es una cabaña de troncos. **Josemi la aprobó así el 19/11/2026 («me gusta así la casa»): no cambiarle las texturas a cal y teja.**
- El coche es una ranchera tipo pickup; encaja regular en la España de finales de los 80.
- Generador, radio y televisor son modelos realistas (Tripo / Poly Haven) dentro de un entorno PSX; el filtro los iguala, pero son de otra fuente.
- Licencia: los modelos del pack son CC0; confirmar las texturas antes de subirlas a un repositorio público.

**Capturas:** [casa sin luz](../capturas/bosque_10_casa_sin_luz.png), [silueta en el sendero](../capturas/bosque_11_sendero_silueta-1.png), [torre](../capturas/bosque_12_torre.png), [torre encendida](../capturas/bosque_14_torre_encendida.png), [generador](../capturas/bosque_15_generador.png), [nota](../capturas/bosque_16_nota.png), [monitor CAM 03](../capturas/bosque_17_monitor_cam03.png).

---

## Dónde lo dejamos (17/11/2026, noche)

- **Para jugar:** abrir el proyecto en Unity y pulsar Play. Arranca siempre `TorreDaniel` en la puerta de Daniel (menú THE FOG > Play arranca el juego). WASD, ratón, Mayús para correr, Esc suelta el ratón, F1 ayuda.
- **GitHub:** todo subido a `main`.
- **Capturas para el grupo** (en Play, con el filtro): [docs/capturas](../capturas/).
- **Blender:** el fuente del farol está en `ArtSource/Blender/FarolFernandino.blend`. Para trabajar con Blender desde Claude: abrir Blender 5.2 (el addon MCP arranca solo) y Unity; el servidor MCP de Unity arranca solo al abrir el editor (MCP for Unity > Advanced > Auto-start on load, activado el 17/11).
- **Siguiente, a elegir:** interiores jugables del pueblo (bar, casa de Fred, ayuntamiento); afueras (huertos, corrales, cementerio, boca de mina); detalle de calle (cables entre fachadas, bancos, macetas); amueblar la casa de Daniel; caseta de la torre jugable; primer trozo de juego (bucle de partida).

---

## 17/11/2026 — Primer modelo hecho en Blender: farol fernandino

- Blender 5.2 conectado: addon **MCP for Blender** activado (telemetría desactivada) y servidor `blender` registrado en Claude Code. Unity habla con Blender directamente con `blender_bridge` (MCP for Unity): se modela en Blender y se importa al proyecto sin pasos manuales.
- **Farol fernandino de forja** modelado en Blender por código (pletina, brazo curvo con voluta, farol troncopiramidal con cristal que brilla): 2 332 triángulos, 60 cm. En `Assets/Models/Blender/FarolFernandino.glb`.
- Sustituye a los faroles de caja en las casas del pueblo (al lado de la puerta, por debajo del balcón), el ayuntamiento, la iglesia y la puerta de Daniel (bajo la viga del emparrado). La luz se separa 0,9 m de la pared y baja a 0,8 de intensidad para no quemar la cal.
- Capturas: [en la casa de Daniel](farol_fernandino_casa.png), [en el pueblo](farol_fernandino_pueblo.png).

## 17/11/2026 — Pueblo de Valdara (primera versión) con estética MOLDRISE

**Hecho** (`THE FOG → Entorno → Construir pueblo de Valdara`, `Assets/Editor/Entorno/PuebloBuilder.cs`):
- Pueblo manchego a ~140 m al sur de la casa de Daniel, al final del camino. **Plaza mayor** de 24 × 22 m con **fuente**, cuatro farolas, **iglesia** de sillería con portada en arco, rosetón encendido y **campanario** con campana y cruz, **ayuntamiento** de dos plantas con balcón corrido, espadaña con reloj y mástil, y **bar** con escaparate encendido, toldo, letrero sin texto y sillas de plástico en la terraza.
- Cuatro **calles** en cruz con unas 45 **casas adosadas** variadas por semilla (1987): una o dos plantas, ancho de 5,5 a 9 m, zócalo azul, ocre, gris o de piedra, puertas verdes, marrones o azules, rejas, contraventanas abiertas o cerradas, balcones de forja, chimeneas, faroles en algunas puertas, ventanas encendidas al azar, alguna casa **abandonada** (ventanas tapiadas con tablas) y **tapias de corral** con portón entre casas. 22 luces en total (sin sombras, para rendimiento).
- **Terreno**: ahora de 600 × 600 m; el pueblo entero queda llano y las calles y la plaza van **empedradas** (cuarta capa, `PavingStones046`). Las lomas altas se alejan para cerrar el horizonte detrás del pueblo.
- **Trazado común** en `EntornoLayout.cs` (torre, casa, senderos, plaza, calles) para que suelo, monte y pueblo coincidan. El monte ya no pone árboles dentro del pueblo.
- Todo se ve con la cámara pixel art (320 × 180, paleta de 32 colores).

**Probado en Play:** paseo por la plaza y por la calle este. Capturas: [plaza con la iglesia](pueblo_plaza.png), [calle](pueblo_calle.png), [vista aérea sin niebla](pueblo_aereo.png).

**Falta / siguiente:**
- Las casas del pueblo no tienen interior (puertas cerradas). Elegir cuáles serán jugables (bar, casa de Fred, ayuntamiento…) y darles interior con el mismo kit.
- Afueras: huertos, corrales, eras, cementerio, entrada de la mina.
- El empedrado de la plaza se ve algo claro de noche; oscurecerlo.
- Detalle de calle: cables eléctricos entre fachadas, bancos, macetas, carteles sin marcas, coches viejos genéricos.

## 17/11/2026 — Casa de Daniel jugable (arquitectura)

**Hecho** (`THE FOG → Entorno → Construir casa de Daniel`, `Assets/Editor/Entorno/CasaDanielBuilder.cs`):
- Casa de labranza manchega de una planta, 11 × 7 m, en (-34, 0, -5), puerta al sur. Estilo de la referencia C.
- **Interior jugable**: cocina-comedor (6 × 6 m) con chimenea en el muro oeste (hogar, campana, repisa, brasas que alumbran); desde ella, dormitorio (noreste) y despensa (sureste) por pasos sin puerta. Muros de 50 cm y tabiques de 14 cm con colisión; techo encalado con vigas de madera; suelo hidráulico en la cocina y de barro en las habitaciones.
- **Exterior**: cal con zócalo azul añil, tejado a dos aguas de teja árabe con hastiales, cumbrera y alero; cinco ventanas con marco, cristal y reja; puerta verde abierta hacia dentro; chimenea con sombrerete; emparrado de madera y cañizo sobre la puerta; poyo de piedra; farol encendido en la puerta.
- **Luces**: bombilla de la cocina y farol encendidos, brasas; bombilla del dormitorio apagada (lista para usarla).
- Texturas CC0 de ambientCG con el filtro retro: `Plaster007/001`, `PaintedPlaster017`, `RoofingTiles006`, `Wood062`, `Planks023A`, `Concrete031`, `Metal053B` y dos nuevas para el suelo (`Tiles131` hidráulico, `Tiles047` barro).
- Piezas comunes en `ArquiKit.cs` (muros con huecos, cajas, hastiales, rejas, materiales) para reutilizarlas en la cabina de la torre. Mallas en `Assets/Art/Retro/Arquitectura/`.
- El entorno reserva el sitio de la casa; el sendero de la torre acaba en la puerta, bajo el emparrado.

**Corregido por el camino:** las cajas del kit tenían las caras al revés (se veía el interior de cada pieza; el tejado salía negro). Arreglado y regeneradas las mallas. Es probable que el constructor viejo de la torre (`TorreBuilder`) tenga el mismo fallo; no se usa en el entorno nuevo.

**Probado en Play:** Daniel entra por la puerta a la cocina, pasa al dormitorio y a la despensa, y los muros y tabiques le frenan donde no hay hueco. Capturas: [fuera](casa_jugable_fuera.png), [cocina y chimenea](casa_cocina_chimenea.png), [desde la despensa](casa_cocina.png).

**Falta:** muebles y atrezo (la casa está vacía), vegetación de la parra, y la cabina de la torre jugable.

## 17/11/2026 — Requisito nuevo: interiores jugables

**Decisión del equipo:** los interiores tienen que ser jugables (entrar en la casa de Daniel y en la cabina de la torre). Lo generado hasta ahora como edificio (casas P2/v3.1, referencias B y C) pasa a ser **material para el pueblo** (edificios de fondo).

**Por qué cambia el método:** Tripo siempre entrega un volumen cerrado, sin interior (comprobado con la "pared con ventana", que salió como caseta cerrada). Para poder entrar hace falta arquitectura modular: muros con grosor y huecos de puerta y ventana, suelo, techo y tejado por separado.

**Propuesta:**
1. **Casa de Daniel jugable**: constructor propio (como el de la torre) que levanta la casa por piezas con el estilo de la referencia C (cal con zócalo, teja árabe, emparrado), con habitaciones dentro (cocina-comedor con chimenea, dormitorio, aseo/despensa). Texturas: cal, teja y piedra CC0 ya descargadas, con el mismo filtro retro.
2. **Tripo para lo que va dentro y en los huecos**: puertas, ventanas con reja y contraventanas, chimenea, muebles y atrezo (método de calidad).
3. **Cabina de la torre jugable**: se corta en Blender la cabina del modelo de Tripo y se pone una cabina modular con interior; patas y escalera siguen siendo de Tripo, con colisiones para subir.

## 17/11/2026 — La casa "parece un rancho": se busca una casa vivida

**Problema:** la casa P2 (foto de referencia de cortijo en ruinas) se ve abandonada, tipo rancho ([casa_rancho_descartada.png](casa_rancho_descartada.png)). Daniel vive allí: tiene que ser una casa rural española **habitada**, gastada pero cuidada.

**Hecho:** dos fotos de referencia nuevas (15 créditos cada una) → [casa_opciones.png](casa_opciones.png)
- **B** — casa de pueblo de dos plantas: cal, zócalo de piedra, rejas, balcón de madera, portón en arco, poyo con macetas, parra en la fachada. Solo se ve la fachada: Tripo tendría que inventar los laterales.
- **C** — casa de labranza manchega de una planta: cal con zócalo azul, rejas y contraventanas verdes, emparrado con poyo, chimenea, corral pegado. Se ve entera: el 3D sale más fiel.

**Pendiente de decidir:** cuál, y con qué método (ver "Créditos").

## 17/11/2026 — Entorno colocado (primera versión)

- `THE FOG → Entorno → Construir suelo`: terreno de 400 × 400 m con tres capas CC0 (tierra con piedras, sendero de piedra, manchas de tierra con paja). Llano en torre y casa, lomas suaves fuera. **Se activó el módulo Terrain de Unity** en `Packages/manifest.json` (no estaba nunca; sin él el terreno desaparece en Play).
- `THE FOG → Entorno → Colocar entorno Tripo`: coloca todo sobre el terreno con semilla fija (1987). Torre + generador; casa con pozo, leña, carro y gallinero; muros de piedra seca cerrando la finca con hueco para el camino; postes de luz junto a los senderos; monte con encinas, árboles secos y matorral. Vista desde arriba: [planta.png](planta.png).
- Ajustes tras revisar: la puerta de la casa mira al sur (al pozo y al camino del pueblo); el sendero de la torre acaba en la puerta; el hueco del muro sur coincide con el camino; los postes no pueden caer dentro de la casa.
- **Escena limpia**: fuera el sistema de juego antiguo (intro, órdenes, radio y diálogos, HUD, reloj, anomalías, consola) y los restos de la torre y casa viejas. Daniel camina con `EntornoWalker` (Mayús corre, Esc suelta el ratón). `PuestoDaniel.unity` conserva el juego original.

## 17/11/2026 — Modelos

**Método de calidad** (`ArtSource/Tripo/p2.sh`): foto de referencia realista (`banana_pro`, 15) → geometría **P2** (120) → textura **v3.5 detailed** alineada a la foto (20) = **155 créditos por modelo**. La geometría P2 sale limpia (3–5 k triángulos) y sin textura; por eso el paso de textura.

**Método rápido** (`ArtSource/Tripo/tanda1.sh`): texto → v3.1 detailed (30). Va bien para estructuras y atrezo; en edificios y algunas plantas sale con aire de juguete.

Preparación de todos con Blender (gratis): `bash tools/tripo_prepare_tanda.sh [nombres]`.

| Modelo | Método | Resultado |
|---|---|---|
| torre | v3.1 | Bien. 40 k triángulos, 15,5 m |
| casa (v3.1) | v3.1 | **Descartada**: tejas naranjas y piedras redondas, de juguete |
| casa (P2) | P2 + textura | Buena calidad pero **parece un rancho abandonado** (ver arriba) |
| carro | P2 + textura | Bien |
| gallinero | P2 + textura | Bien (gris: la referencia salió en blanco y negro) |
| encina, matorral | v3.1 | Aceptables (hojas algo estilizadas, de lejos y con niebla funcionan) |
| muro_piedra, poste_luz, pozo, lena | v3.1 | Bien |
| pino, roca | v3.1 | **Fuera del entorno**: pino de dibujo, roca como una esponja. Rehacer con el método de calidad |
| coche | (solo referencia) | **Apartado**: sin logos pero se reconoce un modelo real (tipo SEAT 1430) |

Hojas: [tanda1.png](tanda1.png), [casa_p2_refs.png](casa_p2_refs.png).

## Créditos de Tripo
| Concepto | Créditos |
|---|---|
| Prueba de estilo (árbol, generador, pared) | 90 |
| Tanda 1 (10 modelos v3.1) | 300 |
| Fotos de referencia (casa, carro, coche, gallinero, casa B, casa C) | 90 |
| Casa P2 + textura | 140 |
| Carro y gallinero P2 + textura | 280 |
| **Total gastado** | **900** |
| **Saldo** | **100** |

Con 100 créditos **no llega** para una casa con el método de calidad (P2 + textura = 140). Opciones: recargar créditos, o hacer la casa con v3.1 desde la foto de referencia (40) + textura v3.5 (20) = 60, de menos calidad de geometría.
