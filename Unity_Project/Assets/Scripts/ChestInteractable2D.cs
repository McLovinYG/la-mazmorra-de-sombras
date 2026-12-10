using UnityEngine;

namespace MazmorraDeSombras
{
    /// <summary>
    /// Cofre 2D interactivo: al pulsar E cambia a sprite abierto y llama a sp_unity_generar_loot_enemigo en MySQL.
    /// </summary>
    public class ChestInteractable2D : MonoBehaviour
    {
        public string nombreCofre = "Cofre Antiguo";
        public SpriteRenderer spriteRenderer;
        public Sprite spriteAbierto;
        public GameManager2D gameManager;

        private bool _jugadorCerca = false;
        private bool _abierto = false;

        public bool PuedeAbrirse => _jugadorCerca && !_abierto;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_abierto || other.GetComponent<PlayerController2D>() == null) return;
            _jugadorCerca = true;
            if (gameManager != null)
                gameManager.RegistrarCofreActivo(this, $"[E] Abrir {nombreCofre}");
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponent<PlayerController2D>() == null) return;
            _jugadorCerca = false;
            if (gameManager != null) gameManager.LimpiarCofreActivo(this);
        }

        public void MarcarAbierto()
        {
            _abierto = true;
            if (spriteRenderer != null && spriteAbierto != null)
                spriteRenderer.sprite = spriteAbierto;
            if (gameManager != null) gameManager.LimpiarCofreActivo(this);
        }
    }
}
