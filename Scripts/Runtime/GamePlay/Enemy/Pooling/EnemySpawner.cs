using UnityEngine;

namespace KuroAka
{
    public class EnemySpawner : MonoBehaviour
    {
        [SerializeField] private GameObject m_enemyPrefab;
        [SerializeField] private bool m_spawnOnStart = true;
        [SerializeField] private bool m_autoRespawn = true;
        [SerializeField] private float m_respawnDelay = 3f;

        private GameObject m_spawnedEnemy;
        private float m_nextRespawnAt;

        private void Start()
        {
            if (!m_spawnOnStart)
            {
                return;
            }

            SpawnEnemy();
        }

        private void Update()
        {
            if (!m_autoRespawn || m_enemyPrefab == null)
            {
                return;
            }

            if (m_spawnedEnemy != null && m_spawnedEnemy.activeInHierarchy)
            {
                return;
            }

            if (Time.time < m_nextRespawnAt)
            {
                return;
            }

            SpawnEnemy();
        }

        public void SpawnEnemy()
        {
            if (m_enemyPrefab == null)
            {
                KuLogger.LogWarning("[EnemySpawner] Enemy prefab is missing.");
                return;
            }

            m_spawnedEnemy = App.PoolManager.Get(m_enemyPrefab, transform.position, transform.rotation);
            m_nextRespawnAt = Time.time + Mathf.Max(0f, m_respawnDelay);
        }
    }
}
