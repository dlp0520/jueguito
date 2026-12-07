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

        private void OnEnable()
        {
            MostrarSeleccion();
        }

        private void Start()
        {
            if (camaraTerceraPersona == null)
            {
                camaraTerceraPersona = FindAnyObjectByType<CamaraTerceraPersona>();
            }

            if (playerHealthHUD == null)
            {
                playerHealthHUD = FindAnyObjectByType<PlayerHealthHUD>();
            }

            MostrarSeleccion();
        }

        /// <summary>
        /// Muestra el panel de selección de personaje y pausa el juego hasta que el jugador elija.
        /// </summary>
        public void MostrarSeleccion()
        {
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

                if (playerHealthHUD == null)
                {
                    playerHealthHUD = FindAnyObjectByType<PlayerHealthHUD>();
                }

                ComponenteVida vida = elegido.GetComponent<ComponenteVida>();
                if (vida != null)
                {
                    if (vida.EstaMuerto)
                    {
                        vida.ReiniciarVida();
                    }

                    if (playerHealthHUD != null)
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
