# Hilo sendero: sin postes, torre más cerca y un sendero a oscuras que se recorre con la linterna

Rama `claude/desarrollo`, sobre `2e03928`. Encargo de Josemi (9/12/2026): «quitaría los postes de cables y haría un
sendero que tengas que ir con la linterna, pero no muy largo el sendero y acercaría la torre de control», más buscar
assets de la estética para el pueblo y el entorno y sugerir mejoras de jugabilidad y lore.

**Estado**

| | |
|---|---|
| Código escrito | Sí, todo lo de este informe |
| Compilado | El juego (`Assets/Scripts`, `Assets/Tests`) compila con `tools/menu/errores.sh`: **0 errores**. El constructor de la escena (`Assets/Editor/Entorno`) no entra en esa comprobación; lo compilé aparte contra los mismos esbozos y **no aparece ningún error nuevo** respecto a la rama sin mis cambios (los que salen son huecos de los esbozos, los mismos de antes) |
| Probado en Unity | **No.** Aquí no hay Unity. Ni la escena reconstruida ni el Play están vistos |

**Añadido el mismo día (apartado 8):** Josemi eligió que los postes de los textos sean los de una **línea muerta fuera
del sendero**. El sendero sigue sin postes ni luces; hay seis postes apagados que corren por detrás del cercado y de la
torre. Lo que este informe dice de «ningún poste» se refiere al sendero.

**Importante:** `Assets/Scenes/Bosque.unity` del repositorio sigue siendo la escena vieja (con postes y la torre lejos)
hasta que alguien, con Unity abierto, lance `THE FOG → Bosque → 2`. Al reconstruir, **se recoloca todo el bosque**, no
solo el sendero: los árboles salen de una semilla y el trazado nuevo cambia qué sitios se aceptan.

---

## 1. Qué se hizo

### 1.1 La torre, más cerca
- La torre pasa de `(-100, -8)` a `(-58, 0)`: **69 m en línea recta desde el cuartel, antes 111 m**.
- El claro de la torre (`MundoBosque.Claros[1]`) se mueve con ella: centro `(-54, 1.5)`, radio 12 m.

### 1.2 El sendero
- Trazado nuevo en `MundoBosque.Senderos[1]`: `(0,0) → (-15,9) → (-33,-5) → (-48,3)`. **57 m, dos recodos.** Antes eran
  93 m casi rectos. Andando son unos 35 segundos; a tientas, casi un minuto.
- Los recodos están puestos para que **desde un claro no se vea el otro**: al doblar el primero se pierde la luz del
  porche y hasta doblar el segundo no asoma la de la torre. En medio quedan unos 35 m de bosque cerrado.
- **Fuera postes, cables y las cinco luces del sendero.** `BosqueTendido.cs` se borra. En su sitio,
  `BosqueSendero.cs` construye el grupo «Sendero de la torre»:
  - **Cercado de piedra seca** (modelo `muro_piedra`, tramos de 2,6 m, uno de cada cuatro caído) a la izquierda del tramo
    del medio y cerrando el fondo tras el segundo recodo. Es lo que la linterna encuentra primero.
  - **Encina grande** por fuera del primer recodo (`encina`) y **dos árboles secos** (`arbol_seco`), uno a media recta y
    otro detrás del rincón del cercado.
  - **Dos filas de árboles** del kit a cada lado (la primera a 2,4–3,4 m del eje), más troncos caídos, piedras con
    musgo, tocones, ramas y matorral en los bordes. En la simulación de la colocación salen 24 árboles de flanco.
  - Lo que queda de cable: la **bajada por la pata de la torre** y la **manguera del generador a la pared de la casa**.
    El punto de la pared se busca con un rayo, para que valga con la cabaña nueva, más ancha.
- La explicación de por qué hay luz en la torre sin postes: **cable enterrado a lo largo del sendero** (va en el diario
  de Daniel, ver 1.5).

### 1.3 La oscuridad
- Nuevo `MundoBosque.Espesura(xz)`: 0 en los claros y en las explanadas de la casa y la torre, 1 bajo los árboles, con
  una rampa de 6 m en la linde.
- En `LuzDinamica()` entra un factor nuevo, `SombraDelBosque`: de noche, bajo los árboles, la luz ambiente, la luna y
  el color de la niebla bajan al **10 %**. De día apenas se nota (80 %). No actúa mientras se mira el monitor.
- **A tientas** (`BosqueJuegoSendero.cs`): en lo oscuro, con la linterna apagada y sin otra luz cálida cerca, Daniel
  anda al 62 %, no puede correr y, al segundo y medio, piensa «No veo dónde piso.» y sale la pista de la tecla de la
  linterna. Con la linterna encendida no pasa nada de esto.
- **La linterna flojea**: en lo oscuro, cada 20–45 s, uno o dos bajones breves de intensidad. No se apaga nunca.
- La **silueta del sendero** ya no está «bajo la luz del poste 2»: está en el rincón del cercado, justo donde apunta la
  linterna de quien viene del cuartel al encarar el tramo del medio. Con el muro detrás se recorta. Desaparece al
  alumbrarla a menos de 15 m (antes 24) o al acercarse a menos de 6,5 m (antes 10).
- **CAM 01 (SENDERO)** se recoloca: 2 m por detrás del primer recodo, mirando el tramo del medio entero hasta el rincón.

Dos valores públicos por si los quiere la música o el sonido: `BosqueJuego.OscuridadDelBosque` (0 a 1) y
`BosqueJuego.ATientas`.

### 1.4 Lo demás que hubo que mover
- **Secuencia del generador:** ahora se encienden cinco luces (generador, interior, porche, pie de torre, cabina). La
  frase de Daniel salta al encenderse la del pie de la torre.
- **Mapa de papel:** `tools/genera_mapa.py` y `Assets/Resources/UI/mapa.bytes` rehechos con la torre y el sendero nuevos
  y sin el tendido; los rótulos de `BosqueInterfazPantallas.cs`, recolocados.
- **Comprobación (`THE FOG → Bosque → 3`):** ya no pide luces de poste. Pide que exista «Sendero de la torre», que no
  haya ningún poste en el sendero ni ninguno con luz (apartado 8), que haya al menos 20 árboles en el sendero, que la
  torre esté a menos de 80 m y en su sitio, y que la silueta caiga en el tramo oscuro.
- **Prueba automática (`THE FOG → Bosque → 4`):** recorre el sendero por sus recodos, saca fotos nuevas (`14_…` a
  `16_…`, `15b`, `15c`, `24_vuelta_a_oscuras_y_niebla`) y comprueba que en el primer recodo hay oscuridad (> 0,6), que
  con la linterna no se va a tientas y que en el claro de la torre vuelve la luz (< 0,2).
- **El búho** se posaba en un poste con luz. Ahora, fuera, se posa en lo alto de los postes apagados o de los árboles
  secos (`MundoBosque.Posaderos`), y desde la ventana, en el poste uno. Son unas líneas en `VidaDelLugar.cs` y en
  `CapaFaunaVentana.cs`, del hilo de fauna: las toqué para no dejarlo sin sitio.
- Los hitos del sendero (`EncinaDelRecodo`, `RinconDelCercado`, `ArbolSecoDelRincon`, `ArbolSecoDeLaRecta`,
  `Posaderos`) están en `MundoBosque` para que cualquier hilo los nombre sin copiar números.

### 1.5 Textos cambiados (pendientes de que los revise el coordinador)
No he inventado diálogos ni eventos; son los textos que hablaban de luces o postes y habrían quedado falsos. Están en
`BosqueGuion.cs`, marcados.

| Dónde | Antes | Ahora |
|---|---|---|
| Diario, generador | «…alimenta la torre por el tendido.» | «…alimenta la torre por un cable enterrado a lo largo del sendero.» |
| Diario, vuelve la luz | «…y se han encendido las del sendero, una detrás de otra, hasta la torre.» | «…y, al fondo, la de la torre. El sendero, entre las dos, sigue a oscuras.» |
| Misión repostar | «Sigue los postes del tendido.» | «Sigue el sendero.» |
| Misión torre | «Sigue las luces del sendero y sube a la cabina.» | «El sendero está a oscuras: llévate la linterna. Sube a la cabina.» |
| Misión volver | «Las luces del sendero llevan hasta la puerta.» | «Vuelve por el sendero, con la linterna.» |
| Daniel, al volver la luz | «Las luces del sendero. Una detrás de otra, hasta la torre.» | «La torre también. El sendero, entre medias, sigue a oscuras.» |
| Mapa | «SENDERO DEL TENDIDO» · «luces: funcionan» | «SENDERO DE LA TORRE» · «luz: ha vuelto» |
| **Nuevo**, a tientas | — | «No veo dónde piso.» |

---

## 2. Archivos tocados

| Archivo | Qué |
|---|---|
| `Assets/Scripts/Entorno/MundoBosque.cs` | Torre, sendero, claros, `Postes` vacío, `Espesura`, hitos del sendero, `Posaderos` |
| `Assets/Scripts/Entorno/BosqueJuegoSendero.cs` | **Nuevo.** Sombra del bosque, a tientas, flojeo de la linterna |
| `Assets/Scripts/Entorno/BosqueJuegoLuz.cs` | El factor de sombra en la luz ambiente, la niebla y la luna |
| `Assets/Scripts/Entorno/BosqueJuego.cs` | Una llamada a `SenderoOscuro` en `Update` |
| `Assets/Scripts/Entorno/BosqueJuegoFases.cs` | Secuencia de luces sin postes |
| `Assets/Scripts/Entorno/BosqueJuegoMundo.cs` | Distancias a las que se va la silueta |
| `Assets/Scripts/Entorno/BosqueGuion.cs` | Los textos de 1.5 |
| `Assets/Scripts/Entorno/BosqueInterfazPantallas.cs` | Rótulos del mapa |
| `Assets/Scripts/Fauna/VidaDelLugar.cs`, `CapaFaunaVentana.cs` | El búho, a los árboles secos |
| `Assets/Editor/Entorno/BosqueSendero.cs` | **Nuevo.** Construye el sendero y el cableado que queda |
| `Assets/Editor/Entorno/BosqueTendido.cs` (+ `.meta`) | **Borrado** |
| `Assets/Editor/Entorno/BosqueAsentamiento.cs`, `BosqueBuilder.cs` | Mínimo: leen torre, senderos y claros de `MundoBosque`; silueta y CAM 01 en sus sitios nuevos |
| `Assets/Editor/Entorno/BosqueComprobacion.cs` | Comprobaciones nuevas |
| `Assets/Tests/BosquePruebaDriver.cs` | Ruta y comprobaciones del sendero |
| `tools/genera_mapa.py`, `Assets/Resources/UI/mapa.bytes` | Mapa de papel |

No he creado ningún `.meta` (Unity generará los de los dos archivos nuevos) ni tocado ningún `.unity`.
En el constructor no hay ninguna llamada a `UnityEngine.Random`: todo sale de `System.Random(1987)`.

---

## 3. Cómo probarlo en Unity, paso a paso

1. Abrir el proyecto y esperar a que compile. **Si sale algún error rojo en `BosqueSendero.cs`, es lo primero que hay
   que mirar**: es el archivo que no pude compilar del todo.
2. `THE FOG → Bosque → 2` (reconstruir). Mirar la consola: debe decir cuántos árboles ha puesto en el sendero y no
   avisar de que faltan `muro_piedra`, `encina` o `arbol_seco`.
3. `THE FOG → Bosque → 3` (comprobación). Todo en verde; fijarse en las líneas del sendero y en «0 postes».
4. En la vista de escena, desde arriba: la torre a unos 70 m del cuartel, el sendero con sus dos recodos, el cercado a
   la izquierda del tramo del medio, la encina en el primer recodo. Mirar tres cosas que aquí no pude ver:
   - que **ningún árbol del flanco pisa el camino** ni tapa la CAM 01;
   - que la **manguera del generador** llega a la pared de la cabaña nueva y no la atraviesa ni se queda corta;
   - que el **cable de la torre** baja pegado a una pata.
5. Play, de noche, después de arrancar el generador:
   - Salir hacia la torre **sin linterna**: al entrar bajo los árboles debe oscurecerse casi del todo, Daniel debe ir
     más despacio y decir «No veo dónde piso.», con la pista de la tecla.
   - Encender la linterna: se anda normal. Esperar medio minuto en lo oscuro: debe flojear una vez.
   - En el tramo del medio, la linterna debe encontrar **la silueta contra el muro**, al fondo. Al alumbrarla de cerca,
     se va.
   - Al doblar el segundo recodo, la luz del pie de la torre.
   - Mirar la **CAM 01** en el monitor: tiene que verse el tramo del medio y el rincón del cercado.
6. `THE FOG → Bosque → 4` (prueba automática) y mirar las fotos `14` a `16` y `24`.

### Lo que hay que ajustar a ojo (son números, están arriba de cada archivo)
- **Cuánta oscuridad:** `SombraNoche = 0.10f` en `BosqueJuegoSendero.cs`. Si no se ve ni con la linterna, subir a 0,15;
  si se ve demasiado sin ella, bajar a 0,06.
- **Lo lento que se va a tientas:** `PasoATientas = 0.62f`.
- **Lo cerrado del bosque:** distancias y pasos de las filas en `Flanco`, en `BosqueSendero.cs`.
- **Altura a la que se posa el búho:** `MundoBosque.Posaderos` (4,7 y 5,5 m, calculadas sobre el modelo, sin verlas).

---

## 4. Lo que no he podido comprobar

- Nada en Play ni en el editor. La oscuridad, el aspecto del cercado, la silueta contra el muro y el encuadre de la
  CAM 01 están calculados, no vistos.
- El constructor compila contra esbozos incompletos: puede haber un error que solo Unity enseñe.
- El rendimiento con las dos filas de árboles nuevas (son del mismo kit, con LOD; no debería notarse).
- Que la escena vieja sin reconstruir siga jugándose bien con las medidas nuevas. Puse una guarda para el claro de la
  torre, pero lo correcto es reconstruir.

---

## 5. Lo que queda para el coordinador y otros hilos

### 5.1 El canon sigue hablando de postes (resuelto: ver apartado 8)
**Josemi lo decidió el 9/12 en el hilo de lore: «Línea muerta fuera del sendero».** Los textos se quedan y los postes
vuelven, apagados y apartados del camino. La propuesta de más abajo (encina, cercado, árbol seco) queda descartada; la
dejo escrita por si un día se quitan todos.

Quitar los postes chocaba con texto y datos que **no he tocado** (no me corresponde inventar diálogos):

| Mención | Veces | Dónde |
|---|---|---|
| `camino_postes` (sitio o bandera) | 13 | cartas y `_motor` |
| «poste cuatro» | 14 | `docs/coordinacion/guion/DIAS_15_16.md`, cartas `d15_*`, `d16_palanca` |
| «postes del tendido» | 7 | guion, `tarea_generador`, `cierre_parte` |
| «primer poste» | 6 | `manana_huellas`, `manana_puerta_huellas`, `puerta_hablar_*` |
| «poste de la luz» | 4 | `valdara_vecino`, `tele_dia_resto` |
| «tercer poste» | 3 | `camaras_niebla`, `camaras_cajas` |
| `buho_poste`, `sitio: poste` | — | `Fauna/fauna.json`, `Vistas/ventana.json`, `Vistas/mundo_ventana.json` (19) |

**Propuesta**, para decidir en el guion: los sitios que se nombraban por postes pasan a nombrarse por lo que hay ahora
en el sendero, que ya tiene coordenadas en `MundoBosque`: «primer poste» → **la encina del recodo**; «tercer poste» →
**el cercado**; «poste cuatro» → **el árbol seco del rincón**. Si en el canon hace falta que sigan existiendo postes
(la línea que sube al collado, la que llega de Valdara), pueden quedar **fuera del sendero**, lejos, como algo que se
ve y no se recorre. `camino_postes` puede quedarse como nombre interno aunque el texto diga «el sendero».

### 5.2 Otros hilos
- **Ventana y vistas:** `tools/ventana/composicion.py` y `Assets/Resources/Vistas/mundo_ventana.json` siguen con la
  torre vieja y los postes. Las fotos de la ventana que enseñen postes o la torre lejos hay que rehacerlas.
- **Fauna:** `buho_poste` funciona (se posa en los árboles secos), pero el nombre y sus textos hablan de poste.
- **RELEVO.md**, sección 3 y 5: aún nombra `BosqueTendido.cs`, «10 de 10 luces» y la farola de camino, que ya no hace
  falta. No lo he editado.
- **Música y sonido:** pueden leer `BosqueJuego.OscuridadDelBosque` y `BosqueJuego.ATientas` para subir la tensión en el
  sendero.
- **Cabaña:** la manguera busca la pared con un rayo; si el generador cambia de costado, sigue valiendo.

### 5.3 Modelos que faltan (para la lista única de `medios/MODELOS_QUE_FALTAN.md`)
No he puesto nada en su lugar.

| Qué | Tamaño | Para qué |
|---|---|---|
| Poste indicador de madera con dos tablillas | 1,8 m | El cruce: «TORRE» hacia un lado, «VALDARA» hacia el otro. Es lo que orienta al entrar en el sendero |
| Mojón de piedra con número pintado (tres variantes: 1, 2, 3) | 0,5 m | Balizar el sendero sin luz. Sustituiría a «primer poste», «tercer poste» en los textos |
| Mástil con brazo para la cámara 01 | 4,2 m | Hoy la cámara está en el aire, sin soporte |
| Arqueta de hormigón con tapa de hierro | 0,6 × 0,6 m | Dónde se entierra el cable, junto a la casa y al pie de la torre |
| Portilla de madera caída | 1,5 m de ancho | El hueco del cercado por donde el sendero lo cruza |

---

## 6. Assets de la estética encontrados (no he descargado ni comprado nada)

Desde aquí la red solo deja leer las fichas, no bajar archivos. Las licencias son las que dice cada ficha el 9/12/2026;
**hay que volver a leerlas al descargar** y apuntarlas en `docs/entorno/ASSETS_EXTERNOS.md`.

### 6.1 Gratis y de dominio público (CC0): se pueden usar y subir al repositorio

| Pack | Qué trae que nos sirve | Formato | Licencia | Uso comercial | Atribución |
|---|---|---|---|---|---|
| [PSX Houses pack](https://domi236.itch.io/psx-houses) (domi236) | Casas PSX para rellenar calles de Valdara | .rar, 1,6 MB (formato dentro sin detallar) | CC0 | Sí | No |
| [Mine](https://elbolilloduro.itch.io/mine) (Elbolilloduro) | **Mina modular**: galerías, entibado, vías. Del mismo autor que nuestro kit de vegetación, así que casa de estilo | .fbx, .dae, 6,1 MB | CC0 | Sí | No |
| [PSX style modular fences](https://valsekamerplant.itch.io/psx-style-fences) | Vallas modulares de madera y alambre, para huertos y el sendero | FBX, .blend | CC0 (texturas de textures.com: leer sus condiciones) | Sí | No |
| [Rural House Prefabs PS1 Style](https://ace-spectre.itch.io/rural-house-prefabs-ps1-style) (ace-spectre) | Casa rural abandonada por piezas | .zip | Modelos CC0; texturas con condiciones de su web de origen | Sí | No |
| [PS1 Style Game Assets](https://toastycatstudios.itch.io/ps1-style-game-assets) (ToastyCatStudios) | Roble, muros, **generador**, señales | Sin detallar | «CC0» solo dicho por el autor en un comentario: **sin confirmar** | ? | ? |
| Poly Haven, `Lantern_01` | Farol de mano, para el porche o la torre | glTF, FBX | CC0 | Sí | No |

### 6.2 Gratis con atribución (CC BY 4.0): se pueden usar citando al autor en los créditos

| Pack | Qué trae | Formato | Licencia | Uso comercial | Atribución |
|---|---|---|---|---|---|
| [PS1 PSX Graveyard Pack](https://crimsongcat.itch.io/psx-graveyard-pack) (crimsongcat) | **Iglesia modular con campanario**, lápidas, verjas, farola, árboles secos. Es lo que más le falta a Valdara | Sin detallar | CC BY 4.0 | Sí | **Sí** |

### 6.3 De pago o sin licencia clara: solo con el sí de Josemi, y **no pueden subirse al repositorio público**

| Pack | Qué trae | Precio | Pega |
|---|---|---|---|
| [PSX Rural Environment Pack](https://caliberuk.itch.io/psx-rural-environment) (caliberuk) | Graneros, vallas, árboles, ya como paquete de Unity. **El que más encaja con el monte** | 2,99 £ | No redistribuible |
| [PSX Fences & Walls](https://postdev.itch.io/psx-fences-walls) (postdev) | Vallas y muros | desde 2 $ | No redistribuible |
| [PSX Cemetery Pack](https://lfeanor.itch.io/psx-cemetery-pack) (lFeanor) | Cementerio | 2 $ | No dice licencia |
| Village House Pack y PSX Dungeon Mine Props ([mcsteeg](https://mcsteeg.itch.io)) | Casas de pueblo; puntales, vagonetas y faroles de mina | 1,50 $ y 1 $ | CC BY 4.0 con condiciones propias |
| PSX Streets ([madfgames](https://madfgames.itch.io)) y Retro street pack ([mayfly-studios](https://mayfly-studios.itch.io)) | Mobiliario de calle | 4 $ y 0,60 $ | No redistribuible |
| Follaje y bosque PSX de [plentyt](https://plentyt.itch.io), [puszke](https://puszke.itch.io), [StarkCrafts](https://starkcrafts.itch.io); objetos de calle de [sebcs](https://sebcs.itch.io) y [wosek-one](https://wosek-one.itch.io) | Relleno | 0 a 3 $ | No dicen licencia: habría que preguntar al autor |

**Mi recomendación:** bajar ya, sin gastar nada, la **mina** de Elbolilloduro (hace falta para el final del misterio y
es del mismo autor que la vegetación) y la **iglesia y cementerio** de crimsongcat (con su línea en los créditos). Si
Josemi quiere gastar algo, lo único que lo merece son los 2,99 £ del pack rural de caliberuk, guardado fuera del
repositorio público como el pack de DissonantVoid.

---

## 7. Sugerencias de jugabilidad y lore para el sendero

Son propuestas. Ninguna está construida, y todo lo que lleve texto o evento tiene que pasar por el guion.

1. **Las pilas.** Que la linterna gaste pilas solo en el sendero y de noche, y que haya un paquete en la torre y otro
   en la cabaña. Convierte «ir a la torre» en una decisión: ¿voy ahora o espero al día? El flojeo que ya está hecho es
   el aviso natural de que se acaban.
2. **El sendero cambia.** Cada noche, una cosa distinta en el mismo sitio: una piedra más caída del cercado, la portilla
   abierta, una rama cruzada que ayer no estaba. Sin texto. El jugador que se fija, se inquieta solo.
3. **La silueta no repite sitio.** Primera noche, en el rincón del cercado. Otra noche, junto a la encina, más cerca del
   cuartel. Los sitios ya tienen nombre en `MundoBosque`.
4. **Oír antes que ver.** A tientas, pasos que no son los de Daniel y que paran cuando él para. Solo con la linterna
   apagada: es el premio amargo de ahorrar pilas. El sonido puede colgarse de `BosqueJuego.ATientas`.
5. **Los mojones numerados.** Tres piedras pintadas, 1, 2 y 3. Dan nombre a los sitios en los textos («estaba en el
   dos») y permiten un susto barato y eficaz: una noche hay un cuarto.
6. **El cable enterrado.** Si la torre se alimenta por un cable bajo el sendero, una mañana puede aparecer **la tierra
   removida** en un punto. Alguien, o algo, ha escarbado hasta el cable. Encaja con las cartas de huellas de la mañana.
7. **El cercado es más viejo que el cuartel.** Lore: es la linde de una finca de antes de la mina. Da pie a que un
   vecino de Valdara diga de quién era y por qué nadie la quiso después.
8. **La cámara 01 miente poco.** Desde el monitor, el tramo del medio se ve vacío; al salir, no lo está. O al revés.
   Una sola vez en toda la partida, para que el jugador deje de fiarse de las cámaras.
9. **Volver es peor que ir.** A la ida se va hacia una luz (la de la torre). A la vuelta, con niebla, la del porche no
   se ve hasta el último recodo. Ya ocurre con el trazado nuevo; se puede reforzar apagando el porche alguna noche.

---

## 8. Añadido: la línea muerta del Collado (9/12/2026)

Decisión de Josemi en la tarjeta del hilo de lore: **«Línea muerta fuera del sendero»**. Detalle del canon en
`docs/lore/TEXTOS_PROPUESTOS.md`, apartado 8.1. Las cinco frases que cambiaban las hizo el hilo de lore (`68cd337`);
esta es la parte de la escena.

**Estado:** escrito; el juego compila (0 errores) y el constructor no da errores nuevos contra los esbozos.
**No probado en Unity.**

### 8.1 Qué hay
- **Seis postes apagados**, con el modelo que ya existía (`poste_luz`). Ninguna luz. Se llaman «Poste N de la linea» y
  se cuentan **desde el cuartel**, como en los textos. Sus sitios están en `MundoBosque.LineaDelCollado`:

  | Poste | Sitio (x, z) | Dónde queda |
  |---|---|---|
  | 1 | (-9,5, -1,4) | Al borde del claro del cuartel, a 6 m del sendero. **Es el mismo sitio del antiguo primer poste**, el que espera la ventana de la cocina (sitio `poste`, a 16 m) |
  | 2 | (-27,5, -15,5) | En la calle del tendido, al otro lado del cercado, a 12 m del sendero |
  | 3 | (-46, -20,5) | En la calle, a 20 m del sendero |
  | 4 | (-68, -14) | **Detrás de la torre**, a 17 m de ella y 9 m por fuera de su claro, tras las peñas. `MundoBosque.PosteCuatro` |
  | 5 y 6 | (-88,6, -7,9) y (-109,2, -1,8) | Monte arriba, en línea recta con el cuatro. Se pierden en la niebla |

- **Cables muertos**, cuatro hilos por vano. Tensos en todos menos en **el vano del dos al tres, que está en el
  suelo**: del poste dos cuelgan cuatro cabos sueltos y, desde el tres, cada hilo baja y queda tendido en la calle,
  hacia el dos, sin llegar. Quedan a unos 6 m del final del cercado y a 9 m por detrás de la silueta.
- **La calle del tendido:** el bosque no planta árboles a menos de 4 m de la línea (antes, sin línea, no había calle).
- **Puntos con nombre** en `MundoBosque`: `LineaDelCollado`, `PosteUno`, `PosteCuatro`, `PieDelPosteCuatro` (a un paso
  del poste, por el lado de la torre: para los bidones de `voz_trato`), `VanoCaido`, `AltoPoste`, `DistanciaALaLinea`.
- **Comprobación (menú 3):** «Ningún poste en el sendero» (ninguno a menos de 5 m del camino), «Ningún poste con luz»,
  que sean seis y que el cuatro esté en su sitio.
- **Mapa a lápiz** (el del hilo de interfaces, que es el que se ve ahora con la M): la línea, de trazos, con un
  redondel y su travesaño en cada poste, y el rótulo «Línea del Collado / sin servicio» escrito a lo largo. Para
  hacerle sitio, «Torre de Control» sube a la izquierda de la torre y las notas de Daniel «sin luz» y «luz: ha vuelto»
  cambian de hueco. Hecho como pide ese hilo: `tools/laminas/datos/monte.json` al día y `mapa_monte.py` vuelto a
  lanzar; a la herramienta le añadí el dibujo de la línea (`linea_muerta`) y que no pinte árboles en su calle.
- **Mapa de píxel** (el antiguo, que queda de respaldo): lo mismo, con el rótulo en dos renglones.
- **El búho** vuelve a tener poste: desde la ventana, el uno; fuera, cualquiera de los seis o los árboles secos.

### 8.2 Lo que no es como se pedía, y por qué
- **La línea no es recta del uno al seis.** El uno tiene que estar donde lo espera la ventana y, desde ahí, una recta
  hasta detrás de la torre cruzaría el sendero o pasaría por encima del cercado y de la silueta. Hace dos ángulos
  suaves, en el dos (23°) y en el tres (32°); del tres en adelante sí es recta. En una línea de monte es normal.
- **`MundoBosque.Postes` sigue vacío a propósito.** Esa lista era de postes con luz y hay código que le pone una a cada
  uno. Los postes muertos van en `LineaDelCollado`.
- No sé hacia dónde sube el terreno: aquí no puedo medirlo. «Monte arriba» es hacia fuera del valle, por el oeste.

### 8.3 Archivos tocados en este añadido
`MundoBosque.cs`, `BosqueSendero.cs` (postes, cables, calle), `BosqueComprobacion.cs`, `BosqueGuion.cs` (los dos
rótulos del mapa), `BosqueInterfazPantallas.cs`, `CapaFaunaVentana.cs`, `VidaDelLugar.cs`, `tools/genera_mapa.py`,
`Assets/Resources/UI/mapa.bytes`, y del mapa a lápiz: `tools/laminas/datos/monte.json`, `tools/laminas/mapa_monte.py`,
`Assets/Resources/UI/laminas/mapa_monte.bytes`, `mapa_monte_datos.json` y `docs/capturas/laminas/mapa_monte.jpg`.

### 8.4 Qué mirar en Unity
1. Reconstruir (menú 2). La consola debe decir «Línea del Collado: 6 postes apagados fuera del sendero».
2. Menú 3: las cuatro líneas nuevas de los postes.
3. Desde la **ventana de la cocina**: que el poste uno se vea, a unos 16 m. Si la cabaña nueva ha movido la ventana,
   puede que haya que correr el poste (es el primer número de `LineaDelCollado`).
4. Desde el sendero, en el tramo del medio, alumbrar por encima del cercado: deben adivinarse los postes dos y tres.
5. **El vano caído:** que los cables descansen en el suelo y no floten ni se hundan, y que los cabos del poste dos
   cuelguen de los aisladores.
6. **Detrás de la torre:** que el poste cuatro no quede dentro de una peña. Las peñas del claro salen al azar y no pude
   comprobar el cruce.
7. Que los cables tensos no atraviesen copas: si alguna rama los toca, subir `CalleTendido` (4 m) en `BosqueSendero.cs`.
8. El mapa (tecla del mapa): la línea, sus dos rótulos y que ninguno pise otro.

### 8.5 Para otros hilos
- **Ventana y vistas:** `tools/ventana/composicion.py` sigue con la torre vieja y cinco postes viejos. El poste uno no
  se ha movido, pero los demás sí; quien rehaga las vistas debe leerlos de `MundoBosque.LineaDelCollado`.
- **Eventos:** los bidones de `voz_trato` pueden colocarse en `MundoBosque.PieDelPosteCuatro`.
- **Lore:** la arqueta del cable enterrado («¿Quién entierra un cable teniendo la línea a veinte pasos?») sigue sin
  modelo; está en la lista de 5.3.

