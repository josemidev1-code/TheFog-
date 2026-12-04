# RELEVO — dónde está THE FOG ahora mismo

**Última actualización:** 4/12/2026. Revisión del trabajo local pendiente antes de subirlo a `main`.

Este archivo es lo primero que tiene que leer quien continúe el proyecto, sea una persona o una IA.
Se actualiza **al final de cada tanda de trabajo** y se sube a GitHub con el resto de cambios.
El detalle de cada día está en el diario: [docs/entorno/README.md](docs/entorno/README.md).

## Estado al 4/12/2026: trabajo local pendiente y qué se sube

Revisión hecha en el equipo de Josemi, en la rama local `claude/desarrollo` (`75ea33f`), después de `git fetch origin`.

- **Ramas.** `origin/main` (`3c19e10`, PR #18) ya tiene los cambios del 27/11, tablet de cámaras incluida. `origin/claude/desarrollo` va 3 commits por delante de `main`: arreglos de Unity 6.6 (GetInstanceID y API obsoleta, `75ea33f`), redibujo de la fauna (`b0cbd68`) y los días 15 y 16 con sus 20 finales (`68871f2`, **sin aprobar**). La copia local tiene los dos primeros y le falta `68871f2`: va 0 por delante y 1 por detrás de `origin/claude/desarrollo`, y 2 por delante y 1 por detrás (el commit de merge del PR #18) de `origin/main`.
- **Cambios locales en archivos seguidos:** ninguno. `git diff` sale vacío.
- **Trabajo local pendiente: 139 archivos `.meta` sin seguimiento**, que generó Unity al abrir el proyecto. Sus archivos ya están en `main` y en `claude/desarrollo`, pero los `.meta` no están en ninguna de las dos ramas. Sin ellos, cada equipo que abre el proyecto crea GUID distintos y se pierden las referencias entre escenas y recursos.
  - 131 de cartas de eventos: `Assets/Resources/Cartas/e_*`, `f_*` y `m_*.json.meta` (40, 45 y 46);
  - 8 de código y datos: `Assets/Editor/Vistas.meta`, `Assets/Editor/Vistas/FotoBaseVentana.cs.meta`, `Assets/Resources/Vistas/mundo_ventana.json.meta`, `Assets/Scripts/Entorno/BosqueJuegoLuz.cs.meta`, `Assets/Scripts/Entorno/CurvaLuz.cs.meta`, `Assets/Scripts/Interfaz/PantallaUnica.cs.meta`, `Assets/Scripts/Sonido/Mezcla.cs.meta` y `Assets/Scripts/Vistas/Nucleo/MundoVentana.cs.meta`.
- **Comprobado:** pesan 139 KB en total, ninguno pasa de 50 MB y no hay binarios que tengan que ir por LFS. No contienen secretos. Sus GUID no se repiten entre ellos ni con los `.meta` que ya están en el repositorio. `.gitignore` deja fuera `Library/`, `Temp/`, `Logs/`, `obj/` y `UserSettings/`, que existen en local y no tienen ningún archivo seguido. No hay carpeta `.codex/`.
- **Qué se sube (confirmado por Josemi el 4/12):** un commit en `claude/desarrollo` con esos 139 `.meta` y este RELEVO, después de traer `68871f2`, `aebd45f` y `5669f8d` por avance rápido. Las 17 cartas `d15_*`/`d16_*` de `68871f2` llegarán sin `.meta`. Unity los generará al abrir el proyecto y habrá que subirlos en la tanda siguiente. El PR de `claude/desarrollo` a `main` necesita que Josemi apruebe antes los días 15 y 16.

## Punto de revisión del 1/12/2026

Play en el editor usa la primera escena habilitada de la compilación como inicio por defecto (Bosque). Las cartas dejan el control al menú de pausa, la madrugada muestra la fecha del día siguiente y la puerta del visitante reproduce el pestillo una vez. Los guardados se sustituyen después de escribir la copia nueva y la prueba automática de Bosque usa una ranura propia.

Los 82 WAV de ambiente y pasos ya están en `Assets/Resources/Audio/Inquietante/`. Superaron la comprobación de pico, nivel y continuidad de bucle del generador. Compilaron los 114 scripts de juego y los 38 de editor y pasaron 1.800 partidas simuladas. El análisis de las nueve escenas guardadas encontró sus referencias serializadas. Quedan la prueba de recorrido en Play y la escucha de la mezcla.

## Estado al 1/12/2026

`main` reúne la tanda local del 27 de noviembre (`80c0037`) y las 14 ramas `claude/*` disponibles en GitHub. El prólogo de `Assets/Scenes/Bosque.unity` conserva la tablet, las grabaciones, la puerta y la secuencia animada de Fred. Su tarjeta da paso a la demo por días del jueves 12 al sábado 14. Las cuatro salidas del prólogo se trasladan al estado del motor, marcan la carta del porche como vista y abren la cadena de Julián.

- El diálogo alternativo por JSON de Fred queda en `Assets/Resources/Dialogos/fred_porche.json` junto con su reproductor. En el prólogo se ejecuta la secuencia animada del Bosque.
- Se incorporaron el motor, las cartas y los vecinos, el constructor de Valdara, el código y los datos de finales y muertes, y la capa de sonido con reverberación, pasos y silencio dinámico. Las ramas de cabaña/furgoneta, infectados, degradación de Valdara, ánimo en escena, caminos y menú/guardado traían la base y el canon compartidos.
- **Verificado fuera de Play:** compilan los scripts de juego y editor con las referencias de Unity 6000.6.8f1. La prueba `tools/integracion/PruebaFlujo` completó 1.800 partidas, incluidas las cuatro salidas del prólogo, sin fallos.
- **Siguiente comprobación en Unity:** abrir `Bosque.unity`, probar tablet, puerta, pausa y las cuatro salidas con Fred, y continuar desde la tarjeta hasta el final de la demo. Después generar y revisar la escena de Valdara con los pasos de su informe.
- **Pendiente:** escuchar en Play los 82 WAV del hilo de sonido y comprobar la mezcla. Revisar los enganches de Valdara con el motor, la pantalla de muerte con el guardado y la activación del diálogo por datos. Los informes y las tareas están en [docs/coordinacion/HILOS.md](docs/coordinacion/HILOS.md).

## 0. LO PRIMERO (estado a 27/11, noche): todo lo que pidió Josemi tiene una primera versión; NADA se ha visto en Play

Josemi probó el juego y pidió arreglarlo todo: sonido, puerta, cámaras, conversación con Fred, interfaz según su
guía (`Downloads/The_Fog_Interfaces (1).pdf`, 16 páginas) y más muebles. Hechos el 27/11: **puerta, sonido, tablet de
cámaras, la llamada de Fred rehecha, la conversación con sus tres decisiones, parte de la interfaz de la guía y dos
muebles**. **Nada de eso se ha visto en Play: la prueba espera a que Josemi la autorice**, y es lo primero que hay que
hacer. Son muchos cambios sin ver: lo normal es que la primera pasada saque fallos.

**Cómo probarlo, de menos a más:** `BosquePrueba.EjecutarCamaras` (2 min: la tablet), `BosquePrueba.EjecutarFinal`
(3 min: Fred y la conversación; con `BOSQUE_FRED=manta|no|nada` las otras salidas) y `BosquePrueba.Ejecutar` (9 min:
todo, incluida la pausa). Todas con ventana y con Unity Hub abierto.

### Implementado (27/11)

- **La puerta del cuartel se abría como un portón de garaje.** El constructor daba por hecho que el eje Y de la hoja
  era el vertical; las piezas de `Cabana_Ampliada.fbx` llegan giradas 90 grados y la bisagra salía en el dintel. La
  prueba no lo veía (Daniel pasaba por debajo). Ahora `BosqueAsentamiento.Puerta()` mide la hoja en el mundo y pone
  la bisagra derecha, a ras de suelo y en la esquina de la cara de fuera (90 grados en la casa, 100 en la torre), y
  `PuertaAbatible` gira siempre sobre la vertical, lleva cuerpo cinemático, **aparta a Daniel en vez de atravesarlo**
  (si no puede, espera) y suena en su momento: pestillo al abrir, madera al encajar, portazo al cerrarse sola
  (`CerrarDeGolpe`), cerrojo al encerrarse. Las referencias de Fred no se mueven (salen del canto de la bisagra en el
  centro del grosor, como antes). El menú 3 comprueba ya las bisagras y la prueba de Play mide que la hoja abierta
  tiene la misma altura que cerrada (foto `10b_puerta_abierta`).
- **Sonido, medido** (`tools/mide_audio.py`: duración, pico, nivel medio y parecido a ruido blanco; una IA no oye).
  Lo que Josemi llamó «un sonido blanco muy fuerte» era la nieve de la tele (ruido casi blanco a −16 dBFS, encendida
  dentro de la casa desde que vuelve la luz hasta el final), la estática de la emisora y las pisadas «sobre hojas»;
  los pasos iban unos 20 dB por encima del viento. Cambios en `BosqueSonido`:
  - corrección de nivel por sonido (`ClipDe` devuelve «nivel»): nieve de tele ×0,22, estática ×0,3, tono de llamada
    ×0,3, pitido del walkie ×0,5, etc.; lechos de viento más bajos; pasos de Daniel a 0,13–0,22 (antes 0,4–0,52);
  - **lo que suena al otro lado de una pared se oye apagado** (`BajoTecho` + filtro paso bajo): el motor desde
    dentro, los pasos de Fred en el porche, los lechos de fuera;
  - **grabaciones reales CC0** en `Assets/Resources/Audio/Real/` (51 archivos, de `tools/prepara_audio_real.py`):
    pisadas de madera y de tierra, pestillo, cierre, portazo, cerrojo, seis nudillos de una llamada real a una
    puerta, crujidos de madera, ramas, un árbol que cruje, un perro lejos, viento de fuera y de dentro en bucle y
    tres rachas. Si existe la grabación sustituye sola a la síntesis; borrarla devuelve el sonido antiguo;
  - de vez en cuando cruje la casa (dentro) o un árbol, o ladra un perro lejos (fuera).
- **Fuera la voz desconocida de la emisora** (lo pidió Josemi): la llamada del cabo se corta sola a media frase y
  el diario ya no la menciona. También fuera la voz sintetizada lejana de después de arrancar el generador.
- **Sin tocar:** la música (sigue un 80 % más alta), la tele sin locución (`VolumenVoces = 0`), el generador y la
  estática siguen siendo síntesis (más bajos).
- **Tablet de cámaras** (tarde; detalle en el diario). Sustituye al monitor con filtro CRT. Se coge en el banco de
  la cabina cuando el cabo hace el encargo y desde entonces se abre con **C** en cualquier sitio. W/S cámara, A/D
  pestaña (Cámaras / Avisos), **Espacio reporta**, Esc guarda. El encargo se cumple **reportando** en la cámara del
  camino de Valdara, no mirándola; reportar a quien está parado en la pista marca `ObservoLaPista`; reportar donde
  no hay nada es un parte en falso. Avisos con su hora, pilas, imagen limpia aclarada por un sombreador
  (`Resources/Shaders/TabletCamara.shader`), marco dibujado en 2D. La tablet zumba en el banco al acabar la llamada:
  hay alguien en la pista de la mina (está en el mundo, no en la pantalla; de cerca, ya no está).
  Quien toque esto: `BosqueJuego.cs` (bloque «Tablet de cámaras»), `BosqueInterfazPantallas.DibujaTablet`,
  `BosqueGuion` (apartado «Tablet de cámaras»), `MonitorCamaras` (el puesto del banco) y `TramoDeLaTablet` en la
  prueba. `Modal.Monitor` conserva el nombre.
- **La llamada de Fred, rehecha** (tarde; Josemi: «que Fred coja mejor la puerta»). Se planta de frente a la hoja y
  da con los nudillos, con el puño cerrado, a 0,40 m del canto del pomo y a 1,32 m de alto; antes llamaba de lado, con
  la mano abierta, casi en el canto. Detalle, medidas y orden de la cadena (con el paso nuevo `tools/fred_puno.py`) en
  `ArtSource/Blender/Fred/LEEME.md`. La hoja abre hacia fuera y Fred está delante: antes de abrirla hay que apartarlo.
- **La conversación con Fred** (tarde). Texto en [docs/entorno/CONVERSACION_FRED.md](docs/entorno/CONVERSACION_FRED.md):
  **borrador de Claude, sin aprobar**; vive en `BosqueGuion` (apartado «La conversación con Fred»). E en la puerta con
  Fred esperando abre la conversación con la hoja cerrada; lista de opciones (dos preguntas, una solo si se reportó a
  la figura con la tablet, y tres decisiones); cada decisión tiene su secuencia, su anotación de diario y su tarjeta
  final. Si Daniel no va a la puerta, Fred vuelve a llamar y se marcha (cuenta como no abrir). Código:
  `BosqueJuegoFases.cs` (bloque «LA CONVERSACIÓN CON FRED»), `BosqueJuego.ActualizarConversacion`,
  `BosqueInterfaz.Opciones`, `FredLlegada` (apartarse, volver a llamar, marcharse, entrar) y `LaPuerta` en la prueba.
- **Interfaz según la guía** (noche; detalle en el diario): reloj ámbar arriba a la derecha, la tecla E en un
  recuadro junto al objeto y su contorno blanco (`Resources/Shaders/Contorno.shader`), pausa con Esc (Reanudar / Salir
  del juego) con confirmación de salida, y lectura de notas con la hoja a la izquierda y el texto a la derecha.
  **Quedan** el mapa a lápiz y el diario como cuaderno.
- **Muebles** (noche): aparador y cómoda, de modelos que ya estaban en el proyecto, contra la pared de la ventana. Lo
  demás hay que pedírselo a Josemi: [docs/entorno/MODELOS_PEDIDOS.md](docs/entorno/MODELOS_PEDIDOS.md) (tablet de
  cámaras, señal del camino de Valdara, manta, armario, butaca y cinco más).

### Probado (27/11)

- `bash tools/compilar_sin_unity.sh`: COMPILA.
- Unity 6000.6.8f1 sin ventana, `BosqueBuilder.Build`: escena reconstruida y menú 3 con «RESULTADO: todo lo necesario
  está» (incluidas las dos líneas nuevas de bisagras y la de Fred con su contacto). Registro: bisagra de la casa en
  (9,66; 0,17; −6,46), abre 90 grados hacia fuera; la de la torre, −100.
- Con la tablet (tarde): compila, escena reconstruida otra vez, menú 3 sin líneas FALTA (cuatro líneas nuevas de la
  tablet y del sombreador) y volcado de las cuatro cámaras desde el editor (`docs/capturas/camaras/`).

### Sin probar

- **La prueba de Play entera no se ha pasado con estos cambios.** Hay que lanzarla (`BosquePrueba.Ejecutar`, 9 min,
  toma el teclado y el ratón): comprueba la puerta nueva, la tablet y que nada se haya roto. Para repetir solo la
  tablet hay una variante de 2 minutos: `BosquePrueba.EjecutarCamaras` (atajos F9 y F8).
- **La tablet no se ha visto en Play:** ni el marco, ni si el sombreador aclara lo justo, ni si se distingue a Fred en
  la pista, ni el texto a 720p. Sus tres sonidos no los ha oído nadie.
- **La llamada nueva y la conversación no se han visto en Play.** Comprobado sin ventana: la mano toca la madera según
  el Avatar (-1 mm), el menú 3 y las fotos del editor del sitio de Fred dentro. Las otras tres salidas de la puerta se
  prueban con `BOSQUE_FRED=manta|no|nada` y `BosquePrueba.EjecutarFinal` (3 minutos cada una).
- **Nadie ha oído el sonido nuevo.** Las grabaciones se eligieron por título y por medida, no de oído.
- La puerta empujando a Daniel, el portazo de la que se cierra sola y el cerrojo: solo compilados.

### Propuestas hechas a Josemi el 27/11, pendientes de que diga sí (no hay nada instalado)

- **Un servidor MCP para manejar Unity desde Claude** (del catálogo: `unity-mcp` de CoplayDev, MIT, el más usado;
  `mcp-unity` de CoderGamester, MIT; `Unity-MCP` de IvanMurzak, Apache-2.0). Es un paquete que se añade al proyecto de
  Unity y un servidor local. Con él Claude podría entrar en Play, sacar capturas y leer la consola con el editor
  abierto, sin lanzar cada vez la prueba entera. Sería lo que más acelera el trabajo: hoy todo lo del 27/11 está sin
  ver. Pide instalar un paquete en el proyecto y dejar el editor abierto. Los avisos de la sección 6 siguen valiendo.
- **Sonidos generados con `audiocraft`** (AudioGen, de Meta): el código es MIT, pero **los modelos entrenados son de
  uso no comercial** (CC-BY-NC), pesan varios gigas y piden tarjeta gráfica. Para un juego que se quiera vender no
  sirve tal cual. Lo más sencillo para los 35 sonidos elegidos en `AssetsDescargados/sonidos_cc0/ORIGEN.md` es que
  Josemi los baje de Freesound con su cuenta (son CC0 y gratis); `tools/prepara_audio_real.py` es donde se enchufan.
- **Modelos sin créditos de Tripo:** TRELLIS, TripoSR o Hunyuan3D en local (piden tarjeta gráfica potente). Probar
  antes con una ficha corta de `MODELOS_PEDIDOS.md` y comparar con uno de Tripo.
- **Una fuente serif cursiva libre** para el título de la pausa (hoy usa la del sistema).

### Material de relevo para lo que sigue

[docs/entorno/mapas_2026-11-27/LEEME.md](docs/entorno/mapas_2026-11-27/LEEME.md): siete lecturas a fondo del código
(cámaras, interfaz, Fred, casa, prueba, sonido, puerta), el resumen de la guía de interfaces de Josemi (sus 16
páginas están como imágenes en `TheFogJuego\referencias\guia_interfaces\`) y las notas de diseño de la tablet, los
ajustes de Fred, la conversación, la interfaz y los muebles. Leer solo lo del bloque que se vaya a hacer.

### Lo que Josemi decidió el 27/11 (para lo que sigue)

- Cámaras: **tablet portátil** como en su guía (se coge en la torre, lista de cámaras, pilas, avisos, «Reportar
  anomalía»), sin filtro CRT. Marco en 2D en la primera versión.
- Fred: hacer **los dos ajustes** (que la mano toque la madera y enderezar la postura al llamar).
- Conversación con Fred: **la redacta Claude** y Josemi corrige. Twine solo trae una frase de Fred y las tres
  decisiones (el HTML está en `Documents\Twine\Stories\`, fuera del repositorio).
- Modelos 3D: de bibliotecas gratuitas lo que haya; **lo que haya que hacer, se le pide a Josemi** con lista.
- Sonidos: CC0 sí. **Freesound exige cuenta para descargar**: en
  `AssetsDescargados/sonidos_cc0/ORIGEN.md` quedan apuntados 35 sonidos elegidos allí (viento de pinar, búho,
  generador…) por si Josemi los baja a mano; `tools/prepara_audio_real.py` es donde se enchufan.
- Herramientas de Claude instaladas a petición suya en `C:\Users\josem\Desktop\Proyectos\TheFogJuego\.claude\`
  (fuera de este repositorio), **para usarlas al hacer el juego**:
  - «Claude Code Game Studios»: selección de 24 agentes y 34 comandos (diseño, sonido, narrativa, interfaz, QA, Unity).
    Sin sus guiones automáticos (hooks) ni cambios de permisos.
  - «awesome-gamedev-agent-skills»: 29 skills y su enrutador (`gamedev-router`): las de Unity y las de sonido,
    cámaras, diálogos, interfaz, IA, guardado, shaders, rendimiento, puzle, publicación… Quedan fuera las de otros
    motores.
  - «awesome-ai-game-dev-tools»: es un catálogo de 206 herramientas de IA, no un programa. Copia con índice en
    `AssetsDescargados/awesome_ai_game_dev_tools/INDICE.md` y skill `ai-gamedev-tools` para consultarlo. Lo más
    aprovechable: servidores MCP para manejar Unity desde Claude (`unity-mcp`, `mcp-unity`), `audiocraft` para
    generar efectos de sonido y TRELLIS / TripoSR / Hunyuan3D para modelos sin gastar créditos de Tripo. **No hay
    ninguna de esas herramientas instalada**: cada una se propone a Josemi antes.
  - Las copias completas de los tres repositorios están en `AssetsDescargados/`. Ninguno se ha usado aún en el juego.
- **Cupo de uso:** los flujos de varios agentes agotaron el cupo de la cuenta el 27/11. Trabajar en línea.

## 0 quater. Estado a 26/11 (noche): Fred ya está en el juego con su modelo, probado en Play

Josemi pasó el modelo de Fred el 25/11 (Tripo, 4,9 millones de triángulos). **Ya no es la silueta: la escena lleva el
personaje con su malla, su esqueleto y sus cuatro animaciones.** Guía con la cadena de guiones y las medidas:
[ArtSource/Blender/Fred/LEEME.md](ArtSource/Blender/Fred/LEEME.md).

### Implementado (26/11)

- **Malla de juego: la `v2`**, 8.818 triángulos (`ArtSource/Blender/Fred/Fred_Malla.blend`, de
  `tools/fred_aligerar.py`). Era la corrección que se había cortado: funcionó a la primera y arregla lo que pedía la
  revisión de geometría. Medida con los guiones de los revisores; sin segunda revisión de aspecto.
- **Pesos** (`tools/fred_montar.py` → `Fred.blend`): por reglas sobre las zonas del modelo, reproducibles. Sin
  revisión independiente.
- **Animaciones** (`tools/fred_animaciones.py`) sobre la malla real, sin tocar el guion.
- **Exportación** (`tools/fred_exportar.py`) a `Assets/Models/Retro/Personajes/Fred/Fred.fbx`, con las dos texturas
  al lado; `THE FOG → Fred → 1` hace Avatar, tomas, material y `Fred.prefab`; escena reconstruida (menú 2).
- **Sonido, a petición de Josemi (26/11):** las puertas ya no chirrían (golpe sordo de madera; la que se cierra sola,
  portazo grave); la música suena un 80 % más alta (`BosqueSonido.GananciaMusica = 1.8`); los pasos de Daniel van
  por zancada (2 por segundo andando, 3 corriendo; antes, más de 5 corriendo) y algo más bajos.
- **Prueba automática:** mientras dura apaga el teclado, el ratón y el mando de verdad. Con ellos encendidos, usar el
  ordenador durante la prueba desviaba a Daniel y la hacía fallar. `BosqueComprobacion.ComprobarBosque` es el menú 3
  para el modo sin ventana (abre antes la escena). `FredPersonaje.MedirTomas` ya mide las cuatro tomas aunque una
  salga mal, y andando no cuenta el braceo contra el plano de la puerta.

### Probado en Play (26/11, Unity 6000.6.8f1)

- **Antes de Fred** (silueta, con el código del 26/11 y los cambios de sonido): menú 3 con 42 líneas en OK y la
  prueba entera sin atajos **superada** (45 comprobaciones, 0 fallos, 505 s).
- **Con Fred:** `THE FOG → Fred → 1`: Avatar válido y humano; medidas las cuatro tomas por el Avatar, todas bien (al
  llamar, la mano a 5 mm del plano del contacto en los dos golpes y a 1,5 cm del punto acordado). Menú 3: 43 líneas
  en OK, «Personaje de Fred con Animator» incluida. Prueba entera sin atajos **superada**: 50 comprobaciones,
  0 fallos, 104 pasos, 503 s (`docs/entorno/primera_entrega_prueba.json`).
- **Lo que mide la prueba de Fred:** el Animator pasa por Parado → Andar → Parado → Llamar → Esperar; da exactamente
  dos golpes, separados 0,43 s; **en los dos golpes la mano queda a 15 mm de la cara de fuera de la hoja** (el
  primero, a 4,1 cm del punto acordado) y nunca la atraviesa; lo más que se arrima cualquier parte del cuerpo, 14 mm;
  esperando, su punto más bajo queda entre 0,0 y 0,3 cm sobre las tablas del porche; se queda a 0,00 m de su punto.
- **Capturas miradas** (`docs/capturas/primera_entrega/`): 27 (por el sendero, en la niebla), 27b y 27c (llamando,
  por los dos lados), 28 y 28b (esperando en el porche) y 29 (desde dentro).

### Sin probar, y lo que tiene que juzgar Josemi

- **El sonido nuevo no lo ha oído nadie** (una IA no oye): puertas, volumen de la música y pasos. Si la música sigue
  sin dar miedo, se puede poner la pista de tensión desde el principio o subir `GananciaMusica`.
- **La mano se queda a 15 mm de la madera, no la toca.** A 180 px no se ve. Para cerrarlo: adelantar unos 12 mm el
  punto de contacto en `tools/fred_animaciones.py` (`CONTACTO`, a lo largo de `HOJA_NORMAL`), exportar y repetir
  `THE FOG → Fred → 1` y la prueba.
- **La postura al llamar:** Fred se inclina bastante y la mano le queda delante de la cara.
- Cómo se ve a Fred por la cámara 03 y a la resolución del juego; una partida a mano; el mando; una compilación.
- Con los brazos caídos la manga se mete 2–3 cm en el costado de la chaqueta (no se ve: misma tela).

### Commit

La primera entrega (25/11) y el principio de Fred van en el commit `49ef381` (26/11). Todo lo de esta sección va en
el commit siguiente, «Fred con su modelo en el juego…» (27/11). **Los dos están en GitHub**; el segundo se subió el
27/11 con autorización de Josemi.

## 0 ter. Estado a 25/11: la primera entrega, del diario a Fred en el porche

**Manda el relevo de diseño y producción de Josemi del 25/11/2026** sobre la biblia antigua y sobre el prólogo del
archivo de Twine. El detalle está en [docs/entorno/PRIMERA_ENTREGA.md](docs/entorno/PRIMERA_ENTREGA.md). Aquí, el
resumen, con **lo implementado** y **lo probado en Play** por separado.

### Implementado (25/11)

- **Recorrido:** noche del 11/11/1987 en el cuartel (diario, informativo con la explosión de la mina, a dormir) →
  sobre las cuatro, apagón (interruptor o ventana, linterna, gasolina, generador) → a pie a la torre grande →
  emisora y cámaras (comprobar el camino de Valdara; alguien parado en la pista de la mina) → vuelta al cuartel →
  **Fred llega, da dos golpes y espera en el porche. Ahí acaba la entrega.** Siguiente tanda: la conversación, las
  tres decisiones (abrir, manta sin abrir, cerrar) y la anotación del diario.
- **Cronología:** la explosión ya ha ocurrido cuando sale la noticia; el apagón se descubre al despertar; la causa y
  el vínculo se investigan después. Fuera los temblores del informativo y la explosión «de madrugada» de Salcedo.
  Ya no suena ninguna explosión a las cuatro. El detector del abuelo ya no está en el escritorio.
- **Caseta y cuartel son el mismo edificio** (`CASA DE DANIEL`): la cabaña del pack alargada 4 m por detrás
  (`Edificios/Cabana_Ampliada.fbx`, `tools/bosque_cuartel.py`), con entrada, cocina, estancia con mesa y sillas,
  rincón de dormir al fondo y sitio libre para Elena y un par de refugiados. La torre grande (`TORRE DE DANIEL`)
  sigue a 110 m. El bosque no se ha movido (mismos recuentos que el 20/11).
- **Torre:** el hueco de la plataforma por el que sale la escalera se ha alargado 0,8 m. Como venía en el pack se
  podía subir pero no bajar (Daniel se daba con la cabeza); ahora hay que bajar para volver.
- **Cámaras:** 01 sendero, 02 camino de Valdara (el encargo), 03 pista de la mina (niebla que cruza y Fred parado),
  04 cuartel.
- **Fred:** objeto `FRED`, componente `FredLlegada`, con las tres referencias acordadas («Fred inicio», «Fred
  espera», «Fred contacto»). Llega una sola vez y queda esperando; avisa por eventos (`AlGolpe`, `AlPaso`,
  `AlTerminarLlamada`). **En la escena es todavía la silueta estática del pack.** Su esqueleto, sus cuatro
  animaciones (`tools/fred_animaciones.py`), la exportación (`tools/fred_exportar.py`) y el montaje en Unity
  (`THE FOG → Fred → 1`, `FredPersonaje.cs`) están hechos. La malla llegó el 25/11: ver arriba, estado a 26/11.
- **Interfaz:** brújula y hora arriba; accesos de Mapa `M`, Diario `J` y Walkie `T` abajo a la derecha;
  indicaciones breves durante el apagón. Referencia: `interfaz.jpeg`.
- **Modelos provisionales nuevos:** interruptor de baquelita hecho en Blender (`tools/bosque_interruptor.py`),
  aplique del porche y mesa de comer de Poly Haven (ya estaban en el proyecto). Los de Josemi los sustituyen solos.
- Esta tanda entró en el commit del 26/11 (ver arriba). Commits y publicaciones, solo cuando Josemi lo autorice.

### Probado en Play (25/11)

Con la **prueba automática sin atajos** (`THE FOG → Bosque → 4`, `Assets/Tests/BosquePruebaDriver.cs`): entra en Play
y hace la partida entera como un jugador, con un teclado simulado. Daniel anda con la W (choca con todo), gira la
vista hacia donde va y usa las cosas con la E solo cuando el juego ofrece el rótulo. **No pulsa F9, F10, F11 ni F12
y no teletransporta.** Informe: [docs/entorno/primera_entrega_prueba.json](docs/entorno/primera_entrega_prueba.json)
(pasos con la hora de la partida, todos los subtítulos que salen, medidas de Fred). Capturas:
[docs/capturas/primera_entrega/](docs/capturas/primera_entrega/).

**Resultado de la pasada definitiva: superada, 45 comprobaciones, 0 fallos, 0 avisos; 8 min 22 s de partida.**

- **Cronología.** El informativo da la explosión a las 22:36 de la partida («Esta tarde se ha registrado una
  explosión en la mina de Valdara», «Se investigan las causas», «La mina queda cerrada temporalmente») y no habla
  de temblores. Daniel se duerme a las 22:39. Despierta a las 04:17 con las diez luces apagadas. Salcedo no sitúa la
  explosión de madrugada y pide comprobar el camino de Valdara.
- **Apagón.** Interruptor («Clic. Nada.») y ventana dan el apagón por comprobado; coge la linterna de la mesilla,
  abre la puerta, sale, coge el bidón junto a la furgoneta, reposta (el bidón se gasta) y el generador arranca al
  tercer tirón. Vuelven **10 de 10 luces**: generador, interior, porche, postes 0 a 4, pie de torre y cabina.
- **`M`.** Abre el mapa (Daniel quieto), lo cierra y el control vuelve: Daniel anda 0,6 m con la W acto seguido.
  `J` abre y cierra el diario; `T`, el walkie.
- **A la torre, a pie.** Del cuartel al pie de la torre, 24 s corriendo (101 m en línea recta). Sube los tres
  tramos de escalera, recorre la pasarela, abre la puerta de la cabina y entra (17,8 m sobre el suelo).
- **Emisora y cámaras.** Contesta a la emisora, acaba la llamada, abre el monitor y pasa las cuatro cámaras. La 02
  cumple el encargo. En la 03 se ve la niebla cruzar la pista y, aguantando, la figura parada. Al cerrar el
  monitor la figura deja de estar en la pista.
- **Vuelta.** Baja los tres tramos y vuelve por el sendero: 49 s de la cabina a la puerta del cuartel.
- **Fred.** Daniel entra y la puerta queda cerrada por dentro. Fred sale a 42 m de la puerta y tarda 40 s. Da
  **exactamente dos golpes**, separados 0,45 s, con Daniel dentro a 3 m (volumen que le llega ≈ 0,96 sobre 1).
  Se queda esperando a 0,00 m del punto acordado, con la hoja a 0,45 m. **No atraviesa la puerta:** lo más dentro
  que llega es x = 2,34 en coordenadas de la casa, y la cara de fuera de la hoja está en 1,99. Pedir la llegada
  otra vez no hace nada. Pasados unos segundos sigue en el porche. Al ir Daniel a abrir, tarjeta final.

**Fallos que la prueba encontró y que están corregidos:**

1. **No se podía bajar de la torre.** Daniel se quedaba clavado a mitad del último tramo, con la cabeza contra el
   canto del hueco de la plataforma. Corregido alargando el hueco 0,8 m; en las pasadas siguientes baja.
2. **A Fred no se le distinguía por la cámara 03:** a 15 m, con la niebla de después de la llamada, era una mancha.
   Ahora se para a 8 m de la cámara y se recorta contra el banco de niebla.
3. El punto de espera de Fred salía a la altura del dintel (el constructor medía el suelo desde la bisagra).

Las pasadas anteriores, con sus fallos, están en `docs/entorno/pasadas/`. Otra prueba, corta, repite solo el final
con el atajo F12 (`THE FOG → Bosque → 5`): [informe](docs/entorno/primera_entrega_prueba_final.json), superada.

También comprobado, fuera de Play: todo compila (`bash tools/compilar_sin_unity.sh`); la escena se reconstruye en
modo batch y el menú 3 da «todo lo necesario está»; el ensayo del montaje de Fred en Unity da Avatar válido y humano.

### Sin probar

- **Nadie ha oído el sonido.** Los dos golpes están medidos (dónde suenan, a qué distancia de Daniel y con qué
  volumen), no escuchados. Tampoco las pisadas de Fred en la grava y en las tablas.
- **Una partida a mano:** el ritmo, si la niebla de la vuelta deja orientarse por los postes y la luz del porche,
  y si la figura de la cámara 03 se percibe «si el jugador se fija».
- **El personaje real de Fred.** Las animaciones solo se han visto en Blender, con el esqueleto vestido de cajas; el
  montaje en Unity se ensayó con ese mismo muñeco (Avatar humanoide válido, cuatro tomas, dos eventos) y se retiró.
- Lo que la prueba no recorre: quedarse fuera del cuartel sin entrar, no mirar las cámaras (hay una red a los ocho
  minutos), dejar a Fred esperando (la entrega acaba sola a los 75 s) y el orden libre de la madrugada.
- Con mando. En una compilación del juego (solo se ha probado en el editor).

### Decisiones de esta tanda que Josemi tiene que revisar

1. Caseta y cuartel, el mismo edificio; se llama «el cuartel» en los textos nuevos y «CUARTEL DEL GUARDA» en el mapa.
2. Interruptor hecho en Blender y aplique y mesa de Poly Haven, como provisionales (la norma 2 pide modelos de Josemi).
3. Diario reescrito con la historia actual (primer trabajo, Manuel muerto sin causa clara, la llave, Sofía). Los
   papeles del escritorio son la carta de incorporación, no el cuaderno del abuelo.
4. Se retira la figura del porche que solo se veía por la cámara de la casa (ahí llega Fred). La silueta del
   sendero del tendido sigue.
5. Fred espera al lado del pomo, fuera del arco de la hoja, porque la puerta abre hacia fuera. Si al abrir se le
   quiere de frente, habrá que abrir hacia dentro o hacerle dar un paso atrás.
6. La entrega acaba cuando Daniel va a abrir (o a los 75 s de los golpes).
7. Se conserva la voz que se mete en la llamada («mantenga la corriente»). El prólogo de Twine dice que esa voz
   pronuncia el nombre de Daniel: a decidir.
8. Durante la llamada la niebla espesa hasta 2,3 veces la de la tarde (antes 3,2), para poder volver andando.
9. La hora del HUD: 6 minutos de juego por minuto real de noche y 4 de madrugada (la entrega acaba hacia las 04:40).
10. Hueco de la escalera de la torre alargado 0,8 m.

Lo que sigue (estado a 20/11 y anterior) se conserva como historia: donde contradiga a lo de arriba, manda lo de arriba.

## 0 bis. Estado a 20/11

**ACTUALIZACIÓN 20/11, madrugada — YA SE HA PROBADO EN UNITY.** Josemi instaló Unity Hub y la licencia funciona.
Con eso se hizo, de verdad:

1. Unity importó todo sin errores de compilación.
2. Se construyó la escena (`THE FOG → Bosque → 2`, en modo batch). La comprobación del menú 3 dio todo OK (tele, cama,
   ventana, linterna, bidón, radios, 5 luces de poste, generador con 10 luces junto a la cabaña, recursos de audio,
   interfaz y fuentes). Lo único ausente es lo opcional: el vídeo del informativo y los modelos de Tripo por hacer.
3. Se jugó la partida entera con una **prueba automática en Play** (`THE FOG → Bosque → 4. Prueba automática`,
   `Assets/Tests/BosquePruebaDriver.cs`): teclado simulado y los atajos F9/F10/F11. Resultado en
   `docs/entorno/primera_version_prueba.json`: **superada, 0 fallos, 0 avisos**, 285 s. Pasa por diario, mapa, walkie,
   tele, informativo, dormir, madrugada, generador (10 de 10 luces), cabina, llamada del cabo Salcedo y tarjeta final.
4. Capturas reales en `docs/capturas/primera_version/` (`juego_*.png` en Play; `pv_*.png` de la escena con luz de trabajo).
5. **Subido a GitHub el 20/11:** rama `main`, commit `82e0fb0` (todo lo de esta tanda, con la escena reconstruida). El audio
   (`.wav`, `.ogg`) va por Git LFS. La carpeta `.codex/` no se sigue.

**Lo que la prueba automática NO cubre:** usa atajos (no anda de la cama al generador ni sube a la torre a pie, no coge
la linterna ni el bidón a mano, no prueba el orden libre) y nadie ha **oído** el sonido. Falta una partida a mano.

**Corregido el 20/11 y comprobado en capturas de una segunda y tercera pasada de la prueba (0 fallos):** los cristales
ya no brillan vistos desde dentro del edificio en el que está Daniel (`BosqueJuegoMundo.PintarCristal`), y los rótulos
y pensamientos ya no salen dobles (la sombra del texto se separa según el tamaño de la letra, `BosqueInterfaz.Texto`).

**Mando:** Josemi confirmó que hay un mando conectado al PC; Daniel se movía y giraba solo entre capturas de la prueba.
Se añadió zona muerta de 0,3 a las palancas (`PInput.Palanca`, en `Assets/Scripts/Puesto/PuestoCore.cs`). Josemi cortó
la comprobación («está todo bien»), pero la prueba que ya estaba en marcha terminó: con la zona muerta Daniel no se
movió ni giró en las cinco primeras capturas (misma posición y mirada), 0 fallos. El mando («Xbox Controller») daba 0 en
reposo en el instante medido, así que la deriva es intermitente y no quedó medida directamente.

**Opinión de Josemi tras oírlo (20/11):** no le gustan las voces de fondo (tele, radio, voz intrusa) y quiere una banda
sonora buena. Hecho: voces apagadas (`BosqueSonido.VolumenVoces = 0`) y música subida al doble o más. **Pendiente:**
buscar o encargar una banda sonora mejor que la de Rest! (y decidir entonces qué pasa con la licencia CC BY-SA).

**Discord:** publicado el 20/11 en `#avances` del servidor THE FOG (texto + diez capturas), desde la aplicación de
Discord del PC con el control del escritorio.

Lo que sigue más abajo se escribió ANTES de poder abrir Unity; donde diga «no se ha probado» o «la escena guardada es
la vieja», manda esta actualización.

**La primera versión jugable (el prólogo, «la noche del incidente») está escrita entera y NO se ha probado.** Unity no
abre en este equipo («No valid Unity Editor license found»; Unity Hub no está instalado). Lo único comprobado es que el
código **compila** con el compilador de Unity sin abrir el editor (`bash tools/compilar_sin_unity.sh`). Nadie ha
construido la escena con los cambios, nadie ha pulsado Play, nadie ha oído un sonido ni ha visto una pantalla.
(Ya no es así: `Bosque.unity` se reconstruyó el 20/11 con los muebles de Josemi y el prólogo, y está subida en el commit `82e0fb0`.)
Ninguno de estos cambios está en un commit.

Pasos cuando Unity abra (detalle en [docs/entorno/PRIMERA_VERSION.md](docs/entorno/PRIMERA_VERSION.md)):

1. Abrir el proyecto y esperar a que importe: los 14 modelos de Tripo sin `.meta`, el sonido
   (`Assets/Resources/Audio/`), la interfaz (`Assets/Resources/UI/`, `.bytes`) y las fuentes. Que la consola no tenga
   fallos de compilación (los archivos de `Assets/Editor/Entorno/` y de `Assets/Scripts/Entorno/` no han pasado nunca
   por el editor).
2. `THE FOG → Bosque → 1. Importar kit de modelos` **solo si hace falta** (si el menú 2 dice «Falta el kit» o los
   modelos del pack salen sin textura).
3. `THE FOG → Bosque → 2. Construir escena del bosque`. Rehace la escena, la guarda y la pone primera en Build Settings.
4. `THE FOG → Bosque → 3. Comprobar primera versión`: lista «OK / FALTA» en la consola.
5. Play con `Assets/Scenes/Bosque.unity` abierta. Jugar entera y apuntar lo que falle.

Sin el paso 3 (construir) se juega una versión recortada sobre la escena vieja: sin tele, con la garrafa dentro y el
generador al pie de la torre.

El proyecto está en `Desktop/thefogjuego/THE FOG/ProyectoUnity`. Los `.glb` originales de Josemi, en
`Desktop/thefogjuego/ModelosTheFog`; los assets descargados, en `Desktop/thefogjuego/AssetsDescargados` (los dos fuera
del proyecto y de git).

## 1. En qué se está trabajando

**A 25/11:** la primera entrega jugable (sección 0), que alarga el prólogo del 20/11 con las cámaras, la vuelta al
cuartel y la llegada de Fred. Para jugarla, igual que antes: construir la escena, abrir `Assets/Scenes/Bosque.unity`
y pulsar Play. Atajo nuevo en el editor: F12, ante el cuartel con el encargo de las cámaras hecho.

La escena del **bosque**: `Assets/Scenes/Bosque.unity`, aparte de Valdara. Sobre ella va la **primera versión jugable**
que pidió Josemi el 19/11 por la noche, el prólogo:

Tarde del miércoles 11/11/1987: Daniel en la cabaña → **abre el diario** (ha vuelto a Valdara, tiene el título de
guarda forestal y vigilante y plaza en la torre de control) → **informativo en la tele** (temblores en Valdara, nieblas)
→ se acuesta → madrugada: **explosión y apagón** → comprueba que no hay luz (tele, radio, ventana) → linterna → bidón
junto a la furgoneta → **generador** en el costado de la cabaña → vuelven las luces de la casa y **las del sendero, poste
a poste, hacia la torre** → cabina → **llamada del cabo Salcedo por la emisora**: explosión en la mina, todo Valdara sin
luz ni teléfono → fin. Con misiones en pantalla, diario (J), mapa (M), walkie (T), subtítulos y sonido.

Para jugarla: construir la escena (sección 0), abrir `Assets/Scenes/Bosque.unity` y pulsar Play. WASD, ratón, Mayús
correr, **E** usar, **F** linterna, **J** diario, **M** mapa, **T** walkie, F1 ayuda, Esc suelta el ratón. En el editor,
F9/F10/F11 saltan a la madrugada, al generador y a la cabina. Con cualquier otra escena abierta, Play arranca
`TorreDaniel` (lo decide `Assets/Editor/Entorno/PlayArrancaJuego.cs`). Al reconstruir, el bosque pasa a ser la primera
escena de Build Settings; sigue sin conectar con Valdara ni con el menú.

La versión anterior de la escena (despertar sin luz → garrafa junto a la puerta → generador al pie de la torre → cámaras
→ emisora) queda sustituida por el prólogo; el monitor de cámaras sigue en la cabina, pero ya no es obligatorio.

## 2. Qué hay hecho en el bosque

- **Terreno, senderos, tres claros, árboles y hierba**, con el kit CC0 «Vegetation» de Elbolilloduro.
- **Casa de Daniel** (cabaña de troncos, se queda así): estufa de leña en la esquina y **cocina** (encimera con fregadero
  y cocina de gas) en la pared de la ventana. Puerta que se abre. **Escrito, pendiente de construir en Unity:** muebles
  de Josemi — cama de hierro, mesita con despertador y la linterna, librería con la maceta encima, escritorio con la
  radio antigua, el cuaderno y el detector del abuelo, corcho, radiador, ventana con cortinas, alfombra y bidón.
  (En la escena guardada aún están la cama, la mesilla, la cómoda y la mesa del pack.)
- **Torre de comunicaciones** con cabina amueblada: banco de trabajo con emisora, monitor de cámaras y partes, cama,
  estufa y archivadores. La cocina que traía el pack se pasó a la casa.
- **Generador**: en la escena guardada, al pie de la torre con manguera hasta la pata. **Escrito, pendiente de
  construir:** el modelo de Josemi, en el costado de la leñera de la cabaña, con la manguera hasta la pared de la casa.
- **Tendido eléctrico**: postes a lo largo del sendero con cuatro cables, acometida a la cumbrera del porche de la casa
  y bajada por la pata de la torre. **Escrito, pendiente de construir:** una luz por poste («Luz poste 0…4»), apagadas
  hasta que arranca el generador.
- **Interacción**: 15 objetos (examinar, recoger, generador, radio, monitor, puerta). **Escrito, pendiente de
  construir:** televisor sobre la encimera, cama y ventana usables, bidón fuera junto a la furgoneta.
- **Estética**: cámara pixelada a 540 de altura, tramado 0,15, paleta con «fidelidad» para que la niebla no se aplaste.
- **Primera versión jugable (20/11), escrita y sin probar:** director de la partida con fases y misiones, interfaz
  nueva (misión, subtítulos con hablante, diario, mapa, walkie, tele, tarjetas), sonido (pasos por superficie, ambiente,
  música, voces sintetizadas sin palabras) y el hueco para el vídeo del informativo. Todo en
  [docs/entorno/PRIMERA_VERSION.md](docs/entorno/PRIMERA_VERSION.md).

## 3. Cómo está montado (importante antes de tocar nada)

**La escena no se edita a mano: se genera con código.** Si mueves algo en el editor y luego reconstruyes, se pierde.

- Constructores, en `Assets/Editor/Entorno/`:
  - `BosqueBuilder.cs` — terreno, senderos, árboles, hierba.
  - `BosqueAsentamiento.cs` — casa, torre, generador, muebles y enseres (aquí se recoloca cada objeto).
  - `BosqueTendido.cs` — postes, cables, luces del sendero y manguera del generador.
  - `BosqueComprobacion.cs` — el menú 3 (lista «OK / FALTA»; no cambia nada).
  - `RecursosFogPostprocessor.cs` — ajustes de importación del sonido.
- Menús de Unity:
  - `THE FOG → Bosque → 1. Importar kit de modelos` — solo si cambian modelos o texturas.
  - `THE FOG → Bosque → 2. Construir escena del bosque` — rehace y guarda la escena (semilla fija).
    Si la escena abierta tiene cambios sin guardar, no hace nada: reabrirla antes.
  - `THE FOG → Bosque → 3. Comprobar primera versión` — comprueba escena, recursos, vídeo y modelos opcionales.
- Scripts del juego, en `Assets/Scripts/Entorno/`: `FredLlegada` (va en `FRED`: llegada, dos golpes y espera; avisa
  por eventos), `FredEventos` (puente con los eventos de animación), `BosqueJuego` (va en Daniel: fases, misiones, mundo),
  `BosqueInterfaz` (toda la pantalla), `BosqueSonido` (todo el sonido), `BosqueGuion` (**todos los textos**),
  `MundoBosque` (medidas del constructor repetidas para el juego: **si se mueve algo en el constructor, cambiarlo
  también ahí**), `Accionable`, `VideoHueco`, `Interactuable`, `Examinable`, `Recogible`, `GeneradorBosque`,
  `RadioBosque`, `MonitorCamaras`, `PuertaAbatible`, `LuzParpadeo`.
- El juego no depende de campos cableados nuevos: encuentra los objetos por nombre o por componente («Televisor»,
  «Cama», «Ventana», «Linterna», «Garrafa de combustible», «Luz poste 0…4»…). No renombrarlos en el constructor.
- En `Asentamiento` y `Tendido` no se puede añadir ninguna llamada a `UnityEngine.Random`: recolocaría todo el bosque.
- Compilar sin abrir Unity: `bash tools/compilar_sin_unity.sh` (debe acabar en `COMPILA`).
- Herramientas de Blender (se ejecutan sin abrir Blender), en `tools/`:
  `bosque_split_pack.py` (vegetación), `bosque_split_edificios.py` (torre, cabaña, objetos),
  `bosque_cocina.py` (corta la encimera del pack para la cocina de la casa y el banco de la torre),
  `bosque_silueta.py`, `tripo_prepare.py` (prepara un `.glb` de Tripo para Unity), `tripo_prepare_usuario.sh` (prepara
  los modelos de Josemi; la tabla dice qué archivo es cada uno) y `maqueta/` (maqueta de la cabaña en Blender para
  comprobar colocaciones sin Unity, con las mismas coordenadas que el constructor; ya incluye la tele y la encimera).
  De la primera versión: `prepara_audio.py` (genera `Assets/Resources/Audio/`), `prepara_ui.py` y `genera_mapa.py`
  (generan `Assets/Resources/UI/`). Del 27/11: `mide_audio.py` (mide cualquier sonido: nivel y parecido a ruido
  blanco) y `prepara_audio_real.py` (grabaciones CC0 → `Assets/Resources/Audio/Real/`; **no relanzar
  `prepara_audio.py` sin mirar**: no toca `Real/`, pero sí rehace `Sint/`).
- Modelos: `Assets/Models/Retro/Bosque/` (kit) y `Assets/Models/Retro/Tripo/` (hechos con Tripo).
  Las carpetas `Bosque/Corregidos` y `Bosque/Tendido` las genera el constructor; no editarlas a mano.
- El pack original está en `ArtSource/Elbolilloduro/Vegetation/` (el `.zip` no se sube: es lo mismo comprimido).

## 4. Normas de Josemi

1. **Todo lo que se coloca es un modelo 3D.** Nada de cubos o formas sueltas haciendo de objeto.
2. **Si falta un modelo, no se inventa ni se sustituye por otro: se le pide a Josemi** con una lista concreta
   (qué es, tamaño, para qué) y él lo hace en Tripo AI. Los deja como `.glb` en `ArtSource/Tripo/`.
3. **Estética**: mezcla de MOLDRISE y No, I'm Not a Human. España rural de finales de los 80, gastado, desaturado,
   inquietante. No mezclar estilos. Más detalle en [docs/retro/README.md](docs/retro/README.md).
4. **La casa de Daniel se queda como cabaña de troncos.** No cambiarle las texturas.
5. **Commit solo cuando él lo pida.** Publicar en Discord (servidor THE FOG, canal `#avances`) solo cuando él lo pida.
6. Los créditos de Tripo son pocos (quedaban 70 el 19/11) y no puede comprar más.

## 5. Pendiente

**A 27/11, por este orden** (lo decidido con Josemi está en la sección 0):

0. **Pasar la prueba de Play** con la puerta, el sonido y la tablet nuevos, y que Josemi lo oiga y lo vea.
0. ~~Tablet de cámaras con «Reportar anomalía»~~: hecha el 27/11 por la tarde, sin ver en Play.
0. ~~Los dos ajustes de Fred y la conversación con opciones~~: hechos el 27/11 por la tarde, sin ver en Play. **Falta
   que Josemi corrija el texto** (`docs/entorno/CONVERSACION_FRED.md`).
0. **Interfaz según la guía:** hechos el 27/11 el reloj ámbar, el aviso junto al objeto con contorno, la pausa con
   confirmación y las notas (sin ver en Play). **Quedan el mapa a lápiz y el diario como cuaderno.**
0. **Muebles:** puestos dos con lo que había; la lista para Josemi está en `docs/entorno/MODELOS_PEDIDOS.md`.
0. **Corregir con Josemi** lo que saque la prueba de Play, el texto de Fred y lo que diga al verlo y oírlo.

**A 25/11, por este orden:**

1. **Fred con su malla: hecho y probado en Play el 26/11** (sección 0 quater). Quedan sus ajustes: cerrar los 15 mm
   entre la mano y la hoja y la postura al llamar (Josemi los quiere los dos, 27/11).
2. **La conversación con Fred, las tres decisiones y la anotación del diario** (Twine: «Fred llama», «Fred dentro»,
   «Fred fuera», «Fred se marcha»). `FredLlegada.AlTerminarLlamada` y `BosqueJuego.ObservoLaPista` ya están para eso.
3. **Una partida a mano y con sonido** de la primera entrega (ver «Sin probar» en la sección 0).
4. Modelos de Josemi que siguen sin hacer (tabla de abajo): bombilla del techo, farola del sendero, diario, walkie,
   mapa de pared, cuadro eléctrico, televisor y emisora definitivos, y los definitivos de interruptor y aplique.

Lo que sigue es la lista del 20/11:

**Lo primero: probar la primera versión en Unity** (sección 0) y corregir lo que salga. Qué mirar con más cuidado:
[docs/entorno/PRIMERA_VERSION.md](docs/entorno/PRIMERA_VERSION.md), apartados 8 (limitaciones) y 9 (colocaciones a ciegas).

**Esperando modelos de Josemi** (tabla completa, con para qué sirve cada uno, en
[docs/entorno/PENDIENTE_BOSQUE.md](docs/entorno/PENDIENTE_BOSQUE.md)). El nombre de carpeta es
`Assets/Models/Retro/Tripo/<carpeta>/<carpeta>.gltf`; el frente del modelo, mirando a −X. Los diez primeros los coloca
el constructor solo en cuanto existan; sin ellos no pone nada en su lugar (salvo tele y emisora, que usan un modelo
provisional de Poly Haven, ya decidido).

| # | Modelo | Carpeta | Tamaño | Para qué |
|---|---|---|---|---|
| 1 | Farola de camino | `farola_camino` | 4,5–5 m de alto | Las luces del sendero hacia la torre (hoy salen del poste, sin lámpara) |
| 2 | Televisor de tubo, años 80 | `televisor_80` | máx. 40 × 40 × 35 cm | La tele de la cabaña, en la encimera |
| 3 | Diario (cuaderno cerrado) | `diario` | 21 × 15 × 3 cm | Sobre el escritorio; se abre con E |
| 4 | Walkie (de pie, antena corta) | `walkie` | base 7 × 4 cm, 20 cm de alto | Sobre el escritorio |
| 5 | Mapa del monte, clavado | `mapa` | 60 × 45 cm | Pared junto a la puerta, por dentro |
| 6 | Interruptor antiguo | `interruptor` | 8 × 8 × 4 cm | Pared junto a la puerta; comprobar el apagón |
| 7 | Cuadro eléctrico | `cuadro_electrico` | 40 × 50 × 12 cm | Fachada del generador, por fuera |
| 8 | Bombilla colgante | `bombilla` | 25 cm (mejor 55 con el cable) | Techo de la cabaña |
| 9 | Aplique de exterior | `aplique` | 35 cm | Luz del porche |
| 10 | Emisora de base con micrófono | `emisora` | 35 × 15 × 30 cm | Banco de la cabina de la torre |
| 11 | Retrete exterior (caseta de tablas) | `retrete_exterior` | 1,1 × 1,1 × 2,2 m | El baño, detrás de la casa. **Sin sitio escrito todavía** |
| 12 | Palanganero | `palanganero` | 1,3 m de alto | Asearse dentro de la casa. **Sin sitio escrito** |
| 13 | Palomilla de acometida (dos aisladores) | `palomilla` | 40 cm | Donde los cables llegan a la casa y a la torre. **Sin sitio escrito** |

Opcionales: banco para el porche, tajo de cortar leña con hacha, señal oxidada del sendero.

**El vídeo del informativo:** `Assets/StreamingAssets/Video/noticia_valdara.mp4`, 65 segundos; tiempos y frases en el
`LEEME.txt` de esa carpeta. Sin él se ven rótulos con subtítulos.

**Decisiones de la primera versión que Josemi tiene que revisar** (las mismas 19 de PRIMERA_VERSION.md, apartado 10):

1. Generador junto a la cabaña (costado de la leñera), no al pie de la torre; se quitan sus bidones decorativos; la
   manguera va a la pared de la casa.
2. Bidón fuera, junto a la furgoneta.
3. La tele va en la encimera (se mueven tres latas); es `television_02` hasta que exista `televisor_80`.
4. Luces del sendero: una por poste, sin modelo de lámpara hasta que exista `farola_camino`.
5. Año 1987, miércoles 11 → jueves 12 de noviembre; la primera versión es el prólogo.
6. Policía Municipal: cabo Benigno Salcedo. Cadena inventada «Cadena Regional». La torre es «torre de control» /
   Puesto Forestal 03.
7. Walkie con T, mapa con M, diario con J; el walkie solo alcanza el pueblo a través del repetidor de la torre.
8. Final con apagón (`BosqueGuion.FinalConApagon`); con `false`, corte directo a negro.
9. Voces sintetizadas sin palabras (`BosqueSonido.VolumenVoces = 0` las apaga).
10. Música CC BY-SA (Rest!) incluida y acreditada; borrar `Assets/Resources/Audio/Musica/` la quita sin romper nada.
11. `Bosque.unity` pasa a ser la primera escena de Build Settings al reconstruir.
12. El monitor de cámaras ya no es obligatorio; la silueta del sendero no se mueve: queda bajo la luz del poste 2.
13. La cama se puede usar desde que el informativo llega a «El tiempo»; el resto se oye sobre negro.
14. Módulos añadidos al manifest: `video`, `imgui`, `imageconversion`.
15. Dos circuitos de luz: por la tarde solo lucen bombilla, porche y cabina (red del pueblo); sendero, pie de torre y
    generador son el circuito de emergencia y se encienden al arrancar el generador.
16. El informativo es la «última edición» y acaba en «Despedida y cierre»; el cabo es «MUNICIPAL» en los subtítulos
    hasta que dice su nombre.
17. Los pensamientos nuevos de Daniel van en primera persona; las notas que ya estaban siguen en segunda.
18. La tarjeta final acredita interfaz y música sin direcciones web (están en `docs/entorno/ASSETS_EXTERNOS.md`).
19. Durante la llamada Daniel no puede andar ni abrir diario, mapa o walkie; después tiene 20 s antes del final.

**Otras decisiones que tiene que tomar Josemi:**

- Baño fuera (retrete detrás de la casa y palanganero dentro; es la propuesta) o dentro (harían falta inodoro, lavabo,
  ducha y una casa más grande).
- La cama de la cabina de la torre: se queda o se quita.
- Aprobar o corregir la biblia narrativa: [docs/lore/biblia_narrativa_propuesta_1.md](docs/lore/biblia_narrativa_propuesta_1.md).
  Los textos del juego (cuaderno, radio, hoja de mantenimiento, transmisión) salen de ahí.
- Conectar el bosque con Valdara y con el menú (en Build Settings entra solo al reconstruir).

- De los modelos de Josemi del 19/11: qué hacer con el **radiador** (no cuadra con una cabaña de estufa de leña; está
  colocado bajo la ventana), la **pila de litio** (rótulo moderno; sin colocar), el modelo **«libros»** (trae piezas
  flotando; sin colocar: rehacerlo o separarlo en piezas con Blender) y la **planta** (sin colgador; va sobre la librería).

**Sin comprobar:** todo lo de la sección 0. Nada de la tanda del 19/11 noche (muebles) ni de la del 20/11 (primera
versión) se ha visto en Unity: los muebles y la tele, solo en maqueta de Blender; el resto, solo compilado. Tampoco se
repitió la prueba completa en Play tras el retoque anterior de la mesa.

**Se deja como viene en el pack:** en la cabina de la torre hay cinco archivadores que tapan media ventana.

## 6. Avisos para quien use una IA con Unity (MCP)

- **Unity en modo batch necesita Unity Hub abierto.** Sin él, `Unity.exe -batchmode …` acaba con «No valid Unity
  Editor license found» y código 198. Abrir el Hub (no hace falta tocar nada en él) y repetir.
- La prueba automática se lanza **con ventana** (sin `-batchmode`): `-executeMethod TheFog.EditorTools.BosquePrueba.Ejecutar`
  (entera, sin atajos, unos 9 minutos) o `…BosquePrueba.EjecutarFinal` (solo el final, con el atajo F12). Mientras
  corre no hay que guardar scripts: Unity recompilaría a media partida.
- Al entrar en Play desde la IA, poner `Application.runInBackground = true`; si no, con Unity sin foco los fotogramas no
  avanzan y las capturas salen con el rótulo de inicio atascado.
- Las capturas de comprobación van a `docs/capturas/` con el nombre `bosque_NN_descripcion.png`.
- En el código que se ejecuta desde la IA hay que escribir `UnityEngine.Object`, no `Object`.

## 7. Otras escenas del proyecto

- `TorreDaniel.unity` — Valdara: casa de Daniel, monte y pueblo (estética MOLDRISE). Es la primera de Build Settings.
- `PuestoDaniel.unity` — turno de noche en la torre, con cámaras y anomalías. Ver [docs/puesto-daniel.md](docs/puesto-daniel.md).
- `DanielRoom.unity`, `FirstPlayable.unity` — prototipos anteriores.

Cómo abrir el proyecto en otro ordenador: [docs/ABRIR_EN_CLASE.md](docs/ABRIR_EN_CLASE.md) (hace falta Git LFS).

## 8. Cómo mantener este archivo

Al terminar cada tanda: cambiar la fecha de arriba, actualizar las secciones 2 y 5, añadir la entrada del día al diario
(`docs/entorno/README.md`) y subirlo todo a GitHub en el mismo commit que el trabajo.
