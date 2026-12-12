# THE FOG — Guion maestro · El mapa de los días

Parte de `docs/coordinacion/GUION_MAESTRO.md`. Aquí está qué ocurre cada día, fase a fase. Los diálogos (D) tienen su
ficha en `DIALOGOS.md`; los eventos (E), en `EVENTOS.md`.

**Cómo es un día** (decisión de Josemi): se empieza siempre en la cabaña → furgoneta, pantalla en negro → Valdara, con
tres paradas de luz → furgoneta de vuelta → tarde en la cabaña → noche encerrado, la puerta → madrugada.

**Leyenda.** *Siempre*: ocurre en toda partida. *Si…*: depende de decisiones anteriores. *Semilla*: lo decide la
semilla de la partida. Entre paréntesis, de qué depende.

---

## Prólogo · Noche del miércoles 11 al jueves 12 (ya jugable)

| Momento | Qué pasa | Qué deja en la memoria |
|---|---|---|
| Noche | Diario, informativo («explosión en la mina»), a dormir | — |
| 04:00 | Apagón. Generador (tres tirones), torre, la llamada de Salcedo, la voz en la emisora, la cámara 03 | `miro_03` / `no_miro_03` / `borro_03` · `hablo_con_voz` / `apunto_voz` / `ignoro_voz` |
| Antes del alba | **D `fred_porche`**: abrir · manta · no abrir · no ir a la puerta | `fred_dentro_d1` / `fred_manta` / `dejo_fuera_fred` / `fred_espero` |

Estas cuatro salidas y lo que Daniel hizo con la cámara 03 son las dos raíces de casi todo lo que cambia el jueves.

---

## Jueves 12 · «Sin luz»

**El pueblo:** entero y raro. No hay luz, hay gente. Velas en el bar, cola en la tienda, la escuela cerrada «por el
apagón». La niebla solo está en las afueras y en la calle sur. Nadie ha muerto. **Lo que el jugador debe sentir:** que
todavía se puede hacer vida normal, y que él es el único que tiene corriente.

| Fase | Siempre | Si… / Semilla |
|---|---|---|
| **Mañana · cabaña** | **E `manana_puerta`**: lo que hay en el porche al amanecer · **E `tele_dia`** (J12: «explosión controlada, sin heridos, avería en la línea») · **D `salcedo_parte`** · **E `tarea_generador`**: primer vistazo al nivel del bidón | **D `fred_julian`** aquí si Fred durmió dentro (cocina) o con la manta (escalón) · E `abuelo_llave` (ir hoy a casa del abuelo o no) |
| **Furgoneta, ida** | Negro: puerta, arranque a la segunda, carretera, freno | E `furgo_voz` si alguien va con Daniel · E `furgo_radio_sola` (si `hablo_con_voz`) |
| **Día · Valdara** (tres paradas de seis) | Abiertos: **D `valdara_tienda`** (Remedios) · **E `valdara_bar`** (velas y transistor) · **D `valdara_dispensario`** (primera consulta) · **D `valdara_escuela`** (Pilar espera el coche de línea) · **D `salcedo_ventanilla`** (el cabo en persona, con su lista) · **D `valdara_acordonada`** (un Land Rover cruzado: «Gas. Media hora») | **D `fred_julian`** en el bar si Daniel no le abrió · **D `matias_surtidor`** en la gasolinera (semilla: si Matías no ha subido ya) · E `valdara_iglesia` (la esquela del abuelo, de octubre) · E `valdara_perro` · E `valdara_bando` |
| **Tarde** | **E `tarde_campana`** · furgoneta de vuelta · reparto · **E `casa_luz_porche`** (dejar la bombilla encendida o apagarla) | E `tarde_ultima_parada` si quedó algo por ver · E `furgo_bulto` (semilla, con niebla) |
| **Noche · la puerta** | Uno o dos visitantes (semilla: Remedios, Tomás, Matías o Pilar; Fred, si se quedó fuera, vuelve a preguntar él). **D `puerta_hablar`** | E `camaras_figura_03` (si Fred no está dentro) · E `radio_noche` · E `voz_canal5` · E `noche_perro` (si el perro de Tomás está dentro) |
| **Madrugada** | Resolución: gasolina, leña, estado de los de dentro, niebla | E `noche_generador` si no se echó gasolina |

**Decisiones del día por tipo:** confianza (Fred, la puerta) · recursos (tienda, generador) · identidad (parte a
Salcedo, la esquela) · silenciosas (bombilla, emisora de noche, parar o no la furgoneta) · cotidianas (el café del bar).
El dilema del día es el primero pequeño: no hay camas para todos los que llaman.

---

## Viernes 13 · «Puertas cerradas»

**El pueblo:** menos gente y más persianas. Las sillas del bar miran a la puerta. Hay cinta en la calle sur y dos
hombres con la máscara colgada del cuello. Aparecen esquelas sin fecha de entierro. **Lo que el jugador debe sentir:**
que lo que no hizo ayer ya no se puede hacer hoy, y que la tele miente.

| Fase | Siempre | Si… / Semilla |
|---|---|---|
| **Mañana · cabaña** | E `manana_puerta` · **E `tele_dia`** (V13: «normalidad en Valdara»; primer vez que se oye el nombre de Varela; el mapa del tiempo da sol) · **D `salcedo_manana`** (señal del día: la pierna) · E `tarea_generador` | Apertura de Salcedo según el parte de ayer y si la emisora estuvo encendida de noche · E `abuelo_llave` otra vez si se aplazó · E `valdara_sobre` en el parabrisas (si `hablo_con_voz` o `dije_sin_novedad`) |
| **Furgoneta, ida** | Negro. Hoy el motor tarda | E `furgo_bulto` · E `furgo_voz` |
| **Día · Valdara** (tres de siete) | **Las cuatro anclas del canon, en el orden que se quiera:** **D `valdara_vecino`** (Maruja y Eusebio) · **D `valdara_dispensario`** (la gasolina; y Manuel, si hay confianza) · **D `valdara_acordonada`** (ya saben quién es Daniel) · **D `valdara_expediente`** (el archivo del ayuntamiento). Además: **D `valdara_tienda`** · **D `valdara_escuela`** (Pilar quiere que la saquen del valle) · E `valdara_bar` (el dueño solo: «hoy cierro a las cinco») | **D `fred_plan`** (dónde y con quién depende de todo lo de ayer) · **E `valdara_cuerpo`** si el rasgo de semilla pone hoy el primer muerto · E `valdara_casa_puesta` (una casa con la cena servida) · E `valdara_iglesia` |
| **Tarde** | E `tarde_campana` (hoy suena antes) · reparto · E `casa_luz_porche` · E `casa_ventana` | E `tarde_ultima_parada` · D `fred_julian` atrasado, si aún no se dio |
| **Noche · la puerta** | Uno a tres visitantes; desde hoy alguno puede venir infectado. Con la bombilla encendida llega hablando; apagada, **E `noche_mirilla`** | **E `camaras_cajas`** (camiones y cajas de noche) · E `noche_tejado` (niebla 2 o más) · E `noche_cama_vacia` y E `noche_ventana` (si hay dentro alguien expuesto o infectado) · E `puerta_dos_golpes` · cartas de pensamientos si Daniel está solo · `alu_*` si Daniel ya no es fiable |
| **Madrugada** | Resolución | E `noche_generador` |

**Decisiones del día por tipo:** dilema (la gasolina de Elena) · confianza (Maruja, Fred, Salcedo) · identidad (la
firma del abuelo en el expediente) · recursos (leña para el brasero, medio bidón) · silenciosas (qué anclas se dejan
sin visitar: no caben las cuatro más Fred).

**Lo que se pierde si no se va hoy.** El expediente: el sábado lo están vaciando. Eusebio: el sábado ya no está en su
casa. Pilar: el sábado hay control en la carretera.

---

## Sábado 14 · «Casas vacías»

**El pueblo:** hombres con monos blancos vacían casas a plena luz. Un cuerpo bajo una manta en un portal. El bar,
cerrado con la cena servida. A media tarde entra el convoy con Mara Ríos y pone un control en la carretera: nadie sale.
**Lo que el jugador debe sentir:** que ya no decide solo, y que lo que encuentre en casa del abuelo llega tarde.

| Fase | Siempre | Si… / Semilla |
|---|---|---|
| **Mañana · cabaña** | E `manana_puerta` · **E `tele_dia`** (S14: Valdara ya no sale; fútbol y carta de ajuste) · **D `salcedo_manana`** (ya no dice «cambio»; señal del día: «no se arriman a la lumbre») · E `tarea_generador` | En la tele, una noticia pequeña si Daniel sacó a alguien del valle (`pilar_salio`, `matias_salio`) · E `tarea_estufa` si falta leña |
| **Furgoneta, ida** | Negro. A mitad, un motor más grande que se cruza | E `furgo_voz` |
| **Día** | **D `casa_abuelo`** (ancla; cuesta dos paradas; solo, con Fred o con Elena) · **E `valdara_trajes`** · **E `valdara_cuerpo`** (si no salió ayer) · **D `fred_valla`** (el dilema de la galería) | Lo que queda de ayer, cambiado: `valdara_vecino` (precintada, vacía o entornada, según lo que hizo Daniel) · `valdara_expediente` (lo están cargando en una furgoneta) · `valdara_escuela` (cuadernos y nadie, o Pilar peor) · `valdara_tienda` (cerrada, con nota; o Remedios dentro, a oscuras) · E `abuelo_casa_vaciada` solo si se aplazó dos veces la llave y ya han pasado por allí |
| **Tarde** | **E `furgo_control`** (linterna en la cara, «papeles») · **D `mara_llegada`** (en el control, o en la puerta de la cabaña antes de que oscurezca) · reparto · E `casa_luz_porche` | E `salcedo_jeeps` |
| **Noche · la puerta** | La noche más llena de la demo: hasta tres visitantes y más peticiones que camas. Vuelve quien Daniel dejó a medias: Maruja si se llevaron a Eusebio, Remedios a cobrar lo fiado, Matías con noticias de arriba | E `dilema_dosis` (el crío que cojea desde septiembre) · E `noche_luz_baja` · E `noche_tejado` · E `noche_cama_vacia` · E `noche_ventana` · **D `umbral_radio`** solo si el ánimo ha llegado ahí |
| **Madrugada** | Resolución y **E `demo_cierre`**: la tarjeta con lo que Daniel lleva encima y, al final, una voz nueva en la emisora: Varela | El texto de la tarjeta y lo que dice Varela dependen de lo que Daniel tenga y de con quién haya tratado |

**Decisiones del día por tipo:** identidad (entrar en casa del abuelo; qué decir en el control) · dilema (la galería
con Fred; el fragmento; a quién se da cama) · confianza (Mara) · recursos (qué se saca del sótano, que no cabe todo) ·
silenciosas (leer o no la carta).

---

## Domingo 15 y lunes 16 (esquema)

**Diseñados el 4/12/2026 en `DIAS_15_16.md`** (propuesta pendiente de aprobar): las anclas de los dos días, quién muere y por qué, y qué pide cada salida de la palanca. Lo de abajo es el esquema original.

- **Domingo 15.** Varela se presenta en persona y pone precio a lo que Daniel tenga del abuelo. Los dos bandos se
  disputan la torre. La noche larga: llama más gente que camas hay, y quién llama depende de los tres días anteriores.
- **Lunes 16.** Las tres decisiones de giro: el cuaderno, la última dosis y la palanca. La última cinta del abuelo.
  Los 20 finales, los de perdición y las tarjetas de epílogo (ya diseñados en `docs/hilos/finales.md`).
