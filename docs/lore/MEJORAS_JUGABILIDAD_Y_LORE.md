<!-- Propuesta escrita por Claude (Fable 5.2) el 9/12/2026, hilo «historia-lore». Son sugerencias: nada de esto está hecho ni decidido. -->

# THE FOG — Mejoras de jugabilidad y de lore

Sugerencias ordenadas por lo que dan a cambio de lo que cuestan. Todas respetan lo ya decidido (día jugable y noche
encerrado, tres paradas, diálogos sobre imagen 2D, terror por estética y no por mecánicas molestas). Ninguna inventa
un sistema nuevo si puede apoyarse en uno que ya existe.

**Coste:** *bajo* = datos y textos; *medio* = un componente nuevo sobre algo que ya hay; *alto* = sistema o arte nuevo.

---

## 1. Lo primero: los cambios que ha pedido Josemi rozan el lore en cuatro sitios

Josemi quiere quitar los postes de cables, hacer un sendero corto que se recorra con linterna, acercar la torre y
rehacer la cabaña con planta cuadrada y baño dentro. Los cuatro cambios mejoran el juego, y los cuatro tocan cosas
que los textos y los datos ya dan por hechas. Esto es lo que hay que cuidar para que no se rompa nada:

| Cambio | Qué dependía de lo que se quita | Cómo se arregla sin perder nada |
|---|---|---|
| **Quitar los postes del sendero** (hecho el 9/12 por el hilo del sendero, `5fb93ce`) | 60 textos de 23 archivos nombran los postes o el tendido. Los importantes: los bidones de Vértice aparecen «al pie del poste cuatro» (`voz_trato`); la ventana de la cocina tiene un sitio entero llamado `poste`; y en el final C el pueblo cruza la sierra «siguiendo los postes del tendido hasta el collado» | **Dejar el sendero sin postes y sin luces, y que los postes de los textos sean los de una línea muerta, apartada, que sube al Collado.** **Aprobado por Josemi el 9/12.** Las cinco frases que dejaban de valer ya están cambiadas; faltan los postes apagados en la escena (hilo del sendero). Detalle en `TEXTOS_PROPUESTOS.md`, apartado 8 |
| **El cable enterrado** (consecuencia de lo anterior) | — | Es una mejora de lore gratis: a mitad del sendero, una **arqueta de hormigón con la tapa de hierro y la V de Vértice**. Daniel, la primera vez: «¿Quién entierra un cable para una torre de incendios?» Es una pista temprana de `p_torre` que hoy no existe, y se pisa cada día |
| **Sendero a oscuras, con linterna** | El momento del prólogo en que vuelven las luces «poste a poste, hacia la torre», que es bonito y avisa de adónde hay que ir | Cambiarlo por una sola luz: **la baliza roja de lo alto de la torre**, que se ve por encima de los pinos. Al arrancar el generador vuelve la baliza, no el camino. El sendero sigue negro, y la linterna rebota en la niebla «y hace una pared» (`CALIDAD.md`). Da más miedo y orienta igual. La baliza sirve además de reloj de la gasolina: cuando el generador va justo, parpadea |
| **Acercar la torre** | Los textos dicen «al otro extremo del sendero»; Fred sale a 42 m de la puerta; la cámara 01 mira el sendero | Con la torre a 40–50 m bastan tres cosas: que **no se vea la puerta del cuartel desde el pie de la torre** (una curva y un repecho), para que volver siga siendo volver; que la cámara 04 siga enseñando el porche; y que la trampilla quede **del lado que no se ve desde el sendero**, para que haya que rodear la torre para encontrarla |
| **Cabaña cuadrada con salón, cocina, dormitorio y baño** | El motor cuenta **cuatro camas** en el cuartel y dos en la torre (la noche larga del domingo: «nueve en el porche, seis camas»). El espejo (`noche_sola_espejo`) no tenía sitio. Los textos la llaman «cabaña de troncos» y «el cuartel» | La planta nueva tiene que dejar sitio a **cuatro camas**: la de Daniel en su cuarto y tres más en la sala. La excusa ya está en el lore: fue el cuartel de los **guardas jurados** de la Compañía, que eran cuatro; en la sala quedan **las literas de los jurados**, de hierro, con los nombres rayados en el cabecero. El baño dentro le da sitio al espejo. Las paredes siguen siendo de troncos (norma 3) |

**Estado a 9/12:** el sendero y la torre ya están cambiados en el código (sin ver en Unity). El sendero mide 57 m,
la torre queda a 69 m y desde un claro no se ve el otro, que es lo que pedía la fila de «acercar la torre». Lo de
los postes está decidido (`TEXTOS_PROPUESTOS.md`, apartado 8). La arqueta está en la lista de modelos que faltan del
hilo del sendero; la baliza roja no se ha puesto: hoy lo que se ve al doblar el segundo recodo es la luz del pie de
la torre, y con eso basta.

---

## 2. Jugabilidad

### 2.1 Para la demo del 14: enseñar un día bien y no tres a ciegas (coste: ninguno; es recortar)

Es la sugerencia más importante y no es de diseño. El guion habla de una demo de tres días y cuarenta minutos. Lo
único que una persona ha jugado de principio a fin es el prólogo. Todo el bucle de días (cabaña, furgoneta, Valdara,
vuelta, puerta de noche) está escrito y simulado, y **no lo ha visto nadie en Play**, y no hay ni una de las 34
imágenes 2D. Con cinco días, propongo que la demo sea **el prólogo, el jueves 12 entero y el cierre**: veinte minutos
que se puedan probar a mano dos veces, con seis imágenes hechas (tienda, dispensario, mirilla de Remedios, mirilla de
Tomás, mirilla del ojo, cordón del jueves). Viernes y sábado ya están escritos: se abren cuando el jueves funcione.

### 2.2 La libreta de sospechas (coste: bajo-medio)

El guion tiene una idea muy buena que hoy depende de la memoria del jugador: la única señal segura de infección es
**lo que saben** (un infectado menciona algo que no pudo ver). Para cazarlo hay que acordarse de quién estaba delante
de qué, tres días después. Pocos jugadores lo harán de cabeza.

- En el diario, una página por vecino: «Remedios», «Tomás»… El juego apunta **solo hechos, nunca conclusiones**, con
  la letra de Daniel: «Viernes. Estaba en la cocina cuando puse la inyección.» «Sábado. Me llamó Danielito.»
  «Sábado. No cogió la taza.»
- El jugador puede poner al lado de cada nombre una de tres marcas a lápiz: una raya (no sé), un círculo (me fío),
  una cruz (no me fío). **No cambian nada del juego.** Sirven para pensar.
- En el cierre de la demo y en los finales, la última página enseña sus marcas junto a la verdad. «Te fiaste de
  cuatro. Acertaste con tres.» Es lo que la gente comparte de *No, I'm Not a Human*: a quién dejó entrar y si acertó.

Encaja con lo que ya existe: los seis «testigos» del libro de memoria son exactamente los hechos que habría que
apuntar. Solo falta enseñárselos al jugador como apuntes.

### 2.3 La prueba de la lumbre: comprobar con las manos, no con un menú (coste: medio)

El canon dice que los infectados no cruzan la luz cálida y **no cogen nada caliente con las manos**. Hoy comprobar es
elegir una opción («Alumbrarle la cara», «Acercarle el quinqué»). Propuesta: una comprobación más, igual en todas las
visitas, que se hace con un gesto.

- Con la cadena puesta, Daniel puede **pasar una taza de caldo** por el hueco de la puerta. Cuesta comida y leña.
- El sano la coge con las dos manos. El expuesto la coge y le tiembla. El infectado no la coge: dice que no tiene
  hambre, o la coge por el asa con dos dedos y la deja en el suelo.
- En la imagen de la mirilla es un cambio mínimo (las manos), que es justo lo que pide `IMAGENES.md`.
- Es la versión de puerta de la primera lección del guion (el brasero de Maruja), y es un gesto de hospitalidad que
  funciona como detector. Dar de comer y desconfiar son la misma acción: eso es el juego entero.

### 2.4 Una sola cinta (coste: medio)

La tablet tiene cuatro cámaras. Propuesta: el grabador de la cabina tiene **una sola cinta**. Cada tarde, antes de
encerrarse, Daniel elige qué cámara deja grabando esa noche. Por la mañana solo tiene lo que grabó.

- La 03 (pista de la mina) graba los camiones y las cajas, o a quien «se va al monte». La 04 (el porche) graba quién
  llamó mientras dormía y cómo llegó. La 02 (el camino) graba quién sube del pueblo. La 01, el sendero.
- Es una decisión **silenciosa** de las que pide `CALIDAD.md`: el jugador no sabe lo que se pierde. Y da sentido a
  banderas que ya existen (`cinta_guardada`, `vio_cajas`, `borro_cajas`, `apunto_cajas`): hoy la cinta de las cajas
  aparece si toca; así, aparece si el jugador apuntó a donde debía.
- Muy de 1987, y barato: es una carta de tarde con cuatro opciones y un rasgo que leen las cartas de la mañana.

### 2.5 Qué apunta Daniel en el diario (coste: bajo)

`CALIDAD.md` pone como ejemplo de decisión de identidad «qué escribe Daniel en el diario, qué cuenta y qué calla», y
el juego guarda después de cada decisión. Juntar las dos cosas: **guardar es escribir**. Al acabar el día, antes de
dormir, el juego ofrece dos o tres maneras de apuntar lo más gordo que ha pasado.

- Ejemplo, la noche que no abrió a Remedios: «No abrí.» · «No era seguro abrir.» · [No apuntarlo].
- No cambia medidas. Cambia **el texto del diario, la posdata a Sofía y las tarjetas de los finales**, que citarían
  la frase que eligió el jugador. Quien no apunta nunca nada se encuentra al final un diario con los días en blanco.
- Es lo que las cartas de Sofía le reprochan a Daniel («das el parte») puesto en la mano del jugador.

### 2.6 El mapa a lápiz como plan del día (coste: medio; va con el hilo del mapa)

La regla de las tres paradas es el corazón del pueblo y hoy el jugador la descubre cuando ya ha gastado la tercera.

- Por la mañana, sobre la mesa, el mapa. Los sitios que Daniel conoce están dibujados; los que le han nombrado, a
  medio dibujar; los cerrados, con una cruz. El cielo del mapa lleva **tres rayas de lápiz**: la luz del día.
- No se elige una ruta obligatoria. Se ve de un vistazo qué hay y que no da tiempo a todo.
- Cada sitio visitado queda con la fecha. Lo que no se visitó ayer y hoy está cerrado queda con una interrogación
  que ya no se puede resolver. El mapa de cada partida es distinto y cuenta lo que el jugador dejó sin ver.

### 2.7 Fred en la cocina (coste: bajo, porque el modelo ya existe)

Fred es el único personaje con modelo 3D y, después del porche, desaparece en imágenes. Si durmió dentro, que **esté**:
sentado junto a la estufa, girado hacia el monitor apagado, como dice el guion. Una sola postura.

- La cabaña deja de ser un sitio donde Daniel está solo, y la carta `noche_cama_vacia` pasa a ser una cosa que se ve:
  la silla está vacía y la puerta, entornada.
- Con Fred dentro, antes de cada llamada **Fred mira hacia la puerta un segundo antes de que suenen los golpes**. No
  dice nada. El jugador tarda dos noches en darse cuenta. (Es un minero: oye las pisadas en las tablas.)

### 2.8 La mirilla con tiempo (coste: medio)

La regla del cazador es «dos segundos de mirada y luego la carga». Que eso valga también para Daniel: mirar por la
mirilla da información (la postura, las manos, si está dentro del cuadro de luz), pero **cuanto más se mira, más
tiempo le das al de fuera para notar que hay alguien detrás de la puerta**. Con la bombilla encendida no pasa nada.
Con la bombilla apagada, a los cuatro segundos el ojo ya está en la mirilla. Convierte en algo que se hace lo que
hoy es un texto (`noche_mirilla`).

### 2.9 La última noche con luz (coste: bajo)

El apagón del prólogo pierde fuerza porque el jugador no ha visto nunca Valdara encendida. Desde el porche, la noche
del miércoles, que se vea **al fondo del valle un puñado de luces naranjas**: el pueblo. A las cuatro ya no están. No
hace falta decir nada. Y el resto del juego, cada vez que se sale al porche, ese hueco negro está ahí.

### 2.10 Pequeñas, de las que no se notan y hacen juego

- **La pierna de Daniel se oye, no se sufre.** Cuando `daniel_pierna`, nada de andar más lento: sus pasos dejan de
  sonar iguales (uno más largo que otro). Es el «pasos que no coinciden con los tuyos» de `CALIDAD.md`, y son los suyos.
- **El dial a mano.** Buscar Radio Nacional girando la rueda con el ratón, pasando por el siseo del canal 5. Subir el
  ánimo cuesta arrimarse a lo que da miedo.
- **El reloj parado.** Todos los relojes eléctricos de Valdara marcan las 4:17 (`VALDARA_EL_PUEBLO.md`). El de pulsera
  de Daniel es el único que anda. Si la exposición sube mucho, un día marca también las 4:17.
- **La bombilla del porche vista desde fuera.** Al volver en la furgoneta, lo primero que se ve entre los pinos es si
  la bombilla está encendida o no. El jugador aprende a buscarla antes de que nadie le explique que importa.

---

## 3. Lore

Están desarrolladas en `VALDARA_EL_PUEBLO.md` y `PERSONAJES.md`. Aquí, el resumen de lo que cambia y por qué
merece la pena, de más a menos.

1. **El grisú es mentira y se nota.** En una mina de plomo no hay grisú. En vez de corregirlo, usarlo: es la mentira
   que el pueblo entero tuvo que tragarse en 1979, y la palabra que más duele oír. Coste: cuatro frases.
2. **San Martín.** El día del desastre es el patrón del pueblo, el día de la matanza y el de la feria. Por eso faltan
   los hombres, por eso Salcedo está solo y por eso Varela eligió esa tarde. Hoy es solo una noticia del informativo.
3. **Tres veces enterrado.** Romanos, 1979 y el miércoles: siempre se tapó, nunca se arregló. Le da al título de la
   biblia («Lo que dejamos bajo tierra») dos mil años de fondo sin añadir nada sobrenatural.
4. **Todo el pueblo tiene algo comprado con el dinero de Vértice.** La tienda, el instituto de Julián, la torre, las
   pensiones. Nadie calló por miedo: callaron porque debían. Es lo que hace a Valdara culpable y no solo víctima, que
   es el tema de la biblia.
5. **Lo que tararean.** Fijar que los infectados tararean «Santa Bárbara bendita», el himno minero, y que Julián
   cambia de canción cuando le oye su padre. Es sonido, sale barato y es lo más reconocible que puede tener el juego.
6. **La campana que nadie toca**, **el último coche de línea** en la cuneta del puerto y **el reloj de las 4:17**:
   tres misterios pequeños hechos con piezas que ya están en los textos.
7. **Los primeros destinos.** Elena en 1978, Pilar en septiembre y Daniel ahora llegaron a Valdara con su primer
   trabajo. A los tres les pusieron delante algo que no era suyo. No se dice; se nota.
8. **Adónde van los que «se van al monte».** El canon dice que caminan todos en la misma dirección. Propuesta: van a
   **la reja del Collado**, la boca por donde la mina respira, y se quedan de pie alrededor, quietos, como alrededor
   de una lumbre que da frío. Es una imagen para una cámara, para un final y para la carátula.
9. **Lo que no se cuenta nunca.** Se mantiene lo decidido: el origen de la veta no se dice. Lo de los romanos no lo
   explica: solo dice que no es la primera vez.

**Dos reglas de la biblia que siguen sin pasar a `CALIDAD.md`** (lo dejó apuntado la conciliación del 4/12 y es
barato): *sin amnesia* (el parásito puede mover a Daniel dormido, pero el juego no le borra recuerdos para dar un
giro) y *nada de tiradas invisibles* (ninguna muerte sin una señal que el jugador pudo ver). La segunda es la que más
protege al juego de sentirse injusto, y con tanta semilla conviene tenerla escrita.

---

## 4. Orden que yo seguiría

1. La tabla del apartado 1, antes de que se toquen el sendero y la cabaña.
2. Recortar la demo al prólogo y al jueves (2.1) y hacer las seis imágenes.
3. Lo de coste bajo que más cambia la sensación: las luces del pueblo desde el porche (2.9), Fred en la cocina (2.7),
   el grisú y San Martín en cuatro frases, el tarareo.
4. La libreta de sospechas (2.2) y qué apunta Daniel (2.5): son las dos que dan material para compartir.
5. El resto, cuando el bucle de días se haya jugado a mano.
