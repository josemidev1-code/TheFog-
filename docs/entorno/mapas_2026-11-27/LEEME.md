# Mapas del código (27/11/2026) y notas para lo que sigue

Material de relevo de la sesión del 27/11. **El estado del juego está en [RELEVO.md](../../../RELEVO.md), sección 0**;
esto es lo que esa sesión averiguó y pensó y todavía no está hecho.

## Los mapas

Siete lecturas a fondo del código, una por subsistema, con rutas y líneas: `camaras.md`, `interfaz.md`, `fred.md`,
`casa.md`, `prueba.md`, `sonido.md` y `puerta.md`. Cada una trae: cómo funciona, problemas, dónde tocar, riesgos y
dudas para Josemi.

- **Son de antes de los cambios del 27/11.** `puerta.md` y `sonido.md` describen lo que ya se arregló (valen como
  historia). En los demás, los números de línea de `BosqueJuego*.cs`, `BosqueSonido.cs` y `BosqueAsentamiento.cs` se
  han movido unas decenas de líneas: buscar por nombre de función.
- Costaron mucho cupo de uso. **Leer solo el del bloque que se vaya a hacer**, no todos.
- Nadie abrió Unity para escribirlos: lo que dicen sale de leer el código.

## La guía de interfaces de Josemi

`Atlas de interfaces` (17/11/2026, 16 páginas). El PDF no se puede leer directamente; está convertido a imágenes en
`C:\Users\josem\Desktop\Proyectos\TheFogJuego\referencias\guia_interfaces\p01.png … p16.png` (se rehace con
`tools/pdf_a_png.ps1`, que usa el lector de PDF de Windows). Resumen:

- **Pausa** (p02): sobre la vista congelada, niebla desde las esquinas; «PAUSA» en serif cursiva beige; Reanudar
  (seleccionada: marco fino y triángulo), Opciones, Volver al menú principal (pide confirmación).
- **Tablet de cámaras** (p03, p07, p09): Daniel sostiene una tablet rugerizada y el entorno se ve alrededor. Cabecera
  «EN DIRECTO» y «PILAS 68 %»; lista de cámaras a la izquierda (Casa de Dani, Mina…); imagen limpia; botón «REPORTAR
  ANOMALÍA»; hora. Pestañas Cámaras / Avisos (avisos con su hora: anochece, anomalía vista, amanece). La tablet vibra y
  zumba cuando algo cambia y el jugador revisa las cámaras para ver dónde. El tutorial: abrir la tablet, cambiar de
  cámara y reportar (una luz de la mina que se apaga).
- **Mapa de Valdara** (p04): plano de papel a lápiz (pueblo, mina, hospital, granja, casa de Dani, torre, puente).
- **Interacción** (p05): contorno blanco fino en el objeto mirado y la tecla E en un recuadro al lado.
- **Reloj del turno** (p06): reloj digital ámbar arriba a la derecha.
- **Lectura de notas** (p08): hoja mecanografiada en la mano, a la izquierda; a la derecha, el texto en el idioma
  elegido sobre niebla; Esc cierra.
- **Cargar partida** (p10), **créditos según el desenlace** (p11), **confirmación de salida** (p12, «Cancelar»
  seleccionado).
- **Diario** (p13): cuaderno abierto en primera persona, iluminado con la linterna; separadores Guías, Apuntes y
  Pistas; letra manuscrita y dibujos.
- **Mochila** (p14): cuadrícula de casillas, cada objeto ocupa según su tamaño, Q gira.
- **Contador eléctrico** (p15): vista cercana del cuadro con palancas y contorno blanco en la que se puede usar.
- **Menú principal, Opciones y HUD** (p16, solo texto): marco fino, texto beige, triángulo de selección; Opciones en
  dos columnas (Juego, Audio, Vídeo, Controles, Accesibilidad); HUD con reloj ámbar y brújula arriba, iconos de mapa,
  mochila, tablet, diario y linterna abajo, resistencia y sigilo en las esquinas y aviso junto al objeto
  («E · Abrir puerta»).

## Notas para lo que sigue (propuestas de Claude: Josemi no las ha aprobado en detalle)

### Tablet de cámaras (Josemi eligió la portátil)

- Se coge en la cabina de la torre, donde hoy está el monitor (`MonitorCamaras`, en un televisor sobre el banco). Desde
  entonces se abre con una tecla en cualquier sitio. Teclas ocupadas: E, F, J, M, T, Q, F1, F9–F12.
- Dentro: W/S o flechas eligen cámara, A/D cambian de pestaña (Cámaras / Avisos), Espacio reporta, Esc cierra. La E
  deja de pasar de cámara.
- Imagen limpia: fuera el tinte verde, las rayas, la banda y el «03:1X REC» falso (todo eso se dibuja en
  `BosqueInterfazPantallas.DibujaMonitor`; **no borrar `Barrido()` ni `Nieve()`**, los usa la tele). Hora real con
  `BosqueJuego.HoraTexto()`. Sin fondo negro: el mundo se ve alrededor, algo oscurecido. Marco de la tablet dibujado en
  2D en esta primera versión; el modelo 3D en las manos habrá que pedírselo a Josemi.
- Mecánica: el encargo del cabo se cumple **reportando** en la cámara del camino de Valdara (hoy basta con mirarla
  2,5 s); reportar en la de la pista con Fred a la vista marca `ObservoLaPista`; reportar donde no hay nada, un aviso
  de «sin confirmar». Cada reporte queda en la pestaña Avisos con su hora. Mantener las propiedades
  `CaminoComprobado` y `ObservoLaPista`: la prueba de Play las lee.
- Pilas: bajan despacio con la tablet abierta; en el prólogo no deben agotarse.
- Los sonidos de la tablet ya tienen sitio en `BosqueSonido` (`TabletZumbido`, `TabletAviso`, `TabletError`).
- Volcar a PNG lo que ve cada cámara, sin interfaz, para poder revisarlo: en el editor, junto a
  `BosqueInforme.Capturas`; en la prueba de Play, con el patrón de `FotoExterior`.
- La prueba (`BosquePruebaDriver.cs`, tramo del monitor) cuenta pulsaciones de D y esperas de 4 y 9 s: hay que
  adaptarla; mejor que busque la cámara por `monitor.camValdara` y `monitor.camMina`.

### Los dos ajustes de Fred

- **Mano a la madera:** en Play la mano queda a 15 mm de la cara de fuera de la hoja. En `tools/fred_animaciones.py`,
  adelantar `CONTACTO` unos 13 mm hacia la madera (a lo largo de `-HOJA_NORMAL`), rehacer los pasos 5 a 7 de
  `ArtSource/Blender/Fred/LEEME.md` y medir en la prueba (tolera de −15 a +35 mm).
- **Postura:** se inclina mucho y la mano le tapa la cara. Sale de la altura del contacto (1,42 m) y de la inclinación
  del tronco. Propuesta: bajar el contacto a unos 1,28 m (pecho) y el tronco de 6 a 2–3 grados. La altura está en
  tres sitios que hay que cambiar a la vez: `CONTACTO` en `tools/fred_animaciones.py`, `1.42f` en
  `BosqueAsentamiento.Fred()` y `FredLlegada.ContactoPrevisto`. Mirar el resultado en imágenes
  (`tools/fred_vistas.py`, `tools/fred_foto.py`) antes de exportar.
- La puerta nueva no ha movido las referencias de Fred: el menú 3 sigue dando el contacto donde lo espera la animación.

### La conversación con Fred (la redacta Claude; Josemi corrige)

- Twine solo trae una frase de Fred («¿Todavía le quitas la corteza al pan?»), el recuerdo de Daniel («Al salir del
  colegio esperaba en su casa hasta que venían a buscarme. Me hacía bocadillos de chocolate») y las tres decisiones
  con su línea de diario. Están transcritas en `fred.md`.
- Propuesta: se habla con la puerta cerrada («UN HOMBRE» hasta que se da a conocer, luego «FRED»). Preguntas
  opcionales, una vez cada una: «¿Quién es?», «¿De dónde viene a estas horas?» («Del pueblo»: mentira, baja por la
  pista de la mina) y, solo si `ObservoLaPista`, «Había alguien en la pista de la mina. ¿Era usted?». Después, las
  tres decisiones: abrir (acogido), darle una manta sin abrir (manta) y no abrir (rechazado). Si Daniel no va a la
  puerta, Fred llama otra vez y acaba marchándose: cuenta como no abrir.
- Pegas a resolver: no hay manta ni forma de pasarla con la puerta cerrada (por la ventana, o con un fundido); con la
  puerta abierta Fred queda a un lado del vano; no hay animación de sentarse; a Fred no se le oye (voces apagadas).
- Técnica: no usar `bloqueado` (a los 90 s el guardián de cinemáticas acaba la partida); `walker.sinMover` como en la
  llamada; opciones dibujadas por `BosqueInterfaz` sin leer teclas, entrada en `BosqueJuego`; guardar el fotograma
  para que la E que abre no elija; cabecera de diario única (una repetida se descarta en silencio). Hoy la escena
  acaba en `BosqueJuego.PuertaBloqueada` → `Final()` y con un temporizador de 75 s: sustituir los dos.
- La skill `dialogue-systems` instalada cubre diálogos con ramas.

### Interfaz (lo que cabe en el prólogo sin sistemas nuevos)

Por orden de menos a más trabajo: reloj ámbar arriba a la derecha; aviso «E» en recuadro junto al objeto; pausa con
confirmación de salida; lectura de notas con la hoja a la izquierda; contorno blanco del objeto (sombreador, URP);
mapa a lápiz; diario como cuaderno. Mochila, guardado, contador, resistencia y sigilo son sistemas que no existen
todavía. Faltan dos tipografías (serif cursiva y manuscrita). La interfaz es IMGUI (`BosqueInterfaz`), dibujada a la
resolución de pantalla; el mundo va a 540 líneas con paleta.

### Casa y muebles

Interior de 9,13 × 4,62 m; del final de la encimera al fondo está casi vacía. `casa.md` trae las medidas, lo que hay
colocado, los modelos que ya están en el proyecto sin usar (Poly Haven: aparador, estantería, taburete, escoba,
bombona…; el paquete PSX con nevera, sofá y estante) y quince propuestas con tamaño y sitio (armario, nevera,
aparador, butaca, perchero, arcón, palanganero, reloj de pared, quinqué, flexo…). Lo que no exista en biblioteca se
le pide a Josemi con lista; el comando `/asset-spec` instalado da el formato de ficha. Ojo: la prueba de Play anda por
coordenadas fijas del interior, y Daniel despierta en (−5,7; 1,1) locales.
