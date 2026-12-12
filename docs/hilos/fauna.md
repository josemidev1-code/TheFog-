# Hilo «Fauna»: la vida del lugar, las sombras de animales y la ventana

Rama `claude/desarrollo`, 2/12/2026. Manda `docs/coordinacion/guion/FAUNA.md`, con `SONIDO_Y_SILENCIO.md` (regla 10) y
`CALIDAD.md` §3. Aclaración de Josemi durante el encargo: **los sonidos de vida y los de los animales suenan aunque haya
música de juego**. Nada de esto mira la música.

> **Qué se ha comprobado y qué no.**
> | | |
> |---|---|
> | Código escrito | Todo lo de este informe: apartados 1, 2 y 3 de FAUNA.md |
> | Compilado | Contra esbozos de UnityEngine: `bash tools/fauna/comprobar.sh` compila los scripts del juego más `Fauna/`. También pasan `tools/vistas`, `tools/infectados`, `tools/sonido` y `tools/menu`, todos en TODO BIEN. Los esbozos no son el compilador de Unity |
> | Probado con .NET | La lógica entera en `tools/fauna/PruebaFauna`, con 200 semillas. Cubre qué suena en cada lugar y hora, que calla en el hueco, con un cazador y con niebla 3 o más, que tarda en volver, que nunca suenan dos iguales seguidos, la memoria por id y el aullido una sola vez. También la frecuencia de las sombras, que nunca se acercan ni se ven a menos de 25 m, que la ambigua nunca salta, y la ventana. Las siluetas se dibujan de verdad en `tools/fauna/siluetas.png` y las he mirado: FAUNA BIEN |
> | **Probado en Unity** | **Nada.** Nadie ha oído ni visto nada. El encuadre, el tamaño de las sombras en la niebla, el shader y los volúmenes son la intención, no algo comprobado |

---

## 1. Qué cambia para quien juega

### 1.1 Cada lugar suena a lo que es (apartado 1)
- Según dónde esté Daniel, suena de vez en cuando un sonido de vida. Los lugares son la cabaña y el claro (a menos de 32 m de la casa), el bosque y el sendero, la torre y Valdara. Depende también de la hora (fase del motor; en el prólogo, el momento de `BosqueSonido`), la niebla y el día.
- Cada sonido sale de un punto real del mundo, a distancia variable. Los pájaros y los búhos suenan en las copas; el jabalí y el zorro, a ras de suelo. Lo que pisa hojas se mueve entre pisada y pisada.
- Nunca suena dos veces seguidas el mismo sonido ni el mismo clip, y cada id tiene su memoria (de 40 s a 10 min).
- Desde dentro de la cabaña se oye lo de fuera, más flojo (×0,55) y más espaciado (×1,4). El paso bajo lo pone el espacio acústico.
- Ritmo, con los datos de ahora: de mañana, uno cada 35 s más o menos; de tarde, cada 43 s; de noche, cada minuto. Los clips que hay hoy dan menos, porque faltan muchos animales (ver 4).
- **Se calla**:
  - en el hueco del director de silencio (`Silencio.FactorHueco` por debajo de 0,92);
  - con un cazador a menos de 45 m, uno a punto de soltarse o uno en la puerta (`DirectorCazadores.CazaCerca`);
  - con niebla 3 o más. Ahí solo queda, junto a la cabaña, alguna rama rota cerca, muy de tarde en tarde. En el bosque y en Valdara no queda nada.

  Cuando lo que la calló se va, la vida tarda **25–50 s** en volver. El jugador aprende que el bosque callado es mala señal.
- **No gasta** el presupuesto de inquietantes del director de silencio.

| Lugar | Mañana / día | Tarde | Noche / madrugada | Niebla 3+ |
|---|---|---|---|---|
| Cabaña y claro | pájaros (carbonero, arrendajo), viento en las copas, piña, ramas, corzo que ladra | cuervos, el primer búho, rama rota, corzo, jabalí, viento | búho real, cárabo, zorro que chilla, algo grande que pisa hojas (desde el día 1), rama rota, jabalí | solo `rama_cerca_niebla` (cada ≥ 7 min, y 2 de cada 3 turnos en nada) |
| Bosque, sendero | pájaros, picapinos, corzo que ladra, arroyo, piña, viento | cuervos, viento, rama rota, jabalí, corzo | búho, búho real, jabalí, ramas, rama rota, **aullido lejano (una vez por partida, desde el jueves)** | nada |
| Torre | viento en la estructura, racha contra la cabina, chapa que se dilata | viento, racha, metal que cruje con el frío | viento, racha, metal que cruje | nada (el zumbido ya lo ponen los emisores de `BosqueSonido`) |
| Valdara | perro lejos, gallo a deshora, gotas de canalón, contraventana | campana, perros que se contestan, canalón, gallo | perros que ladran y callan de golpe; un perro solo que se corta (después, 40–90 s sin nada) | nada |

**Lo que ya sonaba y ahora suena aquí**, para no duplicar. Se hace en tiempo de juego y no se toca el JSON de nadie:
- En el catálogo del director de silencio, `perro_lejano`, `arbol`, `racha` y `metal_torre` pasan a peso 0 (`cederDelSilencio`).
- En Valdara, `PuntosAmbiente` deja de soltar `perro_lejano` (`cederPuntos`).
- `"activo": false` en `fauna.json` lo devuelve todo como estaba.
- Las ramas y crujidos del prólogo de `BosqueJuegoMundo` ya estaban apagados por el director de silencio; no los he tocado.

### 1.2 Animales que se ven de lejos, como sombras (apartado 2)
- **Qué son.** Siluetas planas, casi negras, con el contorno difuminado y comido a trozos por ruido (más abajo, en las patas: la niebla se pega al suelo). Miran siempre a la cámara y solo giran en vertical. Cambian entre 2 y 4 posturas, como una sombra chinesca. Las dibuja el código; se ven en `tools/fauna/siluetas.png`.
- **Dónde y cuándo salen:**
  - Solo fuera: bosque, claro y sendero (nunca en la torre ni en Valdara).
  - Solo con niebla 1–2 para los animales de verdad.
  - Siempre a más de 25 m (entre 25 y 28 m se desvanecen).
  - De espaldas a la luz: del lado del sol o de la luna, dentro del campo de visión (±55°) y sin nada delante.
  - En el claro, solo en la linde (de 12 a 48 m de la casa).
- **Nunca se acercan.** Su paso nunca reduce la distancia a Daniel; la prueba lo comprueba fotograma a fotograma. Si Daniel se acerca a menos de 29 m o camina hacia ellas, se van o se pierden en la niebla.
- **Frecuencia** (por semilla de la partida: la misma partida, en la misma fase, saca la misma serie): unas **3,4 por hora** fuera, en el mejor caso. Con lo que se está fuera en una fase, una o ninguna.

| Animal | Cuándo | Qué hace | Suena |
|---|---|---|---|
| Corzo | mañana, tarde | Cruza de lado, se para, levanta la cabeza, **mira a Daniel unos 2 s** (1,8–2,3), salta hacia el bosque y se desvanece | `corzo_ladra` al saltar |
| Jabalí (1–3; los rayones, más pequeños) | tarde, noche | Hoza 7–15 s con el hocico en la tierra; se va trotando si Daniel se acerca o al acabar | `jabali_hoza`, y al irse `algo_pisa_hojas` |
| Zorro | tarde, noche (claro) | Cruza rápido y bajo, junto a la furgoneta si se puede | — |
| Lobo (uno, una vez por partida, desde el jueves) | noche, madrugada | Quieto en lo más alto (la loma), con la cabeza hacia Daniel, 5–9 s; gira la cabeza; se va andando | nada |
| Búho | noche | En lo alto de un poste del tendido a la vista; gira la cabeza cada pocos segundos | `buho_real` |
| Cuervos (6–11) | tarde, si Daniel anda | Salen de golpe de las copas y se alejan subiendo | `cuervos_tarde` |

**La ambigüedad.** Desde el viernes (día 2 o más), de noche y con niebla 2 o más, el 35 % de las apariciones son la silueta del corzo que **no salta**:
- Al empezar a mirar, pide el hueco al director de silencio (`HuecoAntes(2 s, "silueta")`). El mundo se calla y la vida del lugar con él.
- Cuando acaba la mirada, se queda. Si Daniel aparta la vista, en menos de 0,3 s ya no está. Si la mira todo el rato (5–11 s), se la come la niebla. Si va hacia ella, desaparece (de golpe si no la mira).
- No suena, no ataca y no se aclara nunca: es la misma silueta del corzo, con la misma postura.
- Con niebla 3 o más ya no salen animales de verdad. La ambigua sí puede salir (unas 1,1 por hora).

### 1.3 Por la ventana (apartado 3)
- **Cómo entran en la foto.** La foto real de la ventana (vistas 2) gana una capa de animales:
  - Las mismas siluetas, colocadas en su sitio real del claro solo durante el fotograma de la foto y quitadas después, como la figura.
  - El claro levantado se pinta bajo la niebla de la foto; los ojos del zorro, encima.
- **Qué sale y cuándo.** Lo eligen la hora y la semilla: mirar dos veces en la misma fase da lo mismo, salvo lo que solo está «al abrir».

| Qué | Cuándo | Prob. por fase |
|---|---|---|
| Corzo junto a la furgoneta, mirando (postura alerta), **solo al abrir**, con «Hay un corzo junto a la furgoneta. Me mira como si el intruso fuera yo.» | mañana | 0,3 |
| Corzo en la linde | mañana, día | 0,25 |
| Jabalíes (2–4) hozando junto a la furgoneta | tarde | 0,3 |
| **El claro levantado** (terrones y manchas oscuras junto a la furgoneta) | la mañana siguiente a una tarde con jabalíes | siempre |
| Dos ojos verdes a ras de suelo, al borde de la luz del porche, **solo al abrir** (en la segunda mirada se han ido) | noche, con la bombilla del porche encendida | 0,3 |
| Búho en el poste de la luz | noche | 0,25 |
| **Ningún animal** | noche, sin luz y con niebla 2 o más | — |

- Con la figura («Alguien») en el claro, o justo después de que se vaya, no hay ningún animal.
- La línea del corzo sustituye a la de `ventana.json` solo si pesa más (prioridad 45). Pesa más que el tiempo, la niebla y la bombilla. Pesan más que ella la figura, las huellas, la manta, el perro, la lámpara de Fred, las tejas y el convoy.
- **En el prólogo** la ventana sale sin animales, porque no pasa por la capa.

---

## 2. Cómo está montado

```
Assets/Scripts/Fauna/Nucleo/          C# puro, sin UnityEngine (lo prueba tools/fauna)
  DatosFauna.cs        las clases de fauna.json y su validación
  NucleoVida.cs        el paisaje sonoro: turno, candidatos, nunca dos iguales, memoria, calla y vuelve
  NucleoSiluetas.cs    PlanSiluetas (cuándo y cuál, por semilla; la ambigua) y MaquinaSilueta (el comportamiento en el
                       suelo: nunca se acerca, no se ve a menos de 25 m, se va)
  FaunaVentana.cs      ComposicionFaunaVentana (qué sale en la ventana) y AzarFauna (azar estable)
Assets/Scripts/Fauna/                 componentes de Unity
  VidaDelLugar.cs      se instala sola; lee el momento, hace sonar, suelta las sombras, cede lo duplicado
  SiluetaAnimal.cs     el plano, el material, las texturas con mipmaps, el giro a cámara, la visibilidad
  DibujoSiluetas.cs    las siluetas dibujadas por código (sobre el Lienzo de vistas 2)
  CapaFaunaVentana.cs  la capa de la ventana (ICapaVentana)
Assets/Scripts/Vistas/GanchosVentana.cs  el gancho de la foto para otras capas (nuevo, del hilo fauna)
Assets/Resources/Fauna/fauna.json        todo ajustable
tools/fauna/                             PruebaFauna, ComprobarUnity, comprobar.sh, siluetas.png
```

**Cambios en archivos compartidos**, mínimos y marcados `// Hilo fauna:`:
- `Infectados/DirectorCazadores.cs`: `public static bool CazaCerca(Vector3, float)`. Solo lee: sueltos cerca, uno por soltar o la bandera `cazador_en_puerta`.
- `Sonido/PuntosAmbiente.cs`: `public static HashSet<string> Cedidos` y una línea que salta los cedidos.
- `Vistas/EngancheVistas.cs` (`MirarPorLaVentana`): llama a `GanchosVentana.Animales.Preparar` y, si su línea pesa más, la usa.
- `Vistas/EngancheVistas2.cs` (`FotoVentana`): pone y quita los animales con la figura, y pinta debajo y encima de las capas del guion.

**Una vez por partida** (el aullido, el lobo): con motor, se apunta con la bandera `fauna_<id>`. Es la gramática del contrato; `IEstadoPartida` no cambia. Así se guarda con la partida. Sin motor, vale para la sesión.

**El material de las sombras** es `Universal Render Pipeline/Particles/Unlit` transparente, con los mismos ajustes que la niebla de la pista del constructor del bosque (así la variante entra en la compilación), y lleva la niebla de la escena. Si no está, usa `Sprites/Default` y el script mezcla el color con el de la niebla a mano.

**`fauna.json`** tiene tres partes:
- **`sonido`**: intervalos, multiplicadores por hora, dentro, `nieblaCalla`, `radioCazador`, `vueltaMin/Max`, `umbralHueco`, `cederDelSilencio`, `cederPuntos` y la lista `sonidos`. Cada sonido lleva:
  - `id`, `que`, `lugares`, `horas`, `clips` (cada ruta se prueba tal cual y con `_1`…`_9`) y `peso`;
  - `distancia`, `altura`, `volumen`, `tono`, `alcance`;
  - `veces`, `cada`, `paso`, `memoria`;
  - `conNieblaAlta`, `soloNieblaAlta`, `unaVezPorPartida`, `diaMin`, `silencioTras`.
- **`siluetas`**: frecuencia, `distanciaMinima` (25, la valida), `distanciaHuida`, niebla, la ambigua (`ambiguaDiaMin`, `ambiguaHoras`, `ambiguaNieblaMin`, `probAmbigua`, `ambiguaQueda`), `mirada` y los animales.
- **`ventana`**: los animales del claro, `nieblaSinAnimales` y `lineaClaroLevantado` (vacía: ver 5).

---

## 3. Cómo probarlo en Unity, paso a paso

Con auriculares. No hace falta reconstruir ninguna escena: todo se crea en Play. La consola escribe cada decisión con el
prefijo `[Fauna]` (suena, calla, espera, sombra, ventana).

1. **Compilar.** Abrir el proyecto. Unity genera los `.meta` de `Scripts/Fauna/`, `Vistas/GanchosVentana.cs` y `Resources/Fauna/fauna.json`. No debe haber errores en la consola. Si hay errores en `Fauna/`, son míos: apuntar archivo y línea.
2. **Bosque, Play.** En la jerarquía (DontDestroyOnLoad) debe aparecer «Vida del lugar (fauna)».
   - Avisos `[Fauna] Falta el sonido …`: salen una vez por clip que falta, y es lo esperado (ver 4).
   - Menú ⋮ del componente → «Escribir el momento en la consola»: el lugar, la hora, la niebla y lo que puede sonar.
3. **Escuchar la vida del lugar** en el claro, de tarde.
   - Debe oírse, de vez en cuando, una rama en la linde, el viento en las copas y algo que pisa hojas (de noche, desde el día 1), siempre desde un sitio.
   - «Probar: un sonido de vida ya» adelanta el turno.
   - *Escuchar:* que no tape el tono de habitación y que no parezca un bucle.
4. **Que se calle.**
   - En el `DirectorSilencio`, «Probar: hueco antes (3 s)»: la consola dice `calla · hueco` y luego `la vida vuelve en N s` (25–50).
   - Con niebla 3 o más (días), el bosque debe quedarse mudo. *Juzgar* si da miedo o parece un fallo; si parece un fallo, subir `nieblaCalla` a 4.
5. **Sombras.** Salir al claro o al sendero con niebla 1–2.
   - «Probar: cada animal, uno tras otro» suelta los seis a 34–58 m, en el campo de visión. **Comprobar**:
     - que se ven como sombras, no como recortes de papel;
     - que la niebla se las come;
     - que el tamaño encaja (corzo 1,15 m, jabalí 0,85 m, zorro 0,5 m, lobo 0,95 m, búho 0,55 m, cuervo 0,35 m);
     - que caminan de perfil hacia donde van;
     - que se van al acercarse.
   - Andar hacia una: debe irse antes de los 25 m.
   - Si se ven demasiado nítidas o demasiado negras: el color es `DibujoSiluetas.Sombra` y el borde, `Deshacer`.
6. **La ambigua.** «Probar: la sombra ambigua ya» saca la silueta del corzo a 38 m.
   - Cruza, se para, mira y el mundo se calla.
   - No salta. Apartar la cámara: al volver, ya no está.
7. **La ventana (días).** Mirar por la ventana:
   - por la mañana, hasta que salga el corzo junto a la furgoneta con su línea (la consola dice `Ventana (…): corzo_furgoneta`);
   - de tarde, los jabalíes;
   - a la mañana siguiente, el claro levantado;
   - de noche con la bombilla encendida, los ojos (que en la segunda mirada se han ido);
   - de noche sin bombilla y con niebla, nada.

   **Comprobar** que las siluetas quedan en el claro y no detrás de la cámara ni dentro de la furgoneta. Si no, ajustar `Sitio` en `CapaFaunaVentana.cs`.
8. **Valdara.** Perros lejos y canalón de día. De noche, perros que ladran y se cortan, y después un rato sin nada.
9. **Prueba automática** `THE FOG → Bosque → 4`: debe pasar igual. Fauna no bloquea nada ni toca la interfaz.

---

## 4. Los sonidos que faltan (no he descargado ni generado audio)

Hoy suenan 17 de los 33 sonidos de vida, con los clips que ya hay en `Resources/Audio/`: ramas, hojas, viento, racha, metal, gotas, persiana y perro lejano. Los demás quedan **mudos** hasta que exista el archivo.

Hacen falta grabaciones mono, CC0 o propias, de 1 a 4 s, varias tomas por animal (`_1`, `_2`, …). Van en `Assets/Resources/Audio/Real/`:

| Archivo | Para qué |
|---|---|
| `buho_real_N` | Búho real: dos notas graves (noche, claro y bosque; y la silueta del búho) |
| `carabo_N` | Cárabo: el ulular largo (noche, claro) |
| `buho_N` | El primer búho de la tarde y el búho del bosque (`BosqueSonido` ya busca `Real/buho`) |
| `zorro_N` | Zorro que chilla lejos (noche) |
| `corzo_ladra_N` | Corzo que ladra (día y tarde; y el corzo que salta) |
| `jabali_N` | Jabalí que hoza y gruñe bajo (tarde y noche; y la silueta) |
| `cuervos_N` | Cuervos que se llaman (tarde; y la bandada) |
| `carbonero_N`, `arrendajo_N` | Pájaros de día, raros, lejanos y pocos |
| `picapinos_N` | Pájaro carpintero lejos |
| `pina_cae_N` | Una piña que cae entre las ramas |
| `arroyo_N` | El arroyo, abajo (tomas sueltas, no bucle) |
| `aullido_lejano_N` | Un aullido muy lejano, una vez por partida |
| `gallo_N` | Un gallo a deshora (Valdara) |
| `campana_iglesia_N` | La campana dando la hora (Valdara, tarde) |
| `aleteo_N` (opcional) | El aleteo de la bandada, no está en los datos todavía |

## 5. Para el coordinador

- **Líneas que faltan en el guion.** FAUNA.md solo da la línea del corzo. Para el claro levantado, los ojos del zorro y la noche sin animales **no he inventado nada**: son solo imagen. Si se quiere que Daniel diga algo, la línea va en `fauna.json` (`ventana.lineaClaroLevantado`, `linea` de cada animal).
- **Prioridad de la línea del corzo:** 45. Si el guion quiere que pese más que las huellas o la manta, se cambia en el JSON.
- **Decisiones mías sobre el guion** (para que Josemi las vea):
  - La torre no repite el zumbido, porque ya suena por sus emisores.
  - «Algo grande que pisa hojas» solo desde el jueves.
  - La rama cerca con niebla, como mucho cada 7 minutos.
  - La ambigua también sale con niebla 3+, cuando ya no hay animales de verdad.
  - Los ojos del zorro solo en la primera mirada («se van»).
  - El lobo y el aullido, una vez por partida con bandera del motor.
- **Vistas 2.** He añadido `GanchosVentana.cs` en su carpeta y dos enganches marcados. No cambia nada si nadie se engancha.
- **Sonido.** No toco `silencio.json`: cedo cuatro inquietantes en tiempo de juego. Si el hilo de sonido prefiere quitarlos del JSON, `cederDelSilencio` puede quedarse vacío.

## 6. Riesgos

- **Nada visto ni oído.** Lo más arriesgado:
  - que las siluetas de cerca de 30 m se lean como recortes (el borde y la niebla del shader deberían evitarlo);
  - que la variante transparente del shader de partículas no entre en la compilación si se quita la niebla de la pista del constructor;
  - que la vida del lugar con todos los clips sea demasiada para «el silencio es la base». Los intervalos están en el JSON.
- **El lugar** se decide por distancias de `MundoBosque` (casa, torre) y por el espacio acústico. Un sitio raro (el cuartel, el borde del mapa) puede caer en «bosque».
- **De espaldas a la luz** usa `RenderSettings.sun`. Sin luz principal, la sombra sale delante de Daniel.
- **Visibilidad**: un rayo cada 0,25 s. Si la vegetación no tiene colisiones, una sombra puede salir detrás de un árbol.
- **La ventana**: los sitios (`linde`, `furgoneta`, `poste`) son geometría del claro, sin probar con la cámara real. El búho busca los objetos «Luz poste N»; si no están, va a una altura supuesta de 7,4 m.
- **Valdara sin motor**: «tarde» siempre, como el director de silencio.
- No he cambiado el contrato `IEstadoPartida`, ni escenas, ni `.meta`, ni nada de `Menu/` ni de `Sonido/Musica/`.

## 7. Segunda pasada a las siluetas (3/12/2026)

Josemi pidió mejorar los diseños de los animales. Las siluetas que usa el juego son los PNG de `Assets/Resources/Fauna/Siluetas/`, trazados con curvas en `tools/fauna/arte/animales.py`. El dibujo por código de `DibujoSiluetas.cs` solo entra si falta un PNG. He redibujado los seis con proporciones de su anatomía (hoja de revisión: `tools/fauna/arte/hoja.png`):

- **Corzo:** tronco más corto y hondo, con la grupa más alta que la cruz. Cuello grueso, cabeza de cuña corta, orejas grandes y cuernas de tres puntas. En las patas de atrás se marca el corvejón con la caña vertical.
- **Jabalí:** todo el peso delante, con una crin en mechones que abulta la cruz (antes parecía una sierra). Cuña larga con el disco del hocico, colmillo, patas cortas de caña fina.
- **Zorro:** ahora trota en diagonal en vez de galopar, porque «cruza» a 2 m/s. Patas menos de alambre, cola gruesa y baja.
- **Lobo:** más alto de patas, pecho hondo y cintura recogida. Al andar lleva la cabeza baja, a la altura del lomo. Cola espesa que cuelga hasta el corvejón y pelo de la cruz sin dientes de sierra.
- **Búho real:** ya no parece un gato. No tiene cuello, la cabeza es ancha y de tapa plana, y los penachos salen de las esquinas de la frente hacia fuera. Cuerpo de escudo, cola y garras en el canto del poste.
- **Cuervos:** antes se veían de perfil y parecían patos. Ahora se ven desde abajo, que es como se ve pasar una bandada por encima: alas anchas con las primarias abiertas como dedos, cabeza con el pico grueso y cola en abanico. Como el dibujo es ahora más ancho, en `fauna.json` el `alto` de los cuervos pasa de 0,35 a 0,7, que da unos 0,9 m de envergadura.

Mismo lienzo (256 × 192) y mismos nombres de archivo: Unity los reimporta con sus `.meta` de siempre. Para regenerarlos: `cd tools/fauna/arte && python3 hoja.py ../../../Assets/Resources/Fauna/Siluetas`.

**Estado:** dibujado y revisado en imagen; `tools/fauna/comprobar.sh` en verde. **No visto en Unity.** Hay que comprobar en Play, con niebla 1–2, que los cuervos a 6–10 m de altura se leen como bandada y que el búho encaja en lo alto del poste.
