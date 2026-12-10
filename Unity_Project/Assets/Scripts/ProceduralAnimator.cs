using System.Collections;
using UnityEngine;

namespace MazmorraDeSombras
{
    /// <summary>
    /// Animador procedural por jerarquía de pivotes para héroes y enemigos articulados.
    /// Soporta respiración idle, levitación espectral, ciclo de caminata, ataque, daño y muerte.
    /// </summary>
    public class ProceduralAnimator : MonoBehaviour
    {
        [Header("Pivotes Articulados")]
        public Transform pelvis;
        public Transform torso;
        public Transform cabeza;
        public Transform hombroIzq;
        public Transform hombroDer;
        public Transform piernaIzq;
        public Transform piernaDer;
        public Transform capa;

        [Header("Opciones de Animación")]
        public bool esFlotante = false;
        public float velocidadIdle = 2.4f;
        public float amplitudIdle = 0.05f;
        public float velocidadCaminata = 9.0f;

        [Header("Modelo FBX con Animator (Ej: Boxing.fbx)")]
        public Animator animatorFBX;
        public Renderer[] renderersFBX;

        [Header("Variantes Visuales de Clase (Solo Héroe Procedural)")]
        public GameObject visualGuerrero;
        public GameObject visualMago;
        public GameObject visualPicaro;

        private Vector3 _pelvisBaseLocalPos;
        private Quaternion _torsoBaseRot;
        private Quaternion _hombroIzqBaseRot;
        private Quaternion _hombroDerBaseRot;
        private Quaternion _piernaIzqBaseRot;
        private Quaternion _piernaDerBaseRot;
        private Quaternion _capaBaseRot;

        private bool _inicializado;
        private float _velocidadActual;
        private bool _atacando;
        private bool _recibiendoDano;
        private bool _muerto;
        private float _semilla;

        private void Awake()
        {
            _semilla = Random.Range(0f, 50f);
            GuardarPosesBase();
        }

        private void GuardarPosesBase()
        {
            if (_inicializado) return;
            if (pelvis != null) _pelvisBaseLocalPos = pelvis.localPosition;
            if (torso != null) _torsoBaseRot = torso.localRotation;
            if (hombroIzq != null) _hombroIzqBaseRot = hombroIzq.localRotation;
            if (hombroDer != null) _hombroDerBaseRot = hombroDer.localRotation;
            if (piernaIzq != null) _piernaIzqBaseRot = piernaIzq.localRotation;
            if (piernaDer != null) _piernaDerBaseRot = piernaDer.localRotation;
            if (capa != null) _capaBaseRot = capa.localRotation;
            _inicializado = true;
        }

        public void SetMoveSpeed(float normalizedSpeed)
        {
            _velocidadActual = Mathf.Clamp01(normalizedSpeed);
            if (animatorFBX != null)
                animatorFBX.SetFloat("Speed", _velocidadActual);
        }

        public void SetHeroClass(string clase)
        {
            string c = string.IsNullOrEmpty(clase) ? "GUERRERO" : clase.ToUpperInvariant();

            // Si usamos el modelo FBX animado (Boxing.fbx), aplicamos tinte temático de clase
            if (animatorFBX != null)
            {
                Color tint = c == "MAGO"
                    ? new Color(0.45f, 0.58f, 1.0f, 1f)
                    : (c == "PICARO" ? new Color(0.35f, 0.78f, 0.52f, 1f) : new Color(0.86f, 0.88f, 0.94f, 1f));

                if (renderersFBX != null)
                {
                    foreach (var r in renderersFBX)
                    {
                        if (r == null) continue;
                        if (r.material.HasProperty("_BaseColor")) r.material.SetColor("_BaseColor", tint);
                        else if (r.material.HasProperty("_Color")) r.material.color = tint;
                    }
                }
                return;
            }

            if (visualGuerrero != null) visualGuerrero.SetActive(c == "GUERRERO");
            if (visualMago != null) visualMago.SetActive(c == "MAGO");
            if (visualPicaro != null) visualPicaro.SetActive(c == "PICARO");

            // Reenlazar pivotes al rig activo
            GameObject activo = c == "MAGO" ? visualMago : (c == "PICARO" ? visualPicaro : visualGuerrero);
            if (activo != null)
            {
                pelvis = activo.transform.Find("Pelvis");
                if (pelvis != null)
                {
                    torso = pelvis.Find("Torso");
                    piernaIzq = pelvis.Find("PiernaIzq");
                    piernaDer = pelvis.Find("PiernaDer");
                    if (torso != null)
                    {
                        cabeza = torso.Find("Cabeza");
                        hombroIzq = torso.Find("HombroIzq");
                        hombroDer = torso.Find("HombroDer");
                        capa = torso.Find("Capa");
                    }
                }
                _inicializado = false;
                GuardarPosesBase();
            }
        }

        public void TriggerAttack()
        {
            if (_muerto || !gameObject.activeInHierarchy) return;
            if (animatorFBX != null)
            {
                animatorFBX.SetTrigger("Attack");
                return;
            }
            StartCoroutine(CorrutinaAtaque());
        }

        public void TriggerHit()
        {
            if (!_muerto && gameObject.activeInHierarchy)
                StartCoroutine(CorrutinaDano());
        }

        public void TriggerDeath(System.Action onFinished = null)
        {
            if (_muerto) return;
            _muerto = true;
            if (gameObject.activeInHierarchy)
                StartCoroutine(CorrutinaMuerte(onFinished));
            else
                onFinished?.Invoke();
        }

        public void ResetAlive()
        {
            _muerto = false;
            _atacando = false;
            _recibiendoDano = false;
            if (pelvis != null)
            {
                pelvis.localPosition = _pelvisBaseLocalPos;
                pelvis.localRotation = Quaternion.identity;
            }
        }

        private void Update()
        {
            if (_muerto || !_inicializado) return;

            float t = Time.time + _semilla;

            // Respiración idle o levitación espectral
            if (pelvis != null)
            {
                float amp = esFlotante ? 0.16f : amplitudIdle;
                float freq = esFlotante ? 2.1f : velocidadIdle;
                float bob = Mathf.Sin(t * freq) * amp;
                float walkBob = _velocidadActual > 0.05f ? Mathf.Abs(Mathf.Sin(t * velocidadCaminata)) * 0.07f * _velocidadActual : 0f;
                pelvis.localPosition = _pelvisBaseLocalPos + new Vector3(0f, bob + walkBob, 0f);
            }

            if (torso != null && !_atacando && !_recibiendoDano)
            {
                float sway = Mathf.Sin(t * velocidadIdle * 0.8f) * (esFlotante ? 4f : 1.8f);
                torso.localRotation = _torsoBaseRot * Quaternion.Euler(sway, 0f, 0f);
            }

            // Ciclo de caminata para extremidades y capa
            float swing = Mathf.Sin(t * velocidadCaminata) * 32f * _velocidadActual;
            if (piernaIzq != null) piernaIzq.localRotation = _piernaIzqBaseRot * Quaternion.Euler(swing, 0f, 0f);
            if (piernaDer != null) piernaDer.localRotation = _piernaDerBaseRot * Quaternion.Euler(-swing, 0f, 0f);

            if (!_atacando)
            {
                float idleArm = Mathf.Sin(t * velocidadIdle) * 3.5f;
                if (hombroIzq != null) hombroIzq.localRotation = _hombroIzqBaseRot * Quaternion.Euler(-swing * 0.7f + idleArm, 0f, 0f);
                if (hombroDer != null) hombroDer.localRotation = _hombroDerBaseRot * Quaternion.Euler(swing * 0.7f - idleArm, 0f, 0f);
            }

            if (capa != null)
            {
                float capeWave = Mathf.Sin(t * (3.2f + _velocidadActual * 5f)) * (4f + _velocidadActual * 14f);
                capa.localRotation = _capaBaseRot * Quaternion.Euler(8f + _velocidadActual * 18f + capeWave, 0f, 0f);
            }
        }

        private IEnumerator CorrutinaAtaque()
        {
            _atacando = true;
            float dur = 0.28f;
            float e = 0f;

            while (e < dur)
            {
                e += Time.deltaTime;
                float p = e / dur;
                float ang = p < 0.4f ? Mathf.Lerp(0f, -65f, p / 0.4f) : Mathf.Lerp(-65f, 55f, (p - 0.4f) / 0.6f);
                if (hombroDer != null) hombroDer.localRotation = _hombroDerBaseRot * Quaternion.Euler(ang, 0f, 0f);
                if (torso != null) torso.localRotation = _torsoBaseRot * Quaternion.Euler(ang * 0.2f, -ang * 0.25f, 0f);
                yield return null;
            }

            if (hombroDer != null) hombroDer.localRotation = _hombroDerBaseRot;
            if (torso != null) torso.localRotation = _torsoBaseRot;
            _atacando = false;
        }

        private IEnumerator CorrutinaDano()
        {
            _recibiendoDano = true;
            float dur = 0.22f;
            float e = 0f;
            while (e < dur)
            {
                e += Time.deltaTime;
                float kick = Mathf.Sin((e / dur) * Mathf.PI) * -22f;
                if (torso != null) torso.localRotation = _torsoBaseRot * Quaternion.Euler(kick, 0f, 0f);
                yield return null;
            }
            if (torso != null) torso.localRotation = _torsoBaseRot;
            _recibiendoDano = false;
        }

        private IEnumerator CorrutinaMuerte(System.Action onFinished)
        {
            SpawnDeathBurst();
            float dur = 0.55f;
            float e = 0f;
            Quaternion startRot = pelvis != null ? pelvis.localRotation : Quaternion.identity;
            Quaternion endRot = startRot * Quaternion.Euler(85f, 0f, 15f);

            while (e < dur)
            {
                e += Time.deltaTime;
                float p = e / dur;
                if (pelvis != null)
                {
                    pelvis.localRotation = Quaternion.Slerp(startRot, endRot, p);
                    pelvis.localPosition = _pelvisBaseLocalPos + new Vector3(0f, -0.75f * p, 0f);
                }
                yield return null;
            }

            onFinished?.Invoke();
        }

        private void SpawnDeathBurst()
        {
            var psGO = new GameObject("VFX_Muerte");
            psGO.transform.position = transform.position + Vector3.up * 1.1f;
            var ps = psGO.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.6f;
            main.loop = false;
            main.startLifetime = 0.65f;
            main.startSpeed = 3.2f;
            main.startSize = 0.22f;
            main.startColor = esFlotante ? new Color(0.25f, 0.85f, 1f, 0.9f) : new Color(0.95f, 0.28f, 0.12f, 0.9f);
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 22) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.4f;
            Destroy(psGO, 1.5f);
        }
    }
}
