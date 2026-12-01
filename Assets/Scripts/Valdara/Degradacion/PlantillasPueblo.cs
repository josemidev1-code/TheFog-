using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheFog.Valdara.Degradacion
{
    /// <summary>
    /// Hilo degradación: lo que el pueblo necesita tener a mano en la escena para cambiar de un día a otro. Lo rellena el
    /// constructor (THE FOG → Valdara → 3) y queda guardado en la escena:
    ///   · una copia apagada de cada modelo del catálogo (degradacion.json → modelos) que exista en el proyecto;
    ///   · los dos materiales de humedad que crea el constructor de Valdara;
    ///   · el grupo de vallas de la calle sur, para moverlo con el corte.
    /// En Play no se puede cargar un modelo por su ruta (no están en Resources): por eso se clonan estas copias.
    /// Lo que no tenga plantilla FALTA: no se pone nada en su lugar, solo un SitioPendiente con su nombre.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlantillasPueblo : MonoBehaviour
    {
        [Serializable]
        public class Plantilla
        {
            public string clave;
            public GameObject modelo;
        }

        public List<Plantilla> plantillas = new List<Plantilla>();
        [Tooltip("Cal húmeda y zócalo ennegrecido (los crea ValdaraBuilder). Para la humedad que sube cada día.")]
        public Material calHumeda, zocaloHumedo;
        [Tooltip("VALDARA VIDA/Zona acordonada: las vallas que ya pone el constructor. Se mueven con el corte.")]
        public Transform vallasCalleSur;
        [Tooltip("Dónde estaba el corte al construir la escena (z del mundo) y dónde estaba el grupo de vallas.")]
        public float zVallasAlConstruir = -195f;
        public Vector3 posicionVallasAlConstruir;

        public GameObject Buscar(string clave)
        {
            foreach (var p in plantillas) if (p != null && p.clave == clave) return p.modelo;
            return null;
        }
    }

    /// <summary>
    /// Sitio donde va un modelo que todavía no existe. No dibuja nada en el juego (norma del equipo: no se sustituye).
    /// En la vista de escena se ve como un rombo morado con su nombre, para saber qué falta y dónde.
    /// </summary>
    public class SitioPendiente : MonoBehaviour
    {
        public string clave;
        [TextArea] public string que;
        public string origen;

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.75f, 0.35f, 0.95f);
            var p = transform.position + Vector3.up * 0.6f;
            Gizmos.DrawLine(p + Vector3.up * 0.5f, p + Vector3.right * 0.35f);
            Gizmos.DrawLine(p + Vector3.right * 0.35f, p - Vector3.up * 0.5f);
            Gizmos.DrawLine(p - Vector3.up * 0.5f, p - Vector3.right * 0.35f);
            Gizmos.DrawLine(p - Vector3.right * 0.35f, p + Vector3.up * 0.5f);
            Gizmos.DrawLine(transform.position, p - Vector3.up * 0.5f);
        }
    }

    /// <summary>
    /// Un sitio con nombre en el que Daniel puede pararse (los que no son una puerta: el bando, el perro, el corte…).
    /// Lo pone AplicadorPueblo cada día; EnganchesPueblo decide qué pasa al usarlo.
    /// </summary>
    public class PuntoParada : MonoBehaviour
    {
        public string sitio;
        public string rotulo;
        public float radio = 2.5f;

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 0.95f, 0.55f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.1f, radio);
            Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 1.6f);
        }
    }

    /// <summary>Recuerda cómo estaba la hoja de una puerta al construir la escena, para volver a cerrarla antes de abrirla otro tanto.</summary>
    public class PuertaReposo : MonoBehaviour
    {
        public Vector3 posicion;
        public Quaternion giro;
        public string rotulo;
        public bool tomada;
    }
}
