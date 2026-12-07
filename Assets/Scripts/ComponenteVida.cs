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

        private bool _muerteNotificada;

        private void Awake()
        {
            VidaActual = maxHealth;
            _muerteNotificada = VidaActual <= 0f;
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

            if (VidaActual <= 0f && !_muerteNotificada)
            {
                _muerteNotificada = true;
                AlMorir?.Invoke();
            }
        }

        /// <summary>
        /// Restaura un porcentaje de la vida máxima del personaje (ej. 0.10f = +10%).
        /// </summary>
        public void CurarPorcentaje(float porcentaje)
        {
            if (EstaMuerto || porcentaje <= 0f || VidaActual >= maxHealth) return;
            VidaActual = Mathf.Min(maxHealth, VidaActual + maxHealth * porcentaje);
            AlCambiarVida?.Invoke(VidaActual, maxHealth);
        }

        public void ReiniciarVida()
        {
            VidaActual = maxHealth;
            _muerteNotificada = false;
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
                _muerteNotificada = false;
            }
            else
            {
                VidaActual = Mathf.Min(VidaActual, maxHealth);
            }
            AlCambiarVida?.Invoke(VidaActual, maxHealth);
        }
    }
}
