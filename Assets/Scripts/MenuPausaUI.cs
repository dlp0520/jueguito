using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GatoGame
{
    /// <summary>
    /// Controla el menú de pausa durante la partida al pulsar ESC, con botones Continuar y Volver al menú principal.
    /// </summary>
    public class MenuPausaUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelPausa;
        [SerializeField] private Button botonContinuar;
        [SerializeField] private Button botonVolverAlMenu;

        private bool _estaPausado;

        private void Awake()
        {
            if (panelPausa != null)
            {
                panelPausa.SetActive(false);
            }

            if (botonContinuar != null)
            {
                botonContinuar.onClick.AddListener(Continuar);
            }

            if (botonVolverAlMenu != null)
            {
                botonVolverAlMenu.onClick.AddListener(VolverAlMenuPrincipal);
            }
        }

        private void OnDestroy()
        {
            if (botonContinuar != null)
            {
                botonContinuar.onClick.RemoveListener(Continuar);
            }

            if (botonVolverAlMenu != null)
            {
                botonVolverAlMenu.onClick.RemoveListener(VolverAlMenuPrincipal);
            }
        }

        private void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;

            if (_estaPausado)
            {
                Continuar();
            }
            else if (Time.timeScale > 0f)
            {
                Pausar();
            }
        }

        public void Pausar()
        {
            _estaPausado = true;
            if (panelPausa != null)
            {
                panelPausa.SetActive(true);
            }

            Time.timeScale = 0f;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        public void Continuar()
        {
            _estaPausado = false;
            if (panelPausa != null)
            {
                panelPausa.SetActive(false);
            }

            Time.timeScale = 1f;
        }

        public void VolverAlMenuPrincipal()
        {
            _estaPausado = false;
            if (panelPausa != null)
            {
                panelPausa.SetActive(false);
            }

            SistemaVidasJugador sistemaVidas = FindAnyObjectByType<SistemaVidasJugador>();
            if (sistemaVidas != null)
            {
                sistemaVidas.VolverAlMenuPrincipal();
                return;
            }

            MenuPrincipalUI menuPrincipal = FindAnyObjectByType<MenuPrincipalUI>();
            if (menuPrincipal != null)
            {
                menuPrincipal.MostrarMenu();
            }
            else
            {
                Time.timeScale = 1f;
            }
        }
    }
}
