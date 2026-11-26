# Primera entrega jugable — del diario a Fred en el porche

**Fecha:** 25/11/2026. Hecho por Claude (Fable 5.2) con el relevo de diseño y producción de Josemi de ese día.
Sustituye como guía a [PRIMERA_VERSION.md](PRIMERA_VERSION.md) en lo que cambie; aquel documento sigue valiendo para
el detalle de la interfaz, el sonido y los modelos pendientes.

**Qué manda:** el relevo del 25/11/2026 manda sobre la biblia antigua (`docs/lore/biblia_narrativa_propuesta_1.md`,
`THE FOG - Plan Maestro/02 - Biblia narrativa.md`) y sobre el prólogo del archivo de Twine
(`Documents/Twine/Stories/THE FOG _ Playthrough de decisiones.html`). Twine se usa para consultar y probar las ramas.

Este documento separa **lo implementado** (sección 2) de **lo probado en Play** (sección 3). Nada está en un commit.

## 1. El recorrido aprobado

1. **Noche del 11 de noviembre de 1987.** Daniel, en el cuartel (la casa del guarda), lee su diario. En la tele dicen
   que ha habido una explosión en la mina de Valdara, que se investigan las causas y que la mina queda cerrada
   temporalmente. Se va a dormir.
2. **Sobre las cuatro de la madrugada del 12.** Despierta y descubre el apagón. Comprueba el interruptor o mira por
   la ventana. Coge la linterna, sale, encuentra la gasolina junto a la furgoneta, rellena el generador y lo arranca.
3. **Camino a la torre grande**, a pie: 110 m por el sendero del tendido, con una luz por poste.
4. **Primera vigilancia.** En la cabina, el cabo Salcedo pide por la emisora que compruebe por las cámaras si el
   camino de Valdara sigue abierto. La cámara 03 muestra la niebla cruzando la pista de la mina y a alguien parado
   que descarga el peso de una pierna.
5. **Vuelta al cuartel.** Daniel entra y cierra. Fred llega por el sendero, se detiene ante la puerta, da dos golpes
   y espera. **La entrega acaba ahí**, con Fred en el porche. Después vendrán la conversación, las tres decisiones
   (abrir, pasarle una manta sin abrir, cerrar) y la anotación del diario.

Cronología fijada: la explosión **ya ha ocurrido** cuando sale la noticia; el apagón **se descubre al despertar**; la
causa y el vínculo entre ambos se investigan después. Ya no suena ninguna explosión de madrugada.

## 2. Implementado

### 2.1 Qué es cada cosa en la escena

- Escena activa: `Assets/Scenes/Bosque.unity` (primera de Build Settings). Se genera con código
  (`THE FOG → Bosque → 2`); no se edita a mano.
- **La caseta y el cuartel son el mismo edificio**: el objeto `CASA DE DANIEL`, en el claro central (11, −8). Ahí
  empieza la partida y ahí vuelve Daniel desde la torre. En los textos nuevos se le llama «el cuartel»; en el mapa,
  «CUARTEL DEL GUARDA».
- **La torre grande** es `TORRE DE DANIEL`, en el claro del oeste (−100, −8), a 110 m por el ramal del tendido. No se
  ha movido: el trayecto a pie es parte del juego.
- El generador (costado de la leñera) alimenta diez luces, en este orden: la suya, la bombilla del cuartel, el
  porche, cinco postes del sendero, el pie de la torre y la cabina. **Sigue a oscuras todo lo demás**: el camino de
  Valdara (sur), la pista de la mina (norte), La Carbonera, Las Peñas y el pueblo entero.

### 2.2 El cuartel ampliado

- `tools/bosque_cuartel.py` (Blender, sin abrirlo) alarga la cabaña del pack **4 m por detrás**: corta el modelo
  entre las ventanas laterales y la pared del fondo, aleja lo de detrás y prolonga las UV de muros, suelo y tejado
  con la misma densidad. Mismos troncos y mismas texturas (norma 4). Sale `Edificios/Cabana_Ampliada.fbx`; la
  cabaña original no se toca. Interior: de 5,7 × 5 m a **9,7 × 5 m**.
- El frente no se mueve (puerta, porche, ventanas, estufa, escritorio, generador, leñera): todas las coordenadas
  del constructor siguen valiendo de la mitad hacia la puerta.
- Distribución (`BosqueAsentamiento.cs`): **entrada** con la estufa, el escritorio de la radio y el interruptor;
  **cocina** en la pared de la encimera; **estancia** con mesa de comer y tres sillas bajo la bombilla; **rincón de
  dormir** al fondo (cama, mesilla con la linterna, librería, mochila, calendario y foto). Queda **libre** el lado
  de la pared del generador, del fondo hasta la cocina (unos 3 × 1,7 m), para alojar a Elena y a un par de refugiados.
- El bosque no se ha movido: lo que caía en la planta nueva se retira después de plantar (2 objetos), igual que se
  hace con la calle del tendido. Los recuentos de árboles, rocas, troncos, arbustos y hierba son los del 20/11.
- `MundoBosque.Fondo` (4 m) lo mide el juego en la propia escena: con una escena sin reconstruir vale 0.

### 2.2 bis La torre

- No cambia de sitio ni de modelo. Un arreglo: **el hueco de la plataforma por el que sale la escalera se ha alargado
  0,8 m** (`BosqueAsentamiento.AgrandarHuecoDeLaEscalera`, sobre una copia de la malla). Tal como venía, se podía
  subir pero **no bajar**: bajando, Daniel llegaba al canto del hueco un peldaño más alto y se daba con la cabeza en
  la plataforma. Hasta ahora nadie tenía que bajar (la partida acababa arriba); con la vuelta al cuartel, sí.

### 2.3 Modelos

- **Reutilizados:** edificio, muebles de Josemi (cama, mesita, librería, escritorio, corcho, radiador, ventana,
  alfombra, planta), poste de luz, linterna, bidón, generador, torre, sillas y cacharros del pack.
- **Nuevos, provisionales** (el constructor usa el de Josemi en cuanto exista en `Assets/Models/Retro/Tripo/`):
  - `interruptor`: interruptor antiguo de baquelita, hecho en Blender (`tools/bosque_interruptor.py`, 268
    triángulos, en `Assets/Models/Retro/Blender/interruptor/`). Junto a la puerta, por dentro. Es una de las dos
    comprobaciones del apagón.
  - Luz del porche: el aplique industrial de Poly Haven que ya estaba en el proyecto (`industrial_wall_lamp`),
    al lado del pomo. La luz del porche sale de él.
  - Mesa de comer: `wooden_table_02` de Poly Haven (ya estaba en el proyecto).
- **Sin hacer** (de Josemi, tabla en [PENDIENTE_BOSQUE.md](PENDIENTE_BOSQUE.md)): bombilla del techo (hay foto de
  referencia en `fotosmodelosthefog/`), farola del sendero, diario, walkie y mapa de pared (los tres se abren con
  J, T y M sin modelo; su sitio en el escritorio y la pared no ha cambiado), cuadro eléctrico, televisor y emisora
  definitivos.
- **Retirado del prólogo:** el detector del abuelo (su primera aparición será en el sótano de Manuel; el modelo
  sigue en `Tripo/detector`). También el «cuaderno del abuelo»: los papeles del escritorio son ahora la **carta de
  incorporación** de Daniel.

### 2.4 Textos (`BosqueGuion.cs`)

- **Informativo:** «Última hora. Esta tarde se ha registrado una explosión en la mina de Valdara.» / «Se investigan
  las causas. Por el momento no hay más datos oficiales.» / «La mina queda cerrada temporalmente y el acceso,
  cortado hasta nuevo aviso.» Ya no hay temblores.
- **Salcedo:** cuenta el apagón de las cuatro, no una explosión de madrugada. De la mina sabe lo que dijo el
  informativo. Encarga mirar el camino de Valdara por las cámaras y volver al cuartel.
- **Diario** al día con la historia actual: primer trabajo, Manuel ha muerto y nadie sabe de qué, la llave de su
  casa sin usar, Sofía. Entradas nuevas: apagón (Daniel despierta por el silencio de la tele), llamada y cámaras
  (con un párrafo más si se fijó en la pista de la mina).
- Misiones nuevas: «Comprueba el camino de Valdara», «Vuelve al cuartel», «Llaman a la puerta».

### 2.5 La partida (`BosqueJuego*.cs`)

- Fases nuevas tras la llamada: `Vigilancia` → `Vuelta` → `Fred` → `Fin`.
- **Cámaras** (monitor de la cabina): 01 sendero, 02 camino de Valdara, 03 pista de la mina, 04 cuartel. Mirar la 02
  unos segundos cumple el encargo. En la 03 la niebla cruza la pista (banco de partículas del color de la niebla)
  y, si se aguanta 7 s, Daniel distingue a alguien parado. Eso queda guardado (`ObservoLaPista`) para la pregunta
  que podrá hacerle a Fred.
- **Vuelta:** al entrar en el cuartel Daniel cierra por dentro (cuando ya no está en el vano). La puerta queda
  bloqueada (`PuertaAbatible.bloqueada`).
- **Fred** (`FredLlegada.cs`, objeto `FRED`): sale de «Fred inicio» (pista de la mina, a 42 m), baja al cruce, sube
  al porche, se planta en «Fred espera», da dos golpes en «Fred contacto» y pasa a esperar. Se activa **una sola
  vez** (`Llegar()` devuelve `false` a partir de la segunda). Avisa por eventos: `AlPaso` (pisadas de grava y de
  tablas, con posición), `AlGolpe` (cada nudillo) y `AlTerminarLlamada` (para el futuro guion de la puerta).
  No atraviesa la hoja: espera fuera del arco de la puerta, que abre hacia fuera.
- **Final de la entrega:** con Fred esperando, al ir a abrir la puerta (E) o pasados 75 s, corte a negro y tarjeta.
- Atajos de prueba (solo en el editor): F9 dormir, F10 al generador, F11 a la cabina y **F12** ante el cuartel con
  el encargo hecho.

### 2.6 Interfaz (`BosqueInterfaz*.cs`), con `interfaz.jpeg` como referencia

- **Arriba:** brújula de cinta (150° a la vista, norte = +z, igual que el mapa) y la **hora** de la partida debajo
  (22:31 al empezar; 04:17 al despertar).
- **Abajo a la derecha:** tres accesos discretos con icono: **M Mapa**, **J Diario**, **T Walkie**. Se avivan en
  ámbar si hay una entrada sin leer o una llamada.
- `M` abre y cierra el mapa; al cerrarlo Daniel vuelve a moverse. `J` sigue siendo el diario (la `D` es de andar).
- **Indicaciones breves del apagón** (arriba a la derecha, una vez cada una): comprobar la luz, la linterna, la
  gasolina, rellenar el generador y tirar del arranque.
- Mochila, salud, resistencia, cargas de linterna y estado de niebla: sin hacer, hasta que tengan función.

### 2.7 Fred: qué hay y qué falta

- Hecho antes: lámina, ficha y `Fred_Rig.blend` (20 huesos). Copiados a `ArtSource/Blender/Fred/`.
- Hecho ahora:
  - `tools/fred_animaciones.py`: cuatro acciones sobre el esqueleto — `Fred_Andar` (ciclo in situ, 1,07 s, cojea
    un poco), `Fred_Parado`, `Fred_Llamar` (2,2 s; el nudillo toca en 0,667 s y 1,100 s, a 0,1 mm del punto
    acordado) y `Fred_Esperar` (7,5 s; descarga la pierna derecha y cambia el peso un momento).
  - `tools/fred_exportar.py`: FBX en metros, mirando a +Z, una toma por acción.
  - `Assets/Editor/Entorno/FredPersonaje.cs` (`THE FOG → Fred → 1`): Avatar humanoide propio, bucles, los dos
    eventos «Golpe», controlador y `Fred.prefab`. El constructor usa ese prefab en cuanto existe.
  - Las tres referencias de la escena (inicio del sendero, espera y contacto), medidas sobre la puerta real.
- **A 26/11:** la malla llegó; están hechos la malla de juego (8.868 triángulos) y el esqueleto ajustado, y
  rehechas las animaciones, pero no los pesos ni el montaje. Guía: `ArtSource/Blender/Fred/en_curso/LEEME.md`.
- **Faltaba a 25/11:** la malla de Fred (la pasa Josemi), ajustar las longitudes de los huesos a ella, los pesos, las
  texturas y repetir el montaje. Mientras tanto, en la escena **Fred es la silueta estática del pack**, que el
  juego mece al andar y al esperar. Es provisional.

## 3. Probado en Play

**Cómo:** `Assets/Tests/BosquePruebaDriver.cs` (`THE FOG → Bosque → 4`) entra en Play y hace la partida entera con un
teclado simulado: anda con la W, mira hacia donde va, usa con la E cuando el juego ofrece el rótulo. Sin F9–F12 y
sin teletransportes. Deja [primera_entrega_prueba.json](primera_entrega_prueba.json) y las capturas de
[../capturas/primera_entrega/](../capturas/primera_entrega/). La variante corta (`→ 5`) repite solo el final con F12:
[primera_entrega_prueba_final.json](primera_entrega_prueba_final.json).

**Pasada definitiva: superada, 45 comprobaciones, 0 fallos, 0 avisos, 8 min 22 s.** Lo que comprueba, punto por punto
con sus medidas, está en la sección 0 de [RELEVO.md](../../RELEVO.md). En corto:

| Qué pedía el relevo | Resultado en Play |
|---|---|
| Informativo y apagón cuentan la misma cronología | Explosión en el informativo de las 22:36; despertar a las 04:17 con las 10 luces apagadas; Salcedo no la sitúa de madrugada |
| La gasolina y el generador funcionan | Bidón recogido y gastado, arranca al tercer tirón, 10 de 10 luces |
| `M` devuelve el control al cerrarse | Sí: Daniel anda 0,6 m con la W nada más cerrar |
| Las cámaras son accesibles | Sube andando los tres tramos, abre la cabina, usa el monitor, y **baja** (tras alargar el hueco de la plataforma) |
| Fred llega una vez | Sí; la segunda petición no hace nada |
| Sin atravesar la puerta | No pasa de x = 2,34 (la hoja está en 1,99) |
| Dos golpes audibles desde dentro | Dos golpes, a 0,45 s, a 3 m de Daniel y con volumen ≈ 0,96. **Medidos, no escuchados** |

Capturas: [HUD al empezar](../capturas/primera_entrega/01_inicio_hud.png) ·
[diario](../capturas/primera_entrega/03_diario_p4_hoy.png) · [mapa](../capturas/primera_entrega/04_mapa.png) ·
[noticia](../capturas/primera_entrega/07_noticia_explosion.png) ·
[rincón de dormir](../capturas/primera_entrega/08_rincon_de_dormir.png) ·
[interruptor](../capturas/primera_entrega/10_interruptor.png) ·
[vuelve la luz](../capturas/primera_entrega/13_vuelve_la_luz.png) ·
[sendero](../capturas/primera_entrega/15_sendero_medio.png) · [llamada](../capturas/primera_entrega/18_llamada.png) ·
[cámara 02](../capturas/primera_entrega/20_cam02_camino_de_valdara.png) ·
[cámara 03](../capturas/primera_entrega/22_cam03_alguien_en_la_pista.png) ·
[cámara 04](../capturas/primera_entrega/23_cam04_cuartel.png) ·
[Fred por el sendero](../capturas/primera_entrega/27_fred_por_el_sendero.png) ·
[Fred en el porche](../capturas/primera_entrega/28_fred_espera_en_el_porche.png) ·
[desde dentro](../capturas/primera_entrega/29_dentro_llaman_a_la_puerta.png) ·
[final](../capturas/primera_entrega/30_final.png). El cuartel con luz de trabajo:
[desde el fondo](../capturas/primera_entrega/edit_03_desde_el_fondo.png),
[rincón de dormir](../capturas/primera_entrega/edit_02_rincon_de_dormir.png),
[entrada](../capturas/primera_entrega/edit_04_entrada_por_dentro.png).

**Sin probar:** el sonido (nadie lo ha oído), una partida a mano, el personaje real de Fred, el mando y una
compilación. Detalle en RELEVO.md.

## 4. Para repetir

```
bash tools/compilar_sin_unity.sh                      # debe acabar en COMPILA
# Con Unity Hub abierto (si no, el modo batch no encuentra licencia):
Unity.exe -batchmode -quit -projectPath . -executeMethod TheFog.EditorTools.Entorno.BosqueBuilder.Build
Unity.exe -projectPath . -executeMethod TheFog.EditorTools.BosquePrueba.Ejecutar        # entera, sin atajos, ~9 min
Unity.exe -projectPath . -executeMethod TheFog.EditorTools.BosquePrueba.EjecutarFinal   # solo el final, ~3 min
```
