# Hilo «Interfaz» (`claude/interfaz`)

Rama `claude/interfaz`, sobre `claude/demo-completa`. Sin PR. Encargo: guion `docs/coordinacion/guion/VISTAS_E_INTERFAZ.md`,
apartados 3 (el diario y las hojas) y 4 (la interfaz). Petición de Josemi: «que el diario parezca un diario real, y las
hojas; que la interfaz deje de estar hecha a cubitos: más detallada pero simple, a juego con la estética».

**Nada de esto se ha visto en Unity.** Aquí no hay Unity: el código está escrito y compilado contra esbozos de
UnityEngine (`tools/menu/comprobar.sh`, `tools/dialogos_2/comprobar.sh`).

| Pieza | Escrito | Compilado (esbozos) | Probado en Unity |
|---|---|---|---|
| 1 · Estilo común (`Assets/Scripts/Interfaz/PapelFog.cs`) | sí | sí | **no** |
| 2 · El diario | pendiente | | |
| 3 · Las hojas | pendiente | | |
| 4 · La interfaz | pendiente | | |

## 1. Estilo común

`Assets/Scripts/Interfaz/PapelFog.cs` (espacio de nombres `TheFog.Interfaz`), estático, sin estado de partida:

- **Papel** (`PapelFog.Hoja`): cuartilla cuadriculada, hoja de libreta (con la sombra del lomo), papel hueso, papel de
  carta con membrete (doble filete verde), papel cebolla (fino, con pliegues), cartulina de esquela (filete de luto y
  cruz) y la tapa de hule negro. Generado por código con semilla fija (`System.Random` y un hash propio, nunca
  `UnityEngine.Random`) a la resolución del kit (un texel = «e» píxeles, la rejilla de 240 px de alto de todo el
  juego), filtro Point. Fibras, manchas grandes, motas de óxido, cantos irregulares algo más oscuros, esquinas comidas en
  diagonal (no redondeadas). Sombra en la mesa **tramada** (cuatro niveles de Bayer: nada de difuminado moderno), la
  hoja algo girada y la luz cálida del flexo por la izquierda.
- **Texturas de una persona**: si existen en `Resources/Retratos/` `diario_tapa`, `diario_hoja`, `papel_cuartilla`,
  `papel_hueso`, `papel_membrete`, `papel_cebolla` o `papel_cartulina`, se usan en lugar de las generadas.
- **Letra**: `SpecialElite` para lo oficial (máquina). Para Daniel, Sofía y el abuelo, una manuscrita: el proyecto
  **no trae ninguna**, así que se busca primero `Resources/Fuentes/Manuscrita-Regular` (o `Manuscrita`), luego una del
  sistema (Ink Free, Segoe Print —vienen con Windows—, Bradley Hand, Noteworthy) y, si no hay, la de máquina. Tinta:
  grafito (Daniel), azul de bolígrafo (Sofía), negra desvaída y temblona (el abuelo). `PapelFog.Escribir` engorda el
  trazo del lápiz medio píxel.
- **Lápiz**: trazo con grano de grafito, subrayado ondulado (con repaso), círculo a mano (una vuelta y algo más, que no
  cierra encima), la línea que se borra (raya de tiempo; lo borrado deja rastro de goma y la punta tiembla al final, sin
  colores de alarma), tachón en zigzag, mancha de café (anillo) y borrón de grafito, tira de celo.
- **La tecla**: tecla redonda de máquina de escribir, de 13 × 13 texels (aro de metal con brillo, cara negra), con la
  letra en `SpecialElite`.
- **Qué papel lleva cada carta** (`PapelFog.PapelDeCarta(id, papel)`): campo opcional `papel` de la carta y, si no lo
  tiene, por su id (`*esquela*` → cartulina; `*bando*`, `*expediente*`, `*_parte*`, `cierre*` → papel cebolla;
  `*vertice*`, `*gobierno*` → membrete; el resto, cuartilla de Daniel).

## Archivos tocados (hasta ahora)

- Nuevo: `Assets/Scripts/Interfaz/PapelFog.cs`, este informe.
- Herramientas: `Interfaz/` añadido a los `ComprobarUnity.csproj` de `menu`, `dialogos_2`, `cabana` e `integracion`;
  `Font.GetOSInstalledFontNames` añadido a los esbozos de `menu` e `integracion`.
- `docs/coordinacion/HILOS.md`: fila del hilo.

## Lo que pido

- **Una fuente manuscrita con licencia libre** para la letra de Daniel (pequeña y recta) y, si puede ser, otra para
  Sofía (redonda y rápida). Candidatas OFL de Google Fonts, para que una persona las revise y descargue: *Nanum Pen Script*,
  *Reenie Beanie*, *Caveat*, *Shadows Into Light Two*. Dejarla en `Assets/Resources/Fuentes/Manuscrita-Regular.ttf` con
  su licencia al lado; el código la coge sola. No he descargado nada.
