using TheFog.Partida;
using UnityEngine;

namespace TheFog.Cabana
{
    /// <summary>
    /// Hilo cabaña: carga los datos del hilo (Resources/Cabana/cabana.json y viaje.json) con JsonUtility y da el servicio de
    /// eventos del día (CartasCabana) atado al motor de partida que haya. Si falta algo devuelve null y avisa una vez: el
    /// juego sigue como antes, sin furgoneta ni eventos del hilo.
    /// </summary>
    public static class CargadorCabana
    {
        public const string RecursoCabana = "Cabana/cabana";
        public const string RecursoViaje = "Cabana/viaje";

        static DatosCabana datos;
        static DatosViaje viaje;
        static bool intentado;
        static CartasCabana cartas;
        static MotorPartida motorDeCartas;

        public static DatosCabana Datos { get { Cargar(); return datos; } }
        public static DatosViaje Viaje { get { Cargar(); return viaje; } }

        /// <summary>El servicio de eventos del día sobre el motor actual; null si no hay motor o faltan los datos.</summary>
        public static CartasCabana Cartas
        {
            get
            {
                Cargar();
                var motor = ArranquePartida.Motor;
                if (datos == null || motor == null) return null;
                if (cartas == null || motorDeCartas != motor) { cartas = new CartasCabana(datos, motor); motorDeCartas = motor; }
                return cartas;
            }
        }

        static void Cargar()
        {
            if (intentado) return;
            intentado = true;
            datos = Leer<DatosCabana>(RecursoCabana);
            viaje = Leer<DatosViaje>(RecursoViaje);
            if (datos == null || viaje == null) return;
            var cat = ArranquePartida.Instancia != null ? ArranquePartida.Instancia.Catalogo : null;
            foreach (string e in datos.Validar(cat)) Debug.LogWarning("[Cabaña] Datos: " + e);
            foreach (string e in viaje.Validar()) Debug.LogWarning("[Cabaña] Datos: " + e);
        }

        static T Leer<T>(string recurso) where T : class
        {
            var ta = Resources.Load<TextAsset>(recurso);
            if (ta == null) { Debug.LogWarning("[Cabaña] Falta Resources/" + recurso + ".json: sin furgoneta ni eventos de la cabaña."); return null; }
            try
            {
                var d = JsonUtility.FromJson<T>(ta.text);
                if (d == null) Debug.LogWarning("[Cabaña] Resources/" + recurso + ".json no se puede leer.");
                return d;
            }
            catch (System.Exception ex) { Debug.LogWarning("[Cabaña] Resources/" + recurso + ".json no es válido: " + ex.Message); return null; }
        }

        /// <summary>Olvida lo cargado (para volver a leer los JSON sin salir de Play, desde el editor).</summary>
        public static void Recargar() { intentado = false; datos = null; viaje = null; cartas = null; motorDeCartas = null; }
    }
}
