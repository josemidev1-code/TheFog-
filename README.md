# THE FOG — Unity

Proyecto Unity 6000.6.8f1 (URP), preparado para compartir los modelos de OneDrive mediante Git LFS.

**Para continuar el proyecto, lee primero [RELEVO.md](RELEVO.md):** dice en qué se está trabajando, cómo está montado y qué falta.

Guía para otro ordenador: [ABRIR EN CLASE](docs/ABRIR_EN_CLASE.md). Rama actual: `main`.

## Jugar la demo actual

Abre `Assets/Scenes/Bosque.unity` y pulsa Play. Empiezas en el cuartel de Daniel y el prólogo continúa con Fred y la partida por días.

## Prototipo anterior del Puesto de Daniel

Para probar `Assets/Scenes/PuestoDaniel.unity`, desactiva **THE FOG → Play arranca el juego** y pulsa Play. Este prototipo contiene el turno de noche en la torre de vigilancia, con cámaras, anomalías, apagones, linterna con pilas y niebla. Usa modelos de la carpeta del equipo, modelos generados con Higgsfield y modelos CC0 de Poly Haven. Controles, sistemas, pruebas y pendientes en [docs/puesto-daniel.md](docs/puesto-daniel.md).

## Abrir en este equipo

1. En Unity Hub, entra en **Projects → Add → Add project from disk**.
2. Selecciona la carpeta `ProyectoUnity` del escritorio (o la raíz del repositorio clonado), la que contiene `Assets`, `Packages` y `ProjectSettings`.
3. Usa **Unity 6000.6.8f1**, ya instalado en este equipo. Espera a que termine la importación de paquetes y modelos.
4. Abre `Assets/Scenes/Bosque.unity` y pulsa Play. Usa WASD y ratón para moverte y E para interactuar.

Los GLB se importan con el paquete oficial Unity glTFast, fijado a 6.20.0. Sus materiales y texturas permanecen dentro de los originales. Documentación: https://github.com/Unity-Technologies/com.unity.cloud.gltfast/blob/main/Packages/com.unity.cloud.gltfast/Documentation~/ImportEditor.md

## Abrir desde otro equipo

Instala Git LFS y Unity Hub con el editor 6000.6.8f1. Después:

```powershell
git lfs install
git clone https://github.com/josemidev1-code/TheFog-.git
cd TheFog-
git lfs pull
git lfs fsck
```

Añade esa carpeta desde Unity Hub (**Projects → Add → Add project from disk**) y espera a que Unity importe los paquetes y los modelos. La primera importación tarda varios minutos.

Para seguir con el Puesto de Daniel:

1. Abre `Assets/Scenes/PuestoDaniel.unity` con **THE FOG → Play arranca el juego** desactivado y pulsa Play.
2. Para regenerar la escena desde el menú **THE FOG → Construir Puesto de Daniel**. Sobrescribe la escena: los cambios a mano se pierden.
3. Para el ejecutable de prueba: **THE FOG → Construir Puesto de Daniel** genera `Builds/PuestoDaniel/TheFog.exe`. La prueba automática es `TheFog.exe -puestoAutotest -puestoOut "<ruta absoluta>/autotest"`; con ruta relativa no se guardan las capturas.

El repositorio ocupa unos 2,5 GB en modelos LFS. Los archivos `.glb` y `.gltf` deben ser binarios reales, no punteros LFS de texto: si `git lfs pull` no ha bajado todo, Unity mostrará los modelos vacíos o con errores.

## Contenido y procedencia

- `Assets/Models/Environments`: 10 modelos de escenarios.
- `Assets/Models/Interiors`: 15 modelos de mobiliario e interiores.
- `Assets/Models/Props`: una linterna.
- `Characters` y `Creatures`: reservadas, sin modelos disponibles en esta descarga.
- `docs/asset-inventory.json`: nombres originales, tamaño, SHA-256, geometrías, materiales, imágenes y dependencias de cada modelo.
- `docs/unity-import-validation.json`: resultado de la comprobación real con Unity.

Se descargaron los 26 archivos disponibles en la carpeta compartida TheFog de OneDrive el 10 de noviembre de 2026. El ZIP conserva sus originales en Descargas. Se verificaron la integridad ZIP, cabeceras GLB y dependencias: 26 hashes distintos, 74 imágenes integradas y ninguna referencia a archivos externos.

El repositorio de destino solo contenía README y reglas de exclusión antes de esta rama (commit `0f6fd5d8aae0ea6d855de1452858ec92b12fce50`). Por ello se incorporó la plantilla oficial URP Blank 17.2.6 incluida con el editor instalado. No se modificó el proyecto privado `My-project`, ni la copia antigua local de Godot `THE-FOG`, ni el proyecto local `UnityCheck`. La rama incluye la integración de recursos y un prototipo nuevo en Unity; no convierte escenas ni sistemas de Godot a Unity.

## Colaboración

Conservad los `.meta` de Unity junto a los assets para mantener sus referencias. No subáis `Library`, `Temp`, `Logs` o `UserSettings`. Los modelos binarios están configurados con Git LFS; todos los colaboradores deben tenerlo instalado. Los nombres originales, incluidas sus erratas, se conservan para poder rastrear cada entrega.

La validación comprueba que los 26 modelos se importan como GameObject, contienen mallas y tienen materiales sin el shader interno de error. No sustituye una revisión artística, de escala, colisiones, rendimiento o navegación del juego.

Revisión de modelos reales y pruebas del 11/11/2026: [progreso y límites](docs/real-assets-progress.md). Mesa propia integrada en DanielRoom; módulo de pared con hueco de puerta generado y probado como prefab independiente. Casa completa y puerta móvil pendientes.

Entorno con los 26 modelos del escritorio: Assets/Scenes/DesktopEnvironment.unity. Exterior y zonas abiertas de revisión de mobiliario; no interiores terminados. [Estado y pruebas](docs/desktop-environment-notes.md).

PlayableStage.unity incorpora ahora suelo 3D generado en Hunyuan, con original de 1,5M conservado y copia jugable validada. [Proceso, pruebas y pendientes](docs/ground-integration-notes.md).

PlayableStage: 18 árboles sustituidos por tres variantes externas de Elegant Crow, originales conservados. [Fuentes, licencia y pruebas](docs/tree-replacement-notes.md).
