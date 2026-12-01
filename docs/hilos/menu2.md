# Hilo menú 2 (rama `claude/desarrollo`, 2/12/2026)

Petición de Josemi: secuencia de logos al abrir el juego, el menú principal con el diseño de su imagen (escritorio a
oscuras, flexo, monitor de tubo), un poco de vida que no esté pasando todo el rato, música de tensión y tristeza y
sonidos de ordenador antiguo. Sustituye al menú de la torre en la niebla. **El menú de pausa no es de este hilo**
(es de vistas 2) y no se ha tocado.

| | Estado |
|---|---|
| Código escrito | Todo lo de este informe |
| Compilado | Contra los esbozos de `tools/menu/ComprobarUnity` (0 errores). No es el compilador de Unity |
| Probado fuera de Unity | `tools/menu/PruebaGuardado`: la vida del escritorio (`VidaEscritorio`) durante 20 h simuladas con 20 semillas: la lámpara y la niebla nunca a la vez, separación, duraciones, de 1 a 3 chasquidos por fallo. Maquetas en Python con las fuentes reales para comprobar medidas (la lista y OPCIONES caben en el monitor; la revelación del logo de Tronkstudios se llena pareja) |
| Probado en Unity | **Nada.** Ni Play, ni aspecto, ni sonido, ni mando |

`bash tools/menu/comprobar.sh` acaba en `TODO BIEN`.

## 1. Qué ve y oye quien juega

1. **Al abrir el juego** (una vez por sesión): negro y silencio. **LDF**: solo su imagen (`Logos/ldf.png`, que ya lleva
   «GAME BY»), fundido suave desde negro (1,1 s), quieta y nítida 1,5 s, fundido suave a negro (1,1 s). Negro. **Tronkstudios
   se forma en la niebla** (unos 4,8 s): nubes lentas de gris frío se juntan y se espesan donde va el logo; el logo asoma
   desde dentro, gris, borroso y a trozos (una máscara de ruido que se va llenando y se sigue moviendo), hasta quedar
   nítido con sus colores de siempre; la niebla se abre y se va, el logo queda limpio un instante y fundido a negro.
   «WITH THE PARTICIPATION OF» sale encima, pequeño y espaciado (como el «GAME BY» de LDF), cuando el logo ya se lee.
   Sin brillo ni efectos de programa. La primera vez no se puede saltar; desde que se ha visto entera
   (`PlayerPrefs thefog.arranque.visto`), cualquier tecla, clic o botón la corta con un fundido de 0,4 s.
2. **El escritorio**: la imagen de Josemi a pantalla completa, en 16:9 con bandas negras si la pantalla es de otra
   proporción. El tubo se enciende (la imagen del monitor se abre desde una línea, con su zumbido y un chasquido de
   estática) y entran la música y el siseo del monitor con un ventilador lejano, todo muy bajo.
3. **En el monitor**: «THE FOG» en Special Elite, espaciada y algo cursiva; debajo, en VT323 y mayúsculas espaciadas:
   CONTINUAR (solo si hay partida, con «Viernes, 13 de noviembre · Tarde» debajo, pequeño), NUEVO JUEGO, OPCIONES,
   SI LO NECESITAS, CRÉDITOS y SALIR. La marcada, dentro de un recuadro fino con ▶ delante (dibujado: las fuentes no
   tienen ese signo). Las esquinas de encuadre son las de la imagen.
4. **Todas las pantallas dentro del mismo monitor**, con el mismo estilo: OPCIONES (volumen, sensibilidad y brillo
   como barras de terminal `[■■■■■■□□□□] 60%`, pantalla completa `[X]` / `[ ]`, resolución y subtítulos `< valor >`, y
   el pie de teclas), la pregunta de nueva partida («No» marcado), el aviso de guardado dañado, el **aviso de contenido**
   y la **tarjeta del 024 / 112** (los textos de `finales.json`, con sus segundos mínimos; Esc vuelve atrás), los
   **CRÉDITOS** y la semilla (F8). Al cambiar de pantalla, **corte de tubo**: la imagen se encoge a una línea y vuelve
   (0,24 s), en vez de un fundido.
5. **Vida, poca**: líneas de barrido, una banda clara que baja muy despacio y un parpadeo casi imperceptible en la
   pantalla; el LED verde quieto. **La lámpara falla** cada 25–70 s al azar (de uno a tres parpadeos en 0,2–0,8 s y, a
   veces, un instante a media luz), con un chasquido eléctrico muy bajo: se oscurece de verdad lo que alumbra el flexo
   (más cuanto más cerca de la lámpara y más cálido es lo alumbrado), y la pantalla del monitor y el LED quedan igual.
   **Un hilo de niebla** cada 40–90 s, durante 6–12 s: o cruza despacio una parte del escritorio (por delante, debajo
   del monitor) o sube junto al cigarro, fino y semitransparente, y se deshace abriéndose. Nunca la lámpara y la niebla a
   la vez, y al menos 4 s entre una y otra. Nada pisa el texto del monitor.
6. **Sonidos**: tecla suave al moverse por las opciones (también al pasar el ratón o cambiar un valor), tecla firme y
   pitido corto y grave del altavoz interno al aceptar, otra tecla más grave al volver. El menú no tiene director de
   silencio (solo existe en las escenas de juego), así que el siseo y el ventilador no cuentan como ambiente inquietante.
7. **Música**: callada durante los logos; después, fundido de entrada de 5 s; al empezar o continuar partida, se va con
   el fundido a negro (0,9 s) junto con el siseo y el ventilador.

Todo lo que hacía el menú sigue: continuar, preguntar antes de una partida nueva, aviso de contenido antes de cada
partida nueva, ajustes guardados, semilla (F8 y `-semilla N`), aviso de guardado dañado o de otra versión (y Nueva
partida aparta el archivo), volver al menú desde la pausa (sin logos: el tubo se enciende directamente).

## 2. Dónde poner la música del menú

**`Assets/Resources/Audio/Menu/musica_menu.ogg`** (o `.wav`), en bucle. La carpeta `Audio/Menu/` no existe todavía:
crearla. La carga `Sonido/MusicaMenu.cs` (del hilo sonido, ampliado aquí); si no está, suena la nota grave sostenida del
hilo sonido (`silencio.json → menuClip`). Volumen 0,22 y fundidos en `menu.json → escritorio.musica`. La propuesta de
Suno está en `docs/coordinacion/guion/BANDA_SONORA.md` (`musica_menu`).

## 3. Cómo está montado

```
Assets/Scripts/Menu/
  MenuPrincipal.cs                  el menú: logos → escritorio; opciones, créditos y avisos largos; sonidos; corte de tubo
  Escritorio/ArranqueLogos.cs       la secuencia de logos (LDF con fundidos; Tronkstudios desde la niebla)
  Escritorio/EscritorioMenu.cs      la imagen 16:9, la sombra del flexo (mapa de luz), el hilo de niebla, el cristal
  Escritorio/PantallasMenuMonitor.cs  PantallasMenu (partial): todas las pantallas pintadas en el monitor
  Escritorio/PintorMonitor.cs       letra de pantalla espaciada, cursiva fingida, recuadro, triángulo, logos
  Escritorio/SonidoEscritorio.cs    teclas, pitido, tubo, estática, siseo, ventilador, chasquido (generados si faltan)
  Escritorio/RuidoMenu.cs           ruido de valor con semilla fija, nubes de niebla, lectura de píxeles
  Nucleo/DatosEscritorio.cs         lo ajustable (bloque «escritorio» de menu.json)
  Nucleo/VidaEscritorio.cs          cuándo falla la lámpara y cuándo pasa la niebla (sin Unity, probado)
Assets/Editor/Build/ConstructorMenu.cs       la escena Menu: cámara en negro con el oído y el objeto MenuPrincipal
Assets/Editor/Build/ImportarImagenesMenu.cs  Resources/Menu y Resources/Logos: sin comprimir, sin mipmaps, legibles
Assets/Resources/Menu/menu.json              textos nuevos y bloque «escritorio» (tiempos, volúmenes, créditos)
```

- Medidas de la imagen (pantalla del monitor, lámpara, cigarro, LED) en `EscritorioMenu.cs`, en proporción, sacadas de
  `menu_fondo.png` (1672 × 941). Si Josemi cambia la imagen, hay que repetirlas.
- La sombra del flexo es una textura generada al abrir el menú a partir de la propia imagen (lo cálido y claro, y la
  distancia a la lámpara), con la pantalla del monitor y el LED fuera. Si la imagen no se puede leer, se usa solo la
  distancia.
- El logo de Tronkstudios se revela en la CPU (648 × 112, a 30 imágenes por segundo, solo durante 2 s): lee sus píxeles
  una vez (por eso el importador los deja legibles; si no, se copian a través de una RenderTexture).
- Sin `UnityEngine.Random`: todo con `System.Random` y semillas fijas (la vida del escritorio cambia de semilla en cada
  arranque para que no sea siempre igual).
- La escena ya no coloca nada en 3D: es una cámara y dibujo a pantalla completa (OnGUI), como permitía el encargo.

### Archivos compartidos tocados (marcados `// Hilo menú 2:`)

- `Assets/Scripts/Menu/PantallasMenu.cs`: comentario del `partial` y una línea en `Dibujar` (si hay `Monitor`, pinta en
  el monitor). Al hacer rebase chocó con la línea de vistas 2 (`DibujarPausa`): quedan las dos, la de la pausa primero.
- `Assets/Scripts/Sonido/MusicaMenu.cs` (hilo sonido, por indicación del coordinador): carga `Audio/Menu/musica_menu` si
  existe (sin el paso bajo de la nota), `EnEspera` (callada durante los logos), `Entrar(s)` y `Salir(s)`. Sin menú,
  funciona como antes.
- `Assets/Scripts/Menu/AjustesJuego.cs`: el campo `escritorio` en `DatosMenu`.
- `tools/menu/ComprobarUnity/Esbozos*.cs`: `Rect.MinMaxRect`, campos de `Matrix4x4` y el importador de texturas.
- `tools/menu/PruebaGuardado/`: `PruebaVida.cs` y una línea en `Program.cs`.

Borrado: `Assets/Scripts/Menu/FondoMenu.cs` (la cámara de la torre; ya no la usa nadie). No había `.meta` en git.
Sin tocar: `IEstadoPartida`, la pausa (`MenuPausa`, `PantallasMenuPausa`, `FondoPausa`), `Sonido/` salvo `MusicaMenu`,
`PantallaAviso` (sigue para el juego). Sin `.meta`, sin `.unity` a mano.

## 4. Cómo probarlo en Unity, paso a paso

1. Abrir el proyecto y esperar a que compile. Errores en `Menu/Escritorio/`, `MenuPrincipal.cs`, `ConstructorMenu.cs`,
   `ImportarImagenesMenu.cs` o `MusicaMenu.cs`: son míos (el esbozo mintió); apuntar archivo y línea.
2. **Reimportar** `Assets/Resources/Menu/` y `Assets/Resources/Logos/` (clic derecho → Reimport) para que se apliquen
   los ajustes del importador. En el inspector de `menu_fondo.png`: Read/Write activado, sin compresión, sin mipmaps.
3. `THE FOG → Compilar → Construir escena del menú` (la escena vieja de la torre se sustituye). Si se compila el .exe,
   `THE FOG → Compilar → Poner escenas de la demo en Build Settings` como siempre.
4. Para ver la secuencia de logos como la primera vez: borrar la clave `thefog.arranque.visto` (Edit → Clear All
   PlayerPrefs, o `PlayerPrefs.DeleteKey`). Abrir `Menu.unity` y Play:
   - negro, LDF con fundidos lentos, negro, Tronkstudios formándose en la niebla, «WITH THE PARTICIPATION OF» encima
     cuando ya se lee; pulsar teclas no debe saltar nada;
   - parar y volver a Play: ahora cualquier tecla corta los logos.
5. **El escritorio**: la imagen sin deformar (probar en la vista Game una proporción 4:3 y una 21:9: bandas negras).
   El texto debe caer dentro del monitor como en `menu_referencia.png`. **Ajustar a ojo** si hace falta: medidas
   `YTitulo`, `YPrimera`, `AnchoRecuadro` en `PantallasMenuMonitor.cs` y tamaños de letra en `PintorMonitor.Preparar`.
6. W/S, ratón y mando: tecla al moverse; E/Intro: tecla firme y pitido; Esc en OPCIONES: tecla de volver. Corte de tubo
   al cambiar de pantalla. OPCIONES: cada fila cambia (A/D, clic en la mitad izquierda o derecha de una barra, clic en
   `<` `>`), el brillo se ve, VOLVER. SI LO NECESITAS: la tarjeta del 024 en el monitor (no se cierra antes de 5 s; Esc
   sí). CRÉDITOS: los dos logos y las atribuciones; Esc, E o clic en VOLVER.
7. **Esperar 2–3 minutos sin tocar nada**: algún fallo de la lámpara (el escritorio cerca del flexo se oscurece; el
   monitor y el LED no) con su chasquido, y algún hilo de niebla (por el escritorio o subiendo junto al cigarro). Nunca
   a la vez. Si se notan poco o demasiado: `menu.json → escritorio.vida` (`oscuridadMaxima`, `nieblaAlfa`). Para verlo
   antes, bajar temporalmente `lamparaCadaMin/Max` y `nieblaCadaMin/Max`.
8. **Música**: sin `Audio/Menu/musica_menu`, la nota grave del hilo sonido, que entra tras los logos (no antes). Con el
   archivo puesto, la música en bucle. Al pulsar NUEVO JUEGO → aviso de contenido → aceptar: la música y el ordenador se
   van con el fundido y empieza el prólogo. Esc en el aviso de contenido: vuelve al menú sin empezar.
9. Lo de siempre del menú (apartado 4 de `docs/hilos/guardado-menu.md`, pasos 5 a 9): continuar, nueva partida con
   partida empezada (pregunta, «No» marcado), guardado corrupto (aviso en el monitor, sin CONTINUAR), F8 semilla, volver
   al menú desde la pausa (sin logos).

## 5. Riesgos y lo que no he podido comprobar

1. **Nada se ha visto ni oído en Unity.** Las medidas salen de la imagen y de maquetas en Python con las fuentes reales,
   pero IMGUI mide la letra a su manera: puede hacer falta mover algún número del paso 5.
2. **Espacio entre letras**: IMGUI no tiene interletrado; el texto espaciado se pinta letra a letra (con el halo de
   fósforo son unas 600–900 etiquetas por fotograma). En un PC normal no debería notarse; si el menú va pesado, quitar
   el halo de `PintorMonitor.TextoPantalla` en los textos pequeños.
3. **Cursiva del título**: es una inclinación con `GUI.matrix` (Special Elite no tiene cursiva). Si se ve rara, poner
   la inclinación a 0 en `TituloMonitor`.
4. **La sombra del flexo** depende de leer la imagen: si `RuidoMenu.Pixeles` falla (aviso en la consola), queda una
   sombra solo por distancia, menos fina.
5. **Espacio de color**: en un proyecto Linear, la copia por RenderTexture (solo si la imagen no fuera legible) puede
   dar el mapa de luz algo más oscuro o claro. Con el importador nuevo no se usa.
6. **Sonidos provisionales**: las teclas son `Audio/Sint/boton_clic` (tecla suave) e `interruptor_clic` (tecla firme),
   sintetizados por `tools/prepara_audio.py`; el siseo es `Audio/Sint/tele_zumbido_bucle`. El pitido, el tubo, la
   estática, el ventilador y el chasquido de la lámpara se generan por código. **Pendiente: grabaciones reales (CC0) de
   un teclado mecánico de los 80** (tecla suave, tecla firme). Se cambian en `menu.json → escritorio.sonidos` sin tocar
   código.
7. El aviso de contenido en el monitor se acepta con espacio, Intro, E, A o clic en el pie (antes, solo espacio, Intro
   o A), y ahora Esc vuelve atrás sin empezar.
8. `BANDA_SONORA.md` tiene también una pista `creditos`: la pantalla de CRÉDITOS del menú no cambia de música (sigue
   `musica_menu`). Si se quiere, es poco trabajo.

## 6. Lo que pido al coordinador

1. **Aprobar los textos de servicio nuevos** de `menu.json`: NUEVO JUEGO · OPCIONES · CRÉDITOS (y la cabecera
   OPCIONES), y los créditos: «CRÉDITOS», «con la participación de», «TIPOGRAFÍAS», «Special Elite · Astigmatic ·
   Apache 2.0», «VT323 · Peter Hull · SIL Open Font License 1.1», «Barlow Condensed · Jeremy Tribby · SIL Open Font
   License 1.1», «RECURSOS», «Interfaz: PSX Horror UI Free · heyheythere · CC BY 4.0», «Música: Distant Screams · Rest! ·
   CC BY-SA 4.0» (los dos últimos, los obligatorios de `docs/entorno/ASSETS_EXTERNOS.md`). Los autores de las fuentes
   salen de sus licencias y de sus proyectos; Josemi debería confirmarlos. Si la música de Suno sustituye a Distant
   Screams, esa línea se quita.
2. «with the participation of» está en inglés porque así lo escribió Josemi (como «GAME BY» del logo); en los créditos
   del menú va en castellano. Confirmar.
