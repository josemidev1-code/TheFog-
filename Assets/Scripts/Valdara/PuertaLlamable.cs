using System.Collections.Generic;
using TheFog.Entorno;
using UnityEngine;
using UnityEngine.Events;

namespace TheFog.Valdara
{
    /// <summary>
    /// Puerta de una casa de Valdara a la que Daniel puede llamar. Solo avisa: qué pasa (quién abre, qué se dice, si
    /// nadie contesta) lo decide otro sistema (diálogos / motor de eventos) escuchando <see cref="AlLlamar"/> o
    /// <see cref="alLlamar"/>, y buscando la puerta por su <see cref="id"/>.
    /// La pone el constructor de la escena (THE FOG → Valdara → 1) en la hoja «Puerta» de cada casa habitada, con un
    /// BoxCollider. Es un <see cref="Interactuable"/>: si en la escena hay un director tipo BosqueJuego, E ya la usa;
    /// si no, la usa <see cref="LlamadorPuertas"/> (va en Daniel).
    /// </summary>
    [DisallowMultipleComponent]
    public class PuertaLlamable : Interactuable
    {
        [Tooltip("Id estable para el guion: «vecino», «dispensario» o «<fila>.<casa>», p. ej. «calle_norte_oeste.casa_2».")]
        public string id;
        [Tooltip("Ruta de la casa en la escena (solo para depurar).")]
        public string casa;

        /// <summary>Se dispara al llamar (también para quien conecte la puerta en el inspector).</summary>
        public UnityEvent alLlamar = new UnityEvent();

        /// <summary>Aviso global: cualquier puerta llamada. Lo escucha el sistema de eventos/diálogos.</summary>
        public static event System.Action<PuertaLlamable> AlLlamar;

        public int VecesLlamada { get; private set; }

        static readonly List<PuertaLlamable> todas = new List<PuertaLlamable>();
        public static IReadOnlyList<PuertaLlamable> Todas => todas;

        void OnEnable() { if (!todas.Contains(this)) todas.Add(this); }
        void OnDisable() { todas.Remove(this); }

        public static PuertaLlamable Buscar(string id)
        {
            foreach (var p in todas) if (p != null && p.id == id) return p;
            return null;
        }

        public void Llamar()
        {
            VecesLlamada++;
            Debug.Log("[Valdara] Llaman a la puerta «" + id + "» (" + casa + "), vez " + VecesLlamada + ".");
            alLlamar?.Invoke();
            AlLlamar?.Invoke(this);
        }

        public override void Usar(BosqueJuego j) => Llamar();
    }
}
