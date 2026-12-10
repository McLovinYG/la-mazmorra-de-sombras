using UnityEngine;

namespace MazmorraDeSombras
{
    /// <summary>
    /// Cámara 2D cinematográfica con Vector3.SmoothDamp, look-ahead hacia donde camina el jugador
    /// y micro-vibración (Screen Shake) configurable en golpes críticos o al recibir daño.
    /// </summary>
    public class CameraFollow2D : MonoBehaviour
    {
        [Header("Seguimiento Suave")]
        [SerializeField] private Transform target;
        [SerializeField] private PlayerController2D playerController;
        [SerializeField] private float smoothTime = 0.14f;
        [SerializeField] private float lookAheadDistance = 1.2f;
        [SerializeField] private float lookAheadSmooth = 6f;

        private Vector3 _velocity = Vector3.zero;
        private Vector2 _currentLookAhead = Vector2.zero;
        private float _shakeTimer = 0f;
        private float _shakeIntensity = 0f;

        public void TriggerShake(float intensity = 0.18f, float duration = 0.16f)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        public void SnapTo(Vector2 pos)
        {
            _velocity = Vector3.zero;
            _currentLookAhead = Vector2.zero;
            transform.position = new Vector3(pos.x, pos.y, -10f);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            Vector2 desiredLook = playerController != null ? playerController.DireccionMovimientoActual * lookAheadDistance : Vector2.zero;
            _currentLookAhead = Vector2.Lerp(_currentLookAhead, desiredLook, lookAheadSmooth * Time.deltaTime);

            Vector3 desiredPos = new Vector3(target.position.x + _currentLookAhead.x, target.position.y + _currentLookAhead.y, -10f);
            Vector3 smoothed = Vector3.SmoothDamp(transform.position, desiredPos, ref _velocity, smoothTime);

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                Vector2 offset = Random.insideUnitCircle * _shakeIntensity;
                smoothed.x += offset.x;
                smoothed.y += offset.y;
                if (_shakeTimer <= 0f) _shakeIntensity = 0f;
            }

            transform.position = smoothed;
        }
    }
}
