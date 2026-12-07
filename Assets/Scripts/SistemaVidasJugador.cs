using UnityEngine;
using UnityEngine.UI;

namespace GatoGame
{
    /// <summary>
    /// Gestiona las vidas del jugador (inicia con 3 vidas), actualiza el HUD y muestra Game Over al llegar a 0.
    /// </summary>
    public class SistemaVidasJugador : MonoBehaviour
    {
        public static SistemaVidasJugador Instance { get; private set; }

        [Header("Configuración de Vidas")]
        [SerializeField] private int vidasIniciales = 3;
        [SerializeField] private int vidasMaximas = 9;

        [Header("UI")]
        [SerializeField] private Text textoVidas;
        [SerializeField] private GameObject panelGameOver;

        private int _vidasActuales;
        private ComponenteVida _vidaJugadorActual;

        public int VidasActuales => _vidasActuales;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _vidasActuales = vidasIniciales;
        }

        private void Start()
        {
            if (panelGameOver != null) panelGameOver.SetActive(false);
            VincularJugadorActivo();
            ActualizarUI();
        }

        private void Update()
        {
            if (_vidaJugadorActual == null || !_vidaJugadorActual.gameObject.activeInHierarchy)
            {
                VincularJugadorActivo();
            }
        }

        /// <summary>
        /// Incrementa las vidas del jugador (usado por la Cruz Verde).
        /// </summary>
        public void AgregarVida(int cantidad = 1)
        {
            _vidasActuales = Mathf.Clamp(_vidasActuales + cantidad, 0, vidasMaximas);
            ActualizarUI();
        }

        /// <summary>
        /// Reinicia las vidas al valor inicial (3) y oculta Game Over.
        /// </summary>
        public void ReiniciarVidas()
        {
            _vidasActuales = vidasIniciales;
            if (panelGameOver != null) panelGameOver.SetActive(false);
            Time.timeScale = 1f;
            VincularJugadorActivo();
            ActualizarUI();
            var gestor = FindAnyObjectByType<GestorNiveles>();
            if (gestor != null) gestor.ReiniciarJuego();
        }

        /// <summary>
        /// Reinicia la partida y las vidas, oculta la pantalla de muerte y vuelve al menú principal.
        /// </summary>
        public void VolverAlMenuPrincipal()
        {
            _vidasActuales = vidasIniciales;
            if (panelGameOver != null) panelGameOver.SetActive(false);
            VincularJugadorActivo();
            ActualizarUI();

            var gestor = FindAnyObjectByType<GestorNiveles>();
            if (gestor != null) gestor.ReiniciarJuego();

            var menu = FindAnyObjectByType<MenuPrincipalUI>();
            if (menu != null)
            {
                menu.MostrarMenu();
            }
            else
            {
                Time.timeScale = 1f;
            }
        }

        private void VincularJugadorActivo()
        {
            if (_vidaJugadorActual != null)
            {
                _vidaJugadorActual.AlMorir -= AlMorirJugador;
                _vidaJugadorActual = null;
            }

            GameObject jugador = GameObject.FindGameObjectWithTag("Player");
            if (jugador != null && jugador.activeInHierarchy)
            {
                _vidaJugadorActual = jugador.GetComponent<ComponenteVida>();
                if (_vidaJugadorActual != null)
                {
                    _vidaJugadorActual.AlMorir += AlMorirJugador;
                }
            }
        }

        private void AlMorirJugador()
        {
            _vidasActuales = Mathf.Max(0, _vidasActuales - 1);
            ActualizarUI();

            if (_vidasActuales <= 0)
            {
                if (panelGameOver != null) panelGameOver.SetActive(true);
                Time.timeScale = 0f;
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }
        }

        private void ActualizarUI()
        {
            if (textoVidas != null)
            {
                textoVidas.text = "Vidas: " + _vidasActuales;
            }
        }

        private void OnDestroy()
        {
            if (_vidaJugadorActual != null)
            {
                _vidaJugadorActual.AlMorir -= AlMorirJugador;
            }
            if (Instance == this) Instance = null;
        }
    }
}
