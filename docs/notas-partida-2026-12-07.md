# Notas de la partida de Josemi — 7/12/2026

Partida en el editor de Unity (Play desde la escena Bosque). Probaron Josemi y Ranjay|Tronk.

## Fallos (bugs)

1. **Pausa → «Si lo necesitas» deja el juego bloqueado.** **Arreglado (sin probar en Play).** Causa: la tarjeta de ayuda (024) se abría por debajo del menú de pausa, que la tapaba; el menú dejaba de responder mientras la tarjeta seguía abierta, y la tarjeta solo se cerraba con la barra espaciadora o Intro. Además, al cerrarse devolvía el tiempo a velocidad normal con la pausa aún puesta. Ahora la pausa no se pinta mientras está la tarjeta, la tarjeta se cierra también con Esc, E, clic o B del mando, y la pausa mantiene el tiempo parado.
2. **Error al arrancar con el modelo de la cabaña** (visto en el registro de Unity). **Arreglado (sin probar en Play).** `BosqueJuegoMundo.cs` leía los vértices del modelo `hut`, que no tiene Read/Write; ahora usa su caja (`bounds`).
3. **La puerta de la cabaña tiene agujeros y se abre al revés.**
4. **Fred llamando a la puerta: la mano no cierra el puño.**
5. Linterna (Ranjay): Josemi dice que no es un problema. Descartado.
6. El resto de fallos que rompen el juego: por concretar.

## Cabaña

1. Rehacer la estructura como una cabaña normal: más cuadrada (ahora se ve muy estirada) y cuartos más grandes.
2. Hacer bien el baño.
3. Ambientarla mejor: se repiten muchos modelos 3D.
4. Quitar el sofá que está delante de la estufa.
5. Cambiar la puerta (ver fallo 3).

## Bosque, torre y camino

1. No hay luz en el camino de la cabaña a la torre. Poner farolas u otra fuente de luz.
2. Quitar las torres con cables de donde están y ponerlas en otro sitio, apuntando hacia la torre de control.
3. Un sendero marcado que lleve hasta la torre de control.
4. Pulir la torre de control. Josemi la pondría al lado de la cabaña.
5. Más ambientación en el bosque.
6. El mapa no se ve claro: mejorarlo (también lo dijo Ranjay).
7. Hacen falta bastantes modelos 3D nuevos.

## Valdara (el pueblo)

1. Está todo por hacer.

## Imagen y ambiente

1. Poner durante todo el juego el mismo filtro de «aura oscura» que Josemi pidió antes.
2. Cinemática: la hará Josemi con Higgsfield. El vídeo se verá en la tele aunque no pulses E.

## Interfaz

1. Mejorar la interfaz de la tablet.
2. Mejorar los subtítulos: un icono con el avatar de quien habla (la cara o el torso de Fred cuando habla Fred, y así con todos los personajes).

## Sonido y música

1. Poner música de las típicas de videojuegos de terror: ahora hay mucho silencio.
2. Revisar los sonidos y cambiar algunos, por ejemplo el de llenar el generador.
3. Pensar si poner voces en lugar de solo subtítulos.

## Historia y diseño

1. Mejorar las notas, la historia y los personajes.
2. Mejorar las decisiones y el lore.

## Tareas de proyecto

1. Resumir el diario (`docs/entorno/README.md`, 549 líneas) para que sirva de contexto rápido.

## Dudas o cosas por decidir

- El punto 8 de la primera lista llegó vacío.
- La torre de control al lado de la cabaña: ¿cambia el recorrido del prólogo (el camino de noche hasta la torre)?
- Voces: ¿grabadas por personas o generadas? ¿En todos los diálogos o solo en algunos?
- El filtro de «aura oscura»: buscar en los documentos cuál era exactamente.

## Orden de trabajo

1. ✓ Fallos que bloquean: pausa y cabaña (falta probarlos en Play).
2. Puerta (agujeros y sentido de apertura) y puño de Fred.
3. Camino a la torre: farolas, sendero marcado y torres con cables recolocadas.
4. Filtro de aura oscura en todo el juego.
5. Subtítulos con avatar e interfaz de la tablet.
6. Música y sonidos (empezando por el generador).
7. Cabaña nueva: forma cuadrada, cuartos grandes, baño, sin sofá ante la estufa, menos repetición.
8. Mapa, torre de control y modelos 3D que faltan.
9. Historia, notas, decisiones, personajes y voces.
10. Valdara.
11. Resumen del diario (se puede hacer en cualquier momento).
