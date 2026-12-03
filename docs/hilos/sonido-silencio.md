# Hilo «Sonido y silencio»: el terror es lo que no suena

Rama `claude/desarrollo`, 1/12/2026. Encargo a partir de lo que Josemi oyó en Unity: «los sonidos no me convencen porque
suenan todo el rato; juega con el terror y con los silencios para causar mal rollo». Manda
`docs/coordinacion/guion/SONIDO_Y_SILENCIO.md`.

> **Qué se ha comprobado y qué no.**
> | | |
> |---|---|
> | Código escrito | Sí: director de silencio, puerta `Silencio`, música del menú y los enganches marcados `// Hilo sonido` |
> | Compilado | Contra esbozos de Unity (`tools/vistas`, `tools/infectados`, `tools/menu`: COMPILA / TODO BIEN). No es el compilador de Unity |
> | Probado con .NET | La lógica del director: `bash tools/sonido/comprobar.sh` simula 30 min y comprueba las reglas en 300 partidas (SILENCIO BIEN). Simulador del motor (`tools/simulador_partida`): 200/200 guardados idénticos, 0 avisos. `PruebaCabana` y `PruebaVistas` superadas con los JSON tocados |
> | **Probado en Unity** | **Nada.** Nadie ha oído nada. Una IA no oye: todo lo que diga «suena así» es la intención |

---

## 1. Inventario: todo lo que suena en bucle, por temporizador o al azar (antes de este hilo)

Volúmenes de `AudioSource` (0–1). «2D» = sin posición; «3D, N m» = en un punto del mundo con caída lineal hasta N m.
Las abreviaturas de archivo: BS = `Entorno/BosqueSonido.cs`, BJF = `Entorno/BosqueJuegoFases.cs`,
BJM = `Entorno/BosqueJuegoMundo.cs`, EP = `Integracion/EnganchePartida.cs`, SI = `Sonido/SonidoInquietante.cs`,
DC = `Infectados/DirectorCazadores.cs`, SC = `Infectados/SonidoCazador.cs`, PA = `Sonido/PuntosAmbiente.cs`.

### 1.1 Lechos y música (siempre puestos)

| Qué | Dónde se pide | Cada cuánto | Volumen |
|---|---|---|---|
| Viento exterior (lecho 0) | BS `Escena` (prólogo y cada fase de los días) | Siempre | Tarde 0,22 · Madrugada 0,40; bajo techo ×0,3 |
| Viento interior (lecho 1) | BS | Siempre bajo techo | 0,16 / 0,20 |
| Grillos (lecho 2) | BS | Siempre de tarde, también en la noche de los días (fase `noche` usa «Tarde») | 0,07 |
| **Dron** (lecho 3, sin fuente) | BS | Siempre en «Madrugada»: el prólogo y las fases **mañana, día y madrugada** de los días (`integracion.json` les pone `sonido: Madrugada`) | 0,10 |
| Lecho «noche» (4) | BS | Sin archivo (`Real/noche_bosque_bucle` no existe): mudo | 0,16–0,22 |
| **Rachas** (incluye `aullido_tonal`, 22 s) | BS `Mezclar` | Al azar cada 35–80 s, toda la madrugada | 0,25 (2D) |
| **Música** Calma / Tensión / Torre | BJF (prólogo: Calma al empezar, Tensión tras el apagón y al volver la luz, Torre al pie de la torre y en la tarjeta), BJ (torre), EP (tarde 0,18 y noche 0,14 de cada día; Torre en el final) | En bucle mientras dure la fase | lo pedido ×1,8 (GananciaMusica): 0,25–0,90 |

### 1.2 Emisores con fuente (bucles 3D de BosqueSonido)

| Id | Clip | Cuándo | Volumen / alcance |
|---|---|---|---|
| `reloj` | `Sint/reloj_bucle` (tic-tac) | Siempre en la cabaña (prólogo y todos los días) | 0,45 / 7 m |
| `brasas` | `Sint/brasas_bucle` | Siempre que haya leña | 0,30 / 7 m |
| `zumbido` | bombilla | Con corriente | 0,06 / 5 m |
| `tele`, `tele_z` | voz (muda), zumbido, nieve | Prólogo; la nieve, toda la noche | 0,15–0,45 / 6–11 m |
| `generador` | `Sint/generador_bucle` (4 s) | Desde que arranca hasta el final, todos los días | 0,55 fuera, 0,28 dentro / 60 m |
| `emisora` | estática de radio | Desde que vuelve la luz | 0,18–0,45 / 16 m |
| `subsuelo` | `Sint/subsuelo_bucle` (47 Hz) | Desde que vuelve la luz hasta el final, bajo la torre | 0,55 / 22 m |
| `llamada` | tono de la emisora | Al acercarse a la torre | 0,6 / 40 m |
| `walkie`, `radio_carta`, `cierre_estatica` | estática | Al usar el walkie, carta de radio (3,5 s), cierre | 0,06–0,2 |

### 1.3 Sueltos por temporizador o al azar

| Qué | Dónde | Cada cuánto | Volumen |
|---|---|---|---|
| Rama que cruje lejos | BJM `Sucesos` | Al azar cada **18–45 s**, toda la madrugada del prólogo, fuera | 0,9 / 40 m |
| Crujido de la casa / árbol / perro lejano | BJM `Sucesos` | Al azar cada **28–70 s**, de madrugada hasta el final del prólogo | 0,25–0,7 |
| Susto 1 (estampido musical de 2,8 s) | BJM `QuitarSilueta` | Al desaparecer la silueta del sendero | 0,5 (2D, sin fuente) |
| Susto 2 | BJF `Final` | Final del prólogo sin decidir | 0,6 (2D, sin fuente) |
| Capa de peso de cada pisada | SI `Capas` | Cada paso | pisada ×0,45 |
| Roce de ropa | SI `Capas` | 55 % de los pasos | 0,16 |
| Crujido de la estructura | SI `Capas` | Andando por tablas o chapa: cada 7–12,6 s con prob. 0,16 | 0,32 (3D) |
| Pasos que no coinciden | SI | Como mucho uno cada 4–6,4 min, desde los 2,5 min | 0,35–0,6 |
| Golpes en la puerta (visitante) | EP `AtenderLlamada` | Empiezan a los 1,5 s; se repiten cada 22 s (3 veces) y cada 14 s con la pantalla de la puerta abierta | 0,6–1 / 40 m |
| Golpes de la carta «puerta» | EP `SonidoDeCarta` | Nada más salir la carta (sin hueco) | 0,9 |
| Racha de la carta «exterior» | EP | Al salir la carta | 0,5 (2D) |

### 1.4 Infectados

| Qué | Dónde | Cada cuánto | Volumen |
|---|---|---|---|
| Respiración tras la puerta (cazador en la puerta) | DC `AlLlegarCazadorAPuerta` → `Respirar` | **Cada 3,5–6 s sin fin** hasta que cambia la fase | 0,35 (3D 25 m, paso bajo 2,2 kHz) |
| Respiración y uñas (`noche_mirilla`) | DC | Respiración cada 3,5–6 s sin fin; uñas cada 10–18 s | 0,8 / 0,64 |
| Golpe (`noche_mirilla_golpe`) | DC | 2 s de silencio y un golpe | 1,0 |
| Apoyos en el tejado (`noche_tejado`) | DC | 4 grupos de 4, al salir la carta | 0,9 |
| Respiración del cazador | SC | Cada **5–11 s** mientras está a lo suyo | 0,55 × 0,85 / 40 m |
| Pasos arrastrando un pie | SC | Cada 1,05–1,35 s si anda | 0,6 |
| Tarareo (etapa 3 o más) | SC | Cada 25–50 s, a más de 12 m | 0,35 |
| Mirada | SC | Silencio (corta la fuente) | — |

### 1.5 Valdara (puntos con nombre del mapa, `PuntoSonido`, los hace sonar PA)

| Id | Tipo | Cada cuánto | Volumen / alcance |
|---|---|---|---|
| `radio_casa`, `tele_nieve`, `farola_zumbido`, `generador_dispensario`, `fuente_goteo` | Bucles | Siempre | 0,2–0,4 / 7–20 m |
| `persiana` | Suelto | Cada **25–70 s** (si estás a menos de 22 m) | 0,5 / 25 m |
| `puerta_batiendo` | Suelto | Cada 35–90 s | 0,5 / 20 m |
| `campanario_viento` | Suelto | Cada 60–180 s | 0,35 / 70 m |
| `tarareo_lejano` | Suelto | Cada 120–300 s (se calla a menos de 12 m) | 0,3 / 40 m |
| `perro_lejano` | Suelto | Cada 90–240 s, **mudo**: buscaba `Inquietante/Pueblo/perro_lejano_N`, que no existe (sí existe en `Real/`) | 0,4 / 140 m |
| `pasos_esquina` | Suelto | Cada 300–600 s | 0,4 / 18 m |
| Puntos de la degradación (`AplicadorPueblo`) | Bucles | Siempre | 0,3 / 9 m |

### 1.6 Transiciones, viaje, vistas, cartas y otras escenas

| Qué | Dónde | Notas |
|---|---|---|
| Negro con sonido | `Vistas/TransicionNegro.cs` + `Resources/Vistas/transiciones.json` | Fundido de entrada 0,35 s (el oyente se calla con él); el primer sonido entra 0,05–0,12 s después de llegar al negro |
| Viaje en furgoneta | `Cabana/ViajeFurgoneta.cs` + `Resources/Cabana/viaje.json` | Motor y rodadura (con fuente) y **un dron `fondo_niebla`** (0,02–0,03, sin fuente) con niebla ≥ 1 |
| Vistas 2D | `Vistas/VistaFog.cs` | Bucle mientras se mira (ventana: viento interior 0,22) |
| Muerte | `Muerte/PantallaMuerte.cs` | Un sonido al morir |
| Cierre de la demo | `Menu/CierreDemoBosque.cs` | Estática 0,10 y voz de radio (muda) |
| Menú principal | — | Mudo |
| `PuestoDaniel.unity` (prototipo) | `Puesto/PuestoAmbience.cs` | Viento 0,25–0,55 y latido según peligro. Fuera de la demo: no se toca |

**Lo que sonaba todo el rato:** dron de día y de madrugada, música en la tarde y la noche de cada día, rachas cada
35–80 s, ramas cada 18–45 s, crujidos/perro cada 28–70 s, crujidos de estructura cada 7–13 s andando, la respiración
del cazador cada 5–11 s, la respiración tras la puerta cada 3,5–6 s sin fin, la persiana cada 25–70 s, el reloj a
0,45 todo el día y el subsuelo a 0,55. Y dos estampidos musicales sin fuente (Susto 1 y 2).


---

## 2. El director de silencio

Uno por escena de juego, al lado de `SonidoInquietante` (lo crea ella al prepararse, en el bosque y en Valdara).

| Archivo | Qué es |
|---|---|
| `Assets/Scripts/Sonido/Silencio/NucleoSilencio.cs` | La lógica, sin nada de Unity: presupuesto, memoria, tipos, hueco, lechos, factores, miedo y respiración. Lo prueba el simulador |
| `Assets/Scripts/Sonido/Silencio/Silencio.cs` | La puerta para el resto de hilos (estática, sin Unity): `HuecoAntes`, `SoltarHueco`, `Pedir`, `Anotar`, `AvisarMiedo`, `FactorLecho/Emisor/Bucle`, `MusicaPermitida`. Sin director todo deja pasar |
| `Assets/Scripts/Sonido/DirectorSilencio.cs` | El `MonoBehaviour`: lee hora, sitio, niebla, día y ánimo; hace sonar en el mundo lo que el núcleo decide; respiración de Daniel; `MusicaCierre` |
| `Assets/Scripts/Sonido/MusicaMenu.cs` | La nota del menú |
| `Assets/Resources/Sonido/silencio.json` | **Todo ajustable** (ver 2.6) |
| `tools/sonido/` | Simulador de 30 minutos (`bash tools/sonido/comprobar.sh [partidas]`) |

### 2.1 Base casi muda
- Lechos de `BosqueSonido` (pasan por `SonidoInquietante.FactorLecho` × director): viento de día ×0,75, de tarde ×0,6,
  de noche ×0,3, de madrugada ×0,25; **con niebla 3 o más, viento 0** (y lecho «noche» 0). Grillos solo de tarde (×0,6)
  y de noche flojos (×0,25), nunca con niebla mayor que 1. **Dron: 0** (no tiene fuente).
- Emisores con fuente (`BosqueSonido.VolumenDe` × `Silencio.FactorEmisor(id)`): reloj ×0,5, estufa ×1, bombilla ×0,7,
  tele ×0,7, generador ×0,75, emisora ×0,8, subsuelo ×0,35. Las voces por radio no pasan por el director.
- Bucles del pueblo (`SonidoInquietante.Bucles` × `Silencio.FactorBucle(id)`): radio, tele, farola y goteo ×0,55–0,6;
  generador del dispensario y extractores ×0,7.
- Lo que queda dentro de la cabaña es el tono de habitación: la estufa, el tic-tac bajo, el generador lejano y, de día,
  el viento contra los troncos.

### 2.2 Presupuesto
- Un turno cada 90–180 s, multiplicado por: día ×1,5, tarde ×1,15, noche ×0,9, madrugada ×0,85, primera hora ×1,3,
  niebla ≥ 3 ×0,85, y ×0,93 por cada día de partida después del primero. **Nunca menos de 90 s** entre dos.
- Nada en los primeros 150 s. Un turno puede quedarse en nada (de día un 50 %, de madrugada un 20 %, +15 % la primera
  hora, −4 % por nivel de niebla desde 3): si no ha pasado nada, no se rellena.
- **Nunca dos del mismo tipo seguidos** (madera, roce, respiración, paso, goteo, perro, rama, golpe…).
- **Memoria de 10 minutos** por id.
- Lo que piden otros sistemas (`Silencio.Pedir(tipo, id)`) gasta el mismo turno: el tarareo del cazador, los sueltos de
  Valdara y los pasos que no coinciden. Si alguien ha pedido hace poco, el director le deja el turno hasta 45 s.
- En negro (transición, pausa, muerte) no se concede nada, y al volver hay 20 s de calma. Tras un hueco, 40 s.

### 2.3 El catálogo (14 inquietantes, todos con fuente, todos ya en `Resources/Audio/`)
| Id | Tipo | Dónde | Cuándo | Volumen |
|---|---|---|---|---|
| `madera_pared` | madera | Una tabla en otro punto de la habitación (2–4 m) | Dentro | 0,16–0,28 |
| `tabla_techo` | techo | Un crujido largo en la viga | Dentro, de noche, desde el día 1 | 0,12–0,22 |
| `roce_pared` | roce | Algo que roza la pared de fuera a la altura de la rodilla | Dentro, tarde/noche, niebla ≥ 1, día ≥ 1 | 0,10–0,18 |
| `ropa_humeda_fuera` | húmedo | Tela empapada que se despega fuera | Dentro, de noche, niebla ≥ 3, día ≥ 2 | 0,10–0,16 |
| `respiracion_puerta` | respiración | Al otro lado de la puerta, a la altura de la rodilla | Dentro, de noche, niebla ≥ 2, día ≥ 2 | 0,08–0,14 |
| `respiracion_cerca` | respiración | Justo detrás: puede ser la de Daniel | De noche, solo con miedo ≥ 0,35 | 0,05–0,08 |
| `gota` | goteo | Una o dos gotas en las tablas | Dentro, niebla ≥ 1 | 0,14–0,22 |
| `pasos_porche` | paso | Uno o dos pasos en el porche; nadie llama | Dentro, de noche, niebla ≥ 2 | 0,16–0,26 |
| `rama_lejos` | rama | Una rama que se parte a 14–28 m | Fuera, tarde/noche, niebla ≤ 4 | 0,35–0,55 |
| `arbol` | árbol | Un árbol que se queja con el viento | Fuera, niebla ≤ 2 | 0,30–0,45 |
| `perro_lejano` | perro | Muy lejos (60–110 m); se oye también desde dentro | Niebla ≤ 2 | 0,28–0,42 |
| `racha` | viento | Una racha contra los troncos | De día o de tarde, niebla ≤ 2 | 0,14–0,22 |
| `metal_torre` | metal | La chapa de la torre que se dilata | En la torre | 0,18–0,28 |
| `golpe_lejano` | golpe | Dos golpes en otra puerta, muy lejos: los que ya has oído | Fuera o en el pueblo, de noche, día ≥ 2 | 0,16–0,26 |

### 2.4 El hueco antes
`Silencio.HuecoAntes(segundos, motivo)`: el ambiente (lechos, emisores, bucles del pueblo) baja con una curva suave en
2–4 s hasta 0,06, se sostiene 3 s y vuelve en 6 s (o antes con `SoltarHueco()`). El reloj se queda en 0 (deja de
oírse), la estufa en 0,03, el generador en 0,25 (se aleja, no se apaga). Las voces por radio y el sonido del propio
momento (los golpes, que van por los efectos 3D) no bajan. Un segundo hueco encima solo alarga el fondo. Mientras dura
no se concede nada inquietante y la respiración de Daniel sube (`respiracionEnHueco`).

### 2.5 Respiración de Daniel y música
- Miedo 0–1: el mayor de ánimo bajo (ánimo 5 o más = 0; 0 = 1), lo que avisan otros (`AvisarMiedo`: un cazador a
  menos de 20 m, la mirilla, la respiración tras la puerta), más lo que suma el hueco. Por encima de 0,3 se oye
  `Cuerpos/respiracion_bucle` en 2D, hasta 0,12. Sube en 1,5 s y baja en 5 s.
- Música: `BosqueSonido.Musica` calla cualquier pista mientras `Silencio.MusicaPermitida` sea false (se pone false al
  arrancar cada director). Solo `DirectorSilencio.MusicaCierre` la abre: en el cierre de la demo, justo antes de
  «Continuará» (pista Torre a 0,3 × la ganancia de 1,8), y en la tarjeta final de siempre si no hay cierre.
  En el menú, `MusicaMenu`: `Sint/dron_bucle` (graves desafinados que baten) con paso bajo a 380 Hz, a 0,08, entra en 4 s.

### 2.6 `silencio.json`
Presupuesto (`intervaloMin/Max`, `intervaloMinimoAbsoluto`, `esperaInicial`, `cortesia`, `cortesiaConPeticiones`,
`memoriaSegundos`, `mult*`, `saltar*`), hueco (`huecoMin/Max`, `huecoSostener`, `huecoVuelta`, `huecoPiso`,
`calmaTrasMomento`, `calmaTrasNegro`), lechos (`viento*`, `nieblaSinViento`, `grillos*`, `dron`, `lechoNoche`),
`emisores` y `bucles` (`id`, `factor`, `piso`), respiración (`respiracion*`, `animoSinMiedo`, `miedoCaida`), música
(`menu*`, `cierreVolumen`) y `inquietantes` (id, tipo, clips, volumen, tono, distancia, altura, alcance, donde, lugares,
momentos, nieblaMin/Max, diaMin, miedoMin, peso, veces, cada, sala). `"activo": false` apaga el director entero (todo
vuelve a sonar como antes, salvo lo quitado a mano en el apartado 3).

### 2.7 La simulación (semilla 1, 30 minutos)
```
00:00  ·······  Jueves 12, mañana. En la cabaña.
02:34  salta     · el turno se queda en nada (p=0.65)
05:53  salta     · el turno se queda en nada (p=0.65)
07:03  ·······  Sale al monte.
10:00  ·······  Tarde. La niebla sube a 2.
11:08  suena    arbol [arbol] · tarde, exterior, niebla 2, día 1
14:14  suena    rama_lejos [rama] · tarde, exterior, niebla 2, día 1
15:03  ·······  Noche. Dentro, con la tranca.
17:00  hueco    puerta · el ambiente se va en 3.0 s
17:00  ·······  curva del ambiente: +0s 1.00, +1s 0.76, +2s 0.30, +3s 0.06, +4s 0.06, +6s 0.06, +9s 0.53, +12s 1.00
17:26  hueco    mirilla · el ambiente se va en 2.5 s
18:21  salta     · el turno se queda en nada (p=0.40)
20:03  ·······  Viernes 13, madrugada. Niebla 4.
20:37  suena    pasos_porche [paso] · madrugada, interior, niebla 4, día 2
22:00  ·······  Baja a Valdara.
23:12  concede  persiana [persiana] · pedido por otro sistema
25:00  ·······  Vuelta por el monte. Hay un cazador.
25:49  concede  tarareo_cazador [tarareo] · pedido por otro sistema
27:20  hueco    mirada · el ambiente se va en 2.0 s
28:39  suena    rama_lejos [rama] · madrugada, exterior, niebla 4, día 2
En 30 min: 6 inquietantes (4 del director, 2 pedidos), 3 turnos en silencio, 12 peticiones negadas.
En 300 partidas: mín 2, media 5,7, máx 9 inquietantes por media hora.
```
Comprueba en cada partida: ≥ 90 s entre dos, nunca dos del mismo tipo seguidos, ningún id antes de 600 s, nada en un
hueco ni en negro ni en los 20 s siguientes, la curva del hueco (baja sin rebotes, llega al fondo, vuelve a 1), sin
viento con niebla ≥ 3, sin dron, respiración 0 sin miedo y más alta en el hueco, y que existen los 66 clips.

---

## 3. Lo que ya sonaba, pasado por el director (cambios marcados `// Hilo sonido`)

| Archivo | Cambio |
|---|---|
| `Entorno/BosqueSonido.cs` | Música callada salvo permiso; emisores con id y × `FactorEmisor`; rachas de madrugada solo sin director; `MomentoActual` público |
| `Sonido/SonidoInquietante.cs` | Lechos y bucles × director; crea el director; pasos que no coinciden piden turno; crujidos de estructura cada ≥ 30 s (antes 7) con prob. 0,08 (antes 0,16) y nunca en un hueco |
| `Integracion/EnganchePartida.cs` | Puerta de noche: hueco de 3 s y los golpes a los 3,2 s (antes 1,5). Carta «puerta»: hueco de 2,5 s y golpes. Mirilla: hueco de 2,5 s y miedo. Al decidir, el hueco se suelta. Final sin cierre: `MusicaCierre` |
| `Infectados/DirectorCazadores.cs` | Respiración tras la puerta: hueco de 3 s y 3 respiraciones (5 en `noche_mirilla`) cada vez más espaciadas (6 s, 8,5 s, 11 s…), no sin fin; uñas cada 18–28 s. Golpe de la mirilla: hueco de 2 s. Tejado: hueco de 2,5 s antes de los apoyos |
| `Infectados/SonidoCazador.cs` | Hueco al empezar la mirada (los 2 s de mirada son el hueco); respiración cada 10–20 s y solo a menos de 18 m (antes 5–11 s); tarareo concedido por el director (id `tarareo`, memoria compartida por todos los cazadores); avisa miedo por cercanía y en la carrera |
| `Entorno/BosqueJuegoMundo.cs` | Ramas (18–45 s) y crujidos/árbol/perro (28–70 s) del prólogo solo sin director: ahora salen del catálogo. Silueta: hueco a 40 m y la rama a 30 m (0,8); fuera el estampido Susto 1. Portazo: hueco de 2,5 s antes |
| `Entorno/BosqueJuegoFases.cs` | Fuera Susto 2 del final sin decidir. Sin Fred en la escena: hueco de 3 s antes de los dos golpes |
| `Entorno/BosqueJuego.cs` | Pasos de Fred en el porche: hueco antes de sus golpes |
| `Sonido/PuntosAmbiente.cs` | Los sueltos de Valdara piden turno (si no, reintentan en 15–30 s) |
| `Sonido/SonidoAmbiente.cs` | `perro_lejano` usa `Audio/Real/perro_lejano_N`; `silencio_largo` también hace un hueco |
| `Menu/CierreDemoBosque.cs` | Una línea: `MusicaCierre` antes de «Continuará» |
| `Resources/Cabana/viaje.json` | Fuera el dron `fondo_niebla` del viaje |
| `Resources/Vistas/transiciones.json` | `fundidoEntrada` 0,35 → 0,7: el mundo se calla con el negro antes del primer sonido |
| `tools/infectados/ComprobarUnity/ComprobarUnity.csproj` | Compila también `Sonido/Silencio` |

Las fases del motor (`integracion.json`) siguen pidiendo «Calma» de tarde y de noche: ahora no suena (lo calla
`BosqueSonido`). No he tocado ese JSON.

---

## 4. Cómo probarlo y escucharlo en Unity, paso a paso

Con auriculares y el volumen general como siempre. No hace falta reconstruir ninguna escena: todo se crea en Play.
La consola escribe cada decisión con el prefijo `[Silencio]` (suena, concede, hueco, salta, negro).

1. **Compilar.** Abrir el proyecto; Unity genera los `.meta` de `Sonido/Silencio/`, `DirectorSilencio`, `MusicaMenu` y
   `Resources/Sonido/silencio.json`. Sin errores en la consola.
2. **Menú.** Play en la escena `Menu`: debe aparecer «MÚSICA DEL MENÚ» y oírse, tras 4 s, una nota grave casi en el
   umbral. *Escuchar:* que no se note el bucle de 16 s ni el aire; si molesta, bajar `menuCorte` a 250 o `menuVolumen`.
3. **Bosque, prólogo.** Play en `Bosque`. Bajo Daniel → `SONIDO` debe estar `DirectorSilencio`.
   - En la cabaña: estufa, tic-tac flojo, nada más. *Escuchar:* que no suene música al empezar (antes sonaba «Calma»).
   - Nada inquietante en los primeros 2,5 min; después, como mucho uno cada 1,5–3 min, a veces ninguno.
   - De madrugada fuera: sin viento si la niebla es espesa (la consola dice «niebla 4»). *Escuchar:* si el silencio da
     miedo o parece un fallo. Si parece un fallo, subir `nieblaSinViento` a 4.
   - La silueta del sendero: al acercarte a 40 m, el ambiente se va; a 30 m, la rama. Al alumbrarla, las luces fallan
     **sin** estampido.
   - Fred: cuando pisa las tablas del porche, todo se calla; los dos golpes suenan en el casi nada.
4. **Probar el hueco a mano.** En Play, seleccionar el objeto `SONIDO` → componente `DirectorSilencio` → menú ⋮ →
   «Probar: hueco antes (3 s)». El viento, la estufa y el reloj deben irse en 3 s, quedarse 3 s y volver en 6.
   «Probar: un inquietante ya» hace sonar uno del catálogo que encaje ahí. «Probar: miedo alto 10 s» sube la
   respiración de Daniel y la deja bajar.
5. **Días.** Seguir a los días (o cargar una partida). Mañana: viento flojo y casi nada. Noche con visitante: el
   ambiente se va y, a los 3 s, los golpes. Al «Mirar por la mirilla», otro hueco. *Escuchar:* que el hueco se oiga como
   «algo ha cambiado» y no como un corte.
6. **Infectados.** Una noche con `noche_mirilla`: hueco, tres a cinco respiraciones cada vez más separadas y luego
   nada (antes, sin fin). Un cazador a la vista de noche: al quedarse mirando, el mundo se calla; tu respiración sube.
7. **Transiciones.** E en la puerta de la cabaña: el mundo se apaga con el negro (0,7 s) y luego el picaporte.
8. **Valdara.** La persiana, el portón, la campana, el perro y el tarareo ya no se pisan: entre todos, uno cada
   1,5–3 min (la consola dice «concede» o, si no toca, nada).
9. **Cierre de la demo.** Tras Varela, la música de la torre entra baja con «Continuará».
10. **Si algo no convence**, todo está en `Assets/Resources/Sonido/silencio.json`; `"activo": false` apaga el director.

---

## 5. Lo que falta (audio) y no he podido hacer

**No he descargado ni generado audio.** Para que esto suene a juego del año harían falta grabaciones (CC0 o propias):

| Qué | Para qué | Notas |
|---|---|---|
| Pájaros de día, raros, lejanos y pocos (3–5 sueltos, mono, 1–3 s) | Regla 8: el día suena distinto | No hay ninguno en el proyecto |
| Lecho de noche en el monte (`Audio/Real/noche_bosque_bucle`, 60 s o más) | El lecho 4 ya lo busca; hoy está mudo | Casi nada: aire, alguna hoja |
| Viento contra troncos, desde dentro (bucle largo) | El tono de habitación de día | El actual es corto (6 s) y sintético |
| Estufa de leña real (`Audio/Real/brasas_bucle`) | El tono de habitación | `BosqueSonido` ya la recoge si existe |
| Respiración real de Daniel (bucle tranquilo y otro agitado) y respiraciones bajas tras una puerta | La respiración que sube con el miedo; la del infectado | Las de ahora son sintéticas: riesgo de que se note |
| Tela áspera rozando troncos, a la altura de la rodilla | `roce_pared` | Hoy, el roce de ropa con el tono bajado |
| Una nota sostenida para el menú (violonchelo u órgano, 20–40 s, que cierre en bucle) | Regla 9 | Hoy, el dron reutilizado con paso bajo |
| Tarareo real con la boca cerrada a 10–20 m | Cazadores y pueblo | Ya pedido en `docs/hilos/sonido.md` |

## 6. Para el coordinador y otros hilos

- **Vistas 2** (no he tocado `Assets/Scripts/Vistas/`): cuando la ventana enseñe una figura (`CompositorVentana`
  devuelve `figura`), conviene llamar a `TheFog.Sonido.Silencio.HuecoAntes(2.5f, "ventana");` justo antes de abrir la
  vista, y `Silencio.SoltarHueco()` al cerrarla. Y en `GuionNegro`, un `silencioInicial` (0,3–0,5 s) antes del primer
  sonido de cada negro sería la forma limpia de la regla 4 (yo solo he alargado `fundidoEntrada` en el JSON).
- **Diálogos**: el ambiente «golpe» de `EngancheFred` suena sin hueco (no hay tiempo de espera en la conversación).
  Si el guion lo pide, el hilo de diálogos puede llamar a `Silencio.HuecoAntes(3f)` una línea antes.
- **Integración**: los campos `musica`/`volumenMusica` de `integracion.json` ya no suenan; se pueden dejar o poner a
  «Ninguna». Las llamadas siguientes a la primera (cada 22 s) no llevan hueco propio.
- **Cualquier hilo**: algo inquietante nuevo → `if (Silencio.Pedir("tipo", "id")) …`; un momento fuerte →
  `Silencio.HuecoAntes(3f, "motivo")` y el momento 3 s después.

## 7. Riesgos

- **Nada oído.** Lo más arriesgado: que la noche sin viento con niebla 3+ parezca un fallo de sonido y no una amenaza;
  que el hueco de 3 s antes de los golpes se lea como un tirón de carga; que la respiración sintética de Daniel delate
  que es síntesis; y que la nota del menú (un dron reutilizado) suene a zumbido.
- **Detección del negro**: el director da por «en negro» cualquier momento con `AudioListener.volume < 0,02` o en pausa.
  Si alguien pone el volumen general casi a cero, no habrá inquietantes (no se oirían igual).
- **Varios cazadores** comparten el hueco y el miedo: si uno entra en mirada mientras otro vuelve a su estado normal, el
  segundo puede soltar el hueco del primero antes de tiempo.
- **Contexto en Valdara sin motor**: sin `ServicioPartida.Estado`, el director cree que es «tarde» siempre.
- `tools/cabana/comprobar.sh` y `tools/integracion` fallan por cosas que ya estaban (archivos `Editor/` sin esbozo y
  `Sonido/` que falta en su `.csproj`); no son de este hilo. `PruebaCabana` pasa.
- No he cambiado el contrato `IEstadoPartida`, ni escenas, ni `.meta`.
