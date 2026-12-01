# Hilo integración: motor de partida + bosque + diálogos (rama `claude/integracion`, 1/12/2026)

La demo ya va de principio a fin en la escena `Bosque`: la noche del miércoles 11 (la primera entrega, sin cambios),
la conversación con Fred en el porche y, sin cortar, los días del motor de partida desde el jueves 12 por la mañana
hasta la madrugada del sábado 14, con una tarjeta final que recoge lo que se ha decidido.

**Escrito sin Unity.** Separación honesta:

| | Estado |
|---|---|
| Código escrito | Todo lo de este informe |
| Compilado | Contra esbozos hechos a mano de UnityEngine, Input System y UnityEditor (C# 9): `Partida`, `Dialogo`, `Entorno`, `Integracion` y `Assets/Tests/BosquePruebaDriver.cs`, 0 errores. No es el compilador de Unity |
| Probado fuera de Unity | El bucle de días con el núcleo real del motor y los JSON reales: 1.000 partidas (200 por rama de Fred + sin conversación), con decisiones al azar, 0 fallos y 0 avisos |
| Probado en Unity | **Nada.** Ni Play, ni aspecto, ni sonido, ni mando |

## 1. Qué cambia para quien juega

1. **Fred.** Lo que se decide en la conversación (abrir, manta, no abrir, callar) va al estado de partida en el momento,
   por el contrato `IEstadoPartida`, y se nota días después: Fred dentro del cuartel o no, la cadena de Julián
   (`fred_julian_1` → `fred_julian_2` → `fred_valla`), las huellas del porche, la manta en los matices… La carta
   `fred_porche` del motor no sale repetida. Si Daniel no va a la puerta (o la conversación se corta), cuenta como
   «no hacer nada».
2. **Tras la tarjeta de Fred** (ahora con pie «[E] seguir») empieza el jueves 12. Cada fase (Mañana, Día, Tarde, Noche,
   Madrugada) entra con un fundido y una tarjeta con el día, la fase y la hora; Daniel aparece en el cuartel junto a la
   cama, mirando a la puerta; la luz, el color y la densidad de la niebla, la música y el lecho de sonido son los de esa
   hora, y la niebla global de la partida (0–5) la espesa y la ensucia hacia el gris amarillento. Si el generador se
   quedó seco de madrugada, no hay luz ni zumbido; si no queda leña, las brasas no suenan.
3. **Cartas.** Salen en una hoja de papel (la del diario) con el origen («LA EMISORA», «LAS CÁMARAS»…), el título y el
   texto con sus matices; las opciones, en el panel del kit, al lado, con el puntero rojo y la marcada en ámbar, igual
   que en la conversación de Fred. Las que no se pueden elegir salen apagadas. Tras elegir, el resultado se escribe en
   la misma hoja, a lápiz. Con prisa, la raya de tiempo se consume y la música se calla; si se agota, cuenta la opción
   «no hacer nada». Las alucinaciones llevan la tinta un pelo doble y el papel algo más verde, sin decirlo. Encima de
   todo, grano y viñeta: el bosque se sigue viendo detrás, apagado.
4. **La puerta de noche.** Llaman (cada vecino a su manera: Fred dos, pausa, dos; Remedios con la palma, muchos;
   Tomás un golpe con el cayado…). Daniel lo piensa, aparece la misión «La puerta» y los golpes se repiten cada 22 s.
   Hay que ir andando y usar la puerta (cerrada por dentro de noche). En la pantalla, casi negra, lo que se oye tras la
   puerta; las opciones: **Mirar por la mirilla**, Abrir, Pasarle una manta, No abrir. Si mira, un círculo de cristal
   sucio enseña las señales (o nada raro) y quién es; desde ahí puede **comprobar** señales (pilas, Elena por la
   emisora, el quinqué… lo que cueste lo cobra el motor) antes de decidir. Si duda, vuelven a llamar, sin echarle.
   Si no va en 95 s, dejan de llamar: para el motor, no abrió. Todas las consecuencias las calcula el motor.
5. **Madrugada.** Una hoja con lo que Daniel nota (la torre, la leña, el hambre, quién se fue, la niebla). Las
   entradas nuevas del diario del motor pasan al diario del juego (J), con su aviso.
6. **Final de la demo** (tras la madrugada del sábado 14): tarjeta «Sábado, 14 de noviembre de 1987» con hasta tres
   líneas de eco según el estado (Fred junto a la estufa, la torre a oscuras, la pierna…). Se guarda la partida.

Se guarda tras cada decisión (lo hace `ArranquePartida`) y justo después de pasar lo de Fred al motor.

## 2. Cómo está montado

```
Assets/Scripts/Integracion/
  Nucleo/DatosIntegracion.cs   datos de integracion.json (puentes, ambiente por fase, golpes, textos, matices del final)
  Nucleo/PuenteDialogos.cs     conversación → motor: efectos que faltan (por IEstadoPartida), carta vista y su cadena
  Nucleo/FlujoDias.cs          escucha al motor y pone en cola lo que hay que enseñar (fase, carta, visitante, madrugada)
  EnganchePartida.cs           parte de BosqueJuego (clase parcial, como EngancheFred.cs): crea el motor, representa cada paso
  PantallaPartida.cs           las pantallas (carta, puerta con mirilla, hoja) y sus teclas
Assets/Resources/Integracion/integracion.json   todo lo ajustable y todos los textos nuevos
tools/integracion/             ComprobarUnity (esbozos), PruebaFlujo (simulación del bucle) y comprobar.sh
```

- **El motor manda.** `FlujoDias` no decide nada: llama a `MotorPartida.Continuar()` cuando la escena queda libre y
  encola lo que el motor anuncia por sus eventos. Las decisiones van a `ElegirOpcion`, `AgotarTiempo`, `Comprobar`,
  `Abrir`, `DarManta` y `NoAbrir`. El núcleo es C# puro: lo usan Unity y la prueba de fuera.
- **El motor nace al empezar la escena** (`BosqueJuego.Start` → `PrepararPartida`): si no hay `ArranquePartida`, se
  crea uno con `empezarAlArrancar = false`. Así `ServicioPartida.Estado` existe cuando habla Fred y sus efectos llegan
  al estado de verdad; el motor arranca (`Empezar`) después de pasar el puente, para que la foto del guardado de la
  primera fase ya lo lleve.
- **Puente de Fred** (`integracion.json → puentes`): por rama, los efectos que pide el motor y la conversación no pone
  (abrir: `vecino:fred:entra`, `medida:animo+1`, `bandera:fred_dentro_d1`; no abrir / callar: `dejo_fuera_alguien`,
  `dejo_fuera_fred`, y `fred_espero` al callar) y la opción de `fred_porche` cuya cadena se respeta. Sin conversación:
  los efectos completos de «[No hacer nada]» de la carta.
- **Demo hasta el sábado 14:** `diaFinDemo: 3`. Con `5` se juega hasta el lunes 16 y la tarjeta cambia.
- **Sin el JSON de integración o sin cartas**, todo sigue como antes: la entrega acaba en la tarjeta de Fred.

## 3. Archivos tocados

Nuevos:
- `Assets/Scripts/Integracion/EnganchePartida.cs`, `Assets/Scripts/Integracion/PantallaPartida.cs`
- `Assets/Scripts/Integracion/Nucleo/{DatosIntegracion,PuenteDialogos,FlujoDias}.cs`
- `Assets/Resources/Integracion/integracion.json`
- `tools/integracion/{comprobar.sh,.gitignore,nuget.config}`, `tools/integracion/ComprobarUnity/{ComprobarUnity.csproj,Esbozos.cs,Esbozos2.cs}`,
  `tools/integracion/PruebaFlujo/{PruebaFlujo.csproj,Program.cs}`
- Este informe.

Compartidos, con `// Hilo integración:` en cada cambio:
- `Assets/Scripts/Entorno/BosqueJuego.cs`: valor `Dias` al final de `Fase`; `PuertaBloqueada` → `PuertaDias()` en los
  días; `HoraTexto` → `HoraDias()`; Daniel quieto con la pantalla de la partida abierta; `ActualizarDias()` en `Update`
  (tras la conversación); el guardián de cinemáticas no lanza la tarjeta final durante los días.
- `Assets/Scripts/Entorno/BosqueJuegoFases.cs`: `Start` llama a `PrepararPartida`; `Final` pone el pie «[E] seguir» y
  llama a `SeguirConLosDias`.
- `Assets/Tests/BosquePruebaDriver.cs`: tras la foto `30_final`, `LosDias()` juega los tres días (ver §4).
- `docs/coordinacion/HILOS.md`: fila del hilo.

Sin tocar: el contrato `IEstadoPartida.cs`, el motor (`Assets/Scripts/Partida/`), el sistema de diálogos
(`Assets/Scripts/Dialogo/`), `BosqueInterfaz*.cs`, `BosqueGuion.cs`, las cartas y los vecinos. Sin `.meta` ni `.unity`.

## 4. Cómo probarlo en Unity, paso a paso

1. Abrir el proyecto en Unity 6000.6.8f1 y esperar a que compile. Si hay errores en `Integracion/`, el esbozo mintió:
   apuntarlos (archivo y línea) y corregir el código.
2. Escena `Assets/Scenes/Bosque.unity` (no hace falta reconstruirla: el motor se crea solo). Entrar en Play. En la
   consola deben salir «[Partida] 35 cartas, 6 vecinos, 0 avisos de datos» y «[Integración] Motor preparado…», y
   ningún «[Integración] Datos: …».
3. Atajo para llegar antes: **F9** (dormir), **F12** (ante el cuartel con el encargo hecho), entrar, esperar a Fred y
   usar la puerta. Hablar con Fred y elegir una rama.
4. Tras la tarjeta de la rama, **E**. Comprobar: tarjeta «Jueves, 12 de noviembre de 1987 / Mañana · 08:10»; Daniel
   junto a la cama; luz de día con niebla sucia; reloj de arriba en 08:10 y avanzando.
5. **Cartas:** se ve la hoja de papel con las opciones al lado; 1–4, W/S, flechas y E funcionan; con mando, cruceta y A.
   Tras elegir, el resultado a lápiz y «[E] seguir». En `fred_julian_1` (jueves por la tarde) mirar que la cadena de
   Fred sigue según la rama. Una carta con prisa (`puerta_dos_golpes`, `voz_trato`, `dilema_dosis`): raya de tiempo,
   música que se calla y, si se deja correr, opción por defecto.
6. **Noche:** golpes en la puerta, pensamiento «Llaman a la puerta.», misión. Ir a la puerta y usarla: pantalla oscura;
   «Mirar por la mirilla» enseña el círculo con las señales y el nombre; comprobar una señal (gasta lo suyo); abrir,
   manta o no abrir. Repetir una noche sin ir a la puerta: a los 95 s, «Dejan de llamar…».
7. **Madrugada:** hoja con el informe; E la cierra. Abrir el diario (J): están las entradas nuevas del motor.
8. Tras la madrugada del sábado 14: tarjeta final con los ecos. Mirar en `persistentDataPath/thefog_partida.json` que
   se guardó.
9. **Prueba automática:** `THE FOG → Bosque → 5` (solo el final, con F12) o `→ 4` (entera; ahora tarda unos 6–8 min
   más). Debe acabar sin fallos y añadir, entre otras: «la conversación con Fred deja sus efectos en el estado de
   partida», «el puente mete a Fred en el cuartel», «la carta fred_porche queda vista», «la demo llega a su final»,
   «las fases salen en orden» y las capturas `31_dias_titulo_fase` a `35_dias_madrugada` y `40_fin_demo` en
   `docs/capturas/primera_entrega/`.
10. Fuera de Unity, cuando se toque el núcleo o los JSON: `bash tools/integracion/comprobar.sh` (necesita .NET 8).

## 5. Lo que no he podido comprobar (y riesgos)

- **Nada visto ni oído.** Valores de luz y niebla por fase (`integracion.json → fases`) puestos a ojo, sin ver la
  escena: es lo primero que hay que ajustar (sin tocar código). El día puede quedar demasiado claro o raro en una
  escena montada para la noche.
- **El tamaño de la hoja y del panel a 540 px**, el texto de la mirilla dentro del círculo, solapes con pensamientos.
- **Las fuentes** se toman de `BosqueInterfaz`; si faltan, salen las de serie.
- **Las cartas salen solas** en las fases de día, aunque Daniel esté fuera: no están atadas a un sitio (la radio, el
  monitor). Es lo más sencillo y seguro; atarlas a objetos es el siguiente paso si se quiere.
- **Los vecinos que entran no se ven**: no hay modelos de Remedios, Tomás, Matías, Pilar ni Elena, y Fred se oculta
  (norma: no se sustituyen por nada). Lista para pedir, si se quieren dentro del cuartel: cinco personajes de 1,55–1,85 m
  con ropa de 1987 (Remedios: bata y abrigo; Tomás: zamarra de borrego, cayado y perro; Matías: mono de Vértice y
  cazadora; Pilar: abrigo de ciudad y cuadernos; Elena: abrigo y maletín), postura sentada junto a la estufa y de pie.
- **La mirilla no deja huella en el estado**: mirar o no solo cambia lo que sabe el jugador. Se podría poner una
  bandera, pero se perdería al cargar a mitad de fase (el guardado repite las acciones del motor, y mirar no es una
  de ellas). Ver propuestas.
- **No se carga partida al abrir la escena**: siempre empieza por el prólogo. Los guardados se escriben pero el bosque
  aún no ofrece «continuar».
- **Semilla:** cada partida, una distinta (`ArranquePartida.semilla = 0`); la prueba automática no siempre ve las mismas
  cartas.
- El campo `sonido` y `ambiente` de cada carta (descripciones) no se reproducen: cada tipo de carta tiene un sonido
  propio (golpes, estática, clic, racha) y nada más.

## 6. Propuestas para el motor y el contrato (no he cambiado ninguno)

- **Contrato `IEstadoPartida`:** no necesita cambios para esto.
- **Motor:** un `MotorPartida.ResolverFuera(cartaId, opcion, aplicarEfectos: false)` que marque la carta como vista y
  abra su cadena. Hoy `PuenteDialogos` lo hace tocando `EstadoPartida.cartasVistas` y `pendientes` (públicos, pero son
  del motor).
- **Motor:** una acción «mirar» en la puerta (`PuertaNoche.Mirar`, anotada en el guardado como las demás) para que
  mirar o no por la mirilla pueda tener eco (una bandera `miro_<vecino>`) sin romper la carga.
