using UnityEngine;

// 상태 ID
namespace KuroAka
{
    public enum LocomotionStateId
    {
        Idle,
        Walk,
        Jump,
    }

    public enum TraversalStateId
    {
        None,
        Climb,
        Vault,
        Rope,
    }

    public enum CombatStateId
    {
        None,
        Execution,
        MeleeAttack,
        RangedAttack,
        Reload,
        HitReact,
    }

    public enum SpecialStateId
    {
        None,
        SmokeUltimate,
    }

    public interface IPlayerTransitionBroker
    {
        void RequestLocomotion(LocomotionStateId stateId);
        void RequestTraversal(TraversalStateId stateId);
        void RequestCombat(CombatStateId stateId);
        void RequestSpecial(SpecialStateId stateId);
        void RequestTraversalExit();
        void RequestSpecialExit();
        void ClearExecutionInputBuffer();
        bool TryRequestWallClimbFromAir(PlayerContext ctx);
        bool IsTraversalActive { get; }
        bool IsSpecialActive { get; }
    }

    // Animator output state ID.
    public enum AnimatorStateId
    {
        Idle = 0,
        Walk = 1,
        Jump = 2,
        Climb = 3,
        Vault = 4,
        Rope = 5,
        Dead = 6,
        Execution = 7,
        RangedAttack = 8,
        Reload = 9,
        MeleeAttack = 10,
        HitReact = 11,
        SmokeUltimate = 12,
    }

    // Context

    // 플레이어가 가진 모든 컴포넌트 참조를 묶은 데이터 가방.
    // 상태 클래스들은 Context 를 통해서만 외부에 접근한다.
    public class PlayerContext
    {
        public FPSPlayerMovement Movement { get; }
        public FPSPlayerCombat Combat { get; }
        public Animator Animator { get; }
        public UltimateGaugeController UltimateGauge { get; }
        public FullscreenSmokeController FullscreenSmokeController { get; }
        public PlayerStealthVisibility StealthVisibility { get; }
        public IPlayerTransitionBroker TransitionBroker { get; set; }

        public Vector2 MoveInput { get; set; }
        public bool JumpHeld { get; set; }
        public bool JumpPressed { get; set; }
        public bool RangedAttackPressed { get; set; }
        public bool MeleeAttackPressed { get; set; }
        public bool ExecutionPressed { get; set; }
        public bool UltimatePressed { get; set; }
        public bool ReloadPressed { get; set; }
        public bool RopePressed { get; set; }
        public bool ForwardHeld { get; set; }
        public bool WallClimbLockedUntilGrounded { get; set; }
        public bool RopeJumpLockedUntilGrounded { get; set; }
        public bool RopeLocksLocomotionTransitions { get; set; }
        public bool RopeConsumesMovement { get; set; }
        public bool ExecutionConsumesMovement { get; set; }
        public bool SpecialStateInputLocked { get; set; }
        public bool DidSuccessfulAttackThisFrame { get; set; }
        public Camera AimCamera { get; set; }

        public PlayerContext(
            FPSPlayerMovement movement,
            FPSPlayerCombat combat,
            Animator animator,
            UltimateGaugeController ultimateGauge,
            FullscreenSmokeController fullscreenSmokeController,
            PlayerStealthVisibility stealthVisibility)
        {
            Movement = movement;
            Combat = combat;
            Animator = animator;
            UltimateGauge = ultimateGauge;
            FullscreenSmokeController = fullscreenSmokeController;
            StealthVisibility = stealthVisibility;
        }
    }
}