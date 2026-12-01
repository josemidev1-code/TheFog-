using System;
using System.Collections.Generic;
using TheFog.Partida;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheFog.Valdara.Degradacion
{
    /// <summary>
    /// Hilo degradación: pone Valdara como le toca estar hoy. Va en el objeto «VALDARA DEGRADACION» de la escena (lo crea
    /// THE FOG → Valdara → 3, y también el constructor de la escena).
    ///
    /// Al empezar: lee los datos (Resources/Valdara/degradacion.json), hace el censo de puertas llamables, toma la foto de
    /// la partida (del motor, por ServicioPartida.Estado; no toca el contrato), la apunta en el historial (una foto por
    /// día, en su propio archivo), genera el pueblo con GeneradorPueblo y lo coloca con AplicadorPueblo.
    ///
    /// Sin motor de partida en la escena (probando Valdara suelta) usa los valores «de prueba» del inspector, y con
    /// teclasDePrueba: F6 día anterior, F7 día siguiente, F8 otra semilla.
    /// </summary>
    [DisallowMultipleComponent]
    public class DirectorPueblo : MonoBehaviour
    {
        public const string RecursoDatos = "Valdara/degradacion";

        public static DirectorPueblo Instancia { get; private set; }
        /// <summary>El pueblo de hoy (null hasta que se genera).</summary>
        public static EstadoPueblo Hoy { get { return Instancia != null ? Instancia.pueblo : null; } }
        /// <summary>Se ha colocado un pueblo nuevo (al llegar, o al cambiar de día en las pruebas).</summary>
        public static event Action<EstadoPueblo> AlCambiar;

        [Header("Sin motor de partida (probar la escena suelta)")]
        [Range(1, 5)] public int diaDePrueba = 1;
        public int semillaDePrueba = 1987;
        [Range(0, 5)] public int nieblaDePrueba = 1;
        [Range(-10, 10)] public int puebloDePrueba = 0;
        [Tooltip("Banderas que se dan por puestas (lena_maruja, eusebio_delatado, hablo_con_voz…).")]
        public List<string> banderasDePrueba = new List<string>();
        [Tooltip("F6 / F7 cambian de día y F8 de semilla. Solo sin motor de partida.")]
        public bool teclasDePrueba = true;

        [Header("Con motor de partida")]
        public string ranura = "partida";
        [Tooltip("Avisar en la consola si el pueblo generado contradice el canon (no debería pasar nunca).")]
        public bool comprobarCanon = true;

        public DatosDegradacion Datos { get; private set; }
        public CensoPueblo Censo { get; private set; }
        public FotoPartida Foto { get; private set; }
        public bool ConMotor { get; private set; }
        EstadoPueblo pueblo;

        void Awake()
        {
            if (Instancia != null && Instancia != this) { enabled = false; return; }
            Instancia = this;
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; }

        void Start() { Rehacer(); }

        void Update()
        {
            if (ConMotor || !teclasDePrueba) return;
            var k = Keyboard.current;
            if (k == null) return;
            if (k.f6Key.wasPressedThisFrame) { diaDePrueba = Mathf.Max(1, diaDePrueba - 1); Rehacer(); }
            else if (k.f7Key.wasPressedThisFrame) { diaDePrueba = Mathf.Min(DatosDegradacion.DiasPartida, diaDePrueba + 1); Rehacer(); }
            else if (k.f8Key.wasPressedThisFrame) { semillaDePrueba = semillaDePrueba * 31 + 7; Rehacer(); }
        }

        /// <summary>Lee Resources/Valdara/degradacion.json. null (con aviso) si falta o no se entiende.</summary>
        public static DatosDegradacion CargarDatos()
        {
            var ta = Resources.Load<TextAsset>(RecursoDatos);
            if (ta == null) { Debug.LogWarning("[Valdara] Falta Resources/" + RecursoDatos + ".json: el pueblo se queda como lo dejó el constructor."); return null; }
            DatosDegradacion d = null;
            try { d = JsonUtility.FromJson<DatosDegradacion>(ta.text); }
            catch (Exception ex) { Debug.LogWarning("[Valdara] degradacion.json no se entiende: " + ex.Message); }
            if (d == null) return null;
            foreach (string e in d.Validar()) Debug.LogWarning("[Valdara] Datos: " + e);
            return d;
        }

        /// <summary>El censo de la escena: una casa por cada PuertaLlamable.</summary>
        public static CensoPueblo HacerCenso(DatosDegradacion datos)
        {
            var casas = new List<CasaCenso>();
            foreach (var p in UnityEngine.Object.FindObjectsByType<PuertaLlamable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (p == null || string.IsNullOrEmpty(p.id)) continue;
                var casa = p.transform.parent;
                // La fachada de PuebloBuilder mira a la calle por -Z local de la casa.
                Vector3 fuera = casa != null ? -casa.forward : -p.transform.forward;
                string fila = p.casa ?? "";
                int barra = fila.LastIndexOf('/');
                string nombreCasa = barra >= 0 ? fila.Substring(barra + 1) : fila;
                fila = barra >= 0 ? fila.Substring(0, barra) : "";
                int numero = 0;
                foreach (char ch in nombreCasa) if (char.IsDigit(ch)) numero = numero * 10 + (ch - '0'); else if (numero > 0) break;
                var pos = PosicionDeReposo(p.transform);
                casas.Add(new CasaCenso { id = p.id, fila = fila, numero = numero, x = pos.x, z = pos.z, fx = fuera.x, fz = fuera.z });
            }
            return CensoPueblo.Crear(datos.trazado, casas);
        }

        /// <summary>Dónde está la hoja con la puerta cerrada (si AplicadorPueblo ya la abrió, su sitio de reposo).</summary>
        static Vector3 PosicionDeReposo(Transform hoja)
        {
            var r = hoja.GetComponent<PuertaReposo>();
            return r != null && r.tomada && hoja.parent != null ? hoja.parent.TransformPoint(r.posicion) : hoja.position;
        }

        /// <summary>Vuelve a generar y colocar el pueblo de hoy.</summary>
        public void Rehacer()
        {
            if (Datos == null) Datos = CargarDatos();
            if (Datos == null) return;
            Censo = HacerCenso(Datos);

            var estado = ServicioPartida.Estado as EstadoPartida;
            ConMotor = estado != null;
            List<FotoPartida> fotos;
            if (ConMotor)
            {
                Foto = FotoPartida.Desde(estado);
                Foto.PonerRasgos(Datos, PreguntarAlMotor);
                // El historial va en la misma ranura que el guardado del motor.
                string r = ArranquePartida.Instancia != null && !string.IsNullOrEmpty(ArranquePartida.Instancia.ranura) ? ArranquePartida.Instancia.ranura : ranura;
                var historial = HistorialArchivo.Leer(r);
                if (historial.Apuntar(Foto)) HistorialArchivo.Guardar(r, historial);
                fotos = historial.Hasta(Foto.dia);
                Foto = historial.Foto(Foto.dia) ?? Foto;   // la de hoy, tal como se tomó al llegar por primera vez
            }
            else
            {
                Foto = FotoDePrueba(diaDePrueba);
                fotos = new List<FotoPartida>();
                for (int d = 1; d <= diaDePrueba; d++) fotos.Add(FotoDePrueba(d));
            }

            pueblo = GeneradorPueblo.Generar(Datos, Censo, fotos);
            if (comprobarCanon)
                foreach (string falta in ComprobadorCanon.Comprobar(Datos, Censo, pueblo, null)) Debug.LogWarning("[Valdara] Canon: " + falta);

            var plantillas = GetComponent<PlantillasPueblo>();
            var informe = AplicadorPueblo.Aplicar(Datos, Censo, pueblo, plantillas, transform);
            Debug.Log("[Valdara] " + (ConMotor ? "Partida" : "PRUEBA sin motor") + " · día " + pueblo.dia + " «" + pueblo.lema + "» · semilla " + pueblo.semilla
                      + " · presión " + pueblo.presion.ToString("0.00") + " · " + pueblo.Caidas() + " de " + pueblo.casas.Count + " casas caídas · "
                      + pueblo.CuerposVisibles() + " cuerpos · " + pueblo.SitiosAbiertos() + " sitios con algo.\n" + informe);

            if (ConMotor) DarPorIdos();
            if (AlCambiar != null) AlCambiar(pueblo);
        }

        /// <summary>
        /// Si el primer muerto es un vecino del motor, deja de contar para la puerta de noche: se le da por ido por el
        /// contrato (efecto «vecino:&lt;id&gt;:ido», extensión del motor) y queda la bandera «muerto_&lt;id&gt;».
        /// </summary>
        void DarPorIdos()
        {
            foreach (var c in pueblo.cuerpos)
            {
                if (!c.primero || Foto.Vecino(c.quien) == null) continue;
                if (ServicioPartida.Cumple("bandera:muerto_" + c.quien)) continue;
                ServicioPartida.Aplicar("vecino:" + c.quien + ":ido");
                ServicioPartida.Aplicar("bandera:muerto_" + c.quien);
            }
        }

        /// <summary>Pregunta al motor sin llenar la consola: «rasgo:» puede no existir aún (lo añade el hilo caminos).</summary>
        static bool PreguntarAlMotor(string condicion)
        {
            var aviso = EstadoPartida.Aviso;
            EstadoPartida.Aviso = null;
            try { return ServicioPartida.Estado != null && ServicioPartida.Estado.Cumple(condicion); }
            catch (Exception) { return false; }
            finally { EstadoPartida.Aviso = aviso; }
        }

        FotoPartida FotoDePrueba(int dia)
        {
            var f = new FotoPartida { semilla = semillaDePrueba, dia = dia, fase = "dia", niebla = nieblaDePrueba };
            f.PonerMedida("pueblo", puebloDePrueba);
            foreach (string b in banderasDePrueba) if (!string.IsNullOrEmpty(b)) f.banderas.Add(b.Trim());
            foreach (string v in new[] { "elena", "fred", "matias", "pilar", "remedios", "tomas" }) f.vecinos.Add(new FotoVecino { id = v });
            f.PonerRasgos(Datos, null);
            return f;
        }
    }
}
