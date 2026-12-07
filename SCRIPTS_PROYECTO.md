# Scripts del Proyecto — GatoGame

Recopilación completa de todos los scripts C# en Assets/Scripts/.

## Índice
1. [SelectorPersonaje.cs](#selectorpersonajecs)
2. [ControladorJugador.cs](#controladorjugadorcs)
3. [ComponenteVida.cs](#componentevidacs)
4. [ControladorEnemigo.cs](#controladorenemigocs)
5. [GestorNiveles.cs](#gestornivelescs)
6. [CamaraTerceraPersona.cs](#camaratercerapersonacs)
7. [PlayerHealthHUD.cs](#playerhealthhudcs)
8. [WorldHealthBar.cs](#worldhealthbarcs)

---

## SelectorPersonaje.cs

Ruta: `Assets/Scripts/SelectorPersonaje.cs`

```csharp
using UnityEngine;

namespace GatoGame
{
    /// <summary>
    /// Muestra una pantalla de selección al inicio para elegir entre Nicolas (np) y Diego (diego.fbx).
    /// </summary>
    public class SelectorPersonaje : MonoBehaviour
    {
        [Header("Personajes")]
        [SerializeField] private GameObject personajeNicolas;
        [SerializeField] private GameObject personajeDiego;

        [Header("UI y Referencias")]
        [SerializeField] private GameObject panelSeleccion;
        [SerializeField] private CamaraTerceraPersona camaraTerceraPersona;
        [SerializeField] private PlayerHealthHUD playerHealthHUD;

        private void Start()
        {
            if (camaraTerceraPersona == null)
            {
                camaraTerceraPersona = FindFirstObjectByType<CamaraTerceraPersona>();
            }

            if (playerHealthHUD == null)
            {
                playerHealthHUD = FindFirstObjectByType<PlayerHealthHUD>();
            }

            if (panelSeleccion != null)
            {
                panelSeleccion.SetActive(true);
            }

            Time.timeScale = 0f;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        public void SeleccionarNicolas()
        {
            ElegirPersonaje(personajeNicolas, personajeDiego);
        }

        public void SeleccionarDiego()
        {
            ElegirPersonaje(personajeDiego, personajeNicolas);
        }

        private void ElegirPersonaje(GameObject elegido, GameObject otro)
        {
            if (otro != null)
            {
                otro.SetActive(false);
            }

            if (elegido != null)
            {
                elegido.SetActive(true);

                if (camaraTerceraPersona != null)
                {
                    camaraTerceraPersona.EstablecerObjetivo(elegido.transform);
                }

                if (playerHealthHUD != null)
                {
                    ComponenteVida vida = elegido.GetComponent<ComponenteVida>();
                    if (vida != null)
                    {
                        playerHealthHUD.EstablecerJugador(vida);
                    }
                }
            }

            if (panelSeleccion != null)
            {
                panelSeleccion.SetActive(false);
            }

            Time.timeScale = 1f;
        }
    }
}
```

---

## ControladorJugador.cs

Ruta: `Assets/Scripts/ControladorJugador.cs`

```csharp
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

        private CharacterController _controller;
        private Animator _animator;
        private ComponenteVida _vida;
        private float _velocidadVertical;
        private float _siguienteTiempoAtaque;

        private static readonly int IsWalkingHash = Animator.StringToHash("IsWalking");
        private static readonly int AttackHash = Animator.StringToHash("Attack");

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _animator = GetComponentInChildren<Animator>();
            _vida = GetComponent<ComponenteVida>();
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

        private void Update()
        {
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
            Collider[] impactos = Physics.OverlapSphere(transform.position, alcanceAtaque);
            foreach (Collider impacto in impactos)
            {
                if (impacto.gameObject == gameObject) continue;

                ComponenteVida vidaObjetivo = impacto.GetComponentInParent<ComponenteVida>();
                if (vidaObjetivo != null && vidaObjetivo != _vida && !vidaObjetivo.EstaMuerto)
                {
                    vidaObjetivo.RecibirDano(danoAtaque);
                    break;
                }
            }
        }

        /// <summary>
        /// Teletransporta al jugador a respawnPosition y restaura su vida al 100% cuando muere.
        /// (No recibe parámetros; editar respawnPosition cambia el punto del mapa donde reaparece).
        /// </summary>
        private void ManejarMuerte()
        {
            _controller.enabled = false;
            transform.position = respawnPosition;
            _velocidadVertical = 0f;
            _controller.enabled = true;

            _vida.ReiniciarVida();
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
```

---

## ComponenteVida.cs

Ruta: `Assets/Scripts/ComponenteVida.cs`

```csharp
using System;
using UnityEngine;

namespace GatoGame
{
    /// <summary>
    /// Componente reutilizable de vida que controla los puntos de vida, el daño recibido y los eventos de muerte/reinicio.
    /// </summary>
    public class ComponenteVida : MonoBehaviour
    {
        // Si aumentas maxHealth, el personaje o enemigo resistirá más golpes antes de morir; si lo bajas, morirá más rápido.
        [SerializeField] private float maxHealth = 100f;

        public float VidaActual { get; private set; }
        public float VidaMaxima => maxHealth;
        public float VidaNormalizada => maxHealth > 0f ? VidaActual / maxHealth : 0f;
        public bool EstaMuerto => VidaActual <= 0f;

        public event Action<float, float> AlCambiarVida;
        public event Action AlMorir;

        private void Awake()
        {
            VidaActual = maxHealth;
        }

        private void Start()
        {
            AlCambiarVida?.Invoke(VidaActual, maxHealth);
        }

        /// <summary>
        /// Resta vida al personaje o enemigo y dispara la muerte si llega a 0.
        /// - cantidadDano: si aumentas este valor, el golpe quitará más vida y el objetivo morirá en menos ataques;
        ///   si lo reduces (o es <= 0), quitará menos vida o no hará daño.
        /// </summary>
        public void RecibirDano(float cantidadDano)
        {
            if (cantidadDano <= 0f || EstaMuerto) return;

            VidaActual = Mathf.Max(0f, VidaActual - cantidadDano);
            AlCambiarVida?.Invoke(VidaActual, maxHealth);

            if (VidaActual <= 0f)
            {
                AlMorir?.Invoke();
            }
        }

        /// <summary>
        /// Restaura la vida actual al máximo configurado en maxHealth (no recibe parámetros de entrada).
        /// </summary>
        public void ReiniciarVida()
        {
            VidaActual = maxHealth;
            AlCambiarVida?.Invoke(VidaActual, maxHealth);
        }

        /// <summary>
        /// Cambia la vida máxima del personaje o enemigo en tiempo de ejecución.
        /// - nuevaVidaMaxima: si la subes, aumentará la resistencia total (mínimo 1); si la bajas, será más fácil de derrotar.
        /// - reiniciarActual: si es true, rellena la vida actual al nuevo máximo; si es false, conserva la vida actual
        ///   (recortándola solo si superaba el nuevo máximo).
        /// </summary>
        public void EstablecerVidaMaxima(float nuevaVidaMaxima, bool reiniciarActual = true)
        {
            maxHealth = Mathf.Max(1f, nuevaVidaMaxima);
            if (reiniciarActual)
            {
                VidaActual = maxHealth;
            }
            else
            {
                VidaActual = Mathf.Min(VidaActual, maxHealth);
            }
            AlCambiarVida?.Invoke(VidaActual, maxHealth);
        }
    }
}
```

---

## ControladorEnemigo.cs

Ruta: `Assets/Scripts/ControladorEnemigo.cs`

```csharp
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

        [Header("Combate")]
        // attackDamage: daño que inflige cada ataque del enemigo al jugador.
        [SerializeField] private float attackDamage = 10f;
        // attackCooldown: tiempo de espera (en segundos) entre un ataque y el siguiente.
        [SerializeField] private float attackCooldown = 1.2f;

        [Header("Reaparición")]
        // respawnOnDeath: si es true, el enemigo reaparece en otro punto al morir; si es false, se destruye y avisa al GestorNiveles.
        [SerializeField] private bool respawnOnDeath = true;
        // mapHalfExtent: límite del mapa (en X y Z) donde puede reaparecer el enemigo.
        [SerializeField] private float mapHalfExtent = 36f;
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
            if (target == null)
            {
                ResolverObjetivo();
                if (target == null) return;
            }

            Vector3 haciaObjetivo = target.position - transform.position;
            haciaObjetivo.y = 0f;
            float distancia = haciaObjetivo.magnitude;

            bool estaCorriendo = false;

            if (distancia <= detectRange && distancia > attackRange)
            {
                Vector3 direccionMovimiento = haciaObjetivo.normalized;
                RotarHacia(direccionMovimiento);
                AplicarMovimiento(direccionMovimiento * moveSpeed);
                estaCorriendo = true;
            }
            else
            {
                if (distancia <= detectRange && haciaObjetivo.sqrMagnitude > 0.001f)
                {
                    RotarHacia(haciaObjetivo.normalized);
                }
                AplicarMovimiento(Vector3.zero);

                if (distancia <= attackRange && Time.time >= _siguienteTiempoAtaque)
                {
                    RealizarAtaque(attackDamage);
                }
            }

            if (_animator != null)
            {
                _animator.SetBool(IsRunningHash, estaCorriendo);
            }
        }

        /// <summary>
        /// Busca automáticamente al jugador con el tag "Player" si target no fue asignado manualmente y obtiene su ComponenteVida.
        /// (No recibe parámetros).
        /// </summary>
        private void ResolverObjetivo()
        {
            if (target == null)
            {
                GameObject jugadorObj = GameObject.FindGameObjectWithTag("Player");
                if (jugadorObj != null)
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

            _controller.enabled = false;
            transform.position = nuevaPosicion;
            _velocidadVertical = 0f;
            _controller.enabled = true;

            _vida.ReiniciarVida();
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
                Collider[] impactos = Physics.OverlapSphere(new Vector3(x, 1.2f, z), 1.1f);
                bool bloqueado = false;
                foreach (Collider col in impactos)
                {
                    if (col.gameObject.name != "Ground" && col.gameObject != gameObject)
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
```

---

## GestorNiveles.cs

Ruta: `Assets/Scripts/GestorNiveles.cs`

```csharp
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GatoGame
{
    /// <summary>
    /// Gestiona la progresión de los 6 niveles, generando lobos y gatos con sus estadísticas por nivel y mostrando el botón de reinicio al finalizar.
    /// </summary>
    public class GestorNiveles : MonoBehaviour
    {
        [Header("Prefabs")]
        [SerializeField] private GameObject wolfPrefab;
        [SerializeField] private GameObject catPrefab;

        [Header("Jugador")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private ComponenteVida playerHealth;

        [Header("Interfaz (UI)")]
        [SerializeField] private Text levelStatusText;
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private Button restartButton;

        [Header("Estadísticas Base del Lobo")]
        // wolfBaseSpeed: velocidad base del lobo normal (el gato normal usa el doble: wolfBaseSpeed * 2).
        [SerializeField] private float wolfBaseSpeed = 4.0f;
        // wolfBaseDamage: daño base del lobo normal (el gato normal usa la mitad: wolfBaseDamage * 0.5).
        [SerializeField] private float wolfBaseDamage = 10.0f;
        [SerializeField] private float wolfBaseRange = 1.9f;
        [SerializeField] private float wolfBaseHealth = 100f;

        [Header("Lobo Jefe (Nivel 5)")]
        // bossWolfScaleMultiplier: multiplicador de tamaño del lobo del nivel 5 respecto al lobo normal.
        [SerializeField] private float bossWolfScaleMultiplier = 1.35f;
        [SerializeField] private float bossWolfSpeed = 2.6f;
        [SerializeField] private float bossWolfDamage = 18.0f;
        [SerializeField] private float bossWolfRange = 2.3f;
        [SerializeField] private float bossWolfHealth = 180f;

        [Header("Gato Jefe (Nivel 6)")]
        // bossCatScaleMultiplier: multiplicador de tamaño del gato grande del nivel 6 (2.0 = misma altura que un lobo).
        [SerializeField] private float bossCatScaleMultiplier = 2.0f;
        [SerializeField] private float bossCatHealth = 150f;

        [Header("Configuración de Aparición")]
        [SerializeField] private float mapHalfExtent = 32f;
        [SerializeField] private float minDistanceFromPlayer = 10f;
        [SerializeField] private float maxDistanceFromPlayer = 22f;
        [SerializeField] private float spawnY = 0.05f;
        [SerializeField] private float nextLevelDelay = 1.25f;

        private const int TotalNiveles = 6;
        private int _nivelActual = 1;
        private readonly List<ControladorEnemigo> _enemigosActivos = new List<ControladorEnemigo>();
        private Coroutine _corutinaTransicion;
        private Vector3 _posicionInicialJugador;
        private Quaternion _rotacionInicialJugador;

        private void Awake()
        {
            if (restartButton != null)
            {
                restartButton.onClick.AddListener(ReiniciarJuego);
            }
        }

        private void Start()
        {
            ResolverJugador();

            if (playerTransform != null)
            {
                _posicionInicialJugador = playerTransform.position;
                _rotacionInicialJugador = playerTransform.rotation;
            }

            if (victoryPanel != null)
            {
                victoryPanel.SetActive(false);
            }

            IniciarNivel(1);
        }

        /// <summary>
        /// Busca automáticamente al jugador con tag "Player" si no se asignó en el Inspector y obtiene su ComponenteVida.
        /// (No recibe parámetros).
        /// </summary>
        private void ResolverJugador()
        {
            if (playerTransform == null)
            {
                GameObject jugadorObj = GameObject.FindGameObjectWithTag("Player");
                if (jugadorObj != null)
                {
                    playerTransform = jugadorObj.transform;
                }
            }

            if (playerHealth == null && playerTransform != null)
            {
                playerHealth = playerTransform.GetComponent<ComponenteVida>();
            }
        }

        /// <summary>
        /// Reinicia la partida por completo: borra enemigos, oculta el panel de victoria, devuelve al jugador a su posición y vida inicial, y arranca el Nivel 1.
        /// (No recibe parámetros).
        /// </summary>
        public void ReiniciarJuego()
        {
            if (_corutinaTransicion != null)
            {
                StopCoroutine(_corutinaTransicion);
                _corutinaTransicion = null;
            }

            LimpiarEnemigosActivos();

            if (victoryPanel != null)
            {
                victoryPanel.SetActive(false);
            }

            ResolverJugador();
            if (playerTransform != null)
            {
                CharacterController cc = playerTransform.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                playerTransform.position = _posicionInicialJugador;
                playerTransform.rotation = _rotacionInicialJugador;
                if (cc != null) cc.enabled = true;
            }

            if (playerHealth != null)
            {
                playerHealth.ReiniciarVida();
            }

            IniciarNivel(1);
        }

        /// <summary>
        /// Inicia la oleada de enemigos correspondiente al número de nivel indicado.
        /// - numeroNivel: número del 1 al 6; si pasas otro valor distinto (por ejemplo 3), comenzará directamente en ese nivel
        ///   con sus enemigos configurados; si está fuera de 1..6, no generará enemigos.
        /// </summary>
        private void IniciarNivel(int numeroNivel)
        {
            _nivelActual = numeroNivel;
            LimpiarEnemigosActivos();

            switch (numeroNivel)
            {
                case 1:
                    // Nivel 1: 1 lobo normal
                    GenerarLobo(1f, wolfBaseSpeed, wolfBaseDamage, wolfBaseRange, wolfBaseHealth, "Wolf_L1");
                    break;

                case 2:
                    // Nivel 2: 2 lobos normales
                    for (int i = 1; i <= 2; i++)
                    {
                        GenerarLobo(1f, wolfBaseSpeed, wolfBaseDamage, wolfBaseRange, wolfBaseHealth, $"Wolf_L2_{i}");
                    }
                    break;

                case 3:
                    // Nivel 3: 2 lobos normales + 1 gato normal
                    for (int i = 1; i <= 2; i++)
                    {
                        GenerarLobo(1f, wolfBaseSpeed, wolfBaseDamage, wolfBaseRange, wolfBaseHealth, $"Wolf_L3_{i}");
                    }
                    GenerarGatoNormal("Cat_L3_1");
                    break;

                case 4:
                    // Nivel 4: 3 lobos normales + 2 gatos normales
                    for (int i = 1; i <= 3; i++)
                    {
                        GenerarLobo(1f, wolfBaseSpeed, wolfBaseDamage, wolfBaseRange, wolfBaseHealth, $"Wolf_L4_{i}");
                    }
                    for (int i = 1; i <= 2; i++)
                    {
                        GenerarGatoNormal($"Cat_L4_{i}");
                    }
                    break;

                case 5:
                    // Nivel 5: 1 lobo aumentado de tamaño, más ataque y menos velocidad
                    GenerarLobo(bossWolfScaleMultiplier, bossWolfSpeed, bossWolfDamage, bossWolfRange, bossWolfHealth, "WolfBoss_L5");
                    break;

                case 6:
                    // Nivel 6: 4 gatos normales + 1 gato tamaño lobo con ataque igual al lobo normal
                    for (int i = 1; i <= 4; i++)
                    {
                        GenerarGatoNormal($"Cat_L6_{i}");
                    }
                    GenerarGato(
                        bossCatScaleMultiplier,
                        wolfBaseSpeed * 2f,
                        wolfBaseDamage,
                        wolfBaseRange,
                        bossCatHealth,
                        "CatBoss_L6"
                    );
                    break;
            }

            ActualizarInterfazNivel();
        }

        /// <summary>
        /// Genera un gato normal (doble de velocidad del lobo, mitad de ataque y mitad de altura).
        /// - nombreEnemigo: cambia únicamente el nombre del GameObject en la jerarquía de Unity.
        /// </summary>
        private void GenerarGatoNormal(string nombreEnemigo)
        {
            GenerarGato(1f, wolfBaseSpeed * 2f, wolfBaseDamage * 0.5f, 1.6f, wolfBaseHealth, nombreEnemigo);
        }

        /// <summary>
        /// Genera un lobo en el mapa aplicando el multiplicador de escala y las estadísticas indicadas.
        /// - multiplicadorEscala: subirlo agranda el lobo (ej. 1.35 = 35% más grande); bajarlo lo encoge.
        /// - velocidad: velocidad de persecución del lobo.
        /// - dano: daño por golpe que hace al jugador.
        /// - alcance: distancia a la que ataca al jugador.
        /// - vidaMaxima: vida total del lobo.
        /// - nombreEnemigo: nombre con el que aparece en la jerarquía.
        /// </summary>
        private void GenerarLobo(float multiplicadorEscala, float velocidad, float dano, float alcance, float vidaMaxima, string nombreEnemigo)
        {
            if (wolfPrefab == null)
            {
                Debug.LogError("[GestorNiveles] wolfPrefab no está asignado.");
                return;
            }

            GenerarEnemigo(wolfPrefab, multiplicadorEscala, velocidad, dano, alcance, vidaMaxima, nombreEnemigo);
        }

        /// <summary>
        /// Genera un gato enemigo en el mapa aplicando el multiplicador de escala y las estadísticas indicadas.
        /// - multiplicadorEscala: 1.0 es mitad de un lobo; 2.0 es del mismo tamaño que un lobo normal.
        /// - velocidad: velocidad de persecución del gato.
        /// - dano: daño por golpe que hace al jugador.
        /// - alcance: distancia a la que ataca al jugador.
        /// - vidaMaxima: vida total del gato.
        /// - nombreEnemigo: nombre con el que aparece en la jerarquía.
        /// </summary>
        private void GenerarGato(float multiplicadorEscala, float velocidad, float dano, float alcance, float vidaMaxima, string nombreEnemigo)
        {
            if (catPrefab == null)
            {
                Debug.LogError("[GestorNiveles] catPrefab no está asignado.");
                return;
            }

            GenerarEnemigo(catPrefab, multiplicadorEscala, velocidad, dano, alcance, vidaMaxima, nombreEnemigo);
        }

        /// <summary>
        /// Instancia cualquier prefab de enemigo en una posición libre, aplica escala/vida/estadísticas y lo registra en la oleada actual.
        /// - prefab: prefab base a instanciar (lobo o gato).
        /// - multiplicadorEscala: multiplica el tamaño original del prefab; valores > 1 lo hacen más grande, < 1 más pequeño.
        /// - velocidad: velocidad de movimiento en metros/segundo.
        /// - dano: daño que inflige cada ataque.
        /// - alcance: distancia de ataque en metros.
        /// - vidaMaxima: puntos de vida iniciales y máximos del enemigo.
        /// - nombreEnemigo: nombre asignado al objeto instanciado.
        /// </summary>
        private void GenerarEnemigo(GameObject prefab, float multiplicadorEscala, float velocidad, float dano, float alcance, float vidaMaxima, string nombreEnemigo)
        {
            Vector3 posicionAparicion = BuscarPosicionAparicionValida(minDistanceFromPlayer, maxDistanceFromPlayer);
            GameObject instancia = Instantiate(prefab, posicionAparicion, Quaternion.identity);
            instancia.name = nombreEnemigo;

            if (!Mathf.Approximately(multiplicadorEscala, 1f))
            {
                instancia.transform.localScale *= multiplicadorEscala;
            }

            ComponenteVida vida = instancia.GetComponent<ComponenteVida>();
            if (vida != null)
            {
                vida.EstablecerVidaMaxima(vidaMaxima, true);
            }

            ControladorEnemigo enemigo = instancia.GetComponent<ControladorEnemigo>();
            if (enemigo != null)
            {
                enemigo.ConfigurarEstadisticas(velocidad, dano, alcance, false);
                enemigo.AlSerDerrotado += ManejarEnemigoDerrotado;
                _enemigosActivos.Add(enemigo);
            }
        }

        /// <summary>
        /// Se ejecuta cuando un enemigo de la oleada muere; actualiza el contador y pasa al siguiente nivel (o muestra la victoria) si ya no quedan enemigos.
        /// - enemigo: referencia al ControladorEnemigo que acaba de ser derrotado para retirarlo de la lista activa.
        /// </summary>
        private void ManejarEnemigoDerrotado(ControladorEnemigo enemigo)
        {
            if (enemigo != null)
            {
                enemigo.AlSerDerrotado -= ManejarEnemigoDerrotado;
                _enemigosActivos.Remove(enemigo);
            }

            ActualizarInterfazNivel();

            if (_enemigosActivos.Count == 0 && _corutinaTransicion == null)
            {
                if (_nivelActual < TotalNiveles)
                {
                    _corutinaTransicion = StartCoroutine(AvanzarSiguienteNivelRutina(nextLevelDelay));
                }
                else
                {
                    MostrarInterfazVictoria();
                }
            }
        }

        /// <summary>
        /// Espera unos segundos tras completar un nivel antes de iniciar el siguiente.
        /// - esperaSegundos: si lo aumentas, habrá una pausa más larga entre niveles; si lo pones en 0, el siguiente nivel inicia de inmediato.
        /// </summary>
        private IEnumerator AvanzarSiguienteNivelRutina(float esperaSegundos)
        {
            if (levelStatusText != null)
            {
                levelStatusText.text = $"¡Nivel {_nivelActual} completado!";
            }

            yield return new WaitForSeconds(esperaSegundos);
            _corutinaTransicion = null;
            IniciarNivel(_nivelActual + 1);
        }

        /// <summary>
        /// Muestra el panel de victoria con el botón centrado de Reiniciar y desbloquea el cursor del ratón.
        /// (No recibe parámetros).
        /// </summary>
        private void MostrarInterfazVictoria()
        {
            if (levelStatusText != null)
            {
                levelStatusText.text = "¡Completaste todos los niveles!";
            }

            if (victoryPanel != null)
            {
                victoryPanel.SetActive(true);
            }

            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        /// <summary>
        /// Actualiza el texto superior del HUD con el nivel actual y la cantidad de enemigos restantes.
        /// (No recibe parámetros).
        /// </summary>
        private void ActualizarInterfazNivel()
        {
            if (levelStatusText != null)
            {
                levelStatusText.text = $"Nivel {_nivelActual} / {TotalNiveles}  |  Enemigos: {_enemigosActivos.Count}";
            }
        }

        /// <summary>
        /// Elimina todos los enemigos activos en la escena y limpia la lista interna.
        /// (No recibe parámetros).
        /// </summary>
        private void LimpiarEnemigosActivos()
        {
            foreach (ControladorEnemigo enemigo in _enemigosActivos)
            {
                if (enemigo != null)
                {
                    enemigo.AlSerDerrotado -= ManejarEnemigoDerrotado;
                    Destroy(enemigo.gameObject);
                }
            }
            _enemigosActivos.Clear();
        }

        /// <summary>
        /// Busca una posición aleatoria alrededor del jugador libre de obstáculos para generar un enemigo.
        /// - distanciaMinima: si la subes, los enemigos aparecerán más lejos del jugador; si la bajas, aparecerán más cerca.
        /// - distanciaMaxima: si la subes, los enemigos podrán aparecer mucho más dispersos por el mapa.
        /// </summary>
        private Vector3 BuscarPosicionAparicionValida(float distanciaMinima, float distanciaMaxima)
        {
            Vector3 posicionJugador = playerTransform != null ? playerTransform.position : Vector3.zero;

            for (int i = 0; i < 40; i++)
            {
                float angulo = Random.Range(0f, Mathf.PI * 2f);
                float radio = Random.Range(distanciaMinima, distanciaMaxima);
                float x = Mathf.Clamp(posicionJugador.x + Mathf.Cos(angulo) * radio, -mapHalfExtent, mapHalfExtent);
                float z = Mathf.Clamp(posicionJugador.z + Mathf.Sin(angulo) * radio, -mapHalfExtent, mapHalfExtent);

                Vector3 candidataPlana = new Vector3(x, 0f, z);
                Vector3 jugadorPlano = new Vector3(posicionJugador.x, 0f, posicionJugador.z);
                if (Vector3.Distance(candidataPlana, jugadorPlano) < distanciaMinima)
                {
                    continue;
                }

                Collider[] impactos = Physics.OverlapSphere(new Vector3(x, 1.2f, z), 1.2f);
                bool bloqueado = false;
                foreach (Collider col in impactos)
                {
                    if (col.gameObject.name != "Ground")
                    {
                        bloqueado = true;
                        break;
                    }
                }

                if (!bloqueado)
                {
                    return new Vector3(x, spawnY, z);
                }
            }

            return new Vector3(
                Mathf.Clamp(posicionJugador.x + distanciaMinima, -mapHalfExtent, mapHalfExtent),
                spawnY,
                Mathf.Clamp(posicionJugador.z, -mapHalfExtent, mapHalfExtent)
            );
        }
    }
}
```

---

## CamaraTerceraPersona.cs

Ruta: `Assets/Scripts/CamaraTerceraPersona.cs`

```csharp
using UnityEngine;
using UnityEngine.InputSystem;

namespace GatoGame
{
    /// <summary>
    /// Cámara suave en tercera persona que sigue al personaje, orbita con clic derecho y hace zoom con la rueda del ratón.
    /// </summary>
    public class CamaraTerceraPersona : MonoBehaviour
    {
        // target: Transform del personaje que seguirá la cámara.
        [SerializeField] private Transform target;
        // targetOffset: desplazamiento del punto al que mira la cámara (subir Y apunta más arriba del personaje).
        [SerializeField] private Vector3 targetOffset = new Vector3(0f, 0.6f, 0f);
        // distance: distancia actual de la cámara al personaje; bajarlo acerca la cámara, subirlo la aleja.
        [SerializeField] private float distance = 4.0f;
        // minDistance / maxDistance: límites mínimo y máximo del zoom con la rueda del ratón.
        [SerializeField] private float minDistance = 2.0f;
        [SerializeField] private float maxDistance = 10.0f;
        // yaw / pitch: ángulos horizontal y vertical iniciales de la cámara en grados.
        [SerializeField] private float yaw = 0f;
        [SerializeField] private float pitch = 20f;
        // sensitivity: sensibilidad al girar la cámara con clic derecho; subirlo gira más rápido.
        [SerializeField] private float sensitivity = 0.2f;
        // zoomSpeed: rapidez con la que acerca/aleja la rueda del ratón.
        [SerializeField] private float zoomSpeed = 0.5f;
        // followSmoothTime: suavizado del seguimiento; 0 es instantáneo, valores mayores hacen que la cámara siga con más retraso suave.
        [SerializeField] private float followSmoothTime = 0.08f;

        private Vector3 _velocidadActual;

        /// <summary>
        /// Cambia el objetivo que sigue la cámara en tiempo de ejecución.
        /// - nuevoObjetivo: si pasas otro Transform, la cámara pasará a seguir a ese objeto; si es null, dejará de moverse.
        /// </summary>
        public void EstablecerObjetivo(Transform nuevoObjetivo)
        {
            target = nuevoObjetivo;
        }

        private void LateUpdate()
        {
            if (target == null) return;

            ManejarEntradaCamara(sensitivity, zoomSpeed);

            Quaternion rotacion = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 puntoEnfoque = target.position + targetOffset;
            Vector3 posicionDeseada = puntoEnfoque - (rotacion * Vector3.forward * distance);

            transform.position = Vector3.SmoothDamp(transform.position, posicionDeseada, ref _velocidadActual, followSmoothTime);
            transform.LookAt(puntoEnfoque);
        }

        /// <summary>
        /// Lee el clic derecho para rotar la cámara y la rueda del ratón para hacer zoom.
        /// - sensibilidadGiro: si la aumentas, la cámara rotará más rápido al mover el ratón; si la bajas, girará más lento.
        /// - velocidadZoom: si la aumentas, cada giro de rueda acercará o alejará más distancia; si la bajas, el zoom será más gradual.
        /// </summary>
        private void ManejarEntradaCamara(float sensibilidadGiro, float velocidadZoom)
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            if (mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * sensibilidadGiro;
                pitch = Mathf.Clamp(pitch - delta.y * sensibilidadGiro, 5f, 70f);
            }

            float rueda = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(rueda) > 0.01f)
            {
                distance = Mathf.Clamp(distance - (rueda * 0.01f * velocidadZoom), minDistance, maxDistance);
            }
        }
    }
}
```

---

## PlayerHealthHUD.cs

Ruta: `Assets/Scripts/PlayerHealthHUD.cs`

```csharp
using UnityEngine;
using UnityEngine.UI;

namespace GatoGame
{
    /// <summary>
    /// HUD en pantalla que muestra el porcentaje y la barra de vida actual del jugador.
    /// </summary>
    public class PlayerHealthHUD : MonoBehaviour
    {
        [SerializeField] private ComponenteVida playerHealth;
        [SerializeField] private Image fillImage;
        [SerializeField] private Text healthText;

        private void OnEnable()
        {
            if (playerHealth != null)
            {
                playerHealth.AlCambiarVida += ActualizarHUD;
            }
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.AlCambiarVida -= ActualizarHUD;
            }
        }

        /// <summary>
        /// Cambia el jugador al que escucha este HUD y actualiza la barra de vida.
        /// </summary>
        public void EstablecerJugador(ComponenteVida nuevoJugador)
        {
            if (playerHealth != null)
            {
                playerHealth.AlCambiarVida -= ActualizarHUD;
            }

            playerHealth = nuevoJugador;

            if (playerHealth != null)
            {
                playerHealth.AlCambiarVida += ActualizarHUD;
                ActualizarHUD(playerHealth.VidaActual, playerHealth.VidaMaxima);
            }
        }

        private void Start()
        {
            if (playerHealth == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null)
                {
                    playerHealth = playerObj.GetComponent<ComponenteVida>();
                    if (playerHealth != null)
                    {
                        playerHealth.AlCambiarVida += ActualizarHUD;
                    }
                }
            }

            if (playerHealth != null)
            {
                ActualizarHUD(playerHealth.VidaActual, playerHealth.VidaMaxima);
            }
        }

        /// <summary>
        /// Actualiza el relleno de la barra y el porcentaje de vida en pantalla.
        /// - vidaActual: vida restante del jugador; si es menor que vidaMaxima, la barra se vacía proporcionalmente.
        /// - vidaMaxima: vida total de referencia; si cambia, recalcula el porcentaje mostrado (0% a 100%).
        /// </summary>
        private void ActualizarHUD(float vidaActual, float vidaMaxima)
        {
            float proporcion = vidaMaxima > 0f ? Mathf.Clamp01(vidaActual / vidaMaxima) : 0f;

            if (fillImage != null)
            {
                fillImage.fillAmount = proporcion;
            }

            if (healthText != null)
            {
                healthText.text = $"Jugador: {Mathf.RoundToInt(proporcion * 100f)}%";
            }
        }
    }
}
```

---

## WorldHealthBar.cs

Ruta: `Assets/Scripts/WorldHealthBar.cs`

```csharp
using UnityEngine;
using UnityEngine.UI;

namespace GatoGame
{
    /// <summary>
    /// Barra de vida en espacio del mundo colocada sobre la cabeza de un enemigo que siempre mira hacia la cámara principal.
    /// </summary>
    public class WorldHealthBar : MonoBehaviour
    {
        [SerializeField] private ComponenteVida healthComponent;
        [SerializeField] private Image fillImage;
        [SerializeField] private Text healthText;

        private Camera _camaraPrincipal;

        private void Awake()
        {
            if (healthComponent == null)
            {
                healthComponent = GetComponentInParent<ComponenteVida>();
            }
        }

        private void OnEnable()
        {
            if (healthComponent != null)
            {
                healthComponent.AlCambiarVida += ActualizarBarra;
            }
        }

        private void OnDisable()
        {
            if (healthComponent != null)
            {
                healthComponent.AlCambiarVida -= ActualizarBarra;
            }
        }

        private void Start()
        {
            _camaraPrincipal = Camera.main;
            if (healthComponent != null)
            {
                ActualizarBarra(healthComponent.VidaActual, healthComponent.VidaMaxima);
            }
        }

        private void LateUpdate()
        {
            if (_camaraPrincipal == null)
            {
                _camaraPrincipal = Camera.main;
                if (_camaraPrincipal == null) return;
            }

            transform.rotation = _camaraPrincipal.transform.rotation;
        }

        /// <summary>
        /// Actualiza el relleno de la barra flotante y el texto de porcentaje sobre el enemigo.
        /// - vidaActual: vida restante del enemigo; controla cuánto se llena la barra.
        /// - vidaMaxima: vida máxima del enemigo; sirve de base para calcular el porcentaje (0% a 100%).
        /// </summary>
        private void ActualizarBarra(float vidaActual, float vidaMaxima)
        {
            float proporcion = vidaMaxima > 0f ? Mathf.Clamp01(vidaActual / vidaMaxima) : 0f;

            if (fillImage != null)
            {
                fillImage.fillAmount = proporcion;
            }

            if (healthText != null)
            {
                healthText.text = $"{Mathf.RoundToInt(proporcion * 100f)}%";
            }
        }
    }
}
```

