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
        public float AttackDelayEndTime;
        public float ChaseStartedTime;
        public float MoveEndTime;
        public int PatrolSampleFailCount;
        public bool IsDamagedThisFrame;
        public bool IsAttackInProgress;
        public bool IsDeadHandled;
        public bool HasPendingDashDamage;
        public float PendingDashDamage;

        public void ResetForSpawn(Vector3 anchor)
        {
            Target = null;
            PatrolAnchor = anchor;
            PatrolDestination = anchor;
            MoveDirection = Vector3.zero;
            StateElapsed = 0f;
            LastAttackTime = float.NegativeInfinity;
            AttackDelayEndTime = 0f;
            ChaseStartedTime = 0f;
            MoveEndTime = 0f;
            PatrolSampleFailCount = 0;
            IsDamagedThisFrame = false;
            IsAttackInProgress = false;
            IsDeadHandled = false;
            HasPendingDashDamage = false;
            PendingDashDamage = 0f;
        }
    }
}
