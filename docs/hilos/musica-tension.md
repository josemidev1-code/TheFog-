# Hilo música 2: música de tensión, ambiente por zonas y acentos

Rama `claude/desarrollo`. Encargo de Josemi (9/12/2026): «quiero que te encargues de añadir música así de tensión, de
terror y ambiental al juego, como en un juego de terror, para generar tensión y drama». Y de sus notas de la partida
del 7/12 (`docs/notas-partida-2026-12-07.md`): «poner música de las típicas de videojuegos de terror: ahora hay mucho
silencio».

**Estado**

| | |
|---|---|
| Código escrito | Sí, todo lo de este informe |
| Compilado | El juego compila contra los esbozos de Unity (`tools/menu/errores.sh`): **0 errores**. El simulador de música (`bash tools/musica/comprobar.sh 200`) acaba en **MÚSICA BIEN / TODO BIEN** y el de silencio (`bash tools/sonido/comprobar.sh`) en **SILENCIO BIEN / TODO BIEN**. `Assets/Editor/Entorno/RecursosFogPostprocessor.cs` (importación) no entra en ninguna comprobación |
| Probado en Unity | **No.** Aquí no hay Unity |
| Oído | **No.** No he escuchado nada: las pistas se eligieron por la ficha de su autor y por medidas (nivel, bandas, envolvente, costura del bucle). Los niveles son una estimación |

---

## 1. Por qué había tanto silencio

El director de música (`DirectorMusica` + `NucleoMusica`, hilo música del 2/12) ya estaba montado, pero esperaba cinco
archivos de Suno (`juego_dia`, `juego_noche`, `juego_peligro`, `final_bueno`, `final_malo`) que nunca llegaron: sin
ellos no suena nada. Además, el nivel general estaba a −27 dB, por debajo del lecho de viento: aunque hubieran llegado,
apenas se habrían oído.

## 2. Qué se hizo

### 2.1 Veinte pistas con licencia libre comprobada
Todas **CC0** (dominio público: uso comercial, sin atribución obligatoria), de Freesound. Enlace, autor, licencia y
trozo de cada una en `tools/audio/FUENTES.md` (apartado «Música de tensión y ambiente»). Se miraron 103 candidatas;
se descartó lo hecho con IA, lo que citaba melodías ajenas y lo que no era CC0.

| Archivo | Qué es | Dura |
|---|---|---|
| `juego_dia` | Piano preparado y desafinado, notas sueltas: desasosiego de día | 2:41, bucle |
| `juego_noche` | Coro y cámara granulados, sin melodía: soledad y amenaza | 3:00, bucle |
| `juego_peligro` | Zumbido denso que no resuelve: alguien en la puerta, un cazador cerca | 1:20, bucle |
| `final_bueno` | Piano vertical viejo, improvisado, que crece y vuelve a la calma | 2:17, una vez |
| `final_malo` | Cuerdas, piano y coro tristes que acaban en unas cuerdas en una cueva | 2:39, una vez |
| `capa_pulso` | Un corazón de verdad, lento (unos 50 latidos por minuto) | 0:28, bucle |
| `capa_filo` | Un tono agudo y disonante, como un violín que no acaba la nota | 0:51, bucle |
| `zona_cabana`, `zona_bosque`, `zona_torre`, `zona_pueblo`, `zona_mina` | El lecho de cada sitio | 1:28 a 1:56, bucle |
| `acento_grave_1/2` | Golpe grave de piano que se queda sonando | 9–10 s |
| `acento_frio_1/2` | Roce agudo y frío (waterphone, platillo con arco) | 9–11 s |
| `acento_resaca_1/2` | Platillo ralentizado: una ola oscura que sube y se va | 12 s |
| `acento_cuerda_1/2` | Violonchelo y violines que se tuercen | 8–9 s |

En total, 17 MB en `Assets/Resources/Audio/Musica/` (OGG, por Git LFS). **Se rehacen con un solo comando:**
`python3 tools/musica/preparar_musica.py` (baja las fuentes, corta, limpia, deja en bucle, nivela y convierte).

**Cuando lleguen las pistas de Suno**, basta con dejarlas en la misma carpeta con el mismo nombre: sustituyen a estas
sin tocar código.

### 2.2 La música ya se oye
`musica.json`: `volumenGeneral` pasa de 0,045 a **0,16** (−16 dB respecto a un efecto a volumen 1). Con las pistas a
−17 dBFS de media, la música queda a la altura de lo más alto del lecho de viento: de fondo, pero presente.

### 2.3 Tensión: un valor de 0 a 1 que mueve dos capas
`NucleoMusica` calcula la **tensión** con lo que pasa en la partida:

- **Ambiente** (se suma y tiene tope en 0,55): tarde, noche o madrugada; niebla; día de la partida; ánimo bajo; sin
  corriente; estar fuera de noche; **bosque cerrado de noche** (`BosqueJuego.OscuridadDelBosque`, del hilo del sendero).
- **Peligro de verdad** (pasa del tope): **andar a tientas** por el sendero sin linterna (`BosqueJuego.ATientas`, 0,62),
  alguien en la puerta (0,7), un cazador cerca (de 0,75 a 1 según lo cerca que esté).
- Sube en 5 segundos y baja en 30: el miedo tarda en irse.

Encima de la pista de juego entran dos **capas** en bucle: `capa_pulso` (el latido, entre 0,3 y 0,7 de tensión) y
`capa_filo` (el agudo, entre 0,6 y 0,95: solo con peligro de verdad).

### 2.4 Zonas: cada sitio tiene su fondo
Un lecho en bucle por zona (cabaña, bosque, torre, pueblo, mina), con fundido cruzado de 5 segundos al cambiar. La zona
sale del espacio acústico que ya calculaba `SonidoInquietante`. Asomarse a una puerta un instante no cambia el lecho
(hay que quedarse 2,5 segundos). Con peligro, el lecho baja a la mitad para dejar sitio.

### 2.5 Acentos: una nota después del momento, nunca antes
`CALIDAD.md` manda: «la música no avisa», «nunca un susto con volumen alto». Por eso un acento **suena después** de lo
que ha pasado, con un tope de volumen (0,3), separación mínima de 25 segundos y enfriamiento propio. Empuja la tensión
unos segundos y se va solo.

| Acento | Cuándo sale solo |
|---|---|
| `grave` | 1,2–1,6 s después de que llamen a la puerta (Fred, la puerta de noche, los golpes de una carta) |
| `frio` | 0,6 s después de ver la silueta, algo en la ventana, o de reportar a quien está parado en la pista de la mina |
| `resaca` | 0,5 s después de un portazo |
| `cuerda` | Nada lo dispara solo: queda para cartas y diálogos con `DirectorMusica.Acento("cuerda")` |

**A propósito sin acento:** la mirada del cazador, la mirilla y la respiración en la puerta. Ahí manda el silencio. El
simulador falla si alguien les pone uno.

Para otros hilos: `DirectorMusica.Tension` (leer), `DirectorMusica.Tensar(0.3f)` (empujar) y
`DirectorMusica.Acento("frio", demora)`.

### 2.6 Lo que sigue igual
La música baja en las conversaciones, desaparece bajo la radio y la tele, casi se apaga en el «hueco» antes de un
susto y calla en los negros. Capas, lechos y acentos obedecen las mismas reglas. Si falta un archivo, esa parte calla
sin dar error.

## 3. Archivos tocados

- `Assets/Scripts/Sonido/Musica/NucleoMusica.cs`: tensión, capas, zonas y acentos (lógica sin Unity).
- `Assets/Scripts/Sonido/Musica/DirectorMusica.cs`: fuentes de audio de capas, zonas y acentos; lectura de la partida;
  menús de prueba.
- `Assets/Scripts/Sonido/Silencio/NucleoSilencio.cs`: tres datos de solo lectura (`HuecosPedidos`, `MotivoHueco`,
  `MomentoHueco`) para saber cuándo acaba un hueco. No cambia su comportamiento.
- `Assets/Editor/Entorno/RecursosFogPostprocessor.cs`: cómo importa Unity `acento_*`, `capa_*`, `zona_*` y `juego_*`.
- `Assets/Resources/Sonido/musica.json`: versión 3 (nivel general, tensión, capas, zonas, acentos, `trasHueco`).
- `Assets/Resources/Audio/Musica/*.ogg`: las 20 pistas (sin `.meta`: los crea Unity al abrir).
- `tools/musica/preparar_musica.py` (nuevo) y `tools/musica/SimuladorMusica/PruebaDinamica.cs` (nuevo; `Program.cs`
  solo lo llama).
- `tools/audio/FUENTES.md`: las 21 fuentes.

No se tocó `Bosque.unity`, ni el contrato de la partida, ni ningún texto del jugador.

## 4. Cómo probarlo en Unity

1. Abrir el proyecto y esperar a que importe los 20 `.ogg` nuevos.
2. Play en `Bosque`. En la consola, filtrar por `[Música]`. Deben salir:
   `Pistas de juego con archivo: juego_dia, juego_noche, juego_peligro.` y
   `Capas, zonas y acentos con archivo: …` con 15 nombres.
3. **Se tiene que oír música de fondo desde los primeros 8 segundos.** Si no se oye o está muy alta, es
   `volumenGeneral` en `musica.json` (apartado 5).
4. Salir de la cabaña y volver a entrar despacio: la consola escribe una línea de `zona` con `bosque: zona_bosque` y
   luego otra con `cabana: zona_cabana`, y el fondo cambia sin corte.
5. De noche, ir por el sendero **con la linterna apagada**: a los pocos segundos tiene que entrar el latido. Al
   encenderla, se va poco a poco.
6. En la Jerarquía, buscar el objeto que lleva `DirectorMusica` (lo crea `DirectorSilencio` al arrancar) y, en su menú
   de los tres puntos:
   - `Probar: tensión al máximo (20 s)`: entran el latido y el filo agudo.
   - `Probar: acento grave`, `frío`, `resaca`, `cuerda`: suena cada uno. Pedir dos seguidos no suena: es la separación
     de 25 segundos.
   - `Decir: tensión, zona y pista de ahora`: lo escribe en la consola.
7. Esperar a que Fred llame a la puerta: después de los golpes, y no antes, una nota grave de piano.
8. Abrir la tablet o encender la tele: la música tiene que desaparecer debajo.
9. Prueba automática de siempre (`THE FOG → Bosque → 4`): no debería cambiar ningún resultado.

## 5. Dónde se ajusta cada cosa (todo en `Assets/Resources/Sonido/musica.json`)

| Si… | Tocar |
|---|---|
| Toda la música está baja o alta | `volumenGeneral` (0,16). Por encima de 0,16, bajar también `capasVolumen` o `zonasVolumen`: el simulador no deja que todo junto pase de 0,6 |
| El latido o el agudo molestan o no se oyen | `capasVolumen`, o el `volumen` de cada capa; `desde` y `hasta` para que entren antes o después |
| El fondo de un sitio sobra | `volumen` de esa zona, o `zonasActivas: false` para quitarlos todos |
| Un acento suena fuerte | su `volumen`; `acentoTope` es el máximo de cualquiera |
| No se quieren acentos | `acentosActivos: false` |
| El sendero a oscuras tensa demasiado | `tensionBosqueOscuro` (0,2) y `tensionATientas` (0,62) |
| Una pista no gusta | Cambiar su fuente en `tools/musica/preparar_musica.py` y volver a lanzarlo, o dejar otro `.ogg` con el mismo nombre |

Después de tocar `musica.json`: `bash tools/musica/comprobar.sh` (sin Unity) dice si algo rompe una regla.

## 6. Lo que no he podido comprobar

- **Nada oído ni probado en Play.** Que las pistas den miedo, que casen entre sí y que los niveles sean buenos solo se
  sabe escuchando. Lo que sí está medido: nivel medio, que ningún bucle salta en la costura y que ningún acento arranca
  con un golpe seco por encima de su tope.
- **Calidad de origen:** son las escuchas previas de Freesound (OGG), no los originales en WAV. Con una cuenta de
  Freesound se pueden bajar los originales, dejarlos en una carpeta con el número de cada uno (`178607.wav`…) y lanzar
  `preparar_musica.py --fuentes esa_carpeta`.
- **La importación** (`RecursosFogPostprocessor.cs`) no se compila aquí: puede dar un error que solo Unity enseñe.
- **El rendimiento:** hay hasta siete fuentes de audio de música a la vez (dos de pista, dos capas, dos de zona, una de
  acentos). Las capas solo suenan cuando hacen falta.
- **Los finales:** `final_bueno` y `final_malo` duran 2:17 y 2:39; no sé cuánto duran las pantallas de final.
- `juego_noche`, `zona_cabana` y `zona_pueblo` son graves: en los altavoces de un portátil pueden quedarse cortas.

## 7. Para el coordinador

- `docs/coordinacion/guion/BANDA_SONORA.md` sigue diciendo que la música es solo de Suno. No lo he editado. Propongo
  una línea: «hasta que lleguen, suenan las CC0 de `tools/audio/FUENTES.md`; las de Suno las sustituyen por nombre».
- En `Audio/Musica/` siguen `calma_pantano`, `calma_torre` y `tension` (Rest!, CC BY-SA), que el juego ya no usa. Se
  pueden borrar con Unity abierto (para que se lleve sus `.meta`).
- De las notas de Josemi del 7/12 queda sin hacer «revisar los sonidos y cambiar algunos, por ejemplo el de llenar el
  generador». No era de este encargo; lo apunto para quien lleve los efectos.
- Ideas que no he hecho porque no están en el guion: un acento `cuerda` en cartas concretas, y pasos ajenos al ir a
  tientas (lo propone el hilo del sendero).
