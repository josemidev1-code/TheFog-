// Hilo degradación: lo que este hilo usa de OTROS hilos, reducido a sus firmas públicas (copiadas de los archivos reales).
// No se compilan aquí los archivos reales de Assets/Scripts/Entorno, Dialogo ni Integracion porque arrastran medio
// juego (interfaz del bosque, sonido…) y los esbozos de Unity de tools/integracion se han quedado cortos para ellos.
// Si alguna de estas firmas cambia en el archivo real, hay que cambiarla aquí: comprobar.sh lo vigila con
// firmas_externas.txt (cada línea debe seguir apareciendo tal cual en su archivo).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Entorno
{
    public class BosqueJuego : MonoBehaviour { public bool EnDias { get { return true; } } }

    public abstract class Interactuable : MonoBehaviour
    {
        public string rotulo = "usar";
        public virtual string Rotulo => rotulo;
        public abstract void Usar(BosqueJuego j);
    }

    public class EntornoWalker : MonoBehaviour
    {
        public Camera cam;
        public bool congelado, sinMover;
    }
}

namespace TheFog.Dialogo
{
    public class DialogoAnotacion { public string fecha; public string texto; }
    public class DialogoTarjeta { public string titulo; public string cuerpo; public string pie; }

    public class DialogoDatos
    {
        public const string Carpeta = "Dialogos/";
    }

    public class DialogoResultado
    {
        public string dialogo;
        public string final;
        public DialogoAnotacion anotacion;
        public DialogoTarjeta tarjeta;
        public bool cortado;
        public readonly List<string> efectos = new List<string>();
        public readonly List<string> elecciones = new List<string>();
    }

    public class DialogoReproductor : MonoBehaviour
    {
        public static DialogoReproductor Crear(GameObject anfitrion) { return null; }
        public event Action<string> AlAccion;
        public event Action<string> AlAmbiente;
        public event Action<DialogoResultado> AlTerminar;
        public bool Activo { get { return false; } }
        public bool Empezar(string recurso, Func<string, bool> contexto = null) { return false; }
        public void Cortar() { }
    }
}

namespace TheFog.Integracion
{
    public class PantallaPartida : MonoBehaviour
    {
        public static PantallaPartida Crear(GameObject anfitrion) { return null; }
        public bool Abierta { get { return false; } }
        public bool EsperandoEleccion { get { return false; } }
        public void PapelDeCarta(string id, string papel) { }   // Hilo interfaz
        public void MostrarCarta(string origen, string titulo, string cuerpo, IList<string> opciones, IList<bool> disponibles,
                                 string pie, bool alucinacion, string imagen = null) { }     // Hilo diálogos 2: imagen
        public void MostrarResultado(string texto, string pie) { }
        public void Tiempo(float fraccion) { }
        public void Cerrar() { }
        public int TomarEleccion() { return -1; }
        public bool TomarSeguir() { return false; }
        public void LeerEntrada() { }
    }
}

namespace TheFog.Sonido
{
    // Hilo mezcla (Assets/Scripts/Sonido/Mezcla.cs): lo que usa TransicionNegro.
    public static class Mezcla
    {
        public const float Efecto = 0.08f;
        public const float Bucle = 0.25f;
        public static void Soltar(AudioSource fuente, float segundos) { }
    }
}
