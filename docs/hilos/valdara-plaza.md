# Valdara: plaza de Codex y prueba en el PC de Josemi (12/12/2026)

## Qué entra
- `ValdaraBuilder.Plaza.cs` (Codex): monta fuente ochavada, ayuntamiento, portada de la iglesia, campanas y frente del bar; rosetón ámbar; huecos de fachada y torre separados por planta. Se llama desde `ValdaraBuilder.cs` después de `CosasDeTripo`.
- `Assets/Models/Retro/Valdara/Plaza/` (5 GLB) y su fuente `ArtSource/Plaza/plaza.py`.
- Traseras de cinco casas sin rayas en las costuras (`tools/valdara_retocar.py` y sus texturas).
- Lo que genera Unity: `.meta` de los modelos de Valdara, terreno `SueloValdara` con sus capas, mallas y materiales nuevos, y la escena `Valdara.unity` reconstruida.

## Comprobado
- Compilado: 0 errores (esbozos y Unity).
- En Unity, sin ventana: `Construir` y `Comprobar` con TODO OK (116 comprobaciones); después, la escena guardada con las texturas finales, TODO OK.
- Capturas de día y con la luz y la niebla del juego.

## Sin comprobar
- Recorrido a pie en Play.
- Una casa de la plaza se ve rojo ladrillo con la luz del juego y destaca sobre las demás.

## Cómo probarlo
Abrir `Assets/Scenes/Valdara.unity` y pulsar Play. Para reconstruirla: menú `THE FOG → Valdara`.
