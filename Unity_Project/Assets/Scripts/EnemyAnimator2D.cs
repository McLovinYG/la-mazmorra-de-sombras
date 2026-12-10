using System.Collections;
using UnityEngine;

namespace MazmorraDeSombras
{
    /// <summary>
    /// Controlador de animación multiframe 2D (Idle_0..3, Walk_0..3, Attack_0..2)
    /// con squash & stretch, polvo bajo los pies, telegrafiado de ataque (!) y feedback de daño/muerte.
    /// </summary>
    public class EnemyAnimator2D : MonoBehaviour
    {
        [Header("Secuencias de Fotogramas Pixel-Art")]
        public Sprite[] idleFrames;
        public Sprite[] walkFrames;
        public Sprite[] attackFrames;

        [Header("Referencias")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Rigidbody2D rb;
        [SerializeField] private DamageFeedback2D damageFeedback;
        [SerializeField] private GameObject iconoAlertaTelegraph;
        [SerializeField] private bool esFlotante = false;

        [Header("Parámetros")]
        [SerializeField] private float fpsIdle = 5.5f;
        [SerializeField] private float fpsWalk = 10f;
        [SerializeField] private float fpsAttack = 14f;

        private Vector3 _escalaBase = Vector3.one;
        private Color _colorBase = Color.white;
        private float _animTimer = 0f;
        private float _dustTimer = 0f;
        private bool _enAccionEspecial = false;
        private float _facingSign = 1f;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            if (damageFeedback == null) damageFeedback = GetComponent<DamageFeedback2D>();
            _escalaBase = transform.localScale;
            if (spriteRenderer != null) _colorBase = spriteRenderer.color;
            if (iconoAlertaTelegraph != null) iconoAlertaTelegraph.SetActive(false);
        }

        public void SetFrames(Sprite[] idle, Sprite[] walk, Sprite[] attack)
        {
            idleFrames = idle;
            walkFrames = walk;
            attackFrames = attack;
            if (spriteRenderer != null && idleFrames != null && idleFrames.Length > 0)
                spriteRenderer.sprite = idleFrames[0];
        }

        private void Update()
        {
            if (spriteRenderer == null || _enAccionEspecial) return;
            if (damageFeedback != null && damageFeedback.EstaRecibiendoDano) return;

            Vector2 vel = rb != null ? rb.linearVelocity : Vector2.zero;
            float speed = vel.magnitude;
            bool moving = speed > 0.25f;

            // Giro suave de escala X e inclinación Z según movimiento horizontal
            if (Mathf.Abs(vel.x) > 0.15f) _facingSign = vel.x < 0f ? -1f : 1f;
            float targetScaleX = _escalaBase.x * _facingSign;
            float smoothScaleX = Mathf.Lerp(transform.localScale.x, targetScaleX, 14f * Time.deltaTime);

            float tiltZ = moving ? Mathf.Clamp(-vel.x * 1.1f, -6f, 6f) : 0f;
            Quaternion targetRot = Quaternion.Euler(0f, 0f, tiltZ);
            transform.localRotation = Quaternion.Lerp(transform.localRotation, targetRot, 12f * Time.deltaTime);

            // Squash & stretch orgánico
            float breath = moving
                ? Mathf.Abs(Mathf.Sin(Time.time * 12f)) * 0.08f
                : Mathf.Sin(Time.time * 3.5f) * 0.04f;
            transform.localScale = new Vector3(smoothScaleX, _escalaBase.y * (1f + breath), 1f);

            // Selección de fotograma
            _animTimer += Time.deltaTime * (moving ? fpsWalk * Mathf.Clamp(speed / 3.5f, 0.7f, 1.5f) : fpsIdle);
            Sprite[] activeSet = (moving && walkFrames != null && walkFrames.Length > 0) ? walkFrames : idleFrames;
            if (activeSet != null && activeSet.Length > 0)
            {
                int idx = Mathf.FloorToInt(_animTimer) % activeSet.Length;
                spriteRenderer.sprite = activeSet[idx];
            }

            // Polvo sutil bajo los pies al correr/perseguir
            if (moving && !esFlotante)
            {
                _dustTimer += Time.deltaTime;
                if (_dustTimer >= 0.22f)
                {
                    _dustTimer = 0f;
                    SpawnFootDust();
                }
            }
        }

        public void TriggerAttackAnim()
        {
            if (gameObject.activeInHierarchy)
                StartCoroutine(CorrutinaAtaqueRapido());
        }

        public IEnumerator PlayTelegraphAndLunge(Vector2 dirObjetivo, float telegraphDur = 0.35f)
        {
            _enAccionEspecial = true;
            if (iconoAlertaTelegraph != null) iconoAlertaTelegraph.SetActive(true);

            Vector3 posOriginal = transform.position;
            Vector3 retroceso = posOriginal - (Vector3)(dirObjetivo.normalized * 0.28f);

            // Fase de anticipación (0.35s): retroceso + destello ámbar/rojo
            float t = 0f;
            while (t < telegraphDur)
            {
                t += Time.deltaTime;
                float p = t / telegraphDur;
                transform.position = Vector3.Lerp(posOriginal, retroceso, p);
                if (spriteRenderer != null)
                    spriteRenderer.color = Color.Lerp(new Color(1f, 0.72f, 0.16f), new Color(1f, 0.22f, 0.16f), Mathf.PingPong(t * 14f, 1f));
                if (attackFrames != null && attackFrames.Length > 0 && spriteRenderer != null)
                    spriteRenderer.sprite = attackFrames[0];
                yield return null;
            }

            if (iconoAlertaTelegraph != null) iconoAlertaTelegraph.SetActive(false);
            if (spriteRenderer != null) spriteRenderer.color = _colorBase;

            // Embestida rápida hacia adelante
            Vector3 embestida = posOriginal + (Vector3)(dirObjetivo.normalized * 0.42f);
            float lungeDur = 0.14f;
            t = 0f;
            while (t < lungeDur)
            {
                t += Time.deltaTime;
                float p = t / lungeDur;
                transform.position = Vector3.Lerp(retroceso, embestida, p);
                if (attackFrames != null && attackFrames.Length > 1 && spriteRenderer != null)
                    spriteRenderer.sprite = attackFrames[Mathf.Min(attackFrames.Length - 1, 1 + Mathf.FloorToInt(p * (attackFrames.Length - 1)))];
                yield return null;
            }

            _enAccionEspecial = false;
        }

        public void PlayHitFlash()
        {
            if (gameObject.activeInHierarchy)
                StartCoroutine(CorrutinaHitFlash());
        }

        public void SpawnDeathParticles()
        {
            var go = new GameObject("VFX_MuertePixel");
            go.transform.position = transform.position;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.duration = 0.5f;
            main.startLifetime = 0.45f;
            main.startSpeed = 3.6f;
            main.startSize = 0.16f;
            main.startColor = esFlotante ? new Color(0.35f, 0.90f, 1f) : new Color(0.96f, 0.28f, 0.18f);
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 20) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.3f;
            Destroy(go, 1.2f);
        }

        private IEnumerator CorrutinaAtaqueRapido()
        {
            _enAccionEspecial = true;
            if (attackFrames != null && attackFrames.Length > 0 && spriteRenderer != null)
            {
                float step = 1f / fpsAttack;
                for (int i = 0; i < attackFrames.Length; i++)
                {
                    spriteRenderer.sprite = attackFrames[i];
                    yield return new WaitForSeconds(step);
                }
            }
            else
            {
                yield return new WaitForSeconds(0.15f);
            }
            _enAccionEspecial = false;
        }

        private IEnumerator CorrutinaHitFlash()
        {
            if (spriteRenderer == null) yield break;
            spriteRenderer.color = Color.white;
            yield return new WaitForSeconds(0.06f);
            spriteRenderer.color = new Color(1f, 0.20f, 0.22f);
            yield return new WaitForSeconds(0.06f);
            spriteRenderer.color = _colorBase;
        }

        private void SpawnFootDust()
        {
            var go = new GameObject("Dust");
            go.transform.position = transform.position + new Vector3(0f, -0.38f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.duration = 0.25f;
            main.startLifetime = 0.28f;
            main.startSpeed = 0.6f;
            main.startSize = 0.11f;
            main.startColor = new Color(0.75f, 0.78f, 0.85f, 0.45f);
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 3) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.12f;
            Destroy(go, 0.6f);
        }
    }
}
