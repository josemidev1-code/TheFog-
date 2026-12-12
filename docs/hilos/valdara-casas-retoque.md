# Hilo: retoque de las casas de Tripo de Valdara

12/12/2026. Rama `claude/desarrollo`. Hecho en el PC de Josemi con Blender 5.2 sin ventana. Sigue al hilo
`valdara-modelos.md` (que las preparó y las colocó). No se han gastado créditos de Tripo ni se ha descargado nada.

## Estado
- **Modelos retocados y comprobados en Blender** (medidas, pivote y fachada iguales que antes: la malla no se toca).
- **Imagen del juego: simulada, no vista en Unity.** Las capturas «juego_simulado» imitan en Blender lo que hace
  `PixelArtCamera` (180 líneas, niebla de Valdara, paleta de 32 colores con tramado Bayer y linterna). Sirven para
  comparar antes y después, pero la luz real de la escena es otra. **Falta verlo en Unity.**
- Código del juego: no se ha tocado ninguno.

## Por qué se veían mal
1. **El juego pinta a 180 líneas y con 32 colores.** La textura de Tripo es una foto con desconchones, manchas y
   sombras pintadas. A ese tamaño todo ese detalle fino se queda en ruido, y el tramado lo empeora.
2. **El enfriado de la primera tanda.** La paleta solo tiene tonos claros cálidos; los blancos fríos caían en su gris
   verdoso y la cal salía a manchas azuladas mezcladas con ocre.
3. **Brillo y relieve de más.** Llevaban mapa de normales y de rugosidad: con la linterna brillan como plástico, y
   las casas de piezas de al lado son mates.
4. **Traseras ciegas.** Tripo solo dibuja la fachada. Por detrás (bocacalles, corrales) eran un paño liso, además
   estirado en el fondo.
5. **La casa grande** quedó con la trasera rugosa al bajar de 5 millones de triángulos a 24.000. No se ha rehecho.

## Qué se ha hecho (las 12: 10 casas y 2 bloques de pisos)
- **Color** (`tools/valdara_retocar_textura.py`): filtro de mediana (quita el grano sin emborronar bordes), textura a
  512 px (1024 en los pisos), color más cálido y con más contraste entre cal, piedra, madera y teja, y 28 colores por
  casa sin tramado (paños lisos, como pintada a mano). Los pisos, con menos saturación (eran muy naranjas).
- **Material mate, solo color:** fuera el mapa de normales y el de rugosidad (se borran los archivos). Cada casa pasa
  de 1,5 MB a unos 0,4 MB.
- **Ventanas en la trasera** (`tools/valdara_retocar.py`): se hornea la fachada reflejada sobre el muro de atrás, solo
  por encima de la planta baja (una puerta pintada detrás parecería llamable). Hecho en `casa_estrecha`,
  `casa_balcon`, `casa_dos_plantas`, `casa_anexo` y `pisos_portal`. `casa_alta`, `casa_rejas` y `casa_baja` ya tenían
  ventanas detrás. En `casa_piedra_grande`, `casa_tejadillos` y `pisos_balcones` la copia salía rota y se ha dejado el
  muro liso; `casa_porche` es de una planta y tampoco se toca.
- **No cambia:** la malla (`.bin`), las medidas, el pivote, la fachada ni los nombres de carpeta y de `.gltf`. El
  constructor (`ValdaraBuilder.Tripo.cs`) las coloca igual. La textura pasa de `_Grande_Color.jpg` a
  `_Grande_Color.png`.

Capturas en `docs/capturas/valdara_casas/`: `modelos_1/2.png` (los modelos con luz de día, antes y después, de frente
y por detrás) y `juego_simulado_1/2.png` (imitación de la imagen del juego).

## Cómo probarlo en Unity
1. Abrir Unity y esperar a que reimporte `Assets/Models/Retro/Tripo/Valdara/` (borrará los `.meta` de las texturas
   que ya no existen y creará los de las `.png`).
2. `THE FOG → Valdara → 1. Construir escena de Valdara`. La línea «Puesto:» tiene que dar las mismas casas que antes.
3. Recorrer el pueblo con la linterna y mirar: que la cal no salga a manchas, que no brille, que el color no quede
   demasiado naranja al lado de las casas de piezas, y las ventanas de detrás desde una bocacalle.

## Si hay que ajustar
- Demasiado cálidas o demasiado vivas: bajar `CALIDO` o la saturación (columna de la tabla) y repetir.
- Para repetir hay que partir de las texturas de la preparación: `git checkout <commit anterior> --
  Assets/Models/Retro/Tripo/Valdara/<casa>` y `BLENDER="ruta/blender.exe" bash tools/valdara_retocar_tanda.sh <casa>`.

## Pendiente
- Verlo en Unity (arriba).
- Trasera de `casa_piedra_grande`, `casa_tejadillos`, `pisos_balcones` y `casa_porche`: siguen lisas.
- Las paredes onduladas de los pisos (la malla de Tripo) no se han enderezado: habría que rehacer la malla.
- Coches, banco, papelera y farola no se han tocado.

## Archivos
- Nuevos: `tools/valdara_retocar.py`, `tools/valdara_retocar_textura.py`, `tools/valdara_retocar_tanda.sh`,
  `docs/capturas/valdara_casas/*.png`, este informe y 12 `*_Grande_Color.png`.
- Cambiados: los 12 `.gltf` de casas y pisos (una sola textura, material mate).
- Borrados: 12 × (`_Grande_Color.jpg`, `_Grande_Normal.png`, `_Grande_Rugosidad.jpg`).
