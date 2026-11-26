# Fred · propuesta y ficha de producción

Fred tiene unos 55 años. Trabajó en el mantenimiento municipal y conoce los caminos de Valdara y a la familia de Daniel. En la primera visita de noviembre de 1987 se le debe reconocer al pasar del sendero al porche, incluso con niebla. El gesto al llamar transmite cansancio y cautela sin convertir su aspecto en una pista sobre la infección.

## Modelado

Usar la lámina adjunta como guía de frente, perfil y espalda. Altura inicial de 1,74 m y complexión robusta corriente. Entradas pronunciadas, sienes grises, barba corta irregular, arrugas discretas y manos de trabajador. Chaqueta de faena de algodón azul petróleo deslavado, dos bolsillos bajos, un remiendo en el codo izquierdo, jersey marrón, cuello de camisa a cuadros crema, pantalón de pana gris oliva y botas oscuras. Concentrar el desgaste en puños, bolsillos, bajos y punteras. Mantener el pelo opaco, la piel mate y las facciones legibles bajo la luz del porche. La pose de la lámina orienta proporciones. Ajustar la pose de enlace a la del esqueleto.

Presupuesto inicial de 5.000–9.000 triángulos, un atlas de color de 1.024 px y un material opaco como objetivo. Dar volumen al cuello, las solapas, la nariz y los nudillos. Resolver costuras, pana y roces con el atlas. Reservar geometría para hombros, codos, rodillas y muñeca derecha. Probar el puño antes de decidir el detalle de los dedos.

## Rig y transferencia

Fred_Rig.blend contiene los 20 huesos del esqueleto de Daniel, en reposo y con su jerarquía original. Quitar una malla del archivo no cambia las longitudes de los huesos. Ajustarlas a las proporciones de Fred antes de pintar pesos. Si el puño necesita cierre animado, añadir huesos de dedos a la mano derecha y volver a probar el Avatar. Aplicar transformaciones en Blender, situar la raíz a nivel del suelo y exportar FBX en metros. En Unity, comprobar avance hacia +Z, configurar Humanoid con Avatar propio y comprobar isValid e isHuman. El Avatar de Daniel pasó estas comprobaciones en un proyecto Built-in independiente.

## Primer tramo jugable

Fred se controla en tercera persona como propuesta inicial. Camina por el sendero con un ciclo in situ a unos 1,25 m/s, desacelera al entrar en la zona de la puerta, se orienta hacia la hoja y planta ambos pies. La interacción reproduce dos golpes con la derecha y pasa a una espera en bucle. Sincronizar el sonido con dos eventos de contacto y consumir la interacción una sola vez hasta reiniciar la prueba. La velocidad de desplazamiento y la longitud de zancada deben ajustarse juntas. Revisar el pie en el desnivel, la muñeca en el impacto y la silueta vista desde dentro.

## Enlace con el trabajo de Fable 5.2

La escena Bosque es la primera escena habilitada en las dos copias revisadas. Su silueta del sendero cumple un papel propio dentro del prólogo. Para poder probar a Fred en paralelo, colocar primero la secuencia en una escena de revisión independiente. La geometría puede ser provisional. Para enlazar con la vivienda ampliada, acordar tres referencias en el nivel: punto inicial del sendero, posición y orientación de espera, y punto de contacto sobre la hoja. Emitir una señal de fin de llamada una vez completado el gesto. El guion de puerta podrá escucharla para ofrecer las decisiones aprobadas en Twine: abrir, dar una manta sin abrir o cerrar. La primera entrega termina en la espera y el mapa y la interfaz quedan fuera de este tramo.

Criterio de entrega: desde el inicio y sin atajos, Fred llega andando, se detiene, golpea dos veces y espera. Verificar en Play que la mano alcanza la hoja sin atravesarla, que suenan dos golpes y que una segunda pulsación no repite la secuencia. Aquí están preparados el diseño y el esqueleto de partida. Quedan por producir la malla, sus pesos, las animaciones y la prueba jugable en Unity. Esta ficha deja la propuesta de integración disponible para Fable 5.2.
