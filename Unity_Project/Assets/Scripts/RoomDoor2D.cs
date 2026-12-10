using UnityEngine;
using UnityEngine.UI;

namespace MazmorraDeSombras
{
    /// <summary>
    /// Puerta 2D estricta con barrera física sólida (BoxCollider2D isTrigger = false)
    /// y zona de interacción separada (BoxCollider2D isTrigger = true).
    /// NUNCA cambia de sala al tocarla: únicamente al pulsar la tecla E estando cerca.
    /// </summary>
    public class RoomDoor2D : MonoBehaviour
    {
        [Header("Configuración de Puerta")]
        public string direccion = "NORTE";
        public string salaDestinoNombre = "Corredor de los Susurros";
        public bool esPuertaBloqueada = false;

        [Header("Referencias")]
        public BoxCollider2D barreraSolida;
        public SpriteRenderer puertaVisual;
        public Sprite spriteAbierta;
        public GameObject cartelFlotante;
        public Text textoCartelFlotante;
        public GameManager2D gameManager;

        private bool _jugadorCerca = false;
        private bool _desbloqueada = false;
        private float _ultimoIntento = -5f;

        private void Start()
        {
            if (barreraSolida != null) barreraSolida.isTrigger = false;
            if (cartelFlotante != null) cartelFlotante.SetActive(false);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<PlayerController2D>() == null) return;
            _jugadorCerca = true;

            string msg = (esPuertaBloqueada && !_desbloqueada)
                ? $"[E] Abrir {salaDestinoNombre} (Nv. 3 + Llave Real)"
                : $"[E] Entrar a {salaDestinoNombre}";

            if (textoCartelFlotante != null) textoCartelFlotante.text = msg;
            if (cartelFlotante != null) cartelFlotante.SetActive(true);
            if (gameManager != null) gameManager.MostrarAvisoInteractivo(msg);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponent<PlayerController2D>() == null) return;
            _jugadorCerca = false;

            if (cartelFlotante != null) cartelFlotante.SetActive(false);
            if (gameManager != null) gameManager.OcultarAvisoInteractivo();
        }

        private void Update()
        {
            if (!_jugadorCerca || gameManager == null || !gameManager.SesionIniciada || gameManager.AlgunModalAbierto)
                return;

            bool pulsarE = Input.GetKeyDown(KeyCode.E);
#if ENABLE_INPUT_SYSTEM
            if (!pulsarE && UnityEngine.InputSystem.Keyboard.current != null)
                pulsarE = UnityEngine.InputSystem.Keyboard.current.eKey.wasPressedThisFrame;
#endif

            if (pulsarE && Time.time - _ultimoIntento >= 0.4f)
            {
                _ultimoIntento = Time.time;
                _ = gameManager.MoverJugadorAsync(direccion);
            }
        }

        public void DesbloquearVisualmente()
        {
            _desbloqueada = true;
            if (puertaVisual != null && spriteAbierta != null)
                puertaVisual.sprite = spriteAbierta;
        }
    }
}
