using UnityEngine;

namespace MazmorraDeSombras
{
    /// <summary>
    /// NPC Mercader en la Sala 1 (Vestíbulo de la Antorcha).
    /// Al pulsar E cerca de él abre la tienda conectada a sp_comprar_objeto en MySQL.
    /// </summary>
    public class MerchantNPC2D : MonoBehaviour
    {
        public GameManager2D gameManager;
        private bool _jugadorCerca = false;

        public bool EstaJugadorCerca => _jugadorCerca;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<PlayerController2D>() == null) return;
            _jugadorCerca = true;
            if (gameManager != null)
                gameManager.RegistrarMercaderActivo(this, "[E] Hablar con el Mercader Errante");
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponent<PlayerController2D>() == null) return;
            _jugadorCerca = false;
            if (gameManager != null) gameManager.LimpiarMercaderActivo(this);
        }
    }
}
