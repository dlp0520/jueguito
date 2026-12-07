using UnityEngine;

namespace GatoGame
{
    /// <summary>
    /// Controla la inteligencia artificial de los enemigos (lobos y gatos): persigue al jugador, ataca y notifica al gestor de niveles al morir.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(ComponenteVida))]
    public class ControladorEnemigo : MonoBehaviour
    {
        [Header("Objetivo")]
        // target: Transform del jugador al que perseguirá este enemigo; si queda vacío, se busca automáticamente por el tag "Player".
        [SerializeField] private Transform target;

        [Header("Movimiento")]
        // moveSpeed: velocidad de persecución del enemigo; subirlo hace que alcance más rápido al jugador, bajarlo lo vuelve más lento.
        [SerializeField] private float moveSpeed = 4.0f;
        // rotationSpeed: rapidez con la que el enemigo gira hacia el jugador.
        [SerializeField] private float rotationSpeed = 8f;
        // gravity: fuerza de gravedad aplicada al enemigo; más negativo lo pega más rápido al suelo.
        [SerializeField] private float gravity = -20f;
        // modelYawOffset: corrección de rotación en Y (grados) para que el frente del modelo mire hacia el jugador.
        [SerializeField] private float modelYawOffset = 180f;
        // detectRange: distancia máxima (en metros) a la que el enemigo detecta y persigue al jugador.
        [SerializeField] private float detectRange = 30f;
        // attackRange: distancia (en metros) a la que el enemigo se detiene y comienza a atacar al jugador.
        [SerializeField] private float attackRange = 1.9f;
        // maxAttackHeightDiff: diferencia máxima de altura (en metros) permitida para que el enemigo pueda atacar al jugador.
        [SerializeField] private float maxAttackHeightDiff = 1.4f;
        [Header("Combate")]
        // attackDamage: daño que inflige cada ataque del enemigo al jugador.
        [SerializeField] private float attackDamage = 5f;
        // attackCooldown: tiempo de espera (en segundos) entre un ataque y el siguiente.
        [SerializeField] private float attackCooldown = 1.2f;

        [Header("Reaparición")]
        // respawnOnDeath: si es true, el enemigo reaparece en otro punto al morir; si es false, se destruye y avisa al GestorNiveles.
        [SerializeField] private bool respawnOnDeath = true;
        // mapHalfExtent: límite del mapa (en X y Z) donde puede reaparecer el enemigo.
        [SerializeField] private float mapHalfExtent = 60f;
        // minDistanceFromPlayer: distancia mínima respecto al jugador al elegir un punto de reaparición.
        [SerializeField] private float minDistanceFromPlayer = 12f;
        // spawnY: altura Y inicial al reaparecer.
        [SerializeField] private float spawnY = 0.05f;

        public event System.Action<ControladorEnemigo> AlSerDerrotado;
        private bool _derrotado;

        private CharacterController _controller;
        private Animator _animator;
        private ComponenteVida _vida;
        private ComponenteVida _vidaObjetivo;
        private float _velocidadVertical;
        private float _siguienteTiempoAtaque;

        [Header("Patrulla / Divagar")]
        [SerializeField] private float wanderRadius = 16f;
        [SerializeField] private float wanderInterval = 3.5f;
        [SerializeField] private float wanderSpeedMultiplier = 0.6f;

        private Vector3 _destinoPatrulla;
        private bool _tieneDestinoPatrulla;
        private float _siguienteTiempoPatrulla;

        [Header("Evasión de Obstáculos")]
        [SerializeField] private float obstacleDetectDistance = 2.4f;
        [SerializeField] private float obstacleCheckRadius = 0.45f;

        [Header("Audio Lobo")]
        [SerializeField] private AudioClip[] sonidosPasivo;
        [SerializeField] private AudioClip[] sonidosHostil;
        [SerializeField] private AudioClip sonidoAtaque;
        [SerializeField] [Range(0f, 1f)] private float volumenAudio = 0.85f;
        [SerializeField] private Vector2 intervaloSonidoPasivo = new Vector2(5f, 10f);
        [SerializeField] private Vector2 intervaloSonidoHostil = new Vector2(3f, 6f);

        private float _ultimoLadoEvasion = 1f;
        private readonly RaycastHit[] _obstacleHitsBuffer = new RaycastHit[16];
        private readonly Collider[] _spawnHitsBuffer = new Collider[16];
        private AudioSource _audioLobo;
        private float _siguienteSonidoTiempo;
        private int _ultimoIndicePasivo = -1;
        private int _ultimoIndiceHostil = -1;
        private bool _estabaHostil;
        private static readonly int IsRunningHash = Animator.StringToHash("IsRunning");
        private static readonly int AttackHash = Animator.StringToHash("Attack");

        /// <summary>
        /// Configura las estadísticas principales del enemigo al generarlo en un nivel.
        /// - velocidad: si la aumentas, el enemigo correrá más rápido; si la bajas, será más fácil escapar de él.
        /// - dano: si lo aumentas, cada golpe quitará más vida al jugador; si lo bajas, hará menos daño.
        /// - alcance: si lo aumentas, el enemigo podrá golpearte desde más lejos; si lo bajas, tendrá que pegarse más.
        /// - debeReaparecer: si es true, reaparecerá infinitamente al morir; si es false, se destruirá para poder avanzar de nivel.
        /// </summary>
        public void ConfigurarEstadisticas(float velocidad, float dano, float alcance, bool debeReaparecer)
        {
            moveSpeed = velocidad;
            attackDamage = dano;
            attackRange = alcance;
            respawnOnDeath = debeReaparecer;
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _animator = GetComponentInChildren<Animator>();
            _vida = GetComponent<ComponenteVida>();

            _audioLobo = GetComponent<AudioSource>();
            if (_audioLobo == null)
            {
                _audioLobo = gameObject.AddComponent<AudioSource>();
            }
            _audioLobo.playOnAwake = false;
            _audioLobo.loop = false;
            _audioLobo.spatialBlend = 1f;
            _audioLobo.minDistance = 4f;
            _audioLobo.maxDistance = 35f;
            _audioLobo.rolloffMode = AudioRolloffMode.Linear;
            _audioLobo.volume = volumenAudio;

            _siguienteSonidoTiempo = Time.time + Random.Range(2f, 5f);
        }

        private void OnEnable()
        {
            if (_vida != null)
            {
                _vida.AlMorir += ManejarMuerte;
            }
        }

        private void OnDisable()
        {
            if (_vida != null)
            {
                _vida.AlMorir -= ManejarMuerte;
            }
        }

        private void Start()
        {
            ResolverObjetivo();
        }

        private void Update()
        {
            if (Time.timeScale <= 0f || _derrotado || (_vida != null && _vida.EstaMuerto)) return;

            var catAI = GetComponent<CatPlatformAI>();
            if (catAI != null && catAI.enabled) return;

            if (target == null || !target.gameObject.activeInHierarchy)
            {
                ResolverObjetivo();
                if (target == null || !target.gameObject.activeInHierarchy) return;
            }

            Vector3 haciaObjetivo = target.position - transform.position;
            float diferenciaAltura = Mathf.Abs(haciaObjetivo.y);
            haciaObjetivo.y = 0f;
            float distancia = haciaObjetivo.magnitude;

            bool estaCorriendo = false;

            if (distancia <= detectRange && distancia > attackRange)
            {
                Vector3 direccionMovimiento = CalcularDireccionConEvasion(haciaObjetivo.normalized);
                RotarHacia(direccionMovimiento);
                AplicarMovimiento(direccionMovimiento * moveSpeed);
                estaCorriendo = true;
            }
            else
            {
                if (distancia <= detectRange && haciaObjetivo.sqrMagnitude > 0.001f)
                {
                    RotarHacia(haciaObjetivo.normalized);
                    AplicarMovimiento(Vector3.zero);
                }
                else if (distancia > detectRange)
                {
                    if (!_tieneDestinoPatrulla || Time.time >= _siguienteTiempoPatrulla ||
                        Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(_destinoPatrulla.x, _destinoPatrulla.z)) < 1.2f)
                    {
                        Vector2 circulo = Random.insideUnitCircle * wanderRadius;
                        _destinoPatrulla = new Vector3(
                            Mathf.Clamp(transform.position.x + circulo.x, -mapHalfExtent, mapHalfExtent),
                            transform.position.y,
                            Mathf.Clamp(transform.position.z + circulo.y, -mapHalfExtent, mapHalfExtent)
                        );
                        _tieneDestinoPatrulla = true;
                        _siguienteTiempoPatrulla = Time.time + Random.Range(wanderInterval * 0.7f, wanderInterval * 1.3f);
                    }

                    Vector3 haciaPatrulla = _destinoPatrulla - transform.position;
                    haciaPatrulla.y = 0f;
                    if (haciaPatrulla.sqrMagnitude > 0.05f)
                    {
                        Vector3 dirPatrulla = CalcularDireccionConEvasion(haciaPatrulla.normalized);
                        RotarHacia(dirPatrulla);
                        AplicarMovimiento(dirPatrulla * (moveSpeed * wanderSpeedMultiplier));
                        estaCorriendo = true;
                    }
                    else
                    {
                        AplicarMovimiento(Vector3.zero);
                    }
                }
                else
                {
                    AplicarMovimiento(Vector3.zero);
                }
            if (distancia <= attackRange && diferenciaAltura <= maxAttackHeightDiff && Time.time >= _siguienteTiempoAtaque)
                {
                    RealizarAtaque(attackDamage);
                }
            }

            if (_animator != null)
            {
                _animator.SetBool(IsRunningHash, estaCorriendo);
            }

            ActualizarSonidosAmbiente(distancia <= detectRange);
        }

        private void ActualizarSonidosAmbiente(bool esHostil)
        {
            if (_audioLobo == null) return;

            if (esHostil && !_estabaHostil)
            {
                _estabaHostil = true;
                ReproducirAleatorioSinRepetir(sonidosHostil, ref _ultimoIndiceHostil);
                _siguienteSonidoTiempo = Time.time + Random.Range(intervaloSonidoHostil.x, intervaloSonidoHostil.y);
                return;
            }

            if (!esHostil && _estabaHostil)
            {
                _estabaHostil = false;
                _siguienteSonidoTiempo = Time.time + Random.Range(intervaloSonidoPasivo.x, intervaloSonidoPasivo.y);
                return;
            }

            if (Time.time >= _siguienteSonidoTiempo)
            {
                if (esHostil)
                {
                    ReproducirAleatorioSinRepetir(sonidosHostil, ref _ultimoIndiceHostil);
                    _siguienteSonidoTiempo = Time.time + Random.Range(intervaloSonidoHostil.x, intervaloSonidoHostil.y);
                }
                else
                {
                    ReproducirAleatorioSinRepetir(sonidosPasivo, ref _ultimoIndicePasivo);
                    _siguienteSonidoTiempo = Time.time + Random.Range(intervaloSonidoPasivo.x, intervaloSonidoPasivo.y);
                }
            }
        }

        private void ReproducirAleatorioSinRepetir(AudioClip[] clips, ref int ultimoIndice)
        {
            if (_audioLobo == null || clips == null || clips.Length == 0) return;

            int indice;
            if (clips.Length == 1)
            {
                indice = 0;
            }
            else
            {
                do
                {
                    indice = Random.Range(0, clips.Length);
                } while (indice == ultimoIndice);
            }

            ultimoIndice = indice;
            AudioClip clip = clips[indice];
            if (clip != null)
            {
                _audioLobo.PlayOneShot(clip, volumenAudio);
            }
        }

        /// <summary>
        /// Busca automáticamente al jugador con el tag "Player" si target no fue asignado manualmente y obtiene su ComponenteVida.
        /// (No recibe parámetros).
        /// </summary>
        private void ResolverObjetivo()
        {
            if (target == null || !target.gameObject.activeInHierarchy)
            {
                target = null;
                _vidaObjetivo = null;

                GameObject jugadorObj = GameObject.FindGameObjectWithTag("Player");
                if (jugadorObj != null && jugadorObj.activeInHierarchy)
                {
                    target = jugadorObj.transform;
                }
            }

            if (target != null && _vidaObjetivo == null)
            {
                _vidaObjetivo = target.GetComponent<ComponenteVida>();
            }
        }

        /// <summary>
        /// Gira suavemente al enemigo para mirar en la dirección indicada, aplicando modelYawOffset.
        /// - direccion: vector hacia donde debe mirar el enemigo; si le pasas un vector cero no gira,
        ///   y si lo inviertes el enemigo mirará de espaldas al jugador.
        /// </summary>
        /// <summary>
        /// Detecta obstáculos frente al enemigo y calcula una dirección alternativa para rodearlos sin quedar atascado.
        /// </summary>
        private Vector3 CalcularDireccionConEvasion(Vector3 direccionDeseada)
        {
            if (direccionDeseada.sqrMagnitude < 0.001f) return Vector3.zero;

            Vector3 origen = transform.position + Vector3.up * 0.7f;
            if (!HayObstaculoEnDireccion(origen, direccionDeseada, obstacleDetectDistance))
            {
                return direccionDeseada;
            }

            float[] angulosBase = { 35f, 70f, 105f };
            float primerLado = _ultimoLadoEvasion >= 0f ? 1f : -1f;
            float segundoLado = -primerLado;

            foreach (float angulo in angulosBase)
            {
                Vector3 dir1 = Quaternion.Euler(0f, angulo * primerLado, 0f) * direccionDeseada;
                if (!HayObstaculoEnDireccion(origen, dir1, obstacleDetectDistance * 0.9f))
                {
                    _ultimoLadoEvasion = primerLado;
                    return dir1.normalized;
                }

                Vector3 dir2 = Quaternion.Euler(0f, angulo * segundoLado, 0f) * direccionDeseada;
                if (!HayObstaculoEnDireccion(origen, dir2, obstacleDetectDistance * 0.9f))
                {
                    _ultimoLadoEvasion = segundoLado;
                    return dir2.normalized;
                }
            }

            return (Quaternion.Euler(0f, 90f * primerLado, 0f) * direccionDeseada).normalized;
        }

        private bool HayObstaculoEnDireccion(Vector3 origen, Vector3 direccion, float distancia)
        {
            int cantidad = Physics.SphereCastNonAlloc(origen, obstacleCheckRadius, direccion, _obstacleHitsBuffer, distancia, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < cantidad; i++)
            {
                RaycastHit hit = _obstacleHitsBuffer[i];
                if (hit.collider == null) continue;
                GameObject obj = hit.collider.gameObject;
                if (obj == gameObject || obj.transform.IsChildOf(transform)) continue;
                if (obj.name == "Ground") continue;
                if (target != null && (obj == target.gameObject || obj.transform.IsChildOf(target))) continue;

                return true;
            }
            return false;
        }

        private void RotarHacia(Vector3 direccion)
        {
            if (direccion.sqrMagnitude < 0.001f) return;
            Quaternion rotacionObjetivo = Quaternion.LookRotation(direccion, Vector3.up) * Quaternion.Euler(0f, modelYawOffset, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotacionObjetivo, rotationSpeed * Time.deltaTime);
        }

        /// <summary>
        /// Mueve al enemigo usando su CharacterController sumando la gravedad vertical.
        /// - velocidadHorizontal: vector de desplazamiento en X/Z (metros por segundo). Si aumentas su magnitud,
        ///   el enemigo se moverá más rápido; si pasas Vector3.zero, se quedará quieto y solo actuará la gravedad.
        /// </summary>
        private void AplicarMovimiento(Vector3 velocidadHorizontal)
        {
            if (_controller.isGrounded && _velocidadVertical < 0f)
            {
                _velocidadVertical = -2f;
            }

            _velocidadVertical += gravity * Time.deltaTime;
            Vector3 velocidad = velocidadHorizontal;
            velocidad.y = _velocidadVertical;
            _controller.Move(velocidad * Time.deltaTime);
        }

        /// <summary>
        /// Ejecuta el ataque del enemigo: reinicia el enfriamiento, reproduce la animación Attack y resta vida al jugador.
        /// - danoAtaque: si aumentas este valor, el enemigo quitará más vida en cada mordida/golpe;
        ///   si lo bajas a 0 o menos, reproducirá la animación pero no hará daño.
        /// </summary>
        private void RealizarAtaque(float danoAtaque)
        {
            _siguienteTiempoAtaque = Time.time + attackCooldown;

            if (_animator != null)
            {
                _animator.SetTrigger(AttackHash);
            }

            if (_audioLobo != null && sonidoAtaque != null)
            {
                _audioLobo.PlayOneShot(sonidoAtaque, volumenAudio);
            }

            if (_vidaObjetivo != null && !_vidaObjetivo.EstaMuerto)
            {
                _vidaObjetivo.RecibirDano(danoAtaque);
            }
        }

        /// <summary>
        /// Se ejecuta cuando la vida del enemigo llega a 0: si respawnOnDeath es false, avisa al GestorNiveles y se destruye;
        /// si es true, reaparece en otra posición aleatoria con toda su vida.
        /// (No recibe parámetros).
        /// </summary>
        private void ManejarMuerte()
        {
            if (!respawnOnDeath)
            {
                if (_derrotado) return;
                _derrotado = true;
                AlSerDerrotado?.Invoke(this);
                Destroy(gameObject);
                return;
            }

            Vector3 nuevaPosicion = BuscarPosicionReaparicionAleatoria(mapHalfExtent, minDistanceFromPlayer);

            if (_controller != null)
            {
                _controller.enabled = false;
                transform.position = nuevaPosicion;
                _velocidadVertical = 0f;
                _controller.enabled = true;
            }
            else
            {
                transform.position = nuevaPosicion;
                _velocidadVertical = 0f;
            }

            if (_vida != null)
            {
                _vida.ReiniciarVida();
            }
        }

        /// <summary>
        /// Calcula una posición aleatoria libre de obstáculos en el mapa para reaparecer al enemigo.
        /// - limiteMapa: si lo aumentas, podrá aparecer más lejos del centro; si lo bajas, aparecerá en una zona más pequeña.
        /// - distanciaMinimaJugador: si la aumentas, aparecerá más alejado del jugador; si la bajas, podrá aparecer más cerca.
        /// </summary>
        private Vector3 BuscarPosicionReaparicionAleatoria(float limiteMapa, float distanciaMinimaJugador)
        {
            for (int i = 0; i < 30; i++)
            {
                float x = Random.Range(-limiteMapa, limiteMapa);
                float z = Random.Range(-limiteMapa, limiteMapa);
                Vector3 candidata = new Vector3(x, spawnY, z);

                if (target != null && Vector3.Distance(new Vector3(x, 0f, z), new Vector3(target.position.x, 0f, target.position.z)) < distanciaMinimaJugador)
                {
                    continue;
                }

                // Evita aparecer dentro de árboles, rocas o arbustos
                int cantidad = Physics.OverlapSphereNonAlloc(new Vector3(x, 1.2f, z), 1.1f, _spawnHitsBuffer, ~0, QueryTriggerInteraction.Ignore);
                bool bloqueado = false;
                for (int j = 0; j < cantidad; j++)
                {
                    Collider col = _spawnHitsBuffer[j];
                    if (col != null && col.gameObject.name != "Ground" && col.gameObject != gameObject)
                    {
                        bloqueado = true;
                        break;
                    }
                }

                if (!bloqueado)
                {
                    return candidata;
                }
            }

            return new Vector3(Random.Range(-20f, 20f), spawnY, Random.Range(-20f, 20f));
        }
    }
}
