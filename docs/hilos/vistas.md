# Hilo «Vistas» (`claude/vistas`)

Rama `claude/vistas`, sobre `claude/demo-completa`. Sin PR. Encargo: `docs/coordinacion/guion/VISTAS_E_INTERFAZ.md`,
apartados 1 (transiciones en negro con sonido) y 2 (vistas 2D: ventana, calendario, tele, espejo y bidón).
El diario, las hojas y el estilo de la interfaz (apartados 3 y 4) son del hilo `interfaz`; los menús, de `guardado-menu`.

**Nada de esto se ha visto en Unity.** Aquí no hay Unity: el código está escrito y compilado contra esbozos de
UnityEngine (`tools/vistas/comprobar.sh`), y el núcleo puro está probado con .NET (`tools/vistas/PruebaVistas`).

| Pieza | Escrito | Compilado (esbozos) | Probado sin Unity | Probado en Unity |
|---|---|---|---|---|
| 1 · Transiciones en negro con sonido | sí | sí | composición de miles de negros | **no** |
| 3 · La ventana | sí | sí | 500 partidas: ninguna vista repetida entre días | **no** |
| 4 · El calendario | sí | sí | 1.800 calendarios escritos | **no** |
| 5 · La tele | sí | sí | todas las horas, canales, días y nieblas | **no** |
| 6 · Espejo y bidón | sí | sí | todos los estados tienen fondo y línea | **no** |

## 1. Transiciones en negro con sonido

**Qué cambia para quien juega.** Durante los días (después del prólogo), al cruzar la puerta de la cabaña, al dormir,
al salir a arrancar el generador de noche, al llamar a una puerta de Valdara y al bajar al sótano del abuelo, la pantalla
se queda en negro y solo se oye lo que hace Daniel. Al volver la imagen, ya está al otro lado. Ni animación, ni texto,
ni icono de carga. Dura lo que la acción (1,5 a 4 s). Después de la primera vez de cada una se puede saltar con
cualquier tecla, pero no antes de que acabe de cargar lo que haya que cargar.

**Cómo está hecho.**

- `Assets/Resources/Vistas/transiciones.json`: nueve transiciones (`cabana_salir`, `cabana_entrar`, `torre_subir`,
  `torre_bajar`, `dormir`, `casa_valdara`, `sotano_abuelo`, `generador`, `pagina_diario`). Cada una con sonidos de
  siempre, de 2 a 4 variantes con condiciones (hora, niebla, ánimo, banderas), sonidos raros y un relleno para la carga.
- `Vistas/Nucleo/GuionNegro.cs` (puro): elige la variante por peso con la semilla, el día, la hora y cuántas veces se ha
  hecho hoy (el mismo `AzarCabana` del viaje en furgoneta: no gasta tiradas del motor). Una de cada diez (`probRaro`,
  0,1) añade algo que no encaja: un paso de más, alguien que respira cerca, un golpe lejano, un tarareo.
- `Vistas/TransicionNegro.cs`: el negro (encima de todo, también del viaje) y las voces. Baja el resto del sonido como
  `ViajeFurgoneta`. `Empezar(id, enNegro, alFinal, listo, yaEnNegro, claves)`: `enNegro` con la pantalla ya negra (mover
  a Daniel), `alFinal` aún en negro antes de que vuelva la imagen, `listo` alarga el negro con el relleno (respiración,
  viento, reloj) mientras algo carga. La primera vez de cada una queda en la bandera `negro_<id>` del estado (viaja con el
  guardado). Si la corrutina muere, el negro se va y se llama a quien esperaba: nadie se queda a oscuras.
- Condiciones: las del motor tal cual (`niebla>=3`, `medida:animo<=-2`, `bandera:abuelo_con_fred`, `dia>=2`) y las de la
  escena con el prefijo `contexto:` de los diálogos (el simulador no las mira): `contexto:hora:noche|madrugada`,
  `contexto:cede`, `contexto:corriente`.

**Dónde se engancha** (cambios mínimos marcados `// Hilo vistas:`):

| Transición | Dónde | Archivo compartido |
|---|---|---|
| Salir / entrar de la cabaña | E sobre la puerta de la cabaña sin cerrojo: negro y Daniel aparece al otro lado con la puerta cerrada (`puertaCabana: false` en el JSON lo quita) | `BosqueJuego.cs` (rótulo y uso: `RotuloVistas`, `UsarVistas`) |
| Dormir → despertar | La fase «mañana» del motor, dentro del fundido que ya había | `EnganchePartida.cs` (`TransicionFase`) |
| Salir a arrancar el generador | `noche_generador`, opción «Salir a arrancarlo» (`trasCarta` en el JSON): el negro tapa el resultado | `EnganchePartida.cs` (`AtenderCarta`) |
| Casa de Valdara | Llamar a una puerta: negro con los nudillos y la puerta que cede (si hay algo dentro) o no; al final, lo que hubiera | `EnganchesPueblo.cs` (`AlLlamarPuerta`) |
| Sótano del abuelo | Cuando el diálogo `casa_abuelo` pasa a la imagen `casa_abuelo_sotano` (`porImagen` en el JSON) | `DialogoPantalla.cs` (`PonerImagen`) |
| Torre y página del diario | Escritas en datos, **sin enganchar**: la escalera de la torre se sube andando (no hay un momento suelto) y el diario es del hilo `interfaz` (`TransicionNegro.Empezar("pagina_diario")`) | — |

La furgoneta sigue siendo la del hilo cabaña (`ViajeFurgoneta`), sin tocar.

**Sonidos.** Los 433 clips que usa el JSON existen (lo comprueba la prueba). Los que pide el guion y no hay, apuntados en
`faltan` del JSON: picaporte y bisagra fría de la cabaña, cerrojo de pasador, peldaños metálicos, trampilla, muelle de
cama, despertador de cuerda (ahora suena el pitido del walkie, más grave), llave en cerradura vieja, escalones de piedra,
cerilla (ahora, un clic) y tranca.

## 3. La ventana

**Qué cambia para quien juega.** Durante los días, E sobre la ventana de la cabaña («mirar por la ventana») pasa a una
imagen fija con el grano del juego: el claro, la furgoneta y el sendero, a la hora que sea, con la niebla, el tiempo, la
luz del porche, el cristal y lo que haya dejado la partida (huellas, la manta, el perro, la lámpara de Fred, tejas, la
marca de la furgoneta; desde el sábado, el convoy, el soldado o la linterna en la torre). Abajo, una línea de Daniel.
De noche, con niebla y un infectado suelto, puede haber alguien quieto en el límite del claro; mirar otra vez puede
cambiarlo: de nada a figura, o «Ahí estaba. Ahora no.». E, Intro, Espacio o Esc vuelven.

**Cómo está hecho.**

- `Vistas/Nucleo/CompositorVentana.cs` (puro) con `Resources/Vistas/ventana.json`: fondo `ventana_{hora}` (las cinco
  fases del motor) y 18 capas ordenadas de abajo arriba, cada una con sus condiciones (grupos excluyentes para el porche).
  El tiempo recorre por días una permutación fija por partida de los que valen a esa hora, y el cristal (limpio o
  empañado) cambia cada vuelta: a la misma hora no se repite la vista en seis días aunque no cambie nada más.
- «Alguien»: `condicionesFigura` (noche o madrugada, `niebla>=2`, `contexto:infectado_suelto` = algún vecino infectado
  fuera, no ido, etapa 3 o más). Primera mirada de la fase: 50 %; cada mirada siguiente cambia con un 70 %.
- `Vistas/VistaFog.cs`: la pantalla de todas las vistas (fondo + capas con `RetratosFog`, anotaciones a mano, rótulo de
  tele, línea de Daniel, grano y viñeta). Si falta una capa, se omite; si falta el fondo, tarjeta oscura con «LA VENTANA»
  y la línea.
- Enganche: `EngancheVistas.MirarPorLaVentana` (el Accionable «ventana» que ya buscaba el bosque).

**Las líneas de Daniel en la ventana** (escritas por este hilo salvo las dos del guion; **para revisar**):

| Prioridad | Cuándo | Línea |
|---|---|---|
| 100 | La figura se ha ido | «Ahí estaba. Ahora no.» (guion) |
| 90 | Figura | «No se mueve. Yo tampoco.» · «Lleva ahí desde que apagué la luz. O desde antes.» (solo la primera mirada) |
| 70 | Sábado, `trato_gobierno` | «Un soldado al pie de la torre. Fuma tapando la brasa con la mano.» |
| 70 | Sábado, `trato_vertice`, tarde o noche | «Hay luz en la cabina de la torre. La llave la tengo yo.» |
| 65 | Sábado por la tarde | «Faros en el fondo del valle. Muchos, y sin prisa.» |
| 60 | `vio_aranazos` | «La mano está por fuera. Es más pequeña que la mía.» |
| 55 | `anoche_manta_infectado` | «La manta está en el sendero, estirada hacia el monte.» |
| 55 | `anoche_manta_sano` | «La manta, doblada, con una piedra encima. Como se devuelve lo prestado.» |
| 55 | `dejo_las_huellas` | «Las huellas salen del porche. Ninguna vuelve.» |
| 50 | `perro_suelto` | «El perro está junto a la furgoneta. Mira al sendero, no a mí.» |
| 50 | `lampara_porche` | «La lámpara de Fred sigue en el porche. Nadie ha venido a por ella.» |
| 50 | `tejas_movidas` | «Hay tejas en el barro. Esta noche no ha hecho viento.» |
| 50 | `no_freno`, de día | «La marca sigue en el parachoques. De día es más grande.» |
| 35 | Niebla 4 o más | «No veo la furgoneta. Está a doce pasos.» |
| 30 | Escarcha | «La furgoneta tiene escarcha hasta en los espejos.» (guion) |
| 25 | Niebla 2 o más | «La niebla llega hasta el porche y ahí se queda, como esperando a que abra.» |
| 22 | Noche, bombilla encendida / apagada | «La bombilla hace un charco en el barro. Fuera del charco, nada.» · «Sin la bombilla, el claro se acaba en el cristal.» |
| 20 | Llovizna | «Llovizna de la que no moja hasta que ya estás calado.» |
| 15 | Ánimo −2 o menos | «Me veo en el cristal antes que el claro.» |
| 12 | Madrugada | «A estas horas el monte no tiene bordes.» |
| 10 | Despejado, poca niebla | «Se ve hasta el primer poste. Hoy eso es mucho.» |
| 0 | Siempre | «El claro, la furgoneta, el sendero. Lo de siempre, que ya no lo parece.» |

**Imágenes que pide** (`Resources/Retratos/`, 960 × 540, PNG; capas con transparencia, encuadre idéntico al fondo):
`ventana_manana`, `ventana_dia`, `ventana_tarde`, `ventana_noche`, `ventana_madrugada` · `ventana_niebla_0`…`_4` ·
`ventana_tiempo_despejado` (opcional), `_llovizna`, `_escarcha`, `_empanado` · `ventana_porche_encendida`, `_apagada` ·
`ventana_cristal_empanado`, `_mano`, `_pegatina` · `ventana_claro_huellas`, `_manta`, `_manta_doblada`, `_perro`,
`_lampara`, `_tejas`, `_furgoneta` · `ventana_figura`, `ventana_figura_ido` (opcional: la hierba aplastada donde
estaba) · `ventana_sabado_convoy`, `_soldado`, `_linterna`.

**Prueba con .NET** (`PruebaVistas`, 500 partidas, unas ocho miradas por partida repartidas por días y horas, banderas
que se van encendiendo): 0 vistas repetidas entre días de una misma partida; ~3.400 vistas distintas; la segunda mirada
solo cambia «Alguien». Prueba dura: 2.000 semillas × 5 horas × 5 días con el mismo estado, ninguna repetida.

## 4. El calendario

**Qué cambia para quien juega.** En la pared de la cocina, «mirar el calendario»: el de la caja de ahorros, noviembre de
1987, con la partida escrita por Daniel a lápiz. Los días pasados, tachados en aspa. Del 3 al 10, «Turno.» cada vez más
pequeño. El 11, «Explosión mina.» y debajo «Fred» o «Fred, fuera» (o nada). El 12, quién durmió dentro, «Gasolina: N»
con lo que queda y «Abuelo — no». El 13, Elena y los bidones, «Expediente» y, si alguien murió por su mano, un círculo.
El 14, «Abuelo.» y «Militares.». El 16, de antes, un círculo de tinta del abuelo; arriba, «D. viene en nov.». Lo de hoy
se escribe a partir de la tarde.

**Cómo está hecho.** `Vistas/Nucleo/CalendarioDaniel.cs` (puro) con `Resources/Vistas/calendario.json`: la rejilla de
casillas sobre la imagen (de 0 a 1; lunes primero, el 1 de noviembre de 1987 fue domingo), el «Turno.» menguante y las
anotaciones con día, renglón, tamaño, tinta, círculo, condiciones y grupos excluyentes. Cada trazo va algo torcido
(de −4 a 4 grados, fijo por partida). `VistaFog` lo pinta con `Fuentes/Manuscrita` si existe y, si no, con
`SpecialElite`. El punto para mirarlo es una caja sin malla en la pared de la cocina (`local` y `caja` del JSON, en
coordenadas de la casa) mientras no haya modelo.

**Decisiones de este hilo (para revisar):** «quién durmió dentro» el 12 sale de `fred_dentro_d1`, `pilar_acogido` y
`matias_acogido` (el motor no guarda quién durmió cada noche); «Fred, fuera» vale para la manta y para el rechazo;
el círculo del 13 lee `muerte_por_su_mano`, **bandera que nadie pone todavía** (la tiene que poner quien haga las
muertes a manos de Daniel). Líneas de Daniel al mirar: «Lo tacho cada mañana. Es la única forma de saber que el día ha
pasado.» · «Del quince en adelante, nada. Solo el círculo del abuelo en el dieciséis.» (sábado) · «Mi letra se va
haciendo pequeña. Como si no quisiera que la leyera nadie.» (ánimo −2) · «"D. viene en nov." Lo escribió en septiembre.
Antes de que nadie me lo dijera a mí.» (con la pieza `p_elegido`).

**Pide:** la imagen `calendario` (960 × 540: el calendario de la caja de ahorros con noviembre de 1987, casillas
vacías en el rectángulo x 0,08–0,92, y 0,27–0,93 de la imagen, sitio libre arriba a la derecha); una **fuente
manuscrita** de licencia libre en `Assets/Resources/Fuentes/Manuscrita.ttf` (letra de lápiz pequeña y recta; ahora sale
con `SpecialElite`, de máquina de escribir); el **modelo** del calendario colgado (unos 30 × 42 cm, de papel, con una
chincheta).

## 5. La tele

**Cómo estaba.** Durante los días, la tele solo enseñaba el informativo de la mañana como hoja (`tele_dia`, hilo
cabaña); después, E sobre ella decía «la tele vuelve…» y nada más.

**Qué cambia para quien juega.** «ver la tele»: pantalla de tubo con rayas de barrido, el número del canal en la
esquina y el sonido del programa. A y D (o las flechas) giran la ruleta: Primera → nieve → Segunda → nieve. Cada canal
tiene su programación por hora (las fases del motor):

| Hora | Primera | Segunda |
|---|---|---|
| Mañana | Telediario matinal con la noticia del día escrita encima como rótulo | Carta de ajuste |
| Día | Concurso (la niebla se lo come: nieve encima, más con cada punto) | Documental: el rebaño en el puerto |
| Tarde | Dibujos | Curso de inglés: rótulo «Lesson twelve» |
| Noche | Telediario de la noche con la noticia | La película en blanco y negro (`tele_segunda_pelicula_{dia}`: avanza cada noche) |
| Madrugada | Fin de la emisión | Nieve |

Con niebla 3 o más, nieve en los dos canales; en la Segunda, una vez por partida, la voz del canal 5 cortada
(`bandera:tele_voz_canal5`, que queda puesta). El sábado, la Primera da deportes por la mañana (con el eco de Pilar o
Matías si salieron del valle, o el breve del caso de la semilla) y carta de ajuste a deshora. Sin corriente, la tele
apagada: «Sin corriente, la pantalla solo me devuelve la cocina.» E vuelve. El canal se queda donde se dejó.

**Cómo está hecho.** `Vistas/Nucleo/ProgramacionTele.cs` (puro) con `Resources/Vistas/tele.json`: programas en orden
(vale el primero que cumpla para el canal sintonizado), con imagen y respaldo, rótulo fijo o de las cartas, nieve con la
niebla, bucle de sonido y efectos. El rótulo sale de las cartas `tele_dia` y `tele_dia_resto`: lo que hay entre comillas
«…» en el matiz de hoy (los ecos de `pilar_salio` y `matias_salio` mandan el sábado). Así no hay que hacer una imagen por
cada noticia. El informativo de la mañana del hilo cabaña sigue saliendo igual, como hoja; la vista es lo de después.
Nombres de programas inventados: los ids describen lo que se ve, sin programas, presentadores ni marcas.

**Pide.** Imágenes (`Resources/Retratos/`, 960 × 540): `tele_primera_telediario`, `tele_primera_noche` (o se usa la
matinal), `tele_primera_deportes` (opcional), `tele_primera_concurso`, `tele_primera_dibujos`,
`tele_segunda_documental`, `tele_segunda_ingles`, `tele_segunda_pelicula` (y, si se quiere que avance,
`tele_segunda_pelicula_1`…`_3`), `tele_carta`, `tele_nieve`, `tele_fin`, `tele_apagada` (el cristal negro con la cocina
reflejada). Sonidos (en `faltan` del JSON): la ruleta, el tubo al encender, el tono de la carta de ajuste, un himno
instrumental propio sin letra y voces de programa sin palabras reconocibles (ahora todos usan `voz_tele_bucle`).

## 6. El espejo y el bidón

- **El bidón:** durante los días, E sobre el generador en marcha («mirar el bidón»; si el hilo cabaña tiene pendiente
  `tarea_generador`, sale antes su carta) enseña el bidón con el nivel real de gasolina (`recurso:gasolina`): fondos
  `bidon_vacio`, `bidon_poco`, `bidon_medio`, `bidon_lleno` (ids propuestos por este hilo: el guion no los nombra).
  Líneas: «Vacío. Lo agito igual, por si acaso.» · «Lo que queda no llega a mañana. O llega justo, que es peor.» ·
  «Medio bidón. Huele a gasolina y a que no va a durar.» · «Lleno. Por una vez.» · «La varilla sale mojada hasta donde
  sale.» (respaldo).
- **El espejo:** escrito y probado, **sin enganchar en la escena**: la cabaña no tiene baño ni espejo (la carta
  `noche_sola_espejo` lo da por hecho). En cuanto haya sitio y modelo, basta con poner `local` y `caja` en
  `espejo.json`. Fondos `espejo_tapado` (con `espejo_tapado`), `espejo_hundido` (ánimo −3), `espejo_cansado`
  (ánimo −1), `espejo_bien`; capa `espejo_vaho` por la mañana. Líneas: «Sigue tapado. Lo dejo así.» · «La pierna no
  sale en el espejo. Me la miro igual.» (exposición 4 o más) · «Afeitado. Parece que espero visita.» (`se_afeito`) ·
  «El vaho no se va. Mejor.» · «Barba de días. Ojeras de quien no ha dormido, y he dormido.» · «Paso la mano por el
  vaho. Sigo siendo yo, más o menos.».
- Código: `Vistas/Nucleo/VistaSimple.cs` (fondo por condiciones, capas y línea), `espejo.json`, `bidon.json`.

## Comprobaciones sin Unity

- `bash tools/vistas/comprobar.sh`: compila Partida, Dialogo, Entorno, Integracion, Sonido, Valdara, Cabana y Vistas
  contra esbozos (0 errores) y pasa `PruebaVistas` (500 partidas por defecto): valida los seis JSON, comprueba que
  existen los sonidos, compone 4.500 negros (9,8 % con algo que no encaja; todos con sonido, entre 1,5 y 4 s,
  deterministas), unas 4.000 miradas por la ventana (0 repetidas entre días), 3.000 calendarios, todas las combinaciones
  de la tele y del espejo y el bidón: **VISTAS BIEN**.
- `bash tools/dialogos_2/comprobar.sh` y `bash tools/valdara_degrada/comprobar.sh`: TODO BIEN (añadida la carpeta Vistas
  a sus proyectos y `ignoreListenerVolume` al esbozo de Valdara).
- Simulador (`tools/simulador_partida`, 2.000 partidas): 0 errores de datos, 0 avisos en juego; los 2 avisos de «otros
  datos» ya estaban (`@corriente` del escritorio y `rasgo:matias_donde`). Las condiciones de escena de este hilo usan el
  prefijo `contexto:`, que el simulador no mira.

## Cómo probarlo en Unity (piezas 3 a 6)

Sin imágenes, cada vista sale como tarjeta oscura con su título y la línea de Daniel: así se prueba el recorrido. Para
ver las capas, poner PNG de prueba de 960 × 540 en `Assets/Resources/Retratos/` con los ids de cada apartado (Point,
sin mipmaps; las capas con «Alpha Is Transparency»).

1. Bosque, Play, prólogo hasta la tarjeta de Fred y E. Ya en el jueves:
2. **Ventana:** «[E] mirar por la ventana». Debe fundirse a la vista (o a «LA VENTANA») con una línea abajo; E vuelve.
   Mirar dos veces de noche con niebla 2 o más y un infectado suelto: la figura puede aparecer o irse («Ahí estaba.
   Ahora no.»). Consola: `[Vistas] Ventana (Nª mirada): …` con las capas elegidas.
3. **Calendario:** en la pared de la cocina, a la derecha de la tele, «[E] mirar el calendario». **Comprobar que el
   punto queda en la pared y no dentro de un mueble** (`local` en `calendario.json`). Con `calendario.png`: días hasta
   el 11 tachados, «Llego.», «Turno.» menguante, «Explosión mina.»; por la tarde aparece lo de hoy.
4. **Tele:** después del informativo de la mañana, «[E] ver la tele»: telediario con el rótulo de la noticia. A/D: nieve,
   Segunda (carta de ajuste), nieve, Primera. Por la noche, la película; con niebla 3, nieve y quizá la voz. Con la torre
   sin corriente, la tele apagada.
5. **Bidón:** E sobre el generador en marcha (sin carta pendiente): el bidón y su línea según la gasolina.
6. Con cualquier vista abierta, Daniel no anda; al cerrarla, sí. Esc abre la pausa y cierra la vista.

## Cómo probarlo en Unity (pieza 1)

1. Abrir el proyecto y esperar a que compile. Si hay errores en `Assets/Scripts/Vistas/`, son míos.
2. Play en `Bosque.unity`, jugar el prólogo hasta la tarjeta de Fred y pulsar E.
3. Al pasar al jueves por la mañana: dentro del negro debe oírse la manta, el muelle, el reloj, la respiración y el
   despertador o los golpes, antes de la tarjeta del día. La primera vez no se puede saltar.
4. Por la mañana, E sobre la puerta de la cabaña: negro, picaporte, viento, pasos en el porche, la puerta que se
   cierra; Daniel en el porche mirando al claro. Volver a entrar: pasos, puerta, cerrojo; Daniel dentro, a un paso de la
   puerta. **Comprobar que no aparece dentro de un mueble ni por debajo del porche** (coordenadas en `PonerAlOtroLado`).
5. Una noche con `noche_generador`: elegir «Salir a arrancarlo»: negro con la tranca, el frío, la gravilla y tres
   tirones; luego el texto del resultado.
6. En Valdara, llamar a una puerta con algo dentro y a otra sin nada: con algo, la puerta cede y empieza la
   conversación; sin nada, nadie abre y vuelve la calle.
7. Consola: cada negro deja `[Vistas] Negro «…» (variante…)`. Ninguno debe dejar la pantalla negra más de 4 s salvo
   cargando.

## Lo que no he podido comprobar

- Nada en Play: la mezcla (los volúmenes son a oído de papel), que el teletransporte de la puerta caiga bien, que el
  negro del sótano tape bien el cambio de imagen del diálogo (el diálogo sigue corriendo debajo: si se pulsa E en el
  negro, pasa la línea).
- La prueba automática del bosque no usa la puerta en los días; si la usara, ahora cruza en negro.
- Las vistas: cómo quedan las capas reducidas a 180 px de alto (las de transparencia pasan por `RetratosFog`, que hace
  `Graphics.Blit` a una `RenderTexture` ARGB32: debería conservar el alfa, pero no está visto), el tamaño de la letra
  del calendario y del rótulo de la tele a 1080p, y que la E que cierra una vista no use a la vez lo que hay delante
  (hay una espera de 0,4 s al abrir y Daniel queda bloqueado hasta que acaba el fundido de salida).
- Mientras una vista está abierta el motor no avanza (Daniel queda en `bloqueado`); si alguien la deja abierta más de
  90 s, el guardián del bosque libera a Daniel y el motor puede sacar una carta encima.

## Riesgos y peticiones

- **Puerta de la cabaña:** cambia cómo se sale y se entra en los días (ya no se ve abrirse). Si molesta,
  `"puertaCabana": false` en `transiciones.json` lo devuelve a como estaba.
- **Imágenes** (todas en `Assets/Resources/Retratos/`, 960 × 540, PNG; las capas con transparencia y el mismo encuadre
  que su fondo): las de la ventana (apartado 3), `calendario` (4), las de la tele (5), `bidon_*` y `espejo_*` (6).
- **Sonidos**: los de `faltan` en `transiciones.json` y `tele.json` (resumidos en los apartados 1 y 5).
- **Fuente manuscrita** libre en `Assets/Resources/Fuentes/Manuscrita.ttf`.
- **Modelos**: calendario colgado (30 × 42 cm), espejo de baño y su sitio en la cabaña.
- **Al coordinador:** revisar las líneas de Daniel de la ventana, el calendario, el bidón, el espejo y la tele; decidir
  quién pone `muerte_por_su_mano` (el círculo del 13) y si la voz del canal 5 en la tele debe dejar algo más que la
  bandera `tele_voz_canal5`.
