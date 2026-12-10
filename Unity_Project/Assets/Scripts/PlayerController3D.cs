using UnityEngine;

namespace MazmorraDeSombras
{
    /// <summary>
    /// Movimiento físico real con CharacterController.Move() + gravedad (-9.81),
    /// sprint con Shift, rotación de cámara con Q / clic derecho y teletransporte seguro.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController3D : MonoBehaviour
    {
        [Header("Movimiento Físico (CharacterController)")]
        [SerializeField] private float velocidadCaminar = 6.2f;
        [SerializeField] private float velocidadCorrer = 10.5f; // Por debajo del umbral Anti-Cheat (25 u/s)
        [SerializeField] private float velocidadRotacion = 11f;
        [SerializeField] private float gravedad = -9.81f;

        [Header("Cámara Tercera Persona")]
        [SerializeField] private Transform camaraPrincipal;
        [SerializeField] private float distanciaCamara = 8.2f;
        [SerializeField] private float alturaCamara = 7.6f;
        [SerializeField] private float suavizadoCamara = 7f;
        [SerializeField] private float sensibilidadRotacionCamara = 2.6f;

        [Header("Referencias")]
        [SerializeField] private UnityGameManager gameManager;
        [SerializeField] private ProceduralAnimator animatorProcedural;
        [SerializeField] private bool controlHabilitado = false;

        private CharacterController _cc;
        private float _velocidadY = 0f;
        private float _yawCamara = 0f;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (_cc != null)
            {
                _cc.skinWidth = 0.08f;
                _cc.radius = 0.45f;
                _cc.height = 1.8f;
                _cc.center = new Vector3(0f, 0.9f, 0f);
                _cc.stepOffset = 0.3f;
            }
        }

        private void Start()
        {
            if (camaraPrincipal == null && Camera.main != null)
                camaraPrincipal = Camera.main.transform;
            if (animatorProcedural == null)
                animatorProcedural = GetComponent<ProceduralAnimator>();
        }

        public void SetControlHabilitado(bool estado) => controlHabilitado = estado;

        public void ConfigurarClaseVisual(string clase)
        {
            if (animatorProcedural == null) animatorProcedural = GetComponent<ProceduralAnimator>();
            if (animatorProcedural != null) animatorProcedural.SetHeroClass(clase);
        }

        public void TriggerAttackAnimation()
        {
            if (animatorProcedural == null) animatorProcedural = GetComponent<ProceduralAnimator>();
            if (animatorProcedural != null) animatorProcedural.TriggerAttack();
        }

        public void MirarHacia(Vector3 posicionObjetivo)
        {
            Vector3 dir = posicionObjetivo - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        /// <summary>
        /// Teletransporte seguro desactivando temporalmente el CharacterController.
        /// </summary>
        public void TeletransportarASala(Vector3 destino)
        {
            if (_cc == null) _cc = GetComponent<CharacterController>();
            if (_cc != null) _cc.enabled = false;

            transform.position = destino;
            _velocidadY = 0f;

            if (_cc != null) _cc.enabled = true;

            if (camaraPrincipal != null)
            {
                Vector3 offset = Quaternion.Euler(0f, _yawCamara, 0f) * new Vector3(0f, alturaCamara, -distanciaCamara);
                camaraPrincipal.position = destino + offset;
                camaraPrincipal.LookAt(destino + Vector3.up * 1.2f);
            }
        }

        private void Update()
        {
            if (!controlHabilitado || _cc == null)
            {
                if (animatorProcedural != null) animatorProcedural.SetMoveSpeed(0f);
                return;
            }

            // Rotación/centrado de cámara con clic derecho o tecla Q
            if (Input.GetMouseButton(1))
                _yawCamara += Input.GetAxis("Mouse X") * sensibilidadRotacionCamara;
            if (Input.GetKeyDown(KeyCode.Q))
                _yawCamara = Mathf.LerpAngle(_yawCamara, transform.eulerAngles.y, 1f);

            // Movimiento relativo a la cámara con CharacterController.Move()
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            Vector3 inputDir = new Vector3(h, 0f, v).normalized;

            Vector3 moveHorizontal = Vector3.zero;
            if (inputDir.sqrMagnitude > 0.01f)
            {
                Quaternion camYawRot = Quaternion.Euler(0f, _yawCamara, 0f);
                Vector3 worldDir = (camYawRot * inputDir).normalized;

                bool corriendo = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                float vel = corriendo ? velocidadCorrer : velocidadCaminar;
                moveHorizontal = worldDir * vel;

                Quaternion rotObj = Quaternion.LookRotation(worldDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotObj, velocidadRotacion * Time.deltaTime);

                if (animatorProcedural != null) animatorProcedural.SetMoveSpeed(corriendo ? 1.0f : 0.65f);
            }
            else
            {
                if (animatorProcedural != null) animatorProcedural.SetMoveSpeed(0f);
            }

            // Gravedad física
            if (_cc.isGrounded && _velocidadY < 0f)
                _velocidadY = -2f;
            else
                _velocidadY += gravedad * Time.deltaTime;

            Vector3 velocity = moveHorizontal + Vector3.up * _velocidadY;
            _cc.Move(velocity * Time.deltaTime);

            // Teclas de combate e interacción
            if (gameManager != null)
            {
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.F))
                    _ = gameManager.AtacarEnemigoEnSalaActualAsync();
                else if (Input.GetKeyDown(KeyCode.E))
                    gameManager.EjecutarInteraccionE();
            }
        }

        private void LateUpdate()
        {
            if (camaraPrincipal == null || !camaraPrincipal.gameObject.activeInHierarchy) return;
            Vector3 offset = Quaternion.Euler(0f, _yawCamara, 0f) * new Vector3(0f, alturaCamara, -distanciaCamara);
            Vector3 posicionDeseada = transform.position + offset;
            camaraPrincipal.position = Vector3.Lerp(camaraPrincipal.position, posicionDeseada, suavizadoCamara * Time.deltaTime);
            camaraPrincipal.LookAt(transform.position + Vector3.up * 1.2f);
        }
    }
}
