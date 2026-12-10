using System.Collections;
using UnityEngine;

namespace MazmorraDeSombras
{
    /// <summary>
    /// Puerta física interactiva entre salas.
    /// - Puerta abierta: muestra aviso [E] Ir a <Sala> y permite cruzar llamando a sp_moverse.
    /// - Puerta bloqueada (Sala 6): mantiene collider sólido hasta que MySQL confirme Nivel >= 3 y Llave #4.
    /// </summary>
    public class DoorTrigger : MonoBehaviour
    {
        [Header("Configuración de Sala")]
        public string direccion = "NORTE";
        public string salaDestinoNombre = "Corredor de los Susurros";
        public bool esPuertaBloqueada = false;

        [Header("Referencias Físicas")]
        public BoxCollider colliderSolido;
        public Transform hojaPuerta;
        public UnityGameManager gameManager;

        private bool _jugadorEnZona = false;
        private bool _abierta = false;

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<PlayerController3D>() == null) return;
            _jugadorEnZona = true;

            if (gameManager != null)
            {
                string msg = (esPuertaBloqueada && !_abierta)
                    ? $"[E] Intentar abrir {salaDestinoNombre} (Requiere Nv. 3 + Llave Real de Oro)"
                    : $"[E] Ir hacia el {direccion} → {salaDestinoNombre}";
                gameManager.RegistrarPuertaActiva(this, msg);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponent<PlayerController3D>() == null) return;
            _jugadorEnZona = false;
            if (gameManager != null)
                gameManager.LimpiarPuertaActiva(this);
        }

        public bool EstaJugadorEnZona => _jugadorEnZona;

        public void AbrirPuertaConAnimacion()
        {
            if (_abierta) return;
            _abierta = true;
            if (colliderSolido != null) colliderSolido.enabled = false;
            if (hojaPuerta != null && gameObject.activeInHierarchy)
                StartCoroutine(CorrutinaAbrirPuerta());
        }

        private IEnumerator CorrutinaAbrirPuerta()
        {
            Vector3 posIni = hojaPuerta.localPosition;
            Vector3 posFin = posIni + new Vector3(0f, 3.6f, 0f);
            float dur = 0.9f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                hojaPuerta.localPosition = Vector3.Lerp(posIni, posFin, t / dur);
                yield return null;
            }
            hojaPuerta.gameObject.SetActive(false);
        }
    }
}
