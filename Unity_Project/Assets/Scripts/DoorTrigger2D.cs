using UnityEngine;

namespace MazmorraDeSombras
{
    /// <summary>
    /// Puerta 2D interactiva entre salas (BoxCollider2D).
    /// La puerta de la Sala 6 mantiene collider sólido hasta que MySQL confirme Nivel >= 3 y Llave #4.
    /// </summary>
    public class DoorTrigger2D : MonoBehaviour
    {
        public string direccion = "NORTE";
        public string salaDestinoNombre = "Corredor de los Susurros";
        public bool esPuertaBloqueada = false;
        public BoxCollider2D colliderSolido;
        public SpriteRenderer puertaVisual;
        public Sprite spriteAbierta;
        public GameManager2D gameManager;

        private bool _jugadorCerca = false;
        private bool _desbloqueada = false;

        public bool EstaJugadorCerca => _jugadorCerca;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<PlayerController2D>() == null) return;
            _jugadorCerca = true;
            if (gameManager != null)
            {
                string msg = (esPuertaBloqueada && !_desbloqueada)
                    ? $"[E] Abrir {salaDestinoNombre} (Requiere Nv. 3 + Llave Real de Oro)"
                    : $"[E] Cruzar hacia el {direccion} → {salaDestinoNombre}";
                gameManager.RegistrarPuertaActiva(this, msg);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponent<PlayerController2D>() == null) return;
            _jugadorCerca = false;
            if (gameManager != null) gameManager.LimpiarPuertaActiva(this);
        }

        public void DesbloquearPuerta()
        {
            _desbloqueada = true;
            if (colliderSolido != null) colliderSolido.enabled = false;
            if (puertaVisual != null && spriteAbierta != null) puertaVisual.sprite = spriteAbierta;
        }
    }
}
