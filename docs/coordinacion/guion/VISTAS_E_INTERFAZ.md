# THE FOG — Guion maestro · Transiciones, vistas e interfaz

Parte de `docs/coordinacion/GUION_MAESTRO.md`. **Decisiones de Josemi (1/12/2026):**

1. Las transiciones son al estilo de las puertas de *Resident Evil 2*, sin copiarlas: **pantalla en negro con el sonido
   de lo que está haciendo Daniel**.
2. Mirar por la ventana, el calendario, la tele y cosas así son **fotos 2D que cambian cada día**, según la hora y el
   momento de la historia, con muchas variables (sobre todo la ventana).
3. El **diario** y las **hojas** tienen que parecer de papel de verdad.
4. La **interfaz** deja de estar hecha a cubitos: más detallada pero sencilla, a juego con la estética.
5. La **tele** tiene canales.

Estado: `diseñado`.

---

## 1. Transiciones: negro y sonido

**Regla.** Cada vez que Daniel cambia de sitio o pasa el tiempo, la pantalla se queda en negro y solo se oye lo que
hace: la mano en el picaporte, la puerta que roza, los pasos, el cerrojo. El jugador no sabe qué hay al otro lado.
Ni animación de puerta, ni texto, ni icono de carga. Si la carga tarda más, el negro dura más y se rellena con su
respiración o con el sitio, nunca con silencio absoluto.

- Duración: lo que dura la acción (de 1,5 a 4 s; la furgoneta, de 6 a 10, ya hecha).
- No se salta mientras carga. Después, sí, con cualquier tecla, salvo la primera vez de cada una.
- **Cada transición tiene de 2 a 4 variantes de sonido** según la noche, la niebla y el ánimo (la puerta que se queda
  atascada, la mano que tarda en encontrar el cerrojo, un ruido fuera justo antes de cerrar). Y **una de cada diez,
  por semilla, tiene algo que no encaja**: un paso de más, alguien que respira cerca, un golpe lejano. Nunca se explica.

| Transición | Qué se oye |
|---|---|
| Salir de la cabaña / entrar | Picaporte, bisagra fría, viento o niebla, pasos en el porche, cerrojo al entrar |
| Subir a la torre / bajar | Peldaños metálicos, el zumbido que sube, la trampilla |
| Dormir → despertar | La manta, el muelle de la cama, el reloj de cuerda, la respiración que se hace lenta, un hueco, el despertador o los golpes en la puerta |
| Furgoneta (hecha) | Ver `EVENTOS.md`, grupo C |
| Entrar en una casa de Valdara | Llamar, esperar, la puerta que cede o no; dentro, el aire cambia |
| Bajar al sótano del abuelo | La llave que no gira a la primera, los escalones de piedra, una cerilla |
| Salir a arrancar el generador | La tranca, el frío, los pasos en la gravilla, los tres tirones |
| Pasar las páginas del diario | Papel; no es transición de sitio, pero usa el mismo negro corto |

Los sonidos que falten se piden (apartado 7). Mientras, se usan los de `Audio/Inquietante/`.

## 2. Las vistas: fotos 2D que cambian

Igual que las conversaciones: al mirar por la ventana, al calendario o a la tele, la pantalla pasa a una **imagen fija**
muy detallada, con el grano del juego. **No es una foto entera por combinación**: es una imagen base y capas encima
(PNG con transparencia) que el juego elige según el estado. Así salen cientos de vistas distintas con pocas imágenes.

### 2.1 La ventana (la que más cambia)

Vista desde la ventana de la cabaña hacia el claro, la furgoneta y el sendero del monte. Se compone de capas:

| Capa | Variables (de qué depende) | Imágenes |
|---|---|---|
| **Fondo: hora** | Mañana · día · tarde · noche · madrugada | 5 |
| **Niebla** | Niveles 0 a 4 de la partida (de nada a no ver la furgoneta) | 5 capas |
| **Tiempo** | Semilla y día: despejado · llovizna · escarcha por la mañana · cristal empañado | 4 capas |
| **Luz del porche** | Encendida (charco cálido en el barro) · apagada | 2 capas |
| **Cristal** | Limpio · empañado con frío · una mano marcada por fuera (si `vio_aranazos`) · pegatina de la caja de ahorros del abuelo, siempre | 4 capas |
| **El claro** | Lo que ha pasado: huellas que salen del porche (`dejo_las_huellas`) · la manta en el sendero (infectado al que se dio manta) · la manta doblada con una piedra (sano) · el perro (`perro_suelto`) · la lámpara de Fred en el porche (`lampara_porche`) · tejas en el suelo (`tejas_movidas`) · la furgoneta con una marca (`no_freno`) | 7 capas, se combinan |
| **Alguien** | Solo de noche y con niebla 2 o más: una figura quieta en el límite del claro, de pie, mirando (infectado suelto en etapa 3 o más) · nada · la figura **ya no está** la segunda vez que miras (el más inquietante) | 3 estados |
| **Desde el sábado** | Faros del convoy al fondo del valle (tarde) · un soldado al pie de la torre (si `trato_gobierno`) · luz de linterna en la torre (si `trato_vertice`) | 3 capas |

Además, el **texto de Daniel** al mirar cambia con lo mismo, con una línea corta (de `PASADO_DANIEL.md` cuando toque):
«La furgoneta tiene escarcha hasta en los espejos.» / «Ahí estaba. Ahora no.»

Combinaciones posibles: 5 × 5 × 4 × 2 × 4 × 2⁷ × 3 = más de **300.000**. En una partida se mira unas diez veces y no se
repite nunca la misma vista dos días.

**Mirar dos veces seguidas** la misma noche puede cambiar la capa «Alguien» (de nada a figura, o de figura a nada).
Es la única capa que se mueve sin que el jugador haya hecho nada.

### 2.2 El calendario

El de la caja de ahorros, en la pared de la cocina, en noviembre de 1987. **Lo escribe Daniel**: cada mañana tacha el día
y, según lo que haya pasado, anota algo con lápiz en la casilla. El jugador ve su propia partida escrita.

| Casilla | Qué aparece (si…) |
|---|---|
| 2 nov | «Llego.» (siempre) |
| Del 3 al 10 | «Turno.» con letra cada vez más corta (siempre) |
| 11 | «Explosión mina.» y, apretado debajo, «Fred» (si abrió), «Fred, fuera» (si no), nada (si no fue a la puerta) |
| 12 | El nombre de quien durmió dentro · «Gasolina: 2» con el número real que quede · «Abuelo — no» (si aplazó la llave) |
| 13 | «Elena — 2 bidones» / «Elena — no» · «Expediente» (si lo vio) · un círculo sin explicación en la casilla del 13 si alguien murió por su mano |
| 14 | «Abuelo.» (si entró en la casa) · «Militares.» |
| 15 en adelante | Vacío. El 16 tiene, de antes, un círculo de la letra del abuelo |
| Esquina | Lo que pone el abuelo en septiembre: «D. viene en nov.» (pista de `p_elegido` si ya se sabe) |

Imágenes: el calendario base, más la letra de Daniel generada por el juego con la fuente manuscrita sobre la casilla.

### 2.3 La tele: dos canales y la carta de ajuste

Televisor de tubo con la imagen curvada, rayas y ruido. En 1987 en la España rural hay **dos canales** (la Primera y la
Segunda) y la antena va mal. Se cambia con la ruleta (izquierda / derecha) y cada canal tiene su programación por hora.
Nombres de programas inventados; nada de programas, presentadores ni marcas reales.

| Hora | Primera | Segunda |
|---|---|---|
| Mañana (7–9 h) | Telediario matinal: la noticia del día (`tele_dia`, ya diseñada) | Carta de ajuste con tono |
| Día | Concurso de preguntas (la imagen se va con la niebla) | Documental de naturaleza: un rebaño en un puerto de montaña |
| Tarde | Dibujos animados genéricos, sin personajes reconocibles | Curso de inglés a distancia: «Lesson twelve» |
| Noche (21 h) | Telediario de la noche: lo de Valdara, según el día | Película antigua en blanco y negro, siempre la misma, que avanza cada noche |
| Madrugada | Fin de la emisión, el himno sin letra y la carta de ajuste | Nieve |

- **Con niebla 3 o más**, los dos canales se llenan de nieve, y en la Segunda, a veces, se oye la voz del canal 5 de la
  emisora, cortada. Una vez por partida.
- **Sábado**: la Primera no da Valdara (como ya dice `tele_dia`); a deshora, carta de ajuste.
- **Sin corriente** no hay tele: el cristal negro refleja la habitación (imagen).
- Los ecos ya diseñados se mantienen (Pilar o Matías sacados del valle salen en la Primera el sábado).

Imágenes: una por programa y hora (unas 12), carta de ajuste, nieve, fin de emisión y la tele apagada. El texto de la
noticia va escrito encima, como un rótulo, para no tener que hacer una imagen por cada variante.

### 2.4 Otras vistas con foto

| Vista | Cambia con |
|---|---|
| El espejo del baño | Ánimo (cara cansada, barba de días, ojeras) y exposición alta (la pierna no se ve, pero él se mira la pierna). Sin cara reconocible: reflejo con vaho |
| El monitor de las cámaras | Ya existe en 3D; las imágenes de cada cámara pueden pasar a fotos con las mismas capas de la ventana |
| El bidón del generador | Nivel real de gasolina |

## 3. El diario y las hojas

**El diario de Daniel** es una libreta de tapas de hule negro, de las de papelería, con las esquinas gastadas y una
goma. Hojas cuadriculadas color hueso, algo amarillentas. Letra de Daniel a lápiz, pequeña y recta (la misma de
`CARTAS_SOFIA.md`). Detalles: un borrón donde apretó el lápiz, una hoja arrancada (la de la noche del 11 si borró la
cinta), una mancha de café, algo pegado con celo (el billete del coche de línea si lo encontró). Las páginas se pasan
con el sonido del papel. La última es «Cosas que no cuento».

**Las hojas** (cartas de evento, notas, la madrugada):
- Papel distinto según de dónde vienen: cuartilla cuadriculada (las de Daniel), papel de carta con membrete (Vértice,
  Gobierno Civil), papel cebolla de máquina de escribir (bandos, el expediente), cartulina de la iglesia (esquelas).
- Texto a máquina con la fuente `SpecialElite` para lo oficial; manuscrito para lo de Daniel, Sofía y el abuelo.
- Las opciones no son botones: van **escritas a mano en el margen**, como posibilidades que Daniel apunta, y la elegida
  se rodea con un círculo a lápiz.
- Sombra suave del papel sobre la mesa, la hoja algo torcida, y la luz cálida del flexo por un lado.

## 4. La interfaz: detallada pero sencilla

Se acaban los recuadros planos. Dirección: **objetos de 1987** en vez de paneles.

| Elemento | Ahora | Pasa a ser |
|---|---|---|
| Texto «[E] acción» | Recuadro | Una línea fina con la tecla dibujada como una tecla de máquina de escribir, y la acción en minúscula, sin caja |
| Subtítulos | Caja negra | Texto blanco roto con sombra fina, sin caja, abajo; el nombre de quien habla en versalitas pequeñas |
| Opciones de conversación | Lista en un panel | Las mismas, sin panel: líneas a mano en el margen inferior; la elegida se subraya |
| Raya de tiempo | Barra | Una línea de lápiz que se va borrando |
| Tarjetas de día y hora | Recuadro centrado | Como el rótulo de un telediario viejo: fecha y hora en blanco sobre negro, con la línea de barrido del tubo |
| Notificaciones (diario nuevo, objeto) | Caja | Un clip de papel o una esquina doblada que asoma, con una palabra |
| Mirilla | Círculo | Ya bien; el borde con la lente sucia y un poco de deformación |
| Menús | Lista | Hojas de la libreta, con la opción marcada a lápiz |

Reglas de estilo: dos fuentes (máquina de escribir y manuscrita) más la de pantalla (`VT323`) solo para la emisora y el
monitor. Paleta del juego: hueso, grafito, ocre de bombilla, verde gris. Nada de esquinas redondeadas ni sombras de
programa moderno. Todo con el grano del juego encima.

## 5. Quién lo construye

| Qué | Hilo |
|---|---|
| Transiciones (apartado 1) y vistas: ventana, calendario, tele, espejo (apartado 2) | `vistas` (nuevo) |
| Diario, hojas e interfaz (apartados 3 y 4) | `interfaz` (nuevo, después de `guardado-menu`, que hace los menús) |

## 6. Imágenes nuevas (se añaden a `IMAGENES.md`)

| Id | Qué | Prioridad |
|---|---|---|
| `ventana_<hora>` | Las 5 horas desde la ventana (fondo) | 1 |
| `ventana_niebla_<0-4>`, `ventana_tiempo_*`, `ventana_porche_*`, `ventana_cristal_*`, `ventana_claro_*`, `ventana_figura*`, `ventana_sabado_*` | Capas con transparencia | 1 las de niebla, porche y figura; 2 el resto |
| `calendario` | El calendario de noviembre de 1987 | 1 |
| `tele_<canal>_<programa>`, `tele_carta`, `tele_nieve`, `tele_fin`, `tele_apagada` | Unas 16 | 1 telediarios, carta, nieve y apagada; 2 el resto |
| `espejo_<tramo>` | 3 tramos de ánimo | 2 |
| `diario_tapa`, `diario_hoja`, `papel_*` | Texturas del diario y de los papeles | 1 |

## 7. Sonidos nuevos

Picaporte y bisagra de la cabaña, cerrojo, peldaños metálicos de la torre, trampilla, muelle de cama, despertador de
cuerda, llave en cerradura vieja, escalones de piedra, cerilla, ruleta de la tele, ruido de tubo, tono de carta de
ajuste, himno instrumental sin letra (o una pieza propia que lo recuerde, sin copiar), papel al pasar página, lápiz.
