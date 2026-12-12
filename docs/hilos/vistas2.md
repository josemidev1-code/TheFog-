# Hilo «Vistas 2» (`claude/desarrollo`)

Encargo: lo que Josemi vio en Unity la noche del miércoles, en la cabaña. La tele no daba señal. La ventana y el
calendario no hacían lo pedido. El menú de pausa de papel no le convencía. Pidió una imagen al mirar y, al segundo como
mucho, el texto de Daniel letra a letra, como si hablara.

**Nada de esto se ha visto en Unity.** Aquí no hay Unity.

| Pieza | Escrito | Compilado (esbozos) | Probado en Unity |
|---|---|---|---|
| 1 · Vistas siempre, también en el prólogo | sí | sí | **no** |
| 2 · Imágenes hechas por el juego (ventana, calendario, tele, bidón) | sí | sí | **no** |
| 3 · Ritmo: imagen, luego el texto letra a letra | sí | sí | **no** |
| 4 · Pausa nueva sin papel | sí | sí | **no** |

Comprobaciones: `tools/vistas/comprobar.sh`, `tools/menu/comprobar.sh` y `tools/dialogos_2/comprobar.sh` acaban en
TODO BIEN. El simulador (`tools/simulador_partida`, 2.000 partidas) da 0 avisos y 200/200 guardados idénticos.

## Qué cambia para quien juega

**Desde el primer momento (prólogo, miércoles 11) y durante los días**, la tele, la ventana y el calendario abren la vista:

1. La pantalla se va a negro y entra la imagen con un fundido corto.
2. Entre 0,8 s y 1 s después, abajo, entra el texto de Daniel letra a letra, a ritmo de habla, con pausas en comas y puntos. Usa la letra, el tamaño y el estilo de los subtítulos del juego (blanco roto, sombra fina, penumbra sin caja) y respeta Ajustes → Subtítulos.
3. E (o Intro, Espacio o A del mando) completa el texto. Otra pulsación cierra la vista; Esc cierra siempre.
4. La imagen no está congelada: se mueve uno o dos píxeles, muy despacio, como una cámara que respira.

**La tele en el prólogo** sustituye a la pantalla de antes (`ui.AbrirTele`):
- Antes del informativo sale el final de un concurso.
- Durante el informativo, el plató con la mosca «INFORMATIVO · ÚLTIMA EDICIÓN», o el vídeo si lo hay. Los rótulos de `BosqueGuion.TeleRotulos` («VALDARA», «EL TIEMPO»…) van dentro de la pantalla, y las líneas del locutor salen como subtítulo dentro de la vista.
- Si Daniel piensa «La mina. Valdara en el informativo…» o «Despedida y cierre…», el texto entra en la vista.
- Al acabar, la pantalla pasa a nieve.
- En el apagón, la tele apagada devuelve la cocina, oscura y del revés, con «Ni el punto blanco del centro. Muerta.». Sigue contando como comprobación del apagón, igual que la ventana.

**La ventana** es una foto real del exterior hecha desde la ventana de la cabaña en ese momento: hora, niebla, luces, la furgoneta y lo que haya en el claro. Pasa por la misma paleta con tramado del juego. Encima se pintan las capas del guion:
- niebla de la partida, llovizna con gotas, escarcha, cristal empañado con regueros y la mano marcada por fuera;
- la pegatina de la caja de ahorros vista del revés;
- en el claro, colocadas en su sitio real: huellas, manta estirada o doblada con su piedra, perro, lámpara de Fred, tejas y la marca de la furgoneta;
- desde el sábado: el convoy, el soldado con la brasa y la luz en la torre;
- todo con el marco de madera, la cruceta y las cortinas fuera de foco, y el reflejo de la bombilla.

Cuando toca «Alguien», la figura es el **modelo 3D de la silueta del sendero**, puesto en el límite del claro solo durante el fotograma de la foto y quitado después. Si la escena no la tiene, se pinta una figura oscura comida por la niebla. Justo antes de que aparezca o se vaya se llama a `Silencio.HuecoAntes(2.5f, "ventana")`, como pidió el hilo de sonido. En el prólogo, las líneas son las de siempre (`VentanaNoche`, `VentanaApagon`, `VentanaLuz`); de madrugada ya está la niebla que anunció el informativo.

**El calendario** es el modelo que ya cuelga en la cabaña (`Prop_calendar`, «mirar el calendario»). Josemi miraba ese; antes solo decía una frase. El punto invisible del hilo vistas solo se pone si el modelo no está.
- La vista es la hoja de noviembre de 1987 de la «Caja de Ahorros Provincial · Oficina de Valdara», colgada de un clavo en la pared de troncos.
- Tiene grabado a plumilla (el valle, la iglesia, el castillete de la mina), «NOVIEMBRE» en rojo, días de la semana, rejilla y números. Domingos y Todos los Santos van en rojo, y al pie «1 Todos los Santos · 11 San Martín».
- El papel amarillea en los cantos, tiene motas de óxido, un pliegue y la tira de lata de arriba.
- La hoja está algo torcida, con sombra en la pared y luz cálida por la izquierda.
- Encima, la letra de Daniel a lápiz con lo que dice la partida. En el prólogo, el 11 aún está sin escribir, y la frase es la de siempre: «Las últimas noches están tachadas. La de hoy, todavía no.».

**La tele de los días** va en un televisor de tubo: mueble imitación nogal, pantalla abombada con viñeta, brillo del cristal, líneas, barra de barrido y nieve. A la derecha, la ruleta, el botón, el piloto y la rejilla. Cada programa:
- carta de ajuste propia (rejilla, almenas, círculo con barras, grises y rayas; sin logotipos ni copia de ninguna real);
- nieve animada;
- telediario con locutor sin rasgos y una ventanilla con el monte y el castillete; el rótulo de la noticia es el de las cartas, como antes;
- fin de emisión, concurso, dibujos sin personajes reconocibles, curso de inglés (pizarra de tiza) y deportes;
- documental: foto del monte desde lo alto de la torre, tratada como imagen de tele;
- película en blanco y negro: una foto de la escena por noche (el porche hacia el monte, la cabaña vista desde el claro, el sendero), con rayas de película;
- tele apagada: la cocina reflejada.

**El bidón**: la boca del bidón vista desde arriba, con la gasolina a la altura real (4 = lleno) y la varilla mojada hasta donde llega. De noche, con luz de linterna.

**Imágenes pintadas**: si existe la imagen pintada en `Resources/Retratos/` (`ventana_*`, `calendario`, `tele_*`, `bidon_*`), se usa en lugar de la generada.

**El espejo** sigue sin enganchar: la cabaña no tiene baño ni espejo.

**La pausa** ya no es de papel:
- Detrás está el juego congelado: el último fotograma, sin la interfaz, a media resolución, desenfocado, oscuro y algo más frío, con viñeta. Entra en un cuarto de segundo.
- Encima, «p a u s a» pequeño y las opciones en blanco roto a máquina, alineadas a la izquierda. La marcada lleva delante un guion fino que entra deslizándose.
- Ajustes, preguntas y avisos siguen el mismo estilo. El pie de teclas es muy tenue.
- El único sonido es un clic mínimo al moverse, sin ambiente. El director de silencio trata la pausa como negro.
- El menú principal sigue con su libreta: la pausa va en otro archivo y no comparte el pintor.

## Archivos

Nuevos:
- `Assets/Scripts/Vistas/Pintura/`: `Lienzo.cs` (píxeles en memoria), `LetraPixel.cs` (imprenta de 5 × 7), `FotoEscena.cs` (foto de la escena con cámara de paso y paleta), `PintorCalendario.cs`, `PintorTele.cs`, `PintorBidon.cs`, `CapasVentana.cs`.
- `Assets/Scripts/Vistas/EngancheVistas2.cs` (prólogo, calendario, foto de la ventana, tele generada).
- `Assets/Scripts/Menu/FondoPausa.cs` y `Assets/Scripts/Menu/PantallasMenuPausa.cs`.

Cambiados (cambios mínimos marcados `// Hilo vistas 2:`):
- `Vistas/VistaFog.cs`: ritmo, texto letra a letra, respiración, tele, hoja e imágenes generadas.
- `Vistas/EngancheVistas.cs`: prólogo, calendario modelo, imágenes generadas y `HuecoAntes`.
- `Vistas/Nucleo/CalendarioDaniel.cs`: el día 0 es el prólogo.
- `Entorno/BosqueJuego.cs` (una línea en `Decir`).
- `Entorno/BosqueInterfaz.cs` (`SubtituloAhora`).
- `Menu/PantallasMenu.cs` (`partial` y una línea en `Dibujar`).
- `Menu/MenuPausa.cs` (fondo, clic).
- `Tests/BosquePruebaDriver.cs`: cierra la tele y la ventana con E, ahora que son vistas, y añade la captura `10b_ventana`.
- Herramientas: esbozos (`CopyFrom`, `isReadable`, `RawImage`, `RectTransform`) en `tools/integracion/ComprobarUnity/Esbozos.cs`; carpeta `Pixel` en los proyectos de `vistas` y `dialogos_2`.

No se ha tocado `Assets/Scripts/Sonido/`, `BosqueSonido`, el contrato `IEstadoPartida`, ninguna escena ni ningún `.meta`.

## Cómo probarlo en Unity, paso a paso

1. Abrir el proyecto y esperar a que compile. Si hay errores en `Vistas/Pintura/`, `EngancheVistas2.cs`, `FondoPausa.cs` o `PantallasMenuPausa.cs`, son míos: apuntar archivo y línea.
2. Bosque, Play. En la cabaña, antes del informativo, E en la tele. Debe verse:
   - el mueble con la pantalla y el final del concurso;
   - al empezar el informativo, el plató con la mosca, los rótulos dentro y los subtítulos del locutor abajo;
   - al decir lo de Valdara, el texto de Daniel letra a letra.
   E cierra. Volver a mirar al acabar: nieve.
3. E en la ventana: negro, foto del claro de noche con el marco y las cortinas, y a los 0,8 s «Noche cerrada…» letra a letra. **Comprobar que la cámara queda fuera del cristal** (que no se vea la pared o la cortina por dentro) y que mira al claro. Si no, ajustar `CamaraVentana` en `EngancheVistas2.cs` (0,32 m hacia fuera, 1,52 m de alto y 45° como mucho hacia la furgoneta).
4. E en el calendario de la pared: la hoja de noviembre, torcida, con sombra y luz por la izquierda. Del 1 al 10 tachados, «Llego.», «Turno.» menguante, el círculo del abuelo en el 16 y «D. viene en nov.». **Comprobar que la letra cae dentro de las casillas.**
5. Madrugada, apagón: E en la tele (tele apagada con la cocina reflejada y «Ni el punto blanco…»). E en la ventana (niebla y «No se ve la luz de la torre…»). El apagón debe darse por comprobado al cerrar.
6. Esc: el juego queda detrás, quieto, oscuro y borroso, con «p a u s a» y las opciones a máquina, la marcada con el guion. Mover con W/S y el ratón (clic mínimo). Probar Ajustes y «Menú principal» (pregunta). El ratón debe acertar.
7. Días: la ventana a distintas horas, con niebla y con banderas (huellas, perro, manta…). Consola: `[Vistas] Ventana: capas que no se ven desde aquí…`. De noche, con niebla 2 o más y un infectado suelto, mirar dos veces: la silueta en el límite del claro, o «Ahí estaba. Ahora no.».
8. La tele de los días: A/D cambia de canal (carta de ajuste, nieve, telediario con la noticia, documental con foto del monte, película en blanco y negro de noche). El bidón: E en el generador en marcha.
9. Prueba automática `THE FOG → Bosque → 4`: debe pasar. Ahora cierra la tele y la ventana con E y deja la captura `10b_ventana`.

## Lo que no he podido comprobar (riesgos)

- **Nada visto en pantalla.** Colores, tamaños, la fuerza de la niebla pintada, el marco de la ventana, la letra impresa del calendario y el tubo de la tele están hechos a ojo.
- **La foto con cámara de paso en URP**: es el mismo método que la toma fija de `PantallaMuerte`, que funciona en este proyecto. Aun así, la cámara nueva no tiene post-proceso de URP: el aspecto lo da la paleta `TheFog/PixelPaleta`.
- **El encuadre de la ventana**: depende de la cámara y de la escena. Puede quedar mirando a un árbol, o la furgoneta puede quedar fuera.
- **La silueta clonada** se desactiva por completo (colisiones y scripts) y se destruye en el fotograma siguiente. Si «Silueta del sendero» tuviera un comportamiento al activarse, podría notarse.
- **Coste**: cada mirada por la ventana hace una foto de 320 × 180 y pinta las capas en la CPU (unos milisegundos, durante el negro). El calendario se pinta una vez y se guarda. La tele, una vez por programa.
- **El texto mientras se mira**: lo que Daniel piense con una vista abierta sustituye el texto de la vista. Pasa en el informativo; en los días también, si una carta le hace pensar algo con una vista abierta.
- **Prólogo**: si Daniel se queda dormido (Adormecer) o la pantalla se va a negro con una vista abierta, la vista se cierra sola y no toca el bloqueo de quien lo hizo.

## Peticiones al coordinador

- Revisar los rótulos impresos que invento para el calendario: «CAJA DE AHORROS PROVINCIAL · OFICINA DE VALDARA» y «1 TODOS LOS SANTOS · 11 SAN MARTIN». Son impresos de objeto, no diálogo; están en `PintorCalendario.cs`, y si se quiere, se pasan a datos.
- La mosca del telediario del prólogo usa `BosqueGuion.TelePrograma`. En los días no lleva texto.
- Siguen pendientes las imágenes pintadas, que sustituyen a las generadas en cuanto existan, la fuente manuscrita y el sitio y modelo del espejo.
