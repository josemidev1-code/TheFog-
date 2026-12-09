# Hilo Fred y puerta — el puño que no cerraba y la puerta de tablas

9/12/2026. Encargo de Josemi: «la mano de Fred no tiene rig y no se le cierra el puño al tocar la puerta» y «cambia la
puerta, que está el pomo al revés y tiene agujeritos».

**Nada de esto se ha visto en Unity.** Lo de Blender sí se ha ejecutado y fotografiado (en la nube, con Blender 5.2.5
como módulo de Python). Estado de cada cosa, al final.

## 1. El puño de Fred

### Qué pasaba

El puño existía: es la forma «Puno» de la malla y `FredLlegada` la llevaba de 0 a 100 al llamar. No se veía porque
**las cuatro tomas de `Fred.fbx` traían una curva de esa forma fijada a 0**. Blender exporta esa curva siempre que la
malla tiene formas, se anime o no. En Unity el Animator aplica las curvas de la toma después de `Update`, y el juego
ponía el puño en `Update`: el Animator lo devolvía a 0 en cada fotograma. Lo he medido importando el FBX del
repositorio en Blender: `Fred_Andar`, `Fred_Esperar`, `Fred_Llamar` y `Fred_Parado` traían «Puno» = 0 de principio a fin.

El menú 3 decía «Fred cierra el puño al llamar» porque solo comprobaba que la forma estuviera en la malla, y la prueba
de Play no miraba el puño.

### Qué he hecho

- **`FredLlegada.cs`:** el puño se calcula en `Update` y se aplica en `LateUpdate`, después del Animator, en todos los
  fotogramas. Con esto basta para que cierre, aunque el FBX fuera el viejo.
- **`tools/fred_exportar.py` y `Fred.fbx` nuevo:** la toma `Fred_Llamar` lleva ahora el puño dentro: se cierra del
  fotograma 3 al 12 (mientras sube el brazo), aguanta los dos golpes (20 y 33) y se abre del 45 al 58. Las otras tres
  tomas siguen a 0, que es lo suyo. Así el Animator y el código dicen lo mismo.
- **`tools/fred_puno.py`:** el pulgar se cierra sobre los dedos. Antes no se tocaba y quedaba tieso al lado del puño.
- **`BosquePruebaDriver.cs`:** en cada golpe mide cuánto puño lleva puesto de verdad la malla
  (`FredLlegada.PunoEnLaMalla`) y falla si no pasa del 90 %.

Fotos (Blender): `docs/capturas/fred_puerta/fred_antes_ahora.png` (arriba, como se veía; abajo, ahora) y
`fred_llamar_secuencia.png` (la llamada entera).

### Lo que no he hecho, y por qué

**No le he puesto huesos a los dedos.** La malla de Tripo trae los cuatro dedos pegados en un bloque (toda la mano son
324 vértices): con huesos se doblaría exactamente igual que con la forma, y habría que rehacer el Avatar de Unity sin
poder probarlo aquí. Si se quiere una mano con dedos sueltos, hace falta otra malla de mano; lo apunto en peticiones.

### Comprobado fuera de Unity

- El FBX nuevo, reimportado en Blender: 20 huesos, 4.411 vértices, formas «Basis» y «Puno»; las 840 curvas de huesos
  son idénticas a las del FBX anterior (diferencia 0); «Puno» vale 1,0 en los fotogramas de los dos golpes.
- La postura de llamar es la del 27/11: hombro 49,5 grados adelante y 29,8 hacia dentro, codo 66,9; la mano toca a
  0,2 mm del contacto y no atraviesa la hoja; a la manga le sobran 20 mm.
- Con más giro de pulgar (-22/16 y -22/10) el pulgar pasa a ser lo que toca la hoja y el guion saca el codo hacia
  fuera. Se queda en -18/16.

## 2. La puerta

### Qué pasaba

La hoja del pack (pieza «Door» de `Cabana_Ampliada.fbx`) es una caja plana de 92 triángulos con una foto de 99 x 256
píxeles. **La manilla está pintada en la foto**, no existe, y **los cuatro cristales de arriba son huecos abiertos en la
malla**: los «agujeritos». Foto: `docs/capturas/fred_puerta/puerta_actual.png`.

### Qué he buscado

- Poly Haven, ambientCG y Sketchfab no se alcanzan desde la nube (la red los corta).
- OpenGameArt sí. La mejor candidata era «Wooden Door» de Lucian Pavel (CC0, 1.200 triángulos,
  https://opengameart.org/content/wooden-door-0). La he descargado y mirado: es de tablas con riostras, pero el
  contorno es ondulado a propósito y no llena un hueco rectangular. Dejaría rendijas. **No está en el repositorio.**
  Las demás (puertas de piso modernas, de mazmorra) no pegan con la casa.

### Qué he hecho

Una puerta de casa forestal hecha a la medida exacta del hueco (`tools/puerta_guardabosques.py`):

- **Maciza:** tablas verticales, sin cristal y sin ningún hueco.
- **Manilla de verdad**, con su placa y bocallave, por las dos caras y en el canto libre. Tres pernios largos de forja
  por fuera. Por dentro, tres travesaños, dos riostras en Z y un cerrojo de pasador.
- 554 triángulos y una textura de 256 x 256. Mide lo mismo que la hoja del pack (0,974 x 2,278 x 0,066 m): las
  referencias de Fred no se mueven.
- **La madera sale de un asset que ya estaba en el proyecto:** la foto de la mesa de merendero de Poly Haven
  (`Assets/Models/Retro/PolyHaven/wooden_picnic_table/`, https://polyhaven.com/a/wooden_picnic_table, CC0, uso
  comercial permitido, sin atribución obligatoria). No he descargado nada nuevo que entre en el juego.

Foto: `docs/capturas/fred_puerta/puerta_nueva.png` (por fuera, por dentro, en tres cuartos y la manilla de cerca).

**Cómo se cuelga (`Assets/Editor/Entorno/BosquePuertas.cs`).** El fallo del «pomo al revés» viene de adivinar el lado
por los ejes de la malla. Aquí no se adivina: el modelo trae cuatro marcas (`M_Bisagra`, `M_Pomo`, `M_Alto`,
`M_Fuera`) y la hoja se coloca con ellas. La manilla cae siempre en el canto contrario a la bisagra y los pernios
siempre por fuera. La bisagra va en el mismo canto donde estaba, así que la puerta abre hacia el mismo sitio. He
simulado la colocación con cuatro maneras distintas de importar el modelo, cuatro giros y los dos lados de bisagra:
manilla, cerrojo y pernios caen donde deben en todos los casos.

En `BosqueAsentamiento.cs` son dos líneas (cabaña y torre): `if (!BosquePuertas.Colgar(...)) Puerta(...)`. Si falta
el modelo, se queda la puerta del pack y sale un aviso.

`BosquePruebaDriver.cs` mide la mano de Fred contra la madera (la caja de la hoja) y no contra lo que se pinta, que
ahora incluye la manilla.

**Las puertas de dentro (baño y dormitorio) no las he tocado**: son del pack PSX, que no está en el repositorio. Para
una puerta sin pieza previa está `BosquePuertas.ColgarEnHueco`.

## Archivos

- Fred: `Assets/Scripts/Entorno/FredLlegada.cs`, `Assets/Models/Retro/Personajes/Fred/Fred.fbx`,
  `ArtSource/Blender/Fred/Fred.blend`, `ArtSource/Blender/Fred/LEEME.md`, `tools/fred_puno.py`,
  `tools/fred_exportar.py`, `tools/fred_foto.py` (tamaño de foto configurable).
- Puerta: `tools/puerta_guardabosques.py`, `Assets/Models/Retro/Blender/puerta_guardabosques/` (`.gltf`, `.bin`, `.png`),
  `Assets/Editor/Entorno/BosquePuertas.cs` (nuevo), `Assets/Editor/Entorno/BosqueAsentamiento.cs` (dos líneas).
- Prueba: `Assets/Tests/BosquePruebaDriver.cs`.
- Fotos: `docs/capturas/fred_puerta/`.

Sin `.meta` de los archivos nuevos: los genera Unity al abrir el proyecto y hay que subirlos después.

## Cómo probarlo en Unity

1. `git pull` y `git lfs pull` (el FBX de Fred y el `.gltf`/`.bin` de la puerta van por LFS).
2. Abrir el proyecto y esperar a que importe. No debe haber errores rojos.
3. `THE FOG → Fred → 1`. El FBX ha cambiado: que diga Avatar válido y las cuatro tomas con sus dos eventos «Golpe».
4. `THE FOG → Bosque → 2`. En la consola tienen que salir dos líneas «[Bosque] Puerta de tablas en …» (cabaña y
   torre) y ninguna que diga que la puerta no queda centrada. Sin este paso la escena sigue con la puerta vieja.
5. `THE FOG → Bosque → 3`: sin líneas FALTA. Mirar las de las puertas y la del contacto de Fred.
6. Mirar la puerta en la escena, por fuera y por dentro: manilla en el canto que se abre, pernios por fuera en el
   canto de la bisagra, cerrojo por dentro, ningún hueco. Abrirla en Play: gira hacia fuera sobre los pernios.
7. `BosquePrueba.EjecutarFinal` (3 minutos, toma teclado y ratón). Tiene que salir «Fred da los dos golpes con el puño
   cerrado» y «la mano de Fred llega a la hoja en los dos golpes». Y mirarlo: que el puño se vea cerrado al llamar.

## Estado

| | Escrito | Compilado | Ejecutado | Visto en Unity |
|---|---|---|---|---|
| Puño en `LateUpdate` y medida en la prueba | sí | sí, contra esbozos (0 errores) | no | no |
| FBX de Fred con el puño en la toma, pulgar | sí | — | sí, en Blender: reimportado y medido | no |
| Modelo y textura de la puerta | sí | — | sí, en Blender: fotos | no |
| `BosquePuertas.cs` | sí | contra esbozos: solo se queja de `GameObject.isStatic`, que al esbozo le falta | la colocación, simulada con números | no |
| Las dos líneas de `BosqueAsentamiento.cs` | sí | no (nadie compila `Editor/Entorno` fuera de Unity) | no | no |

Lo que más puede fallar al verlo: que glTFast importe la puerta con otra jerarquía de la que espero (si no encuentra
las marcas, avisa y deja la puerta vieja), el color de la madera con la luz del porche, y la manilla de fuera contra el
muro (cerrada, cabe en el rebaje con 1,7 cm de sobra según las medidas del modelo de la cabaña).

## Peticiones

- **A quien tenga Unity abierto:** los pasos de arriba, y subir los `.meta` nuevos.
- **Modelo que falta (si se quiere):** mano de Fred con los dedos separados, o un Fred nuevo con manos modeladas dedo
  a dedo. Para qué: cerrar el puño dedo a dedo, coger cosas (la manta). Tamaño: el de la mano actual, 16 cm.
