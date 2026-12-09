# Visor de interfaz

Dibuja la interfaz **real** del juego (el `OnGUI` de `BosqueInterfaz` y lo que cuelga de él) sin Unity y guarda una captura
PNG de cada pantalla. Sirve para ver lo que se está haciendo cuando no hay Unity delante (en la nube) y para comparar antes
y después de un cambio.

Cómo funciona: `Motor/UnityFalso.cs` es un UnityEngine pequeñito pero que **funciona** (IMGUI, texturas, fuentes,
`Resources`, matrices, `JsonUtility`) pintado con SkiaSharp. El proyecto compila los `.cs` del juego tal cual están en
`Assets/Scripts/` (ver `VisorUI.csproj`), así que lo que sale es el código de verdad, no una maqueta.

```bash
# desde la raíz del repositorio (hace falta .NET 8)
dotnet build tools/visor_ui -c Release --nologo -v q
dotnet run --project tools/visor_ui -c Release --no-build -- /tmp/visor 1920 1080          # todas las pantallas
dotnet run --project tools/visor_ui -c Release --no-build -- /tmp/visor 1280 720 mapa      # solo las que contienen «mapa»
```

Las escenas (qué pantalla, con qué datos) están en `Escenas.cs`. Para añadir una, copiar una línea `Escena(...)`.

Límites, para no engañarse:
- El ajuste de línea y el tamaño del texto los calcula Skia, no Unity: puede cambiar por dónde parte un renglón.
- No hay sombreadores: la imagen de las cámaras sale sin su filtro y el fondo es una captura fija.
- Lo que se ve aquí **no está probado en Unity**. Es para diseñar; la prueba de verdad es en Play.
