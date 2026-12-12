using UnityEngine;

namespace TheFog.Entorno
{
    /// <summary>
    /// Copia en ejecución de las medidas del constructor del bosque (el juego no ve el código del editor).
    /// Coordenadas de mundo en planta: Vector2(x, z). Coordenadas «locales» = del objeto CASA DE DANIEL (x hacia la puerta)
    /// o TORRE DE DANIEL. Si el constructor cambia una posición, hay que cambiarla también aquí.
    ///
    /// La casa es la CASA DEL GUARDA (hilo cabaña, 9/12/2026): planta casi cuadrada con salón, cocina, pasillo, dormitorio,
    /// baño y despensa (modelo Edificios/Cabana_Guarda.fbx, hecho con tools/cabana_guarda.py). Sus medidas están en
    /// «PlantaCasa», más abajo en este archivo. La pared de la puerta no se ha movido respecto a la cabaña de antes.
    /// Una escena sin reconstruir sigue teniendo el cuartel alargado («Guarda» = false, «Fondo» = lo que se alargó):
    /// BosqueJuego lo mide al empezar y los puntos «Local…» dan entonces los sitios de antes.
    /// </summary>
    public static class MundoBosque
    {
        public static readonly Vector2 Casa = new Vector2(11f, -8f);
        /// <summary>
        /// La torre de control. Josemi, 9/12/2026: «acercaría la torre de control». Estaba en (-100, -8), a 111 m del
        /// cuartel; ahora queda a 69 m en línea recta y a unos 80 andando.
        /// </summary>
        public static readonly Vector2 Torre = new Vector2(-58f, 0f);
        /// <summary>
        /// El generador, en el costado de la leñera, a 1,7 m de la pared. Con la casa del guarda, más ancha, queda 1,55 m
        /// más afuera que antes: (13.56, -2.44) en vez de (12.62, -3.74). Sale de las mismas cuentas que el constructor.
        /// </summary>
        public static Vector2 Generador
        {
            get
            {
                Vector2 frente = (-Casa).normalized, lado = new Vector2(frente.y, -frente.x);
                return Casa + frente * 1.2f + lado * (Guarda ? 6.0f : 4.4f);
            }
        }
        public static readonly Vector2 Bidon = new Vector2(6.34f, 0.21f);         // junto a la furgoneta
        public static readonly Vector2 Furgoneta = new Vector2(7.14f, 2.84f);

        /// <summary>
        /// ¿Es la casa del guarda (la de planta cuadrada)? BosqueJuego lo mide en la escena al empezar, por el ancho de la
        /// estructura; el constructor lo fija al construir.
        /// </summary>
        public static bool Guarda = true;

        /// <summary>
        /// Metros que se alarga hacia atrás la explanada de la casa (y, en el cuartel de antes, lo que se alargó la cabaña
        /// del pack: 7, o 0 en la cabaña corta). Con la casa del guarda vale «PlantaCasa.Explanada». BosqueJuego lo mide
        /// en la escena al empezar. OJO: solo en el cuartel de antes significa «lo del fondo queda Fondo metros más atrás».
        /// </summary>
        public static float Fondo = PlantaCasa.Explanada;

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
        // Con la casa del guarda salen de PlantaCasa; con el cuartel de antes, de donde estaban.
        public static Vector3 LocalDespertar { get { return Guarda ? PlantaCasa.Despertar : new Vector3(-1.7f - Fondo, 0.15f, 1.1f); } }   // de pie junto a la cama
        public static Vector3 LocalTele { get { return Guarda ? PlantaCasa.Tele : Fondo > 0.5f ? new Vector3(-1.10f, 1.15f, -2.00f) : new Vector3(-1.60f, 1.10f, -1.95f); } }   // sobre la cómoda
        public static Vector3 LocalMesilla { get { return Guarda ? PlantaCasa.Mesilla : new Vector3(-1.93f - Fondo, 0.70f, 2.11f); } }   // el despertador
        public static Vector3 LocalBrasas { get { return Guarda ? PlantaCasa.Brasas : new Vector3(0.48f, 0.5f, 1.2f); } }
        public static readonly Vector3 LocalPuerta = new Vector3(1.96f, 1.1f, 0.06f);
        public static Vector3 LocalBombilla { get { return Guarda ? PlantaCasa.Bombilla : new Vector3(Fondo > 0.5f ? -2.2f : 0f, 2.3f, 0f); } }
        /// <summary>Sobre el tejado, junto a la chimenea, y en el alero del lado contrario (para lo que anda por el tejado).</summary>
        public static Vector3 LocalTejadoChimenea { get { return Guarda ? PlantaCasa.TejadoChimenea : new Vector3(-0.5f, 3.4f, 0.8f); } }
        public static Vector3 LocalTejadoAlero { get { return Guarda ? PlantaCasa.TejadoAlero : new Vector3(1.8f, 2.9f, -1.2f); } }
        /// <summary>Fuera, pegado a la pared del fondo (del lado del dormitorio), y monte adentro por detrás de la casa.</summary>
        public static Vector3 LocalTrasCasa { get { return Guarda ? PlantaCasa.TrasCasa : new Vector3(-6f, 0.3f, 3f); } }
        public static readonly Vector3 LocalMonteDetras = new Vector3(-20f, 0.3f, 12f);
        // Punto en coordenadas locales de la torre.
        public static readonly Vector3 LocalEmisora = new Vector3(0.58f, 18.65f, -2.85f);

        /// <summary>¿Está el punto dentro de la casa (de paredes adentro)? Sin casa: a menos de 3,5 m de su centro.</summary>
        public static bool DentroDeCasa(Transform casa, Vector3 p)
        {
            if (casa == null) return Vector2.Distance(new Vector2(p.x, p.z), Casa) < 3.5f;
            Vector3 l = casa.InverseTransformPoint(p);
            if (Guarda) return PlantaCasa.Dentro(l);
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
            Vector2 atras = Casa + Casa.normalized * Fondo;      // la puerta mira al cruce (0, 0): la casa se alarga hacia el otro lado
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

    /// <summary>
    /// La planta de la casa del guarda (hilo cabaña, 9/12/2026), en coordenadas locales de «CASA DE DANIEL»: x hacia la
    /// puerta, z de lado (z negativa = costado del generador y la leñera), y hacia arriba. Son las mismas medidas que
    /// tools/cabana_guarda.py (el modelo) y Assets/Editor/Entorno/BosqueCabana.cs (los muebles): si cambia una, cambian
    /// las tres.
    ///
    ///        z = +3,90 ┌───────────────────────┬───────────────────────┐
    ///                  │                       │ estufa                │
    ///                  │      DORMITORIO       │         SALÓN         │
    ///                  │                       │                       │
    ///        z = +0,20 ├───────────────┐  ╷    │                       │
    ///                  │    PASILLO    └──┘                        puerta  →  porche, cruce de senderos
    ///        z = -1,00 ├────────────┬──┐  ┌────┴────────┐
    ///                  │            │  └──┘             ╵              │
    ///                  │    BAÑO    │ DESPENSA │        COCINA         │
    ///        z = -3,90 └────────────┴──────────┴───────────────────────┘
    ///                x = -7,00   -4,60      -2,66                 x = +1,66
    ///
    /// Por dentro mide 8,66 × 7,80 m. Los cuartos de noche (dormitorio, pasillo, baño, despensa) tienen techo de tablas a
    /// 2,60 m, con una trampilla al desván en el pasillo; salón y cocina están abiertos hasta el tejado (cumbrera a 4,55).
    /// </summary>
    public static class PlantaCasa
    {
        /// <summary>Caras interiores de los muros.</summary>
        public const float XFrente = 1.66f, XFondo = -7.00f, ZLado = 3.90f;
        /// <summary>Caras exteriores de los muros del fondo y de los costados (la de la puerta está en x = 2,02).</summary>
        public const float XFondoFuera = -7.36f, ZFuera = 4.28f;
        /// <summary>El tabique mayor (día | noche), de x = -2,72 a -2,60. El pasillo sale al salón por un hueco sin puerta.</summary>
        public const float XTabique = -2.66f;
        /// <summary>El pasillo, entre los tabiques z = -1,00 y z = +0,10.</summary>
        public const float ZPasilloMin = -1.00f, ZPasilloMax = 0.10f, ZPasillo = -0.45f;
        /// <summary>El tabique entre el baño y la despensa (x de -4,66 a -4,54).</summary>
        public const float XBano = -4.60f;
        /// <summary>El murete entre el salón y la cocina: del tabique mayor a x = -1,10, en z de -1,10 a -1,00.</summary>
        public const float XMurete = -1.10f;
        /// <summary>Centro (en x) de las puertas del dormitorio, de la despensa y del baño; miden 0,95 de ancho.</summary>
        public const float XPuertaDormitorio = -3.375f, XPuertaDespensa = -3.625f, XPuertaBano = -5.775f;
        public const float Suelo = -0.028f, Techo = 2.60f, Alero = 2.60f, Cumbrera = 4.55f;
        /// <summary>Lo que se alarga hacia atrás la explanada llana y sin árboles (MundoBosque.Fondo).</summary>
        public const float Explanada = 5.4f;

        // ---- Sitios que usa el juego.
        /// <summary>De pie junto a la cama, entre la cama y la mesilla.</summary>
        public static readonly Vector3 Despertar = new Vector3(-5.70f, 0.15f, 2.35f);
        /// <summary>La pantalla del televisor, sobre la cómoda, junto a la puerta de la calle.</summary>
        public static readonly Vector3 Tele = new Vector3(1.35f, 1.15f, 1.40f);
        /// <summary>El despertador, sobre la mesilla.</summary>
        public static readonly Vector3 Mesilla = new Vector3(-6.70f, 0.70f, 2.50f);
        /// <summary>La estufa (en el rincón del salón, contra el tabique mayor) y la boca, que mira al centro del salón.</summary>
        public static readonly Vector3 Estufa = new Vector3(-2.02f, 0f, 3.32f);
        public static readonly Vector3 Brasas = new Vector3(-1.70f, 0.5f, 3.00f);
        /// <summary>De pie ante la boca de la estufa (donde se queda Fred si Daniel le abre).</summary>
        public static readonly Vector3 AnteLaEstufa = new Vector3(-1.15f, 0f, 2.45f);
        /// <summary>La bombilla del salón, entre las dos cerchas.</summary>
        public static readonly Vector3 Bombilla = new Vector3(-0.47f, 2.3f, 1.20f);
        public static readonly Vector3 Escritorio = new Vector3(1.265f, 0.76f, 2.75f);
        public static readonly Vector3 TejadoChimenea = new Vector3(-2.0f, 3.4f, 2.9f);
        public static readonly Vector3 TejadoAlero = new Vector3(1.6f, 3.1f, -3.4f);
        public static readonly Vector3 TrasCasa = new Vector3(-8.4f, 0.3f, 3.0f);

        public enum Cuarto { Fuera, Salon, Cocina, Pasillo, Dormitorio, Bano, Despensa }

        /// <summary>¿De paredes adentro? (punto en coordenadas locales de la casa).</summary>
        public static bool Dentro(Vector3 l)
        {
            return l.x > XFondo - 0.2f && l.x < 2.05f && l.z > -ZLado - 0.2f && l.z < ZLado + 0.2f && l.y > -0.5f && l.y < 4.7f;
        }

        /// <summary>En qué cuarto cae un punto (coordenadas locales de la casa).</summary>
        public static Cuarto CuartoDe(Vector3 l)
        {
            if (!Dentro(l)) return Cuarto.Fuera;
            if (l.x > XTabique) return l.z > ZPasilloMin - 0.05f ? Cuarto.Salon : Cuarto.Cocina;
            if (l.z > ZPasilloMax + 0.05f) return Cuarto.Dormitorio;
            if (l.z > ZPasilloMin - 0.05f) return Cuarto.Pasillo;
            return l.x < XBano ? Cuarto.Bano : Cuarto.Despensa;
        }

        // ---- Recorridos a pie por dentro (x, z locales), para la prueba automática y para quien tenga que andar la casa.
        /// <summary>Junto a la puerta de la calle, por dentro.</summary>
        public static readonly Vector2 Entrada = new Vector2(0.90f, 0.06f);
        /// <summary>En el paso de la puerta al pasillo, a la altura del murete.</summary>
        public static readonly Vector2 Paso = new Vector2(-1.50f, -0.35f);
        /// <summary>Del salón a la cama: el paso, el pasillo, la puerta del dormitorio (por su mitad libre) y el hueco entre la cama y la mesilla.</summary>
        public static readonly Vector2[] DelSalonALaCama =
        {
            new Vector2(-1.50f, -0.35f), new Vector2(-3.42f, -0.45f), new Vector2(-3.42f, 0.95f), new Vector2(-5.65f, 2.30f),
        };
        /// <summary>De la cama al salón (lo mismo, al revés, hasta el paso).</summary>
        public static readonly Vector2[] DeLaCamaAlSalon =
        {
            new Vector2(-3.42f, 0.95f), new Vector2(-3.42f, -0.45f), new Vector2(-1.50f, -0.35f),
        };
        /// <summary>
        /// Dónde ponerse para la tele, el escritorio (la radio), la ventana del salón, el interruptor y la mesilla.
        /// De la ventana al paso hay que rodear la mesa baja: se pasa por delante de la tele.
        /// </summary>
        public static readonly Vector2 AnteLaTele = new Vector2(-0.10f, 0.75f), AnteElEscritorio = new Vector2(0.50f, 2.10f),
                                       AnteLaVentana = new Vector2(-0.30f, 3.00f), AnteElInterruptor = new Vector2(0.60f, 0.35f),
                                       AnteLaMesilla = new Vector2(-5.75f, 2.40f);
    }
}
