using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace GatoGame
{
    /// <summary>
    /// Inteligencia artificial 3D para enemigos tipo Gato sobre plataformas fijas.
    /// Usa NavMeshAgent + NavMeshLink (com.unity.ai.navigation) para perseguir, saltar parabólicamente y atacar al jugador.
    /// Se desactiva automáticamente si el enemigo no es EnemyType.Cat.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(EnemyIdentity))]
    public class CatPlatformAI : MonoBehaviour
    {
        [Header("Objetivo")]
        [Tooltip("Transform del jugador. Si se deja vacío, se buscará automáticamente por el tag 'Player'.")]
        [SerializeField] private Transform target;

        [Header("Detección y Persecución")]
        [Tooltip("Distancia máxima (en metros) a la que el gato detecta y persigue al jugador.")]
        [SerializeField] private float chaseRange = 45f;

        [Tooltip("Intervalo (en segundos) para recalcular el destino del NavMeshAgent y evitar sobrecarga.")]
        [SerializeField] private float destinationUpdateInterval = 0.15f;

        [Tooltip("Velocidad de giro suave al encarar al jugador para atacar.")]
        [SerializeField] private float rotationSpeed = 10f;

        [Tooltip("Corrección de rotación en Y (grados) si el frente del modelo 3D no apunta hacia +Z.")]
        [SerializeField] private float modelYawOffset = 180f;

        [Header("Salto en Plataformas (NavMeshLink)")]
        [Tooltip("Duración base (en segundos) del salto parabólico al cruzar un NavMeshLink.")]
        [SerializeField] private float jumpDuration = 0.55f;

        [Tooltip("Altura adicional del arco parabólico durante el salto entre plataformas.")]
        [SerializeField] private float jumpArcHeight = 1.6f;

        [Header("Combate")]
        [Tooltip("Distancia horizontal (en metros) a la que el gato se detiene y ataca al jugador.")]
        [SerializeField] private float attackRange = 2.0f;

        [Tooltip("Diferencia máxima de altura (en metros) permitida para poder golpear al jugador.")]
        [SerializeField] private float maxAttackHeightDiff = 1.4f;

        [Tooltip("Daño aplicado al jugador en cada ataque.")]
        [SerializeField] private float attackDamage = 8f;

        [Tooltip("Tiempo de espera (en segundos) entre ataques consecutivos.")]
        [SerializeField] private float attackCooldown = 1.1f;

        [Header("Patrulla / Divagar")]
        [Tooltip("Radio (en metros) para elegir puntos aleatorios al divagar cuando el jugador está fuera de chaseRange.")]
        [SerializeField] private float wanderRadius = 18f;

        [Tooltip("Tiempo máximo (en segundos) antes de elegir un nuevo destino aleatorio al divagar.")]
        [SerializeField] private float wanderInterval = 3.5f;

        [Header("Límites del Mapa")]
        [SerializeField] private float mapHalfExtent = 60f;

        private NavMeshAgent _agent;
        private EnemyIdentity _identity;
        private Animator _animator;
        private ComponenteVida _selfHealth;
        private ComponenteVida _targetHealth;

        private bool _isCatActive;
        private bool _isJumping;
        private float _nextAttackTime;
        private float _nextDestinationUpdateTime;
        private float _nextWanderTime;

        private static readonly int IsRunningHash = Animator.StringToHash("IsRunning");
        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int JumpHash = Animator.StringToHash("Jump");

        private void Awake()
        {
            _identity = GetComponent<EnemyIdentity>();
            _agent = GetComponent<NavMeshAgent>();
            _animator = GetComponentInChildren<Animator>();
            _selfHealth = GetComponent<ComponenteVida>();

            if (_identity == null || !_identity.IsCat)
            {
                _isCatActive = false;
                OnNonCatEnemyDetected();
                enabled = false;
                return;
            }

            _isCatActive = true;
            _agent.autoTraverseOffMeshLink = false;
            _agent.updateRotation = false;
        }

        public void ConfigurarEstadisticas(float velocidad, float dano, float alcance)
        {
            if (_agent == null) _agent = GetComponent<NavMeshAgent>();
            if (_agent != null)
            {
                _agent.speed = velocidad;
                _agent.stoppingDistance = Mathf.Min(_agent.stoppingDistance, Mathf.Max(0.8f, alcance - 0.3f));
            }
            attackDamage = dano;
            attackRange = alcance;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            _isJumping = false;
        }

        private void Start()
        {
            if (!_isCatActive) return;
            ResolverObjetivo();
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (_selfHealth != null && _selfHealth.EstaMuerto) return;
            if (!_isCatActive || _agent == null || !_agent.enabled || !_agent.isOnNavMesh) return;
            if (_isJumping) return;

            if (_agent.isOnOffMeshLink)
            {
                StartCoroutine(RealizarSaltoParabolico());
                return;
            }

            if (target == null || !target.gameObject.activeInHierarchy)
            {
                ResolverObjetivo();
                if (target == null || !target.gameObject.activeInHierarchy)
                {
                    DetenerYEsperar();
                    return;
                }
            }

            Vector3 haciaObjetivo = target.position - transform.position;
            float diferenciaAltura = Mathf.Abs(haciaObjetivo.y);
            Vector3 haciaHorizontal = new Vector3(haciaObjetivo.x, 0f, haciaObjetivo.z);
            float distanciaHorizontal = haciaHorizontal.magnitude;

            if (distanciaHorizontal > chaseRange)
            {
                PatrullarPorElMapa();
                return;
            }

            if (distanciaHorizontal <= attackRange && diferenciaAltura <= maxAttackHeightDiff)
            {
                _agent.isStopped = true;
                ActualizarAnimacionCorrer(false);
                GirarSuavementeHacia(haciaHorizontal);

                if (Time.time >= _nextAttackTime)
                {
                    EjecutarAtaque();
                }
                return;
            }

            _agent.isStopped = false;
            Vector3 velHorizontal = new Vector3(_agent.velocity.x, 0f, _agent.velocity.z);
            bool corriendo = velHorizontal.sqrMagnitude > 0.05f;
            ActualizarAnimacionCorrer(corriendo);
            if (corriendo)
            {
                GirarSuavementeHacia(velHorizontal);
            }

            if (Time.time >= _nextDestinationUpdateTime)
            {
                _nextDestinationUpdateTime = Time.time + destinationUpdateInterval;
                _agent.SetDestination(target.position);
            }
        }

        private IEnumerator RealizarSaltoParabolico()
        {
            if (_agent == null || !_agent.enabled || !_agent.isOnOffMeshLink)
            {
                _isJumping = false;
                yield break;
            }

            OffMeshLinkData linkData = _agent.currentOffMeshLinkData;
            if (!linkData.valid)
            {
                if (_agent.isOnOffMeshLink)
                {
                    _agent.CompleteOffMeshLink();
                }
                _agent.isStopped = false;
                _isJumping = false;
                yield break;
            }

            _isJumping = true;
            _agent.isStopped = true;
            ActualizarAnimacionCorrer(false);
            if (_animator != null)
            {
                _animator.SetTrigger(JumpHash);
            }

            Vector3 inicio = transform.position;
            Vector3 fin = linkData.endPos + Vector3.up * _agent.baseOffset;

            Vector3 direccionSalto = new Vector3(fin.x - inicio.x, 0f, fin.z - inicio.z);
            float tiempoTranscurrido = 0f;
            float duracion = Mathf.Max(0.15f, jumpDuration);

            while (tiempoTranscurrido < duracion)
            {
                if (_agent == null || !_agent.enabled || (_selfHealth != null && _selfHealth.EstaMuerto))
                {
                    _isJumping = false;
                    yield break;
                }

                float t = tiempoTranscurrido / duracion;
                Vector3 posicionLineal = Vector3.Lerp(inicio, fin, t);
                float alturaArco = Mathf.Sin(Mathf.PI * t) * jumpArcHeight;

                transform.position = posicionLineal + Vector3.up * alturaArco;
                GirarSuavementeHacia(direccionSalto);

                tiempoTranscurrido += Time.deltaTime;
                yield return null;
            }

            if (_agent == null || !_agent.enabled || (_selfHealth != null && _selfHealth.EstaMuerto))
            {
                _isJumping = false;
                yield break;
            }

            transform.position = fin;
            if (_agent.isOnOffMeshLink)
            {
                _agent.CompleteOffMeshLink();
            }

            if (!_agent.isOnNavMesh && NavMesh.SamplePosition(fin, out NavMeshHit navHit, 2.5f, NavMesh.AllAreas))
            {
                _agent.Warp(navHit.position);
            }

            if (_agent.isOnNavMesh)
            {
                _agent.isStopped = false;
            }
            _isJumping = false;
        }

        private void EjecutarAtaque()
        {
            _nextAttackTime = Time.time + attackCooldown;

            if (_animator != null)
            {
                _animator.SetTrigger(AttackHash);
            }

            if (_targetHealth != null && !_targetHealth.EstaMuerto)
            {
                _targetHealth.RecibirDano(attackDamage);
            }
        }

        private void PatrullarPorElMapa()
        {
            _agent.isStopped = false;
            Vector3 velHorizontal = new Vector3(_agent.velocity.x, 0f, _agent.velocity.z);
            bool moviendose = velHorizontal.sqrMagnitude > 0.05f;
            ActualizarAnimacionCorrer(moviendose);
            if (moviendose)
            {
                GirarSuavementeHacia(velHorizontal);
            }

            if (!_agent.pathPending && (!_agent.hasPath || _agent.remainingDistance <= 1.2f || Time.time >= _nextWanderTime))
            {
                _nextWanderTime = Time.time + Random.Range(wanderInterval * 0.7f, wanderInterval * 1.3f);
                Vector2 circulo = Random.insideUnitCircle * wanderRadius;
                Vector3 candidato = new Vector3(
                    Mathf.Clamp(transform.position.x + circulo.x, -mapHalfExtent, mapHalfExtent),
                    transform.position.y,
                    Mathf.Clamp(transform.position.z + circulo.y, -mapHalfExtent, mapHalfExtent)
                );

                if (NavMesh.SamplePosition(candidato, out NavMeshHit hit, 6f, NavMesh.AllAreas))
                {
                    _agent.SetDestination(hit.position);
                }
            }
        }

        private void DetenerYEsperar()
        {
            if (_agent.hasPath)
            {
                _agent.ResetPath();
            }
            _agent.isStopped = true;
            ActualizarAnimacionCorrer(false);
        }

        private void GirarSuavementeHacia(Vector3 direccionHorizontal)
        {
            if (direccionHorizontal.sqrMagnitude < 0.001f) return;

            Quaternion rotacionObjetivo = Quaternion.LookRotation(direccionHorizontal.normalized, Vector3.up)
                                          * Quaternion.Euler(0f, modelYawOffset, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotacionObjetivo, rotationSpeed * Time.deltaTime);
        }

        private void ActualizarAnimacionCorrer(bool corriendo)
        {
            if (_animator != null)
            {
                _animator.SetBool(IsRunningHash, corriendo);
            }
        }

        private void ResolverObjetivo()
        {
            if (target == null || !target.gameObject.activeInHierarchy)
            {
                GameObject jugador = GameObject.FindGameObjectWithTag("Player");
                if (jugador != null && jugador.activeInHierarchy)
                {
                    target = jugador.transform;
                    _targetHealth = target.GetComponent<ComponenteVida>();
                }
            }

            if (target != null && _targetHealth == null)
            {
                _targetHealth = target.GetComponent<ComponenteVida>();
            }
        }

        protected virtual void OnNonCatEnemyDetected()
        {
        }
    }
}
