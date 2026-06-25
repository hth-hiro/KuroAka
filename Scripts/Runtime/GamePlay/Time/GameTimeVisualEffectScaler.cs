using UnityEngine;
using UnityEngine.VFX;

namespace KuroAka
{
    public sealed class GameTimeVisualEffectScaler : MonoBehaviour, IGameplayTimeScaleListener
    {
        [SerializeField] private VisualEffect m_visualEffect;
        [SerializeField] private GameplayTimeDomain m_domain = GameplayTimeDomain.WorldVfx;
        [SerializeField] private float m_basePlayRate = 1f;

        private GameplayTimeHandle m_timeHandle;

        private void Awake()
        {
            if (m_visualEffect == null)
            {
                TryGetComponent(out m_visualEffect);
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

        public void SetBasePlayRate(float basePlayRate)
        {
            m_basePlayRate = Mathf.Max(0f, basePlayRate);
            Apply(m_timeHandle != null ? m_timeHandle.Scale : GameplayTime.GetScale(m_domain));
        }

        public void OnGameplayTimeScaleChanged(float scale)
        {
            Apply(scale);
        }

        private void Apply(float scale)
        {
            if (m_visualEffect == null)
            {
                return;
            }

            m_visualEffect.playRate = m_basePlayRate * Mathf.Max(0f, scale);
        }
    }
}
