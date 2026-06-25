using UnityEngine;
using UnityEngine.AI;

namespace KuroAka
{
    public sealed class BossStealthPattern : BossPatternBase
    {
        [Header("1003 Stealth")]
        [Tooltip("1003.csv: 플레이어 뒤 2m")]
        [SerializeField] private float m_behindPlayerDistance = BossPatternCastDefaults.Stealth1003BehindPlayerDistance;
        [SerializeField] private float m_navMeshSampleDistance = 2f;
        [SerializeField] private GameObject m_bodyVisualRoot;
        [SerializeField] private GameObject m_stealthVisualRoot;
        [Header("1003 Presentation (에디터 배선)")]
        [SerializeField] private BossPatternPresentationSlot m_onStealthBeginPresentation;
        [SerializeField] private BossPatternPresentationSlot m_onTeleportPresentation;
        [SerializeField] private BossPatternPresentationSlot m_onRevealPresentation;
        private bool m_hasTeleported;
        private void Reset()
        {
            m_patternId = BossPatternIds.Stealth;
            m_patternKind = BossPatternKind.Move;
            m_timing = BossPatternTimingDefaults.Stealth1003();
            m_behindPlayerDistance = BossPatternCastDefaults.Stealth1003BehindPlayerDistance;
        }

        public override void OnWindupEntered(EnemyController controller)
        {
            m_hasTeleported = false;
            controller.SetBossInvulnerable(true);
            ApplyStealthPresentation(controller, true);
            PlayPresentationSlot(m_onStealthBeginPresentation);
        }

        public override bool TryPerformStrike(EnemyController controller)
        {
            return true;
        }

        public override bool TickMove(EnemyController controller)
        {
            if (!m_hasTeleported)
            {
                m_hasTeleported = TryTeleportBehindPlayer(controller);
            }
            return m_hasTeleported;
        }

        public override void OnRecoveryEntered(EnemyController controller)
        {
            controller.SetBossInvulnerable(false);
            ApplyStealthPresentation(controller, false);
            PlayPresentationSlot(m_onRevealPresentation);
        }

        public override void OnWindupInterrupted(EnemyController controller)
        {
            controller.SetBossInvulnerable(false);
            ApplyStealthPresentation(controller, false);
            PlayPresentationSlot(m_onRevealPresentation);
        }

        private bool TryTeleportBehindPlayer(EnemyController controller)
        {
            if (!controller.HasTarget())
            {
                return false;
            }
            Transform target = controller.GetTarget();
            Vector3 playerFlatForward = target.forward;
            playerFlatForward.y = 0f;
            if (playerFlatForward.sqrMagnitude <= 0.0001f)
            {
                playerFlatForward = Vector3.forward;
            }
            else
            {
                playerFlatForward.Normalize();
            }
            Vector3 desired = target.position - playerFlatForward * Mathf.Max(0.5f, m_behindPlayerDistance);
            if (!NavMesh.SamplePosition(desired, out NavMeshHit hit, m_navMeshSampleDistance, NavMesh.AllAreas))
            {
                return false;
            }
            if (!controller.TryWarpBossToPosition(hit.position))
            {
                return false;
            }
            PlayPresentationSlot(m_onTeleportPresentation);
            return true;
        }

        private void ApplyStealthPresentation(EnemyController controller, bool isStealth)
        {
            BossStealthPresentation.Apply(controller, m_bodyVisualRoot, m_stealthVisualRoot, isStealth);
        }
    }
}
