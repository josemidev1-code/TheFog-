# Hilo visual — puertas, torre y luz dinámica

Coordinador, 3/12/2026. Encargo de Josemi: puertas que se abren del revés, la torre (desde dentro se ve lo de fuera,
desde fuera no se ve lo de dentro) e iluminación dinámica.

## Qué he hecho

**Puertas (cabaña y torre).** Josemi: «están colocadas del revés, hay que girarlas 180 grados horizontalmente».
`BosqueAsentamiento.Puerta(..., mediaVuelta: true)` da media vuelta a la hoja sobre la vertical, en su sitio, antes de
medirla y colgarla. La bisagra se sigue calculando sobre la hoja ya girada (queda en el canto contrario al pomo), sigue
abriendo hacia fuera, y las referencias de Fred se recalculan desde la puerta como siempre.

**Torre.** Las paredes eran láminas de una sola cara: por dentro no se dibujaban y se veía el exterior a través.
`BosqueAsentamiento.DosCarasSiAbiertas(torre)` busca las mallas abiertas (aristas que usa un solo triángulo, soldando los
vértices que coinciden) y les da las dos caras, con la normal de cada una (copias en `Corregidos/…_doscaras.asset`). Las
mallas cerradas, el cristal y la puerta no se tocan. En la consola sale cuántas piezas ha cambiado.

**Luz dinámica.** Antes, la luz se ponía al empezar cada franja y no cambiaba hasta la siguiente. Ahora cada franja
sigue empezando con su aspecto de siempre y, desde ahí, la luz sigue al reloj de la partida (`CurvaLuz`, aplicada por
`BosqueJuego.LuzDinamica` cada décima de segundo, con transición de unos segundos): la tarde se apaga hacia el anochecer
(a las 18:00 queda el 65 %, a las 19:00 es de noche) y se vuelve ámbar sucio; la madrugada clarea gris azulada; de día
el sol (la luz «Luna», que hace de luz principal) cruza el cielo de ESE a OSO y las sombras se mueven con él. Cambian
los colores del ambiente y de la niebla y la luz principal; la densidad de la niebla no (la siguen llevando las franjas
y `Niebla()`).

## Archivos

- `Assets/Editor/Entorno/BosqueAsentamiento.cs` (puertas, `DosCarasSiAbiertas`, `AristasSueltas`).
- Nuevos: `Assets/Scripts/Entorno/CurvaLuz.cs`, `Assets/Scripts/Entorno/BosqueJuegoLuz.cs`.
- `Assets/Scripts/Entorno/BosqueJuego.cs` (llama a `LuzDinamica` en `Update`), `BosqueJuegoMundo.cs` y
  `Integracion/EnganchePartida.cs` (`BaseDeLuz` al terminar de ambientar).

## Cómo probarlo en Unity

1. Traer los cambios y reconstruir el bosque: `THE FOG → Bosque → 2` (las puertas y la torre salen del constructor).
2. Consola: «Puerta … abre … grados hacia fuera» para la casa y la torre, y «TORRE DE DANIEL: N piezas abiertas con las dos
   caras».
3. Mirar las dos puertas desde fuera: la cara buena y el pomo hacia fuera; abrir y cerrar con E. Comprobar que Fred
   llama bien (prueba automática `THE FOG → Bosque → 4`: la línea del contacto de Fred debe seguir en verde).
4. Entrar en la torre y subir: las paredes tapan el exterior.
5. Jugar una tarde (franja de las 16:00) sin cambiar de franja: la luz baja poco a poco y se entibia; por la mañana, el
   sol cambia de sitio.

## Lo que no está comprobado

- Lo del juego (`CurvaLuz`, `BosqueJuegoLuz`) está compilado contra esbozos. Lo del editor (puertas y torre) no está
  compilado: ningún comprobador incluye el editor. Nada está probado en Unity.
- Si el giro de la luz principal de día cambia demasiado el aspecto, se baja el 0,85 de `LuzDinamica` (peso del sol).
- Si al girar la hoja de la cabaña la bisagra choca con la esquina del muro, se baja el ángulo (90°) en la llamada.
