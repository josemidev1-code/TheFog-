# THE FOG — instrucciones para Claude

Juego de terror psicológico en primera persona. Unity 6000.6.8f1 + URP + glTFast. Valdara, pueblo ficticio de la España rural, noviembre de 1987. Daniel es el vigilante de una torre del monte; la niebla, la infección y la mina forman el misterio.

Responde y escribe todo en español: código, comentarios, textos del juego, commits y documentos.

## Antes de tocar nada
1. Lee `RELEVO.md`: estado actual, cómo está montado el proyecto (sección 3) y avisos para IAs (sección 6).
2. Lee `docs/coordinacion/CANON_Y_MOTOR.md` (historia canon y diseño del motor de partida) y `docs/coordinacion/CALIDAD.md` (listón de calidad: diálogos, decisiones, terror psicológico por estética). Todo lo que hagas se mide contra ellos.
3. Lee `docs/coordinacion/GUION_MAESTRO.md` y sus partes (`docs/coordinacion/guion/`): la estrategia de cada diálogo y de cada evento. **Ningún hilo inventa diálogos ni eventos: se construye lo que está en el guion.** Si te falta algo, pídelo al coordinador en tu informe.
4. Mira en `docs/coordinacion/HILOS.md` qué ramas existen y qué hace cada una, para no repetir ni pisar trabajo.

## Cómo está montado
- Escena jugable principal: `Assets/Scenes/Bosque.unity`. **No se edita a mano**: la genera el código de `Assets/Editor/Entorno/` (menú `THE FOG → Bosque → 2`). Si mueves algo en el editor y se reconstruye, se pierde.
- `Assets/Scenes/Valdara.unity` la genera `Assets/Editor/Valdara/ValdaraBuilder.cs` (rama `claude/valdara`).
- Textos del jugador: en datos (`BosqueGuion.cs`, JSON en `Assets/Resources/...`), nunca repartidos por el código.
- Contrato compartido entre diálogos y motor: `Assets/Scripts/Partida/Contrato/IEstadoPartida.cs` (gramática de efectos y condiciones). No lo cambies sin coordinarlo.
- No crees archivos `.meta` (Unity los genera) ni edites `.unity` a mano.
- En los constructores de escena no uses `UnityEngine.Random`: recolocaría todo. Usa `System.Random` con semilla fija.
- Escribe `UnityEngine.Object`, no `Object`.
- Modelos binarios por Git LFS. En la nube los `.glb`/`.fbx` pueden ser punteros: trabaja con rutas, `.meta` y `docs/asset-inventory.json`.

## Lo que no se puede hacer en la nube
Aquí no hay Unity. El código sale escrito y, como mucho, compilado contra esbozos de UnityEngine; **no está probado en Play**. Dilo siempre en tu informe y separa: código escrito / compilado / probado en Unity. Las pruebas en Play las lanza una persona con Unity abierto (prueba automática: `THE FOG → Bosque → 4`, ver RELEVO sección 6).

## Normas del equipo
1. Todo lo que se coloca en escena es un modelo 3D: nada de cubos o primitivas haciendo de objeto. Si falta un modelo, no se sustituye: se apunta en una lista (qué es, tamaño, para qué) para pedirlo.
2. Estética: 3D retro sucio, inquietante, algo realista (MOLDRISE, No, I'm Not a Human, Silent Hill 2). Paleta desaturada, niebla sucia, luz cálida puntual, exteriores fríos.
3. La casa de Daniel es una cabaña de troncos: no cambiar sus texturas.
4. No gastar créditos de Tripo ni comprar o descargar assets sin autorización. Para cada asset externo: enlace directo, formato, licencia, uso comercial y atribución.
5. No hacer merge a `main`, push a `main` ni publicar en Discord sin que lo pida el responsable del proyecto.
6. **Una sola rama de trabajo: `claude/desarrollo`** (decisión de Josemi, 1/12/2026). No se crea una rama por tema ni por hilo: los conflictos entre ramas dan más trabajo que el que ahorran. Todos los hilos trabajan en `claude/desarrollo` (pocos commits y grandes, ver norma 9) y antes de cada push hacen `git pull --rebase origin claude/desarrollo`. Si el rebase choca, se resuelve en ese momento, conservando el trabajo de los dos. Cuando lo de `claude/desarrollo` está probado, se abre **un único PR** a `main`.
7. **`docs/coordinacion/HILOS.md` solo lo edita el coordinador.** Cada hilo informa en su propio `docs/hilos/<tema>.md`.
8. El canon de `CANON_Y_MOTOR.md` está marcado como propuesta en parte: si algo depende de una propuesta sin aprobar, dilo en un comentario.
9. **Los commits son para el progreso: pocos y con muchos cambios juntos.** Nada de commits sueltos de coordinación, informes o ajustes; el informe va dentro del commit del trabajo (regla de Josemi, 2/12/2026).
10. **Efectos de sonido: siempre grabaciones reales con licencia CC0** (Freesound u OpenGameArt), nunca generados por código ni sintetizados (decisión de Josemi, 2/12/2026; autorizado descargar CC0 sin preguntar cada vez). Cada uno se apunta en `tools/audio/FUENTES.md` (enlace, autor, licencia, trozo) y se recorta con `tools/audio/cortar_grabaciones.py`. La música es aparte (Suno).

## Al terminar una tarea
- Commit en `claude/desarrollo` con mensaje en español (antes, `git pull --rebase`).
- Informe en `docs/hilos/<tema>.md`: qué hiciste, archivos tocados, cómo probarlo en Unity paso a paso, y qué no has podido comprobar.
- No toques `docs/coordinacion/HILOS.md`: lo actualiza el coordinador con tu informe.

## Estudio de Claude
Agentes, skills, MCP de Blender y Unity y el proceso para producir assets: `docs/estudio/ESTUDIO.md` (no cambia ninguna norma de este archivo).
