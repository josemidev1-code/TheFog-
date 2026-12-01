# Hilos de trabajo de THE FOG

Estado a 1/12/2026 (revisión del coordinador). PR abiertos sin fusionar: #4 coordinación, #5 motor, #6 diálogos, #7 Valdara; las cuatro se fusionan con `main` sin conflictos en ese orden. `bosque-jugable` ya está dentro de `main`. Cada hilo trabaja en su rama y en sus carpetas para no pisarse. Nada de esto se ha probado en Unity todavía.

| Rama | Qué hace | Carpetas propias | Estado | Informe |
|---|---|---|---|---|
| `claude/dialogos` | Sistema de conversaciones por datos (opciones, tiempo límite, condiciones, variantes, ambiente) y conversación de Fred en el porche con 4 salidas, diario y tarjeta final por rama | `Assets/Scripts/Dialogo/`, `Assets/Resources/Dialogos/` (+ cambios mínimos en `BosqueJuego.cs`, `BosqueJuegoFases.cs`, `BosquePruebaDriver.cs`) | Escrito, compilado contra esbozos. Falta Unity | `docs/hilos/dialogos.md` |
| `claude/motor-eventos` | Estado de partida (medidas, recursos, niebla, semilla, guardado), baraja de cartas de evento, puerta con 6 vecinos, madrugada, 32 cartas y simulador de 1.000 partidas | `Assets/Scripts/Partida/` (menos `Contrato/`), `Assets/Resources/Cartas/`, `Assets/Resources/Vecinos/`, `tools/simulador_partida/` | Núcleo compilado y simulado con .NET 8 (35 cartas, medida `animo` incluida). Falta Unity y conectarlo a la interfaz | `docs/hilos/motor.md` |
| `claude/valdara` | Constructor de la escena Valdara (apagón, niebla, sodio, vida detenida, puertas llamables, anclas, siluetas, puntos de sonido) y comprobación | `Assets/Editor/Valdara/`, `Assets/Scripts/Valdara/` (+ una línea en `PlayArrancaJuego.cs`) | Escrito, compilado contra esbozos. Modelos colocados sin verlos | `docs/hilos/valdara.md` |
| `claude/finales-muertes` | Guion de los 20 finales + finales de perdición de Daniel, cinta del abuelo, sistema de pantallas de muerte y 15–20 muertes | `Assets/Scripts/Muerte/`, `Assets/Editor/Muerte/`, `Assets/Resources/Finales/`, `Assets/Resources/Muertes/` | En curso. **No está en GitHub**: no hay rama en el remoto; si existe, está solo en otra sesión o en un PC | `docs/hilos/finales.md` |
| `claude/sonido` | Pasos con reverberación por espacio y capas, «pasos que no coinciden», silencio dinámico, 82 sonidos generados, ganchos de ambiente | `Assets/Scripts/Sonido/`, `Assets/Resources/Audio/Inquietante/`, `tools/prepara_audio_inquietante.py` (+ mínimo en `BosqueSonido.cs`) | En curso. **No está en GitHub**: los audios van por Git LFS y la subida de LFS desde la nube falla por autorización; hay que subir esta rama desde un PC con el repositorio | `docs/hilos/sonido.md` |
| `claude/integracion` | Une motor de partida, bosque y diálogos: la demo va del miércoles 11 al sábado 14 (fases del motor en la escena, cartas en papel, puerta de noche con mirilla, madrugada, puente de la conversación de Fred al estado, final con ecos) | `Assets/Scripts/Integracion/`, `Assets/Resources/Integracion/`, `tools/integracion/` (+ mínimo en `BosqueJuego.cs`, `BosqueJuegoFases.cs`, `BosquePruebaDriver.cs`) | Escrito; compilado contra esbozos (0 errores); bucle simulado fuera de Unity (1.000 partidas, 0 fallos). Falta Unity | `docs/hilos/integracion.md` |
| `claude/coordinacion` | `CLAUDE.md`, canon, listón de calidad y este archivo | `CLAUDE.md`, `docs/coordinacion/` | Hecho | — |

## Orden recomendado para fusionar
1. `claude/coordinacion` (solo documentos).
2. `claude/motor-eventos` (aporta el contrato y el estado; las demás lo usan).
3. `claude/dialogos` (toca `BosqueJuego*.cs`).
4. `claude/sonido` (toca `BosqueSonido.cs`).
5. `claude/valdara`, `claude/finales-muertes` (carpetas nuevas casi en exclusiva).

`Assets/Scripts/Partida/Contrato/IEstadoPartida.cs` va idéntico en varias ramas: no debería dar conflicto.

## Pendiente de una persona
- Subir `claude/sonido` desde un PC con el repositorio (LFS).
- Localizar `claude/finales-muertes` y subirla.
- Probar en Unity los PR #5, #6 y #7 (pasos en cada PR) y fusionar en orden.
- Aprobar el canon de `CANON_Y_MOTOR.md`.
