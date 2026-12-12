# Hilo «Interfaz» (`claude/interfaz`)

Rama `claude/interfaz`, sobre `claude/demo-completa`. Sin PR. Encargo: guion `docs/coordinacion/guion/VISTAS_E_INTERFAZ.md`,
apartados 3 (el diario y las hojas) y 4 (la interfaz). Petición de Josemi: «que el diario parezca un diario real, y las
hojas; que la interfaz deje de estar hecha a cubitos: más detallada pero simple, a juego con la estética».

**Nada de esto se ha visto en Unity.** Aquí no hay Unity: el código está escrito y compilado contra esbozos de
UnityEngine (`tools/menu/comprobar.sh`, `tools/dialogos_2/comprobar.sh`).

| Pieza | Escrito | Compilado (esbozos) | Probado en Unity |
|---|---|---|---|
| 1 · Estilo común (`Assets/Scripts/Interfaz/PapelFog.cs`) | sí | sí | **no** |
| 2 · El diario (`LibretaFog.cs`) | sí | sí | **no** |
| 3 · Las hojas (`OpcionesFog.cs`, `PantallaPartida`, nota, `HojaCabana`) | sí | sí | **no** |
| 4 · La interfaz (`RotulosFog.cs`, HUD, diálogos, menús) | sí | sí | **no** |

## 1. Estilo común

`Assets/Scripts/Interfaz/PapelFog.cs` (espacio de nombres `TheFog.Interfaz`), estático, sin estado de partida:

- **Papel** (`PapelFog.Hoja`): cuartilla cuadriculada, hoja de libreta (con la sombra del lomo), papel hueso, papel de
  carta con membrete (doble filete verde), papel cebolla (fino, con pliegues), cartulina de esquela (filete de luto y
  cruz) y la tapa de hule negro. Generado por código con semilla fija (`System.Random` y un hash propio, nunca
  `UnityEngine.Random`) a la resolución del kit (un texel = «e» píxeles, la rejilla de 240 px de alto de todo el
  juego), filtro Point. Fibras, manchas grandes, motas de óxido, cantos irregulares algo más oscuros, esquinas comidas en
  diagonal (no redondeadas). Sombra en la mesa **tramada** (cuatro niveles de Bayer: nada de difuminado moderno), la
  hoja algo girada y la luz cálida del flexo por la izquierda.
- **Texturas de una persona**: si existen en `Resources/Retratos/` `diario_tapa`, `diario_hoja`, `papel_cuartilla`,
  `papel_hueso`, `papel_membrete`, `papel_cebolla` o `papel_cartulina`, se usan en lugar de las generadas.
- **Letra**: `SpecialElite` para lo oficial (máquina). Para Daniel, Sofía y el abuelo, una manuscrita: el proyecto
  **no trae ninguna**, así que se busca primero `Resources/Fuentes/Manuscrita-Regular` (o `Manuscrita`), luego una del
  sistema (Ink Free, Segoe Print —vienen con Windows—, Bradley Hand, Noteworthy) y, si no hay, la de máquina. Tinta:
  grafito (Daniel), azul de bolígrafo (Sofía), negra desvaída y temblona (el abuelo). `PapelFog.Escribir` engorda el
  trazo del lápiz medio píxel.
- **Lápiz**: trazo con grano de grafito, subrayado ondulado (con repaso), círculo a mano (una vuelta y algo más, que no
  cierra encima), la línea que se borra (raya de tiempo; lo borrado deja rastro de goma y la punta tiembla al final, sin
  colores de alarma), tachón en zigzag, mancha de café (anillo) y borrón de grafito, tira de celo.
- **La tecla**: tecla redonda de máquina de escribir, de 13 × 13 texels (aro de metal con brillo, cara negra), con la
  letra en `SpecialElite`.
- **Qué papel lleva cada carta** (`PapelFog.PapelDeCarta(id, papel)`): campo opcional `papel` de la carta y, si no lo
  tiene, por su id (`*esquela*` → cartulina; `*bando*`, `*expediente*`, `*_parte*`, `cierre*` → papel cebolla;
  `*vertice*`, `*gobierno*` → membrete; el resto, cuartilla de Daniel).

## 2. El diario

`Assets/Scripts/Interfaz/LibretaFog.cs`; lo llama `BosqueInterfaz.DibujaDiario` (tecla J, y el diario de la conversación
de Fred). Cambia solo el dibujo: qué página se ve, las teclas, el sonido del papel y las marcas de leído siguen en
`BosqueInterfaz`/`BosqueJuego` como estaban. Si la libreta fallara al dibujarse, sale la hoja de antes y un aviso.

- **La libreta abierta** sobre la mesa, un pelo girada: tapas de hule negro con las esquinas peladas, la goma colgando por
  la derecha, el lomo hondo con sus puntadas, los cantos de las hojas que engordan del lado leído.
- **Las hojas**: cuadriculadas, amarillentas, más oscuras hacia el lomo. A la derecha, la entrada que toca; a la
  izquierda, la anterior (en la primera, la guarda con «Daniel» subrayado y «Valdara, 1987», de `DiarioSubtitulo`).
  Fecha a lápiz subrayada; texto con la letra de Daniel, que baja de tamaño si no cabe; número de página en la esquina.
- **Detalles**: un borrón de grafito en una de cada tres hojas; en una de cada cuatro, una palabra tachada tras la
  fecha; la **mancha de café** (anillo) siempre en la hoja del lunes 9; si `borro_03`, el **resto de la hoja arrancada**
  junto al lomo en la hoja que sigue a la última del jueves 12 (la noche de la cinta); si `d_marcha`, el **billete del
  coche de línea** («VALDARA - VALLADOLID», «3-IX-1973», picado) pegado con dos tiras de celo en «Cosas que no cuento».
  Nada lo explica. Las banderas se leen por el contrato (`ServicioPartida.Estado.Cumple`), sin escribir nada.
- **«Cosas que no cuento»** (la hoja sin fecha): título centrado y subrayado dos veces; un renglón por cosa; lo que aún
  no se sabe, una raya de lápiz en blanco en vez de los guiones bajos.
- **Pasar página**: la hoja gira sobre el lomo (se estrecha y se abre al otro lado) en 0,32 s con un negro corto a
  mitad. El sonido del papel ya lo pone `BosqueJuego`.
- **Pie**: «[A] [D] pasar página [E] cerrar» con cada tecla dibujada como tecla de máquina de escribir.

## 3. Las hojas

- **Cartas de evento** (`PantallaPartida.DibujaCarta`): una sola hoja, más ancha, en el papel de su origen
  (`PapelFog.PapelDeCarta`: campo opcional `papel` de la carta —nuevo en `CartaDatos`, el motor no lo usa— o, si no lo
  tiene, por el id). En cuartilla, todo con la letra de Daniel a lápiz (el origen apuntado en minúscula en la esquina y
  el título subrayado); en membrete, papel cebolla o cartulina, a máquina (`SpecialElite`), con el origen en la cabecera.
  Hoja algo girada (cada carta, siempre igual), sombra tramada y luz del flexo. Alucinaciones: el papel un pelo más verde
  y la tinta doble, como antes.
- **Las opciones no son botones** (`OpcionesFog`): van apuntadas a lápiz en el margen derecho de la hoja, tras una raya
  de margen (si la pantalla es estrecha, debajo del texto). La marcada se va rodeando con un círculo a lápiz (0,22 s); las
  que no se pueden elegir, apuntadas y tachadas. Al elegir, el resultado se escribe a lápiz bajo el texto y en el margen
  queda solo la elegida, **rodeada**. La prisa: la línea de lápiz que se va borrando, bajo las opciones.
- **La madrugada** (`DibujaPagina`): cuartilla con la letra de Daniel, título subrayado y la fecha a un lado.
- **La puerta de noche**: las opciones, líneas a mano sobre lo oscuro, sin panel, con la marcada subrayada; el círculo
  de la mirilla lleva encima la lente sucia (`RotulosFog.BordeMirilla`, ver apartado 4).
- **Notas** (`BosqueInterfaz.DibujaNota`): papel hueso mecanografiado, con una raya a máquina bajo el título.
- **Cartas de Sofía y cosas de Daniel** (`HojaCabana`): carta 1 de Sofía en cuartilla, la 3 y la 4 en papel de carta,
  con su letra (azul, redonda, más grande); el borrador de Daniel (carta 2) en la hoja de su libreta; la carta 5 y el
  resto, de Daniel. Lo tachado, con una raya de lápiz torcida. Opciones apuntadas en una cuartilla al lado (o, si hay
  imagen, a mano bajo ella).
- **Pies de teclas** en todas estas pantallas: `[E]`, `[A]`… como teclas de máquina de escribir.

## 4. La interfaz

| Elemento | Antes | Ahora |
|---|---|---|
| «[E] acción» | Recuadro con la E | Tecla redonda de máquina de escribir, la acción en minúscula a su lado, sin caja, y una línea fina debajo que se apaga (`RotulosFog.Accion`). Mismo sitio (junto al objeto) |
| Subtítulos | Caja del kit | Sin caja: blanco roto con sombra fina y una penumbra suave detrás (sin bordes, para que se lea sobre la niebla clara del día); el hablante en versalitas pequeñas y espaciadas, con su color; la etiqueta de origen a máquina. Mismas medidas (los pensamientos se siguen apoyando encima) |
| Opciones de conversación | Lista en un panel | Líneas a mano (letra de Daniel, blanco roto) sin panel, en el margen inferior, numeradas; la marcada subrayada a lápiz. En `BosqueInterfaz` (Fred) y en `DialogoPantalla` (sobre la imagen 2D) |
| Raya de tiempo | Barra | Línea de lápiz que se va borrando de derecha a izquierda; lo borrado deja rastro de goma y, al final, la punta tiembla (sin rojo) |
| Tarjetas de día y hora | Texto centrado | Rótulo de telediario viejo: franja negra a lo ancho, fecha en mayúsculas y hora en blanco, filetes finos, líneas de exploración, la línea de barrido que baja y un temblor de sincronía al entrar (`RotulosFog.Telediario`). Si el pie tiene varias líneas (los créditos del final), va debajo como antes |
| Notificaciones | Texto ámbar | La esquina de una cuartilla con un clip que asoma por el borde derecho, con la palabra a lápiz y la tecla dibujada (`RotulosFog.Notificacion`) |
| Misión | Panel del kit | Una nota a lápiz en un trozo de cuartilla, arriba a la izquierda; «nueva misión» en rojo de lápiz; al cumplirla, el título se tacha |
| Reloj | Dígitos VT323 sobre caja | La hora a máquina, sin caja, con una raya fina debajo |
| Accesos | Iconos de píxel | Tecla y palabra («[J] diario»); lo nuevo, en ocre y con la tecla latiendo |
| Mirilla | Círculo | Lente de 96 × 96 encima: aro de latón, anillo de refracción, polvo, una huella de dedo y un reflejo frío (`RotulosFog.BordeMirilla`), en cartas, puerta de noche y diálogos |
| Pensamientos | Barlow | Letra de Daniel (manuscrita) |
| Pausa de respaldo del bosque | Marco y triángulo | La marcada, subrayada a lápiz |

**Menús** (`PantallasMenu`, `PintorMenu`, del hilo guardado-menu): la lista del menú principal y de la pausa, los
ajustes, las preguntas y los avisos van en **hojas de la libreta** (cuadriculadas, sin girar para que el ratón acierte),
escritas a lápiz con la letra de Daniel; la opción marcada se rodea a lápiz (se dibuja en 0,22 s al moverse); las que no se
pueden elegir, tachadas. El título («THE FOG», «PAUSA», «AJUSTES») pasa a máquina. Los rectángulos del ratón salen de lo
pintado. El pie de teclas, con las teclas dibujadas. **Cierre de la demo** (`PantallaCierre`): la posdata de Sofía sale en
papel de carta generado con **la letra de Daniel**, como pide `CARTAS_SOFIA.md` (antes, a máquina sobre un rectángulo).

Fuentes: la Barlow sale de la interfaz del bosque y de los diálogos; queda la de máquina (`SpecialElite`) y la
manuscrita; `VT323` solo en la tablet, el walkie y la emisora.

## Archivos tocados

- Nuevos: `Assets/Scripts/Interfaz/PapelFog.cs`, `Assets/Scripts/Interfaz/LibretaFog.cs`, este informe.
- `Assets/Scripts/Entorno/BosqueInterfazPantallas.cs` (`// Hilo interfaz:`): `DibujaDiario` llama a la libreta; la nota,
  en papel hueso; el pie de las pantallas, con teclas.
- `Assets/Scripts/Integracion/PantallaPartida.cs` (`// Hilo interfaz:`): dibujo de carta, madrugada y opciones de la
  puerta; `PapelDeCarta(id, papel)`; recuerda el texto de la opción elegida para rodearla (no cambia qué se elige).
- `Assets/Scripts/Cabana/HojaCabana.cs` (`// Hilo interfaz:`): papel, letra, tachado y opciones.
- Una línea `pantalla.PapelDeCarta(c.id, c.papel)` antes de `MostrarCarta` en `EnganchePartida.cs`, `EngancheCabana.cs`,
  `EstanciaValdara.cs` y `EnganchesPueblo.cs`; campo `papel` en `CartaDatos` (`DatosPartida.cs`); su esbozo en
  `tools/valdara_degrada/ComprobarUnity/Externos.cs`.
- Nuevos: `Assets/Scripts/Interfaz/OpcionesFog.cs`, `Assets/Scripts/Interfaz/RotulosFog.cs`.
- `Assets/Scripts/Entorno/BosqueInterfaz.cs` (`// Hilo interfaz:`): fuentes, aviso, reloj, pista, accesos, misión, tarjeta,
  pensamientos, opciones, subtítulos y la marca de la pausa de respaldo.
- `Assets/Scripts/Dialogo/DialogoPantalla.cs` (`// Hilo interfaz:`): fuentes, opciones, líneas sin caja y la lente de la mirilla.
- `Assets/Scripts/Menu/PintorMenu.cs`, `PantallasMenu.cs`, `PantallaCierre.cs` (`// Hilo interfaz:`): hojas de libreta, letra,
  marca a lápiz, pie con teclas, posdata.
- Herramientas: `Interfaz/` añadido a los `ComprobarUnity.csproj` de `menu`, `dialogos_2`, `cabana` e `integracion`;
  `Font.GetOSInstalledFontNames` añadido a los esbozos de `menu` e `integracion`.
- `docs/coordinacion/HILOS.md`: fila del hilo.

## Cómo probarlo en Unity, paso a paso

1. Abrir el proyecto (Unity 6000.6.8f1) y esperar a que compile. Si hay errores en `Assets/Scripts/Interfaz/` o en las
   líneas `// Hilo interfaz:`, el esbozo mintió: apuntar archivo y línea.
2. **Menú principal** (escena `Menu`): la lista en una hoja de libreta a la izquierda, a lápiz; mover con W/S, ratón y
   cruceta: el círculo se dibuja alrededor de la marcada. Ajustes y «Nueva partida» (pregunta): también en hojas.
   Comprobar que el ratón acierta en cada opción.
3. **Bosque**, Play. Prólogo: abrir el diario (J). Debe verse la libreta abierta (tapas negras, goma, lomo, cuadrícula) con
   la guarda «Daniel» a la izquierda y la primera entrada a la derecha. A/D: la hoja gira sobre el lomo con un negro corto y
   el sonido del papel. La hoja del lunes 9 lleva la mancha de café. Leer bien a 960 × 540 (Ajustes → resolución).
4. HUD: mirar un objeto usable: tecla redonda «E» y la acción en minúscula con su línea fina, sin caja. La misión, nota a
   lápiz arriba a la izquierda; al cumplirla, se tacha. Las pistas («Nueva entrada en el diario [J]»): esquina de papel con
   clip a la derecha. El reloj y los accesos, sin caja.
5. La tele y el walkie: el subtítulo sin caja, con el hablante en versalitas y la etiqueta de origen; legible sobre la
   nieve de la tele y sobre la niebla clara de día.
6. Fred en el porche: las opciones a mano, sin panel, la marcada subrayada; 1–4, W/S, E y mando como siempre.
7. Tras Fred, la tarjeta del jueves: franja negra de telediario con la línea de barrido.
8. **Cartas** de los días: hoja en su papel (la mayoría, cuartilla con la letra de Daniel; el bando de Valdara en papel
   cebolla a máquina; las esquelas en cartulina con filete negro); opciones en el margen derecho, la marcada rodeada; tras
   elegir, el resultado a lápiz y la elegida rodeada. Una carta con prisa (`puerta_dos_golpes`): la línea de lápiz se borra.
   Una alucinación: papel algo verde y tinta doble.
9. **Puerta de noche**: opciones a mano sobre lo oscuro; al mirar, el círculo con la lente sucia (polvo, huella, reflejo).
10. Madrugada: cuartilla a lápiz. Escritorio de la cabaña: carta 1 de Sofía en cuartilla con letra azul; carta 2 (borrador)
    en la hoja de la libreta con los tachados a lápiz; la lata, con las opciones en una cuartilla al lado.
11. Con `borro_03` (borrar la cinta en `camaras_figura_03`): en el diario, el resto de la hoja arrancada junto al lomo.
    Con `d_marcha` (mirar el despertador dos veces): el billete pegado en «Cosas que no cuento».
12. Pausa (Esc): hoja de libreta; Ajustes → subtítulos grandes: las opciones de las conversaciones crecen también.
13. Cierre de la demo con posdata: papel de carta con la letra de Daniel.
14. Prueba automática `THE FOG → Bosque → 4`: debe pasar igual (no cambia ningún comportamiento); mirar las capturas.

## Comprobaciones hechas sin Unity

- `bash tools/menu/comprobar.sh 300`: 0 errores de tipos, 11.583 comprobaciones del guardado con 0 fallos, simulador 0
  avisos y 200/200 guardados idénticos: **TODO BIEN**.
- `bash tools/dialogos_2/comprobar.sh`: **TODO BIEN** (compila y DIÁLOGOS BIEN).
- `bash tools/valdara_degrada/comprobar.sh`: **TODO BIEN**.
- Simulador (`tools/simulador_partida`, 2.000 partidas): 86 cartas, **0 errores** de datos, 0 avisos, 200/200 idénticos.
- `tools/integracion/comprobar.sh` y `tools/cabana/comprobar.sh` ya no compilaban antes de este hilo (lo dice el
  informe de diálogos 2); no los he arreglado.

## Lo que no he podido comprobar (y riesgos)

- **Nada visto en pantalla.** Todo el aspecto está hecho a ojo, sin ver una imagen: tamaños, tonos del papel, fuerza de
  la cuadrícula, de la sombra tramada y de la luz del flexo, grosor del lápiz. Es lo primero que hay que mirar.
- **La letra a mano depende del sistema.** Sin fuente manuscrita en el proyecto, en Windows sale Ink Free o Segoe Print
  y en otros sistemas, la de máquina. Hasta que llegue una fuente propia, Daniel, Sofía y el abuelo se distinguen solo
  por la tinta y el tamaño.
- **Texto girado en IMGUI**: las hojas van giradas entre 0,3° y 1,8°. Unity gira bien las etiquetas, pero con filtro
  Point la letra puede verse algo dentada; si molesta, poner el ángulo a 0 (un número en cada llamada a `PapelFog.Hoja`).
- **Legibilidad a 540 px**: la letra mínima es 14–15 px; la de máquina (SpecialElite) es más ancha que la Barlow, así
  que subtítulos y misión ocupan más renglones. Los subtítulos ya no tienen caja: con la penumbra suave debería leerse
  sobre la niebla clara, pero hay que verlo.
- **Coste**: cada carta genera su hoja la primera vez que sale (hasta 312 × 206 texels): puede haber un tirón pequeño.
  El diario usa cuatro pares de hojas que se turnan.
- Los menús ya no usan la serif cursiva del título del hilo guardado-menu (lo pide la regla de dos fuentes del guion).
- La tablet, el mapa, el walkie y la tele conservan su aspecto (son pantallas de aparato); solo cambia su pie de teclas.
- La hoja arrancada se coloca tras la última entrada del jueves 12: es interpretación de «la de la noche del 11».
- Los rótulos del billete («VALDARA - VALLADOLID», «3-IX-1973») están en el código (son lo impreso en un objeto, del
  guion `PASADO_DANIEL.md`); si se prefiere, se pasan a datos.

## Lo que pido

- **Una fuente manuscrita con licencia libre** para la letra de Daniel (pequeña y recta) y, si puede ser, otra para
  Sofía (redonda y rápida). Candidatas OFL de Google Fonts, para que una persona las revise y descargue: *Nanum Pen Script*,
  *Reenie Beanie*, *Caveat*, *Shadows Into Light Two*. Dejarla en `Assets/Resources/Fuentes/Manuscrita-Regular.ttf` con
  su licencia al lado; el código la coge sola. No he descargado nada.
- **Texturas pintadas por una persona** (opcionales, el código las usa si están): `diario_tapa`, `diario_hoja`,
  `papel_cuartilla`, `papel_hueso`, `papel_membrete`, `papel_cebolla`, `papel_cartulina` en `Assets/Resources/Retratos/`
  (PNG, filtro Point, sin mipmaps). Mientras, salen las generadas.
- **Sonidos** del guion (apartado 7) que tocan a este hilo: papel al pasar página (hoy suena el `Papel` de siempre) y lápiz
  (para el círculo de la opción elegida; hoy no suena nada nuevo).
- Al coordinador: decidir si la hoja arrancada va donde la he puesto y si las cartas que deberían ir con membrete
  (Vértice, Gobierno Civil) llevan ya `"papel": "membrete"` en sus datos; ninguna carta actual lo tiene.

## Una sola pantalla con texto a la vez (coordinador, 2/12/2026)

Josemi: «los textos de la tele, la ventana y el diario se solapan». Causas: la vista 2D (`VistaFog`) y las hojas del escritorio
(`HojaCabana`) pintaban a la misma profundidad (-20); con la vista abierta, J/M/T/C seguían abriendo el diario, el mapa, el
walkie o la tablet debajo, y mientras la vista fundía se veía el HUD (pensamientos, subtítulos, misión, rótulo de «mirar»).
Arreglo (`Assets/Scripts/Interfaz/PantallaUnica.cs`):
- Al abrirse una vista se cierran la hoja del escritorio y la pantalla modal del bosque.
- Mientras se ve una vista (abierta o fundiéndose) o una hoja, `BosqueInterfaz` no pinta texto (solo el negro y la pausa) y
  `HojaCabana` no pinta ni lee teclas bajo la vista.
- J, M, T y C no abren nada con una vista o una hoja delante.
Compilado contra esbozos (vistas, cabaña, diálogos 2 y menú: TODO BIEN). **No probado en Unity**: mirar por la ventana, ver la
tele y pulsar J dentro; abrir una carta de Sofía y mirar la ventana después.

## 2/12/2026 · La tele se pausa con otra pantalla abierta (decisión de Josemi)

El informativo del prólogo seguía corriendo mientras se miraba por la ventana o se leía el diario: se pisaba con lo que
piensa Daniel y el jugador se perdía la noticia de la mina. Ahora, mientras haya otra pantalla abierta (una vista que no
sea la tele, o una hoja de la cabaña), el informativo se queda parado donde iba: el vídeo se pausa (`VideoHueco.Pausar`),
o la voz de respaldo baja a cero, y el tiempo de cada frase no corre. Al cerrar, sigue, y la frase que se quedó a medias
vuelve a salir con el tiempo que le quedaba. Mirar la tele en su vista no la para (`VistaFog.VisibleSinTele`).

Archivos: `Entorno/BosqueJuegoFases.cs` (`EsperaTele`, `PausarTele`), `Entorno/VideoHueco.cs`, `Vistas/VistaFog.cs`.
Compilado contra esbozos; no probado en Unity. Cómo probarlo: en el prólogo, con el informativo en marcha, abrir la
ventana unos segundos y cerrarla: el presentador debe seguir en la misma frase, sin saltarse ninguna.
