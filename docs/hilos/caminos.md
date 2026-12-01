# Hilo caminos: memoria, gramática ampliada y variedad medida

Rama `claude/caminos`, sobre `095c6ec`. Encargo: apartado 10 del guion maestro (lo que necesita el motor), apartado 4
(el libro de memoria y la tabla de equivalencias de banderas), tabla A de `docs/coordinacion/guion/EVENTOS.md` (las
dependencias de las 35 cartas que ya existen) y apartado 9 (medir la variedad con el simulador en lugar de estimarla).

**Estado:** escrito; compilado con .NET 8 (núcleo, contra esbozos de Unity y simulador: 0 errores, 0 avisos);
simulado fuera de Unity (10.000 semillas, 126/126 pruebas de gramática, 200/200 guardados idénticos, 0 avisos de datos).
**No probado en Unity.**

Todo depende del guion maestro, que es una **propuesta pendiente de aprobar por Josemi** (apartado 11).

---

## 1. Qué se hizo

Cuatro commits:

1. `d725ef8` · El simulador mide la variedad y los caminos a los finales, sin tocar motor ni datos (números de antes).
2. `810ac03` · El motor entiende lo que pide el apartado 10. Cambios marcados `// Hilo caminos:` en
   `Assets/Scripts/Partida/`. **El contrato `IEstadoPartida` no se toca.** Con las mismas semillas, las partidas
   salían idénticas a las de antes: este commit no cambia el juego por sí solo.
3. `76667ff` · Las cartas existentes ganan las dependencias de la tabla A (y la ficha D18 en `voz_trato`).
4. `f75b1bf` · Medición de después, para la partida entera (5 días) y para la demo (3 días).

Lo único que cambia el juego son los datos del commit 3 y el libro de memoria `Assets/Resources/Cartas/_memoria.json`.

---

## 2. La gramática que entiende ahora el motor

Lo de antes sigue igual (`medida:`, `recurso:`, `bandera:`, `niebla`, `diario:`, `vecino:`, `carta:`, `fase:`, `dia`,
`ocupantes`, `plazas`). Lo nuevo:

### 2.1 Piezas de la verdad (10.1) · hecho

| Uso | Ejemplo | Qué hace |
|---|---|---|
| Efecto | `pieza:p_torre` | Pone `sabe_p_torre` y suma 1 a `verdad` **solo la primera vez**. La segunda no suma. |
| Condición | `pieza:p_niebla` · `!pieza:p_niebla` | Si la tiene o no (lee `sabe_<id>`). |

Las ocho piezas válidas están en `_memoria.json` (`p_grisu`, `p_pierna`, `p_niebla`, `p_torre`, `p_firma`, `p_elegido`,
`p_fuga`, `p_voladura`). Una pieza que no esté en la lista es error de datos (caza erratas).
En cartas: `camaras_niebla` (opción «Mirar de dónde sale», `visibleSi: ["niebla>=3", "!pieza:p_niebla"]`) y `voz_trato`.

### 2.2 Contadores (10.2) · hecho

| Uso | Ejemplo |
|---|---|
| Efecto | `cuenta:c_aplazo_llave+1` · `cuenta:paradas_hoy+2` · `cuenta:c_mintio-1` · `cuenta:paradas_hoy=0` |
| Condición | `cuenta:c_aplazo_llave>=2` · `cuenta:c_aplazo_llave==1` (también `<=`, `<`, `>`, `!=`) |

Nunca baja de 0. Valen 0 si nadie los tocó. Se guardan con la partida (`PartidaGuardada.contadores`). En el volcado de
depuración salen en una línea «Contadores:».
Contadores que hoy se ponen: `c_abrio`, `c_manta`, `c_fuera` (puerta), `c_no_abrio` (madrugada), `c_mintio`,
`c_callo` (las opciones que ya ponían `mintio_*` y `callo_*`), `c_aplazo_llave` (`abuelo_llave`).
**`c_paradas_tarde` (libro de memoria) aún no lo pone nadie**: depende de las escenas de Valdara.

### 2.3 Efectos condicionales (10.3) · hecho

`si(<condición>):<efecto>`. El efecto de dentro solo se aplica si la condición se cumple en ese momento. Se puede anidar
y la condición admite alternativas.

- `si(cuartel:infectado>=1):bandera:ventana_desde_dentro` (`casa_ventana`)
- `si(carta:voz_canal5):bandera:salcedo_sabe_voz` (`salcedo_jeeps`)
- `si(bandera:a|bandera:b):si(dia>=3):medida:verdad+1` (anidado; solo en las pruebas)

**Añadido además (no lo pedía el 10, hacía falta para las equivalencias):** condiciones compuestas en cualquier sitio
donde va una condición: `a|b` (basta una), `a&b` (las dos); `&` ata más que `|`, así que `a&b|c` es «(a y b) o c».
No hay paréntesis.

### 2.4 La puerta, por vecino (10.4) · hecho

Al resolver una visita en la puerta del motor (`PuertaNoche.cs`):

| Decisión | Bandera que queda | Contador |
|---|---|---|
| Abrir | `<vecino>_acogido` (p. ej. `pilar_acogido`) | `c_abrio+1` |
| Manta por el ventanuco | `<vecino>_manta` (p. ej. `tomas_manta`) | `c_manta+1` |
| No abrir | `<vecino>_fuera` (p. ej. `matias_fuera`) | `c_fuera+1` |

Las banderas no se quitan: son recuerdos. Para saber si está dentro ahora: `vecino:<id>:dentro`.
`c_no_abrio`: en la madrugada, si esa noche llamó alguien y no se abrió a nadie, suma 1 (son **noches**, no visitas).
El porche de Fred de la primera noche no pasa por la puerta del motor: sus `fred_acogido` y `fred_fuera` salen de
banderas derivadas (apartado 4).
Condición de ejemplo: `bandera:pilar_fuera`, `cuenta:c_abrio>=3`, `cuenta:c_no_abrio>=2`.

### 2.5 Testigos (10.5) · hecho

| Uso | Ejemplo | Qué hace |
|---|---|---|
| Efecto | `testigo:t_cinta` | Apunta `testigo_t_cinta`; si había alguien en la cabaña, también `testigo_t_cinta_alguien`; si había un infectado, `testigo_t_cinta_infectado`. |
| Condición | `testigo:t_cinta` · `testigo:t_cinta:alguien` · `testigo:t_cinta:infectado` · `!testigo:t_cinta:infectado` | Si pasó, si lo vio alguien, si lo vio un infectado. |

Si lo vio un infectado una vez, queda visto aunque se repita a solas. Los seis hechos válidos están en `_memoria.json`.
Hoy se ponen `t_dosis` (`dilema_dosis`), `t_cuaderno` (`abuelo_cuaderno`), `t_cinta` (`camaras_cajas`) y `t_trato_voz`
(`voz_trato`). **`t_echo_a_alguien` y `t_fragmento` aún no los pone nadie** (no existen las escenas). **Nadie lee todavía
las banderas de testigo**: las leerán los diálogos de infectados (apartado 5).

### 2.6 Paradas del día (10.6) · hecho en el motor; sin uso

Contador `paradas_hoy`. Cada escena de Valdara debe sumar `cuenta:paradas_hoy+1` (o `+2` si cuesta dos). Cuando pasa de
`paradasConLuz` (3, en `_motor.json` → `reglas`) el motor pone `noche_fuera`. Cada mañana el contador vuelve a 0 y se
quita `noche_fuera`. Condiciones: `cuenta:paradas_hoy>=3`, `bandera:noche_fuera`.
**Nadie suma paradas todavía**: las escenas de Valdara y los diálogos del pueblo son de otros hilos.

### 2.7 Rasgos de semilla (10.7) · hecho; nadie los lee

Condición `rasgo:<id>==<valor>` y `rasgo:<id>!=<valor>`. Además queda la bandera `rasgo_<id>_<valor>`.
Se sortean una vez por partida al empezar, con un azar propio que sale de la semilla (no mueve ni una tirada del azar de
la partida). Una partida guardada ya los trae. Cada valor puede tener peso, condiciones y efectos.

| Rasgo | Valores | De dónde sale |
|---|---|---|
| `caso_tele` | `ganado`, `desaparecido`, `nube` | EVENTOS.md, `tele_dia` |
| `primer_muerto` | `viernes`, `sabado` | EVENTOS.md, `valdara_cuerpo` |
| `bulto` | `oveja`, `hombre`, `nada` | EVENTOS.md, `furgo_bulto` |
| `copia_expediente` | `remedios`, `nadie` | DIALOGOS.md, D08 y D12. **Pendiente del coordinador**: el guion solo nombra a Remedios |

Son 3 × 2 × 3 × 2 = **36** combinaciones, la cifra del apartado 9. El rasgo «qué recurso escasea» del apartado 9 no
está: el guion no da sus valores. **Ninguna carta lee hoy un rasgo**: los leerán la tele, el bar, la furgoneta y los
diálogos del expediente, que aún no existen.

### 2.8 Variantes de texto y opciones por condición (10.8) · hecho

En la carta:

```json
"variantes": [
  { "condiciones": ["bandera:voz_encontrada"], "titulo": "…", "texto": "…", "matices": [ … ], "opciones": [ … ], "opcionPorDefecto": 1 }
]
```

Gana la **primera** variante que cumple. Si trae texto es otra escena y lleva sus propios matices; si trae opciones,
sustituyen a las de la carta. Lo vacío se queda como en la carta.

En cada opción:

- `"visibleSi": ["bandera:torre_se_paro"]`: si no se cumple, la opción **no se enseña** (distinto de `condiciones`,
  que la enseña apagada). «El que no miró la cámara 03 no puede decir "te vi".»
- `"variantes": [ { "condiciones": ["vecino:fred:dentro"], "texto": "…", "resultado": "…", "efectos": [ … ], "sustituyeEfectos": false, "abre": "…", "retraso": 0 } ]`:
  la primera que cumple cambia texto, resultado, carta que abre y añade (o sustituye) efectos.

El motor enseña la carta «efectiva» (`BarajaEventos.Efectiva`): una copia ya resuelta, sin tocar los datos cargados. Los
índices de opción de la interfaz y del guardado son los de esa carta efectiva. La interfaz no cambia.
En cartas: `voz_trato` (dos variantes de carta y opciones visibles o con variante), `salcedo_parte` (tres opciones con
variante si Fred está dentro), `exterior_lena`.

### 2.9 Otras cosas añadidas

- Recuentos: `dentro:<quién><op>N` (cabaña y torre), `cuartel:…`, `torre:…`; quién = `alguien`, `sano`, `expuesto`,
  `infectado`, `etapa2` (etapa 2 o más), `etapa3`. Ejemplo: `cuartel:infectado>=1`.
- `vecino:<id>:etapa>=N` (0 si no está infectado), `vecino:<id>:torre` / `!vecino:<id>:torre` y el efecto
  `vecino:<id>:torre` (lo sube a la torre si hay cama).
- Banderas derivadas en datos (apartado 4).
- El validador acepta todo esto y avisa de piezas, hechos y rasgos que no están en el libro de memoria, vecinos y cartas
  que no existen, variantes que tapan la carta entera y opción por defecto oculta.

### 2.10 Lo que falta del apartado 10

Lo que el motor tiene que entender está todo hecho. Lo que falta son **datos de otros hilos que lo usen**: nadie suma
`paradas_hoy` ni lee rasgos ni testigos, nadie pone `t_echo_a_alguien`, `t_fragmento` ni `c_paradas_tarde`, y de las
ocho piezas solo cuatro tienen un camino escrito (`p_niebla`, `p_torre`, `p_elegido`, `p_voladura`).

---

## 3. Variedad: antes y después

Cómo se mide: `cd tools/simulador_partida && dotnet run --project Simulador -c Release -- 10000` (partida entera, 5
días) y lo mismo con `--dias=3` (la demo). «Antes» son los datos del commit base `095c6ec` medidos con el **mismo**
simulador final. Informes completos en `tools/simulador_partida/`: `informe_antes.txt`, `informe_simulador.txt`
(después), `informe_antes_demo_3dias.txt`, `informe_demo_3dias.txt`. Lo he vuelto a ejecutar en este cierre y sale
idéntico línea a línea.

«Efectivo» = cuántas partidas igual de probables darían esas repeticiones (inverso de Simpson). Es más honrado que
«distintas», porque dos partidas que solo difieren en una respuesta cuentan como distintas.

### 3.1 Partida entera, 5 días, 10.000 semillas, jugador al azar

| Medida | Antes | Después |
|---|---|---|
| Punto de partida distinto (vecinos + rasgos) | 65 (efectivo 43,7) | 2.061 (efectivo 1.600) |
| Partidas completas distintas (cartas + visitantes + decisiones) | 10.000 de 10.000 | 10.000 de 10.000 |
| Secuencia de cartas distinta | 9.969 | 9.971 |
| Conjunto de cartas distinto (sin orden) | 2.864 (efectivo 463) | 2.866 (efectivo 467) |
| Lo que se lee (cada carta con su versión) | 9.870 (efectivo 357 mil) | 9.975 (efectivo 2 millones) |
| Cómo acaba (final, quién se fue, niebla…) | 2.741 (efectivo 587) | 2.754 (efectivo 594) |
| Cartas vistas por partida | 23,1 de 35 (18–27) | 23,1 de 35 (18–27) |
| Cartas fijas (≥ 95 %) | 14 | 14 |
| Cartas que cambian de verdad por partida | 9,2 | 9,2 |
| Casi nunca (< 5 %) | 3: `noche_sola_sofia` 1,6 %, `noche_sola_cena` 1,9 %, `noche_sola_espejo` 1,9 % | las mismas 3 |
| Cartas que no salen nunca | 0 | 0 |
| Parecido de cartas entre dos partidas (Jaccard) | 0,75 | 0,75 |
| Parecido de lo que se lee (Jaccard) | 0,46 | **0,40** |
| Matices de texto | 59 en 22 cartas | 72 en 25 cartas |
| Matices, variantes y opciones condicionadas | 59 | 82 (6 no salen nunca; 4, porque su bandera la pone algo que aún no existe) |
| Versiones distintas de carta vistas | 132 | 156 |
| Piezas de la verdad, al menos una | 0 % | 20,8 % (dos: 0,7 %) |

### 3.2 Demo, 3 días, 10.000 semillas

| Medida | Antes | Después |
|---|---|---|
| Secuencia de cartas distinta | 9.050 (efectivo 39 mil) | 9.069 (efectivo 40 mil) |
| Lo que se lee | 9.521 (efectivo 93 mil) | 9.656 (efectivo 131 mil) |
| Cartas vistas por partida | 17,5 (13–20) | 17,5 (13–20) |
| Fijas | 7 | 7 |
| Casi nunca | 10 (4 no salen nunca: `abuelo_casa_vaciada`, `camaras_niebla`, `cierre_parte`, `puerta_dos_golpes`, que son de los días 4 y 5) | las mismas 10 |
| Parecido de lo que se lee (Jaccard) | 0,45 | 0,42 |
| Piezas, al menos una | 0 % | 10,3 % |

### 3.3 Finales

| Medida | Antes | Después |
|---|---|---|
| Finales alcanzados (6 tipos de jugador × 10.000) | 1 de 20 (D14) | **1 de 20 (D14)** |
| Finales con 3 caminos o más | 0 | 0 |
| Finales con 1 o 2 caminos | 1 (D14, por defecto) | 1 (D14, por defecto) |
| Finales inalcanzables con los datos de hoy | 19 | 19 |
| Banderas que leen los finales y nadie pone | 28 de 39 | 22 de 39 |
| Finales de perdición alcanzados | 0 de 4 | 0 de 4 |

### 3.4 Qué significan, con honradez

- **«10.000 partidas distintas de 10.000» no dice nada.** Basta con que cambie una respuesta. Las cifras útiles son las
  de conjunto de cartas, lo que se lee y el parecido entre dos partidas.
- **Qué cartas salen no ha cambiado.** Este hilo no añade cartas ni toca la baraja: 23 cartas por partida, 14 fijas y
  solo unas 9 que cambian. Para eso hacen falta los 25 eventos nuevos y los 19 diálogos del guion.
- **Lo que sí ha cambiado es cómo se lee cada carta.** Dos partidas compartían el 46 % de lo que leían y ahora el 40 %,
  y lo que se lee pasa de unas 357 mil partidas efectivas a unos 2 millones. Es el efecto de que las cartas recuerden
  (Fred tose detrás de Salcedo, la voz cambia de canal, la llave pesa más cada vez que se aplaza).
- **El salto del punto de partida (65 → 2.061) es de papel.** Son los 36 rasgos de semilla, pero ninguna carta los lee
  todavía. No se notará hasta que existan la tele, el bar, la furgoneta y el expediente.
- **Los finales siguen igual: solo sale D14.** Los finales leen `final_purga`, `final_cuarentena`, `final_se_van`,
  `verdad_sale`, `daniel_infectado`, `fred_muerto`, `elena_muerta`, que pondrán las decisiones del lunes 16 y la
  infección de Daniel. Nada de eso existe todavía. El simulador ya mide caminos por final y qué falta: cuando existan,
  dirá si cada desenlace tiene tres caminos (apartado 8).
- **La estimación del apartado 9 sigue sin comprobarse** («cada partida ve 8 de unas 20 conversaciones»): no hay
  conversaciones de pueblo que medir. Los números de arriba son los que hay hoy y sustituyen a la estimación solo para
  las 35 cartas.
- Otros datos que deja el informe: `verdad` llega a 4 o más en el 97 % de las partidas y `exposicion` a 5 o más en el
  82 % (sirven para poner umbrales de la última noche); `pueblo` casi nunca pasa de 2. El jugador que nunca abre acaba
  con ánimo 0 en el 83 % de las partidas.

---

## 4. Banderas de Fred: diálogo, motor y finales

Había dos nombres para el mismo recuerdo según quién lo escribiera. El guion manda («los nombres que ya existen se
respetan»). Se unifica **sin renombrar nada**: el motor mantiene las dos a la vez con banderas derivadas en
`Assets/Resources/Cartas/_memoria.json`. Así ni el diálogo, ni la integración, ni los finales tienen que cambiar.

| Recuerdo | Diálogo `Dialogos/fred_porche.json` | Motor (carta `fred_porche`, `integracion.json`) | Finales `finales.json` | Libro de memoria (guion) | Cómo se unifica |
|---|---|---|---|---|---|
| Le abrió la primera noche | `fred_dentro` | `fred_dentro_d1` | `fred_dentro` | `fred_dentro_d1` | Derivadas fijas en los dos sentidos: si existe una, se pone la otra |
| Le pasó una manta | `fred_manta` | `fred_manta` | `fred_manta` | `fred_manta` | Ya era igual |
| No le abrió | `fred_rechazado` | `dejo_fuera_fred` (se borra a la mañana siguiente, en `manana_huellas`) | `fred_rechazado` | `dejo_fuera_fred` | `fred_rechazado` fija si `dejo_fuera_fred&dia==1 \| fred_espero`. Fija porque `dejo_fuera_fred` se borra |
| No fue a la puerta o se quedó callado | `fred_silencio` | `fred_espero` | `fred_silencio` | `fred_espero` | `fred_silencio` fija si `fred_espero` |
| Memoria de la puerta por vecino | — | `fred_acogido` / `fred_fuera` (solo si llama a la puerta otra noche) | — | `<vecino>_acogido` / `_fuera` | `fred_acogido` ← `fred_dentro_d1`; `fred_fuera` ← `fred_rechazado` |
| Fred ya no está | — | `vecino:fred:ido` | `fred_se_fue` | — | `fred_se_fue` fija si `vecino:fred:ido`. **Pendiente**: confirmar que bajar solo por el pozo (`fred_bajo_solo`) cuenta como irse y no como `fred_muerto` |
| Fred infectado | — | `vecino:fred==infectado` | `fred_infectado` | — | Derivada que sigue al estado (se pone y se quita) |
| Fred muerto | — | — | `fred_muerto` | — | **Nadie la pone.** Falta el suceso |
| Otras del diálogo | `fred_dijo_nombre`, `fred_conto_barrera`, `fred_encargo`, `fred_sabe_sotano` | — | las mismas | `fred_dijo_nombre` | Solo las pone el diálogo; el simulador no lo juega, así que la variante de `voz_trato` con `fred_dijo_nombre` sale al 0 % en la simulación |

Otras derivadas para los finales: `elena_infectada` (← `vecino:elena==infectado`), `sotano_abierto` (←
`carta:abuelo_sotano`, mientras la casa del abuelo sea esa carta y no el diálogo D15) y `daniel_solo` (← `ocupantes==0`,
para la escena del umbral).

---

## 5. Archivos tocados

Motor (`Assets/Scripts/Partida/`, todo marcado `// Hilo caminos:`):
`Nucleo/Gramatica.cs`, `Nucleo/EstadoPartida.cs`, `Nucleo/BarajaEventos.cs`, `Nucleo/CatalogoPartida.cs` (carga y
validación), `Nucleo/DatosPartida.cs`, `Nucleo/MotorPartida.cs`, `Nucleo/PartidaGuardada.cs`, `Nucleo/PuertaNoche.cs`,
`CargadorPartida.cs`. **No se toca `Contrato/IEstadoPartida.cs`.**

Datos (`Assets/Resources/Cartas/`): nuevo `_memoria.json`; cambian `abuelo_cuaderno`, `abuelo_llave`, `abuelo_sotano`,
`camaras_cajas`, `camaras_figura_03`, `camaras_niebla`, `casa_luz_porche`, `casa_ventana`, `dilema_dosis`,
`eco_salcedo_llamo`, `exterior_lena`, `fred_julian_1`, `puerta_dos_golpes`, `salcedo_jeeps`, `salcedo_parte` y
`voz_trato` (detalle por carta en el mensaje del commit `76667ff`).

Simulador (`tools/simulador_partida/Simulador/`): `Program.cs`, nuevos `Variedad.cs`, `Finales.cs`, `Rutas.cs`,
`PruebasGramatica.cs`; `Simulador.csproj`. Informes: `informe_antes.txt`, `informe_antes_demo_3dias.txt`,
`informe_simulador.txt`, `informe_demo_3dias.txt`.

Documentación: este informe y la fila en `docs/coordinacion/HILOS.md`.

---

## 6. Cómo probarlo en Unity

1. Abrir el proyecto con la rama `claude/caminos`. Comprobar que la consola no da errores de compilación.
2. Comprobar que `Assets/Resources/Cartas/_memoria.json` se carga sin avisos (lo lee `CargadorPartida` con
   `JsonUtility`; el simulador lo lee con System.Text.Json).
3. Lanzar la prueba automática `THE FOG → Bosque → 4` (RELEVO, sección 6) y ver que la demo llega al final sin avisos
   de datos.
4. Jugar la primera noche abriendo a Fred y mirar en el volcado de depuración del estado que aparecen a la vez
   `fred_dentro`, `fred_dentro_d1` y `fred_acogido`. Repetir sin abrirle: `dejo_fuera_fred`, `fred_rechazado` y
   `fred_fuera`; al día siguiente debe seguir `fred_rechazado` aunque se borre `dejo_fuera_fred`.
5. Abrir y dejar fuera a vecinos en la puerta: deben aparecer `<vecino>_acogido` / `_fuera` y la línea «Contadores:»
   con `c_abrio`, `c_fuera`, `c_no_abrio`.
6. Guardar a mitad de una fase, cargar y comprobar que contadores, rasgos (`rasgo_*`) y la carta con variante salen
   iguales.
7. Con Fred dentro de la cabaña cuando llega el parte de Salcedo, `salcedo_parte` debe enseñar el texto de la tos y las tres opciones cambiadas.

Fuera de Unity: `cd tools/simulador_partida && dotnet run --project Simulador -c Release -- 10000`. Sale con código
distinto de 0 si hay errores de datos, avisos o una diferencia al guardar.

---

## 7. Lo que no se ha podido comprobar

| | Estado |
|---|---|
| Escrito | Todo lo de arriba |
| Compilado | Sí. Núcleo (netstandard2.1, C# 9), scripts de `Assets/Scripts/Partida/` contra esbozos de UnityEngine y simulador: 0 errores, 0 avisos |
| Simulado fuera de Unity | Sí. 10.000 semillas × 6 tipos de jugador; 126/126 pruebas de gramática; 319 condiciones y efectos de diálogos, integración y finales leídos sin error; 200/200 guardados idénticos; 0 avisos |
| Probado en Unity | **Nada** |

Riesgos concretos:
- **`JsonUtility`.** No se ha comprobado con `JsonUtility` real que carguen las variantes anidadas (carta → opción →
  variante de opción), los campos `visibleSi` ni `_memoria.json`. Los esbozos no lo prueban.
- **La interfaz de cartas de `claude/integracion`.** Debería funcionar porque recibe ya la carta efectiva, pero si guarda
  índices de opción de la carta original en vez de la efectiva, se desalinearía cuando una opción está oculta.
- **El diálogo de Fred.** El simulador no juega los diálogos: las banderas que solo pone `fred_porche.json` se dan por
  buenas sin verlas en partida.

Pendiente del coordinador:
1. Valores de `copia_expediente` (¿solo Remedios o nadie?) y los valores del rasgo «qué recurso escasea».
2. Si `fred_bajo_solo` cuenta como `fred_se_fue` o como `fred_muerto`.
3. La palabra que contestan a `mensaje_turno`, el nombre del crío de los Peña (`sabe_crio`) y `exterior_gasolinera`
   detrás de D14 (el diálogo aún no existe).
4. Quién pone las banderas que los finales leen y nadie pone (22; lista en el apartado 4 de `informe_simulador.txt`).
   Sin ellas, 19 de los 20 finales siguen siendo inalcanzables.

La rama sale de `095c6ec` y `main` ha avanzado (`f14c1fe`, guion). No se ha fusionado ni rebasado.
