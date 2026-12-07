using UnityEngine;

namespace GatoGame
{
    /// <summary>
    /// Tipos de enemigo disponibles en el juego.
    /// </summary>
    public enum EnemyType
    {
        Cat,
        Wolf,
        Dog,
        Robot,
        Other
    }

    /// <summary>
    /// Identificador del tipo de enemigo. Permite filtrar qué sistemas de IA se ejecutan en cada prefab.
    /// </summary>
    public class EnemyIdentity : MonoBehaviour
    {
        [Header("Identificación del Enemigo")]
        [Tooltip("Define el tipo de enemigo. La IA de plataformas con saltos solo se ejecutará si es EnemyType.Cat.")]
        [SerializeField] private EnemyType enemyType = EnemyType.Cat;

        public EnemyType Type => enemyType;
        public bool IsCat => enemyType == EnemyType.Cat;

        /// <summary>
        /// Permite asignar el tipo de enemigo por código si se instancia dinámicamente.
        /// </summary>
        public void SetEnemyType(EnemyType newType)
        {
            enemyType = newType;
        }
    }
}
