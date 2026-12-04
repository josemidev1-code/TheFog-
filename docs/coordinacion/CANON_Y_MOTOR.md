# THE FOG — canon y diseño del motor (1/12/2026)

Las reglas de trabajo están en `CLAUDE.md`. El documento completo y vivo es «THE FOG · Canon fijo y variantes» (Claude Docs); este es el resumen que leen los hilos.

Juego de terror psicológico en primera persona, Unity 6000.6.8f1 + URP. España rural, noviembre de 1987.

## Canon (propuesta pendiente de aprobar por Josemi; úsala, pero marca en comentarios lo que dependa de ella)
- 1978: en la galería 7 de la mina de Valdara (empresa Vértice Prospecciones) aparece una veta que suelta un polvo que con el frío flota como niebla y lleva un parásito.
- Marzo 1979: accidente de la galería 7, tres muertos y dos que «se fueron al monte». Se declaró grisú. Fred sobrevivió cojo. Elena (médica) firmó los certificados bajo presión.
- 1979–81: Vértice sella la galería y construye bajo la torre del monte (Puesto Forestal 03) extractores que aspiran el aire de las galerías viejas. Por eso la torre nunca debe quedarse sin corriente.
- El abuelo Manuel (capataz de ventilación) colaboró, luego investigó a escondidas en el sótano de su casa con un fragmento robado. Murió en octubre de 1987. Pidió la plaza de vigilante para su nieto Daniel sin decírselo.
- 11/11/1987 tarde: Varela (jefe de Vértice) ordena volar la galería para enterrar pruebas; rompe el sello. 12/11 04:00 apagón: se paran los extractores y la niebla baja al valle. Daniel arranca el generador sin saber que reactiva la contención.
- Infección: entra por el aire, solo arraiga con exposición larga o herida. Primer síntoma: dolor sordo en una pierna (cojera). La luz cálida y el calor la frenan. Exposición ≠ infección.
- Fred: ex minero ~50 años, cojo desde 1979, busca a su hijo Julián (turno de noche de Vértice, no volvió). Es la figura de la cámara 03 y quien llama a la puerta al final de la primera entrega. Su cojera es una falsa señal: es de 1979.
- Elena: médica del dispensario; secreto: los certificados de 1979 y que trató a Manuel.
- Cabo Salcedo: Policía Municipal, habla con Daniel por la emisora. Honrado.
- La voz de la emisora («mantenga la corriente… no interrumpan») es el turno de noche de Vértice.

## Conciliación del prólogo con la biblia 1.0 (4/12/2026, aplicada por orden de Josemi)
Detalle en `docs/lore/CONCILIACION_PROLOGO_BIBLIA.md`.
- El regreso tras catorce años (diario del 11) y el despertar sin combustible (04:17 del 12) son la misma noche.
- El depósito del generador se deja vacío por norma (la gasolina parada atasca el carburador) y el bidón, lleno al lado. Daniel usó el bidón en la furgoneta y lo dejó junto a ella: por eso despierta sin combustible a mano.
- La furgoneta no está averiada: se cala con el frío y arranca a la segunda.
- La voz no dice el nombre de Daniel; llama al puesto «torre» o «03».
- Elena ronda los 45–55 años (firmó los certificados de 1979). Mara Ríos es de Protección Civil; la OAN de la biblia no existe.
- De la biblia se aprovechan el tema, las reglas del terror y los documentos encontrables adaptados (el cuaderno de 1978 nombra a Anselmo, no a Julián).

## Decisiones de Josemi (1/12/2026)
- **Día jugable, noche encerrado.** Cada día empieza siempre en el mismo sitio: la cabaña de Daniel. Allí puede hacer cosas antes de salir (mirar las noticias en la tele, la radio, el diario…). Después sube a la furgoneta. De noche Daniel está encerrado en la cabaña: la noche es la puerta (visitantes y decisiones). Solo se cruza con cazadores si la noche le pilla fuera o si abre a quien no debía.
- **Viaje en furgoneta: pantalla en negro con sonido.** Al subir a la furgoneta, la pantalla se queda en negro unos segundos y solo se oye el motor, la carretera y la niebla. Es la carga del pueblo y un momento de tensión (homenaje a las puertas de Resident Evil, sin copiarlas): el jugador no sabe qué se va a encontrar al llegar. Sustituye a la cinemática del viaje.
- **El pueblo se va a la mierda día a día.** El jueves Valdara está casi normal. Cada día peor: casas cerradas, cuerpos de gente asesinada por infectados por la noche, hombres de Vértice con trajes y máscaras vaciando casas para tapar lo que pasó, y el ejército acordonando calles y precintando puertas. Da para decisiones de lealtad (vertice/gobierno/pueblo).
- **Infectados: dos fases.** De día parecen personas normales; el parásito los maneja, conservan los recuerdos y pueden hablar con Daniel, pero hay algo que permite saber si alguien está infectado (señales del canon y el detector; la señal fija está por decidir). De noche, o en un interior a oscuras, pasan a **fase cazadora** (ver CALIDAD.md §3). La luz cálida los frena, como ya decía el canon.
- **Encuentros con cazadores.** Hay un número máximo de infectados sueltos a la vez (unos cuantos, nunca decenas). La probabilidad de cruzarse con uno sube con los días. No aparecen de día al aire libre.

- **Sofía es la ex de Daniel, y sus cartas están en el escritorio de la cabaña.** Discuten por carta; el jugador las lee y decide qué hace Daniel con la que no llegó a echar. Texto y enganches en `guion/CARTAS_SOFIA.md`.
- **El pasado de Daniel se averigua por *easter eggs*:** frases sueltas, su forma de hablar con ciertos personajes y cosas repartidas por su casa. El juego nunca lo cuenta. Diseño en `guion/PASADO_DANIEL.md`.
- **Los diálogos ocurren sobre una imagen 2D estática**, como en *No, I'm Not a Human* y *MOLDRISE*; no se modela a los personajes (`guion/IMAGENES.md`).
- **Cada partida única (principio de diseño).** Millones de combinaciones y muchos caminos a cada final. Todo lo que se construya se decide por la semilla de partida y por el estado (medidas, recursos, banderas, niebla, día), nunca por una secuencia fija: quién está infectado, qué casas caen y cuándo, dónde aparecen cuerpos y cazadores, qué noticias salen, qué vecino llama y cómo, qué cartas y cadenas se abren. Ningún final tiene un único camino: cada uno se alcanza por al menos tres rutas distintas de decisiones. El simulador debe medir la variedad (partidas distintas entre sí, rutas por final).

## Estructura
- El juego NO se divide en actos: avanza por días (miércoles 11 noche a lunes 16) y por el estado de Daniel.
- Daniel puede morir en cualquier momento por un error o una mala decisión (pantalla de muerte y vuelta al último guardado).
- Finales: 5 desenlaces × 4 variantes = 20, más finales de perdición de Daniel (transformación, enfermedad, asesinado por una decisión suya, y la decisión de quitarse la vida si el ánimo se hunde). Final de referencia para futuras ampliaciones: «Lo que llevamos» (el pueblo sobrevive y la niebla sale de Valdara), sin marcarlo como canon dentro del juego.
- Decisión de quitarse la vida: solo aparece con `animo` muy bajo, en momentos de soledad de noche, nunca al empezar; siempre junto a la opción de hablar por radio con alguien; sin mostrar método ni acto; sin pantalla de muerte ni tono irónico; aviso de contenido al inicio del juego y tarjeta con recursos de ayuda (024, 112) tras ese final.

## Motor de partida (diseño aprobado para construir)
- 5 días (12–16 nov). Cada día: Mañana (diario y radio) → Día (salida) → Tarde (repostar, repartir) → Noche (visitantes a la puerta, cartas de noche) → Madrugada (gasto de recursos, infecciones, niebla).
- Medidas ocultas: verdad (0–8), exposicion, pueblo, fred, elena, lealtad (vertice/gobierno/pueblo), animo (0–10, empieza alto).
- Recursos: gasolina, pilas, lena, comida, mantas, dosis (1–2 en toda la partida).
- Niebla global 0–5: sube cada noche que la torre se queda sin gasolina.
- Semilla de partida: decide qué vecinos están sanos/expuestos/infectados (Fred y Elena empiezan sanos siempre).
- Puerta: 1–3 visitantes por noche, señales ambiguas (cojera, tos, ropa húmeda, olor a tierra mojada, manos frías, rechazo a la luz cálida, habla del monte). Comprobar cuesta (pilas, batería del detector, confianza de Elena). Cuartel: 4 camas; torre: 2.
- Cartas de evento en datos: condiciones, peso, texto, opciones, resultados (efectos), y cartas que abren otras (cadenas). Nunca contradicen el canon.
- Decisión clave ya planificada: Fred en el porche → abrir · pasarle una manta sin abrir · no abrir.
