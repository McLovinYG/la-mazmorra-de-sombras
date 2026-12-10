using System.Collections;
using UnityEngine;

namespace MazmorraDeSombras
{
    /// <summary>
    /// Enemigo 2D con IA de estados (Idle -> Perseguir -> PreparandoAtaque [Telegrafiado 0.35s] -> Atacar -> Regresar -> Muerto),
    /// animaciones multiframe, knockback suave por fuerza física y explosión de partículas al morir.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class EnemyAI2D : MonoBehaviour
    {
        public enum EstadoIA { Idle, Perseguir, PreparandoAtaque, Regresar, Muerto }

        [Header("Identidad MySQL")]
        public int idEnemigo = 1;
        public int salaId = 2;
        public string nombreEnemigo = "Esqueleto Vigilante";

        [Header("Salud y Combate")]
        public int puntosVidaActual = 45;
        public int puntosVidaMax = 45;
        public int danoAtaque = 9;

        [Header("IA 2D")]
        public float radioAggro = 6.5f;
        public float distanciaAbandono = 10.5f;
        public float rangoAtaque = 1.75f;
        public float velocidadMovimiento = 2.9f;
        public float cooldownAtaque = 2.1f;
        public Vector2 centroSala;
        public float limiteMitadSala = 5.4f;

        [Header("Referencias Visuales")]
        [SerializeField] private EnemyAnimator2D enemyAnimator;
        [SerializeField] private DamageFeedback2D damageFeedback;
        [SerializeField] private GameObject anilloObjetivo;
        [SerializeField] private Transform barraVidaFill;
        [SerializeField] private GameManager2D gameManager;
        [SerializeField] private Transform jugadorTransform;

        private Rigidbody2D _rb;
        private Vector2 _origen;
        private EstadoIA _estado = EstadoIA.Idle;
        private float _ultimoAtaqueTime = -10f;
        private float _knockbackHasta = 0f;

        public bool EstaVivo => gameObject.activeInHierarchy && puntosVidaActual > 0 && _estado != EstadoIA.Muerto;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.linearDamping = 6f;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            _origen = transform.position;
            if (enemyAnimator == null) enemyAnimator = GetComponent<EnemyAnimator2D>();
            if (damageFeedback == null) damageFeedback = GetComponent<DamageFeedback2D>();
        }

        private void Start()
        {
            ActualizarBarraVida();
            SetTargeted(false);
        }

        private void FixedUpdate()
        {
            if (!EstaVivo || Time.time < _knockbackHasta || _estado == EstadoIA.PreparandoAtaque) return;
            if (damageFeedback != null && damageFeedback.EstaRecibiendoDano) return;

            if (gameManager == null || !gameManager.PuedeEnemigoActuar(salaId) || jugadorTransform == null)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }

            float distJug = Vector2.Distance(_rb.position, jugadorTransform.position);
            float distOri = Vector2.Distance(_rb.position, _origen);

            switch (_estado)
            {
                case EstadoIA.Idle:
                    _rb.linearVelocity = Vector2.zero;
                    if (distJug <= radioAggro) _estado = EstadoIA.Perseguir;
                    break;

                case EstadoIA.Perseguir:
                    if (distJug > distanciaAbandono) { _estado = EstadoIA.Regresar; break; }
                    if (distJug <= rangoAtaque)
                    {
                        _rb.linearVelocity = Vector2.zero;
                        if (Time.time - _ultimoAtaqueTime >= cooldownAtaque)
                            StartCoroutine(SecuenciaAtaqueTelegrafiado());
                        break;
                    }
                    MoverHacia(jugadorTransform.position, velocidadMovimiento);
                    break;

                case EstadoIA.Regresar:
                    if (distJug <= radioAggro * 0.8f) { _estado = EstadoIA.Perseguir; break; }
                    if (distOri <= 0.35f) { _estado = EstadoIA.Idle; _rb.linearVelocity = Vector2.zero; break; }
                    MoverHacia(_origen, velocidadMovimiento * 0.85f);
                    break;
            }
        }

        private IEnumerator SecuenciaAtaqueTelegrafiado()
        {
            _estado = EstadoIA.PreparandoAtaque;
            _ultimoAtaqueTime = Time.time;
            _rb.linearVelocity = Vector2.zero;

            Vector2 dir = jugadorTransform != null
                ? ((Vector2)jugadorTransform.position - _rb.position).normalized
                : Vector2.down;

            // Fase de anticipación de 0.35s + embestida visual
            if (enemyAnimator != null)
                yield return StartCoroutine(enemyAnimator.PlayTelegraphAndLunge(dir, 0.35f));
            else
                yield return new WaitForSeconds(0.35f);

            // Solo impacta si sigue vivo y el jugador sigue dentro de rango ampliado
            if (EstaVivo && jugadorTransform != null && gameManager != null)
            {
                float distFinal = Vector2.Distance(_rb.position, jugadorTransform.position);
                if (distFinal <= rangoAtaque + 0.9f)
                {
                    Vector2 dirGolpe = ((Vector2)jugadorTransform.position - _rb.position).normalized;
                    _ = gameManager.RecibirDanoEnemigoAsync(nombreEnemigo, danoAtaque, dirGolpe);
                }
            }

            if (EstaVivo) _estado = EstadoIA.Perseguir;
        }

        private void MoverHacia(Vector2 destino, float vel)
        {
            Vector2 dir = destino - _rb.position;
            if (dir.sqrMagnitude < 0.01f) { _rb.linearVelocity = Vector2.zero; return; }
            Vector2 dirNorm = dir.normalized;

            Vector2 next = _rb.position + dirNorm * (vel * Time.fixedDeltaTime);
            if (Mathf.Abs(next.x - centroSala.x) > limiteMitadSala || Mathf.Abs(next.y - centroSala.y) > limiteMitadSala)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }

            _rb.linearVelocity = Vector2.MoveTowards(_rb.linearVelocity, dirNorm * vel, 28f * Time.fixedDeltaTime);
        }

        public void SetTargeted(bool targeted)
        {
            if (anilloObjetivo != null) anilloObjetivo.SetActive(targeted && EstaVivo);
        }

        public void RecibirImpactoVisual(Vector2 origenGolpe, int dano, bool esCritico)
        {
            Vector2 pushDir = ((Vector2)transform.position - origenGolpe).normalized;
            _knockbackHasta = Time.time + 0.22f;

            if (damageFeedback == null) damageFeedback = GetComponent<DamageFeedback2D>();
            if (damageFeedback != null)
            {
                damageFeedback.PlayDamageAnimation(pushDir, dano, esCritico);
            }
            else
            {
                if (_rb != null)
                {
                    _rb.linearVelocity = Vector2.zero;
                    _rb.AddForce(pushDir * (esCritico ? 9.5f : 6.0f), ForceMode2D.Impulse);
                }
                if (enemyAnimator != null) enemyAnimator.PlayHitFlash();
                string label = esCritico ? $"¡CRÍTICO -{dano}!" : $"-{dano}";
                FloatingDamageText.Spawn(transform.position + Vector3.up * 0.9f, label, esCritico);
            }
        }

        public void SincronizarSalud(int hpActual, int hpMax)
        {
            puntosVidaActual = Mathf.Max(0, hpActual);
            puntosVidaMax = Mathf.Max(1, hpMax);
            ActualizarBarraVida();

            if (puntosVidaActual <= 0)
            {
                if (_estado != EstadoIA.Muerto && enemyAnimator != null)
                    enemyAnimator.SpawnDeathParticles();

                _estado = EstadoIA.Muerto;
                SetTargeted(false);
                if (_rb != null) _rb.linearVelocity = Vector2.zero;
                gameObject.SetActive(false);
            }
            else if (!gameObject.activeSelf)
            {
                _estado = EstadoIA.Idle;
                gameObject.SetActive(true);
            }
        }

        private void ActualizarBarraVida()
        {
            if (barraVidaFill == null) return;
            float ratio = Mathf.Clamp01((float)puntosVidaActual / Mathf.Max(1, puntosVidaMax));
            barraVidaFill.localScale = new Vector3(ratio, 1f, 1f);
        }
    }
}
