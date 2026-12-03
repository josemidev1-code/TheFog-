# THE FOG — Guion maestro · Los sonidos del lugar y los animales

Parte de `docs/coordinacion/GUION_MAESTRO.md`. **Decisión de Josemi (2/12/2026):**

1. Cada lugar suena a lo que es, en cualquier momento del juego: en la cabaña del bosque puede romperse una rama, ulular
   un búho, pasar un animal. Esto es **vida del lugar**, no «sonido inquietante», y no lo limita el presupuesto del
   director de silencio (sí su regla del hueco: antes de un susto, también callan los animales).
2. Hay **animales cerca de la casa que se ven por la ventana**, y **animales moviéndose por el bosque** al pasear, siempre
   **de lejos, como sombras en la niebla**, para no tener que modelarlos con detalle.
3. La música (`BANDA_SONORA.md`) va siempre, muy de fondo.

## 1. El paisaje sonoro por lugar

Cada lugar tiene una lista de sonidos de vida con su probabilidad por hora. Suenan en posición real (3D), a distancia
variable, y nunca dos iguales seguidos.

| Lugar | Día | Tarde | Noche | Con niebla 3+ |
|---|---|---|---|---|
| **Cabaña y claro** | Pájaros lejanos (carbonero, arrendajo), viento en las copas, una piña que cae, ramas | Cuervos, el primer búho, rama rota | Búho real, cárabo, zorro que chilla, algo grande que pisa hojas, rama rota | Todo lo de noche desaparece salvo, muy de tarde en tarde, una rama rota cerca |
| **Bosque, sendero** | Pájaros, pájaro carpintero lejos, corzo que ladra, arroyo | Cuervos, viento | Búho, jabalí que hoza, ramas, aullido muy lejano (una vez por partida) | Nada; solo los pasos de Daniel |
| **Torre** | Viento en la estructura, metal que se dilata | Viento | Zumbido, metal que cruje con el frío | Zumbido |
| **Valdara** | Perro lejos, un gallo a deshora, gotas de canalón, una contraventana | Campana, perros | Perros que ladran y callan de golpe | Nada |

**Lo que da miedo de esto:** que la vida se calle. Cuando hay niebla, cuando un infectado caza cerca o antes de un
susto, los animales dejan de sonar. El jugador aprende que el bosque callado es mala señal.

## 2. Los animales que se ven

Siempre **de lejos y en la niebla**: siluetas planas y oscuras, sin detalle, con el contorno algo deshecho por la
niebla, que se mueven con unas pocas posturas (como una sombra chinesca). A más de 25 metros, de espaldas a la luz.
Nunca se acercan ni se pueden alcanzar: si Daniel camina hacia ellos, se alejan o se pierden en la niebla.

| Animal | Cuándo | Qué hace |
|---|---|---|
| **Corzo** | Mañana y tarde | Cruza el claro o el sendero, se para, levanta la cabeza, mira a Daniel dos segundos y salta hacia el bosque |
| **Jabalí** (a veces con rayones) | Tarde y noche | Hoza al borde del claro; se va trotando si oye a Daniel |
| **Zorro** | Tarde y noche | Cruza rápido, bajo, cerca de la furgoneta |
| **Lobo** (uno, una vez por partida) | Noche o amanecer, lejos | Quieto en una loma, mirando. Se va. Nunca se acerca |
| **Búho** | Noche | Silueta en una rama o un poste; gira la cabeza |
| **Bandada de cuervos** | Tarde | Sale de los árboles de golpe cuando Daniel pasa |

**La ambigüedad (la parte de terror).** El corzo que se para y mira dos segundos se parece demasiado a lo que hace un
cazador. Las primeras veces es solo un corzo. Desde el viernes, de noche y con niebla, a veces la silueta que mira
dos segundos **no salta al bosque**: se queda, y luego ya no está. Puede ser un animal o no. Nunca se aclara. Ningún
animal ataca ni hace daño.

## 3. Por la ventana

La foto de la ventana (`VISTAS_E_INTERFAZ.md`, 2.1) gana una capa: **animales en el claro**, elegidos por la hora y la
semilla (un corzo en la linde por la mañana, jabalíes hozando junto a la furgoneta al atardecer, los ojos de un zorro
reflejando la luz del porche de noche, un búho en el poste de la luz). Y eventos sueltos:

- Mañana, al abrir: «Hay un corzo junto a la furgoneta. Me mira como si el intruso fuera yo.»
- Mañana, corzo en la linde: «Un corzo en la linde. Hace como que no me ve. Yo hago lo mismo.»
- Tarde: jabalíes hozando la tierra del claro: «Jabalíes hozando junto a la furgoneta. Cuando tienen hambre, bajan. Cuando tienen miedo, también.» Por la mañana, el claro levantado: «Han levantado el claro entero esta noche. Jabalíes. Espero que fueran jabalíes.»
- Noche, luz del porche encendida: dos ojos verdes a la altura del suelo, quietos. Se van: «Dos ojos verdes a ras de suelo, justo donde acaba la luz. Un zorro. Seguramente.»
- Noche, búho en el poste: «Hay un búho en el poste de la luz. Gira la cabeza cada vez que me muevo.»
- Noche, sin luz y con niebla: no hay animales. Eso es lo raro.

## 4. Cómo se hace

- Siluetas: planos con una textura negra recortada y bordes difusos, que miran siempre a cámara (*billboard*), solo de
  lejos y dentro de la niebla. Es una excepción a la norma de «todo es un modelo 3D» pedida por Josemi: no se usan
  nunca de cerca. Las texturas se dibujan por código o, si se hacen a mano, van a `Assets/Resources/Fauna/`.
- Sonidos: los que ya hay en `Assets/Resources/Audio/` y una lista de los que faltan (búho real, cárabo, corzo ladrando,
  jabalí, zorro, cuervos, piña, pájaro carpintero, aullido lejano).
