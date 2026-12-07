using UnityEngine;

namespace GatoGame
{
    /// <summary>
    /// Objeto coleccionable Cruz Verde: rota suavemente y al tocarlo el jugador recupera +10% de su vida máxima.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class CruzVerdePickup : MonoBehaviour
    {
        [Header("Efecto")]
        [Tooltip("Porcentaje de vida máxima que recupera al recogerla (0.10 = 10%).")]
        [SerializeField] private float porcentajeCuracion = 0.10f;

        [Header("Animación Visual")]
        [SerializeField] private float velocidadGiro = 90f;
        [SerializeField] private float amplitudFlotacion = 0.2f;
        [SerializeField] private float velocidadFlotacion = 2.5f;

        private Vector3 _posicionBase;
        private bool _recogida;

        private void Start()
        {
            _posicionBase = transform.position;
            Collider col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        private void Update()
        {
            transform.Rotate(Vector3.up, velocidadGiro * Time.deltaTime, Space.World);
            float offsetY = Mathf.Sin(Time.time * velocidadFlotacion) * amplitudFlotacion;
            transform.position = _posicionBase + Vector3.up * offsetY;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_recogida) return;

            if (other.CompareTag("Player") || (other.transform.root != null && other.transform.root.CompareTag("Player")))
            {
                ComponenteVida vida = other.GetComponentInParent<ComponenteVida>();
                if (vida == null || vida.EstaMuerto || vida.VidaActual >= vida.VidaMaxima) return;

                _recogida = true;
                vida.CurarPorcentaje(porcentajeCuracion);
                Destroy(gameObject);
            }
        }
    }
}
