# THE FOG — Guion maestro · Banda sonora (Suno)

Parte de `docs/coordinacion/GUION_MAESTRO.md`. **Decisión de Josemi (2/12/2026):** la banda sonora se hace con Suno.
**Y (2/12/2026): hay música mientras se juega**, al nivel de *No, I'm Not a Human* o mejor, que transmita la situación
exacta del juego. Es **adaptativa** (apartado 4): cambia con la hora, el día, la niebla, el ánimo y el peligro, entra y
sale, y se calla antes de los sustos para que el silencio siga siendo el arma (`SONIDO_Y_SILENCIO.md`).

Cada pista se guarda en `Assets/Resources/Audio/Musica/<id>.ogg` (o `.wav`). El juego la usa si existe; si no, sigue
en silencio. Todas las de ambiente: **instrumentales**, con modo *Instrumental* activado en Suno.

## 1. Ambiente (no diegética)

| Id | Dónde suena | Prompt para Suno (Style of Music) |
|---|---|---|
| `musica_menu` (en `Audio/Menu/`) | Menú principal, en bucle. Una nana estropeada sobre algo que respira: tristeza, tensión y mal cuerpo, nunca alivio | Dark ambient horror, unsettling lullaby. A slow detuned music box melody in a minor key, warped like an old worn cassette, notes slightly out of tune and dragging. Underneath, a deep sub-bass drone that slowly swells and fades like heavy breathing every few seconds. Distant shortwave radio static with an unintelligible faint voice far away. Sparse prepared piano notes, a dissonant string cluster that creeps in and disappears. Tape hiss, vinyl crackle, cold reverb. Dread, tension and grief. Minimal, lots of silence, no resolution, never builds to a climax, loopable, 50 BPM. *Exclude:* drums, percussion, vocals, singing, epic, trailer, orchestral hit, upbeat, major key, new age, uplifting |
| `cierre_demo` | Cierre de la demo, la tarjeta y la voz de Varela | Instrumental, cinematic and restrained. Low strings slowly rising, a single repeated piano note, a distant church bell muffled by fog, ends unresolved on a dissonant chord, no drums, no vocals, 2 minutes |
| `final_aire` | Desenlace A, «Aire limpio» | Instrumental, quiet hope after tragedy. Acoustic guitar fingerpicking in a minor key turning major at the end, soft strings, morning birds very far away, no drums, no vocals, intimate |
| `final_cerrado` | Desenlace B, «Pueblo cerrado» | Instrumental, cold and bureaucratic dread. Synthesizer pad from the 1980s, slow pulsing bass, typewriter-like ticking, sterile and oppressive, no vocals |
| `final_se_van` | Desenlace C, «Los que se van» | Instrumental, walking through mountains at dawn. Solo bandurria or Spanish guitar, low accordion drone, sad folk from northern Spain, slow, no drums, no vocals |
| `final_turno` | Desenlace D, «Turno de noche» | Instrumental, lonely night watch. Warm analog synth drone, radio static, a lone trumpet far away with heavy reverb, very slow, endless, no drums, no vocals |
| `final_ceniza` | Desenlace E, «Ceniza» | Instrumental, aftermath of fire. Low choir hum without words, deep cello, crackling fire texture, mournful and heavy, no drums |
| `creditos` | Créditos | Instrumental, nostalgic and sad. Piano and string quartet, the main menu melody played fuller and slower, gentle ending, no drums, no vocals |

Las de perdición (transformación, asesinato) **no llevan música**: silencio. La del umbral tampoco: solo la radio.

## 2. Dentro del mundo (diegética)

Suenan por un aparato: radio de la furgoneta, transistor del bar, radiocasete de la cabaña, la tele. El juego las pasa
por un filtro de altavoz pequeño. Canciones **inventadas**, con letra en español, estilo de 1987, sin imitar a ningún
artista real.

| Id | Dónde suena | Prompt para Suno |
|---|---|---|
| `radio_cancion_1` | Radio de la furgoneta, el jueves por la mañana | Spanish pop ballad 1987, male singer, synthesizer and electric piano, romantic and slightly melancholic, lyrics in Spanish about a long road and someone waiting at home, lo-fi AM radio sound |
| `radio_cancion_2` | Transistor del bar, el jueves | Spanish rumba pop 1980s, female singer, Spanish guitar and handclaps, cheerful but nostalgic, lyrics in Spanish about summer festivals in a village, AM radio sound |
| `radio_cancion_3` | Radio, el viernes; se corta a mitad con estática | Spanish soft rock 1987, male singer, slow tempo, lyrics in Spanish about fog in the valley and lights that go out, AM radio sound, melancholic |
| `radio_copla` | Radiocasete del abuelo, en su casa (sábado) | Old Spanish copla, female singer, orchestra, dramatic and sad, lyrics in Spanish about a miner who never came back, scratchy old recording |
| `tele_pelicula` | La película antigua de la Segunda, cada noche | Instrumental, 1950s black and white film score, lush orchestra, romantic and slightly sinister, mono old film sound |
| `tele_dibujos` | Dibujos animados de la tarde | Instrumental, cheerful 1980s cartoon theme, xylophone and brass, bouncy, cheap TV sound |
| `tele_concurso` | Concurso de preguntas | Instrumental, 1980s TV game show jingle, synth brass fanfare, short and bright |
| `tele_himno` | Fin de la emisión | Instrumental, solemn orchestral anthem, slow and formal, short, old TV broadcast sound. Original melody, not a real national anthem |

**El truco de terror:** a partir del viernes, la radio a veces pone la misma canción alegre que sonaba el jueves, pero
el juego la reproduce más lenta y con la estática comiéndose la voz. No hace falta otra pista.

## 4. Música de juego adaptativa

**Idea.** Cada momento del día tiene su tema, y cada tema tiene **capas** (stems) que el juego sube o baja: una base
casi quieta, una capa de melodía y una capa de tensión. Así la misma música suena distinta el jueves que el sábado.

**Reglas**
1. **Siempre, muy de fondo** (cambio de Josemi, 2/12/2026: el silencio es para los efectos, no para la música). Volumen
   muy bajo y suave, casi por debajo de lo consciente, para que no tape los pasos, la estufa ni el bosque.
2. **Antes del susto, casi desaparece.** Cuando el director de silencio pide el hueco, la música baja a casi nada en
   1–2 s y vuelve despacio. El silencio real lo ponen los efectos.
3. **Nunca encima de la radio, la tele ni una conversación.** Baja a casi nada en los diálogos y desaparece si suena
   algo dentro del mundo.
4. **Se degrada con los días.** El jueves la capa de melodía está entera; el viernes faltan notas y aparece la de
   tensión; el sábado la melodía se desafina y la tensión manda. Con niebla 3 o más, solo la base.
5. **El ánimo de Daniel** suaviza o vacía la melodía (ánimo bajo: menos notas, más eco).

**Los temas.** Todos instrumentales, sin batería, mismo tono menor y mismo pulso (**60 BPM, re menor**), para que las capas
encajen entre sí. En Suno, generar el tema completo y luego, con la opción de separar pistas (*stems*), sacar las capas;
si no se puede, generar cada capa con el mismo prompt cambiando solo lo que sí lleva.

| Id | Momento | Prompt para Suno |
|---|---|---|
| `juego_manana` | Mañana en la cabaña | Instrumental, quiet morning in a log cabin, cold light, felt piano with soft reverb, warm low strings, faint tape hiss, melancholic but calm, sparse notes, D minor, 60 BPM, no drums, no vocals |
| `juego_pueblo` | Valdara de día | Instrumental, empty Spanish village in fog, muted classical guitar playing a slow minor melody, distant accordion drone, subtle wind texture, uneasy and sad, D minor, 60 BPM, no drums, no vocals |
| `juego_tarde` | Tarde, cuando se va la luz | Instrumental, dusk falling, slow cello melody, low organ drone, distant church bell muffled, growing unease, D minor, 60 BPM, no drums, no vocals |
| `juego_noche` | Noche encerrado en la cabaña | Instrumental, night watch alone, deep analog synth drone, very sparse prepared piano notes, radio static far away, oppressive silence between notes, D minor, 60 BPM, no drums, no vocals |
| `juego_puerta` | Alguien llama a la puerta | Instrumental, tension before a decision, low string tremolo, heartbeat-like soft low pulse, a single high violin note held, no melody, D minor, 60 BPM, no drums, no vocals |
| `juego_caza` | Un cazador cerca (fuera, de noche) | Instrumental, dread and pursuit, dissonant low strings, scraping metallic textures, irregular breathing-like pulses, no melody, D minor, 60 BPM, no drums, no vocals |
| `juego_madrugada` | Madrugada, lo que ha pasado | Instrumental, aftermath at dawn, solo piano, slow and broken, long silences, a cello answering far away, grief, D minor, 60 BPM, no drums, no vocals |
| `juego_abuelo` | Casa del abuelo | Instrumental, memories in an abandoned house, detuned music box, soft piano, dust and old tape, nostalgic and wrong, D minor, 60 BPM, no drums, no vocals |

**Capas de cada tema** (nombres de archivo): `<id>_base`, `<id>_melodia`, `<id>_tension`. Si solo hay el tema completo,
`<id>` sin sufijo, y el juego lo trata como una sola capa.

## 5. Cómo generarlas

- Generar varias versiones y quedarse con la que tenga más silencios (las de ambiente) o la más creíble como de 1987
  (las de radio).
- Las de ambiente, de 2 a 3 minutos y con el final que enlace con el principio cuando van en bucle.
- Exportar en la mejor calidad, renombrar con el id y dejarlas en `Assets/Resources/Audio/Musica/` (la del menú en
  `Audio/Menu/`).
- Comprobar que la licencia del plan de Suno permite uso comercial (los planes de pago lo permiten; el gratuito no).
