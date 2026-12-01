# Cómo generar el ejecutable de Windows de THE FOG

Para una persona con Unity 6000.6.8f1 abierto en Windows. Lo ha preparado el hilo `claude/guardado-menu` (1/12/2026).
**El menú de compilación está escrito y compilado contra esbozos, pero nadie lo ha ejecutado todavía en Unity.**

## Antes (una vez)

1. Tener el proyecto al día con Git LFS (`git lfs pull`): sin los modelos de verdad, el ejecutable sale con huecos.
2. En Unity Hub, el editor 6000.6.8f1 con el módulo **Windows Build Support (IL2CPP o Mono)** instalado
   (Unity Hub → Instalaciones → ⚙ → Añadir módulos). Sin él, la compilación falla al empezar.
3. Abrir el proyecto y esperar a que compile sin errores rojos en la consola.

## Las escenas

El ejecutable lleva tres escenas, en este orden: **Menu**, **Bosque** y **Valdara**. Las tres se generan con código:

| Escena | Cómo se genera | Obligatoria |
|---|---|---|
| `Assets/Scenes/Menu.unity` | `THE FOG → Compilar → Construir escena del menú` (la compilación la hace sola si falta) | Sí |
| `Assets/Scenes/Bosque.unity` | `THE FOG → Bosque → 2. Construir escena del bosque` (ya está en el repositorio) | Sí |
| `Assets/Scenes/Valdara.unity` | `THE FOG → Valdara → 1. Construir escena de Valdara` | No, pero sin ella no hay viaje al pueblo: el día se queda en el cuartel |

`THE FOG → Compilar → Poner escenas de la demo en Build Settings` deja la lista de Build Settings con esas tres solas.
Los prototipos antiguos (TorreDaniel, PuestoDaniel, DanielRoom, FirstPlayable, SampleScene) salen de la compilación,
no del proyecto. Para volver a ponerlos, File → Build Profiles.

## Compilar

1. `THE FOG → Valdara → 1. Construir escena de Valdara` (si no existe `Assets/Scenes/Valdara.unity`).
2. `THE FOG → Compilar → Windows`.
   - Si hay escenas sin guardar, pregunta.
   - Construye la escena del menú si falta, pone las escenas en Build Settings, pone el nombre del producto
     («THE FOG») y la pantalla completa en ventana, y compila para Windows de 64 bits.
   - Tarda varios minutos la primera vez (importa y comprime todo).
3. Al acabar sale un aviso con el tamaño y se abre la carpeta `Builds/Windows/` con `THE FOG.exe` y su carpeta
   `THE FOG_Data`. **Se reparte la carpeta entera** (comprimida en un .zip), no solo el .exe.

`Builds/` está en `.gitignore`: el ejecutable no se sube al repositorio.

### Desde la línea de comandos (opcional)

Con Unity Hub abierto (si no, Unity sale con «No valid Unity Editor license found», código 198):

```
"C:\Program Files\Unity\Hub\Editor\6000.6.8f1\Editor\Unity.exe" -batchmode -quit -projectPath "RUTA\AL\PROYECTO" ^
  -executeMethod TheFog.EditorTools.Build.CompilarWindows.DesdeLineaDeComandos -logFile compilar.log
```

Sale con código 0 si ha ido bien; el detalle queda en `compilar.log`.

## Probar el ejecutable (10 minutos)

1. Abrir `Builds/Windows/THE FOG.exe`. Debe salir el menú: la torre en la niebla, «THE FOG» y las opciones.
2. **Nueva partida** → aviso de contenido → el prólogo del miércoles en el bosque.
3. Jugar hasta después de Fred (o hasta la primera carta del jueves) → Esc → **Menú principal** → «Volver al menú».
4. En el menú debe salir **Continuar** con el día y la fase debajo. Pulsarlo: se vuelve al mismo día, fase, sitio y
   carta o visitante.
5. **Ajustes**: subir y bajar el volumen, cambiar la resolución y quitar la pantalla completa; salir y volver a
   entrar en el juego: se conservan.
6. Con un mando conectado: todo el menú con la cruceta, A y B.
7. Cerrar el juego con la ventana (no con Salir) en mitad de un día y volver a abrirlo: Continuar.

Dónde se guarda la partida (para borrarla a mano): `%USERPROFILE%\AppData\LocalLow\Unity Technologies\THE FOG\`
(`thefog_partida.json` es el del motor y `thefog_partida_completa.json` el completo). El nombre de la empresa sale de
`companyName` de Project Settings (hoy «Unity Technologies»); si se cambia, cambia la carpeta y se pierden los guardados.

### Semilla fija (para reproducir un fallo)

- En el menú principal, **F8**: escribir la semilla con números e Intro. Vacío o 0: cada partida, una nueva. La
  semilla fijada se ve en rojo abajo a la derecha.
- O arrancar el ejecutable con `"THE FOG.exe" -semilla 1234`.
