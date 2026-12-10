using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MazmorraDeSombras
{
    /// <summary>
    /// Animación de daño dedicada para el Héroe (todas las clases) y todos los Enemigos 2D:
    /// Destello blanco (0.06s) -> rojo intenso (0.16s), squash & stretch + micro-temblor horizontal (0.20s),
    /// knockback físico por Rigidbody2D, partículas pixeladas, texto flotante y vignette roja + Screen Shake en el Héroe.
    /// </summary>
    public class DamageFeedback2D : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Rigidbody2D rb;
        [SerializeField] private bool esHeroe = false;
        [SerializeField] private float fuerzaRetroceso = 6.5f;

        [Header("Feedback Extra del Héroe")]
        [SerializeField] private CameraFollow2D cameraFollow;
        [SerializeField] private Image vignetteDanoUI;

        public bool EstaRecibiendoDano { get; private set; }

        private Color _colorOriginal = Color.white;
        private Vector3 _escalaBase = Vector3.one;
        private Coroutine _corrutinaDano;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            if (spriteRenderer != null) _colorOriginal = spriteRenderer.color;
            _escalaBase = transform.localScale;
        }

        public void PlayDamageAnimation(Vector2 direccionGolpe, int cantidadDano, bool esCritico)
        {
            if (!gameObject.activeInHierarchy) return;

            if (_corrutinaDano != null) StopCoroutine(_corrutinaDano);
            _corrutinaDano = StartCoroutine(CorrutinaDano(direccionGolpe, cantidadDano, esCritico));
        }

        private IEnumerator CorrutinaDano(Vector2 dirGolpe, int dano, bool esCritico)
        {
            EstaRecibiendoDano = true;

            // 1. Knockback físico por impulso
            Vector2 dir = dirGolpe.sqrMagnitude > 0.001f ? dirGolpe.normalized : Vector2.down;
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.AddForce(dir * (esCritico ? fuerzaRetroceso * 1.45f : fuerzaRetroceso), ForceMode2D.Impulse);
            }

            // 2. Partículas pixeladas y número flotante
            SpawnHitParticles(esCritico);
            string label = esHeroe
                ? $"-{dano}"
                : (esCritico ? $"¡CRÍTICO -{dano}!" : $"-{dano}");
            FloatingDamageText.Spawn(transform.position + Vector3.up * 0.95f, label, !esHeroe && esCritico);

            // 3. Feedback extra exclusivo del Héroe (Screen Shake + Vignette roja en bordes del Canvas)
            if (esHeroe)
            {
                if (cameraFollow != null) cameraFollow.TriggerShake(0.24f, 0.20f);
                if (vignetteDanoUI != null) StartCoroutine(CorrutinaVignetteRoja());
            }

            // 4. Destello blanco (0.06s) -> rojo intenso (0.16s) + Squash & Stretch + Micro-temblor horizontal (0.20s)
            float signX = transform.localScale.x < 0f ? -1f : 1f;
            Vector3 escalaAplastada = new Vector3(1.25f * signX, 0.78f, 1f);
            Vector3 escalaNormal = new Vector3(Mathf.Abs(_escalaBase.x) * signX, _escalaBase.y, 1f);

            float durTotal = 0.22f;
            float t = 0f;
            while (t < durTotal)
            {
                t += Time.deltaTime;

                if (spriteRenderer != null)
                {
                    if (t < 0.06f) spriteRenderer.color = Color.white;
                    else spriteRenderer.color = new Color(1f, 0.2f, 0.2f, 1f);
                }

                // Squash & stretch que regresa suavemente a la escala normal
                float p = Mathf.Clamp01(t / 0.20f);
                transform.localScale = Vector3.Lerp(escalaAplastada, escalaNormal, p);

                // Micro-temblor horizontal rápido (±0.08f)
                float shakeX = Mathf.Sin(t * 75f) * 0.08f * (1f - p);
                transform.position += new Vector3(shakeX * Time.deltaTime * 25f, 0f, 0f);

                yield return null;
            }

            if (spriteRenderer != null) spriteRenderer.color = _colorOriginal;
            transform.localScale = escalaNormal;
            EstaRecibiendoDano = false;
            _corrutinaDano = null;
        }

        private IEnumerator CorrutinaVignetteRoja()
        {
            if (vignetteDanoUI == null) yield break;
            vignetteDanoUI.gameObject.SetActive(true);
            float dur = 0.22f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float alpha = Mathf.Lerp(0.45f, 0f, t / dur);
                vignetteDanoUI.color = new Color(0.95f, 0.12f, 0.14f, alpha);
                yield return null;
            }
            vignetteDanoUI.color = new Color(0.95f, 0.12f, 0.14f, 0f);
            vignetteDanoUI.gameObject.SetActive(false);
        }

        private void SpawnHitParticles(bool critico)
        {
            var go = new GameObject("VFX_HitPixels");
            go.transform.position = transform.position + new Vector3(0f, 0.2f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.duration = 0.35f;
            main.startLifetime = 0.32f;
            main.startSpeed = critico ? 4.8f : 3.2f;
            main.startSize = critico ? 0.16f : 0.11f;
            main.startColor = esHeroe
                ? new Color(1f, 0.18f, 0.18f, 0.95f)
                : (critico ? new Color(1f, 0.88f, 0.22f, 1f) : new Color(1f, 0.35f, 0.20f, 0.95f));
            var em = ps.emission;
            em.rateOverTime = 0;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, critico ? 18 : 10) });
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.22f;
            Destroy(go, 0.9f);
        }
    }
}
