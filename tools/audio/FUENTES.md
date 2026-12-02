# Grabaciones reales (CC0) — de dónde sale cada sonido

Josemi (2/12/2026): «no me gustan los sonidos generados, quiero cosas realistas». Autorizó descargar grabaciones
**solo con licencia CC0** (dominio público: uso comercial, sin atribución obligatoria). Se bajaron las vistas previas de
alta calidad de Freesound (OGG ~192 kbps; sin cuenta no se pueden bajar los originales) y se recortaron con
`tools/audio/cortar_grabaciones.py` (mono, 44,1 kHz, paso alto a 40 Hz, fundidos y bucles con fundido cruzado).

| Archivo del juego | Grabación | Autor | Licencia | Trozo |
|---|---|---|---|---|
| `Audio/Menu/Ordenador/tecla_1…3` | [buckling spring keyboard typing](https://freesound.org/people/nakkivene66/sounds/551404/) — IBM Model F de 1981 | nakkivene66 | CC0 | pulsaciones sueltas a 2,10 s, 5,53 s y 7,72 s (bajada y subida) |
| `Audio/Menu/Ordenador/tecla_4…6` | [IBM Model F keyboard typing](https://freesound.org/people/Fractal_/sounds/500430/) — Model F XT de principios de los 80 | Fractal_ | CC0 | 9,01 s, 10,74 s y 6,10 s |
| `Audio/Menu/Ordenador/enter_1`, `enter_3` | nakkivene66 / 551404 (la pulsación más pesada, 3,72 s; la 3, un 3,5 % más grave) | nakkivene66 | CC0 | 3,72 s |
| `Audio/Menu/Ordenador/enter_2` | Fractal_ / 500430 (golpe aislado final) | Fractal_ | CC0 | 14,30 s |
| `Audio/Menu/Ordenador/raton_clic_1…4` | [Computer mouse clicks](https://freesound.org/people/khenshom/sounds/530191/) (Zoom H5, muy cerca) | khenshom | CC0 | pulsar y soltar a 0,35 s, 1,41 s, 5,99 s y 11,25 s |
| `Audio/Menu/Ordenador/raton_rodar_bucle` | [Computer Mouse Clicks + Movement](https://freesound.org/people/ExplosiveTamale/sounds/540288/) (ratón sobre alfombrilla) | ExplosiveTamale | CC0 | 2 s sin clics, en bucle |
| `Audio/Menu/Ordenador/crt_encendido`, `crt_bucle` | [Computer CRT monitor turn on/off/degauss](https://freesound.org/people/Sanderboah/sounds/838728/) | Sanderboah | CC0 | encendido 1,4–4,4 s; zumbido 13,0–16,2 s en bucle |
| `Audio/Menu/Ordenador/disquetera` | [reading_floppy_disc_2](https://freesound.org/people/KRAFTWERK2K1/sounds/39700/) | KRAFTWERK2K1 | CC0 | 0–2,4 s |
| `Audio/Real/brasas_bucle` (la estufa de la cabaña) | [fire in the cabin woodstove](https://freesound.org/people/Nivatius/sounds/519568/) — fonoteca del Parque Nacional de Yellowstone (dominio público) | Nivatius / NPS | CC0 | 25 s en bucle, comprimido para que el fondo se oiga y los chasquidos no revienten |

Descartadas: la de dav0r (382312) es sintética; las de BudgetPixel son generadas por IA (CC BY).
Si algún día hay cuenta de Freesound, conviene bajar los originales (WAV) de estas mismas y repetir los cortes.
