# Hilo «Diálogos 2» (`claude/dialogos-2`)

Rama `claude/dialogos-2`, sobre `claude/demo-completa`. Sin PR. Encargo: apartado 12 del guion maestro (la pantalla de
diálogo enseña la imagen 2D; los diálogos D02, D03, D04, D06, D16, D17 y D18). D19 `umbral_radio` **no** se escribe:
su tratamiento está pendiente de aprobar.

**Nada de esto se ha visto en Unity.** Aquí no hay Unity: el código está escrito y compilado contra esbozos de
UnityEngine (`tools/dialogos_2/comprobar.sh`).

| Pieza | Escrito | Compilado (esbozos) | Probado en Unity |
|---|---|---|---|
| 1 · La pantalla de diálogo enseña la imagen (y las cartas, y la mirilla) | sí | sí | **no** |
| 2 · Diálogos D02, D03, D04, D06, D16, D17 y D18 | en curso | — | **no** |

## 1. La imagen 2D

Decisión de Josemi: las conversaciones ocurren sobre una imagen 2D estática (guion maestro, apartado 6;
`docs/coordinacion/guion/IMAGENES.md`).

**Qué cambia para quien juega.** Al empezar una conversación que trae `"imagen"`, la pantalla se funde a negro en
0,4 s y entra la imagen a pantalla completa. Está reducida a la resolución baja del juego (180 px de alto, como
`PixelArtCamera`), se pinta con filtro Point y lleva el mismo grano y la misma viñeta que las cartas, así que parece del
mismo juego que el 3D. Si un nodo cambia de imagen (Elena sale del biombo, la versión infectada), hay un fundido
cruzado de 0,35 s. Al acabar, la imagen se va a negro y vuelve el mundo. El subtítulo (hablante en ámbar, etiqueta de
origen) y los pensamientos de Daniel se pintan encima de la imagen, abajo; el panel de opciones, encima, como antes.

- **Mirilla:** una imagen cuyo id empieza por `mirilla_` se ve dentro del círculo de la mirilla, arriba, sobre negro.
- **Si falta la imagen:** tarjeta oscura con el nombre del sitio (campo `"lugar"` del diálogo o
  `Assets/Resources/Retratos/lugares.json`, que da sitios y nunca nombres de personas). El diálogo funciona igual.
- **Sin `"imagen"`** (como `fred_porche`): todo como antes, con el mundo 3D detrás y las líneas en `BosqueInterfaz`.
- **Cartas con imagen** (las del grupo D de Valdara, y las que la traigan después, como `mirilla_ojo`): sale la imagen
  desde negro, se ve sola 0,9 s y entra la hoja encima (las teclas esperan a que entre). Si falta el archivo, la carta
  sale como siempre.
- **La puerta de noche:** al mirar por la mirilla, la imagen del visitante (`mirilla_<vecino>`, o
  `mirilla_<vecino>_infectado/_infectada` si lo está y existe) se ve dentro del círculo; lo que se nota va escrito
  abajo, sobre una franja oscura.

**Cómo está hecho.**

- `DialogoDatos`: campos `imagen` y `lugar` en el diálogo, `imagen` en el nodo y en la variante. La imagen de un nodo
  (o de su variante, que manda) se queda puesta hasta que otro nodo traiga la suya.
- `DialogoReproductor`: sigue la imagen y avisa a la vista con una interfaz aparte, `IDialogoVistaImagen`, para no
  romper otras vistas.
- `DialogoPantalla`: pinta imagen, transiciones, tarjeta oscura, mirilla, subtítulo y pensamientos sobre la imagen.
- `RetratosFog` (nuevo): carga `Resources/Retratos/<id>`, la reduce a la resolución del juego (`AlturaJuego`, 180)
  con `Graphics.Blit` a una `RenderTexture` Point, y comparte grano, viñeta y círculo con `PantallaPartida`.
- `PantallaPartida`: `MostrarCarta(…, imagen)` (parámetro opcional) e `ImagenMirilla(id)` para la puerta.
- `CartaDatos` (motor): campos `imagen` y `dialogo`. El motor no los usa; el simulador los ignora.
- `Assets/Resources/Retratos/LEEME.md`: tamaño (960 × 540), formato PNG y ajustes de importación (Point, sin mipmaps,
  sin compresión o de alta calidad).

**Archivos compartidos tocados** (todo marcado `// Hilo diálogos 2:`): `DatosPartida.cs` (dos campos),
`PantallaPartida.cs`, `EnganchePartida.cs` (una línea en la carta y otra en la puerta), `EnganchesPueblo.cs`,
`EngancheCabana.cs` y `EstanciaValdara.cs` (pasan `c.imagen` a la carta), `tools/valdara_degrada/ComprobarUnity/Externos.cs`
(el esbozo de `MostrarCarta` con el parámetro nuevo).

## Cómo probarlo en Unity (pieza 1)

1. Abrir el proyecto y esperar a que compile sin errores.
2. Poner una imagen de prueba cualquiera de 960 × 540 en `Assets/Resources/Retratos/tienda_remedios.png` con los ajustes
   del `LEEME.md`.
3. Valdara (escena suelta): ir a la tienda y pulsar E. Debe fundirse a negro, entrar la imagen pixelada con grano y
   viñeta, y las líneas de Remedios ir abajo, legibles; las opciones, encima.
4. Ir al dispensario (sin imagen): debe salir la tarjeta oscura con «EL DISPENSARIO» y el diálogo funcionar igual.
5. Bosque: la conversación de Fred en el porche (sin imagen) debe verse exactamente como antes.
6. Una carta con imagen (`valdara_bar` con `bar_velas.png`): imagen sola un momento, luego la hoja.
7. Puerta de noche con `mirilla_tomas.png`: al mirar, Tomás dentro del círculo y el texto abajo.

## Lo que no he podido comprobar (pieza 1)

- Nada en Play: que `Graphics.Blit` desde `OnGUI`/carga funcione bien en URP con estas texturas, el tamaño real de los
  textos sobre la imagen a 1080p, cómo queda el panel de opciones sobre una imagen clara.
- La imagen no pasa por la paleta de 32 colores de `PixelArtCamera` (solo resolución, Point, grano y viñeta). Si se
  ve demasiado limpia al lado del 3D, el siguiente paso es pasarla por el mismo sombreador `TheFog/PixelPaleta`.
- La resolución baja es un número fijo (`RetratosFog.AlturaJuego = 180`), no se lee de la cámara.

## Avisos

- `tools/integracion/comprobar.sh` y `tools/cabana/comprobar.sh` ya no compilaban antes de este hilo (les faltan
  carpetas o esbozos); `tools/dialogos_2/comprobar.sh` compila todo junto.
