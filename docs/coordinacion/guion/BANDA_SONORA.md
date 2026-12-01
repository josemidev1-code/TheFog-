# THE FOG — Guion maestro · Banda sonora (Suno)

Parte de `docs/coordinacion/GUION_MAESTRO.md`. **Decisión de Josemi (2/12/2026):** la banda sonora se hace con Suno.
Manda `SONIDO_Y_SILENCIO.md`: en el juego no hay música de fondo. La música va en sitios contados o suena **dentro del
mundo** (radio, transistor, tele), donde es una pieza más del terror.

Cada pista se guarda en `Assets/Resources/Audio/Musica/<id>.ogg` (o `.wav`). El juego la usa si existe; si no, sigue
en silencio. Todas las de ambiente: **instrumentales**, con modo *Instrumental* activado en Suno.

## 1. Ambiente (no diegética)

| Id | Dónde suena | Prompt para Suno (Style of Music) |
|---|---|---|
| `musica_menu` (en `Audio/Menu/`) | Menú principal, en bucle | Instrumental, dark ambient, slow and sad. Solo felt piano with long reverb, a few sparse notes, low cello drone underneath, distant tape hiss, subtle detuned music box far away. Melancholic and tense, rural Spain 1980s, foggy night, no drums, no vocals, minimal, lots of silence between phrases, loopable, 60 BPM |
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

## 3. Cómo generarlas

- Generar varias versiones y quedarse con la que tenga más silencios (las de ambiente) o la más creíble como de 1987
  (las de radio).
- Las de ambiente, de 2 a 3 minutos y con el final que enlace con el principio cuando van en bucle.
- Exportar en la mejor calidad, renombrar con el id y dejarlas en `Assets/Resources/Audio/Musica/` (la del menú en
  `Audio/Menu/`).
- Comprobar que la licencia del plan de Suno permite uso comercial (los planes de pago lo permiten; el gratuito no).
