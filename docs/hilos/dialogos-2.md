# Hilo «Diálogos 2» (`claude/dialogos-2`)

Rama `claude/dialogos-2`, sobre `claude/demo-completa`. Sin PR. Encargo: apartado 12 del guion maestro (la pantalla de
diálogo enseña la imagen 2D; los diálogos D02, D03, D04, D06, D16, D17 y D18). D19 `umbral_radio` **no** se escribe:
su tratamiento está pendiente de aprobar.

**Nada de esto se ha visto en Unity.** Aquí no hay Unity: el código está escrito y compilado contra esbozos de
UnityEngine (`tools/dialogos_2/comprobar.sh`).

| Pieza | Escrito | Compilado (esbozos) | Probado en Unity |
|---|---|---|---|
| 1 · La pantalla de diálogo enseña la imagen (y las cartas, y la mirilla) | sí | sí | **no** |
| 2 · Diálogos D02, D03, D04, D06, D16, D17 y D18, y sus enganches | sí | sí (código); JSON con el comprobador y el simulador | **no** |

## 1. La imagen 2D

Decisión de Josemi: las conversaciones ocurren sobre una imagen 2D estática (guion maestro, apartado 6;
`docs/coordinacion/guion/IMAGENES.md`).

**Qué cambia para quien juega.** Al empezar una conversación que trae `"imagen"`, la pantalla se funde a negro en
0,4 s y entra la imagen a pantalla completa. Está reducida a la resolución baja del juego (180 px de alto, como
`PixelArtCamera`), se pinta con filtro Point y lleva el mismo grano y la misma viñeta que las cartas, así que parece del
mismo juego que el 3D. Si un nodo cambia de imagen (Elena sale del biombo, la versión infectada), hay un fundido
cruzado de 0,35 s. Al acabar, la imagen se va a negro y vuelve el mundo. El subtítulo (hablante en ámbar, etiqueta de
origen) y los pensamientos de Daniel se pintan encima de la imagen, abajo; el panel de opciones, encima, como antes.

- **Mirilla:** una imagen cuyo id empieza por `mirilla_` se ve dentro del círculo de la mirilla, arriba, sobre negro.
- **Si falta la imagen:** tarjeta oscura con el nombre del sitio (campo `"lugar"` del diálogo o
  `Assets/Resources/Retratos/lugares.json`, que da sitios y nunca nombres de personas). El diálogo funciona igual.
- **Sin `"imagen"`** (como `fred_porche`): todo como antes, con el mundo 3D detrás y las líneas en `BosqueInterfaz`.
- **Cartas con imagen** (las del grupo D de Valdara, y las que la traigan después, como `mirilla_ojo`): sale la imagen
  desde negro, se ve sola 0,9 s y entra la hoja encima (las teclas esperan a que entre). Si falta el archivo, la carta
  sale como siempre.
- **La puerta de noche:** al mirar por la mirilla, la imagen del visitante (`mirilla_<vecino>`, o
  `mirilla_<vecino>_infectado/_infectada` si lo está y existe) se ve dentro del círculo; lo que se nota va escrito
  abajo, sobre una franja oscura.

**Cómo está hecho.**

- `DialogoDatos`: campos `imagen` y `lugar` en el diálogo, `imagen` en el nodo y en la variante. La imagen de un nodo
  (o de su variante, que manda) se queda puesta hasta que otro nodo traiga la suya.
- `DialogoReproductor`: sigue la imagen y avisa a la vista con una interfaz aparte, `IDialogoVistaImagen`, para no
  romper otras vistas.
- `DialogoPantalla`: pinta imagen, transiciones, tarjeta oscura, mirilla, subtítulo y pensamientos sobre la imagen.
- `RetratosFog` (nuevo): carga `Resources/Retratos/<id>`, la reduce a la resolución del juego (`AlturaJuego`, 180)
  con `Graphics.Blit` a una `RenderTexture` Point, y comparte grano, viñeta y círculo con `PantallaPartida`.
- `PantallaPartida`: `MostrarCarta(…, imagen)` (parámetro opcional) e `ImagenMirilla(id)` para la puerta.
- `CartaDatos` (motor): campos `imagen` y `dialogo`. El motor no los usa; el simulador los ignora.
- `Assets/Resources/Retratos/LEEME.md`: tamaño (960 × 540), formato PNG y ajustes de importación (Point, sin mipmaps,
  sin compresión o de alta calidad).

**Archivos compartidos tocados** (todo marcado `// Hilo diálogos 2:`): `DatosPartida.cs` (dos campos),
`PantallaPartida.cs`, `EnganchePartida.cs` (una línea en la carta y otra en la puerta), `EnganchesPueblo.cs`,
`EngancheCabana.cs` y `EstanciaValdara.cs` (pasan `c.imagen` a la carta), `tools/valdara_degrada/ComprobarUnity/Externos.cs`
(el esbozo de `MostrarCarta` con el parámetro nuevo).

## 2. Los diálogos

Estado de cada texto: `escrito` (falta que el coordinador lo compare con su ficha y lo dé por `revisado`). Cada JSON lleva en
`_nota` lo que lee, lo que escribe y lo que es interpretación de este hilo. D19 `umbral_radio` **no se ha escrito**.

| Ficha | Archivo | Imagen | Dónde sale | Qué tiene |
|---|---|---|---|---|
| D02 | `Dialogos/fred_julian.json` | `fred_cocina`, `fred_escalon`, `fred_bar` | Jueves por la mañana en la cabaña (carta `dlg_fred_julian`, con Fred dentro o con la manta); viernes por la tarde si no salió (`dlg_fred_julian_tarde`); en el bar de Valdara si no le abrió (`degradacion.json`) | Tres aperturas, fondo por la cámara 03 (miró, no miró, borró; «¿Quién te lo mandó?»), decisión con 20 s, «¿El Juli?» con `d_juli`, Ducados «para luego» |
| D03 | `Dialogos/fred_plan.json` | `fred_cocina` / `fred_escalon` | Viernes por la mañana (`dlg_fred_plan`; pide que D02 haya salido y que Fred no se haya ido) | Cinco aperturas (Salcedo le ha preguntado, a tres con Matías, rica, pobre, «¿a qué hora la borraste?»), el 79 (`p_grisu`), la pierna (`p_pierna`), la lámpara (`p_niebla`), versión infectada |
| D04 | `Dialogos/fred_valla.json` | `fred_valla` | Sábado en Valdara, sitio «acordonada» (ya enganchado por `valdara-degrada`; la parada la cobra su enganche) | Llega tarde con `fred_va_solo`; el del cordón, Salcedo o Matías; decisión con 25 s; el casco con el nombre a punzón y la fiambrera llena («Juli» con `d_juli`) |
| D06 | `Dialogos/salcedo_manana.json` | `emisora` | Viernes y sábado por la mañana (`dlg_salcedo_manana`, `dlg_salcedo_manana_sabado`) | «Te llamé a las tres» (absorbe `eco_salcedo_llamo`), cuatro aperturas, la señal del día (pierna; calor y sin «cambio»), «¿Tú dónde has aprendido…?» con `d_mili`, la lista de los que faltan armada con la partida |
| D16 | `Dialogos/mara_llegada.json` | `mara_control` | Sábado por la tarde (`dlg_mara_llegada`): en el control si Daniel bajó, en la puerta de la cabaña si no | Todas las aperturas que se cumplan (lo que Daniel dejó saber), la ficha leída sin levantar la vista, aceptar / rechazar / engañar (falla si alguien que sabe la verdad está en sus manos) / callar, y una pregunta por cada cosa del abuelo |
| D17 | `Dialogos/puerta_hablar_<vecino>.json` (remedios, tomas, matias, pilar, elena, maruja, fred) | `mirilla_<vecino>` y su `_infectado/a` | La puerta de noche: «Hablar por la puerta», con la bombilla encendida, una vez por visita; luego se decide en la puerta del motor | Una pregunta (qué quieres · de dónde vienes · quién sabe · ponte en la luz · callar), sano o infectado, memorias de la ficha, «lo que saben» con testigos infectados. Fred: D02 desde fuera, más caro. Tomás: «¿Y la boca del Collado?» con `d_respira` |
| D18 | `Cartas/voz_canal5.json`, `Cartas/voz_trato.json` | `emisora_canal5` | Las cartas de siempre | La frase de la primera vez («Eso no es un radioaficionado…»), «Identifíquese. Indicativo y unidad.» con `d_mili` (la voz empieza a decir «Vértice» y se corta), Salcedo barre los canales con `salcedo_canales`. El resto de dependencias ya las había puesto el hilo `caminos` |

**Cómo se enganchan** (`Assets/Scripts/Dialogo/EngancheDialogos2.cs`, parte de `BosqueJuego`):

- **Cartas que son conversaciones.** Una carta con campo `dialogo` (`Cartas/dlg_*.json`) no sale en papel: se juega la
  conversación sobre su imagen y, al acabar, la carta se resuelve con su opción 0, que no hace nada (los efectos ya los
  puso el diálogo). El motor decide cuándo sale (fase, día, condiciones, obligatoria).
- **Las cartas que se sustituyen no se borran.** `fred_julian_1`, `fred_julian_2`, `fred_valla` y `eco_salcedo_llamo`
  llevan `!bandera:dlg_<id>`. Al empezar los días, la escena pone `bandera:dlg_<id>` por cada diálogo de este hilo que
  existe: las antiguas dejan de salir y las `dlg_*` empiezan a salir. Si se quita un JSON, vuelve la carta antigua.
  El simulador no pone esas banderas, así que sigue viendo las cartas antiguas (por eso el simulador no cambia).
- **La puerta de noche.** Opción nueva «Hablar por la puerta» (texto en `integracion.json`, `op_hablar`); al acabar,
  vuelven a llamar y se vuelve a la pantalla de la puerta con la mirilla ya mirada.
- **Contexto** de estas conversaciones: `infectado`, `expuesto` (el visitante), `bajo_hoy` (Daniel bajó hoy a Valdara),
  `en_puerta`, `sin_motor`.

**Archivos compartidos tocados en la pieza 2** (marcados `// Hilo diálogos 2:` o con nota en el JSON):
`EnganchePartida.cs` (un valor del enum, la propiedad `PantallaDiasAbierta`, una llamada en el arranque de los días, una
en la carta, dos en la puerta), `Resources/Integracion/integracion.json` (`op_hablar`), las cuatro cartas antiguas (una
condición y la nota), `voz_canal5.json` y `voz_trato.json`, y `Resources/Valdara/degradacion.json` (el bar lee también
`fred_rechazado`, porque `dejo_fuera_fred` se borra el jueves por la mañana en `manana_huellas`, y no sale si D02 ya se
dio).

## Comprobaciones hechas sin Unity

- `bash tools/dialogos_2/comprobar.sh`: compila Partida, Dialogo, Entorno, Integracion, Sonido, Valdara, Cabana y la
  prueba del bosque contra esbozos (0 errores) y pasa `comprobar_dialogos.py` sobre los 12 diálogos y las 6 cartas
  `dlg_*` (formato, grafo, a todos los nodos se llega, ≤ 8 palabras por opción, ≤ 3 frases por turno, gramática del
  motor, imágenes de `IMAGENES.md`, regla 2 + 1): **DIÁLOGOS BIEN**.
- `bash tools/valdara_degrada/comprobar.sh`: **TODO BIEN**.
- Simulador (`tools/simulador_partida`, 2.000 partidas): **0 errores de datos**, 0 avisos en juego, 200/200 guardados
  idénticos. Los dos «no válidos» de la lectura de otros datos (`@corriente` del escritorio y `rasgo:matias_donde`) ya
  estaban y no son de este hilo.

## Cómo probarlo en Unity (pieza 1)

1. Abrir el proyecto y esperar a que compile sin errores.
2. Poner una imagen de prueba cualquiera de 960 × 540 en `Assets/Resources/Retratos/tienda_remedios.png` con los ajustes
   del `LEEME.md`.
3. Valdara (escena suelta): ir a la tienda y pulsar E. Debe fundirse a negro, entrar la imagen pixelada con grano y
   viñeta, y las líneas de Remedios ir abajo, legibles; las opciones, encima.
4. Ir al dispensario (sin imagen): debe salir la tarjeta oscura con «EL DISPENSARIO» y el diálogo funcionar igual.
5. Bosque: la conversación de Fred en el porche (sin imagen) debe verse exactamente como antes.
6. Una carta con imagen (`valdara_bar` con `bar_velas.png`): imagen sola un momento, luego la hoja.
7. Puerta de noche con `mirilla_tomas.png`: al mirar, Tomás dentro del círculo y el texto abajo.

## Cómo probarlo en Unity (pieza 2)

1. Bosque, Play. Prólogo: abrir a Fred. Jueves por la mañana, tras el informativo y el parte de Salcedo, debe salir
   D02 sobre `fred_cocina` (o la tarjeta oscura «LA COCINA DEL CUARTEL»). Elegir «Mírala tú mismo»: el Land Rover de
   las 03:10. Repetir pasando la manta (escalón) y sin abrir (en Valdara, el bar).
2. Comprobar en el volcado del estado que aparecen `dlg_fred_julian`… y que **no** sale la carta `fred_julian_1`.
3. Jueves por la noche, con la bombilla del porche encendida: en la puerta debe salir «Hablar por la puerta». Elegir
   una pregunta; al acabar, vuelven a llamar y se decide como siempre. Con la bombilla apagada no debe salir.
4. Viernes por la mañana: D06 por la emisora (con la emisora apagada la noche anterior, primero «Te llamé a las tres»)
   y D03 en la cocina. Sábado: D06 sin «cambio»; en Valdara, la valla (D04) en el cordón; por la tarde, D16.
5. Con `d_mili` (mirar el petate), en `voz_canal5` debe salir «Identifíquese. Indicativo y unidad.».

## Lo que no he podido comprobar (pieza 1)

- Nada en Play: que `Graphics.Blit` desde `OnGUI`/carga funcione bien en URP con estas texturas, el tamaño real de los
  textos sobre la imagen a 1080p, cómo queda el panel de opciones sobre una imagen clara.
- La imagen no pasa por la paleta de 32 colores de `PixelArtCamera` (solo resolución, Point, grano y viñeta). Si se
  ve demasiado limpia al lado del 3D, el siguiente paso es pasarla por el mismo sombreador `TheFog/PixelPaleta`.
- La resolución baja es un número fijo (`RetratosFog.AlturaJuego = 180`), no se lee de la cámara.

## Lo que no he podido comprobar (pieza 2) y riesgos

- Nada en Play: el paso de carta a conversación y vuelta, que la pausa del motor espere bien, que Daniel quede quieto
  (va por `PantallaDiasAbierta`), el ritmo de las líneas.
- **Mara sale al entrar en la cabaña**, no en el control: la tarde empieza al volver. Si Daniel bajó, el texto la pone
  en el control, pero el momento es el de la vuelta a casa. Lo correcto es lanzarla en el negro de la vuelta, después de
  `furgo_control` (hilo cabaña).
- **Maruja no llega a la puerta**: no es vecina del motor (`Resources/Vecinos`). Su conversación existe, pero hace
  falta que el motor la traiga el sábado (con `eusebio_delatado` o trato con la voz).
- D03 sale por la mañana en la cabaña (la ficha dice «de día» sin decir dónde).
- Las banderas nuevas que nadie lee todavía: `lampara_porche` («cuenta como bombilla encendida aunque el generador
  falle»: debe leerla la puerta del motor o el hilo infectados), `soldado_torre`, `registro_cabana`,
  `entrego_cintas`, `cuaderno_entregado`, `fragmento_entregado`, `expediente_entregado`, `salcedo_sabe_cajas`,
  `salcedo_sabe_figura`, `media_p_voladura`, `<vecino>_rehuye_luz`, `hablo_puerta_<vecino>`.
- El simulador no juega los diálogos: sus efectos solo se han comprobado por gramática.

## Lo que pido al coordinador

1. **Imágenes que faltan en `IMAGENES.md`:** `mirilla_fred` (Fred a la puerta el jueves; D17 dice «se ve un círculo»)
   y una para el recado de Elena cuando no sube (un crío con su maletín; hoy se ve `mirilla_elena`).
2. **La palabra con la que contestan a `mensaje_turno`** (D18): sigue pendiente; no la he inventado.
3. **«Media pieza»** (`p_voladura` con «Identifíquese»): la he interpretado como bandera `media_p_voladura`, y la pieza
   entera si además vio las cajas (`vio_cajas`). Igual para Salcedo el sábado: da `p_pierna` si no la tiene.
4. Revisar las interpretaciones apuntadas en cada `_nota`: el soldado «Rubén, de Zamora» y que Mara no diga de dónde
   viene; las frases de los cinco testigos que la ficha no da (solo da la de `t_dosis`); lo que vio Matías arriba; la
   lista de Salcedo; dónde ocurre D03.
5. Que `fred_bajo_solo` cuente como `fred_se_fue` o `fred_muerto` (ya lo pedía el hilo `caminos`).

## Avisos

- `tools/integracion/comprobar.sh` y `tools/cabana/comprobar.sh` ya no compilaban antes de este hilo (les faltan
  carpetas o esbozos); `tools/dialogos_2/comprobar.sh` compila todo junto.
