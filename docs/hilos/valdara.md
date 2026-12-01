# Hilo del mapa: Valdara (1/12/2026)

Rama `claude/valdara`. Trabajo hecho sin Unity: el código está revisado a mano y comprobado con stubs, pero **no se ha
construido la escena ni probado en Play** (ver «Qué no he podido comprobar»).

---

## 1. El pueblo que ya existe

### 1.1 Qué construye `PuebloBuilder` y dónde

Menú: `THE FOG → Entorno → Construir pueblo de Valdara (escena abierta)`. Rehace el grupo `PUEBLO DE VALDARA` en la escena
abierta, con semilla fija 1987 (`System.Random` propio). El trazado está en `EntornoLayout` (coordenadas XZ del mundo):

| Pieza | Dónde | Qué es |
|---|---|---|
| Plaza mayor | centro (0, −150), 24 × 22 m | Empedrado (lo pinta `SueloBuilder`), fuente en el centro, 4 farolas en (±8, ±7) |
| Ayuntamiento | lado norte de la plaza, mitad oeste (≈ −7,6, −139), mira al sur | 8,8 m de fachada, 2 plantas (7 m), zócalo de sillar, balcón corrido, espadaña con reloj, mástil, 2 faroles, escalinata |
| Iglesia | lado sur, mitad este (≈ 7,6, −161), mira al norte | Nave de 20 m y 8,5 m de alto, portada con dovelas, rosetón encendido, campanario de 17 m con chapitel, campana y cruz, atrio |
| Bar | lado oeste, mitad norte (−12, ≈ −142,9), mira al este | 7,8 × 10 m, una planta, puerta y escaparate encendidos, toldo, letrero sin texto, luz dentro y **4 sillas de plástico** en la terraza |
| Resto de la plaza | lados este, sur-oeste, norte-este | Filas de casas de una planta |
| Calle norte (Real) | x = 0, de z = −110 a −139 | Entrada del pueblo desde el camino de la casa de Daniel. Casas a los dos lados, hasta 2 plantas |
| Calle sur | x = 0, de z = −161 a −198 | Casas a los dos lados |
| Calle oeste / este | z = −150, x de −60 a −12 / de 12 a 60 | Casas a los dos lados |

Las calles miden unos 6,4 m entre fachadas (`CalleMedia` = 3,2). Cada casa adosada: 5,5–9 m de fachada, 8–11 de fondo,
1 o 2 plantas, cal limpia o sucia, zócalo de color (azul, ocre, piedra, gris), puerta de color, rejas, balcones,
contraventanas, chimenea, escalón. Un 12 % están **abandonadas** (ventanas tapiadas con tablas) y un 12 % de los huecos
son **tapias de corral** con portón. Un 22 % de las ventanas están encendidas. Junto a algunas puertas hay un farol
fernandino con su luz.

**Modelos que usa:** solo dos.
- `Assets/Models/Blender/FarolFernandino.glb` (farol de pared; si falta, lo hace con cajas).
- `Assets/Models/Optimized/PolyHaven/plastic_monobloc_chair_01/plastic_monobloc_chair_01.gltf` (sillas de la terraza).

**Todo lo demás son cajas y planos generados por `ArquiKit`** (muros con huecos, faldones, jambas, rejas de barrotes,
puertas, cristales), con materiales de ambientCG: `Plaster007`, `RoofingTiles006`, `Wood062`, `Planks023A`,
`Concrete031`, `Metal053B`, `PaintedPlaster017`. Para la arquitectura (muros, tejados) es razonable, pero hay piezas que
son objetos hechos con cajas y que chocan con la norma de Josemi: **fuente, farolas de la plaza, campana, reloj,
cruz, mástil, letrero y toldo del bar, hojas de puerta**.

Otros detalles a saber:
- **Las casas están huecas**: la hoja de la puerta no tiene collider (`collide: false`), así que se entra por la puerta a
  una caja vacía. En la escena de Valdara lo arreglo en las puertas llamables (les pongo collider); las de las casas
  abandonadas, el ayuntamiento y la iglesia siguen abiertas. El bar se deja abierto a propósito: se puede entrar.
- No hay ningún edificio para el **dispensario** ni para el cuartel de la Policía Municipal.

### 1.2 Qué hay en `TorreDaniel.unity`

Raíces: `TERRENO` (SueloBuilder: 600 m, llano en torre, casa y pueblo, empedrado en calles y plaza), `PUEBLO DE VALDARA`,
`VALDARA` (10 bancos de niebla de partículas, de PuestoDanielBuilder), `CASA DE DANIEL` (CasaDanielBuilder),
`ENTORNO TRIPO` (EntornoBuilder: torre, pozo, leña, muros, postes, monte), `AMBIENTE`, `SISTEMAS`, `Daniel`.

### 1.3 Estética: TorreDaniel frente a Bosque

Las dos escenas comparten lo mismo (Bosque lo copia de TorreDaniel al construirse):

| Qué | Valor |
|---|---|
| Niebla | exponencial al cuadrado, densidad 0,024, color (0,205, 0,235, 0,224) |
| Ambiente | trilight oscuro (cielo 0,085/0,10/0,11; ecuador 0,114/0,125/0,133; suelo 0,047/0,043/0,035), reflejos 0,25 |
| Luna | direccional fría (0,55, 0,64, 0,70), intensidad 0,75, sombras suaves |
| `SISTEMAS/Retro` | `RetroRender`: renderScale 0,5, pointUpscale |
| `AMBIENTE/PostProceso` | Volume de URP |
| Daniel | `CharacterController` + `EntornoWalker`; cámara con `PixelArtCamera` a 540 de alto |

Lo que cambia:

| | TorreDaniel (pueblo) | Bosque |
|---|---|---|
| `PixelArtCamera.fidelidad` | **0** (solo los 32 colores de la paleta) | **0,45** (mezcla con el color real) |
| `PixelArtCamera.tramado` | 0,15 | 0,25 |
| Plano lejano | 230 m | 130 m |
| Modelos | cajas de `ArquiKit` con texturas que la paleta aplana | pack PSX de Elbolilloduro, con textura pintada en cada modelo |
| Luces cálidas | farolas y faroles de 0,8–1,6 | bombillas y porche de 3,9–5,5 |
| Vegetación | ninguna en el pueblo | árboles, arbustos, hierba, rocas del mismo pack |

En las capturas se ve: `docs/capturas/05_entrada_al_pueblo.png` y `06_plaza_ayuntamiento.png` son planos de color con
tramado grueso y volúmenes lisos; `bosque_21_tendido_noche.png` tiene textura, degradados y niebla suave.

### 1.4 Qué habría que cambiar para que Valdara parezca del mismo juego que el bosque

1. **Cámara igual que el bosque** (fidelidad 0,45, tramado 0,25, plano lejano 130). *Hecho en la escena nueva.*
2. **Objetos de verdad en vez de cajas**: farolas de la plaza (*hecho* con la farola de Josemi), fuente, campana, reloj,
   hojas de puerta y llamador. Son la lista de la sección 6.
2b. **Niebla, luz y humedad del juego de miedo**: *hecho*, ver la sección 3 (dirección de arte).
3. **Texturas que se lean**: con fidelidad 0,45 la cal y la teja de ambientCG ya se notan; habría que ensuciar más la
   cal (manchas de humedad en el zócalo) y probar la textura CC0 `wooden_gate` de Poly Haven para las puertas.
4. **Vegetación y suciedad del mismo pack del bosque**: hierbajos secos al pie de las fachadas, arbustos secos en los
   corrales, ramas caídas. Es el mismo kit (CC0) y es lo que más uniría las dos escenas. *No hecho* (siguiente tanda).
5. **Luces cálidas más pocas**: *hecho* con el apagón (sección 3.3).
6. **Bancos de niebla** baja por las calles: *hecho* a partir del banco de TorreDaniel (sección 3.2).

---

## 2. Constructor de la escena

Menú **`THE FOG → Valdara → 1. Construir escena de Valdara`** → `Assets/Scenes/Valdara.unity`.

Qué hace, en orden:
1. Si hay una escena con cambios sin guardar, no hace nada (igual que el bosque).
2. Escena vacía. Copia de `TorreDaniel.unity` **`TERRENO`, `AMBIENTE`, `Daniel` y `SISTEMAS`** y los ajustes de niebla y
   ambiente (el mismo método que `BosqueBuilder.CopiarDeTorre`), y uno de sus bancos de niebla como plantilla. Cambia
   la niebla: densidad 0,032 y color gris amarillento (sección 3.2). Si TorreDaniel no tuviera terreno, llama a
   `SueloBuilder.Build()`.
3. Llama a **`PuebloBuilder.Build()`** tal cual: el pueblo sale igual que en TorreDaniel. No ha hecho falta exponer nada.
4. Apagón, sodio, humedad, vida detenida, puertas llamables, anclas, siluetas, niebla baja, sonidos y límites (secciones 3 y 4).
5. Daniel en **(−1,2, −103,5)**, junto a la furgoneta, mirando calle abajo hacia la plaza. Mismo controlador que el bosque
   (`EntornoWalker`), `stepOffset` 0,45 y `slopeLimit` 50 como en el bosque, cámara con fidelidad 0,45, tramado 0,25 y
   plano lejano 130, y se le añade `LlamadorPuertas`.
6. Guarda la escena, la añade **al final** de Build Settings (no cambia la primera escena) y lanza la comprobación.

Semilla fija 1987 con `System.Random` propio; no hay ninguna llamada a `UnityEngine.Random`.

---

## 3. Dirección de arte de Valdara

Criterio: `CALIDAD.md`, sección 3. El pueblo da mal rollo por cómo es y cómo se ve, no por mecánicas ni sustos. Es
de noche, el día 12, con el apagón (canon: a las 04:00 se va la luz en todo Valdara). Interior cálido y diminuto
frente a exterior frío e infinito. Todo lo de esta sección está en el constructor salvo lo marcado «propuesta».

### 3.1 Paleta
| Uso | Color | Valor |
|---|---|---|
| Niebla | gris sucio que tira a amarillo verdoso | (0,226, 0,230, 0,180) — la del bosque es (0,205, 0,235, 0,224), más azulada; misma luminancia |
| Luna (exterior) | azul frío | (0,55, 0,64, 0,70), 0,75 (la de TorreDaniel, sin tocar) |
| Sodio (farolas) | naranja | (1, 0,52, 0,16) |
| Interior (radio, ventana) | ámbar pequeño | (1, 0,62–0,66, 0,30–0,36), 0,7–0,9, alcance 3–5 m |
| Tele sin emisión | blanco azulado | (0,62, 0,72, 0,82), 0,8, temblando |
| Cal húmeda | gris verdoso | Plaster001 × (0,50, 0,52, 0,44), brillo 0,32 (mojada) |
| Zócalo húmedo | casi negro verdoso | Concrete031 × (0,30, 0,32, 0,27), brillo 0,38 |
| Silueta | negro sin luz | `Silueta.mat` del bosque (Unlit 0,018 / 0,022 / 0,02) |

### 3.2 Niebla
- **Global:** exponencial al cuadrado, densidad **0,032** (bosque 0,024). Con eso se ve el 40 % a 30 m y el 8 % a
  50 m: cada calle se pierde a media distancia y desde una esquina no se ve la plaza entera. Plano lejano 130 m.
- **Baja y pesada:** bancos de partículas (copias del de `TorreDaniel/VALDARA/BancosNiebla`, con su material) cada 12 m
  por las cuatro calles y la plaza, a 0,35 m del suelo, caja de 5,8 × 0,4 × 12 m, partículas de 3–6 m que no pasan de
  1,2 de tamaño en pantalla, color (0,60, 0,60, 0,48) con alfa 0,30, vida 30 s y deriva lenta siempre hacia el mismo
  lado. **Más espesa en la calle sur** (alfa 0,42, más partículas): la que lleva a la zona acordonada y a la mina.
- Propuestas para probar en Unity: `PixelArtCamera.fidelidad` 0,40 en vez de 0,45 si la niebla queda demasiado limpia;
  `vineta` 0,45; en el Volume de post-proceso, saturación −25 y un balance de blancos que empuje los medios hacia el
  verde (no lo toco: el perfil es compartido con el bosque). `RetroRender` se queda en 0,5 / point.
- Pendiente (otro hilo o siguiente tanda): niebla que se cuela por debajo de las puertas (partículas en el umbral de
  las casas llamables) y que a veces se mueve contra el viento.

### 3.3 Luces
- **Apagón** (`ValdaraBuilder.Apagon = true`): se desactivan todas las luces del pueblo (no se borran: otra capa puede
  devolver la corriente) y las ventanas encendidas pasan a cristal oscuro. Letrero del bar y esfera del reloj, apagados.
- **Sodio en la plaza:** las cuatro farolas (modelo de Josemi) siguen en un circuito que va y viene: una aguanta
  (tiembla un 18 %), otra se muere a tirones (70 %, rápido), otra está fundida y la cuarta parpadea despacio.
- **Tres puntos cálidos aislados**, nada más: el dial de la radio en la casa de la puerta entreabierta, una ventana al
  fondo de la calle sur (no se explica quién tiene luz ahí ni con qué) y el rosetón de la iglesia (velas).
- **Uno frío:** la tele sin emisión de una casa de la calle este, vista por la ventana.
- El bar queda a oscuras. Se entra a una sala negra con la cena servida.

### 3.4 Detalles, calle por calle
| Sitio | Hecho | Propuesta (falta modelo, ver sección 6) |
|---|---|---|
| Llegada | Furgoneta parada, cartel de entrada, Silueta 4 (oculta) en el camino de vuelta, detrás de la furgoneta | Perro atado a una argolla sin dueño junto a la primera casa |
| Calle Real (norte) | Puerta del vecino (llamable), algunos zócalos ennegrecidos | Persianas a medio bajar; macetas muertas en los balcones |
| Plaza | Farolas de sodio, fuente con «goteo», bar con todas las sillas mirando a la puerta, cena a medias, vaso volcado; dispensario (llamable); rosetón con velas | Esquelas recientes en la puerta de la iglesia; bando del ayuntamiento en la fachada |
| Calle oeste | Puerta entreabierta hacia dentro, casa vacía con la radio puesta y la luz del dial; carro; Silueta 2 al fondo mirando a la plaza, la cabeza algo ladeada; «pasos» en la esquina con la plaza | Bicicleta tirada en medio de la calle; ropa tendida empapada |
| Calle este | Coche tapado con lona; casa con la tele encendida sin emisión; Silueta 3 (oculta); «persiana» que golpea | Coche de época con la puerta abierta |
| Calle sur | Toda la cal húmeda y verdosa (la humedad avanza hacia la mina), la niebla más espesa, la ventana encendida del fondo, Silueta 1 de espaldas delante de la valla, «tarareo» | Valla de obra con cinta; espejo tapado con una sábana en una ventana (luto) |
| Casas abandonadas | Cal húmeda | Chorreones negros bajo las ventanas (textura de mancha) |
| Interiores | Mesa con radio, mesa con tele | Azulejos de cocina, cortina de tiras en la puerta, la Virgen en la pared, calendario de la caja de ahorros, foto de primera comunión |

### 3.5 Siluetas
Puntos `Silueta 1…5` (grupo `SILUETAS`), con la silueta negra del sendero del bosque (`Bosque/Figura/Silueta.fbx`,
un 9 % más alta de lo normal) y `SiluetaQuieta`: no se mueve ni se acerca; cuando Daniel se ha acercado a menos de
20 m y deja de mirarla, ya no está, y a menos de 9 m desaparece aunque la mire. 1 y 2 visibles al empezar; 3, 4 y 5
las muestra otra capa (`Mostrar()`). Cada punto tiene además `AnclaGuion` (`silueta_1`…). Miran al sur (a la mina),
salvo la 2, que mira a la plaza.

### 3.6 Sonido (puntos con nombre; aquí no suena nada)
Grupo `SONIDOS AMBIENTE`, componente `PuntoSonido` (id, bucle o suelto con intervalo, distancia, volumen y una nota
para la capa de audio): `Sonido Radio casa`, `Sonido Tele nieve`, `Sonido Farola zumbido`, `Sonido Perro lejano`,
`Sonido Persiana`, `Sonido Puerta batiendo`, `Sonido Fuente goteo`, `Sonido Pasos esquina`, `Sonido Campanario viento`,
`Sonido Tarareo lejano` y `Sonido Generador dispensario` (propuesta, depende del canon). La escena no tiene ningún
`AudioSource`: el silencio es la base.

---

## 4. Vida detenida, puertas y anclas (lo que pone el constructor)

Todo con modelos que ya están en el proyecto. Si un modelo no está (p. ej. sin LFS), no se pone nada en su lugar y se
apunta en la consola. Grupo `VALDARA VIDA`:

| Qué | Modelo | Dónde |
|---|---|---|
| Furgoneta | `Retro/Bosque/Edificios/Coche.fbx` (la misma del bosque) | Parada en el camino, (−4,4, −99), de cara a la calle Real |
| Cartel de entrada | `Optimized/ENV_CartelValdara-…glb` (Josemi), escalado a 2,2 m | A la izquierda del camino, (−8,2, −104,5) |
| Farolas de la plaza | `Optimized/ENV_Farola-FAROLA DE VALDARA.glb` (Josemi), 4,3 m | Sustituyen a las cuatro de cajas de PuebloBuilder; su luz pasa a sodio |
| Bar por dentro | `wooden_table_02` + `painted_wooden_chair_01` (Poly Haven) | 2 mesas con 2 sillas cada una; **todas las sillas, también las de plástico de la terraza, giradas hacia la puerta** |
| Cena a medias | `Prop_Food.fbx`, `Prop_dishes.fbx`, `Prop_Cup.fbx` (kit del bosque) | Primera mesa; en la segunda, un vaso volcado |
| Fondo del bar | `wooden_barrels_01`, `wooden_crate_02` (Poly Haven) | Rincón del fondo, lado de la puerta |
| Casa de la radio | `painted_wooden_table` + `Tripo/radio_antigua` (o `vintage_radio_transceiver`) | Primera casa habitada de «Calle oeste, sur»: puerta girada 35° hacia dentro, mesa a 2,2 m, luz del dial |
| Casa de la tele | `painted_wooden_table` + `television_02` (Poly Haven) | Primera casa habitada de «Calle este, sur», detrás de la ventana de abajo |
| Coche tapado | `Optimized/PolyHaven/covered_car` | Calle este, (30, −152), arrimado a la acera sur |
| Carro | `Retro/Tripo/carro` | Calle oeste, (−45, −151,9) |
| Corte de la calle sur | `Optimized/ENV_VallaMadera-…glb` (Josemi), 1,1 m | Tramos de valla de fachada a fachada en z = −195 |

Coche y carro se corren calle adelante si tocan un escalón o una pared. Materiales nuevos (los crea el constructor con
`ArquiKit.Mat`, en `Assets/Art/Retro/Arquitectura/Materiales`): `Valdara_CalHumeda`, `Valdara_ZocaloHumedo`.

### Puertas llamables
Componente `TheFog.Valdara.PuertaLlamable` (hereda de `Interactuable`) en la hoja `Puerta` de **cada casa habitada**
de PuebloBuilder, con un `BoxCollider` ajustado a la hoja. Ids:
- `vecino` → primera casa habitada de «Calle norte, oeste» (la primera según se entra al pueblo).
- `dispensario` → primera casa habitada de «Plaza este norte». **Depende del canon**: no hay edificio de dispensario;
  cuando lo haya, se cambia una línea en `ValdaraBuilder.Puertas`.
- `casa_radio` → la de la puerta entreabierta.
- El resto: `<fila>.<casa>`, p. ej. `calle_norte_este.casa_3`, `plaza_sur_oeste.casa_1`.

Para el otro hilo: `PuertaLlamable.AlLlamar` (evento estático), `alLlamar` (UnityEvent), `PuertaLlamable.Buscar(id)`,
`PuertaLlamable.Todas`. Con E la llama `LlamadorPuertas` (en Daniel, alcance 2,2 m); de momento solo escribe en la consola.

### Anclas del guion
Grupo `ANCLAS DEL GUION`, cada una con `TheFog.Valdara.AnclaGuion` (id), a ras de suelo y con el eje Z hacia lo que se
mira. `AnclaGuion.Buscar(id)`.

| Objeto | id | Sitio |
|---|---|---|
| `Ancla Llegada furgoneta` | `llegada_furgoneta` | Donde para la furgoneta, mirando al pueblo |
| `Ancla Puerta del vecino` | `puerta_vecino` | 1,4 m delante de la puerta `vecino`, mirándola |
| `Ancla Dispensario` | `dispensario` | 1,4 m delante de la puerta `dispensario` |
| `Ancla Zona acordonada` | `zona_acordonada` | 3,5 m antes de la valla de la calle sur, mirando al sur |
| `Ancla Bar` | `bar` | 1,4 m delante de la puerta del bar |
| `Ancla Plaza` | `plaza` | 6 m al norte de la fuente, mirándola |

### Límites
`LIMITES (invisibles)`: cuatro `BoxCollider` sin malla alrededor del pueblo y de la llegada (x de −64 a 64, z de −202 a
−86). El resto del terreno de esta escena está vacío (la casa y la torre no se copian).

---

## 5. Comprobación

Menú **`THE FOG → Valdara → 2. Comprobar escena`** (se lanza solo al construir). Lista OK / FALTA en la consola:
- **Jugador**: Daniel, CharacterController, EntornoWalker, LlamadorPuertas, cámara y plano lejano, PixelArtCamera con sus
  valores (avisa si no son los del bosque), a menos de 10 m de la llegada, suelo con colisión debajo, RetroRender.
- **Anclas**: las seis, con su id y suelo debajo.
- **Puertas llamables**: cuántas, ids sin repetir y sin vacíos, todas con collider, `vecino` y `dispensario`.
- **Suelo**: terreno con datos y TerrainCollider, rayos cada 4 m por las cuatro calles, los cuatro límites.
- **Niebla y luz**: niebla activa y espesa, luna direccional, post-proceso.
- **Atmósfera**: color de la niebla, bancos de niebla baja, cuántas luces quedan con el apagón (≤ 8) y cuáles, farolas
  de sodio parpadeando, la radio y la puerta entreabierta, las cinco siluetas, los puntos de sonido principales, y
  cuántos `AudioSource` hay (informativo).
- **Vida detenida**: qué modelos están puestos (no cuenta como fallo si falta el modelo) y qué queda pendiente.
- **Norma de Josemi**: ninguna primitiva de Unity (Cube, Sphere…) en `VALDARA VIDA`.

Para el modo sin ventana: `-executeMethod TheFog.EditorTools.Valdara.ValdaraComprobacion.ComprobarValdara`.

---

## 6. Modelos que faltan (ordenados por cuánto mal rollo aportan)

Licencia de Poly Haven comprobada en [polyhaven.com/license](https://polyhaven.com/license): todo CC0, uso comercial
permitido y sin atribución obligatoria. No he descargado nada. Las descargas se hacen desde el botón «Download» de cada
página (elegir glTF, 1K, como el resto de modelos de Poly Haven del proyecto). Kenney también es CC0, pero su estilo
low poly de dibujo choca con la dirección de arte: descartado.

| Prio | Qué | Tamaño | Para qué (y por qué inquieta) | Solución |
|---|---|---|---|---|
| 1 | **Textura de mancha de humedad / moho** (chorreones, esquinas negras, para calcomanía) | 1–2 m, con alfa | Humedad negra en la cal que crece de un día a otro (es el parásito) | Buscar CC0 en ambientCG (texturas de fugas y suciedad) o pintarla; si no, Tripo no sirve (es textura). Hoy: cal húmeda por material |
| 2 | **Ropa tendida empapada** (cuerda con sábana, camisa, pantalón de pana, pinzas; tela caída de mojada) | 3–4 m de largo, prendas hasta 1,2 m | Ropa que nunca se seca y nadie recoge: lo más reconocible de un pueblo español parado | **Tripo**. No he encontrado ninguna CC0 realista |
| 3 | **Perro atado sin dueño** (mastín o perro de pueblo, tumbado o de pie, cadena a una argolla) | 0,7 m a la cruz | Animal que espera a alguien que no vuelve; casa con el perro y sin gente | **Tripo** (se puede dejar quieto, sin animar) |
| 4 | **Puerta de casa rural** (hoja de madera con cuarterones, pintura gastada) + **aldaba de hierro** | hoja 1,0 × 2,15 × 0,06 m; aldaba 15 cm | Llamar a las puertas es la mecánica central; hoy la hoja es una caja | **Tripo**. Mientras tanto, textura CC0 [Wooden Gate](https://polyhaven.com/a/wooden_gate) (Poly Haven; Blend/glTF/MaterialX, JPG/PNG/EXR) sobre las hojas actuales |
| 5 | **Bicicleta tirada** (BH o Orbea de paseo de los 80, en el suelo) | 1,7 m de largo | Alguien la dejó caer y no volvió a por ella | **Tripo** (no la he encontrado CC0 realista) |
| 6 | **Persiana enrollable de madera/lamas a medio bajar** | 1 × 1,4 m (tramo de ventana) | Casas que se cerraron a medias; el «golpe» de `Sonido Persiana` | Tripo, o modelo modular sencillo |
| 7 | **Esquelas** en la puerta de la iglesia y **bando** del ayuntamiento | hoja A4/A3 | Muertos recientes con nombre del pueblo (los textos los escribe el hilo de guion) | Textura sobre plano fino (no es objeto suelto); pedir solo el papel arrugado en Tripo si hace falta |
| 8 | **Espejo tapado con sábana** (luto), visto en una ventana | 0,6 × 1 m | Costumbre de luto: alguien ha muerto en esa casa | Tripo |
| 9 | **Farola de sodio de los 80** (báculo de chapa con lámpara naranja) | 6–8 m | La luz naranja que parpadea; la de Josemi es de forja, de otra época | Tripo, prioridad media |
| 10 | **Quinqué o vela** en una ventana | 30 cm | Justificar la luz cálida aislada durante el apagón | Tripo, prioridad media |
| 11 | **Interior de época**: azulejos de cocina, cortina de tiras, Virgen en la pared, calendario de la caja de ahorros, foto de primera comunión | varios | Interiores pequeños vistos por la puerta entreabierta | Tripo por piezas; los azulejos, textura (ambientCG `Tiles` ya en el proyecto: Tiles047/Tiles131) |
| 12 | **Pantalla de nieve** para la tele | — | La tele encendida sin emisión (hoy solo tiembla la luz) | Material animado, no modelo |
| 13 | **Barra de bar años 80** (madera y formica, zócalo de azulejo) + botellero | 3 × 0,6 × 1,1 m; 2 × 0,3 × 1,8 m | El bar de la plaza | Tripo. Detrás, el aparador CC0 [Wooden Table 03](https://polyhaven.com/a/WoodenTable_03) (1,3 m, ~2K triángulos, Blend/glTF/USD/FBX) |
| 14 | **Taburetes de barra** | 0,8 m | Delante de la barra (cuando exista) | **Gratuito**: [Bar Chair Round 01](https://polyhaven.com/a/bar_chair_round_01) (Poly Haven, CC0, ~14K triángulos, Blend/glTF/USD/FBX) |
| 15 | **Coche de época** (SEAT 127 / Renault 12, con una puerta abierta) | 3,6 × 1,6 × 1,4 m | Coche abandonado a medias | Tripo. Hoy: coche tapado (Poly Haven `covered_car`) |
| 16 | **Valla de obra / barrera de la Policía Municipal** con cinta | 2 × 0,1 × 1 m | Zona acordonada | Tripo. Hoy: valla rural de Josemi |
| 17 | **Macetas muertas** (geranios secos en lata) | 25 cm | Balcones de casas sin nadie | Tripo o Poly Haven si aparece |
| 18 | **Velador de terraza** | Ø 0,6 m | Terraza del bar | Buscar gratuito; si no, Tripo baja |
| 19 | **Fuente de piedra**, **campana**, **esfera del reloj** | 4 m / 0,9 m | Sustituir las cajas de PuebloBuilder | Tripo, baja (se ven poco con la niebla) |
| 20 | **Placa del dispensario** | 0,6 × 0,4 m | Distinguir la casa | Depende del canon |

Prioridades de Tripo para Josemi, en orden: ropa tendida → perro atado → puerta y aldaba → bicicleta → persiana →
espejo tapado → farola de sodio → quinqué.

---

## 7. Archivos creados y tocados

Creados:
- `Assets/Editor/Valdara/ValdaraBuilder.cs` — menú 1, construye la escena.
- `Assets/Editor/Valdara/ValdaraComprobacion.cs` — menú 2, lista OK / FALTA.
- `Assets/Scripts/Valdara/PuertaLlamable.cs` — puerta a la que se puede llamar (id, eventos).
- `Assets/Scripts/Valdara/AnclaGuion.cs` — punto con nombre para el guion.
- `Assets/Scripts/Valdara/LlamadorPuertas.cs` — en Daniel: E sobre una puerta llamable → `Llamar()`.
- `Assets/Scripts/Valdara/PuntoSonido.cs` — sitio con nombre para un sonido ambiental (no suena).
- `Assets/Scripts/Valdara/SiluetaQuieta.cs` — silueta quieta que no está cuando llegas.
- `docs/hilos/valdara.md` — este archivo.

Tocado (una línea, marcada `// Hilo mapa:`):
- `Assets/Editor/Entorno/PlayArrancaJuego.cs` — añade `Valdara.unity` a las escenas que arrancan tal cual con Play. Sin
  esto, Play con Valdara abierta saltaría a TorreDaniel.

`PuebloBuilder.cs` no se ha tocado. Al construir, Unity crea `Assets/Scenes/Valdara.unity` y su `.meta` y añade la
escena al final de Build Settings (`ProjectSettings/EditorBuildSettings.asset`). `PuebloBuilder.Build()` vuelve a
escribir sus materiales y mallas en `Assets/Art/Retro/Arquitectura/` con los mismos valores, y el constructor de
Valdara añade allí `Valdara_CalHumeda.mat` y `Valdara_ZocaloHumedo.mat`.

---

## 8. Cómo probarlo en Unity

1. `git lfs pull` (sin los modelos no se pone casi nada de la vida detenida) y abrir el proyecto con Unity 6000.6.8f1.
2. Esperar a que compile. Si hay errores en `Assets/Editor/Valdara` o `Assets/Scripts/Valdara`, son míos.
3. Guardar o cerrar la escena abierta. `THE FOG → Valdara → 1. Construir escena de Valdara`.
4. En la consola: «[Valdara] Escena construida…» con lo puesto y lo pendiente, y después la comprobación. Debe salir
   «TODO OK» o una lista corta de FALTA.
5. Abrir `Assets/Scenes/Valdara.unity` (ya queda abierta) y pulsar Play.
   - Daniel aparece junto a la furgoneta mirando a la calle Real, con niebla y la imagen pixelada del bosque.
   - Andar hasta la primera casa de la izquierda (lado oeste) de la calle Real, mirar la puerta de cerca y pulsar **E**:
     la consola dice «Llaman a la puerta «vecino»…».
   - Ir a la plaza: farolas de Josemi, bar con mesas puestas (se puede entrar), puerta del dispensario en el lado este.
   - Calle sur hasta el fondo: valla cortando el paso, niebla más espesa, Silueta 1 de espaldas que ya no está al
     llegar. No se debe poder salir del pueblo (límites invisibles).
   - Calle oeste: puerta entreabierta con la luz del dial dentro; Silueta 2 al fondo. Calle este: la tele por la ventana.
   - Plaza: farolas naranjas que tiemblan (una muerta), bar a oscuras con todas las sillas mirando a la puerta.
   - **Probar con la vista de escena cerrada**: `SiluetaQuieta` usa `Renderer.isVisible`, que también cuenta la cámara
     de la vista de escena.
6. `THE FOG → Valdara → 2. Comprobar escena` en cualquier momento.
7. En la vista de escena, las anclas se ven como círculos naranjas con una flecha.

Qué mirar con más cuidado (colocado a ciegas):
- Frente de la furgoneta (puede salir al revés: sumar 180° en `ValdaraBuilder.Entrada`).
- Escala y frente del cartel, la farola y la valla de Josemi (los escalo por la altura: 2,2 m, 4,3 m y 1,1 m).
- Que las sillas del bar miren a la puerta y no de espaldas (supongo el frente en +Z; si no, sumar 180 en `Bar`).
- Que vasos, platos y comida queden encima de la mesa, no flotando; que la tele mire a la ventana.
- Cuánto se ve con la niebla 0,032 y los bancos bajos: si tapa demasiado el suelo, bajar el alfa (0,30) en `NieblaBaja`.
- Si el farol fernandino (modelo) trae bombilla emisiva, seguirá brillando con el apagón.
- Que coche tapado y carro no tapen una puerta.
- Si la imagen con fidelidad 0,45 se ve demasiado limpia en el pueblo: comparar con el bosque a la misma hora.

---

## 9. Qué no he podido comprobar

- **No hay Unity en esta máquina.** No he compilado contra las DLL de Unity (`tools/compilar_sin_unity.sh` necesita el
  editor de Windows). Lo he comprobado con el compilador de C# contra stubs que imitan las API usadas: no hay errores
  de sintaxis ni de tipos en mi código, pero un cambio de firma de Unity 6 no lo detectaría.
- **La escena no se ha construido ni probado en Play.** Nada de lo de las secciones 3 y 4 se ha visto.
- **Los modelos son punteros LFS**: no conozco su escala, pivote ni frente. Por eso el constructor apoya cada modelo
  en el suelo por su caja, escala los de Josemi por la altura y comprueba choques con `Physics.OverlapBox` (no sé si
  funciona igual en modo edición con todos los colliders).
- Que la copia de `TERRENO` de TorreDaniel con `Instantiate` mantenga el `TerrainCollider` (el bosque copia así otros
  objetos, pero no el terreno).
- Que copiar el banco de partículas de TorreDaniel y cambiar sus módulos en el editor deje la niebla baja bien (no se
  ha visto nunca).
- La carpeta `Assets/Scripts/Partida/` sin seguimiento que había en el worktree no es mía y no la he incluido en el commit.
