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

        private Color _baseFillColor = new Color(0.22f, 0.78f, 0.35f, 1f);
        private float _targetFill = 1f;
        private float _lastNormalizedHealth = -1f;
        private float _feedbackTimer;
        private Color _feedbackColor;

        private static readonly Color WarningColor = new Color(0.95f, 0.65f, 0.12f, 1f);
        private static readonly Color CriticalColor = new Color(0.88f, 0.20f, 0.20f, 1f);
        private static readonly Color DamageFlashColor = new Color(1f, 0.35f, 0.35f, 1f);
        private static readonly Color HealFlashColor = new Color(0.45f, 1f, 0.60f, 1f);

        private void Awake()
        {
            if (fillImage != null)
            {
                _baseFillColor = fillImage.color;
                fillImage.raycastTarget = false;
            }
            if (healthText != null)
            {
                healthText.raycastTarget = false;
            }
        }

        private void OnEnable()
        {
            if (playerHealth != null)
            {
                playerHealth.AlCambiarVida -= ActualizarHUD;
                playerHealth.AlCambiarVida += ActualizarHUD;
                ActualizarHUD(playerHealth.VidaActual, playerHealth.VidaMaxima);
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
            _lastNormalizedHealth = -1f;
            _feedbackTimer = 0f;

            if (playerHealth != null)
            {
                if (isActiveAndEnabled)
                {
                    playerHealth.AlCambiarVida -= ActualizarHUD;
                    playerHealth.AlCambiarVida += ActualizarHUD;
                }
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
                        playerHealth.AlCambiarVida -= ActualizarHUD;
                        playerHealth.AlCambiarVida += ActualizarHUD;
                    }
                }
            }

            if (playerHealth != null)
            {
                ActualizarHUD(playerHealth.VidaActual, playerHealth.VidaMaxima);
            }
        }

        private void Update()
        {
            if (fillImage == null) return;

            if (!Mathf.Approximately(fillImage.fillAmount, _targetFill))
            {
                fillImage.fillAmount = Mathf.MoveTowards(fillImage.fillAmount, _targetFill, Time.unscaledDeltaTime * 3.5f);
            }

            Color estadoColor = ObtenerColorPorEstado(_targetFill);
            if (_targetFill <= 0.25f && _targetFill > 0f)
            {
                float pulso = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f);
                estadoColor = Color.Lerp(estadoColor, Color.white, pulso * 0.22f);
            }

            if (_feedbackTimer > 0f)
            {
                _feedbackTimer = Mathf.Max(0f, _feedbackTimer - Time.unscaledDeltaTime);
                float t = _feedbackTimer / 0.22f;
                fillImage.color = Color.Lerp(estadoColor, _feedbackColor, t);
            }
            else
            {
                fillImage.color = estadoColor;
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
            _targetFill = proporcion;

            if (_lastNormalizedHealth >= 0f)
            {
                if (proporcion < _lastNormalizedHealth - 0.001f)
                {
                    _feedbackColor = DamageFlashColor;
                    _feedbackTimer = 0.22f;
                }
                else if (proporcion > _lastNormalizedHealth + 0.001f)
                {
                    _feedbackColor = HealFlashColor;
                    _feedbackTimer = 0.22f;
                }
            }
            else if (fillImage != null)
            {
                fillImage.fillAmount = proporcion;
            }

            _lastNormalizedHealth = proporcion;

            if (healthText != null)
            {
                healthText.text = $"Jugador: {Mathf.RoundToInt(proporcion * 100f)}%";
            }
        }

        private Color ObtenerColorPorEstado(float proporcion)
        {
            if (proporcion <= 0.25f) return CriticalColor;
            if (proporcion <= 0.50f) return WarningColor;
            return _baseFillColor;
        }
    }
}
