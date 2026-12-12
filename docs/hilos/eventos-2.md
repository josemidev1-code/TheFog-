# Hilo eventos-2 (2/12/2026)

Encargo de Josemi: «eventos para el early, el mid y el end game, muchísimos y de gran calidad». Diseño en
`docs/coordinacion/guion/EVENTOS_3.md` (generado por `tools/eventos/eventos3.py`), con el arco en tres tramos, las cadenas y lo
que depende de propuestas sin aprobar.

- **131 cartas nuevas** (`e_*` early, `m_*` mid, `f_*` end) más familias del viaje en `Cabana/cabana.json`. Ritmo del motor sin
  tocar; contrato sin tocar; ninguna carta de infectados antes de la explosión.
- Josemi paró el hilo antes de que escribiera el informe y midiera la variedad; el coordinador recogió el trabajo y lo validó:
  simulador con 10.000 semillas (285 cartas, 0 errores de datos, guardar/cargar 200/200 idénticas) y los comprobadores de
  cabaña, menú, vistas, infectados y Valdara: TODO BIEN.
- **Pendiente:** el coordinador tiene que revisar el texto de cada carta contra CALIDAD.md, y hay que medir la variedad por
  tramo. Nada probado en Unity.

## 3/12/2026 · Revisión de calidad (coordinador)

Leídas las 131 cartas e_/m_/f_ y comprobadas con un análisis automático contra `CALIDAD.md`:

- **Textos:** a buen nivel; no he reescrito ninguno. Opciones cortas (solo una pasaba de 8 palabras) y mezcla de tipos
  de decisión correcta (56 silenciosas, 18 de confianza, 17 de identidad, 15 de recursos, 15 cotidianas, 10 dilemas).
- **El fallo:** 157 banderas de 113 cartas se encendían y nadie las leía nunca: decisiones sin eco, contra la regla
  «toda decisión tiene un eco más adelante». En las cartas anteriores pasaba lo mismo: 100 banderas en 75 cartas.
- **Arreglo:** ecos en la ventana (`tools/ventana/mundo_ventana.py`, lista `ECOS`, 251 líneas). Cuando fuera no pasa nada
  nuevo, con probabilidad 0,45 Daniel recuerda una decisión suya, con su detalle concreto («Le dije al sargento que vivía
  solo. Miró la ventana antes de apuntarlo.»). Cada eco sale una vez por partida. Quedan sin eco a propósito las cuatro
  banderas del parte final (no hay «más adelante») y tres que solo marcan «[Seguir]».
- **Coherencia:** `m_tar_tablas` y `f_mad_grieta` tapian la ventana del cuartel. Ahora, con la ventana tapiada, por ella
  solo se ven tablas (20 líneas propias y la capa `ventana_tablas`) y, tapiada a medias, solo la franja alta (lomas,
  torre, lo alto del poste y del árbol; capa `ventana_tablas_media`). Los prompts de las dos capas están en el documento
  de prompts (132 y 133).
