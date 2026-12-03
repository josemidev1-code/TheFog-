# THE FOG — Guion maestro · Banda sonora (Suno)

Parte de `docs/coordinacion/GUION_MAESTRO.md`. **Decisión de Josemi (2/12/2026):** la banda sonora se hace con Suno.
**Y (2/12/2026): hay música mientras se juega**, al nivel de *No, I'm Not a Human* o mejor, que transmita la situación
exacta del juego. Es **adaptativa** (apartado 4): cambia con la hora, el día, la niebla, el ánimo y el peligro, suena
siempre muy de fondo y casi desaparece antes de los sustos; el silencio lo ponen los efectos (`SONIDO_Y_SILENCIO.md`).

**Y (2/12/2026): solo hay cinco descargas de Suno**, además de la del menú (ya hecha): **tres pistas de juego**
(`juego_dia`, `juego_noche`, `juego_peligro`) y **dos de finales** (`final_bueno`, `final_malo`). Están en el apartado 4
con sus prompts. Las canciones de radio y tele (apartado 2)
quedan como idea por si algún día hay más descargas: el juego las tiene preparadas, pero no cuenta con ellas.

Cada pista se guarda en `Assets/Resources/Audio/Musica/<id>.ogg` (o `.wav`). El juego la usa si existe; si no, sigue
en silencio. Todas las de ambiente: **instrumentales**, con modo *Instrumental* activado en Suno.

## 1. Ambiente (no diegética)

| Id | Dónde suena | Prompt para Suno (Style of Music) |
|---|---|---|
| `musica_menu` (en `Audio/Menu/`) | Menú principal, en bucle. Una nana estropeada sobre algo que respira: tristeza, tensión y mal cuerpo, nunca alivio | Dark ambient horror, unsettling lullaby. A slow detuned music box melody in a minor key, warped like an old worn cassette, notes slightly out of tune and dragging. Underneath, a deep sub-bass drone that slowly swells and fades like heavy breathing every few seconds. Distant shortwave radio static with an unintelligible faint voice far away. Sparse prepared piano notes, a dissonant string cluster that creeps in and disappears. Tape hiss, vinyl crackle, cold reverb. Dread, tension and grief. Minimal, lots of silence, no resolution, never builds to a climax, loopable, 50 BPM. *Exclude:* drums, percussion, vocals, singing, epic, trailer, orchestral hit, upbeat, major key, new age, uplifting |

El cierre de la demo y los créditos usan `musica_menu` (si algún día hay `cierre_demo` o `creditos`, el juego los coge
antes). Los finales, `final_bueno` y `final_malo` (apartado 4); cuál lleva cada desenlace está en los datos
(`Assets/Resources/Finales/finales.json → musica`): A «Aire limpio» y C «Los que se van», el bueno; B «Pueblo cerrado»,
D «Turno de noche» y E «Ceniza», el malo.

Las de perdición (transformación, asesinato) **no llevan música**: silencio. La del umbral tampoco: solo la radio.

## 2. Dentro del mundo (diegética)

**Sin descargas para ellas (2/12/2026):** el juego las tiene preparadas y suenan solas si algún día aparecen los
archivos; mientras, cada aparato calla. No se cuenta con ellas.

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

## 4. Las cinco pistas: música de juego adaptativa y finales

**Idea** (decisión de Josemi, 2/12/2026: cinco descargas). Tres pistas de juego, **cada una un solo archivo** (sin capas
ni *stems*), y el juego las adapta con lo que tiene: volumen, filtro, tono y fundidos cruzados entre las tres.

| Pista | Cuándo suena |
|---|---|
| `juego_dia` | Mañana en la cabaña, Valdara de día y casa del abuelo |
| `juego_noche` | Tarde, noche encerrado y madrugada (y el prólogo) |
| `juego_peligro` | Alguien llama a la puerta, un cazador cerca |
| `final_bueno` | Desenlaces buenos: A «Aire limpio», C «Los que se van» |
| `final_malo` | Desenlaces malos: B «Pueblo cerrado», E «Ceniza», y D «Turno de noche» |

Las perdiciones no llevan música. El cierre de la demo y los créditos usan `musica_menu`.

**Reglas de la música de juego**
1. **Siempre, muy de fondo** (el silencio es para los efectos, no para la música). Volumen muy bajo, casi por debajo de
   lo consciente (unos −27 dB respecto a los efectos), con un paso bajo suave para que no tape los pasos, la estufa ni
   el bosque.
2. **Antes del susto, casi desaparece.** Cuando el director de silencio pide el hueco, la música baja a casi nada en
   1–2 s y vuelve despacio. El silencio real lo ponen los efectos. **Los efectos suenan igual** aunque haya música: como
   mucho, la música baja 3 dB medio segundo para dejar oír uno cercano.
3. **Nunca encima de la radio, la tele ni una conversación.** Baja a casi nada en los diálogos y desaparece si suena
   algo dentro del mundo.
4. **Se degrada con los días.** El jueves suena entera y afinada; el viernes se hunde a ratos, como si le faltaran
   notas; el sábado, además, el tono se vuelve ligeramente inestable y se apaga (filtro). Con niebla 3 o más, el filtro
   se cierra: queda lo grave, como oída a través de la niebla.
5. **El ánimo de Daniel**: con el ánimo bajo, más apagada (filtro), más baja, con más eco y más vacíos.
6. **El peligro** sube algo más que las otras y no se apaga con la niebla ni se hunde a ratos.
7. **Cambios** entre las tres con fundido cruzado de dos compases, al compás.

**Para que los fundidos casen**, las tres de juego van en la **misma tonalidad y el mismo pulso: re menor, 60 BPM**.
Todas instrumentales (modo *Instrumental* activado en Suno), sin batería. Las de juego, de 2 a 3 minutos y que el final
enlace con el principio (van en bucle). En Suno: el texto de la columna «Style of Music» en el campo de estilo, y la
lista de *Exclude* en «Exclude styles».

| Id | Prompt para Suno (Style of Music) | Exclude styles |
|---|---|---|
| `juego_dia` | Instrumental horror ambient, daylight that feels wrong. A detuned upright piano playing a slow minor phrase where one note is always out of tune and lands a little late, a warped music box fragment that stops mid-phrase, a low drone with two close frequencies beating against each other, reversed piano swells sucking in before each note, faint metallic creaks and distant wind, tape wobble and hiss. Calm on the surface, deeply uncomfortable underneath, like being watched from the trees in broad daylight. Sparse, long silences, no resolution, loopable, D minor, 60 BPM | drums, percussion, vocals, singing, epic, uplifting, major key, happy, warm, new age, cinematic swell |
| `juego_noche` | Instrumental dark ambient horror, alone at night with something circling the cabin. A deep sub-bass drone you feel more than hear, bowed metal and scraped piano strings, slow dissonant string clusters creeping up a semitone and vanishing, a breathing-like noise texture that swells and stops abruptly, single low prepared piano notes falling into dead silence, faint wood creaks and distant knocks that do not repeat in rhythm, cold shortwave static. Claustrophobic, oppressive, nothing to hold on to, never resolves, loopable, D minor, 60 BPM | drums, percussion, vocals, singing, melody, epic, uplifting, major key, orchestral hit, new age, soothing |
| `juego_peligro` | Instrumental horror underscore, pure terror with no melody, something is right behind the door. Aleatoric strings in the style of Penderecki: col legno tapping, sul ponticello screeching, slow glissando clusters bending out of tune, a bowed cymbal shriek rising very slowly, a low heartbeat sub-bass pulse at 60 BPM, distorted low growling drone, metallic scraping, irregular breathing-like swells. Unbearable tension held for the whole track, no climax, no release, loopable, D minor | drums, beat, vocals, singing, melody, epic, trailer, braaam, jump scare hit, action, heroic |
| `final_bueno` | Instrumental, wounded hope with a shadow over it. Solo felt piano and fingerpicked Spanish guitar in D minor, a soft string quartet entering slowly, the melody tentatively turning towards major near the end but one string note stays dissonant and never resolves, a low drone that never fully leaves, birds very far away, tape hiss. Relief that does not feel safe, intimate and slow, ends quietly on an unresolved chord, 2 to 3 minutes | drums, percussion, vocals, singing, epic, triumphant, pop, orchestral swell, happy |
| `final_malo` | Instrumental horror elegy, everything went wrong and it is still out there. A deep solo cello slowly detuning, a low wordless choir pad that sounds far away and wrong, a funeral pulse of one low piano note, reversed bell tones, a muffled church bell drowned by fog, a dissonant string cluster swelling and collapsing, crackling static and a faint distorted radio voice that never becomes words. Cold, hopeless and uncanny, ends by sinking into a low drone and silence, 2 to 3 minutes | drums, percussion, lyrics, lead vocals, epic, hopeful, major key, trailer, uplifting, warm |

**Para que dé miedo de verdad** (2/12/2026, Josemi: «la música tiene que dar más miedo»): en Suno, de cada pista quedarse
con la versión más disonante y con más silencios, no con la más bonita. Si sale melódica o «de película», se descarta.

## 5. Cómo generarlas

- Generar varias versiones y quedarse con la que tenga más silencios (las de ambiente) o la más creíble como de 1987
  (las de radio).
- Las de ambiente, de 2 a 3 minutos y con el final que enlace con el principio cuando van en bucle.
- Exportar en la mejor calidad, renombrar con el id (`juego_dia.ogg`, `juego_noche.ogg`, `juego_peligro.ogg`,
  `final_bueno.ogg`, `final_malo.ogg`) y dejarlas en `Assets/Resources/Audio/Musica/` (la del menú en `Audio/Menu/`).
- Comprobar que la licencia del plan de Suno permite uso comercial (los planes de pago lo permiten; el gratuito no).
