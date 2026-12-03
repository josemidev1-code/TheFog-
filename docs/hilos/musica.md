# Hilo «Música»: la música de juego adaptativa, los finales y las canciones dentro del mundo

Rama `claude/desarrollo`, 2/12/2026. Manda `docs/coordinacion/guion/BANDA_SONORA.md` (apartado 4), con las decisiones
de Josemi del 2/12:
- **la música de juego suena siempre, muy de fondo** (el silencio es para los efectos);
- **los efectos suenan aunque haya música** (la música nunca los bloquea ni los retrasa);
- **solo hay cinco descargas de Suno**, además de la del menú: tres pistas de juego (`juego_dia`, `juego_noche`,
  `juego_peligro`), cada una un solo archivo, y dos de finales (`final_bueno`, `final_malo`).

> **Qué se ha comprobado y qué no.**
> | | |
> |---|---|
> | Código escrito | Sí: director de música, momentos contados, finales en los datos, canciones dentro del mundo (preparadas) y los enganches marcados `// Hilo música` |
> | Compilado | Contra esbozos de Unity (`tools/menu`, `tools/vistas`, `tools/infectados`, `tools/sonido`: TODO BIEN). No es el compilador de Unity |
> | Probado con .NET | La lógica: `bash tools/musica/comprobar.sh` simula 30 min de juego (huecos, diálogos, radio, tele, cazador, tres días) e imprime qué suena; comprueba las reglas en 200 partidas, los finales de `finales.json` y la radio (MÚSICA BIEN) |
> | **Probado en Unity** | **Nada.** Solo existe `musica_menu`; las cinco pistas están por generar y nadie ha oído nada |

---

## 1. Los archivos que espera (lista exacta)

En **`Assets/Resources/Audio/Musica/`**, en `.ogg` (mejor) o `.wav`, con el nombre exacto. **Si falta uno, ese momento
calla y no hay errores.** Los prompts para Suno están en `BANDA_SONORA.md`, apartado 4.

| Archivo | Cuándo suena |
|---|---|
| `juego_dia.ogg` | Mañana en la cabaña (y la fase «día» si Daniel no baja), Valdara de día, casa del abuelo |
| `juego_noche.ogg` | Tarde (cabaña y Valdara tras la campana), noche encerrado, Valdara de noche, madrugada, todo el prólogo |
| `juego_peligro.ogg` | Alguien llama a la puerta (`MotorPartida.VisitanteActual`), un cazador a menos de 22 m (deja de contar a 32 m) |
| `final_bueno.ogg` | Desenlaces A «Aire limpio» y C «Los que se van» |
| `final_malo.ogg` | Desenlaces B «Pueblo cerrado», D «Turno de noche» y E «Ceniza» |

Ya existe y se usa: `Assets/Resources/Audio/Menu/musica_menu.ogg` (hilo `menu2`), para **el cierre de la demo y los
créditos** si no hay `cierre_demo` ni `creditos` (`musica.json → cierrePistas`, `creditosPistas`).

- Las tres de juego, **en re menor y a 60 BPM** (para que los fundidos casen), de 2 a 3 minutos y que cierren en bucle.
- Si falta una pista de juego, suena su respaldo: día ↔ noche; peligro → noche.
- Importación: las de juego, *Compressed In Memory*, *Preload Audio Data* activado, **sin** *Load In Background*; los
  finales, *Streaming*.

**Ya no se esperan** los ocho temas con capas, `cierre_demo`, los cinco finales por desenlace ni `creditos`. Las
canciones de radio y tele (`radio_cancion_1..3`, `radio_copla`, `tele_*`) siguen **preparadas**: si algún día aparecen
en esa carpeta, suenan solas; hoy no se cuenta con ellas.

---

## 2. Cómo funciona

### 2.1 El director (`Assets/Scripts/Sonido/Musica/`)

| Archivo | Qué es |
|---|---|
| `NucleoMusica.cs` | La lógica sin Unity: datos (`ConfigMusica`), qué pista toca, volumen, filtro, tono, vacíos, factores, compás. También `EleccionRadio` (qué canción pone cada aparato y el truco). Lo prueba el simulador |
| `DirectorMusica.cs` | El `MonoBehaviour`: lee el juego y hace sonar dos voces (fundidos cruzados) con paso bajo, eco y tono; los momentos contados (`PedirCierreDemo`, `PedirFinal`, `PedirCreditos`, `PedirMomento`, `PararContada`) |
| `MusicaMundo.cs` | Las canciones dentro del mundo (preparadas), con filtro de altavoz pequeño |
| `Assets/Resources/Sonido/musica.json` | **Todo ajustable** |
| `tools/musica/` | Simulador (`bash tools/musica/comprobar.sh [partidas]`) |

Lo crea el director de silencio al prepararse (una línea en `DirectorSilencio.Awake`), en el mismo objeto, en el bosque y
en Valdara.

**Qué pista toca**, por orden: cazador cerca o visitante → `juego_peligro`; diálogo con imágenes `casa_abuelo*` →
`juego_dia`; prólogo → `juego_noche`; Valdara → `juego_dia` de día, `juego_noche` tras la campana y de noche; cabaña →
mañana y día, `juego_dia`; tarde, noche y madrugada, `juego_noche`. Cada momento es un campo del JSON (`temaManana`,
`temaPuerta`…).

**La adaptación** (sin capas):

| Qué | Cómo suena |
|---|---|
| Nivel | `volumenGeneral` 0,045 (≈ −27 dB respecto a un efecto a 1), paso bajo suave a 2,4 kHz. Lo multiplica `BosqueSonido.VolumenMusica` |
| Jueves (y prólogo) | Entera y afinada |
| Viernes | Se hunde a ratos (20 % del tiempo, ratos de 2–6 s, al 50 %), como si faltaran notas |
| Sábado | Volumen ×0,95, vacíos 30 % (al 40 %), **tono ligeramente inestable** (±0,8 %, dos senos lentos) y paso bajo a 1,6 kHz |
| Niebla 3 o más | Paso bajo a 900 Hz y volumen ×0,8: queda lo grave, como oída a través de la niebla |
| Ánimo bajo (pleno desde 6) | Hasta 1,1 kHz de paso bajo, ×0,8 de volumen, +20 % de vacíos y eco (filtro de reverb) |
| Peligro | `juego_peligro`: volumen 1,15 y hasta ×1,5 con el peligro entero; no se le cierra el filtro con la niebla ni se hunde a ratos |
| Cambios | Al siguiente compás (4 s a 60 BPM), fundido cruzado de igual potencia de 8 s; no antes de 16 s salvo hacia o desde el peligro; cada pista empieza en un compás al azar |

**Lo que la baja** (factor, bajada, vuelta):

| Qué | Factor | Baja en | Vuelve en |
|---|---|---|---|
| Conversación (cualquier `DialogoReproductor` activo o la de Fred) | 0,12 (−18 dB) | 1 s | 3 s |
| Algo dentro del mundo: vista abierta, canción del mundo audible, viaje en furgoneta, emisores `tele`, `voz`, `walkie`, `radio_carta`, `cierre_voz` | 0 | 0,8 s | 4 s |
| Hueco del director de silencio (`Silencio.Nucleo.EnHueco`) | 0,05 (−26 dB) | 1,5 s | 10 s |
| Un inquietante del director (cambia `UltimoInquietante`) | 0,7 (−3 dB) | 0,12 s, dura 0,5 s | 1,5 s |
| Pantalla de muerte, cierre de la demo, momento contado | 0 | 1 s | 4 s |

La música **no** pide turno al director de silencio ni le quita ninguno.

### 2.2 Momentos contados y finales

- **Cierre de la demo**: la primera de `cierrePistas` que exista (`cierre_demo`, y si no, `Audio/Menu/musica_menu`).
  A 0,18 bajo la tarjeta, se aparta a ×0,45 bajo la voz de Varela y sube a 0,35 con «Continuará». Al cargar el menú se
  apaga en 2 s. Si no hubiera ninguna, la pista de la torre de antes.
- **Finales**: cada desenlace de `Assets/Resources/Finales/finales.json` tiene un campo nuevo `musica` (A y C,
  `final_bueno`; B, D y E, `final_malo`). Un final concreto puede llevar el suyo (`musica` en el final; vacío = el del
  desenlace). Las perdiciones no lo tienen: sin música. Quien enseñe el final llama a
  `DirectorMusica.PedirFinal(catalogo.MusicaDe(resultado));` (`CatalogoFinales.MusicaDe` en `DatosFinales.cs`). Hoy no
  hay pantalla de finales en la demo: queda preparado.
- **Créditos**: `DirectorMusica.PedirCreditos()` (la primera de `creditosPistas`: `creditos` o `musica_menu`).

### 2.3 Canciones dentro del mundo (preparadas, sin archivos)

Sin cambios respecto a la primera versión: radio de la furgoneta en el negro del viaje (jueves `radio_cancion_1`;
viernes `radio_cancion_3` cortada por la estática), transistor del bar en 3D (jueves `radio_cancion_2`), radiocasete del
abuelo al ver `casa_abuelo_cocina` (`radio_copla`), la tele en su vista (concurso, dibujos, película, himno) y **el truco**
(desde el viernes, un 35 % de las veces, la canción alegre del jueves a 0,86 de velocidad, con la estática comiéndose la
voz). Filtro de altavoz: paso alto 380 Hz, paso bajo 3,2 kHz, saturación 0,35. Sin archivos, cada aparato calla.

---

## 3. Lo que he tocado fuera de mi carpeta

| Archivo | Cambio |
|---|---|
| `Sonido/DirectorSilencio.cs` | `Awake`: crea `DirectorMusica` al lado. `MusicaCierre`: si hay pista de cierre, la sube y no pone la de la torre (`// Hilo música`) |
| `Entorno/BosqueSonido.cs` | `NivelEmisor(id, oyente)` (`// Hilo música`) |
| `Cabana/ViajeFurgoneta.cs` | `Negro` (público, solo lectura) (`// Hilo música`) |
| `Menu/CierreDemoBosque.cs` | Una línea al empezar el cierre: `DirectorMusica.PedirCierreDemo()` (`// Hilo música`) |
| `Vistas/EngancheVistas.cs` | La tele: `MusicaMundo.Tele(prog.id)` y la voz de fondo × `FactorVozTele` (`// Hilo música`) |
| `Muerte/DatosFinales.cs` | Campo `musica` en `Desenlace` y en `Final`; `CatalogoFinales.MusicaDe` (comentados «Hilo música») |
| `Resources/Finales/finales.json` | `"musica"` en los cinco desenlaces |
| `docs/coordinacion/guion/BANDA_SONORA.md` | Las cinco pistas y sus prompts (apartado 4); apartados 1 y 2 al día |
| `CLAUDE.md` | Norma 9: los commits, pocos y con muchos cambios juntos |
| `tools/menu/…/EsbozosMenuMusica.cs`, `tools/vistas/…/EsbozosVistasMusica.cs` | Esbozo de `AudioDistortionFilter` |

`DirectorMusica` no depende de `Infectados` ni de `Muerte` (los busca por nombre de tipo y por reflexión) para compilar en
todas las comprobaciones sin Unity. No he cambiado el contrato `IEstadoPartida`, ni escenas, ni `.meta`.

---

## 4. Cómo probarlo en Unity, paso a paso

Con auriculares. No hace falta reconstruir escenas. La consola escribe con el prefijo `[Música]`.

1. **Sin las pistas.** Play en `Bosque`: la consola dice una vez «No hay pistas de juego… la música de juego calla».
   Ningún error.
2. **Poner** `juego_dia`, `juego_noche`, `juego_peligro`, `final_bueno` y `final_malo` en `Assets/Resources/Audio/Musica/`.
3. **Prólogo.** Debe salir «[Música] Pistas de juego con archivo: …» y «entra juego_noche». *Escuchar:* que esté **casi
   por debajo de lo consciente**. Si se oye encima de la estufa o los pasos, bajar `volumenGeneral` (0,045 → 0,03); si
   no se oye nada, 0,06. Si suena sorda, subir `corteGeneral`.
4. **El hueco.** Objeto `SONIDO` → `DirectorMusica` → ⋮ → «Probar: hueco antes (3 s)»: casi desaparece en 1,5 s y vuelve
   en 10 s.
5. **Diálogos.** Con Fred en el porche: casi nada mientras hablan; vuelve en 3 s.
6. **Días.** Jueves por la mañana: `juego_dia` entera. Tarde: cambia a `juego_noche` al compás, sin bache. Viernes: se
   hunde a ratos. Sábado: el tono se tambalea un poco (debe sonar «mal», no a error; si marea, `desafinar` a 0,004).
   Niebla 3+: apagada, solo lo grave.
7. **La puerta y el cazador.** Noche con visitante: tras el hueco de los golpes entra `juego_peligro`. Un cazador cerca:
   igual, algo más alta. Que no tape la respiración del cazador ni los pasos.
8. **La tele y la radio.** Abrir cualquier vista: la música se aparta (en 0,8 s) y vuelve al cerrar (4 s). En el viaje
   en furgoneta, nada.
9. **Cierre de la demo.** Tras la madrugada del sábado: `musica_menu` bajo la tarjeta, se aparta bajo Varela y sube con
   «Continuará». ⋮ → «Probar: cierre de la demo» lo lanza a mano; también «Probar: créditos» y «Probar: parar».
10. **Finales** (sin pantalla aún): desde código, `DirectorMusica.PedirFinal("final_bueno")` / `("final_malo")`.
11. **Si algo no convence**, todo está en `Assets/Resources/Sonido/musica.json`; `"activo": false` apaga la música de juego.

Sin Unity: `bash tools/musica/comprobar.sh 200` (debe acabar en `MÚSICA BIEN` / `TODO BIEN`).

---

## 5. La simulación (semilla 1, 30 minutos, las tres pistas)

```
00:00  entra     juego_dia desde 32 s, fundido 8.0 s
00:30  suena     dia -27 dB, paso bajo 2400 Hz                      ← jueves por la mañana: entera
02:30  suena     dia -45 dB · baja ×0.12                            ← conversación (Salcedo)
07:00  suena     dia -103 dB · baja ×0.00                           ← viaje en furgoneta (negro)
09:30  suena     dia -65 dB · baja ×0.01                            ← junto al transistor del bar
12:00  cambia    juego_noche desde 12 s, fundido 8.0 s              ← la campana: tarde en Valdara
15:30  suena     noche -27 dB, paso bajo 2183 Hz, eco 0.10          ← noche encerrado, ánimo 5
16:28  cambia    juego_peligro                                      ← alguien llama, en el fondo del hueco
16:30  suena     peligro -60 dB | noche -53 dB (saliendo) · baja ×0.05
17:00  suena     peligro -44 dB · baja ×0.12                        ← conversación en la puerta
17:30  suena     peligro -26 dB
17:32  cambia    juego_noche                                        ← se fue
20:30  suena     noche -29 dB, paso bajo 900 Hz, eco 0.20           ← viernes de madrugada, niebla 4
22:30  suena     dia -34 dB, paso bajo 1967 Hz · se hunde a ratos   ← viernes en Valdara
25:30  suena     noche -37 dB, paso bajo 1533 Hz, tono 0.994, eco 0.40 · se hunde a ratos   ← sábado, ánimo 2
26:00  cambia    juego_peligro                                      ← cazador a 20 m
26:30  suena     peligro -27 dB, paso bajo 1533 Hz, tono 0.997      ← el pavor no se hunde
26:44  cambia    juego_noche                                        ← el cazador se aleja
28:00  cambia    juego_dia                                          ← casa del abuelo
29:00  suena     dia -52 dB · baja ×0.12                            ← diálogo en la casa

En estado normal suena el 100.0 % del tiempo. Peligro -25 dB frente a noche -27 dB. Tono: jueves ±0.0 %, sábado ±0.8 %.
Cierre de la demo: Audio/Menu/musica_menu. Desenlaces: A y C final_bueno; B, D y E final_malo; perdición sin música.
```

Comprueba en cada una de las 200 partidas (la mitad con las tres pistas, la otra solo con `juego_noche`): sin archivos no
suena nada ni hay órdenes; en estado normal suena el 100 % del tiempo; en una conversación llega a ×0,12 en 1,1 s; bajo
la radio, la tele o un viaje no queda nada en 0,9 s; en el hueco baja a ×0,05 en 1,6 s y tarda más de 5 s en volver; con
un inquietante baja entre −2 y −4 dB y vuelve sola; con niebla 3+ se cierra el filtro (salvo el peligro); el jueves con
buen ánimo ni desafina ni se hunde, el viernes y el sábado sí se hunde y el sábado desafina; cada cambio cae en compás;
el peligro suena más que la noche; nunca pasa de 0,5. Y los respaldos, los finales y la radio.

---

## 6. Riesgos y lo que no he podido comprobar

- **Nada oído.** El nivel (−27 dB), los filtros y las velocidades están puestos sin oírlos.
- **Tres pistas para todo**: con un solo archivo por momento, la diferencia entre el jueves y el sábado depende de los
  filtros, el tono y los vacíos; si no se nota lo bastante, subir `desafinar` o `vacios`, o bajar el `corte` del sábado.
- **El compás** se cuenta desde que arrancó la pista; si las tres no van a 60 BPM, los fundidos de 8 s lo tapan, pero
  no casarán tan bien.
- **Los vacíos** son bajadas de volumen, no notas que faltan: si suenan a fallo, bajar `vacios` o subir `vacioNivel`.
- **La casa del abuelo** se detecta por la imagen del diálogo (`casa_abuelo*`); si cambian los ids, ajustar `abueloImagen`.
- **Finales**: falta quien los enseñe; la llamada está documentada arriba.
- Cualquier `VistaFog` abierta aparta la música, aunque esa vista no tenga sonido.
