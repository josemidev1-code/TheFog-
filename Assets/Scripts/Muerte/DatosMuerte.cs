using System;

namespace TheFog.Muerte
{
    // Datos de las pantallas de muerte (Resources/Muertes/muertes.json). Solo datos y búsquedas, sin UnityEngine:
    // así se compila y se prueba fuera de Unity. La carga está en CargaDatos.cs.
    // Los nombres de los campos son los del JSON (JsonUtility): no renombrarlos sin cambiar el archivo.

    /// <summary>
    /// Cómo se compone la toma fija. tipo: mirada (lo que veía Daniel), nuca (detrás y por encima de él), contra (desde
    /// delante, mirándolo: lo que tenía enfrente), suelo (cámara baja donde cayó), cenital (desde arriba), lejos (a
    /// distancia, a la altura de los ojos de alguien que mira). Si existe en la escena un objeto llamado «punto», manda él.
    /// </summary>
    [Serializable]
    public class EncuadreMuerte
    {
        public string tipo = "nuca";
        public string punto = "";
        public float distancia = 3f;
        public float altura = 1.6f;
        /// <summary>Grados alrededor de Daniel (0 = hacia donde miraba).</summary>
        public float giro = 0f;
        /// <summary>Alabeo de la cámara en grados: un plano ligeramente torcido.</summary>
        public float inclinacion = 0f;
        /// <summary>Campo de visión vertical.</summary>
        public float campo = 50f;
    }

    [Serializable]
    public class DatosMuerte
    {
        public string id;
        /// <summary>Para el equipo (no se ve en el juego).</summary>
        public string causa;
        /// <summary>Condición típica que la provoca, en la gramática de IEstadoPartida. Orientativa: la muerte la dispara el motor.</summary>
        public string[] condiciones;
        /// <summary>Decisión de la que viene, para que el diseño sea rastreable (no se ve en el juego).</summary>
        public string origen;
        public EncuadreMuerte encuadre;
        /// <summary>«corte» (el zumbido del generador que se apaga), «golpes» (dos golpes en una puerta) o «silencio».</summary>
        public string sonido;
        /// <summary>Lo único que lee el jugador. Segunda persona, máximo dos líneas.</summary>
        public string frase;
    }

    [Serializable]
    public class TextosMuerte
    {
        public string continuarTeclado;
        public string continuarMando;
        /// <summary>Si se pide una muerte que no está en el archivo.</summary>
        public string desconocida;
    }

    [Serializable]
    public class AjustesMuerte
    {
        /// <summary>Relación ancho/alto de la toma (2.2 = pantalla ancha con bandas).</summary>
        public float aspecto = 2.2f;
        public float letrasPorSegundo = 24f;
        public float pausaPunto = 0.5f;
        public float pausaComa = 0.18f;
        /// <summary>Segundos de negro y silencio antes de la imagen.</summary>
        public float esperaNegro = 0.8f;
        public float fundido = 1.4f;
        /// <summary>Segundos desde que aparece la imagen durante los que no se hace caso a la tecla.</summary>
        public float tiempoMinimo = 1.2f;
        /// <summary>Opacidad de la niebla que se sigue moviendo sobre la imagen congelada.</summary>
        public float nieblaAlfa = 0.22f;
        /// <summary>Color de esa niebla (gris amarillenta, nunca blanca).</summary>
        public float[] colorNiebla = { 0.55f, 0.56f, 0.45f };
    }

    [Serializable]
    public class CatalogoMuertes
    {
        public string version;
        public TextosMuerte textos;
        public AjustesMuerte ajustes;
        public DatosMuerte[] muertes;

        /// <summary>La muerte con ese id, o null.</summary>
        public DatosMuerte Buscar(string id)
        {
            if (muertes == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < muertes.Length; i++)
                if (muertes[i] != null && muertes[i].id == id) return muertes[i];
            return null;
        }

        /// <summary>Problemas de los datos (ids repetidos, frases largas o vacías). Lista vacía = bien.</summary>
        public System.Collections.Generic.List<string> Comprobar(int maxLetrasFrase)
        {
            var avisos = new System.Collections.Generic.List<string>();
            if (textos == null || string.IsNullOrEmpty(textos.continuarTeclado) || string.IsNullOrEmpty(textos.continuarMando))
                avisos.Add("Faltan los textos de «continuar».");
            if (muertes == null || muertes.Length == 0) { avisos.Add("No hay muertes."); return avisos; }
            var vistos = new System.Collections.Generic.HashSet<string>();
            foreach (var m in muertes)
            {
                if (m == null || string.IsNullOrEmpty(m.id)) { avisos.Add("Muerte sin id."); continue; }
                if (!vistos.Add(m.id)) avisos.Add("Id repetido: " + m.id);
                if (string.IsNullOrEmpty(m.frase)) avisos.Add(m.id + ": sin frase.");
                else if (m.frase.Length > maxLetrasFrase) avisos.Add(m.id + ": la frase tiene " + m.frase.Length + " letras (máximo " + maxLetrasFrase + ").");
                if (m.encuadre == null) avisos.Add(m.id + ": sin encuadre.");
            }
            return avisos;
        }
    }
}
