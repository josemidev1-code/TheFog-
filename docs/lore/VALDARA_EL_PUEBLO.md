<!-- Propuesta escrita por Claude (Fable 5.2) el 9/12/2026, hilo «historia-lore». PENDIENTE DE APROBACIÓN DE JOSEMI. No toca código, datos ni escenas. -->

# THE FOG — Valdara: el pueblo, el valle y la mina

**Estado: propuesta.** Todo lo que lleva ★ es nuevo y no es canon hasta que Josemi lo apruebe. Lo que no lleva ★ ya
está en el canon, en el guion o en los datos del juego, y aquí solo se ordena. Donde este documento choque con
`CANON_Y_MOTOR.md` o con `GUION_MAESTRO.md`, mandan ellos.

**Para qué sirve.** Hasta hoy Valdara era una lista de sitios con diálogo (tienda, dispensario, ayuntamiento…) y un
trazado de cuatro calles. Faltaba el pueblo de debajo: por qué existe, de qué vivía, quién falta, cómo se llama cada
cosa y qué historia tiene cada esquina. Con esto, cualquier hilo que escriba un texto, coloque un objeto o pinte una
imagen saca de aquí el nombre, el año y el detalle, y todos dicen lo mismo.

Plano del pueblo y del valle, en boceto: `docs/lore/bocetos/valdara_plano_pueblo.png` y `valdara_plano_valle.png`. Lámina de
modelos que faltan: `docs/lore/bocetos/valdara_lamina_modelos.png`.

---

## 1. Valdara en una página

- **Dónde:** montaña oriental de León, en un valle ciego. Una sola carretera, que entra por el norte: baja del puerto,
  cruza el río por **el puente de La Carbonera** y muere en la plaza. Al sur del pueblo ya no hay carretera: hay
  corrales, la pista de la mina y el monte.
- **Cuánta gente:** ★ 1.900 vecinos en 1925, cuando la mina iba bien; 640 en 1973, cuando cerró; **312 en el padrón
  de 1986**. La semana del juego hay menos: el miércoles 11 era San Martín y medio pueblo estaba en la feria de
  ganado de la cabeza de partido (apartado 7).
- **De qué vivía:** del plomo. La mina **La Encontrada** ★ (galena con algo de plata) dio trabajo de 1887 a 1973.
  Desde 1978 la explota «en investigación» Vértice Prospecciones, con cuarenta hombres y dos turnos.
- **De qué vive ahora:** de las pensiones de silicosis, de cuatro rebaños, del jornal de Vértice y de callar.
- **Lo que se nota al llegar:** un pueblo hecho para dos mil personas en el que viven trescientas. La calle Mayor
  tiene media fila de persianas bajadas (lo dice el diario de Daniel). Hay un casino sin socios, una escuela con
  doce críos donde hubo cuatro aulas, y un economato tapiado.
- **La frase del pueblo:** «Aquí lo que no se dice no ha pasado.»

**El nombre** ★. *Val de Ara*, el valle del altar. En el muro sur de la iglesia hay una piedra romana puesta del
revés, con letras gastadas. Los viejos dicen que estaba en la boca de la mina vieja y que el cura de entonces la
subió «para que no se quedara abajo». Nadie sabe leerla. (Lo que dice está en el apartado 8: no hace falta para
jugar, y es de las cosas que se encuentran a la segunda partida.)

---

## 2. El valle

Norte arriba. El juego ya usa estos nombres; las distancias son nuevas ★ y están pensadas para que cuadren con lo que
dicen las cartas (cuatro horas andando con críos hasta el collado, la furgoneta que se cala en el puerto).

| Paraje | Qué es | Qué se ve y se oye | En el juego |
|---|---|---|---|
| **El puerto del Pando** ★ (1.430 m) | El paso por donde entra la carretera. Catorce curvas | Postes de nieve pintados de rojo y blanco, un quitamiedos oxidado, niebla que se queda del lado de Valdara | Donde se le caló la furgoneta a Daniel (diario del 11). «Los camioneros del puerto» oyen el canal 16 |
| **El puente de La Carbonera** | Puente de piedra de un ojo sobre el río, a 2 km del pueblo. Al lado, los hornos viejos de hacer carbón de roble | Agua negra y lenta. El pretil mojado aunque no llueva | «Cortado por la niebla» desde el jueves (primera llamada de Salcedo). El sábado está aquí el control de Mara |
| **El río Sordo** ★ | El río del valle. Baja sin ruido porque va sobre lodos de lavadero | Orillas grises, sin hierba. No hay ranas | Tomás lo cruza «por el vado». La niebla «no viene del río»: lo dice la cámara 01 |
| **La gasolinera de la carretera** | Un surtidor de manivela y una caseta, a 60 m de la primera casa | La manguera colgando, un cartel de aceite, una Montesa | Matías (`matias_surtidor`) |
| **Valdara** (1.080 m) | El pueblo. Apartado 4 | — | Escena `Valdara.unity` |
| **Los corrales** | Las últimas tapias al sur del pueblo. De ahí sale la pista | Portones, estiércol viejo, perros atados | Por aquí se rodea el cordón y se ve salir la niebla de la pista (`p_niebla`) |
| **La pista de la mina** | Camino de tierra para camiones, de los corrales a la bocamina y, por la ladera, hasta la torre | Rodadas hondas, un poste con un foco apagado | Cámara 03. Aquí estaba parado Fred la primera noche |
| **La mina La Encontrada** ★ | Apartado 5 | — | La valla (`fred_valla`), `camaras_cajas`, los finales |
| **El monte de Valdara** | La ladera de pino y roble entre el pueblo y la mina. Debajo están las galerías viejas | Pinos derechos, suelo de aguja, ningún pájaro desde el jueves | Escena `Bosque.unity`: el cuartel, el sendero y la torre |
| **El cuartel del guarda** (1.310 m) | La casa de Daniel. Los del pueblo la llaman así porque hasta 1973 fue de los guardas jurados de la Compañía ★ | Troncos, estufa, un pozo con brocal, la furgoneta | Donde empieza cada día |
| **La torre / Puesto Forestal 03** (1.340 m) | Torre de vigilancia de incendios. Debajo, los extractores | Un zumbido que se nota más en los pies que en los oídos | Cabina, emisora, cámaras, la trampilla con candado |
| **El Collado** (1.520 m) | El paso alto por donde el tendido eléctrico sale del valle. Allí está la boca de ventilación vieja | Una reja en el suelo, del tamaño de una puerta. En enero salía aire templado | `d_respira`; por aquí «se sale» a pie siguiendo los postes (final C) |
| **Las Peñas** (1.700 m) | Los pastos altos y los farallones de encima de la mina. La majada de Tomás | Hierba rala, un chozo de piedra, un abrevadero. «Algo zumba» | Las ovejas muertas de la tele; hacia aquí miran los infectados |
| **La Solana** ★ | La ladera de enfrente, al este, donde da el sol. Huertas abandonadas y el cementerio | Bancales caídos, manzanos sin podar | El cementerio (apartado 4.9). Desde aquí se ve la torre encendida de noche |

**Lo que el paisaje dice sin decirlo** ★ (para el constructor y para las imágenes): en Valdara todo lo que tiene que
ver con la mina está **al sur y arriba**, y todo lo que es de la gente está **al norte y abajo**. La torre queda en
medio. Cuando la niebla baja, baja de sur a norte, calle por calle, y el orden en que se cierran las casas es ese.

---

## 3. Historia

Lo que ya era canon va sin marca. El resto, ★.

| Año | Qué pasó |
|---|---|
| s. I–II ★ | Los romanos sacan plomo del valle. Queda una galería corta, tapiada con piedra seca, que el pueblo llama «la de los moros». Y una piedra con letras, la del muro de la iglesia |
| 1887 ★ | La **Compañía Minera de Valdara** (capital de Bilbao) abre La Encontrada. El nombre se lo pone el ingeniero porque el filón «ya estaba encontrado»: siguieron la galería vieja |
| 1890–1925 ★ | Los años buenos. La Compañía levanta el economato, el casino, las escuelas, el lavadero de mineral y las dos filas de casas de la calle Mayor. La iglesia estrena campana (1902) |
| 1934–1937 ★ | El frente pasa por la montaña. En octubre del 37, al caer el norte, once hombres de Valdara **se van al monte**. Tres vuelven en el 46. De los otros no se habla. Desde entonces, en Valdara «irse al monte» se dice bajando la voz |
| 1949 ★ | Manuel Arintero, treinta y siete años, sube a capataz de ventilación. Lo será treinta años |
| 1963 | Nace Daniel. Ese mismo año nace Julián, el hijo de Fred |
| 1968 | Baja el plomo. Media cuadrilla emigra a Alemania y a Bélgica. Se va el padre de Daniel, barrenero. Manda dos giros |
| 1973 | La Compañía cierra la mina. En septiembre, la madre de Daniel se lo lleva a Valladolid en el coche de línea de las siete |
| 1978 | Vértice Prospecciones S.A. reabre la galería 7 con un permiso de investigación. En otoño, a cuarenta metros de la galería vieja, la cuadrilla de Anselmo da con «algo que no parecía una veta ni una piedra» |
| 6/3/1979 ★ (el canon dice «marzo») | El accidente de la galería 7. Tres certificados de defunción con la misma hora (las once y diez) y la misma letra, y dos nombres tachados a regla. Se declara **grisú** (ver el aviso de abajo). Fred sale cojo. Elena firma. Manuel firma «ventilación conforme» |
| 1979–1981 | Vértice sella la galería 7 y construye bajo el monte los extractores. Encima levanta una torre «de incendios»: el Puesto Forestal 03 |
| 1980 ★ | Se cierra el puesto de la Guardia Civil de Valdara «por reorganización». Desde entonces el orden lo lleva la Policía Municipal: un cabo y, hasta 1985, un guardia |
| 1981 | Manuel se lleva un trozo de la veta en el bolsillo del mono |
| 1984 | La fuga del sótano. Se mueren los conejos de media calle de la Fuente |
| 1985 ★ | El último ingeniero de Vértice que vivía en el pueblo se muda a León. Desde entonces la empresa sube y baja en Land Rover y no para en el bar |
| Verano de 1987 | Manuel pide la plaza de vigilante para su nieto, sin decírselo. En agosto empieza a dolerle la pierna |
| 17/10/1987 ★ (el canon dice «octubre») | Muere Manuel, en su casa. La esquela la pagan «sus vecinos» |
| 2/11/1987 | Vuelve Daniel |
| 11/11/1987 | San Martín. Por la tarde, Varela ordena volar la galería 7. A las cuatro de la madrugada, el apagón |

> **Aviso: el grisú no existe en una mina de plomo.** El grisú es el metano de las capas de **carbón**. En un filón
> de galena no lo hay, y eso lo sabe cualquiera que haya picado en La Encontrada. Hoy el juego lo usa como si fuera
> una explicación creíble. Propuesta ★: **no cambiar nada del canon y convertirlo en la mentira más descarada del
> pueblo.** La empresa puso «grisú» porque es la palabra que entiende un gobernador civil y un periódico de León, y
> todo Valdara tuvo que tragarse en 1979 que sus hombres habían muerto de algo que en su mina no hay. Por eso la
> palabra escuece tanto, y por eso basta que un minero viejo la diga con retintín para que el jugador entienda
> (`p_grisu`). Frases para quien las necesite, todas ★:
> - Eusebio: «Grisú. Treinta años de artillero en el plomo y no he visto una lámpara ponerse azul en mi vida.»
> - Fred: «En el plomo no hay grisú. Hay polvo, hay agua y hay capataces.»
> - Remedios: «Grisú, pusieron. Como si fuéramos de Sabero.»
> - Daniel, ante el expediente: «Grisú. En una mina de plomo. Ni en eso se esmeraron.» (alarga la línea ancla que ya
>   tiene D12).

**Tres veces enterrado** ★. La idea que une toda la historia, y que da sentido al título del arco de la biblia («Lo
que dejamos bajo tierra»): lo de la galería 7 ya lo habían encontrado antes, y cada vez se hizo lo mismo.

1. Los romanos lo tapiaron con piedra seca y pusieron un altar en la boca.
2. En 1979 se selló con hormigón y se le puso encima una torre.
3. El miércoles se le echó el monte encima con dinamita.

Nadie lo arregló nunca: se tapó. Daniel es el primero al que le toca decidir otra cosa. El juego no lo dice; quien
junte la piedra de la iglesia, «la de los moros» y el cuaderno de 1978, lo ve.

---

## 4. El pueblo, calle a calle

Las coordenadas son las del constructor (`degradacion.json`, `PuebloBuilder`). Norte = hacia el monte del cuartel y
la carretera; sur = hacia la mina.

### 4.1 La entrada (norte)

- **La gasolinera** (11, −96). ★ Es de Olegario, el del bar: la lleva Matías a ratos a cambio de gasolina para la
  Montesa. El surtidor es de manivela, así que funciona sin luz: es el único sitio del valle donde aún se puede
  repostar, y el viernes ya lo sabe todo el mundo.
- **La parada del coche de línea** (5, −105). Un poste, un banco de piedra y un horario de chapa. ★ El horario viejo
  (salida a las ocho) tiene pegada encima una tira de papel con el nuevo: «a partir del lunes 16, a las siete». Es
  la noticia del informativo del prólogo. El lunes 16 es el último día del juego: el coche que tendría que estrenar
  horario ese día no va a subir.
- **Donde aparca Daniel** (−2, −100). Bajo un nogal ★ que no ha soltado la hoja. El viernes la tiene toda en el suelo,
  de golpe, verde todavía.

### 4.2 Calle Real (norte, x = 0)

La calle por la que se entra. Casas de labradores, anteriores a la mina: piedra, corredor de madera, portón.

- **La primera casa** (−1,6, −110): el perro de la argolla (`valdara_perro`). ★ La casa es de los Peña, los del crío
  que cojea. El jueves están; el viernes, el perro sigue y ellos no abren.
- **Casa de Maruja y Eusebio** (−1,8, −113,5): la puerta con gatera, el hilo de calor.
- ★ **La fragua de Ceferino**: un portalón tapiado con tablas desde 1979. Ceferino Lera, hermano de Tomás, es uno de
  los dos nombres tachados a regla. Dentro, por una rendija, se ve el yunque y un mandil colgado. Tomás pasa por
  delante todos los días y no mira.

### 4.3 La plaza (0, −150)

Empedrada, con soportales de madera en el lado oeste ★. En el centro, **la fuente**: un pilón redondo con un caño de
hierro. ★ Lleva una placa: «La Compañía Minera al pueblo de Valdara, 1902». El agua viene de un manantial de la
Solana, no del río: por eso se puede beber. El sábado el caño gotea más despacio.

- **El ayuntamiento** (lado norte): balcón corrido, reloj en la espadaña, la ventanilla de Salcedo, el archivo en la
  planta alta, el bando en la fachada. ★ El reloj se paró el jueves a las cuatro y diecisiete, como todos los
  eléctricos del pueblo. Es la misma hora del despertador de Daniel y de la carta de ajuste de la tele. Nadie lo ha
  puesto en hora: «¿Para qué, si no hay luz?»
- **El alcalde** ★: don Servando Getino, de sesenta y seis años, alcalde desde 1971. No sale en el juego: bajó el
  miércoles a la feria de San Martín con los ganaderos y no ha podido volver (o no ha querido). Su sello sigue
  saliendo en los bandos porque lo pone Salcedo.
- **El bar** (lado oeste). ★ El letrero dice «CASINO»: fue el casino de la Compañía, con su mesa de billar y su
  reglamento enmarcado («Se prohíbe hablar de trabajo»). Todo el mundo lo llama «el Casino» aunque hace catorce años
  que es un bar. Lo lleva **Olegario**, «Gario». Detalles: la máquina de café que no funciona, el transistor a
  pilas, una foto de la cuadrilla de 1952 detrás de la barra (apartado 8), un almanaque de la Caja de Ahorros.
- **La iglesia de San Martín** ★ (lado sur): el patrón del pueblo es el santo del día del desastre. La fiesta se
  dejó de hacer en 1973; ya solo se va a la feria de abajo. Campanario de 17 m, la campana de 1902, las esquelas en
  la puerta. En el muro sur, la piedra romana. **No hay cura**: don Abilio lleva tres parroquias, sube los domingos
  y este domingo no sube (la misa sin cura de `d15_iglesia`).
- **Quién toca la campana.** El guion dice «alguien tira de la cuerda a mano». ★ Propuesta: que **no se sepa nunca
  del todo**. La cuerda cuelga hasta el atrio; cualquiera puede. El jueves la toca la sacristana, Visi. El viernes
  suena media hora antes y Visi dice que ella no ha sido. El sábado suena con Visi delante de Daniel, en la tienda.
  El domingo la toca «alguien que no sabe» (ya está escrito). Es de las cosas casi bien: el aviso que protege al
  pueblo cada tarde lo da alguien que nadie ve.
- **Los ultramarinos de Remedios** (esquina de la plaza con la calle Mayor): la reja, la vela, el transistor. ★ En el
  escaparate, tapado con papel de estraza por dentro desde el viernes, quedan a la vista tres botes de melocotón y
  un cartel de Nitrato de Chile.
- **El dispensario** (lado este): ★ es el antiguo botiquín de la Compañía. Sobre la puerta aún se lee, repintado
  encima, «BOTIQUÍN». Tiene un generador pequeño en el patio (el que pide gasolina) y una sala con seis camas de
  hierro que no se usaban desde 1973.

### 4.4 Calle Mayor (este, z = −150)

La calle de la Compañía: dos filas iguales de casas de minero, de una planta, con el número pintado en un azulejo.
Aquí vivían los de fuera, y aquí es donde hay más persianas bajadas.

- **La escuela** (24, −148): un edificio de 1910 con cuatro aulas, de las que se usa una. Pilar vive encima. ★ En el
  dintel, en piedra: «ESCUELAS DE LA COMPAÑÍA — NIÑOS» a la izquierda y «NIÑAS» a la derecha. La tercera ventana era
  la de Daniel (`PASADO_DANIEL`).
- ★ **El economato**: tapiado desde 1973. En la tapia, pintado a brocha y medio borrado: «AQUÍ SE DEBE». Nadie
  recuerda quién lo puso. Los de los monos blancos lo usan el sábado de almacén: es donde meten lo que sacan de las
  casas.
- ★ **La casa de Fred**: el número 14. La persiana subida, la puerta sin llave. Dentro, dos platos puestos desde el
  miércoles: Fred no los ha quitado.
- ★ **La cabina de teléfono** (la de `dia_cabina`): al final de la calle, junto al economato. Sin línea desde el
  jueves; suena una vez, de día.

### 4.5 Calle de la Fuente (oeste, z = −150)

Se llama así por el lavadero del final, no por la fuente de la plaza. Es la calle vieja, estrecha y en cuesta.

- **La casa del abuelo** (−40, −148): dos plantas, corral detrás, la puerta del sótano por el corral. Las jaulas de
  los conejos, vacías, contra la tapia. El calendario en octubre.
- ★ **El lavadero**: cubierto, con dos pilas de piedra. El agua entra por un caño y sale hacia el río. En 1984,
  después de la fuga, Manuel pasó aquí una semana entera «arreglando el desagüe». Lo que hizo fue desviar el caño:
  el agua que salía de su corral ya no pasa por las pilas. Nadie se lo pidió y nadie le preguntó.
- ★ **Las casas vacías de la acera de los conejos**: tres seguidas, las tres con el mismo año de cierre pintado por
  los del catastro: 1985. Son las de las familias que se fueron después de la fuga, sin saber por qué se les morían
  los animales.

### 4.6 La calle sur («la calle de abajo»)

Oficialmente ★ **calle de la Mina**; nadie la llama así. Baja de la iglesia a los corrales. Es la primera que se
acordona y la primera que se vacía.

- ★ **El cuartel viejo de la Guardia Civil**: una casa con el escudo arrancado y la sombra del escudo en la cal. Cerrado
  desde 1980. El jueves, el Land Rover de Vértice está cruzado justo delante: usan el patio.
- **Los corrales** y, pasada la última tapia, **la pista**.

### 4.7 Lo que no está en ninguna calle

- ★ **El cementerio**, en la Solana, a diez minutos andando por un camino con cipreses. Tiene una fila aparte, pegada
  a la tapia norte, con tres lápidas iguales pagadas por la empresa: «6 de marzo de 1979». La tumba de Manuel está
  en la otra punta, sin lápida todavía: un número en una estaca. Es una parada posible (apartado 9 de
  `MEJORAS_JUGABILIDAD_Y_LORE.md`).

---

## 5. La mina La Encontrada ★

Casi todo es nuevo: el canon solo fija la galería 7, la galería 2 («salir por la dos», la caldera de la purga), la
bocamina, la valla de Vértice y los extractores de debajo de la torre. Esto lo ordena para que Fred, Eusebio, el
cuaderno y los planos del sótano hablen de la misma mina.

- **Siete galerías**, numeradas por antigüedad. La 1 es «la de los moros», la romana: corta, tapiada. De la 2 a la 6
  son las de la Compañía (1887–1973). La 7 es la de Vértice (1978), abierta **desde la 6 hacia la 1**: por eso el
  hallazgo estaba «a cuarenta metros de la galería vieja».
- **La bocamina de la 2** es la entrada general: un arco de piedra con la fecha 1887 y una reja. Por aquí entra y sale
  el personal. Dentro, a cincuenta metros, está **la caldera**: la calefacción de los vestuarios y del tiro de
  invierno. Es la que el abuelo quiere encender para la purga.
- **La bocamina de la 7** está doscientos metros más arriba, dentro de la alambrada nueva. Es la de las cajas y la
  luz de carburo. Desde el miércoles, un tapón de escombro.
- **El tiro.** Una mina respira: el aire entra por abajo (la 2) y sale por arriba (el Collado). Manuel se pasó treinta
  años cuidando ese tiro. En 1979 le pidieron lo contrario: que el aire de la 7 **no saliera nunca**. Lo que hizo fue
  cortar el tiro natural y poner extractores que chupan de las galerías viejas hacia un filtro, **bajo el monte,
  donde hoy está la torre**. Mientras hay corriente, la mina respira hacia dentro. Cuando se va la luz, vuelve a
  respirar como siempre: hacia el Collado, hacia la pista y hacia el pueblo.
- **La purga** (ya en la cinta del abuelo): dar la vuelta al tiro y encender la caldera de la 2, para que una noche
  entera de aire caliente barra las galerías. Dos llaves a la vez (una en la torre y otra en la 2), y la válvula
  buena de la página cuarenta.
- **Lo que hay fuera:** el **lavadero de mineral** (naves de chapa sin techo junto al río; de ahí los lodos grises
  del Sordo), la **lampistería** y los **vestuarios** (las perchas de cadena aún cuelgan del techo, con monos de
  1973), el **polvorín** (una caseta de hormigón con puerta de hierro, aparte, de donde salió la dinamita del
  miércoles) y la **escombrera**, que es el montículo pelado que se ve desde la torre.
- **La alambrada de Vértice:** malla nueva sobre postes de hormigón, con carteles amarillos sin nombre de empresa:
  «PROHIBIDO EL PASO — TRABAJOS DE INVESTIGACIÓN». Es lo único nuevo y limpio de todo el valle.

**Por qué las cámaras miran donde miran** ★ (la biblia lo apuntaba; aquí se concreta). La 01 (sendero), la 02 (camino
de Valdara), la 03 (pista de la mina) y la 04 (cuartel) no vigilan incendios: vigilan **los cuatro caminos por los
que alguien puede llegar a la trampilla de debajo de la torre**. Para vigilar un monte se pondrían mirando a las
copas, no a los caminos. Daniel puede darse cuenta solo (apartado 3 de `MEJORAS`).

---

## 6. Vértice Prospecciones S.A. ★

- **Qué es para el pueblo:** «la empresa». Sede en Madrid, oficina en León, permiso de investigación renovado cada
  dos años desde 1978. Nunca ha vendido un kilo de plomo. Paga puntual.
- **Qué es de verdad:** una sociedad de tres socios que encontró algo que no sabe vender y que no puede soltar. No
  hay plan maestro: hay nueve años de ir tapando. Eso es lo que hace creíble a Varela (biblia: «sin monólogo de
  villano»): no quiere nada grande. Quiere que el lunes siga siendo como el martes pasado.
- **La contrata:** el contrato de Daniel lo firma **Servicios Forestales del Noroeste S.L.**, que es de Vértice. La
  torre la «cedió» la empresa al Estado en 1981 a cambio de mantenerla ella. Por eso el puesto se llama Forestal y
  lo paga una mina.
- **La gente:** Arturo Varela (director técnico); un turno de día de veintidós hombres (Matías entre ellos); un
  **turno de noche** de seis, que es el que entra bajo la torre y el que habla por el canal 5; y desde el miércoles,
  los de los monos blancos, que no son de Valdara y no saben los nombres de las calles.
- **Lo que se ve de ellos:** Land Rover Santana cortos, blancos, con la matrícula de Madrid; una furgoneta blanca
  sin rótulo; cajas de madera con cinta marrón; sobres con membrete; billetes nuevos. Hablan de usted, dicen
  «incidencia», «personal», «instalaciones» y «el puesto».
- **El logotipo** (para papeles, placas y la trampilla): una **V** cuyo vértice es una punta de pico, dentro de un
  círculo, en verde botella. Debajo, en mayúsculas estrechas: VÉRTICE PROSPECCIONES S.A.

---

## 7. La vida del pueblo

**San Martín, 11 de noviembre.** Es el eje de todo y hasta ahora solo salía como noticia de la tele.

- Es el día de la matanza («a cada cerdo le llega su San Martín»): el diario de Daniel ya lo dice.
- Es ★ el patrón de Valdara y el nombre de su iglesia.
- Es la **feria de ganado** de la cabeza de partido (la del informativo: «más de mil reses vendidas»). ★ El miércoles
  bajaron a la feria unos sesenta vecinos: los ganaderos, el alcalde, media cuadrilla del turno de día. Algunos
  volvieron de noche, antes de la niebla. Los demás se han quedado al otro lado del puente.
- Consecuencia para el juego ★: **en Valdara, esta semana, faltan sobre todo hombres de entre treinta y sesenta
  años.** Por eso quien abre las puertas son mujeres, viejos y críos; por eso Salcedo está solo; por eso nadie
  organiza nada. No hace falta explicarlo: una línea de Remedios («Los hombres, en la feria. Mira qué día fueron a
  elegir») y una lista en la libreta de Salcedo con dos columnas: «faltan» y «están abajo».
- Y Varela eligió ese día para volar la galería **precisamente por eso** ★: medio pueblo fuera y el ruido de los
  cohetes de la feria. No es casualidad y nadie lo dice.

**Lo que se dice y cómo.** Leonés de montaña, sin exagerar (dos o tres por conversación como mucho, y nunca en boca
de Pilar, de Matías ni de los de Vértice): *rapaz* (crío), *prestar* (gustar: «no me presta nada»), *la lumbre*, *el
escaño* (el banco de la cocina), *la hornilla*, *la caleya* (el callejón), *andar al jato* (ir con el ganado), *el
relevo* (el turno), *el guaje* (el ayudante del picador). Tratamiento: de tú entre vecinos, «señora Remedios» de
crío a mayor, de usted a la médica y a los de fuera.

**Cosas de 1987 que se pueden poner sin miedo:** Ducados y Celtas cortos, coñac Soberano, Mirinda, Cola Cao, latas de
melocotón, hule de cuadros, braseros de picón, estufas de butano que nadie usa porque el camión del butano no sube
desde el martes, el transistor con la radio nacional, la tele en dos cadenas, el Teleprograma, las monedas de cien
con el rey joven, los billetes de mil verdes, las cartillas de la Caja de Ahorros, la cartilla del médico, el
estanco que es también el bar. **Que no se puede poner** (no existían o no llegaban): móviles, mandos a distancia en
un pueblo así, euros, tele privada, contestadores.

**Horarios del pueblo sin luz** ★: se levanta con el día (hacia las ocho menos cuarto), se come a la una y media, y
a la campana todo el mundo dentro. Anochece hacia las seis menos diez. Es la regla de las tres paradas vista desde
dentro: nadie abre la puerta después de la campana, tampoco a Daniel.

---

## 8. Lo que esconde cada sitio (cosas encontrables nuevas ★)

Textos de juego propuestos. Ninguno es obligatorio; cada uno refuerza una pieza de la verdad que ya existe por otro
camino, de modo que no cambian las cuentas del guion (cada pieza por tres caminos o más). Los reparte el coordinador.

| Dónde | Qué | Texto | Refuerza |
|---|---|---|---|
| Muro sur de la iglesia | La piedra romana, del revés | Daniel: «Letras de hace dos mil años, puestas boca abajo. O no sabían leerlas o sabían demasiado.» Si vuelve con el cuaderno del abuelo (`cuaderno_daniel`), encuentra la copia a lápiz que hizo Manuel, ya del derecho: «DIS · INFERIS · QVI · HIC · MANENT» y debajo, con su letra: «A los dioses de abajo, que aquí se quedan. No se quedaron.» | `p_fuga`, tono |
| El Casino, detrás de la barra | Foto de la cuadrilla, 1952. Veintidós hombres ante la bocamina de la 2 | «El abuelo es el único que no mira a la cámara. Mira hacia dentro.» Con `vio_expediente`: «Cuento los del 79. Están los cinco. Alguien les ha hecho una cruz pequeña a tres, a boli. A los otros dos, no.» | `p_grisu` |
| La parada | El horario de chapa con la tira de papel | «A partir del lunes 16, a las siete. Lo pegaron con mucho cuidado.» | Tono; cuenta atrás |
| El economato | La pintada «AQUÍ SE DEBE» | «Lleva ahí desde antes de que yo naciera. No dice quién debe ni a quién.» | Tono; el sobre de Remedios |
| La fragua tapiada | El mandil colgado | Sin texto el jueves. Si Tomás ha contado lo de su hermano: «Ocho años colgado. No tiene polvo.» | Tomás; `p_grisu` |
| El lavadero | El caño desviado | «El caño nuevo no pasa por las pilas. Es obra del abuelo: las soldaduras, como las de casa.» | `p_fuga` |
| Vestuarios de la mina (sábado, con Fred) | Las perchas de cadena | Fred baja una sin mirar el número. «La mía.» Luego señala otra, más alta. «La de tu abuelo. Colgaba el mono más arriba que nadie, para que no se lo tocaran.» | Fred; `p_firma` |
| La torre, bajo el banco de la cabina | Una pegatina amarillenta: «Rev. extractores — M.A. — 9/79, 3/80, 9/80…» hasta «9/87» | «M.A. Cada seis meses, ocho años. La última, en septiembre. Con la pierna así.» | `p_torre`, `p_firma` |
| El cementerio | Las tres lápidas iguales | «Pagadas por la empresa. Las tres con la misma letra. Otra vez.» Con `p_grisu`: «En la de Anselmo hay flores de plástico. Remedios sube. Sabe que está vacía y sube.» | `p_grisu`; Remedios |
| El dispensario, sala de camas | Seis camas de hierro y una estufa de butano sin bombona | «Seis camas. Yo tengo cuatro y media docena de mantas.» | Recursos: el espejo del cuartel |

---

## 9. Día a día, lugar por lugar ★

Compatible con `DIAS.md` y con `degradacion.json`; añade el detalle que cambia en cada sitio para que el jugador que
vuelve a pasar note algo, aunque no entre. Una cosa por sitio y día, pequeña y visible desde la calle.

| Sitio | Jueves 12 | Viernes 13 | Sábado 14 | Domingo 15 |
|---|---|---|---|---|
| El nogal de la entrada | Con hoja | Toda la hoja en el suelo, verde | Las hojas, grises y pegadas | Alguien las ha barrido en un montón. No se sabe quién |
| La fuente | Corre | Corre; hay una cola de tres con cubos | Gotea | Seca. Un cubo olvidado |
| El reloj del ayuntamiento | 4:17 | 4:17 | 4:17 | Marca las diez menos cinco: alguien lo ha movido a mano (el plazo de Varela) |
| El Casino | Velas, cinco voces | Las sillas mirando a la puerta | Cerrado, con la cena servida | La puerta abierta; el transistor encendido, sin emisora |
| Los ultramarinos | Cola | Escaparate tapado con papel | Cerrado con nota, o Remedios dentro a oscuras | La reja forzada por abajo, un palmo |
| La escuela | «Cerrada por el apagón» | Un dibujo pegado por dentro del cristal | Cuadernos y nadie | La pizarra, escrita de arriba abajo con la misma frase |
| La calle Mayor | Media fila de persianas bajadas | Dos casas más | Monos blancos, colchones en la acera | Cruces de cinta en las puertas, numeradas |
| La calle de abajo | Land Rover cruzado | Cinta y máscaras | Soldados | Nadie; la cinta en el suelo |
| El cementerio | — | Una fosa abierta, sin caja | La fosa, tapada sin cruz | Cuatro fosas en fila, abiertas, a medida |
| La campana | A las seis, Visi | A las cinco y media. Visi: «Yo no he sido» | A las cinco, con Visi delante | A las doce: «alguien que no sabe» |

La pizarra del domingo (para quien la quiera): **«No abras la ventana»**, cuarenta veces, con letra de niño.

---

## 10. Bocetos y referencias de modelos para los sitios nuevos

Nada se ha descargado ni comprado (norma 4). Estas son referencias para cuando Josemi decida.

**Bocetos hechos aquí** (dibujo, no modelo), en `docs/lore/bocetos/`, cada uno en PNG y en SVG para poder retocarlo:

- `valdara_plano_pueblo`: el pueblo calle a calle, con las posiciones del constructor y 21 sitios numerados.
- `valdara_plano_valle`: el valle entero, del puerto a Las Peñas, con las cuatro cámaras y la línea del Collado.
- `valdara_lamina_modelos`: ocho modelos que faltan, en alzado y con medidas (fuente, bocamina, lavadero, parada,
  alambrada, arqueta, piedra romana y lápidas).

Sirven para el constructor, para el mapa a lápiz de la interfaz y para quien pinte las imágenes 2D o modele en
Blender. Están dibujados por código (no son fotos ni salen de ningún asset de terceros).

**Modelos que pedirían los sitios nuevos** (formato de `MODELOS_QUE_FALTAN.md`; se pueden pasar allí si se aprueban):

| Modelo | Tamaño | Para qué | Cómo conseguirlo |
|---|---|---|---|
| Piedra romana con inscripción | 0,9 × 0,5 × 0,25 m | Muro sur de la iglesia | Blender a mano: un bloque con textura. Las letras, en la textura |
| Placa de la fuente (1902) y horario de chapa de la parada | 30 × 20 cm | Detalles de lectura | Blender: planos con textura |
| Pilón de fuente con caño de hierro | Ø 2,4 m | La fuente de la plaza (hoy son cajas) | Tripo, o modelar: es un cilindro con brocal |
| Lavadero cubierto de dos pilas | 6 × 4 × 3 m | Final de la calle de la Fuente | Blender, con el kit de tejado que ya hay |
| Arco de bocamina con reja, «1887» | 3 × 3 m | La entrada de la 2; la imagen `fred_valla` | El pack **Mine** de Elbolilloduro (abajo) trae piezas modulares de mina; el arco, en Blender |
| Perchas de cadena de vestuario minero | cadena de 4 m, gancho con mono | Vestuarios (sábado, con Fred) | Tripo: es muy de época |
| Postes de alambrada de hormigón con malla y cartel amarillo | 2,2 m | La valla de Vértice | Blender: modular, simple |
| Lápida sencilla de granito (tres iguales) y estaca numerada | 0,6 × 0,9 m | Cementerio | Blender |
| Escudo arrancado (la sombra en la cal) | — | Cuartel viejo | No es modelo: una textura de pared |
| Arqueta de hormigón con tapa de hierro y la V de Vértice | 0,6 × 0,6 m | El cable enterrado del sendero (ya la pide el hilo del sendero) | Blender: una losa y una tapa |
| Poste de parada con disco y banco de piedra | 2,4 m y 1,6 m | La parada del coche de línea | Blender |

**Fuentes miradas hoy** (las dos gratuitas, «paga lo que quieras»; licencia leída en la página, no en el archivo):

| Pack | Qué trae | Licencia | Uso comercial | Atribución | Formato |
|---|---|---|---|---|---|
| [Mine](https://elbolilloduro.itch.io/mine) (Elbolilloduro) | Piezas modulares de mina. **Es del mismo autor que el kit de vegetación del bosque**, así que el estilo casa | CC0, según su página | Sí | No | .fbx, .dae |
| [PSX Houses pack](https://domi236.itch.io/psx-houses) (domi236) | Casas de estilo PS1 para sustituir las cajas de `ArquiKit` en las casas de fondo | CC0, según su página | Sí | No | Sin detallar en la página |

El hilo del sendero miró el mismo día más packs (`docs/hilos/sendero.md`, apartado 6). De su lista, el que más le
sirve a Valdara es el [PS1 PSX Graveyard Pack](https://crimsongcat.itch.io/psx-graveyard-pack) de crimsongcat: iglesia
modular con campanario, lápidas y verjas, con licencia CC BY 4.0 (uso comercial sí, **con atribución** en los créditos).

De pago, solo con permiso: [PSX Dungeon Mine Pack](https://mcsteeg.itch.io/psx-dungeon-mine-props-pack) (1 $; raíles,
entibos, rocas; uso comercial permitido, sin redistribuir).

---

## 11. Lo que Josemi tiene que aprobar

Por orden de cuánto cambia el juego:

1. **El grisú como mentira descarada** (apartado 3): se queda la palabra y se hace que los mineros la digan con
   retintín. Alternativa: cambiar la mina de plomo por una de carbón, que obliga a tocar más textos.
2. **San Martín como razón de que falten los hombres** y de que Varela eligiera ese día (apartado 7).
3. **«Tres veces enterrado»**: la galería romana, la piedra de la iglesia y el nombre del valle (apartados 1, 3 y 8).
4. **La campana que no se sabe quién toca** (apartado 4.3).
5. **Los nombres:** la mina La Encontrada, el río Sordo, el puerto del Pando, la Solana, el Casino, y el apellido
   Arintero para Manuel y Daniel (ver `PERSONAJES.md`).
6. **Ceferino Lera**, hermano de Tomás, como uno de los dos tachados de 1979.
7. Las fechas exactas: 6 de marzo de 1979 y 17 de octubre de 1987.
8. El cementerio como sitio visitable.
