# Hilo eventos — la baraja grande (2/12/2026)

Encargo de Josemi al coordinador: «quiero que hagas todos los eventos; recuerda, millones de posibilidades, no hay dos
partidas iguales». Diseñado y construido por el coordinador en este hilo.

**Estado:** escrito y comprobado fuera de Unity (simulador del motor, simulación completa de la cabaña, guardado,
Valdara, infectados, vistas: 0 errores). **Nada probado en Unity.**

## 1. Auditoría de lo que había

- **Los 26 eventos de `EVENTOS.md` están construidos y enganchados.** Cada uno tiene su carta o sus variantes en
  `Assets/Resources/Cartas/`, y algo que los saca: el sorteo del motor, una familia de `Cabana/cabana.json` (cabaña,
  furgoneta, campana), un sitio de `Valdara/degradacion.json` o una opción que los abre. La única carta que ningún
  sitio nombraba, `noche_ventana_despues`, la abren las opciones de las variantes de `noche_ventana`: está bien.
- Cartas que no salen nunca en la demo de 3 días, y por qué (no están rotas):
  - `puerta_dos_golpes` y `camaras_niebla` piden `niebla>=2`, y en la demo la niebla solo sube si la torre se para (23 %).
  - `cierre_parte` es del día 5 y `abuelo_casa_vaciada`, de los días 4 y 5.
  - `alu_*` piden `daniel_no_fiable`, que solo pone un diálogo.
- **Lo que fallaba de verdad era la variedad por momentos.** La partida entera ya no se repetía nunca, pero dos
  partidas compartían el 63 % de sus cartas. Algunos momentos salían siempre iguales: la madrugada no traía nada el
  98 % de las veces, la mañana y la tarde del jueves eran fijas, y las mañanas y tardes del viernes y el sábado tenían
  4–11 contenidos distintos.

## 2. Qué he hecho

1. **68 cartas nuevas** (`docs/coordinacion/guion/EVENTOS_2.md`, con estrategia, condiciones, opciones y efectos de
   cada una):
   - 14 de madrugada, 12 de mañana, 18 de día en Valdara, 10 de tarde, 10 de noche y 4 del viaje en furgoneta.
   - 6 de ellas solo salen encadenadas (abiertas por otra carta); las 4 del viaje las saca la furgoneta.
   - Todas salen una sola vez por partida y piden algo concreto para salir: quién duerme dentro, la pierna, el ánimo,
     el rasgo de la partida o lo que se hizo antes.
   - Ninguna da piezas de la verdad: solo dan pistas hacia los caminos que ya existen.
2. **Cadenas:**
   - `madr_luz_monte` → `dia_luz_pregunta` al día siguiente.
   - `madr_golpe` → `man_marca_puerta`.
   - `man_pajaro` → `man_pajaro_otro`.
   - `dia_gato` → `noc_gato`.
   - `tar_cb` → `noc_cb`.
   - `dia_tejado` → `dia_escalera`.
   - `tar_hacha` → `noc_hacha`.
   - Además, banderas que otras cartas leen: `reloj_parado` y `espero_amanecer` en `man_diario`; `lena_movida` en
     `man_bidon`; `no_miro_pierna` y `bebio_fuente` en `man_botas`.
3. **Tres rasgos nuevos de semilla** en `_memoria.json`: `tiempo` (escarcha, llovizna, viento, calma), `radio_noche`
   (rosario, pitidos, verbena) y `vela`. `vela` decide qué noches pasa Daniel en vela: solo esas madrugadas traen algo,
   salvo un motivo fuerte, así que más de la mitad siguen en silencio.
4. **4 familias nuevas del viaje** en `Cabana/cabana.json`: `furgo_faros`, `furgo_cancion`, `furgo_soldado` y
   `furgo_polilla`. Usan las señales de sonido que ya existen.
5. **Ritmo del motor** (`_motor.json`, PENDIENTE DE APROBAR):
   - `cartasManana` 1→2, `cartasDia` 1→2, `cartasTarde` 1→2, `cartasMadrugada` 0→1.
   - Sin esto, las cartas nuevas quitaban sitio a la historia: la llave del abuelo bajaba del 100 % al 66 %, el
     sótano del 92 % al 66 % y la gasolinera del 90 % al 43 %. Con dos sorteos, la historia vuelve a su sitio o sube.
   - Una partida de 3 días pasa de unas 17 cartas a unas 29.
6. **Instrumentos:**
   - `tools/cabana/PruebaCabana` mide ahora la variedad de la partida entera (cabaña, viajes, Valdara, motor y puertas)
     y por momento, incluido cuántas veces un momento sale vacío.
   - `tools/valdara_degrada/PruebaPueblos` carga el libro de memoria (antes contaba como error cualquier `rasgo:`).
   - `tools/eventos/eventos2.py` genera las cartas, las familias, los rasgos y el `EVENTOS_2.md` desde una sola fuente.

## 3. Variedad, antes y después

Motor (`tools/simulador_partida`, 10.000 semillas, demo de 3 días, jugador al azar):

| Medida | Antes | Después |
|---|---|---|
| Cartas en el catálogo | 86 | 154 |
| Cartas distintas que ve una partida | 17,4 | 29,4 |
| Dos partidas comparten (Jaccard de cartas) | 63 % | 48 % |
| Dos partidas comparten lo que se lee (cada versión cuenta) | 41 % | 32 % |
| Secuencias de cartas distintas | 9.488 de 10.000 (efectivo ≈ 82 mil) | 10.000 de 10.000 (efectivo > 16,7 millones) |
| Conjuntos de cartas distintos | 5.757 de 10.000 (efectivo ≈ 3,8 mil) | 10.000 de 10.000 (efectivo > 16,7 millones) |
| Puntos de partida (vecinos + rasgos) | 2.061 | 9.633 |
| Jueves por la mañana: contenidos distintos | 1 | 12 |
| Jueves por la tarde | 1 | 12 |
| Viernes por la mañana | 8 | 245 |
| Sábado por la mañana | 11 | 713 |
| Viernes por la tarde | 4 | 91 |
| Sábado por la tarde | 10 | 308 |
| Viernes en Valdara | 16 | 1.135 |
| Sábado en Valdara | 16 | 1.401 |
| Madrugadas en silencio (jueves · viernes · sábado) | 99 % · 97 % · 96 % | 48 % · 28 % · el resto, 1 de cada 3 |

Partida entera (`tools/cabana/PruebaCabana`, 3.000 partidas):

| Medida | Antes | Después |
|---|---|---|
| Eventos distintos por partida | 29,3 | 41,4 |
| Eventos distintos vistos en total | 63 | 115 |
| Dos partidas comparten | 56 % de sus eventos | 50 % |
| Mañana del viernes / del sábado: contenidos distintos | 28 / 39 | 347 / 802 |
| Tarde del viernes / del sábado | 24 / 57 | 283 / 526 |

**Lo que hay que vigilar:**
- Llaman algo menos vecinos distintos por partida: 4,9 → 4,5 de 6. Las secuencias de visitantes distintas bajan de
  8.786 a 7.933 por cada 10.000.
- `noche_cama_vacia` sale ahora en el 58 % de las partidas (antes, en el 14 %). Ahora la madrugada tiene un sorteo, y
  esa carta sale siempre que se cumple la condición de su diseño (dentro hay alguien expuesto o infectado).
- Las cartas de mañana se sacan con banderas, no con medidas. Las pruebas del guardado encontraron un caso en que, al
  cargar a mitad de la mañana, una carta que dependía del ánimo salía distinta. Con banderas pasa limpio (3.078 cargas,
  0 fallos). Lo dejo dicho al hilo del motor: una condición de medida en el sorteo de la mañana puede no repetirse
  igual al cargar.

## 4. Archivos

- Nuevos: 68 cartas `Assets/Resources/Cartas/{madr,man,dia,tar,noc}_*.json` y `furgo_{faros,cancion,soldado,polilla}.json`,
  `docs/coordinacion/guion/EVENTOS_2.md`, `tools/eventos/eventos2.py` y este informe.
- Cambiados: `Assets/Resources/Cartas/_motor.json` (cartas por fase), `Assets/Resources/Cartas/_memoria.json` (3 rasgos),
  `Assets/Resources/Cabana/cabana.json` (4 familias), `tools/cabana/PruebaCabana/Program.cs` (medida de variedad),
  `tools/valdara_degrada/PruebaPueblos/Program.cs` (carga el libro de memoria).

## 5. Cómo probarlo en Unity

1. Abrir `Assets/Scenes/Menu.unity` → Play → NUEVO JUEGO.
2. Jueves por la mañana, después de Fred, el parte y la llave: debe salir una carta más (el corzo, el parte de la
   radio o el cristal de la furgoneta, según la semilla).
3. En Valdara, entre parada y parada, salen dos cartas al día del pueblo (la niña de la ventana, el Seat 127 en
   marcha, el buzón, el gato, la cabina…).
4. Por la tarde, dos cartas. Por la noche, después de la puerta, a veces una más.
5. Al final de la noche, algunas madrugadas (no todas) traen una carta: el reloj parado, la emisora sola, la niebla
   por debajo de la puerta…
6. Viaje: muy de vez en cuando, en el negro de la furgoneta, los faros que no llegan, la canción, el soldado o la polilla.
7. Con F8 (semilla fija) se puede repetir una partida: con la misma semilla y las mismas decisiones, sale igual.

## 6. Lo que no he podido comprobar

- Nada se ha visto en Unity. En concreto, no sé:
  - si la pantalla de la madrugada enseña bien una carta antes de la fecha del día siguiente;
  - si `EstanciaValdara` reparte bien dos cartas del motor por día entre parada y parada;
  - cómo de largo se hace el día con dos cartas más por la mañana y por la tarde.
- Las familias nuevas del viaje usan las señales de sonido que ya había (`bulto`, `radio`, `voz`). Si se quiere un
  sonido propio para los faros o la polilla, hay que añadir señales a `viaje.json` con grabaciones CC0.
- Las cartas no llevan imagen 2D (`imagen` vacía): salen con la tarjeta oscura de siempre.

## 7. Para aprobar (Josemi)

1. El ritmo nuevo: dos cartas por la mañana, en Valdara y por la tarde, y una en la madrugada.
2. `tar_vaho` sugiere que el abuelo subió a Daniel a la torre de niño, antes de 1973, y él no lo recuerda. Depende de
   `PASADO_DANIEL.md`, que es propuesta.
3. Que `noche_cama_vacia` salga tanto como dice su diseño (58 % de las partidas).
