using UnityEngine;

namespace TheFog.Entorno
{
    /// <summary>
    /// Mueble que se abre y se cierra con la E (armario, armario de cocina, nevera). Josemi hace cada mueble en dos
    /// versiones, cerrada y abierta con lo de dentro a la vista: aquí solo se enseña una u otra. La caja de colisión va
    /// en este objeto (la del mueble cerrado), así que abrirlo no empuja a Daniel.
    /// </summary>
    public class Abrible : Interactuable
    {
        public GameObject cerrado, abierto;
        public string rotuloCerrar = "cerrar";
        public bool estaAbierto;

        public override string Rotulo => estaAbierto ? rotuloCerrar : rotulo;

        void Start() { Aplicar(); }

        public override void Usar(BosqueJuego j)
        {
            estaAbierto = !estaAbierto;
            Aplicar();
        }

        public void Aplicar()
        {
            if (cerrado != null) cerrado.SetActive(!estaAbierto);
            if (abierto != null) abierto.SetActive(estaAbierto);
        }
    }
}
