using UnityEngine;

namespace KuroAka
{
    public abstract class BossPatternBase : EnemyAttackPatternBase
    {
        [SerializeField] protected int m_patternId;
        [SerializeField] protected BossPatternKind m_patternKind = BossPatternKind.Attack;
        [SerializeField] protected BossPatternTimingData m_timing;

        [Header("Presentation (에디터 배선)")]
        [SerializeField] private BossPatternPresentationSlot m_windupPresentation;
        [SerializeField] private BossPatternPresentationSlot m_activePresentation;
        [SerializeField] private BossPatternPresentationSlot m_recoveryPresentation;
        [SerializeField] private BossPatternPresentationSlot m_strikePresentation;

        public int PatternId => m_patternId;
        public BossPatternKind PatternKind => m_patternKind;
        public BossPatternTimingData Timing => m_timing;

        public override void OnActivated(EnemyVariantContext context)
        {
        }

        public override bool TryPerformAttack(EnemyController controller)
        {
            return TryPerformStrike(controller);
        }

        public override void OnAttackCompleted()
        {
        }

        public virtual float GetWindupSeconds(EnemyController controller)
        {
            return Timing.WindupSeconds;
        }

        public virtual float GetActiveSeconds(EnemyController controller)
        {
            return Timing.ActiveSeconds;
        }

        public abstract bool TryPerformStrike(EnemyController controller);

        public virtual bool TickMove(EnemyController controller)
        {
            return true;
        }

        public virtual void OnWindupEntered(EnemyController controller)
        {
        }

        public virtual void OnRecoveryEntered(EnemyController controller)
        {
        }

        public virtual void OnWindupInterrupted(EnemyController controller)
        {
        }

        public virtual bool UsesMultiFrameWindup
        {
            get
            {
                return false;
            }
        }

        public virtual bool UsesMultiFrameActive
        {
            get
            {
                return false;
            }
        }

        public virtual bool ShouldStrikeOnActiveEnter
        {
            get
            {
                return !UsesMultiFrameActive;
            }
        }

        public virtual float GetInterruptedRecoverySeconds()
        {
            return Timing.RecoverySeconds;
        }

        public virtual BossPatternWindupTickResult TickAttackWindup(EnemyController controller)
        {
            return BossPatternWindupTickResult.Continue;
        }

        public virtual bool TickAttack(EnemyController controller)
        {
            return true;
        }

        protected float GetScaledDamage(EnemyController controller)
        {
            return GetScaledDamage(controller, m_timing.DamageMultiplier);
        }

        protected float GetScaledDamage(EnemyController controller, float damageMultiplier)
        {
            float baseDamage = controller.Config.AttackDamage;
            return Mathf.Max(0f, baseDamage * Mathf.Max(0f, damageMultiplier));
        }

        public void NotifyPresentationPhaseEntered(BossPatternPhase phase)
        {
            if (phase == BossPatternPhase.Windup)
            {
                m_windupPresentation.Play(this);
                return;
            }

            if (phase == BossPatternPhase.Active)
            {
                m_activePresentation.Play(this);
                return;
            }

            if (phase == BossPatternPhase.Recovery)
            {
                m_recoveryPresentation.Play(this);
            }
        }

        public void NotifyPresentationStrike()
        {
            m_strikePresentation.Play(this);
        }

        protected void PlayPresentationSlot(BossPatternPresentationSlot slot)
        {
            slot.Play(this);
        }
    }
}
