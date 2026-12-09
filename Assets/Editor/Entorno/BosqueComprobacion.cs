using System.Collections.Generic;
using System.Linq;
using System.Text;
using TheFog.Entorno;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheFog.EditorTools.Entorno
{
    /// <summary>
    /// Lista «OK / FALTA» de lo que necesita la primera versión jugable (el prólogo del bosque): objetos de la escena
    /// abierta con su componente, luces del generador en su orden, recursos de sonido e interfaz, el hueco del vídeo
    /// y qué modelos opcionales de Josemi existen ya. No cambia nada: solo escribe en la consola.
    /// Se ejecuta sola al acabar «2. Construir escena del bosque».
    /// </summary>
    public static class BosqueComprobacion
    {
        const string TripoDir = "Assets/Models/Retro/Tripo/";
        const string VideoPath = "Assets/StreamingAssets/Video/noticia_valdara.mp4";

        static readonly string[] OrdenLuces =
        {
            // Hilo sendero, 9/12/2026: sin postes. El sendero no tiene luces; se recorre con la linterna.
            "Luz generador", "Luz interior", "Luz porche", "Luz pie de torre", "Luz cabina",
        };

        // Modelos que Josemi todavía puede no haber hecho: nombre de carpeta y para qué sirve.
        static readonly string[][] Opcionales =
        {
            new[] { "televisor_80", "la tele de la cabaña (mientras tanto: television_02 de Poly Haven)" },
            new[] { "emisora", "la emisora de la torre (mientras tanto: vintage_radio_transceiver de Poly Haven)" },
            new[] { "diario", "el diario, sobre el escritorio (sin él, tecla J)" },
            new[] { "walkie", "el walkie, sobre el escritorio (sin él, tecla T)" },
            new[] { "mapa", "el mapa, en la pared junto a la puerta (sin él, tecla M)" },
            new[] { "interruptor", "el interruptor de la luz, junto a la puerta" },
            new[] { "cuadro_electrico", "el cuadro eléctrico, en la fachada del generador" },
            new[] { "bombilla", "la bombilla del techo de la cabaña" },
            new[] { "aplique", "el aplique del porche" },
        };

        static StringBuilder sb;
        static int faltan;

        /// <summary>El menú 3 para el modo sin ventana (-executeMethod), que arranca con una escena vacía: abre antes la del bosque.</summary>
        public static void ComprobarBosque()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Bosque.unity");
            Comprobar();
        }

        [MenuItem("THE FOG/Bosque/3. Comprobar primera versión")]
        public static void Comprobar()
        {
            sb = new StringBuilder();
            faltan = 0;
            var escena = EditorSceneManager.GetActiveScene();
            sb.AppendLine("[Bosque] COMPROBACIÓN DE LA PRIMERA VERSIÓN — escena abierta: " + (string.IsNullOrEmpty(escena.path) ? "(sin guardar)" : escena.path));
            if (escena.path != "Assets/Scenes/Bosque.unity")
                sb.AppendLine("  AVISO  La escena abierta no es Assets/Scenes/Bosque.unity: lo de «escena» se refiere a la que está abierta.");

            // ---------------- Escena
            sb.AppendLine("ESCENA");
            var todos = Resources.FindObjectsOfTypeAll<Transform>().Where(t => t != null && t.gameObject.scene.IsValid()).ToArray();
            Objeto(todos, "CASA DE DANIEL");
            Objeto(todos, "TORRE DE DANIEL");
            ConAccionable(todos, "Televisor", "tele");
            ConAccionable(todos, "Cama", "cama");
            ConAccionable(todos, "Ventana", "ventana");
            ConRecogible(todos, "Linterna", "linterna");
            ConRecogible(todos, "Garrafa de combustible", "garrafa");
            Con<RadioBosque>(todos, "Radio de casa");
            Con<RadioBosque>(todos, "Emisora de la torre");
            // El sendero de la torre (hilo sendero, 9/12/2026): sin postes ni luces, cerrado de árboles y con su cercado.
            var sendero = Buscar(todos, "Sendero de la torre");
            Linea(sendero != null, "Sendero de la torre (árboles pegados al camino, cercado de piedra, bordes)", "no está (escena sin reconstruir: menú 2)");
            // Los únicos postes son los de la línea del Collado (muerta): ninguno en el sendero y ninguno con luz.
            var postes = todos.Where(t => (t.name.StartsWith("Poste ") && t.name.EndsWith(" de la linea"))
                                         || (t.name.StartsWith("poste_luz") && t.parent != null && t.parent.name == "Postes")).ToArray();   // lo segundo: los de una escena vieja
            int enElSendero = postes.Count(t => EntornoLayout.SegmentDistance(new Vector2(t.position.x, t.position.z), MundoBosque.SenderoTorre[0], MundoBosque.SenderoTorre[1]) < 5f
                                                || EntornoLayout.SegmentDistance(new Vector2(t.position.x, t.position.z), MundoBosque.SenderoTorre[1], MundoBosque.SenderoTorre[2]) < 5f
                                                || EntornoLayout.SegmentDistance(new Vector2(t.position.x, t.position.z), MundoBosque.SenderoTorre[2], MundoBosque.SenderoTorre[3]) < 5f);
            int conLuz = todos.Count(t => t.name.StartsWith("Luz poste")) + postes.Count(t => t.GetComponentInChildren<Light>(true) != null);
            Linea(enElSendero == 0, "Ningún poste en el sendero", "hay " + enElSendero + " a menos de 5 m del camino (escena sin reconstruir: menú 2)");
            Linea(conLuz == 0, "Ningún poste con luz", "quedan " + conLuz + " luces de poste (escena sin reconstruir: menú 2)");
            Opcional(postes.Length == MundoBosque.LineaDelCollado.Length, "Línea del Collado: " + postes.Length + " postes apagados, fuera del sendero",
                "hay " + postes.Length + " postes y deberían ser " + MundoBosque.LineaDelCollado.Length + " (falta el modelo poste_luz o la escena está sin reconstruir)");
            var cuatro = Buscar(todos, "Poste 4 de la linea");
            Opcional(cuatro != null && Vector2.Distance(new Vector2(cuatro.position.x, cuatro.position.z), MundoBosque.PosteCuatro) < 1f,
                "El poste cuatro está detrás de la torre, donde dice MundoBosque.PosteCuatro", "no está en su sitio: los bidones de voz_trato no tendrían dónde aparecer");
            if (sendero != null)
            {
                int arboles = sendero.GetComponentsInChildren<LODGroup>(true).Length;
                Linea(arboles >= 20, "El sendero tiene " + arboles + " árboles, troncos y matas propios", "solo tiene " + arboles + ": falta el kit de vegetación o el bosque ha ocupado el sitio");
                Opcional(todos.Any(t => t.name == "Muro de piedra"), "Cercado de piedra seca en el tramo del medio", "falta el modelo muro_piedra (Tripo)");
                Opcional(todos.Any(t => t.name == "Encina del recodo"), "Encina del primer recodo", "falta el modelo encina (Tripo)");
            }
            var torreT = Buscar(todos, "TORRE DE DANIEL");
            var casaT = Buscar(todos, "CASA DE DANIEL");
            if (torreT != null && casaT != null)
            {
                float lejos = Vector2.Distance(new Vector2(torreT.position.x, torreT.position.z), new Vector2(casaT.position.x, casaT.position.z));
                Linea(lejos < 80f, "La torre está a " + lejos.ToString("0") + " m del cuartel (antes, 111)", "sigue a " + lejos.ToString("0") + " m (escena sin reconstruir: menú 2)");
                Linea(Vector2.Distance(new Vector2(torreT.position.x, torreT.position.z), MundoBosque.Torre) < 1f, "La torre está donde dice MundoBosque.Torre",
                    "no coincide con MundoBosque.Torre: el juego mediría mal el pie de la torre");
            }
            var silueta = Buscar(todos, "Silueta del sendero");
            if (silueta != null)
            {
                Vector2 sxz = new Vector2(silueta.position.x, silueta.position.z);
                Linea(MundoBosque.DistanciaAClaro(sxz) > 3f && MundoBosque.DistanciaASendero(sxz) < 12f, "La silueta está en el tramo oscuro del sendero nuevo",
                    "está fuera del sendero o en un claro (escena sin reconstruir: menú 2)");
            }

            // El cuartel ampliado, las cámaras de la primera vigilancia y la llegada de Fred.
            var hut = todos.FirstOrDefault(t => t.name == "hut" && t.parent != null && t.parent.name == "CASA DE DANIEL");
            var mfHut = hut != null ? hut.GetComponent<MeshFilter>() : null;
            float largo = mfHut != null && mfHut.sharedMesh != null ? Mathf.Max(mfHut.sharedMesh.bounds.size.x, mfHut.sharedMesh.bounds.size.z) : 0f;
            // Hilo cabaña, 9/12/2026: la casa es la del guarda, de planta casi cuadrada (11,4 × 8,6 m con el porche; el
            // cuartel de antes medía 12,9 × 5,5). Se mide la estructura: de sus tres medidas, la segunda es el ancho.
            var medidas = mfHut != null && mfHut.sharedMesh != null
                ? new[] { mfHut.sharedMesh.bounds.size.x, mfHut.sharedMesh.bounds.size.y, mfHut.sharedMesh.bounds.size.z }.OrderByDescending(v => v).ToArray()
                : new[] { 0f, 0f, 0f };
            bool esGuarda = medidas[1] > 7f;
            Linea(esGuarda, "Casa del guarda (" + medidas[0].ToString("0.0") + " × " + medidas[1].ToString("0.0") + " m con el porche)",
                largo > 10f ? "es el cuartel alargado de antes: falta Edificios/Cabana_Guarda.fbx (tools/cabana_guarda.py) o reconstruir (menú 2)"
                            : "es la cabaña corta: falta Edificios/Cabana_Guarda.fbx (tools/cabana_guarda.py) o reconstruir (menú 2)");
            if (esGuarda && casaT != null) CasaDelGuarda(todos, casaT);
            Objeto(todos, "Mesa");
            ConAccionable(todos, "Interruptor", "interruptor");
            var mon = todos.Select(t => t.GetComponent<MonitorCamaras>()).FirstOrDefault(m => m != null);
            if (mon == null) Linea(false, "Puesto de cámaras (de donde se coge la tablet)", "no hay ninguno en la escena");
            else
            {
                int n = mon.camaras != null ? mon.camaras.Count(c => c != null) : 0;
                Linea(n >= 4 && mon.camValdara >= 0 && mon.camMina >= 0, "Tablet con 4 cámaras (camino de Valdara y pista de la mina señaladas)",
                    "tiene " + n + " cámaras, camValdara = " + mon.camValdara + ", camMina = " + mon.camMina + " (escena sin reconstruir: menú 2)");
                Linea(n == BosqueGuion.CamarasNombres.Length, "Un nombre por cámara en BosqueGuion.CamarasNombres",
                    "hay " + n + " cámaras y " + BosqueGuion.CamarasNombres.Length + " nombres: la tablet enseñaría los del constructor");
                Linea(mon.rotulo == BosqueGuion.RotTabletCoger, "El puesto ofrece «" + BosqueGuion.RotTabletCoger + "»" + (mon.seLleva ? " (con el modelo de la tablet)" : " (del monitor: falta el modelo de la tablet)"),
                    "el rótulo es «" + mon.rotulo + "» (escena sin reconstruir: menú 2)");
            }
            var fred = todos.Select(t => t.GetComponent<FredLlegada>()).FirstOrDefault(f => f != null);
            if (fred == null) Linea(false, "FRED (FredLlegada)", "no está en la escena (escena sin reconstruir: menú 2)");
            else
            {
                bool refs = fred.espera != null && fred.contacto != null && fred.enCamara != null && fred.camino != null && fred.camino.Length >= 2 && fred.camino.All(c => c != null);
                Linea(refs, "Fred con sus referencias: inicio del sendero, espera y contacto en la hoja", "le falta alguna referencia");
                Linea(fred.cuerpo != null, "Fred tiene cuerpo", "no tiene ningún modelo colgado");
                bool personaje = fred.cuerpo != null && fred.cuerpo.GetComponentInChildren<Animator>(true) != null;
                Opcional(personaje, "Personaje de Fred con Animator", "usa la silueta estática provisional: falta " + FredPersonaje.Carpeta + "/Fred.prefab");
                if (personaje)
                {
                    bool puno = fred.cuerpo.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(r => r.sharedMesh != null
                        && Enumerable.Range(0, r.sharedMesh.blendShapeCount).Any(i => r.sharedMesh.GetBlendShapeName(i).EndsWith("Puno", System.StringComparison.OrdinalIgnoreCase)));
                    Linea(puno, "Fred cierra el puño al llamar (forma «Puno» en su malla)",
                        "su malla no trae la forma «Puno» y llama con la mano abierta: tools/fred_puno.py, tools/fred_exportar.py y THE FOG → Fred → 1");
                }
                Linea(fred.salida != null && fred.salida.Length >= 2 && fred.salida.All(c => c != null) && fred.dentro != null,
                    "Fred sabe por dónde marcharse y dónde quedarse si Daniel le abre", "le faltan «salida» o «dentro» (escena sin reconstruir: menú 2)");
                if (refs)
                {
                    float brazo = Vector3.Distance(new Vector3(fred.espera.position.x, fred.contacto.position.y, fred.espera.position.z), fred.contacto.position);
                    Linea(brazo > 0.35f && brazo < 0.6f, "La hoja queda a un brazo de donde espera Fred (" + brazo.ToString("0.00") + " m)", "queda a " + brazo.ToString("0.00") + " m");
                    // La animación de llamar está hecha para un contacto y una hoja concretos, vistos desde Fred.
                    var inv = Quaternion.Inverse(fred.espera.rotation);
                    Vector3 c = inv * (fred.contacto.position - fred.espera.position);
                    Vector3 n = inv * -fred.contacto.forward;
                    float dc = Vector3.Distance(c, FredLlegada.ContactoPrevisto), dn = Vector3.Angle(n, FredLlegada.HojaPrevista);
                    Linea(dc < 0.02f && dn < 3f, "El contacto y la hoja están donde los espera la animación de llamar (a " + (dc * 100f).ToString("0.0") + " cm y " + dn.ToString("0.0") + " grados)",
                        "visto desde Fred, el contacto está en " + c.ToString("0.000") + " y la hoja mira a " + n.ToString("0.000") + ": hay que poner esos datos en tools/fred_animaciones.py (ACORDADO, HOJA_NORMAL) y en FredLlegada, y rehacer las animaciones");
                }
            }
            Objeto(todos, "Niebla de la pista");

            // Las puertas giran sobre una bisagra vertical, a ras del borde inferior de la hoja. (Hasta el 27/11 la del
            // cuartel tenía la bisagra en el dintel y se abría como un portón: ninguna comprobación lo veía.)
            foreach (var p in todos.Select(t => t.GetComponent<PuertaAbatible>()).Where(p => p != null))
            {
                float inclinada = Vector3.Angle(p.transform.up, Vector3.up);
                var hoja = p.GetComponentInChildren<Renderer>();
                float alBorde = hoja != null ? Mathf.Abs(p.transform.position.y - hoja.bounds.min.y) : 0f;
                string donde = p.transform.parent != null ? p.transform.parent.name : "?";
                Linea(inclinada < 1f && alBorde < 0.05f && Mathf.Abs(p.anguloAbierta) > 60f && Mathf.Abs(p.anguloAbierta) < 120f,
                    "Puerta de " + donde + ": bisagra vertical y a ras de suelo, abre " + p.anguloAbierta.ToString("0") + " grados",
                    "la bisagra de la puerta de " + donde + " está inclinada " + inclinada.ToString("0") + " grados y a " + alBorde.ToString("0.00")
                    + " m del borde inferior de la hoja: se abriría como un portón (escena sin reconstruir: menú 2)");
            }

            var casa = Buscar(todos, "CASA DE DANIEL");
            var garrafa = Buscar(todos, "Garrafa de combustible");
            if (casa != null && garrafa != null && MundoBosque.DentroDeCasa(casa, garrafa.position))
                Linea(false, "El bidón está fuera de la cabaña", "sigue dentro (escena sin reconstruir: menú 2)");

            var gens = todos.Select(t => t.GetComponent<GeneradorBosque>()).Where(g => g != null).ToArray();
            if (gens.Length == 0) Linea(false, "GeneradorBosque", "no hay ninguno en la escena");
            else
            {
                var gb = gens[0];
                var nombres = (gb.luces ?? new Light[0]).Select(l => l != null ? l.name : "(vacía)").ToArray();
                bool diez = nombres.Length == OrdenLuces.Length;
                Linea(diez, "GeneradorBosque en «" + gb.name + "» con " + OrdenLuces.Length + " luces", "tiene " + nombres.Length + " (escena sin reconstruir: menú 2)");
                if (diez)
                    Linea(nombres.SequenceEqual(OrdenLuces), "Orden de encendido: generador, interior, porche, pie de torre, cabina",
                        "el orden es: " + string.Join(", ", nombres));
                if (casa != null)
                {
                    float d = Vector2.Distance(new Vector2(gb.transform.position.x, gb.transform.position.z), new Vector2(casa.position.x, casa.position.z));
                    Linea(d < 12f, "El generador está junto a la cabaña", "está a " + d.ToString("0") + " m de ella (escena sin reconstruir: menú 2)");
                }
                if (gb.name.StartsWith("FALTA")) Linea(false, "Modelo del generador", "no se importó generador_daniel: queda un punto usable e invisible");
                if (gens.Length > 1) sb.AppendLine("  AVISO  Hay " + gens.Length + " GeneradorBosque en la escena; el juego usa el primero que encuentre.");
            }

            var daniel = Buscar(todos, "Daniel");
            Linea(daniel != null && daniel.GetComponent<BosqueJuego>() != null, "BosqueJuego en Daniel", daniel == null ? "no hay ningún objeto «Daniel»" : "Daniel no lleva BosqueJuego");

            var sinModelo = todos.Where(t => t.name.StartsWith("FALTA")).Select(t => t.name).Distinct().ToArray();
            Linea(sinModelo.Length == 0, "Ningún modelo ausente en la escena", "puntos vacíos: " + string.Join(", ", sinModelo));

            // ---------------- Recursos
            sb.AppendLine("RECURSOS (Assets/Resources/)");
            foreach (var r in new[] { "Audio/Sint/generador_bucle", "Audio/Sint/golpe_puerta", "Audio/Pasos/madera_1", "Audio/Ambiente/viento_bucle", "Audio/Musica/tension" })
                Linea(Resources.Load<AudioClip>(r) != null, r, "no se carga como AudioClip");
            foreach (var r in new[] { "UI/fog/panel", "UI/papel", "UI/walkie", "UI/mapa" })
                Linea(Resources.Load<TextAsset>(r) != null, r + ".bytes", "no se carga como TextAsset");
            foreach (var f in new[] { "BarlowCondensed-Medium", "BarlowCondensed-SemiBold", "SpecialElite-Regular", "VT323-Regular" })
                Linea(Resources.Load<Font>("Fuentes/" + f) != null, "Fuentes/" + f, "no se carga como Font");
            {
                var sh = Resources.Load<Shader>("Shaders/TabletCamara");
                Linea(sh != null && sh.isSupported && !ShaderUtil.ShaderHasError(sh), "Shaders/TabletCamara (aclara la imagen de las cámaras)",
                    sh == null ? "no se carga: la tablet enseñaría la imagen sin aclarar" : "tiene errores o no lo admite la tarjeta: la tablet enseñaría la imagen sin aclarar");
                var sc = Resources.Load<Shader>("Shaders/Contorno");
                Linea(sc != null && sc.isSupported && !ShaderUtil.ShaderHasError(sc), "Shaders/Contorno (contorno blanco del objeto que se mira)",
                    sc == null ? "no se carga: los objetos no llevarían contorno" : "tiene errores o no lo admite la tarjeta: los objetos no llevarían contorno");
            }

            // ---------------- Vídeo
            sb.AppendLine("VÍDEO DEL INFORMATIVO (opcional)");
            Linea(System.Type.GetType("UnityEngine.Video.VideoPlayer, UnityEngine.VideoModule") != null, "Módulo de vídeo de Unity",
                "no está activo (Packages/manifest.json debe llevar com.unity.modules.video); sin él se ven los rótulos");
            Opcional(System.IO.File.Exists(VideoPath), VideoPath, "no existe todavía: se verán los rótulos de la cadena con subtítulos");

            // ---------------- Modelos opcionales
            sb.AppendLine("MODELOS OPCIONALES DE JOSEMI (" + TripoDir + "<nombre>/<nombre>.gltf)");
            foreach (var m in Opcionales)
                Opcional(AssetDatabase.LoadAssetAtPath<GameObject>(TripoDir + m[0] + "/" + m[0] + ".gltf") != null, m[0], "sin hacer — " + m[1]);

            sb.AppendLine(faltan == 0 ? "RESULTADO: todo lo necesario está." : "RESULTADO: faltan " + faltan + " cosas (líneas FALTA).");
            if (faltan == 0) Debug.Log(sb.ToString()); else Debug.LogWarning(sb.ToString());
            sb = null;
        }

        /// <summary>
        /// La casa del guarda por dentro (hilo cabaña, 9/12/2026): que estén sus piezas, las luces de cada cuarto y los
        /// muebles, y que Daniel quepa en los sitios donde lo pone el juego y pueda andar de la puerta a la cama sin
        /// tropezar con un mueble. Los sitios y recorridos son los de MundoBosque.cs (PlantaCasa), los mismos de la prueba
        /// automática: si aquí sale un estorbo, la prueba se atascará en ese punto.
        /// </summary>
        static void CasaDelGuarda(Transform[] todos, Transform casa)
        {
            foreach (var pieza in new[] { "Tabiques", "Techo", "oven_003" })
                Linea(casa.Find(pieza) != null, "Casa del guarda: pieza «" + pieza + "»", "no está en el modelo (volver a generar Cabana_Guarda.fbx)");
            foreach (var luz in new[] { "Luz cocina", "Luz dormitorio", "Luz bano", "Luz pasillo" })
            {
                var t = casa.Find(luz);
                Linea(t != null && t.GetComponent<LuzSigue>() != null && t.GetComponent<LuzSigue>().maestra != null, luz + " (sigue a la bombilla del salón)", "no está o no sigue a ninguna");
            }
            foreach (var mueble in new[] { "Cocina", "Cocina de gas", "Comoda", "Estanteria de la despensa" })
                Linea(todos.Any(t => t.name == mueble && t.IsChildOf(casa)), mueble, "no está en la casa");
            var psx = new[] { "Sofa", "Mesa baja", "Escritorio", "Silla del escritorio", "Radiador", "Nevera", "Cama", "Mesilla", "Armario", "Libreria",
                              "Banera", "Retrete", "Lavabo", "Espejo", "Puerta del dormitorio", "Puerta del bano", "Puerta de la despensa" };
            var faltanPsx = psx.Where(m => !todos.Any(t => t.name == m && t.IsChildOf(casa))).ToArray();
            Opcional(faltanPsx.Length == 0, "Muebles del pack PSX (" + psx.Length + ")", "faltan " + string.Join(", ", faltanPsx) + " (el pack no va en el repositorio: Assets/Models/Retro/PSXInterior)");

            Physics.SyncTransforms();
            var sitios = new (string, Vector2)[]
            {
                ("donde despierta", new Vector2(PlantaCasa.Despertar.x, PlantaCasa.Despertar.z)), ("la entrada", PlantaCasa.Entrada), ("el paso al pasillo", PlantaCasa.Paso),
                ("ante la tele", PlantaCasa.AnteLaTele), ("ante el escritorio", PlantaCasa.AnteElEscritorio), ("ante la ventana", PlantaCasa.AnteLaVentana),
                ("ante el interruptor", PlantaCasa.AnteElInterruptor), ("ante la mesilla", PlantaCasa.AnteLaMesilla),
                ("ante la estufa (Fred)", new Vector2(PlantaCasa.AnteLaEstufa.x, PlantaCasa.AnteLaEstufa.z)), ("tras cruzar la puerta", new Vector2(1.05f, -0.3f)),
            };
            var ocupados = new List<string>();
            foreach (var (nombre, p) in sitios)
            {
                string estorbo = Estorbo(casa, p);
                if (estorbo != null) ocupados.Add(nombre + " (" + estorbo + ")");
            }
            Linea(ocupados.Count == 0, "Daniel cabe en los " + sitios.Length + " sitios de la casa donde lo pone el juego o la prueba", "ocupados: " + string.Join("; ", ocupados));

            var recorridos = new (string, Vector2[])[]
            {
                ("de la entrada al paso", new[] { PlantaCasa.Entrada, PlantaCasa.Paso }),
                ("del salón a la cama", PlantaCasa.DelSalonALaCama),
                ("de donde despierta al salón", new[] { new Vector2(PlantaCasa.Despertar.x, PlantaCasa.Despertar.z) }.Concat(PlantaCasa.DeLaCamaAlSalon).ToArray()),
                ("del paso a la tele, la ventana y el escritorio", new[] { PlantaCasa.Paso, PlantaCasa.AnteLaTele, PlantaCasa.AnteLaVentana, PlantaCasa.AnteLaTele, PlantaCasa.AnteElEscritorio }),
                ("del paso al interruptor", new[] { PlantaCasa.Paso, PlantaCasa.AnteElInterruptor }),
            };
            foreach (var (nombre, ruta) in recorridos)
            {
                string tropieza = null;
                for (int i = 0; i < ruta.Length - 1 && tropieza == null; i++)
                {
                    int pasos = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(ruta[i], ruta[i + 1]) / 0.2f));
                    for (int k = 0; k <= pasos && tropieza == null; k++)
                    {
                        Vector2 p = Vector2.Lerp(ruta[i], ruta[i + 1], k / (float)pasos);
                        string estorbo = Estorbo(casa, p);
                        if (estorbo != null) tropieza = estorbo + " en (" + p.x.ToString("0.00") + ", " + p.y.ToString("0.00") + ")";
                    }
                }
                Linea(tropieza == null, "Recorrido libre: " + nombre, "tropieza con " + tropieza + " (coordenadas locales de la casa)");
            }
        }

        /// <summary>Lo que estorba a Daniel de pie en un punto de la casa (x, z locales): el nombre del primer collider, o null si cabe.</summary>
        static string Estorbo(Transform casa, Vector2 p)
        {
            Vector3 abajo = casa.TransformPoint(new Vector3(p.x, 0.40f, p.y)), arriba = casa.TransformPoint(new Vector3(p.x, 1.55f, p.y));
            foreach (var c in Physics.OverlapCapsule(abajo, arriba, 0.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (c == null || c is CharacterController || c.GetComponentInParent<CharacterController>() != null) continue;
                return c.transform.parent != null && c.transform.parent != casa && c.name.Length < 12 ? c.transform.parent.name + "/" + c.name : c.name;
            }
            return null;
        }

        static Transform Buscar(IEnumerable<Transform> todos, string nombre) => todos.FirstOrDefault(t => t.name == nombre);

        static void Linea(bool ok, string que, string siFalta)
        {
            if (!ok) faltan++;
            sb.AppendLine(ok ? "  OK     " + que : "  FALTA  " + que + ": " + siFalta);
        }

        /// <summary>Lo que no es obligatorio: no cuenta como falta.</summary>
        static void Opcional(bool hay, string que, string siNo)
        {
            sb.AppendLine(hay ? "  OK     " + que : "  --     " + que + ": " + siNo);
        }

        static void Objeto(Transform[] todos, string nombre)
        {
            Linea(Buscar(todos, nombre) != null, nombre, "no está en la escena");
        }

        static void Con<T>(Transform[] todos, string nombre) where T : Component
        {
            var t = Buscar(todos, nombre);
            if (t == null) { Linea(false, nombre, "no está en la escena (escena sin reconstruir: menú 2)"); return; }
            Linea(t.GetComponentInChildren<T>(true) != null, nombre + " (" + typeof(T).Name + ")", "está, pero sin " + typeof(T).Name);
        }

        static void ConAccionable(Transform[] todos, string nombre, string clave)
        {
            var t = Buscar(todos, nombre);
            if (t == null) { Linea(false, nombre, "no está en la escena (escena sin reconstruir: menú 2)"); return; }
            var a = t.GetComponent<Accionable>();
            Linea(a != null && a.clave == clave && t.GetComponentInChildren<Collider>(true) != null, nombre + " (Accionable «" + clave + "»)",
                a == null ? "está, pero sin Accionable" : a.clave != clave ? "su clave es «" + a.clave + "»" : "no tiene collider");
        }

        static void ConRecogible(Transform[] todos, string nombre, string clave)
        {
            var t = Buscar(todos, nombre);
            if (t == null) { Linea(false, nombre, "no está en la escena"); return; }
            var r = t.GetComponent<Recogible>();
            Linea(r != null && r.clave == clave, nombre + " (Recogible «" + clave + "»)", r == null ? "está, pero sin Recogible" : "su clave es «" + r.clave + "»");
        }
    }
}
