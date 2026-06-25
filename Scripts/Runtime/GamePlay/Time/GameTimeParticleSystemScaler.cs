using UnityEngine;

namespace KuroAka
{
    public sealed class GameTimeParticleSystemScaler : MonoBehaviour, IGameplayTimeScaleListener
    {
        [SerializeField] private ParticleSystem m_particleSystem;
        [SerializeField] private GameplayTimeDomain m_domain = GameplayTimeDomain.WorldVfx;
        [SerializeField] private float m_baseSimulationSpeed = 1f;

        private GameplayTimeHandle m_timeHandle;

        private void Awake()
        {
            if (m_particleSystem == null)
            {
                TryGetComponent(out m_particleSystem);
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
        }

        public void SetBaseSimulationSpeed(float baseSimulationSpeed)
        {
            m_baseSimulationSpeed = Mathf.Max(0f, baseSimulationSpeed);
            Apply(m_timeHandle != null ? m_timeHandle.Scale : GameplayTime.GetScale(m_domain));
        }

        public void OnGameplayTimeScaleChanged(float scale)
        {
            Apply(scale);
        }

        private void Apply(float scale)
        {
            if (m_particleSystem == null)
            {
                return;
            }

            ParticleSystem.MainModule main = m_particleSystem.main;
            main.simulationSpeed = m_baseSimulationSpeed * Mathf.Max(0f, scale);
        }
    }
}
