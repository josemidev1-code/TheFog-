# Hilos de trabajo de THE FOG

Estado a 1/12/2026 (revisión del coordinador). PR abiertos sin fusionar: #4 coordinación, #5 motor, #6 diálogos, #7 Valdara; las cuatro se fusionan con `main` sin conflictos en ese orden. `bosque-jugable` ya está dentro de `main`. Cada hilo trabaja en su rama y en sus carpetas para no pisarse. Nada de esto se ha probado en Unity todavía.

| Rama | Qué hace | Carpetas propias | Estado | Informe |
|---|---|---|---|---|
| `claude/dialogos` | Sistema de conversaciones por datos (opciones, tiempo límite, condiciones, variantes, ambiente) y conversación de Fred en el porche con 4 salidas, diario y tarjeta final por rama | `Assets/Scripts/Dialogo/`, `Assets/Resources/Dialogos/` (+ cambios mínimos en `BosqueJuego.cs`, `BosqueJuegoFases.cs`, `BosquePruebaDriver.cs`) | Escrito, compilado contra esbozos. Falta Unity | `docs/hilos/dialogos.md` |
| `claude/motor-eventos` | Estado de partida (medidas, recursos, niebla, semilla, guardado), baraja de cartas de evento, puerta con 6 vecinos, madrugada, 32 cartas y simulador de 1.000 partidas | `Assets/Scripts/Partida/` (menos `Contrato/`), `Assets/Resources/Cartas/`, `Assets/Resources/Vecinos/`, `tools/simulador_partida/` | Núcleo compilado y simulado con .NET 8 (35 cartas, medida `animo` incluida). Falta Unity y conectarlo a la interfaz | `docs/hilos/motor.md` |
| `claude/valdara` | Constructor de la escena Valdara (apagón, niebla, sodio, vida detenida, puertas llamables, anclas, siluetas, puntos de sonido) y comprobación | `Assets/Editor/Valdara/`, `Assets/Scripts/Valdara/` (+ una línea en `PlayArrancaJuego.cs`) | Escrito, compilado contra esbozos. Modelos colocados sin verlos | `docs/hilos/valdara.md` |
| `claude/finales-muertes` | Guion de los 20 finales + finales de perdición de Daniel, cinta del abuelo, sistema de pantallas de muerte y 15–20 muertes | `Assets/Scripts/Muerte/`, `Assets/Editor/Muerte/`, `Assets/Resources/Finales/`, `Assets/Resources/Muertes/` | Terminado y subido (sin PR todavía). Lógica pura compilada con .NET y 61 comprobaciones sobre los JSON; el resto, contra esbozos. 20 finales, 4 de perdición, 19 muertes, cinta del abuelo. Necesita el contrato de `claude/motor-eventos` al fusionar. P4 (decisión de quitarse la vida) pendiente de aprobar el tratamiento | `docs/hilos/finales.md` |
| `claude/sonido` | Pasos con reverberación por espacio y capas, «pasos que no coinciden», silencio dinámico, 82 sonidos generados, ganchos de ambiente | `Assets/Scripts/Sonido/`, `Assets/Resources/Audio/Inquietante/`, `tools/prepara_audio_inquietante.py` (+ mínimo en `BosqueSonido.cs`) | Terminado y subido (sin PR todavía). Escrito, compilado contra esbozos; nadie lo ha oído. **Los 82 audios no están en la rama**: se generan idénticos con `python tools/prepara_audio_inquietante.py` en un PC y se suben por LFS (ver su informe) | `docs/hilos/sonido.md` |
| `claude/integracion` | Une motor de partida, bosque y diálogos: la demo va del miércoles 11 al sábado 14 (fases del motor en la escena, cartas en papel, puerta de noche con mirilla, madrugada, puente de la conversación de Fred al estado, final con ecos) | `Assets/Scripts/Integracion/`, `Assets/Resources/Integracion/`, `tools/integracion/` (+ mínimo en `BosqueJuego.cs`, `BosqueJuegoFases.cs`, `BosquePruebaDriver.cs`) | Escrito; compilado contra esbozos (0 errores); bucle simulado fuera de Unity (1.000 partidas, 0 fallos). Falta Unity | `docs/hilos/integracion.md` |
| `claude/cabana-furgoneta` | Mañana en la cabaña (siempre se empieza allí; tele con noticias, radio, diario), furgoneta con pantalla en negro y sonido hasta Valdara, vuelta y noche encerrado | `Assets/Scripts/Cabana/`, `Assets/Resources/Cabana/` | En curso (sale de `claude/integracion`) | `docs/hilos/cabana-furgoneta.md` |
| `claude/infectados` | Infectados de día (personas que hablan, con señal que los delata) y fase cazadora de noche o a oscuras (mirada de dos segundos y carrera a cuatro patas), tope de infectados y probabilidad por día | `Assets/Scripts/Infectados/`, `Assets/Resources/Infectados/` | En curso (sale de `claude/integracion`) | `docs/hilos/infectados.md` |
| `claude/valdara-degrada` | Estado de Valdara por día: casas cerradas, cuerpos, hombres de Vértice con trajes, ejército acordonando; enganche de puertas llamables y anclas | `Assets/Scripts/Valdara/Degradacion/`, `Assets/Resources/Valdara/` (+ mínimo en `Assets/Editor/Valdara/`) | En curso (sale de `claude/integracion`) | `docs/hilos/valdara-degrada.md` |
| `claude/animo` | Ánimo de Daniel en la escena: pensamientos a solas, escena de decisión cuando se hunde con la opción de la radio | `Assets/Scripts/Animo/`, `Assets/Resources/Animo/` | En curso (sale de `claude/integracion`) | `docs/hilos/animo.md` |
| `claude/guardado-menu` | Continuar partida guardada, menú principal y de pausa, ajustes, aviso de contenido y ejecutable de Windows | `Assets/Scripts/Menu/`, `Assets/Editor/Build/`, `Assets/Resources/Menu/` | En curso (sale de `claude/integracion`) | `docs/hilos/guardado-menu.md` |
| `claude/coordinacion` | `CLAUDE.md`, canon, listón de calidad y este archivo | `CLAUDE.md`, `docs/coordinacion/` | Hecho | — |

## Orden recomendado para fusionar
1. `claude/coordinacion` (solo documentos).
2. `claude/motor-eventos` (aporta el contrato y el estado; las demás lo usan).
3. `claude/dialogos` (toca `BosqueJuego*.cs`).
4. `claude/sonido` (toca `BosqueSonido.cs`).
5. `claude/valdara`, `claude/finales-muertes` (carpetas nuevas casi en exclusiva).

`Assets/Scripts/Partida/Contrato/IEstadoPartida.cs` va idéntico en varias ramas: no debería dar conflicto.

## Pendiente de una persona
- Generar los audios de `claude/sonido` en un PC (`python tools/prepara_audio_inquietante.py`) y subirlos por LFS.
- Probar en Unity los PR #5, #6 y #7 (pasos en cada PR) y fusionar en orden.
- Aprobar el canon de `CANON_Y_MOTOR.md`.

## Integraciones pendientes entre ramas
- Diálogos → sonido: que `AlAmbiente` del reproductor de diálogos llame a `SonidoAmbiente.Reproducir(etiqueta, posición de la puerta)`.
- Sonido → torre: reproducir `extractores` bajo la torre mientras haya corriente.
- Motor → interfaz: mostrar cartas y visitantes, y llamar a `Continuar()` / `AgotarTiempo()`.
- Valdara → diálogos y cartas: enganchar `PuertaLlamable.AlLlamar` y las anclas.
- Muertes → motor: suscribirse a `PantallaMuerte.AlContinuar` para cargar el último guardado; bloquear la entrada de `BosqueJuego`, `EntornoWalker` y `BosqueInterfaz` mientras `PantallaMuerte.Activa` o `PantallaAviso.Activa`; crear los puntos `PuntoMuerte_*` en los constructores; poner las banderas nuevas de `docs/hilos/finales.md` (apartado 2).
