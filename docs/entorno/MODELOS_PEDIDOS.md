# Modelos 3D que hay que pedirle a Josemi (27/11/2026)

Lista hecha con el formato de fichas del comando `/asset-spec` (Game Studios), en modo «solo»: **las ha redactado
Claude en esta sesión, sin pasar por los agentes de dirección de arte ni de arte técnico**, y los límites técnicos
salen de lo que ya se usa en el proyecto, no de una validación nueva.

> **Dirección de arte**: `docs/retro/README.md` (no hay biblia de arte): España rural de finales de los 80, todo usado
> y envejecido, paleta desaturada y fría con luz cálida puntual, proporciones creíbles, **sin marcas ni texto**.
> **Norma de Josemi**: si falta un modelo no se inventa ni se sustituye; se le pide con qué es, tamaño y para qué.
> **Cómo llegan al juego**: el `.glb` de Tripo en `C:\Users\josem\Desktop\Proyectos\TheFogJuego\ModelosTheFog`, una
> línea en la tabla de `tools/tripo_prepare_usuario.sh` (`carpeta|triángulos|altura_m|modo|archivo.glb`) y
> `bash tools/tripo_prepare_usuario.sh carpeta`. Queda en `Assets/Models/Retro/Tripo/<carpeta>/<carpeta>.gltf`.
> **El frente del modelo, mirando a −X.** El nombre de carpeta tiene que ser el de la ficha.

Bloque de estilo que va **siempre** al final del texto para Tripo:

```
rural Spain late 1980s, worn and weathered, aged materials, dust and grime, realistic proportions,
muted desaturated colors, no logos, no text, single object, neutral pose, game asset
```

Quedan pocos créditos de Tripo. **Por orden de lo que más cambia el juego:** primero las tres fichas de «lo hecho
hoy» (1 a 3), luego armario y butaca (4 y 5), y lo demás cuando se pueda. La tabla de modelos pedidos antes (farola,
televisor, diario, walkie, mapa de pared, cuadro eléctrico, bombilla, aplique, emisora, retrete, palomilla…) sigue en
`RELEVO.md`, sección 5.

---

## Para lo que se ha hecho hoy

### ASSET-001 — Tablet de cámaras

| Campo | Valor |
|---|---|
| Categoría | Modelo 3D, objeto que se coge |
| Carpeta | `tablet_camaras` |
| Tamaño | 26 × 18 × 3 cm, **tumbada, con la pantalla hacia arriba** (altura para la tabla: 0,03) |
| Triángulos | unos 4 000 |
| Textura | 512 px (la pone la importación) |
| Para qué | Es lo que Daniel coge del banco de la cabina tras la llamada del cabo. Hoy se coge «del monitor»: no hay nada que ver en el banco |
| Sitio | Ya escrito en el constructor: banco de la cabina, delante del monitor, en (0,22; −2,58) de la torre, girada 15 grados. **A ciegas**: se revisa con una foto cuando exista |

**Descripción:** tablet rugerizada como la de la guía de interfaces (página 3): carcasa gruesa de goma oscura con
cantoneras reforzadas, agarres laterales con costillas y tornillos a la vista. Pantalla de cristal **apagada, negra y
lisa** (lo que se ve en ella lo pinta el juego). Rozada, con polvo y arañazos; nada brillante ni nuevo.

**Texto para Tripo:**
`rugged handheld field tablet lying flat with the screen facing up, thick dark rubber casing with reinforced corner bumpers and ribbed side grips, visible screws, flat black glass screen switched off, scuffed and scratched,` + bloque de estilo.

**Ojo:** que no salga nada escrito ni iconos en la pantalla. Más adelante hará falta otra versión **en las manos de
Daniel** (la guía la enseña sostenida con las dos manos); hoy el marco de la tablet abierta es un dibujo en 2D.

### ASSET-002 — Señal del camino de Valdara

| Campo | Valor |
|---|---|
| Categoría | Modelo 3D, atrezo de exterior |
| Carpeta | `senal_camino` |
| Tamaño | 2,2 m de alto; tabla de unos 70 × 20 cm |
| Triángulos | unos 3 000 |
| Para qué | Que en la cámara «CAMINO DE VALDARA» se reconozca un camino. En el volcado de hoy (`docs/capturas/camaras/edit_cam2_camino_de_valdara.png`) solo se ve una ladera con pinos: el jugador tiene que reportar «el camino» y no sabe cuál es |
| Sitio | Sin escribir. Propuesta: junto al sendero que baja al sur, a la vista de la cámara, hacia (−3; −20) del mundo |

**Descripción:** poste de madera clavado en tierra con una tabla en forma de flecha, también de madera, agrietada y
gris de intemperie, con restos de pintura. **Sin letras**: la niebla y la distancia hacen el resto. Al pie, un mojón
de piedra bajo.

**Texto para Tripo:**
`wooden trail signpost, single weathered post with one arrow-shaped plank pointing sideways, cracked grey wood with traces of faded paint, small stone marker at the base,` + bloque de estilo.

### ASSET-003 — Manta doblada

| Campo | Valor |
|---|---|
| Categoría | Modelo 3D, atrezo |
| Carpeta | `manta` |
| Tamaño | 45 × 35 × 12 cm, doblada |
| Triángulos | unos 3 000 |
| Para qué | La segunda decisión con Fred es pasarle una manta sin abrir. Hoy se resuelve con un fundido y un sonido porque no hay manta. Con el modelo, la manta está a la vista en la casa (a los pies de la cama) y desaparece al dársela |
| Sitio | Sin escribir. Propuesta: sobre la cama, a los pies |

**Descripción:** manta de lana gruesa doblada en cuatro, de las de cuartel o de pastor: gris parduzco con dos franjas
más oscuras en los extremos, bordes deshilachados, algo apelmazada.

**Texto para Tripo:**
`folded thick wool blanket, army surplus style, grey-brown with two darker stripes near the edges, frayed hems, slightly matted,` + bloque de estilo.

---

## Muebles para la mitad vacía del cuartel

Hoy se han colocado dos que ya estaban en el proyecto (un aparador de Poly Haven y la cómoda del pack del bosque).
Lo que sigue no existe en ninguna biblioteca del proyecto con este aire.

### ASSET-004 — Armario ropero

| Campo | Valor |
|---|---|
| Categoría | Modelo 3D, mueble |
| Carpeta | `armario` |
| Tamaño | 1,10 de ancho × 1,90 de alto × 0,55 de fondo |
| Triángulos | 10 000 – 12 000 |
| Para qué | En la casa no hay dónde guardar ropa. El espejo da juego para el terror |
| Sitio | Pared de la ventana (z+), entre la mesilla y la mesa: (−4,95; suelo; 2,04), mirando a la habitación. **Sustituye a la cómoda** que se ha puesto hoy ahí de forma provisional |

**Descripción:** ropero de dos puertas de madera oscura, de dote, con una luna estrecha y manchada en una de las
puertas, cornisa sencilla y patas torneadas cortas. Barniz cuarteado, una puerta que no cierra del todo.

**Texto para Tripo:**
`old two-door wooden wardrobe, dark walnut, narrow tarnished mirror on one door, plain cornice, short turned feet, cracked varnish,` + bloque de estilo.

### ASSET-005 — Butaca

| Campo | Valor |
|---|---|
| Categoría | Modelo 3D, mueble |
| Carpeta | `butaca` |
| Tamaño | 0,75 × 0,95 × 0,80 |
| Triángulos | unos 10 000 |
| Para qué | Frente a la estufa hay una silla de comedor (el mismo modelo repetido cinco veces en la casa). Es donde se sentaría Fred si Daniel le abre |
| Sitio | En lugar de la silla de la estufa: (−0,45; suelo; 1,0), mirando a la estufa |

**Descripción:** butaca baja de escay marrón, hundida, con los brazos pelados y un cojín de ganchillo aplastado.

**Texto para Tripo:**
`low sagging armchair, cracked brown leatherette, worn armrests, flattened crochet cushion on the seat,` + bloque de estilo.

### El resto, en corto

| # | Modelo | Carpeta | Tamaño | Para qué | Sitio propuesto (local de la casa) |
|---|---|---|---|---|---|
| ASSET-006 | Arcón o baúl de madera con herrajes | `arcon` | 0,90 × 0,45 × 0,50 | A los pies de la cama. Buen sitio para una pista | (−6,60; suelo; 0,13) |
| ASSET-007 | Palanganero con jarra y espejo (ya pedido, n.º 12) | `palanganero` | 0,45 × 1,30 × 0,45 | Asearse dentro de la casa | Esquina del fondo: (−7,22; suelo; −1,85) |
| ASSET-008 | Reloj de pared de péndulo | `reloj_pared` | 0,30 × 0,45 × 0,12 | El tictac, y que se pare con el apagón | Pared de la ventana, sobre el aparador: (−2,50; 1,75; 2,30) |
| ASSET-009 | Quinqué de petróleo | `quinque` | 0,15 × 0,35 | Luz en la mesa durante el apagón | Sobre la mesa de comer |
| ASSET-010 | Perchero de pared con anorak verde de guarda y gorra | `perchero` | 0,40 de ancho, a 1,65 m | Junto a la puerta. Dice quién vive aquí | (1,40; 1,65; −2,27) |

---

## Sin gastar créditos de Tripo

El catálogo «awesome-ai-game-dev-tools» (skill `ai-gamedev-tools`) trae generadores de modelos que se pueden usar en
el ordenador sin créditos: TRELLIS, TripoSR y Hunyuan3D. **No hay ninguno instalado y no se instala nada sin que
Josemi lo diga.** Si interesa, se prueba primero con una de las fichas cortas (el arcón, por ejemplo) y se compara
con uno de Tripo antes de decidir.
