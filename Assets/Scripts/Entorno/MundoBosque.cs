using UnityEngine;

namespace TheFog.Entorno
{
    /// <summary>
    /// Copia en ejecución de las medidas del constructor del bosque (el juego no ve el código del editor).
    /// Coordenadas de mundo en planta: Vector2(x, z). Coordenadas «locales» = del objeto CASA DE DANIEL (x hacia la puerta)
    /// o TORRE DE DANIEL. Si el constructor cambia una posición, hay que cambiarla también aquí.
    ///
    /// La casa es el cuartel ampliado: la cabaña del pack alargada «Fondo» metros por detrás (tools/bosque_cuartel.py).
    /// El frente no se ha movido; lo que estaba contra la pared del fondo (cama, mesilla) queda «Fondo» metros más atrás.
    /// </summary>
    public static class MundoBosque
    {
        public static readonly Vector2 Casa = new Vector2(11f, -8f);
        /// <summary>
        /// La torre de control. Josemi, 9/12/2026: «acercaría la torre de control». Estaba en (-100, -8), a 111 m del
        /// cuartel; ahora queda a 69 m en línea recta y a unos 80 andando.
        /// </summary>
        public static readonly Vector2 Torre = new Vector2(-58f, 0f);
        public static readonly Vector2 Generador = new Vector2(12.62f, -3.74f);   // costado de la leñera
        public static readonly Vector2 Bidon = new Vector2(6.34f, 0.21f);         // junto a la furgoneta
        public static readonly Vector2 Furgoneta = new Vector2(7.14f, 2.84f);

        /// <summary>
        /// Metros que se ha alargado la cabaña por detrás: 4 en el cuartel ampliado, 0 en la cabaña del pack.
        /// BosqueJuego lo mide en la escena al empezar (una escena sin reconstruir sigue teniendo la cabaña corta).
        /// </summary>
        public static float Fondo = 7f;

        public static readonly Vector2[][] Senderos =
        {
            new[] { new Vector2(0, -150), new Vector2(-12, -110), new Vector2(10, -70), new Vector2(-5, -30), new Vector2(0, 0),
                    new Vector2(25, 35), new Vector2(62, 62), new Vector2(70, 105), new Vector2(40, 150) },
            // El sendero de la torre (Josemi, 9/12/2026): corto (57 m), con dos recodos para que desde un claro no se vea
            // el otro, sin postes ni luces. De noche se recorre con la linterna. Antes: (0,0), (-45,10), (-90,-5).
            new[] { new Vector2(0, 0), new Vector2(-15, 9), new Vector2(-33, -5), new Vector2(-48, 3) },
        };

        /// <summary>
        /// Los tres claros (x, z, radio): el del cuartel, el de la torre y la carbonera. El constructor los despeja y
        /// de noche son lo único que no está a oscuras (ver Espesura).
        /// </summary>
        public static readonly Vector3[] Claros = { new Vector3(3, -3, 17f), new Vector3(-54f, 1.5f, 12f), new Vector3(62, 62, 8f) };

        /// <summary>
        /// Postes CON LUZ del sendero. Ya no hay (Josemi, 9/12/2026: «quitaría los postes de cables»): la torre se alimenta
        /// por un cable enterrado a lo largo del sendero. La lista queda vacía para que lo que la recorre (las luces de una
        /// escena sin reconstruir) no encuentre ninguno en vez de fallar. Los postes apagados que sí hay están en
        /// LineaDelCollado.
        /// </summary>
        public static readonly Vector2[] Postes = { };

        /// <summary>
        /// La línea del Collado (Josemi, 9/12/2026, tarjeta del hilo de lore: «Línea muerta fuera del sendero»; detalle en
        /// docs/lore/TEXTOS_PROPUESTOS.md, 8.1). El tendido viejo de la Compañía: entra al valle por el collado, pasa por
        /// detrás de la torre y muere en un último poste al borde del claro del cuartel. Sin corriente desde el apagón:
        /// no lleva luces ni alumbra nada. No va por el sendero; corre al otro lado del cercado, a 8 m o más del camino.
        ///
        /// Los postes se cuentan DESDE EL CUARTEL, como en los textos: el uno ([0]) al borde del claro, donde lo espera
        /// la ventana de la cocina (sitio «poste» de las vistas); el dos y el tres, en la calle del tendido; el cuatro
        /// ([3]), detrás de la torre; del cuatro en adelante, monte arriba, se pierden.
        /// No están en «Postes» a propósito: aquella lista era de postes con luz y hay código que les pone una.
        /// </summary>
        public static readonly Vector2[] LineaDelCollado =
        {
            new Vector2(-9.5f, -1.4f), new Vector2(-27.5f, -15.5f), new Vector2(-46f, -20.5f),
            new Vector2(-68f, -14f), new Vector2(-88.6f, -7.9f), new Vector2(-109.2f, -1.8f),
        };
        /// <summary>El vano que está en el suelo: el que sale del poste de este índice (1 = del poste dos al tres).</summary>
        public const int VanoCaido = 1;
        /// <summary>Altura sobre el suelo de lo alto de un poste (donde se posa el búho).</summary>
        public const float AltoPoste = 7.4f;
        /// <summary>El primer poste, al borde del claro del cuartel: el que se ve desde la ventana de la cocina.</summary>
        public static Vector2 PosteUno { get { return LineaDelCollado[0]; } }
        /// <summary>«El poste cuatro»: donde la línea pasa por detrás de la torre. A su pie aparecen los bidones (voz_trato).</summary>
        public static Vector2 PosteCuatro { get { return LineaDelCollado[3]; } }
        /// <summary>El pie del poste cuatro por el lado de la torre, a un paso: sitio para dejar algo a la vista de quien llega.</summary>
        public static Vector2 PieDelPosteCuatro { get { return PosteCuatro + (Torre - PosteCuatro).normalized * 1.2f; } }

        /// <summary>Distancia en planta a la línea del Collado (a sus vanos).</summary>
        public static float DistanciaALaLinea(Vector2 p)
        {
            float d = float.MaxValue;
            for (int i = 0; i < LineaDelCollado.Length - 1; i++)
                d = Mathf.Min(d, (MasCercano(p, LineaDelCollado[i], LineaDelCollado[i + 1]) - p).magnitude);
            return d;
        }

        // Puntos en coordenadas locales de la casa.
        public static Vector3 LocalDespertar { get { return new Vector3(-1.7f - Fondo, 0.15f, 1.1f); } }   // de pie junto a la cama
        public static Vector3 LocalTele { get { return Fondo > 0.5f ? new Vector3(-1.10f, 1.15f, -2.00f) : new Vector3(-1.60f, 1.10f, -1.95f); } }   // sobre la cómoda de la sala (en la cabaña corta, sobre la encimera)
        public static Vector3 LocalMesilla { get { return new Vector3(-1.93f - Fondo, 0.70f, 2.11f); } }   // el despertador
        public static readonly Vector3 LocalBrasas = new Vector3(0.48f, 0.5f, 1.2f);
        public static readonly Vector3 LocalPuerta = new Vector3(1.96f, 1.1f, 0.06f);
        public static Vector3 LocalBombilla { get { return new Vector3(Fondo > 0.5f ? -2.2f : 0f, 2.3f, 0f); } }
        // Punto en coordenadas locales de la torre.
        public static readonly Vector3 LocalEmisora = new Vector3(0.58f, 18.65f, -2.85f);

        /// <summary>¿Está el punto dentro de la casa (de paredes adentro)? Sin casa: a menos de 3,5 m de su centro.</summary>
        public static bool DentroDeCasa(Transform casa, Vector3 p)
        {
            if (casa == null) return Vector2.Distance(new Vector2(p.x, p.z), Casa) < 3.5f;
            Vector3 l = casa.InverseTransformPoint(p);
            return l.x > -3.7f - Fondo && l.x < 2.05f && l.z > -2.5f && l.z < 2.5f && l.y > -0.5f && l.y < 3.6f;
        }

        /// <summary>¿Está dentro de la casa y a más de un paso largo de la puerta? (Para cerrarla sin pillar a Daniel en el vano.)</summary>
        public static bool BienDentroDeCasa(Transform casa, Vector3 p)
        {
            if (casa == null) return DentroDeCasa(casa, p);
            return DentroDeCasa(casa, p) && casa.InverseTransformPoint(p).x < 0.75f;
        }

        /// <summary>¿Está el punto dentro de la cabina de la torre (arriba)? Sin torre: nunca.</summary>
        public static bool EnCabina(Transform torre, Vector3 p)
        {
            if (torre == null) return false;
            Vector3 l = torre.InverseTransformPoint(p);
            return l.x > -3.8f && l.x < 4.3f && l.z > -3.4f && l.z < 3.9f && l.y > 17.3f && l.y < 21.6f;
        }

        /// <summary>Distancia al borde del claro más cercano (negativa dentro).</summary>
        public static float DistanciaAClaro(Vector2 p)
        {
            float d = float.MaxValue;
            foreach (var c in Claros) d = Mathf.Min(d, Vector2.Distance(p, new Vector2(c.x, c.y)) - c.z);
            return d;
        }

        /// <summary>
        /// Distancia al borde de la explanada del cuartel o de la torre (negativa dentro). Son las mismas explanadas que
        /// despeja el constructor: 6,5 m alrededor del cuartel, que no es un punto sino el tramo que va de su centro al
        /// centro de la parte alargada (Fondo), y 9 m alrededor de la torre.
        /// </summary>
        public static float DistanciaAExplanada(Vector2 p)
        {
            Vector2 atras = Casa + Casa.normalized * Fondo;      // la puerta mira al cruce (0, 0): lo alargado va hacia el otro lado
            return Mathf.Min(Vector2.Distance(p, MasCercano(p, Casa, atras)) - 6.5f, Vector2.Distance(p, Torre) - 9f);
        }

        /// <summary>
        /// Cuánto bosque hay encima: 0 en los claros y en las explanadas de los edificios (se ve el cielo), 1 bajo los
        /// árboles. Sube en seis metros, de metro y medio antes del borde a cuatro y medio después. Con ella oscurece
        /// BosqueJuego el monte de noche.
        /// </summary>
        public static float Espesura(Vector2 p)
        {
            float d = Mathf.Min(DistanciaAClaro(p), DistanciaAExplanada(p));
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-1.5f, 4.5f, d));
        }

        /// <summary>El sendero de la torre, del cruce al claro de la torre.</summary>
        public static Vector2[] SenderoTorre { get { return Senderos[1]; } }

        // ---- Hitos del sendero de la torre (hilo sendero, 9/12/2026). Salen del trazado: si se cambia, se mueven solos.
        //      El constructor (BosqueSendero) pone cada cosa en su sitio; aquí están para que el juego, la fauna, las cartas
        //      o la ventana puedan nombrarlos sin copiar números.
        static Vector2 Recodo1 { get { return Senderos[1][1]; } }
        static Vector2 Recodo2 { get { return Senderos[1][2]; } }
        static Vector2 RumboMedio { get { return (Recodo2 - Recodo1).normalized; } }
        /// <summary>A la izquierda de quien anda con ese rumbo, en planta (x, z).</summary>
        public static Vector2 Izquierda(Vector2 rumbo) { return new Vector2(-rumbo.y, rumbo.x); }

        /// <summary>La encina grande, por fuera del primer recodo: desde ella deja de verse el cuartel.</summary>
        public static Vector2 EncinaDelRecodo
        {
            get
            {
                Vector2 entra = (Recodo1 - Senderos[1][0]).normalized;
                Vector2 dentro = (RumboMedio - entra).normalized;      // hacia dentro de la curva
                return Recodo1 - dentro * 5.8f;
            }
        }
        /// <summary>
        /// El rincón del cercado de piedra: pasado el segundo recodo, en la prolongación del tramo del medio, justo donde
        /// apunta la linterna de quien viene del cuartel. Ahí está la silueta.
        /// </summary>
        public static Vector2 RinconDelCercado { get { return Recodo2 + RumboMedio * 6.5f; } }
        /// <summary>El árbol seco que queda detrás del rincón del cercado.</summary>
        public static Vector2 ArbolSecoDelRincon { get { return Recodo2 + RumboMedio * 11.2f - Izquierda(RumboMedio) * 0.8f; } }
        /// <summary>El árbol seco de media recta, al lado contrario del cercado.</summary>
        public static Vector2 ArbolSecoDeLaRecta { get { return Recodo1 + RumboMedio * 10.5f - Izquierda(RumboMedio) * 4.2f; } }
        /// <summary>
        /// Sitios altos y pelados (x, altura sobre el suelo, z): lo alto de los postes de la línea del Collado y las ramas
        /// de los dos árboles secos del sendero. Para el búho. Las alturas de los árboles están calculadas sobre el modelo,
        /// sin verlas en Unity.
        /// </summary>
        public static Vector3[] Posaderos
        {
            get
            {
                Vector2 a = ArbolSecoDeLaRecta, b = ArbolSecoDelRincon;
                var res = new Vector3[LineaDelCollado.Length + 2];
                for (int i = 0; i < LineaDelCollado.Length; i++) res[i] = new Vector3(LineaDelCollado[i].x, AltoPoste, LineaDelCollado[i].y);
                res[LineaDelCollado.Length] = new Vector3(a.x, 4.7f, a.y);
                res[LineaDelCollado.Length + 1] = new Vector3(b.x, 5.5f, b.y);
                return res;
            }
        }

        /// <summary>Longitud de una línea de puntos.</summary>
        public static float Longitud(Vector2[] linea)
        {
            float l = 0f;
            for (int i = 0; i < linea.Length - 1; i++) l += Vector2.Distance(linea[i], linea[i + 1]);
            return l;
        }

        /// <summary>Punto de una línea a «metros» de su principio, y hacia dónde sigue desde ahí.</summary>
        public static Vector2 PuntoEn(Vector2[] linea, float metros, out Vector2 direccion)
        {
            direccion = (linea[1] - linea[0]).normalized;
            for (int i = 0; i < linea.Length - 1; i++)
            {
                float tramo = Vector2.Distance(linea[i], linea[i + 1]);
                direccion = (linea[i + 1] - linea[i]).normalized;
                if (metros <= tramo || i == linea.Length - 2) return linea[i] + direccion * Mathf.Clamp(metros, 0f, tramo);
                metros -= tramo;
            }
            return linea[linea.Length - 1];
        }

        /// <summary>Distancia en planta al sendero más cercano.</summary>
        public static float DistanciaASendero(Vector2 p)
        {
            float d = float.MaxValue;
            foreach (var s in Senderos)
                for (int i = 0; i < s.Length - 1; i++) d = Mathf.Min(d, Vector2.Distance(p, MasCercano(p, s[i], s[i + 1])));
            return d;
        }

        /// <summary>Punto del sendero de la torre más cercano a p.</summary>
        public static Vector2 PuntoDelRamal(Vector2 p)
        {
            var r = Senderos[1];
            Vector2 mejor = r[0]; float d = float.MaxValue;
            for (int i = 0; i < r.Length - 1; i++)
            {
                Vector2 q = MasCercano(p, r[i], r[i + 1]);
                float dd = (q - p).sqrMagnitude;
                if (dd < d) { d = dd; mejor = q; }
            }
            return mejor;
        }

        /// <summary>Altura del terreno en un punto de la planta (0 si no hay terreno ni nada debajo).</summary>
        public static float Altura(Vector2 xz)
        {
            var t = Terrain.activeTerrain;
            if (t != null) return t.SampleHeight(new Vector3(xz.x, 0f, xz.y)) + t.transform.position.y;
            RaycastHit h;
            return Physics.Raycast(new Vector3(xz.x, 80f, xz.y), Vector3.down, out h, 200f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? h.point.y : 0f;
        }

        static Vector2 MasCercano(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return a + ab * t;
        }
    }
}
