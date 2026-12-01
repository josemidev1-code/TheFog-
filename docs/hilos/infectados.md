# Hilo infectados (rama `claude/infectados`, 1/12/2026)

La fase cazadora de los infectados: quién caza, dónde y cuándo; cómo llega un infectado a la puerta según la bombilla
del porche; la máquina de estados del cazador (mirada de dos segundos y carrera a cuatro patas); el tope de sueltos y la
probabilidad de cruzarse con uno. Manda el apartado 5 del guion maestro («Los infectados hablan»).

## Escrito, compilado, probado

| | Estado |
|---|---|
| Código escrito | Lógica pura (`Assets/Scripts/Infectados/Nucleo/`) y configuración (`Assets/Resources/Infectados/infectados.json`) |
| Compilado | La lógica pura, con .NET 8 y C# 9 (como Unity 6), junto al núcleo real del motor |
| Probado fuera de Unity | `tools/infectados/PruebaInfectados`: 13.270 comprobaciones y 400 partidas de 5 días con el motor real y los JSON reales, 0 fallos |
| Probado en Unity | **Nada.** No hay Unity en esta máquina |

## 1. Qué cambia para quien juega

Por ahora, nada visible: es la lógica sobre la que se montan las cartas de la noche y los componentes de Unity.
Cuando esté enganchada:

- **De día, al aire libre, ningún infectado caza nunca.**
- **La bombilla del porche decide** (aprobado por Josemi): encendida, el infectado llega como persona, llama, habla y
  miente; apagada, si ya caza fuera (etapa 3 o más), llega como cazador: no llama y carga contra la puerta.
- **Etapas** (propuesta pendiente de aprobar, guion §11.5): etapa 1 (cojera, manos frías) nunca caza; etapa 2 solo en
  un interior a oscuras del todo; etapa 3 o más, de noche en cualquier sitio sin luz cálida. Un infectado de etapa 2
  acogido en la cabaña es seguro mientras haya estufa o luz, y deja de serlo la noche que falten las dos.
- **El cazador**: de pie, a lo suyo. Si ve a Daniel, se queda mirándolo, quieto, unos dos segundos (1,65–2,35 s, con la
  semilla). Luego pasa a cuatro patas y corre hacia él a 6,2 m/s: más que Daniel corriendo (4,5). No se le gana
  corriendo; se le gana con luz cálida o calor, metiéndose en la furgoneta o en la iglesia, o rompiendo la línea de
  vista: si deja de percibirlo 3 s, pierde el rastro, busca 6 s donde le vio y vuelve a lo suyo.
- **Cruces**: como mucho 3 cazadores sueltos a la vez. Si la noche pilla a Daniel fuera, la probabilidad de cruce va
  del 25 % el jueves sin niebla al 85 % (techo) con días y niebla. Quién sale lo decide el estado del motor (los
  infectados de fuera que pueden cazar, pesando más los de etapa alta); si no hay ninguno, puede salir uno sin nombre
  (de los que se fueron al monte), opción `permitirSinNombre`.

## 2. Cómo está montado

```
Assets/Scripts/Infectados/Nucleo/       C# puro, sin UnityEngine
  ReglasInfectados.cs   todo lo ajustable (etapas, cruces, cazador, aparición, muerte) y la raíz del JSON
  EtapasCaza.cs         quién caza y dónde (PuedeCazar), la bombilla (ComoLlega), peligro dentro de la cabaña
  MaquinaCazador.cs     normal → mirada → carrera → alcanzado / pierde el rastro / retrocede
  CruceInfectados.cs    si hay cruce y quién sale: tope, probabilidad por día, niebla y ocasión; determinista
  CandidatosMotor.cs    lee del motor quién está infectado y dónde; banderas que usa el sistema
Assets/Resources/Infectados/infectados.json   reglas y rutas de sonido
tools/infectados/PruebaInfectados/            la prueba de fuera de Unity
```

- **Quién está infectado lo decide el motor** (semilla y madrugadas). Aquí solo se lee `VecinoEstado.estado` y
  `VecinoEstado.Etapa`.
- **Determinista y sin tocar el azar del motor.** Cada cruce usa su propio `System.Random` con una semilla mezclada
  (FNV-1a) de la semilla de la partida, el día, la ocasión y la vez. Cargar una partida da lo mismo y el simulador del
  motor no cambia.
- **Ocasiones** (`ocasiones` en el JSON): `noche_fuera` (+0,15), `generador`, `luz_baja`, `porche` (−0,05),
  `interior_oscuro`. Cada una suma o resta a la probabilidad.

## 3. Cómo probarlo

Sin Unity (hace falta el SDK de .NET 8, sin paquetes):

```
cd tools/infectados
dotnet run -c Release --project PruebaInfectados       # opcional: número de partidas, 400 por defecto
```

Debe acabar en `PRUEBA SUPERADA`.

En Unity: todavía no hay nada que ver (llega con la pieza 4, componentes de Unity).

## 4. Archivos tocados

Nuevos:
- `Assets/Scripts/Infectados/Nucleo/{ReglasInfectados,EtapasCaza,MaquinaCazador,CruceInfectados,CandidatosMotor}.cs`
- `Assets/Resources/Infectados/infectados.json`
- `tools/infectados/` (`PruebaInfectados/`, `nuget.config`, `.gitignore`)
- este informe

Compartidos: `docs/coordinacion/HILOS.md` (mi fila).

## 5. Lo que hay que pedir

Nada de esto existe en el proyecto. No se sustituye por primitivas: sin modelo, el cazador solo se oye.

### Modelo
| Qué | Tamaño | Para qué |
|---|---|---|
| **Infectado genérico**, adulto, ropa de pueblo de 1987 (chaquetón o zamarra empapada, pantalón de pana, botas o zapatillas), piel gris en una pierna, ojos demasiado húmedos. Sin sangre ni heridas abiertas. Retro, pocos polígonos (5–8 k), texturas pequeñas y sucias | 1,70–1,80 m de pie; a cuatro patas, ~0,9 m de alto y ~1,6 m de largo | El cazador. Casi nunca se ve entero: en la niebla, a media distancia, a contraluz. Que la silueta a cuatro patas no sea la de un animal: un hombre que se mueve mal |
| Variantes de ropa o cabeza (opcional) | — | Que no sea siempre el mismo. Un par de chaquetas y un gorro bastan |

### Esqueleto
- Humanoide estándar (Mecanim *Humanoid*), con raíz en el suelo entre los pies. Que aguante la postura a cuatro patas
  sin romperse (hombros y caderas con giro suficiente; manos apoyadas con los dedos abiertos).

### Animaciones (en bucle salvo las transiciones)
| Clip | Duración | Notas |
|---|---|---|
| `quieto` | 4–6 s, bucle | De pie, peso en una pierna, cabeza algo ladeada. Casi no se mueve |
| `andar` | bucle | Despacio (0,7 m/s), arrastrando un pie (la cojera). No es un zombi: anda como alguien cansado |
| `mirar` | 2–3 s, bucle | Quieto mirando a cámara. Lo único que se mueve: la respiración y un ladeo lento de cabeza |
| `a_cuatro_patas` | 0,4–0,5 s, una vez | Transición de pie a cuatro patas, de golpe, con una articulación que no dobla como debe |
| `carrera_cuatro_patas` | bucle | Rápida (6 m/s), con apoyos desiguales: no del todo humano ni del todo animal |
| `retroceder` | bucle | Hacia atrás, encogido, alejándose de la luz sin darle la espalda |
| `husmear` | bucle | Agachado donde perdió el rastro, cabeza baja, girando |
| `de_pie` | 0,6 s, una vez | De cuatro patas a de pie (al volver a lo suyo) |

Parámetros del Animator que leerá el código: `Estado` (entero: 0 normal, 1 mirada, 2 carrera, 3 pierde el rastro,
4 retrocede, 5 alcanzado), `Velocidad` (m/s), `CuatroPatas` (bool).

### Sonidos (WAV mono, 44,1 kHz; secos, sin reverberación: la pone el hilo de sonido)
| Qué | Cuántos | Notas |
|---|---|---|
| Apoyos a cuatro patas en tierra, hojas, grava y madera | 6–8 por superficie | Manos y pies desiguales; se encadenan de cuatro en cuatro. Hoy se usan pasos pesados de `Audio/Inquietante/Pasos`, provisionales |
| Uñas en madera a la altura de la rodilla | 4 | La puerta, el porche. Hoy, crujidos de madera provisionales |
| Carga contra la puerta | 3 | Un cuerpo, no un puño. Hoy, `Sint/golpe_puerta` provisional |
| Cuatro apoyos en el tejado | 4 | Para `noche_tejado` |
| Respiración baja, a la altura de la rodilla | 3 + bucle | Hay `Cuerpos/respiracion_*`; falta una más baja y más húmeda |
| Respiración que se corta (al ver la luz) | 3 | Para el retroceso |
| Transición a cuatro patas (crujido de articulación, ropa mojada) | 3 | Lo que se oye en el segundo en que deja de estar de pie |

---

*Pendiente en este informe (piezas siguientes): las cartas de la noche (grupo F de `EVENTOS.md`), el enganche con el
motor y los componentes de Unity (percepción, movimiento, sonido, `noche_fuera`, muerte al ser alcanzado).*
