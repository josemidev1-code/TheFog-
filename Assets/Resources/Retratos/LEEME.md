# Retratos: las imágenes 2D de los diálogos

Decisión de Josemi (1/12/2026): las conversaciones ocurren sobre una **imagen 2D estática y muy detallada**, como en
*No, I'm Not a Human* y *MOLDRISE*. Aquí va una imagen por cada id de `docs/coordinacion/guion/IMAGENES.md` (qué se ve
en cada una, sus variantes y su prioridad). El código que las enseña es `Assets/Scripts/Dialogo/RetratosFog.cs`
(lo usan `DialogoPantalla` y `PantallaPartida`).

## Archivo

- **Nombre:** el id exacto, en minúsculas, con extensión `.png`: `tienda_remedios.png`, `tienda_remedios_infectada.png`,
  `mirilla_tomas.png`… El id es el que lleva el campo `"imagen"` del diálogo, del nodo o de la carta.
- **Tamaño:** 960 × 540 píxeles (16:9, apaisada). Si no es 16:9 se recorta por los lados o por arriba y abajo para llenar
  la pantalla, sin deformarse: lo importante, en el centro.
- **Formato:** PNG de 8 bits por canal, sin transparencia (RGB).
- **Mirilla:** las `mirilla_*` se enseñan recortadas en un círculo en el centro de la imagen. Que lo importante (la cara,
  la bolsa, el perro) quepa en un círculo de unos 500 px de diámetro centrado.

## Ajustes de importación en Unity

Al seleccionar el PNG, en el inspector:

| Ajuste | Valor |
|---|---|
| Texture Type | Default |
| Texture Shape | 2D |
| sRGB (Color Texture) | Activado |
| Alpha Source | None |
| Non-Power of 2 | None |
| Read/Write | Desactivado (no hace falta) |
| Generate Mip Maps | **Desactivado** |
| Wrap Mode | Clamp |
| Filter Mode | **Point (no filter)** |
| Max Size | 1024 |
| Compression | **None**, o **High Quality** si pesa demasiado |

El juego la reduce a su resolución baja (`RetratosFog.AlturaJuego`, 180 px de alto, la misma que `PixelArtCamera`) y
le pone el mismo grano y la misma viñeta que al resto de pantallas: así parece del mismo juego que el 3D. Se pinta
con filtro Point: sin suavizar.

## Estilo (resumen de IMAGENES.md)

- Paleta desaturada: grises, ocres, verdes apagados. **Una sola luz cálida** por imagen; el resto, frío.
- España rural, noviembre de 1987. Casi nunca una cara entera y de frente: algo la corta (reja, biombo, marco de la
  mirilla, contraluz). Nada de sangre.
- **Versión «infectado»:** la misma imagen con dos o tres cambios pequeños (la vela apagada, un paso fuera de la luz,
  la cabeza ladeada hacia el monte, las manos moradas).

## Si falta una imagen

El diálogo funciona igual: sale una tarjeta oscura con el nombre del sitio (`lugares.json`, en esta carpeta; o el
campo `"lugar"` del diálogo). En una carta, si falta la imagen, la carta sale como siempre, sobre el mundo apagado.
En la consola del editor aparece «[Retratos] Falta Resources/Retratos/<id>.png».

Las imágenes las hace una persona; no se generan aquí.
