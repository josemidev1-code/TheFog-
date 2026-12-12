# THE FOG — Guion maestro · Sonido y silencio

Parte de `docs/coordinacion/GUION_MAESTRO.md`. **Decisión de Josemi (1/12/2026):** los sonidos no convencen porque
suenan todo el rato. El terror se hace con los silencios: el mal rollo es lo que no suena.

## 1. Las reglas

1. **El silencio es la base.** Lo normal es casi nada: un tono de habitación muy bajo (la estufa, el zumbido del
   generador lejano, el viento contra los troncos). No hay bucles de «ambiente de miedo».
2. **Todo lo que suena tiene una fuente en el mundo.** Si suena algo, está ahí: una puerta, la niebla en los árboles,
   un perro lejos, la tele. Nada de golpes ni drones sin causa.
3. **Escasez.** Como mucho **un sonido inquietante cada 90–180 s**, y nunca dos seguidos del mismo tipo. El presupuesto
   baja de día y en la primera hora de juego, y sube con la niebla, la noche y los días. Si en un rato no ha pasado
   nada, no hay que rellenar: el jugador lo rellena solo.
4. **El hueco antes.** Antes de algo importante (un golpe en la puerta, una figura en la ventana, un cazador que mira)
   **el sonido se va**: el viento para, la estufa deja de crepitar, el generador se aleja. De 2 a 4 segundos de casi
   nada. Eso es lo que da miedo, no el golpe.
5. **Los sonidos inquietantes son pequeños y cercanos.** Una tabla que cruje una vez en la habitación de al lado, algo
   que roza la pared de fuera a la altura de la rodilla, una respiración que puede ser la de Daniel. Volumen bajo,
   secos, sin reverberación exagerada. Nunca un «susto» con volumen alto.
6. **Lo que no se repite.** Cada sonido inquietante tiene una memoria: no vuelve a sonar en los próximos 10 minutos.
7. **Daniel suena.** Sus pasos, su ropa, su respiración, el mechero. Cuando tiene miedo (ánimo bajo, cerca de un
   infectado) su respiración se oye un poco más; es lo único que sube.
8. **La noche y el día suenan distinto.** De día: pájaros raros, lejanos y pocos; viento. De noche: casi nada. Con
   niebla 3 o más: hasta el viento desaparece. El silencio de la niebla es la señal de peligro.
9. **La música** (cambio de Josemi, 2/12/2026): hay música adaptativa mientras se juega (`BANDA_SONORA.md`, apartado 4), siempre muy de fondo, que casi desaparece antes de los sustos y nunca pisa la radio, la tele ni las conversaciones. Los efectos suenan aunque haya música: la música nunca los bloquea (como mucho, baja un poco medio segundo para dejar oír uno cercano).

**10. La vida del lugar** (`FAUNA.md`): ramas, búhos, animales; suenan en cualquier momento según el sitio, no cuentan como sonido inquietante y también callan en el hueco y con niebla.

## 2. Lo que hay que cambiar en lo que existe

- Revisar todo lo que hoy suena en bucle o con temporizador (`BosqueSonido`, `Sonido/`, los ambientes de Valdara, los
  de las cartas y de los infectados) y pasarlo a estas reglas: un **director de silencio** único que reparte el
  presupuesto, aplica el hueco antes y lleva la memoria de lo que ha sonado.
- Las transiciones en negro siguen la regla 4: el negro empieza con un instante de silencio y luego la acción.
- Los infectados (ya se oyen más de lo que se ven) pasan por el director: el silencio antes de la mirada es parte de
  su diseño.
