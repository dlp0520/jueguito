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

        [Header("Límites de Cámara")]
        // useBounds: limita la posición de la cámara dentro del área del mapa.
        [SerializeField] private bool useBounds = true;
        [SerializeField] private Vector3 minBounds = new Vector3(-66f, 0.8f, -66f);
        [SerializeField] private Vector3 maxBounds = new Vector3(66f, 35f, 66f);

        [Header("Colisión de Cámara")]
        [SerializeField] private bool evitarColisiones = true;
        [SerializeField] private float radioColision = 0.25f;
        [SerializeField] private float margenPared = 0.15f;

        private Vector3 _velocidadActual;
        private readonly RaycastHit[] _camHitsBuffer = new RaycastHit[16];

        /// <summary>
        /// Cambia el objetivo que sigue la cámara en tiempo de ejecución.
        /// - nuevoObjetivo: si pasas otro Transform, la cámara pasará a seguir a ese objeto; si es null, dejará de moverse.
        /// </summary>
        public void EstablecerObjetivo(Transform nuevoObjetivo)
        {
            if (target != nuevoObjetivo)
            {
                _velocidadActual = Vector3.zero;
            }
            target = nuevoObjetivo;
        }

        private void LateUpdate()
        {
            if (Time.timeScale <= 0f) return;

            if (target == null || !target.gameObject.activeInHierarchy)
            {
                GameObject jugador = GameObject.FindGameObjectWithTag("Player");
                if (jugador != null && jugador.activeInHierarchy)
                {
                    target = jugador.transform;
                    _velocidadActual = Vector3.zero;
                }
                else
                {
                    return;
                }
            }

            ManejarEntradaCamara(sensitivity, zoomSpeed);
            Quaternion rotacion = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 puntoEnfoque = target.position + targetOffset;
            Vector3 direccionCamara = -(rotacion * Vector3.forward);
            float distanciaEfectiva = distance;

            if (evitarColisiones)
            {
                int hitCount = Physics.SphereCastNonAlloc(
                    puntoEnfoque,
                    radioColision,
                    direccionCamara,
                    _camHitsBuffer,
                    distance,
                    ~0,
                    QueryTriggerInteraction.Ignore
                );

                float minHitDistance = distance;
                for (int i = 0; i < hitCount; i++)
                {
                    RaycastHit hit = _camHitsBuffer[i];
                    if (hit.collider == null || hit.collider.isTrigger) continue;
                    if (hit.transform.IsChildOf(target)) continue;
                    if (hit.collider.GetComponentInParent<ComponenteVida>() != null) continue;

                    if (hit.distance < minHitDistance)
                    {
                        minHitDistance = hit.distance;
                    }
                }

                distanciaEfectiva = Mathf.Max(0.6f, minHitDistance - margenPared);
            }

            Vector3 posicionDeseada = puntoEnfoque + direccionCamara * distanciaEfectiva;
            if (useBounds)
            {
                posicionDeseada.x = Mathf.Clamp(posicionDeseada.x, minBounds.x, maxBounds.x);
                posicionDeseada.y = Mathf.Clamp(posicionDeseada.y, minBounds.y, maxBounds.y);
                posicionDeseada.z = Mathf.Clamp(posicionDeseada.z, minBounds.z, maxBounds.z);
            }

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
