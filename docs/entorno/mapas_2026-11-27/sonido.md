# sonido

## Resumen
Todo el sonido pasa por BosqueSonido.cs (hijo «SONIDO» de Daniel): efectos sueltos 2D o 3D (8 fuentes 3D reutilizables), pasos, 13 bucles con nombre («emisores»), 4 lechos de ambiente 2D y 2 fuentes de música con fundido cruzado. No hay AudioMixer, ni reverberación, ni oclusión, ni control de volumen en el juego del bosque; la escena solo lleva 1 AudioListener y 0 AudioSource (todo se crea en ejecución). Hay 95 archivos en Assets/Resources/Audio (unos 25 MB): 30 en Sint/ son síntesis hecha con numpy (prepara_audio.py y prepara_golpe_puerta.py); pasos, viento y chirridos vienen del pack horror_sfx, que según ASSETS_EXTERNOS.md:13 está GENERADO CON IA (no son grabaciones de campo); solo los grillos, la música y los dos golpes de susto son material hecho por personas. Todo salvo la música va a 22 050 Hz mono 16 bit con paso bajo a 10 kHz. Como hoy no falta ningún archivo, la síntesis en ejecución (SintesisBosque / ProcAudio) solo suena en un caso: Efecto.VozLejana. Las tres voces sintéticas en bucle (tele, radio, intrusa) están mudas por VolumenVoces = 0, y eso también deja muda la tele durante el informativo y mudaría el audio de un vídeo real. Tras el cambio del 26/11 la puerta, el portazo y los nudillos de Fred son el MISMO clip sintetizado de 0,42 s a tres tonos. Lo que más artificial sonará por exposición: generador (bucle de 4 s que suena el resto de la partida), puertas/golpes, ramas (2 chasquidos de ruido repetidos cada 18-45 s), estática de radio/emisora (bucles de 3 s con chasquidos fijos), gasolina y tirón. Abreviaturas usadas abajo (todas en Assets/Scripts/Entorno/): S = BosqueSonido.cs, F = BosqueJuegoFases.cs, J = BosqueJuego.cs, M = BosqueJuegoMundo.cs; PA = tools/prepara_audio.py. No he podido oír nada: todo lo de «sonará artificial» sale de leer cómo está hecho cada sonido.

## comoFunciona
- TABLA. Formato de cada fila: nombre | origen | archivo y duracion | donde se dispara | volumen | 2D/3D (alcance) | bucle.
- EFECTO Clic | sintesis numpy PA:359-360 | Sint/boton_clic.wav 0,10 s | recoger J:162 (0,7), monitor J:498 (0,8) y J:563 (0,6), linterna J:657 (0,6) | 2D | no. Via Sonido.Clic J:180 seria 3D 25 m.
- EFECTO Boton (mismo clip a tono 0,9, S:642) | sintesis | Sint/boton_clic.wav | sintonizar walkie J:474 (2D 0,5); tele y radio muertas J:211, J:307 -> J:255 (3D 0,7, 10 m) | no.
- EFECTO Interruptor | sintesis PA:356-358 | Sint/interruptor_clic.wav 0,14 s | J:229, J:233, J:242 (3D 0,7, 10 m); cerrojo del final F:586 (2D 0,6) | no.
- EFECTO Papel | sintesis (ruido filtrado) PA:407-410 | Sint/papel.wav 0,35 s | nota J:154 (0,5), pagina J:369 (0,4), mapa J:416 (0,6) y J:420 (0,4) | 2D | no.
- EFECTO PuertaAbrir | sintesis tools/prepara_golpe_puerta.py:18-32 | Sint/golpe_puerta.wav 0,42 s a tono 0,62 (S:647) | PuertaAbatible.cs:32 -> J:182 (3D 0,6, 25 m), abrir y cerrar suenan igual; cerrar por dentro F:525 (3D 0,7, 20 m) | no.
- EFECTO PuertaSola (portazo) | mismo clip a tono 0,5 (S:649) | M:556 (3D 0,9, 40 m) | no.
- EFECTO GolpePuerta (nudillos de Fred) | mismo clip a tono 1 (S:665) | J:275 (3D 1,0, 40 m) por evento de FredLlegada; respaldo sin Fred F:556 y F:558 | no.
- EFECTO Liquido | sintesis (ruido + 46 burbujas) PA:389-399 | Sint/gasolina.wav 2,4 s | GeneradorBosque.cs:34 -> J:184 (3D 0,8, 25 m) | no.
- EFECTO Tiron | sintesis PA:401-405 | Sint/generador_tiron.wav 0,7 s | GeneradorBosque.cs:39 -> J:185 (3D 0,9, 25 m) | no.
- EFECTO Rama | sintesis (dos rafagas de ruido 2-7 kHz) PA:553-566 | Sint/rama_1.wav y rama_2.wav 0,3 s, al azar S:652, sin variar el tono | cada 18-45 s al aire libre de madrugada M:540-544 (3D 0,9, 40 m, a 14-26 m); M:559 (1,0, 30 m); silueta M:576 (1,0, 40 m) | no.
- EFECTO Apagon | sintesis PA:381-387 | Sint/apagon.wav 0,9 s | M:425 (2D 0,8) | no.
- EFECTO LuzEnciende | sintesis PA:506-511 | Sint/luz_enciende.wav 0,5 s | una vez por cada luz que vuelve F:354 (3D 0,6, 45 m) | no.
- EFECTO WalkieAbrir | sintesis PA:377-379 | Sint/walkie_abrir.wav 0,22 s | J:469 (0,6), F:115, F:386, F:410 (0,7), F:445 (0,3) en 2D; emisora F:432 (3D 0,8, 14 m) | no.
- EFECTO WalkiePitido | sintesis PA:371-376 | Sint/walkie_pitido.wav 0,36 s | J:479 (0,4), F:119, F:390, F:414 (0,6), F:448 (0,3) en 2D; emisora F:475 (3D 0,4, 14 m) | no.
- EFECTO MisionNueva | sintesis (dos notas) PA:491-498 | Sint/mision_nueva.wav 0,9 s | J:327 (2D 0,5) | no.
- EFECTO MisionHecha | sintesis PA:500-504 | Sint/mision_hecha.wav 0,35 s | J:343, J:544 (2D 0,5) | no.
- EFECTO Susto1 | musica real (pack Distant Screams, CC BY-SA) | Sustos/golpe_1.ogg 2,77 s estereo | desaparece la silueta M:605 (2D 0,5) | no.
- EFECTO Susto2 | idem | Sustos/golpe_2.ogg 2,77 s | voz intrusa F:463 (2D 0,3), corte final F:591 (2D 0,6) | no.
- EFECTO Racha | pack horror_sfx (IA) PA:182-186 | Ambiente/racha_1.wav, racha_2.wav, aullido_tonal.wav, 22,05 s cada uno, al azar S:308 | solo de madrugada, cada 35-80 s, S:525-531 (2D 0,25 x (1 - 0,75 x techo)) | no.
- EFECTO Sintonia | sintesis (fanfarria) PA:469-489 | Sint/sintonia_informativo.wav 3,2 s | F:145 (3D 0,8, 12 m), solo si no hay video | no.
- EFECTO VozLejana | SINTESIS EN EJECUCION, sin archivo: SintesisBosque.Voz() (SintesisBosque.cs:78-99), S:664 | 2,6 s | F:382 (3D 1,0, 60 m, a 30 m mas alla del generador) | no. No pasa por VolumenVoces.
- EFECTOS sin uso: Explosion (Sint/explosion_lejana.wav 4,5 s, S:654) y PuertaChirrido (Puertas/chirrido_corto_1 y _2, S:648) estan en la tabla pero ningun script los dispara.
- PASOS de Daniel | pack horror_sfx (IA) troceado PA:167-173 | Pasos/*.wav, 52 archivos: madera 14 (0,10-0,19 s), metal 14 (0,16-0,26 s), hormigon 8 (0,10-0,11 s), grava 8 (0,18-0,30 s), hojas 8 (0,30-0,40 s) | M:509; cadencia por zancada 0,8-1,55 m M:506; superficie por raycast M:512-530 | 0,40-0,52 al azar M:508, tono 0,94-1,06 S:141 | 2D | no.
- PASOS de Fred | mismos archivos (madera en tablas, grava fuera) | J:279, cada 0,72 m (FredLlegada.cs:49 y 242) | 0,95 tablas / 0,7 grava, tono 0,9-1,02 S:76 | 3D (26 m / 18 m) | no.
- BUCLE Generador | sintesis PA:319-330 | Sint/generador_bucle.wav 4,0 s | F:325-334 (tono 0,55->1 en 2,5 s), M:492 | 0,55 al aire / 0,28 bajo techo | 3D 60 m | si, hasta el final.
- BUCLE TeleVoz | sintesis de habla sin palabras PA:444-445 | Sint/voz_tele_bucle.wav 9 s | F:62 (0,22), F:147 (0,45), F:157 | 3D 11 m | si. MUDA (x VolumenVoces = 0).
- BUCLE TeleZumbido | sintesis PA:349 | Sint/tele_zumbido_bucle.wav 2 s | F:63 (3D 0,15, 6 m) | si.
- BUCLE TeleNieve | sintesis PA:343-348 | Sint/tele_nieve_bucle.wav 2 s | F:178, F:229, F:314 (3D 0,28, 10 m; baja a 0,12 en F:233) | si.
- BUCLE EstaticaRadio | sintesis PA:332-341 (14 chasquidos en posiciones fijas) | Sint/estatica_radio_bucle.wav 3 s | emisor «walkie» J:470 (2D 0,06 con senal / 0,2 sin ella); emisor «emisora» F:373 (3D 0,18, 16 m; 0,45 J:773; 0,35 F:431; 0,5 F:468; 0,12 F:494) | si.
- BUCLE VozRadio | sintesis de habla PA:446-452 | Sint/voz_radio_bucle.wav 8 s | F:30: walkie 2D 0,5 (F:117, F:388, F:411) y emisora 3D 0,7, 14 m (F:474) | si. MUDA.
- BUCLE VozIntrusa | sintesis de habla + anillo 38 Hz PA:453-456 | Sint/voz_intrusa_bucle.wav 6 s | F:465 (3D 0,8, 14 m) | si. MUDA.
- BUCLE LlamadaEmisora | sintesis (dos tonos + estatica) PA:458-467 | Sint/emisora_llamada_bucle.wav 3 s | J:772 al acercarse a 32 m de la torre (3D 0,6, 40 m); se apaga en F:430 | si.
- BUCLE ZumbidoElectrico | sintesis PA:351-354 | Sint/zumbido_electrico_bucle.wav 2 s | F:58, F:360, F:368 (3D 0,06, 5 m) | si.
- BUCLE Subsuelo | sintesis PA:545-551 | Sint/subsuelo_bucle.wav 8 s | F:374 (3D 0,55, 22 m, bajo el pie de la torre) | si.
- BUCLE Reloj | sintesis PA:513-525 | Sint/reloj_bucle.wav 2 s | F:56 (3D 0,45, 7 m) | si.
- BUCLE Brasas | sintesis PA:527-543 | Sint/brasas_bucle.wav 8 s | F:57 (3D 0,30, 7 m; 0,1 en F:234) | si.
- LECHO viento exterior | pack horror_sfx (IA) PA:176-178 | Ambiente/viento_bucle.wav 19,8 s | Escena(): F:53, F:232, F:243, F:597; niveles S:471-476 | Tarde 0,30 / Madrugada 0,50, x (1 - 0,75 x techo) S:478-483 | 2D | si. Unico con respaldo en ejecucion (SintesisBosque.Viento, S:492).
- LECHO viento interior | pack horror_sfx (IA) PA:179-181 | Ambiente/viento_interior_bucle.wav 6,19 s | 0,18 / 0,22, solo bajo techo (S:480) | 2D | si.
- LECHO grillos | grabacion real CC0 PA:189-190 | Ambiente/grillos_bucle.wav 11,45 s estereo | Tarde 0,18, Madrugada 0 | 2D | si.
- LECHO dron | sintesis PA:362-369 | Sint/dron_bucle.wav 16 s | solo Madrugada 0,10, x (1 - 0,4 x techo) | 2D | si.
- MUSICA Calma | real, CC BY-SA | Musica/calma_pantano.ogg 125,5 s estereo 44,1 kHz, 5,1 MB | F:72, pide 0,30 -> suena 0,54 | 2D | si.
- MUSICA Tension | real | Musica/tension.ogg 123,7 s, 5,0 MB | F:282 (0,34 -> 0,61), F:401 (0,36 -> 0,65) | 2D | si.
- MUSICA Torre | real | Musica/calma_torre.ogg 110,8 s, 4,5 MB | J:780 (0,40 -> 0,72), F:599 (0,50 -> 0,90) | 2D | si.
- TELE con video: fuente propia «Altavoz tele» F:94-103 (3D 11 m), volumen 0,45 x VolumenVoces = 0. Hoy no hay video: Assets/StreamingAssets/Video solo contiene LEEME.txt.
- COMO ENTRA LA MUSICA: Musica(pista, volumen, segundos) S:236-266 multiplica el volumen por GananciaMusica = 1,8 (S:30, S:242) y lo recorta a 1; apaga la fuente activa y arranca la otra (Musica A/B, S:371-372) desde el principio del archivo, en bucle, con fundido lineal en los segundos pedidos. Pedir la misma pista solo cambia el volumen (S:243-247). Los .ogg van en streaming Vorbis (RecursosFogPostprocessor.cs:20-25).
- ORDEN DE LA MUSICA en la partida: Calma al empezar (F:72) -> ninguna al dormirse (F:214) -> Tension al concluir que es un apagon (F:282) -> ninguna al arrancar el generador (F:335) -> Tension cuando acaban de volver las luces (F:401) -> Torre (pista de CALMA) al llegar al pie de la torre (J:780) y ya no cambia durante la llamada, las camaras, la vuelta y Fred -> Torre mas alta sobre la tarjeta final (F:599). No hay mas llamadas a Musica.
- PISTAS DE TENSION que no son musica: lecho dron de madrugada (S:474); rachas y aullido cada 35-80 s (S:525-531); ramas cada 18-45 s (M:540-544); subsuelo bajo la torre (F:374); llamada de la emisora audible a 40 m (J:772); los golpes de susto Susto1/Susto2 (M:605, F:463, F:591); portazo solo (M:556); voz lejana tras encender (F:382).
- VOCES SINTETICAS y donde se apagan: VolumenVoces = 0 en S:31; se aplica a los emisores marcados como voz (S:179: TeleVoz, VozRadio, VozIntrusa) en S:451 y S:554, y al altavoz del video en F:102. Ningun otro script cambia VolumenVoces ni VolumenMusica (busqueda en Assets/*.cs). Queda fuera Efecto.VozLejana (S:664), que si suena.
- INTERIOR/EXTERIOR: M:484-493 llama a Interior(0 o 1) cada frame; solo cambia el volumen de los lechos (S:478-483) y baja el generador a mano (0,28). No hay filtro ni oclusion (comentario en M:483).
- IMPORTACION: RecursosFogPostprocessor.cs:14-37 actua sobre todo Assets/Resources/Audio/: /Musica/ = streaming Vorbis 0,6; nombre con «_bucle» = PCM descomprimido; el resto = ADPCM. Los .meta lo confirman (generador_bucle formato 0, madera_1 formato 2, tension loadType 2).
- RESPALDOS: si falta un archivo, Con() (S:629-633) usa la sintesis en ejecucion de S:604-622 (SintesisBosque.Golpe/Bucle/Voz o ProcAudio de Assets/Scripts/Puesto/PuestoCore.cs:94-154) y avisa una vez (S:577). MisionHecha, Sintonia, Dron, Reloj, Brasas, Racha, musica y lechos no tienen respaldo: se quedan en silencio.
- INVENTARIO por carpeta (tamano): Musica 3 .ogg = 14,6 MB; Ambiente 6 .wav = 5,1 MB (racha_1, racha_2 y aullido_tonal 972 KB cada uno, grillos 1010 KB, viento 873 KB, viento interior 273 KB); Sint 30 .wav = unos 4,3 MB (el mayor, dron 706 KB; voces 265-397 KB); Pasos 52 .wav = unos 0,47 MB (4-18 KB cada uno); Puertas 4 .wav = 0,38 MB (puerta_abrir 1,65 s, chirrido_corto_1 0,99 s, chirrido_corto_2 1,00 s, chirrido_largo 5,01 s); Sustos 2 .ogg = 0,23 MB.

## problemas
- Puerta, portazo y nudillos de Fred son el mismo clip sintetizado de 0,42 s (cuatro senos amortiguados + ruido, prepara_golpe_puerta.py:23-28) a tono 0,62 / 0,5 / 1 (S:647, S:649, S:665). Abrir y cerrar suenan identicos (PuertaAbatible.cs:32). Tres sucesos distintos, uno de ellos el climax (Fred llama), con un solo sonido artificial.
- Generador: bucle sintetico de solo 4 s (PA:319-330) que suena desde que arranca hasta el final a 0,55 y con 60 m de alcance (F:325-334). Es el sonido artificial mas expuesto y la repeticion cada 4 s se notara.
- Ramas: dos rafagas de ruido filtrado de 0,3 s (PA:553-566), sin variacion de tono (S:652 devuelve tono 1), cada 18-45 s durante toda la madrugada al aire libre (M:540-544). Sonaran a chasquido digital repetido, no a madera.
- Estatica de radio y llamada de emisora: bucles de 3 s; la estatica lleva 14 chasquidos en posiciones fijas (PA:336-339), asi que el patron se repite cada 3 s en el walkie (J:470) y en la emisora (F:373).
- Gasolina y tiron de arranque (PA:389-405) son ruido filtrado con tonos; son los dos gestos centrales de la mision del generador (GeneradorBosque.cs:34 y 39).
- Efecto.VozLejana es la voz sintetica mas tosca (diente de sierra modulado, SintesisBosque.cs:78-99), se genera en ejecucion y NO se apaga con VolumenVoces (S:664, disparo F:382 a volumen 1 y 60 m). Si a Josemi no le gustan las voces sinteticas, esta sigue sonando.
- VolumenVoces = 0 (S:31) deja la tele sin voz durante todo el informativo (emisor «tele» F:62, F:147: suena a volumen 0) y deja en silencio las llamadas por walkie y emisora (F:30). En el momento de la voz intrusa la estatica baja a 0 (F:455) y la voz esta muda (F:465): solo queda Susto2 a 0,3 (F:463).
- El mismo multiplicador silencia el audio del video del informativo: altavozTele.volume = 0,45 x VolumenVoces (F:102). Si se pone un video real con locucion real en StreamingAssets, saldra mudo.
- Musica: al llegar al pie de la torre se cambia Tension por la pista «Torre», que es calma_torre.ogg (S:252, J:780), y ya no hay mas cambios: la llamada, las camaras, la vuelta y la llegada de Fred transcurren con una pista de calma a 0,72. La pista de tension solo suena en dos tramos cortos (F:282 y F:401).
- GananciaMusica 1,8 se recorta a 1 (S:242-243 con Limpio): cualquier volumen pedido por encima de 0,556 satura. El final ya pide 0,50 -> 0,90 (F:599).
- Pasos: clips muy cortos (hormigon 0,10-0,11 s, madera 0,10-0,19 s segun cabecera WAV) recortados a -26 dB (PA:140-146, 157), en 2D y mono (S:122-142). Sonaran secos, tipo «tic». Ademas la fuente de pasos cambia de tono con PlayOneShot en marcha (S:141-142): corriendo sobre hojas (0,40 s, 3 pasos/s) la cola del paso anterior cambia de tono a mitad.
- Sin oclusion ni reverberacion: los pasos y golpes de Fred al otro lado de la puerta cerrada (J:275-279) suenan igual de nitidos que al aire libre; dentro de la cabana no cambia nada salvo el volumen de los lechos (S:478-483). Bosque.unity tiene 0 AudioReverbZone y no hay AudioMixer.
- Viento interior: bucle de 6,19 s para un lecho continuo bajo techo (S:304); toda la tarde se pasa dentro. Repeticion audible probable.
- Todo salvo la musica esta a 22 050 Hz con paso bajo a 10 kHz (PA:114, PA:124) y los efectos cortos ademas en ADPCM (RecursosFogPostprocessor.cs:31-35): contrasta con la musica a 44,1 kHz estereo y quita brillo a cualquier grabacion que se pase por el script.
- Archivos que viajan en el juego y nadie usa: Sint/explosion_lejana.wav (Efecto.Explosion sin llamadas), Puertas/puerta_abrir.wav y chirrido_largo.wav (ni siquiera estan en la tabla), chirrido_corto_1 y _2 (Efecto.PuertaChirrido sin llamadas). Unos 0,6 MB dentro de Resources.
- golpe_puerta.wav se genera con un guion aparte (tools/prepara_golpe_puerta.py) que no figura en la lista SINT de PA:577-580 ni en docs/entorno/ASSETS_EXTERNOS.md: la comprobacion de prepara_audio.py no lo vigila.
- Varias acciones no tienen sonido propio: puerta bloqueada (J:267-273, solo frase), cama, ventana, recoger objetos (clic generico J:162), cerrojo del final (clic de interruptor F:586). Daniel no tiene respiracion ni ropa.
- No hay control de volumen en el juego del bosque: AudioListener.volume solo se toca en Assets/Scripts/DanielRoom/DanielTerminal.cs:35 y Assets/Scripts/Puesto/PuestoCore.cs:21; VolumenMusica y VolumenVoces no los cambia nadie.
- Las rachas se lanzan con PlayOneShot de clips de 22 s (S:531): su volumen no sigue ya al techo una vez lanzadas y ApagarTodo del final (F:596) no las corta.

## puntosDeCambio
- 1. Sustituir una sintesis por una grabacion SIN tocar codigo: mismo nombre y misma carpeta (p. ej. Assets/Resources/Audio/Sint/generador_bucle.wav). Formato: WAV PCM 16 bit (mono si va en 3D; 22 050 o 44 100 Hz valen) u OGG. Resources.Load carga por ruta sin extension (S:571), asi que no puede haber dos archivos con el mismo nombre y distinta extension en la carpeta: si se cambia .wav por .ogg, borrar el antiguo y su .meta.
- 2. Bucles: el nombre debe llevar «_bucle» para importarse en PCM (RecursosFogPostprocessor.cs:26) y el archivo tiene que enlazar final con principio por si mismo: el juego solo activa AudioSource.loop (S:424), no cruza nada. Musica nueva: en Audio/Musica/ (streaming) y con el nombre de S:252 o anadiendo un valor a Pista.
- 3. Niveles para no rehacer la mezcla (los volumenes estan en el codigo): efectos con pico a -3 dBFS, lechos a RMS -24 dBFS, voces a -20 (PA:29-31, PA:584-586).
- 4. Riesgo de pisado: prepara_audio.py regenera siempre todo Sint/ (PA:611-612) y, con Blender, tambien Pasos, Ambiente, Puertas, Musica y Sustos (PA:609-610). Una grabacion puesta con el nombre de una sintesis se pierde si alguien relanza el guion. Mas seguro: carpeta nueva Assets/Resources/Audio/Real/ (el postprocesador ya cubre todo Audio/, linea 16) y en S:629-633 hacer que Con() pruebe primero «Audio/Real/<nombre>» y luego la ruta actual; asi la sintesis queda de respaldo y nada se rompe si falta el archivo.
- 5. Puertas: darles archivo propio en lugar de golpe_puerta desafinado. En S:647 y S:649 apuntar a rutas nuevas (p. ej. Audio/Puertas/puerta_cerrar y Audio/Puertas/portazo) con tono 1 y dejar «puerta» como respaldo; distinguir abrir de cerrar anadiendo un valor a BosqueJuego.Sonido (J:21, J:181-183) y usandolo en PuertaAbatible.cs:32 segun «abierta».
- 6. Golpes de Fred: sustituir Sint/golpe_puerta.wav por una grabacion de nudillos en madera de 0,3-0,5 s (el juego lo lanza dos veces: FredLlegada.cs:199-202 y F:556-558). Hacerlo despues del punto 5, o las puertas cambiaran a la vez.
- 7. Generador: grabacion de motor de gasolina en bucle de 10 s o mas con el mismo nombre; el arranque le baja el tono a 0,55 (F:330), lo que con una grabacion real funciona. Sustituir tambien generador_tiron.wav (0,7 s; se dispara a cada tiron, GeneradorBosque.cs:39) y gasolina.wav (2,4 s).
- 8. Ramas: anadir mas variantes ampliando RutasRama (S:307) y dar tono aleatorio en S:652 (hoy siempre 1).
- 9. Pasos: basta dejar archivos nuevos en Audio/Pasos/ con prefijo madera_, madera_b_, metal_, metal_b_, grava_, hojas_ u hormigon_ seguido de numero (S:708-719); se cargan todos solos con LoadAll (S:700). Otros prefijos se ignoran. Para la cola cortada, subir max_s y cola en PA:150-157 o usar pisadas ya sueltas.
- 10. Estatica, llamada de emisora y viento interior: alargar los bucles (10 s o mas) con el mismo nombre; ninguna duracion esta fijada en el juego.
- 11. Voces: decidir primero (ver dudas). Si se quiere tele con sonido sin recuperar las voces sinteticas, separar el multiplicador del video en F:102 de VolumenVoces; si VozLejana sobra, quitar F:382 o pasarla por VolumenVoces en S:664.
- 12. Musica del tramo final: en J:780 dejar Tension (o no cambiar de pista) y reservar calma_torre para la tarjeta final (F:599); anadir una entrada de musica en LlegaFred (F:536-561) si se quiere subida antes de los golpes.
- 13. Interior creible: un AudioLowPassFilter en las 8 fuentes 3D (S:410-419) y en los emisores exteriores, activado desde Interior() (S:292) cuando Daniel esta bajo techo; y un AudioReverbFilter suave en la fuente de pasos dentro de la cabana. Todo en BosqueSonido, sin tocar el constructor.
- 14. Limpieza: quitar de Resources los 5 archivos sin uso (explosion_lejana, puerta_abrir, chirrido_largo, chirrido_corto_1 y _2) o volver a usarlos; anadir golpe_puerta y cada grabacion nueva, con origen y licencia, a docs/entorno/ASSETS_EXTERNOS.md.

## riesgos
- Comprobacion de Play: BosqueComprobacion.cs:149-150 exige que carguen Audio/Sint/generador_bucle, Audio/Sint/golpe_puerta, Audio/Pasos/madera_1, Audio/Ambiente/viento_bucle y Audio/Musica/tension. Si se renombran o se mueven a otra carpeta sin dejar el original, la comprobacion falla.
- Nombres: el juego carga por ruta literal (S:252, S:302-308, S:641-687). Un archivo con otro nombre no suena y solo deja un aviso en consola (S:577); los que no tienen respaldo se quedan en silencio.
- Dos archivos con el mismo nombre y distinta extension en la misma carpeta de Resources: carga ambigua.
- Relanzar tools/prepara_audio.py o tools/prepara_golpe_puerta.py pisa las grabaciones que compartan nombre con una sintesis.
- golpe_puerta.wav es compartido por puerta, portazo y nudillos: cambiar ese archivo cambia los tres sonidos a la vez, y dos de ellos con el tono bajado (0,62 y 0,5).
- Duraciones con tiempos alrededor: sintonia (F:146 espera 3,6 s), golpes de Fred (0,45 s entre los dos, F:557; FredLlegada.cs:52-53), luces que vuelven (una cada 0,45-0,9 s, F:363: un clip largo se solapa hasta agotar las 8 fuentes 3D, S:99-106).
- Subir VolumenVoces por encima de 0 devuelve de golpe las tres voces sinteticas en tele, walkie y emisora.
- Un bucle real que no enlace bien dara un chasquido en cada vuelta: el codigo no lo corrige.
- Archivos estereo en fuentes 3D: Unity los espacializa mezclados; mejor mono para todo lo que se lanza con SonarEn o Emisor con alcance.
- El constructor (Assets/Editor/Entorno/*.cs) no toca el sonido: salvo RecursosFogPostprocessor y BosqueComprobacion no hay referencias a audio, asi que reconstruir la escena no afecta. La musica y los sustos son CC BY-SA (ASSETS_EXTERNOS.md:58-60): mezclar o sustituir no cambia esa obligacion mientras sigan dentro.

## dudasParaJosemi
- Voces: hoy estan mudas las de la tele, el walkie y la emisora. ¿Se quedan en silencio con subtitulos, se sustituyen por grabaciones reales (locutor, cabo) o por un murmullo de radio sin voz? La voz lejana del bosque (F:382) sigue sonando: ¿se quita?
- ¿Se quiere que la tele del informativo tenga sonido (sintonia, locucion) aunque las demas voces sigan mudas? Si llega un video real, hoy saldria mudo.
- Musica desde la torre hasta Fred: ahora suena una pista de calma. ¿Se prefiere tension, silencio, o subir solo cuando llega Fred?
- ¿Las grabaciones nuevas se bajan de bancos libres (CC0, tipo Freesound) o las grabas tu? Bajar archivos necesita tu permiso expreso y apuntar la licencia.
- ¿El sonido «de cinta» (22 kHz, mono, apagado) es parte de la estetica retro o se prefiere mas limpio para las grabaciones nuevas?
- La musica y los golpes de susto son CC BY-SA (obliga a compartir igual si se vende). ¿Se mantienen?
- ¿Las puertas deben volver a tener algun sonido de bisagra suave, o solo pestillo y golpe de hoja?

## sinComprobar
- No he oido ningun sonido: todo lo de «sonara artificial», «se notara el bucle» o «seco» sale de leer como esta sintetizado o troceado y de las duraciones de cabecera.
- No he medido picos ni RMS de los archivos; solo tamano y duracion de cabecera WAV/OGG.
- No he abierto Unity: que los clips esten importados y carguen se deduce de los .meta, no de una ejecucion.
- No he comprobado si los eventos de animacion «Golpe» de Fred llegan a dispararse o si actua el respaldo por tiempo (FredLlegada.cs:192-203).
- No he mirado la carpeta de originales Desktop/thefogjuego/AssetsDescargados (fuera del proyecto) ni que sonidos del pack quedan sin usar que pudieran servir (pisadas de barro y escalera, gruñidos).
- No he leido RELEVO.md ni otros documentos por si hay tareas de sonido apuntadas.
- Que el pack horror_sfx este generado con IA lo dice ASSETS_EXTERNOS.md:13; no lo he verificado en su pagina.

## archivosClave
- C:\Users\josem\Desktop\Proyectos\TheFogJuego\THE FOG\ProyectoUnity\Assets\Scripts\Entorno\BosqueSonido.cs [30-31 (volumenes globales), 236-266 (musica), 471-483 (lechos), 606-622 (respaldos), 636-690 (tablas), 695-728 (pasos)] — Gestor unico. Tablas Efecto->clip y Bucle->clip, niveles de lechos, musica, pasos, VolumenVoces/GananciaMusica
- C:\Users\josem\Desktop\Proyectos\TheFogJuego\THE FOG\ProyectoUnity\Assets\Scripts\Entorno\SintesisBosque.cs [57-99] — Sintesis en ejecucion de respaldo; hoy solo suena Voz() (VozLejana)
- C:\Users\josem\Desktop\Proyectos\TheFogJuego\THE FOG\ProyectoUnity\Assets\Scripts\Entorno\BosqueJuegoFases.cs [27-42, 53-72, 94-103, 144-178, 214-243, 282, 325-401, 430-494, 525-599] — Casi todos los disparos por fase: emisores, musica, voces por radio, generador, llamada, Fred, final
- C:\Users\josem\Desktop\Proyectos\TheFogJuego\THE FOG\ProyectoUnity\Assets\Scripts\Entorno\BosqueJuego.cs [176-190, 225-257, 275-281, 320-345, 469-479, 772-780] — Puente Sonido->Efecto, acciones, walkie, monitor, golpes y pasos de Fred, musica de la torre
- C:\Users\josem\Desktop\Proyectos\TheFogJuego\THE FOG\ProyectoUnity\Assets\Scripts\Entorno\BosqueJuegoMundo.cs [424-425, 484-493, 499-530, 540-605] — Apagon, interior/exterior, pasos de Daniel y superficie, ramas, portazo, silueta
- C:\Users\josem\Desktop\Proyectos\TheFogJuego\THE FOG\ProyectoUnity\tools\prepara_audio.py [165-212 (del pack), 318-566 (sintesis), 570-586 (listas de comprobacion), 608-612 (ejecucion)] — Genera Sint/ con numpy y, con Blender, trocea el pack a Pasos/Ambiente/Puertas y copia musica y sustos. Reescribe todo lo que genera
- C:\Users\josem\Desktop\Proyectos\TheFogJuego\THE FOG\ProyectoUnity\tools\prepara_golpe_puerta.py [18-32] — Sintetiza Sint/golpe_puerta.wav (no esta en prepara_audio.py ni en ASSETS_EXTERNOS.md)
- C:\Users\josem\Desktop\Proyectos\TheFogJuego\THE FOG\ProyectoUnity\Assets\Editor\Entorno\RecursosFogPostprocessor.cs [14-37] — Ajustes de importacion por carpeta y por «_bucle» en el nombre
- C:\Users\josem\Desktop\Proyectos\TheFogJuego\THE FOG\ProyectoUnity\Assets\Editor\Entorno\BosqueComprobacion.cs [149-150] — La comprobacion exige que carguen 5 rutas de audio concretas
- C:\Users\josem\Desktop\Proyectos\TheFogJuego\THE FOG\ProyectoUnity\docs\entorno\ASSETS_EXTERNOS.md [13-15, 25-31, 58-60] — Origen y licencia de cada pack; el de efectos esta generado con IA; la musica es CC BY-SA
- C:\Users\josem\Desktop\Proyectos\TheFogJuego\THE FOG\ProyectoUnity\Assets\Scripts\Entorno\FredLlegada.cs [49, 63-67, 192-216, 242-246] — Emite AlPaso cada 0,72 m y AlGolpe; no reproduce sonido
- C:\Users\josem\Desktop\Proyectos\TheFogJuego\THE FOG\ProyectoUnity\Assets\Scripts\Puesto\PuestoCore.cs [94-154] — ProcAudio: segunda capa de respaldo sintetico (clic, pitido, zumbido, paso, golpe)
- C:\Users\josem\Desktop\Proyectos\TheFogJuego\THE FOG\ProyectoUnity\Assets\Resources\Audio [] — 95 archivos de sonido en 6 carpetas: Ambiente, Musica, Pasos, Puertas, Sint, Sustos
