using UnityEngine;

namespace GatoGame
{
    /// <summary>
    /// Reproduce la música de fondo en bucle mientras el juego está activo (Time.timeScale > 0) y la pausa en menús o pausa.
    /// </summary>
    public class MusicaFondoManager : MonoBehaviour
    {
        [SerializeField] private AudioClip musicaFondo;
        [SerializeField] [Range(0f, 1f)] private float volumen = 0.45f;

        private AudioSource _audioSource;
        private bool _pausada;

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
            }

            _audioSource.clip = musicaFondo;
            _audioSource.loop = true;
            _audioSource.playOnAwake = false;
            _audioSource.spatialBlend = 0f;
            _audioSource.volume = volumen;
        }

        private void Update()
        {
            if (_audioSource == null || musicaFondo == null) return;

            if (_audioSource.clip != musicaFondo)
            {
                _audioSource.clip = musicaFondo;
            }

            if (Time.timeScale > 0f)
            {
                if (!_audioSource.isPlaying)
                {
                    if (_pausada)
                    {
                        _audioSource.UnPause();
                        _pausada = false;
                    }
                    else
                    {
                        _audioSource.Play();
                    }
                }
            }
            else if (_audioSource.isPlaying)
            {
                _audioSource.Pause();
                _pausada = true;
            }
        }
    }
}
