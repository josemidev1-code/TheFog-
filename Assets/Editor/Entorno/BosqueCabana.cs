using TheFog.Entorno;
using UnityEditor;
using UnityEngine;

namespace TheFog.EditorTools.Entorno
{
    /// <summary>
    /// LA CASA DEL GUARDA (hilo cabaña, 9/12/2026). Josemi: «mejoraría la cabaña porque no veo que sea un diseño realista;
    /// la haría de forma cuadrada como cualquier casa, con una buena distribución de baño, de salón, de cuarto personal y
    /// cocina, bien hecho y que pegue con la estética de casita de guardabosques».
    ///
    /// El casco es un modelo nuevo (Edificios/Cabana_Guarda.fbx, hecho con tools/cabana_guarda.py) con las MISMAS texturas
    /// y piezas de la cabaña de troncos del pack: muros, porche a todo el ancho, tejado a dos aguas con cerchas a la vista,
    /// tabiques de tabla, techo de tablas sobre los cuartos de noche y una trampilla al desván en el pasillo. La pared de
    /// la puerta no se ha movido, así que la puerta, el porche y las referencias de Fred siguen donde estaban.
    ///
    /// Aquí se amuebla. La planta y sus medidas están dibujadas en MundoBosque.cs (clase PlantaCasa); todas las posiciones
    /// son locales de la casa: x hacia la puerta, z de lado (z negativa = costado del generador).
    ///   · SALÓN (4,3 × 4,9): la estufa en el rincón, el sofá contra el tabique mirando a la tele, el escritorio de la
    ///     radio en la esquina de las dos ventanas y la ventana de Josemi con el radiador. Sin butaca delante de la estufa
    ///     (notas de partida del 7/12).
    ///   · COCINA (4,3 × 2,8), abierta al salón por encima de un murete: encimera bajo la ventana, cocina de gas, armario
    ///     alto, nevera y la mesa redonda con dos sillas.
    ///   · PASILLO (1,1 de ancho) con una ventana al fondo: vacío a propósito.
    ///   · DORMITORIO (4,3 × 3,7): cama, mesilla con el despertador y la linterna, armario, librería.
    ///   · BAÑO (2,3 × 2,8): bañera, retrete bajo el ventanuco, lavabo y espejo.
    ///   · DESPENSA (1,8 × 2,8), sin ventana ni luz: la estantería del pack con las provisiones.
    /// Todo lo que se coloca es un modelo; si falta uno, no se pone nada en su lugar (queda el aviso en la consola).
    /// Los muebles son los del pack PSX de DissonantVoid y los enseres del pack de la cabaña, como en la remodelación del 5/12.
    /// </summary>
    public static partial class BosqueBuilder
    {
        const string GuardaFbx = EdifDir + "Cabana_Guarda.fbx";
        /// <summary>¿Se está construyendo la escena con la casa del guarda? (si falta su modelo, con el cuartel de antes).</summary>
        static bool casaGuarda;
        /// <summary>Lo que se separa del eje el costado de la casa respecto a la cabaña de antes (4,28 − 2,73): lo de fuera se corre eso.</summary>
        const float MasAncha = 1.55f;
        /// <summary>Dónde se queda Fred si Daniel le abre, y la estufa a la que mira (locales de la casa). Las usa Fred().</summary>
        static Vector3 fredDentroLocal = new Vector3(0.35f, SueloCasa, 0.62f), estufaLocal = new Vector3(1.02f, SueloCasa, 1.74f);

        /// <summary>
        /// Luces y muebles de la casa del guarda. «casa» llega ya colocada, girada, con colisiones y con la puerta colgada.
        /// Deja apuntadas en el generador la bombilla del salón (la «Luz interior» de siempre) y la del porche.
        /// </summary>
        static void InteriorDelGuarda(GameObject casa, Vector3 quiero)
        {
            Transform c = casa.transform;
            fredDentroLocal = new Vector3(PlantaCasa.AnteLaEstufa.x, SueloCasa, PlantaCasa.AnteLaEstufa.z);
            estufaLocal = new Vector3(PlantaCasa.Estufa.x, SueloCasa, PlantaCasa.Estufa.z);

            // ---------------- Luces. Una bombilla en el salón (la que enciende el interruptor y la que cuenta el generador);
            // las de la cocina, el dormitorio, el baño y el pasillo cuelgan del mismo circuito y la siguen (LuzSigue), más
            // flojas. La despensa no tiene luz: se entra con la linterna.
            var lInterior = Luz("Luz interior", c, c.TransformPoint(PlantaCasa.Bombilla), new Color(1f, 0.70f, 0.40f), 4.4f, 6.5f, true);
            Electrica(lInterior);
            Luz("Brasas", c, c.TransformPoint(PlantaCasa.Brasas), new Color(1f, 0.42f, 0.16f), 0.9f, 4.2f, true)
                .gameObject.AddComponent<LuzParpadeo>().cantidad = 0.35f;
            var lPorche = Luz("Luz porche", c, c.position + quiero * 3.6f + Vector3.up * 2.3f, new Color(1f, 0.78f, 0.5f), 4f, 9f, true);
            Electrica(lPorche);
            foreach (var (nombre, local, fuerza, alcance) in new[]
            {
                ("Luz cocina", new Vector3(-0.45f, 2.3f, -2.45f), 0.55f, 5f),
                ("Luz dormitorio", new Vector3(-4.85f, 2.25f, 2.05f), 0.55f, 5.5f),
                ("Luz bano", new Vector3(-5.80f, 2.25f, -2.50f), 0.5f, 4.5f),
                ("Luz pasillo", new Vector3(-4.80f, 2.3f, PlantaCasa.ZPasillo), 0.3f, 4f),
            })
            {
                var l = Luz(nombre, c, c.TransformPoint(local), new Color(1f, 0.70f, 0.40f), lInterior.intensity * fuerza, alcance, true);
                l.enabled = false;
                var sigue = l.gameObject.AddComponent<LuzSigue>();
                sigue.maestra = lInterior; sigue.proporcion = fuerza;
            }

            // Daniel empieza dentro, en el paso de la puerta al pasillo, mirando a la puerta de la calle.
            Vector3 ini = c.TransformPoint(new Vector3(PlantaCasa.Paso.x, 0f, PlantaCasa.Paso.y));
            Vector3 fuera = c.position + quiero * 5.2f;
            inicioDaniel = new Vector2(ini.x, ini.z);
            miraDaniel = new Vector2(fuera.x, fuera.z);
            Physics.SyncTransforms();

            var dentro = Group(c, "Enseres");
            Salon(dentro, casa);
            Cocina(dentro, casa);
            Dormitorio(dentro, casa);
            Bano(dentro, casa);
            Despensa(dentro, casa);

            // Las tres puertas interiores (del pack PSX), abiertas hacia dentro de cada cuarto. La hoja del dormitorio y la
            // de la despensa quedan contra el tabique mayor; la del baño, del lado de la pared del fondo, junto a la bañera.
            PuertaInteriorEn(dentro, casa, new Vector2(PlantaCasa.XPuertaDormitorio, 0.15f), 1.03f, 2.09f, new Vector2(-2.85f, 0.70f), "Puerta del dormitorio");
            PuertaInteriorEn(dentro, casa, new Vector2(PlantaCasa.XPuertaBano, -1.05f), 1.03f, 2.09f, new Vector2(-6.30f, -1.60f), "Puerta del bano");
            PuertaInteriorEn(dentro, casa, new Vector2(PlantaCasa.XPuertaDespensa, -1.05f), 1.03f, 2.09f, new Vector2(-3.10f, -1.60f), "Puerta de la despensa");

            // Modelos de Josemi que aún pueden no existir (diario, walkie, mapa, interruptor, cuadro, bombilla, aplique).
            // El mapa, el interruptor y el aplique van en la pared de la puerta, que no ha cambiado; lo demás, a su sitio nuevo.
            Physics.SyncTransforms();
            Opcionales(dentro, casa, lInterior, lPorche, quiero, PlantaCasa.Bombilla.x,
                diario: EnEscritorio(0.37f, 0.27f), walkie: EnEscritorio(0.55f, 0.20f), giroEscritorio: GiroEscritorio,
                cuadro: new Vector3(1.2f, 1.35f, -PlantaCasa.ZFuera - 0.07f), zBombilla: PlantaCasa.Bombilla.z);
        }

        // ------------------------------------------------------------------ El escritorio de la radio
        // Va contra la pared de la puerta, en la esquina de las dos ventanas del salón, de espaldas a la pared: quien se
        // sienta mira al porche. Lo de encima se da en «medidas de escritorio»: a lo largo del tablero (izquierda de quien
        // se sienta = +) y hacia quien se sienta (+) o hacia la pared (−), igual que estaban en el escritorio de antes.
        const float GiroEscritorio = -90f;
        static Vector3 EnEscritorio(float aLoLargo, float haciaMi)
        {
            return new Vector3(PlantaCasa.Escritorio.x - haciaMi, 1.6f, PlantaCasa.Escritorio.z + aLoLargo);
        }

        static void Salon(Transform dentro, GameObject casa)
        {
            // La estufa viene ya en su rincón en el modelo (contra el tabique mayor y la pared z+), con la boca hacia el
            // centro del salón. Encima, la tetera; al lado, contra la pared, la leña.
            Dentro(EdifDir + "Prop_teapot.fbx", dentro, casa, new Vector3(-1.91f, 1.01f, 3.21f), -65f, false);
            Dentro(EdifDir + "Prop_firewood_01.fbx", dentro, casa, new Vector3(-0.97f, SueloCasa, 3.73f), 90f, false);

            // El sofá, contra el tabique mayor, entre el paso al pasillo y la estufa: mira a la tele, que está en la cómoda
            // del pack contra la pared de la puerta. Delante, la alfombra y la mesa baja. Nada delante de la estufa.
            Alfombra(dentro, casa, new Vector2(-0.75f, 1.25f));
            Pieza(Psx("couchBig"), dentro, casa, new Vector2(-2.12f, 1.25f), 90f, 0.85f, "Sofa");
            Pieza(Psx("tableSmall"), dentro, casa, new Vector2(-0.85f, 1.25f), 90f, 0.42f, "Mesa baja");
            // La cómoda del pack mira a -x con giro 0: de espaldas a la pared de la puerta.
            var comoda = Apoyado(EdifDir + "Prop_drawer_01.fbx", dentro, casa, new Vector3(PlantaCasa.Tele.x, SueloCasa, PlantaCasa.Tele.z), 0f, "Comoda");
            if (comoda != null)
                foreach (var mf in comoda.GetComponentsInChildren<MeshFilter>())
                    if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null) mf.gameObject.AddComponent<BoxCollider>();

            // El escritorio (una mesa del pack PSX), la silla, el corcho en la pared y la ventana de Josemi con el radiador.
            Pieza(Psx("tableSmall2"), dentro, casa, new Vector2(PlantaCasa.Escritorio.x, PlantaCasa.Escritorio.z), GiroEscritorio, 0.76f, "Escritorio");
            Pieza(Psx("chair3"), dentro, casa, new Vector2(0.50f, PlantaCasa.Escritorio.z), 90f, 0.92f, "Silla del escritorio");
            // El corcho mira a -x con giro 0 (cara interior de la pared de la puerta: x = 1,66). Al 90 % para que quepa
            // entre el cerco de la ventana y el rincón.
            var corcho = Mueble("corcho", dentro, casa, new Vector3(1.60f, 1.15f, 3.45f), 0f, false);
            corcho.transform.localScale *= 0.9f;
            Pieza(Psx("radiator"), dentro, casa, new Vector2(0.20f, PlantaCasa.ZLado - 0.12f), 90f, 0f, "Radiador");   // bajo la ventana
            // La ventana de Josemi, por dentro, tapando la ventana grande del costado z+ (la vista de la ventana cuenta con
            // que esté en esa pared: EngancheVistas2.CamaraVentana).
            var ventana = Mueble("ventana_cortinas", dentro, casa, new Vector3(0.20f, 0.955f, PlantaCasa.ZLado - 0.225f), -90f, false);
            ventana.transform.localScale *= 1.16f;
            PegarALaPared(ventana, casa.transform.forward);
            ventana.name = "Ventana";
            Accion(ventana, BosqueGuion.RotVentana, "ventana");

            Physics.SyncTransforms();
            // El televisor, sobre la cómoda (MundoBosque.LocalTele). Mientras Josemi no haga «televisor_80» se usa el del
            // pack PSX (o el de Poly Haven). Los de Tripo miran a -x con giro 0; los otros, a +z: con -90 miran a -x.
            bool tvPropia = Hay(Tripo("televisor_80"));
            string tvPath = tvPropia ? Tripo("televisor_80") : Hay(Psx("tv")) ? Psx("tv") : PolyDir + "television_02/television_02_1k.gltf";
            var tele = Encima(tvPath, dentro, casa, new Vector3(PlantaCasa.Tele.x, 1.6f, PlantaCasa.Tele.z), tvPropia ? 0f : -90f, "Televisor");
            Accion(tele, BosqueGuion.RotTeleMirar, "tele");

            // Sobre el escritorio: la radio, una taza, el flexo y la carta de incorporación.
            radioCasa = Usable<RadioBosque>(Encima(Psx("radio"), dentro, casa, EnEscritorio(0.20f, -0.05f), GiroEscritorio, "Radio de casa"), BosqueGuion.RotRadioEscuchar);
            Encima(EdifDir + "Prop_Cup.fbx", dentro, casa, EnEscritorio(-0.30f, -0.17f), 40f + GiroEscritorio, null);
            Encima(Psx("tableLamp"), dentro, casa, EnEscritorio(-0.58f, -0.20f), GiroEscritorio, "Lampara de mesa");
            var carta = Encima(EdifDir + "Prop_Documents.fbx", dentro, casa, EnEscritorio(-0.20f, 0.13f), 15f + GiroEscritorio, "Carta de incorporacion");
            Tumbar(carta); // el modelo viene de canto; va tumbado sobre el escritorio
            Nota(carta, BosqueGuion.RotCartaIncorporacion, BosqueGuion.TituloCartaIncorporacion, BosqueGuion.TextoCartaIncorporacion, false);
        }

        static void Cocina(Transform dentro, GameObject casa)
        {
            // La encimera con el fregadero, bajo la ventana del costado z-; la cocina de gas, a su izquierda, hacia el
            // tabique; el armario alto de Josemi, a la derecha de la ventana. (Encimera: 2,46 × 0,88; gas: 0,71 × 0,69.)
            const float xe = -0.25f;                                  // centro de la encimera
            const float ze = -PlantaCasa.ZLado + 0.505f;              // su eje, a medio metro de la pared
            Dentro(EdifDir + "Prop_Cocina.fbx", dentro, casa, new Vector3(xe, SueloCasa, ze), 0f, true).name = "Cocina";
            Dentro(EdifDir + "Prop_Cocina_Gas.fbx", dentro, casa, new Vector3(xe - 1.605f, SueloCasa, ze - 0.08f), 90f, true).name = "Cocina de gas";
            const float xa = 0.50f, za = -PlantaCasa.ZLado + 0.18f;   // el armario alto (0,90 × 0,60 × 0,30), colgado a 1,45
            var alacena = SeAbre("armario_cocina", "armario_cocina_abierto", dentro, casa, new Vector3(xa, 1.45f, za), 0f, "Armario de cocina", BosqueGuion.RotAlacenaAbrir, BosqueGuion.RotAlacenaCerrar);
            Guardado(alacena, EdifDir + "Prop_Food.fbx", casa, new Vector3(xa - 0.22f, 1.49f, za - 0.01f), 20f);
            Guardado(alacena, EdifDir + "Prop_Food.fbx", casa, new Vector3(xa - 0.08f, 1.49f, za - 0.03f), 75f);
            Guardado(alacena, EdifDir + "Prop_Cup.fbx", casa, new Vector3(xa + 0.18f, 1.49f, za - 0.01f), 130f);
            Guardado(alacena, EdifDir + "Prop_dishes.fbx", casa, new Vector3(xa, 1.77f, za - 0.01f), 0f);

            // Sobre la encimera y la cocina: lo de comer y los cacharros (los mismos del pack y en el mismo orden que antes).
            const float enc = SueloCasa + 0.92f, gas = SueloCasa + 1.01f;
            Dentro(EdifDir + "Prop_dishes.fbx", dentro, casa, new Vector3(xe - 0.17f, enc, ze - 0.035f), 0f, false);
            Dentro(EdifDir + "Prop_dishes.fbx", dentro, casa, new Vector3(xe - 0.17f, enc + 0.03f, ze - 0.035f), 25f, false);
            Dentro(EdifDir + "Prop_Cup.fbx", dentro, casa, new Vector3(xe + 0.10f, enc, ze + 0.245f), 110f, false);
            Dentro(EdifDir + "Prop_pot.fbx", dentro, casa, new Vector3(xe + 0.30f, enc, ze - 0.185f), 30f, false);
            Dentro(EdifDir + "Prop_Food.fbx", dentro, casa, new Vector3(xe - 0.22f, enc, ze + 0.265f), 0f, false);
            Dentro(EdifDir + "Prop_Food.fbx", dentro, casa, new Vector3(xe - 0.07f, enc, ze + 0.295f), 40f, false);
            Dentro(EdifDir + "Prop_Food.fbx", dentro, casa, new Vector3(xe - 0.15f, enc + 0.08f, ze + 0.28f), 75f, false);
            Dentro(EdifDir + "Prop_Water_bottle.fbx", dentro, casa, new Vector3(xe + 0.95f, enc, ze - 0.285f), 0f, false);
            Dentro(EdifDir + "Prop_Water_bottle.fbx", dentro, casa, new Vector3(xe + 1.06f, enc, ze - 0.235f), 50f, false);
            Dentro(EdifDir + "Prop_canteen.fbx", dentro, casa, new Vector3(xe + 0.05f, enc, ze - 0.295f), 95f, false);
            Dentro(EdifDir + "Prop_Matches.fbx", dentro, casa, new Vector3(xe + 1.05f, enc, ze + 0.245f), 25f, false);
            Dentro(EdifDir + "Prop_frying_pan.fbx", dentro, casa, new Vector3(xe - 1.605f, gas, ze - 0.035f), 35f, false);
            Dentro(EdifDir + "Prop_tray.fbx", dentro, casa, new Vector3(1.42f, SueloCasa, -3.65f), 0f, false);   // el cubo, en el rincón
            // La escoba, en el hueco entre la cocina de gas y el tabique.
            Pieza(Psx("broom"), dentro, casa, new Vector2(-2.40f, -3.70f), 30f, 1.4f, "Escoba");
            // El cubo de basura, contra el tabique mayor, entre la nevera y la cocina de gas (bajo el calendario). Estaba
            // en (-1,62, -1,34), delante de la puerta de la nevera (comprobación en Unity del 9/12/2026).
            Pieza(Psx("trashBin"), dentro, casa, new Vector2(-2.42f, -2.72f), 90f, 0.5f, "Cubo de basura");

            // La nevera, contra el tabique mayor, a medio metro del murete: mira a la cocina. Se abre, con comida dentro.
            // (Lo guardado solo se pone si el modelo está: del pack PSX se han traído unos pocos.)
            // La puerta tiene la bisagra del lado del murete y abierta sobresale 0,56 m hacia él: con la nevera pegada
            // al murete (z = -1,62) la puerta abierta lo atravesaba. En -2,10 la puerta abierta se queda a un palmo.
            const float xn = PlantaCasa.XTabique + 0.425f, zn = -2.10f;
            var nevera = SeAbrePsx("fridge", dentro, casa, new Vector2(xn, zn), 90f, 1.6f, "Nevera", BosqueGuion.RotNeveraAbrir, BosqueGuion.RotNeveraCerrar);
            Guardado(nevera, Psx("milkCarton"), casa, new Vector3(xn - 0.04f, SueloCasa + 0.47f, zn - 0.17f), 110f, 0.8f);
            Guardado(nevera, Psx("bottle2"), casa, new Vector3(xn - 0.08f, SueloCasa + 0.47f, zn + 0.03f), 90f, 0.8f);
            Guardado(nevera, Psx("bottle2"), casa, new Vector3(xn - 0.02f, SueloCasa + 0.47f, zn + 0.15f), 150f, 0.8f);
            Guardado(nevera, Psx("pot"), casa, new Vector3(xn - 0.05f, SueloCasa + 0.07f, zn - 0.07f), 120f, 0.7f);
            Guardado(nevera, Psx("egg"), casa, new Vector3(xn - 0.02f, SueloCasa + 0.77f, zn - 0.15f), 90f, 0.8f);
            Guardado(nevera, Psx("egg"), casa, new Vector3(xn - 0.06f, SueloCasa + 0.77f, zn - 0.07f), 140f, 0.8f);
            Guardado(nevera, Psx("apple"), casa, new Vector3(xn - 0.04f, SueloCasa + 0.77f, zn + 0.13f), 90f, 0.6f);

            // La mesa redonda (1,3 m) con dos sillas, del lado de la ventana de la fachada. BosqueComprobacion busca «Mesa».
            Pieza(Psx("table3"), dentro, casa, new Vector2(0.70f, -1.95f), 0f, 0.75f, "Mesa");
            Pieza(Psx("chair"), dentro, casa, new Vector2(-0.16f, -1.95f), 90f, 0.92f, "Silla de comedor 1");
            Pieza(Psx("chair"), dentro, casa, new Vector2(0.70f, -2.64f), 0f, 0.92f, "Silla de comedor 2");
            Physics.SyncTransforms();
            Encima(EdifDir + "Prop_dishes.fbx", dentro, casa, new Vector3(0.55f, 1.6f, -2.05f), 10f, null);
            Encima(EdifDir + "Prop_Cup.fbx", dentro, casa, new Vector3(0.90f, 1.6f, -1.85f), 70f, null);
            // El calendario de la caja de ahorros, en la pared de la cocina (VISTAS_E_INTERFAZ 2.2): en el tabique mayor,
            // entre la nevera y la cocina de gas. La vista del calendario lo reconoce por el título (EngancheVistas2).
            Nota(Dentro(EdifDir + "Prop_calendar.fbx", dentro, casa, new Vector3(PlantaCasa.XTabique + 0.07f, 1.45f, -2.62f), 0f, false),
                BosqueGuion.RotCalendario, BosqueGuion.TituloCalendario, BosqueGuion.TextoCalendario, true);
        }

        static void Dormitorio(Transform dentro, GameObject casa)
        {
            // La cama (1,93 × 0,96 a 0,8 m de alto), en el rincón del fondo: con giro 180 el cabecero queda contra la pared
            // del fondo. La mesilla, a su lado, contra la misma pared: de ellas salen PlantaCasa.Despertar y Mesilla.
            var cama = Pieza(Psx("bed3"), dentro, casa, new Vector2(PlantaCasa.XFondo + 0.995f, PlantaCasa.ZLado - 0.51f), 180f, 0.8f, "Cama");
            Accion(cama, BosqueGuion.RotCama, "cama");
            Pieza(Psx("sideboard4"), dentro, casa, new Vector2(PlantaCasa.Mesilla.x, PlantaCasa.Mesilla.z), 90f, 0.61f, "Mesilla");
            // La linterna, en la mesilla, al lado del despertador (el tablero queda a 0,61 m).
            var lin = Usable<Recogible>(Mueble("linterna", dentro, casa, new Vector3(PlantaCasa.Mesilla.x + 0.05f, SueloCasa + 0.61f, PlantaCasa.Mesilla.z - 0.20f), 150f, false), BosqueGuion.RotLinterna);
            if (lin != null) { lin.name = "Linterna"; lin.clave = "linterna"; }

            // El armario, contra el tabique del pasillo, a la izquierda según se entra. Se abre; dentro, unos libros y una caja.
            const float xa = -5.60f, za = 0.45f;
            var armario = SeAbrePsx("cabinetBig", dentro, casa, new Vector2(xa, za), 0f, 1.9f, "Armario", BosqueGuion.RotArmarioAbrir, BosqueGuion.RotArmarioCerrar);
            Guardado(armario, Psx("bookStack4"), casa, new Vector3(xa - 0.20f, SueloCasa + 0.75f, za - 0.03f), 15f, 1f);
            Guardado(armario, Psx("box3"), casa, new Vector3(xa + 0.15f, SueloCasa + 0.16f, za - 0.02f), 0f, 0.45f);
            // La librería, contra el tabique mayor (detrás está la estufa): mira a la cama.
            Pieza(Psx("bookshelf"), dentro, casa, new Vector2(PlantaCasa.XTabique - 0.265f, 2.60f), -90f, 1.9f, "Libreria");
            // La mochila, en el rincón entre el armario y la pared del fondo (con caja: encima va la cartilla de Daniel).
            Dentro(EdifDir + "Prop_Backpack.fbx", dentro, casa, new Vector3(-6.68f, SueloCasa, 0.72f), 110f, true);
            // En la pared del fondo, sobre la mesilla: la foto de la mina.
            Nota(Dentro(EdifDir + "Prop_Photos.fbx", dentro, casa, new Vector3(PlantaCasa.XFondo + 0.01f, 1.55f, PlantaCasa.Mesilla.z), 0f, false),
                BosqueGuion.RotFotoMina, BosqueGuion.TituloFotoMina, BosqueGuion.TextoFotoMina, false);
        }

        static void Bano(Transform dentro, GameObject casa)
        {
            // La bañera (0,97 × 1,81), a lo largo de la pared del fondo; el retrete, bajo el ventanuco, de espaldas a la
            // pared z- (con giro 0 mira a +x); el lavabo y el espejo, en el tabique de la despensa, mirando a la bañera.
            Pieza(Psx("bathtub"), dentro, casa, new Vector2(PlantaCasa.XFondo + 0.50f, -PlantaCasa.ZLado + 0.92f), 0f, 0.58f, "Banera");
            Pieza(Psx("toilet"), dentro, casa, new Vector2(-5.45f, -PlantaCasa.ZLado + 0.40f), -90f, 0.8f, "Retrete");
            const float xl = PlantaCasa.XBano - 0.06f;                 // cara del tabique del lado del baño
            Pieza(Psx("bathroomSink2"), dentro, casa, new Vector2(xl - 0.33f, -2.60f), -90f, 0.9f, "Lavabo");
            // El espejo es una lámina: con giro 0 su cara mira a -x.
            Dentro(Psx("mirror"), dentro, casa, new Vector3(xl - 0.04f, 1.5f, -2.60f), 0f, false).name = "Espejo";
            Pieza(Psx("toiletPaper"), dentro, casa, new Vector2(-5.02f, -3.72f), 20f, 0.17f, "Papel higienico");
            Pieza(Psx("bucket"), dentro, casa, new Vector2(-4.95f, -1.45f), 20f, 0.32f, "Cubo del bano");
            Pieza(Psx("product3"), dentro, casa, new Vector2(-5.85f, -2.15f), 140f, 0f, "Jabon");
        }

        static void Despensa(Transform dentro, GameObject casa)
        {
            // La estantería del pack (0,46 × 2,05 × 1,98), contra el tabique del baño. Baldas a 0,10, 0,57, 1,04 y 1,51 m.
            const float xs = PlantaCasa.XBano + 0.06f + 0.25f, zs = -2.85f;
            Dentro(EdifDir + "Prop_shelve.fbx", dentro, casa, new Vector3(xs, SueloCasa, zs), 0f, true).name = "Estanteria de la despensa";
            const float b1 = SueloCasa + 0.10f, b2 = SueloCasa + 0.57f, b3 = SueloCasa + 1.04f, b4 = SueloCasa + 1.51f;
            // Arriba: latas, la cantimplora y agua.
            Dentro(EdifDir + "Prop_Food.fbx", dentro, casa, new Vector3(xs - 0.01f, b4, zs - 0.65f), 0f, false);
            Dentro(EdifDir + "Prop_Food.fbx", dentro, casa, new Vector3(xs + 0.02f, b4, zs - 0.48f), 40f, false);
            Dentro(EdifDir + "Prop_canteen.fbx", dentro, casa, new Vector3(xs - 0.01f, b4, zs - 0.05f), 95f, false);
            Dentro(EdifDir + "Prop_Water_bottle.fbx", dentro, casa, new Vector3(xs - 0.03f, b4, zs + 0.55f), 0f, false);
            Dentro(EdifDir + "Prop_Water_bottle.fbx", dentro, casa, new Vector3(xs + 0.04f, b4, zs + 0.67f), 50f, false);
            // A la altura del pecho: más latas (una encima de otra), una olla, cerillas y platos.
            Dentro(EdifDir + "Prop_Food.fbx", dentro, casa, new Vector3(xs + 0.01f, b3, zs + 0.65f), 0f, false);
            Dentro(EdifDir + "Prop_Food.fbx", dentro, casa, new Vector3(xs - 0.01f, b3, zs + 0.82f), 30f, false);
            Dentro(EdifDir + "Prop_Food.fbx", dentro, casa, new Vector3(xs, b3 + 0.08f, zs + 0.735f), 75f, false);
            Dentro(EdifDir + "Prop_pot.fbx", dentro, casa, new Vector3(xs - 0.01f, b3, zs + 0.10f), 30f, false);
            Dentro(EdifDir + "Prop_Matches.fbx", dentro, casa, new Vector3(xs + 0.01f, b3, zs - 0.35f), 25f, false);
            Dentro(EdifDir + "Prop_dishes.fbx", dentro, casa, new Vector3(xs, b3, zs - 0.75f), 0f, false);
            // Abajo: la caja de herramientas, unos libros y dos cajas.
            Dentro(EdifDir + "Prop_toolbox.fbx", dentro, casa, new Vector3(xs, b2, zs + 0.45f), 0f, false);
            Dentro(EdifDir + "Prop_Book.fbx", dentro, casa, new Vector3(xs, b2, zs - 0.45f), 10f, false);
            Dentro(EdifDir + "Prop_Box.fbx", dentro, casa, new Vector3(xs, b1, zs - 0.60f), 0f, false);
            Dentro(EdifDir + "Prop_Box.fbx", dentro, casa, new Vector3(xs, b1, zs + 0.65f), 90f, false);
            // En el suelo, contra el tabique mayor (donde no llega la hoja de la puerta): el catre plegado, el botiquín y una caja.
            Dentro(EdifDir + "Prop_camp_bed.fbx", dentro, casa, new Vector3(-2.93f, SueloCasa, -2.75f), 90f, true);
            Dentro(EdifDir + "Prop_kit.fbx", dentro, casa, new Vector3(-2.84f, SueloCasa, -3.25f), 0f, false);
            Dentro(EdifDir + "Prop_Box.fbx", dentro, casa, new Vector3(-3.22f, SueloCasa, -3.60f), 15f, true);
        }

        /// <summary>
        /// Una puerta interior del pack PSX (marco y hoja) en un hueco de un tabique que corre a lo largo de x (z fija).
        /// «centro» es el centro del hueco (x, z); se estira a «ancho» × «alto». Va abierta: de las cuatro maneras de
        /// colgarla (bisagra a un lado o al otro, abriendo a un cuarto o al otro) se queda la que deja el centro de la hoja
        /// más cerca de «hojaHacia» (x, z). Solo la hoja lleva colisión. Es PuertaInterior, que vale para tabiques de x
        /// fija, hecha para los de z fija.
        /// </summary>
        static void PuertaInteriorEn(Transform parent, GameObject casa, Vector2 centro, float ancho, float alto, Vector2 hojaHacia, string nombre)
        {
            string path = Psx("doorWood2");
            if (!Hay(path)) { Debug.LogWarning("[Bosque] Falta el modelo " + path); return; }
            GameObject mejor = null; float nota = float.MaxValue;
            foreach (float yaw in new[] { 0f, 180f })
                foreach (float giro in new[] { -100f, 100f })
                {
                    var go = Dentro(path, parent, casa, new Vector3(centro.x, SueloCasa, centro.y), yaw, false);
                    Bounds b = LimitesEn(go.transform, go);
                    float kx = ancho / b.size.x;
                    go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(kx, alto / b.size.y, kx));
                    Bounds w = Limites(go);
                    Vector3 quiero = casa.transform.TransformPoint(new Vector3(centro.x, SueloCasa, centro.y));
                    go.transform.position += new Vector3(quiero.x - w.center.x, quiero.y - w.min.y, quiero.z - w.center.z);
                    Transform hoja = null;
                    foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                        if (mf.sharedMesh != null && mf.transform.parent != null && mf.transform.parent.GetComponent<MeshFilter>() != null) { hoja = mf.transform; break; }
                    float n = float.MaxValue;
                    if (hoja != null)
                    {
                        hoja.RotateAround(hoja.position, Vector3.up, giro);
                        Vector3 ch = casa.transform.InverseTransformPoint(hoja.TransformPoint(hoja.GetComponent<MeshFilter>().sharedMesh.bounds.center));
                        n = Vector2.Distance(new Vector2(ch.x, ch.z), hojaHacia);
                    }
                    if (mejor == null || n < nota)
                    {
                        if (mejor != null) UnityEngine.Object.DestroyImmediate(mejor);
                        mejor = go; nota = n;
                    }
                    else UnityEngine.Object.DestroyImmediate(go);
                }
            mejor.name = nombre;
            foreach (var mf in mejor.GetComponentsInChildren<MeshFilter>())
                if (mf.sharedMesh != null && mf.transform.parent != null && mf.transform.parent.GetComponent<MeshFilter>() != null && mf.GetComponent<Collider>() == null)
                    mf.gameObject.AddComponent<BoxCollider>();
            if (nota > 0.6f) Debug.LogWarning("[Bosque] " + nombre + ": la hoja queda a " + nota.ToString("0.00") + " m de donde se quería (revisar en la escena).");
        }

        /// <summary>
        /// Quita lo que el bosque haya plantado en la planta de la casa del guarda y a su alrededor: de la pared del fondo
        /// al borde del porche y, de ancho, hasta los aleros. Los árboles, con más margen por la copa. Se hace DESPUÉS de
        /// plantarlo todo, como siempre, para no alterar el resto del bosque. Devuelve cuántos ha quitado.
        /// </summary>
        static int DespejarCasaDelGuarda(Transform root)
        {
            if (casaGo == null) return 0;
            int n = 0;
            foreach (Transform grupo in root)
            {
                float margen = grupo.name == "Arboles" ? 3.2f : grupo.name == "Hierba" ? 0.5f : 1.3f;
                for (int i = grupo.childCount - 1; i >= 0; i--)
                {
                    Vector3 l = casaGo.transform.InverseTransformPoint(grupo.GetChild(i).position);
                    // Tejado: x de -7,62 a 4,22; aleros en z = ±4,60.
                    if (l.x > -7.62f - margen && l.x < 4.22f + margen * 0.4f && Mathf.Abs(l.z) < 4.6f + margen)
                    {
                        UnityEngine.Object.DestroyImmediate(grupo.GetChild(i).gameObject);
                        n++;
                    }
                }
            }
            return n;
        }
    }
}
