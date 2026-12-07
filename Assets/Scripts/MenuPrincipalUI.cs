using UnityEngine;

namespace GatoGame
{
    /// <summary>
    /// Controla el menú principal con botones Jugar y Créditos.
    /// Oculta la selección de personaje hasta que se pulsa Jugar (tanto al inicio como al volver tras morir).
    /// </summary>
    public class MenuPrincipalUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelMenu;
        [SerializeField] private GameObject panelCreditos;
        [SerializeField] private GameObject characterSelectCanvas;

        private void Awake()
        {
            if (characterSelectCanvas == null)
            {
                characterSelectCanvas = GameObject.Find("CharacterSelectCanvas");
            }
            if (characterSelectCanvas != null)
            {
                characterSelectCanvas.SetActive(false);
            }
        }

        private void Start()
        {
            MostrarMenu();
        }

        public void MostrarMenu()
        {
            if (panelMenu != null) panelMenu.SetActive(true);
            if (panelCreditos != null) panelCreditos.SetActive(false);
            if (characterSelectCanvas != null) characterSelectCanvas.SetActive(false);
            Time.timeScale = 0f;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        public void Jugar()
        {
            if (panelMenu != null) panelMenu.SetActive(false);
            if (panelCreditos != null) panelCreditos.SetActive(false);
            if (characterSelectCanvas != null)
            {
                characterSelectCanvas.SetActive(true);
                SelectorPersonaje selector = characterSelectCanvas.GetComponentInChildren<SelectorPersonaje>(true);
                if (selector != null)
                {
                    selector.MostrarSeleccion();
                }
                else
                {
                    foreach (Transform child in characterSelectCanvas.transform)
                    {
                        child.gameObject.SetActive(true);
                    }
                }
                Time.timeScale = 0f;
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }
            else
            {
                Time.timeScale = 1f;
            }
        }

        public void MostrarCreditos()
        {
            if (panelMenu != null) panelMenu.SetActive(false);
            if (panelCreditos != null) panelCreditos.SetActive(true);
        }

        public void VolverAlMenu()
        {
            if (panelCreditos != null) panelCreditos.SetActive(false);
            if (panelMenu != null) panelMenu.SetActive(true);
        }
    }
}
