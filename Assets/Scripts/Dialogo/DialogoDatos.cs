using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Dialogo
{
    // Formato de las conversaciones, en Assets/Resources/Dialogos/<nombre>.json (se lee con JsonUtility).
    // Todo el texto que ve el jugador va en esos archivos; aquí solo hay la forma de los datos.
    //
    // {
    //   "id": "fred_porche",
    //   "inicio": "id del primer nodo",
    //   "pieOpciones": "pie que sale bajo las opciones (teclas)",
    //   "nodos": [ { ...DialogoNodo... } ]
    // }
    //
    // Un nodo dice una línea (hablante + texto) o un pensamiento de Daniel (pensamiento: true, sin caja) y luego:
    //   - si tiene opciones visibles (sus condiciones se cumplen), espera a que el jugador elija una;
    //   - si no, pasa a «siguiente» al acabar la línea (o al pulsar E);
    //   - si tiene «final» (o no tiene siguiente), la conversación termina ahí y ese nodo da el resultado:
    //     «final» (id de la rama), «anotacion» (entrada del diario) y «tarjeta» (texto de cierre).
    // Antes de decir nada se miran sus «desvios»: el primero cuyas condiciones se cumplan salta a otro nodo.
    // «efectos» (del nodo y de cada opción) y «condiciones» usan la gramática de TheFog.Partida.IEstadoPartida.
    // Extensión solo de los diálogos: "contexto:<id>" / "!contexto:<id>" pregunta a quien abre la conversación
    // (p. ej. «vio_pista»: si Daniel se fijó en la figura de la cámara 03). «accion» avisa a quien abre la
    // conversación para que haga algo en la escena (abrir la puerta, fundir a negro…); varias, separadas por comas;
    // el jugador no lo ve.
    // «ambiente»: etiquetas descriptivas de sonido/atmósfera (respiracion, tarareo…); se pasan por AlAmbiente.
    // «segundos» = 0: la duración se calcula por la longitud del texto.
    // «condiciones» del nodo: si no se cumplen, el nodo no sale (ni línea ni efectos) y se pasa a «siguiente»; sirve
    //   para recuerdos («bandera:fred_manta» → Fred menciona la manta).
    // «variantes»: la primera cuyas condiciones se cumplan cambia el texto (y el hablante, si lo trae); p. ej. según
    //   «medida:exposicion>=2». Sin motor de partida solo cuentan las de bandera/contexto: si no, sale el texto base.
    // «tiempo» > 0 en un nodo con opciones: si el jugador no elige en esos segundos, se elige la opción «porDefecto»
    //   (su id; si falta, la última visible, que por costumbre es «[No decir nada]»). Se ve una barra que se vacía.
    // Hilo diálogos 2: «imagen» (diálogo, nodo o variante) = id de una imagen 2D estática en Resources/Retratos/<id>
    //   (guion maestro, apartado 6; IMAGENES.md). La del diálogo sale al empezar; la de un nodo o una variante la cambia
    //   desde ese nodo en adelante (se queda puesta hasta que otro nodo traiga la suya). Un id que empieza por
    //   «mirilla_» se ve recortado en el círculo de la mirilla. Si falta el archivo, el diálogo sigue igual sobre una
    //   tarjeta oscura con el nombre del sitio («lugar» del diálogo o, si no lo trae, Retratos/lugares.json).
    //   Sin «imagen» en ningún sitio (fred_porche) todo sigue como antes: el mundo 3D detrás y las líneas en BosqueInterfaz.

    [Serializable]
    public class DialogoAnotacion
    {
        public string fecha;
        public string texto;
        public bool Vacia { get { return string.IsNullOrEmpty(texto); } }
    }

    [Serializable]
    public class DialogoTarjeta
    {
        public string titulo;
        /// <summary>Puede llevar «{hora}»: se sustituye por la hora de la partida.</summary>
        public string cuerpo;
        public string pie;
    }

    [Serializable]
    public class DialogoOpcion
    {
        /// <summary>Lo que queda apuntado en el resultado (si falta, el texto).</summary>
        public string id;
        public string texto;
        public string[] condiciones;
        public string[] efectos;
        public string siguiente;
    }

    [Serializable]
    public class DialogoDesvio
    {
        public string[] condiciones;
        public string siguiente;
    }

    [Serializable]
    public class DialogoVariante
    {
        public string[] condiciones;
        public string texto;
        /// <summary>Vacío = el del nodo.</summary>
        public string hablante;
        /// <summary>Hilo diálogos 2: imagen 2D de esta variante (vacío = la que haya).</summary>
        public string imagen;
    }

    [Serializable]
    public class DialogoNodo
    {
        public string id;
        public string hablante;
        public string texto;
        /// <summary>Etiqueta pequeña sobre la caja del subtítulo («TRAS LA PUERTA»); vacía = sin etiqueta.</summary>
        public string origen;
        public bool pensamiento;
        public float segundos;
        public string accion;
        /// <summary>Ambiente descriptivo de la línea para la capa de sonido: «respiracion», «tarareo», «golpe»,
        /// «niebla_rendija», «silencio_largo»… (varios, separados por comas). No cambia nada si nadie lo escucha.</summary>
        public string ambiente;
        /// <summary>Si no se cumplen, el nodo se salta entero.</summary>
        public string[] condiciones;
        public DialogoVariante[] variantes;
        public string[] efectos;
        public DialogoDesvio[] desvios;
        public DialogoOpcion[] opciones;
        /// <summary>Segundos para elegir (0 = sin prisa). Al acabarse se elige «porDefecto».</summary>
        public float tiempo;
        public string porDefecto;
        public string siguiente;
        /// <summary>Hilo diálogos 2: imagen 2D desde este nodo (vacío = sigue la que haya).</summary>
        public string imagen;
        public string final;
        public DialogoAnotacion anotacion;
        public DialogoTarjeta tarjeta;
    }

    [Serializable]
    public class DialogoDatos
    {
        public string id;
        public string inicio;
        public string pieOpciones;
        /// <summary>Hilo diálogos 2: imagen 2D con la que empieza (Resources/Retratos/«imagen»). Vacío = sin imagen.</summary>
        public string imagen;
        /// <summary>Hilo diálogos 2: nombre del sitio para la tarjeta oscura si falta la imagen (vacío = Retratos/lugares.json).</summary>
        public string lugar;
        public DialogoNodo[] nodos;

        [NonSerialized] Dictionary<string, DialogoNodo> indice;

        public const string Carpeta = "Dialogos/";

        /// <summary>El nodo con ese id, o null.</summary>
        public DialogoNodo Nodo(string idNodo)
        {
            if (string.IsNullOrEmpty(idNodo) || nodos == null) return null;
            if (indice == null)
            {
                indice = new Dictionary<string, DialogoNodo>();
                foreach (var n in nodos)
                    if (n != null && !string.IsNullOrEmpty(n.id) && !indice.ContainsKey(n.id)) indice.Add(n.id, n);
            }
            DialogoNodo nodo;
            return indice.TryGetValue(idNodo, out nodo) ? nodo : null;
        }

        /// <summary>Lee Resources/Dialogos/«nombre».json. Devuelve null (con aviso) si falta o no se entiende. Nunca lanza.</summary>
        public static DialogoDatos Cargar(string nombre)
        {
            try
            {
                var texto = Resources.Load<TextAsset>(Carpeta + nombre);
                if (texto == null)
                {
                    Debug.LogWarning("[Dialogo] Falta Resources/" + Carpeta + nombre + ".json");
                    return null;
                }
                var d = JsonUtility.FromJson<DialogoDatos>(texto.text);
                if (d == null || d.nodos == null || d.nodos.Length == 0)
                {
                    Debug.LogWarning("[Dialogo] «" + nombre + "» no tiene nodos.");
                    return null;
                }
                if (string.IsNullOrEmpty(d.id)) d.id = nombre;
                foreach (var problema in d.Validar()) Debug.LogWarning("[Dialogo] " + d.id + ": " + problema);
                return d;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Dialogo] No se pudo leer «" + nombre + "»: " + ex.Message);
                return null;
            }
        }

        /// <summary>Lista de problemas del grafo: ids repetidos, saltos a nodos que no existen, nodos sin salida ni final.</summary>
        public List<string> Validar()
        {
            var problemas = new List<string>();
            var vistos = new HashSet<string>();
            if (Nodo(inicio) == null) problemas.Add("el nodo de inicio «" + inicio + "» no existe");
            if (nodos == null) return problemas;
            foreach (var n in nodos)
            {
                if (n == null) continue;
                if (string.IsNullOrEmpty(n.id)) { problemas.Add("hay un nodo sin id"); continue; }
                if (!vistos.Add(n.id)) problemas.Add("id repetido: " + n.id);
                if (!string.IsNullOrEmpty(n.siguiente) && Nodo(n.siguiente) == null) problemas.Add(n.id + " → «" + n.siguiente + "» no existe");
                if (n.desvios != null)
                    foreach (var d in n.desvios)
                        if (d != null && Nodo(d.siguiente) == null) problemas.Add(n.id + ": desvío a «" + d.siguiente + "», que no existe");
                bool hayOpciones = false;
                if (n.opciones != null)
                    foreach (var o in n.opciones)
                    {
                        if (o == null) continue;
                        hayOpciones = true;
                        if (string.IsNullOrEmpty(o.texto)) problemas.Add(n.id + ": opción sin texto");
                        if (!string.IsNullOrEmpty(o.siguiente) && Nodo(o.siguiente) == null) problemas.Add(n.id + ": opción a «" + o.siguiente + "», que no existe");
                    }
                if (n.tiempo > 0f && !string.IsNullOrEmpty(n.porDefecto))
                {
                    bool esta = false;
                    if (n.opciones != null) foreach (var o in n.opciones) if (o != null && o.id == n.porDefecto) esta = true;
                    if (!esta) problemas.Add(n.id + ": la opción por defecto «" + n.porDefecto + "» no está entre sus opciones");
                }
                if (n.condiciones != null && n.condiciones.Length > 0 && string.IsNullOrEmpty(n.siguiente) && string.IsNullOrEmpty(n.final))
                    problemas.Add(n.id + " tiene condiciones pero no siguiente: si no se cumplen, la conversación acaba ahí");
                if (string.IsNullOrEmpty(n.final) && string.IsNullOrEmpty(n.siguiente) && !hayOpciones)
                    problemas.Add(n.id + " no tiene siguiente, opciones ni final: la conversación acabaría ahí sin rama");
            }
            return problemas;
        }
    }
}
