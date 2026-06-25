using System;
using UnityEngine;
using UnityEngine.Events;

namespace KuroAka
{
    [Serializable]
    public struct BossPhaseEntry
    {
        [Range(0f, 1f)]
        public float EnterBelowHealth01;

        [Tooltip("레거시 단일 패턴 슬롯. BossPatternSelector 사용 시 비워둠.")]
        public EnemyAttackPatternBase Pattern;
    }

    [RequireComponent(typeof(EnemyController))]
    [RequireComponent(typeof(Health))]
    public sealed class BossOrchestrator : MonoBehaviour
    {
        private static class AnimParams
        {
            public static readonly int s_bossPhase = Animator.StringToHash("BossPhase");
        }

        [SerializeField] private BossPhaseEntry[] m_phases;
        [SerializeField] private Animator m_animator;
        [SerializeField] private BossPatternSelector m_patternSelector;

        [Header("Presentation (에디터 배선)")]
        [SerializeField] private UnityEvent m_onPhaseChangedPresentation;
        [SerializeField] private UnityEvent m_onEnragePresentation;

        private EnemyController m_controller;
        private Health m_health;
        private int m_currentPhaseIndex;
        private int m_pendingPhaseIndex = -1;
        private bool m_isSubscribed;
        private bool m_hasTriggeredFinale;

        public int CurrentPhaseIndex => m_currentPhaseIndex;
        public event Action<int> OnPhaseChanged;

        private void Awake()
        {
            m_controller = GetComponent<EnemyController>();
            m_health = GetComponent<Health>();
            if (m_patternSelector == null)
            {
                m_patternSelector = GetComponent<BossPatternSelector>();
            }

            if (m_animator == null)
            {
                m_animator = GetComponent<Animator>();
            }
        }

        private void OnEnable()
        {
            SubscribeHealth();
        }

        private void OnDisable()
        {
            UnsubscribeHealth();
        }

        public bool TryPerformAttackOverride(EnemyController controller)
        {
            if (m_patternSelector != null)
            {
                if (m_patternSelector.TryPerformActivePattern(controller))
                {
                    return true;
                }
            }

            EnemyAttackPatternBase legacyPattern = GetActiveLegacyPattern();
            if (legacyPattern == null)
            {
                return false;
            }

            return legacyPattern.TryPerformAttack(controller);
        }

        public void ResetForSpawn()
        {
            m_currentPhaseIndex = 0;
            m_pendingPhaseIndex = -1;
            m_hasTriggeredFinale = false;
            if (m_patternSelector != null)
            {
                m_patternSelector.ResetForSpawn();
            }

            m_controller.SetBossEnraged(false);
            m_controller.ClearBossFinaleShield();
            ApplyPhase(m_currentPhaseIndex, force: true);
        }

        public void NotifyAttackCycleCompleted()
        {
            if (m_patternSelector != null)
            {
                m_patternSelector.OnAttackCycleCompleted();
            }

            EnemyAttackPatternBase legacyPattern = GetActiveLegacyPattern();
            if (legacyPattern != null)
            {
                legacyPattern.OnAttackCompleted();
            }

            TryApplyPendingPhase();
        }

        private void SubscribeHealth()
        {
            if (m_isSubscribed)
            {
                return;
            }

            m_health.OnHealthChanged += HandleHealthChanged;
            m_isSubscribed = true;
        }

        private void UnsubscribeHealth()
        {
            if (!m_isSubscribed)
            {
                return;
            }

            m_health.OnHealthChanged -= HandleHealthChanged;
            m_isSubscribed = false;
        }

        private void HandleHealthChanged(float current, float max)
        {
            if (max <= 0f)
            {
                return;
            }

            float health01 = current / max;
            TryTriggerFinalePattern(health01);

            int targetPhase = ComputePhaseIndex(health01);
            if (targetPhase <= m_currentPhaseIndex)
            {
                return;
            }

            if (m_controller.Runtime.IsAttackInProgress || m_controller.Runtime.IsBossMovePhase)
            {
                if (m_pendingPhaseIndex < 0)
                {
                    m_pendingPhaseIndex = targetPhase;
                }
                else
                {
                    m_pendingPhaseIndex = Mathf.Max(m_pendingPhaseIndex, targetPhase);
                }

                return;
            }

            ApplyPhase(targetPhase, force: false);
        }

        private void TryTriggerFinalePattern(float health01)
        {
            if (m_hasTriggeredFinale || m_patternSelector == null)
            {
                return;
            }

            float threshold = m_patternSelector.FinaleHealthThreshold01;
            if (health01 > threshold)
            {
                return;
            }

            m_hasTriggeredFinale = true;
            m_patternSelector.CancelActivePattern();
            m_patternSelector.TryForceFinalePattern();
        }

        private void TryApplyPendingPhase()
        {
            if (m_pendingPhaseIndex < 0)
            {
                return;
            }

            if (m_controller.Runtime.IsAttackInProgress || m_controller.Runtime.IsBossMovePhase)
            {
                return;
            }

            int target = m_pendingPhaseIndex;
            m_pendingPhaseIndex = -1;
            if (target <= m_currentPhaseIndex)
            {
                return;
            }

            ApplyPhase(target, force: false);
        }

        private void ApplyPhase(int phaseIndex, bool force)
        {
            if (m_phases == null || m_phases.Length == 0)
            {
                return;
            }

            phaseIndex = Mathf.Clamp(phaseIndex, 0, m_phases.Length - 1);
            if (!force && phaseIndex == m_currentPhaseIndex)
            {
                return;
            }

            m_currentPhaseIndex = phaseIndex;
            if (m_animator != null)
            {
                m_animator.SetInteger(AnimParams.s_bossPhase, m_currentPhaseIndex);
            }

            if (m_patternSelector != null)
            {
                m_patternSelector.SetPhaseIndex(m_currentPhaseIndex);
            }

            EnemyAttackPatternBase legacyPattern = GetPatternForPhase(m_currentPhaseIndex);
            if (legacyPattern != null)
            {
                EnemyVariantContext context = new EnemyVariantContext(EnemyVariantKind.Boss, m_currentPhaseIndex);
                legacyPattern.OnActivated(context);
            }

            OnPhaseChanged?.Invoke(m_currentPhaseIndex);
            m_onPhaseChangedPresentation?.Invoke();
        }

        public void NotifyEnragePresentation()
        {
            m_onEnragePresentation?.Invoke();
        }

        private int ComputePhaseIndex(float health01)
        {
            if (m_phases == null || m_phases.Length == 0)
            {
                return 0;
            }

            int phase = 0;
            for (int i = 0; i < m_phases.Length; i++)
            {
                if (health01 <= m_phases[i].EnterBelowHealth01)
                {
                    phase = i;
                }
            }

            return phase;
        }

        private EnemyAttackPatternBase GetActiveLegacyPattern()
        {
            return GetPatternForPhase(m_currentPhaseIndex);
        }

        private EnemyAttackPatternBase GetPatternForPhase(int phaseIndex)
        {
            if (m_phases == null || m_phases.Length == 0)
            {
                return null;
            }

            phaseIndex = Mathf.Clamp(phaseIndex, 0, m_phases.Length - 1);
            return m_phases[phaseIndex].Pattern;
        }
    }
}
