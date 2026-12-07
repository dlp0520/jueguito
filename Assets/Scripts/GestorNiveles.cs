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
        // wolfBaseDamage: daño base del lobo normal (el gato normal usa 2% por prefab).
        [SerializeField] private float wolfBaseDamage = 5.0f;
        [SerializeField] private float wolfBaseRange = 1.9f;
        [SerializeField] private float wolfBaseHealth = 100f;

        [Header("Lobo Jefe (Nivel 5)")]
        // bossWolfScaleMultiplier: multiplicador de tamaño del lobo del nivel 5 respecto al lobo normal.
        [SerializeField] private float bossWolfScaleMultiplier = 1.35f;
        [SerializeField] private float bossWolfSpeed = 2.6f;
        [SerializeField] private float bossWolfDamage = 7.0f;
        [SerializeField] private float bossWolfRange = 2.3f;
        [SerializeField] private float bossWolfHealth = 180f;

        [Header("Gato Jefe (Nivel 6)")]
        // bossCatScaleMultiplier: multiplicador de tamaño del gato grande del nivel 6 (2.0 = misma altura que un lobo).
        [SerializeField] private float bossCatScaleMultiplier = 2.0f;
        [SerializeField] private float bossCatHealth = 150f;

        [Header("Configuración de Aparición")]
        [SerializeField] private float mapHalfExtent = 60f;
        [SerializeField] private float minDistanceFromPlayer = 10f;
        [SerializeField] private float maxDistanceFromPlayer = 22f;
        [SerializeField] private float spawnY = 0.05f;
        [SerializeField] private float nextLevelDelay = 1.25f;

        private const int TotalNiveles = 6;
        private const float AlturaCaidaLimite = -15f;
        private int _nivelActual = 1;
        private readonly List<ControladorEnemigo> _enemigosActivos = new List<ControladorEnemigo>();
        private readonly Dictionary<Transform, (Vector3 pos, Quaternion rot)> _posicionesIniciales = new Dictionary<Transform, (Vector3, Quaternion)>();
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

            if (victoryPanel != null)
            {
                victoryPanel.SetActive(false);
            }

            IniciarNivel(1);
        }

        private void Update()
        {
            if (playerTransform == null || !playerTransform.gameObject.activeInHierarchy)
            {
                ResolverJugador();
            }

            VerificarOleadaActiva();
        }

        private void OnDestroy()
        {
            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(ReiniciarJuego);
            }

            foreach (ControladorEnemigo enemigo in _enemigosActivos)
            {
                if (enemigo != null)
                {
                    enemigo.AlSerDerrotado -= ManejarEnemigoDerrotado;
                }
            }
            _enemigosActivos.Clear();
        }

        /// <summary>
        /// Busca automáticamente al jugador activo con tag "Player" si no se asignó o quedó inactivo y obtiene su ComponenteVida.
        /// (No recibe parámetros).
        /// </summary>
        private void ResolverJugador()
        {
            if (playerTransform == null || !playerTransform.gameObject.activeInHierarchy)
            {
                GameObject jugadorObj = GameObject.FindGameObjectWithTag("Player");
                if (jugadorObj != null && jugadorObj.activeInHierarchy)
                {
                    playerTransform = jugadorObj.transform;
                    playerHealth = playerTransform.GetComponent<ComponenteVida>();
                }
            }

            if (playerTransform != null)
            {
                if (playerHealth == null)
                {
                    playerHealth = playerTransform.GetComponent<ComponenteVida>();
                }

                if (!_posicionesIniciales.ContainsKey(playerTransform))
                {
                    _posicionesIniciales[playerTransform] = (playerTransform.position, playerTransform.rotation);
                }

                (_posicionInicialJugador, _rotacionInicialJugador) = _posicionesIniciales[playerTransform];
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

            SpawnerCruzVerde spawner = FindAnyObjectByType<SpawnerCruzVerde>();
            if (spawner != null)
            {
                spawner.ReiniciarSpawner();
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
                        Mathf.Max(wolfBaseRange, 2.3f),
                        bossCatHealth,
                        "CatBoss_L6",
                        true
                    );
                    break;
            }

            ActualizarInterfazNivel();
        }

        /// <summary>
        /// Genera un gato normal (mantiene sus estadísticas base del prefab: 2% de daño).
        /// - nombreEnemigo: cambia únicamente el nombre del GameObject en la jerarquía de Unity.
        /// </summary>
        private void GenerarGatoNormal(string nombreEnemigo)
        {
            GenerarGato(1f, wolfBaseSpeed * 2f, 2f, 2.0f, wolfBaseHealth, nombreEnemigo, false);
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
        private void GenerarGato(float multiplicadorEscala, float velocidad, float dano, float alcance, float vidaMaxima, string nombreEnemigo, bool aplicarEstadisticasCatAI = false)
        {
            if (catPrefab == null)
            {
                Debug.LogError("[GestorNiveles] catPrefab no está asignado.");
                return;
            }

            GenerarEnemigo(catPrefab, multiplicadorEscala, velocidad, dano, alcance, vidaMaxima, nombreEnemigo, aplicarEstadisticasCatAI);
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
        private void GenerarEnemigo(GameObject prefab, float multiplicadorEscala, float velocidad, float dano, float alcance, float vidaMaxima, string nombreEnemigo, bool aplicarEstadisticasCatAI = false)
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

            if (aplicarEstadisticasCatAI)
            {
                CatPlatformAI catAI = instancia.GetComponent<CatPlatformAI>();
                if (catAI != null)
                {
                    catAI.ConfigurarEstadisticas(velocidad, dano, alcance);
                }
            }
        }

        /// <summary>
        /// Se ejecuta cuando un enemigo de la oleada muere; actualiza el contador y pasa al siguiente nivel (o muestra la victoria) si ya no quedan enemigos.
        /// - enemigo: referencia al ControladorEnemigo que acaba de ser derrotado para retirarlo de la lista activa.
        /// </summary>
        private void ManejarEnemigoDerrotado(ControladorEnemigo enemigo)
        {
            if (enemigo == null) return;

            enemigo.AlSerDerrotado -= ManejarEnemigoDerrotado;
            if (!_enemigosActivos.Remove(enemigo))
            {
                return;
            }

            ActualizarInterfazNivel();
            ComprobarFinDeOleada();
        }

        private void VerificarOleadaActiva()
        {
            if (_corutinaTransicion != null || _enemigosActivos.Count == 0) return;

            bool huboCambios = false;
            for (int i = _enemigosActivos.Count - 1; i >= 0; i--)
            {
                ControladorEnemigo enemigo = _enemigosActivos[i];
                if (enemigo == null)
                {
                    _enemigosActivos.RemoveAt(i);
                    huboCambios = true;
                    continue;
                }

                if (enemigo.transform.position.y < AlturaCaidaLimite)
                {
                    enemigo.AlSerDerrotado -= ManejarEnemigoDerrotado;
                    _enemigosActivos.RemoveAt(i);
                    Destroy(enemigo.gameObject);
                    huboCambios = true;
                }
            }

            if (huboCambios)
            {
                ActualizarInterfazNivel();
                ComprobarFinDeOleada();
            }
        }

        private void ComprobarFinDeOleada()
        {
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

                Collider[] impactos = Physics.OverlapSphere(new Vector3(x, 1.2f, z), 1.2f, ~0, QueryTriggerInteraction.Ignore);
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
