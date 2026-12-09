# El estudio de Claude para THE FOG

Montado el 5/12/2026 a petición de Josemi. Es una forma de organizar el trabajo de Claude, no código del juego.
Las normas de `CLAUDE.md` y `RELEVO.md` mandan sobre todo lo que se dice aquí.

## Dónde está

- Agentes y skills: `TheFogJuego\.claude\`, dos carpetas por encima de este proyecto (fuera de este repositorio: **solo se
  cargan si la sesión de Claude se abre en la carpeta `TheFogJuego`**).
- Base: Claude Code Game Studios 1.3.0 (selección de 24 agentes, adaptados a THE FOG) + 4 agentes propios + skills de
  Blender y Unity de otros repositorios. Licencias y versiones: `.claude\licencias\`.
- Hooks de Game Studios: **apagados** (sus comprobaciones de commit asumen otra estructura de carpetas).
- MCP: Blender (`mcp-for-blender`) y Unity (paquete `com.coplaydev.unity-mcp` del proyecto, servidor en
  `http://127.0.0.1:8080/mcp`, arranca solo al abrir el editor). Desde la sesión se llega con la skill
  `unity-editor-bridge` (`scripts/unity_bridge.py`, arreglado para que lea la consola) o con las herramientas
  `UnityMCP` en sesiones nuevas.
- **Herramientas de pago que no se usan sin permiso:** en Blender `generate_3d`, `generate_image`, `generate_video`,
  `generate_gaussian_world`; en Unity `generate_model`, `generate_image`, `generate_audio`.
- Las capturas de `manage_camera` caen en `Assets/Screenshots/` (ignorada por git): las que valgan se mueven a
  `docs/capturas/`.

## Departamentos

Regla: **un agente por tarea, dos como mucho.** Nada de lanzar departamentos enteros (los comandos `team-*` lanzan
varios agentes a la vez y agotan el cupo de uso: solo con permiso de Josemi).

| Departamento | Agentes | Skills principales |
|---|---|---|
| Producción | `producer` | `game-dev-work-orders`, `scope-check`, `next-step` |
| Dirección | `creative-director`, `technical-director` | `design-review`, `consistency-check` |
| Dirección artística | `art-director`, `technical-artist`, `unity-shader-specialist` | `art-bible`, `asset-spec`, `asset-audit`, `shader-programming` |
| Modelado 3D | `modelador-3d` (nuevo) | `blender-core`, `blender-image-to-3d`, `blender-game-kit`, `blender-hardsurface-modeling`, `blender-retopology-uv`, `blender-texturing`, `blender-asset-qa`, `blender-export-pipelines` |
| Diseño de entornos | `artista-entornos` (nuevo, aspecto), `level-designer` (recorrido), `world-builder` (canon) | `blender-environment-kits`, `unity-lighting-vfx`, `unity-graphics`, `level-design` |
| Personajes | `artista-personajes` (nuevo) | `blender-character-rigging`, `blender-retopology-uv`, `blender-texture-baking` |
| Animación | `animador` (nuevo) | `blender-animation`, `unity-animation` |
| Programación Unity | `lead-programmer`, `gameplay-programmer`, `unity-specialist`, `tools-programmer`, `ui-programmer`, `unity-ui-specialist` | `unity-csharp-scripting`, `unity-editor-bridge`, `unity-editor-tools`, `unity-testing` |
| Narrativa | `narrative-director`, `writer` | `dialogue-systems` (siempre sobre el guion de `docs/coordinacion/`) |
| Diseño de juego | `game-designer`, `systems-designer`, `ux-designer` | `quick-design`, `game-ui-ux`, `ux-design` |
| Sonido | `audio-director`, `sound-designer` | `audio-design` |
| Optimización | `performance-analyst` | `performance-optimization`, `blender-game-optimization`, `perf-profile` |
| QA | `qa-lead`, `qa-tester` | `qa-plan`, `smoke-check`, `bug-report`, `unity-testing` |

Assets externos: `cc0-asset-sourcing` (Poly Haven / ambientCG, con registro de licencias). **Cualquier descarga, con
permiso de Josemi** (norma 4 de `CLAUDE.md`).

## Proceso para producir un asset (casa, objeto, entorno, personaje)

1. **Ficha** (`asset-spec` o a mano): qué es, medidas reales, para qué sirve en el juego, presupuesto de triángulos y
   texturas, referencias. La aprueba Josemi si cambia algo visible del juego.
2. **Origen**, por este orden: modelo que ya está en el proyecto → biblioteca CC0 (con permiso) → modelado en Blender
   con código (`blender-image-to-3d` desde una lámina, `blender-game-kit` para piezas modulares) → pedírselo a Josemi.
   Tripo y `generate_3d` gastan créditos: nunca sin permiso.
3. **Blender**: bloqueo → forma → UV → textura sucia de la familia retro → `blender-asset-qa` → capturas.
4. **Exportación** (`blender-export-pipelines`, preset Unity) a `Assets/Models/Retro/<carpeta>/`; el original a
   `ArtSource/Blender/<tema>/`.
5. **Unity**: se coloca **en el constructor de la escena**, nunca a mano; se reconstruye (modo batch o menú) y se pasa
   la comprobación (menú 3 en el bosque).
6. **Validación**: capturas desde puntos fijos (antes / después) con el MCP de Unity o `BosqueInforme.Capturas`, consola
   sin errores, prueba automática si toca algo jugable.
7. **Informe** en `docs/hilos/<tema>.md`: escrito / compilado / probado en Unity, y lo que no se ha podido comprobar.

## Cómo se usa

- Desde una sesión abierta en `TheFogJuego`: pedir el trabajo normalmente; Claude elige el agente y las skills de la
  tabla. También se puede nombrar: «que lo haga `modelador-3d`».
- Para ver Unity desde Claude, el editor tiene que estar abierto con el proyecto (Unity Hub abierto antes). El modo
  batch y el editor abierto no pueden ir a la vez.
- Para Blender, Blender abierto con el complemento MCP conectado (panel lateral «BlenderMCP» → conectar).
