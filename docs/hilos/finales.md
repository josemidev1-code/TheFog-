# THE FOG — Hilo de finales y muertes

Rama `claude/finales-muertes` · 1/12/2026. Este documento se genera junto con los datos: el guion de los finales es el
mismo texto que hay en `Assets/Resources/Finales/finales.json`, y la tabla de muertes, el de
`Assets/Resources/Muertes/muertes.json`. Si se retoca un texto, hay que retocarlo en el JSON (manda el JSON).

Lo que depende del canon propuesto (pendiente de aprobar por Josemi) va marcado como *propuesta*. Todo lo que hay aquí
es **propuesta de diseño** salvo lo que el encargo daba por decidido (16, 18, 10, los cinco desenlaces, las variantes y los
nombres, corregidos después por el equipo: C es «Los que se van» y C12 es «Cojeando monte arriba»).

**Índice:** 1. Principios · 2. Cómo se elige el final (banderas) · 3. Los 20 finales · 4. Finales de perdición y escena
del umbral · 5. Tarjetas de epílogo · 6. La última cinta del abuelo · 7. Pantallas de muerte · 8. La niebla fuera de
Valdara (nota para una ampliación) · 9. Cómo se prueba, archivos, integración y lo que no está comprobado.

## 1. Principios

**Un final no premia ni castiga: devuelve.** El jugador tiene que reconocer en el último plano algo que hizo: la manta
que pasó por la rendija, la puerta que no abrió, la cámara 03 que miró demasiado, la gasolina que dio. Si no puede decir
«fue por aquello», el final está mal escrito.

**Ninguno es «el bueno».** El que más se le parece (A1, Amanecer) cuesta el nombre del abuelo en la radio. Los finales
felices llevan una sombra y los terribles, un resquicio humano. Por eso cada final del guion tiene apuntadas su
**sombra** y su **resquicio**: si a uno le falta alguna de las dos, se reescribe.

**Cada desenlace cierra un tema y deja una pregunta:**

| Desenlace | Tema | Qué cierra | La pregunta que se lleva el jugador |
|---|---|---|---|
| A · Aire limpio | Herencia | Daniel termina lo que Manuel empezó y no se atrevió a acabar. Limpia el valle con las manos de su abuelo, y se queda también con su culpa. | ¿Se hereda la deuda además de la llave? |
| B · Pueblo cerrado | Culpa | Daniel firma, como Elena en 1979, para que el mal sea menor. La cuarentena es la firma hecha valla. | ¿Qué habrías firmado tú? |
| C · Los que se van | Comunidad | Daniel elige a los suyos. El precio lo pagan otros que no conocen. | ¿A quién le debías la verdad: a los tuyos o al pueblo del otro lado de la sierra? |
| D · Turno de noche | Sacrificio | Nadie toma la torre y Daniel se queda: lo que quería el abuelo sin decírselo. También es el desenlace de no decidir. | ¿Quién vigila al que se queda vigilando? |
| E · Ceniza | Impunidad | La purga falla y la palabra vuelve a ser «grisú». Saber no ha servido de nada. | ¿Para qué sirve saber, si la palabra que queda escrita es otra? |

**Las variantes no son adornos.** Sano o infectado decide si Daniel puede seguir siendo testigo o pasa a ser la prueba.
Que la verdad salga o se entierre decide si el pueblo sabe lo que le pasó. Las cuatro combinaciones de cada desenlace
cambian la escena entera, no una línea.

**Ecos.** Cada final devuelve imágenes de la primera noche: el generador (los tres tirones, el zumbido como seguridad y su
falta como amenaza), los dos golpes, la manta, la cámara 03 (alguien quieto cargando el peso en una pierna), la voz de la
emisora («mantenga la corriente… no interrumpan») y la llave del abuelo. Varios finales le dan la vuelta a un eco:
en D16 la voz de la emisora es Daniel; en C10 los dos golpes son los de Valdara en la puerta de otros; en P4 lo que pesa
es que el generador esté apagado con el depósito lleno.

**Estética del listón.** Los planos son fijos o casi. La niebla es sucia, se pega al suelo y se mueve contra el viento. El
sonido base es el silencio y el zumbido del generador. Los infectados no corren: están quietos, tararean, se van al
monte. Nada de sustos. Lo humano casi bien: las sillas del bar mirando a la puerta, una caja de comida que nadie recoge
hasta que se aleja quien la deja. Nada de vehículos: todo pasa a pie, en el monte, en la torre, en el cuartel, en la
mina y en Valdara.

**Voz.** La última frase de cada final la dice alguien con su voz: Daniel, seco e irónico consigo mismo; Fred, frases
cortas de minero; Elena contesta con preguntas; Salcedo dice «cambio» y se le escapa el tú; Varela usa eufemismos y no
levanta la voz; la voz de Vértice habla en protocolo. Todas las frases se han pasado por la prueba de leerlas en voz alta.

## 2. Cómo se elige el final

`SelectorFinal.Elegir(CargaDatos.Finales, ServicioPartida.Cumple, nombreVecino)` (en `Assets/Scripts/Muerte/DatosFinales.cs`)
recorre los desenlaces por **prioridad**: A (1), E (2), B (3), C (4), D (5). Gana el primero que tiene alguna línea de
condiciones cumplida. Dentro del desenlace, gana la primera variante que cumple; la última no tiene condiciones.

Variantes (iguales en los cinco desenlaces):

| Variante | Condiciones |
|---|---|
| 1 · sano, la verdad sale | `!bandera:daniel_infectado` · `bandera:verdad_sale` · `medida:verdad>=4` |
| 2 · sano, la verdad se entierra | `!bandera:daniel_infectado` |
| 3 · infectado, la verdad sale | `bandera:verdad_sale` · `medida:verdad>=4` |
| 4 · infectado, la verdad se entierra | *(ninguna)* |

Contar la verdad (bandera `verdad_sale`) sin saber lo suficiente (`verdad < 4`) cuenta como enterrarla: Daniel habló y
nadie le creyó. Así también se puede rastrear.

**La purga solo sale bien (A) si el jugador ha puesto las tres cosas que pide la cinta del abuelo**: verdad ≥ 6, el
cuaderno en manos de Daniel o de Elena, y otra persona viva para las dos llaves (Elena, o Fred si no ha muerto ni se ha ido
al monte). Si se intenta sin alguna, es E, y el primer plano de E dice qué faltó.

**D no necesita bandera**: si llega el final sin `final_purga`, `final_cuarentena` ni `final_se_van`, la torre sigue
siendo de Daniel. No decidir también es una decisión.

**Banderas que lee este hilo y que tiene que poner el motor** (las que ya existían están marcadas con ✓):

| Bandera | Qué significa |
|---|---|
| `final_purga` · `final_cuarentena` · `final_se_van` | La decisión de la última noche (purga de Manuel · entregar la torre · cortar la torre y sacar al pueblo por el monte). |
| `torre_vertice` · `torre_gobierno` | En B, a quién se entregó la torre. |
| `daniel_infectado` · `daniel_etapa4` · `fiebre` | Estado de Daniel (exposición ≠ infección). |
| `verdad_sale` | Daniel entrega el cuaderno, declara o lo cuenta por la emisora. |
| `cuaderno_daniel` · `cuaderno_elena` | Quién tiene el cuaderno del abuelo. |
| `sotano_abierto` · `cinta_abuelo_oida` | Lo que Daniel ha encontrado en casa del abuelo. |
| `elena_muerta` · `elena_infectada` | Elena. |
| `fred_muerto` · `fred_infectado` · `fred_se_fue` | Fred (vivo y sano = ninguna). |
| ✓ `fred_dentro` · `fred_manta` · `fred_rechazado` · `fred_silencio` · `fred_encargo` · `fred_dijo_nombre` · `fred_sabe_sotano` · `fred_conto_barrera` | La noche de Fred en el porche y lo que salió de ella. |
| `julian_encontrado` | Alguien encontró a Julián. |
| `salcedo_muerto` | Salcedo. |
| `vecino_dentro` · `vecino_rechazado` · `vecino_infectado` | El vecino de la puerta (el motor da su nombre para `{vecino}`). |
| `abrio_etapa3_senales_claras` · `puerta_abierta_tras_aviso` | Para P3. |
| `daniel_solo` · `solo_en_torre` · `nadie_dentro_dos_noches` · `muerte_por_daniel_hoy` · `umbral_visto_hoy` · `umbral_apagar` · `umbral_sin_contestar` · `umbral_hablo` · `voz_callada` | Para la escena del umbral (P4). |

Medidas que se usan: `verdad`, `exposicion`, `fred`, `elena`, `pueblo`, `lealtad_vertice` y la nueva **`animo`** (escala
supuesta de 0 a 8, como `verdad`; si el motor usa otra, hay que ajustar `medida:animo<=1`).


## 3. Los 20 finales

### A · Aire limpio — Herencia

**Pregunta que se lleva el jugador:** ¿Se hereda la deuda además de la llave?

La purga de Manuel sale bien: el tiro invertido de los extractores y el aire caliente de la caldera de la galería 2 barren las galerías viejas durante una noche entera. La niebla se retira. Para que salga bien hacen falta tres cosas, y las tres las ha puesto el jugador: saber lo bastante (verdad ≥ 6), el cuaderno del abuelo en manos de Daniel o de Elena (la válvula buena está en la página cuarenta) y otra persona viva para las dos llaves a la vez (Elena o Fred). El precio: lo que había dentro de las galerías también se quema, y el apellido de Daniel queda unido para siempre a los extractores.

- **Prioridad de evaluación:** 1
- **Condiciones del desenlace (basta una línea):**
  - `bandera:final_purga` · `medida:verdad>=6` · `bandera:cuaderno_daniel` · `!bandera:elena_muerta`
  - `bandera:final_purga` · `medida:verdad>=6` · `bandera:cuaderno_daniel` · `!bandera:fred_muerto` · `!bandera:fred_se_fue`
  - `bandera:final_purga` · `medida:verdad>=6` · `bandera:cuaderno_elena` · `!bandera:elena_muerta`

#### A1 «Amanecer»

*Daniel sano · la verdad sale.* La niebla se va, la verdad sale y el nombre del abuelo sale con ella.

- **Condiciones de la variante:** `!bandera:daniel_infectado` · `bandera:verdad_sale` · `medida:verdad>=4`
- **Sombra:** La verdad no distingue: en la radio, entre los responsables, está Manuel. Daniel salva el valle y entierra la memoria de su abuelo con el mismo gesto.
- **Resquicio:** Fred devuelve la manta. Alguien da la vuelta a las sillas del bar.
- **Ecos:** el generador, los dos golpes, la manta, la cámara 03, la llave del abuelo

| # | Se ve | Se oye |
|---|---|---|
| 1 | Cabina de la torre, amanecer del martes 17. El monitor en la cámara 03: la pista de la mina sin niebla. Se ve el firme, las roderas, una bota sola en la cuneta. | Los extractores bajan de vueltas hasta pararse. El generador sigue. |
| 2 | Desde la pasarela, el valle. La niebla se escurre hacia la boca de la mina como agua por un sumidero. En las tejas de Valdara queda un polvo gris, fino. | Un mirlo. Luego otro. En cinco días no había cantado nada. |
| 3 | Plaza de Valdara. El dueño del bar da la vuelta a las sillas, una por una. Ya no miran a la puerta. | La campana de las ocho, con retraso. |
| 4 | Dispensario. Elena en su mesa, el certificado de 1979 al lado de un folio en blanco. Escribe despacio. (Si Elena ha muerto: el folio en blanco y su pluma sin capuchón, secándose.) | Radio Nacional: «…la empresa Vértice Prospecciones… el Gobierno Civil… entre los responsables figura un capataz ya fallecido, Manuel…». El nombre del abuelo, bien pronunciado. |
| 5 | Porche del cuartel. La manta doblada en el banco. (Si Fred vive: Fred sentado al lado, con un Ducados sin encender entre los dedos.) | Dos golpes en la madera. Es Fred, sacudiéndose el barro de la bota contra el escalón. (Si no: el viento mueve la contraventana, dos veces.) |
| 6 | Interior del cuartel. Daniel cuelga la llave del abuelo en el clavo de la puerta, al lado de la suya. | El despertador de cuerda. |
| 7 | El generador. La mano de Daniel en el interruptor. Lo apaga. Plano fijo: a lo lejos la luz de la torre se apaga y no pasa nada. | Silencio. Un silencio limpio, que no es de nadie. |

**Última frase** (Daniel): «Lo he apagado yo. Me quedo un rato con la mano encima, por si acaso.»

**Diario** (`final_A1`) · *Martes, 17 de noviembre*

> Han venido del Gobierno Civil con carpetas. Les he dado el cuaderno del abuelo entero, también las páginas donde firma él.
>
> En el bar me miran como se mira a alguien que se parece a otro. Ahora ya saben a quién.
>
> Hoy he apagado el generador. He dormido con la luz encendida.

#### A2 «El precio del silencio»

*Daniel sano · la verdad se entierra.* El aire queda limpio y la palabra sigue siendo grisú. Vértice da las gracias.

- **Condiciones de la variante:** `!bandera:daniel_infectado`
- **Sombra:** Valdara respira y no sabe por qué. Los muertos de 1979 y los de esta semana siguen siendo del grisú. Daniel cobra cinco años de contrato por callar.
- **Resquicio:** Daniel guarda una página del cuaderno en la cartera. No sabe para quién.
- **Ecos:** el generador, la cámara 03, la voz de la emisora

| # | Se ve | Se oye |
|---|---|---|
| 1 | Amanecer. Cámara 03: la pista limpia. Una cuadrilla de Vértice baja a pie por la pista, con las linternas encendidas en pleno día. | Los extractores se paran. |
| 2 | Mesa de la cabina: un sobre con membrete de Vértice, abierto. Dentro, un contrato renovado por cinco años y una nota a máquina: «Gracias por su discreción en la incidencia.» | La emisora, limpia por primera vez, con una voz que sí da indicativo: «Puesto Tres, conforme. Buen trabajo.» |
| 3 | El cuartel. Daniel junto a la estufa con el cuaderno del abuelo en las rodillas. Arranca la página de las firmas. La acerca a la estufa. No la quema: la dobla y la mete en la cartera, con la foto de Sofía. | La leña. |
| 4 | Iglesia de Valdara. Funeral por los muertos «del grisú». Cinco esquelas nuevas en la puerta. | El cura lee los nombres. Al fondo, una silla que se arrastra: alguien se va antes del último. |
| 5 | El dispensario cerrado. En la puerta, una nota con la letra de Elena: «Vuelvo enseguida.» El papel ya está amarillo de humedad. | Una persiana mal cerrada, golpeando. |
| 6 | Noche. Daniel en la torre. La cámara 03, vacía. La mira igual, mucho rato. | El generador. El aire limpio no hace ningún ruido. |

**Última frase** (Varela (en la nota)): «Su abuelo habría hecho lo mismo.»

**Diario** (`final_A2`) · *Domingo, 22 de noviembre*

> Funeral por los del grisú. Cinco nombres.
>
> Fred se fue antes de que acabara. Yo me quedé hasta el final, para que me vieran.
>
> Vértice me renueva cinco años. He guardado una página del cuaderno en la cartera. No sé si es para un juez o para no olvidarme de lo que he hecho.

#### A3 «Lo que respiré»

*Daniel infectado · la verdad sale.* La mina queda limpia. Daniel no. Él es la prueba que se enseña en el juzgado.

- **Condiciones de la variante:** `bandera:verdad_sale` · `medida:verdad>=4`
- **Sombra:** La verdad se sostiene sobre su pierna: tiene que enseñarla delante de todos. Es el último caso de algo que ya no existe.
- **Resquicio:** Alguien echa leña a su estufa toda la noche sin que nadie se lo pida.
- **Ecos:** el generador, los dos golpes, la manta, la cámara 03, la voz de la emisora

| # | Se ve | Se oye |
|---|---|---|
| 1 | Amanecer, cámara 03: la pista limpia. Daniel se levanta de la silla y la pierna no le responde. Se agarra a la mesa. | Los extractores se paran. Cruje la silla. |
| 2 | Dispensario. Daniel en la camilla, con la pernera remangada. Bajo la piel de la pantorrilla, algo como raíces finas y grises. Elena le acerca la estufa de butano. (Si Elena ha muerto: un médico de la Comisión, con guantes.) | El butano. «¿Desde cuándo?» Daniel no contesta. |
| 3 | Pasillo del juzgado de la cabeza de partido. Daniel en un banco, con muleta, el cuaderno del abuelo en una bolsa de ultramarinos. | Una máquina de escribir detrás de una puerta. |
| 4 | La sala. Daniel se remanga la pernera delante del juez. Nadie dice nada. El secretario deja de escribir. | Un fluorescente que zumba y parpadea. |
| 5 | El cuartel de noche. Daniel duerme sentado junto a la estufa, con todas las luces encendidas y la manta sobre las piernas. (Si Fred vive: Fred, en la otra silla, echa un tronco.) | Dos golpes: un tronco que cae en la estufa, y otro. |
| 6 | La radio del cuartel. Daniel la apaga antes de que hable nadie. | Medio segundo de estática con algo parecido a una voz: «…mantenga…». Corte. |

**Última frase** (Daniel): «El aire ya está limpio. Lo que queda de aquello lo llevo yo, en la pierna.»

**Diario** (`final_A3`) · *Viernes, 4 de diciembre*

> Declaré. Me hicieron enseñar la pierna. El juez apartó la vista y luego volvió a mirar, como en el bar.
>
> Dicen que el calor lo para. Duermo junto a la estufa con todas las luces.
>
> No he vuelto a soñar con la mina. Sueño que oigo el generador y que estoy fuera, en la niebla, sin ninguna prisa por entrar.

#### A4 «El último del turno»

*Daniel infectado · la verdad se entierra.* El valle queda limpio y nadie sabe que lo último que queda de la niebla es Daniel.

- **Condiciones de la variante:** *(ninguna: es la de reserva)*
- **Sombra:** Daniel calla para que no le miren la pierna, y al callar entierra también la verdad. Es el último del turno de noche, y lo sabe.
- **Resquicio:** Antes de irse deja el cuaderno donde alguien lo pueda encontrar, con la llave encima.
- **Ecos:** el generador, la cámara 03, la llave del abuelo

| # | Se ve | Se oye |
|---|---|---|
| 1 | Amanecer. Cámara 03: la pista limpia. Daniel, de pie delante del monitor, pasa el peso de una pierna a la otra. | Los extractores se paran. |
| 2 | El cuartel. Daniel se venda la pantorrilla. Con el pantalón encima no se nota nada. Se pone las botas. | Por el walkie, la radio del bar: un partido. La vida de siempre. |
| 3 | Valdara de día, sin niebla. Daniel baja por la calle Mayor; cojea poco. Una vieja le mira la pierna y luego la cara. | La campana. Un perro suelto, por fin. |
| 4 | El sótano del abuelo. Daniel mete el cuaderno en una lata de galletas y la entierra en la carbonera. Encima, la llave del abuelo. | La pala en el carbón. |
| 5 | Noche en la torre. La cámara 03, vacía y sin niebla. Daniel la mira. Se levanta. Sale. | El generador. La puerta de la cabina, que se cierra sola. |
| 6 | Cámara 03, plano fijo del monitor: una figura cruza la pista cargando el peso en una pierna. Se para. Mira hacia la cámara. No se le ve la cara. | Nada. Ni siquiera el viento. |

**Última frase** (Daniel): «Ya está todo limpio. Solo voy a mirar.»

**Diario** (`final_A4`) · *Jueves, 19 de noviembre*

> Nadie sabe lo de la pierna. Que siga así.
>
> El aire está limpio. En el pueblo vuelven a tender la ropa, y se seca.
>
> He guardado el cuaderno donde el abuelo guardaba lo que no quería tirar. Si alguien lo encuentra, que lo lea entero.
>
> Esta noche la cámara tres está vacía por primera vez. Me da pena. Es una tontería.

### B · Pueblo cerrado — Culpa

**Pregunta que se lleva el jugador:** ¿Qué habrías firmado tú?

Daniel entrega la torre: a Vértice (bandera torre_vertice) o al Gobierno (torre_gobierno). Los extractores siguen y Valdara queda cerrada en cuarentena. Nadie se va y nadie se salva del todo. Daniel hace lo mismo que Elena en 1979: firma lo que le ponen delante para que el mal sea menor. Si la verdad sale, la cuarentena es oficial y tiene valla; si se entierra, se llama «riesgo geológico» y tiene toque de queda.

- **Prioridad de evaluación:** 3
- **Condiciones del desenlace (basta una línea):**
  - `bandera:final_cuarentena`

#### B5 «Cuarentena»

*Daniel sano · la verdad sale.* La verdad es oficial y lo único que cambia es que ahora la valla tiene un cartel.

- **Condiciones de la variante:** `!bandera:daniel_infectado` · `bandera:verdad_sale` · `medida:verdad>=4`
- **Sombra:** Contarlo todo no ha abierto ninguna puerta: ha puesto una valla, y Daniel vive del lado bueno.
- **Resquicio:** Salcedo, desde dentro, sigue llamándole por la emisora.
- **Ecos:** el generador, los dos golpes, la manta, la cámara 03, la voz de la emisora

| # | Se ve | Se oye |
|---|---|---|
| 1 | La entrada de Valdara, en el camino del monte. Una valla de obra nueva y un cartel del Gobierno Civil: «ZONA DE CUARENTENA SANITARIA». Detrás, la niebla quieta. | Un generador de obra, nuevo, que suena distinto. Por debajo, los extractores. |
| 2 | La torre. Dos técnicos con bata. Daniel les enseña el generador; uno apunta en una libreta. A Daniel le cuesta reconocer su propia voz. | Daniel: «Lo primero es el generador. Antes que avisar a nadie.» |
| 3 | Cámara 03, girada hacia el pueblo: la plaza, una fila con cartillas de racionamiento. Todos con mascarilla de papel. | Megafonía: «Por orden alfabético, por favor.» |
| 4 | El bar de Villar, fuera de la valla. En la barra, el periódico: «Vértice, procesada.» Foto de Varela saliendo del juzgado, educado, sin esposas. | Una cucharilla en un vaso de café. |
| 5 | La valla de noche. Al otro lado, alguien con una manta sobre los hombros mira hacia aquí. No se distingue quién es. | Dos golpes en la chapa. Luego nada. |
| 6 | Daniel apoya la mano en la chapa, del lado de fuera. La quita. Se va. | Los extractores. |

**Última frase** (Cabo Salcedo (por la emisora, desde dentro)): «Aquí dentro, recibido. ¿Qué tal se está ahí fuera, Daniel? Cambio.»
- si `bandera:salcedo_muerto` → Una voz de mujer (por la emisora, desde dentro): «Aquí dentro, recibido. El cabo ya no contesta. ¿Sigue usted ahí fuera?»

**Diario** (`final_B5`) · *Lunes, 30 de noviembre*

> Ya es oficial. Lo dicen en la tele con las mismas palabras que el cuaderno del abuelo, pero mejor escritas.
>
> Han puesto una valla. Yo vivo del lado de fuera y me pagan por explicar el generador.
>
> Esta tarde alguien ha llamado dos veces a la chapa desde dentro. He hecho como que no lo oía, igual que la primera noche.
>
> Lo de la verdad era esto. Esperaba otra cosa.

#### B6 «Valdara duerme»

*Daniel sano · la verdad se entierra.* Vértice manda, el pueblo obedece a la sirena de las diez y nadie pregunta.

- **Condiciones de la variante:** `!bandera:daniel_infectado`
- **Sombra:** Daniel lleva un mono con su nombre bordado y firma «sin incidencias». Es exactamente lo que el abuelo hizo en 1979.
- **Resquicio:** Una caja de comida en cada escalón, todas las semanas. Alguien llama dos veces para avisar.
- **Ecos:** los dos golpes, la voz de la emisora, la cámara 03

| # | Se ve | Se oye |
|---|---|---|
| 1 | Valdara a las diez de la noche. Todas las ventanas se apagan a la vez. | Una sirena corta de Vértice. Después, los extractores. |
| 2 | Un técnico de Vértice reparte bombonas y comida casa por casa con una carretilla. Deja la caja en el escalón y llama dos veces. | Dos golpes. La puerta no se abre hasta que la carretilla se ha alejado. |
| 3 | La torre. Daniel con un mono de Vértice nuevo y su nombre bordado. Firma el parte: «Sin incidencias.» | La voz de la emisora, con nombre de turno ahora: «Puesto Tres, ¿mantiene la corriente?» Daniel: «Mantengo.» |
| 4 | El dispensario: un médico de Vértice. La bata de Elena sigue colgada en el perchero. | Alguien tose detrás de una cortina. |
| 5 | Cámara 03: cuadrillas de Vértice suben a la mina de noche, con las linternas apagadas. | Pasos que la niebla deja sordos. |
| 6 | El cuartel. Daniel no puede dormir. Enciende la tele, que solo da nieve, y se acuesta con ella puesta, como la primera noche. | La nieve de la tele. Fundido. |

**Última frase** (Varela (en la torre, sin sentarse)): «Valdara está mejor que nunca, Daniel. Duerme del tirón.»

**Diario** (`final_B6`) · *Miércoles, 25 de noviembre*

> Riesgo geológico. Eso pone en los carteles. La gente ya lo dice sin pensar, como decían grisú.
>
> Me han dado un mono con mi nombre bordado.
>
> Elena se fue un martes con los de la empresa, con dos maletas. No se despidió.
>
> Hago lo que hacía el guarda viejo: no pregunto. Duermo con la tele encendida. Así no oigo si llaman.

#### B7 «Desde dentro»

*Daniel infectado · la verdad sale.* La verdad sale gracias a Daniel, y Daniel la ve salir desde una cama numerada.

- **Condiciones de la variante:** `bandera:verdad_sale` · `medida:verdad>=4`
- **Sombra:** Su testimonio fue decisivo. Ahora es el número 31 del pabellón B y otro vigila su torre.
- **Resquicio:** Cuando la luz de la torre parpadea, el pabellón entero aguanta la respiración a la vez. Nadie está solo en eso.
- **Ecos:** el generador, la cámara 03

| # | Se ve | Se oye |
|---|---|---|
| 1 | El pabellón de cuarentena: las escuelas de Valdara con camas en fila y estufas. Daniel en una de ellas, con una pulsera de papel: 31. | Toses. Un transistor. |
| 2 | Por la ventana del pabellón, al fondo, en el monte, la luz de la torre. | El transistor: «…el testimonio del vigilante del Puesto Tres fue decisivo…» |
| 3 | Una enfermera con mascarilla le trae una carta del juzgado. Daniel firma sin leerla. | El bolígrafo. |
| 4 | El patio, la valla. Al otro lado, alguien con la mano levantada (Elena si vive; si no, Salcedo; si no, nadie). Daniel no se acerca. | El viento. |
| 5 | Noche. Daniel mira la luz de la torre. Se apaga un segundo. Vuelve. | Daniel contiene la respiración. En las otras camas, los demás se incorporan. |
| 6 | La luz sigue encendida. Todos se vuelven a tumbar. | Alguien empieza a tararear, muy bajo. Otro le manda callar. |

**Última frase** (Daniel): «Desde aquí se ve la torre. Cada vez que parpadea, contamos todos a la vez.»

**Diario** (`final_B7`) · *Sin fecha. Pabellón B*

> Me han dejado el diario. Dicen que conté la verdad y que sirvió. Aquí dentro no se nota.
>
> Somos cuarenta y dos. Por las noches miramos la luz de la torre como antes mirábamos la tele.
>
> El de la cama de al lado me pregunta si sé quién está arriba ahora. Le digo que sí, que es buena gente. No lo sé.

#### B8 «Uno más en la niebla»

*Daniel infectado · la verdad se entierra.* Vértice se lleva a Daniel «a que le vean». El camino que cogen sube hacia la mina.

- **Condiciones de la variante:** *(ninguna: es la de reserva)*
- **Sombra:** Nadie sabe nada y nadie sabrá nada. El nuevo vigilante escribe «sin incidencias» mientras Daniel cruza la pista en la fila.
- **Resquicio:** Daniel deja su diario en el cajón para el siguiente, con la primera regla subrayada.
- **Ecos:** el generador, la manta, la cámara 03, la voz de la emisora

| # | Se ve | Se oye |
|---|---|---|
| 1 | El cuartel. Un técnico de Vértice mira la pierna de Daniel con una linterna. Asiente. Apunta algo en una tablilla. | El técnico: «Nada que no se arregle. Le llevamos a que le vean.» |
| 2 | Daniel sale del cuartel con dos técnicos. Uno le echa por los hombros una manta gris de Vértice. | La puerta del cuartel, que nadie cierra. |
| 3 | El cruce del sendero. Los técnicos no cogen la bajada al pueblo: suben por la pista de la mina. Daniel los sigue sin preguntar. | El walkie de uno de ellos: «…mantenga la corriente…», muy tranquilo. |
| 4 | La torre, otra noche. Otro vigilante, joven, con mono de Vértice. Mira la cámara 03. | El generador. |
| 5 | Monitor, cámara 03: figuras en la niebla, en fila, despacio, hacia la mina. La última cojea de la otra pierna. | Un tarareo, lejos, muy bajo. |
| 6 | El vigilante escribe en el parte: «Sin incidencias.» Apaga el flexo. | Silencio. |

**Última frase** (El vigilante nuevo (por la emisora)): «Puesto Tres. Sin incidencias. Cambio.»

**Diario** (`final_B8`) · *Sin fecha*

> Me llevan a que me vean. Dejo el diario en el cajón para el siguiente.
>
> Lo primero es el generador. Antes que avisar a nadie.
>
> Lo primero es el generador.
>
> Lo primero es el generador.

### C · Los que se van — Comunidad

**Pregunta que se lleva el jugador:** ¿A quién le debías la verdad: a los tuyos o al pueblo del otro lado de la sierra?

Daniel baja el seccionador de la torre (los extractores se paran) y saca al pueblo del valle a pie, de noche, por los caminos de pastores del monte, siguiendo los postes del tendido, ya sin corriente, hasta el otro lado de la sierra. La niebla los sigue sin que lo sepan. Salvar a los tuyos es llevarles el mal a otros. Lo que decide la variante es si se lo dicen a quien les abre la puerta.

- **Prioridad de evaluación:** 4
- **Condiciones del desenlace (basta una línea):**
  - `bandera:final_se_van`

#### C9 «Éxodo»

*Daniel sano · la verdad sale.* Valdara cruza la sierra a pie y, antes de entrar en el primer pueblo, dice lo que lleva encima. Y aun así le abren.

- **Condiciones de la variante:** `!bandera:daniel_infectado` · `bandera:verdad_sale` · `medida:verdad>=4`
- **Sombra:** La niebla baja la ladera detrás de ellos. Decir la verdad no la para: el valle de al lado tendrá que vivir como vivía Valdara.
- **Resquicio:** Un pueblo que sabe lo que viene y abre igual. Una niña de allí le da su manta a una vieja de Valdara.
- **Ecos:** el generador, la manta

| # | Se ve | Se oye |
|---|---|---|
| 1 | La torre a oscuras. La mano de Daniel en el seccionador, ya bajado. | El generador se para, por primera vez porque alguien lo ha decidido. Luego los extractores. Un silencio enorme. |
| 2 | La plaza de Valdara a medianoche. Vecinos con fardos, mantas, faroles de carburo, una mula. Daniel extiende el mapa del monte sobre el pilón de la fuente. | Nadie habla. La mula resopla. |
| 3 | La ladera. Una fila de faroles sube en zigzag por el camino de pastores, al lado de los postes del tendido, muertos. | Pasos. Piedras sueltas. Los cables, sin corriente, crujen con el frío. |
| 4 | El collado, al alba. Salcedo se adelanta a la carrera hacia el primer pueblo del otro lado, Villar de Abajo, a avisar. (Si Salcedo ha muerto, baja Daniel.) | «¡Venimos con niebla! ¡Lo traemos encima! ¡Prepárennos la iglesia, pero no nos cierren!» |
| 5 | Desde el collado, mirando atrás: la niebla sube la ladera de Valdara por el mismo camino de pastores, poste a poste, a su paso. | Viento en contra. La niebla no le hace caso. |
| 6 | La iglesia de Villar. Gente de Valdara en mantas por la nave; los de allí reparten sopa con un pañuelo atado a la boca. Una niña de allí le pone su manta a una vieja de Valdara. | Murmullo. Cucharas. |
| 7 | Daniel en la puerta de la iglesia. Entre las casas de Villar empieza la niebla, fina, a la altura de los tobillos. | Un perro atado que deja de ladrar. |

**Última frase** (Una mujer de Villar de Abajo): «Si viene, que venga. Aquí no se le cierra la puerta a nadie.»

**Diario** (`final_C9`) · *Martes, 17 de noviembre. Iglesia de Villar de Abajo*

> Somos trescientos en la iglesia. Les dijimos lo que llevábamos encima antes de entrar en el pueblo, y nos abrieron igual.
>
> Han encendido braseros por todas partes, como si supieran.
>
> Esta noche hay niebla en las calles. Fina, de momento.
>
> La torre está a oscuras desde ayer. Me sigo despertando a las cuatro sin saber por qué.

#### C10 «Lo que llevamos»

*Daniel sano · la verdad se entierra.* Valdara cruza la sierra a pie de noche, siguiendo los postes del tendido. Al amanecer alguien llama con dos golpes a la primera puerta del otro lado. Detrás, bajando la ladera, la niebla.

- **Condiciones de la variante:** `!bandera:daniel_infectado`
- **Sombra:** Han salvado a los suyos y lo pagarán otros que no saben nada. La niebla ha salido de Valdara, y ha salido con ellos.
- **Resquicio:** Un pueblo desconocido abre la puerta a trescientas personas al amanecer sin preguntar. Lo más humano y lo más terrible del juego caben en el mismo plano.
- **Ecos:** el generador, los dos golpes, la manta, la llave del abuelo

| # | Se ve | Se oye |
|---|---|---|
| 1 | La plaza de Valdara a medianoche del lunes 16. Los vecinos salen de las casas con lo que pueden cargar: fardos, una jaula de gallinas, un colchón enrollado a la espalda. Una vieja lleva en brazos la Virgen de la iglesia, envuelta en una manta. Faroles de carburo. | Nadie habla. Alguien cierra su puerta con llave, por costumbre, aunque no va a volver nadie. |
| 2 | Daniel al pie del primer poste del tendido. Mira atrás: la torre, apagada. Tiene en la mano la llave del abuelo. Se la guarda. | El zumbido de siempre no está. Los cables, sin corriente, crujen con el frío. |
| 3 | La ladera. La fila de faroles sube en zigzag por el camino de pastores, poste a poste. Fred (si vive) con la manta sobre los hombros; Elena (si vive) con el maletín; una niña dormida a hombros de alguien que no es su padre. | Una tos. Alguien se tapa la boca con la mano. Nadie se vuelve a mirar. |
| 4 | El collado, de noche. Descansan. Daniel cuenta los faroles: le sale uno más de los que salieron. Los vuelve a contar. Son los que eran. | El viento en los cables muertos, casi una canción. |
| 5 | La bajada por la otra vertiente, al alba. Abajo, Villar de Abajo: tejados de pizarra, humo de chimeneas, un campanario. | Un gallo. Perros que empiezan a ladrar uno detrás de otro. |
| 6 | Las eras, a la entrada de Villar. La fila se para. Nadie quiere ser el primero. Se miran. | Una vieja de Valdara, sin dirigirse a nadie: «Un escape. Diremos que un escape de gas.» Nadie le lleva la contraria. |
| 7 | Daniel se mira las botas: barro gris. Se las limpia en la hierba antes de entrar en el pueblo. Varios hacen lo mismo sin habérselo dicho. | La campana de Villar llama a la primera misa. |
| 8 | Último plano. La primera puerta de Villar, plano fijo desde la calle. Daniel llama. Se enciende un candil detrás del ventanuco. Por encima de los tejados, al fondo, la ladera por la que han bajado: la niebla baja despacio por el mismo camino de pastores, poste a poste. | Dos golpes. Un cerrojo que se descorre. Una voz de mujer: «Pasen, pasen, que hace un frío que pela.» |

**Última frase** (Daniel): «No dijimos nada. Nos abrieron porque hacía frío.»
- variante de escena, si `bandera:fred_muerto`: Plano 3: en la fila hay un hueco donde iría Fred. Daniel lleva su manta doblada bajo el brazo y no se la pone.
- variante de escena, si `bandera:fred_dentro`: Plano 3: Fred camina al lado de Daniel. En la cuesta más dura le pasa la manta por los hombros sin decir nada.
- variante de escena, si `bandera:fred_rechazado`: Plano 3: Fred va el último de la fila, lejos de Daniel. En toda la noche no le mira.
- variante de escena, si *(ninguna: es la de reserva)*: Plano 3: Fred, con la manta sobre los hombros, se para a veces a mirar atrás.

**Diario** (`final_C10`) · *Martes, 17 de noviembre. Villar de Abajo*

> Un escape de gas, les hemos dicho. Lo decimos todos igual, sin habernos puesto de acuerdo.
>
> Nos han repartido por las casas. A mí me ha tocado una cocina con el calendario de la caja de ahorros y una Virgen, como la de la abuela.
>
> La señora me ha preguntado si cojeaba de antes. Le he dicho que no cojeo. Es verdad. Creo que es verdad.
>
> Desde la ventana se ve el monte por el que hemos bajado. Esta mañana se veía entero.

*Notas:* El final más trabajado: es el que mejor abre una ampliación («la niebla ha salido de Valdara»). Dentro del juego no se marca como canon. Villar de Abajo es inventado; no usar un pueblo real. Nada de vehículos: todo a pie, por los caminos de pastores y siguiendo los postes del tendido (eco invertido de las luces del sendero que se encendían poste a poste la primera noche). La Virgen envuelta en una manta y la mentira repetida («un escape de gas») son la herencia del «grisú» de 1979: el pueblo entero hace ahora lo que hizo Elena. Los dos golpes del último plano son los de Fred en la primera noche: ahora son los de Valdara en la puerta de otros.

#### C11 «Paciente cero»

*Daniel infectado · la verdad sale.* Daniel saca al pueblo por el monte, se entrega en el primer cuartel de la Guardia Civil y cuenta la verdad. Los periódicos se quedan con su cara.

- **Condiciones de la variante:** `bandera:verdad_sale` · `medida:verdad>=4`
- **Sombra:** Dijo la verdad entera y la gente se ha quedado con lo más fácil: el vigilante que la trajo. Vértice desaparece detrás de él.
- **Resquicio:** Alguien de Valdara viene cada jueves al hospital con una carpeta que no para de engordar.
- **Ecos:** el generador

| # | Se ve | Se oye |
|---|---|---|
| 1 | La torre a oscuras. Daniel baja el seccionador; le tiembla la pierna. | El generador se para. Los extractores. Silencio. |
| 2 | El cuartel de la Guardia Civil de Villar de Abajo, al amanecer. Daniel llega el primero, embarrado hasta las rodillas, y se remanga la pernera delante de un guardia joven. | El guardia, por teléfono: «Tenemos aquí a uno que dice que lo trae él.» |
| 3 | La portada de un periódico clavada en la puerta del casino de Villar: «EL VIGILANTE DE VALDARA, ¿PACIENTE CERO?» Su foto del carné de la academia. | La radio del casino: la tertulia de la mañana. Alguien se ríe. |
| 4 | El hospital de la capital, una habitación aislada con plásticos. Daniel detrás del plástico. Al otro lado, Elena (si vive) le enseña a un médico los certificados de 1979. (Si no, Salcedo, con el cuaderno del abuelo.) | «¿Y a usted le parece que esto empezó con él?» |
| 5 | El pasillo del hospital de noche. Un reloj de pared marca las cuatro y diecisiete. | Nada. |
| 6 | Daniel en la ventana del hospital: niebla fina en la ciudad, alrededor de las farolas. | Una sirena, muy lejos. |

**Última frase** (Daniel): «Dije la verdad entera. Con lo que se ha quedado la gente es con mi cara.»

**Diario** (`final_C11`) · *Diciembre. Hospital Provincial*

> Me tratan bien. Me miran a través de un plástico.
>
> En los periódicos soy el paciente cero. Varela ha dicho a la prensa que lamenta que un empleado de una subcontrata… No ha terminado la frase en ningún sitio.
>
> Alguien de Valdara viene los jueves con una carpeta. La carpeta engorda. Yo no.

#### C12 «Cojeando monte arriba»

*Daniel infectado · la verdad se entierra.* Daniel guía al pueblo hasta el collado y allí se separa: ellos bajan hacia el otro valle y él sube, solo, hacia las cumbres. Cree que así la niebla le sigue a él.

- **Condiciones de la variante:** *(ninguna: es la de reserva)*
- **Sombra:** No se sabe si se sacrifica o si el monte le llama. Él tampoco lo sabe.
- **Resquicio:** Deja su farol encendido en el último poste, para los que vienen detrás.
- **Ecos:** la manta, la llave del abuelo

| # | Se ve | Se oye |
|---|---|---|
| 1 | La torre a oscuras. Daniel cierra la cabina con la llave del abuelo y la deja puesta en la cerradura. | Silencio. |
| 2 | La ladera de noche. La fila de faroles sube por el camino de pastores. Daniel va el último, cojeando, y se va quedando atrás. | Pasos. Su respiración, más fuerte que la de los demás. |
| 3 | Alguien se para a esperarle: Fred (si vive) o un viejo de Valdara. Le da el brazo un trecho. | «Venga, hombre, que cojeas más que yo.» |
| 4 | El collado. Daniel se baja la pernera para que no se vea. Ve cómo la fila de faroles empieza a bajar hacia el otro valle. | Le llaman desde abajo, una vez. |
| 5 | En el collado, la niebla se divide: una lengua baja detrás de los faroles y otra sube hacia las cumbres. | Viento. |
| 6 | Daniel cuelga su farol encendido en el último poste del tendido y echa a andar monte arriba, solo, metiéndose en la niebla que sube. En la nieve quedan sus huellas, una más marcada que la otra. | Arriba, lejos, alguien tararea. |

**Última frase** (Daniel): «Ellos, para abajo. Yo, monte arriba. A ver a quién sigue.»

**Diario** (`final_C12`) · *Sin fecha. Una majada de pastores*

> He dejado que bajaran sin mí. A Fred le he dicho que me dolía la pierna, y es verdad.
>
> La niebla viene detrás. Mejor a mí que a ellos.
>
> Eso me digo cuando subo. Cuando bajo a por agua, no sé quién va detrás de quién.

*Notas:* La ambigüedad es el final: sacrificio o llamada del monte (la etapa 4 de los infectados es «irse al monte»). El tarareo del último plano no se subraya.

### D · Turno de noche — Sacrificio

**Pregunta que se lleva el jugador:** ¿Quién vigila al que se queda vigilando?

Nadie toma la torre: ni Vértice, ni el Gobierno, ni el pueblo. Daniel se queda de vigilante, como quería el abuelo al pedir la plaza para él. Es también el desenlace de no decidir: si llega la última noche sin final_purga, final_cuarentena ni final_se_van, la torre sigue siendo de Daniel. No hacer nada también es quedarse.

- **Prioridad de evaluación:** 5
- **Condiciones del desenlace (basta una línea):**
  - *(ninguna: es la de reserva)*

#### D13 «Guardián»

*Daniel sano · la verdad sale.* Todo se sabe y aun así alguien tiene que mantener la corriente. Daniel se queda.

- **Condiciones de la variante:** `!bandera:daniel_infectado` · `bandera:verdad_sale` · `medida:verdad>=4`
- **Sombra:** La verdad no apaga los extractores. Daniel ha cambiado su vida por una torre, y el mundo, después de los titulares, se olvida.
- **Resquicio:** Los domingos sube gente del pueblo con tortilla, y alguien contesta a sus buenas noches por la emisora.
- **Ecos:** el generador, la cámara 03, la voz de la emisora

| # | Se ve | Se oye |
|---|---|---|
| 1 | Invierno. La torre con nieve. Un generador nuevo, más grande, con un letrero del Gobierno Civil: «NO DESCONECTAR». | El generador. Por debajo, los extractores. |
| 2 | Una carretilla con bidones sube por el sendero. La empujan dos chavales del pueblo. (Si Salcedo vive, Salcedo va delante, con el walkie.) | La rueda chirría. |
| 3 | La torre. Daniel enseña a uno de los chavales a repostar. El chaval no puede dejar de mirar la cámara 03. | Daniel: «Si la miras mucho, te mira. Mírala lo justo.» |
| 4 | En el corcho, una carta del juzgado: «…Vértice Prospecciones… condena…». Al lado, la foto del abuelo con el casco de minero. | La radio da otra noticia, de otra cosa. |
| 5 | Primavera. El monte verde. La niebla solo queda en el fondo de la galería, como un ojo entornado. Daniel toma café en la pasarela. | Pájaros. El generador. |
| 6 | Noche. Daniel escribe el parte. En el cristal de la cabina se reflejan a la vez la luz de la torre y su cara. | Daniel por la emisora: «Puesto Tres. Mantengo la corriente. Buenas noches, Valdara.» Alguien contesta: «Buenas noches.» |

**Última frase** (Daniel): «Mantengo la corriente. Buenas noches, Valdara.»

**Diario** (`final_D13`) · *Domingo, 6 de marzo de 1988*

> Ya se sabe todo. Salió en los periódicos de Madrid y luego se olvidaron, como es normal. Lo de debajo no se olvida.
>
> Alguien tiene que quedarse. El abuelo lo sabía cuando pidió la plaza para mí. Me fastidia que tuviera razón.
>
> Los domingos sube gente con tortilla. Se quedan un rato y miran la cámara tres, por si acaso.

#### D14 «Como el abuelo»

*Daniel sano · la verdad se entierra.* Daniel se queda, calla y baja al sótano todas las noches. Graba una cinta. Deja en blanco el nombre del siguiente.

- **Condiciones de la variante:** `!bandera:daniel_infectado`
- **Sombra:** Daniel se convierte exactamente en lo que no entendía de su abuelo. El silencio pasa a la siguiente generación con instrucciones.
- **Resquicio:** Por lo menos esta vez el que venga sabrá lo que sujeta: la cinta empieza explicándose.
- **Ecos:** el generador, la cámara 03, la llave del abuelo

| # | Se ve | Se oye |
|---|---|---|
| 1 | El sótano del abuelo, ordenado de otra manera. Daniel lleva la bata del abuelo. La bombilla de cien vatios. El fragmento, en un frasco. | El zumbido de la bombilla. |
| 2 | Daniel firma un parte para Vértice: «Sin incidencias.» Lo mete en el sobre de siempre. | Lame el sobre. |
| 3 | El bar de Valdara. Daniel entra y las conversaciones bajan un poco. El dueño le pone un café sin preguntar y le mira como se mira a alguien que se parece a otro. | La tragaperras. |
| 4 | La torre de noche. Daniel no mira la cámara 03. Ya sabe lo que hay. | El generador. |
| 5 | El sótano. Una grabadora. Daniel mete una cinta TDK de 60 y pulsa REC. | Daniel carraspea, igual que carraspeaba el abuelo. |
| 6 | En el escritorio, una instancia a máquina: «Solicito que la plaza de vigilante, a mi baja, se adjudique a…». El nombre, en blanco. | La máquina de escribir se para. |

**Última frase** (Daniel (en la cinta)): «Si estás oyendo esto, es que has entrado en casa. Bien. Ya era hora.»

**Diario** (`final_D14`) · *Sábado, 30 de enero de 1988*

> He bajado al sótano todas las noches de esta semana. Entiendo cosas.
>
> No se las cuento a nadie. Si las cuento se acaba la torre, y si se acaba la torre se acaba el valle. El abuelo hizo la misma cuenta.
>
> La pierna no me duele. Lo apunto todos los días, por si un día dejo de apuntarlo.

*Notas:* La última frase repite palabra por palabra el principio de la cinta del abuelo; justo después suena la cinta del abuelo (la versión que toque). Dos voces, la misma frase.

#### D15 «La torre respira»

*Daniel infectado · la verdad sale.* Daniel se queda porque nota la niebla en la pierna antes que los aparatos. Lo saben todos. Respira al ritmo de los extractores.

- **Condiciones de la variante:** `bandera:verdad_sale` · `medida:verdad>=4`
- **Sombra:** Lo han dejado quedarse porque es útil, como a un canario de mina. Cada vez escribe menos.
- **Resquicio:** Fred sube un termo, llama dos veces y se va sin entrar, todos los días.
- **Ecos:** el generador, los dos golpes, la manta, la cámara 03

| # | Se ve | Se oye |
|---|---|---|
| 1 | Invierno. Cartel del Gobierno Civil y cinta de balizar en el sendero: «PERSONAL AUTORIZADO». | Los extractores, a un ritmo lento. |
| 2 | La cabina llena de estufas eléctricas, todas al rojo. Daniel envuelto en mantas junto al monitor, con la pierna vendada sobre un taburete. | Las resistencias de las estufas. |
| 3 | Un médico de la Comisión, de traje, toma notas. Daniel le contesta sin mirarle; mira la cámara 03. | Médico: «¿Y todavía nota usted cuándo va a subir?» Daniel: «Antes que ustedes.» |
| 4 | Monitor: la niebla de la pista sube y baja despacio. | Daniel respira. Los extractores giran. Van al mismo ritmo. |
| 5 | Fred (si vive) sube con un termo, lo deja en la puerta, llama dos veces y se va sin entrar. (Si no: el termo ya está ahí, y nadie sabe quién lo sube.) | Dos golpes. |
| 6 | Exterior de la torre, de noche, con la luz encendida. La niebla rodea la torre y se retira; la rodea y se retira. | Una respiración. Ya no se sabe de quién. |

**Última frase** (Daniel): «El abuelo decía que la mina respiraba. Ahora respiramos los dos.»

**Diario** (`final_D15`) · *Febrero*

> Me han dejado quedarme porque sé cuándo va a subir antes que sus aparatos. Lo noto en la pierna. Lo han escrito todo, con mi nombre.
>
> Yo ya no escribo tanto. Me cuesta acabar las frases, porque me distrae el ruido de abajo. No es un ruido malo. Es como cuando de crío el abuelo me subía al monte y

#### D16 «Mantenga la corriente»

*Daniel infectado · la verdad se entierra.* Meses después, otro vigilante arranca el generador y oye por la emisora una voz cansada: «mantenga la corriente». Es Daniel.

- **Condiciones de la variante:** *(ninguna: es la de reserva)*
- **Sombra:** La voz que asustó a Daniel la primera noche era alguien como él. Ahora él es esa voz.
- **Resquicio:** La voz no amenaza: avisa. Repite lo único que sabe que salva: lo primero es el generador.
- **Ecos:** el generador, la cámara 03, la voz de la emisora, la llave del abuelo

| # | Se ve | Se oye |
|---|---|---|
| 1 | Meses después. Primavera fría. La torre, oxidada por la lluvia. Un vigilante nuevo, de veinte años, con el mono de una contrata, sube por el sendero con una mochila. | Pájaros que se callan a su paso. |
| 2 | El generador seco. El vigilante echa gasolina del bidón. Tira del arranque: nada; tose y se cala; arranca al tercer tirón. | Los tres tirones, exactamente como la primera noche. |
| 3 | Las luces del sendero se encienden una detrás de otra hasta la torre. | El zumbido. Debajo, algo más grave. |
| 4 | La cabina. En la mesa, el diario de Daniel, cerrado, con polvo. La llave del abuelo encima. El vigilante no lo abre. | La emisora se enciende sola al volver la corriente. |
| 5 | El monitor, cámara 03: la pista vacía, con niebla fina. | La emisora: estática. |
| 6 | El vigilante coge el micrófono. Primer plano de la rejilla del altavoz. | Una voz cansada, sin indicativo: «…mantenga la corriente… no interrumpan…». Una pausa. «…lo primero es el generador.» |
| 7 | El vigilante mira la cámara 03. Hay alguien quieto en la pista, cargando el peso en una pierna. | El generador. |

**Última frase** (Daniel (la voz de la emisora)): «…mantenga la corriente… lo primero es el generador.»

**Diario** (`final_D16`) · *Sin fecha (la encuentra el vigilante nuevo)*

> No sé qué día es. Ya no bajo al pueblo. Suben ellos, de noche, y se quedan en el sendero mirando las luces.
>
> Les hablo por la emisora para que no se acerquen. Les digo lo que me dijeron a mí. Funciona.
>
> Si alguien lee esto: lo primero es el generador. Antes que avisar a nadie.

### E · Ceniza — Impunidad

**Pregunta que se lleva el jugador:** ¿Para qué sirve saber, si la palabra que queda escrita es otra?

La purga se intenta (final_purga) y falla porque falta algo de lo que pide A: saber más, el cuaderno o la otra mano para las dos llaves. Un fogonazo en la galería, humo, muertos, y la versión oficial vuelve a ser «grisú». Es la familia de la muerte de todo el pueblo: E19 y E20 la contienen. La causa exacta la piensa Daniel en el primer plano, para que el jugador sepa qué faltó.

- **Prioridad de evaluación:** 2
- **Condiciones del desenlace (basta una línea):**
  - `bandera:final_purga`
- **Por qué ha salido así** (lo piensa Daniel en el primer plano; gana la primera que cumple):
  - `!bandera:cuaderno_daniel` · `!bandera:cuaderno_elena` → «Era la otra válvula. Lo ponía en el cuaderno, y el cuaderno no lo tenía yo.»
  - `medida:verdad<=5` → «Sabía lo bastante para bajar. No lo bastante para entender lo que estaba abriendo.»
  - *(ninguna: es la de reserva)* → «Hacían falta dos manos en las dos llaves a la vez. No quedaba nadie para la otra.»

#### E17 «Testigo»

*Daniel sano · la verdad sale.* Daniel lo cuenta todo en el juzgado. Lo apuntan todo. La sentencia dice grisú.

- **Condiciones de la variante:** `!bandera:daniel_infectado` · `bandera:verdad_sale` · `medida:verdad>=4`
- **Sombra:** Peor que no ser creído: ser creído y que dé igual. Varela le da la mano.
- **Resquicio:** En la plaza, Daniel escribe GALERÍA 7 en la ceniza de un banco. Alguien lo leerá antes de que lo borre el aire.
- **Ecos:** el generador, los dos golpes

| # | Se ve | Se oye |
|---|---|---|
| 1 | Noche, la boca de la galería 2. Un fogonazo naranja dentro de la niebla; luego humo negro saliendo por la bocamina. | Un golpe sordo bajo tierra. Los extractores se paran de golpe. |
| 2 | Amanecer gris. Cae ceniza fina sobre Valdara como nieve sucia. La gente en la plaza, con la mano abierta, mirándola caer. | Las campanas tocan a muerto. |
| 3 | El juzgado. Daniel declara, leyendo del cuaderno o de memoria. La sala llena. Varela al fondo, educado, con las manos cruzadas. | Daniel: «…y la torre no podía quedarse sin corriente porque…» |
| 4 | Primer plano de la máquina del secretario. En el folio, la palabra «grisú». | El juez: «…explosión fortuita por acumulación de gas grisú…» |
| 5 | La escalinata del juzgado. Varela le da la mano a Daniel al pasar. Daniel no la retira a tiempo. | Varela: «Lo ha contado usted muy bien. Ha sido muy valiente.» |
| 6 | Daniel solo en el banco de la plaza de Valdara. Hay ceniza en el banco. Escribe con el dedo: GALERÍA 7. Sopla el aire y lo borra a medias. | Las campanas, que han dejado de tocar a muerto. |

**Última frase** (Varela): «Lo ha contado usted muy bien. Ha sido muy valiente.»

**Diario** (`final_E17`) · *Jueves, 14 de enero de 1988*

> Lo conté todo. Lo apuntaron todo; lo vi escribir.
>
> Luego leyeron la sentencia y decía grisú, como en 1979. Me dieron las gracias por colaborar.
>
> Hay una cosa peor que no te crean: que te crean y que dé igual.
>
> Esta noche he soñado con los dos golpes. Abría y era yo, pidiendo que me dejaran entrar a contar algo.

#### E18 «Grisú»

*Daniel sano · la verdad se entierra.* Fogonazo, funeral, sobre en el cajón. Último plano: un certificado de defunción con la palabra «grisú», la misma que firmó Elena en 1979.

- **Condiciones de la variante:** `!bandera:daniel_infectado`
- **Sombra:** Nada ha cambiado desde 1979 salvo los nombres de los ataúdes. Daniel no abre el sobre ni lo devuelve.
- **Resquicio:** La mano que firma tiembla. Por lo menos a alguien le pesa.
- **Ecos:** la manta

| # | Se ve | Se oye |
|---|---|---|
| 1 | Fogonazo en la niebla, galería 2. | Golpe sordo. Los extractores se paran. |
| 2 | Varela en el cuartel, de pie, sin sentarse. Deja un sobre en la mesa. | Varela: «Ha habido una incidencia en la galería. Nadie tiene la culpa. Usted, el que menos.» |
| 3 | Daniel mete el sobre en el cajón, encima del diario, sin abrirlo. | El cajón. |
| 4 | Funeral en Valdara, ataúdes cerrados. Una silla vacía con una manta doblada encima. | El responso. |
| 5 | El dispensario. Una mano firma certificados de una pila. (Si Elena vive, es su mano, y tiembla. Si no, es la de un médico de Vértice, y no.) | La pluma. |
| 6 | Último plano: un certificado de defunción en primer plano. Escrito a máquina, sellado. Causa de la muerte: «intoxicación por gas grisú». La palabra se queda en pantalla. | El sello. Silencio. |

**Última frase** (El abuelo (en la cinta)): «La palabra la eligieron ellos. Nosotros solo la firmamos.»
- variante de escena, si `bandera:fred_muerto`: El certificado es el de Fred. En «profesión» pone «minero jubilado». Nadie ha escrito «padre».
- variante de escena, si `bandera:julian_encontrado`: El certificado es el de Julián. Fecha de la muerte: 11 de noviembre. Lo encontraron el 18.
- variante de escena, si *(ninguna: es la de reserva)*: El certificado es el de un técnico del turno de noche de Vértice. Daniel no conoce el nombre. Nadie en Valdara lo conoce.

**Diario** (`final_E18`) · *Lunes, 23 de noviembre*

> Grisú. Lo he oído en el bar, en la iglesia y en la tele.
>
> El sobre sigue en el cajón. No lo he abierto. No lo he devuelto. Las dos cosas son decir que sí.
>
> El cuaderno del abuelo lo he dejado donde estaba. Que lo encuentre otro, más listo o con más ganas.

#### E19 «Niebla en el valle»

*Daniel infectado · la verdad sale.* La purga falla, la niebla rebosa hacia el valle y Daniel, infectado, lo lee todo por la emisora hasta quedarse sin gasolina.

- **Condiciones de la variante:** `bandera:verdad_sale` · `medida:verdad>=4`
- **Sombra:** La verdad sale, completa y en directo, cuando ya no sirve para nada salvo para que la oigan.
- **Resquicio:** En las cocinas del valle alguien sube el volumen. Al final, alguien contesta.
- **Ecos:** el generador, la cámara 03, la voz de la emisora

| # | Se ve | Se oye |
|---|---|---|
| 1 | Fogonazo; la galería escupe humo y la niebla se espesa en vez de irse. | Golpe sordo, los extractores se paran, un silbido largo, como un pulmón. |
| 2 | Cámara 03: la niebla rebosa la pista y baja hacia el valle como la leche que se sale del cazo. | Estática. |
| 3 | La cabina. Daniel, con la pierna vendada, abre la emisora en todos los canales y lee del cuaderno (o de sus notas). | «Aquí Puesto Forestal Tres, para quien escuche. No es grisú.» |
| 4 | Cocinas de los pueblos del valle con la radio encendida. Una mujer deja de fregar. Un viejo sube el volumen. Un niño mira por la ventana: niebla en la calle. | La voz de Daniel, cada vez más cansada. |
| 5 | La cabina. El generador se para: se ha acabado la gasolina. La luz se apaga. Daniel sigue hablando a oscuras por el portátil de pilas. | «…lo primero es el generador… no, perdón… lo primero es…» Se le traban las frases. |
| 6 | Exterior: la torre a oscuras en la niebla. Una sola luz pequeña, la del portátil. | Por la radio: «Te recibimos, Daniel. Te recibimos todos. Cambio.» Nadie contesta. |

**Última frase** (Cabo Salcedo (por la radio)): «Te recibimos, Daniel. Te recibimos todos. Cambio.»
- si `bandera:salcedo_muerto` → Una voz de mujer, desde un pueblo de abajo: «Le hemos oído. Aquí le hemos oído todo. ¿Sigue ahí?»

**Diario** (`final_E19`) · *Madrugada*

> Lo he leído entero por la emisora, dos veces. No sé cuánta gente lo ha oído.
>
> Me tiemblan las manos y no tengo frío.
>
> Ya no queda gasolina. No pasa nada: la niebla no es tan mala cuando estás dentro. Eso también lo he dicho por la radio. No sé si debería haberlo dicho.

#### E20 «Nadie llama a la puerta»

*Daniel infectado · la verdad se entierra.* La purga falla, la palabra es grisú, y Daniel espera en el cuartel a que llame alguien. No llama nadie. Hasta que llaman.

- **Condiciones de la variante:** *(ninguna: es la de reserva)*
- **Sombra:** Daniel decide por fin abrir a quien llame, cuando ya no queda nadie para llamar. El último plano es él mismo, desde fuera.
- **Resquicio:** La decisión es buena aunque llegue tarde: si llaman, abre.
- **Ecos:** los dos golpes, la manta, el generador

| # | Se ve | Se oye |
|---|---|---|
| 1 | Fogonazo en la galería; humo. | Golpe sordo. Los extractores se paran. |
| 2 | El cuartel, de día. Daniel sella con cinta los marcos de la ventana. Tiene la pierna estirada. | La cinta adhesiva. La radio: «…grisú…» |
| 3 | Noche. Daniel sentado de cara a la puerta, con la linterna en las rodillas. | El despertador de cuerda. No llama nadie. |
| 4 | Por la ventana, las luces del sendero se apagan una detrás de otra, de la torre hacia aquí. | Nada. |
| 5 | Días después, otra luz. La manta doblada en el porche, cubierta de rocío. Nadie la recoge. | Gotas. |
| 6 | El interior del cuartel, vacío. La silla de cara a la puerta, sin nadie. La linterna en el suelo, encendida y floja. | Dos golpes en la puerta, desde fuera. Lentos. |
| 7 | Negro. | Esperamos. Nadie abre. Otros dos golpes. |

**Última frase** (Daniel): «Si llaman, abro. Esta vez abro.»

**Diario** (`final_E20`) · *Sin fecha*

> Ya no sé qué día es. No ha llamado nadie. Ni Fred, ni Salcedo, ni los otros.
>
> Si llaman, abro. Lo he decidido. Me he pasado la vida sin abrir.
>
> Esta noche me ha parecido oír pasos en el porche, pero eran los míos, de cuando salí a mirar. No me acuerdo de haber salido.

## 4. Finales de perdición de Daniel

La partida acaba para siempre: no hay pantalla de muerte, ni frase irónica, ni «Pulsa BARRA ESPACIADORA», ni reintento.
Los dispara el motor cuando ocurre el suceso; `SelectorFinal.Perdicion(catalogo, "P1", ServicioPartida.Cumple)` devuelve
la escena y las tarjetas si las condiciones se cumplen, y `null` si no (y entonces el motor no debe forzarlo). **Nunca
salen por azar**: cada una exige banderas que solo pone una decisión del jugador. P1–P3 solo cuando algo ya es
irreversible (etapa 4, desde el día 4). P4 solo a través de una decisión explícita en la escena del umbral.

**P5 (no se duplica):** «Testigo» ya es **E17**, y la muerte de todo el pueblo ya es la familia **E** (E19 «Niebla en el
valle»: la niebla se lleva el valle; E20 «Nadie llama a la puerta»: no queda nadie). P1 enlaza con ellas.

**Sobre P4.** Sigue las pautas de representación responsable del suicidio y el precedente de Silent Hill 2 (el final
«In Water»): no se muestra ni se nombra el método ni el acto; solo se implica (la torre a oscuras, el generador parado con
el depósito lleno, la silla vacía, una entrada de diario corriente); no se presenta como alivio, ni liberación, ni castigo
merecido, sino como una pérdida que cae sobre los demás (las tarjetas dicen a quién deja y qué hacen con eso). Es siempre
una **decisión** del jugador y siempre tiene al lado otra opción real que no es seguir sin más: hablar por radio con
alguien, una conversación escrita con el mismo cuidado que el final. Antes del final hay una segunda oportunidad: la
emisora suena. Al empezar el juego hay un **aviso de contenido** y, después de las tarjetas de P4, una **tarjeta con
recursos de ayuda en España (024 y 112)**. Este final no está, ni puede estar, en `muertes.json`.
**Requiere aprobación de Josemi del tratamiento.**


### P1 «Se va al monte»

- **Cuándo:** La infección de Daniel llega a la etapa 4 (bandera daniel_etapa4). Solo desde el día 4 y solo si es irreversible: exposición sostenida, ninguna dosis puesta a Daniel, noches sin luz ni estufa. Lo comprueba el motor en la madrugada.
- **Condiciones (basta una línea):**
  - `dia>=4` · `bandera:daniel_etapa4`
- **Enlaza con:** E19, E20

#### P1 «Se va al monte»

*Perdición · infección y transformación.* Daniel, en etapa 4, sale del cuartel de madrugada y echa a andar con los demás hacia la mina. Como los dos de 1979.

- **Sombra:** No hay monstruo ni pelea. Daniel se va como se fueron otros: despacio, sin prisa, como quien vuelve a casa.
- **Resquicio:** Alguien lo llama por su nombre desde el sendero. Daniel se vuelve. Solo un momento.
- **Ecos:** el generador, la cámara 03, los dos golpes

| # | Se ve | Se oye |
|---|---|---|
| 1 | El cuartel de madrugada. La puerta, abierta de par en par. La estufa apagada. La linterna encendida en el suelo, alumbrando la pared. | El generador sigue. Fuera, un tarareo, muchas voces, la misma canción. |
| 2 | El sendero en la niebla. Siluetas en fila, separadas unos metros, todas mirando hacia el norte. Una de ellas lleva el anorak de Daniel. | Pasos que no van al mismo ritmo y aun así coinciden. |
| 3 | De cerca, solo los pies: botas, zapatillas, una alpargata. El último par cojea. Luego deja de cojear. | El tarareo, más cerca. |
| 4 | El cruce del sendero. Alguien grita un nombre desde el talud (Fred si vive; si no, Salcedo; si no, nadie). Una de las siluetas se para y vuelve un poco la cabeza. | «¡Daniel!» Una vez. Luego no se oye nada más. |
| 5 | La silueta sigue andando. La niebla la tapa. | El tarareo se aleja. |
| 6 | Cámara 03, plano fijo del monitor de la torre: la pista de la mina con la fila cruzando. La cuenta: siete. Al rato, ninguna. | El generador, solo en la torre vacía. |

**Última frase** (Fred): «En el setenta y nueve fueron dos. Iban igual: sin prisa, como quien vuelve a casa.»
- si `bandera:fred_muerto` → Cabo Salcedo (en su parte): «Se fueron siete hacia la mina. Uno se volvió cuando le llamé. Le llamé por su nombre.»
- si `bandera:fred_se_fue` → Cabo Salcedo (en su parte): «Se fueron siete hacia la mina. Uno se volvió cuando le llamé. Le llamé por su nombre.»

**Diario** (`final_P1`) · *Sin fecha*

> Ya no me duele la pierna.
>
> Me han llamado desde el sendero. Sabían cómo me llamaba el abuelo de crío.
>
> Voy a ver qué

*Notas:* Enlaza con la familia E: si el pueblo entero se pierde, E19 y E20 ya lo cuentan. Aquí solo se va Daniel.

### P2 «La fiebre»

- **Cuándo:** Daniel infectado con fiebre (bandera fiebre) desde el día 4, sin dosis y sin poder bajar al dispensario. Muere en la torre. La escena cambia según quién lo encuentra, y eso depende de a quién ayudó.
- **Condiciones (basta una línea):**
  - `dia>=4` · `bandera:daniel_infectado` · `bandera:fiebre` · `recurso:dosis<=0`
- **Enlaza con:** D15

#### P2 «La fiebre»

*Perdición · enfermedad.* Daniel muere de fiebre en la torre con el generador todavía en marcha. Mantuvo la corriente hasta el final.

- **Sombra:** Hizo lo único que le pidieron y ni eso le sirvió. Quien lo encuentra es la medida de lo que hizo por los demás.
- **Resquicio:** Si ayudó a alguien, ese alguien sube. Y lo primero que hace es comprobar que el generador sigue en marcha, porque Daniel se lo enseñó.
- **Ecos:** el generador, la cámara 03, la manta

| # | Se ve | Se oye |
|---|---|---|
| 1 | La cabina de noche. Daniel envuelto en todas las mantas, sentado frente al monitor. Suda. Las estufas al rojo. | El generador. La respiración de Daniel, rápida. |
| 2 | Daniel escribe el parte con letra temblona: «04:00 — repostado.» Deja el bolígrafo. | El bolígrafo rueda por la mesa y cae. |
| 3 | La cámara 03. La pista con niebla, vacía. | La respiración se hace más lenta. |
| 4 | Amanecer. Las luces del sendero todavía encendidas. Alguien sube. | Pasos en la escalera de la torre. |
| 5 | La puerta de la cabina se abre. (Quien sube depende de lo que hizo Daniel: ver «variantes».) | El generador, que no se ha parado en toda la noche. |
| 6 | Quien ha subido le cierra los ojos a Daniel y le mira el parte. Después baja al generador y le echa gasolina. | El bidón. El generador, que sigue. |

**Última frase** (Un técnico de Vértice (por radio)): «Puesto Tres, sin vigilante. El generador, en marcha. Envíen relevo.»
- si `bandera:fred_dentro` · `!bandera:fred_muerto` · `!bandera:fred_se_fue` → Fred: «Te dejé solo arriba. Te dejé solo y tú me abriste la puerta.»
- si `!bandera:elena_muerta` · `medida:elena>=4` → Elena: «¿Por qué no bajó? ¿Por qué no me avisó nadie?»
- si `!bandera:salcedo_muerto` · `medida:pueblo>=4` → Cabo Salcedo: «Puesto Tres… Aquí la Municipal. Ya estoy arriba. Ya estoy aquí, Daniel.»
- si `bandera:vecino_dentro` · `!bandera:vecino_infectado` → {vecino}: «Me diste tu cama cuatro noches. Y yo sin saber subir a darte las gracias.»
- variante de escena, si `bandera:fred_dentro` · `!bandera:fred_muerto` · `!bandera:fred_se_fue`: Sube Fred, cojeando, con la manta que Daniel le dio. Se la echa encima.
- variante de escena, si `!bandera:elena_muerta` · `medida:elena>=4`: Sube Elena con el maletín. Lo abre. Lo vuelve a cerrar sin sacar nada.
- variante de escena, si `!bandera:salcedo_muerto` · `medida:pueblo>=4`: Sube Salcedo con el walkie todavía en la mano, el canal cinco abierto.
- variante de escena, si `bandera:vecino_dentro` · `!bandera:vecino_infectado`: Sube {vecino}, el que durmió en el cuartel. Se quita la gorra.
- variante de escena, si *(ninguna: es la de reserva)*: Nadie sube hasta dos días después. Lo encuentran dos técnicos de Vértice con mascarilla. Uno apunta la hora en una tablilla.

**Diario** (`final_P2`) · *Lunes, 16 de noviembre. 04:00*

> Repostado.
>
> Tengo frío y calor a la vez. Elena diría que eso tiene un nombre.
>
> Las luces del sendero están encendidas. Si sube alguien, que vea por dónde pisa.

*Notas:* Si nadie lo encuentra hasta que llega Vértice, la última frase es la de reserva (el técnico).

### P3 «La puerta»

- **Cuándo:** Daniel abre a alguien en etapa 3 con las señales claras (bandera abrio_etapa3_senales_claras: tarareo, cabeza ladeada, rechazo a la luz cálida, sabe cosas que no debería) o deja la puerta abierta de noche después de que alguien le avisara (puerta_abierta_tras_aviso). Desde el día 4. Antes, o con señales ambiguas, es la pantalla de muerte «abrir_etapa3» (con reintento).
- **Condiciones (basta una línea):**
  - `dia>=4` · `bandera:abrio_etapa3_senales_claras`
  - `dia>=4` · `bandera:puerta_abierta_tras_aviso`

#### P3 «La puerta»

*Perdición · asesinado por un infectado.* Daniel abre la puerta sabiendo lo que había detrás. La escena repasa lo que vio antes de abrir. No enseña lo que pasa después.

- **Sombra:** No es mala suerte. Cada plano es una señal que Daniel vio y decidió no creer.
- **Resquicio:** Lo que hay al otro lado sigue siendo alguien. Antes de entrar, se limpia los pies.
- **Ecos:** los dos golpes, el generador

| # | Se ve | Se oye |
|---|---|---|
| 1 | La puerta del cuartel, de noche, desde dentro. La mano de Daniel en el cerrojo. | Dos golpes. Los mismos de la primera noche. |
| 2 | Por la rendija: una figura quieta en el porche, la cabeza ladeada, la ropa empapada. No se mueve con el frío. | Un tarareo, la misma canción, muy bajo. |
| 3 | Daniel deja la linterna en la mesa. La luz cálida da en la rendija; la figura da un paso atrás, fuera del haz. | El tarareo se corta. |
| 4 | Un recuerdo, sin color: alguien le avisa (Elena con el detector; o Fred: «Si tararea, no abras»; o la nota del cuaderno). Lo que Daniel no quiso oír. | La voz del aviso, sin eco. |
| 5 | Daniel corre el cerrojo. | La voz desde fuera, demasiado tranquila: «Tu abuelo también nos abría.» |
| 6 | La puerta abierta. El porche vacío. En el felpudo, barro, y solo de un pie. La puerta se cierra sola, despacio. | Negro. El generador sigue en marcha. |

**Última frase** (La voz del porche): «Tu abuelo también nos abría.»

**Diario** (`final_P3`) · *Sin fecha*

> Sé quién es. Sé lo que es. Elena me lo dijo y lo tengo apuntado dos páginas más atrás.
>
> Pero ha dicho mi nombre como lo decía mi madre.

*Notas:* Nunca se muestra el ataque. La toma se queda en la puerta. La culpa se construye con las señales previas, que el jugador ha visto todas.

### P4 «Sin relevo» — **REQUIERE APROBACIÓN DE JOSEMI DEL TRATAMIENTO**

- **Cuándo:** Solo a través de la escena del umbral (lista «umbral»): una decisión del jugador, de noche, a solas, con el ánimo de Daniel muy bajo (medida:animo), en uno de los momentos previstos; y después de dejar sin contestar la última llamada. No se dispara nunca por sí solo.
- **Condiciones (basta una línea):**
  - `bandera:umbral_apagar` · `bandera:umbral_sin_contestar` · `medida:animo<=1`
- **Después de las tarjetas:** aviso `ayuda_024`
- **Sin cinta del abuelo.**

#### P4 «Sin relevo»

*Perdición · requiere aprobación de Josemi del tratamiento.* Por la mañana, la luz de la torre está apagada. Alguien sube y encuentra el generador parado, con el depósito lleno, y la cabina vacía.

- **Sombra:** No hay alivio ni castigo: hay un sitio vacío y alguien que tiene que subir a mirarlo. La pérdida es de los demás.
- **Resquicio:** Quien sube vuelve a arrancar el generador. Las tarjetas dicen a quién deja Daniel y qué hacen con eso.
- **Ecos:** el generador, la llave del abuelo, la voz de la emisora

| # | Se ve | Se oye |
|---|---|---|
| 1 | Amanecer, desde Valdara: el monte, y la torre sin luz por primera vez desde la noche del apagón. | Nada. El silencio de aquella primera noche. |
| 2 | El sendero. Alguien sube (quien llamó por la emisora: ver «variantes»). | Pasos. Una respiración cansada. |
| 3 | El generador, parado. La mano de quien ha subido levanta el tapón del depósito: está lleno. | El tapón contra el metal. |
| 4 | La cabina de la torre: ordenada. La silla vacía, metida bajo la mesa. La emisora encendida en el canal 5, con la luz piloto. | Estática, muy baja. |
| 5 | En la mesa, el diario abierto en la última entrada, y la llave del abuelo encima. | Quien ha subido dice el nombre de Daniel una vez, no muy alto. |
| 6 | El generador. Quien ha subido tira del arranque: nada; tose; arranca al tercer tirón. Las luces del sendero se encienden una detrás de otra. | El generador. Nadie dice nada más. |

**Última frase** (Un técnico de Vértice (por radio)): «Puesto Tres, sin servicio. Envíen relevo.»
- si `!bandera:fred_muerto` · `!bandera:fred_se_fue` · `medida:fred>=3` → Fred: «Le llamé. Anoche le llamé por la emisora.»
- si `!bandera:elena_muerta` · `medida:elena>=3` → Elena: «¿Y a él quién le preguntaba cómo estaba?»
- si `!bandera:salcedo_muerto` → Cabo Salcedo: «Puesto Tres… Daniel. Contesta. Cambio.»
- variante de escena, si `!bandera:fred_muerto` · `!bandera:fred_se_fue` · `medida:fred>=3`: Sube Fred, sin parar a descansar, aunque la pierna no le deja.
- variante de escena, si `!bandera:elena_muerta` · `medida:elena>=3`: Sube Elena. Se ha dejado el maletín abajo.
- variante de escena, si `!bandera:salcedo_muerto`: Sube Salcedo, con el walkie en la mano y el canal cinco abierto.
- variante de escena, si *(ninguna: es la de reserva)*: No sube nadie hasta dos días después: un técnico de Vértice, con la tablilla.

**Diario** (`final_P4`) · *Lunes, 16 de noviembre*

> Repostado a las diez. Queda gasolina para dos días.

*Notas:* REQUIERE APROBACIÓN DE JOSEMI DEL TRATAMIENTO. Nunca se muestra el método ni el acto, ni se nombra. Lo único que se ve es la ausencia: la torre a oscuras, el generador parado con el depósito lleno, la silla vacía. La entrada del diario es una línea corriente, la de cualquier noche: no hay nota ni despedida. Sin cinta del abuelo (no debe sonar como explicación). Después de las tarjetas, siempre la tarjeta de ayuda (ayuda_024). No pasa nunca por la pantalla de muerte ni tiene frase irónica ni reintento.

### La escena del umbral (la decisión que puede llevar a P4) — **REQUIERE APROBACIÓN DE JOSEMI DEL TRATAMIENTO**

REQUIERE APROBACIÓN DE JOSEMI DEL TRATAMIENTO. La escena solo existe si se cumplen las condiciones comunes Y uno de los momentos. Nunca el primer día, nunca de día, nunca con alguien en el cuartel o en la torre. La primera opción es siempre hablar por radio. Elegir «apagar el generador» no lleva directamente al final: antes suena la emisora una vez, y contestar devuelve a la conversación. Aparece como mucho una vez por noche (umbral_visto_hoy, que el motor quita en la mañana).

- **Condiciones comunes:** `dia>=3` · `fase:noche` · `medida:animo<=1` · `bandera:daniel_solo` · `!bandera:umbral_visto_hoy`
- **Momentos (además, uno de estos):**
  - `noche_larga` — La noche larga en la torre, solo, sin nadie a quien haya abierto la puerta en los últimos dos días. `bandera:solo_en_torre` · `bandera:nadie_dentro_dos_noches`
  - `carta_abuelo` — La noche en que Daniel termina de oír la cinta del abuelo o de leer su carta: sabe lo que hizo el abuelo y lo que ha hecho él. `bandera:cinta_abuelo_oida` · `medida:verdad>=6`
  - `tras_perdida` — La noche después de que alguien muera por una decisión de Daniel (una puerta que no abrió, una dosis, la gasolina). `bandera:muerte_por_daniel_hoy`

| # | Se ve | Se oye |
|---|---|---|
| 1 | La cabina de la torre de noche. Daniel sentado frente al monitor apagado. Solo la luz del flexo. En el cristal negro de la pantalla se ve su cara. | El generador. Nada más. |
| 2 | La emisora, al alcance de la mano. El micrófono colgado en su gancho. La luz piloto del canal 5. | Estática muy baja. |
| 3 | Daniel mira el interruptor del generador, en el cuadro de la pared. Luego mira el micrófono. | El generador. |

**Pensamientos de Daniel** (uno por línea, con pausa):

- «Hace tres días que no hablo con nadie.»
- «La última vez que llamaron a la puerta, no abrí.»
- «El abuelo lo sabía todo y se lo calló. Ahora lo sé yo, y tampoco se lo he dicho a nadie.»
- «Si se apaga el generador, se acaba el turno.»

**Opciones** (en este orden; hablar siempre la primera):

- **Coger la emisora** → conversacion · efectos `medida:animo+2` · `bandera:umbral_hablo` · `bandera:umbral_visto_hoy`
- **Quedarse sentado hasta que amanezca** → sigue · efectos `bandera:umbral_visto_hoy`
- **Apagar el generador** → ultima_llamada · efectos `bandera:umbral_apagar` · `bandera:umbral_visto_hoy`

#### Quién contesta si habla (gana la primera que cumple)

**Fred** — si `bandera:fred_dentro` · `!bandera:fred_muerto` · `!bandera:fred_se_fue` · efectos `medida:animo+2` · `medida:fred+1`

**DANIEL:** Fred. ¿Estás despierto?

**FRED:** Con esta pierna no duerme nadie. ¿Qué pasa en la torre?

**DANIEL:** Nada. No pasa nada.

**FRED:** Ya. En el setenta y nueve me pasé tres meses sin salir de casa. Mi mujer me dejaba el plato en la puerta.

**DANIEL:** ¿Y cómo saliste?

**FRED:** Un día subió tu abuelo. Me dijo que bajara al bar, que no me iba a hablar de la mina.

**DANIEL:** ¿Y de qué te habló?

**FRED:** De nada. Del fútbol. Dos horas. Nunca me ha aburrido tanto un hombre.

— *Una pausa larga. Se oye a Fred encender un cigarro, por primera vez en toda la partida.*

**FRED:** Subo. No discutas, que con la pierna tardo una hora.

**DANIEL:** Fred…

**FRED:** Tú pon café. Y no apagues nada, que a oscuras no encuentro el camino.

— *Al amanecer, dos golpes en la puerta de la cabina.*

*Diario (umbral_fred):*

> Ha subido Fred. Tardó una hora y cuarto, y llegó maldiciendo la escalera.
>
> No hemos hablado de nada. Del fútbol, que no me importa nada.
>
> Ha dado dos golpes antes de entrar. Esta vez he abierto enseguida.

**Elena** — si `!bandera:elena_muerta` · `medida:elena>=4` · efectos `medida:animo+2` · `medida:elena+1`

**ELENA:** Dispensario. ¿Quién es?

**DANIEL:** Daniel. Perdone la hora.

**ELENA:** ¿Estás herido? ¿Tienes fiebre?

**DANIEL:** No. No es eso.

**ELENA:** ¿Cuánto hace que no duermes? ¿Que no comes caliente?

**DANIEL:** No sé. Desde el martes.

— *Silencio en el canal.*

**ELENA:** ¿Sabes cuántas noches pasé yo despierta en el setenta y nueve? No las conté. Hice mal en no contarlas.

**DANIEL:** ¿Por qué me cuenta eso?

**ELENA:** Porque firmé, y luego me quedé sola con lo que había firmado. Eso no se hace solo. ¿Tienes la estufa encendida?

**DANIEL:** Sí.

**ELENA:** Pues no te muevas de al lado. Voy para allá. ¿Me esperas?

**DANIEL:** Le espero.

*Diario (umbral_elena):*

> Ha subido Elena con una tartera de lentejas frías. Me las he comido de pie.
>
> Me ha hecho preguntas toda la noche. Ninguna sobre la mina.
>
> Antes de irse me ha dicho que vuelve mañana, y que no es una pregunta.

**Cabo Salcedo** — si `!bandera:salcedo_muerto` · efectos `medida:animo+2` · `medida:pueblo+1`

**SALCEDO:** Municipal de Valdara. Le recibo, Puesto Tres. ¿Novedades? Cambio.

**DANIEL:** Ninguna. Solo quería oír a alguien.

— *Pausa.*

**SALCEDO:** Recibido. Daniel, déjate de cambio. ¿Qué pasa?

**DANIEL:** Llevo días sin hablar con nadie. Lo de esta semana ha sido por mí, cabo.

**SALCEDO:** Yo llevo cinco días repartiendo agua y diciéndole a la gente que no pasa nada. Aquí culpa tenemos todos un poco. Y aquí seguimos.

**DANIEL:** ¿Por qué sigue usted?

**SALCEDO:** Porque si me voy, ¿quién contesta en este canal?

**SALCEDO:** Mira, no corto. Deja el micro abierto. Yo me quedo aquí, en el ayuntamiento, hasta que amanezca.

**SALCEDO:** Si quieres hablar, hablas. Si no, me oyes respirar, que tampoco es tan mala compañía.

**DANIEL:** Recibido.

**SALCEDO:** Así me gusta. Cambio. No, cambio no. Aquí sigo.

*Diario (umbral_salcedo):*

> El cabo se ha quedado en el canal toda la noche. A ratos hablábamos. A ratos se le oía comer pipas.
>
> A las siete ha dicho: «Amanece, Puesto Tres.» Como si no lo viera yo.

**La voz del canal** — si `!bandera:voz_callada` · efectos `medida:animo+1` · `medida:verdad+1`

**VOZ:** Puesto Tres. ¿Mantiene la corriente?

**DANIEL:** ¿Quién es usted? Dígame un nombre. Uno.

**VOZ:** Mantenga la corriente. No interrumpan.

**DANIEL:** No le pregunto eso. Le pregunto si hay alguien ahí. Alguien de verdad.

— *Una pausa muy larga. La voz no cambia de tono, pero tarda.*

**VOZ:** Turno de noche. Somos cuatro. Hace frío.

**DANIEL:** ¿Desde cuándo están ahí abajo?

**VOZ:** No interrumpan.

**VOZ:** Por favor.

— *Es la primera vez que la voz dice «por favor». No vuelve a hablar, pero deja la portadora abierta hasta que amanece. Daniel no suelta el micrófono.*

*Diario (umbral_voz):*

> La voz ha dicho «por favor». Son cuatro. Tienen frío.
>
> No sé qué son ya. Sé que alguien ahí abajo se acuerda de cómo se pide algo.
>
> He dejado el canal abierto toda la noche. Ellos también.

**Nadie** — si *(ninguna: es la de reserva)* · efectos `medida:animo+1`

**DANIEL:** Aquí Puesto Forestal Tres. ¿Me recibe alguien?

— *Estática.*

**DANIEL:** Aquí Puesto Tres. Si alguien me oye, no hace falta que conteste.

— *Estática.*

**DANIEL:** Me llamo Daniel. Soy el nieto de Manuel. Llegué el día dos. El pueblo es más pequeño de lo que lo recordaba.

— *Daniel sigue hablando: del abuelo, del monte de crío, de Sofía, de la matanza de San Martín. Nadie contesta. A las siete tocan en el valle las campanas de Valdara, que no han tocado en toda la semana.*

**DANIEL:** Las campanas. A su hora.

*Diario (umbral_nadie):*

> He hablado toda la noche por la emisora. No me ha contestado nadie. Da igual: lo he dicho en voz alta.
>
> A las siete han tocado las campanas de Valdara. Alguien ha subido al campanario. Alguien sigue ahí abajo.
>
> Hoy bajo al pueblo.

#### La última llamada (si elige apagar el generador)

Antes de nada, la emisora suena una vez. Quien llama (gana la primera que cumple):

- **Fred** (si `!bandera:fred_muerto` · `!bandera:fred_se_fue` · `medida:fred>=3`): «Daniel. Se ha apagado la torre. ¿Estás ahí?» / «Contesta, hombre, que estoy en el porche y no veo nada.»
- **Elena** (si `!bandera:elena_muerta` · `medida:elena>=3`): «Puesto Tres, aquí el dispensario. Desde aquí se ve la torre a oscuras.» / «¿Daniel? ¿Me oyes?»
- **Cabo Salcedo** (si `!bandera:salcedo_muerto`): «Puesto Tres, la torre no tiene luz. ¿Me recibe?» / «Daniel. Contesta.»
- **La voz del canal** (si *(ninguna: es la de reserva)*): «Puesto Tres. La corriente. Mantenga la corriente.» / «¿Puesto Tres?»

Opciones:

- **Contestar** → conversacion · efectos `bandera:!umbral_apagar` · `medida:animo+2` · `bandera:umbral_hablo`
- **Dejar que suene** → final:P4 · efectos `bandera:umbral_sin_contestar`

Si contesta, sigue la conversación de quien ha llamado (la de la tabla anterior con el mismo id; con la voz, la de la voz) y Daniel vuelve a arrancar el generador al amanecer. Si deja que suene, final P4.

#### Avisos (pantalla sobria, sin efectos)

**`aviso_contenido`** — Antes de empezar

> THE FOG es una historia de terror psicológico. Habla de enfermedad, de muerte, de culpa y de suicidio, y tiene imágenes que pueden resultar perturbadoras.
>
> Si en algún momento lo necesitas, en España el teléfono 024 te atiende a cualquier hora, gratis y de forma confidencial. En una emergencia, llama al 112.

**`ayuda_024`** — (sin título)

> Si te sientes como Daniel, o conoces a alguien que se siente así, no tienes que pasarlo solo.
>
> En España, el 024 es la línea de atención a la conducta suicida: gratuita, confidencial y disponible las 24 horas.
>
> Si hay un peligro inmediato, llama al 112.

## 5. Tarjetas de epílogo

Después de cada final (y de cada perdición) sale una tarjeta por personaje: la primera variante cuyas condiciones se cumplen. `final:` y `desenlace:` las resuelve `SelectorFinal`; el resto, el motor. `{vecino}` se sustituye por el nombre del vecino de la puerta que dé el motor (si no da ninguno, «el vecino de la puerta»).

### Fred

- `final:P4` · `!bandera:fred_muerto` · `!bandera:fred_se_fue` → Fred subió a repostar la torre todas las mañanas del invierno. Nadie se lo pidió. Dice que le pilla de camino. No le pilla de camino.
- `final:P1` · `!bandera:fred_muerto` · `!bandera:fred_se_fue` → Fred fue el único que salió al sendero cuando pasó la fila. Dice que le llamó y que se volvió. Nadie más lo vio, y nadie le lleva la contraria.
- `bandera:fred_muerto` · `bandera:julian_encontrado` → A Fred lo enterraron en Valdara, al lado de Julián. Alguien dejó encima una lámpara de carburo, apagada.
- `bandera:fred_muerto` · `bandera:fred_dijo_nombre` → A Fred lo enterraron en Valdara. Pidió que en la lápida pusiera «padre de Julián». Fue lo único que pidió.
- `bandera:fred_muerto` → Fred está enterrado en Valdara. En la lápida queda sitio para otro nombre. Nadie se atreve a mandarlo grabar.
- `bandera:fred_se_fue` · `bandera:fred_rechazado` → A Fred lo vieron subir hacia Las Peñas la noche que no le abriste. Ya no cojeaba. Para los que lo conocían, eso fue lo peor.
- `bandera:fred_se_fue` → A Fred lo vieron subir hacia Las Peñas, sin cojear, detrás de los otros. Para los que lo conocían, eso fue lo peor.
- `bandera:fred_infectado` · `desenlace:A` → Fred pasó el invierno en el dispensario, al lado de la estufa. Cojea igual que antes. Dice que es la de siempre, la de 1979. No le lleva nadie la contraria.
- `bandera:fred_infectado` · `desenlace:B` → Fred vive en el pabellón de la cuarentena. Los martes le dejan asomarse a la valla. Mira hacia la mina.
- `bandera:fred_infectado` · `desenlace:C` → Fred no se fue con los demás. Dijo que alguien tenía que quedarse por si volvía el chaval. Le dejaron una estufa de butano y tres bombonas.
- `bandera:fred_infectado` → Fred vive con todas las luces de la casa encendidas. Paga la factura de la luz puntual, en la ventanilla de la caja de ahorros, cojeando de las dos piernas.
- `bandera:fred_conto_barrera` · `desenlace:C` → Fred llevó la fila por el camino de La Carbonera, el que la niebla no pisa. Fue el único que no miró atrás.
- `bandera:fred_encargo` · `bandera:julian_encontrado` → Hiciste lo que te pidió Fred. Te lo agradeció una sola vez, con un Ducados que no encendió. No ha vuelto a hablar del tema.
- `bandera:fred_encargo` → Fred todavía te pregunta, alguna vez, si miraste bien en la galería. Le dices que sí.
- `bandera:fred_sabe_sotano` · `desenlace:A` → Fred bajó contigo al sótano del abuelo la última noche. A nadie le ha contado lo que vio allí. A ti tampoco te lo ha vuelto a mencionar.
- `bandera:fred_dentro` → Fred no ha vuelto a dormir en tu cuartel, pero sabe dónde está la llave. Tú sabes que él lo sabe.
- `bandera:fred_manta` → Fred aún lleva tu manta los días de frío. Dice que abriga poco. No se la quita.
- `bandera:fred_silencio` → Fred te pregunta a veces qué ibas a decirle aquella noche, cuando te quedaste callado. Le dices que no te acuerdas. No se lo cree.
- `bandera:fred_rechazado` → Fred sigue en Valdara. Si os cruzáis, te saluda con la cabeza. No ha vuelto a llamar a tu puerta.
- *(ninguna: es la de reserva)* → Fred sigue en Valdara. Cojea igual que en 1979. Ahora todo el mundo le mira la pierna, y él se deja.

### Elena

- `final:P4` · `!bandera:elena_muerta` → Elena cerró el dispensario una semana. Al abrirlo colgó en la puerta un papel con el teléfono y una línea: «A cualquier hora.»
- `final:P2` · `!bandera:elena_muerta` → Elena firmó el certificado de Daniel. En la causa no puso grisú. Le costó tres borradores.
- `bandera:elena_muerta` · `bandera:cuaderno_elena` → Elena murió en el dispensario con el cuaderno del abuelo bajo la almohada. Lo había leído entero. En el margen había corregido dos dosis.
- `bandera:elena_muerta` → Elena murió en el dispensario. Dejó los certificados de 1979 encima de la mesa, a la vista, para que los encontrara el primero que entrara.
- `bandera:elena_infectada` → Elena se trata ella misma, con una estufa de butano y un cuaderno de síntomas. Las entradas son cada vez más cortas.
- `desenlace:C` → Elena fue la última en salir de Valdara. Llevaba un maletín y ni un solo certificado.
- `bandera:verdad_sale` · `medida:verdad>=4` → Elena declaró en el juzgado. Le preguntaron por qué firmó grisú en 1979. Contestó con otra pregunta: «¿Y usted qué habría firmado?»
- `desenlace:B` · `bandera:torre_vertice` → Elena se fue un martes con los de Vértice, con dos maletas. Le han dado plaza en una clínica de la empresa. Escribe las recetas con muy buena letra.
- *(ninguna: es la de reserva)* → Elena sigue en el dispensario. Firma pocas cosas. Las lee tres veces.

### Julián

- `bandera:julian_encontrado` · `desenlace:A` → A Julián lo encontraron los de la Comisión en el cuarto de los extractores, junto a la radio del turno de noche. El canal estaba abierto.
- `bandera:julian_encontrado` · `bandera:fred_muerto` → A Julián lo encontraron dos semanas tarde. Ya no quedaba nadie a quien dárselo. Lo enterraron con su padre.
- `bandera:julian_encontrado` → Julián volvió a Valdara en una caja sellada de Vértice. Pone «galería 7». No se permite abrirla. Fred la abrió.
- `bandera:fred_muerto` → A Julián no lo ha encontrado nadie. Ya no queda quien lo busque.
- *(ninguna: es la de reserva)* → A Julián no lo ha encontrado nadie. Algunas noches, por el canal cinco, alguien repite «mantenga la corriente». Fred dice que esa voz no es la de su hijo. Lo dice muy deprisa.

### Cabo Salcedo

- `final:P4` · `!bandera:salcedo_muerto` → Salcedo sigue llamando al Puesto Tres todas las noches a las diez, aunque arriba ya hay otro. El nuevo ha aprendido a contestar «aquí sigo».
- `bandera:salcedo_muerto` → A Salcedo lo encontraron sentado en el pilón de la fuente, con el walkie encendido en el canal cinco. Seguía diciendo «cambio».
- `desenlace:C` → Salcedo cerró la fila por el monte, el último. En el collado se volvió a contar faroles. Le salió uno más.
- `desenlace:B` · `bandera:torre_vertice` → Salcedo cobra ahora de Vértice, de guarda de la valla. Por la emisora sigue diciendo «cambio». Tu nombre ya no lo dice.
- `desenlace:B` → Salcedo pidió el traslado. Se lo denegaron: es el único que se sabe todos los caminos de la cuarentena.
- `bandera:verdad_sale` · `medida:verdad>=4` → Salcedo llevó el cuaderno en persona al Gobierno Civil. Lo tuvieron dos horas esperando en un banco. No lo soltó.
- *(ninguna: es la de reserva)* → Salcedo sigue de cabo en Valdara. Todas las noches, a las diez, pregunta por la emisora si hay corriente en la torre. Siempre le contesta alguien que sí.

### {vecino}

- `final:P4` → {vecino} subió unas flores a la torre. Las dejó al lado del generador, porque no sabía dónde dejarlas.
- `bandera:vecino_dentro` · `!bandera:vecino_infectado` → {vecino} durmió cuatro noches en tu cuartel. Ahora te deja una docena de huevos en el porche cada domingo. Llama dos veces antes de irse.
- `bandera:vecino_dentro` · `bandera:vecino_infectado` → {vecino} pasó las noches junto a tu estufa. El día que se fue al monte, dobló la manta y te dejó la puerta cerrada por fuera, para que no te enfriaras.
- `bandera:vecino_rechazado` · `!bandera:vecino_infectado` → {vecino} estaba sano. Lo encontraron por la mañana sentado en tu porche, con la espalda contra la puerta. No volvió a llamar.
- `bandera:vecino_rechazado` · `bandera:vecino_infectado` → {vecino} no volvió a llamar. Su mujer dice que hiciste bien. Lo dice sin mirarte.
- *(ninguna: es la de reserva)* → {vecino} no ha vuelto a subir al monte.

## 6. La última cinta del abuelo

Suena después de la última frase, sobre negro, y antes de las tarjetas (salvo en P4). Gana la primera versión que cumple. Manuel no se disculpa: se explica. La versión completa avisa de que no se fíe de su voz después de octubre, lo que enlaza con la muerte `voz_abuelo` y con las alucinaciones de la radio.

### TDK 60 · cara B, hasta el final — si `medida:verdad>=7` · `bandera:cuaderno_daniel` · `bandera:sotano_abierto`

> [Clic. Ruido de sala. La estufa.]
>
> Si has bajado al sótano, ya has visto el frasco. No lo abras. Y no lo dejes a oscuras: con la bombilla encendida está quieto.
>
> Lo saqué de la siete en el ochenta y uno, en el bolsillo del mono. Llevo seis años mirándolo. Sé lo que le gusta: el frío, la humedad, la gente quieta.
>
> Con el tiro al revés y la caldera de la galería dos encendida, el aire caliente barre las galerías viejas hasta el fondo. Una noche entera. Hace falta corriente para todo, dos llaves a la vez y saber cuál es la válvula buena. Está en el cuaderno. Página cuarenta.
>
> Yo no lo hice. Me faltó una mano. Me faltaron otras cosas.
>
> Pedí la plaza para ti. No porque seas el mejor. Porque no le debes nada a nadie en Valdara, y porque si te lo pedía un muerto ibas a venir.
>
> [Pausa.] Una cosa más, que no está en el cuaderno.
>
> La pierna me duele desde agosto. La izquierda. Elena dice que es la ciática y me pone una inyección los martes. Elena sabe que no es la ciática. Y yo sé que ella lo sabe.
>
> Así estamos todos aquí: sabiendo, y poniéndonos inyecciones.
>
> No voy a llegar a Navidad. No te lo digo para que te dé pena. Te lo digo para que no te fíes de nada que oigas con mi voz después de octubre.
>
> [Pausa larga.] Ni de esto.
>
> [Clic.]

### TDK 60 · cara B — si `medida:verdad>=6` · `bandera:sotano_abierto`

> [Clic. Ruido de sala.]
>
> Si has bajado al sótano, ya has visto el frasco. No lo abras. Y no lo dejes a oscuras: con la bombilla encendida está quieto.
>
> Lo saqué de la siete en el ochenta y uno, en el bolsillo del mono. Sé lo que le gusta: el frío, la humedad, la gente quieta. Sé lo que no le gusta.
>
> Hay una manera de limpiar las galerías. Está en el cuaderno. Hace falta corriente, dos llaves a la vez y no equivocarse de válvula.
>
> Yo no lo hice. Me faltó una mano. Me faltaron otras cosas.
>
> Pedí la plaza para ti. Porque no le debes nada a nadie en Valdara, y porque si te lo pedía un muerto ibas a venir.
>
> [Pausa.] Has venido.
>
> [Clic.]

### TDK 60 · cara A — si `medida:verdad>=3`

> [Clic. Alguien carraspea.]
>
> Si estás oyendo esto, ya sabes lo de la galería siete. O una parte. La que se cuenta.
>
> Yo era capataz de ventilación. Mi trabajo era que el aire fuera de donde estaba la gente a donde no estaba. Treinta años lo hice bien.
>
> En el setenta y nueve me pidieron otra cosa: que el aire de la siete no saliera nunca. Les hice el tiro. Los extractores de la torre son míos. Los dibujé en la mesa de la cocina.
>
> Funcionan. Esa es la parte que no me deja dormir: que funcionan, y que mientras funcionen nadie tiene que contar nada.
>
> Grisú, puso la médica. Yo estaba delante y no dije que no.
>
> No te lo cuento para que me perdones. Te lo cuento porque ahora la torre es tuya, y tienes que saber lo que estás sujetando.
>
> [Clic.]

### TDK 60 · el principio de la cinta — si *(ninguna: es la de reserva)*

> [Clic. Ruido de sala. Alguien carraspea.]
>
> Si estás oyendo esto, es que has entrado en casa. Bien. Ya era hora.
>
> No te voy a contar mucho, que tú siempre te aburrías cuando hablaba de la mina.
>
> Solo una cosa. La torre no se apaga. No es por los incendios. Es por lo de debajo.
>
> Si se va la luz, lo primero es el generador. Antes que avisar a nadie.
>
> Lo demás está en el sótano. La llave ya la tienes.
>
> [Pausa larga. La cinta sigue grabando un rato. Se oye la estufa.]
>
> Abrígate.
>
> [Clic.]

## 7. Pantallas de muerte (`Assets/Resources/Muertes/muertes.json`)

Pantallas de muerte con reintento. El suicidio de Daniel NO está aquí ni puede estar: es el final P4, una decisión con tratamiento propio (sin frase irónica, sin «continuar», sin reintento). Ver docs/hilos/finales.md.

Son muertes con reintento y pueden ocurrir cualquier día, por un error o una mala decisión. Ninguna es un accidente de tráfico ni sale de un vehículo: todas salen de la niebla, la mina, la torre, el cuartel, el monte y los infectados. Las condiciones son orientativas: la muerte la dispara el motor llamando a `PantallaMuerte.Mostrar(id)`.

| id | Causa | Condición típica | Viene de | Encuadre | Frase |
|---|---|---|---|---|---|
| `niebla_sin_linterna` | Perderse en la niebla sin linterna | `fase:noche` · `niebla>=3` · `recurso:pilas<=0` | Salir de noche sin pilas. Se rastrea al reparto de pilas de la tarde (detector, linterna, la radio de Elena). | lejos | «Te perdiste a doscientos metros de casa. Oíste el generador toda la noche, cada vez desde un sitio distinto.» |
| `abrir_etapa3` | Abrir a un infectado en etapa 3 con señales ambiguas (días 1–3) | `fase:noche` · `dia<=3` · `bandera:visitante_etapa3` · `bandera:puerta_abierta` | Abrir sin comprobar (o sin pilas para el detector). Con señales claras y a partir del día 4 no es una muerte: es el final P3. | contra · `PuntoMuerte_Puerta` | «Abriste porque sabía tu nombre. Tardaste en caer en que tú nunca se lo habías dicho.» |
| `torre_sin_gasolina` | Quedarse sin gasolina en la torre la última noche | `dia>=5` · `fase:madrugada` · `recurso:gasolina<=0` | Gasolina dada al dispensario o al vecino, o gastada en la casa. Eco de la primera noche (04:17). | cenital · `PuntoMuerte_Generador` | «El generador se paró a las cuatro y diecisiete, como la primera noche. Esta vez no te despertó el silencio.» |
| `exposicion_noche` | Salir de noche con la exposición alta | `fase:noche` · `medida:exposicion>=7` | Noches fuera, ropa húmeda sin secar, dormir sin estufa. La cojera ya había empezado. | lejos | «Saliste a por leña con la pierna dormida. Salcedo siguió tus huellas: dejabas de cojear al llegar al monte.» |
| `hueco_escalera` | Caer por el hueco de la escalera de la torre | `niebla>=4` · `medida:exposicion>=5` | Alucinación por exposición: un peldaño que no está. Bajar a oscuras porque se gastaron las pilas. | cenital · `PuntoMuerte_HuecoEscalera` | «Subiendo contaste treinta y dos peldaños. Bajando te salió uno más, y lo pisaste.» |
| `tarareo_monte` | Seguir el tarareo hasta el monte | `fase:noche` · `niebla>=3` · `bandera:tarareo_oido` | Haber oído el tarareo y salir a buscarlo en vez de cerrar la ventana. | lejos · `PuntoMuerte_Penas` | «Seguiste el tarareo hasta Las Peñas para ver quién era. Ahora la canción tiene una voz más.» |
| `voz_abuelo` | Fiarse de la voz del abuelo en la radio (alucinación) | `medida:exposicion>=6` · `bandera:voz_abuelo_oida` · `bandera:corriente_cortada` | Exposición alta: la radio pone la voz del abuelo. La cinta del abuelo (versión completa) avisa de no fiarse de su voz. | nuca · `PuntoMuerte_Emisora` | «Cortaste la corriente porque te lo pidió el abuelo por la emisora. El abuelo no te había hablado de usted en la vida.» |
| `puerta_abierta` | Dormir con la puerta abierta | `fase:madrugada` · `niebla>=2` · `bandera:puerta_abierta_noche` | Dejar la puerta abierta para oír el generador (o porque nadie la cerró al salir). | suelo · `PuntoMuerte_Cama` | «Dejaste la puerta abierta para oír el generador. Por la mañana había barro hasta tu cama, y solo de un pie.» |
| `sin_barrera` | Perderse en La Carbonera sin saber el camino de Fred | `dia>=3` · `niebla>=3` · `bandera:fred_rechazado` · `!bandera:fred_conto_barrera` | No abrirle a Fred la primera noche. Él sabía por dónde no baja la niebla y se lo cuenta a quien le abre. | lejos · `PuntoMuerte_Carbonera` | «La Carbonera tiene un camino que la niebla no pisa. Fred se lo cuenta a quien le abre la puerta.» |
| `manta_porche` | Frío en el cuartel sin leña ni mantas | `fase:madrugada` · `bandera:fred_manta` · `recurso:lena<=0` · `recurso:mantas<=0` | Pasarle la manta a Fred sin abrir. Él la devolvió doblada en el porche y Daniel no abrió para cogerla. | suelo · `PuntoMuerte_Estufa` | «Te quedaste sin leña la cuarta noche. Fred te había devuelto la manta, doblada en el porche. No abriste.» |
| `infectado_dentro` | Meter en el cuartel a un infectado que parecía sano | `dia>=3` · `bandera:vecino_dentro` · `bandera:vecino_infectado` | Abrir a un vecino con tos sin comprobar. La estufa llevaba dos días apagada por falta de leña. | suelo · `PuntoMuerte_Cama` | «Le dejaste la cama junto a la estufa. Tosía, y creíste que era el humo. La estufa llevaba dos días apagada.» |
| `galeria_sin_cuaderno` | Bajar en persona a la galería 7 sin el cuaderno del abuelo | `bandera:bajo_galeria` · `!bandera:cuaderno_daniel` · `!bandera:cuaderno_elena` | Intentar la purga a pie sin el cuaderno. Si se lanza desde la torre, no hay muerte: es el desenlace E (Ceniza). | suelo · `PuntoMuerte_Galeria` | «Cerraste la válvula que parecía la buena. El abuelo dejó escrito cuál era, en la página cuarenta.» |
| `sotano_sin_pilas` | Bajar al sótano del abuelo sin luz | `bandera:sotano_abierto` · `recurso:pilas<=0` | Bajar con la linterna floja. El fragmento está quieto con luz cálida; a oscuras, no. | cenital · `PuntoMuerte_Sotano` | «Bajaste al sótano con la linterna floja. El abuelo tenía allí una bombilla de cien vatios, y no era para leer.» |
| `camara03` | Salir a buscar a la figura de la cámara 03 | `fase:noche` · `medida:exposicion>=5` · `bandera:figura_cam03_vista` | Decisión silenciosa: mirar la cámara 03 cada noche hasta salir a buscar lo que se ve. | lejos · `PuntoMuerte_Cam03` | «Saliste a buscar al de la cámara tres. Ahora en la cámara tres hay alguien quieto, cargando el peso en una pierna.» |
| `mina_pista` | Subir por la pista de la mina a pedir explicaciones | `bandera:subir_mina` · `medida:lealtad_vertice<=1` | Enfrentarse a Vértice sin pruebas ni aliados. La radio municipal pedía que nadie subiera a la mina. | lejos · `PuntoMuerte_PistaMina` | «Subiste a la mina a pedir explicaciones. Te las dieron: «incidencia en zona de exclusión». Y tu nombre, mal escrito.» |
| `hablar_voz` | Contestar a la voz del canal y decirle dónde estás | `fase:noche` · `bandera:hablo_con_voz` | Contestar por educación a la voz sin indicativo. Ella nunca se presentó. | nuca · `PuntoMuerte_Emisora` | «Le dijiste a la voz del canal dónde estabas, por educación. Al rato alguien subió la escalera, despacio, tarareando.» |
| `ventana_niebla` | Abrir la ventana para que salga el humo | `fase:madrugada` · `niebla>=4` · `bandera:ventana_abierta` | Abrir la ventana de noche con niebla alta porque la estufa tira mal. | suelo · `PuntoMuerte_Ventana` | «Abriste la ventana para que saliera el humo de la estufa. Entró lo otro, que pesa más y va por el suelo.» |
| `golpes_fred` | Abrir a Fred infectado (consecuencia de dar la dosis a otra persona) | `fase:noche` · `dia>=4` · `bandera:fred_infectado` · `bandera:dosis_a_otro` | El dilema de la dosis: se la diste a la niña del vecino. Fred enfermó. Sus dos golpes eran suyos. | contra · `PuntoMuerte_Puerta` | «Abriste porque eran los dos golpes de Fred. Eran suyos, sí. La dosis se la habías puesto a otra.» |
| `luz_apagada` | Apagar la luz para ahorrar gasolina con la pierna mala | `fase:madrugada` · `medida:exposicion>=6` · `bandera:elena_aviso_luz` · `bandera:luz_apagada` | Elena avisó de que la luz y el calor frenan la infección; Daniel la apagó para que durase la gasolina. | mirada | «Apagaste la luz para que durase la gasolina. Elena te lo había dicho: la luz no era para ver.» |

## 8. La niebla fuera de Valdara (nota para una ampliación)

C10 «Lo que llevamos» es el final más trabajado porque es el que mejor abre una segunda parte: **la niebla ha salido de
Valdara**. Dentro del juego no se marca como canon; ningún final se presenta como el verdadero.

Una ampliación puede empezar con un hecho que sea verdad en *todos* los finales: **meses después, aparece niebla en otro
valle**. Cada final lo explica a su manera y ninguno queda anulado:

- **C (Los que se van):** la llevaron los vecinos por el monte (C10, C12) o la anunciaron y aun así llegó (C9, C11).
- **B (Pueblo cerrado):** la cuarentena tuvo fugas: un técnico que salía y entraba por la valla, ropa que se sacó a lavar fuera, alguien que cruzó la sierra de noche.
- **E (Ceniza):** el fogonazo abrió galerías que nadie conocía; la niebla salió por otra bocamina, al otro lado de la sierra (E19 ya la deja bajar al valle).
- **A (Aire limpio):** la purga limpió las galerías de Valdara, no el fragmento que Vértice ya se había llevado a otra mina (*propuesta*: las cuadrillas de Vértice que subían a la mina de noche antes de la partida).
- **D (Turno de noche):** la torre sigue en marcha, pero hay otras torres; la voz de la emisora habla también desde otros puestos.

La segunda parte puede empezar en Villar de Abajo o en otro pueblo, con otro protagonista que oye hablar de «los de
Valdara», sin decir qué hizo Daniel. Lo que hizo el jugador se puede rescatar después con detalles (un diario, una manta,
una cinta, una voz en la emisora) sin contradecir ninguna partida.

## 9. Cómo se prueba, archivos, integración y lo que no está comprobado

### Cómo se prueba (en Unity)

1. Abrir el proyecto y esperar a que compile. Abrir la escena `Bosque` (o cualquiera con una cámara principal).
2. `THE FOG → Muerte → Comprobar datos`: revisa los dos JSON (ids, número de finales, 5–8 planos, frases de muerte de 130
   letras como mucho, avisos). En la consola debe salir «Datos correctos».
3. `THE FOG → Muerte → Probar pantalla`: entra en Play (si no lo estaba) y, a los 1,5 s, enseña la muerte `hueco_escalera`.
   Comprobar: negro y el generador apagándose; la toma pixelada con la paleta del juego, a pantalla ancha con bandas; la
   niebla moviéndose sobre la imagen quieta; el texto escribiéndose letra a letra con un golpecito por letra y pausas en los
   puntos; el recuadro negro con borde blanco y el triángulo parpadeando; «Pulsa BARRA ESPACIADORA para continuar» (con el
   mando conectado y usado, «Pulsa A para continuar»). La primera pulsación completa el texto y la segunda cierra. En la
   consola: «Continuar tras…». El juego vuelve a moverse y a sonar.
4. `THE FOG → Muerte → Probar la siguiente muerte`: recorre las 19, una por vez (repetir el menú).
5. `THE FOG → Muerte → Probar aviso de contenido`: la pantalla sobria del principio.
6. Prueba de la elección de final (sin Unity, ver abajo): la lógica pura está compilada y probada (61 comprobaciones).

### Prueba hecha sin Unity

En esta máquina no hay Unity. Se compiló la lógica pura (`DatosMuerte.cs`, `Mecanografo.cs`, `DatosFinales.cs`) con
el SDK de .NET y se ejecutó (61 comprobaciones, todas bien) contra los dos JSON reales (leídos con System.Text.Json en lugar de JsonUtility): elección de
cada desenlace y variante con estados de prueba, pseudocondiciones `desenlace:`/`final:`, tarjetas con `{vecino}`, cintas,
perdiciones (P4 sin cinta y con aviso de ayuda; P1 rechazada antes del día 4), escena del umbral (no disponible el día 2,
de día, ni con el ánimo alto) y el ritmo del mecanógrafo. Los archivos que usan UnityEngine (`PantallaMuerte`,
`PantallaAviso`, `CalculoEncuadre`, `SonidoMuerte`, `CargaDatos`, `MenuMuerte`) se compilaron contra unos esbozos mínimos de
las APIs de Unity que usan (solo comprueba nombres y tipos, no el comportamiento).

### Archivos de este hilo (todos nuevos; no se ha tocado ningún archivo existente)

- `Assets/Scripts/Muerte/PantallaMuerte.cs` — la pantalla de muerte (`Mostrar`, `AlMostrar`, `AlContinuar`, `Activa`).
- `Assets/Scripts/Muerte/CalculoEncuadre.cs` — dónde va la cámara de la toma fija.
- `Assets/Scripts/Muerte/SonidoMuerte.cs` — sonidos sintetizados (corte del generador, dos golpes, letra).
- `Assets/Scripts/Muerte/Mecanografo.cs` — ritmo letra a letra (lógica pura).
- `Assets/Scripts/Muerte/DatosMuerte.cs` — datos de muertes (lógica pura).
- `Assets/Scripts/Muerte/DatosFinales.cs` — datos de finales y `SelectorFinal` (lógica pura).
- `Assets/Scripts/Muerte/CargaDatos.cs` — carga de los JSON desde Resources.
- `Assets/Scripts/Muerte/PantallaAviso.cs` — aviso de contenido y tarjeta de ayuda.
- `Assets/Editor/Muerte/MenuMuerte.cs` — menús `THE FOG → Muerte → …`.
- `Assets/Resources/Muertes/muertes.json` — 19 muertes.
- `Assets/Resources/Finales/finales.json` — 20 finales, 4 perdiciones, escena del umbral, epílogos, 4 cintas, 2 avisos.
- `docs/hilos/finales.md` — este documento.

Sin `.meta` (los crea Unity al importar). No se ha regenerado ninguna escena.

### Pasos de integración (para el motor y para quien toque Bosque*.cs)

1. **Muerte → guardado:** el motor se suscribe a `PantallaMuerte.AlContinuar += id => CargarUltimoGuardado();`. Si nadie se
   suscribe, la pantalla recarga la escena activa (si está en Build Settings).
2. **Bloquear la entrada mientras hay una pantalla:** `BosqueJuego`, `EntornoWalker` y `BosqueInterfaz` deberían no leer
   la entrada si `TheFog.Muerte.PantallaMuerte.Activa || TheFog.Muerte.PantallaAviso.Activa`. Hoy no lo comprueban:
   el tiempo está a 0, así que Daniel no anda, pero el botón A del mando también es «usar» en `PInput.Interact` y un
   «usar» puede colarse en el mismo fotograma en que se cierra la pantalla. No he cambiado esos archivos.
3. **Puntos de cámara con nombre:** las muertes sugieren objetos vacíos `PuntoMuerte_Puerta`, `PuntoMuerte_HuecoEscalera`,
   `PuntoMuerte_Generador`, `PuntoMuerte_Cama`, `PuntoMuerte_Estufa`, `PuntoMuerte_Emisora`, `PuntoMuerte_Ventana`,
   `PuntoMuerte_Cam03`, `PuntoMuerte_Carbonera`, `PuntoMuerte_Penas`, `PuntoMuerte_Sotano`, `PuntoMuerte_Galeria`,
   `PuntoMuerte_PistaMina`. Los tendría que crear el constructor de la escena (`BosqueAsentamiento`), sin `Random`. Mientras
   no existan, la cámara se calcula desde Daniel con el tipo de encuadre, que ya da una toma razonable. No son modelos: son
   transformaciones vacías, así que no chocan con la norma de los modelos 3D.
4. **Aviso de contenido:** el motor llama a `PantallaAviso.Mostrar("aviso_contenido", Empezar)` antes del primer fundido.
5. **Final:** `var r = SelectorFinal.Elegir(CargaDatos.Finales, ServicioPartida.Cumple, nombreVecino);` y enseñar, en
   orden: `r.causa` (si hay), los planos de `r.final`, `r.variante`, `r.ultimaFrase`, la entrada de diario
   (`diario:` + `r.final.diarioId`), `r.cinta`, las tarjetas `r.tarjetas`, y `PantallaAviso.Mostrar(r.avisoDespues, …)` si
   no está vacío. Las cinemáticas de los planos están por montar: aquí hay guion y datos, no escenas.
6. **Perdición:** en la madrugada (P1, P2) o al abrir la puerta (P3), `SelectorFinal.Perdicion(...)`. P4: solo desde la
   escena del umbral; en las noches en que `SelectorFinal.UmbralDisponible(catalogo, momento, ServicioPartida.Cumple)` dé
   true, el motor la ofrece (texto y opciones en `umbral`), y `SelectorFinal.Interlocutor(umbral.conversaciones, …)` dice
   quién contesta.
7. **Medida `animo`:** la gramática del contrato ya la admite (`medida:animo…`), pero la lista de medidas del comentario de
   `IEstadoPartida.cs` no la nombra. No he tocado el contrato.

### Lo que no está comprobado

- **Nada se ha probado en Unity ni en Play** (no hay Unity en esta máquina). Ni la toma fija, ni el pixelado, ni la
  niebla, ni el sonido, ni el mando.
- Que `Camera.CopyFrom` más un fotograma con `targetTexture` dé en URP la misma luz y niebla que la cámara del juego (no
  copia los datos adicionales de URP: puede salir sin posprocesado).
- Que `Graphics.Blit` con el shader `TheFog/PixelPaleta` dé el mismo color que en pantalla (el shader está pensado para el
  lienzo de UI; puede salir algo más oscuro o más claro según el espacio de color).
- Que la paleta del `PixelArtCamera` de la escena sea legible (Read/Write). Si no, la tabla sale en grises, igual que en el juego.
- Que el texto enriquecido transparente de IMGUI con VT323 deje las líneas fijas mientras se escribe.
- La compilación real con el compilador de Unity (`tools/compilar_sin_unity.sh` necesita la carpeta Library de Windows).
- Las condiciones dependen de banderas que el motor aún no pone (tabla del apartado 2).
- P4 y la escena del umbral: **requieren aprobación de Josemi del tratamiento**. Los textos de los avisos convendría que
  los revisara alguien con criterio sobre prevención del suicidio antes de publicar.

## 3/12/2026 · Banderas de los finales y las muertes que nadie ponía (coordinador)

Los finales y las pantallas de muerte pedían banderas que nada encendía, así que esas ramas no podían salir nunca. Doce
quedan conectadas con lo que el juego sí apunta, como banderas derivadas en `Cartas/_memoria.json` (cada una con su nota):

| Bandera | Se cumple cuando | La usan |
|---|---|---|
| verdad_sale | parte entero (`final_parte_verdad`) o cintas a Mara (`entrego_cintas`) | finales A1, A3, B5, B7, C9, C11, D13, D15, E17, E19; epílogo |
| vecino_dentro / vecino_infectado | hay alguien dentro / alguien de dentro infectado | perdición de la fiebre, epílogo, muerte infectado_dentro |
| vecino_rechazado | dejó fuera a algún vecino (`<vecino>_fuera`) | epílogo |
| solo_en_torre, nadie_dentro_dos_noches | nadie dentro (la segunda, aproximada: «y ya es sábado») | umbral, noche larga |
| fiebre | síntoma de la pierna desde el día 4 sin haberse quedado la dosis | perdición «La fiebre» |
| tarareo_oido, voz_abuelo_oida, corriente_cortada, figura_cam03_vista, dosis_a_otro | las cartas que lo cuentan (noc_tarareo, alu_voz_abuelo, torre sin corriente, camaras_figura_03, dilema_dosis) | muertes tarareo_monte, voz_abuelo, camara03, golpes_fred |

**Siguen sin poder salir (pendientes de decisión o de motor):**
- `julian_encontrado`: en la demo nadie encuentra a Julián (canon abierto).
- `elena_muerta`, `fred_muerto`, `salcedo_muerto`: el motor no modela la muerte de un vecino (casi siempre se leen en
  negativo: no estorban).
- `abrio_etapa3_senales_claras`, `visitante_etapa3`, `puerta_abierta(_noche)`, `puerta_abierta_tras_aviso`,
  `elena_aviso_luz`, `luz_apagada`, `subir_mina`, `bajo_galeria`, `cinta_abuelo_oida`: piden que la puerta de noche, el
  diálogo de Elena o la casete del escritorio apunten algo que hoy no apuntan. (La casete del escritorio puede ser la del
  abuelo o la de Sofía: lo decide el guion.)
