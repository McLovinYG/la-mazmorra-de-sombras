using UnityEngine;

namespace MazmorraDeSombras
{
    /// <summary>
    /// Animación ligera estilo 16-bit retro para antorchas, braseros, cofres brillantes,
    /// y balanceo/respiración pixel-art de personajes y enemigos.
    /// </summary>
    public class RetroAnimator2D : MonoBehaviour
    {
        public enum TipoAnimacion { Antorcha, PersonajeBob, FlotanteEspectral, BrilloTesoro }

        public TipoAnimacion tipo = TipoAnimacion.Antorcha;
        [SerializeField] private float velocidad = 6f;
        [SerializeField] private float amplitud = 0.06f;

        private Vector3 _escalaBase;
        private Vector3 _posBase;
        private SpriteRenderer _sr;
        private float _semilla;

        private void Awake()
        {
            _escalaBase = transform.localScale;
            _posBase = transform.localPosition;
            _sr = GetComponent<SpriteRenderer>();
            _semilla = Random.Range(0f, 30f);
        }

        private void Update()
        {
            float t = Time.time * velocidad + _semilla;

            switch (tipo)
            {
                case TipoAnimacion.Antorcha:
                    float flick = 1f + Mathf.Sin(t * 2.2f) * 0.08f + Mathf.Cos(t * 3.7f) * 0.05f;
                    transform.localScale = new Vector3(_escalaBase.x * flick, _escalaBase.y * (2f - flick * 0.92f), 1f);
                    if (_sr != null)
                        _sr.color = Color.Lerp(new Color(1f, 0.85f, 0.65f), Color.white, (Mathf.Sin(t * 2.5f) + 1f) * 0.5f);
                    break;

                case TipoAnimacion.PersonajeBob:
                    float bob = Mathf.Abs(Mathf.Sin(t)) * amplitud;
                    transform.localScale = new Vector3(_escalaBase.x * (1f + bob * 0.4f), _escalaBase.y * (1f - bob * 0.35f), 1f);
                    break;

                case TipoAnimacion.FlotanteEspectral:
                    float f = Mathf.Sin(t * 0.7f) * 0.14f;
                    transform.localPosition = _posBase + new Vector3(0f, f, 0f);
                    break;

                case TipoAnimacion.BrilloTesoro:
                    if (_sr != null)
                    {
                        float g = 0.85f + Mathf.Sin(t) * 0.15f;
                        _sr.color = new Color(1f, g, 0.75f + g * 0.25f, 1f);
                    }
                    break;
            }
        }
    }
}
