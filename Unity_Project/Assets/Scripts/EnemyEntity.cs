using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MazmorraDeSombras
{
    /// <summary>
    /// Entidad enemiga articulada con Máquina de Estados IA completa:
    /// Idle -> Perseguir -> Atacar -> Regresar -> Muerto.
    /// Usa CharacterController.Move() respetando colisiones y límites de sala.
    /// </summary>
    public class EnemyEntity : MonoBehaviour
    {
        public enum EstadoIA { Idle, Perseguir, Atacar, Regresar, Muerto }

        [Header("Identidad MySQL")]
        public int idEnemigo = 1;
        public int salaId = 2;
        public string nombreEnemigo = "Esqueleto Vigilante";

        [Header("Salud y Combate")]
        public int puntosVidaActual = 45;
        public int puntosVidaMax = 45;
        public int danoAtaque = 9;

        [Header("Parámetros de IA")]
        public float radioAggro = 9.0f;
        public float distanciaAbandono = 13.0f;
        public float rangoAtaque = 2.4f;
        public float velocidadMovimiento = 3.2f;
        public float cooldownAtaque = 2.2f;
        public bool ataqueADistanciaMagico = false;
        public Vector3 centroSala;
        public float limiteMitadSala = 6.2f;

        [Header("Referencias")]
        [SerializeField] private Slider barraVidaWorld;
        [SerializeField] private Text textoNombreWorld;
        [SerializeField] private Text textoPromptTarget;
        [SerializeField] private GameObject anilloObjetivoSuelo;
        [SerializeField] private ProceduralAnimator animatorProcedural;
        [SerializeField] private UnityGameManager gameManager;
        [SerializeField] private Transform jugadorTransform;

        private CharacterController _cc;
        private Renderer[] _renderers;
        private Color[] _coloresOriginales;
        private Vector3 _posicionOrigen;
        private EstadoIA _estado = EstadoIA.Idle;
        private float _ultimoGolpeTime = -10f;
        private float _velocidadY = 0f;
        private bool _esObjetivo;

        public bool EstaVivo => gameObject.activeInHierarchy && puntosVidaActual > 0 && _estado != EstadoIA.Muerto;

        private void Awake()
        {
            _posicionOrigen = transform.position;
            if (centroSala == Vector3.zero) centroSala = new Vector3(transform.position.x, 0f, transform.position.z);

            _cc = GetComponent<CharacterController>();
            if (animatorProcedural == null) animatorProcedural = GetComponent<ProceduralAnimator>();

            _renderers = GetComponentsInChildren<Renderer>(true);
            _coloresOriginales = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i].sharedMaterial == null || _renderers[i] is ParticleSystemRenderer) continue;
                if (_renderers[i].material.HasProperty("_BaseColor"))
                    _coloresOriginales[i] = _renderers[i].material.GetColor("_BaseColor");
                else if (_renderers[i].material.HasProperty("_Color"))
                    _coloresOriginales[i] = _renderers[i].material.color;
            }
        }

        private void Start()
        {
            ActualizarUI();
            SetTargeted(false);
        }

        private void Update()
        {
            // Orientar UI flotante a la cámara
            if (barraVidaWorld != null && Camera.main != null)
            {
                barraVidaWorld.transform.parent.LookAt(Camera.main.transform);
                barraVidaWorld.transform.parent.Rotate(0f, 180f, 0f);
            }

            // Pulso del anillo objetivo
            if (_esObjetivo && anilloObjetivoSuelo != null)
            {
                float pulso = 1f + Mathf.Sin(Time.time * 5f) * 0.07f;
                anilloObjetivoSuelo.transform.localScale = new Vector3(1.65f * pulso, 0.03f, 1.65f * pulso);
            }

            if (!EstaVivo || gameManager == null || !gameManager.PuedeEnemigoActuar(salaId) || jugadorTransform == null)
            {
                if (animatorProcedural != null) animatorProcedural.SetMoveSpeed(0f);
                return;
            }

            ActualizarMaquinaEstadosIA();
        }

        private void ActualizarMaquinaEstadosIA()
        {
            float distJugador = Vector3.Distance(transform.position, jugadorTransform.position);
            float distOrigen = Vector3.Distance(transform.position, _posicionOrigen);

            switch (_estado)
            {
                case EstadoIA.Idle:
                    if (animatorProcedural != null) animatorProcedural.SetMoveSpeed(0f);
                    if (distJugador <= radioAggro)
                        _estado = EstadoIA.Perseguir;
                    break;

                case EstadoIA.Perseguir:
                    if (distJugador > distanciaAbandono)
                    {
                        _estado = EstadoIA.Regresar;
                        break;
                    }
                    if (distJugador <= rangoAtaque)
                    {
                        _estado = EstadoIA.Atacar;
                        break;
                    }
                    MoverHacia(jugadorTransform.position, velocidadMovimiento);
                    break;

                case EstadoIA.Atacar:
                    if (animatorProcedural != null) animatorProcedural.SetMoveSpeed(0f);
                    RotarHacia(jugadorTransform.position);

                    if (distJugador > rangoAtaque + 0.6f)
                    {
                        _estado = distJugador <= distanciaAbandono ? EstadoIA.Perseguir : EstadoIA.Regresar;
                        break;
                    }

                    if (Time.time - _ultimoGolpeTime >= cooldownAtaque)
                    {
                        _ultimoGolpeTime = Time.time;
                        EjecutarAtaqueEnemigo();
                    }
                    break;

                case EstadoIA.Regresar:
                    if (distJugador <= radioAggro * 0.8f)
                    {
                        _estado = EstadoIA.Perseguir;
                        break;
                    }
                    if (distOrigen <= 0.45f)
                    {
                        _estado = EstadoIA.Idle;
                        if (animatorProcedural != null) animatorProcedural.SetMoveSpeed(0f);
                        break;
                    }
                    MoverHacia(_posicionOrigen, velocidadMovimiento * 0.9f);
                    break;
            }
        }

        private void MoverHacia(Vector3 destino, float vel)
        {
            Vector3 dir = destino - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return;

            Vector3 dirNorm = dir.normalized;
            RotarHacia(destino);

            // Verificar que el próximo paso no saque al enemigo de los límites de su sala
            Vector3 paso = dirNorm * (vel * Time.deltaTime);
            Vector3 sigPos = transform.position + paso;
            if (Mathf.Abs(sigPos.x - centroSala.x) > limiteMitadSala || Mathf.Abs(sigPos.z - centroSala.z) > limiteMitadSala)
            {
                if (animatorProcedural != null) animatorProcedural.SetMoveSpeed(0f);
                return;
            }

            if (_cc != null && _cc.enabled)
            {
                if (_cc.isGrounded && _velocidadY < 0f) _velocidadY = -2f;
                else _velocidadY += -9.81f * Time.deltaTime;
                _cc.Move(dirNorm * (vel * Time.deltaTime) + Vector3.up * (_velocidadY * Time.deltaTime));
            }
            else
            {
                transform.position += paso;
            }

            if (animatorProcedural != null) animatorProcedural.SetMoveSpeed(0.85f);
        }

        private void RotarHacia(Vector3 objetivo)
        {
            Vector3 dir = objetivo - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, rot, 9f * Time.deltaTime);
            }
        }

        private void EjecutarAtaqueEnemigo()
        {
            if (animatorProcedural != null) animatorProcedural.TriggerAttack();
            if (ataqueADistanciaMagico && jugadorTransform != null)
                StartCoroutine(EfectoProyectilMagico(transform.position + Vector3.up * 1.4f, jugadorTransform.position + Vector3.up * 1.1f));

            if (gameManager != null)
                _ = gameManager.RecibirDanoEnemigoAsync(nombreEnemigo, danoAtaque);
        }

        private IEnumerator EfectoProyectilMagico(Vector3 origen, Vector3 destino)
        {
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "Proyectil_Espectral";
            Destroy(orb.GetComponent<Collider>());
            orb.transform.localScale = Vector3.one * 0.28f;
            orb.transform.position = origen;
            var r = orb.GetComponent<Renderer>();
            if (r != null) r.material.color = new Color(0.2f, 0.9f, 1f);

            float dur = 0.22f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                if (orb != null) orb.transform.position = Vector3.Lerp(origen, destino, t / dur);
                yield return null;
            }
            if (orb != null) Destroy(orb);
        }

        public void SetTargeted(bool targeted)
        {
            _esObjetivo = targeted && EstaVivo;
            if (anilloObjetivoSuelo != null) anilloObjetivoSuelo.SetActive(_esObjetivo);
            if (textoPromptTarget != null)
            {
                textoPromptTarget.gameObject.SetActive(_esObjetivo);
                if (_esObjetivo)
                    textoPromptTarget.text = $"[ESPACIO / F / Atacar] Atacar a {nombreEnemigo}";
            }
        }

        public void MostrarFeedbackImpacto(int dano, bool esCritico)
        {
            if (animatorProcedural != null) animatorProcedural.TriggerHit();
            StartCoroutine(FlashDano());
            SpawnChispasImpacto(esCritico);

            string etiqueta = esCritico ? $"¡CRÍTICO -{dano}!" : $"-{dano}";
            FloatingDamageText.Spawn(transform.position + Vector3.up * 2.1f, etiqueta, esCritico);
        }

        public void SincronizarSalud(int hpActual, int hpMax)
        {
            puntosVidaActual = Mathf.Max(0, hpActual);
            puntosVidaMax = Mathf.Max(1, hpMax);
            ActualizarUI();

            if (puntosVidaActual <= 0)
            {
                _estado = EstadoIA.Muerto;
                SetTargeted(false);
                if (_cc != null) _cc.enabled = false;
                if (gameObject.activeSelf)
                {
                    if (animatorProcedural != null)
                        animatorProcedural.TriggerDeath(() => gameObject.SetActive(false));
                    else
                        gameObject.SetActive(false);
                }
            }
            else if (!gameObject.activeSelf)
            {
                _estado = EstadoIA.Idle;
                gameObject.SetActive(true);
                if (_cc != null) _cc.enabled = true;
                if (animatorProcedural != null) animatorProcedural.ResetAlive();
            }
        }

        private void ActualizarUI()
        {
            if (textoNombreWorld != null)
                textoNombreWorld.text = $"{nombreEnemigo} ({puntosVidaActual}/{puntosVidaMax})";

            if (barraVidaWorld != null)
            {
                barraVidaWorld.maxValue = puntosVidaMax;
                barraVidaWorld.value = puntosVidaActual;
            }
        }

        private void SpawnChispasImpacto(bool critico)
        {
            var go = new GameObject("VFX_Impacto");
            go.transform.position = transform.position + Vector3.up * 1.2f;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.duration = 0.4f;
            main.startLifetime = 0.35f;
            main.startSpeed = critico ? 4.8f : 3.2f;
            main.startSize = critico ? 0.16f : 0.11f;
            main.startColor = critico ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 0.32f, 0.14f);
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, critico ? 24 : 12) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;
            Destroy(go, 1.0f);
        }

        private IEnumerator FlashDano()
        {
            foreach (var r in _renderers)
            {
                if (r == null || r is ParticleSystemRenderer) continue;
                if (anilloObjetivoSuelo != null && r.gameObject == anilloObjetivoSuelo) continue;
                if (r.material.HasProperty("_BaseColor")) r.material.SetColor("_BaseColor", Color.red);
                else if (r.material.HasProperty("_Color")) r.material.color = Color.red;
            }

            yield return new WaitForSeconds(0.16f);

            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null || _renderers[i] is ParticleSystemRenderer) continue;
                if (anilloObjetivoSuelo != null && _renderers[i].gameObject == anilloObjetivoSuelo) continue;
                if (_renderers[i].material.HasProperty("_BaseColor"))
                    _renderers[i].material.SetColor("_BaseColor", _coloresOriginales[i]);
                else if (_renderers[i].material.HasProperty("_Color"))
                    _renderers[i].material.color = _coloresOriginales[i];
            }
        }
    }
}
