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
            m_controller.ResetForSpawn();
            m_controller.ForceState(EnemyStateId.Idle);
        }

        public void OnPoolGet()
        {
            m_health.ResetHealth();
            m_controller.ResetForSpawn();
            m_controller.ForceState(EnemyStateId.Idle);
        }

        public void OnPoolRelease()
        {
            if (m_agent != null)
            {
                m_agent.isStopped = true;
                m_agent.ResetPath();
            }
        }
    }
}
