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

## Sonidos del juego (hilo «sonidos reales», 2/12/2026)

Sustituyen a los sintetizados de `Audio/Sint/` y `Audio/Inquietante/` (mismo nombre y ruta; nivelados al pico y al RMS
del sintético). Cortados con `tools/audio/sustituir_sinteticos.py` (medidas de los originales en
`tools/audio/medidas_sinteticos.json`). Todas CC0 (comprobado en la página de cada una); vistas previas HQ de Freesound.

| Grabación (enlace) | Autor | Qué es | Archivos del juego |
|---|---|---|---|
| [Gas Generator](https://freesound.org/people/Robo9418/sounds/840332/) | Robo9418 | generador de gasolina al ralentí | `Sint/generador_bucle` |
| [pull-recoil](https://freesound.org/people/gthall/sounds/222809/) | gthall | tirones del arranque de una cortacésped | `Sint/generador_tiron` |
| [funnel filling jerry-can](https://freesound.org/people/gecop/sounds/522118/) | gecop | gasolina por un embudo a un bidón | `Sint/gasolina` |
| [Old Scots Clock - Ticking](https://freesound.org/people/fauxpress/sounds/42139/) | fauxpress | reloj escocés del XVIII | `Sint/reloj_bucle` (bucle cortado tic a tic) |
| [Light Switch on](https://freesound.org/people/Philip_Berger/sounds/788643/) | Philip_Berger | interruptor de la luz | `Sint/interruptor_clic` |
| [Small Button / Switch Click](https://freesound.org/people/mm4wood/sounds/760624/) | mm4wood | botón de plástico | `Sint/boton_clic` |
| [power cut](https://freesound.org/people/ninjatrappeur/sounds/400194/) | ninjatrappeur | contador eléctrico en un apagón | `Sint/apagon` |
| [Fluorescent lamp start 8](https://freesound.org/people/gilligan_itm/sounds/145120/) | gilligan_itm | fluorescente que arranca | `Sint/luz_enciende` |
| [AM radio interference](https://freesound.org/people/blackgreen33/sounds/843823/) | blackgreen33 | interferencia de onda media | `Sint/emisora_llamada_bucle` |
| [Walkie_Talkie_Static](https://freesound.org/people/crcavol/sounds/154654/) | crcavol | estática de walkie | `Sint/estatica_radio_bucle`, `Sint/walkie_abrir` |
| [static varied soft good for TV white noise](https://freesound.org/people/kyles/sounds/637826/) | kyles | nieve de televisión | `Sint/tele_nieve_bucle` |
| [50Hz electrical mains hum](https://freesound.org/people/chungus43A/sounds/733736/) | chungus43A | zumbido de 50 Hz | `Sint/zumbido_electrico_bucle`, `Sint/tele_zumbido_bucle` |
| [Short Wave Radio Noise 5](https://freesound.org/people/zmobie/sounds/257881/) | zmobie | voz deformada en onda corta | `Sint/voz_radio_bucle`, `Sint/voz_intrusa_bucle` |
| [distant explosions](https://freesound.org/people/Kostrava/sounds/320788/) | Kostrava | explosión lejana | `Sint/explosion_lejana` |
| [paper_rustling_03](https://freesound.org/people/Spaghetto87/sounds/731484/) | Spaghetto87 | papel | `Sint/papel` |
| [Twig Snap](https://freesound.org/people/jamieorpen/sounds/447965/) · [branch breaking forest twig snap](https://freesound.org/people/kyles/sounds/452570/) | jamieorpen · kyles | ramitas | `Sint/rama_1`, `Sint/rama_2` |
| [Knocking on Wood Door (1)](https://freesound.org/people/Flem0527/sounds/629987/) | Flem0527 | nudillos en puerta de madera | `Sint/golpe_puerta`, `Inquietante/Puertas/golpe_doble_2` |
| [Knocking on Wooden Door 6](https://freesound.org/people/Valerie-Vivegnis/sounds/865364/) | Valerie-Vivegnis | llamada oída desde dentro | `Inquietante/Puertas/golpe_doble_1`, `_3` |
| [Cell phone vibrate, on table](https://freesound.org/people/SpliceSound/sounds/369839/) | SpliceSound | aparato vibrando sobre madera | `Sint/tablet_zumbido` |
| [stopwatch beep](https://freesound.org/people/vestibule-door/sounds/668985/) | vestibule-door | dos pitidos de un cronómetro viejo | `Sint/tablet_aviso` |
| [PagerBeeps](https://freesound.org/people/snardin42/sounds/72561/) | snardin42 | pitidos de un busca | `Sint/walkie_pitido`, `Sint/tablet_error` (un 25 % más grave) |
| [quick writing with pencil on paper](https://freesound.org/people/123jorre456/sounds/46630/) | 123jorre456 | lápiz sobre papel | `Sint/mision_nueva`, `Sint/mision_hecha` |
| [room tone laundry room creepy ambient hum](https://freesound.org/people/kyles/sounds/453549/) | kyles | zumbido de un sótano | `Sint/dron_bucle`, `Sint/subsuelo_bucle` (filtrado a 300 Hz) |
| [fire in the cabin woodstove](https://freesound.org/people/Nivatius/sounds/519568/) | Nivatius / NPS | estufa de leña | `Sint/brasas_bucle` (además de `Real/brasas_bucle`) |
| [Water Dripping in Cave](https://freesound.org/people/Sclolex/sounds/177958/) | Sclolex | goteo en una cueva (procesado por el autor) | `Inquietante/Agua/gota_1…6`, `goteo_bucle` |
| [Wind whistle 3](https://freesound.org/people/Sadiquecat/sounds/770282/) | Sadiquecat | viento por la rendija de una puerta | `Inquietante/Aire/niebla_rendija_bucle` (bucle de 3 s) |
| [Creaking in Room 8](https://freesound.org/people/Greg_Surr/sounds/590171/) · [wood creak 1](https://freesound.org/people/sit_walk/sounds/618085/) | Greg_Surr · sit_walk | madera que cruje dentro de una cabaña | `Inquietante/Crujidos/madera_1…6` (4–6, más graves) |
| [Creaking Metal - Slow](https://freesound.org/people/EagleStealthTeam/sounds/172411/) · [Long Metal creaking](https://freesound.org/people/AyaDrevis/sounds/878048/) | EagleStealthTeam · AyaDrevis | metal que cruje (grabaciones ralentizadas por sus autores) | `Inquietante/Crujidos/metal_1…6` |
| [heavy_breathing_1](https://freesound.org/people/ShaneF91/sounds/386573/) | ShaneF91 | respiración agitada | `Inquietante/Cuerpos/respiracion_1…3`, `respiracion_bucle` |
| [woman humming](https://freesound.org/people/coppolaseoul/sounds/712112/) | coppolaseoul | una mujer tarareando bajito | `Inquietante/Cuerpos/tarareo_1…3` |
| [MiningVentilator_ST](https://freesound.org/people/blaukreuz/sounds/440123/) | blaukreuz | sala de ventilación de una mina de cobre | `Inquietante/Maquinas/extractores_bucle` |
| [Footsteps_Mountain_Boots_Gravel](https://freesound.org/people/Nox_Sound/sounds/556002/) | Nox_Sound | botas en grava | `Inquietante/Pasos/grava_pesada_1…6` |
| [Footsteps_Boots_Gritty_Ground_Stones_Leaves](https://freesound.org/people/Nox_Sound/sounds/530384/) | Nox_Sound | botas en piedras y hojas | `Inquietante/Pasos/hojas_pesada_1…6` |
| [Footsteps on concrete](https://freesound.org/people/florianreichelt/sounds/459964/) | florianreichelt | pasos en hormigón | `Inquietante/Pasos/hormigon_pesada_1…6` |
| [Foley_Footsteps_ShedWoodenFloor](https://freesound.org/people/MrFossy/sounds/523273/) | MrFossy | pisotones en el suelo de madera de un cobertizo | `Inquietante/Pasos/madera_pesada_1…6` |
| [Footsteps on Metal Floor](https://freesound.org/people/nate_asdfg/sounds/463811/) | nate_asdfg | pasos en suelo metálico | `Inquietante/Pasos/metal_pesada_1…6` (con variaciones de tono) |
| [Dragging feet B8](https://freesound.org/people/planethank/sounds/537102/) | planethank | pies que se arrastran | `Inquietante/Pasos/arrastre_1…4` |
| [Wind, window rattles, little gusts](https://freesound.org/people/TRP/sounds/616614/) | TRP | rachas que hacen golpear las contraventanas | `Inquietante/Pueblo/persiana_1`, `_2` |
| [Church bell, quarter to, distant](https://freesound.org/people/TRP/sounds/717443/) | TRP | campana lejana | `Inquietante/Pueblo/campana_viento` |
| [Cotton clothes rustling](https://freesound.org/people/khenshom/sounds/481075/) | khenshom | roce de ropa de algodón | `Inquietante/Ropa/roce_1…8` |
| [Thick_Foamy_Wet_Cloth_Movement](https://freesound.org/people/gokalp_gonen/sounds/640594/) | gokalp_gonen | tela mojada | `Inquietante/Ropa/ropa_humeda_1…6` |

**Siguen sintetizados:** `Sint/sintonia_informativo` (es una sintonía, música, no un efecto) y `Sint/voz_tele_bucle`
(no hay CC0 de una tele hablando en español que no se entienda; queda pendiente).

## Música de tensión y ambiente (hilo «música 2», 9/12/2026)

Josemi (9/12/2026): «quiero que te encargues de añadir música así de tensión, de terror y ambiental al juego, como en
un juego de terror, para generar tensión y drama». Mientras no lleguen las cinco pistas de Suno
(`docs/coordinacion/guion/BANDA_SONORA.md`), el juego suena con estas: **todas CC0** (la licencia está comprobada en la
página de cada una: enlaza a `creativecommons.org/publicdomain/zero/1.0`), es decir, **uso comercial permitido y sin
obligación de nombrar al autor**. Formato de origen: la escucha previa en alta calidad de Freesound (OGG; sin cuenta no
se bajan los originales). Las prepara `tools/musica/preparar_musica.py` (enlace directo de cada una en su tabla
`FUENTES`; estéreo, 44,1 kHz, paso alto, bucle con fundido cruzado o fundidos, nivel medio fijo y limitador) y quedan
en `Assets/Resources/Audio/Musica/` como OGG Vorbis.

Aquí hay música hecha con sintetizador o con efectos (no es la norma de «solo grabaciones reales», que es para los
efectos de sonido): se ha preferido lo tocado o grabado de verdad (pianos, platillos, violonchelo, violines, un
corazón) y se ha descartado lo generado con IA, lo que citaba canciones conocidas y lo que no era CC0.

| Archivo del juego | Grabación (enlace) | Autor | Licencia | Trozo y tratamiento |
|---|---|---|---|---|
| `juego_dia` | [Piano Morte 1](https://freesound.org/people/be-steele/sounds/322976/) — piano preparado y desafinado | be-steele | CC0 | de ~52 s a ~222 s (cortado en los dos silencios más cercanos), bucle con cruce de 6 s |
| `juego_noche` | [horror_background_atmosphere](https://freesound.org/people/Trebblofang/sounds/178607/) — coro y música de cámara granulados | Trebblofang | CC0 | 12–200 s, graves rebajados 6 dB, bucle con cruce de 8 s |
| `juego_peligro` | [extremely terrifying drone](https://freesound.org/people/burning-mir/sounds/524852/) | burning-mir | CC0 | 0,5–88 s, graves rebajados 5 dB, nivelado, bucle con cruce de 8 s |
| `final_bueno` | [Touching Piano Improvisation](https://freesound.org/people/unfa/sounds/342647/) — piano vertical de cien años | unfa | CC0 | de 0 a ~137 s (hasta el silencio que hay tras el pasaje fuerte), fundido final de 7 s |
| `final_malo` | [Dark Sad Mood Orchestra Strings Piano Choir…](https://freesound.org/people/szegvari/sounds/610532/) y [Abadoned Cave Strings Sad Mood…](https://freesound.org/people/szegvari/sounds/592545/) | szegvari | CC0 | 0–71 s de la primera encadenados (cruce de 7 s) con 0–95 s de la segunda; fundido final de 10 s |
| `capa_pulso` | [Heartbeat](https://freesound.org/people/BugInTheSYS/sounds/108247/) — un corazón grabado con micrófono dinámico | BugInTheSYS | CC0 | 24 latidos justos (28,5 s) en bucle; saturado para que se oiga en altavoces pequeños |
| `capa_filo` | [Risset Horror](https://freesound.org/people/MrFossy/sounds/347865/) — tono de Risset con granulador y eco | MrFossy | CC0 | 2–58 s, sin nada por debajo de 180 Hz, bucle con cruce de 5 s |
| `zona_cabana` | [Dark_Ambient](https://freesound.org/people/Aleks41/sounds/470643/) | Aleks41 | CC0 | 40–152 s, graves rebajados 8 dB, bucle con cruce de 8 s |
| `zona_bosque` | [Suspense Creepy Ominous Ambience](https://freesound.org/people/RaspberryTickle/sounds/214161/) | RaspberryTickle | CC0 | 18–142 s, bucle con cruce de 8 s |
| `zona_torre` | [Resonant Metallic Drone](https://freesound.org/people/be-steele/sounds/322979/) | be-steele | CC0 | 10–134 s, bucle con cruce de 8 s |
| `zona_pueblo` | [Dark Ambience - Abandoned Fields](https://freesound.org/people/Dredile/sounds/164272/) | Dredile | CC0 | 5–101 s, paso alto a 75 Hz y graves rebajados 15 dB (era casi todo subgrave), bucle con cruce de 8 s |
| `zona_mina` | [Dark Ghostly Mine Fatory Atmo Atmosphere](https://freesound.org/people/szegvari/sounds/593511/) | szegvari | CC0 | 4–128 s, nivelado, bucle con cruce de 8 s |
| `acento_grave_1` | [Dark Piano Tension](https://freesound.org/people/Werra/sounds/231562/) — golpe en las teclas graves de un piano (el autor lo subió al revés) | Werra | CC0 | vuelto del derecho, 10 s, fundido final de 5 s |
| `acento_grave_2` | [Upright Piano [B] Dark Low Random](https://freesound.org/people/RutgerMuller/sounds/190500/) | RutgerMuller | CC0 | 0–9 s (dos notas graves y su cola) |
| `acento_frio_1` | [Asoada eerie movement creaking waterphone](https://freesound.org/people/CawawaC/sounds/378249/) | CawawaC | CC0 | 0–9,5 s |
| `acento_frio_2` | [BowedCymbal_1](https://freesound.org/people/ceich93/sounds/333064/) — platillo frotado con arco | ceich93 | CC0 | 0–11 s |
| `acento_resaca_1` | [Cymbal Swell 3](https://freesound.org/people/rubberduckie/sounds/219836/) — platillo con mazas blandas | rubberduckie | CC0 | 2,5–9,6 s al 60 % de velocidad, paso bajo a 2,5 kHz |
| `acento_resaca_2` | [Cymbal Swish Short](https://freesound.org/people/markgia/sounds/39664/) | markgia | CC0 | 0,3–8,3 s al 66 % de velocidad, ataque fundido |
| `acento_cuerda_1` | [Celliliililililili](https://freesound.org/people/DeVern/sounds/405612/) — trémolo de violonchelo | DeVern | CC0 | 0–7,6 s |
| `acento_cuerda_2` | [Wailing Violins](https://freesound.org/people/Gammelsmurfen778/sounds/519083/) | Gammelsmurfen778 | CC0 | 1–9,6 s, entrada de 1 s |

**Descartadas, por si alguien vuelve a buscarlas:** «Horror Atmosphere» de Juhani Junkala en OpenGameArt (CC0, pero da
un golpe muy fuerte cada diez segundos: un susto de volumen, justo lo que CALIDAD.md prohíbe); Freesound 735080, 855560
y 854874 (hechas con IA generativa); 274379 y 546072 (cajas de música con melodías ajenas); 408141 (el autor pide que
solo se use en obras «limpias»); 369017 (derivada del sonido de otro usuario).
