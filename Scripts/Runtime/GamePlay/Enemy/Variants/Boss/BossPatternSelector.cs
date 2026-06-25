using System;
using System.Collections.Generic;
using UnityEngine;

namespace KuroAka
{
    [RequireComponent(typeof(EnemyController))]
    public sealed class BossPatternSelector : MonoBehaviour
    {
        private const GameplayTimeDomain k_gameplayTimeDomain = GameplayTimeDomain.Enemy;
        private const int k_phase0Bit = 1;
        private const int k_phase1Bit = 2;

        [SerializeField] private BossGlobalRuleData m_globalRules = BossPatternDefaults.CreateGlobalRules();
        [SerializeField] private BossFsmTierGateData[] m_fsmTierGates = BossPatternDefaults.CreateGongsanFsmTierGates();
        [SerializeField] private BossPatternActivationData[] m_activationEntries = BossPatternDefaults.CreateGongsanActivationTable();
        [SerializeField] private BossPatternBase[] m_patterns;

        [Header("Debug")]
        [SerializeField] private bool m_logPatternEvents = true;
        [SerializeField] private float m_selectionMissLogIntervalSeconds = 2f;

        private readonly Dictionary<int, BossPatternBase> m_patternById = new Dictionary<int, BossPatternBase>(16);
        private readonly Dictionary<int, float> m_cooldownEndByPatternId = new Dictionary<int, float>(16);

        private EnemyController m_controller;
        private BossPatternBase m_activePattern;
        private BossPatternActivationData m_activeActivation;
        private BossPatternPhase m_activePhase = BossPatternPhase.None;
        private float m_phaseEndTime;
        private float m_moveGroupCooldownEndTime;
        private int m_currentPhaseIndex;
        private bool m_strikePerformed;
        private float m_lastSelectionMissLogTime;
        private int m_lastSelectedFsmGateTier = -1;
        private bool m_pendingEnrageJumpShockwaveEntry;
        private bool m_isEnraged;
        private BossFsmTierGateData[] m_sortedFsmTierGates = Array.Empty<BossFsmTierGateData>();

        public bool HasActivePattern
        {
            get
            {
                return m_activePattern != null;
            }
        }

        public bool IsActiveMovePattern
        {
            get
            {
                return m_activePattern != null && m_activePattern.PatternKind == BossPatternKind.Move;
            }
        }

        public float FinaleHealthThreshold01 => Mathf.Clamp01(m_globalRules.FinaleHealthThreshold01);

        public bool IsEnraged => m_isEnraged;

        public bool IsActiveCloneFinalePattern =>
            m_activePattern != null && m_activePattern.PatternId == BossPatternIds.CloneFinale;

        public float ChaseCombatIdleIntervalSeconds
        {
            get
            {
                return Mathf.Max(0.05f, m_globalRules.ChaseCombatIdleIntervalSeconds);
            }
        }

        private void Awake()
        {
            m_controller = GetComponent<EnemyController>();
            EnsureGlobalRulesDefaults();
            EnsureFsmTierGatesDefaults();
            EnsureActivationEntriesFromDefaults();
            RebuildPatternLookup();
            LogRegisteredPatternsOnAwake();
        }

        private void Reset()
        {
            m_globalRules = BossPatternDefaults.CreateGlobalRules();
            m_fsmTierGates = BossPatternDefaults.CreateGongsanFsmTierGates();
            m_activationEntries = BossPatternDefaults.CreateGongsanActivationTable();
            m_patterns = GetComponentsInChildren<BossPatternBase>(true);
        }

        private void OnValidate()
        {
            if (m_fsmTierGates == null || m_fsmTierGates.Length == 0)
            {
                m_fsmTierGates = BossPatternDefaults.CreateGongsanFsmTierGates();
            }

            if (m_activationEntries == null || m_activationEntries.Length == 0)
            {
                m_activationEntries = BossPatternDefaults.CreateGongsanActivationTable();
            }

            if (m_globalRules.MoveGroupCooldownSeconds <= 0f)
            {
                m_globalRules = BossPatternDefaults.CreateGlobalRules();
            }
            else if (m_globalRules.RuleCBoostTieBreakOffset <= 0)
            {
                m_globalRules.RuleCBoostTieBreakOffset = BossPatternDefaults.CreateGlobalRules().RuleCBoostTieBreakOffset;
            }
            else if (m_globalRules.ChaseCombatIdleIntervalSeconds <= 0f)
            {
                m_globalRules.ChaseCombatIdleIntervalSeconds =
                    BossPatternDefaults.CreateGlobalRules().ChaseCombatIdleIntervalSeconds;
            }

            if (m_fsmTierGates != null && m_fsmTierGates.Length > 0)
            {
                RebuildSortedFsmTierGates();
            }
        }

        private void EnsureGlobalRulesDefaults()
        {
            if (m_globalRules.MoveGroupCooldownSeconds <= 0f)
            {
                m_globalRules = BossPatternDefaults.CreateGlobalRules();
                return;
            }

            if (m_globalRules.RuleCBoostTieBreakOffset <= 0)
            {
                m_globalRules.RuleCBoostTieBreakOffset = BossPatternDefaults.CreateGlobalRules().RuleCBoostTieBreakOffset;
            }

            if (m_globalRules.ChaseCombatIdleIntervalSeconds <= 0f)
            {
                m_globalRules.ChaseCombatIdleIntervalSeconds =
                    BossPatternDefaults.CreateGlobalRules().ChaseCombatIdleIntervalSeconds;
            }
        }

        public void ResetForSpawn()
        {
            ClearActivePattern(registerCooldown: false);
            m_cooldownEndByPatternId.Clear();
            m_moveGroupCooldownEndTime = 0f;
            m_currentPhaseIndex = 0;
            m_isEnraged = false;
            m_pendingEnrageJumpShockwaveEntry = false;
        }

        public void EnterEnrageMode()
        {
            m_isEnraged = true;
        }

        public void QueueEnrageJumpShockwaveEntry()
        {
            m_pendingEnrageJumpShockwaveEntry = true;
        }

        public void SetPhaseIndex(int phaseIndex)
        {
            m_currentPhaseIndex = Mathf.Max(0, phaseIndex);
        }

        public bool TrySelectAndBegin(EnemyController controller)
        {
            if (m_activePattern != null
                || controller.IsPassiveNeutralized
                || controller.ShouldBlockBossPatternSelection())
            {
                return false;
            }

            if (!TryFindBestActivation(controller, out BossPatternActivationData activation, out BossPatternBase pattern))
            {
                LogSelectionMissThrottled(controller);
                return false;
            }

            return BeginPattern(controller, activation, pattern);
        }

        public bool TryPerformActivePattern(EnemyController controller)
        {
            if (m_activePattern == null || m_activePattern.PatternKind != BossPatternKind.Attack)
            {
                return false;
            }

            if (m_activePhase == BossPatternPhase.Active && !m_strikePerformed)
            {
                m_strikePerformed = m_activePattern.TryPerformStrike(controller);
                return m_strikePerformed;
            }

            return m_strikePerformed;
        }

        public bool TickBossAttackPattern(EnemyController controller)
        {
            if (controller.ShouldBlockBossCombatLogic())
            {
                return true;
            }

            if (m_activePattern == null || m_activePattern.PatternKind != BossPatternKind.Attack)
            {
                return true;
            }

            float now = GameplayTime.GetTime(k_gameplayTimeDomain);

            if (m_activePhase == BossPatternPhase.Windup)
            {
                if (m_activePattern.UsesMultiFrameWindup)
                {
                    BossPatternWindupTickResult windupResult = m_activePattern.TickAttackWindup(controller);
                    if (windupResult == BossPatternWindupTickResult.EndEarly)
                    {
                        m_activePattern.OnWindupInterrupted(controller);
                        if (ShouldAbortPatternAfterInterrupt(controller))
                        {
                            return true;
                        }

                        EnterPhase(controller, BossPatternPhase.Recovery, m_activePattern.GetInterruptedRecoverySeconds());
                        m_activePattern.OnRecoveryEntered(controller);
                        controller.Runtime.IsAttackInProgress = true;
                        return false;
                    }
                }

                if (now < m_phaseEndTime)
                {
                    controller.Runtime.IsAttackInProgress = true;
                    return false;
                }

                EnterPhase(controller, BossPatternPhase.Active, m_activePattern.GetActiveSeconds(controller));
                if (m_activePattern.ShouldStrikeOnActiveEnter && !m_strikePerformed)
                {
                    m_strikePerformed = m_activePattern.TryPerformStrike(controller);
                    m_activePattern.NotifyPresentationStrike();
                    LogPatternStrike(m_activePattern.PatternId, m_strikePerformed);
                }

                controller.Runtime.IsAttackInProgress = true;
                return false;
            }

            if (m_activePhase == BossPatternPhase.Active)
            {
                if (m_activePattern.UsesMultiFrameActive)
                {
                    if (!m_activePattern.TickAttack(controller))
                    {
                        controller.Runtime.IsAttackInProgress = true;
                        return false;
                    }

                    EnterPhase(controller, BossPatternPhase.Recovery, m_activePattern.Timing.RecoverySeconds);
                    m_activePattern.OnRecoveryEntered(controller);
                    controller.Runtime.IsAttackInProgress = true;
                    return false;
                }

                if (now < m_phaseEndTime)
                {
                    controller.Runtime.IsAttackInProgress = true;
                    return false;
                }

                EnterPhase(controller, BossPatternPhase.Recovery, m_activePattern.Timing.RecoverySeconds);
                m_activePattern.OnRecoveryEntered(controller);
                controller.Runtime.IsAttackInProgress = true;
                return false;
            }

            if (m_activePhase == BossPatternPhase.Recovery)
            {
                if (now < m_phaseEndTime)
                {
                    controller.Runtime.IsAttackInProgress = true;
                    return false;
                }

                CompleteActivePattern();
                return true;
            }

            return true;
        }

        public bool TickBossMovePattern(EnemyController controller)
        {
            if (controller.ShouldBlockBossCombatLogic())
            {
                return true;
            }

            if (m_activePattern == null || m_activePattern.PatternKind != BossPatternKind.Move)
            {
                controller.Runtime.IsBossMovePhase = false;
                return true;
            }

            float now = GameplayTime.GetTime(k_gameplayTimeDomain);
            if (m_activePhase == BossPatternPhase.Windup && now >= m_phaseEndTime)
            {
                EnterPhase(controller, BossPatternPhase.Active, m_activePattern.GetActiveSeconds(controller));
            }

            if (m_activePhase == BossPatternPhase.Active)
            {
                bool moveFinished = m_activePattern.TickMove(controller);
                if (!moveFinished)
                {
                    return false;
                }

                EnterPhase(controller, BossPatternPhase.Recovery, m_activePattern.Timing.RecoverySeconds);
                m_activePattern.OnRecoveryEntered(controller);
                return false;
            }

            if (m_activePhase == BossPatternPhase.Recovery)
            {
                if (now < m_phaseEndTime)
                {
                    return false;
                }

                CompleteActivePattern();
                controller.Runtime.IsBossMovePhase = false;
                return true;
            }

            if (now < m_phaseEndTime)
            {
                return false;
            }

            return false;
        }

        public void OnAttackCycleCompleted()
        {
        }

        public void TryForceFinalePattern()
        {
            if (!TryGetPattern(BossPatternIds.CloneFinale, out BossPatternBase pattern))
            {
                KuLogger.LogWarning(
                    $"[BossPattern] {name}: Force finale failed. Pattern {FormatPatternId(BossPatternIds.CloneFinale)} is not registered in m_patterns.");
                return;
            }

            if (!TryGetActivation(BossPatternIds.CloneFinale, out BossPatternActivationData activation))
            {
                KuLogger.LogWarning(
                    $"[BossPattern] {name}: Force finale failed. Activation entry for {FormatPatternId(BossPatternIds.CloneFinale)} is missing.");
                return;
            }

            ClearActivePattern(registerCooldown: false);
            LogPatternEvent($"Force finale pattern {FormatPatternId(BossPatternIds.CloneFinale)}");
            BeginPattern(m_controller, activation, pattern);
        }

        public void CancelActivePattern()
        {
            if (m_activePattern != null)
            {
                LogPatternEvent($"Cancel pattern {FormatPatternId(m_activePattern.PatternId)}");
            }

            ClearActivePattern(registerCooldown: false);
        }

        public void CancelActivePatternWithCooldown()
        {
            if (m_activePattern != null)
            {
                LogPatternEvent(
                    $"Cancel pattern {FormatPatternId(m_activePattern.PatternId)} | cooldown {m_activeActivation.CooldownSeconds:F1}s");
                RegisterCooldown(m_activeActivation);
            }

            ClearActivePattern(registerCooldown: false);
        }

        private bool BeginPattern(EnemyController controller, BossPatternActivationData activation, BossPatternBase pattern)
        {
            m_activePattern = pattern;
            m_activeActivation = activation;
            m_strikePerformed = false;
            controller.Runtime.IsAttackInProgress = false;
            pattern.OnWindupEntered(controller);
            LogPatternBegin(controller, activation, pattern);
            EnterPhase(controller, BossPatternPhase.Windup, pattern.GetWindupSeconds(controller));

            if (pattern.PatternKind == BossPatternKind.Move)
            {
                controller.Runtime.IsBossMovePhase = true;
                controller.RequestBossMoveState();
                return true;
            }

            controller.Runtime.IsAttackInProgress = true;
            controller.RequestBossAttackState();
            return true;
        }

        private void EnterPhase(EnemyController controller, BossPatternPhase phase, float durationSeconds)
        {
            m_activePhase = phase;
            float duration = Mathf.Max(0f, durationSeconds);
            m_phaseEndTime = GameplayTime.GetTime(k_gameplayTimeDomain) + duration;
            LogPatternPhase(phase, duration);
            if (m_activePattern != null)
            {
                m_activePattern.NotifyPresentationPhaseEntered(phase);
            }

            if (phase == BossPatternPhase.Windup || phase == BossPatternPhase.Recovery)
            {
                controller.Runtime.IsAttackInProgress = m_activePattern != null
                    && m_activePattern.PatternKind == BossPatternKind.Attack;
            }
        }

        private void CompleteActivePattern()
        {
            if (m_activePattern != null)
            {
                LogPatternEvent(
                    $"Complete pattern {FormatPatternId(m_activePattern.PatternId)} | cooldown {m_activeActivation.CooldownSeconds:F1}s");
            }

            RegisterCooldown(m_activeActivation);
            ClearActivePattern(registerCooldown: false);
            TryProcessPendingEnrageJumpShockwaveEntry();
        }

        private void TryProcessPendingEnrageJumpShockwaveEntry()
        {
            if (!m_pendingEnrageJumpShockwaveEntry)
            {
                return;
            }

            m_pendingEnrageJumpShockwaveEntry = false;
            TryBeginEnrageJumpShockwaveLanding();
        }

        public bool TryBeginEnrageJumpShockwaveLanding()
        {
            if (!TryGetPattern(BossPatternIds.JumpShockwave, out BossPatternBase pattern))
            {
                return false;
            }

            if (!TryGetActivation(BossPatternIds.JumpShockwave, out BossPatternActivationData activation))
            {
                return false;
            }

            if (pattern is BossJumpShockwavePattern jumpPattern)
            {
                jumpPattern.ConfigureSkipToFallPhase(true);
            }

            LogPatternEvent($"Enrage jump shockwave entry {FormatPatternId(BossPatternIds.JumpShockwave)}");
            return BeginPattern(m_controller, activation, pattern);
        }

        private void ClearActivePattern(bool registerCooldown)
        {
            if (registerCooldown && m_activePattern != null)
            {
                RegisterCooldown(m_activeActivation);
            }

            m_activePattern = null;
            m_activeActivation = default;
            m_activePhase = BossPatternPhase.None;
            m_phaseEndTime = 0f;
            m_strikePerformed = false;
            if (m_controller != null)
            {
                m_controller.EndBossOffNavMeshMoveIfActive();
                if (m_controller.Runtime != null)
                {
                    m_controller.Runtime.IsBossMovePhase = false;
                }
            }
        }

        private void RegisterCooldown(BossPatternActivationData activation)
        {
            float now = GameplayTime.GetTime(k_gameplayTimeDomain);
            float cooldown = Mathf.Max(0f, activation.CooldownSeconds);
            m_cooldownEndByPatternId[activation.PatternId] = now + cooldown;
            if (activation.IsMoveGroup)
            {
                m_moveGroupCooldownEndTime = now + Mathf.Max(0f, m_globalRules.MoveGroupCooldownSeconds);
            }
        }

        private bool TryFindBestActivation(
            EnemyController controller,
            out BossPatternActivationData bestActivation,
            out BossPatternBase bestPattern)
        {
            bestActivation = default;
            bestPattern = null;
            m_lastSelectedFsmGateTier = -1;

            if (m_activationEntries == null || m_sortedFsmTierGates.Length == 0)
            {
                return false;
            }

            for (int gateIndex = 0; gateIndex < m_sortedFsmTierGates.Length; gateIndex++)
            {
                BossFsmTierGateData gate = m_sortedFsmTierGates[gateIndex];
                if (!IsFsmTierGateOpen(controller, gate))
                {
                    continue;
                }

                if (!TryFindBestActivationInTier(controller, gate.Tier, out bestActivation, out bestPattern))
                {
                    continue;
                }

                m_lastSelectedFsmGateTier = gate.Tier;
                if (m_logPatternEvents)
                {
                    KuLogger.Log(
                        $"[BossPattern] FSM gate tier={gate.Tier} open -> {FormatPatternId(bestActivation.PatternId)}");
                }

                return true;
            }

            return false;
        }

        private bool TryFindBestActivationInTier(
            EnemyController controller,
            int tier,
            out BossPatternActivationData bestActivation,
            out BossPatternBase bestPattern)
        {
            bestActivation = default;
            bestPattern = null;
            int bestTieBreak = int.MaxValue;

            for (int i = 0; i < m_activationEntries.Length; i++)
            {
                BossPatternActivationData activation = m_activationEntries[i];
                if (activation.PriorityTier != tier)
                {
                    continue;
                }

                if (!TryGetPattern(activation.PatternId, out BossPatternBase pattern))
                {
                    continue;
                }

                if (!IsActivationEligible(controller, activation))
                {
                    continue;
                }

                int tieBreak = GetEffectiveTieBreakOrder(controller, activation);
                if (tieBreak < bestTieBreak)
                {
                    bestTieBreak = tieBreak;
                    bestActivation = activation;
                    bestPattern = pattern;
                }
            }

            return bestPattern != null;
        }

        private bool IsFsmTierGateOpen(EnemyController controller, BossFsmTierGateData gate)
        {
            if (gate.RequiredChecks == BossFsmTierGateCheck.None)
            {
                return true;
            }

            if ((gate.RequiredChecks & BossFsmTierGateCheck.PlayerThreat) != 0)
            {
                float maxAge = gate.ThreatMaxAgeSeconds > 0f
                    ? gate.ThreatMaxAgeSeconds
                    : 0.35f;
                if (!BossPlayerThreatSignals.HasRecentThreat(maxAge))
                {
                    return false;
                }
            }

            if ((gate.RequiredChecks & BossFsmTierGateCheck.MinDistance) != 0)
            {
                if (!controller.HasTarget())
                {
                    return false;
                }

                float minDistance = gate.MinDistance >= 0f ? gate.MinDistance : 7f;
                if (controller.GetHorizontalDistanceToTarget() < minDistance)
                {
                    return false;
                }
            }

            if ((gate.RequiredChecks & BossFsmTierGateCheck.PhaseAtLeast) != 0)
            {
                if (m_currentPhaseIndex < Mathf.Max(0, gate.MinPhaseIndex))
                {
                    return false;
                }
            }

            if ((gate.RequiredChecks & BossFsmTierGateCheck.HealthAtMost) != 0)
            {
                float maxHealthRatio = Mathf.Clamp01(gate.MaxHealthRatio01);
                if (controller.GetHealthRatio01() > maxHealthRatio)
                {
                    return false;
                }
            }

            if ((gate.RequiredChecks & BossFsmTierGateCheck.InCastRange) != 0)
            {
                if (!IsTierCastRangeOpen(controller, gate.Tier, gate.CastRangePadding))
                {
                    return false;
                }
            }

            return true;
        }

        private bool IsTierCastRangeOpen(EnemyController controller, int tier, float paddingMeters)
        {
            if (!controller.HasTarget() || m_activationEntries == null)
            {
                return false;
            }

            float padding = Mathf.Max(0f, paddingMeters);
            for (int i = 0; i < m_activationEntries.Length; i++)
            {
                BossPatternActivationData activation = m_activationEntries[i];
                if (activation.PriorityTier != tier)
                {
                    continue;
                }

                if (!TryGetPattern(activation.PatternId, out BossPatternBase _))
                {
                    continue;
                }

                if (activation.PatternId == BossPatternIds.CloneFinale)
                {
                    continue;
                }

                if (IsActivationInCastRange(controller, activation, padding))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsActivationInCastRange(
            EnemyController controller,
            BossPatternActivationData activation,
            float paddingMeters)
        {
            if (!controller.HasTarget())
            {
                return false;
            }

            float distance = controller.GetHorizontalDistanceToTarget();
            if (activation.RequirePlayerAboveOrMinDistance)
            {
                return SatisfiesPlayerAboveOrMinDistance(controller, activation, distance);
            }

            float minDistance = activation.MinDistance >= 0f
                ? Mathf.Max(0f, activation.MinDistance - paddingMeters)
                : -1f;
            float maxDistance = activation.MaxDistance >= 0f
                ? activation.MaxDistance + paddingMeters
                : -1f;

            if (minDistance >= 0f && distance < minDistance)
            {
                return false;
            }

            if (maxDistance >= 0f && distance > maxDistance)
            {
                return false;
            }

            if (activation.RequirePlayerAbove)
            {
                if (controller.IsSameFloorAsTarget(activation.FloorHeightTolerance))
                {
                    return false;
                }

                if (!controller.IsPlayerAboveBoss(activation.FloorHeightTolerance))
                {
                    return false;
                }
            }

            if (activation.RequirePlayerBelow)
            {
                if (controller.IsSameFloorAsTarget(activation.FloorHeightTolerance))
                {
                    return false;
                }

                if (!controller.IsPlayerBelowBoss(activation.FloorHeightTolerance))
                {
                    return false;
                }
            }

            if (activation.RequireSameFloor && !controller.IsSameFloorAsTarget(activation.FloorHeightTolerance))
            {
                return false;
            }

            return true;
        }

        private void EnsureFsmTierGatesDefaults()
        {
            if (m_fsmTierGates == null || m_fsmTierGates.Length == 0)
            {
                m_fsmTierGates = BossPatternDefaults.CreateGongsanFsmTierGates();
            }

            EnsureFsmTierGatesFromDefaults();
            RebuildSortedFsmTierGates();
        }

        private void EnsureFsmTierGatesFromDefaults()
        {
            if (m_fsmTierGates == null || m_fsmTierGates.Length == 0)
            {
                return;
            }

            BossFsmTierGateData[] defaults = BossPatternDefaults.CreateGongsanFsmTierGates();
            for (int i = 0; i < m_fsmTierGates.Length; i++)
            {
                BossFsmTierGateData entry = m_fsmTierGates[i];
                for (int j = 0; j < defaults.Length; j++)
                {
                    if (defaults[j].Tier != entry.Tier)
                    {
                        continue;
                    }

                    BossFsmTierGateData defaultsEntry = defaults[j];
                    BossPatternDefaults.MergeFsmTierGateFromDefaults(ref entry, defaultsEntry);
                    m_fsmTierGates[i] = entry;
                    break;
                }
            }
        }

        private void RebuildSortedFsmTierGates()
        {
            if (m_fsmTierGates == null || m_fsmTierGates.Length == 0)
            {
                m_sortedFsmTierGates = Array.Empty<BossFsmTierGateData>();
                return;
            }

            m_sortedFsmTierGates = new BossFsmTierGateData[m_fsmTierGates.Length];
            Array.Copy(m_fsmTierGates, m_sortedFsmTierGates, m_fsmTierGates.Length);
            Array.Sort(m_sortedFsmTierGates, CompareFsmTierGates);
        }

        private static int CompareFsmTierGates(BossFsmTierGateData a, BossFsmTierGateData b)
        {
            return a.Tier.CompareTo(b.Tier);
        }

        private bool IsActivationEligible(EnemyController controller, BossPatternActivationData activation)
        {
            if (!IsPhaseAllowed(activation))
            {
                return false;
            }

            if (!IsCooldownReady(activation.PatternId, activation.CooldownSeconds))
            {
                return false;
            }

            if (activation.IsMoveGroup && !IsMoveGroupCooldownReady())
            {
                return false;
            }

            if (activation.PatternId == BossPatternIds.CloneFinale)
            {
                return false;
            }

            if (m_isEnraged && !IsPatternAllowedDuringEnrage(activation.PatternId))
            {
                return false;
            }

            if (activation.PatternId == BossPatternIds.Evade && !BossPlayerThreatSignals.HasRecentThreat())
            {
                return false;
            }

            if (activation.RequireNoSummonedAdds && controller.HasBossSummonedAddsAlive())
            {
                return false;
            }

            if (!controller.HasTarget())
            {
                return false;
            }

            float distance = controller.GetHorizontalDistanceToTarget();
            if (activation.RequirePlayerAboveOrMinDistance)
            {
                if (!SatisfiesPlayerAboveOrMinDistance(controller, activation, distance))
                {
                    return false;
                }
            }
            else if (activation.MinDistance >= 0f && distance < activation.MinDistance)
            {
                return false;
            }

            if (activation.MaxDistance >= 0f && distance > activation.MaxDistance)
            {
                return false;
            }

            if (activation.RequirePlayerAbove)
            {
                if (controller.IsSameFloorAsTarget(activation.FloorHeightTolerance))
                {
                    return false;
                }

                if (!controller.IsPlayerAboveBoss(activation.FloorHeightTolerance))
                {
                    return false;
                }
            }

            if (activation.RequirePlayerBelow)
            {
                if (controller.IsSameFloorAsTarget(activation.FloorHeightTolerance))
                {
                    return false;
                }

                if (!controller.IsPlayerBelowBoss(activation.FloorHeightTolerance))
                {
                    return false;
                }
            }

            if (activation.RequireSameFloor && !controller.IsSameFloorAsTarget(activation.FloorHeightTolerance))
            {
                return false;
            }

            if (activation.RequireAllMovePatternsOnCooldown && !AreAllMovePatternsOnCooldown())
            {
                return false;
            }

            if (ShouldDeferForRuleC(activation, controller))
            {
                return false;
            }

            if (controller.Runtime.IsAttackInProgress && activation.PatternId == BossPatternIds.Evade)
            {
                return false;
            }

            return true;
        }

        private bool ShouldAbortPatternAfterInterrupt(EnemyController controller)
        {
            if (controller.ShouldBlockBossCombatLogic() || m_activePattern == null)
            {
                return true;
            }

            return false;
        }

        private static bool IsPatternAllowedDuringEnrage(int patternId)
        {
            if (patternId == BossPatternIds.Summon
                || patternId == BossPatternIds.Charging
                || patternId == BossPatternIds.Combo)
            {
                return false;
            }

            return true;
        }

        private bool ShouldDeferForRuleC(BossPatternActivationData activation, EnemyController controller)
        {
            if (activation.PatternId != BossPatternIds.Charging
                && activation.PatternId != BossPatternIds.JumpShockwave)
            {
                return false;
            }

            if (!controller.IsPlayerInCrowdControl())
            {
                return false;
            }

            float roll = UnityEngine.Random.value;
            return roll > Mathf.Clamp01(m_globalRules.RuleCWeightMultiplier);
        }

        private void EnsureActivationEntriesFromDefaults()
        {
            if (m_activationEntries == null || m_activationEntries.Length == 0)
            {
                return;
            }

            BossPatternActivationData[] defaults = BossPatternDefaults.CreateGongsanActivationTable();
            for (int i = 0; i < m_activationEntries.Length; i++)
            {
                BossPatternActivationData entry = m_activationEntries[i];
                for (int j = 0; j < defaults.Length; j++)
                {
                    if (defaults[j].PatternId != entry.PatternId)
                    {
                        continue;
                    }

                    BossPatternDefaults.MergeActivationEntryFromDefaults(ref entry, defaults[j]);
                    m_activationEntries[i] = entry;
                    break;
                }
            }
        }

        private static bool SatisfiesPlayerAboveOrMinDistance(
            EnemyController controller,
            BossPatternActivationData activation,
            float distance)
        {
            float tolerance = Mathf.Max(0f, activation.FloorHeightTolerance);
            if (!controller.IsSameFloorAsTarget(tolerance) && controller.IsPlayerAboveBoss(tolerance))
            {
                return true;
            }

            float minDistance = activation.MinDistance >= 0f ? activation.MinDistance : 10f;
            if (controller.IsSameFloorAsTarget(tolerance)
                && distance >= minDistance
                && BossPlayerMobilitySignals.HasRecentGroundMobility())
            {
                return true;
            }

            return false;
        }

        private int GetEffectiveTieBreakOrder(EnemyController controller, BossPatternActivationData activation)
        {
            if (activation.PatternId == 0)
            {
                return int.MaxValue;
            }

            int tieBreak = activation.TieBreakOrder;
            if (!controller.IsPlayerInCrowdControl())
            {
                return tieBreak;
            }

            if (activation.PatternId != BossPatternIds.Summon
                && activation.PatternId != BossPatternIds.MeleeAttack)
            {
                return tieBreak;
            }

            int boost = Mathf.Max(0, m_globalRules.RuleCBoostTieBreakOffset);
            return tieBreak - boost;
        }

        private bool IsPhaseAllowed(BossPatternActivationData activation)
        {
            int bit = m_currentPhaseIndex == 0 ? k_phase0Bit : k_phase1Bit;
            return (activation.AllowedPhaseMask & bit) != 0;
        }

        private bool IsCooldownReady(int patternId, float cooldownSeconds)
        {
            if (cooldownSeconds <= 0f)
            {
                return true;
            }

            if (!m_cooldownEndByPatternId.TryGetValue(patternId, out float endTime))
            {
                return true;
            }

            return GameplayTime.GetTime(k_gameplayTimeDomain) >= endTime;
        }

        private bool IsMoveGroupCooldownReady()
        {
            return GameplayTime.GetTime(k_gameplayTimeDomain) >= m_moveGroupCooldownEndTime;
        }

        private bool AreAllMovePatternsOnCooldown()
        {
            if (m_activationEntries == null)
            {
                return true;
            }

            for (int i = 0; i < m_activationEntries.Length; i++)
            {
                BossPatternActivationData activation = m_activationEntries[i];
                if (!activation.IsMoveGroup)
                {
                    continue;
                }

                if (!TryGetPattern(activation.PatternId, out _))
                {
                    continue;
                }

                if (IsCooldownReady(activation.PatternId, activation.CooldownSeconds))
                {
                    return false;
                }
            }

            return true;
        }

        private bool TryGetPattern(int patternId, out BossPatternBase pattern)
        {
            return m_patternById.TryGetValue(patternId, out pattern);
        }

        private bool TryGetActivation(int patternId, out BossPatternActivationData activation)
        {
            if (m_activationEntries == null)
            {
                activation = default;
                return false;
            }

            for (int i = 0; i < m_activationEntries.Length; i++)
            {
                if (m_activationEntries[i].PatternId == patternId)
                {
                    activation = m_activationEntries[i];
                    return true;
                }
            }

            activation = default;
            return false;
        }

        private void RebuildPatternLookup()
        {
            m_patternById.Clear();
            if (m_patterns == null || m_patterns.Length == 0)
            {
                m_patterns = GetComponentsInChildren<BossPatternBase>(true);
            }

            RegisterPatterns(m_patterns);

            BossPatternBase[] childPatterns = GetComponentsInChildren<BossPatternBase>(true);
            if (childPatterns == null)
            {
                return;
            }

            for (int i = 0; i < childPatterns.Length; i++)
            {
                BossPatternBase pattern = childPatterns[i];
                if (pattern == null || m_patternById.ContainsKey(pattern.PatternId))
                {
                    continue;
                }

                m_patternById[pattern.PatternId] = pattern;
            }
        }

        private void RegisterPatterns(BossPatternBase[] patterns)
        {
            if (patterns == null)
            {
                return;
            }

            for (int i = 0; i < patterns.Length; i++)
            {
                BossPatternBase pattern = patterns[i];
                if (pattern == null)
                {
                    continue;
                }

                m_patternById[pattern.PatternId] = pattern;
            }
        }

        private void LogRegisteredPatternsOnAwake()
        {
            if (!m_logPatternEvents)
            {
                return;
            }

            if (m_patternById.Count == 0)
            {
                KuLogger.LogWarning($"[BossPattern] {name}: No BossPatternBase registered. Assign m_patterns or add child pattern components.");
                return;
            }

            string ids = string.Empty;
            foreach (KeyValuePair<int, BossPatternBase> entry in m_patternById)
            {
                if (ids.Length > 0)
                {
                    ids += ", ";
                }

                ids += FormatPatternId(entry.Key);
            }

            KuLogger.Log($"[BossPattern] {name}: Registered patterns [{ids}]");
        }

        private void LogPatternBegin(
            EnemyController controller,
            BossPatternActivationData activation,
            BossPatternBase pattern)
        {
            if (!m_logPatternEvents)
            {
                return;
            }

            float distance = controller.GetHorizontalDistanceToTarget();
            float heightDelta = 0f;
            if (controller.HasTarget())
            {
                heightDelta = controller.GetTarget().position.y - controller.transform.position.y;
            }

            BossPatternTimingData timing = pattern.Timing;
            KuLogger.Log(
                $"[BossPattern] BEGIN {FormatPatternId(activation.PatternId)} ({pattern.PatternKind}) | " +
                $"fsmGate={m_lastSelectedFsmGateTier} tier={activation.PriorityTier} order={activation.TieBreakOrder} | " +
                $"phase={m_currentPhaseIndex} dist={distance:F1}m dy={heightDelta:F1}m | " +
                $"windup={timing.WindupSeconds:F2}s active={timing.ActiveSeconds:F2}s recovery={timing.RecoverySeconds:F2}s");
        }

        private void LogPatternPhase(BossPatternPhase phase, float durationSeconds)
        {
            if (!m_logPatternEvents || m_activePattern == null)
            {
                return;
            }

            if (phase == BossPatternPhase.None)
            {
                return;
            }

            KuLogger.Log(
                $"[BossPattern] {FormatPatternId(m_activePattern.PatternId)} -> {phase} ({durationSeconds:F2}s)");
        }

        private void LogPatternStrike(int patternId, bool hitSuccess)
        {
            if (!m_logPatternEvents)
            {
                return;
            }

            KuLogger.Log($"[BossPattern] STRIKE {FormatPatternId(patternId)} | hit={hitSuccess}");
        }

        private void LogPatternEvent(string message)
        {
            if (!m_logPatternEvents)
            {
                return;
            }

            KuLogger.Log($"[BossPattern] {message}");
        }

        private void LogSelectionMissThrottled(EnemyController controller)
        {
            if (!m_logPatternEvents || !controller.HasTarget())
            {
                return;
            }

            float now = GameplayTime.GetTime(k_gameplayTimeDomain);
            float interval = Mathf.Max(0.5f, m_selectionMissLogIntervalSeconds);
            if (now - m_lastSelectionMissLogTime < interval)
            {
                return;
            }

            m_lastSelectionMissLogTime = now;

            float distance = controller.GetHorizontalDistanceToTarget();
            float heightDelta = controller.GetTarget().position.y - controller.transform.position.y;
            bool sameFloor = controller.IsSameFloorAsTarget(0.5f);
            bool moveGroupReady = IsMoveGroupCooldownReady();
            bool allMoveOnCooldown = AreAllMovePatternsOnCooldown();

            KuLogger.Log(
                $"[BossPattern] No pattern selected | phase={m_currentPhaseIndex} dist={distance:F1}m dy={heightDelta:F1}m " +
                $"sameFloor={sameFloor} moveGroupReady={moveGroupReady} allMoveOnCd={allMoveOnCooldown} | " +
                $"fsmGates={DescribeFsmTierGateStatus(controller)} | " +
                $"nearestBlock={DescribeNearestBlockReason(controller)}");
        }

        private string DescribeFsmTierGateStatus(EnemyController controller)
        {
            if (m_sortedFsmTierGates.Length == 0)
            {
                return "none";
            }

            string status = string.Empty;
            for (int i = 0; i < m_sortedFsmTierGates.Length; i++)
            {
                BossFsmTierGateData gate = m_sortedFsmTierGates[i];
                bool isOpen = IsFsmTierGateOpen(controller, gate);
                if (status.Length > 0)
                {
                    status += ", ";
                }

                status += $"t{gate.Tier}={(isOpen ? "open" : "closed")}";
            }

            return status;
        }

        private string DescribeNearestBlockReason(EnemyController controller)
        {
            if (m_activationEntries == null || m_activationEntries.Length == 0)
            {
                return "no activation table";
            }

            int bestOrder = int.MaxValue;
            string bestReason = "unknown";
            for (int i = 0; i < m_activationEntries.Length; i++)
            {
                BossPatternActivationData activation = m_activationEntries[i];
                if (!TryGetPattern(activation.PatternId, out BossPatternBase _))
                {
                    continue;
                }

                if (activation.TieBreakOrder >= bestOrder)
                {
                    continue;
                }

                if (!TryGetActivationBlockReason(controller, activation, out string reason))
                {
                    continue;
                }

                bestOrder = activation.TieBreakOrder;
                bestReason = $"{FormatPatternId(activation.PatternId)}:{reason}";
            }

            return bestReason;
        }

        private bool TryGetActivationBlockReason(
            EnemyController controller,
            BossPatternActivationData activation,
            out string reason)
        {
            if (!IsPhaseAllowed(activation))
            {
                reason = "phase";
                return true;
            }

            if (!IsCooldownReady(activation.PatternId, activation.CooldownSeconds))
            {
                reason = "cooldown";
                return true;
            }

            if (activation.IsMoveGroup && !IsMoveGroupCooldownReady())
            {
                reason = "moveGroupCd";
                return true;
            }

            if (activation.PatternId == BossPatternIds.CloneFinale)
            {
                reason = "finaleOnly";
                return true;
            }

            if (activation.PatternId == BossPatternIds.Evade && !BossPlayerThreatSignals.HasRecentThreat())
            {
                reason = "noThreatInput";
                return true;
            }

            if (activation.RequireNoSummonedAdds && controller.HasBossSummonedAddsAlive())
            {
                reason = "addsAlive";
                return true;
            }

            if (!controller.HasTarget())
            {
                reason = "noTarget";
                return true;
            }

            float distance = controller.GetHorizontalDistanceToTarget();
            if (activation.RequirePlayerAboveOrMinDistance)
            {
                if (!SatisfiesPlayerAboveOrMinDistance(controller, activation, distance))
                {
                    reason = "needAboveOrKite";
                    return true;
                }
            }
            else if (activation.MinDistance >= 0f && distance < activation.MinDistance)
            {
                reason = $"dist<{activation.MinDistance:F1}";
                return true;
            }

            if (activation.MaxDistance >= 0f && distance > activation.MaxDistance)
            {
                reason = $"dist>{activation.MaxDistance:F1}";
                return true;
            }

            if (activation.RequirePlayerAbove)
            {
                if (controller.IsSameFloorAsTarget(activation.FloorHeightTolerance))
                {
                    reason = "sameFloor";
                    return true;
                }

                if (!controller.IsPlayerAboveBoss(activation.FloorHeightTolerance))
                {
                    reason = "needAbove";
                    return true;
                }
            }

            if (activation.RequirePlayerBelow)
            {
                if (controller.IsSameFloorAsTarget(activation.FloorHeightTolerance))
                {
                    reason = "sameFloor";
                    return true;
                }

                if (!controller.IsPlayerBelowBoss(activation.FloorHeightTolerance))
                {
                    reason = "needBelow";
                    return true;
                }
            }

            if (activation.RequireSameFloor && !controller.IsSameFloorAsTarget(activation.FloorHeightTolerance))
            {
                reason = "needSameFloor";
                return true;
            }

            if (activation.RequireAllMovePatternsOnCooldown && !AreAllMovePatternsOnCooldown())
            {
                reason = "moveNotAllOnCd";
                return true;
            }

            if (ShouldDeferForRuleC(activation, controller))
            {
                reason = "ruleC";
                return true;
            }

            if (controller.Runtime.IsAttackInProgress && activation.PatternId == BossPatternIds.Evade)
            {
                reason = "attackInProgress";
                return true;
            }

            reason = string.Empty;
            return false;
        }

        public string GetActivePatternLabelForLog()
        {
            if (m_activePattern == null)
            {
                return "none";
            }

            return FormatPatternId(m_activePattern.PatternId);
        }

        private static string FormatPatternId(int patternId)
        {
            if (patternId < 1000)
            {
                return patternId.ToString("D4");
            }

            return patternId.ToString();
        }
    }
}
