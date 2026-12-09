# Taller de láminas

Las «láminas» son las imágenes pintadas de la interfaz: el mapa a lápiz, la libreta del diario, los papeles, el monitor de
cámaras, el walkie, el reloj, la brújula y las teclas. Sustituyen a los rectángulos dibujados por código. El juego las lee
con `Assets/Scripts/Interfaz/LaminasFog.cs` y, si falta alguna, dibuja lo de antes (nada se rompe por borrar una).

Se generan con Python (numpy + Pillow), sin ningún asset externo:

```bash
python tools/laminas/mapa_monte.py     # el mapa del monte y las marcas a lápiz rojo
python tools/laminas/papeles.py        # libreta abierta y hojas sueltas
python tools/laminas/aparatos.py       # monitor de cámaras («tablet») y walkie
python tools/laminas/hud.py            # reloj, brújula, teclas, billete y hoja arrancada
```

- Salida: `Assets/Resources/UI/laminas/<nombre>.bytes` (PNG crudo; se lee con `LoadImage`, sin pasar por el importador) y
  una vista previa en `docs/capturas/laminas/<nombre>.jpg`.
- Unidad: «px1080», píxeles de una pantalla de 1080 de alto. El juego las escala por `Screen.height / 1080` con filtro
  bilineal.
- `taller.py` es la caja de herramientas: papel (fibras, manchas, cantos tostados), relieve con luz de flexo de arriba a la
  izquierda, sombra en la mesa, lápiz (trazo temblón que se come el grano del papel) y el acabado de «pantalla vieja»
  (48 niveles por canal con tramado).

## El mapa hay que regenerarlo cuando cambie el monte

Los rótulos del mapa van **dibujados dentro de la imagen**. Salen de `BosqueGuion.cs` (constantes `Mapa…`) y el terreno,
de `datos/monte.json`, que es una copia a mano de `MundoBosque.cs` (casa, torre, pista, sendero, postes, claros).
Si alguien mueve la torre, quita los postes, cambia el sendero o cambia un rótulo: actualizar `datos/monte.json`, lanzar
`python tools/laminas/mapa_monte.py` y subir los archivos `mapa_*` que cambien. Las anotaciones a lápiz rojo de Daniel
las sigue escribiendo el juego encima; en `monte.json` (`notas`) solo se reserva su sitio.
