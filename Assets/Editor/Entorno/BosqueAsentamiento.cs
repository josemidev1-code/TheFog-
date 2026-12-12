using System.Collections.Generic;
using System.Linq;
using TheFog.Entorno;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheFog.EditorTools.Entorno
{
    /// <summary>
    /// Lo que hay construido en el bosque: la casa de Daniel (claro central) con el generador en el costado de la leñera,
    /// la torre de vigilancia con la cabina de comunicaciones (claro del oeste) y el tendido de postes entre ambas.
    /// Casa, torre y muebles salen del mismo pack que el bosque (Elbolilloduro, CC0), así todo comparte estilo.
    ///
    /// Desde el 9/12/2026 la casa es la CASA DEL GUARDA, de planta casi cuadrada (Edificios/Cabana_Guarda.fbx): se amuebla
    /// en BosqueCabana.cs. Lo que sigue describe el cuartel de antes, que se sigue construyendo si falta ese modelo.
    ///
    /// La casa es el CUARTEL: la misma cabaña de troncos del pack, alargada 7 m por detrás (Edificios/Cabana_Ampliada.fbx,
    /// hecha con tools/bosque_cuartel.py; mismas texturas). En la escena se sigue llamando «CASA DE DANIEL». Es a la vez
    /// la caseta donde empieza la partida y el cuartel al que Daniel vuelve desde la torre: un solo edificio, a 110 m de la
    /// torre por el sendero del tendido. Estancia con mesa y sillas, cocina, rincón de dormir al fondo y sitio libre junto
    /// a la pared del generador para alojar más adelante a Elena y a un par de refugiados.
    /// </summary>
    public static partial class BosqueBuilder
    {
        const string TripoDir = "Assets/Models/Retro/Tripo/";
        const string PolyDir = "Assets/Models/Retro/PolyHaven/";
        /// <summary>
        /// Muebles del pack «PSX modular house interior pack» de DissonantVoid (itch.io, gratis, uso comercial sin
        /// atribución; no se puede redistribuir). Josemi (5/12/2026): todos los muebles de la cabaña, de una misma
        /// familia de pocos polígonos, como la estufa. Pasados a .gltf con tools/psx_a_gltf.py. Con giro 0 el frente
        /// mira a +z. Vienen un 30 % grandes: se ponen con «Pieza» a la altura que toca.
        /// </summary>
        const string PsxDir = "Assets/Models/Retro/PSXInterior/";
        /// <summary>Versiones de bajo detalle (tools/rebaja_detalle.py) de los modelos de Tripo que no tienen sustituto en el pack.</summary>
        const string BajoDir = "Assets/Models/Retro/Bajo/";
        static string Psx(string nombre) => PsxDir + nombre + "/" + nombre + ".gltf";

        static readonly Vector2 CasaPos = new Vector2(11f, -8f);
        static readonly Vector2 TorrePos = MundoBosque.Torre;   // hilo sendero, 9/12/2026: la torre se ha acercado (medida en MundoBosque)
        const float TorreYaw = 180f;   // la escalera arranca del lado por donde llega el sendero
        const bool TorreDeMetal = true; // estructura de metal oxidado (la cabina sigue siendo de madera)
        // x, z, radio de la explanada (también zona sin vegetación)
        static readonly Vector3[] Edificios = { new Vector3(11f, -8f, 6.5f), new Vector3(MundoBosque.Torre.x, MundoBosque.Torre.y, 9f) };

        // Lo que el constructor deja preparado para cablear en Daniel (BosqueJuego).
        static readonly List<Light> lucesGenerador = new List<Light>();
        static GameObject figuraSendero;
        static Vector3 zonaSilueta;
        static RadioBosque radioCasa, radioTorre;
        static GameObject generadorGo;
        static GameObject casaGo;                 // para despejar el bosque de la planta de la ampliación (BosqueBuilder.Build)

        /// <summary>Metros que se alarga la cabaña por detrás en el cuartel ampliado (igual que tools/bosque_cuartel.py y MundoBosque.Fondo).</summary>
        const float FondoCuartel = 7f;   // 4 m hasta el 5/12/2026; Josemi pidió la cabaña más grande
        const string CuartelFbx = EdifDir + "Cabana_Ampliada.fbx";
        const string BlenderDir = "Assets/Models/Retro/Blender/";
        /// <summary>El personaje de Fred, cuando exista (malla con huesos, Avatar y animaciones). Sin él se usa la silueta estática.</summary>
        const string FredPrefab = FredPersonaje.Carpeta + "/Fred.prefab";
        /// <summary>Hacia dónde mira la puerta de la casa, en planta (al cruce de senderos).</summary>
        static readonly Vector2 CasaFrente = (-CasaPos).normalized;
        /// <summary>Fondo de la ampliación en la escena que se está construyendo: 4 con el cuartel, 0 con la cabaña del pack.</summary>
        static float fondoCasa;

        static Vector2 inicioDaniel = new Vector2(0, -146);
        static Vector2 miraDaniel = new Vector2(-12, -110);

        // Sitios ocupados por enseres sueltos (x, z, radio): ahí tampoco crece hierba, que los atravesaría.
        static readonly List<Vector3> despejado = new List<Vector3>();

        static bool Despejado(Vector2 p)
        {
            foreach (var d in despejado)
                if ((p.x - d.x) * (p.x - d.x) + (p.y - d.y) * (p.y - d.y) < d.z * d.z) return true;
            return false;
        }

        static bool EnEdificio(Vector2 p, float margen)
        {
            foreach (var e in Edificios)
                if (Vector2.Distance(p, new Vector2(e.x, e.y)) < e.z + margen) return true;
            return false;
        }

        static void Asentamiento(Transform root)
        {
            lucesGenerador.Clear();
            despejado.Clear(); derechos.Clear();
            AssetDatabase.DeleteAsset(CorregidosDir);
            // ---------------- Casa de Daniel: el cuartel ampliado (o la cabaña del pack, si falta el modelo alargado)
            // Hilo cabaña, 9/12/2026: la casa del guarda (planta casi cuadrada, BosqueCabana.cs) si está su modelo.
            bool guarda = Hay(GuardaFbx);
            casaGuarda = guarda;
            bool ampliada = Hay(CuartelFbx);
            float f = ampliada ? FondoCuartel : 0f;   // lo que iba contra la pared del fondo queda f metros más atrás
            var casa = Edificio(guarda ? "Cabana_Guarda" : ampliada ? "Cabana_Ampliada" : "Cabana", "CASA DE DANIEL", root, CasaPos, 0.25f);
            casaGo = casa;
            if (!guarda) Debug.LogWarning("[Bosque] Falta " + GuardaFbx + " (tools/cabana_guarda.py): se usa el cuartel de antes.");
            if (!guarda && !ampliada) Debug.LogWarning("[Bosque] Falta " + CuartelFbx + " (tools/bosque_cuartel.py): se usa la cabaña corta.");
            if (!guarda)
            {
            // El pack trae la estufa de lado, con la boca hacia la pared de la puerta: va en la esquina, mirando a la habitación.
            Recolocar(casa, "oven_003", 45f, new Vector2(1.02f, 1.74f));
            // La silla suelta del pack se quita: las dos sillas se colocan más abajo, cada una mirando a lo suyo.
            Quitar(casa, "Cube_031");
            // La cocina ocupa la pared de la ventana (encimera con fregadero y cocina de gas, sacadas de la cabina de la torre):
            // la estantería del pack sobra.
            Quitar(casa, "shelve_003");
            // Cama, mesilla y cómoda del pack: en su lugar van los muebles que hizo Josemi en Tripo (cama de hierro,
            // mesita con despertador y librería), colocados más abajo.
            foreach (var pieza in new[] { "Bed_003", "drawer_003", "drawer_d_003", "drawer_01_003" }) Quitar(casa, pieza);
            }
            var puertaCasa = casa.transform.Cast<Transform>().First(t => t.name.StartsWith("Door"));
            Vector3 frente = Vector3.ProjectOnPlane(Limites(puertaCasa.gameObject).center - Limites(casa).center, Vector3.up).normalized;
            Vector3 quiero = new Vector3(-CasaPos.x, 0f, -CasaPos.y).normalized; // la puerta mira al cruce de senderos
            casa.transform.rotation = Quaternion.FromToRotation(frente, quiero);
            Colisiones(casa);
            // 90 grados justos: la hoja llena el hueco sin holgura y, pasando de ahí, se metería en la esquina del muro.
            // Josemi, 9/12/2026: la hoja del pack tiene la manilla pintada y cuatro huecos por cristales. Se cambia por la
            // puerta de tablas (BosquePuertas); si falta su modelo, se cuelga la del pack como hasta ahora.
            if (!BosquePuertas.Colgar(casa, puertaCasa, 90f, true)) Puerta(casa, puertaCasa, 90f, true);
            if (guarda) InteriorDelGuarda(casa, quiero);
            else
            {   // ======== El cuartel de antes (sin sangrar, para no mover sus líneas): hasta el cierre de más abajo.
            fredDentroLocal = new Vector3(0.35f, SueloCasa, 0.62f); estufaLocal = new Vector3(1.02f, SueloCasa, 1.74f);
            // Una sola bombilla, sobre la mesa: el rincón de dormir del fondo queda en penumbra.
            // 5/12/2026 (aspecto tipo MOLDRISE): menos alcance y algo más de fuerza, un charco de luz y rincones oscuros.
            var lInterior = Luz("Luz interior", casa.transform, casa.transform.TransformPoint(new Vector3(ampliada ? -2.2f : 0f, 2.3f, 0f)),
                new Color(1f, 0.70f, 0.40f), ampliada ? 4.4f : 3.4f, ampliada ? 6.5f : 8f, true);
            Electrica(lInterior);
            // Sin corriente, lo único que alumbra dentro son las brasas de la estufa.
            Luz("Brasas", casa.transform, casa.transform.TransformPoint(new Vector3(0.48f, 0.5f, 1.2f)), new Color(1f, 0.42f, 0.16f), 0.9f, 4.2f, true)
                .gameObject.AddComponent<LuzParpadeo>().cantidad = 0.35f;
            Vector3 fuera = casa.transform.position + quiero * 5.2f;
            var lPorche = Luz("Luz porche", casa.transform, casa.transform.position + quiero * 3.6f + Vector3.up * 2.3f, new Color(1f, 0.78f, 0.5f), 4f, 9f, true);
            Electrica(lPorche);
            // Daniel empieza dentro, junto a la cama, mirando a la puerta.
            Vector3 ini = casa.transform.TransformPoint(new Vector3(-1.5f, 0f, -0.3f));
            inicioDaniel = new Vector2(ini.x, ini.z);
            miraDaniel = new Vector2(fuera.x, fuera.z);
            Physics.SyncTransforms();

            // Interior. Remodelación del 5/12/2026 (pedida por Josemi): la cabaña deja de ser una sola estancia.
            //   · Fondo (x < -6,9): DORMITORIO (z > -0,3) y BAÑO (z < -0,3), de 3,6 m de hondo, cerrados con tabiques de troncos.
            //   · Centro (-6,8 … -3): COCINA-COMEDOR. Encimera y gas en la pared z-, mesa con banco y sillas en la z+.
            //   · Frente (-3 … 1,66): SALA DE ESTAR con la estufa, sofá, mecedora, la tele y el escritorio de la radio.
            // Cada asiento es un modelo distinto; la silla del pack ya no se usa en la casa.
            var dentro = Group(casa.transform, "Enseres");
            if (ampliada) Tabiques(casa, lInterior);
            const float kx = -2.6f;    // la cocina entera se corre hacia el fondo para dejar sitio a la sala
            const float dk = kx + 1.45f; // lo que cuelga de la cocina (armario alto y lo que guarda) va con ella
            Dentro(EdifDir + "Prop_Cocina.fbx", dentro, casa, new Vector3(-2.25f + kx, SueloCasa, -1.865f), 0f, true).name = "Cocina";
            Dentro(EdifDir + "Prop_Cocina_Gas.fbx", dentro, casa, new Vector3(-0.655f + kx, SueloCasa, -1.945f), 90f, true).name = "Cocina de gas";
            // Muebles de Josemi (Tripo, preparados con tools/tripo_prepare_usuario.sh). Con giro 0 miran hacia la pared del fondo.
            // El dormitorio, al fondo (f metros más atrás que en la cabaña corta). Cama y mesilla no se mueven: de ellas
            // dependen MundoBosque.LocalDespertar y LocalMesilla.
            // La cama del pack mide 1,93 × 0,96 a 0,8 m de alto; con giro 0 el cabecero queda en +x: con -90, contra la pared z+.
            var cama = Pieza(Psx("bed3"), dentro, casa, new Vector2(-2.84f - f, 1.36f), -90f, 0.8f, "Cama");
            Accion(cama, BosqueGuion.RotCama, "cama");
            // La mesilla: el tablero a 0,61 m, que es donde se apoya la linterna.
            Pieza(Psx("sideboard4"), dentro, casa, new Vector2(-1.93f - f, 2.11f), 180f, 0.61f, "Mesilla");
            if (ampliada) Pieza(Psx("bookshelf"), dentro, casa, new Vector2(-7.78f, 2.16f), 180f, 1.9f, "Libreria");   // pared z+, entre la puerta y la mesilla
            else Pieza(Psx("bookshelf"), dentro, casa, new Vector2(-3.3f, -0.75f), 90f, 1.9f, "Libreria");            // pared del fondo
            // El rincón de la radio: una mesa del pack hace de escritorio.
            Pieza(Psx("tableSmall2"), dentro, casa, new Vector2(0.25f, -1.95f), 0f, 0.76f, "Escritorio");
            Mueble("corcho", dentro, casa, new Vector3(0.5f, 1.15f, -2.31f), 90f, false);               // en la pared, sobre el escritorio
            Pieza(Psx("radiator"), dentro, casa, new Vector2(-0.8f, 2.25f), 90f, 0f, "Radiador");        // bajo la ventana
            var ventana = Mueble("ventana_cortinas", dentro, casa, new Vector3(-0.8f, 0.955f, 2.145f), -90f, false); // por dentro, tapando la ventana del pack
            ventana.transform.localScale *= 1.16f;
            PegarALaPared(ventana, casa.transform.forward);      // Josemi, 2/12/2026: la ventana, pegada a la pared, sin hueco
            ventana.name = "Ventana";
            Accion(ventana, BosqueGuion.RotVentana, "ventana");
            Pieza(Psx("chair3"), dentro, casa, new Vector2(0.45f, -1.38f), 180f, 0.92f, "Silla del escritorio"); // arrimada al escritorio
            // Butaca frente a la boca de la estufa.
            Pieza(Psx("couchSmall"), dentro, casa, new Vector2(-0.55f, 1.0f), Hacia(new Vector2(-0.55f, 1.0f), new Vector2(0.66f, 1.38f)), 0.85f, "Butaca");
            if (ampliada)
            {
                // ---- Sala de estar: el sofá de Josemi contra la pared z+, mirando a la tele; mesa baja (de Josemi) y alfombra delante.
                // 5/12/2026: el conjunto se corre 0,3 m hacia la cocina; antes el brazo del sofá se metía en el radiador.
                const float sx = -0.3f;
                Alfombra(dentro, casa, new Vector2(-1.9f + sx, 0.75f));
                Pieza(Psx("couchBig"), dentro, casa, new Vector2(-2.05f + sx, 1.88f), 180f, 0.85f, "Sofa");
                Pieza(Psx("tableSmall"), dentro, casa, new Vector2(-2.05f + sx, 0.9f), 0f, 0.42f, "Mesa baja");
                Physics.SyncTransforms();
                Encima(Psx("tableLamp"), dentro, casa, new Vector3(-2.3f + sx, 1.2f, 0.92f), 0f, "Lampara de mesa");
                // La tele va sobre la cómoda del pack (la misma familia que la cabaña), bajo la ventana de la pared z-,
                // entre la cocina de gas y el escritorio.
                var comoda = Apoyado(EdifDir + "Prop_drawer_01.fbx", dentro, casa, new Vector3(-1.1f, SueloCasa, -2.03f), 90f, "Comoda");
                if (comoda != null)
                    foreach (var mf in comoda.GetComponentsInChildren<MeshFilter>())
                        if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null) mf.gameObject.AddComponent<BoxCollider>();

                // ---- Cocina-comedor: la mesa (Poly Haven) contra la pared z+, con el banco del lado de la pared y dos sillas
                // de comedor de Josemi. La nevera se quitó el 5/12/2026 (Josemi: estorbaba el paso y no pega).
                Pieza(Psx("table3"), dentro, casa, new Vector2(-4.6f, 1.6f), 0f, 0.75f, "Mesa");   // redonda, de 1,3 m
                Pieza(Psx("chair"), dentro, casa, new Vector2(-4.6f, 0.75f), 0f, 0.92f, "Silla de comedor 1");
                Pieza(Psx("chair"), dentro, casa, new Vector2(-3.75f, 1.6f), -90f, 0.92f, "Silla de comedor 2");
                // La nevera, en la pared z+, pegada al tabique: no estorba ninguna puerta. Se abre, con comida dentro.
                var nevera = SeAbrePsx("fridge", dentro, casa, new Vector2(-6.33f, 1.98f), 180f, 1.6f, "Nevera", BosqueGuion.RotNeveraAbrir, BosqueGuion.RotNeveraCerrar);
                Guardado(nevera, Psx("milkCarton"), casa, new Vector3(-6.5f, SueloCasa + 0.47f, 2.02f), 20f, 0.8f);
                Guardado(nevera, Psx("bottle2"), casa, new Vector3(-6.3f, SueloCasa + 0.47f, 2.06f), 0f, 0.8f);
                Guardado(nevera, Psx("bottle2"), casa, new Vector3(-6.18f, SueloCasa + 0.47f, 2.0f), 60f, 0.8f);
                Guardado(nevera, Psx("pot"), casa, new Vector3(-6.4f, SueloCasa + 0.07f, 2.03f), 30f, 0.7f);
                Guardado(nevera, Psx("egg"), casa, new Vector3(-6.48f, SueloCasa + 0.77f, 2.0f), 0f, 0.8f);
                Guardado(nevera, Psx("egg"), casa, new Vector3(-6.4f, SueloCasa + 0.77f, 2.04f), 50f, 0.8f);
                Guardado(nevera, Psx("apple"), casa, new Vector3(-6.2f, SueloCasa + 0.77f, 2.02f), 0f, 0.6f);
                // El armario alto de cocina de Josemi, colgado sobre la encimera: se abre.
                var alacena = SeAbre("armario_cocina", "armario_cocina_abierto", dentro, casa, new Vector3(-3.9f + dk, 1.45f, -2.19f), 0f, "Armario de cocina", BosqueGuion.RotAlacenaAbrir, BosqueGuion.RotAlacenaCerrar);
                // Lo que se ve al abrirlo: latas, una taza y platos del mismo pack, en las dos baldas.
                Guardado(alacena, EdifDir + "Prop_Food.fbx", casa, new Vector3(-4.12f + dk, 1.49f, -2.2f), 20f);
                Guardado(alacena, EdifDir + "Prop_Food.fbx", casa, new Vector3(-3.98f + dk, 1.49f, -2.22f), 75f);
                Guardado(alacena, EdifDir + "Prop_Cup.fbx", casa, new Vector3(-3.72f + dk, 1.49f, -2.2f), 130f);
                Guardado(alacena, EdifDir + "Prop_dishes.fbx", casa, new Vector3(-3.9f + dk, 1.77f, -2.2f), 0f);
                Physics.SyncTransforms();
                Encima(EdifDir + "Prop_dishes.fbx", dentro, casa, new Vector3(-4.75f, 1.6f, 1.5f), 10f, null);
                Encima(EdifDir + "Prop_Cup.fbx", dentro, casa, new Vector3(-4.4f, 1.6f, 1.7f), 70f, null);

                // ---- Dormitorio: el armario del pack contra el tabique del baño. Se abre; dentro, unos libros y una caja.
                var armario = SeAbrePsx("cabinetBig", dentro, casa, new Vector2(-8.5f, -0.02f), 0f, 1.9f, "Armario", BosqueGuion.RotArmarioAbrir, BosqueGuion.RotArmarioCerrar);
                Guardado(armario, Psx("bookStack4"), casa, new Vector3(-8.7f, SueloCasa + 0.75f, -0.05f), 15f, 1f);
                Guardado(armario, Psx("box3"), casa, new Vector3(-8.35f, SueloCasa + 0.16f, -0.04f), 0f, 0.45f);

                // ---- Baño (3,5 × 2 m): retrete y lavabo en la pared z-, bañera contra la pared del fondo, espejo sobre el lavabo.
                Pieza(Psx("toilet"), dentro, casa, new Vector2(-8.0f, -1.95f), -90f, 0.8f, "Retrete");       // con giro 0 mira a +x
                Pieza(Psx("bathroomSink2"), dentro, casa, new Vector2(-9.05f, -2.04f), 0f, 0.9f, "Lavabo");
                Dentro(Psx("mirror"), dentro, casa, new Vector3(-9.05f, 1.5f, -2.33f), 90f, false).name = "Espejo";
                Pieza(Psx("bathtub"), dentro, casa, new Vector2(-10.0f, -1.3f), 0f, 0.58f, "Banera");
                Pieza(Psx("bucket"), dentro, casa, new Vector2(-7.3f, -2.1f), 20f, 0.32f, "Cubo del bano");
                Pieza(Psx("product3"), dentro, casa, new Vector2(-9.55f, -2.2f), 140f, 0f, "Jabon");
                // La escoba, en el rincón de la cocina entre la encimera y el tabique (antes estorbaba en el paso a las puertas).
                Pieza(Psx("broom"), dentro, casa, new Vector2(-6.55f, -2.12f), 30f, 1.4f, "Escoba");
                // Las dos puertas interiores (del pack), abiertas hacia dentro de cada cuarto, con la hoja del lado del tabique.
                PuertaInterior(dentro, casa, -6.9f, -1.30f, 1.03f, 2.09f, -0.3f, "Puerta del bano");
                PuertaInterior(dentro, casa, -6.9f, 0.75f, 1.03f, 2.09f, -0.3f, "Puerta del dormitorio");
            }
            else Alfombra(dentro, casa, new Vector2(-1.0f, 0.2f));
            Physics.SyncTransforms();
            // El televisor: en el cuartel, sobre la cajonera de la sala (MundoBosque.LocalTele); en la cabaña corta, sobre el
            // tramo liso de la encimera. Mientras Josemi no haga «televisor_80» se usa el de Poly Haven (el mismo modelo que
            // el monitor de la torre). La luz azulada la pone el juego.
            // television_02 mira a +z con giro 0; los modelos de Tripo miran a -x con giro 0, por eso 90.
            bool tvPropia = Hay(Tripo("televisor_80"));
            string tvPath = tvPropia ? Tripo("televisor_80") : Hay(Psx("tv")) ? Psx("tv") : PolyDir + "television_02/television_02_1k.gltf";
            var tele = ampliada
                ? Encima(tvPath, dentro, casa, new Vector3(-1.1f, 1.6f, -2.0f), tvPropia ? 90f : 0f, "Televisor")
                : Apoyado(tvPath, dentro, casa, new Vector3(-1.60f, SueloCasa + 0.92f, -1.95f), tvPropia ? 90f : 0f, "Televisor");
            Accion(tele, BosqueGuion.RotTeleMirar, "tele");
            radioCasa = Usable<RadioBosque>(Encima(Psx("radio"), dentro, casa, new Vector3(0.45f, 1.6f, -2.0f), 0f, "Radio de casa"), BosqueGuion.RotRadioEscuchar);
            Encima(EdifDir + "Prop_Cup.fbx", dentro, casa, new Vector3(-0.05f, 1.6f, -2.12f), 40f, null);
            // Sobre el escritorio, la carta de incorporación (el mismo modelo de papeles que antes hacía de cuaderno del abuelo).
            // Los cuadernos de Manuel, las cintas y el detector aparecen por primera vez en el sótano de su casa: aquí no hay
            // nada suyo (relevo del 25/11/2026). El modelo del detector sigue en Tripo/detector para entonces.
            var carta = Encima(EdifDir + "Prop_Documents.fbx", dentro, casa, new Vector3(0.05f, 1.6f, -1.82f), 15f, "Carta de incorporacion");
            Tumbar(carta); // el modelo viene de canto; va tumbado sobre el escritorio
            Nota(carta, BosqueGuion.RotCartaIncorporacion, BosqueGuion.TituloCartaIncorporacion, BosqueGuion.TextoCartaIncorporacion, false);
            // Modelos de Josemi que aún pueden no existir (diario, walkie, mapa, interruptor, cuadro, bombilla, aplique).
            Physics.SyncTransforms();
            Opcionales(dentro, casa, lInterior, lPorche, quiero, ampliada ? -2.2f : 0f);
            // La linterna, en la mesita, al lado del despertador (el tablero queda a 0,61 m; el reloj forma parte del modelo).
            var lin = Usable<Recogible>(Mueble("linterna", dentro, casa, new Vector3(-1.88f - f, SueloCasa + 0.61f, 2.02f), 60f, false), BosqueGuion.RotLinterna);
            if (lin != null) { lin.name = "Linterna"; lin.clave = "linterna"; }
            Dentro(EdifDir + "Prop_teapot.fbx", dentro, casa, new Vector3(0.91f, 1.01f, 1.63f), 65f, false); // sobre la plancha de la estufa
            // Leña apilada contra la pared, al lado de la estufa; la mochila, apoyada en la pared del fondo, entre la librería y la cama.
            Dentro(EdifDir + "Prop_firewood_01.fbx", dentro, casa, new Vector3(0.30f, SueloCasa, 2.20f), 90f, false);
            Dentro(EdifDir + "Prop_Backpack.fbx", dentro, casa, ampliada ? new Vector3(-10.2f, SueloCasa, 0.06f) : new Vector3(-3.30f, SueloCasa, 0.08f), 110f, false);
            // Sobre la encimera y la cocina: lo de comer y los cacharros, con modelos del mismo pack.
            const float enc = SueloCasa + 0.92f, gas = SueloCasa + 1.01f;
            Dentro(EdifDir + "Prop_dishes.fbx", dentro, casa, new Vector3(-2.42f + kx, enc, -1.9f), 0f, false);
            Dentro(EdifDir + "Prop_dishes.fbx", dentro, casa, new Vector3(-2.42f + kx, enc + 0.03f, -1.9f), 25f, false);
            Dentro(EdifDir + "Prop_Cup.fbx", dentro, casa, new Vector3(-2.15f + kx, enc, -1.62f), 110f, false);
            Dentro(EdifDir + "Prop_pot.fbx", dentro, casa, new Vector3(-1.95f + kx, enc, -2.05f), 30f, false);
            // Las tres latas, delante de los platos: su sitio de antes es ahora el del televisor.
            Dentro(EdifDir + "Prop_Food.fbx", dentro, casa, new Vector3(-2.47f + kx, enc, -1.60f), 0f, false);
            Dentro(EdifDir + "Prop_Food.fbx", dentro, casa, new Vector3(-2.32f + kx, enc, -1.57f), 40f, false);
            Dentro(EdifDir + "Prop_Food.fbx", dentro, casa, new Vector3(-2.40f + kx, enc + 0.08f, -1.585f), 75f, false);
            Dentro(EdifDir + "Prop_Water_bottle.fbx", dentro, casa, new Vector3(-1.3f + kx, enc, -2.15f), 0f, false);
            Dentro(EdifDir + "Prop_Water_bottle.fbx", dentro, casa, new Vector3(-1.19f + kx, enc, -2.1f), 50f, false);
            Dentro(EdifDir + "Prop_canteen.fbx", dentro, casa, new Vector3(-2.2f + kx, enc, -2.16f), 95f, false);
            Dentro(EdifDir + "Prop_Matches.fbx", dentro, casa, new Vector3(-1.2f + kx, enc, -1.62f), 25f, false);
            Dentro(EdifDir + "Prop_frying_pan.fbx", dentro, casa, new Vector3(-0.66f + kx, gas, -1.9f), 35f, false);
            Dentro(EdifDir + "Prop_tray.fbx", dentro, casa, new Vector3(1.58f, SueloCasa, -2.08f), 0f, false); // el cubo, en el rincón
            Nota(Dentro(EdifDir + "Prop_calendar.fbx", dentro, casa, new Vector3(-3.52f - f, ampliada ? 1.45f : 1.32f, ampliada ? 0.1f : 0.08f), 0f, false),
                BosqueGuion.RotCalendario, BosqueGuion.TituloCalendario, BosqueGuion.TextoCalendario, true);
            Nota(Dentro(EdifDir + "Prop_Photos.fbx", dentro, casa, new Vector3(-3.52f - f, 1.55f, 1.25f), 0f, false),
                BosqueGuion.RotFotoMina, BosqueGuion.TituloFotoMina, BosqueGuion.TextoFotoMina, false);
            }   // ======== fin del cuartel de antes

            // Alrededor de la casa: leña, pozo, carro, coche, herramientas.
            Vector3 lado = Vector3.Cross(Vector3.up, quiero);
            var alrededor = Group(root, "Alrededor de la casa");
            // Con la casa del guarda, 1,55 m más ancha por cada lado, lo del costado del generador se corre eso hacia fuera.
            float masAncha = guarda ? MasAncha : 0f;
            Prop(TripoDir + "lena/lena.gltf", alrededor, En(CasaPos, quiero, lado, -1.5f, 5.6f + masAncha), Yaw(quiero) + 90f, 1f, true, 1.6f);
            Prop(TripoDir + "pozo/pozo.gltf", alrededor, En(CasaPos, quiero, lado, 8.5f, -8.5f), 20f, 1f, true, 2f);
            Prop(TripoDir + "carro/carro.gltf", alrededor, En(CasaPos, quiero, lado, -3f, -8.5f), Yaw(quiero) + 70f, 1f, true, 2.5f);
            Nota(Prop(EdifDir + "Coche.fbx", alrededor, En(CasaPos, quiero, lado, 9.5f, 6.5f), Yaw(quiero) + 160f, 1f, true, 3f), "mirar la furgoneta", "",
                "Se me caló dos veces en la cuesta del puerto. Con este frío, arranca a la segunda.", true);
            // El bidón de gasolina, fuera, junto a la furgoneta (a la vista desde el porche, a 1,5 m de su costado).
            var bidon = Prop(TripoDir + "bidon/bidon.gltf", alrededor, En(CasaPos, quiero, lado, 8.6f, 3.9f), 35f, 1f, true, 0.4f);
            if (bidon != null) { bidon.name = "Garrafa de combustible"; Usable<Recogible>(bidon, BosqueGuion.RotBidon).clave = "garrafa"; }
            // La pala, apoyada en la pared del lado de la leñera (inclinada hasta tocar los troncos).
            {
                var pala = Prop(EdifDir + "Prop_Shovel.fbx", alrededor, En(CasaPos, quiero, lado, 0.6f, 2.72f + masAncha + 0.27f), 0f, 1f, false, 0.3f);
                if (pala != null) pala.transform.rotation = Quaternion.AngleAxis(15f, casa.transform.right) * Quaternion.Euler(0f, casa.transform.eulerAngles.y + 90f, 0f);
            }
            Prop(EdifDir + "Prop_Box.fbx", alrededor, En(CasaPos, quiero, lado, 4.5f, -2.6f), 15f, 1f, true, 0.5f);
            Prop(EdifDir + "Prop_Box.fbx", alrededor, En(CasaPos, quiero, lado, 4.6f, -3.2f), -8f, 1f, true, 0.5f);

            // ---------------- Torre de vigilancia y comunicaciones
            var torre = Edificio("Torre_Vigia", "TORRE DE DANIEL", root, TorrePos, 0.05f);
            torre.transform.rotation = Quaternion.Euler(0f, TorreYaw, 0f);
            // Josemi, 3/12/2026: desde dentro de la torre se veía el exterior a través de las paredes (láminas de una sola
            // cara, que por dentro no se dibujan). Las de estructura abiertas pasan a tener las dos caras.
            DosCarasSiAbiertas(torre);
            // La silla de la cabina venía de espaldas a la cómoda: va a la mesa auxiliar, al final de la encimera.
            Recolocar(torre, "Cube_003", 0f, new Vector2(-2.39f, -2.12f));
            // La cocina de la cabina (encimera en L con dos fregaderos, cocina de gas y platos) se va a la casa.
            // Arriba queda un banco de trabajo de dos módulos, sin fregadero, para la emisora, el monitor y los partes.
            foreach (var pieza in new[] { "Kitchen_table_001", "Stove", "dishes_003", "dishes_004", "dishes_005" }) Quitar(torre, pieza);
            Recolocar(torre, "Book_001", 0f, new Vector2(1.72f, -2.94f));
            AgrandarHuecoDeLaEscalera(torre);
            Colisiones(torre);
            if (TorreDeMetal) Metal(torre, "Cube_016", "Cube_046");
            Physics.SyncTransforms();
            // Puesto de comunicaciones en la encimera de la cabina: emisora y monitor de las cámaras.
            var puesto = Group(torre.transform, "Puesto de comunicaciones");
            Dentro(EdifDir + "Prop_Banco_Torre.fbx", puesto, torre, new Vector3(0.76f, 17.73f, -2.765f), 0f, true).name = "Banco de trabajo";
            Physics.SyncTransforms();
            // La emisora de Josemi cuando exista («emisora», mira a -x: giro 90); mientras tanto, la de Poly Haven.
            bool emPropia = Hay(Tripo("emisora"));
            string em = emPropia ? Tripo("emisora") : PolyDir + "vintage_radio_transceiver/vintage_radio_transceiver_1k.gltf";
            radioTorre = Usable<RadioBosque>(Encima(em, puesto, torre, new Vector3(0.58f, 20.2f, -2.85f), emPropia ? 90f : 0f, "Emisora de la torre"), BosqueGuion.RotEmisoraUsar);
            if (radioTorre != null) radioTorre.deTorre = true;
            // El puesto de cámaras: el monitor fijo del banco y, con él, la tablet que Daniel se lleva. Cuando exista el
            // modelo de Josemi («tablet_camaras»), la tablet va tumbada en el banco, delante del monitor, y es ella lo
            // que se coge; mientras tanto se coge del propio monitor (no se pone nada en su lugar).
            var teleCabina = Encima(PolyDir + "television_02/television_02_1k.gltf", puesto, torre, new Vector3(-0.12f, 20.2f, -2.9f), 0f, "Monitor de camaras");
            GameObject tabletGo = Hay(Tripo("tablet_camaras")) ? Encima(Tripo("tablet_camaras"), puesto, torre, new Vector3(0.22f, 20.2f, -2.58f), 15f, "Tablet de camaras") : null;
            var monitor = Usable<MonitorCamaras>(tabletGo != null ? tabletGo : teleCabina, BosqueGuion.RotTabletCoger);
            if (monitor != null) monitor.seLleva = tabletGo != null;
            var parte = torre.transform.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith("Documents"));
            if (parte != null) Nota(parte.gameObject, "leer el parte", "Parte de incidencias",
                "PUESTO FORESTAL 03 — turno de noche\n\n22:40  Sin novedad.\n01:15  Niebla en el sendero. Sin novedad.\n03:10  Figura en la cámara de la casa, junto al porche. No la reconozco.\n03:12  Ya no está.\n\nLa letra es tuya. La fecha, de hace tres noches.", false);
            var archivador = torre.transform.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith("Archivist"));
            if (archivador != null) Nota(archivador.gameObject, "abrir el archivador", "Hoja de mantenimiento",
                "PUESTO FORESTAL 03\n\nCircuito A: iluminación y vigilancia.\nCircuito B: sensores y equipo auxiliar de captación.\n\nEn caso de avería, mantener la alimentación de emergencia mientras se evalúa el estado de los filtros.\n\nADVERTENCIA: no accionar la purga manual sin autorización del responsable técnico.", false);
            Encima(EdifDir + "Prop_flashlight.fbx", puesto, torre, new Vector3(1.0f, 20.2f, -2.5f), 60f, null);
            var puertaTorre = torre.transform.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith("Door"));
            if (puertaTorre != null && !BosquePuertas.Colgar(torre, puertaTorre, 100f, true)) Puerta(torre, puertaTorre, 100f, true);
            var cabina = torre.transform.Cast<Transform>().First(t => t.name == "Cube_022"); // los cristales de la cabina
            var cb = Limites(cabina.gameObject);
            var lCabina = Luz("Luz cabina", torre.transform, new Vector3(cb.center.x, cb.max.y + 0.2f, cb.center.z), new Color(1f, 0.72f, 0.42f), 7f, 12f, true);
            var lPie = Luz("Luz pie de torre", torre.transform, torre.transform.position + new Vector3(0f, 3.2f, 0f), new Color(0.95f, 0.8f, 0.55f), 6f, 15f, true);

            // Generador de la casa del guarda, en el costado de la leñera: da corriente a la casa, al sendero y a la torre.
            // Es el modelo de Josemi (el generador anterior sigue en Tripo/generador por si se quiere volver).
            var gen = Group(root, "Generador");
            Vector2 g = En(CasaPos, quiero, lado, 1.2f, 4.4f + masAncha);            // MundoBosque.Generador: a 1,7 m de la pared
            generadorGo = Prop(TripoDir + "generador_daniel/generador_daniel.gltf", gen, g, Yaw(quiero) + 20f, 1.3f, true, 1.2f);
            if (generadorGo == null)
            {   // sin el modelo no se pone otro: queda un punto usable e invisible para que la partida se pueda acabar
                generadorGo = new GameObject("FALTA generador_daniel");
                generadorGo.transform.SetParent(gen, false);
                generadorGo.transform.position = Suelo(g, 0f);
                var caja = generadorGo.AddComponent<BoxCollider>(); caja.center = new Vector3(0f, 0.4f, 0f); caja.size = Vector3.one * 0.8f;
            }
            taken.Add(new Vector3(g.x, g.y, 3f));
            Prop(EdifDir + "Prop_toolbox.fbx", gen, En(CasaPos, quiero, lado, 0.5f, 5.0f + masAncha), 12f, 1f, false, 0.3f);
            var lGen = Luz("Luz generador", gen, Suelo(g, 0f) + Vector3.up * 1.6f, new Color(1f, 0.75f, 0.45f), 3f, 7f, false);
            var deCasa = lucesGenerador.ToArray();                                   // Luz interior, Luz porche (las dos únicas apuntadas hasta aquí)
            lCabina.gameObject.AddComponent<LuzParpadeo>().cantidad = 0.08f;
            var gb = generadorGo.AddComponent<GeneradorBosque>();
            gb.cristales = torre.GetComponentsInChildren<Renderer>().Concat(casa.GetComponentsInChildren<Renderer>())
                .Where(r => r.sharedMaterials.Any(m => m != null && m.name.StartsWith("Glass"))).ToArray();

            // La silueta del sendero del tendido (la del porche, que solo se veía por la cámara de la casa, se ha retirado:
            // quien llega ahora al porche es Fred).
            // Hilo sendero, 9/12/2026: con el sendero nuevo queda pasado el segundo recodo, en la prolongación del tramo del
            // medio: justo donde apunta la linterna de quien viene del cuartel (BosqueSendero.SitioSilueta).
            zonaSilueta = Suelo(SitioZonaSilueta, 0f);
            figuraSendero = Figura(root, SitioSilueta, 0f, "Silueta del sendero");

            // Cámaras de la tablet: el sendero del tendido, el camino de Valdara (sur), la pista de la mina (norte) y el cuartel.
            // La segunda es el encargo del cabo; en la tercera se ve la niebla cruzar la pista y, parado en ella, a Fred.
            // Sus nombres están en BosqueGuion.CamarasNombres, en este mismo orden.
            var cams = Group(root, "Camaras");
            var c1 = Camara(cams, "CAM 01", Suelo(SitioCamaraSendero, 0f) + Vector3.up * 4.2f, Suelo(MiraCamaraSendero, 0f) + Vector3.up);   // hilo sendero
            var c2 = Camara(cams, "CAM 02", Suelo(new Vector2(1.5f, -9f), 0f) + Vector3.up * 4.4f, Suelo(new Vector2(-4.5f, -34f), 0f) + Vector3.up * 0.8f);
            var c3 = Camara(cams, "CAM 03", Suelo(new Vector2(6f, 14f), 0f) + Vector3.up * 4.4f, Suelo(new Vector2(20f, 28f), 0f) + Vector3.up * 1.0f);
            var c4 = Camara(cams, "CAM 04", casa.transform.position + quiero * 11f + lado * 3.5f + Vector3.up * 3.4f, casa.transform.position + quiero * 3f + Vector3.up * 1.3f);
            if (monitor != null)
            {
                monitor.camaras = new[] { c1, c2, c3, c4 };
                monitor.nombres = BosqueGuion.CamarasNombres.ToArray();
                monitor.camValdara = 1; monitor.camMina = 2;
            }

            // Fred: las referencias de su llegada y el banco de niebla de la pista de la mina.
            Fred(root, casa, quiero);
            NieblaDeLaPista(root);

            // Tendido de la torre a la casa, siguiendo el ramal: postes y cables (BosqueTendido.cs).
            Tendido(root, casa, torre, quiero);

            // Orden en que vuelve la luz al arrancar el generador: él mismo, la casa, el sendero poste a poste y la torre.
            // Electrica las deja todas apagadas en la escena guardada; al empezar la partida el juego enciende solo las tres
            // de la red del pueblo (interior, porche y cabina).
            lucesGenerador.Clear();
            Electrica(lGen);
            foreach (var l in deCasa) Electrica(l);
            foreach (var l in lucesCamino) Electrica(l);
            Electrica(lPie); Electrica(lCabina);
            gb.luces = lucesGenerador.ToArray();
        }

        /// <summary>
        /// Modelos de Josemi que todavía pueden no existir. Cada uno se coloca solo si está su archivo
        /// (Assets/Models/Retro/Tripo/nombre/nombre.gltf): sin modelo no se pone nada ni se sustituye por otro.
        /// Posiciones provisionales, a ajustar por él. Medidas del muro: la pared de la puerta ocupa x local de 1,62 a 2,06
        /// (hueco de la puerta en z de -0,43 a 0,55, ventanas en z de ±1,13 a ±2,11); la fachada del generador tiene la cara
        /// exterior en z ≈ -2,73. Por eso lo de dentro va en x = 1,58, el aplique en x = 2,10 y el cuadro en z = -2,80.
        /// </summary>
        /// <remarks>
        /// Hilo cabaña, 9/12/2026: lo que ha cambiado de sitio con la casa del guarda (diario y walkie sobre el escritorio,
        /// con el giro del escritorio; el cuadro en el costado, más afuera; la bombilla en el salón) llega por parámetro.
        /// Sin ellos, todo va donde iba en el cuartel de antes.
        /// </remarks>
        static void Opcionales(Transform dentro, GameObject casa, Light lInterior, Light lPorche, Vector3 quiero, float xBombilla,
            Vector3? diario = null, Vector3? walkie = null, float giroEscritorio = 0f, Vector3? cuadro = null, float zBombilla = 0f)
        {
            if (Hay(Tripo("diario")))        // sobre el escritorio
                Accion(Encima(Tripo("diario"), dentro, casa, diario ?? new Vector3(0.62f, 1.6f, -1.68f), 20f + giroEscritorio, "Diario"), BosqueGuion.RotDiario, "diario");
            if (Hay(Tripo("walkie")))        // sobre el escritorio
                Accion(Encima(Tripo("walkie"), dentro, casa, walkie ?? new Vector3(1.08f, 1.6f, -1.66f), 60f + giroEscritorio, "Walkie"), BosqueGuion.RotWalkie, "walkie");
            if (Hay(Tripo("mapa")))
            {   // pared de la puerta, por dentro, entre la puerta y la ventana
                var mapa = Dentro(Tripo("mapa"), dentro, casa, new Vector3(1.58f, 1.45f, -0.79f), 0f, false);
                mapa.name = "Mapa";
                Accion(mapa, BosqueGuion.RotMapa, "mapa");
            }
            if (Hay(Tripo("interruptor")) || Hay(HechoEnBlender("interruptor")))
            {   // pared de la puerta, por dentro, al otro lado. El de Josemi, si existe; si no, el de baquelita hecho en Blender
                // (tools/bosque_interruptor.py), que tiene el origen en la cara que toca la pared (cara interior del muro: x = 1,62).
                bool deJosemi = Hay(Tripo("interruptor"));
                var interruptor = Dentro(deJosemi ? Tripo("interruptor") : HechoEnBlender("interruptor"), dentro, casa,
                    new Vector3(deJosemi ? 1.58f : 1.615f, 1.25f, 0.84f), 0f, false);
                interruptor.name = "Interruptor";
                Accion(interruptor, BosqueGuion.RotInterruptor, "interruptor");
            }
            if (Hay(Tripo("cuadro_electrico")))
            {   // fachada lateral, por fuera, sobre el generador
                var cuadroGo = Dentro(Tripo("cuadro_electrico"), dentro, casa, cuadro ?? new Vector3(1.2f, 1.35f, -2.80f), -90f, false);
                cuadroGo.name = "Cuadro electrico";
                Accion(cuadroGo, BosqueGuion.RotCuadro, "cuadro");
            }
            if (Hay(Tripo("bombilla")))
            {   // colgada sobre la mesa de la estancia: la luz de dentro sale de ella
                var bombilla = Dentro(Tripo("bombilla"), dentro, casa, new Vector3(xBombilla, 2.05f, zBombilla), 0f, false);
                bombilla.name = "Bombilla";
                if (lInterior != null) lInterior.transform.position = Limites(bombilla).center;
            }
            if (Hay(Tripo("aplique")))
            {   // fachada de la puerta, por fuera: la luz del porche sale de 0,25 m delante de él
                var aplique = Dentro(Tripo("aplique"), dentro, casa, new Vector3(2.10f, 2.0f, 0.84f), 180f, false);
                aplique.name = "Aplique";
                if (lPorche != null) lPorche.transform.position = Limites(aplique).center + quiero * 0.25f;
            }
            else if (Hay(PolyDir + "industrial_wall_lamp/industrial_wall_lamp_1k.gltf"))
            {   // mientras Josemi no haga «aplique»: el aplique industrial de Poly Haven (ya estaba en el proyecto). Su placa
                // está en z = 0 del modelo y el vidrio sale hacia +z: con giro 90 mira hacia fuera de la fachada (x = 2,06).
                var aplique = Dentro(PolyDir + "industrial_wall_lamp/industrial_wall_lamp_1k.gltf", dentro, casa, new Vector3(2.065f, 2.0f, 0.84f), 90f, false);
                aplique.name = "Aplique";
                if (lPorche != null) lPorche.transform.position = Limites(aplique).center + quiero * 0.25f;
            }
        }

        static string HechoEnBlender(string nombre) => BlenderDir + nombre + "/" + nombre + ".gltf";

        /// <summary>
        /// El último tramo de la escalera de la torre sale a la pasarela por un hueco de la plataforma (pieza Cube_009).
        /// Tal como viene en el pack, el hueco vale para SUBIR pero no para BAJAR: bajando, Daniel llega al canto del hueco
        /// un peldaño más alto que subiendo y se da con la cabeza en la plataforma (comprobado en Play el 25/11/2026:
        /// se quedaba clavado a mitad del tramo y no podía volver al cuartel). Se alarga el hueco 0,8 m hacia donde la
        /// escalera baja, moviendo el canto en una copia de la malla que se guarda en Corregidos/. Coordenadas locales de
        /// la torre: el hueco va de z = 0,50 a z = 3,63, entre x = 4,32 y x = 5,48, y la plataforma de y = 17,49 a 17,74.
        /// </summary>
        static void AgrandarHuecoDeLaEscalera(GameObject torre)
        {
            const float Canto = 0.50f, Nuevo = -0.30f;
            var pieza = torre.transform.Find("Cube_009");
            var mf = pieza != null ? pieza.GetComponent<MeshFilter>() : null;
            if (mf == null || mf.sharedMesh == null) { Debug.LogWarning("[Bosque] No encuentro la plataforma de la torre (Cube_009): el hueco de la escalera se queda como viene."); return; }
            var malla = Object.Instantiate(mf.sharedMesh);
            malla.name = mf.sharedMesh.name + "_hueco";
            var vs = malla.vertices;
            int movidos = 0;
            for (int i = 0; i < vs.Length; i++)
            {
                Vector3 l = torre.transform.InverseTransformPoint(pieza.TransformPoint(vs[i]));
                if (Mathf.Abs(l.z - Canto) > 0.03f || l.x < 4.25f || l.x > 5.55f || l.y < 17.4f || l.y > 17.8f) continue;
                l.z = Nuevo;
                vs[i] = pieza.InverseTransformPoint(torre.transform.TransformPoint(l));
                movidos++;
            }
            if (movidos == 0) { Debug.LogWarning("[Bosque] No encuentro el canto del hueco de la escalera en la plataforma de la torre: se queda como viene."); return; }
            malla.vertices = vs;
            malla.RecalculateBounds();
            EnsureFolder(CorregidosDir);
            AssetDatabase.CreateAsset(malla, AssetDatabase.GenerateUniqueAssetPath(CorregidosDir + "/Torre_Vigia_Cube_009_hueco.asset"));
            mf.sharedMesh = malla;
            Debug.Log("[Bosque] Hueco de la escalera de la torre alargado 0,8 m (" + movidos + " vértices del canto).");
        }

        /// <summary>
        /// Fred. Las tres referencias acordadas con su ficha de producción, medidas en la casa ya colocada:
        ///   · «Fred inicio»   — dónde empieza a andar: en la pista de la mina, a unos 45 m de la puerta, fuera de la vista.
        ///   · «Fred espera»   — dónde planta los pies y hacia dónde mira: en el porche, al lado del pomo y fuera del arco
        ///                       de la hoja (la puerta abre hacia fuera), con la madera a 0,45 m del centro del cuerpo.
        ///   · «Fred contacto» — el punto de la hoja que toca la mano derecha: a 7 cm del canto del pomo y 1,42 m del suelo.
        ///                       (0,45 m y 1,28 m son también los datos de tools/fred_animaciones.py, ACORDADO: cambiarlos a la vez.)
        /// Más los puntos de paso del camino y «Fred en camara», donde se le ve parado desde la cámara de la pista.
        /// El cuerpo es el personaje de Fred (FredPrefab) cuando exista; mientras tanto, la silueta estática del pack de figuras,
        /// que FredLlegada mece para que descargue el peso de una pierna. No se usa «taken» ni Random: no mueve el bosque.
        /// </summary>
        static void Fred(Transform root, GameObject casa, Vector3 quiero)
        {
            var puerta = casa.GetComponentInChildren<PuertaAbatible>();
            if (puerta == null) { Debug.LogWarning("[Bosque] La casa no tiene puerta: no se coloca a Fred."); return; }
            Physics.SyncTransforms();
            var refs = Group(root, "FRED (referencias)");

            // La hoja: de la bisagra al canto del pomo. La bisagra está en la esquina de la cara de fuera; las medidas de
            // Fred salen del canto de la bisagra en el centro del grosor (donde estuvo siempre), para que no se muevan.
            Transform bisagra = puerta.transform;
            Vector3 centroHoja = Limites(bisagra.gameObject).center;
            Vector3 caraFuera = Vector3.ProjectOnPlane(bisagra.forward, Vector3.up).normalized;
            Vector3 pieHoja = bisagra.position - caraFuera * Vector3.Dot(bisagra.position - centroHoja, caraFuera);
            Vector3 alPomo = Vector3.ProjectOnPlane(centroHoja - pieHoja, Vector3.up);
            float media = alPomo.magnitude;                     // media hoja (unos 0,49 m)
            alPomo.Normalize();

            // Fred se planta DE FRENTE a la hoja, casi en su centro, y llama con el puño a su derecha (27/11: antes esperaba
            // al lado del pomo, con la hoja en diagonal, y daba de revés casi en el canto). El contacto va sobre la cara de
            // fuera de la madera. Los números son los de FredLlegada.ContactoPrevisto y tools/fred_animaciones.py (ACORDADO).
            Vector3 fuera = Vector3.Dot(caraFuera, quiero) >= 0f ? caraFuera : -caraFuera;      // la normal de la hoja, hacia el porche
            Vector3 derecha = Vector3.Cross(Vector3.up, -fuera).normalized;                     // la derecha de Fred, mirando a la hoja
            float mitadGrosor = Mathf.Abs(Vector3.Dot(bisagra.position - centroHoja, fuera));
            Vector3 contacto = pieHoja + alPomo * media + derecha * (media - FredLlegada.ContactoAlPomo) + fuera * mitadGrosor;
            Vector3 espera = contacto - derecha * FredLlegada.ContactoPrevisto.x + fuera * FredLlegada.ContactoPrevisto.z;
            // Suelo del porche donde pisa: la altura se toma del borde inferior de la hoja y el rayo sale de la cintura,
            // por debajo del dintel.
            float ySuelo = Limites(bisagra.gameObject).min.y;
            RaycastHit h;
            if (Physics.Raycast(new Vector3(espera.x, ySuelo + 0.9f, espera.z), Vector3.down, out h, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) ySuelo = h.point.y;
            contacto.y = ySuelo + FredLlegada.ContactoPrevisto.y;       // entre el pecho y el hombro (1,32 m)
            espera.y = ySuelo;
            if (Vector3.Dot(derecha, alPomo) < 0f) Debug.LogWarning("[Bosque] La bisagra de la puerta del cuartel queda a la derecha de Fred: la animación de llamar la espera a su izquierda.");

            var tEspera = Referencia(refs, "Fred espera", espera, Quaternion.LookRotation(-fuera));
            var tContacto = Referencia(refs, "Fred contacto", contacto, Quaternion.LookRotation(-fuera));

            // El camino: baja por la pista de la mina hasta el cruce, tuerce hacia la casa y sube al porche de frente.
            Vector2 c = CasaPos;
            Vector2 fr = new Vector2(quiero.x, quiero.z);
            var puntos = new[]
            {
                new Vector2(23f, 32.2f),                 // «Fred inicio»: en la pista, tapado por la niebla y los árboles
                new Vector2(11.5f, 16.1f),
                new Vector2(2.6f, 3.6f),                 // junto al cruce
                c + fr * 6.6f,                           // al pie del porche, de frente a la puerta
                c + fr * 4.45f,                          // primer paso sobre las tablas
            };
            var camino = new Transform[puntos.Length];
            for (int i = 0; i < puntos.Length; i++)
            {
                Vector3 p = Suelo(puntos[i], 0f);
                if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out h, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) p.y = h.point.y;
                camino[i] = Referencia(refs, i == 0 ? "Fred inicio" : "Fred paso " + i, p, Quaternion.identity);
            }

            // Por dónde se marcha: del porche al camino de Valdara, hasta perderse en la niebla (pasa por delante de la
            // cámara del camino). Y dónde se queda si Daniel le abre: de pie ante la estufa, de cara a ella.
            var fuga = new[] { c + fr * 6.6f, new Vector2(-1f, -6f), new Vector2(-2.5f, -15f), new Vector2(-5f, -30f) };
            var salida = new Transform[fuga.Length];
            for (int i = 0; i < fuga.Length; i++)
            {
                Vector3 p = Suelo(fuga[i], 0f);
                if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out h, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) p.y = h.point.y;
                salida[i] = Referencia(refs, "Fred salida " + (i + 1), p, Quaternion.identity);
            }
            // (Los dos sitios los fija quien amuebla la casa: en la del guarda la estufa está en otro rincón.)
            Vector3 anteLaEstufa = casa.transform.TransformPoint(fredDentroLocal);
            Vector3 haciaLaEstufa = Vector3.ProjectOnPlane(casa.transform.TransformPoint(estufaLocal) - anteLaEstufa, Vector3.up);
            var tDentro = Referencia(refs, "Fred dentro", anteLaEstufa, Quaternion.LookRotation(haciaLaEstufa));

            // Donde se le ve por la cámara 03: en la pista, de cara al cruce, a unos 8 m de la cámara. Más lejos, con la
            // niebla de después de la llamada, no se le distinguía (comprobado en Play: a 15 m era una mancha).
            Vector2 enPista = new Vector2(13.1f, 18.3f);
            Vector2 haciaCruce = (new Vector2(0f, 0f) - enPista).normalized;
            var tCamara = Referencia(refs, "Fred en camara", Suelo(enPista, 0f), Quaternion.LookRotation(new Vector3(haciaCruce.x, 0f, haciaCruce.y)));

            // El propio Fred.
            var fred = new GameObject("FRED");
            fred.transform.SetParent(root, false);
            fred.transform.SetPositionAndRotation(camino[0].position, Quaternion.LookRotation(Vector3.ProjectOnPlane(camino[1].position - camino[0].position, Vector3.up)));
            GameObject cuerpo;
            var personaje = AssetDatabase.LoadAssetAtPath<GameObject>(FredPrefab);
            if (personaje != null)
            {
                cuerpo = (GameObject)PrefabUtility.InstantiatePrefab(personaje, fred.transform);
                cuerpo.transform.localPosition = Vector3.zero; cuerpo.transform.localRotation = Quaternion.identity;
                var anim = cuerpo.GetComponentInChildren<Animator>(true);
                if (anim != null && anim.GetComponent<FredEventos>() == null) anim.gameObject.AddComponent<FredEventos>();
            }
            else
            {
                // Provisional: la silueta estática, a 1,74 m (la altura de la ficha de Fred).
                var silueta = AssetDatabase.LoadAssetAtPath<GameObject>(KitDir + "Figura/Silueta.fbx");
                cuerpo = (GameObject)PrefabUtility.InstantiatePrefab(silueta, fred.transform);
                cuerpo.transform.localPosition = Vector3.zero;
                cuerpo.transform.localRotation = silueta.transform.rotation;
                float alto = Limites(cuerpo).size.y;
                if (alto > 0.1f) cuerpo.transform.localScale = cuerpo.transform.localScale * (1.74f / alto);
                cuerpo.transform.position += Vector3.up * (fred.transform.position.y - Limites(cuerpo).min.y);
                var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Models/Retro/Bosque/Materiales/Silueta.mat");
                foreach (var r in cuerpo.GetComponentsInChildren<Renderer>()) { if (m != null) r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.On; }
                Debug.LogWarning("[Bosque] Fred usa la silueta provisional: falta su personaje en " + FredPrefab);
            }
            cuerpo.name = "Cuerpo de Fred";
            var cap = fred.AddComponent<CapsuleCollider>();
            cap.direction = 1; cap.radius = 0.24f; cap.height = 1.74f; cap.center = new Vector3(0f, 0.87f, 0f);
            var llegada = fred.AddComponent<FredLlegada>();
            llegada.camino = camino; llegada.espera = tEspera; llegada.contacto = tContacto; llegada.enCamara = tCamara;
            llegada.salida = salida; llegada.dentro = tDentro;
            llegada.cuerpo = cuerpo.transform;
            cuerpo.SetActive(false);    // no se le ve hasta que el juego lo saca (por la cámara o al llegar)

            float brazo = Vector3.Distance(new Vector3(espera.x, contacto.y, espera.z), contacto);
            Debug.Log("[Bosque] Fred: inicio " + camino[0].position.ToString("0.0") + ", espera " + espera.ToString("0.00") + ", contacto " + contacto.ToString("0.00")
                      + " (a " + brazo.ToString("0.00") + " m del cuerpo, a " + (contacto.y - ySuelo).ToString("0.00") + " m del suelo); media hoja " + media.ToString("0.00") + " m.");
        }

        static Transform Referencia(Transform parent, string nombre, Vector3 pos, Quaternion rot)
        {
            var t = new GameObject(nombre).transform;
            t.SetParent(parent, false);
            t.SetPositionAndRotation(pos, rot);
            return t;
        }

        /// <summary>
        /// El banco de niebla que cruza la pista de la mina, de lado a lado, delante de la cámara 03. Es un efecto
        /// (partículas con una mancha difusa), no un objeto: el juego lo enciende de madrugada. La textura y el material se
        /// guardan como recursos del kit para que también vayan en una compilación.
        /// </summary>
        static void NieblaDeLaPista(Transform root)
        {
            const string texPath = MatDir + "Niebla_Mancha.asset", matPath = MatDir + "Niebla_Pista.mat";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null)
            {
                const int N = 64;
                tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "Niebla_Mancha", wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[N * N];
                for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N * 0.5f, N * 0.5f)) / (N * 0.5f);
                    float a = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(d));
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * a * 255f));
                }
                tex.SetPixels32(px); tex.Apply(true);
                AssetDatabase.CreateAsset(tex, texPath);
            }
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(shader != null ? shader : Shader.Find("Sprites/Default")); AssetDatabase.CreateAsset(mat, matPath); }
            if (shader != null)
            {
                mat.shader = shader;
                mat.SetFloat("_Surface", 1f); mat.SetFloat("_Blend", 0f); mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f); mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
                mat.SetTexture("_BaseMap", tex); mat.SetColor("_BaseColor", Color.white);
            }
            else mat.mainTexture = tex;
            EditorUtility.SetDirty(mat);

            // De un lado a otro de la pista entre (25,35) y el cruce: perpendicular al camino, con el aire. El banco queda
            // sobre todo detrás de donde se para Fred: hace de fondo claro contra el que se recorta.
            Vector2 centro = new Vector2(18.5f, 26f);
            Vector2 dir = new Vector2(25f, 35f).normalized, cruza = new Vector2(-dir.y, dir.x);
            var go = new GameObject("Niebla de la pista");
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(Suelo(centro - cruza * 9f, 0f) + Vector3.up * 1.3f,
                Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.y)));              // z del objeto = a lo largo de la pista
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.prewarm = true; main.duration = 20f;
            main.startLifetime = 22f; main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(6.5f, 10f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            Color niebla = RenderSettings.fogColor * 0.85f; niebla.a = 0.34f;      // del color de la niebla de la escena: no brilla en lo oscuro
            main.startColor = niebla;
            main.maxParticles = 60; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 2.2f;
            var forma = ps.shape; forma.shapeType = ParticleSystemShapeType.Box; forma.scale = new Vector3(2f, 1.2f, 20f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(cruza.x * 0.75f, cruza.x * 0.95f);
            vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.z = new ParticleSystem.MinMaxCurve(cruza.y * 0.75f, cruza.y * 0.95f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = mat; pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.shadowCastingMode = ShadowCastingMode.Off; pr.receiveShadows = false; pr.sortingFudge = 0f;
            ps.Play();
        }

        static bool Hay(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
        /// <summary>El modelo de Tripo con ese nombre; si existe su versión de bajo detalle (Bajo/), esa.</summary>
        static string Tripo(string nombre)
        {
            string bajo = BajoDir + nombre + "/" + nombre + ".gltf";
            return Hay(bajo) ? bajo : TripoDir + nombre + "/" + nombre + ".gltf";
        }

        /// <summary>Coloca un modelo con su base a la altura local dada (encimera, pared). null si el modelo no existe.</summary>
        static GameObject Apoyado(string path, Transform parent, GameObject edificio, Vector3 local, float yawLocal, string nombre)
        {
            if (!Hay(path)) return null;
            var go = Dentro(path, parent, edificio, local, yawLocal, false);
            go.transform.position += Vector3.up * (edificio.transform.TransformPoint(local).y - Limites(go).min.y);
            if (nombre != null) go.name = nombre;
            return go;
        }

        /// <summary>Hace usable un objeto que solo avisa al director del juego (Accionable) con su clave.</summary>
        static void Accion(GameObject go, string rotulo, string clave)
        {
            var a = Usable<Accionable>(go, rotulo);
            if (a != null) a.clave = clave;
        }

        const float SueloCasa = -0.028f; // altura del suelo de tablas respecto al origen de la cabaña

        /// <summary>Un modelo de Tripo (Assets/Models/Retro/Tripo/nombre/nombre.gltf) dentro de un edificio; el pivote está en el centro de la base.</summary>
        /// <summary>
        /// Lleva un modelo hasta la pared que tiene detrás (dirección «haciaPared», en el mundo): mide en la malla hasta dónde
        /// llega por detrás y lo desplaza hasta que esa cara toca la primera superficie que encuentra un rayo desde su centro.
        /// Como mucho 0,6 m, para no atravesar nada si el rayo no encuentra la pared.
        /// </summary>
        static void PegarALaPared(GameObject go, Vector3 haciaPared)
        {
            if (go == null) return;
            haciaPared.y = 0f;
            if (haciaPared.sqrMagnitude < 1e-4f) return;
            haciaPared.Normalize();
            Physics.SyncTransforms();
            Vector3 centro = Limites(go).center;
            float detras = float.MinValue;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                foreach (var v in mf.sharedMesh.vertices)
                    detras = Mathf.Max(detras, Vector3.Dot(mf.transform.TransformPoint(v) - centro, haciaPared));
            }
            if (detras == float.MinValue)
            {
                // Malla sin leer: la caja del modelo, proyectada en la dirección de la pared.
                var b = Limites(go);
                detras = Mathf.Abs(b.extents.x * haciaPared.x) + Mathf.Abs(b.extents.z * haciaPared.z);
            }
            // Los rayos salen justo por fuera del marco (a los lados y por arriba): por el centro pasarían por el hueco del cristal.
            var caja = Limites(go);
            Vector3 lado = Vector3.Cross(Vector3.up, haciaPared).normalized;
            float ancho = Mathf.Abs(caja.extents.x * lado.x) + Mathf.Abs(caja.extents.z * lado.z);
            var origenes = new[] { centro + lado * (ancho + 0.12f), centro - lado * (ancho + 0.12f), centro + Vector3.up * (caja.extents.y + 0.12f) };
            float mejor = float.MaxValue;
            foreach (var o in origenes)
                foreach (var hit in Physics.RaycastAll(o, haciaPared, 2f))
                    if (hit.collider != null && !hit.collider.transform.IsChildOf(go.transform) && hit.distance < mejor) mejor = hit.distance;
            if (mejor == float.MaxValue) { Debug.LogWarning("[Bosque] No encuentro la pared detrás de " + go.name + ": se queda donde estaba."); return; }
            float mover = mejor - detras - 0.004f;
            if (Mathf.Abs(mover) > 0.6f) { Debug.LogWarning("[Bosque] " + go.name + ": la pared queda a " + mover.ToString("F2") + " m; no se mueve."); return; }
            go.transform.position += haciaPared * mover;
            Debug.Log("[Bosque] " + go.name + " pegada a la pared (" + (mover * 100f).ToString("F1") + " cm).");
        }

        static GameObject Mueble(string nombre, Transform parent, GameObject edificio, Vector3 local, float yawLocal, bool caja)
        {
            return Dentro(Tripo(nombre), parent, edificio, local, yawLocal, caja);
        }

        /// <summary>
        /// Un mueble de Josemi que se abre con la E: la versión cerrada y la abierta (Tripo/&lt;nombre&gt;), una a la vista y la
        /// otra escondida, bajo un objeto con el componente Abrible y la caja de colisión del mueble cerrado. «local» es el
        /// centro de la base del mueble cerrado; el frente de estos modelos mira a +z con giro 0. La versión abierta se
        /// alinea por detrás con la cerrada (las puertas salen hacia delante). Si falta la abierta, se pone solo la
        /// cerrada, sin Abrible; si falta la cerrada, nada.
        /// </summary>
        static GameObject SeAbre(string cerrado, string abierto, Transform parent, GameObject edificio, Vector3 local, float yawLocal,
            string nombre, string rotAbrir, string rotCerrar)
        {
            if (!Hay(Tripo(cerrado))) { Debug.LogWarning("[Bosque] Falta el modelo " + Tripo(cerrado)); return null; }
            var raiz = new GameObject(nombre);
            raiz.transform.SetParent(parent, false);
            raiz.transform.SetPositionAndRotation(edificio.transform.TransformPoint(local), Quaternion.Euler(0f, edificio.transform.eulerAngles.y + yawLocal, 0f));
            var c = Dentro(Tripo(cerrado), raiz.transform, edificio, local, yawLocal, false);
            c.name = "Cerrado";
            Bounds bc = LimitesEn(raiz.transform, c);
            var caja = raiz.AddComponent<BoxCollider>();
            caja.center = bc.center; caja.size = bc.size;
            if (!Hay(Tripo(abierto))) return raiz;
            var a = Dentro(Tripo(abierto), raiz.transform, edificio, local, yawLocal, false);
            a.name = "Abierto";
            Bounds ba = LimitesEn(raiz.transform, a);
            a.transform.localPosition += new Vector3(bc.center.x - ba.center.x, bc.min.y - ba.min.y, bc.min.z - ba.min.z);
            a.SetActive(false);
            var ab = raiz.AddComponent<Abrible>();
            ab.rotulo = rotAbrir; ab.rotuloCerrar = rotCerrar; ab.cerrado = c; ab.abierto = a;
            return raiz;
        }

        /// <summary>Algo guardado dentro de un mueble que se abre: solo se ve con el mueble abierto. «local» es su base, en la casa.</summary>
        static void Guardado(GameObject mueble, string path, GameObject edificio, Vector3 local, float yawLocal, float escala = 1f)
        {
            var abierto = mueble != null ? mueble.transform.Find("Abierto") : null;
            if (abierto == null || !Hay(path)) return;
            var go = Dentro(path, abierto, edificio, local, yawLocal, false);
            go.transform.localScale *= escala;
            go.transform.position += Vector3.up * (edificio.transform.TransformPoint(local).y - Limites(go).min.y);
        }

        /// <summary>
        /// Un mueble del pack PSX que se abre con la E. El pack trae las puertas como mallas hijas con el origen en la
        /// bisagra: se ponen dos copias, una cerrada y otra con las puertas giradas hacia el frente, y Abrible enseña una
        /// u otra. La caja de colisión es la del mueble cerrado. «sitio» es el centro (x, z) en la casa.
        /// </summary>
        static GameObject SeAbrePsx(string modelo, Transform parent, GameObject edificio, Vector2 sitio, float yawLocal, float alto,
            string nombre, string rotAbrir, string rotCerrar)
        {
            if (!Hay(Psx(modelo))) { Debug.LogWarning("[Bosque] Falta el modelo " + Psx(modelo)); return null; }
            var raiz = new GameObject(nombre);
            raiz.transform.SetParent(parent, false);
            raiz.transform.SetPositionAndRotation(edificio.transform.TransformPoint(new Vector3(sitio.x, SueloCasa, sitio.y)),
                Quaternion.Euler(0f, edificio.transform.eulerAngles.y + yawLocal, 0f));
            var c = Pieza(Psx(modelo), raiz.transform, edificio, sitio, yawLocal, alto, "Cerrado");
            var a = Pieza(Psx(modelo), raiz.transform, edificio, sitio, yawLocal, alto, "Abierto");
            foreach (var col in raiz.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(col);
            Bounds bc = LimitesEn(raiz.transform, c);
            var caja = raiz.AddComponent<BoxCollider>();
            caja.center = bc.center; caja.size = bc.size;
            foreach (var mf in a.GetComponentsInChildren<MeshFilter>())
            {
                var t = mf.transform;
                if (mf.sharedMesh == null || t.parent == null || t.parent.GetComponent<MeshFilter>() == null) continue;
                Vector3 v = t.TransformPoint(mf.sharedMesh.bounds.center) - t.position;   // de la bisagra al centro de la hoja
                v.y = 0f;
                if (v.sqrMagnitude < 0.0001f) continue;
                t.RotateAround(t.position, Vector3.up, Vector3.Cross(v, raiz.transform.forward).y > 0f ? 105f : -105f);
            }
            a.SetActive(false);
            var ab = raiz.AddComponent<Abrible>();
            ab.rotulo = rotAbrir; ab.rotuloCerrar = rotCerrar; ab.cerrado = c; ab.abierto = a;
            return raiz;
        }

        /// <summary>
        /// Una puerta interior del pack PSX (marco y hoja) en un hueco del tabique x = «x», centrada en «zCentro», estirada a
        /// «ancho» × «alto». Va abierta: la hoja, girada hacia dentro del cuarto (x menores) y con la bisagra del lado de
        /// «zTabique», para que quede arrimada al tabique que separa baño y dormitorio. Solo la hoja lleva colisión.
        /// </summary>
        static void PuertaInterior(Transform parent, GameObject casa, float x, float zCentro, float ancho, float alto, float zTabique, string nombre)
        {
            string path = Psx("doorWood2");
            if (!Hay(path)) { Debug.LogWarning("[Bosque] Falta el modelo " + path); return; }
            GameObject mejor = null; float nota = float.MaxValue;
            foreach (float yaw in new[] { 90f, 270f })
                foreach (float giro in new[] { -100f, 100f })
                {
                    var go = Dentro(path, parent, casa, new Vector3(x, SueloCasa, zCentro), yaw, false);
                    Bounds b = LimitesEn(go.transform, go);
                    float kx = ancho / b.size.x;
                    go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(kx, alto / b.size.y, kx));
                    Bounds w = Limites(go);
                    Vector3 quiero = casa.transform.TransformPoint(new Vector3(x, SueloCasa, zCentro));
                    go.transform.position += new Vector3(quiero.x - w.center.x, quiero.y - w.min.y, quiero.z - w.center.z);
                    Transform hoja = null;
                    foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                        if (mf.sharedMesh != null && mf.transform.parent != null && mf.transform.parent.GetComponent<MeshFilter>() != null) { hoja = mf.transform; break; }
                    float n = float.MaxValue;
                    if (hoja != null)
                    {
                        hoja.RotateAround(hoja.position, Vector3.up, giro);
                        Vector3 centro = casa.transform.InverseTransformPoint(hoja.TransformPoint(hoja.GetComponent<MeshFilter>().sharedMesh.bounds.center));
                        n = centro.x < x - 0.2f ? Mathf.Abs(centro.z - zTabique) : 1000f + centro.x;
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
        }

        /// <summary>La alfombra del pack PSX (un plano de 2,2 × 2,4 m): al 75 % y un centímetro por encima del suelo, sin colisión.</summary>
        static void Alfombra(Transform parent, GameObject casa, Vector2 sitio)
        {
            if (!Hay(Psx("carpet2"))) { Debug.LogWarning("[Bosque] Falta el modelo " + Psx("carpet2")); return; }
            var go = Dentro(Psx("carpet2"), parent, casa, new Vector3(sitio.x, SueloCasa, sitio.y), 90f, false);
            go.transform.localScale *= 0.75f;
            Bounds b = Limites(go);
            Vector3 quiero = casa.transform.TransformPoint(new Vector3(sitio.x, SueloCasa + 0.01f, sitio.y));
            go.transform.position += new Vector3(quiero.x - b.center.x, quiero.y - b.min.y, quiero.z - b.center.z);
            go.name = "Alfombra";
        }

        /// <summary>Caja que ocupa un objeto en las coordenadas locales de otro.</summary>
        static Bounds LimitesEn(Transform marco, GameObject go)
        {
            bool hay = false; var b = new Bounds();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    p = marco.InverseTransformPoint(mf.transform.TransformPoint(p));
                    if (!hay) { b = new Bounds(p, Vector3.zero); hay = true; } else b.Encapsulate(p);
                }
            }
            return b;
        }

        /// <summary>Giro local con el que un mueble cuyo frente mira a +z (Poly Haven, glTF) queda mirando de «sitio» a «mira» (x, z locales).</summary>
        static float Hacia(Vector2 sitio, Vector2 mira)
        {
            Vector2 d = mira - sitio;
            return Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// Un mueble apoyado en el suelo de la casa, con su centro en (x, z) locales. Si «alto» es mayor que cero se escala
        /// para que mida eso de alto (los modelos de Josemi sin preparar vienen a 1 m). Lleva una caja de colisión por malla.
        /// Sin el modelo no se pone nada.
        /// </summary>
        static GameObject Pieza(string path, Transform parent, GameObject edificio, Vector2 sitio, float yawLocal, float alto, string nombre)
        {
            if (!Hay(path)) { Debug.LogWarning("[Bosque] Falta el modelo " + path); return null; }
            var go = Dentro(path, parent, edificio, new Vector3(sitio.x, SueloCasa, sitio.y), yawLocal, false);
            if (alto > 0f)
            {
                float h = Limites(go).size.y;
                if (h > 0.001f) go.transform.localScale *= alto / h;
            }
            var b = Limites(go);
            Vector3 quiero = edificio.transform.TransformPoint(new Vector3(sitio.x, SueloCasa, sitio.y));
            go.transform.position += new Vector3(quiero.x - b.center.x, quiero.y - b.min.y, quiero.z - b.center.z);
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null) mf.gameObject.AddComponent<BoxCollider>();
            go.name = nombre;
            return go;
        }

        /// <summary>
        /// Los tabiques del cuartel (remodelación del 5/12/2026): uno de lado a lado en x = -6,9, con el hueco de la puerta
        /// del baño (z de -1,72 a -0,88) y el de la del dormitorio (z de 0,35 a 1,15), y otro de ahí a la pared del fondo en
        /// z = -0,3, que separa el baño del dormitorio. Son de los mismos troncos que la cabaña (material Wood_03 del pack,
        /// copiado para darle la repetición en metros; la textura no se toca). Suben hasta el tejado.
        /// Las puertas interiores (PuertaInterior) son del pack PSX y van abiertas.
        /// Dormitorio y baño no tienen ventana: cada uno lleva una luz que sigue a la bombilla de la casa (LuzSigue).
        /// </summary>
        static void Tabiques(GameObject casa, Light bombilla)
        {
            const string matPath = MatDir + "Tabique_Troncos.mat";
            var origen = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "Wood_03.mat");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = origen != null ? new Material(origen) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, matPath);
            }
            if (origen != null) mat.CopyPropertiesFromMaterial(origen);
            mat.SetTextureScale("_BaseMap", new Vector2(0.7f, 0.7f));   // la textura trae siete troncos: 1,4 m de alto
            EditorUtility.SetDirty(mat);

            ArquiKit.EnsureFolders();
            var g = Group(casa.transform, "Tabiques");
            const float xT = -6.9f, zT = -0.3f, grosor = 0.14f, alto = 2.6f, fondo = -3.51f - FondoCuartel;
            // De lado a lado (el muro mide a lo largo desde z = -2,4): puerta del baño y puerta del dormitorio.
            ArquiKit.Muro(g, "Tabique", new Vector3(xT, 0f, -2.4f), new Vector3(xT, 0f, 2.4f), grosor, SueloCasa, alto, mat, true,
                new ArquiKit.Hueco(1.10f, 0.95f, SueloCasa, 2.05f), new ArquiKit.Hueco(3.15f, 0.95f, SueloCasa, 2.05f));
            // El hastial, hasta la cumbrera.
            var hastial = new GameObject("Tabique_hastial");
            hastial.transform.SetParent(g, false);
            hastial.transform.localPosition = new Vector3(xT, alto, 0f);
            hastial.AddComponent<MeshFilter>().sharedMesh = ArquiKit.GableMesh(4.8f, 1.0f, grosor);
            hastial.AddComponent<MeshRenderer>().sharedMaterial = mat;
            hastial.isStatic = true;
            // Entre baño y dormitorio, hasta el faldón del tejado.
            ArquiKit.Muro(g, "Tabique del bano", new Vector3(fondo, 0f, zT), new Vector3(xT - grosor / 2f, 0f, zT), 0.12f, SueloCasa, 3.3f, mat, true);

            foreach (var (nombre, local, fuerza, alcance) in new[]
            {
                ("Luz dormitorio", new Vector3(-8.7f, 2.25f, 1.0f), 0.6f, 6f),
                ("Luz bano", new Vector3(-8.7f, 2.25f, -1.35f), 0.5f, 5f),
            })
            {
                var l = Luz(nombre, casa.transform, casa.transform.TransformPoint(local), new Color(1f, 0.70f, 0.40f), bombilla.intensity * fuerza, alcance, true);
                l.enabled = false;
                var sigue = l.gameObject.AddComponent<LuzSigue>();
                sigue.maestra = bombilla; sigue.proporcion = fuerza;
            }
        }

        static void Quitar(GameObject edificio, string pieza)
        {
            var t = edificio.transform.Find(pieza);
            if (t != null) Object.DestroyImmediate(t.gameObject); else Debug.LogWarning("[Bosque] No encuentro la pieza " + pieza);
        }

        /// <summary>Tumba sobre su cara un objeto que el pack trae de canto, sin despegarlo de donde apoya.</summary>
        static void Tumbar(GameObject go)
        {
            if (go == null) return;
            var b = Limites(go); float apoyo = b.min.y;
            go.transform.RotateAround(b.center, go.transform.right, 90f);
            go.transform.position += Vector3.up * (apoyo - Limites(go).min.y);
        }

        /// <summary>Gira sobre sí misma una pieza que el pack trae ya colocada y lleva su centro a otro punto del edificio (x, z locales).</summary>
        static void Recolocar(GameObject edificio, string pieza, float yaw, Vector2 centro)
        {
            var t = edificio.transform.Find(pieza);
            var r = t != null ? t.GetComponent<Renderer>() : null;
            if (r == null) { Debug.LogWarning("[Bosque] No encuentro la pieza " + pieza); return; }
            t.RotateAround(r.bounds.center, Vector3.up, yaw);
            Vector3 c = r.bounds.center, destino = edificio.transform.TransformPoint(new Vector3(centro.x, 0f, centro.y));
            t.position += new Vector3(destino.x - c.x, 0f, destino.z - c.z);
        }

        const string CorregidosDir = KitDir + "Corregidos";
        static readonly Dictionary<Mesh, Mesh> derechos = new Dictionary<Mesh, Mesh>();

        /// <summary>
        /// Varias piezas del pack vienen espejadas, con las caras hacia dentro (la caja de herramientas se ve como una
        /// chapa, la linterna hueca, algunos marcos de ventana oscuros). Se detectan por el volumen con signo de la malla
        /// y se sustituyen por una copia con caras y normales del derecho, guardada en Corregidos/.
        /// </summary>
        static void CarasDelDerecho(GameObject go)
        {
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                var src = mf.sharedMesh;
                if (src == null) continue;
                if (!derechos.TryGetValue(src, out var ok))
                {
                    ok = null;
                    string origen = AssetDatabase.GetAssetPath(src);
                    float vol = origen.StartsWith(EdifDir) ? VolumenRelativo(src) : 0f;
                    if (vol < -0.05f)
                    {
                        EnsureFolder(CorregidosDir);
                        ok = UnityEngine.Object.Instantiate(src);
                        ok.name = src.name + "_derecho";
                        if (vol < -0.3f)
                        {
                            // Del revés entera: se da la vuelta a todas las caras.
                            for (int s = 0; s < ok.subMeshCount; s++)
                            {
                                var tr = ok.GetTriangles(s);
                                for (int i = 0; i < tr.Length; i += 3) { int x = tr[i]; tr[i] = tr[i + 1]; tr[i + 1] = x; }
                                ok.SetTriangles(tr, s);
                            }
                            ok.normals = ok.normals.Select(n => -n).ToArray();
                        }
                        else
                        {
                            // Mezclada (marcos de ventana: unas caras bien y otras no): se le dan las dos caras, cada una con su normal.
                            int n0 = src.vertexCount;
                            var rend = mf.GetComponent<Renderer>();
                            var mats = rend != null ? rend.sharedMaterials : new Material[0];
                            ok.SetVertices(src.vertices.Concat(src.vertices).ToArray());
                            ok.SetNormals(src.normals.Concat(src.normals.Select(n => -n)).ToArray());
                            if (src.uv.Length == n0) ok.SetUVs(0, src.uv.Concat(src.uv).ToArray());
                            ok.subMeshCount = src.subMeshCount;
                            for (int s = 0; s < src.subMeshCount; s++)
                            {
                                var tr = src.GetTriangles(s);
                                bool cristal = s < mats.Length && mats[s] != null && mats[s].name.StartsWith("Glass"); // el cristal ya se dibuja por las dos caras
                                var todo = new List<int>(tr);
                                if (!cristal) for (int i = 0; i < tr.Length; i += 3) { todo.Add(tr[i + 1] + n0); todo.Add(tr[i] + n0); todo.Add(tr[i + 2] + n0); }
                                ok.SetTriangles(todo, s);
                            }
                            ok.RecalculateBounds();
                        }
                        AssetDatabase.CreateAsset(ok, AssetDatabase.GenerateUniqueAssetPath(
                            CorregidosDir + "/" + System.IO.Path.GetFileNameWithoutExtension(origen) + "_" + src.name.Replace('.', '_') + ".asset"));
                    }
                    derechos[src] = ok;
                }
                if (ok != null) mf.sharedMesh = ok;
            }
        }

        static readonly Dictionary<Mesh, Mesh> dosCaras = new Dictionary<Mesh, Mesh>();

        /// <summary>
        /// Da las dos caras a las piezas de un edificio cuya malla está abierta (tiene aristas que solo usa un triángulo: una
        /// lámina, no un sólido). Son las paredes que, vistas desde dentro, no se dibujan y dejan ver lo de fuera. Las mallas
        /// cerradas no se tocan, ni el cristal (ya se dibuja por las dos caras). La copia se guarda en Corregidos.
        /// </summary>
        static void DosCarasSiAbiertas(GameObject edificio)
        {
            int cambiadas = 0;
            foreach (var mf in edificio.GetComponentsInChildren<MeshFilter>())
            {
                var src = mf.sharedMesh;
                if (src == null || mf.name.StartsWith("Door")) continue;
                if (!dosCaras.TryGetValue(src, out var ok))
                {
                    ok = null;
                    if (AristasSueltas(src) > 0)
                    {
                        var rend = mf.GetComponent<Renderer>();
                        var mats = rend != null ? rend.sharedMaterials : new Material[0];
                        int n0 = src.vertexCount;
                        EnsureFolder(CorregidosDir);
                        ok = UnityEngine.Object.Instantiate(src);
                        ok.name = src.name + "_doscaras";
                        ok.SetVertices(src.vertices.Concat(src.vertices).ToArray());
                        ok.SetNormals(src.normals.Concat(src.normals.Select(n => -n)).ToArray());
                        if (src.uv.Length == n0) ok.SetUVs(0, src.uv.Concat(src.uv).ToArray());
                        if (src.tangents.Length == n0) ok.tangents = src.tangents.Concat(src.tangents.Select(t => new Vector4(-t.x, -t.y, -t.z, t.w))).ToArray();
                        ok.subMeshCount = src.subMeshCount;
                        for (int s = 0; s < src.subMeshCount; s++)
                        {
                            var tr = src.GetTriangles(s);
                            bool cristal = s < mats.Length && mats[s] != null && mats[s].name.StartsWith("Glass");
                            var todo = new List<int>(tr);
                            if (!cristal) for (int i = 0; i < tr.Length; i += 3) { todo.Add(tr[i + 1] + n0); todo.Add(tr[i] + n0); todo.Add(tr[i + 2] + n0); }
                            ok.SetTriangles(todo, s);
                        }
                        ok.RecalculateBounds();
                        string origen = AssetDatabase.GetAssetPath(src);
                        AssetDatabase.CreateAsset(ok, AssetDatabase.GenerateUniqueAssetPath(
                            CorregidosDir + "/" + System.IO.Path.GetFileNameWithoutExtension(origen) + "_" + src.name.Replace('.', '_') + "_doscaras.asset"));
                    }
                    dosCaras[src] = ok;
                }
                if (ok != null) { mf.sharedMesh = ok; cambiadas++; }
            }
            Debug.Log("[Bosque] " + edificio.name + ": " + cambiadas + " piezas abiertas con las dos caras.");
        }

        /// <summary>Aristas que solo usa un triángulo (soldando vértices que coinciden en posición).</summary>
        static int AristasSueltas(Mesh m)
        {
            var vs = m.vertices;
            var id = new Dictionary<Vector3Int, int>();
            var soldado = new int[vs.Length];
            for (int i = 0; i < vs.Length; i++)
            {
                var k = new Vector3Int(Mathf.RoundToInt(vs[i].x * 1000f), Mathf.RoundToInt(vs[i].y * 1000f), Mathf.RoundToInt(vs[i].z * 1000f));
                if (!id.TryGetValue(k, out int v)) { v = id.Count; id[k] = v; }
                soldado[i] = v;
            }
            var usos = new Dictionary<long, int>();
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var tr = m.GetTriangles(s);
                for (int i = 0; i < tr.Length; i += 3)
                    for (int e = 0; e < 3; e++)
                    {
                        int a = soldado[tr[i + e]], b = soldado[tr[i + (e + 1) % 3]];
                        if (a == b) continue;
                        long clave = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                        usos[clave] = usos.TryGetValue(clave, out int u) ? u + 1 : 1;
                    }
            }
            int sueltas = 0;
            foreach (var veces in usos.Values) if (veces == 1) sueltas++;
            return sueltas;
        }

        /// <summary>Volumen con signo de la malla dividido por el de su caja: negativo si las caras miran hacia dentro.</summary>
        static float VolumenRelativo(Mesh m)
        {
            var vs = m.vertices; var c = m.bounds.center; double v = 0;
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var tr = m.GetTriangles(s);
                for (int i = 0; i < tr.Length; i += 3) v += Vector3.Dot(vs[tr[i]] - c, Vector3.Cross(vs[tr[i + 1]] - c, vs[tr[i + 2]] - c)) / 6.0;
            }
            var b = m.bounds.size; double caja = (double)b.x * b.y * b.z;
            return caja > 1e-9 ? (float)(v / caja) : 0f;
        }

        /// <summary>Coloca un modelo dentro de un edificio, en coordenadas locales de este (x hacia la puerta).</summary>
        static GameObject Dentro(string path, Transform parent, GameObject edificio, Vector3 local, float yawLocal, bool caja)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {   // sin el modelo no se pone otro: queda un punto vacío en su sitio (si es usable, Usable le da una caja de 0,3 m)
                Debug.LogWarning("[Bosque] Falta el modelo " + path);
                var falta = new GameObject("FALTA " + System.IO.Path.GetFileNameWithoutExtension(path));
                falta.transform.SetParent(parent, false);
                falta.transform.position = edificio.transform.TransformPoint(local);
                return falta;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = prefab.name;
            go.transform.SetPositionAndRotation(edificio.transform.TransformPoint(local),
                Quaternion.Euler(0f, edificio.transform.eulerAngles.y + yawLocal, 0f) * prefab.transform.rotation);
            CarasDelDerecho(go);
            if (caja)
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                    if (mf.sharedMesh != null) mf.gameObject.AddComponent<BoxCollider>();
            return go;
        }

        /// <summary>Apoya un modelo sobre lo que haya debajo del punto local dado (mesa, encimera, cómoda).</summary>
        static GameObject Encima(string path, Transform parent, GameObject edificio, Vector3 localDesde, float yawLocal, string nombre)
        {
            Vector3 desde = edificio.transform.TransformPoint(localDesde);
            RaycastHit hit;
            if (!Physics.Raycast(desde, Vector3.down, out hit, 3f)) { Debug.LogWarning("[Bosque] Nada debajo para apoyar " + path); return null; }
            var go = Dentro(path, parent, edificio, edificio.transform.InverseTransformPoint(hit.point), yawLocal, false);
            // El pivote puede no estar en la base: se baja o sube hasta que apoye.
            var b = Limites(go);
            go.transform.position += Vector3.up * (hit.point.y - b.min.y);
            if (nombre != null) go.name = nombre;
            return go;
        }

        /// <summary>Cambia la madera de la estructura por chapa y perfiles oxidados.</summary>
        static void Metal(GameObject edificio, params string[] piezas)
        {
            const string mp = "Assets/Models/Retro/Bosque/Materiales/Metal_Oxidado.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, mp); }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/Retro/PolyHaven/rusted_wheel_rim_02/textures/rusted_wheel_rim_02_diff_1k.jpg");
            if (tex == null) tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Retro/Materiales/Metal053B/Metal053B_1K-JPG_Color.jpg");
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", new Color(0.62f, 0.5f, 0.42f));
            m.SetFloat("_Smoothness", 0.08f); m.SetFloat("_Metallic", 0f);
            m.SetFloat("_SpecularHighlights", 0f); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.SetFloat("_EnvironmentReflections", 0f); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            EditorUtility.SetDirty(m);
            foreach (Transform t in edificio.transform)
            {
                if (!piezas.Contains(t.name)) continue;
                var r = t.GetComponent<Renderer>();
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = m;
                r.sharedMaterials = mats;
            }
        }

        static void Electrica(Light l) { l.enabled = false; lucesGenerador.Add(l); }

        /// <summary>Hace usable con la E un objeto ya colocado: le pone caja de colisión holgada y el componente.</summary>
        static T Usable<T>(GameObject go, string rotulo) where T : Interactuable
        {
            if (go == null) return null;
            if (go.GetComponentInChildren<Collider>() == null)
            {
                var c = go.AddComponent<BoxCollider>();
                if (go.GetComponentInChildren<MeshFilter>() != null)
                {
                    // La caja se mide en los ejes del propio objeto. Antes se tomaba la caja del mundo y se giraba su
                    // tamaño: con la casa girada (217°) salía una losa atravesada (la de la ventana del salón se metía
                    // 2 m en el cuarto y Daniel tropezaba con ella; comprobación en Unity del 9/12/2026).
                    Bounds bl = LimitesEn(go.transform, go);
                    c.center = bl.center;
                    c.size = new Vector3(Mathf.Max(0.22f, bl.size.x), Mathf.Max(0.22f, bl.size.y), Mathf.Max(0.22f, bl.size.z));
                }
                else
                {   // modelo ausente: un punto de 0,3 m (Limites)
                    var b = Limites(go);
                    c.center = go.transform.InverseTransformPoint(b.center);
                    Vector3 s = go.transform.InverseTransformVector(b.size);
                    c.size = new Vector3(Mathf.Max(0.22f, Mathf.Abs(s.x)), Mathf.Max(0.22f, Mathf.Abs(s.y)), Mathf.Max(0.22f, Mathf.Abs(s.z)));
                }
            }
            var u = go.AddComponent<T>();
            u.rotulo = rotulo;
            return u;
        }

        static void Nota(GameObject go, string rotulo, string titulo, string texto, bool pensamiento)
        {
            var e = Usable<Examinable>(go, rotulo);
            if (e == null) return;
            e.titulo = titulo; e.texto = texto; e.pensamiento = pensamiento;
        }

        static GameObject Figura(Transform parent, Vector2 xz, float yaw, string nombre)
        {
            const string mp = "Assets/Models/Retro/Bosque/Materiales/Silueta.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, mp); }
            m.SetColor("_BaseColor", new Color(0.018f, 0.022f, 0.02f));
            EditorUtility.SetDirty(m);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KitDir + "Figura/Silueta.fbx");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = nombre;
            go.transform.SetPositionAndRotation(Suelo(xz, 0.02f), Quaternion.Euler(0f, yaw, 0f) * prefab.transform.rotation);
            go.transform.localScale = prefab.transform.localScale * 1.09f; // un poco más alto de lo normal
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; }
            taken.Add(new Vector3(xz.x, xz.y, 5f));
            return go;
        }

        static Camera Camara(Transform parent, string nombre, Vector3 pos, Vector3 mira)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(mira - pos));
            var c = go.AddComponent<Camera>();
            c.fieldOfView = 62f; c.nearClipPlane = 0.2f; c.farClipPlane = 80f;
            c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = RenderSettings.fogColor;
            c.enabled = false;
            return c;
        }

        static Vector2 En(Vector2 centro, Vector3 frente, Vector3 lado, float adelante, float derecha)
        {
            Vector3 p = frente * adelante + lado * derecha;
            return centro + new Vector2(p.x, p.z);
        }

        static float Yaw(Vector3 dir) => Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;

        static GameObject Edificio(string modelo, string nombre, Transform parent, Vector2 xz, float alzar)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EdifDir + modelo + ".fbx");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = nombre;
            go.transform.position = Suelo(xz, 0f) + Vector3.up * alzar;
            CarasDelDerecho(go);
            return go;
        }

        /// <summary>Estructura con MeshCollider (se puede entrar y subir), muebles con caja, objetos pequeños sin nada.</summary>
        static void Colisiones(GameObject edificio)
        {
            foreach (var mf in edificio.GetComponentsInChildren<MeshFilter>())
            {
                var r = mf.GetComponent<Renderer>();
                if (mf.sharedMesh == null || r == null || mf.name.StartsWith("Door")) continue;
                var mats = r.sharedMaterials.Where(m => m != null).Select(m => m.name).ToArray();
                bool estructura = !mf.name.StartsWith("shelve") && mats.Any(m => m.StartsWith("Wood") || m.StartsWith("Rooftile") || m.StartsWith("Glass"));
                var size = r.bounds.size;
                if (estructura) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                else if (Mathf.Max(size.x, size.y, size.z) > 0.55f) mf.gameObject.AddComponent<BoxCollider>();
                mf.gameObject.isStatic = true;
            }
        }

        /// <summary>
        /// Cuelga la hoja de una bisagra vertical en su canto y le pone el giro con la E.
        /// No depende de cómo vengan los ejes de la malla: la hoja se mide en el mundo (las piezas de la cabaña ampliada
        /// llegan giradas 90 grados y, dando por hecho que su Y era la vertical, la bisagra salía en el dintel y la puerta
        /// se levantaba como un portón). La bisagra queda derecha, mirando hacia fuera, a ras del borde inferior de la hoja y
        /// en la esquina de la cara hacia la que abre, para que al girar no se meta en la jamba. El canto de la bisagra es
        /// el mínimo del eje del ancho en local de la hoja: el mismo de siempre, del que salen las referencias de Fred.
        /// </summary>
        static void Puerta(GameObject edificio, Transform hoja, float angulo, bool mediaVuelta = false)
        {
            // Josemi, 3/12/2026: las hojas de la cabaña y de la torre venían colocadas del revés (la cara y el pomo de
            // fuera, mirando hacia dentro). Se les da media vuelta sobre la vertical, en su sitio, antes de medirlas: la
            // bisagra sale así en el canto contrario al pomo y las referencias de Fred, que se toman de la puerta, siguen.
            if (mediaVuelta)
            {
                var rd = hoja.GetComponent<Renderer>();
                Vector3 eje = rd != null ? rd.bounds.center : hoja.position;
                hoja.RotateAround(eje, Vector3.up, 180f);
                Physics.SyncTransforms();
            }
            var mf = hoja.GetComponent<MeshFilter>();
            var b = mf.sharedMesh.bounds; // en local de la hoja
            // Los tres ejes locales con su tamaño en el mundo: el más vertical es el alto; de los otros dos, el mayor
            // es el ancho y el menor el grosor.
            var dir = new Vector3[3]; var tam = new float[3];
            int iAlto = 0; float masVertical = -1f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 eje = i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;
                Vector3 v = hoja.TransformVector(eje * b.size[i]);
                tam[i] = v.magnitude; dir[i] = v.normalized;
                float vert = Mathf.Abs(Vector3.Dot(dir[i], Vector3.up));
                if (vert > masVertical) { masVertical = vert; iAlto = i; }
            }
            int i1 = (iAlto + 1) % 3, i2 = (iAlto + 2) % 3;
            int iAncho = tam[i1] >= tam[i2] ? i1 : i2, iGrosor = iAncho == i1 ? i2 : i1;
            Vector3 centro = hoja.TransformPoint(b.center);
            Vector3 dAncho = Vector3.ProjectOnPlane(dir[iAncho], Vector3.up).normalized;      // hacia el máximo local del ancho
            Vector3 dGrosor = Vector3.ProjectOnPlane(dir[iGrosor], Vector3.up).normalized;
            // Hacia fuera: el lado del grosor que se aleja del centro del edificio.
            Vector3 desdeCentro = Vector3.ProjectOnPlane(centro - Limites(edificio).center, Vector3.up);
            Vector3 fuera = Vector3.Dot(dGrosor, desdeCentro) >= 0f ? dGrosor : -dGrosor;

            Vector3 pie = centro - dAncho * (tam[iAncho] * 0.5f) + fuera * (tam[iGrosor] * 0.5f);
            pie.y = centro.y - tam[iAlto] * 0.5f;
            var bisagra = new GameObject("Bisagra " + hoja.name).transform;
            bisagra.SetParent(hoja.parent, false);
            bisagra.SetPositionAndRotation(pie, Quaternion.LookRotation(fuera, Vector3.up));
            hoja.SetParent(bisagra, true);
            hoja.gameObject.isStatic = false;
            hoja.gameObject.AddComponent<BoxCollider>();
            var rb = bisagra.gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true; rb.useGravity = false;
            // Abre hacia fuera: el sentido de giro (alrededor de la vertical) que saca el canto libre.
            Vector3 libre = dAncho * tam[iAncho];
            float mas = Vector3.Dot(Quaternion.AngleAxis(angulo, Vector3.up) * libre, fuera);
            float menos = Vector3.Dot(Quaternion.AngleAxis(-angulo, Vector3.up) * libre, fuera);
            bisagra.gameObject.AddComponent<PuertaAbatible>().anguloAbierta = mas >= menos ? angulo : -angulo;
            Debug.Log("[Bosque] Puerta «" + hoja.name + "» de " + edificio.name + ": hoja de " + tam[iAncho].ToString("0.00") + " x " + tam[iAlto].ToString("0.00")
                      + " x " + tam[iGrosor].ToString("0.000") + " m, bisagra en " + pie.ToString("0.00") + ", abre " + (mas >= menos ? angulo : -angulo).ToString("0") + " grados hacia fuera.");
        }

        static GameObject Prop(string path, Transform parent, Vector2 xz, float yaw, float scale, bool caja, float radio)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogWarning("[Bosque] Falta el modelo " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = prefab.name;
            go.transform.SetPositionAndRotation(Suelo(xz, 0.03f), Quaternion.Euler(0f, yaw, 0f) * go.transform.rotation);
            go.transform.localScale = go.transform.localScale * scale;
            CarasDelDerecho(go);
            if (caja)
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                    if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null) mf.gameObject.AddComponent<BoxCollider>();
            taken.Add(new Vector3(xz.x, xz.y, radio * 2f));
            despejado.Add(new Vector3(xz.x, xz.y, radio + 0.35f));
            return go;
        }

        static Light Luz(string nombre, Transform parent, Vector3 pos, Color color, float intensidad, float alcance, bool sombras)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = color; l.intensity = intensidad; l.range = alcance;
            l.shadows = sombras ? LightShadows.Soft : LightShadows.None;
            return l;
        }
    }
}
