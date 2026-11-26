# Fred: el personaje, a medio hacer (estado a 26/11/2026)

Josemi pasó el modelo de Fred el 25/11 (hecho en Tripo). Aquí está todo lo que se ha hecho con él y lo que falta para
verlo en el juego. **Nada de esta carpeta está en la escena todavía:** en el bosque Fred sigue siendo la silueta
estática del pack.

Convención de todos los archivos: Fred en el origen, pies en z = 0, 1,74 m de alto, mira a −Y, su derecha es −X, Z
arriba (en Unity: local = (−x, z, −y); mira a +Z).

## De dónde sale

- El original es un zip de 147 MB (`Fred_tripo.fbx`, 141 MB: **4.906.418 triángulos**, una sola malla cerrada, un
  material, texturas de 4096 px, en pose A). No cabe en GitHub (límite de 100 MB por archivo): lo tiene Josemi en su
  Drive y hay una copia local, fuera de git, en `ArtSource/Tripo/fred/tripo-out/`.
- `referencia/fred_base.py` lo deja a escala y saca `Fred_ref.blend` (el original entero, 177 MB) y
  `Fred_media.blend` (250.000 triángulos, para medir deprisa). Los dos están también en `tripo-out/`, fuera de git;
  si faltan, se regeneran con ese guion. `referencia/ref_*.png` son las vistas del original con las que se compara.

## Qué hay hecho

| Carpeta | Qué es | Estado |
|---|---|---|
| `malla_v1/` | Malla de juego: **8.868 triángulos**, cerrada, de una pieza, UV nuevas (19 islas, sin solapes), color y relieve horneados a 1024 px. Sale entera de `aligerar.py` en 86 s. | Revisada por dos revisores independientes: aspecto **apta**; geometría **apta con arreglos**. |
| `malla_v1_rodillas/` | La misma con el reparto de triángulos que propuso el revisor de geometría (8.872 triángulos). Sube la densidad en rodillas, costado de la cadera y detrás del hombro; no en el glúteo ni detrás de la axila. | Generada y medida por el revisor. Sin segunda revisión. |
| `malla_v2_a_medias/` | Solo el `aligerar.py` de la corrección completa, que se cortó a mitad del segundo ensayo. | **Sin comprobar. Puede no funcionar.** |
| `esqueleto/` | `Fred_Rig_Ajustado.blend`: los 20 huesos de `Fred_Rig.blend` llevados al cuerpo de este modelo (`marcas_final.json`, `ajustar_rig.py`). | Revisado: un segundo agente midió por su cuenta y solo corrigió la unión cráneo-cuello (1,7 cm). |
| `revisiones/` | Lo que entregó y lo que dijo cada revisor (`*.json`) y sus guiones de medida, para volver a pasarlos sobre la malla siguiente. | — |
| `util/` | `vistas.py` (láminas de cuerpo, detalle y «retro» a 180 px), `montaje.py`, `medir_andar.py`. | — |
| `flujo/` | Los encargos a los agentes: malla y esqueleto (el que se cortó) y pesos (redactado, **sin lanzar**). | — |

Fuera de esta carpeta, ya en su sitio:

- `tools/fred_animaciones.py`, rehecho: piernas por cinemática inversa con los pies plantados (no patinan), y la
  llamada medida contra la hoja de la puerta. **Probado solo sobre el esqueleto sin malla.**
- En Unity: `FredPersonaje.cs` (material mate con el color y el relieve, carpeta
  `Assets/Models/Retro/Personajes/Fred`, medida de las cuatro tomas sin entrar en Play), `FredLlegada.ContactoPrevisto`
  y `HojaPrevista`, una comprobación nueva en el menú 3 y medidas del personaje en la prueba de Play (mano en cada
  golpe, que no atraviese la puerta, que pise el porche; capturas 27b, 27c y 28b). **Compila
  (`tools/compilar_sin_unity.sh`); no se ha ejecutado en Unity.**

## Lo que encontraron las revisiones de la malla

Único defecto de gravedad media: **rodillas, caderas y parte de atrás del hombro tienen casi la misma densidad que
los paños lisos** (rodilla: arista de 35 mm, 3 anillos en 10 cm), mientras cabeza y manos se llevan el 37 % de los
triángulos. A 180 px no se ve, pero hay que decidirlo **antes de poner los pesos**: cambiar la malla después los
invalida. El resto son detalles: dos esquirlas negras en el pelo, 8 triángulos largos y finos junto a las muñecas y la
entrepierna, orejas con láminas finas, 43 % de la textura vacía, relieve horneado con una sola muestra.

Aviso para los pesos: la manga va unida al tronco hasta 4 cm por encima del codo, con una ranura estrecha debajo de
la axila (así viene el original). Con pesos automáticos, al levantar el brazo para llamar se cruzan 67 pares de caras
en la axila derecha. Arreglo propuesto: pintar la ranura (z de 1,10 a 1,17, cara interior de la manga y costado) con
el peso del pecho, no del brazo.

## Lo que falta, por este orden

1. **Elegir malla.** O terminar la corrección (`malla_v2_a_medias`: rodillas, caderas, glúteo, detrás del hombro y
   de la axila; de paso las esquirlas del pelo y los triángulos finos) y volver a revisarla, o quedarse con
   `malla_v1_rodillas`.
2. **Pesos.** Unir malla y esqueleto. El encargo está en `flujo/fred-pesos.js`: cuatro influencias como mucho, corte
   seco en el puño del jersey (la mano gira más de 100° respecto a la manga al llamar), cabeza y botas rígidas, y la
   ranura de la axila como se dice arriba. Revisar doblando las articulaciones al límite y con las cuatro animaciones.
3. **Afinar `tools/fred_animaciones.py` con la malla real:** cuánto cuelgan los brazos, la inclinación de la mano,
   que la manga no roce la madera al esperar, y el giro de la mano en el puño.
4. **Exportar** con `tools/fred_exportar.py` a `Assets/Models/Retro/Personajes/Fred/Fred.fbx`, con `Fred_Color.png`
   y `Fred_Normal.png` al lado. No ponerlo bajo ninguna carpeta `/Tripo/` (ahí el relieve se importa de otra manera).
5. **Unity:** `THE FOG → Fred → 1` (Avatar, tomas, material, prefab y medida de las tomas), reconstruir la escena
   (`THE FOG → Bosque → 2`), menú 3 y la prueba de Play (menús 5 y 4). Mirar las capturas 27b, 27c y 28b.
6. Pasar a `tools/` los guiones definitivos (aligerar, ajustar esqueleto, montar pesos) y guardar `Fred.blend` en
   `ArtSource/Blender/Fred/`. Entonces se puede borrar esta carpeta.

## Datos que hacen falta para no volver a medirlos

- **La llamada.** En el punto de espera, visto desde Fred: el contacto está 0,121 m a su derecha, 0,434 m delante y
  a 1,420 m del suelo. **La hoja no la tiene de frente:** su cara queda en diagonal, a su derecha y delante (la
  normal de la madera forma 55,7° con el frente de Fred), a 0,345 m de su centro. Por eso llama **con el dorso de la
  mano**, de revés. Los golpes van en los fotogramas 20 y 33 de `Fred_Llamar` (0,667 s y 1,100 s).
- **El constructor pone el contacto a 4 cm del plano de las bisagras** y la cara de la hoja puede estar a unos 3 cm:
  la mano puede quedarse 1 cm corta. La prueba de Play escribe en el registro dónde está la cara de la hoja.
- **Unity y el esqueleto humanoide:** al pasar las tomas por su Avatar puede repartir parte del giro de la mano por
  el antebrazo. Se ve con la medida de las tomas del paso 5.
- **Articulaciones medidas sobre la malla** (lado izquierdo; el derecho, simétrico): hombro (0.200, 0.063, 1.400),
  codo (0.308, 0.068, 1.110), muñeca (0.402, 0.008, 0.889), cadera (0.088, 0.015, 0.92), rodilla (0.132, 0.035, 0.51),
  tobillo (0.154, 0.067, 0.10). Brazos a 21,6° de la vertical; codo flexionado 15° en reposo. Sin huesos de dedos ni
  de clavícula.
- **Blender sin ventana:** `"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --factory-startup
  --disable-autoexec [archivo.blend] -P guion.py -- argumentos`. Cada guion trae su modo de uso en la cabecera.

## Por qué se quedó a medias

La malla y el esqueleto se encargaron a varios agentes a la vez (uno construye, otros revisan sin conocer sus
cifras). La corrección de la malla se cortó al agotarse el cupo de uso de la cuenta. Para seguir conviene lanzar
menos agentes de una vez.
