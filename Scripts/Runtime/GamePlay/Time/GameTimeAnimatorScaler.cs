using UnityEngine;

namespace KuroAka
{
    public sealed class GameTimeAnimatorScaler : MonoBehaviour, IGameplayTimeScaleListener
    {
        [SerializeField] private Animator m_animator;
        [SerializeField] private GameplayTimeDomain m_domain = GameplayTimeDomain.Enemy;
        [SerializeField] private float m_baseSpeed = 1f;

        private GameplayTimeHandle m_timeHandle;

        private void Awake()
        {
            if (m_animator == null)
            {
                TryGetComponent(out m_animator);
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

        public void SetBaseSpeed(float baseSpeed)
        {
            m_baseSpeed = Mathf.Max(0f, baseSpeed);
            Apply(m_timeHandle != null ? m_timeHandle.Scale : GameplayTime.GetScale(m_domain));
        }

        public void OnGameplayTimeScaleChanged(float scale)
        {
            Apply(scale);
        }

        private void Apply(float scale)
        {
            if (m_animator == null)
            {
                return;
            }

            m_animator.speed = m_baseSpeed * Mathf.Max(0f, scale);
        }
    }
}
