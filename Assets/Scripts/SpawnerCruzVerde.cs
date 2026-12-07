using System.Collections.Generic;
using UnityEngine;

namespace GatoGame
{
    /// <summary>
    /// Genera cruces verdes en posiciones aleatorias del mapa cada cierto tiempo.
    /// </summary>
    public class SpawnerCruzVerde : MonoBehaviour
    {
        [Header("Prefab y Tiempos")]
        [SerializeField] private GameObject cruzVerdePrefab;
        [SerializeField] private float intervaloAparicion = 15f;
        [SerializeField] private int maximoActivas = 2;

        [Header("Área del Mapa")]
        [SerializeField] private float mapHalfExtent = 60f;
        [SerializeField] private float alturaSpawn = 1.0f;

        private float _siguienteSpawn;
        private readonly List<GameObject> _crucesActivas = new List<GameObject>();

        private void Start()
        {
            _siguienteSpawn = Time.time + 3f;
        }

        private void Update()
        {
            if (cruzVerdePrefab == null || Time.timeScale <= 0f) return;

            _crucesActivas.RemoveAll(c => c == null);

            if (_crucesActivas.Count >= maximoActivas)
            {
                _siguienteSpawn = Time.time + intervaloAparicion;
                return;
            }

            if (Time.time >= _siguienteSpawn)
            {
                GenerarCruz();
                _siguienteSpawn = Time.time + intervaloAparicion;
            }
        }

        /// <summary>
        /// Elimina las cruces activas y reinicia el temporizador de aparición para una nueva partida.
        /// </summary>
        public void ReiniciarSpawner()
        {
            for (int i = _crucesActivas.Count - 1; i >= 0; i--)
            {
                if (_crucesActivas[i] != null)
                {
                    Destroy(_crucesActivas[i]);
                }
            }
            _crucesActivas.Clear();
            _siguienteSpawn = Time.time + 3f;
        }

        private void GenerarCruz()
        {
            Vector3 pos = BuscarPosicionLibre();
            GameObject nueva = Instantiate(cruzVerdePrefab, pos, Quaternion.identity);
            _crucesActivas.Add(nueva);
        }

        private Vector3 BuscarPosicionLibre()
        {
            for (int i = 0; i < 30; i++)
            {
                float x = Random.Range(-mapHalfExtent, mapHalfExtent);
                float z = Random.Range(-mapHalfExtent, mapHalfExtent);
                Vector3 candidata = new Vector3(x, alturaSpawn, z);

                Collider[] impactos = Physics.OverlapSphere(candidata, 1.2f, ~0, QueryTriggerInteraction.Collide);
                bool bloqueado = false;
                foreach (Collider col in impactos)
                {
                    if (col.gameObject.name != "Ground")
                    {
                        bloqueado = true;
                        break;
                    }
                }

                if (!bloqueado) return candidata;
            }

            return new Vector3(Random.Range(-15f, 15f), alturaSpawn, Random.Range(-15f, 15f));
        }
    }
}
