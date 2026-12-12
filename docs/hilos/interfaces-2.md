# Hilo «interfaces 2»: interfaces y mapa pintados (9/12/2026)

Encargo de Josemi: «las interfaces las haces tú con formas geométricas tipo cuadrados; busca diseños de interfaces de
juegos de terror y aplica las correspondientes, lo mismo con el mapa».

**Estado: código escrito y compilado contra los esbozos de Unity. NO está probado en Unity ni en Play.** Lo que sí se ha
visto es cada pantalla dibujada por el código real del juego fuera de Unity (ver «Visor», abajo), a 1920×1080, 1280×720 y
1680×1050.

## Qué cambia para el jugador

Antes y ahora, pantalla por pantalla, en `docs/capturas/interfaces_2/antes_ahora_*.jpg`.

| Pantalla | Antes | Ahora |
|---|---|---|
| Mapa (M) | Plano de píxel con rótulos a máquina | Hoja doblada **dibujada a lápiz** (guía de Josemi, pág. 4): arbolado en rodales, pista, sendero, tendido, cuartel, torre, peñas, rosa, escala y sello del Servicio Forestal. Encima, a **lápiz rojo y con la letra de Daniel**, lo que él apunta, el círculo del objetivo y la flecha de dónde está |
| Diario (J) | Libreta de píxel con letra de máquina | **Libreta abierta pintada** (guía, pág. 13): tapa de hule, hojas cuadriculadas que caen hacia el lomo, cosido, cinta roja y goma; **letra manuscrita**; hoja arrancada y billete de cartón pintados |
| Notas y cartas | Papel de píxel con el canto dentado | Hoja de papel envejecido, doblada en tres, con su sombra |
| Cámaras (C) | Marco de rectángulos | **Monitor portátil** con carcasa rozada, cantoneras de goma, tornillos, piloto, chapa grabada y un cristal por encima (reflejo, huellas, polvo) |
| Walkie (T) | Ventana del kit | **Aparato** con antena, mandos, tira de Dymo, ventana hundida, rejilla, pilotos de canal y botón de hablar |
| HUD | Hora a máquina, cinta de rumbos suelta, teclas de píxel | **Reloj de dígitos ámbar** tras cristal ahumado (guía, pág. 6), brújula en su ventanilla con índice de latón, teclas de máquina pintadas, tira de la misión en papel de verdad |

Arreglos de paso, vistos al revisar: el pie «[M] cerrar» lo pisaba el subtítulo del walkie (ahora va en la esquina); la
nota «al dorso: el atajo de Fred» pisaba la escala del mapa; el billete del diario tapaba el título de su página.

No se ha tocado: la pausa (la lleva otro hilo y acaba de entrar su arreglo), la tele, los menús, ni el contenido de dentro
de la pantalla de las cámaras (lista, botón, pestañas: es lo que muestra el aparato y se queda como interfaz de pantalla).

## Cómo está hecho

1. **Láminas** (`Assets/Resources/UI/laminas/*.bytes`, 22 archivos, 8,2 MB): cada pieza es una imagen pintada, no
   rectángulos. Las genera `tools/laminas/` con Python (papel con fibras y manchas, relieve con luz de flexo, trazo de
   lápiz, acabado de 48 niveles con tramado). **No hay ningún asset de terceros en las imágenes.**
2. **`Assets/Scripts/Interfaz/LaminasFog.cs`** (nuevo): las carga (PNG crudo, bilineal), las escala por
   `Screen.height / 1080` y las dibuja enteras, a 9 cortes (hojas), a 3 cortes (tecla larga) o «encajadas» (cuerpo +
   carcasa alrededor). **Si falta una lámina, cada pantalla dibuja lo de antes**: todo lo anterior queda de respaldo.
3. **Letra manuscrita**: el hilo anterior dejó pedido `Resources/Fuentes/Manuscrita-Regular.ttf`; ya está (y el código lo
   coge solo). Además, letra propia para Sofía y para el abuelo (`PapelFog.Fuente(Letra)`).
4. **Visor** (`tools/visor_ui/`, nuevo): un UnityEngine mínimo sobre SkiaSharp que ejecuta el `OnGUI` real y guarda PNG.
   Es lo que ha permitido diseñar viendo. Ver su `LEEME.md`.

### El mapa y el hilo del sendero

Los rótulos y el terreno del mapa van **dibujados dentro de la imagen**. Salen de `BosqueGuion.cs` y de
`tools/laminas/datos/monte.json`, que es una copia a mano de `MundoBosque.cs`. **Ya está puesto al día con lo que subió
el hilo del sendero el 9/12**: torre en (-58, 0), sendero corto de dos recodos, sin postes ni tendido, «Sendero de la
Torre» y «luz: ha vuelto». Si el monte vuelve a cambiar: actualizar ese JSON, lanzar
`python tools/laminas/mapa_monte.py` y subir los `mapa_*`. El mapa de píxel antiguo (`UI/mapa.bytes`, que ese hilo
también rehízo) sigue ahí como respaldo.

## Archivos

Nuevos:
- `Assets/Scripts/Interfaz/LaminasFog.cs`
- `Assets/Resources/UI/laminas/` (mapa_monte, mapa_monte_datos.json, mapa_marca_yo/objetivo/tachado, libreta_abierta,
  papel_hueso/cuartilla/membrete/cebolla/cartulina, tablet_cuerpo, tablet_cristal, walkie_cuerpo, piloto, reloj_caja,
  reloj_digitos, brujula_caja, tecla, tecla_larga, hoja_arrancada, billete)
- `Assets/Resources/Fuentes/Manuscrita-Regular.ttf`, `Manuscrita-Sofia.ttf`, `Manuscrita-Abuelo.ttf` y sus `*-OFL.txt`
- `tools/laminas/` (taller.py, mapa_monte.py, papeles.py, aparatos.py, hud.py, datos/monte.json, LEEME.md)
- `tools/visor_ui/` (VisorUI.csproj, Escenas.cs, Motor/UnityFalso.cs, Motor/Falsos.cs, LEEME.md)
- `docs/capturas/interfaces_2/` (antes y ahora) y `docs/capturas/laminas/` (vista previa de cada lámina)

Tocados:
- `Assets/Scripts/Entorno/BosqueInterfazPantallas.cs`: mapa nuevo (`DibujaMapaLamina`, `EnLamina`, `NotaLamina`),
  walkie y marco de la tablet con lámina, cristal de la tablet.
- `Assets/Scripts/Entorno/BosqueInterfaz.cs`: `RelojDigital`, ventanilla de la brújula, `LaminasFog.Vaciar()` al destruir.
- `Assets/Scripts/Interfaz/PapelFog.cs`: las hojas sueltas y las teclas usan lámina si la hay; letra por personaje.
- `Assets/Scripts/Interfaz/LibretaFog.cs`: libreta, hoja arrancada y billete con lámina; billete abajo a la derecha.

No he creado ningún `.meta` (los hará Unity al importar) ni tocado escenas.

## Assets externos (solo fuentes)

| Archivo | Fuente | Enlace directo | Formato | Licencia | Uso comercial | Atribución |
|---|---|---|---|---|---|---|
| Manuscrita-Regular.ttf (Daniel) | Caveat, instancia de peso 500 | https://raw.githubusercontent.com/google/fonts/main/ofl/caveat/Caveat%5Bwght%5D.ttf | TTF | SIL OFL 1.1 | Sí | The Caveat Project Authors (va el texto de la licencia al lado) |
| Manuscrita-Sofia.ttf | Cedarville Cursive | https://raw.githubusercontent.com/google/fonts/main/ofl/cedarvillecursive/Cedarville-Cursive.ttf | TTF | SIL OFL 1.1 | Sí | Kimberly Geswein |
| Manuscrita-Abuelo.ttf | Nothing You Could Do | https://raw.githubusercontent.com/google/fonts/main/ofl/nothingyoucoulddo/NothingYouCouldDo.ttf | TTF | SIL OFL 1.1 | Sí | Kimberly Geswein |

La OFL permite incluirlas en un juego que se vende; pide conservar el texto de la licencia (está junto a cada fuente) y
no vender la fuente suelta. Conviene citarlas en los créditos. Coste: cero. No se ha gastado nada en Tripo ni en ninguna
tienda. Las webs de assets (itch.io, Kenney, OpenGameArt, Poly Haven) están cortadas desde la nube, así que todo lo demás
está pintado aquí.

## Referencias

- **La guía de interfaces de Josemi** (17/11/2026, 16 páginas): es la que manda. Pág. 4 (mapa de papel a lápiz), 13
  (diario = cuaderno abierto), 8 (nota en la mano), 6 (reloj ámbar), 16 (reloj y brújula arriba), 5 (tecla en recuadro).
- **Silent Hill 2**: el mapa es un papel y el personaje apunta encima en rojo (tacha lo cerrado, rodea lo pendiente). De
  ahí las anotaciones de Daniel y la marca de tachado (ya hecha, sin usar todavía).
- **Firewatch**: mapa y brújula como objetos en la mano; el mundo se sigue viendo detrás.
- **Signalis** y los survival horror de PS1/PS2: poca interfaz, aparatos reales, menús como objetos pintados, paleta
  apagada con un solo color de aviso.
- De todo ello sale la norma de este trabajo: **cada pantalla es un objeto que Daniel tiene** (hoja, libreta, monitor,
  walkie), con una sola luz (flexo, de arriba a la izquierda) y un solo color que grita (el lápiz rojo y el ámbar).

## Cómo probarlo en Unity

1. `git pull` en `claude/desarrollo` y abrir el proyecto. Unity importará las tres fuentes y las láminas (crea sus `.meta`).
2. Abrir `Assets/Scenes/Bosque.unity` y dar a Play. No hace falta reconstruir la escena (no se ha tocado).
3. Mirar el HUD: reloj ámbar arriba a la derecha, brújula en su ventanilla, tira de misión en papel.
4. `M`: el mapa a lápiz. Moverse y volver a abrirlo: la flecha roja debe estar donde está Daniel y girar con él.
5. `J`: la libreta, con letra manuscrita. Pasar página con `A`/`D`.
6. Leer la carta de incorporación del escritorio: hoja doblada a la izquierda, texto claro a la derecha.
7. `T`: el walkie. `A`/`D` cambia de canal y se enciende otro piloto.
8. De madrugada, `C`: el monitor de cámaras.
9. Repetir 3–8 con la ventana de Game a 1280×720.
10. Consola: no debe salir ningún aviso `[Interfaz] Falta la lámina…`. Si sale, esa pieza se está dibujando con el
    respaldo antiguo (decidme cuál).
11. Prueba automática de siempre: `THE FOG → Bosque → 4`.

## Lo que no he podido comprobar

- **Nada en Unity.** En particular: que `Resources.Load<Font>` coja las tres fuentes tal cual las importa Unity; que el
  texto parta los renglones igual que en el visor (lo calcula Skia, no Unity); el aspecto con el posprocesado del juego.
- **Memoria y tirón de carga**: las láminas grandes se decodifican la primera vez que se abre cada pantalla (mapa,
  libreta, monitor: unos 5 MB de textura cada una, sin comprimir). Puede notarse un tirón corto la primera vez que se
  abre el mapa o el diario. Si se nota, se precargan al entrar en la escena (dos líneas).
- La tarjeta de día («VALDARA / Miércoles, 11 de noviembre…») sale muy apagada en el visor; creo que es cosa del visor
  (no avanza el tiempo sin escala), pero conviene mirarla en Play.
- El pliegue de la hoja y los cantos a 9 cortes con papeles muy pequeños (por debajo de 200 px de lado).

## Pendiente y propuestas

Pendiente de este hilo (no ha dado tiempo):
- **Mapa del pueblo de Valdara** en la misma hoja a lápiz (la guía lo pinta así). Lo haría a partir de `ValdaraBuilder`.
- El clip y el celo de las notificaciones y del billete siguen siendo de píxel.
- La pausa, la tele y los menús no se han tocado.

Propuestas de jugabilidad e interfaz (ninguna está en el guion: son para que el coordinador y Josemi decidan):
1. **El mapa cambia con lo que pasa**: cuando Daniel descubre que un camino está cortado, lo tacha él mismo (la marca
   de tachado ya está pintada). Mirar el mapa pasa a ser repasar lo que ha ocurrido, como en Silent Hill 2.
2. **«Al dorso: el atajo de Fred»**: que la hoja se pueda volver y detrás esté el croquis de Fred, con otra letra.
3. **El reloj como susto barato y eficaz**: en el apagón los dígitos parpadean o se quedan en «88:88»; cerca de la mina
   se adelanta un minuto de golpe. Es diegético y no cuesta nada.
4. **La brújula se vuelve loca cerca de la mina**: la cinta tiembla o deriva. Sirve de aviso sin poner ningún texto.
5. **El walkie como detector**: el ruido de fondo sube cuando hay algo cerca; el piloto del canal parpadea solo.
6. **Dibujos de Daniel en el diario** (la torre, la mina, lo que vio en la pista): el motor de lápiz ya existe y los
   puede generar.
7. **Monitor con pilas bajas**: el cristal pierde brillo y la imagen se va a ratos; obliga a decidir cuándo mirar.
8. **Opción «HUD mínimo»**: sin reloj ni brújula hasta pulsar una tecla (mirarse la muñeca). Más miedo, menos pantalla.
