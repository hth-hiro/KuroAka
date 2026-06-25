using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace KuroAka
{
    public sealed class BossSummonPattern : BossPatternBase
    {
        [Header("0001 Summon")]
        [SerializeField] private Transform[] m_spawnPoints;
        [Tooltip("0001.csv: 총합 최대 3마리")]
        [SerializeField] private int m_maxAliveAdds = 3;
        [SerializeField] private int m_spawnCountPerCast = 2;
        [SerializeField] private float m_playerAvoidRadius = 2f;
        [SerializeField] private float m_navMeshSampleDistance = 2f;
        [SerializeField] private BossSummonSpawnEntry[] m_spawnEntries;

        private readonly List<EnemyController> m_aliveAdds = new List<EnemyController>(4);

        private void Reset()
        {
            m_patternId = BossPatternIds.Summon;
            m_patternKind = BossPatternKind.Attack;
            m_timing = BossPatternTimingDefaults.Summon0001();
        }

        public bool HasAliveAdds()
        {
            PruneDeadAdds();
            return m_aliveAdds.Count > 0;
        }

        public override bool TryPerformStrike(EnemyController controller)
        {
            PruneDeadAdds();
            if (m_aliveAdds.Count > 0)
            {
                return false;
            }

            int spawnBudget = Mathf.Clamp(m_spawnCountPerCast, 1, Mathf.Max(1, m_maxAliveAdds));
            int spawnedCount = 0;
            for (int i = 0; i < spawnBudget; i++)
            {
                if (!TryPickSpawnEntry(out GameObject prefab))
                {
                    break;
                }

                if (!TryPickSpawnPosition(controller, out Vector3 spawnPosition))
                {
                    break;
                }

                if (!controller.TrySpawnBossAdd(prefab, spawnPosition, Quaternion.identity, out EnemyController spawnedEnemy))
                {
                    continue;
                }

                m_aliveAdds.Add(spawnedEnemy);
                spawnedCount++;
            }

            return spawnedCount > 0;
        }

        private bool TryPickSpawnEntry(out GameObject prefab)
        {
            prefab = null;
            if (m_spawnEntries == null || m_spawnEntries.Length == 0)
            {
                return false;
            }

            int totalWeight = 0;
            for (int i = 0; i < m_spawnEntries.Length; i++)
            {
                totalWeight += Mathf.Max(0, m_spawnEntries[i].Weight);
            }

            if (totalWeight <= 0)
            {
                return false;
            }

            int roll = Random.Range(0, totalWeight);
            int cumulative = 0;
            for (int i = 0; i < m_spawnEntries.Length; i++)
            {
                cumulative += Mathf.Max(0, m_spawnEntries[i].Weight);
                if (roll < cumulative)
                {
                    prefab = m_spawnEntries[i].Prefab;
                    return prefab != null;
                }
            }

            return false;
        }

        private bool TryPickSpawnPosition(EnemyController controller, out Vector3 spawnPosition)
        {
            spawnPosition = controller.transform.position;
            if (m_spawnPoints == null || m_spawnPoints.Length == 0)
            {
                return SampleAroundBoss(controller, controller.transform.position, out spawnPosition);
            }

            int startIndex = Random.Range(0, m_spawnPoints.Length);
            for (int offset = 0; offset < m_spawnPoints.Length; offset++)
            {
                int index = (startIndex + offset) % m_spawnPoints.Length;
                Transform point = m_spawnPoints[index];
                if (point == null)
                {
                    continue;
                }

                if (!SampleAroundBoss(controller, point.position, out spawnPosition))
                {
                    continue;
                }

                if (IsOverlappingPlayer(controller, spawnPosition))
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        private bool SampleAroundBoss(EnemyController controller, Vector3 desired, out Vector3 spawnPosition)
        {
            spawnPosition = desired;
            float sampleDistance = Mathf.Max(0.5f, m_navMeshSampleDistance);
            if (NavMesh.SamplePosition(desired, out NavMeshHit hit, sampleDistance, NavMesh.AllAreas))
            {
                spawnPosition = hit.position;
                return true;
            }

            return false;
        }

        private bool IsOverlappingPlayer(EnemyController controller, Vector3 spawnPosition)
        {
            if (!controller.HasTarget())
            {
                return false;
            }

            Transform target = controller.GetTarget();
            Vector3 offset = target.position - spawnPosition;
            offset.y = 0f;
            float radius = Mathf.Max(0.1f, m_playerAvoidRadius);
            return offset.sqrMagnitude <= radius * radius;
        }

        private void PruneDeadAdds()
        {
            for (int i = m_aliveAdds.Count - 1; i >= 0; i--)
            {
                EnemyController add = m_aliveAdds[i];
                if (add == null || !add.gameObject.activeInHierarchy)
                {
                    m_aliveAdds.RemoveAt(i);
                    continue;
                }

                Damageable damageable = add.GetComponent<Damageable>();
                if (damageable != null && !damageable.IsAlive)
                {
                    m_aliveAdds.RemoveAt(i);
                }
            }
        }
    }
}
