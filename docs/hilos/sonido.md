# Hilo sonido: pasos que resuenan y un sitio que suena mal

Rama `claude/sonido`, 1/12/2026. Pedido de Josemi: «que los sonidos de las pisadas y de todo sean inquietantes, como en
los juegos de terror más populares, en los que las pisadas resuenan en el entorno y tienen unos sonidos que dan mal rollo».
Criterio: `CALIDAD.md` §3. El silencio es la base, y lo que inquieta son los sonidos que están casi bien. Casi ningún susto.

> **Aviso:** una IA no oye. Ningún sonido ni preset de este hilo lo ha escuchado nadie. El código compila contra un
> stub de la API de Unity (comprobación de tipos y sintaxis, no Unity de verdad). Los audios se han revisado solo con
> números: duración, pico, RMS, reparto de energía por bandas y saltos de bucle. Todo lo que diga «suena así» es la
> intención, no algo comprobado. Ver §7.

---

## 1. Qué hacen los juegos de referencia (investigación breve)

| Técnica | Quién la usa y cómo | Fuente |
|---|---|---|
| **El silencio como herramienta** | En RE7, Hachisako (director de audio) usa el silencio para «quitar de golpe la seguridad y el consuelo» que tenía el jugador. También aísla un único sonido, como un reloj que hace tictac, para que el miedo a lo desconocido crezca. | [Vice: «The scariest thing in RE7 is the silence»](https://www.vice.com/en/article/the-scariest-thing-in-resident-evil-7-is-the-silence) |
| **Lo cotidiano primero** | RE7 graba antes que nada los sonidos de la vida diaria (el zumbido eléctrico de fondo, las plantas con el viento) para dar sensación de rutina. Los pasos y el roce de la ropa del jugador forman parte del ambiente. Después rompe esa rutina. | misma fuente |
| **Lo casi normal, alterado** | Yamaoka (SH2) usa ruidos cotidianos que nos desagradan sin saber por qué: una tiza en la pizarra, un taladro, frenos de bici. Aplica el *ma* japonés (pausa, hueco) y busca que el miedo conviva con un estado relajado. | [GamesRadar: The making of Silent Hill 2](https://www.gamesradar.com/the-making-of-silent-hill-2-the-wavelength-of-fear-is-actually-the-same-wavelength-you-have-when-you-are-relaxed) |
| **La estructura que cruje sin amenaza** | Amnesia, en la bodega: «presión constante con tablas que crujen». El nivel no amenaza, pero los crujidos no te dejan tranquilo. Usa el agua para relajar antes de un susto. El monstruo oye tus ruidos. | [Comentario de los desarrolladores de Amnesia](https://amnesia.fandom.com/wiki/Developer_commentary) |
| **El ambiente que se retira cuando algo se acerca** | En Alien: Isolation, cuando el alien está cerca, los crujidos, chispas y temblores de la estación se apagan y se oyen más tu respiración y lo que tienes al lado. Lo lejano se filtra porque, si no, «el paisaje sonoro suena mal». A los pasos del alien les añadieron graves para que «el suelo tiemble un poco». | [PC Gamer: the audio of Alien: Isolation](https://www.pcgamer.com/uk/the-audio-of-alien-isolation) |
| **Rango dinámico alto y sin miedo al silencio** | En Alien: Isolation buscaron a propósito un rango dinámico muy alto y no tuvieron miedo de usar la calma y el silencio. El mezclador cambia la mezcla en tiempo real (por ejemplo, baja la música antes de un susto). Crujidos metálicos sueltos y retumbo lejano de la nave. | [The Sound Architect: entrevista de Alien: Isolation](https://www.thesoundarchitect.co.uk/alienisolation/) |
| **Música y efectos que se confunden** | En RE7 hay partes de la música hechas con sonidos concretos (bisagras, crujidos con reverberación), de modo que no sabes si oyes la casa o la banda sonora. | [Audiokinetic: musique concrète en RE7](https://www.audiokinetic.com/blog/out_of_sight_musique_concrete_in_resident_evil_7) |
| **El medio paso que te hace girarte** | En P.T., el jugador se gira por «una respiración o un paso a medio oír», con lluvia en los cristales y un teléfono descolgado. | [BFI: P.T., diez años](https://bfi.org.uk/features/pt-10-years-hideo-kojima-guillermo-del-toros-horror-micro-masterpiece) |

**Lo que se saca para THE FOG:**
1. **Reverberación según el espacio.** La misma pisada suena distinta en el cuartel de madera, en la cabina de chapa,
   en la escalera hueca, en la niebla y entre fachadas. Así el sitio se siente sin verlo.
2. **Capas.** Cada pisada lleva el golpe grabado, peso grave con cola, roce de ropa (no en todas) y, de vez en cuando,
   un crujido de la estructura en otro punto de la sala. Nunca en cada paso: el patrón se notaría.
3. **Variación.** Tono, volumen y retraso al azar, sin repetir el mismo clip dos veces seguidas.
4. **Lo lejano, apagado.** Paso bajo según la distancia, más fuerte con niebla.
5. **Silencio dinámico.** Los grillos se callan cuando algo se acerca. El jugador lo nota antes de ver nada.
6. **Sonidos que imitan los tuyos.** Muy de tarde en tarde, una pisada de más.

---

## 2. Qué hay en el código

Carpeta nueva `Assets/Scripts/Sonido/` (namespace `TheFog.Sonido`):

| Archivo | Qué hace |
|---|---|
| `SonidoInquietante.cs` | La capa. Va en el objeto `SONIDO` de Daniel, junto a `BosqueSonido`. Una sola `AudioReverbZone` sigue al oyente y funde sus valores hacia el preset del sitio. Se hace así para que no se solapen varias zonas. Contiene las capas por pisada, los pasos que no coinciden, el silencio dinámico, las voces 3D con paso bajo y los bucles con nombre. |
| `PresetReverb.cs` | `EspacioAcustico` (enum) y los presets con valores concretos (§3). Incluye mezcla lineal entre presets, para la niebla gradual y los fundidos. |
| `EspacioSonoro.cs` | Caja que marca cómo suena un sitio, para que la pongan los constructores de otros hilos (casas de Valdara, iglesia, mina). Tiene prioridad y la opción `silenciaAmbiente`. |
| `BancoInquietante.cs` | Carga grupos de clips por carpeta y prefijo (`madera_pesada_1…6`). Elige al azar sin repetir el último y avisa una vez si falta algo. |
| `SonidoAmbiente.cs` | Gancho estático `SonidoAmbiente.Reproducir(id, donde)` / `Reproducir(id)` / `Parar(id)` para diálogos, mapa y motor (§5). También arranca sola en escenas con `PUEBLO DE VALDARA` y sin `BosqueJuego`. |
| `PuntosAmbiente.cs` | Hace sonar los `PuntoSonido` del mapa de Valdara leyéndolos por reflexión, sin depender de su código. Los bucles suenan siempre. Los sueltos suenan según su intervalo y solo si Daniel está dentro del alcance. El tarareo lejano se corta si te acercas a menos de 12 m. |
| `PasosAutonomos.cs` | Pasos de Daniel donde no hay `BosqueJuego` (Valdara). Usa la misma zancada que el bosque. Superficie: terreno → grava, caja de cuartel → madera, lo demás → hormigón o piedra. |

**Cambios en `BosqueSonido.cs`** (4, todos marcados `// Hilo sonido:`):
1. Nuevo campo `inquietante`.
2. En `Preparar()`: `reverbZoneMix = 0` en la música, los cuatro lechos y los efectos 2D de interfaz, para que la sala no
   los moje. Después, `SonidoInquietante.Enganchar(this)`, dentro de un try.
3. En `Paso()`: tras la pisada, `inquietante.AlPisar(s, volumen)`.
4. En la mezcla de lechos: `× inquietante.FactorLecho(i)`. Grillos de 0 a 1. El viento baja a 0,8 en un silencio normal
   y a 0,35 en uno profundo.

No se ha tocado ningún `BosqueJuego*.cs`, ninguna escena, ningún `.meta` ni `RecursosFogPostprocessor.cs`. El
postprocesador ya cubre `Resources/Audio/Inquietante/`: los `_bucle` van en PCM y el resto en ADPCM. Las pisadas de
Fred (`PasoEn`) no llevan capas. Solo las de Daniel.

---

## 3. Presets de reverberación

Unidades de Unity 6 (manual, *Audio Reverb Filter*): niveles en milibelios, tiempos en segundos, difusión y densidad en
%. `corte` es el paso bajo que se aplica a lo que suena lejos (más de 2 m, completo a 16 m) en ese espacio.

| Espacio | room | roomHF | roomLF | decay | HF ratio | reflections | refl. delay | reverb | rev. delay | HF ref | LF ref | diff. | dens. | corte |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Exterior despejado | -1800 | -1400 | -100 | 1,60 | 0,50 | -2600 | 0,040 | -1300 | 0,050 | 5000 | 250 | 90 | 80 | 16000 |
| **Exterior con niebla** | -1200 | **-3200** | -150 | **4,50** | **0,25** | -3000 | 0,070 | -500 | 0,090 | 4000 | 200 | 100 | 100 | **3800** |
| **Cuartel de madera** | -1000 | -700 | -150 | **0,55** | 0,60 | -350 | 0,004 | -250 | 0,006 | 5000 | 250 | 80 | 70 | 9000 |
| **Cabina de la torre** | -700 | -150 | -250 | 1,10 | **1,25** | -200 | 0,003 | +150 | 0,008 | 5000 | 250 | **40** | 60 | 14000 |
| **Escalera y pasarela** | -600 | -350 | 0 | 1,70 | 0,90 | -700 | 0,012 | 0 | 0,022 | 5000 | 300 | **30** | 100 | 9000 |
| **Calles de Valdara** | -700 | -550 | -150 | 2,30 | 0,75 | **-150** | 0,030 | -350 | 0,045 | 5000 | 250 | **35** | 80 | 7000 |
| Galería (mina, para más adelante) | -500 | -900 | -100 | 6,50 | 0,40 | -400 | 0,025 | +300 | 0,050 | 4000 | 200 | 60 | 100 | 5000 |

Por qué cada uno:
- **Niebla:** casi sin agudos en la sala (roomHF -3200, HF ratio 0,25) y cola de 4,5 s muy oscura. La niebla se traga
  el brillo pero deja una cola grave que no acaba. Lo lejano se corta a 3,8 kHz.
- **Cuartel:** sala pequeña y seca (0,55 s), reflexiones muy tempranas (4 ms). Es la seguridad, pero con tablas.
- **Cabina:** HF ratio mayor que 1, que hace que los agudos duren más que los medios, como la chapa y el cristal. La
  difusión baja da ecos metálicos separados.
- **Escalera:** difusión muy baja (30) y densidad alta. El resultado es un aleteo metálico hueco.
- **Calles:** reflexiones fuertes (-150) a 30 ms con difusión 35. Es el eco que rebota entre fachadas.

Cómo elige el sitio (cada 0,25 s, desde la cadera de Daniel):
1. La caja `EspacioSonoro` de más prioridad que lo contenga.
2. Si no hay caja: `MundoBosque.DentroDeCasa` → Cuartel; `MundoBosque.EnCabina` → Cabina; alrededor del fuste de la torre
   (|x|, |z| < 7 m, más de 1,6 m sobre su base) → Escalera.
3. Si existe `PUEBLO DE VALDARA` → Calles, mezcladas hasta un 60 % con la niebla.
4. En otro caso, exterior: mezcla continua entre despejado y niebla según el nivel de niebla.

El fundido entre sitios tiene una constante de 0,8 s (`fundidoEspacio`). **Niebla (0–1):** el mayor entre
`niebla>=N` del motor (de 0 a 5, solo si `ServicioPartida.Estado` no es null; ver la nota sobre `Cumple` en §8) y la
densidad de niebla de la escena (0,012 → 0, 0,045 → 1). En el bosque, la tarde da ≈0,07 y la madrugada ≈0,9.

---

## 4. Capas, pasos falsos y silencio (parámetros en el Inspector de `SonidoInquietante`)

**Capas por pisada** (`capasActivas`):
- **Peso y cola:** `Inquietante/Pasos/<superficie>_pesada_N` en 2D, bajo la pisada grabada. Volumen = pisada ×
  `mezclaPesada` (0,45) × 0,8–1,1; tono 0,90–1,03.
- **Ropa:** en el 55 % de los pasos (`probRopa`), con un retraso de 20 a 120 ms y un volumen de 0,16 × 0,55–1
  (`volRopa`). Es `roce_N`, o `ropa_humeda_N` si la niebla pasa de 0,6 o la exposición es alta.
- **Crujido de estructura:** solo en madera, metal o dentro del cuartel o la torre. Exige 7 s × 1–1,8 desde el anterior
  (`crujidoIntervaloMin`) y tiene una probabilidad del 16 % (`probCrujido`). Suena en 3D a 1,5–3,5 m, en el suelo o en
  el techo en el cuartel y arriba o abajo en la torre, con un retraso de 0,08–0,4 s.

**Pasos que no coinciden** (`pasosFalsosActivos`, se puede desactivar):

| Parámetro | Valor | Qué hace |
|---|---|---|
| `falsosEsperaInicial` | 150 s | Nada antes de esto |
| `falsosIntervaloMin` | 240 s (× 1–1,6 al azar) | Nunca dos en menos de 4–6,4 min |
| `falsosProbBase` | 0,003 por pisada | Unos 2,7 min de andar de media tras la espera |
| `falsosProbParada` | 0,03 | Al pararte tras 6 pasos o más: **una** pisada detrás, 0,5–0,9 s después |
| `falsosNieblaN` / `falsosMultNiebla` | 3 / ×2 | `niebla>=3` dobla la probabilidad |
| `falsosExposicionN` / `falsosMultExposicion` | 5 / ×2,5 | `medida:exposicion>=5` o `bandera:daniel_no_fiable`; con `>=7`, ×1,6 más |
| `falsosDiaMinimo` | 1 | `dia>=N` (el juego va por días); sin motor no se mira |

Hay tres variantes, elegidas al azar:
- (a) eco que no es eco: la misma superficie, 0,22–0,38 s tarde, a 1,2–2,2 m detrás y algo de lado.
- (b) alguien detrás que casi lleva tu paso: dos pisadas a 3–6 m, desfasadas 0,12–0,2 s.
- (c) la pisada de más al pararte.

Si hay `BosqueSonido`, cada pisada falsa usa una pisada grabada (`PasoEn`) más el peso con algo más de sala
(`reverbZoneMix` 1,1). Con ella, los grillos se callan 7 s.

**Silencio dinámico:**
- `SilenciarAmbiente(segundos, profundo=false)` es una API pública.
- Los grillos se callan en 0,6 s y vuelven en 9 s.
- Se callan solos cuando:
  - `FRED` está visible a menos de 26 m (`radioPresencia`);
  - hay una `Silueta 1…5` visible a menos de 26 m;
  - hay una presencia registrada (`SonidoInquietante.RegistrarPresencia(t)`) a menos de 26 m;
  - se está dentro de un `EspacioSonoro` con `silenciaAmbiente`.

---

## 5. Ganchos para otros hilos

```csharp
using TheFog.Sonido;
SonidoAmbiente.Reproducir("respiracion", puerta.position);   // devuelve false si el id no existe o falta el clip
SonidoAmbiente.Reproducir("Sonido Persiana");               // sin punto: busca el objeto del mapa; si no, 2 m detrás de Daniel
SonidoAmbiente.Parar("niebla_rendija");
SonidoInquietante.Asegurar().SilenciarAmbiente(10f);
SonidoInquietante.RegistrarPresencia(infectado.transform);
EspacioSonoro.Crear(casa, "Acústica casa", EspacioAcustico.Cuartel, centro, tamano, prioridad: 1);
```

Los ids se normalizan: minúsculas, sin tildes, espacios a `_` y sin el prefijo «Sonido ». Así, «Sonido Radio casa» se
convierte en `radio_casa`.

| Id | Qué suena | Vol / alcance |
|---|---|---|
| `respiracion` | `Cuerpos/respiracion_1…3`, un ciclo áspero | 0,55 / 8 m |
| `tarareo` | `Cuerpos/tarareo_1…3`, siempre la misma frase | 0,4 / 25 m |
| `ropa_humeda` | dos `ropa_humeda`, separados 0,35–0,6 s | 0,5 / 6 m |
| `niebla_rendija` | bucle `Aire/niebla_rendija_bucle` durante 30 s | 0,4 / 6 m |
| `golpe` / `golpe_doble` / `golpes` | `Puertas/golpe_doble_1`, **siempre el mismo** (0,43 s, como la animación de Fred) | 0,9 / 25 m |
| `pasos_cojos` | 4 × (pisada de madera + arrastre), alejándose a lo largo de la fachada, ritmo roto | 18 m |
| `silencio_largo` | `SilenciarAmbiente(14, profundo)` | – |
| `radio_casa` | bucle de estática de radio (sin voz: a Josemi no le gustan las voces de fondo) | 0,22 / 9 m |
| `tele_nieve`, `farola_zumbido`, `generador_dispensario` | bucles existentes de `Audio/Sint/` | – |
| `fuente_goteo` | bucle `Agua/goteo_bucle`, goteo irregular | 0,4 / 10 m |
| `persiana` | `Pueblo/persiana_1…2` | 0,5 / 25 m |
| `puerta_batiendo` | `Sint/golpe_puerta`, tono 0,6–0,72 | 0,5 / 20 m |
| `campanario_viento` | `Pueblo/campana_viento` | 0,35 / 70 m |
| `tarareo_lejano` | tarareo como bucle de una pasada (se corta si Daniel se acerca) | 0,3 / 40 m |
| `pasos_esquina` | 3–4 pisadas de piedra que cruzan | 18 m |
| `perro_lejano` | **no suena** hasta que exista `Inquietante/Pueblo/perro_lejano_N.wav` (un ladrido sintetizado sonaría falso) | 0,4 / 140 m |
| `extractores` | bucle `Maquinas/extractores_bucle` (para el hilo del motor o de la torre: debe sonar mientras la torre tenga corriente) | 0,8 / 35 m |
| `goteo`, `crujido_madera`, `crujido_metal`, `pasos_falsos` | sueltos; `pasos_falsos` fuerza uno | – |

**Diálogos:** el evento `DialogoReproductor.AlAmbiente` puede llamar directamente a
`SonidoAmbiente.Reproducir(etiqueta, posiciónDeLaPuerta)`. No lo he enganchado porque está en la rama del otro hilo.
**Volumen de `PuntoSonido`:** por ahora se usa la tabla de arriba, no el campo `volumen` del punto.

---

## 6. Sonidos generados (`tools/prepara_audio_inquietante.py`)

`python tools/prepara_audio_inquietante.py Assets/Resources/Audio [manifiesto.json]`. Solo necesita numpy. Usa
semillas fijas, así que da los mismos archivos byte a byte. WAV de 16 bits, 22 050 Hz, mono. No toca lo que genera
`prepara_audio.py`. **82 archivos, 8,2 MB** (en Git van por LFS, como todos los `.wav`).

| Carpeta | Archivos | Tamaño | Contenido |
|---|---|---|---|
| `Inquietante/Pasos` | 34 | 1,7 MB | `madera/metal/grava/hojas/hormigon_pesada_1…6` (talón y punta, cuerpo grave, modos de tabla o chapa, cola) y `arrastre_1…4` (el pie malo) |
| `Inquietante/Crujidos` | 12 | 2,0 MB | `madera_1…6` (madera que roza a tirones), `metal_1…6` (gemido de chapa que se dilata y tic térmico) |
| `Inquietante/Ropa` | 14 | 0,2 MB | `roce_1…8` (lona o pana), `ropa_humeda_1…6` (tela empapada que se despega) |
| `Inquietante/Cuerpos` | 7 | 2,0 MB | `respiracion_1…3` + `respiracion_bucle`, `tarareo_1…3` (misma frase de cinco notas que no resuelve; desafina 18, 38 y 25 centésimas; el 3, muy lejano) |
| `Inquietante/Agua` | 7 | 0,8 MB | `gota_1…6`, `goteo_bucle` (12 s, nunca a ritmo fijo) |
| `Inquietante/Maquinas` | 1 | 0,35 MB | `extractores_bucle`: paso de pala a 31,5 Hz con batido de 0,25 Hz entre dos motores; el 93 % de la energía por debajo de 120 Hz y armónicos (63, 94, 126 Hz) para altavoces pequeños |
| `Inquietante/Aire` | 1 | 0,35 MB | `niebla_rendija_bucle`: silbido estrecho que cambia y soplo grave |
| `Inquietante/Puertas` | 3 | 0,34 MB | `golpe_doble_1…3`: dos nudillos a 0,43 s (el 1 es el de Fred; el 2, más fuerte; el 3, otra puerta lejos) |
| `Inquietante/Pueblo` | 3 | 0,67 MB | `persiana_1…2`, `campana_viento` (golpe flojo del badajo, octava desdoblada) |

Comprobación del script: ningún pico por encima de -3 dBFS, bucles sin salto (0,0000) y ningún archivo casi mudo.

### Qué conviene grabar o sacar de bancos libres

La síntesis vale para capas de peso, crujidos, máquinas, aire y goteo. Para **la pisada base, la ropa, la respiración,
el tarareo y el perro**, una grabación será mucho más creíble. Lo mejor sería grabarlo nosotros, sin coste ni licencias
que revisar: bota de cuero en tablas viejas y en grava mojada, chaqueta de pana húmeda, alguien respirando detrás de una
puerta y alguien tarareando con la boca cerrada a 10–20 m en un patio. Si no, se puede tirar de bancos libres. **No he
descargado nada.** Antes de usar cualquiera, comprobad la licencia en su página.

| Para | Enlace | Licencia comprobada (1/12/2026) |
|---|---|---|
| Suelo de madera que cruje (54 s, 48 kHz) | [freesound.org/s/347851](https://freesound.org/s/347851) («creaking floor.wav», petewyer2) | **CC0**: uso comercial, sin atribución |
| Pasos en escalera metálica (60 s, 24 bits) | [freesound.org/people/conleec/sounds/148462](https://freesound.org/people/conleec/sounds/148462) («FOLEY_Footsteps_Metal_001») | **CC0** |
| Botas en grava (5 andando y 5 corriendo) | [freesound.org/s/530589](https://freesound.org/s/530589) (Nox_Sound) | **CC0** |
| Roce de chaqueta (variaciones) | [freesound.org/people/Nox_Sound/sounds/555307](https://freesound.org/people/Nox_Sound/sounds/555307/) | **CC0** |
| Paquete grande sin atribución | [Sonniss GameAudioGDC](https://gdc.sonniss.com/) (según [Rekkerd, GDC 2026](https://rekkerd.org/sonniss-releases-gdc-2026-game-audio-bundle/): «no attribution is required», libre de derechos). La web no se pudo abrir desde aquí: leed la licencia allí antes de usarlo | sin comprobar en la fuente |
| **Evitar** | [freesound.org/s/199515](https://freesound.org/s/199515) (goteo de cueva) es CC BY 4.0, con atribución obligatoria. [freesound.org/s/447562](https://freesound.org/s/447562) es CC BY-NC, **sin uso comercial**. | – |

Según el [FAQ de Freesound](https://freesound.org/help/faq/), CC0 permite cualquier uso (incluso vender), CC BY obliga a
citar al autor, CC BY-NC prohíbe ganar dinero con la obra y Sampling+ va retirándose. **Usad solo CC0** o, si no hay
más remedio, CC BY con su crédito apuntado. Para el perro lejano, un paisaje rural de noche y un tarareo real, buscad
con el filtro de licencia CC0 en la web de Freesound. Desde aquí su buscador no deja leer resultados (robots).

Si se graba la pisada base, va en `Audio/Pasos/` con los nombres de siempre (`madera_N`, `metal_N`…): `BosqueSonido`
la recoge sola. Si se graba el perro, va en `Audio/Inquietante/Pueblo/perro_lejano_1.wav`.

---

## 7. Cómo probarlo en Unity, paso a paso

Antes de empezar:
- Unity 6000.6.8f1. Hay que importar la carpeta nueva; los `.meta` los crea Unity.
- `bash tools/compilar_sin_unity.sh` debe acabar en `COMPILA`. **No lo he podido correr aquí:** no hay Unity ni
  `Library/`.
- No hace falta reconstruir la escena: todo se crea en ejecución.

1. **Bosque, Play, auriculares.** En la jerarquía, bajo Daniel → `SONIDO`, debe aparecer `SonidoInquietante` con el
   hijo «Reverb dinámica» (AudioReverbZone en User). Con el componente seleccionado, el Inspector muestra los parámetros.
2. **Cuarto y casa (Cuartel).** Andar por las tablas. Debe oírse una pisada con más cuerpo grave y una cola corta y seca.
   La ropa suena en unos pasos sí y otros no. Cada 7–13 s andando, a veces, cruje una tabla en otro punto (suelo o
   techo), no bajo los pies. *Escuchar:* que no haya patrón, que el peso no suene a bombo y que la sala no suene a
   catedral. Si el peso molesta, bajad `mezclaPesada` a 0,25.
3. **Salir.** En 1–2 s la cola se abre y se oscurece. Por la tarde (poca niebla), cola corta. *Escuchar:* que el
   fundido no salte.
4. **Escalera de la torre.** Pasos de chapa con aleteo hueco y algún gemido metálico arriba o abajo. **Cabina:**
   resonancia brillante y corta. Si chirría, bajad `decayHFRatio` de la cabina a 1,0.
5. **Madrugada** (la niebla sube a 0,9): exterior apagado y con cola larga; la ropa pasa a sonar húmeda.
6. **Pasos que no coinciden.** Para no esperar 2,5 min, clic derecho en el componente → «Probar: paso que no coincide».
   También se puede bajar `falsosEsperaInicial` a 5 e `falsosIntervaloMin` a 20 solo para la prueba. *Escuchar:*
   - que suene detrás o al lado y no en la cabeza;
   - que se confunda con tus pasos solo un instante;
   - que los grillos se callen con él;
   - con estas medidas de prueba, que no se repita en menos de 20–32 s.
   Después, volver a 150 y 240.
7. **Silencio.** Clic derecho → «Probar: silenciar ambiente 10 s»: los grillos se van en menos de 1 s y vuelven
   despacio. En la secuencia de Fred, los grillos deben callarse cuando aparece por el sendero, a menos de 26 m.
8. **Ids.** En la consola o desde un script de prueba, `TheFog.Sonido.SonidoAmbiente.Reproducir("golpe",
   puertaPos)` debe sonar como los dos golpes de Fred. Probad también `respiracion`, `pasos_cojos`,
   `niebla_rendija` y `silencio_largo`.
9. **Valdara** (rama del mapa, tras fusionar): Play en la escena del pueblo. Debe aparecer `SONIDO` bajo Daniel
   (EntornoWalker) con pasos de piedra y eco entre fachadas. Se deben oír la radio y la tele cerca de sus casas, el goteo
   en la plaza y, de vez en cuando, la persiana, la campana y el tarareo al fondo de la calle sur, que se calla si
   vas hacia él.
10. **Prueba automática del bosque** (menú 3 y `BosquePrueba.Ejecutar`): no debería cambiar nada. Si alguna
    comprobación cuenta `AudioSource`, ahora hay más: 2 planas, hasta 10 voces y los bucles bajo
    `SONIDO INQUIETANTE MUNDO`.

---

## 8. Lo que no he podido comprobar y riesgos

- **Nada se ha oído.** Ni los presets ni la mezcla de capas ni los 82 sonidos. Los números dicen que están bien
  nivelados y que los bucles cierran, no que den miedo. Lo más arriesgado es que la capa de peso suene a «bombo»
  sintético bajo la pisada grabada, y que el tarareo y la respiración sintetizados delaten que son síntesis. Por eso
  conviene grabarlos.
- **No compilado en Unity.** Compila (con `csc`) contra un stub mío de la API de Unity, junto a `BosqueSonido.cs`,
  `MundoBosque.cs` e `IEstadoPartida.cs` reales. Eso confirma la sintaxis y mis tipos, pero no que la API real sea
  idéntica. Lo más delicado:
  - las propiedades de `AudioReverbZone` (`room`… se asignan como `int`, que vale aunque sean `float`);
  - `FindAnyObjectByType` y `FindObjectsByType`;
  - `[RuntimeInitializeOnLoadMethod]`.
- **`AudioReverbZone` y fuentes 2D.** He contado con que la zona afecta también a las fuentes sin posición (por eso se
  pone `reverbZoneMix = 0` en música, lechos e interfaz y se deja en 1 en la fuente de pasos). Si en Unity 6 los pasos
  2D no cogen sala, la solución es poner un `AudioReverbFilter` en la fuente «Pasos» con el mismo preset.
- **`ServicioPartida.Cumple` devuelve `true` sin motor.** Por eso miro siempre antes `ServicioPartida.Estado != null`.
  Si no, sin motor todo saldría «niebla 5 y exposición alta».
- **La escalera** se detecta con una caja de 14 × 14 m alrededor de la torre, a partir de 1,6 m de altura. Si el
  pie de la torre tiene un porche o una losa elevada, sonará a escalera: hay que medirlo en Play.
- **Fred y las siluetas** se buscan por nombre (`FRED`, `Silueta 1…5`) y por tener un `Renderer` activo. Si se renombran,
  los grillos no se callarán.
- **Valdara:** el arranque automático solo ocurre si existe `PUEBLO DE VALDARA` y no hay `BosqueJuego`. Pone
  `BosqueSonido` en el `EntornoWalker`. Si el hilo de Valdara monta luego su propio sonido o mete `BosqueJuego`, se
  apaga solo.
- **Rendimiento:** detección cada 0,25 s, preset aplicado a la zona cada 0,1 s, `FindObjectsByType` cada 10 s en
  Valdara. Debería ser despreciable, pero no está medido.
- **Archivo compartido:** `Assets/Scripts/Partida/Contrato/IEstadoPartida.cs` estaba sin seguimiento en mi carpeta.
  No lo he incluido en mis commits porque no es mío. Mi código lo usa, así que al fusionar debe estar (el hilo de
  diálogos lo sube tal cual).

## Audios en main

El 1/12/2026 se generaron los 82 WAV en `Assets/Resources/Audio/Inquietante/`. El generador comprobó niveles y bucles. Queda la escucha en Play.

### Nota histórica de la rama

Los 82 `.wav` de `Assets/Resources/Audio/Inquietante/` no están en esta rama: van por Git LFS y desde la nube no se pudieron subir. El script los genera idénticos en cada ejecución. En un PC con el repositorio:

```bash
pip install numpy
python tools/prepara_audio_inquietante.py Assets/Resources/Audio
git add Assets/Resources/Audio/Inquietante
git commit -m "Hilo sonido: audios generados"
git push
```

Comprueba con `git lfs ls-files` que los `.wav` entran por LFS.
