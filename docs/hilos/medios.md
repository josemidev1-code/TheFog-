# Hilo medios: vídeo de la tele, voces y modelos 3D (9/12/2026)

Encargo de Josemi: preparar lo necesario para generar el vídeo de la tele con Higgsfield y las voces con ElevenLabs
(los genera él: no tenemos acceso a esas herramientas), y la lista de modelos 3D que faltan.

## 1. Qué he hecho

- `docs/medios/VIDEO_TELE_HIGGSFIELD.md`: plan de 11 tomas del informativo del prólogo cuadrado con los tiempos del
  código, foto de referencia del locutor, prompts de cada toma, bloque de estilo VHS 1987 y prompt negativo, cómo hacer
  el lipsync, y los prompts de las 12 imágenes fijas de la tele de cada día (`tele.json`).
- `tools/medios/montar_informativo.sh`: junta tomas, frases y sintonía en `noticia_valdara.mp4` (4:3, 320 × 240,
  aspecto de VHS, H.264 + AAC, 65,1 s), cada frase en su tramo; avisa si una toma se queda corta o una frase no cabe.
- `docs/medios/VOCES_ELEVENLABS.md`: voces (descripción para Voice Design) y guiones por archivo para el locutor
  (prólogo y telediarios de cada mañana), la voz de Vértice, el abuelo (4 cintas y la radio), Sofía, Daniel y el
  parte de radio; ajustes, licencia y filtros de emisora, tele y cinta. Todo el texto sale del guion y del código.
- `docs/medios/MODELOS_QUE_FALTAN.md`: lista única de modelos (antes en seis documentos), por prioridad, con la vía
  para cada uno y cinco fuentes gratuitas con su licencia comprobada.
- `Assets/StreamingAssets/Video/LEEME.txt`: las frases 5–7 y un tiempo estaban desfasados respecto a
  `BosqueGuion.Noticia` (hablaban de temblores; el código dice explosión). Corregido.

## 2. Archivos tocados

`docs/medios/` (3 nuevos), `tools/medios/montar_informativo.sh` (nuevo), `Assets/StreamingAssets/Video/LEEME.txt`,
este informe. Ningún `.cs`, `.json` del juego ni `.unity`.

## 3. Comprobado y sin comprobar

- **Guion de montaje: probado** fuera de Unity con tomas y frases sintéticas (ffmpeg 6): sale un MP4 de 65,1 s,
  320 × 240, y las frases empiezan en 3,60 · 8,95 · 15,80 · 22,15 · 29,00 · 35,85 · 42,20 · 49,05 · 54,90 ·
  60,75 s, que son los tramos que calcula `BosqueJuegoFases.cs`.
- **No probado:** ningún prompt en Higgsfield ni ninguna voz en ElevenLabs (no hay acceso), y el vídeo no se ha visto
  dentro de Unity. Las licencias de Retro Furniture, PS1 Kitchen y los packs de pago se han leído en su página, no en
  el archivo descargado.

## 4. Cómo probarlo en Unity

1. Generar las 11 tomas y las 10 frases del locutor siguiendo `VIDEO_TELE_HIGGSFIELD.md`.
2. `bash tools/medios/montar_informativo.sh <carpeta> noticia_valdara.mp4` y copiar el resultado a
   `Assets/StreamingAssets/Video/`.
3. Abrir `Bosque.unity`, Play, llegar al informativo de la noche del miércoles y mirar la tele (E).
4. Comprobar: el vídeo arranca, los subtítulos coinciden con la voz, el pensamiento de Daniel sale tras la frase de
   la mina, y a los 65 s entra la nieve de «Despedida y cierre». `THE FOG → Bosque → 3` dice si encuentra el vídeo.
5. Para el ejecutable con IL2CPP: añadir `Assets/link.xml` que conserve `UnityEngine.VideoModule` (ver `LEEME.txt`).

## 5. Para el coordinador

- **Faltan textos** que el guion no escribe y no he inventado: lo que dice Varela en la tele el viernes, el hombre del
  tiempo del viernes, la señorita de la nube del jueves, y la frase del abuelo «de usted» por la emisora en la muerte
  `voz_abuelo`.
- **Choque de canon:** `voz_trato` (matiz `hablo_con_voz`) hace que la voz diga «Daniel.»; la conciliación del 4/12 dice
  que la voz no dice su nombre. En el guion de voces solo se graba la segunda frase.
- **Propuesta sin aprobar:** que la película de la Segunda muestre a la misma mujer un paso más cerca cada noche.
- **Integraciones pendientes** (otro hilo, con Unity): reproducir los WAV de `Audio/Voces/` en `voz_canal5`,
  `voz_trato`, `furgo_radio_sola`, `alu_voz_abuelo`, la casete de Sofía, la cinta del abuelo del final y la vista de
  la tele. Hoy todas usan voces sin palabras.
- **Decisión de Josemi (9/12/2026):** solo voces del mundo (tele, radio, emisora, cintas y casete). Los diálogos con
  Fred, Salcedo y el relevo siguen en texto sobre imagen 2D.
