using UnityEngine;

namespace MazmorraDeSombras
{
    /// <summary>
    /// Punto de inspección interactivo dentro de una sala.
    /// Al acercarse muestra [E] Examinar <nombre> y al pulsar E narra detalles ambientales en la consola.
    /// </summary>
    public class RoomInspectionTrigger : MonoBehaviour
    {
        public string nombreObjeto = "Brasero Curativo";
        [TextArea(2, 4)]
        public string textoNarrativo = "Las llamas verdes y doradas desprenden un calor reconfortante que restaura tu energía.";
        public UnityGameManager gameManager;

        private bool _jugadorEnZona = false;

        public bool EstaJugadorEnZona => _jugadorEnZona;

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<PlayerController3D>() == null) return;
            _jugadorEnZona = true;
            if (gameManager != null)
                gameManager.RegistrarInspeccionActiva(this, $"[E] Examinar {nombreObjeto}");
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponent<PlayerController3D>() == null) return;
            _jugadorEnZona = false;
            if (gameManager != null)
                gameManager.LimpiarInspeccionActiva(this);
        }
    }
}
