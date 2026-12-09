# Hilo «cabaña del guarda» — informe (9/12/2026)

Encargo de Josemi: *«mejoraría la cabaña porque no veo que sea un diseño realista; la haría de forma cuadrada como
cualquier casa, con una buena distribución de baño, de salón, de cuarto personal y cocina, pero quiero que esté bien
hecho y pegue con la estética de casita de guardabosques»*. Y de las notas de la partida del 7/12: cabaña «muy
estirada», cuartos más grandes, baño en condiciones, menos modelos repetidos y fuera la butaca de delante de la estufa.

## Estado, sin adornos

| | |
|---|---|
| Escrito | Modelo nuevo de la casa, constructor de la escena, medidas del juego, datos, prueba automática y comprobación |
| Compilado | El juego (`Assets/Scripts`, `Assets/Tests`): **0 errores** con `tools/menu/errores.sh`. El constructor (`Assets/Editor/Entorno`) lo compilé aparte contra los mismos esbozos: **ningún error nuevo** (los que salen son huecos de los esbozos, los mismos que sin mis cambios; `BosqueCabana.cs` no da ninguno) |
| Visto | El casco, en renders de Blender (Cycles) con las texturas del pack: `docs/capturas/cabana_guarda/vista_previa_*.jpg`. Los muebles, solo en un esquema de planta hecho con sus medidas (`planta_amueblada.png`) y con una comprobación numérica de que nada se pisa y de que Daniel cabe por los recorridos |
| **Probado en Unity** | **NO en este commit.** Ni importado, ni construida la escena, ni en Play. Hay que hacer los pasos de «Cómo probarlo»; lo que salga de ahí irá en un commit aparte |

## Qué hay ahora

**Una casa de planta casi cuadrada: 8,66 × 7,80 m por dentro** (la de antes medía unos 12,2 × 4,7). Misma madera, mismos
troncos, misma puerta, misma estufa y mismas ventanas del pack: es la cabaña de troncos de siempre con otra forma.

![planta](../capturas/cabana_guarda/planta_amueblada.png)

- **Salón** (4,3 × 4,9 m, abierto hasta el tejado, con dos cerchas a la vista). La estufa en el rincón, con la boca
  hacia el centro; el sofá contra el tabique, mirando a la tele; la tele sobre la cómoda, junto a la puerta; el
  escritorio de la radio en la esquina de las dos ventanas (quien se sienta ve el porche); la ventana de Josemi con
  el radiador. **Sin butaca delante de la estufa.**
- **Cocina** (4,3 × 2,8 m), abierta al salón por encima de un murete: encimera con fregadero bajo la ventana, cocina
  de gas, armario alto (se abre), nevera (se abre), mesa redonda con dos sillas y el calendario en la pared.
- **Pasillo** (1,1 m de ancho) con una ventana al fondo y **una trampilla al desván en el techo**. Vacío a propósito.
- **Dormitorio** (4,3 × 3,7 m): cama, mesilla con el despertador y la linterna, armario (se abre), librería, mochila
  y la foto de la mina.
- **Baño** (2,3 × 2,8 m): bañera, retrete bajo el ventanuco, lavabo y espejo.
- **Despensa** (1,8 × 2,8 m), **sin ventana y sin luz**: la estantería del pack con las provisiones, el catre plegado
  y el botiquín. Se entra con la linterna.
- **Porche** a todo el ancho, con cuatro postes. Tejado a dos aguas con los hastiales de tabla.
- Luces: una bombilla en el salón (la «Luz interior» de siempre, la que cuenta el generador) y cuatro más flojas que
  la siguen (cocina, dormitorio, baño, pasillo). Las brasas de la estufa siguen alumbrando sin corriente.

La pared de la puerta **no se ha movido** ni un centímetro: la puerta, el porche, el interruptor, el mapa, el aplique
y las referencias de Fred siguen donde estaban. La casa crece hacia atrás y hacia los lados.

## Cómo está hecho

1. **El casco** es un modelo nuevo, `Assets/Models/Retro/Bosque/Edificios/Cabana_Guarda.fbx` (145 KB, 23 piezas,
   2.678 triángulos), que genera `tools/cabana_guarda.py` a partir de `Cabana.fbx` del pack: conserva la puerta, el
   marco, la estufa y las ventanas del pack y construye muros, suelo, porche, tejado, correas, cerchas, tabiques y
   techo con los **mismos materiales** (Wood_03, Wood_04, Rooftile, Glass) y la misma densidad de textura. No se ha
   tocado ninguna textura (norma 3). Los tabiques son de tabla vertical gris (Wood_04), no de tronco.
2. **Los muebles** los coloca `Assets/Editor/Entorno/BosqueCabana.cs` (archivo nuevo, parte de `BosqueBuilder`). Son
   los mismos modelos de la remodelación del 5/12 (pack PSX de DissonantVoid + enseres del pack de la cabaña + los de
   Josemi), en su sitio nuevo, más la estantería, el catre, el botiquín y las cajas del pack para la despensa.
   **Ningún modelo nuevo descargado ni comprado.** Todo lo que se pone es un modelo (norma 1).
3. **Las medidas** están una sola vez, en `MundoBosque.cs`, clase nueva **`PlantaCasa`**: muros, tabiques, puertas,
   los sitios que usa el juego (despertar, tele, mesilla, brasas, bombilla, estufa, tejado) y los recorridos a pie.
   Trae un dibujo de la planta en el comentario y `PlantaCasa.CuartoDe(punto)` para saber en qué cuarto cae algo.
4. Si falta `Cabana_Guarda.fbx`, el constructor **sigue haciendo el cuartel de antes** (su código no se ha borrado;
   va dentro de un `else`). Y el juego mide la casa al empezar (`MundoBosque.Guarda`): con una escena sin reconstruir
   usa los sitios de antes.

## Archivos

Nuevos:
- `Assets/Models/Retro/Bosque/Edificios/Cabana_Guarda.fbx` (por LFS; sin `.meta`, lo genera Unity)
- `tools/cabana_guarda.py` — genera el modelo. `blender -b --factory-startup -P tools/cabana_guarda.py -- <Cabana.fbx> <Cabana_Guarda.fbx> [<copia.blend>]`
- `Assets/Editor/Entorno/BosqueCabana.cs` — luces, muebles, puertas interiores y despeje del bosque de la casa nueva
- `docs/capturas/cabana_guarda/` — planta amueblada (esquema) y dos hojas de vistas previas del casco (Blender)
- `docs/hilos/cabana-guarda.md` — este informe

Cambiados:
- `Assets/Scripts/Entorno/MundoBosque.cs` — `PlantaCasa`, `Guarda`, `Fondo` (ahora 5,4 con la casa nueva), `Generador`
  (pasa a calcularse: queda 1,55 m más afuera), `Local…` según la casa, `LocalTejado…`, `LocalTrasCasa`, `DentroDeCasa`
- `Assets/Scripts/Entorno/BosqueJuegoMundo.cs` — `BuscarEdificios` reconoce la casa del guarda por el ancho
- `Assets/Scripts/Entorno/BosqueGuion.cs` — los textos de la carta, el calendario y la foto, que estaban escritos en
  el constructor, pasan a constantes (**el texto no cambia**)
- `Assets/Scripts/Infectados/DirectorCazadores.cs` — los pasos por el tejado y por detrás de la casa salen de
  `MundoBosque` (antes, uno caía en lo que ahora es el dormitorio)
- `Assets/Editor/Entorno/BosqueAsentamiento.cs` — elige la casa, llama a `InteriorDelGuarda`, corre 1,55 m hacia
  fuera la leña, el generador, la caja de herramientas y la pala; `Opcionales` admite sitios; Fred dentro mira a la
  estufa nueva
- `Assets/Editor/Entorno/BosqueBuilder.cs` — explanada y despeje del bosque para la planta nueva
- `Assets/Editor/Entorno/BosqueComprobacion.cs` — el menú 3 comprueba la casa nueva (ver abajo)
- `Assets/Tests/BosquePruebaDriver.cs` — la prueba automática anda por la casa con los recorridos de `PlantaCasa`
- `Assets/Resources/Cabana/escritorio.json` — las 13 cosas de Daniel, a su sitio nuevo (solo `local`, `caja`,
  `apoyar`, `requiere`, `fondo`; ni un texto tocado)
- `Assets/Resources/Vistas/calendario.json` y `espejo.json` — sitio del calendario (cocina) y **del espejo del baño**

## Cómo probarlo en Unity, paso a paso

1. `git pull` de `claude/desarrollo` y **`git lfs pull`** (el modelo nuevo va por LFS).
2. Abrir el proyecto y esperar a que compile. Si sale un error rojo en `BosqueCabana.cs` o `BosqueComprobacion.cs`,
   es lo primero que hay que mirar (son los que no pude compilar del todo).
3. **THE FOG → Bosque → 1. Importar kit de modelos.** Imprescindible: es lo que le pone al modelo nuevo los materiales
   de troncos del pack. Sin este paso la casa sale gris.
4. **THE FOG → Bosque → 2. Construir escena del bosque.** En la consola: avisos `[Bosque] Falta el modelo …` (apuntarlos)
   y las tres líneas de las puertas interiores (si alguna dice «la hoja queda a … m de donde se quería», esa puerta
   ha quedado mal colgada).
5. **THE FOG → Bosque → 3. Comprobar.** Líneas nuevas: «Casa del guarda (11,4 × 8,6 m con el porche)», piezas, luces
   de cada cuarto, muebles, **«Daniel cabe en los 10 sitios»** y **cinco «Recorrido libre»**. Si un recorrido tropieza,
   dice con qué mueble y en qué punto: con eso se corrige en un minuto.
6. Mirar la casa en la escena, cuarto por cuarto. Lo que más puede fallar está en «Lo que no he podido comprobar».
7. Play: despertar en el dormitorio, salir por el pasillo al salón, tele, interruptor, ventana, mesilla, puerta.
8. **THE FOG → Bosque → 4** (prueba automática).

Para sacar fotos de cada cuarto sin abrir el editor (Unity en batch, `-executeMethod TheFog.EditorTools.Entorno.BosqueInforme.Capturas`),
con `BOSQUE_VISTAS` así (cámara y punto al que mira, en coordenadas de la casa):

```
salon;1.3,1.6,-0.3;-2.0,1.0,2.4|escritorio;-1.9,1.6,0.6;1.3,0.9,2.7|cocina;1.3,1.6,-1.4;-1.5,0.9,-3.4|pasillo;-2.9,1.6,-0.45;-7.0,1.4,-0.45|dormitorio;-3.3,1.6,0.6;-6.2,0.7,3.2|bano;-5.7,1.6,-1.3;-5.6,0.8,-3.6|despensa;-3.6,1.6,-1.3;-4.2,1.0,-3.2|frente;9,2.2,5;0,1.2,0|costado;0,2,-10;-2.7,1.2,0|detras;-13,2.5,3;-7,1.5,0
```

## Lo que no he podido comprobar (todo esto es «a ciegas»)

- **La importación del modelo**: que llegue con los ejes y la escala del resto del pack (está exportado con los mismos
  ajustes que `Cabana_Ampliada.fbx`), que el menú 1 le asigne los materiales por nombre y que `CarasDelDerecho` no le dé
  la vuelta a ninguna pieza nueva (comprobé el signo del volumen de las 23: las nuevas salen positivas).
- **Las puertas interiores**: el pack PSX trae marco y hoja; se cuelgan abiertas eligiendo de cuatro maneras la que deja
  la hoja donde se quiere. Es la misma idea que el 5/12 pero para tabiques en el otro sentido. Puede salir una al revés.
- **Hacia dónde mira cada mueble**. Lo deduje de cómo estaban puestos el 5/12 (que Josemi jugó), pero el espejo y el
  lavabo, que ahora van en otra pared, pueden quedar de espaldas.
- **Alturas y apoyos**: lo de encima del escritorio, la tele sobre la cómoda, lo de las baldas de la despensa (medí las
  baldas en Blender: 0,10 / 0,57 / 1,04 / 1,51 m).
- **La luz**: cinco luces con sombra dentro de casa. Si pesa o se ve plano, bajar `Luz pasillo` y `Luz bano` a sin sombra.
- **La vista de la ventana** (foto base): la ventana sigue en la pared z+, pero 1 m más adelante y 1,5 m más afuera.
  Hay que volver a sacar la foto base (`Assets/Editor/Vistas/FotoBaseVentana.cs`).
- **El terreno**: la explanada ahora es 1,6 m más corta por detrás; el bosque se despeja hasta los aleros.
- La escena `Bosque.unity` del repositorio **sigue siendo la vieja** hasta que alguien la reconstruya con Unity.
- Faltan los `.meta` de `BosqueCabana.cs` y de `Cabana_Guarda.fbx`: los genera Unity al abrir; hay que subirlos después.

## Cosas que tocan a otros hilos (para el coordinador)

- **El espejo del baño ya tiene sitio.** `Resources/Vistas/espejo.json` decía «no se pone mientras no haya sitio ni
  modelo»: ahora los hay y le he puesto las coordenadas, así que la vista del espejo (hilo vistas, apartado 2.4) **se
  activa**. Sus líneas estaban marcadas «para revisar»: si Josemi no las ha revisado, basta con vaciar `local` otra vez.
- **El calendario va en la cocina**, como dice VISTAS_E_INTERFAZ 2.2 (estaba en la pared del fondo, junto a la cama).
- **La butaca ya no está.** Si algún texto la nombra, hay que mirarlo.
- `MundoBosque.Fondo` ya no significa «lo del fondo está Fondo metros más atrás» más que en el cuartel de antes. Lo usa
  `DistanciaAExplanada` (hilo sendero), que sigue valiendo: es justo lo que se alarga la explanada.
- `RELEVO.md` (sección 3) y los documentos que hablan del «cuartel alargado 7 m» se han quedado viejos. No los he tocado.
- **Hilo de la puerta**: la hoja y el marco siguen siendo los del pack, en el mismo sitio; lo que cambie ahí vale igual.
- El pack PSX **no está en el repositorio** (su licencia no deja redistribuirlo y el repo es público; está en
  `.gitignore`). Quien construya la escena sin `Assets/Models/Retro/PSXInterior/` tendrá la casa sin muebles PSX.

## Assets: lo revisado y lo usado

No se ha descargado nada. Repasé lo que ya hay en el PC de Josemi: las dos hojas del pack PSX de DissonantVoid (267
modelos: 136 enseres y 131 piezas de construcción; `pack_psx_1.png` y `pack_psx_2.png` en los archivos del proyecto),
el «PSX Derelict Furniture» (CC0, 6 piezas, sin usar: son muebles rotos, para una casa abandonada) y los 38 enseres
del pack de la cabaña (Elbolilloduro, CC0).

| Origen | Licencia | Qué uso |
|---|---|---|
| Pack de la cabaña (Elbolilloduro, itch.io) — ya en el repo | CC0 | casco (texturas y piezas), encimera, gas, cómoda, estantería, catre, botiquín, cajas, latas, platos, tetera, leña, mochila, calendario, foto… |
| PSX modular house interior pack (DissonantVoid, itch.io) — solo en el PC | gratis, uso comercial, sin atribución, **no redistribuible** | sofá, mesa baja, escritorio, silla, radiador, tele, radio, flexo, nevera, mesa, sillas, escoba, cubo de basura, cama, mesilla, armario, librería, bañera, retrete, lavabo, espejo, papel, cubo, puertas, alfombra |
| Modelos de Josemi (Tripo) | propios | ventana con cortinas, corcho, armario de cocina, linterna, generador, leña |

En el código se piden además ocho modelos del pack PSX que quizá no estén pasados a glTF (`milkCarton`, `bottle2`,
`pot`, `egg`, `apple`, `bookStack4`, `box3`, `product3`): si no están, simplemente no salen. Con `tools/psx_a_gltf.py`
se pueden traer más del mismo pack sin coste: eso es lo que más variedad daría.

## Modelos que faltan (norma 1: se apuntan, no se sustituyen)

| Qué | Tamaño | Para qué |
|---|---|---|
| Perchero de pared con chubasquero y gorra del servicio forestal | 0,8 × 1,7 m | junto a la puerta, por dentro: dice «guarda» mejor que nada |
| Botas de monte embarradas | 0,3 × 0,3 × 0,35 m | bajo el perchero |
| Escopeta o carabina del guarda en su armero (si el canon la admite) | 1,2 m | pared del salón |
| Emisora de base del guarda (ya pedida: `emisora`) | 0,4 × 0,3 m | escritorio |
| Cortina de bañera con barra | 1,8 × 1,9 m | baño: lo que hay detrás no se ve |
| Toalla colgada y toallero | 0,6 m | baño (la vista del espejo ya habla de una toalla) |
| Visillos o contraventanas para las otras seis ventanas | 0,9 y 1,6 m de ancho | ahora solo la del salón tiene cortinas; las demás son el cristal del pack |
| Bombilla colgante con cable (ya pedida: `bombilla`) | 0,15 × 0,5 m | una por cuarto: ahora la luz sale del aire |
| Escalera de mano de madera | 2,8 m | apoyada en el pasillo o en la despensa, bajo la trampilla |
| Alfombra pequeña de dormitorio, distinta de la del salón | 1,2 × 0,7 m | junto a la cama |
| Mapa, diario, walkie, cuadro eléctrico, televisor_80 | — | los de siempre, pendientes de Josemi |

## Sugerencias (no he añadido ningún evento ni diálogo: son para el guion)

- **La trampilla del desván.** Está en el techo del pasillo, cerrada, sin escalera. Una casa con desván da para oír
  algo arriba una noche, o para encontrarla un día entreabierta. Los pasos por el tejado («noche_tejado») ya existen:
  ahora cruzan de la chimenea al alero de la cocina, por encima del salón.
- **La ventana del fondo del pasillo.** Desde la puerta de la calle se ve, al final de un pasillo de cuatro metros y
  a oscuras. Es el sitio natural para una silueta fuera.
- **La despensa a oscuras.** Sin ventana ni bombilla, se entra con la linterna. Las provisiones (latas, agua, cerillas)
  podrían ser el contador real de comida de los días.
- **El baño.** Tiene espejo y un ventanuco que da al costado del generador.
- **Dormir con la puerta abierta o cerrada.** Ahora el dormitorio tiene puerta. Las interiores son decorado (van
  abiertas); hacerlas abatibles con `PuertaAbatible` daría una decisión de cada noche.
- **Jugabilidad:** al ser más ancha, desde el escritorio se ve el porche por la ventana de la fachada. Daría para
  ver a quien llama antes de ir a la puerta, sin la mirilla.
