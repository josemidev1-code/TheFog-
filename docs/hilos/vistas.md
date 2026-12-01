# Hilo «Vistas» (`claude/vistas`)

Rama `claude/vistas`, sobre `claude/demo-completa`. Sin PR. Encargo: `docs/coordinacion/guion/VISTAS_E_INTERFAZ.md`,
apartados 1 (transiciones en negro con sonido) y 2 (vistas 2D: ventana, calendario, tele, espejo y bidón).
El diario, las hojas y el estilo de la interfaz (apartados 3 y 4) son del hilo `interfaz`; los menús, de `guardado-menu`.

**Nada de esto se ha visto en Unity.** Aquí no hay Unity: el código está escrito y compilado contra esbozos de
UnityEngine (`tools/vistas/comprobar.sh`), y el núcleo puro está probado con .NET (`tools/vistas/PruebaVistas`).

| Pieza | Escrito | Compilado (esbozos) | Probado sin Unity | Probado en Unity |
|---|---|---|---|---|
| 1 · Transiciones en negro con sonido | sí | sí | composición de miles de negros | **no** |
| 3 · La ventana | pendiente | — | — | no |
| 4 · El calendario | pendiente | — | — | no |
| 5 · La tele | pendiente | — | — | no |
| 6 · Espejo y bidón | pendiente | — | — | no |

## 1. Transiciones en negro con sonido

**Qué cambia para quien juega.** Durante los días (después del prólogo), al cruzar la puerta de la cabaña, al dormir,
al salir a arrancar el generador de noche, al llamar a una puerta de Valdara y al bajar al sótano del abuelo, la pantalla
se queda en negro y solo se oye lo que hace Daniel. Al volver la imagen, ya está al otro lado. Ni animación, ni texto,
ni icono de carga. Dura lo que la acción (1,5 a 4 s). Después de la primera vez de cada una se puede saltar con
cualquier tecla, pero no antes de que acabe de cargar lo que haya que cargar.

**Cómo está hecho.**

- `Assets/Resources/Vistas/transiciones.json`: nueve transiciones (`cabana_salir`, `cabana_entrar`, `torre_subir`,
  `torre_bajar`, `dormir`, `casa_valdara`, `sotano_abuelo`, `generador`, `pagina_diario`). Cada una con sonidos de
  siempre, de 2 a 4 variantes con condiciones (hora, niebla, ánimo, banderas), sonidos raros y un relleno para la carga.
- `Vistas/Nucleo/GuionNegro.cs` (puro): elige la variante por peso con la semilla, el día, la hora y cuántas veces se ha
  hecho hoy (el mismo `AzarCabana` del viaje en furgoneta: no gasta tiradas del motor). Una de cada diez (`probRaro`,
  0,1) añade algo que no encaja: un paso de más, alguien que respira cerca, un golpe lejano, un tarareo.
- `Vistas/TransicionNegro.cs`: el negro (encima de todo, también del viaje) y las voces. Baja el resto del sonido como
  `ViajeFurgoneta`. `Empezar(id, enNegro, alFinal, listo, yaEnNegro, claves)`: `enNegro` con la pantalla ya negra (mover
  a Daniel), `alFinal` aún en negro antes de que vuelva la imagen, `listo` alarga el negro con el relleno (respiración,
  viento, reloj) mientras algo carga. La primera vez de cada una queda en la bandera `negro_<id>` del estado (viaja con el
  guardado). Si la corrutina muere, el negro se va y se llama a quien esperaba: nadie se queda a oscuras.
- Condiciones: las del motor tal cual (`niebla>=3`, `medida:animo<=-2`, `bandera:abuelo_con_fred`, `dia>=2`) y las de la
  escena con el prefijo `contexto:` de los diálogos (el simulador no las mira): `contexto:hora:noche|madrugada`,
  `contexto:cede`, `contexto:corriente`.

**Dónde se engancha** (cambios mínimos marcados `// Hilo vistas:`):

| Transición | Dónde | Archivo compartido |
|---|---|---|
| Salir / entrar de la cabaña | E sobre la puerta de la cabaña sin cerrojo: negro y Daniel aparece al otro lado con la puerta cerrada (`puertaCabana: false` en el JSON lo quita) | `BosqueJuego.cs` (rótulo y uso: `RotuloVistas`, `UsarVistas`) |
| Dormir → despertar | La fase «mañana» del motor, dentro del fundido que ya había | `EnganchePartida.cs` (`TransicionFase`) |
| Salir a arrancar el generador | `noche_generador`, opción «Salir a arrancarlo» (`trasCarta` en el JSON): el negro tapa el resultado | `EnganchePartida.cs` (`AtenderCarta`) |
| Casa de Valdara | Llamar a una puerta: negro con los nudillos y la puerta que cede (si hay algo dentro) o no; al final, lo que hubiera | `EnganchesPueblo.cs` (`AlLlamarPuerta`) |
| Sótano del abuelo | Cuando el diálogo `casa_abuelo` pasa a la imagen `casa_abuelo_sotano` (`porImagen` en el JSON) | `DialogoPantalla.cs` (`PonerImagen`) |
| Torre y página del diario | Escritas en datos, **sin enganchar**: la escalera de la torre se sube andando (no hay un momento suelto) y el diario es del hilo `interfaz` (`TransicionNegro.Empezar("pagina_diario")`) | — |

La furgoneta sigue siendo la del hilo cabaña (`ViajeFurgoneta`), sin tocar.

**Sonidos.** Los 433 clips que usa el JSON existen (lo comprueba la prueba). Los que pide el guion y no hay, apuntados en
`faltan` del JSON: picaporte y bisagra fría de la cabaña, cerrojo de pasador, peldaños metálicos, trampilla, muelle de
cama, despertador de cuerda (ahora suena el pitido del walkie, más grave), llave en cerradura vieja, escalones de piedra,
cerilla (ahora, un clic) y tranca.

## Comprobaciones sin Unity

- `bash tools/vistas/comprobar.sh`: compila Partida, Dialogo, Entorno, Integracion, Sonido, Valdara, Cabana y Vistas
  contra esbozos (0 errores) y pasa `PruebaVistas`: valida el JSON, comprueba que existen los sonidos, compone 2.700
  negros de 300 partidas (9,8 % con algo que no encaja; todos con sonido, entre 1,5 y 4 s, deterministas).
- `bash tools/dialogos_2/comprobar.sh` y `bash tools/valdara_degrada/comprobar.sh`: TODO BIEN (añadida la carpeta Vistas
  a sus proyectos y `ignoreListenerVolume` al esbozo de Valdara).
- Simulador (`tools/simulador_partida`, 1.000 partidas): 0 errores de datos; los 2 avisos de «otros datos» ya estaban.

## Cómo probarlo en Unity (pieza 1)

1. Abrir el proyecto y esperar a que compile. Si hay errores en `Assets/Scripts/Vistas/`, son míos.
2. Play en `Bosque.unity`, jugar el prólogo hasta la tarjeta de Fred y pulsar E.
3. Al pasar al jueves por la mañana: dentro del negro debe oírse la manta, el muelle, el reloj, la respiración y el
   despertador o los golpes, antes de la tarjeta del día. La primera vez no se puede saltar.
4. Por la mañana, E sobre la puerta de la cabaña: negro, picaporte, viento, pasos en el porche, la puerta que se
   cierra; Daniel en el porche mirando al claro. Volver a entrar: pasos, puerta, cerrojo; Daniel dentro, a un paso de la
   puerta. **Comprobar que no aparece dentro de un mueble ni por debajo del porche** (coordenadas en `PonerAlOtroLado`).
5. Una noche con `noche_generador`: elegir «Salir a arrancarlo»: negro con la tranca, el frío, la gravilla y tres
   tirones; luego el texto del resultado.
6. En Valdara, llamar a una puerta con algo dentro y a otra sin nada: con algo, la puerta cede y empieza la
   conversación; sin nada, nadie abre y vuelve la calle.
7. Consola: cada negro deja `[Vistas] Negro «…» (variante…)`. Ninguno debe dejar la pantalla negra más de 4 s salvo
   cargando.

## Lo que no he podido comprobar

- Nada en Play: la mezcla (los volúmenes son a oído de papel), que el teletransporte de la puerta caiga bien, que el
  negro del sótano tape bien el cambio de imagen del diálogo (el diálogo sigue corriendo debajo: si se pulsa E en el
  negro, pasa la línea).
- La prueba automática del bosque no usa la puerta en los días; si la usara, ahora cruza en negro.
