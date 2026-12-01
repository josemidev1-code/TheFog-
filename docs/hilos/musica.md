# Hilo «Música»: la música de juego adaptativa y las canciones dentro del mundo

Rama `claude/desarrollo`, 2/12/2026. Manda `docs/coordinacion/guion/BANDA_SONORA.md` (apartados 2 y 4), con los dos
cambios de Josemi del 2/12: **la música de juego suena siempre, muy de fondo** (el silencio es para los efectos), y
**los efectos suenan aunque haya música** (la música nunca los bloquea ni los retrasa).

> **Qué se ha comprobado y qué no.**
> | | |
> |---|---|
> | Código escrito | Sí: director de música, momentos contados, canciones dentro del mundo y los enganches marcados `// Hilo música` |
> | Compilado | Contra esbozos de Unity (`tools/menu`, `tools/vistas`, `tools/infectados`, `tools/sonido`: TODO BIEN). No es el compilador de Unity |
> | Probado con .NET | La lógica: `bash tools/musica/comprobar.sh` simula 30 min de juego (huecos, diálogos, radio, tele, cazador, días) e imprime qué suena; comprueba las reglas en 200 partidas (MÚSICA BIEN) |
> | **Probado en Unity** | **Nada.** No hay ni un archivo de música todavía (Josemi los está generando con Suno) y nadie ha oído nada |

---

## 1. Los archivos que espera (lista exacta)

Todos en **`Assets/Resources/Audio/Musica/`**, en `.ogg` (mejor) o `.wav`, con el nombre exacto, en minúsculas y sin
espacios. **Si falta un archivo, ese momento calla y no hay errores**; si no hay ninguno, no suena nada.
La música del menú (`musica_menu`) no es de este hilo: va en `Assets/Resources/Audio/Menu/` (hilo `menu2`).

### 1.1 Música de juego (apartado 4): ocho temas, cada uno con tres capas o entero

| Tema | Momento | Capas (lo ideal) | O, si no hay capas |
|---|---|---|---|
| `juego_manana` | Mañana en la cabaña (y la fase «día» si Daniel no baja) | `juego_manana_base`, `juego_manana_melodia`, `juego_manana_tension` | `juego_manana` |
| `juego_pueblo` | Valdara de día | `juego_pueblo_base`, `juego_pueblo_melodia`, `juego_pueblo_tension` | `juego_pueblo` |
| `juego_tarde` | Tarde (cabaña, y Valdara tras la campana; tarde del prólogo) | `juego_tarde_base`, `juego_tarde_melodia`, `juego_tarde_tension` | `juego_tarde` |
| `juego_noche` | Noche encerrado (y Valdara de noche) | `juego_noche_base`, `juego_noche_melodia`, `juego_noche_tension` | `juego_noche` |
| `juego_puerta` | Alguien llama a la puerta | `juego_puerta_base`, `juego_puerta_tension` (sin melodía) | `juego_puerta` |
| `juego_caza` | Un cazador a menos de 22 m (sale a 32 m) | `juego_caza_base`, `juego_caza_tension` (sin melodía) | `juego_caza` |
| `juego_madrugada` | Madrugada (también la del prólogo) | `juego_madrugada_base`, `juego_madrugada_melodia`, `juego_madrugada_tension` | `juego_madrugada` |
| `juego_abuelo` | Casa del abuelo (el diálogo `casa_abuelo`) | `juego_abuelo_base`, `juego_abuelo_melodia`, `juego_abuelo_tension` | `juego_abuelo` |

- **Con capas**, hace falta al menos `_base`; `_melodia` y `_tension` son opcionales (si faltan, esa capa calla).
- **Las tres capas de un tema deben durar lo mismo y empezar a la vez** (los *stems* de una misma canción de Suno). El
  juego las arranca juntas con el reloj del audio; si no están alineadas, se nota.
- Que **cierren en bucle** y, si se puede, que duren un número entero de compases (a 60 BPM, múltiplo de 4 s).
- Si falta un tema, suena su respaldo (`musica.json → temas → respaldo`): puerta y caza → noche; abuelo → madrugada;
  mañana y pueblo → tarde; tarde → noche; noche ↔ madrugada.

### 1.2 Momentos contados

| Archivo | Cuándo | Quién lo pide |
|---|---|---|
| `cierre_demo` | Cierre de la demo: bajo la tarjeta y la voz de Varela (se aparta bajo la voz) y sube con «Continuará» | Ya enganchado (sustituye a la pista de la torre si existe) |
| `final_aire`, `final_cerrado`, `final_se_van`, `final_turno`, `final_ceniza` | Los cinco desenlaces | `DirectorMusica.PedirFinal("aire")` (o `"final_aire"`) — preparado, sin enganchar (no hay pantalla de finales en la demo) |
| `creditos` | Créditos | `DirectorMusica.PedirCreditos()` — preparado, sin enganchar |

### 1.3 Canciones dentro del mundo (apartado 2)

| Archivo | Aparato y cuándo |
|---|---|
| `radio_cancion_1` | Radio de la furgoneta, en el negro del viaje: jueves a la ida (siempre) y a la vuelta (la mitad de las veces) |
| `radio_cancion_2` | Transistor del bar de Valdara (ancla `bar`, en 3D, se oye a 14 m), el jueves |
| `radio_cancion_3` | El viernes, en la furgoneta y en el bar: la estática se la come a mitad y ya no vuelve |
| `radio_copla` | Radiocasete del abuelo: empieza cuando el diálogo enseña `casa_abuelo_cocina` y sigue mientras se está en la casa |
| `tele_pelicula`, `tele_dibujos`, `tele_concurso`, `tele_himno` | La tele, en su vista: programas `pelicula`, `dibujos`, `concurso` y `fin_emision` de `tele.json` |

**El truco:** desde el viernes, con probabilidad 0,35 cada vez que la furgoneta o el bar ponen la radio, suena
`radio_cancion_1` o `radio_cancion_2` a 0,86 de velocidad (más lenta y más grave), con la estática comiéndose la voz a
ratos. No hace falta otro archivo.

### 1.4 Ajustes de importación recomendados (en Unity, al llegar los archivos)

- `juego_*`: *Load Type* «Compressed In Memory» (o «Streaming» si pesan mucho), *Preload Audio Data* activado,
  Vorbis calidad 70, estéreo. **No** marcar «Load In Background» (el juego necesita la duración al arrancar).
- `radio_*` y `tele_*`: pueden ir en mono (*Force To Mono*): suenan por un altavoz pequeño.
- `cierre_demo`, `final_*`, `creditos`: «Streaming».

---

## 2. Cómo funciona

### 2.1 El director (`Assets/Scripts/Sonido/Musica/`)

| Archivo | Qué es |
|---|---|
| `NucleoMusica.cs` | La lógica sin Unity: datos (`ConfigMusica`), qué tema toca, capas, factores, compás. También `EleccionRadio` (qué canción pone cada aparato y el truco). Lo prueba el simulador |
| `DirectorMusica.cs` | El `MonoBehaviour`: lee el juego, hace sonar dos voces de tres capas; los momentos contados (`PedirCierreDemo`, `PedirFinal`, `PedirCreditos`, `PedirMomento`, `PararContada`) |
| `MusicaMundo.cs` | Las canciones dentro del mundo, con filtro de altavoz (paso alto 380 Hz, paso bajo 3,2 kHz, saturación 0,35, estática) |
| `Assets/Resources/Sonido/musica.json` | **Todo ajustable** |
| `tools/musica/` | Simulador de 30 minutos (`bash tools/musica/comprobar.sh [partidas]`) |

Lo crea el director de silencio al prepararse (una línea en `DirectorSilencio.Awake`), en el mismo objeto, en el bosque y
en Valdara. La música del mundo vive en un objeto propio que cruza escenas (el viaje en furgoneta).

**Qué tema toca**, por orden: cazador cerca → `juego_caza`; alguien en la puerta (`MotorPartida.VisitanteActual`) →
`juego_puerta`; un diálogo enseñando imágenes `casa_abuelo*` → `juego_abuelo`; prólogo → tarde/noche/madrugada según
el lecho de `BosqueSonido`; Valdara → pueblo (de día), tarde (tras la campana), noche; cabaña → la fase del motor.

**Las capas** (`musica.json → dias`):

| Día | Melodía | Tensión | Faltan notas | Tono de la melodía |
|---|---|---|---|---|
| Prólogo y jueves | entera (1) | 0 | no | afinada |
| Viernes | 0,8 | 0,45 | 25 % del tiempo, a ratos de 2–6 s | afinada |
| Sábado | 0,55 | 0,85 | 35 % | inestable ±1,2 % (dos senos lentos, media cero: las capas no se desfasan) y apagada (paso bajo 1,5 kHz) |

- **Niebla 3 o más:** solo la base (la caza y la puerta conservan la tensión: son tensión). El tema entero baja a 0,7.
- **Ánimo** (0–10; pleno desde 6): la melodía baja hasta ×0,35, faltan más notas (+25 %) y sale eco (filtro de reverb en la capa de melodía).
- **Peligro** (cazador cerca, visitante): la tensión sube hasta +0,7; el volumen del tema sube con `subePeligro`
  (caza ×1,5 y volumen 1,15; puerta ×1,4 y 1,1; los demás, poco).

**El nivel:** `volumenGeneral` 0,045 (≈ −27 dB respecto a un efecto a 1) por capa, con paso bajo a 2,4 kHz en todo. En
la simulación: dos capas a −27 dB suman −21 dB; la caza con el cazador a 10 m llega a −16 dB. Lo multiplica
`BosqueSonido.VolumenMusica`.

**Lo que la baja** (factor, bajada, vuelta):

| Qué | Factor | Baja en | Vuelve en |
|---|---|---|---|
| Conversación (cualquier `DialogoReproductor` activo o la de Fred) | 0,12 (−18 dB) | 1 s | 3 s |
| Algo dentro del mundo: vista abierta (la tele, la ventana…), canción del mundo audible, viaje en furgoneta, emisores `tele`, `voz`, `walkie`, `radio_carta`, `cierre_voz` | 0 | 0,8 s | 4 s |
| Hueco del director de silencio (`Silencio.Nucleo.EnHueco`) | 0,05 (−26 dB) | 1,5 s | 10 s |
| Un inquietante del director (cambia `UltimoInquietante`) | 0,7 (−3 dB) | 0,12 s, dura 0,5 s | 1,5 s |
| Negro de viaje, pantalla de muerte, cierre de la demo, momento contado | 0 | 1 s | 4 s |

La música **no** pide turno al director de silencio ni le quita ninguno: los efectos suenan igual con música.

**Cambios de tema:** esperan al siguiente comienzo de compás del tema que suena (4 pulsos a 60 BPM = 4 s) y se hacen
con fundido cruzado de igual potencia de 2 compases (8 s). Un tema no cambia antes de 16 s salvo para la caza o la
puerta. Cada tema empieza en un compás al azar de su archivo, para que no empiece siempre igual. La primera entrada, en
8 s.

### 2.2 Momentos contados

`cierre_demo`: al empezar el cierre (tarjeta) a 0,18, se aparta a ×0,45 bajo la voz de Varela, sube a 0,35 en
«Continuará». Si no existe el archivo, sigue lo de antes (la pista de la torre del hilo de sonido). Al cargar el menú
se apaga en 2 s. Los finales y los créditos, a 0,5 y 0,55, y siguen al cambiar de escena. Mientras suena uno, la música
de juego calla.

### 2.3 Canciones dentro del mundo

Un aparato a la vez. La radio de la furgoneta suena en el negro del viaje (ignora la bajada del oyente que hace el
viaje y se va con el negro, `ViajeFurgoneta.Negro`), a la derecha (paneo 0,55, el salpicadero). Con corte, empieza 4 s
antes de la mitad para que el corte caiga dentro del viaje (en el bar, 30 s antes). La tele: la pide
`EngancheVistas.Tele` con el id del programa; si suena la canción, la voz de fondo del programa baja a ×0,3. Se para al
cerrar la vista o cambiar de canal.

---

## 3. Lo que he tocado fuera de mi carpeta (marcado `// Hilo música`)

| Archivo | Cambio |
|---|---|
| `Sonido/DirectorSilencio.cs` | `Awake`: crea `DirectorMusica` al lado. `MusicaCierre`: si existe `cierre_demo`, la sube y no pone la pista de la torre |
| `Entorno/BosqueSonido.cs` | `NivelEmisor(id, oyente)`: cuánto se oye un emisor (para apartarse de la tele y de las voces por radio) |
| `Cabana/ViajeFurgoneta.cs` | `Negro` (público, solo lectura) |
| `Menu/CierreDemoBosque.cs` | Una línea al empezar el cierre: `DirectorMusica.PedirCierreDemo()` |
| `Vistas/EngancheVistas.cs` | La tele: `MusicaMundo.Tele(prog.id)` y la voz de fondo × `FactorVozTele` |
| `tools/menu/ComprobarUnity/EsbozosMenuMusica.cs`, `tools/vistas/ComprobarUnity/EsbozosVistasMusica.cs` | Esbozo de `AudioDistortionFilter` |

`DirectorMusica` no depende de `Infectados` ni de `Muerte` (los busca por nombre de tipo y por reflexión) para compilar en
todas las comprobaciones sin Unity. No he cambiado el contrato `IEstadoPartida`, ni escenas, ni `.meta`.

---

## 4. Cómo probarlo en Unity, paso a paso

Con auriculares. No hace falta reconstruir escenas: todo se crea en Play. La consola escribe con el prefijo `[Música]`.

1. **Sin archivos.** Abrir el proyecto (Unity genera los `.meta`). Play en `Bosque`: la consola dice una vez «No hay temas
   de juego… la música de juego calla». Ningún error. Todo suena como antes.
2. **Poner los archivos** de Suno en `Assets/Resources/Audio/Musica/` con los nombres del apartado 1. Ajustes de
   importación del 1.4.
3. **Prólogo.** Play en `Bosque`. Debe salir «[Música] Temas con archivo: …» y, a los pocos segundos, «entra juego_tarde».
   *Escuchar:* que la música esté **casi por debajo de lo consciente**: si se oye claramente encima de la estufa o los
   pasos, bajar `volumenGeneral` (0,045 → 0,03); si no se oye nada, subirlo a 0,06. Que el paso bajo (`corteGeneral`)
   no la deje sorda.
4. **Probar el hueco.** En Play, objeto `SONIDO` → componente `DirectorMusica` → ⋮ → «Probar: hueco antes (3 s)». La
   música debe casi desaparecer en 1,5 s y volver muy despacio (10 s).
5. **Diálogos.** Con Fred en el porche: la música baja a casi nada mientras hablan y vuelve en 3 s.
6. **La tele** (días): E en la tele, canal 1 por la tarde → dibujos: la música de juego desaparece y suena `tele_dibujos`
   por el altavoz (fina, saturada). Cambiar de canal: se para. Cerrar: vuelve la música de juego en 4 s.
7. **Días.** Jueves: melodía entera. Viernes: a ratos falta la melodía y entra la tensión. Sábado: la melodía desafina
   (debe sonar «mal», no a error de reproducción; si marea, bajar `desafinar` a 0,006). Con niebla 3+: solo la base.
8. **La puerta y el cazador.** Noche con visitante: tras el hueco de los golpes entra `juego_puerta` al compás. Un
   cazador cerca de noche: `juego_caza`, algo más alta. Que no tape la respiración del cazador ni los pasos.
9. **El viaje.** Subir a la furgoneta el jueves: en el negro, la radio con `radio_cancion_1` a la derecha. El viernes:
   `radio_cancion_3` y la estática se la come. Para forzar el truco, poner `truco.prob` a 1 en el JSON.
10. **Valdara.** Acercarse al bar el jueves: el transistor con `radio_cancion_2`; a menos de 12 m la música de juego se
    aparta.
11. **Cierre de la demo.** Tras la madrugada del sábado: `cierre_demo` bajo la tarjeta, se aparta bajo Varela y sube con
    «Continuará». Sin el archivo, la pista de la torre como antes. ⋮ → «Probar: cierre de la demo» lo lanza a mano.
12. **Si algo no convence**, todo está en `Assets/Resources/Sonido/musica.json`; `"activo": false` apaga la música de juego.

Sin Unity: `bash tools/musica/comprobar.sh 200` (debe acabar en `MÚSICA BIEN` / `TODO BIEN`).

---

## 5. La simulación (semilla 1, 30 minutos, todos los temas con capas)

Ver la salida completa con `bash tools/musica/comprobar.sh`. Resumen de lo que imprime (B = base, M = melodía,
T = tensión, en dB respecto a un efecto a 1):

```
00:00  entra     juego_manana desde 32 s, fundido 8.0 s
00:30  suena     total -21 dB  ·  manana B -27 dB M -27 dB T −∞ dB          ← jueves: melodía entera, sin tensión
02:30  suena     total -39 dB  ·  manana B -45 dB M -45 dB  · baja ×0.12    ← conversación (Salcedo)
04:00  ·······   La tele (vista con sonido)                                  ← a los 0,8 s, nada
07:00  cambia    juego_pueblo desde 12 s, fundido 8.0 s                      ← tras el negro del viaje
09:30  suena     total -59 dB  ·  pueblo … · baja ×0.01                      ← cerca del transistor del bar
12:00  cambia    juego_tarde (al compás)                                     ← la campana
15:00  cambia    juego_noche                                                 ← noche encerrado
16:24  ·······   HUECO (puerta)
16:28  cambia    juego_puerta desde 12 s                                     ← alguien llama, en el fondo del hueco
16:30  suena     total -44 dB  ·  puerta … | noche … (saliendo) · baja ×0.05
17:00  suena     total -39 dB  ·  puerta … · baja ×0.12                      ← conversación en la puerta
17:32  cambia    juego_noche                                                 ← se fue
20:30  suena     total -27 dB  ·  madrugada B -27 dB M −∞ dB T −∞ dB         ← viernes, niebla 4: solo la base
22:30  suena     total -24 dB  ·  pueblo B -27 dB M −∞ T -34 dB · melodía callada a ratos   ← viernes: faltan notas, entra la tensión
25:30  suena     total -20 dB  ·  noche B -27 dB M -37 dB T -28 dB tono 0.992   ← sábado, ánimo 2: tensión manda, melodía desafinada
26:00  cambia    juego_caza desde 32 s                                       ← cazador a 20 m
26:12  ·······   HUECO (mirada)
26:30  suena     total -19 dB  ·  caza B -25 dB T -26 dB                     ← la caza sube algo más que los demás
26:44  cambia    juego_noche                                                 ← el cazador se aleja (32 m)
28:00  cambia    juego_abuelo
29:00  suena     total -40 dB  ·  abuelo … · baja ×0.12                      ← diálogo en casa del abuelo

En estado normal suena el 100.0 % del tiempo. Caza -16 dB frente a noche -21 dB.
Tono de la melodía: jueves ±0.0 %, sábado ±1.2 %.

Radio: furgoneta jueves ida → radio_cancion_1 100 %; vuelta → 51 %; viernes → radio_cancion_3 con corte 63 %,
el truco 37 %; sábado → nada 64 %, el truco 36 %. Bar jueves → radio_cancion_2. En el truco la canción se hunde
hasta ×0,15 y la estática sube hasta ×1.
```

Comprueba en cada una de las 200 partidas (la mitad con todos los temas en capas, la otra con unos enteros, otros con
capas y otros sin archivo): sin archivos no suena nada ni hay órdenes; en estado normal suena el 100 % del tiempo; en
una conversación el factor llega a 0,12 en 1,1 s; bajo la radio, la tele o un viaje no queda nada en 0,9 s; en el
hueco baja a 0,05 en 1,6 s y tarda más de 5 s en volver; con un inquietante baja entre −2 y −4 dB y vuelve sola; con
niebla 3+ no suena la melodía (ni la tensión, salvo caza y puerta); el jueves la melodía no desafina y el sábado sí;
cada cambio de tema cae en compás; la caza suena más que la noche; nunca pasa de 0,5. Y los respaldos y la radio.

---

## 6. Riesgos y lo que no he podido comprobar

- **Nada oído.** El nivel (−27 dB por capa), el paso bajo y la velocidad de las vueltas están puestos a oído de papel.
- **Sincronía de capas:** se arrancan con `PlayScheduled` a la vez; si los *stems* de Suno no están alineados al
  milisegundo o no duran lo mismo, se desfasarán en cada vuelta del bucle.
- **El tono inestable del sábado** va solo en la capa de melodía (media cero); con desafinar 0,012 el desfase máximo es
  de unos 15 ms, que no debería notarse. Si se nota, bajar `desafinar`.
- **El compás** se cuenta desde que arrancó el tema, no leyendo la posición del archivo: si el archivo no dura un número
  entero de compases, el corte de bucle no cae en compás (el fundido cruzado de 8 s lo tapa).
- **La radio de la furgoneta ignora el volumen general** del oyente (el viaje lo baja entero para el negro); sigue a
  `BosqueSonido.VolumenAmbiente`.
- **La casa del abuelo** se detecta por la imagen del diálogo (`casa_abuelo*`); si el hilo de diálogos cambia los ids
  de imagen, ajustar `abueloImagen` y `abueloRadioImagen`.
- **El transistor del bar** necesita el ancla `bar` en Valdara (la pone el constructor) y `EstanciaValdara` (llegar en
  furgoneta). Probando Valdara suelta no suena.
- Las vistas sin sonido también apartan la música (cualquier `VistaFog` abierta cuenta como «mundo»).
