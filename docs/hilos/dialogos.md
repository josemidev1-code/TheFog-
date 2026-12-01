# Hilo de diálogos (rama `claude/dialogos`, 1/12/2026)

Sistema de conversaciones con decisiones, dirigido por datos, y la conversación de Fred en el porche enganchada al
final de la primera entrega. **Escrito sin Unity: no se ha compilado en el editor ni probado en Play.**

## Qué hay

### Sistema (`Assets/Scripts/Dialogo/`)
- `DialogoDatos.cs`: formato JSON (se lee con `JsonUtility` desde `Resources/Dialogos/<nombre>.json`) y validación
  del grafo (ids repetidos, saltos a nodos que no existen, nodos sin salida, opción por defecto inexistente). Los
  problemas salen como avisos `[Dialogo]` en la consola al cargar.
- `DialogoReproductor.cs`: recorre la conversación. Por nodo:
  - `hablante`, `texto`, `origen` (etiqueta pequeña, p. ej. «TRAS LA PUERTA»), `pensamiento` (Daniel, sin caja),
    `segundos` (0 = según la longitud);
  - `condiciones`: si no se cumplen, el nodo no sale (recuerdos de decisiones anteriores);
  - `variantes`: [{condiciones, texto, hablante}], la primera que se cumpla cambia el texto (según medidas);
  - `desvios`: [{condiciones, siguiente}], saltos antes de decir nada;
  - `opciones`: [{id, texto, condiciones, efectos, siguiente}]; `tiempo` (s) y `porDefecto` (id): si no se elige a
    tiempo se elige esa opción (o la última visible, por costumbre «[No decir nada]"). Se ve una raya que se consume
    y se pone roja al final;
  - `efectos`, `accion` (avisos a la escena, varios separados por comas), `siguiente`;
  - `ambiente`: etiquetas descriptivas de sonido/atmósfera (`respiracion`, `tarareo`, `ropa_humeda`,
    `niebla_rendija`, `golpe`, `pasos_cojos`, `silencio_largo`), que salen por el evento `AlAmbiente` para que otra
    capa las haga sonar. Hoy solo suena `golpe`; el resto se apunta en la consola del editor;
  - `final` (id de rama) con `anotacion` {fecha, texto} y `tarjeta` {titulo, cuerpo con `{hora}`, pie}.
  - Condiciones y efectos: gramática de `TheFog.Partida.IEstadoPartida` (no se ha tocado), con `ServicioPartida`.
    Extensión solo de diálogos: `contexto:<id>` / `!contexto:<id>`, que responde quien abre la conversación.
  - **Sin `ServicioPartida.Estado`** funciona: los efectos no hacen nada, las banderas puestas en la misma
    conversación se recuerdan, el resto de condiciones de líneas y opciones se dan por cumplidas (lo que dice el
    contrato) y las de las variantes no (sale el texto base).
  - Teclas con `PInput` (teclado y mando): 1–4 elige; flechas arriba/abajo, W/S o cruceta mueven la marca;
    E / Intro / Espacio / botón A confirman o pasan la línea. Las líneas también pasan solas. La tecla que abre la
    conversación no cuenta, y nada se salta en los primeros 0,35 s.
  - API para código y pruebas: `Empezar`, `Elegir(i)`, `Avanzar`, `Cortar`, `Activo`, `EsperandoEleccion`,
    eventos `AlAccion`, `AlAmbiente` y `AlTerminar(DialogoResultado)` (rama, anotación, tarjeta, efectos, elecciones).
- `DialogoPantalla.cs`: la vista. Las líneas van por `BosqueInterfaz` (mismo subtítulo con hablante y etiqueta, mismos
  pensamientos), así que no se ha tocado la interfaz. Las opciones van en un panel del kit (`UI/fog/panel`) encima del
  subtítulo, marcada en ámbar con el puntero rojo, número, pie de teclas (de los datos) y raya de tiempo. Sin
  `BosqueInterfaz` dibuja también la línea en una caja sencilla.
- `EngancheFred.cs`: parte de `BosqueJuego` (clase parcial) con todo el enganche: arranque de la conversación,
  contextos (`vio_pista`, `camino_visto`, `hay_corriente`), acciones de escena (`cerrojo`, `abrir_puerta`,
  `cerrar_puerta`, `ventana`, `golpes`, `negro`, `ocultar_fred`), cierre (negro → página del diario de la rama → tarjeta
  de la rama) y una red si la conversación se cuelga.

### La conversación (`Assets/Resources/Dialogos/fred_porche.json`)
29 líneas, escritas contra `coord/CALIDAD.md` (secciones 1–3): el mal rollo sale de lo que se oye y se intuye a
través de la puerta —la niebla que entra por la rendija «como agua», la respiración, el tarareo mientras espera, el
abrigo empapado sin haber llovido, los dedos helados, que sepa que Manuel bajaba al sótano de noche— sin confirmar
nunca si Fred está bien. Subtexto (Fred no dice que tiene miedo; pregunta dos veces si Daniel ha
mirado las cámaras; saca un Ducados y no lo enciende), máximo tres frases por turno, opciones-actitud de ≤ 8 palabras.
Fred **no dice el nombre de Julián** salvo si Daniel le abre (ahí se rompe). Recorrido:
1. Daniel contesta a los golpes o se calla (**15 s**; callar = Fred vuelve a golpear: «La luz se ve desde el cruce»).
2. Fred se presenta por Manuel y pregunta por las cámaras. Si Daniel se fijó en la cámara 03 (`contexto:vio_pista`),
   lo piensa y tiene una pregunta más.
3. Una pregunta (pista / «por ahí no baja nadie» / la pierna / callar), cada una con su respuesta.
4. Decisión con **20 s**: abrir · manta sin abrir (`recurso:mantas>=1`) · no abrir · **[No decir nada]** (por defecto).

| Rama | Efectos | Reacción inmediata | Eco (para el motor) |
|---|---|---|---|
| abrir | fred+2, pueblo+1, exposicion+1, `fred_dentro`, `fred_dijo_nombre` | la niebla entra a ras de suelo; dice «Julián» | Fred dentro del cuartel |
| manta | fred+1, mantas−1, `fred_manta` | «Huele a leña. A casa.»; se queda en el porche | volver días después con la manta (o sin ella) |
| rechazado | fred−2, pueblo−1, `fred_rechazado` | «Tu abuelo me habría abierto. O no.» | huellas en el porche que se alejan cojeando |
| silencio | fred−3, pueblo−1, `fred_rechazado`, `fred_silencio`, `fred_encargo` | vuelve a golpear y deja un recado para el hijo | Daniel tiene un recado para Julián |

Otras: callar ante los golpes o ante la pregunta, fred−1; `fred_conto_barrera` si cuenta lo de la barrera de Vértice; `fred_sabe_sotano` si, ante el silencio de Daniel,
Fred menciona que Manuel bajaba al sótano de noche.
Variante de ejemplo: con `medida:exposicion>=2`, Fred le nota mala cara a Daniel.
Cada rama deja su entrada de diario («Jueves, 12 de noviembre. La puerta») y su tarjeta final.
Lo que depende del canon propuesto (Fred minero de la siete con Manuel, cojo desde 1979, su hijo en el turno de noche,
guardias de Vértice en la barrera) está apuntado en la `_nota` del JSON.

## Archivos tocados
- Nuevos: `Assets/Scripts/Dialogo/{DialogoDatos,DialogoReproductor,DialogoPantalla,EngancheFred}.cs`,
  `Assets/Resources/Dialogos/fred_porche.json`, este archivo.
- `Assets/Scripts/Entorno/BosqueJuego.cs`: `PuertaBloqueada` arranca la conversación (sin JSON, final de siempre);
  Daniel congelado mientras se conversa; en conversación `Update` no usa ni abre nada. Comentarios `// Hilo diálogos:`.
- `Assets/Scripts/Entorno/BosqueJuegoFases.cs`: `Final(DialogoResultado rama = null)` con la tarjeta de la rama (sin
  cerrojo ni susto tras la conversación); «No se va. Sigue ahí» no sale en mitad de la conversación.
- `Assets/Tests/BosquePruebaDriver.cs`: tras pulsar E en la puerta comprueba que empieza la conversación y que Daniel
  queda quieto, pulsa `1` en cada elección (captura `29b_conversacion_opciones`), cierra el diario con E y comprueba
  que la rama es «abrir» antes del final.
- No se ha tocado `FredLlegada.cs`, `BosqueInterfaz*.cs`, `BosqueGuion.cs` ni el contrato. No hay `.meta` nuevos
  (Unity los crea al importar).

## Cómo probarlo en Unity
1. Abrir el proyecto y esperar a que compile (o `bash tools/compilar_sin_unity.sh`, debe acabar en `COMPILA`).
   Si sale un aviso `[Dialogo] fred_porche: …` al llegar a la puerta, el JSON tiene un problema.
2. Escena `Bosque`, Play. En el editor, de madrugada, **F12** deja a Daniel ante el cuartel con el encargo hecho.
3. Entrar: Daniel cierra; Fred llega y da dos golpes. Ir a la puerta y pulsar **E**.
4. Comprobar: sale el panel de opciones con la raya de tiempo; Daniel no anda ni gira; 1–4, W/S, flechas y E
   funcionan; con mando, cruceta y A. Dejar correr el tiempo: se elige «[No decir nada]» y Fred vuelve a golpear.
5. Repetir con cada rama (abrir: se abre la puerta y funde a negro; manta: suena la ventana; no abrir / callar:
   negro y Fred desaparece). Al final: página del diario de la rama (E la cierra; sola a los 45 s) y tarjeta distinta.
6. Prueba automática: `THE FOG → Bosque → 5` (solo el final) o `→ 4` (entera). Debe seguir sin fallos y añadir
   «empieza la conversación con Fred», «Daniel no se mueve» y «acaba en la rama abrir».

## Lo que no he podido comprobar
- Que compile en Unity 6: solo lo he compilado con Roslyn contra unos esbozos de UnityEngine hechos a mano (sin errores
  en los archivos nuevos ni en las líneas tocadas). La prueba (`Assets/Tests`) no la he compilado.
- Nada en Play: aspecto del panel a 540 px, solapes con el subtítulo y los pensamientos, que la puerta al abrirse no
  atraviese a Fred, el ritmo de las líneas, la raya de tiempo.
- La conversación no tiene voz: Fred habla en silencio (falta un sonido de «voz apagada tras la puerta»).
- Con la rama «abrir», mientras se ve el diario (sin negro, con el velo del diario) Fred ya está oculto y la puerta
  cerrada: hay que ver si queda bien.
- Si el final por tiempo (75 s tras los golpes sin ir a la puerta) debería contar como «callar»: ahora sale la tarjeta
  de siempre, sin efectos.
- `Assets/Scripts/Partida/Contrato/IEstadoPartida.cs` estaba sin seguimiento en esta carpeta; va en el commit tal cual,
  sin cambios.
