using UnityEngine;
using UnityEngine.EventSystems;

namespace MazmorraDeSombras
{
    /// <summary>
    /// Movimiento 2D ultra suave con aceleración/fricción, Esquiva/Dash con invulnerabilidad y estela
    /// (por debajo del Anti-Cheat 25 u/s), Input Buffering de ataque (0.18s) y soporte multiframe.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class PlayerController2D : MonoBehaviour
    {
        [Header("Física y Game Feel")]
        [SerializeField] private float velocidadMaxima = 6.4f;
        [SerializeField] private float acceleration = 65f;
        [SerializeField] private float deceleration = 55f;

        [Header("Esquiva / Dash (Shift o Clic Derecho)")]
        [SerializeField] private float velocidadDash = 15.5f; // Seguro < 25 u/s Anti-Cheat
        [SerializeField] private float duracionDash = 0.18f;
        [SerializeField] private float cooldownDash = 1.1f;

        [Header("Input Buffer de Combate")]
        [SerializeField] private float attackBufferWindow = 0.18f;

        [Header("Referencias")]
        [SerializeField] private CameraFollow2D cameraFollow;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private EnemyAnimator2D heroAnimator;
        [SerializeField] private DamageFeedback2D damageFeedback;
        [SerializeField] private TrailRenderer dashTrail;
        [SerializeField] private GameManager2D gameManager;

        [Header("Secuencias Multiframe por Clase")]
        [SerializeField] private Sprite[] guerreroIdle;
        [SerializeField] private Sprite[] guerreroWalk;
        [SerializeField] private Sprite[] guerreroAttack;
        [SerializeField] private Sprite[] magoIdle;
        [SerializeField] private Sprite[] magoWalk;
        [SerializeField] private Sprite[] magoAttack;
        [SerializeField] private Sprite[] picaroIdle;
        [SerializeField] private Sprite[] picaroWalk;
        [SerializeField] private Sprite[] picaroAttack;

        private Rigidbody2D _rb;
        private Vector2 _inputDir;
        private Vector2 _ultimaDir = Vector2.down;
        private bool _controlHabilitado = false;

        private float _dashTimer = 0f;
        private float _dashCooldownTimer = 0f;
        private Vector2 _dashDir = Vector2.right;
        private float _attackBufferTimer = 0f;

        public Vector2 UltimaDireccion => _ultimaDir;
        public Vector2 DireccionMovimientoActual => _inputDir;
        public bool EsInvulnerable => _dashTimer > 0f;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (heroAnimator == null) heroAnimator = GetComponent<EnemyAnimator2D>();
            if (damageFeedback == null) damageFeedback = GetComponent<DamageFeedback2D>();
            if (dashTrail == null) dashTrail = GetComponent<TrailRenderer>();
            if (dashTrail != null) dashTrail.emitting = false;
        }

        public void SetControlHabilitado(bool estado)
        {
            _controlHabilitado = estado;
            if (!estado && _rb != null) _rb.linearVelocity = Vector2.zero;
        }

        public void ConfigurarClaseVisual(string clase)
        {
            if (heroAnimator == null) heroAnimator = GetComponent<EnemyAnimator2D>();
            string c = string.IsNullOrEmpty(clase) ? "GUERRERO" : clase.ToUpperInvariant();
            if (heroAnimator != null)
            {
                if (c == "MAGO") heroAnimator.SetFrames(magoIdle, magoWalk, magoAttack);
                else if (c == "PICARO") heroAnimator.SetFrames(picaroIdle, picaroWalk, picaroAttack);
                else heroAnimator.SetFrames(guerreroIdle, guerreroWalk, guerreroAttack);
            }
        }

        public void TriggerAttackVisual()
        {
            if (heroAnimator != null) heroAnimator.TriggerAttackAnim();
        }

        public void PlayHitFeedback(Vector2 direccionGolpe, int dano)
        {
            if (damageFeedback == null) damageFeedback = GetComponent<DamageFeedback2D>();
            if (damageFeedback != null) damageFeedback.PlayDamageAnimation(direccionGolpe, dano, false);
            else if (heroAnimator != null) heroAnimator.PlayHitFlash();
        }

        public void TeletransportarASala(Vector2 destino)
        {
            _dashTimer = 0f;
            if (dashTrail != null) { dashTrail.emitting = false; dashTrail.Clear(); }
            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
                _rb.position = destino;
            }
            transform.position = new Vector3(destino.x, destino.y, 0f);
            if (cameraFollow != null) cameraFollow.SnapTo(destino);
        }

        private void Update()
        {
            if (_dashCooldownTimer > 0f) _dashCooldownTimer -= Time.deltaTime;

            if (!_controlHabilitado)
            {
                _inputDir = Vector2.zero;
                _attackBufferTimer = 0f;
                return;
            }

            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            _inputDir = new Vector2(h, v).normalized;
            if (_inputDir.sqrMagnitude > 0.01f) _ultimaDir = _inputDir;

            // Dash con Shift o Clic Derecho
            bool wantsDash = Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift) || Input.GetMouseButtonDown(1);
            if (wantsDash && _dashCooldownTimer <= 0f && _dashTimer <= 0f)
            {
                _dashDir = _inputDir.sqrMagnitude > 0.01f ? _inputDir : _ultimaDir;
                _dashTimer = duracionDash;
                _dashCooldownTimer = cooldownDash;
                if (dashTrail != null) dashTrail.emitting = true;
            }

            if (_dashTimer > 0f)
            {
                _dashTimer -= Time.deltaTime;
                if (_dashTimer <= 0f && dashTrail != null) dashTrail.emitting = false;
            }

            // Input Buffer de ataque (0.18s)
            bool clickLibre = Input.GetMouseButtonDown(0) && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject());
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.F) || clickLibre)
                _attackBufferTimer = attackBufferWindow;

            if (_attackBufferTimer > 0f)
            {
                _attackBufferTimer -= Time.deltaTime;
                if (gameManager != null && gameManager.PuedeAtacarAhora)
                {
                    _attackBufferTimer = 0f;
                    _ = gameManager.AtacarEnemigoAsync();
                }
            }

            if (Input.GetKeyDown(KeyCode.E) && gameManager != null)
                gameManager.EjecutarInteraccionE();
        }

        private void FixedUpdate()
        {
            if (!_controlHabilitado || _rb == null) return;
            if (damageFeedback != null && damageFeedback.EstaRecibiendoDano) return;

            if (_dashTimer > 0f)
            {
                _rb.linearVelocity = _dashDir * velocidadDash;
                return;
            }

            Vector2 targetVel = _inputDir * velocidadMaxima;
            float rate = _inputDir.sqrMagnitude > 0.01f ? acceleration : deceleration;
            _rb.linearVelocity = Vector2.MoveTowards(_rb.linearVelocity, targetVel, rate * Time.fixedDeltaTime);
        }
    }
}
