# Hilos de trabajo de THE FOG

Estado a 1/12/2026. Las 14 ramas `claude/*` publicadas están incorporadas en `main`, incluidos los commits de los PR #4–#7. El [relevo del proyecto](../../RELEVO.md) recoge la comprobación de la fusión y el orden para probarla en Unity.

| Rama | Qué hace | Carpetas propias | Estado | Informe |
|---|---|---|---|---|
| `claude/dialogos` | Sistema de conversaciones por datos (opciones, tiempo límite, condiciones, variantes, ambiente) y conversación de Fred en el porche con 4 salidas, diario y tarjeta final por rama | `Assets/Scripts/Dialogo/`, `Assets/Resources/Dialogos/` (+ cambios mínimos en `BosqueJuego.cs`, `BosqueJuegoFases.cs`, `BosquePruebaDriver.cs`) | Escrito, compilado contra esbozos. Falta Unity | `docs/hilos/dialogos.md` |
| `claude/motor-eventos` | Estado de partida (medidas, recursos, niebla, semilla, guardado), baraja de cartas de evento, puerta con 6 vecinos, madrugada, 32 cartas y simulador de 1.000 partidas | `Assets/Scripts/Partida/` (menos `Contrato/`), `Assets/Resources/Cartas/`, `Assets/Resources/Vecinos/`, `tools/simulador_partida/` | Núcleo compilado y simulado con .NET 8 (35 cartas, medida `animo` incluida). Falta Unity y conectarlo a la interfaz | `docs/hilos/motor.md` |
| `claude/valdara` | Constructor de la escena Valdara (apagón, niebla, sodio, vida detenida, puertas llamables, anclas, siluetas, puntos de sonido) y comprobación | `Assets/Editor/Valdara/`, `Assets/Scripts/Valdara/` (+ una línea en `PlayArrancaJuego.cs`) | Escrito, compilado contra esbozos. Modelos colocados sin verlos | `docs/hilos/valdara.md` |
| `claude/finales-muertes` | Guion de los 20 finales + finales de perdición de Daniel, cinta del abuelo, sistema de pantallas de muerte y 15–20 muertes | `Assets/Scripts/Muerte/`, `Assets/Editor/Muerte/`, `Assets/Resources/Finales/`, `Assets/Resources/Muertes/` | Terminado y subido (sin PR todavía). Lógica pura compilada con .NET y 61 comprobaciones sobre los JSON; el resto, contra esbozos. 20 finales, 4 de perdición, 19 muertes, cinta del abuelo. Necesita el contrato de `claude/motor-eventos` al fusionar. P4 (decisión de quitarse la vida) pendiente de aprobar el tratamiento | `docs/hilos/finales.md` |
| `claude/sonido` | Pasos con reverberación por espacio y capas, «pasos que no coinciden», silencio dinámico, 82 sonidos generados, ganchos de ambiente | `Assets/Scripts/Sonido/`, `Assets/Resources/Audio/Inquietante/`, `tools/prepara_audio_inquietante.py` (+ mínimo en `BosqueSonido.cs`) | Terminado y subido (sin PR todavía). Escrito, compilado contra esbozos; nadie lo ha oído. Los 82 WAV ya están en `main` por LFS. Para reproducirlos se usa `python tools/prepara_audio_inquietante.py Assets/Resources/Audio` | `docs/hilos/sonido.md` |
| `claude/integracion` | Une motor de partida, bosque y diálogos: la demo va del miércoles 11 al sábado 14 (fases del motor en la escena, cartas en papel, puerta de noche con mirilla, madrugada, puente de la conversación de Fred al estado, final con ecos) | `Assets/Scripts/Integracion/`, `Assets/Resources/Integracion/`, `tools/integracion/` (+ mínimo en `BosqueJuego.cs`, `BosqueJuegoFases.cs`, `BosquePruebaDriver.cs`) | Escrito; compilado contra esbozos (0 errores); bucle simulado fuera de Unity (1.000 partidas, 0 fallos). Falta Unity | `docs/hilos/integracion.md` |
| `claude/cabana-furgoneta` | Mañana en la cabaña (siempre se empieza allí; tele con noticias, radio, diario), furgoneta con pantalla en negro y sonido hasta Valdara, vuelta y noche encerrado | `Assets/Scripts/Cabana/`, `Assets/Resources/Cabana/` | Base y canon incorporados; implementación pendiente | `docs/hilos/cabana-furgoneta.md` |
| `claude/infectados` | Infectados de día (personas que hablan, con señal que los delata) y fase cazadora de noche o a oscuras (mirada de dos segundos y carrera a cuatro patas), tope de infectados y probabilidad por día | `Assets/Scripts/Infectados/`, `Assets/Resources/Infectados/` | Base y canon incorporados; implementación pendiente | `docs/hilos/infectados.md` |
| `claude/valdara-degrada` | Estado de Valdara por día: casas cerradas, cuerpos, hombres de Vértice con trajes, ejército acordonando; enganche de puertas llamables y anclas | `Assets/Scripts/Valdara/Degradacion/`, `Assets/Resources/Valdara/` (+ mínimo en `Assets/Editor/Valdara/`) | Base y canon incorporados; implementación pendiente | `docs/hilos/valdara-degrada.md` |
| `claude/animo` | Ánimo de Daniel en la escena: pensamientos a solas, escena de decisión cuando se hunde con la opción de la radio | `Assets/Scripts/Animo/`, `Assets/Resources/Animo/` | Base y canon incorporados; implementación pendiente | `docs/hilos/animo.md` |
| `claude/guardado-menu` | Continuar partida guardada, menú principal y de pausa, ajustes, aviso de contenido y ejecutable de Windows | `Assets/Scripts/Menu/`, `Assets/Editor/Build/`, `Assets/Resources/Menu/` | Base y canon incorporados; implementación pendiente | `docs/hilos/guardado-menu.md` |
| `claude/coordinacion` | `CLAUDE.md`, canon, listón de calidad y este archivo | `CLAUDE.md`, `docs/coordinacion/` | Hecho | — |

## Guion maestro (1/12/2026)

El coordinador diseña cada diálogo y cada evento en `docs/coordinacion/GUION_MAESTRO.md` (estrategia, piezas de la verdad, memoria, infectados, personajes, caminos a los finales) y en `docs/coordinacion/guion/` (`DIAS.md`, `DIALOGOS.md`, `EVENTOS.md`). Está diseñada la demo entera (del miércoles 11 a la madrugada del domingo 15): 19 diálogos y 26 eventos (25 nuevos y uno recolocado), más la revisión de las 35 cartas. Pendiente de que Josemi apruebe las ocho propuestas del apartado 11. El reparto por hilo está en el apartado 12.

Los seis hilos de implementación (`cabana-furgoneta`, `infectados`, `valdara-degrada`, `animo`, `guardado-menu`, `caminos`) se pararon a las 05:00 del 1/12 por el límite de uso de la cuenta, casi sin trabajo guardado. Se retoman de tres en tres sobre `main` (`9b9fa40`), guardando en cada paso.

## Comprobaciones pendientes

- Probar en Unity el prólogo del Bosque y la demo por días. El prólogo usa la conversación animada del Bosque; el prototipo por JSON se conserva como alternativa.
- Escuchar en Play los 82 WAV del hilo de sonido, ya generados e incorporados por Git LFS.
- Generar y comprobar la escena de Valdara. Revisar las propuestas de canon pendientes con Josemi.

## Integraciones pendientes entre ramas
- Diálogos → sonido: que `AlAmbiente` del reproductor de diálogos llame a `SonidoAmbiente.Reproducir(etiqueta, posición de la puerta)`.
- Sonido → torre: reproducir `extractores` bajo la torre mientras haya corriente.
- Valdara → diálogos y cartas: enganchar `PuertaLlamable.AlLlamar` y las anclas.
- Muertes → motor: suscribirse a `PantallaMuerte.AlContinuar` para cargar el último guardado; bloquear la entrada de `BosqueJuego`, `EntornoWalker` y `BosqueInterfaz` mientras `PantallaMuerte.Activa` o `PantallaAviso.Activa`; crear los puntos `PuntoMuerte_*` en los constructores; poner las banderas nuevas de `docs/hilos/finales.md` (apartado 2).
