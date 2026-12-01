# Hilo motor: estado de partida y cartas de evento

Rama `claude/motor-eventos`. Escrito el 1/12/2026 sin Unity: el núcleo está compilado y simulado con .NET 8, y los scripts de Unity solo se han comprobado contra stubs. **Nada de esto se ha abierto en Unity.** El apartado 8 dice qué queda por comprobar.

## 1. Arquitectura

```
Assets/Scripts/Partida/
  Contrato/IEstadoPartida.cs     (compartido, sin tocar)
  Nucleo/                        C# puro, sin UnityEngine: lo compilan Unity y el simulador
    DatosPartida.cs              clases de datos de los JSON (cartas, vecinos, reglas, textos, diario)
    Gramatica.cs                 lee efectos y condiciones (contrato + extensiones del motor)
    EstadoPartida.cs             implementa IEstadoPartida: medidas, recursos, banderas, niebla, día, fase, vecinos
    AzarPartida.cs               System.Random con semilla y número de tiradas (se puede repetir)
    CatalogoPartida.cs           datos cargados + Validar()
    BarajaEventos.cs             elige cartas por peso y aplica opciones
    PuertaNoche.cs               visitantes, señales, comprobar, abrir / manta / no abrir
    MotorPartida.cs              fases del día, madrugada, registro de acciones, eventos C#
    PartidaGuardada.cs           formato de guardado (versión 1)
  CargadorPartida.cs             Resources + JsonUtility; guardar y cargar en persistentDataPath
  ArranquePartida.cs             MonoBehaviour: crea el estado y lo registra en ServicioPartida.Estado
  DepuracionPartida.cs           panel IMGUI de depuración (F9)
  Editor/MenuPartida.cs          menús «THE FOG → Partida → …»
Assets/Resources/Cartas/*.json   una carta por archivo; _motor.json = reglas, textos del motor y diario
Assets/Resources/Vecinos/*.json  un vecino por archivo
tools/simulador_partida/         Nucleo (comprueba netstandard2.1 y C# 9), ComprobarUnity (stubs), Simulador
```

**Sin actos: días y estado de Daniel.** El juego va del miércoles 11 por la noche al lunes 16. La noche del 11 es la primera entrega (escena del bosque). El motor empieza el jueves 12, día 1, a las 04:30, con Fred en el porche (`fred_porche`), y termina en la madrugada del lunes 16, día 5 (`cierre_parte`). Ninguna carta ni condición habla de actos: todo depende del día, de la fase y del estado (medidas, recursos, banderas, niebla y vecinos).

**Ciclo de un día.** Mañana → Día → Tarde → Noche → Madrugada. En cada fase `MotorPartida.Continuar()` saca, por este orden:
1. Cartas forzadas, dos como máximo: las pendientes de una cadena cuyo día ha llegado y las `obligatoria` que cumplen sus condiciones.
2. Los visitantes, solo de noche.
3. Cartas por sorteo, según `reglas.cartasManana`… (1, 1, 1, 1, 0).

Si no queda nada, pasa a la fase siguiente. Al entrar en Día con niebla ≥ 3, Daniel gana exposición. Al entrar en Noche se prepara la fila de visitantes. Al entrar en Madrugada se resuelve la noche.

**Madrugada** (`MotorPartida.ResolverMadrugada`):
- **Torre:** gasta 1 de gasolina. Si no hay, la niebla sube 1 y se activan `torre_sin_corriente` y `torre_se_paro`.
- **Leña:** la estufa gasta 1. Si no hay, no hay calor y Daniel gana exposición.
- **Comida:** una ración por cada dos personas. Si no llega, `pueblo-1`.
- **Vecinos dentro:**
  - Un expuesto con calor puede volver a sano.
  - Un infectado avanza de etapa: con calor, solo la mitad de las veces.
  - En la etapa 4 se marcha: abre la puerta y se va hacia la mina. Daniel gana exposición y los sanos que haya dentro pasan a expuestos.
- **Vecinos fuera:** se contagian según la niebla. La manta reduce el riesgo a la mitad. A quien se dejó en el porche se le multiplica por 1,5. Los infectados avanzan de etapa y al final se van al monte.
- **Daniel:**
  - Con exposición ≥ 8 aparece la pierna (`daniel_pierna` y su entrada de diario).
  - Con exposición ≥ 6 se activa `daniel_no_fiable`, que permite las cartas `alucinacion`.
- **Ánimo de Daniel:**
  - Noche solo: −1. Si además llamaron a la puerta y no abrió a nadie: −1 más.
  - Torre con corriente y estufa encendida toda la noche: +1.
  - Cada persona que se va al monte desde dentro, o tras dejarla en el porche esa misma noche: −2.
  - `animoPorNoche` (desgaste fijo) y `animoCompania` (bonificación por compañía) existen en las reglas, pero están a 0.
  - Con ánimo ≤ 2 se activa `animo_muy_bajo`.
- **Informe:** solo cuenta lo que Daniel puede notar. Nunca dice quién está infectado.

**Etapas de los infectados** (CALIDAD.md §3). Etapa = gravedad + 1:
1. Cojera y manos frías.
2. Ropa húmeda, piel gris, repiten frases y se quedan mirando a la mina.
3. Quietos en la niebla, con la cabeza ladeada, tarareando.
4. Se van al monte y ya no vuelven a llamar.

Las señales de la puerta llevan `etapaMinima`, de modo que lo que se ve cambia de una noche a otra.

**Guardado sin vuelta atrás.** Al empezar cada fase se toma una foto del estado. Cada acción del jugador se anota: `k` continuar, `o:N` opción, `t` tiempo agotado, `s:N` comprobar, `a` abrir, `m` manta, `n` no abrir. Para cargar se restaura la foto y se repiten las acciones. Como todo el azar sale de la semilla, el resultado es idéntico. `ArranquePartida` guarda tras cada decisión (`guardarTrasCadaDecision`). El archivo es `persistentDataPath/thefog_partida.json` y lleva `version` (1). Si la versión no coincide, se rechaza.

**Eventos C# para la interfaz** (en `MotorPartida`): `FaseEmpezada`, `CartaMostrada`, `CartaResuelta`, `VisitanteEnPuerta`, `PuertaResuelta`, `MadrugadaResuelta`, `PartidaTerminada` y `DecisionTomada`. Para el texto de la carta hay que usar `CartaActualTexto`, que ya incluye los matices; no `carta.texto`.

## 2. Gramática

La del contrato funciona entera: medidas, recursos, banderas, niebla, diario, `dia`, `fase` y los operadores `>= <= > < ==`. El motor añade estas extensiones, que solo usan las cartas y los vecinos:

- **Efectos:**
  - Fijar un valor: `medida:x=N`, `recurso:x=N`, `niebla=N`.
  - Estado de un vecino: `vecino:<id>=sano|expuesto|infectado`.
  - Moverlo: `vecino:<id>:entra` (al cuartel o, si está lleno, a la torre), `vecino:<id>:sale`, `vecino:<id>:ido`.
  - `vecino:<id>:cura`: gravedad −2.
- **Condiciones:**
  - `!=`.
  - `carta:<id>` y `!carta:<id>`: la carta ya salió.
  - `vecino:<id>==estado` y `vecino:<id>!=estado`.
  - `vecino:<id>:dentro` y `vecino:<id>:ido`, con o sin `!`.
  - `ocupantes<op>N` y `plazas<op>N`.

**Medida `animo`.** Va de 0 a 10 y empieza en 7 (`reglas.animoInicial`). No está en la lista del contrato, pero la gramática la acepta (`medida:animo+1`, `medida:animo<=3`) y los diálogos pueden usarla igual.
- **Sube con:** abrir a alguien (`efectosAbrir` de cada vecino), ayudar (gasolina a Elena, la ampolla al crío), hablar por la emisora con Salcedo, la radio de la cocina, escribir a Sofía, afeitarse, y dormir con luz y estufa.
- **Baja con:**
  - lo que el cuaderno revela de la culpa del abuelo (−1);
  - las decisiones propias que hieren: dejar a Fred bajar solo (−2), sacarlo a la fuerza (−1), negar la gasolina (−1), quedarse la ampolla (−1), no contestar a Elena (−2);
  - hablar con la voz del abuelo (−1);
  - tapar el espejo (−1);
  - quedarse mirando la puerta (−1);
  - las noches solo, el aislamiento y las muertes (madrugada).
- **Dónde se ve:** el ánimo nunca se enseña como número. Se nota en tres cartas de pensamientos a solas (`noche_sola_cena`, `noche_sola_espejo`, `noche_sola_sofia`). Solo salen de noche y con `ocupantes==0`, y sus matices cambian por tramos: ≥ 7, 4–6 y ≤ 3.
- Los guardados anteriores sin ánimo cargan con el valor inicial.

Rangos: verdad 0–8; ánimo 0–10; exposición 0–10; lealtades 0–10; pueblo, fred y elena −10 a 10; recursos ≥ 0; dosis 2 como máximo. La niebla va de 0 a 5.

Si una cadena está mal escrita, el motor avisa por `EstadoPartida.Aviso` (en Unity, `Debug.LogWarning`) y no hace nada. Nunca lanza una excepción.

**Banderas automáticas que pueden usar los diálogos:**
- Torre y madrugada: `torre_sin_corriente`, `torre_se_paro`, `paso_hambre`.
- Vecinos: `hubo_incidente`, `incidente_<id>`, `se_fue_<id>`, `quieto_en_niebla_<id>`.
- Daniel: `daniel_pierna`, `daniel_no_fiable`, `animo_muy_bajo`.
- Puerta: `dejo_fuera_alguien`, `dejo_fuera_<id>` (en Fred y Elena).

## 3. Formato de carta (ejemplo resumido)

```json
{
  "id": "voz_trato", "tipo": "radio", "titulo": "Un bidón al pie del poste",
  "tipoDecision": "dilema",
  "fases": ["noche"], "dias": [], "condiciones": [], "peso": 10,
  "modificadores": [{"condiciones": ["bandera:emisora_noche"], "suma": 30, "multiplica": 0}],
  "unaVez": true, "obligatoria": false, "soloEncadenada": true,
  "texto": "Canal 5 otra vez…",
  "matices": [{"condiciones": ["bandera:hablo_con_voz"], "texto": "«Daniel.» Sabe mi nombre."}],
  "opciones": [
    {"texto": "Aceptar", "condiciones": [], "efectos": ["recurso:gasolina+3", "bandera:trato_vertice"],
     "resultado": "Al amanecer hay tres bidones…", "abre": "", "retraso": 0},
    {"texto": "[Silencio]", "condiciones": [], "efectos": ["bandera:silencio_voz"], "resultado": "…", "abre": "", "retraso": 0}
  ],
  "presionSegundos": 30, "opcionPorDefecto": 1,
  "sonido": "Voz plana; detrás, un tarareo…", "ambiente": "Cocina, dial verde…",
  "alucinacion": false, "nota": "Para el equipo: de qué canon depende."
}
```

- `tipo`: puerta, radio, camaras, casa, exterior, personaje o cadena. `tipoDecision`: cotidiana, recursos, confianza, silenciosa, dilema o identidad.
- `fases` y `dias` vacíos significan «cualquiera».
- Peso de sorteo = `peso` + las `suma` de los modificadores que se cumplen. Si `multiplica` es mayor que 0, además se multiplica.
- `soloEncadenada`: la carta solo sale si otra la abre con `abre`. `retraso` es el número de días de espera.
- `matices`: párrafos que se añaden si se cumplen sus condiciones. Así los personajes recuerdan y los detalles cambian.
- `presionSegundos` mayor que 0: si se agota el tiempo, la interfaz llama a `motor.AgotarTiempo()`, que aplica `opcionPorDefecto`. Esa opción no puede tener condiciones.
- `sonido`, `ambiente` y `alucinacion` son indicaciones para la capa de presentación; el motor no reproduce nada.
- Vecinos: cada señal lleva `mostrarSi` (estados), `probabilidad`, `etapaMinima`, `falsa` y `comprobar`. `comprobar` tiene `metodo`, `condiciones`, `coste` y un `resultado*` para cada estado. Además, cada vecino tiene `efectosAbrir`, `efectosManta` y `efectosNoAbrir`.
- **Restricciones de JsonUtility:** un objeto en la raíz de cada archivo, sin comentarios, sin diccionarios y sin `null`.

## 4. Cómo añadir una carta

1. Copia una carta parecida en `Assets/Resources/Cartas/<id>.json`. El nombre del archivo debe ser el id.
2. Rellena `tipoDecision`. Toda opción debe tener un `resultado` (la reacción del mismo día) y dejar una bandera que se use más adelante (el eco): en un `matiz`, en una condición o en `abre`.
3. Si tiene sentido, añade una opción de no hacer nada (`[No decir nada]`, `[No hacer nada]`). Debe tener efectos.
4. Valida la carta de una de estas dos formas:
   - En Unity: `THE FOG → Partida → Validar cartas y vecinos`.
   - Fuera de Unity: `cd tools/simulador_partida && dotnet run --project Simulador -c Release -- 1000`. Si hay errores de datos, avisos o una diferencia al guardar, sale con un código distinto de 0.
5. Mira en el informe con qué frecuencia sale la carta y ajusta el `peso`.

## 5. Cómo probarlo en Unity

1. Abre cualquier escena (sirve una vacía) → `THE FOG → Partida → Añadir motor de partida a la escena`. Crea «MotorPartida» con `ArranquePartida` y `DepuracionPartida` y deja la escena sin guardar. No reconstruye nada.
2. En la consola deberían aparecer 35 cartas, 6 vecinos y 0 avisos.
3. Entra en Play. Se abre el panel de la derecha (F9 lo cierra y lo abre). Teclas: [Espacio] continuar, [1]–[4] elegir opción, [G] guardar, [L] cargar. También hay botones para empezar una partida nueva y para saltar la fase.
4. Para repetir siempre la misma partida, pon un valor en `semilla` de `ArranquePartida`. Con 0 se usa el reloj.
5. Comprueba esto:
   - El panel enseña tipo, tipoDecision, ambiente, sonido y la cuenta atrás en las cartas con prisa.
   - Si guardas a mitad de una noche, sales de Play y vuelves con `cargarGuardadoAlArrancar`, aparecen la misma carta y el mismo visitante.
   - Los diálogos ven el estado a través de `ServicioPartida`.

## 6. Contenido

**35 cartas:**

| Tipo de decisión | Cartas | Cuántas |
|---|---|---|
| Dilemas | fred_valla, elena_dispensario, dilema_dosis, voz_trato | 4 |
| Silenciosas | abuelo_llave, casa_luz_porche, casa_ventana, camaras_figura_03, radio_noche, voz_canal5 | 6 |
| Confianza | fred_porche, fred_julian_1, fred_julian_2, elena_manuel, puerta_dos_golpes | 5 |
| Identidad | abuelo_cuaderno, abuelo_casa_vaciada, salcedo_jeeps, camaras_cajas, eco_figura_03, manana_huellas, alu_foto, cierre_parte, noche_sola_espejo, noche_sola_sofia | 10 |
| Recursos | abuelo_sotano, camaras_niebla, exterior_gasolinera, exterior_pueblo | 4 |
| Cotidianas | salcedo_parte, eco_salcedo_llamo, exterior_lena, alu_voz_abuelo, alu_camara, noche_sola_cena | 6 |

- **Alucinaciones** (piden `daniel_no_fiable`): alu_foto, alu_voz_abuelo y alu_camara.
- **Presión de tiempo:**
  - fred_porche: 40 s; si se agota, «no hacer nada».
  - puerta_dos_golpes: 35 s.
  - voz_trato: 30 s.
  - dilema_dosis: 45 s; si se agota, «no contestar».

**Cadenas de varias noches:**
- Julián: fred_porche → fred_julian_1 → fred_julian_2 → fred_valla.
- El abuelo: abuelo_llave → abuelo_sotano → abuelo_cuaderno. Si se aplaza, abuelo_casa_vaciada.
- Vértice: voz_canal5 → voz_trato.

**Consecuencias retardadas que se pueden rastrear:**

| Decisión | Consecuencia |
|---|---|
| Aplazar la llave | Vértice vacía el sótano (abuelo_casa_vaciada) |
| Apagar la emisora | Salcedo llamó a las dos y cuarto (eco_salcedo_llamo) |
| Mirar o no la cámara 03 | Fred sabe si alguien miró (eco_figura_03) |
| Dejar la luz del porche encendida | Un visitante más (`reglas.banderaVisitanteExtra`) |
| No revisar la ventana | Los golpes vienen de la leñera (puerta_dos_golpes) |
| Dejar a alguien fuera | Huellas cojeando en el porche (manana_huellas) |
| Contestar a la voz | La voz sabe tu nombre y el del abuelo (voz_trato) |
| Darle la manta a Fred | Fred la lleva puesta después (matices) |

El cierre (cierre_parte) recoge los ecos principales en sus matices.

**6 vecinos:**
- Canon: Fred y Elena, siempre sanos al empezar.
- Propuesta: Remedios, Tomás, Matías y Pilar.

Cada vecino tiene señales falsas: la cojera de Fred, la tos de fumadora de Remedios, el monte y la ropa mojada del pastor Tomás, el olor a mina de Matías y el frío de ciudad de Pilar. También tiene señales verdaderas para cada etapa. Comprobar cuesta pilas (linterna o aparato del abuelo), confianza con Elena (emisora), exposición (abrir un palmo con el quinqué) o confianza del pueblo (preguntar).

**Propuestas de este hilo (no son canon; están marcadas en `nota`):**
- El aparato de la aguja (detector) y la lata sellada del sótano.
- Las ampollas del abuelo (dosis) y la ampolla que Elena guardaba para Daniel.
- La lámpara de carburo con la J.
- El crío de los Peña.
- Remedios, viuda de Anselmo (uno de los tres muertos del 79).
- Vértice vacía el sótano.
- Los bidones al pie del poste cuatro.

## 7. Resultados del simulador (1.000 partidas, decisiones al azar)

El informe completo está en `tools/simulador_partida/informe_simulador.txt`.

**Datos.** 0 errores y 0 avisos durante el juego.

**Guardar y cargar.** Guardar a mitad de partida, pasar el guardado por JSON, cargarlo en otro motor y seguir da partidas idénticas: 200 de 200.

**Cartas.**
- Ninguna carta se queda sin salir.
- Las tres de pensamientos a solas salen poco con este jugador (1–2 %), porque abre la puerta el 45 % de las veces y casi nunca está solo. Con un jugador que se aísla saldrán mucho más. Es lo buscado: son de soledad.
- Las menos frecuentes son abuelo_casa_vaciada (8 %; solo si se aplaza la llave hasta el día 4) y puerta_dos_golpes (15 %; pide niebla ≥ 2).
- Las alucinaciones salen en un 23–48 % de las partidas. Las cadenas largas y las cartas fijas, en el 100 %.
- Media: 23 cartas por partida.

**Recursos.** Ninguno se agota siempre ni nunca:

| Recurso | Partidas en que llega a 0 alguna vez |
|---|---|
| Gasolina | 85 % |
| Comida | 64 % |
| Mantas | 52 % |
| Leña | 28 % |
| Pilas | 20 % |

**Niebla final.**

| Niebla | Partidas |
|---|---|
| 1 | 30 % |
| 2 | 37 % |
| 3 | 16 % |
| 4 | 17 % |
| 0 o 5 | 0 % |

La torre se para alguna noche en el 71 % de las partidas.

**Tipos de decisión.**
- **Métrica pedida:** el 100 % de las partidas tiene al menos un dilema y una decisión silenciosa.
- Los seis tipos aparecen en la misma partida en el 100 %.

**Ánimo final.**

| Ánimo | Jugador al azar | Jugador que nunca abre ni da mantas |
|---|---|---|
| 10 | 42 % | 0 % |
| 8–9 | 35 % | 0 % |
| 5–7 | 19 % | 0,3 % |
| 3–4 | 3 % | 3 % |
| 0–2 | 2 % | 97 % |
| Media | 8,5 | 0,3 |
| Llega a ≤ 2 alguna vez | 3,3 % | 96,8 % |

Con decisiones normales, el ánimo muy bajo es raro. Solo aparece si Daniel se aísla de forma sostenida. Ajuste: probé un desgaste fijo de −1 por noche más una bonificación por compañía, y el jugador al azar llegaba a ≤ 2 en el 8 % de las partidas. Lo quité.

**Puerta y vecinos.**
- Media de 9,5 visitantes por partida.
- Incidente dentro del refugio: 52 %. Es alto porque el jugador simulado abre el 45 % de las veces sin mirar las señales; un jugador atento debería tener muchos menos.
- Pierna de Daniel: 41 %.

**Ajustes hechos con estos datos.**
- Gasolina inicial de 3 a 4 y comida de 6 a 8: la torre se paraba en el 83 % de las partidas y la comida se agotaba en el 85 %.
- Pilas de 4 a 3: casi nunca se agotaban.
- Umbral del síntoma de 7 a 8 y de «no fiable» a 6: la exposición media salía muy alta.
- salcedo_parte pasa a obligatoria el día 1.
- Peso de puerta_dos_golpes de 10 a 20.
- Opción de guardar la cinta para el Gobierno Civil: `lealtad_gobierno` casi no se movía.

## 8. Lo que no he podido comprobar

- **No hay Unity.** Ni compilación real ni Play.
  - El núcleo compila como netstandard2.1 con C# 9.
  - Los scripts de Unity compilan contra stubs míos (`tools/simulador_partida/ComprobarUnity/StubsUnity.cs`). Eso solo descarta errores de sintaxis y de nombres.
- **JsonUtility.** No lo he probado de verdad.
  - Los JSON están pensados para él: objeto en la raíz, campos públicos, `List<int>` y `List<clase>`.
  - El simulador usa System.Text.Json con `IncludeFields`.
  - Riesgo: alguna diferencia de comportamiento con campos ausentes. Todos los JSON escriben todos los campos para evitarla.
- **Panel IMGUI.** Leo las teclas con `Event.current` porque el proyecto usa solo el Input System nuevo (`activeInputHandler: 1`). Debería funcionar, pero no lo he visto.
- **Menú de editor.** `FindAnyObjectByType` y `EditorSceneManager.MarkSceneDirty` deberían existir en Unity 6000.6, pero no lo he comprobado.
- **Conexión con el juego.** El motor no está enganchado a la escena del bosque ni a la interfaz del juego (`BosqueInterfaz`). La conexión, es decir, quién llama a `Continuar()` y cómo se pinta cada carta con su sonido y su ambiente, queda para la capa de presentación.
- **Los textos** no los ha leído Josemi. Las propuestas no canon del apartado 6 están pendientes de su aprobación.
