using UnityEngine;

namespace KuroAka
{
    public class EnemyRuntimeState
    {
        public Transform Target;
        public Vector3 PatrolAnchor;
        public Vector3 PatrolDestination;
        public Vector3 MoveDirection;
        public float StateElapsed;
        public float LastAttackTime;
        public float LastDashTime;
        public float AttackDelayEndTime;
        public float ChaseStartedTime;
        public float MoveEndTime;
        public int PatrolSampleFailCount;
        public bool IsDamagedThisFrame;
        public bool IsAttackInProgress;
        public bool IsDeadHandled;
        public bool IsMeleeDashMovingPhase;
        public bool IsTeleportPhase;
        public bool IsStealthMovePhase;
        public bool IsBossMovePhase;
        public bool IsBossOffNavMeshMovePhase;
        public float BossGroggyEndTime;
        public bool IsBossFinaleUntargetable;
        public bool IsBossFinaleExecutionReady;
        public bool IsBossEnraged;
        public float BossFinaleAccumulatedShield;
        public BossPlayerHitReactionKind BossChargeHitReaction;
        public Vector3 BossChargeHitHalfExtents;
        public float BossChargeHitCenterHeight;
        public bool IsEliteChargeDashPhase;
        public float EliteChargeDashMaxDistance;
        public float EliteChargeDashSpeed;
        public float EliteChargeDashDamage;
        public float EliteChargeDashTraveled;
        public bool EliteChargeDashDamageApplied;
        public bool IsPostDashFalling;
        public float PostDashFallStartedTime;
        public float PostDashFallVerticalSpeed;
        public bool StoredNavMeshAgentUpdatePosition;
        public bool StoredNavMeshAgentUpdateRotation;
        public bool HasBroadcastCombatAlert;
        public int RangedMissStreak;
        public void ResetForSpawn(Vector3 anchor)
        {
            Target = null;
            PatrolAnchor = anchor;
            PatrolDestination = anchor;
            MoveDirection = Vector3.zero;
            StateElapsed = 0f;
            LastAttackTime = float.NegativeInfinity;
            LastDashTime = float.NegativeInfinity;
            AttackDelayEndTime = 0f;
            ChaseStartedTime = 0f;
            MoveEndTime = 0f;
            PatrolSampleFailCount = 0;
            IsDamagedThisFrame = false;
            IsAttackInProgress = false;
            IsDeadHandled = false;
            IsMeleeDashMovingPhase = false;
            IsTeleportPhase = false;
            IsStealthMovePhase = false;
            IsBossMovePhase = false;
            IsBossOffNavMeshMovePhase = false;
            BossGroggyEndTime = 0f;
            IsBossFinaleUntargetable = false;
            IsBossFinaleExecutionReady = false;
            IsBossEnraged = false;
            BossFinaleAccumulatedShield = 0f;
            BossChargeHitReaction = BossPlayerHitReactionKind.None;
            BossChargeHitHalfExtents = Vector3.zero;
            BossChargeHitCenterHeight = 0f;
            IsEliteChargeDashPhase = false;
            EliteChargeDashMaxDistance = 0f;
            EliteChargeDashSpeed = 0f;
            EliteChargeDashDamage = 0f;
            EliteChargeDashTraveled = 0f;
            EliteChargeDashDamageApplied = false;
            IsPostDashFalling = false;
            PostDashFallStartedTime = 0f;
            PostDashFallVerticalSpeed = 0f;
            StoredNavMeshAgentUpdatePosition = true;
            StoredNavMeshAgentUpdateRotation = true;
            HasBroadcastCombatAlert = false;
            RangedMissStreak = 0;
        }
    }
}
