# Hilo guardado, menú y ejecutable (rama `claude/guardado-menu`, 1/12/2026)

Objetivo: el 14 de diciembre, un ejecutable de Windows jugable de principio a fin (del miércoles 11 a la madrugada del
domingo 15), con menú, continuar partida, vuelta tras la muerte, ajustes, aviso de contenido y el cierre de la demo.

**Escrito sin Unity.** Separación honesta:

| | Estado |
|---|---|
| Código escrito | Todo lo de este informe |
| Compilado | Contra esbozos hechos a mano de UnityEngine, Input System y UnityEditor (`tools/menu/ComprobarUnity`: Partida, Dialogo, Entorno, Integracion, Sonido, Valdara, Cabana, Infectados, Muerte, Pixel, Menu y `Assets/Editor/Build`), 0 errores. No es el compilador de Unity |
| Probado fuera de Unity | `tools/menu/PruebaGuardado` (.NET 8, motor y cartas reales): 11.583 comprobaciones, 2.380 cargas a mitad de partida en 300 partidas, 0 fallos. Simulador del motor (`tools/simulador_partida`): 0 avisos de datos y 200/200 guardar/cargar idénticos |
| Probado en Unity | **Nada.** Ni Play, ni aspecto, ni mando, ni la compilación del .exe |

Todo se comprueba con `bash tools/menu/comprobar.sh [partidas]` (sale con 0 si todo va bien).

## 1. Qué cambia para quien juega

1. **Menú principal** (escena nueva `Menu`): la torre de Daniel a media distancia en una niebla gris verdosa, con una
   sola luz cálida en la cabina que tiembla como una bombilla con poca corriente, árboles secos del kit, el mismo
   pixelado que el juego y el viento. Letra sobre la imagen, sin paneles: «THE FOG» en serif cursiva y debajo
   **Continuar** (con «Viernes, 13 de noviembre · Tarde» debajo), **Nueva partida**, **Ajustes**, **Si lo necesitas**
   (la tarjeta del 024 y el 112) y **Salir**. Grano de película y viñeta.
2. **Continuar** deja la partida donde estaba: escena (bosque o Valdara), día, fase, hora del reloj, luz, niebla,
   corriente de la torre, sitio y mirada de Daniel, la carta o el visitante que estaban esperando, el momento del día
   en la cabaña (la mañana esperando la furgoneta, de vuelta del pueblo…) y lo que lleva encima (diario, inventario,
   tablet, lo decidido con Fred). Entra con la tarjeta del día y un fundido.
3. **Nueva partida**: si ya hay una, pregunta (con «No» marcado). Luego, siempre, el **aviso de contenido** (texto del
   hilo finales en `finales.json`) y el prólogo. Cada partida nueva tiene una semilla distinta.
4. **Guardado dañado o de otra versión**: al entrar al menú se avisa («La partida guardada no se puede leer…» y el
   motivo entre paréntesis), Continuar no sale y Nueva partida aparta el archivo malo (`….apartado`) y empieza.
5. **Muerte**: al pulsar continuar en la pantalla de muerte se vuelve a **antes de la decisión que mató a Daniel**
   (no a la decisión, que mataría otra vez). Si el jugador cierra el juego en la pantalla de muerte, Continuar también
   vuelve ahí.
6. **Pausa** (Esc o Start): Reanudar, Ajustes, Si lo necesitas, Menú principal (pregunta) y Salir del juego (pregunta),
   con la misma letra sobre la vista congelada. En el bosque y en Valdara. También sobre la tarjeta final.
7. **Ajustes**: volumen, sensibilidad del ratón, pantalla completa, resolución, brillo y tamaño de los subtítulos
   (normales, grandes, muy grandes). Se guardan entre partidas. Todo con teclado (W/S/A/D, flechas, E/Intro, Esc),
   ratón (pasar por encima y clic; flechas ‹ › en los ajustes) y mando (cruceta o palanca, A, B).
8. **El cierre de la demo** (tras la madrugada del sábado), sobre negro: la tarjeta con la fecha y hasta tres líneas de
   lo que Daniel lleva encima; **la posdata de Sofía** si la escribió, en una hoja de papel con letra de máquina, y
   debajo dónde está la carta; la emisora: estática y la voz nueva de Varela según su tabla; fundido, «Continuará.» con
   los créditos, y vuelta al menú principal.

## 2. Cómo está montado

```
Assets/Scripts/Menu/
  Nucleo/GuardadoCompleto.cs   formato del guardado completo (versión 1) y del archivo (actual + anterior)
  Nucleo/LogicaGuardado.cs     leer/validar (válido, corrupto, otra versión), rotar, muerte, cargar en el motor, semilla
  Nucleo/CierreDemo.cs         qué enseña el cierre de la demo (tarjeta, posdata, Varela)
  GestorGuardado.cs            se instala solo; escribe el guardado completo tras cada guardado del motor; Continuar,
                               Nueva partida, volver al menú, muerte y vuelta; continuar en Valdara
  ReanudarBosque.cs            BosqueJuego (parcial): lo que el bosque guarda y cómo continúa
  CierreDemoBosque.cs          BosqueJuego (parcial): la secuencia del cierre
  PantallaCierre.cs            las hojas del cierre (IMGUI)
  MenuPrincipal.cs, MenuPausa.cs, PantallasMenu.cs, PintorMenu.cs (dibujo y entrada), AjustesJuego.cs (+ CapaBrillo,
  DatosMenu), FondoMenu.cs (cámara que respira, luz que tiembla)
Assets/Editor/Build/
  ConstructorMenu.cs           THE FOG → Compilar → Construir escena del menú (Assets/Scenes/Menu.unity)
  CompilarWindows.cs           THE FOG → Compilar → Windows / Poner escenas de la demo en Build Settings
Assets/Resources/Menu/menu.json    textos de servicio del menú
Assets/Resources/Menu/cierre.json  textos del cierre de la demo (del guion)
tools/menu/                    comprobar.sh, ComprobarUnity (esbozos propios, copia ampliada de los de integración y
                               cabaña) y PruebaGuardado (.NET)
```

### El guardado completo

- **Dos archivos por ranura** en `persistentDataPath`: `thefog_<ranura>.json` (el del motor, sin cambios de formato) y
  `thefog_<ranura>_completa.json` (el de este hilo). El completo lleva lo del motor (foto del inicio de la fase +
  acciones) y además: **la foto completa del estado al guardar**, la escena, la hora, el sitio y la mirada de Daniel,
  el momento de la cabaña y la memoria del bosque. Escritura segura (temporal y sustitución).
- **Por qué la foto completa:** el motor guarda la foto del inicio de la fase y repite sus acciones. Lo que cambian
  los diálogos, la cabaña y Valdara (efectos por el contrato, cartas marcadas a mano) no está en sus acciones y se
  perdía al cargar. Ahora: se repiten las acciones (vuelven la carta o el visitante en pantalla, los sorteos y la fila
  de la noche) y después `MotorPartida.CorregirEstado` pone el estado exacto del momento de guardar.
- **Copia de antes de cada decisión:** el archivo guarda `actual` y `anterior`. Cada guardado nuevo en el que cambió la
  partida (no solo el sitio de Daniel) pasa el actual a anterior.
- **Muerte:** cuando un cazador alcanza a Daniel (`DirectorCazadores.DanielAlcanzado`, que llega antes de que se guarde
  la decisión que mata) se bloquea el guardado (`ArranquePartida.GuardarBloqueado`): el último guardado es el de antes
  de la decisión. Si una pantalla de muerte sale sin ese aviso (otra causa futura) y hubo un guardado en los 8 s
  anteriores, se entiende que ese guardado lleva la decisión y se vuelve al anterior. El archivo queda apuntando al
  punto de vuelta en el momento de morir; al pulsar continuar se recarga la escena con ese punto
  (`GestorGuardado.CargarUltimoGuardado()`, pública).
- **Tregua de 3 s de infectados, quitada:** ya no hace falta. En su lugar, un alcance que llega mientras el motor
  repite un guardado (`MotorPartida.Repitiendo`) se ignora.
- **Guardado antiguo** (solo el archivo del motor): se continúa en el bosque al empezar la fase guardada.

## 3. Archivos tocados

Nuevos: los de `Assets/Scripts/Menu/`, `Assets/Editor/Build/`, `Assets/Resources/Menu/` y `tools/menu/`, este
informe y `docs/hilos/compilar.md`.

Compartidos, con `// Hilo menú:` en cada cambio:
- `Assets/Scripts/Partida/Nucleo/MotorPartida.cs`: `Repitiendo` (lectura) y `CorregirEstado(PartidaGuardada)`.
- `Assets/Scripts/Partida/ArranquePartida.cs`: evento estático `Guardada` y `GuardarBloqueado`.
- `Assets/Scripts/Entorno/BosqueJuegoFases.cs`: en `Start`, una línea (`ReanudarGuardado`, método parcial declarado ahí:
  sin la carpeta Menu no hace nada).
- `Assets/Scripts/Entorno/BosqueJuego.cs`: enganches estáticos `AbrirPausaExterna` / `PausaExternaAbierta`; `AbrirPausa`,
  `ActualizarPausa` y la tarjeta final los usan (sin ellos, la pausa de siempre).
- `Assets/Scripts/Entorno/BosqueInterfaz.cs`: `EscalaSubtitulos` (tamaño de los subtítulos).
- `Assets/Scripts/Integracion/EnganchePartida.cs`: en `FinDias`, el método parcial `CierreDeLaDemo` (sin él, la tarjeta
  de siempre).
- `Assets/Scripts/Infectados/DirectorCazadores.cs`: fuera la tregua de 3 s.
- `Assets/Resources/Cartas/noche_sola_sofia.json`: «Escribirle» congela la posdata en banderas `posdata_*` (solo
  efectos; los textos, sin tocar).
- `docs/coordinacion/HILOS.md`: fila del hilo.

Sin tocar: el contrato `IEstadoPartida`, `Assets/Scripts/Dialogo/`, el formato del guardado del motor. Sin `.meta`,
sin `.unity` ni `ProjectSettings` a mano (la escena del menú y Build Settings los hacen los scripts de editor).

## 4. Cómo probarlo en Unity, paso a paso

1. Abrir el proyecto y esperar a que compile. Si hay errores en `Menu/` o `Editor/Build/`, el esbozo mintió: apuntar
   archivo y línea y corregir el código.
2. `THE FOG → Valdara → 1` si no existe `Valdara.unity`. `THE FOG → Compilar → Construir escena del menú` y mirar la
   escena: torre, luz cálida, árboles, niebla. **Ajustar a ojo** en `ConstructorMenu.cs` (SitioTorre, SitioCamara,
   niebla) si el cuadro no funciona: es lo primero que hay que mirar.
3. `THE FOG → Compilar → Poner escenas de la demo en Build Settings`. Abrir `Menu.unity` y Play (con Bosque abierta,
   Play va directo al bosque, como siempre).
4. **Menú:** sin guardado, no sale Continuar. W/S, ratón y mando. Ajustes: cada fila cambia; el brillo se ve; volver.
   «Si lo necesitas» enseña la tarjeta del 024.
5. **Nueva partida** → aviso de contenido → prólogo. En la consola: «[Menú] Partida nueva, semilla N». Jugar hasta
   Fred y pasar la tarjeta: «[Menú]» no dice nada aún; tras la primera decisión del jueves,
   `persistentDataPath/thefog_partida_completa.json` existe.
6. **Esc en el bosque**: la pausa nueva. Menú principal → «Volver al menú» → sale Continuar con el día y la fase.
7. **Continuar**: tarjeta del día, Daniel donde estaba, la misma carta o los mismos golpes en la puerta. Consola:
   «[Menú] Partida continuada en el bosque: … · carta X». Repetir guardando: por la mañana antes de la furgoneta (debe
   seguir esperando la furgoneta), en Valdara (debe cargar el pueblo sin viaje y, al volver en furgoneta, el bosque
   sin prólogo) y de vuelta del pueblo (la tarde empieza al entrar en la cabaña).
8. **Muerte:** semilla fija (F8 en el menú, p. ej. 1234), buscar la muerte del hilo infectados («Salir a echar
   gasolina» con un cazador en la puerta, ver `docs/hilos/infectados.md`). Pantalla de muerte → continuar: se vuelve a
   la carta de antes, sin morir otra vez. Consola: «[Menú] Daniel muere. Se volverá a: …».
9. **Guardado corrupto:** cerrar Play, escribir basura en `thefog_partida_completa.json`, volver al menú: aviso, sin
   Continuar; Nueva partida aparta el archivo.
10. **Cierre:** jugar (o continuar) hasta la madrugada del sábado. Tarjeta, posdata si se escribió (`noche_sola_sofia`,
    «Escribirle»: noche a solas desde el viernes), emisora con Varela, «Continuará.», menú.
11. **Ejecutable:** `THE FOG → Compilar → Windows` y los pasos de prueba de `docs/hilos/compilar.md`.

## 5. Riesgos y lo que no he podido comprobar

1. **Nada visto en Unity.** El cuadro del menú (dónde cae la torre, la luz, la niebla) está puesto sin verlo: la altura
   de la luz se calcula con los límites del modelo. Fuentes y tamaños de letra, a ojo.
2. **Continuar en el prólogo no existe:** el motor empieza a guardar tras la conversación con Fred. Quien salga
   durante la noche del miércoles empieza el prólogo otra vez.
3. **En Valdara** se continúa en el sitio guardado, pero el reloj de luz del pueblo (`DiaValdara`) vuelve a empezar su
   tiempo (las paradas sí se conservan).
4. **Muerte por otra causa que no avise:** la regla de los 8 s es una aproximación. Lo correcto es que quien mate a
   Daniel llame antes a `DirectorCazadores.DanielAlcanzado` o a un aviso equivalente.
5. **La repetición del motor** puede desviarse si un efecto de fuera cambió qué carta salía (la foto completa corrige el
   estado, pero la carta en pantalla podría ser otra). La prueba con efectos de fuera al azar no lo ha visto en 2.380
   cargas.
6. **Hallazgo del motor:** las banderas derivadas del libro de memoria (p. ej. `sotano_abierto` ← `carta:abuelo_sotano`)
   solo se recalculan al aplicar un efecto; tras cargar ya salen al día. No cambia nada para el jugador.
7. **Subtítulos:** el tamaño solo cambia los del bosque (`BosqueInterfaz`), no las cartas ni el sistema de diálogos
   (`Dialogo/`, de otro hilo). No hay opción de quitarlos: no hay voces grabadas y quitarlos quitaría el texto.
8. **El aviso de contenido** (`PantallaAviso`, hilo finales) se cierra con espacio, Intro o A; no con clic.
9. **Build Settings:** la compilación deja solo Menu, Bosque y Valdara; los prototipos salen de la lista.
10. **Comprobaciones de otros hilos rotas antes de este hilo** (no son de aquí): `tools/integracion/comprobar.sh` no
    compila (falta Sonido en su lista), `tools/cabana` tampoco (`DegradacionEscena`), y `PruebaFlujo` da 12 errores de
    datos porque no carga `_memoria.json`. Por eso este hilo tiene sus propios esbozos en `tools/menu`.

## 6. Lo que pido al coordinador

1. **Textos del cierre que el guion no escribe** (`cierre.json`, categorías vacías): las líneas de «a quién le debe
   algo», «qué lleva del abuelo» y «con quién ha tratado»; las frases de «qué sabe Daniel» para las otras seis piezas
   (el guion solo da `p_torre` y `p_firma`); y dónde está la carta cuando la lleva Matías a León, cuando acaba en la
   carpeta de Mara (`pilar_retenida`) o cuando se quemó el sobre (hoja suelta). Mientras no estén, esas líneas no
   salen.
2. **`noche_sola_sofia`:** el resultado de «Escribirle» dice «La meto en un sobre sin sello», pero el guion dice que la
   posdata va en el sobre sellado (carta 5). Hay que reescribir ese resultado.
3. **Aprobar los textos de servicio** de `menu.json` (lista abajo).

### Textos de servicio nuevos (no son de la historia)

Menú: CONTINUAR · NUEVA PARTIDA · AJUSTES · SI LO NECESITAS · SALIR · PAUSA · REANUDAR · MENÚ PRINCIPAL · SALIR DEL
JUEGO. Preguntas: «Hay una partida empezada. Si empiezas otra, se pierde.» (NO / EMPEZAR OTRA) · «¿Volver al menú
principal? Se conserva lo guardado tras la última decisión.» (VOLVER AL MENÚ) · «¿Salir del juego? Se conserva lo
guardado tras la última decisión.» · «¿Salir del juego?» (SALIR). Avisos: «La partida guardada no se puede leer. Puedes
empezar una nueva.» · «La partida guardada es de otra versión del juego y no se puede continuar. Puedes empezar una
nueva.» · ENTENDIDO. Ajustes: AJUSTES · VOLUMEN · SENSIBILIDAD · PANTALLA COMPLETA · RESOLUCIÓN · BRILLO · SUBTÍTULOS ·
SÍ / NO · NORMALES / GRANDES / MUY GRANDES · VOLVER. Pies: «[W] [S] elegir [A] [D] cambiar [E] aceptar [ESC] volver» ·
«cruceta: elegir y cambiar A: aceptar B: volver». Semilla: «SEMILLA FIJA (depuración)» · «Números y [INTRO]. Vacío o
0: cada partida, una nueva. [F8] cerrar.» · «semilla fija N». Cierre: EMISORA · «[E] seguir» · «[E] menú principal».
Los créditos del final son los que ya estaban en `integracion.json` (`fin_pie`).

## 7. Lo que necesita una persona

- Abrir Unity y pasar el apartado 4 (unos 30 minutos) y la prueba del ejecutable de `compilar.md`.
- Tener instalado el módulo de compilación de Windows en Unity Hub.
- Decidir si `companyName` sigue siendo «Unity Technologies» antes de repartir el ejecutable: cambia la carpeta de los
  guardados.
