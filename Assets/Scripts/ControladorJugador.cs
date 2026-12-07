using UnityEngine;
using UnityEngine.InputSystem;

namespace GatoGame
{
    /// <summary>
    /// Controla al personaje principal en tercera persona: movimiento con WASD, salto con Espacio y ataque cuerpo a cuerpo con clic izquierdo.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(ComponenteVida))]
    public class ControladorJugador : MonoBehaviour
    {
        [Header("Movimiento")]
        // moveSpeed: subirlo hace que el jugador corra más rápido; bajarlo lo hace caminar más lento.
        [SerializeField] private float moveSpeed = 4.5f;
        // rotationSpeed: subirlo hace que el personaje gire más rápido hacia la dirección de movimiento; bajarlo hace el giro más suave/lento.
        [SerializeField] private float rotationSpeed = 12f;
        // jumpHeight: subirlo hace que el jugador salte más alto; bajarlo reduce la altura del salto.
        [SerializeField] private float jumpHeight = 1.5f;
        // gravity: un valor más negativo hace que el jugador caiga más rápido y pesado; más cercano a 0 lo hace flotar más.
        [SerializeField] private float gravity = -20f;
        // modelYawOffset: rota el ángulo visual del modelo en grados (eje Y) respecto a la dirección en la que avanza.
        [SerializeField] private float modelYawOffset = 180f;

        [Header("Combate")]
        // attackCooldown: tiempo mínimo (en segundos) entre ataques; bajarlo permite atacar más rápido, subirlo hace los ataques más espaciados.
        [SerializeField] private float attackCooldown = 0.35f;
        // attackDamage: daño que inflige cada golpe del jugador; subirlo derrota enemigos más rápido, bajarlo requiere más golpes.
        [SerializeField] private float attackDamage = 10f;
        // attackRange: radio (en metros) del golpe cuerpo a cuerpo; subirlo permite golpear enemigos más lejos, bajarlo exige acercarse más.
        [SerializeField] private float attackRange = 2.4f;

        [Header("Reaparición")]
        // respawnPosition: coordenadas (X, Y, Z) donde reaparece el jugador al morir.
        [SerializeField] private Vector3 respawnPosition = new Vector3(0f, 0.758f, 0f);

        [Header("Audio")]
        [SerializeField] private AudioClip sonidoCaminar;
        [SerializeField] [Range(0f, 1f)] private float volumenPasos = 0.65f;

        private CharacterController _controller;
        private Animator _animator;
        private ComponenteVida _vida;
        private AudioSource _audioPasos;
        private float _velocidadVertical;
        private float _siguienteTiempoAtaque;
        private readonly Collider[] _impactosBuffer = new Collider[16];

        private static readonly int IsWalkingHash = Animator.StringToHash("IsWalking");
        private static readonly int AttackHash = Animator.StringToHash("Attack");

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _animator = GetComponentInChildren<Animator>();
            _vida = GetComponent<ComponenteVida>();

            _audioPasos = GetComponent<AudioSource>();
            if (_audioPasos == null)
            {
                _audioPasos = gameObject.AddComponent<AudioSource>();
            }
            _audioPasos.clip = sonidoCaminar;
            _audioPasos.loop = true;
            _audioPasos.playOnAwake = false;
            _audioPasos.spatialBlend = 0f;
            _audioPasos.volume = volumenPasos;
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

            if (_audioPasos != null && _audioPasos.isPlaying)
            {
                _audioPasos.Stop();
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0f)
            {
                if (_audioPasos != null && _audioPasos.isPlaying)
                {
                    _audioPasos.Pause();
                }
                return;
            }

            ManejarMovimiento();
            ManejarAtaque();
        }

        /// <summary>
        /// Procesa el desplazamiento con WASD, la rotación del personaje, el salto, la gravedad y la animación de caminar.
        /// (No recibe parámetros; su comportamiento cambia editando moveSpeed, rotationSpeed, jumpHeight, gravity y modelYawOffset en el Inspector).
        /// </summary>
        private void ManejarMovimiento()
        {
            Vector2 entrada = LeerEntradaMovimiento();
            Vector3 direccionMovimiento = ObtenerDireccionRelativaACamara(entrada);
            bool estaMoviendose = direccionMovimiento.sqrMagnitude > 0.001f;

            if (estaMoviendose)
            {
                Quaternion rotacionObjetivo = Quaternion.LookRotation(direccionMovimiento, Vector3.up) * Quaternion.Euler(0f, modelYawOffset, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotacionObjetivo, rotationSpeed * Time.deltaTime);
            }

            if (_controller.isGrounded)
            {
                if (_velocidadVertical < 0f)
                {
                    _velocidadVertical = -2f;
                }

                if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                {
                    _velocidadVertical = Mathf.Sqrt(jumpHeight * -2f * gravity);
                }
            }
            _velocidadVertical += gravity * Time.deltaTime;

            Vector3 velocidad = direccionMovimiento * moveSpeed;
            velocidad.y = _velocidadVertical;
            _controller.Move(velocidad * Time.deltaTime);

            if (_animator != null)
            {
                _animator.SetBool(IsWalkingHash, estaMoviendose);
            }

            bool caminandoEnSuelo = estaMoviendose && _controller.isGrounded && (_vida == null || !_vida.EstaMuerto);
            if (_audioPasos != null && sonidoCaminar != null)
            {
                if (_audioPasos.clip != sonidoCaminar)
                {
                    _audioPasos.clip = sonidoCaminar;
                }

                if (caminandoEnSuelo)
                {
                    if (!_audioPasos.isPlaying)
                    {
                        _audioPasos.Play();
                    }
                }
                else if (_audioPasos.isPlaying)
                {
                    _audioPasos.Stop();
                }
            }
        }

        /// <summary>
        /// Detecta el clic izquierdo, respeta el enfriamiento (attackCooldown), activa la animación de ataque y ejecuta el golpe.
        /// (No recibe parámetros; editar attackCooldown cambia la cadencia de ataque).
        /// </summary>
        private void ManejarAtaque()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            if (mouse.leftButton.wasPressedThisFrame && Time.time >= _siguienteTiempoAtaque)
            {
                _siguienteTiempoAtaque = Time.time + attackCooldown;
                if (_animator != null)
                {
                    _animator.SetTrigger(AttackHash);
                }

                EjecutarGolpeCuerpoACuerpo(attackRange, attackDamage);
            }
        }

        /// <summary>
        /// Busca el primer enemigo vivo dentro de una esfera alrededor del jugador y le aplica daño.
        /// - alcanceAtaque: si aumentas este valor, el golpe alcanzará a enemigos más distantes; si lo bajas, tendrás que estar más cerca.
        /// - danoAtaque: si aumentas este valor, cada golpe quitará más vida al enemigo; si lo bajas, hará menos daño.
        /// </summary>
        private void EjecutarGolpeCuerpoACuerpo(float alcanceAtaque, float danoAtaque)
        {
            int cantidad = Physics.OverlapSphereNonAlloc(transform.position, alcanceAtaque, _impactosBuffer, ~0, QueryTriggerInteraction.Ignore);
            ComponenteVida objetivoMasCercano = null;
            float menorDistanciaSqr = float.MaxValue;

            for (int i = 0; i < cantidad; i++)
            {
                Collider impacto = _impactosBuffer[i];
                if (impacto == null || impacto.gameObject == gameObject) continue;

                ComponenteVida vidaObjetivo = impacto.GetComponentInParent<ComponenteVida>();
                if (vidaObjetivo != null && vidaObjetivo != _vida && !vidaObjetivo.EstaMuerto)
                {
                    float distSqr = (vidaObjetivo.transform.position - transform.position).sqrMagnitude;
                    if (distSqr < menorDistanciaSqr)
                    {
                        menorDistanciaSqr = distSqr;
                        objetivoMasCercano = vidaObjetivo;
                    }
                }
            }

            if (objetivoMasCercano != null)
            {
                objetivoMasCercano.RecibirDano(danoAtaque);
            }
        }

        /// <summary>
        /// Teletransporta al jugador a respawnPosition y restaura su vida al 100% cuando muere.
        /// (No recibe parámetros; editar respawnPosition cambia el punto del mapa donde reaparece).
        /// </summary>
        private void ManejarMuerte()
        {
            if (_controller != null)
            {
                _controller.enabled = false;
                transform.position = respawnPosition;
                _velocidadVertical = 0f;
                _controller.enabled = true;
            }
            else
            {
                transform.position = respawnPosition;
                _velocidadVertical = 0f;
            }

            if (_vida != null)
            {
                _vida.ReiniciarVida();
            }
        }

        /// <summary>
        /// Lee las teclas WASD y devuelve un vector 2D normalizado con la dirección de entrada del jugador.
        /// (No recibe parámetros).
        /// </summary>
        private static Vector2 LeerEntradaMovimiento()
        {
            var teclado = Keyboard.current;
            if (teclado == null) return Vector2.zero;

            float x = 0f;
            float y = 0f;

            if (teclado.aKey.isPressed) x -= 1f;
            if (teclado.dKey.isPressed) x += 1f;
            if (teclado.wKey.isPressed) y += 1f;
            if (teclado.sKey.isPressed) y -= 1f;

            Vector2 entradaCruda = new Vector2(x, y);
            return entradaCruda.sqrMagnitude > 1f ? entradaCruda.normalized : entradaCruda;
        }

        /// <summary>
        /// Convierte la entrada 2D (WASD) en una dirección 3D sobre el plano horizontal alineada con la cámara principal.
        /// - entrada: vector (x = izquierda/derecha, y = atrás/adelante). Si inviertes sus signos, los controles se invertirán;
        ///   si su magnitud es cercana a 0, el personaje no se moverá.
        /// </summary>
        private static Vector3 ObtenerDireccionRelativaACamara(Vector2 entrada)
        {
            if (entrada.sqrMagnitude < 0.001f) return Vector3.zero;

            Camera camaraPrincipal = Camera.main;
            if (camaraPrincipal == null)
            {
                return new Vector3(entrada.x, 0f, entrada.y).normalized;
            }

            Vector3 adelanteCamara = camaraPrincipal.transform.forward;
            adelanteCamara.y = 0f;
            adelanteCamara.Normalize();

            Vector3 derechaCamara = camaraPrincipal.transform.right;
            derechaCamara.y = 0f;
            derechaCamara.Normalize();

            Vector3 direccion = adelanteCamara * entrada.y + derechaCamara * entrada.x;
            return direccion.sqrMagnitude > 0.001f ? direccion.normalized : Vector3.zero;
        }
    }
}
