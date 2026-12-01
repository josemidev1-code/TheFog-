# Hilo infectados (rama `claude/infectados`, 1/12/2026)

La fase cazadora de los infectados. Cubre quién caza, dónde y cuándo, y cómo llega un infectado a la puerta según la
bombilla del porche. Incluye la máquina de estados del cazador (dos segundos de mirada y carrera a cuatro patas), el
tope de sueltos y la probabilidad de cruzarse con uno. También las cartas de la noche (grupo F de `EVENTOS.md`), el
enganche con el motor y los componentes de Unity, con el caso `noche_fuera`. Manda el apartado 5 del guion maestro,
«Los infectados hablan».

## Escrito, compilado, probado

| | Estado |
|---|---|
| Código escrito | Todo lo de este informe |
| Compilado | La lógica pura y el enganche, con .NET 8 y C# 9 (como Unity 6), junto al núcleo real del motor. Los componentes de Unity, contra los esbozos de `tools/integracion` más los míos (`tools/infectados/ComprobarUnity`): 0 errores. Eso no es el compilador de Unity |
| Probado fuera de Unity | `PruebaInfectados`: 12.169 comprobaciones y 300 partidas con el motor de este repositorio, sin fallos. `PruebaCartas`: 300 partidas con el motor de `claude/caminos`, en las que salen las 9 cartas, sin errores de datos ni avisos. La misma semilla da la misma partida, y guardar y cargar a media partida deja el mismo estado (166 cargas) |
| Probado en Unity | **Nada.** No hay Unity en esta máquina. Nadie ha oído los sonidos ni ha visto moverse a un cazador |

## 1. Qué cambia para quien juega

- **De día, al aire libre, ningún infectado caza nunca.**
- **La bombilla del porche decide** (aprobado por Josemi). Encendida, el infectado llega como persona, llama, habla y
  miente. Apagada (por ahorrar o porque se paró el generador) y con niebla 2 o más, puede llegar como cazador:
  - No llama. Daniel oye una respiración baja tras la puerta y sale `noche_mirilla`.
  - Si mira por la mirilla, ve el ojo dos segundos y luego llega el golpe (decisión con tiempo).
  - Si da la luz, el cazador se va a cuatro apoyos.
  - Con la puerta cerrada no se muere. Por la mañana quedan los arañazos.
- **Etapas** (propuesta pendiente de aprobar, guion §11.5):
  - La etapa 1 nunca caza.
  - La etapa 2 solo caza en un interior a oscuras del todo.
  - La etapa 3 o más caza de noche en cualquier sitio sin luz cálida.
  - Un infectado de etapa 2 acogido es seguro mientras haya estufa o luz.
- **El cazador en la escena.** Está de pie, a lo suyo. Si ve a Daniel, se queda mirándolo, quieto y en silencio, entre
  1,65 y 2,35 s. Luego pasa a cuatro patas y corre a 6,2 m/s, más que Daniel corriendo (4,5). Corriendo no se le gana.
  Daniel se libra así:
  - con luz cálida o calor;
  - metiéndose en la furgoneta o en la iglesia;
  - rompiendo la línea de vista. Si deja de percibirlo 3 s, pierde el rastro, busca 6 s y vuelve a lo suyo.

  Se le oye más de lo que se ve:
  - respiración baja, pasos arrastrando un pie y, de tarde en tarde, un tarareo lejano;
  - silencio total en la mirada;
  - apoyos de cuatro en cuatro, desiguales, en la carrera;
  - la niebla apaga el sonido.

  Aparece a media distancia (22–34 m), a la espalda de Daniel y fuera de su vista, nunca en una luz cálida.
- **Si la noche pilla a Daniel fuera** (`noche_fuera`, la pone el hilo cabaña), se tira el cruce:
  - Cada 75 s mientras siga fuera.
  - Como mucho, 3 cazadores sueltos a la vez.
  - Si la noche pillara fuera, el cruce sale con estas frecuencias: el jueves 27 %, el viernes 42 %, el sábado 58 %, el
    domingo 60 % y el lunes 73 %, con un techo de 85 %. Sube con los días y con la niebla.
  - Salen los infectados de fuera que decide el motor; pesan más los de etapa alta. Si no hay ninguno, sale uno sin
    nombre, de los del monte (`permitirSinNombre`).
- **Si un cazador le alcanza**, sale la pantalla de muerte (con reintento).
- **Las cartas de la noche** del grupo F ya están escritas: mirilla, bombilla que tiembla, generador que se para,
  tejado, perro, cama vacía y ventana. Tienen sonido en la cabaña: la respiración tras la puerta, el golpe y los cuatro
  apoyos en el tejado.

## 2. Cómo está montado

```
Assets/Scripts/Infectados/Nucleo/           C# puro, sin UnityEngine
  ReglasInfectados.cs        todo lo ajustable y la raíz del JSON
  EtapasCaza.cs              quién caza y dónde (PuedeCazar), la bombilla (ComoLlega), peligro dentro de la cabaña
  MaquinaCazador.cs          normal → mirada → carrera → alcanzado / pierde el rastro / retrocede
  CruceInfectados.cs         si hay cruce y quién sale: tope, probabilidad por día, niebla y ocasión; determinista
  CandidatosMotor.cs         lee del motor quién está infectado y dónde; banderas que usa el sistema
  EngancheMotorInfectados.cs escucha al motor sin tocarlo y pone o lee banderas (ver abajo)
Assets/Scripts/Infectados/                  componentes de Unity
  DirectorCazadores.cs       se instala solo; conecta el enganche, noche_fuera, alcance y muerte, sonido de las cartas
  CazadorInfectado.cs        percepción, movimiento y modelo opcional de un cazador
  SonidoCazador.cs           lo que se oye de un cazador
  LuzCalida.cs               luces cálidas y calor que frenan (marca a mano o detección por color)
  RefugioInfectados.cs       furgoneta, iglesia, cabaña: sitios donde no entran
  CargaInfectados.cs         lee el JSON y los sonidos
Assets/Resources/Infectados/infectados.json  reglas y rutas de sonido
Assets/Resources/Cartas/noche_*.json         las 9 cartas de la noche
tools/infectados/            PruebaInfectados, PruebaCartas, ComprobarUnity y comprobar.sh
```

- **Quién está infectado lo decide el motor** (semilla y madrugadas). Aquí solo se leen `VecinoEstado.estado` y
  `VecinoEstado.Etapa`.
- **Es determinista y no toca el azar del motor.** Cada cruce usa su propio `System.Random`. La semilla se mezcla (FNV-1a) a
  partir de la semilla de la partida, el día, la ocasión y la vez; la vez sale del estado, no de la memoria. Al cargar
  una partida, el motor repite las acciones y con ellas los eventos, así que el enganche vuelve a dejar lo mismo.
  Comprobado.
- **No se ha tocado el motor ni el contrato.** `EngancheMotorInfectados` escucha `FaseEmpezada`, `PuertaResuelta` y
  `EstadoPartida.EfectoAplicado`:
  - Al empezar la noche pone `cazador_en_puerta`. Hace falta la bombilla apagada (sin `luz_porche` o con
    `torre_sin_corriente`), niebla 2 o más, un infectado de fuera que caza de noche y la tirada de cruce «puerta».
  - Al empezar la noche pone `perro_grune_puerta` si viene un infectado (los visitantes de la noche ya están elegidos),
    y `perro_grune_dentro` si duerme dentro un infectado.
  - Al quedarse alguien fuera pone `noche_puerta_fuera`, `noche_puerta_infectado`, `noche_puerta_caza` y
    `noche_puerta_<id>`.
  - Consume las marcas `bandera:inf_*` que dejan las cartas:
    - `inf_salir_gasolina`: con un cazador en la puerta, le alcanza.
    - `inf_tranca_fuera`: deja `<id>_fuera`.
    - `inf_salir_generador`: cruce «generador» desde el viernes y con niebla.
    - `inf_espera_alba`: los infectados de dentro suben un punto de gravedad.
    - `inf_espera_dia`: sin leña y sin luz, un infectado de etapa 2 o más le alcanza.
  - Las banderas de una sola noche se quitan al empezar la fase siguiente; las de la puerta, por la mañana.
- **El director se instala solo** con `RuntimeInitializeOnLoadMethod` y `DontDestroyOnLoad`: no hay que colocarlo ni
  tocar ninguna escena. Pone `RefugioInfectados` en los objetos «Furgoneta» (radio 1,8 m) e «Iglesia» (radio según sus
  mallas).
- **Luz cálida:**
  - Cuentan los objetos con `LuzCalida`, que solo frenan con su Light encendida.
  - Cuentan también las luces puntuales y focos encendidos de color cálido.
  - No cuentan la linterna de Daniel (la niebla le hace pared) ni las luces que se llamen «Sodio», «Farola» o «Fria».
- **Muerte al ser alcanzado:**
  - Quedan `alcanzado_cazador` y `alcanzado_cazador_<fuera|dentro|luz_baja>`, y se lanza el evento estático
    `DirectorCazadores.DanielAlcanzado(id, contexto)`.
  - Se abre `PantallaMuerte.Mostrar(id)` con la primera de `muertesCandidatas` que exista en `muertes.json` y cuyas
    condiciones se cumplan: `cazador_noche` (pedida, no existe), `exposicion_noche`, `niebla_sin_linterna`,
    `tarareo_monte`, `camara03`. Dentro de la cabaña se usa `infectado_dentro`.
  - Si ninguna cumple, sale `cazador_noche`, que hoy enseña «Has muerto. Nadie apuntó cómo.».
- **Para ver al infectado** hay que asignar `modeloCazador` en el director o dejar un prefab en
  `Resources/Infectados/infectado`. Si el modelo tiene un Animator con los parámetros `Estado` (int), `Velocidad`
  (float) y `CuatroPatas` (bool), los recibe. Sin modelo no se coloca nada visible: solo suena.

### Las cartas

| Carta | Cuándo sale | Notas |
|---|---|---|
| `noche_mirilla` | Obligatoria si `cazador_en_puerta` (bombilla apagada, niebla ≥ 2) o encadenada desde `noche_luz_baja` | 3 opciones de la ficha. «Mirar por la mirilla» abre `noche_mirilla_golpe` |
| `noche_mirilla_golpe` | Encadenada | ⏱ 6 s; si se agota, «Aguantar la puerta». Imagen `mirilla_ojo` (campo `imagen`) |
| `noche_luz_baja` | Sorteo, con alguien fuera esta noche, bombilla encendida y `generador_justo` o gasolina ≤ 1 | Variantes de resultado según sano, infectado o cazador |
| `noche_generador` | Sorteo, con `generador_justo` (hilo cabaña) | «Esperar al alba» deja `torre_paro_noche` para la voz |
| `noche_tejado` | Sorteo, desde el viernes, niebla ≥ 2 | «Apagarlo todo» con un etapa 2+ dentro abre `noche_cama_vacia` |
| `noche_perro` | Obligatoria, con `perro_suelto` o Tomás dentro, y con algo a lo que gruñir | Solo información («[Seguir]»), antes de los visitantes |
| `noche_cama_vacia` | Sorteo, con un expuesto o infectado dentro, o encadenada desde el tejado | Una variante por vecino (él o ella, nombre) |
| `noche_ventana` | Sorteo, con un infectado dentro | Prueba de la estufa → `sabe_de_<id>` → `noche_ventana_despues` |
| `noche_ventana_despues` | Encadenada (y otra noche, dentro de `noche_ventana`) | «Vete. Ahora», «A la torre», «Esperar a que sea de día» |

## 3. Cómo probarlo

### Sin Unity (SDK de .NET 8, sin paquetes)

```
git fetch origin claude/caminos
bash tools/infectados/comprobar.sh                    # o: comprobar.sh <rama del motor> <partidas>
```

Hace tres cosas: la lógica pura, las cartas con el motor de caminos (sacado con `git archive`) y la compilación de los
componentes contra los esbozos. Tiene que acabar en `TODO BIEN`. Cuando caminos esté fusionado, se usa
`comprobar.sh .`.

### En Unity (necesita `claude/caminos` fusionado antes; ver riesgos)

1. Abrir el proyecto y esperar a que compile. En la consola no debe haber errores con `[Infectados]`. Si falta el JSON
   o un sonido, sale un aviso con la ruta.
2. **La puerta con la bombilla apagada.**
   - Partida con semilla fija (`ArranquePartida.semilla`, por ejemplo 1234). Jugar hasta una tarde con niebla 2 o más,
     elegir «Apagarla» en `casa_luz_porche` y no abrir a nadie.
   - Si esa noche hay un infectado de etapa 3 (o sale uno sin nombre), al empezar la noche se oye una respiración muy
     baja junto a la puerta, por fuera. Luego sale la hoja «Sin llamar».
   - «Mirar por la mirilla»: hoja «La mirilla», raya de tiempo, dos segundos de silencio y el golpe en la puerta.
   - «Dar la luz del porche»: un roce y apoyos que se alejan.
   - Comprobar las banderas con la depuración del motor (`DepuracionPartida`): `cazador_en_puerta` mientras dura y
     `sabe_cazan` / `luz_porche` según lo elegido.
3. **El tejado.** Desde el viernes, con niebla 2 o más, puede salir «El tejado». Se oyen grupos de cuatro apoyos que
   van de la chimenea al alero.
4. **noche_fuera** (necesita el hilo cabaña, que pone la bandera).
   - Quedarse en Valdara tras la campana. También se puede forzar con la bandera `noche_fuera` desde la depuración.
   - En la consola: `[Infectados] Cruce noche_fuera dN nN: …`.
   - Si hay cruce, a los pocos segundos (hasta 25) se oye algo a la espalda: respiración, pasos arrastrados. Con modelo,
     se ve a lo lejos en la niebla.
   - Mirar hacia él: se queda quieto y todo calla unos dos segundos. Luego, apoyos rápidos que se acercan.
   - Huir a la iglesia o junto a una luz cálida: retrocede y queda `librado_cazador_iglesia` / `_luz`.
   - Dejarse alcanzar: consola `[Infectados] Alcanzado por …`, bandera `alcanzado_cazador_fuera` y pantalla de muerte.
5. **Ajustar:** todo está en `Assets/Resources/Infectados/infectados.json`:
   - tiempos de mirada, velocidades, distancias de vista y de aparición;
   - tope, probabilidades por día, niebla y ocasión;
   - etapas;
   - muertes candidatas;
   - rutas de sonido.

## 4. Archivos tocados

Nuevos:
- `Assets/Scripts/Infectados/Nucleo/{ReglasInfectados,EtapasCaza,MaquinaCazador,CruceInfectados,CandidatosMotor,EngancheMotorInfectados}.cs`
- `Assets/Scripts/Infectados/{DirectorCazadores,CazadorInfectado,SonidoCazador,LuzCalida,RefugioInfectados,CargaInfectados}.cs`
- `Assets/Resources/Infectados/infectados.json`
- `Assets/Resources/Cartas/noche_{mirilla,mirilla_golpe,luz_baja,generador,tejado,perro,cama_vacia,ventana,ventana_despues}.json`
- `tools/infectados/` (`PruebaInfectados/`, `PruebaCartas/`, `ComprobarUnity/`, `comprobar.sh`, `nuget.config`, `.gitignore`)
- este informe

Compartidos:
- `tools/integracion/ComprobarUnity/Esbozos.cs`: dos líneas marcadas `// Hilo infectados`, para `Animator.parameters`
  y `AnimatorControllerParameter`.
- `docs/coordinacion/HILOS.md`: mi fila.

Ningún `.meta` ni ninguna escena.

## 5. Riesgos y lo que no he podido comprobar

1. **Las cartas necesitan `claude/caminos` fusionado antes.** Usan su gramática (`|`, `&`, `dentro:`, `torre:`,
   `testigo:`, `vecino:<id>:torre`, `visibleSi`, `variantes`).
   - Con el motor de `main` no salen: sus condiciones no se cumplen.
   - El motor avisa de condiciones desconocidas. Por eso `tools/integracion/PruebaFlujo` de esta rama da avisos hasta
     fusionar caminos.
2. **Muerte y guardado.**
   - El motor guarda después de cada decisión, así que el guardado ya lleva la decisión que mató a Daniel. Al cargarlo,
     el motor la repite y el enganche volvería a matarle.
   - El director no hace caso de alcances en los 3 s siguientes a conectar un motor o a cerrar la pantalla de muerte.
     Así no hay bucle, pero tras recargar Daniel sigue como si hubiera sobrevivido (con la bandera puesta).
   - Lo correcto es que, al continuar tras una muerte, se cargue el estado de antes de la última decisión. Es cosa del
     motor o del hilo de finales (`PantallaMuerte.AlContinuar`, que hoy nadie escucha).
3. **Cartas encadenadas.** El motor solo saca cartas encadenadas al empezar cada fase. Por eso `noche_mirilla` (desde
   `noche_luz_baja`), `noche_cama_vacia` (desde el tejado) y `noche_ventana_despues` salen al empezar la madrugada, no
   en el momento. `noche_mirilla_golpe` sí sale enseguida porque la mirilla es obligatoria y va en el primer hueco. Si
   ya hay otra encadenada en ese hueco, el golpe pasa a la madrugada.
4. **Lo que ponen otros hilos.**
   - `generador_justo` lo pone el hilo cabaña. Sin él no sale `noche_generador`, y `noche_luz_baja` solo sale con
     gasolina ≤ 1.
   - `perro_suelto` lo pone `valdara_perro` (valdara-degrada), igual que la comida del perro.
   - `noche_fuera` y quitarla al encerrarse, el hilo cabaña.
5. **Detección de luz cálida por color.** Puede contar alguna luz que no debería, o no contar la estufa si no tiene
   Light. Hay que mirarlo en las dos escenas y, si hace falta, poner `LuzCalida` a mano o apagar
   `LuzCalida.DetectarPorColor`.
6. **Movimiento sin NavMesh:** va en línea recta, rodea lo que tiene delante y se pega al suelo con un rayo. En el pueblo
   puede quedarse atascado en esquinas. Sin colisionador propio, puede atravesar algo fino.
7. **Daniel se mide desde `Camera.main`.** Los pies se toman como la cámara menos 1,6 m.
8. **Un infectado de etapa 1–2 con la bombilla apagada llega como persona**, no como cazador. Es la regla de la bombilla
   combinada con las etapas, porque el porche es fuera (`etapaCazadorPorche`, 3). Con las etapas sin aprobar, se cambia
   en el JSON.
9. **«Salir a echar gasolina» con un cazador en la puerta mata.** Aplica la regla de §5: etapa 3 de noche sin luz
   cálida. Se puede quitar con `luzBajaAlcanza: false`.
10. Nada de lo de Unity se ha visto ni oído: la mezcla, el filtro de niebla, si la mirada de dos segundos da miedo o
    parece un fallo, ni la velocidad de 6,2 m/s.

## 6. Lo que pido al coordinador

1. **Una pantalla de muerte propia, `cazador_noche`**, en `muertes.json` (hilo de finales). Hasta entonces se usan las
   que encajan por condiciones o «Nadie apuntó cómo».
2. **El texto de lo que hace un infectado de etapa 1–2** en `noche_luz_baja` al pasar Daniel a su lado. Ahora solo «se
   queda donde estaba, un paso fuera de la luz», que es lo que dice §5.
3. **Banderas nuevas** que dejan las cartas para ecos que escriben otros. Las he tenido que nombrar yo:
   - `torre_paro_noche`: la voz dice «doce minutos sin depresión».
   - `tejas_movidas`: por la mañana.
   - `atranco_ventana`: él o ella pregunta por qué.
   - `perro_grunio`.
   - `sabe_de_<id>`.
   - `librado_cazador_<modo>`.
   - `cruce_cazador_d<día>`.
   - `alcanzado_cazador`.
4. **Reparto:** según §12 del guion, `noche_ventana` y `noche_cama_vacia` son del hilo animo. Las he escrito porque
   venían en mi encargo; que animo no las repita.
5. **Aprobar las etapas** (§11.5). Todo el sistema las usa.

## 7. Lo que hay que pedir

Nada de esto existe en el proyecto. No se sustituye por primitivas: sin modelo, el cazador solo se oye. No he gastado
créditos de Tripo ni he descargado nada.

### Modelo
| Qué | Tamaño | Para qué |
|---|---|---|
| **Infectado genérico.** Adulto, con ropa de pueblo de 1987: chaquetón o zamarra empapada, pantalón de pana, botas o zapatillas. Piel gris en una pierna, ojos demasiado húmedos. Sin sangre ni heridas abiertas. Retro, de pocos polígonos (5–8 k), con texturas pequeñas y sucias | 1,70–1,80 m de pie; a cuatro patas, unos 0,9 m de alto y 1,6 m de largo | El cazador. Casi nunca se ve entero: en la niebla, a media distancia, a contraluz. Que la silueta a cuatro patas no sea la de un animal, sino la de un hombre que se mueve mal |
| Variantes de ropa o de cabeza (opcional) | — | Que no sea siempre el mismo. Bastan un par de chaquetas y un gorro |

Se entrega como prefab con un Animator en `Assets/Resources/Infectados/infectado.prefab`, o asignado en
`DirectorCazadores.modeloCazador`. Raíz en el suelo y mirando a +Z.

### Esqueleto
- Humanoide estándar (Mecanim *Humanoid*), con la raíz en el suelo entre los pies. Tiene que aguantar la postura a
  cuatro patas sin romperse: hombros y caderas con giro suficiente, y manos apoyadas con los dedos abiertos.

### Animaciones (en bucle, salvo las transiciones)
| Clip | Duración | Notas |
|---|---|---|
| `quieto` | 4–6 s, bucle | De pie, con el peso en una pierna y la cabeza algo ladeada. Casi no se mueve |
| `andar` | bucle | Despacio (0,7 m/s), arrastrando un pie (la cojera). No es un zombi: anda como alguien cansado |
| `mirar` | 2–3 s, bucle | Quieto, mirando a cámara. Solo se mueven la respiración y un ladeo lento de la cabeza |
| `a_cuatro_patas` | 0,4–0,5 s, una vez | Transición de pie a cuatro patas, de golpe, con una articulación que no dobla como debe |
| `carrera_cuatro_patas` | bucle | Rápida (6 m/s), con apoyos desiguales: ni del todo humana ni del todo animal |
| `retroceder` | bucle | Hacia atrás, encogido, alejándose de la luz sin darle la espalda |
| `husmear` | bucle | Agachado donde perdió el rastro, con la cabeza baja, girando |
| `de_pie` | 0,6 s, una vez | De cuatro patas a de pie, al volver a lo suyo |

Parámetros del Animator que lee el código:
- `Estado` (entero): 0 normal, 1 mirada, 2 carrera, 3 pierde el rastro, 4 retrocede, 5 alcanzado.
- `Velocidad` (m/s).
- `CuatroPatas` (bool).

### Sonidos (WAV mono, 44,1 kHz, secos y sin reverberación: la pone el hilo de sonido)
| Qué | Cuántos | Notas |
|---|---|---|
| Apoyos a cuatro patas en tierra, hojas, grava, madera y chapa | 6–8 por superficie | Manos y pies desiguales, que se encadenan de cuatro en cuatro. Hoy se usan, como provisionales, los pasos pesados de `Audio/Inquietante/Pasos` |
| Uñas en madera, a la altura de la rodilla | 4 | La puerta y el porche. Hoy, crujidos de madera provisionales |
| Carga contra la puerta | 3 | Un cuerpo, no un puño. Hoy, `Sint/golpe_puerta` como provisional |
| Cuatro apoyos en el tejado (chapa o teja) | 4 | Para `noche_tejado` |
| Respiración baja y húmeda, a la altura de la rodilla | 3 + bucle | Ya están `Cuerpos/respiracion_*`; falta una más baja y más húmeda |
| Respiración que se corta (al ver la luz) | 3 | Para el retroceso |
| Transición a cuatro patas (crujido de articulación, ropa mojada) | 3 | Lo que se oye en el segundo en que deja de estar de pie |
| Perro que gruñe bajo, sin ladrar | 3 | Para `noche_perro`. Hoy no suena nada |
| Imagen 2D `mirilla_ojo` | 1 | `Assets/Resources/Retratos/mirilla_ojo.png`, 960 × 540, según `IMAGENES.md`: la mirilla a oscuras con un ojo demasiado húmedo, muy cerca |
