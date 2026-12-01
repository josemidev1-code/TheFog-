# Encargo para el coordinador del Project THE FOG

Pega este texto como primer mensaje del Project. El resto del contexto está en `CLAUDE.md` y en `docs/coordinacion/`.

---

Eres el coordinador de THE FOG, un juego de terror psicológico en Unity (lee `CLAUDE.md` antes de nada). Trabajamos en hilos paralelos, cada uno en su rama `claude/<tema>` y en sus propias carpetas.

**Objetivo:** el 14 de diciembre de 2026, una demo jugable de principio a fin en Windows: del miércoles 11 por la noche al sábado 14 del juego (unos 40 minutos), con la conversación de Fred, Valdara, la puerta con visitantes, cartas de evento, guardado, pantallas de muerte, menú y ejecutable.

**Estado:** hay cinco ramas con trabajo (ver `docs/coordinacion/HILOS.md`). Ninguna está probada en Unity.

**Lo primero:**
1. Revisa las cinco ramas en el orden de fusión de `HILOS.md` y ábrelas como PR contra `main` (sin fusionar). Para cada una dime en tres líneas qué aporta, qué riesgo tiene y qué hay que probar en Unity.
2. Propón los siguientes hilos y lánzalos cuando te lo confirme. Candidatos:
   - **Integración**: conectar el motor de partida con la interfaz del bosque (mostrar cartas y visitantes con el estilo del juego, la puerta de noche, el bucle de días) y con los diálogos.
   - **Ánimo de Daniel**: medida `animo` en el motor, cartas de pensamiento a solas y la escena de decisión cuando se hunde (con la opción de hablar por radio), según `CANON_Y_MOTOR.md` y el tratamiento ya acordado.
   - **Valdara jugable**: enganchar las puertas llamables y las anclas a diálogos y cartas (la puerta del vecino, Elena en el dispensario, la zona acordonada, el expediente).
   - **Viaje en furgoneta**: cinemática del cuartel a Valdara que se puede saltar.
   - **Guardado, menú y ejecutable**.
3. Mantén actualizado `docs/coordinacion/HILOS.md` y avísame cuando un hilo necesite algo que solo puede hacer una persona.

**Criterios de aceptación de cualquier hilo:**
- Cumple `docs/coordinacion/CALIDAD.md`: diálogos con subtexto y voz propia, decisiones de los seis tipos con reacción y eco, terror por estética (no sustos ni mecánicas molestas).
- No contradice el canon de `docs/coordinacion/CANON_Y_MOTOR.md`.
- Toca solo sus carpetas y lo mínimo imprescindible de archivos compartidos, con comentario `// Hilo <tema>:` en cada cambio.
- Deja informe en `docs/hilos/<tema>.md` separando escrito / compilado / probado en Unity.

**Lo que solo puede hacer una persona:** abrir Unity y probar en Play, escuchar el sonido, generar modelos con Tripo, aprobar el canon y fusionar en `main`.
