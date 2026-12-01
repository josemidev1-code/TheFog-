# THE FOG — Guion maestro · Imágenes de los diálogos

Parte de `docs/coordinacion/GUION_MAESTRO.md`. **Decisión de Josemi (1/12/2026):** los diálogos ocurren sobre una
**imagen 2D estática**, como en *No, I'm Not a Human* y *MOLDRISE*, para no tener que modelar a todos los personajes.
Solo Fred tiene modelo 3D; el resto de Valdara se ve en imágenes.

## Cómo funciona

- Cada diálogo lleva en su JSON un campo `"imagen": "<id>"`. Un nodo o una variante puede cambiarla con su propio
  `"imagen"` (por ejemplo, cuando Elena sale de detrás del biombo, o en la versión «infectado»).
- Los archivos van en `Assets/Resources/Retratos/<id>.png`.
- La imagen ocupa la pantalla; el panel de opciones y el subtítulo van encima, como ahora.
- **Si falta una imagen, el diálogo funciona igual** sobre una tarjeta oscura con el nombre del sitio. Así la demo no
  depende de tenerlas todas.
- En la puerta de noche, la imagen del visitante se ve recortada en el círculo de la mirilla.

## Estilo (para que todas parezcan del mismo juego)

- 960 × 540 píxeles, apaisada. Se enseña con el mismo grano y la misma resolución baja que el resto del juego.
- Paleta desaturada: grises, ocres, verdes apagados. **Una sola luz cálida** por imagen (una vela, una bombilla, una
  lámpara de gas, un brasero). El resto, frío.
- España rural, noviembre de 1987: hule, formica, batas de tienda, zamarras, Ducados, un calendario de la caja de ahorros.
- Casi nunca se ve una cara entera y de frente: algo la corta (una reja, un biombo, el marco de la mirilla, el contraluz).
  Referencias de tono del canon: las pinturas negras de Goya, *Silent Hill 2*, *No, I'm Not a Human*.
- Nada de sangre. Lo que inquieta es lo humano casi bien: una postura, una mano, una mirada que no cae donde debe.
- **Versión «infectado»:** la misma imagen con dos o tres cambios pequeños (la vela apagada, un paso fuera de la luz,
  la cabeza ladeada hacia el monte, las manos moradas). Quien no se fije no lo ve.

## Lista para la demo

Prioridad 1 = hace falta para que la demo se entienda. Prioridad 2 = mejora mucho. Prioridad 3 = puede esperar.

| Id | Qué se ve | Variantes | Diálogo | Prioridad |
|---|---|---|---|---|
| `tienda_remedios` | El mostrador de la tienda tras una reja. Una vela, un transistor, las manos de Remedios y el humo de un Celtas | `_infectada` (vela apagada) · `_cerrada` (la persiana y una nota) | D08 | 1 |
| `dispensario_biombo` | La consulta: un biombo con una lámpara de gas detrás y la silueta de Elena | `_cerca` (Elena fuera del biombo, con una linternita, mirando a cámara) | D09 | 1 |
| `puerta_maruja` | Una puerta de la calle Real, cerrada, con gatera. Sale un hilo de calor | `_abierta` (el pasillo, y al fondo la puerta de la alcoba con luz de brasero por debajo) · `_precintada` · `_entornada` | D10 | 1 |
| `cordon_j12` | La calle sur con niebla baja: un Land Rover cruzado y un hombre a contraluz de los faros | `cordon_v13` (cinta y dos hombres con máscara al cuello) · `cordon_s14` (soldados) · `corrales` (la niebla saliendo de la pista) | D11 | 1 |
| `expediente` | Una mesa del archivo: la carpeta abierta, tres certificados iguales y una firma | `_firma` (primer plano de la firma de Manuel) | D12 | 1 |
| `ventanilla_salcedo` | La ventanilla del ayuntamiento, con reja: unas manos, una gorra de plato, una libreta de hule | — | D07 | 2 |
| `parada_pilar` | La parada del coche de línea. Pilar de espaldas a la carretera, con cuadernos contra el pecho | `_escuela` (en la puerta, con maleta) · `_infectada` · `cuadernos` (un dibujo de niño: «el señor que mira») | D13 | 2 |
| `surtidor_matias` | La gasolinera: Matías agachado junto a una Montesa, de espaldas, bombeando a mano | `_infectado` | D14 | 2 |
| `casa_abuelo_puerta` | La puerta de la casa del abuelo y una llave en una mano | — | D15 | 1 |
| `casa_abuelo_cocina` | Un plato, el calendario en octubre, una radio con el dial encendido | — | D15 | 2 |
| `casa_abuelo_sotano` | El laboratorio: jaulas vacías, una lata sellada, un aparato con aguja, un cuaderno, planos | — | D15 | 1 |
| `casa_abuelo_carta` | Un sobre con el nombre «Daniel», encima del cuaderno | — | D15 | 1 |
| `mara_control` | Focos de un convoy y una mujer a contraluz, con una carpeta | — | D16 | 1 |
| `mirilla_remedios` | Vista por la mirilla, bajo la bombilla del porche: Remedios con la bata y una bolsa | `_infectada` (un paso fuera de la luz) | D17 | 1 |
| `mirilla_tomas` | Tomás con zamarra y el perro pegado a las botas | `_infectado` (sin perro) | D17 | 1 |
| `mirilla_matias` | Matías con el casco de la moto en la mano | `_infectado` (de pie en la niebla, a diez metros) | D17 | 1 |
| `mirilla_pilar` | Pilar con un abrigo de ciudad y cuadernos | `_infectada` (en la sombra) | D17 | 1 |
| `mirilla_elena` | Elena con el maletín agarrado con las dos manos | — | D17 | 2 |
| `mirilla_maruja` | Maruja, con una cartilla en la mano | — | D17 | 3 |
| `mirilla_ojo` | La mirilla a oscuras: un ojo demasiado húmedo, muy cerca | — | `noche_mirilla` | 1 |
| `fred_cocina` | Fred en la silla de la cocina, mirando el monitor apagado (se puede sacar de su modelo 3D) | `fred_escalon` · `fred_bar` · `fred_valla` | D02–D04 | 2 |
| `emisora` | La emisora de la cabaña, con el piloto encendido | `_canal5` | D05, D06, D18, D19 | 2 |
| `trajes` | Hombres con monos blancos sacando un colchón, un brasero y una jaula con un canario | — | `valdara_trajes` | 2 |
| `cuerpo_portal` | Un portal, una manta, una mano | — | `valdara_cuerpo` | 2 |
| `bar_velas` | El bar a oscuras, con velas | `bar_sillas` (todas las sillas mirando a la puerta) | `valdara_bar` | 3 |
| `esquelas` | La puerta de la iglesia con esquelas | — | `valdara_iglesia` | 3 |
| `carta_sofia_1` · `carta_sofia_3` · `carta_sofia_4` | Tres hojas escritas a mano con la letra de Sofía (redonda, rápida). El texto está en `CARTAS_SOFIA.md` | — | Escritorio | 1 |
| `carta_daniel_2` | Hoja de libreta de campo, letra pequeña y recta, con tachones que se leen | — | Escritorio | 1 |
| `sobre_sellado` | Un sobre cerrado, con sello y dirección, de pie contra un flexo | `carta_daniel_5` (la hoja de dentro) · `_posdata` (hueco para la posdata de cada partida) | Escritorio · `demo_cierre` | 1 |
| `casete` | Una casete: «Para el monte. Cara B: para cuando no cojas el teléfono» | — | Escritorio | 2 |
| `postales_abuelo` | Un taco de postales de Navidad con goma; la de encima empieza «Danielito:» | `_1979` («Este año no vengas») · `_1986` | Cajón | 2 |
| `foto_escuela` | Foto escolar, «Valdara, curso 1971–72», y el reverso con nombres a lápiz | — | Manual del capataz | 2 |

**Total:** 34 imágenes base y unas 25 variantes. Con las 20 de prioridad 1 y sus variantes de infectado la demo ya se
entiende.

**Quién las hace.** Una persona: no se generan aquí. Antes de hacer las 26, conviene hacer dos de prueba
(`tienda_remedios` y `mirilla_tomas`, con sus variantes) para fijar el estilo.
