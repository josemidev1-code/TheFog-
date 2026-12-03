# Hilo mezcla: sonidos que se solapan o se cortan

Encargo (2/12/2026): Josemi oye que los sonidos «se solapan o se cortan». Auditar todo el audio del juego, arreglarlo con una
solución común y sencilla, sin renombrar recursos ni tocar `IEstadoPartida`, respetando `SONIDO_Y_SILENCIO.md` y
`BANDA_SONORA.md`: música muy al fondo, efectos iguales con o sin música y los huecos de silencio antes de los sustos intactos.

**Estado: código escrito y compilado contra esbozos (8 comprobadores a 0 errores). No probado en Unity y no escuchado:
nada de esto lo ha oído nadie todavía.**

## 1. Auditoría

Se revisaron todas las llamadas a `AddComponent<AudioSource>`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `clip =` y
`PlayClipAtPoint` en `Assets/Scripts` (menos Menu, Puesto, FirstPlayable y DanielRoom, que no están en la partida).
Las líneas son las del commit de partida (1864faa).

| # | Archivo y línea | Qué pasa | Cómo suena | Gravedad |
|---|---|---|---|---|
| 1 | `Vistas/VistaFog.cs` 252 y `Entorno/BosqueSonido.cs` (lecho 1) | La ventana y el diario hacen sonar `viento_interior_bucle` en la vista y el mundo sigue con **el mismo archivo** en su lecho de viento interior | Viento doble, con efecto de peine (suena a tubo, «fase») mientras la vista está abierta | Alta |
| 2 | `Vistas/EngancheVistas.cs` 175 + `Entorno/BosqueJuegoFases.cs` 68/163 | Con la vista de la tele abierta suena la voz del programa en la vista **y** el emisor 3D «tele» del mundo (TeleVoz, 11 m), que está al lado | Dos teles hablando a la vez, desfasadas | Alta |
| 3 | `Entorno/BosqueSonido.cs` 674 + `Sonido/Silencio/NucleoSilencio.cs` 497–518 | El factor del director de silencio sobre los lechos salta en un fotograma: al cruzar `nieblaSinViento` o `grillosNieblaMax`, o al cambiar de momento (tarde→noche), devuelve 0 o un valor nuevo de golpe | El viento o los grillos se cortan en seco (o entran de golpe) | Alta |
| 4 | `Entorno/BosqueSonido.cs` 587 | Lo mismo con los emisores (`FactorEmisor`): un cambio de ajuste en `silencio.json` entra de golpe | Reloj, brasas o generador que saltan de volumen | Media |
| 5 | `Sonido/SonidoInquietante.cs` 155 (`Tocar3D`) | 10 voces 3D compartidas por fauna, director de silencio y pueblo; si están todas ocupadas se roba la más antigua con `Stop()` | La llamada de un animal o una racha se corta a la mitad, con clic | Alta |
| 6 | `Entorno/BosqueSonido.cs` 240 (`TocarEn`) | 8 fuentes 3D; si están las 8, se roba la más antigua con `Stop()` | Efectos 3D (pasos de Fred, puertas) cortados con clic | Media |
| 7 | `Entorno/BosqueSonido.cs` 172 (`Paso`) | 3 fuentes por turnos con `Stop()` antes de cada pisada: al correr, la cola de la pisada de hace tres se corta | Chasquidos pequeños al correr | Baja |
| 8 | `Entorno/BosqueSonido.cs` 243 (`Emisor`) | Cambiar el bucle de un emisor (tele: voz → nieve) hace `Stop()` y arranca el otro en el mismo fotograma | Clic al cambiar de bucle | Media |
| 9 | `Vistas/VistaFog.cs` 252 | Cambiar de canal o pasar de una vista a otra corta el bucle con `Stop()` | Clic de zapeo | Baja (el corte es a propósito; el clic no) |
| 10 | `Entorno/BosqueSonido.cs` 79 (`Sonar`) | `PlayOneShot` sin límite: el mismo efecto pedido dos veces en el mismo fotograma suena doble (más fuerte y con fase) | Golpes que suenan «gordos» o duplicados | Media |
| 11 | `Sonido/SonidoInquietante.cs` 534/544 | Capas de peso y ropa con `PlayOneShot` en cada pisada, sin límite | Al correr se amontonan (barro de ropa y golpes graves) | Media |
| 12 | `Infectados/SonidoCazador.cs` 69 | `PlayOneShot` de apoyos, ropa, respiración y pasos sin límite por cazador | En la carrera se amontonan | Media |
| 13 | `Infectados/SonidoCazador.cs` 92 | `fuente.Stop()` al pasar a Mirada/Alcanzado (el silencio buscado) | El silencio es correcto, pero con clic | Baja |
| 14 | `Infectados/DirectorCazadores.cs` 399 | `fuenteCasa.Stop()` al cambiar de secuencia | Clic en el golpe contra la cabaña | Baja |
| 15 | `Cabana/ViajeFurgoneta.cs` 281/315, `Vistas/TransicionNegro.cs` 259/300 | `Stop()` al llegar al fin de un bucle y al terminar el negro | Clic al final de los negros si el bucle no tenía «sale» | Baja |
| 16 | `Sonido/Musica/MusicaMundo.cs` 143/186 | `Stop()` de canción y estática al cambiar de aparato o al callar | Clic al pasar de la radio del abuelo a la tele, etc. | Baja |
| 17 | `Sonido/Musica/DirectorMusica.cs` 168, 482, 501 | `Stop()` del momento contado y de la voz de música al arrancar otro tema | Corte de música si aún sonaba (raro, pero posible) | Baja |
| 18 | Todo el juego | Prioridades sueltas (solo la música tenía) con unas 40–50 fuentes posibles a la vez (lechos 5, efectos 8+3+2, voces 3D 10, bucles, viaje 14, música 2+2+1…). Unity tiene 32 voces reales por defecto: si se pasan, calla las de menos prioridad **al azar entre iguales** | Sonidos que «desaparecen» sin motivo, a veces una voz | Media |
| 19 | `Infectados/SonidoCazador.cs` 68 | Cambia `pitch` de la fuente compartida antes de cada `PlayOneShot`: lo que ya suena se desafina | Respiración del cazador que se tuerce al pisar | Baja — **sin arreglar** (ver 4) |
| 20 | `Entorno/BosqueJuegoFases.cs` 104 | Altavoz del vídeo de la tele, aparte de los emisores; al poner el vídeo se apaga el emisor «tele» (bien), pero con la vista de la tele abierta el vídeo sigue sonando | Posible tele doble si hay vídeo y vista a la vez | Baja — **sin arreglar** (ver 4) |

Revisado y correcto (no se toca):
- **Director de silencio** (`NucleoSilencio.FactorHueco`): bajada, meseta y vuelta con curva suave; no corta. La respiración
  (`DirectorSilencio` 286–301) se pausa ya a volumen 0.
- **Radio con corte** (`MusicaMundo` 290): el `Stop()` llega cuando el volumen ya es 0; el corte es del guion.
- **Bucles del pueblo** (`SonidoInquietante.Bucles`): fundido de 1,5 s antes de destruir.
- **Lechos y música vieja de BosqueSonido**: el `Stop()` solo llega con el nivel ya a 0.
- **Rolloff 3D**: todas las fuentes 3D tienen caída lineal y `maxDistance` (BosqueSonido, SonidoInquietante, cazadores,
  altavoz de la tele, radio del bar). No hay fuentes 3D sin caída.
- **Disparos cada fotograma**: no hay. Los que se llaman en `Update` van con temporizador (pasos, respiración del cazador,
  rachas, fauna) o por cambio de estado.
- **Viento y estufa duplicados**: «brasas» y «reloj» se piden desde `BosqueJuegoFases` y `EnganchePartida`, pero con el
  mismo id de emisor, así que hay un solo dueño (el segundo actualiza al primero). El viento solo lo tienen los lechos de
  BosqueSonido; SonidoInquietante solo los multiplica. En Valdara, `campanario_viento` es una campana, no un viento.
- **Música encima de radio, tele y diálogo**: ya se aparta (DirectorMusica mira `NivelEmisor` de tele/voces, `cierreBajoVoz`,
  y la regla 9 deja la música de fondo cerrada en el juego).

## 2. Arreglo: una pieza común

Nuevo `Assets/Scripts/Sonido/Mezcla.cs` (namespace `TheFog.Sonido`), con cuatro cosas:

1. **`Mezcla.Soltar(fuente, segundos)`** en lugar de `Stop()`. Lo que estaba sonando pasa a una *cola*: una fuente de reserva
   (hay 16, en un objeto «MEZCLA (colas de sonido)» que no se destruye al cambiar de escena) con el mismo clip, muestra,
   posición, tono, paneo, modo 2D/3D, caída, reverb y paso bajo, que baja a 0 en esos segundos. La fuente original queda
   parada y libre en el acto, así que el patrón de siempre (`Stop → clip → Play`) sigue funcionando igual, pero sin clic y
   sin cortar la cola del anterior. Si no sonaba o ya estaba a volumen 0, es un `Stop()` normal. Tiempos fijos:
   `Seco` 40 ms (cortes a propósito), `Efecto` 80 ms, `Bucle` 250 ms, `Musica` 600 ms.
2. **`Mezcla.Cabe(categoría, máximo, duración)`**: limitador de voces para `PlayOneShot`. Dos disparos de lo mismo con menos
   de 30 ms entre ellos cuentan como uno; y nunca más de «máximo» de una categoría sonando a la vez.
3. **`Mezcla.Prioridad`**: tabla única (voz 16, susto 24, interfaz 40, lecho 56, música 72, pasos 96, efecto 3D 112,
   detalle 160). Si faltan voces reales, se pierde antes la ropa que una voz o el viento.
4. **Vista 2D**: `VistaFog` avisa con `Mezcla.EnVista(bucle, esTele)` y `Mezcla.FueraDeVista()`; BosqueSonido baja el lecho
   que use ese mismo clip y, si es la tele con sonido propio, los emisores «tele» y «tele_z». Un solo dueño por sonido.

Dónde se aplica:

| Problema | Arreglo |
|---|---|
| 1 viento doble | El lecho con el mismo clip que la vista se calla (en 0,35 s) mientras la vista está abierta y vuelve al cerrarla |
| 2 tele doble | Los emisores «tele»/«tele_z» del mundo bajan a 0 mientras la vista de la tele tiene sonido propio; con la tele en nieve o apagada (vista sin bucle) siguen sonando |
| 3–4 saltos del director | BosqueSonido suaviza el factor externo de cada lecho y de cada emisor (cambio máximo 0→1 en 0,35 s). El hueco antes del susto baja en 2–4 s, así que conserva su forma |
| 5–9, 13–17 cortes | `Stop()` → `Mezcla.Soltar(...)` con el tiempo que toca (ver comentarios «Hilo mezcla» en cada línea) |
| 10 efectos dobles | `Sonar`: el mismo clip, una vez por instante y como mucho tres encima |
| 11 capas de pisada | Peso y ropa: como mucho dos de cada |
| 12 cazador | Como mucho cuatro sonidos por cazador |
| 18 prioridades | Puestas en BosqueSonido (interfaz, pasos, música, lechos, efectos 3D, emisores: voz o lecho), SonidoInquietante (voces 3D, bucles, capas) y VistaFog |

Los silencios a propósito siguen: el del cazador al mirar pasa a ser un corte de 40 ms (al oído, silencio de golpe; sin
clic) y el hueco antes de los sustos no se toca.

Archivos tocados:
- `Assets/Scripts/Sonido/Mezcla.cs` (nuevo)
- `Assets/Scripts/Entorno/BosqueSonido.cs`
- `Assets/Scripts/Sonido/SonidoInquietante.cs`
- `Assets/Scripts/Vistas/VistaFog.cs`
- `Assets/Scripts/Cabana/ViajeFurgoneta.cs`
- `Assets/Scripts/Vistas/TransicionNegro.cs`
- `Assets/Scripts/Sonido/Musica/MusicaMundo.cs`
- `Assets/Scripts/Sonido/Musica/DirectorMusica.cs`
- `Assets/Scripts/Infectados/SonidoCazador.cs`
- `Assets/Scripts/Infectados/DirectorCazadores.cs`
- `tools/infectados/ComprobarUnity/ComprobarUnity.csproj` (compila también `Mezcla.cs`)
- `docs/hilos/mezcla.md` (este informe)

## 3. Cómo comprobarlo en Unity, paso a paso

Antes: abrir `Bosque.unity` (o reconstruirla con `THE FOG → Bosque → 2`), Play, auriculares. En la jerarquía, durante Play,
debe aparecer «MEZCLA (colas de sonido)» la primera vez que algo se suelte; sus hijas «Cola N» se encienden y apagan solas.

1. **Viento doble (1).** Dentro de la cabaña, mirar por la ventana. Antes: el viento cambiaba de color (tubo/fase) al abrir.
   Ahora: el viento de la vista sustituye al del mundo; al abrir y cerrar no debe oírse ni un salto ni un hueco largo
   (fundido de 0,35 s). Repetir con el diario.
2. **Tele doble (2).** Encender la tele en un programa con voz, acercarse y abrir su vista. Debe oírse una sola voz de tele.
   Cerrar: vuelve la del mundo. Probar también en nieve: ahí la tele del mundo sigue sonando.
3. **Saltos del director (3–4).** Con la consola de desarrollo o el estado de partida, subir la niebla por encima del umbral
   sin viento (`silencio.json`, `nieblaSinViento`) o pasar de tarde a noche: el viento y los grillos se van en ~0,35 s, no de
   un fotograma a otro. Un hueco antes de un susto (`DirectorSilencio` → menú contextual «Probar: hueco antes (3 s)») debe
   sonar igual que antes.
4. **Robos de voz (5–6).** De noche, con fauna activa, quedarse quieto un par de minutos cerca del claro. No deben oírse
   llamadas cortadas a la mitad ni clics. En la jerarquía, las «Cola N» se encienden cuando se roba una voz.
5. **Pisadas (7, 11).** Correr sobre madera y sobre grava 10 s: sin chasquidos y sin «barro» de capas graves y ropa.
6. **Cambio de bucle (8–9).** Zapear en la vista de la tele: el cambio sigue siendo seco, pero sin clic.
7. **Efectos dobles (10).** Interactuar con la puerta y los objetos varias veces seguidas rápido: cada golpe suena una vez.
8. **Cazador (12–13).** En una carrera de cazador: los apoyos no se amontonan; al pasar a Mirada el silencio es inmediato y
   limpio (sin clic).
9. **Negros y viaje (15).** Dormir (negro de fase) y hacer el viaje en furgoneta: al acabar no debe haber clic.
10. **Radio y música (16–17).** Ir de la radio del abuelo a la tele en Valdara; pedir dos momentos contados seguidos: sin clic
    ni corte.
11. **Prioridades (18).** En `Project Settings → Audio`, ver «Max Real Voices» (32). Con mucha carga (noche, fauna, cazador,
    tele) los que se callen deben ser ropa, crujidos y colas, nunca voces ni lechos. El Profiler de audio enseña cuántas voces
    son reales y cuántas virtuales.

Comprobado sin Unity: `tools/sonido`, `musica`, `menu`, `vistas`, `cabana`, `dialogos_2`, `fauna` e `infectados` dan
«TODO BIEN» (0 errores). `menu` compila todo `Assets/Scripts`, así que cubre cada archivo tocado.

## 4. Lo que no se ha podido comprobar y lo que queda

- **Nada se ha escuchado.** Los tiempos (40/80/250/600 ms, 0,35 s) y los límites (2, 3, 4 voces) son de criterio; puede hacer
  falta ajustarlos de oído.
- Las colas copian el paso bajo, pero no el paso alto ni la saturación de la radio (`MusicaMundo`): durante los 80 ms de cola
  la radio suena algo más limpia. Si se nota, se sube el `Seco`.
- **Sin arreglar (19):** `SonidoCazador` cambia el tono de su única fuente en cada `PlayOneShot`. Arreglarlo bien pide una
  segunda fuente por cazador; queda para el hilo de infectados o para una segunda pasada.
- **Sin arreglar (20):** el altavoz del vídeo de la tele (`BosqueJuegoFases.altavozTele`) no se baja con la vista de la tele
  abierta. Solo importa si hay vídeo y vista a la vez; no se ha podido ver si ese caso existe en la partida.
- `EscritorioCabana.cs` 269 usa `AudioSource.PlayClipAtPoint` para la voz del casete: crea una fuente suelta sin prioridad. No
  se toca (una sola voz, no se solapa), pero si se amontonan voces conviene pasarla por un emisor.
- Las cifras de fuentes simultáneas son estimadas leyendo el código, no medidas.

## 3/12/2026 · Los dos pendientes (coordinador)

- **19, cazador:** la respiración y el tarareo van por una segunda fuente (`SonidoCazador.voz`), con su tono propio y un
  sonido largo a la vez. Los pasos, apoyos y ropa siguen por la primera: ya no desafinan la respiración. En la mirada se
  sueltan las dos (40 ms).
- **20, altavoz del vídeo de la tele:** con la vista de la tele abierta y su propia voz (`VistaFog.VisibleTeleConVoz`), el
  altavoz del vídeo del salón baja a cero en 0,3 s y vuelve al cerrarla (`BosqueJuego.AltavozTele`).

Compilado contra esbozos; no probado en Unity ni escuchado.
