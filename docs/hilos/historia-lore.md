# Hilo historia y lore: revisión del juego, el pueblo, los personajes y los textos que faltaban (9/12/2026)

Rama `claude/desarrollo`. Encargo de Josemi (9/12/2026): «una revisión exhaustiva del juego», «que sigas desarrollando
la historia y el pueblo y los personajes», bocetos o referencias de modelos donde falten y «que sugieras mejoras de
jugabilidad y lore». El coordinador añadió dos cosas: proponer lo que dice Varela en la tele y, a media tarea, cómo
queda el canon ahora que el sendero no tiene postes.

**Estado**

| | |
|---|---|
| Código escrito | **Ninguno.** Este hilo solo entrega documentos y dibujos |
| Compilado | No aplica. No se ha tocado ningún `.cs`, ningún JSON de `Assets/Resources` ni ninguna escena |
| Probado en Unity | **No.** Aquí no hay Unity. La revisión sale de leer el repositorio, de una auditoría de datos hecha con un programa y de las capturas; no de jugar |

**Todo lo nuevo de historia es propuesta pendiente de que Josemi lo apruebe.** Va marcado con ★ en los documentos.
No se ha inventado ningún diálogo ni evento dentro del juego: los textos están escritos aparte, para que el
coordinador decida cuáles pasan al guion.

## 1. Qué se ha hecho

| Archivo | Qué es |
|---|---|
| `docs/lore/REVISION_2026-12-09.md` | La revisión: veredicto en diez líneas, lo que está bien, ocho riesgos de producción, doce contradicciones y fallos con su arreglo, lo que se ve en las capturas, números de la auditoría y documentación que se ha quedado vieja |
| `docs/lore/VALDARA_EL_PUEBLO.md` | El pueblo: el valle paraje a paraje, cien años de historia, el pueblo calle a calle sobre las posiciones del constructor, la mina, Vértice, la vida diaria, lo que esconde cada sitio, cómo cambia cada sitio cada día y los modelos que harían falta |
| `docs/lore/PERSONAJES.md` | Los personajes: apellidos, edades, pasado y deudas de cada uno, secundarios nuevos y cómo se reconoce a cada uno en una imagen 2D |
| `docs/lore/TEXTOS_PROPUESTOS.md` | Los textos que el guion pedía y no tenía: Varela en la tele, el hombre del tiempo, la señorita de la nube, la voz del abuelo, el arreglo de la voz que dice «Daniel», siete documentos de la biblia adaptados a 1987 y, en el apartado 8, **el canon sin postes** |
| `docs/lore/MEJORAS_JUGABILIDAD_Y_LORE.md` | Mejoras de jugabilidad y de lore, con qué pide cada una y en qué orden las haría |
| `docs/lore/bocetos/` | Tres dibujos, en PNG y en SVG: plano del pueblo, plano del valle y lámina de ocho modelos que faltan con medidas. Dibujados por código, sin assets de terceros |
| `docs/lore/datos/banderas_huerfanas.txt` | Las 13 banderas que se leen y nadie pone, y las 87 que se ponen y nadie lee |

No se ha tocado `docs/coordinacion/HILOS.md`, ni `RELEVO.md`, ni el contrato, ni ningún archivo de otro hilo.

## 2. Cómo probarlo en Unity

No hay nada que probar en Unity: no cambia el juego. Para revisar el trabajo basta con leer `REVISION_2026-12-09.md`
(diez minutos) y mirar los tres dibujos de `docs/lore/bocetos/`.

## 3. Lo que no he podido comprobar

- **No he compilado ni ejecutado nada del juego**, ni el simulador de partidas (aquí no hay .NET).
- La auditoría de banderas busca el nombre literal en los `.cs`. Una bandera que el código componga por trozos de
  una forma que no preví puede salir como huérfana por error. Las 13 de la lista A las contrasté además con lo que
  dicen sus propios hilos (`finales.md`, `vistas.md`, `dias-15-16.md`), que las dan por pendientes.
- Las licencias de los packs citados están leídas en su página web el 9/12/2026, no en el archivo descargado.
  No se ha descargado ni comprado nada.
- Los datos reales que uso (el grisú es cosa de minas de carbón, San Martín es el 11 de noviembre, el 11/11/1987 fue
  miércoles, la Ley de Protección Civil es de 1985) están comprobados. Los nombres de parajes, apellidos, fechas de
  la mina y cifras de vecinos son inventados para el juego.
- Los planos están hechos con las posiciones del constructor de Valdara, pero el constructor no lo he visto
  funcionar: si la escena real no coincide, manda la escena.

## 4. Lo que le pido al coordinador

**Para decidir con Josemi** (por orden de cuánto cambian el juego):

1. **Los postes.** El sendero ya no tiene, y 60 textos de 23 archivos los nombran. Dos salidas en
   `TEXTOS_PROPUESTOS.md`, apartado 8. Recomiendo la A: una línea muerta apartada del sendero, cinco frases.
2. **El grisú.** No existe en una mina de plomo. Propongo dejarlo como la mentira descarada que es
   (`VALDARA_EL_PUEBLO.md`, apartado 3).
3. **Nombres antes de grabar voces:** Daniel y Manuel **Arintero**, la mina **La Encontrada**, Fred como **Alfredo
   Cuesta**. Y las edades: Daniel 24 y Sofía 25 (el guion de voces dice 35 y 30), Elena 38 (su ficha y el canon no
   coinciden).
4. **Lo que dice Varela** (`TEXTOS_PROPUESTOS.md`, apartado 1) y los otros tres textos de voz.
5. **El recorte de la demo del 14**: prólogo, jueves y cierre (`MEJORAS_JUGABILIDAD_Y_LORE.md`, apartado 2.1).

**Arreglos baratos que no necesitan decisión** (son de otros hilos; no los he tocado):

- `Cartas/voz_trato.json`: la voz dice «Daniel.» dos veces, contra la conciliación del 4/12. Texto de sustitución en
  `TEXTOS_PROPUESTOS.md`, apartado 5.
- `BosqueGuion.cs`, diario del 3 de noviembre: «Mi primer trabajo» por «Mi primer destino».
- Las 13 banderas sin dueño: hoy no pueden ocurrir cinco muertes, la perdición P3, un disparo del umbral ni el
  círculo del calendario. Es un encargo corto para quien lleve el motor.
- `HILOS.md` tiene tres hilos repetidos con estados distintos y uno (`animo`) con un informe que no existe.
  `tools/simulador_partida/informe_simulador.txt` es del 1/12 y dice que solo se alcanza 1 de 20 finales: regenerarlo.
- Los ocho textos que cambió el hilo del sendero en `BosqueGuion.cs` valen. Dos retoques opcionales en
  `TEXTOS_PROPUESTOS.md`, apartado 8.3.

**Para el hilo del sendero**, si se elige la opción A de los postes: cinco o seis postes sin luz fuera del sendero
(detalle en el apartado 8.1).
