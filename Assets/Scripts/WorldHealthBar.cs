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
        private Color _baseFillColor = new Color(0.86f, 0.2f, 0.2f, 1f);

        private void Awake()
        {
            if (healthComponent == null)
            {
                healthComponent = GetComponentInParent<ComponenteVida>();
            }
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
            if (healthComponent != null)
            {
                healthComponent.AlCambiarVida -= ActualizarBarra;
                healthComponent.AlCambiarVida += ActualizarBarra;
                ActualizarBarra(healthComponent.VidaActual, healthComponent.VidaMaxima);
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
                fillImage.color = proporcion <= 0.25f
                    ? new Color(0.95f, 0.15f, 0.15f, 1f)
                    : (proporcion <= 0.50f ? new Color(0.95f, 0.55f, 0.15f, 1f) : _baseFillColor);
            }

            if (healthText != null)
            {
                healthText.text = $"{Mathf.RoundToInt(proporcion * 100f)}%";
            }
        }
    }
}
