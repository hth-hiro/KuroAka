using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

namespace KuroAka
{
    public sealed class BossCloneFinalePattern : BossPatternBase
    {
        private enum FinalePhase
        {
            None = 0,
            Clones = 1,
            ExecutionWindow = 2,
            Failed = 3,
        }

        [Header("1011 Clone Finale (ver1.6.1)")]
        [SerializeField] private GameObject m_clonePrefab;
        [SerializeField] private int m_cloneCount = 5;
        [Tooltip("1011: 분신 돌진 이전 대기 0.8s")]
        [SerializeField] private float m_clonePreRushWaitSeconds = 0.8f;
        [Tooltip("1011: 분신 1개당 돌진 시간 0.5s")]
        [SerializeField] private float m_cloneRushSeconds = 0.5f;
        [Tooltip("1011: 실패 시 분신 1마리당 보호막 누적 비율 (MaxHP 대비)")]
        [SerializeField] private float m_shieldPerMissedCloneRatio = 0.03f;
        [SerializeField] private float m_executionWindowSeconds = 12f;
        [SerializeField] private float m_groggySeconds = 3f;
        [SerializeField] private float m_navMeshSampleDistance = 2f;
        [Header("1011 Finale Stage (씬 배치)")]
        [SerializeField] private BossFinaleStage m_finaleStage;
        [Header("1011 Presentation Hooks (에디터 배선)")]
        [SerializeField] private UnityEvent m_onFinaleBegin;
        [SerializeField] private UnityEvent m_onCloneSpawned;
        [SerializeField] private UnityEvent m_onCloneDestroyed;
        [SerializeField] private UnityEvent m_onCloneMissed;
        [SerializeField] private UnityEvent m_onFinaleSuccess;
        [SerializeField] private UnityEvent m_onFinaleFailed;
        [SerializeField] private UnityEvent m_onEnrageBegin;
        private BossCloneFinaleActor m_activeClone;
        private EnemyController m_bossController;
        private FinalePhase m_phase = FinalePhase.None;
        private int m_spawnedCloneCount;
        private int m_resolvedCloneCount;
        private int m_missedCloneCount;
        private float m_executionWindowEndTime;
        private bool m_finaleStarted;
        private bool m_failureRecoveryPending;
        private bool m_failureJumpEntryQueued;
        private bool m_isBossBodyHidden;
        private void Reset()
        {
            m_patternId = BossPatternIds.CloneFinale;
            m_patternKind = BossPatternKind.Attack;
            m_timing = BossPatternTimingDefaults.CloneFinale1011();
            m_cloneCount = 5;
            m_clonePreRushWaitSeconds = 0.8f;
            m_cloneRushSeconds = 0.5f;
            m_shieldPerMissedCloneRatio = 0.03f;
        }

        public override bool UsesMultiFrameActive
        {
            get
            {
                return true;
            }
        }

        public override bool ShouldStrikeOnActiveEnter
        {
            get
            {
                return false;
            }
        }

        public override float GetInterruptedRecoverySeconds()
        {
            if (m_failureRecoveryPending)
            {
                return BossPatternTimingDefaults.CloneFinale1011FailureRecovery().RecoverySeconds;
            }
            return Timing.RecoverySeconds;
        }

        public override bool TryPerformStrike(EnemyController controller)
        {
            return true;
        }

        public override void OnWindupEntered(EnemyController controller)
        {
            m_bossController = controller;
            m_phase = FinalePhase.None;
            m_spawnedCloneCount = 0;
            m_resolvedCloneCount = 0;
            m_missedCloneCount = 0;
            m_activeClone = null;
            m_finaleStarted = false;
            m_failureRecoveryPending = false;
            m_failureJumpEntryQueued = false;
            m_isBossBodyHidden = false;
            controller.ClearBossFinaleShield();
            BeginFinale(controller);
            EnterFinaleStage(controller);
            m_onFinaleBegin?.Invoke();
        }

        public override bool TickAttack(EnemyController controller)
        {
            if (!m_finaleStarted)
            {
                m_finaleStarted = true;
                m_phase = FinalePhase.Clones;
                if (m_finaleStage != null)
                {
                    m_finaleStage.EnableLighting();
                }
            }
            if (m_phase == FinalePhase.Clones)
            {
                return TickClonePhase(controller);
            }
            if (m_phase == FinalePhase.ExecutionWindow)
            {
                return TickExecutionWindow(controller);
            }
            if (m_phase == FinalePhase.Failed)
            {
                return true;
            }
            return false;
        }

        public override void OnRecoveryEntered(EnemyController controller)
        {
            if (m_failureJumpEntryQueued)
            {
                BossPatternSelector selector = controller.GetBossPatternSelector();
                if (selector != null)
                {
                    selector.QueueEnrageJumpShockwaveEntry();
                }
            }
            EndFinale(controller);
            m_failureRecoveryPending = false;
            m_failureJumpEntryQueued = false;
        }

        public override void OnWindupInterrupted(EnemyController controller)
        {
            EndFinale(controller);
        }

        public void NotifyCloneResolved(BossCloneFinaleActor clone, bool wasDestroyedByPlayer)
        {
            if (m_activeClone == clone)
            {
                m_activeClone = null;
            }
            m_resolvedCloneCount++;
            if (!wasDestroyedByPlayer)
            {
                m_missedCloneCount++;
                AccumulateShieldForMissedClone();
                m_onCloneMissed?.Invoke();
            }
            else
            {
                m_onCloneDestroyed?.Invoke();
            }
            if (m_phase != FinalePhase.Clones)
            {
                return;
            }
            if (m_resolvedCloneCount < m_spawnedCloneCount)
            {
                return;
            }
            if (m_spawnedCloneCount < m_cloneCount)
            {
                return;
            }
            if (m_missedCloneCount > 0)
            {
                BeginFailure(m_bossController);
                return;
            }
            BeginExecutionWindow();
        }

        private void BeginFinale(EnemyController controller)
        {
            controller.SetBossFinaleUntargetable(true);
            controller.SetBossInvulnerable(true);
            controller.SetBossFinaleExecutionReady(false);
        }

        private void EndFinale(EnemyController controller)
        {
            if (controller == null)
            {
                return;
            }
            controller.SetBossFinaleUntargetable(false);
            controller.SetBossInvulnerable(false);
            controller.SetBossFinaleExecutionReady(false);
            DestroyActiveClone();
            ExitFinaleStage();
            m_phase = FinalePhase.None;
            m_finaleStarted = false;
        }

        private bool TickClonePhase(EnemyController controller)
        {
            if (m_activeClone != null && m_activeClone.State != BossCloneFinaleActorState.Resolved)
            {
                return false;
            }
            if (m_spawnedCloneCount < m_cloneCount)
            {
                TrySpawnNextClone(controller);
                return false;
            }
            if (m_resolvedCloneCount >= m_spawnedCloneCount && m_spawnedCloneCount >= m_cloneCount)
            {
                if (m_missedCloneCount > 0)
                {
                    BeginFailure(controller);
                    return true;
                }
                BeginExecutionWindow();
                return false;
            }
            return false;
        }

        private bool TickExecutionWindow(EnemyController controller)
        {
            if (controller.IsDead)
            {
                EndFinale(controller);
                return true;
            }
            float now = GameplayTime.GetTime(GameplayTimeDomain.Enemy);
            if (now >= m_executionWindowEndTime)
            {
                BeginFailure(controller);
                return true;
            }
            return false;
        }

        private void BeginExecutionWindow()
        {
            m_phase = FinalePhase.ExecutionWindow;
            DestroyActiveClone();
            if (m_bossController != null)
            {
                RevealBossAfterClonePhase(m_bossController);
                m_bossController.SetBossInvulnerable(true);
                m_bossController.SetBossFinaleUntargetable(false);
                m_bossController.SetBossFinaleExecutionReady(true);
                m_bossController.ApplyBossGroggy(m_groggySeconds);
            }
            m_executionWindowEndTime = GameplayTime.GetTime(GameplayTimeDomain.Enemy)
                + Mathf.Max(1f, m_executionWindowSeconds);
            m_onFinaleSuccess?.Invoke();
        }

        private void BeginFailure(EnemyController controller)
        {
            m_phase = FinalePhase.Failed;
            DestroyActiveClone();
            RevealBossAfterClonePhase(controller);
            controller.ApplyBossFinaleShieldAsHeal();
            controller.SetBossEnraged(true);
            BossPatternSelector selector = controller.GetBossPatternSelector();
            if (selector != null)
            {
                selector.EnterEnrageMode();
            }
            m_failureRecoveryPending = true;
            m_failureJumpEntryQueued = true;
            m_timing = BossPatternTimingDefaults.CloneFinale1011FailureRecovery();
            m_onFinaleFailed?.Invoke();
            m_onEnrageBegin?.Invoke();
            BossOrchestrator orchestrator = controller.GetBossOrchestrator();
            if (orchestrator != null)
            {
                orchestrator.NotifyEnragePresentation();
            }
            EndFinale(controller);
        }

        private void AccumulateShieldForMissedClone()
        {
            if (m_bossController == null)
            {
                return;
            }
            Health health = m_bossController.GetComponent<Health>();
            if (health == null)
            {
                return;
            }
            float shieldAmount = health.MaxHealth * Mathf.Max(0f, m_shieldPerMissedCloneRatio);
            m_bossController.AddBossFinaleShield(shieldAmount);
        }

        private void TrySpawnNextClone(EnemyController controller)
        {
            if (m_clonePrefab == null)
            {
                m_spawnedCloneCount++;
                m_resolvedCloneCount++;
                m_missedCloneCount++;
                AccumulateShieldForMissedClone();
                m_onCloneMissed?.Invoke();
                return;
            }
            if (!TryPickSpawnPosition(controller, out Vector3 spawnPosition))
            {
                spawnPosition = controller.transform.position + controller.transform.forward * 2f;
            }
            GameObject instance = App.PoolManager.Get(m_clonePrefab, spawnPosition, Quaternion.identity);
            if (instance == null)
            {
                m_spawnedCloneCount++;
                m_resolvedCloneCount++;
                m_missedCloneCount++;
                AccumulateShieldForMissedClone();
                m_onCloneMissed?.Invoke();
                return;
            }
            EnemyController cloneEnemy = instance.GetComponentInChildren<EnemyController>();
            if (cloneEnemy != null)
            {
                cloneEnemy.enabled = false;
            }
            NavMeshAgent cloneAgent = instance.GetComponentInChildren<NavMeshAgent>();
            if (cloneAgent != null)
            {
                cloneAgent.enabled = false;
            }
            BossCloneFinaleActor actor = instance.GetComponent<BossCloneFinaleActor>();
            if (actor == null)
            {
                actor = instance.AddComponent<BossCloneFinaleActor>();
            }
            Transform playerTarget = controller.HasTarget() ? controller.GetTarget() : null;
            float rushDamage = GetScaledDamage(controller, Timing.DamageMultiplier);
            actor.Initialize(
                this,
                playerTarget,
                controller.gameObject,
                m_clonePreRushWaitSeconds,
                m_cloneRushSeconds,
                rushDamage,
                controller.Config.TargetMask);
            m_activeClone = actor;
            m_spawnedCloneCount++;
            m_onCloneSpawned?.Invoke();
        }

        private bool TryPickSpawnPosition(EnemyController controller, out Vector3 spawnPosition)
        {
            spawnPosition = controller.transform.position;
            BossFinaleStage finaleStage = ResolveFinaleStage();
            if (finaleStage != null && finaleStage.TryGetCloneSpawnPoint(m_spawnedCloneCount, out spawnPosition))
            {
                return true;
            }
            KuLogger.LogWarning(
                "[BossCloneFinale1011] Clone spawn point missing. Assign BossFinaleStage clone spawn points.");
            return SampleNavMesh(spawnPosition, out spawnPosition);
        }

        private bool SampleNavMesh(Vector3 desired, out Vector3 result)
        {
            result = desired;
            float sampleDistance = Mathf.Max(0.5f, m_navMeshSampleDistance);
            if (NavMesh.SamplePosition(desired, out NavMeshHit hit, sampleDistance, NavMesh.AllAreas))
            {
                result = hit.position;
                return true;
            }
            return false;
        }

        private void DestroyActiveClone()
        {
            if (m_activeClone != null)
            {
                m_activeClone.ForceDestroyClone();
                m_activeClone = null;
            }
        }

        private BossFinaleStage ResolveFinaleStage()
        {
            if (m_finaleStage != null)
            {
                return m_finaleStage;
            }
            m_finaleStage = UnityEngine.Object.FindFirstObjectByType<BossFinaleStage>();
            if (m_finaleStage == null)
            {
                KuLogger.LogWarning("[BossCloneFinale1011] BossFinaleStage not found in scene.");
            }
            return m_finaleStage;
        }

        private void EnterFinaleStage(EnemyController controller)
        {
            BossFinaleStage finaleStage = ResolveFinaleStage();
            if (finaleStage == null)
            {
                return;
            }
            PlayerController player = PlayerController.Instance;
            if (player == null && controller.HasTarget())
            {
                player = controller.GetTarget().GetComponentInParent<PlayerController>();
            }
            if (player == null)
            {
                KuLogger.LogWarning("[BossCloneFinale1011] EnterFinaleStage failed: player not found.");
                return;
            }
            finaleStage.EnterStage(player);
            HideBossForClonePhase(controller);
        }

        private void ExitFinaleStage()
        {
            BossFinaleStage finaleStage = ResolveFinaleStage();
            if (finaleStage == null || !finaleStage.IsActive)
            {
                return;
            }
            finaleStage.ExitStage();
        }

        private void HideBossForClonePhase(EnemyController controller)
        {
            if (m_isBossBodyHidden)
            {
                return;
            }
            BossFinaleStage finaleStage = ResolveFinaleStage();
            if (finaleStage != null && finaleStage.TryGetBossHiddenPosition(out Vector3 hiddenPosition))
            {
                controller.TryWarpBossToPosition(hiddenPosition);
            }
            SetBossPresentationVisible(controller, false);
            m_isBossBodyHidden = true;
        }

        private void RevealBossAfterClonePhase(EnemyController controller)
        {
            if (controller == null)
            {
                return;
            }
            BossFinaleStage finaleStage = ResolveFinaleStage();
            if (finaleStage != null && finaleStage.TryGetBossRevealPose(out Vector3 position, out Quaternion rotation))
            {
                controller.TryWarpBossToPosition(position);
                controller.transform.rotation = rotation;
            }
            SetBossPresentationVisible(controller, true);
            m_isBossBodyHidden = false;
        }

        private static void SetBossPresentationVisible(EnemyController controller, bool isVisible)
        {
            Renderer[] renderers = controller.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].enabled = isVisible;
            }
            EnemyWorldUiBinder uiBinder = controller.GetComponent<EnemyWorldUiBinder>();
            if (uiBinder != null)
            {
                uiBinder.enabled = isVisible;
            }
        }
    }
}
