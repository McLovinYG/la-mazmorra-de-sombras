using UnityEngine;

namespace MazmorraDeSombras
{
    /// <summary>
    /// Efecto ligero de parpadeo realista para las antorchas de la mazmorra.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class TorchFlicker : MonoBehaviour
    {
        [SerializeField] private float intensidadBase = 2.6f;
        [SerializeField] private float variacionIntensidad = 0.55f;
        [SerializeField] private float velocidadParpadeo = 7.5f;

        private Light _luz;
        private float _semilla;

        private void Awake()
        {
            _luz = GetComponent<Light>();
            _semilla = Random.Range(0f, 100f);
        }

        private void Update()
        {
            if (_luz == null) return;
            float ruido = Mathf.PerlinNoise(_semilla, Time.time * velocidadParpadeo);
            _luz.intensity = intensidadBase + (ruido - 0.5f) * 2f * variacionIntensidad;
        }
    }
}
