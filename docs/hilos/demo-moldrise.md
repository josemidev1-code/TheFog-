# Demo jugable: aspecto tipo MOLDRISE y repaso de la cabaña (5/12/2026)

Pedido por Josemi: «un filtro como el de MOLDRISE, mejor distribución de la casa y mejorar el juego para tener una demo jugable».
Hecho en el ordenador de Josemi con Unity abierto (MCP de Unity): **código escrito, compilado y probado en Play.** Sin commit.

## Qué ha cambiado

### Aspecto tipo MOLDRISE (solo en el bosque; TorreDaniel no cambia)
- `BosqueBuilder.AspectoMoldrise()` crea `Assets/Art/Retro/BosquePostProceso.asset` y un volumen global
  «PostProceso Bosque» (prioridad 10, dentro de AMBIENTE) que manda sobre el «PostProceso» copiado de la torre:
  - Color: exposición 0,25, contraste 20, saturación -18, filtro cálido suave.
  - Sombras / medios / luces: sombras verdosas y hundidas, luces de bombilla ámbar; «lift» ligeramente negativo (negros aplastados).
  - Bloom 1,1 (umbral 0,85, tinte ámbar): halo en bombillas, brasas y pantallas.
  - Grano de película (Medium4, 0,42) y viñeta 0,42.
- Cámara de Daniel (`PixelArtCamera`, puesto por el constructor): 480 líneas (antes 540), fidelidad 0,72 (la paleta tiñe, ya no posteriza),
  tramado 0,15, brillo y contraste 1 (los lleva el volumen), viñeta propia 0,2.
- Luz del salón (`BosqueAsentamiento`, cabaña ampliada): alcance 10,5 → 6,5 m y fuerza 3,9 → 4,4. Hace un charco de luz sobre la sala
  y deja los rincones en penumbra. Las luces del baño y del dormitorio salen de ella (`Tabiques`) y suben un 13 %.

### Distribución de la cabaña (`BosqueAsentamiento.cs`)
- Sofá, alfombra, mesa baja y lámpara corridos 0,3 m hacia la cocina: el brazo del sofá se metía en el radiador.
- Silla del escritorio arrimada a él (z -1,15 → -1,38): antes quedaba suelta en mitad del paso.
- Escoba, del paso a las puertas del baño y del dormitorio al rincón de la cocina, entre la encimera y el tabique (-6,55, -2,12).
- Cama y mesilla siguen en su sitio (de ellas dependen `MundoBosque.LocalDespertar` y `LocalMesilla`). No se ha añadido ningún objeto nuevo.

## Pruebas hechas
- Compila sin errores. Escena reconstruida con el menú `THE FOG → Bosque → 2` (no se ha tocado a mano).
- Comprobación de la primera versión (menú 3): **51 OK, 0 faltas**.
- Prueba automática entera (menú 4, partida sin atajos): **superada, 104 pasos, 0 fallos, 0 avisos, 503 s.**
  Sus capturas y su informe están en `docs/capturas/demo_moldrise/prueba/`. Los archivos de prueba que sigue Git
  (`docs/entorno/primera_entrega_prueba*.json`, `docs/capturas/primera_entrega/`) se han dejado como estaban.
- Capturas en primera persona antes y después: `docs/capturas/demo_moldrise/antes_despues.png`. La planta anterior está en `planta_antes.png`.

## Cómo verlo en Unity
1. Abrir `Assets/Scenes/Bosque.unity` (o reconstruirla con `THE FOG → Bosque → 2`).
2. Play. Dentro de la cabaña, con la luz encendida, se ve el charco de luz ámbar y las sombras verdosas.
3. Para comparar, desactivar el objeto `AMBIENTE/PostProceso Bosque`: vuelve el aspecto de la torre.

## Pendiente o no comprobado
- Al empezar, sin corriente, la cabaña queda muy oscura y rojiza (solo brasas y luna). Es lo que pide el guion, pero conviene que
  Josemi lo juegue y diga si se ve lo bastante para orientarse.
- No hay haces de luz volumétricos (los conos de luz con polvo de MOLDRISE). Harían falta modelos o un efecto nuevo, así que se deja para más adelante.
- Siguen faltando 4 sonidos de fauna: cuervos_1, buho_1, corzo_ladra_1 y jabali_1.
- `Tripo/casa` de Valdara no pasa la revisión de calidad en Blender (ver `estudio-claude.md`).
