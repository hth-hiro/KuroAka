using UnityEngine;
using UnityEngine.AI;

namespace KuroAka
{
    [RequireComponent(typeof(EnemyController))]
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(Health))]
    public class PooledEnemyLifecycle : MonoBehaviour, IPoolable
    {
        [SerializeField] private EnemyController m_controller;
        [SerializeField] private NavMeshAgent m_agent;
        [SerializeField] private Health m_health;

        private void Awake()
        {
            m_controller = GetComponent<EnemyController>();
            m_agent = GetComponent<NavMeshAgent>();
            m_health = GetComponent<Health>();
        }

        public void OnPoolCreate()
        {
            m_health.ResetHealth();
        }

        public void OnPoolGet()
        {
            m_controller.ResetForSpawn();
            m_health.ResetHealth();
            m_controller.ForceState(m_controller.GetSpawnStateId());
        }

        public void OnPoolRelease()
        {
            EnemyNavMeshGuards.SetStopped(m_agent, true);
            EnemyNavMeshGuards.ResetPath(m_agent);
        }
    }
}
