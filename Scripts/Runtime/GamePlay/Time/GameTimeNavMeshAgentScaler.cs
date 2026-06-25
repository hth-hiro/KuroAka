using UnityEngine;
using UnityEngine.AI;

namespace KuroAka
{
    public sealed class GameTimeNavMeshAgentScaler : MonoBehaviour, IGameplayTimeScaleListener
    {
        [SerializeField] private NavMeshAgent m_agent;
        [SerializeField] private GameplayTimeDomain m_domain = GameplayTimeDomain.Enemy;
        [SerializeField] private float m_baseSpeed = 3.5f;
        [SerializeField] private float m_baseAcceleration = 8f;
        [SerializeField] private float m_baseAngularSpeed = 120f;
        [SerializeField] private bool m_stopWhenScaleIsZero = true;

        private GameplayTimeHandle m_timeHandle;
        private bool m_wasStoppedBeforePause;
        private bool m_isHoldingStop;

        private void Awake()
        {
            if (m_agent == null)
            {
                TryGetComponent(out m_agent);
            }

            if (m_agent != null)
            {
                m_baseSpeed = m_agent.speed;
                m_baseAcceleration = m_agent.acceleration;
                m_baseAngularSpeed = m_agent.angularSpeed;
            }
        }

        private void OnEnable()
        {
            m_timeHandle = GameplayTime.Subscribe(m_domain, this);
            Apply(m_timeHandle.Scale);
        }

        private void OnDisable()
        {
            m_timeHandle?.Dispose();
            m_timeHandle = null;
            m_isHoldingStop = false;
        }

        public void CaptureBaseValuesFromAgent()
        {
            if (m_agent == null)
            {
                return;
            }

            m_baseSpeed = m_agent.speed;
            m_baseAcceleration = m_agent.acceleration;
            m_baseAngularSpeed = m_agent.angularSpeed;
            Apply(m_timeHandle != null ? m_timeHandle.Scale : GameplayTime.GetScale(m_domain));
        }

        public void OnGameplayTimeScaleChanged(float scale)
        {
            Apply(scale);
        }

        private void Apply(float scale)
        {
            if (m_agent == null)
            {
                return;
            }

            float safeScale = Mathf.Max(0f, scale);
            m_agent.speed = m_baseSpeed * safeScale;
            m_agent.acceleration = m_baseAcceleration * safeScale;
            m_agent.angularSpeed = m_baseAngularSpeed * safeScale;

            if (!m_stopWhenScaleIsZero)
            {
                return;
            }

            bool shouldStop = safeScale <= 0.0001f;
            if (shouldStop && !m_isHoldingStop)
            {
                m_wasStoppedBeforePause = m_agent.isStopped;
                if (m_agent.enabled && m_agent.isOnNavMesh)
                {
                    m_agent.isStopped = true;
                }

                m_isHoldingStop = true;
                return;
            }

            if (!shouldStop && m_isHoldingStop)
            {
                if (m_agent.enabled && m_agent.isOnNavMesh)
                {
                    m_agent.isStopped = m_wasStoppedBeforePause;
                }

                m_isHoldingStop = false;
            }
        }
    }
}
