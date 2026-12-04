# Hilo: conciliar el prólogo con la biblia narrativa

**Fecha:** 4/12/2026 · Claude (Opus 5.5) · Encargo: proponer una versión coherente entre la biblia 1.0 (Daniel despierta
en casa sin combustible) y el prólogo (Daniel vuelve tras catorce años como guarda forestal). Sin tocar código.

## Qué he hecho
- Documento con la propuesta: `docs/lore/CONCILIACION_PROLOGO_BIBLIA.md`.
- Conclusión: las dos aperturas son dos mitades de la misma noche (el regreso es el diario del miércoles 11; el
  despertar sin combustible, las 04:17 del jueves 12). El prólogo construido ya las encadena. Faltaba explicar por
  qué el depósito está seco y quitar dos roces del diario con el jueves de `DIAS.md` (la furgoneta que «no arranca»).
- Tabla de lo que la biblia contradice del canon (año, edades, abuelo vivo, Elena, Fred, OAN, actos) y de lo que se
  salva (tema, reglas del terror, seis de los ocho documentos, escenas de tres finales).

## Archivos tocados
- `docs/lore/CONCILIACION_PROLOGO_BIBLIA.md` (nuevo)
- `docs/hilos/conciliacion-prologo.md` (este informe)

## Cómo comprobarlo
No hay nada que probar en Unity: es un documento. Ningún archivo de código, escena ni JSON ha cambiado.

## Pendiente
- Las siete decisiones del apartado 7 del documento, para Josemi.
- Si se aprueban, los cambios de texto del apartado 6 los aplica el hilo dueño del prólogo (`BosqueGuion.cs`).

## Segunda tanda (4/12/2026): «arregla todos los fallos»
- `Assets/Scripts/Entorno/BosqueGuion.cs`: diario del lunes 9 (depósito vacío por norma, bidón al lado) y del miércoles 11
  (la furgoneta se cala; fuera «no arranca» y «mañana iré andando»).
- `Assets/Editor/Entorno/BosqueAsentamiento.cs`: nota de la furgoneta («Se me caló dos veces… arranca a la segunda»).
- `docs/lore/biblia_narrativa_propuesta_1.md`: cabecera (manda el canon) y documento 01 con Anselmo.
- `docs/coordinacion/CANON_Y_MOTOR.md`: apartado de la conciliación.
- La voz con «03» y la hoja de mantenimiento ya estaban bien; no se tocaron.

**Código escrito: sí. Compilado: no** (en la nube falta el compilador de Unity; solo se cambiaron cadenas de texto).
**Probado en Unity: no.**

Cómo probarlo: `THE FOG → Bosque → 2` para reconstruir la escena (la nota de la furgoneta está en el constructor),
Play, abrir el diario (J) y leer las entradas del 9 y del 11; salir y mirar la furgoneta (E). La prueba
`THE FOG → Bosque → 4` no comprueba estos textos, debería seguir pasando igual.
