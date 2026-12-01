# Hilo «Sonido y silencio»: el terror es lo que no suena

Rama `claude/desarrollo`, 1/12/2026. Encargo a partir de lo que Josemi oyó en Unity: «los sonidos no me convencen porque
suenan todo el rato; juega con el terror y con los silencios para causar mal rollo». Manda
`docs/coordinacion/guion/SONIDO_Y_SILENCIO.md`.

> **Estado:** en curso. Este apartado (el inventario) es la primera pieza.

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
