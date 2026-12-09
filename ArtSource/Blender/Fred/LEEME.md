# Fred: el personaje (estado a 9/12/2026)

Fred sale del modelo que Josemi hizo en Tripo (25/11). Aquí está cómo se convierte en el personaje del juego y qué se
ha comprobado. **Está en la escena y probado en Play.** Todo se rehace con guiones, sin pasos a mano.

Convención de todos los archivos: Fred en el origen, pies en z = 0, 1,74 m de alto, mira a −Y, su derecha es −X, Z
arriba (en Unity: local = (−x, z, −y); mira a +Z).

## 9/12: por qué no cerraba el puño en el juego, y el pulgar (manda sobre lo que diga más abajo del puño)

Josemi (9/12): «la mano de Fred no tiene rig y no se le cierra el puño al tocar la puerta». La forma «Puno» estaba en la
malla y el juego la ponía, pero no se veía. La causa, medida importando `Fred.fbx` en Blender: **las cuatro tomas traían
una curva de la forma «Puno» fijada a 0**. Blender la exporta siempre que la malla tiene formas. En Unity el Animator
aplica esa curva después de `Update`, y `FredLlegada` ponía el puño en `Update`: se lo borraba en cada fotograma. El
menú 3 daba «Fred cierra el puño al llamar» porque solo miraba que la forma existiera.

- **Código:** `FredLlegada` aplica el puño en `LateUpdate` (después del Animator) y en todos los fotogramas.
- **FBX:** `tools/fred_exportar.py` mete el puño de verdad en la toma `Fred_Llamar` (se cierra del fotograma 3 al 12,
  aguanta los golpes del 20 y el 33, se abre del 45 al 58); las otras tres siguen a 0. Lo hace con una propiedad «puno»
  del esqueleto y un controlador sin Python. Comprobado reimportando el FBX: huesos idénticos al anterior (840 curvas,
  diferencia 0) y «Puno» a 1,0 en los dos golpes.
- **Pulgar:** `tools/fred_puno.py` ahora lo cierra sobre los dedos (`PULGAR_A_PALMA = -18`, `PULGAR_A_DEDOS = 16`);
  antes quedaba tieso al lado del puño. Con más giro el pulgar pasa a ser lo que toca la hoja y el guion de
  animaciones saca el codo hacia fuera (probado con -22/16 y -22/10): no subirlo sin mirar la línea «brazo al llamar».
- **Postura:** la misma del 27/11 (hombro 49,5 y 29,8, codo 66,9; la mano toca a 0,2 mm del contacto).
- **Prueba de Play:** mide lo que la malla lleva puesto de verdad en cada golpe (`FredLlegada.PunoEnLaMalla`) y falla
  si no pasa del 90 %.
- **Huesos en los dedos: no.** La malla de Tripo trae los cuatro dedos pegados en un bloque (324 vértices en toda la
  mano): con huesos se doblaría igual que con la forma. Para dedos sueltos hace falta otra malla de mano.
- La cadena se ha pasado en la nube con Blender 5.2.5 como módulo de Python (`pip install bpy==5.2.5`), no en el PC.
  Fotos: `docs/capturas/fred_puerta/`. **Sin ver en Unity.**

## 27/11: la llamada, rehecha (manda sobre lo que diga más abajo de la llamada, salvo el 9/12)

Josemi pidió que la animación fuera mejor y que Fred «cogiera mejor la puerta». Lo que había: Fred esperaba al lado
del pomo, con la hoja en diagonal, y daba de revés con la mano abierta a 7 cm del canto. Lo que hay ahora:

- **De frente a la hoja**, casi en su centro (3 cm hacia la bisagra), con el contacto a 0,40 m del canto del pomo.
  `ACORDADO = (-0,12; -0,43; 1,32)` y `HOJA_NORMAL = (0, 1, 0)` en `tools/fred_animaciones.py`; en Unity,
  `FredLlegada.ContactoPrevisto = (0,12; 1,32; 0,43)` y `HojaPrevista = (0, 0, -1)`. El constructor pone el contacto
  **sobre la cara de fuera de la madera** (antes quedaba a 7 mm).
- **Con el puño cerrado.** El esqueleto no tiene dedos: `tools/fred_puno.py` añade a la malla la forma «Puno», que
  dobla el bloque de los cuatro dedos por los nudillos (72 grados) y por la mitad (88). El pulgar no se toca. En el
  juego la lleva de 0 a 100 `FredLlegada` mientras el estado es `Llamando`. Mirada en fotos de la mano: se lee como
  un puño; por la parte de la palma la geometría queda revuelta (no se ve al llamar).
- **Más erguido:** `TRONCO` de 6 a 2,5 grados y el contacto de 1,42 a 1,32 m (entre el pecho y el hombro): la mano ya
  no le tapa la cara. `RETROCESO` de 0,11 a 0,14 m: el golpe se ve más.
- **Medido en Blender:** hombro 49,5 grados adelante y 29,8 hacia dentro, codo 66,9; la mano toca a 0,2 mm del
  contacto y no atraviesa la hoja; a la manga le sobran 20 mm.
- **Medido en Unity** (`THE FOG → Fred → 1`, por el Avatar): en los dos golpes la mano queda a -1 mm de la madera (a
  1,1 y 0,8 cm del punto acordado). Menú 3: «el contacto y la hoja están donde los espera la animación (0,0 cm y 0,0
  grados)» y «Fred cierra el puño al llamar».
- **La hoja abre hacia fuera y Fred está delante:** antes de abrirla hay que apartarlo (`FredLlegada.Apartarse`).
- **Sin ver en Play.** La prueba mide la mano contra la hoja de verdad (tolera de -15 a +35 mm) y saca las fotos
  `27b` y `27c`.

Orden de la cadena con el puño: 4 `fred_montar.py` → **4b `fred_puno.py`** → 5 `fred_animaciones.py` → 6
`fred_exportar.py` (que ya no aplica modificadores, para que salgan las formas) → 7 Unity (`FredPersonaje` importa
ahora las formas). `fred_montar.py` rehace `Fred.blend` sin formas: tras él hay que volver a pasar el 4b.

Ojo con las rutas de salida de Blender: una ruta relativa («Temp/vistas») la resuelve contra la raíz del disco, no
contra el proyecto. Pasarlas completas.

## Estado

| Paso | Estado |
|---|---|
| Malla de juego (`Fred_Malla.blend`, 8.818 triángulos) | Hecha. Medida con los guiones de los revisores. |
| Esqueleto ajustado (`Fred_Rig_Ajustado.blend`, 20 huesos) | Hecho y revisado (25–26/11). |
| Pesos (`Fred.blend`) | Hechos. Mirados en imágenes con las cuatro animaciones. Sin revisión independiente. |
| Animaciones sobre la malla real | Pasadas: la mano toca la hoja sin atravesarla (medido en Blender). |
| `Fred.fbx` y texturas en `Assets/Models/Retro/Personajes/Fred/` | Exportados. |
| Unity: prefab, escena reconstruida, menú 3 y prueba de Play | Hecho y **probado en Play el 26/11**: prueba entera sin atajos superada (50 comprobaciones). |

## La cadena, por orden

Blender sin ventana: `"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --factory-startup
--disable-autoexec [archivo.blend] -P guion.py -- argumentos`. Cada guion trae su modo de uso en la cabecera.

| # | Guion | Entra | Sale |
|---|---|---|---|
| 1 | `en_curso/referencia/fred_base.py` | `Fred_tripo.fbx` (zip de 147 MB, fuera de git) | `Fred_ref.blend` y `Fred_media.blend` en `ArtSource/Tripo/fred/tripo-out/` (fuera de git) |
| 2 | `tools/fred_aligerar.py` (90 s) | `Fred_ref.blend` | `Fred_Malla.blend`, `Fred_Color.png`, `Fred_Normal.png`, `Fred_Malla_informe.json` |
| 3 | `tools/fred_ajustar_rig.py` | `Fred_Rig.blend`, `Fred_marcas.json` | `Fred_Rig_Ajustado.blend` |
| 4 | `tools/fred_montar.py` | `Fred_Malla.blend`, `Fred_Rig_Ajustado.blend` | `Fred.blend` (malla con pesos, hija del esqueleto) y `pesos.json` |
| 5 | `tools/fred_animaciones.py` | `Fred.blend` | las cuatro acciones dentro de `Fred.blend`; escribe medidas «[fred]» |
| 6 | `tools/fred_exportar.py` | `Fred.blend` | `Assets/Models/Retro/Personajes/Fred/Fred.fbx` con las dos texturas al lado |
| 7 | Unity: `THE FOG → Fred → 1`, `THE FOG → Bosque → 2`, menú 3 y prueba de Play | | `Fred.prefab`, escena con Fred |

Para comprobar: `tools/fred_comprobar.py` (caras que se cruzan y triángulos estirados por fotograma),
`tools/fred_foto.py` (fotos de cerca de una pose) y `tools/fred_vistas.py` (tiras de cuerpo entero y vista a 180 px).

Si se cambia la malla hay que repetir desde el paso 4 y repasar las medidas de `fred_montar.py` (alturas del faldón,
la axila y la bota, plano de la sisa). Si solo cambia el esqueleto, desde el 4 sin tocar nada.

No poner el FBX bajo ninguna carpeta `/Tripo/`: ahí el relieve se importa de otra manera.

## La malla: por qué la v2

Había tres candidatas. La revisión de geometría de la v1 pedía más triángulos en rodillas, caderas y detrás del hombro
antes de poner pesos. La corrección completa (`v2`), que se había cortado sin probar, funcionó a la primera y pasa sus
14 comprobaciones. Medida con `en_curso/revisiones/guiones_geometria/rev_densidad2.py` (triángulos por dm²):

| Zona | v1 | v1_rodillas | **v2** |
|---|---|---|---|
| Rodilla (anillos en 10 cm) | 20 (3,0) | 28–29 (3,2–3,6) | **36–39 (4,1–4,4)** |
| Glúteo | 15–18 | 17–19 | **26** |
| Pliegue del glúteo | 15,5 | 13 | **24** |
| Costado de la cadera | 15 | 23 | **23** |
| Detrás del hombro | 16 | 23,5 | **29** |
| Detrás de la axila | 16,5 | 13 | **25** |
| Punta del codo | 32 | 28 | **51** |
| Muslo y espinilla (paño liso) | 13–14 | 12–14 | 10 |

8.818 triángulos, 4.411 vértices, cerrada, de una pieza, sin cruces ni normales hacia dentro (`rev_topologia.py`).
Desviación respecto al original: 0,63 mm de media y 8,6 mm de máxima. A cambio tiene 15 triángulos largos y finos
(la v1, 9) y dos pliegues cerrados junto al codo izquierdo: no se ven en las vistas. Aspecto mirado en color
(`en_curso/malla_v2/vistas/`): sin las esquirlas negras del pelo. **No ha pasado una segunda revisión de aspecto.**

## Los pesos: cómo están hechos

`tools/fred_montar.py` lo explica en su cabecera. En corto: de los pesos automáticos de Blender solo se usa el reparto
entre cadera y piernas; lo demás son reglas sobre las zonas de este modelo y rampas a lo largo de cada hueso, iguales
a los dos lados.

- Piel de la mano, entera con la mano; puño del jersey, sin nada de mano (corte seco: al llamar la mano gira dentro
  de la manga).
- Tronco y brazo se reparten en una rampa de 12 cm centrada en el plano de la sisa. Por debajo de la axila la manga
  suelta es toda del brazo y el costado no lleva brazo.
- Faldón de la chaqueta (por encima de z = 0,84): como mucho un 35 % de muslo. Bota rígida por debajo de z = 0,095.
- Cabeza rígida por encima del plano de la base del cuello; el cuello, solo en el cuello de la camisa.

Recuento (`pesos.json`): 4 huesos como mucho por vértice, ninguno sin peso, nada sobre `root`, nada cruzado de lado.

Lo que se ha visto en imágenes: parado, andando (fotograma 9), llamando (fotograma 20, de frente, de lado y de
espaldas) y esperando. Mano y botas no se deforman; la axila derecha hace un pliegue al llamar, sin picos.

Lo que dice `fred_comprobar.py` y no se ha arreglado, porque no se ve:

- Con los brazos caídos la manga se mete 2–3 cm en el costado de la chaqueta (unos 45 pares de caras por lado). Es la
  misma tela y el mismo color. Si molestara, subir `COLGAR` en `fred_animaciones.py` (hoy 11°).
- Al llamar, el pliegue de la axila derecha cruza unas 250 caras por dentro y hay triángulos estirados hasta 8 veces.
- Al andar, la corva de la rodilla doblada a 68° cruza unas 60 caras.

## Las animaciones, con la malla puesta

`tools/fred_animaciones.py` mide la mano sobre la malla y coloca el brazo solo. No ha hecho falta tocarlo. Lo que
escribe con esta malla:

- Brazo al llamar: hombro 62,8° adelante y 40,5° hacia dentro, codo 81°. La mano toca en (−0,119, −0,428, 1,414), a
  6,3 mm del contacto acordado. No atraviesa la hoja; en los dos golpes queda a 1,6 mm de la madera. La manga queda
  justo en su límite (codo a 2 cm de la madera, puño sin atravesarla).
- Parado y esperando, a la manga derecha le sobran entre 11 y 57 mm hasta la madera.
- Andar: 1,24 m/s, pasos de 0,66 m, el pie apoyado no resbala; rodillas entre 4° y 68°.
- Golpes en los fotogramas 20 y 33 de `Fred_Llamar` (0,667 s y 1,100 s).

**Para que lo juzgue Josemi en el juego (se ve en la captura 27c):** al llamar, Fred se inclina bastante y la mano le queda delante de la
cara, a la altura de la nariz vista de frente. Es lo que sale del contacto acordado (1,42 m de alto) y de `TRONCO = 6`.

## En Unity (26/11)

Sin ventana, con Unity Hub abierto (`Unity.exe -batchmode -quit -projectPath . -executeMethod …`):
`TheFog.EditorTools.Entorno.FredPersonaje.Preparar`, `…Entorno.BosqueBuilder.Build` y
`…Entorno.BosqueComprobacion.ComprobarBosque` (el menú 3 con la escena abierta). La prueba de Play va con ventana:
`-executeMethod TheFog.EditorTools.BosquePrueba.Ejecutar` (unos 9 minutos; apaga el teclado y el ratón de verdad).

- **`THE FOG → Fred → 1`:** Avatar válido y humano. Tomas: Parado 1,00 s, Llamar 2,20 s con sus dos eventos, Andar
  1,07 s, Esperar 7,50 s. Malla de 1,75 m, pies en y = −0,02. Texturas importadas a 512 px.
- **Las tomas, medidas por el Avatar** contra el plano del contacto: Llamar, la mano a 5 mm en los dos golpes y a
  1,4–1,5 cm del punto acordado; Parado, lo más cerca 7 mm; Esperar, se mete 6 mm en ese plano (no en la hoja
  real: ver abajo); Andar, el braceo lo cruza 61 mm, que no cuenta porque andando no está ante la puerta.
- **Prueba de Play, contra la hoja de verdad:** en los dos golpes **la mano queda a 15 mm de la cara de fuera de la
  hoja** (el primero, a 4,1 cm del punto acordado); lo más que se arrima la mano o el cuerpo en la llamada y la
  espera, 14 mm; esperando, el punto más bajo queda entre 0,0 y 0,3 cm sobre las tablas. El contacto de la escena
  está a 7 mm de la madera, como se preveía.
- **Para que la mano toque:** adelantar unos 12 mm `CONTACTO` en `tools/fred_animaciones.py` a lo largo de
  `HOJA_NORMAL`, y repetir los pasos 5 a 7. No se ha hecho: a 180 px no se ve.

## Datos que hacen falta para no volver a medirlos

- **La llamada.** En el punto de espera, visto desde Fred: el contacto está 0,121 m a su derecha, 0,434 m delante y
  a 1,420 m del suelo. La hoja no la tiene de frente: su cara queda en diagonal, a su derecha y delante (la normal de
  la madera forma 55,7° con el frente de Fred), a 0,345 m de su centro. Por eso llama con el dorso de la mano.
- **El constructor pone el contacto a 4 cm del plano de las bisagras** y la cara de la hoja puede estar a unos 3 cm:
  la mano puede quedarse 1 cm corta. La prueba de Play escribe en el registro dónde está la cara de la hoja.
- **Unity y el esqueleto humanoide:** al pasar las tomas por su Avatar puede repartir parte del giro de la mano por
  el antebrazo. Se ve con la medida de las tomas de `THE FOG → Fred → 1`.
- **Articulaciones** (lado izquierdo; el derecho, simétrico): hombro (0.200, 0.063, 1.400), codo (0.308, 0.068,
  1.110), muñeca (0.402, 0.008, 0.889), cadera (0.088, 0.015, 0.92), rodilla (0.132, 0.035, 0.51), tobillo (0.154,
  0.067, 0.10). Brazos a 21,6° de la vertical en reposo. Sin huesos de dedos ni de clavícula.
- **Cortes de la malla:** el puño del jersey acaba en el plano de la muñeca; la manga se suelta del costado por
  debajo de z = 1,158; el bajo de la chaqueta está en z = 0,84 y se separa 5 cm del pantalón por delante y 3 por
  detrás; el pantalón tapa la bota desde z = 0,12.

## La carpeta `en_curso/`

Queda como historial: las mallas descartadas (`malla_v1`, `malla_v1_rodillas`), las medidas de la v2, lo que dijeron
los revisores y sus guiones (`revisiones/`), las vistas del original (`referencia/`) y los encargos a los agentes
(`flujo/`). Nada de la cadena depende de ella salvo `referencia/fred_base.py`. Se puede borrar cuando Josemi quiera,
moviendo antes ese guion a `tools/`.
