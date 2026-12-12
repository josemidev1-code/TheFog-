# Hilo «sonidos reales» (2/12/2026)

**Encargo (Josemi):** todos los efectos de sonido del juego, grabaciones reales CC0 como las del menú; nada generado.
Norma 10 de `CLAUDE.md` (va en este commit).

## Qué se ha hecho
- **108 de los 110 sonidos generados** de `Assets/Resources/Audio/Sint/` (30 de 32) y `Assets/Resources/Audio/Inquietante/`
  (los 82) son ahora trozos de grabaciones reales CC0 de Freesound. Mismo nombre y misma ruta: el código no cambia.
  Procedencia de cada uno en `tools/audio/FUENTES.md`.
- Cada archivo se ha nivelado al del sintético al que sustituye (los bucles por RMS; los golpes a medio camino entre el
  pico y el RMS del original, con un limitador a −1 dBFS), así que la mezcla de `BosqueSonido` y `SonidoAmbiente` vale
  igual. Los bucles llevan fundido cruzado; el reloj está cortado tic a tic para que el bucle no se note.
- Script: `tools/audio/sustituir_sinteticos.py` (+ `medidas_sinteticos.json`, las medidas de los originales).
- **No se tocan:** `Audio/Real/`, `Audio/Pasos/`, `Audio/Puertas/`, `Audio/Ambiente/` (grabaciones descargadas, no
  generadas), `Audio/Menu/` (ya hecho) ni la música.
- **Siguen sintetizados (2):** `Sint/sintonia_informativo` (música) y `Sint/voz_tele_bucle` (falta una CC0 adecuada).

## Ojo
- `tools/prepara_audio.py`, `prepara_audio_inquietante.py` y `prepara_audio_tablet.py` **vuelven a escribir los
  sintéticos** encima si alguien los ejecuta. No hay que ejecutarlos (norma 10).
- Son vistas previas de Freesound (OGG ~192 kbps) pasadas a WAV: con cuenta, se pueden repetir los cortes con los
  originales.

## Cómo probarlo en Unity
1. Abrir el proyecto (los WAV nuevos se importan solos) y la escena `Bosque`; Play.
2. Cabaña: estufa, reloj, interruptor, papel del diario, tablet (vibración y pitidos), lápiz al anotar misión.
3. Fuera: generador (tirón y motor), gasolina del bidón, ramas, pasos pesados, viento por la rendija, crujidos.
4. Noche: golpes en la puerta, respiración y tarareo lejanos, radio (estática, voz deformada), apagón.

## Lo que no se ha podido comprobar
Nada se ha escuchado en Unity (desde aquí no se oye). Revisado solo con medidas y gráficas de onda. Escuchar sobre todo
`Inquietante/Cuerpos/tarareo_*` (la grabación es muy baja), `Sint/voz_*` y los crujidos de metal.
