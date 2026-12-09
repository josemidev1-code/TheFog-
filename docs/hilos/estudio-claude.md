# Estudio de Claude para THE FOG — Fase 1: auditoría (5/12/2026)

Hilo: convertir Claude Code en un estudio de desarrollo para THE FOG. Este informe es solo la auditoría:
**no se ha instalado nada ni se ha tocado el juego.** Los ocho repositorios se han clonado para leerlos en una
carpeta temporal (fuera del proyecto) y no se ha ejecutado ningún guion suyo.

## 1. Lo que ya hay en el ordenador

| Pieza | Estado | Dónde |
|---|---|---|
| Claude Code Game Studios (Donchitos) | **Ya instalado** el 27/11, versión 1.3.0 (la misma que hoy en GitHub): 24 agentes y sus comandos, **sin hooks** (la carpeta `hooks/` está copiada pero no hay `settings.json` que la active) | `TheFogJuego\.claude\` (fuera del repo) |
| awesome-gamedev-agent-skills | Ya instalado: 29 skills de Unity, sonido, interfaz, IA… | `TheFogJuego\.claude\skills\` |
| MCP de Blender (ahujasid, `mcp-for-blender`) | **Ya configurado** para Claude (`uvx mcp-for-blender`, telemetría apagada) y su complemento está en Blender 5.2. Blender está cerrado ahora | `~\.claude.json`, `AppData\...\Blender\5.2` |
| MCP de Unity (CoplayDev `unity-mcp` v10.3.0) | **Ya está en el proyecto** (`Packages/manifest.json`, desde antes del 20/11). Pero Claude lo tiene apuntado a una ruta vieja que ya no existe (`Desktop\THE FOG\ProyectoUnity`), así que **hoy Claude no lo ve** | `Packages/manifest.json`, `~\.claude.json` |
| Unity | 6000.6.8f1 (la del proyecto) y 6000.6.10f1. El editor está cerrado; Unity Hub abierto | |
| Herramientas | uv/uvx, Node 18+, Python 3.14, .NET, Git LFS | |

## 2. Los ocho repositorios

| Repositorio | Qué trae | Licencia | Veredicto |
|---|---|---|---|
| Donchitos/Claude-Code-Game-Studios | 49 agentes, 78 skills, 18 hooks, reglas por tipo de archivo | MIT | **Sistema principal.** Ya instalado (selección). Falta adaptarlo a THE FOG y cubrir los departamentos que no tiene (modelado 3D, personajes, animación) |
| IdoCohen560/claude-unity-game-studio | Copia de Game Studios + copia de Unity-MCP de IvanMurzak + 55 skills de Unity | MIT | **Duplicado casi entero.** Su `setup.sh` **sobrescribe `CLAUDE.md` y `.gitignore`**: no se ejecuta nunca. Se pueden aprovechar 4–5 skills de Unity (luz/VFX, gráficos URP, pruebas, herramientas de editor) |
| IvanMurzak/Unity-MCP | MCP de Unity (paquete + servidor). Soporta Unity 6000.6 | Apache-2.0 | **No instalar.** Duplica a CoplayDev, que ya está en el proyecto; dos MCP de Unity en el mismo proyecto chocan. Además viene por defecto en modo **nube** (relay de ai-game.dev que guarda metadatos 90 días) |
| ahujasid/mcp-for-blender | MCP de Blender | GPL-3.0 (es una herramienta, no va dentro del juego) | **Ya instalado.** Ojo: sus funciones `generate_3d`, `generate_image` y `generate_video` gastan créditos: no se usan sin tu permiso |
| EL4CTEO/blender-skills | 28 skills de Blender probadas (modelado, UV, horneado, PBR, rigging, exportación, optimización…) | MIT | **Instalar una selección** (unas 14). Copiando los archivos, sin su instalador `npx` |
| majidmanzarpour/blender-game-skills | 1 skill: modelo de juego a partir de imágenes de referencia, todo en Blender con código, con revisión de silueta | MIT | **Instalar.** No usa servicios de pago; encaja con las fichas y láminas que ya haces |
| elithril/blender-kiln | Skill de producción de modelos + su propio servidor MCP (web local, incluye compartir con el móvil) | MIT | **Solo la skill, sin su servidor** (o nada): se solapa con la de majid y con las de EL4CTEO. Su servidor abre una web local que no hace falta |
| Maimuzamilhu/claude-code-gamedev-pipeline | 10 skills: puente con el editor de Unity (usa **CoplayDev**, el que ya tienes), órdenes de trabajo con pruebas de aceptación, kits modulares en Blender, assets CC0… | MIT | **Instalar 4:** `unity-editor-bridge`, `game-dev-work-orders`, `blender-game-kit`, `cc0-asset-sourcing`. Fuera: voces (las apagaste), tráiler, key art, el arranque de juego nuevo (choca con Game Studios) |

## 3. Choques y duplicados encontrados

1. **Dos MCP de Unity** (CoplayDev ya instalado / IvanMurzak): se queda CoplayDev.
2. **Tres «estudios»** (Game Studios, la copia de IdoCohen y el pipeline de Maimuzamilhu): manda Game Studios; de los otros, solo skills sueltas.
3. **Tres formas de hacer modelos desde imágenes** (majid, kiln, `generate_3d` de pago): majid como principal; `generate_3d` prohibido sin permiso.
4. **Skills de Unity repetidas** entre awesome-gamedev (ya instalado) e IdoCohen: no se duplican; solo entran las que cubren huecos.
5. **Hooks de Game Studios:** se quedan apagados. `validate-commit` y `validate-push` dan por hecho su estructura de carpetas (`design/`, `production/`) y bloquearían commits normales de THE FOG; `update-check` consulta GitHub en cada sesión; `validate-read` vigila lecturas. Tus reglas de Git ya están en `CLAUDE.md`.
6. **Instaladores que no se ejecutan:** `setup.sh` de IdoCohen (sobrescribe `CLAUDE.md`), `install.ps1`/`install.sh` de EL4CTEO y Maimuzamilhu (todo lo que hacen es copiar carpetas: se copian a mano).
7. **Escenas generadas por código:** ninguna herramienta va a guardar `Bosque.unity` ni `Valdara.unity`. Con el MCP de Unity solo se mira, se hacen capturas, se lee la consola y se entra en Play; los cambios van a los constructores.

## 4. Propuesta para la Fase 2 (pendiente de tu permiso)

1. **Apuntar Claude al MCP de Unity que ya tienes** (CoplayDev, `http://127.0.0.1:8080/mcp`) para la carpeta actual del proyecto. Solo cambia la configuración de Claude; no instala nada en Unity.
2. **Copiar las skills elegidas** (unas 20, sección 2) a `TheFogJuego\.claude\skills\`, leyendo antes cada guion que traigan.
3. **Adaptar los agentes de Game Studios a THE FOG:** a cada uno se le añade al principio el contexto del proyecto (español, leer `RELEVO.md` y `docs/coordinacion/`, estética MOLDRISE / No, I'm Not a Human, escenas por código, sin créditos, sin push a `main`). Y **tres agentes nuevos** para los departamentos que faltan: modelado 3D, personajes y animación.
4. **Un documento del estudio** (`docs/estudio/ESTUDIO.md`): departamentos, qué agente y qué skill usar para cada encargo, y el proceso para producir casas, objetos, entornos y personajes (referencia → ficha → Blender → revisión → Unity → captura). En `CLAUDE.md` solo se añadiría **una línea** al final que apunte a ese documento; nada de lo que hay se toca.

## 5. Fase 3: qué se probará de verdad

Con Blender y Unity abiertos: leer la escena de Blender, inspeccionar un modelo, sacar una captura de Blender; en Unity,
leer la consola, sacar una captura del editor, detectar un error a propósito en un script de prueba (y quitarlo), entrar
en Play y pasar una prueba real. Cada cosa se marcará como **probada** o **no probada**, sin suponer nada.

---

# Fase 2: lo instalado (5/12/2026, con el visto bueno de Josemi)

- **MCP de Unity** registrado en Claude para `TheFogJuego` y `ProyectoUnity` (`claude mcp add --scope local UnityMCP
  http://127.0.0.1:8080/mcp`). No se ha tocado el paquete de Unity.
- **25 skills** copiadas a mano (sin instaladores) a `TheFogJuego\.claude\skills\`; licencias y commit de origen en
  `TheFogJuego\.claude\licencias\`:
  - EL4CTEO (15): `blender-core`, `blender-asset-qa`, `blender-export-pipelines`, `blender-game-optimization`,
    `blender-retopology-uv`, `blender-texture-baking`, `blender-pbr-materials`, `blender-environment-kits`,
    `blender-lighting-lookdev`, `blender-character-rigging`, `blender-animation`, `blender-hardsurface-modeling`,
    `blender-stylized-npr`, `blender-workflow-recipes`, `blender-texturing`.
  - majid (1): `blender-image-to-3d`.
  - Maimuzamilhu (4): `unity-editor-bridge`, `game-dev-work-orders`, `blender-game-kit`, `cc0-asset-sourcing`.
  - IdoCohen (5): `unity-lighting-vfx`, `unity-graphics`, `unity-testing`, `unity-editor-tools`, `unity-scene-assets`.
  - Revisados sus guiones: solo `unity_bridge.py` (habla con Unity en local) y `polyhaven_fetch.py` (descarga de Poly
    Haven: solo con permiso) usan la red; `run_in_blender.py` solo lanza Blender. Ninguno borra fuera de su carpeta.
  - Arreglo en `unity_bridge.py`: fallaba al leer la consola (la respuesta es una lista).
- **Agentes:** los 24 de Game Studios llevan al principio un bloque «Contexto de THE FOG» con su departamento y las
  normas del proyecto. Nuevos: `modelador-3d`, `artista-entornos`, `artista-personajes`, `animador` (sin acceso a las
  funciones de pago de Blender).
- **Documento del estudio:** `docs/estudio/ESTUDIO.md`. En `CLAUDE.md` solo se añadió una sección final de dos líneas que
  apunta a él.
- **Complemento de Blender actualizado** del protocolo 16 al 18 (`uvx mcp-for-blender install-addon`), porque el
  servidor ya no lo aceptaba. Copia del antiguo en la carpeta temporal. Arranca solo con Blender; telemetría apagada y
  todos los generadores de pago apagados.

# Fase 3: validación (todo lo de esta lista se ha hecho de verdad)

| Prueba | Resultado |
|---|---|
| Blender: conexión | Probado. Blender 5.2.3 LTS, complemento al día |
| Blender: inspeccionar un modelo | Probado con `Tripo/casa` (Valdara): 3.543 triángulos, 8,4 × 10,1 × 5,2 m |
| Blender: captura | Probado (`docs/capturas/estudio/blender_01_casa_valdara.png`) |
| Blender: detectar errores | Probado con `qa_check` de la skill `blender-asset-qa`: la casa **no pasa** (7 pares de caras solapadas, 1 cara degenerada, 1 cara de UV sin área, 2.261 vértices duplicados) |
| Unity: conexión | Probado. Servidor `mcp-for-unity` 3.4.13, editor 6000.6.8f1 |
| Unity: ejecutar código en el editor | Probado |
| Unity: leer la consola | Probado (4 avisos: faltan sonidos de fauna `cuervos_1`, `buho_1`, `corzo_ladra_1`, `jabali_1`) |
| Unity: captura | Probado (`unity_01`, `unity_02`) |
| Unity: detectar un error | Probado: script roto a propósito → `error CS0029` leído desde Claude; script borrado y compilación limpia otra vez |
| Unity: comprobación del proyecto | Probado: menú 3 del bosque, **51 OK, 0 FALTA**, «RESULTADO: todo lo necesario está» |
| Unity: Play | Probado: entra en Play, el tiempo avanza, Daniel está en escena, sin errores en consola |
| Unity: prueba automática (`BosquePrueba.EjecutarFinal`) | **A medias:** 40 comprobaciones OK y 0 fallos hasta el día 2 de la demo (Fred llega, dos golpes, no atraviesa la puerta, decisiones, partida por días); el Play se cortó desde fuera antes de que la prueba escribiera su informe. Esta variante ya no dura 3 min: sigue por la demo de días |

Las capturas de la prueba que no estaban en el repositorio están en `docs/capturas/estudio/prueba_*.png`; las que sí
estaban se han devuelto a su versión anterior.

**Sin probar:** las herramientas `UnityMCP` cargadas directamente en una sesión de Claude (esta sesión se abrió antes de
registrarlas: se ha usado el mismo servidor a través de la skill); la prueba automática completa; los agentes nuevos
trabajando en una tarea real.
