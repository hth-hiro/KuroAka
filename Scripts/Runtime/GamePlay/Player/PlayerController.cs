using System;
using UnityEngine;

// Player controller:
// - consumes input
// - updates locomotion/traversal/combat/special state machines
namespace KuroAka
{
    [RequireComponent(typeof(FPSPlayerMovement))]
    [RequireComponent(typeof(FPSPlayerCombat))]
    [RequireComponent(typeof(UltimateGaugeController))]
    [RequireComponent(typeof(PlayerStealthVisibility))]
    [RequireComponent(typeof(FullscreenSmokeController))]
    [RequireComponent(typeof(DokkaebiUltimateController))]
    [RequireComponent(typeof(PlayerCharmController))]
    public class PlayerController : MonoBehaviour, IPlayerTransitionBroker
    {
        private static PlayerController s_instance;

        [SerializeField] private FPSPlayerMovement m_movement;
        [SerializeField] private FPSPlayerCombat m_combat;
        [SerializeField] private Animator m_animator;
        [SerializeField] private float m_moveDeadzone = 0.1f;
        [SerializeField] private PlayerInputReader m_playerInputReader;
        [SerializeField] private UltimateGaugeController m_ultimateGauge;
        [SerializeField] private PlayerStealthVisibility m_stealthVisibility;
        [SerializeField] private FullscreenSmokeController m_fullscreenSmokeController;
        [SerializeField] private DokkaebiUltimateController m_dokkaebiUltimateController;
        [SerializeField] private PlayerCharmController m_charmController;
        [SerializeField] private Transform m_projectileAimTarget;

        private FPSCamera m_fpsCamera;
        private StateMachine<PlayerContext> m_locomotionSM;
        private StateMachine<PlayerContext> m_traversalSM;
        private StateMachine<PlayerContext> m_combatSM;
        private StateMachine<PlayerContext> m_specialSM;
        private PlayerContext m_ctx;
        private bool m_isDead;
        private float m_rangedAttackBufferUntil;
        private float m_meleeAttackBufferUntil;
        private float m_ropeBufferUntil;
        private float m_executionBufferUntil;
        private float m_ultimateBufferUntil;
        private float m_reloadBufferUntil;
        private float m_autoReloadAt;
        private TraversalStateId? m_requestedTraversalState;
        private CombatStateId? m_requestedCombatState;
        private LocomotionStateId? m_requestedLocomotionState;
        private SpecialStateId? m_requestedSpecialState;
        private bool m_requestedTraversalExit;
        private bool m_requestedSpecialExit;

        public static PlayerController Instance => s_instance;
        public Transform ProjectileAimTarget => m_projectileAimTarget != null ? m_projectileAimTarget : transform;
        public Camera AimCamera => m_ctx != null && m_ctx.AimCamera != null ? m_ctx.AimCamera : Camera.main;

        public event Action OnDied;

        private static class AnimParams
        {
            public static readonly int s_state = Animator.StringToHash("State");
            public static readonly int s_speed = Animator.StringToHash("Speed");
            public static readonly int s_isGrounded = Animator.StringToHash("IsGrounded");
            public static readonly int s_isClimbing = Animator.StringToHash("IsClimbing");
            public static readonly int s_isVaulting = Animator.StringToHash("IsVaulting");
            public static readonly int s_jump = Animator.StringToHash("Jump");
            public static readonly int s_dead = Animator.StringToHash("Dead");
        }

        private void Awake()
        {
            m_movement = GetComponent<FPSPlayerMovement>();
            m_combat = GetComponent<FPSPlayerCombat>();
            m_ultimateGauge = GetComponent<UltimateGaugeController>();
            m_stealthVisibility = GetComponent<PlayerStealthVisibility>();
            m_fullscreenSmokeController = GetComponent<FullscreenSmokeController>();
            m_dokkaebiUltimateController = GetComponent<DokkaebiUltimateController>();
            m_charmController = GetComponent<PlayerCharmController>();
            m_fpsCamera = GetComponentInChildren<FPSCamera>(true);

            m_ctx = new PlayerContext(
                m_movement,
                m_combat,
                m_charmController,
                m_animator,
                m_ultimateGauge,
                m_fullscreenSmokeController,
                m_stealthVisibility,
                m_dokkaebiUltimateController);
            m_ctx.TransitionBroker = this;
            m_locomotionSM = new StateMachine<PlayerContext>(m_ctx);
            m_traversalSM = new StateMachine<PlayerContext>(m_ctx);
            m_combatSM = new StateMachine<PlayerContext>(m_ctx);
            m_specialSM = new StateMachine<PlayerContext>(m_ctx);

            RegisterStates();

            m_locomotionSM.Start(LocomotionStateId.Idle);
            m_traversalSM.Start(TraversalStateId.None);
            m_combatSM.Start(CombatStateId.None);
            m_specialSM.Start(SpecialStateId.None);

            s_instance = this;
        }

        private void OnDestroy()
        {
            if (s_instance == this)
            {
                s_instance = null;
            }
        }

        private void Update()
        {
            if (m_isDead)
            {
                return;
            }

            m_ctx.DidSuccessfulAttackThisFrame = false;
            ApplyInputFromReader();
            ProcessCharmInput();
            ApplyBufferedIntents();
            ResolveBrokerRequests();

            m_ctx.Movement.BeginFrame();
            m_locomotionSM.Update();
            m_traversalSM.Update();
            m_combatSM.Update();
            ScheduleAutoReloadIfNeeded();
            m_specialSM.Update();
            ResolveBrokerRequests();

            // During vault, movement is driven by Animator root motion (OnAnimatorMove).
            // Applying regular movement here together would stack displacement unexpectedly.
            if (!m_traversalSM.IsIn(TraversalStateId.Vault)
                && !m_ctx.RopeConsumesMovement
                && !m_ctx.ExecutionConsumesMovement
                && !m_ctx.BossFinaleConsumesMovement)
            {
                m_ctx.Movement.ApplyMovement();
            }

            UpdateAnimator();
            m_playerInputReader.ConsumeOneFrameInputs();
        }

        public void HandleAnimatorMove(Animator sourceAnimator)
        {
            if (!m_traversalSM.IsIn(TraversalStateId.Vault))
            {
                return;
            }

            m_ctx.Movement.ApplyRootMotionDelta(sourceAnimator.deltaPosition);
        }

        // Called by outside systems when HP reaches 0.
        public void OnDead()
        {
            if (m_isDead)
            {
                return;
            }

            m_isDead = true;
            m_ultimateGauge.SetUltimateActive(false);
            m_stealthVisibility.SetStealthed(false);
            m_fullscreenSmokeController.ResetSmokeImmediately();
            KuLogger.Log("[Player] Dead");
            m_ctx.Animator.SetInteger(AnimParams.s_state, (int)AnimatorStateId.Dead);
            m_ctx.Animator.SetTrigger(AnimParams.s_dead);
            OnDied?.Invoke();
            enabled = false;
        }

        private void ApplyInputFromReader()
        {
            Vector2 v = m_playerInputReader.MoveInput;

            if (m_ctx.BossFinaleConsumesMovement)
            {
                v = Vector2.zero;
            }

            // Ignore tiny stick jitter/noise around zero input.
            if (v.sqrMagnitude <= m_moveDeadzone * m_moveDeadzone)
            {
                v = Vector2.zero;
            }

            m_ctx.MoveInput = v;
            m_ctx.Movement.SetMoveInput(v);
            m_ctx.JumpHeld = m_playerInputReader.JumpHeld;
            m_ctx.JumpPressed = m_playerInputReader.JumpPressed;
            m_ctx.RangedAttackPressed = m_playerInputReader.RangedAttackPressed;
            m_ctx.MeleeAttackPressed = m_playerInputReader.MeleeAttackPressed;
            m_ctx.ExecutionPressed = m_playerInputReader.ExecutionPressed;
            m_ctx.UltimatePressed = m_playerInputReader.UltimatePressed;
            m_ctx.ReloadPressed = m_playerInputReader.ReloadPressed;
            m_ctx.RopePressed = m_playerInputReader.RopePressed;
            m_ctx.ForwardHeld = v.y > 0f;
            m_ctx.YondooHeld = m_playerInputReader.UltHoldHeld;
            m_ctx.AimCamera = Camera.main;

            if (m_ctx.Movement.IsGrounded)
            {
                m_ctx.WallClimbLockedUntilGrounded = false;
                m_ctx.RopeJumpLockedUntilGrounded = false;
            }

            if (m_traversalSM.IsIn(TraversalStateId.Vault))
            {
                return;
            }

            if (m_playerInputReader.ExecutionPressed
                && m_ctx.Movement.IsExecutionReady
                && !IsTraversalActive)
            {
                m_executionBufferUntil = Time.time + 0.15f;
                BossPlayerThreatSignals.NotifyThreat();
            }

            if (m_playerInputReader.UltimatePressed)
            {
                m_ultimateBufferUntil = Time.time + 0.15f;
            }

            if (m_ctx.RopePressed && !IsSpecialBlockingOtherStates())
            {
                m_ropeBufferUntil = Time.time + 0.12f;
            }

            if (m_ctx.RangedAttackPressed)
            {
                m_rangedAttackBufferUntil = Time.time + 0.12f;
            }

            if (m_ctx.MeleeAttackPressed)
            {
                m_meleeAttackBufferUntil = Time.time + 0.12f;
            }

            if (m_ctx.ReloadPressed)
            {
                m_reloadBufferUntil = Time.time + 0.12f;
            }
        }

        private void RegisterStates()
        {
            // State registrations.
            // Idle/Walk are simple enough to keep as InlineState handlers.
            m_locomotionSM.Register(LocomotionStateId.Idle, new InlineState<PlayerContext>(
                onEnter: OnIdleEnter,
                onUpdate: OnIdleUpdate,
                onExit: OnIdleExit,
                canTransition: _ => true));

            m_locomotionSM.Register(LocomotionStateId.Walk, new InlineState<PlayerContext>(
                onEnter: OnWalkEnter,
                onUpdate: OnWalkUpdate,
                onExit: OnWalkExit,
                canTransition: _ => true));

            // Jump/Climb are logic-heavy states.
            m_locomotionSM.Register(LocomotionStateId.Jump, new JumpState());

            m_traversalSM.Register(TraversalStateId.None, new InlineState<PlayerContext>());
            m_traversalSM.Register(TraversalStateId.Climb, new ClimbState());
            m_traversalSM.Register(TraversalStateId.Vault, new VaultState());
            m_traversalSM.Register(TraversalStateId.Rope, new RopeState());

            m_combatSM.Register(CombatStateId.None, new InlineState<PlayerContext>());
            m_combatSM.Register(CombatStateId.Execution, new ExecutionState());
            m_combatSM.Register(CombatStateId.MeleeAttack, new MeleeAttackState());
            m_combatSM.Register(CombatStateId.RangedAttack, new RangedAttackState());
            m_combatSM.Register(CombatStateId.Reload, new ReloadState());
            m_combatSM.Register(CombatStateId.HitReact, new HitReactState());

            m_specialSM.Register(SpecialStateId.None, new InlineState<PlayerContext>());
            m_specialSM.Register(SpecialStateId.DokkaebiUltimate, new DokkaebiUltimateState());
        }

        private void OnIdleEnter(PlayerContext ctx)
        {
            KuLogger.Log("[Player] Enter Idle");
            ctx.Animator.ResetTrigger(AnimParams.s_jump);
        }

        // InlineState callbacks.
        private void OnIdleUpdate(PlayerContext ctx)
        {
            if (ctx.MoveInput.sqrMagnitude > m_moveDeadzone * m_moveDeadzone
                && !ctx.RopeConsumesMovement)
            {
                RequestLocomotion(LocomotionStateId.Walk);
            }

            if (ctx.JumpPressed && ctx.Movement.CanGroundJump && !ctx.RopeJumpLockedUntilGrounded)
            {
                if (!TryRequestWallClimbFromGroundJump(ctx))
                {
                    RequestLocomotion(LocomotionStateId.Jump);
                }
            }

            ctx.TransitionBroker.TryRequestWallClimbFromAir(ctx);
        }

        private void OnIdleExit(PlayerContext ctx)
        {
            KuLogger.Log("[Player] Exit Idle");
        }

        private void OnWalkEnter(PlayerContext ctx)
        {
            KuLogger.Log("[Player] Enter Walk");
        }

        private void OnWalkUpdate(PlayerContext ctx)
        {
            if (ctx.RopeConsumesMovement)
            {
                RequestLocomotion(LocomotionStateId.Idle);
            }
            else
            {
                ctx.Movement.RequestWalkMove();
            }

            if (ctx.MoveInput.sqrMagnitude <= m_moveDeadzone * m_moveDeadzone)
            {
                RequestLocomotion(LocomotionStateId.Idle);
            }

            if (ctx.JumpPressed && ctx.Movement.CanGroundJump && !ctx.RopeJumpLockedUntilGrounded)
            {
                if (!TryRequestWallClimbFromGroundJump(ctx))
                {
                    RequestLocomotion(LocomotionStateId.Jump);
                }
            }

            ctx.TransitionBroker.TryRequestWallClimbFromAir(ctx);
        }

        private void OnWalkExit(PlayerContext ctx)
        {
            KuLogger.Log("[Player] Exit Walk");
        }

        private void UpdateAnimator()
        {
            m_ctx.Animator.SetInteger(AnimParams.s_state, ResolveAnimatorState());

            Vector2 move = m_ctx.MoveInput;
            m_ctx.Animator.SetFloat(AnimParams.s_speed, Mathf.Clamp01(move.magnitude));

            m_ctx.Animator.SetBool(AnimParams.s_isGrounded, m_ctx.Movement.IsGrounded);
            m_ctx.Animator.SetBool(AnimParams.s_isClimbing, m_traversalSM.IsIn(TraversalStateId.Climb));
            m_ctx.Animator.SetBool(AnimParams.s_isVaulting, m_traversalSM.IsIn(TraversalStateId.Vault));
        }

        private int ResolveAnimatorState()
        {
            if (m_combatSM.IsIn(CombatStateId.Execution))
            {
                return (int)AnimatorStateId.Execution;
            }

            if (m_traversalSM.IsIn(TraversalStateId.Rope))
            {
                return (int)AnimatorStateId.Rope;
            }

            if (m_traversalSM.IsIn(TraversalStateId.Vault))
            {
                return (int)AnimatorStateId.Vault;
            }

            if (m_traversalSM.IsIn(TraversalStateId.Climb))
            {
                return (int)AnimatorStateId.Climb;
            }

            if (m_combatSM.IsIn(CombatStateId.RangedAttack))
            {
                return (int)AnimatorStateId.RangedAttack;
            }

            if (m_combatSM.IsIn(CombatStateId.Reload))
            {
                return (int)AnimatorStateId.Reload;
            }

            if (m_combatSM.IsIn(CombatStateId.MeleeAttack))
            {
                return (int)AnimatorStateId.MeleeAttack;
            }

            if (m_combatSM.IsIn(CombatStateId.HitReact))
            {
                return (int)AnimatorStateId.HitReact;
            }

            if (m_locomotionSM.IsIn(LocomotionStateId.Jump))
            {
                return (int)AnimatorStateId.Jump;
            }

            if (m_locomotionSM.IsIn(LocomotionStateId.Walk))
            {
                return (int)AnimatorStateId.Walk;
            }

            return (int)AnimatorStateId.Idle;
        }

        private void ApplyBufferedIntents()
        {
            bool canUseCombatWhileCurrentSpecial = !IsSpecialBlockingOtherStates();

            bool requestedUltimateThisFrame = false;
            if (m_ultimateBufferUntil > 0f
                && Time.time <= m_ultimateBufferUntil
                && !IsSpecialActive
                && !IsTraversalActive
                && m_ultimateGauge.IsFull)
            {
                RequestSpecial(SpecialStateId.DokkaebiUltimate);
                requestedUltimateThisFrame = true;
            }
            else if (m_ultimateBufferUntil > 0f && Time.time > m_ultimateBufferUntil)
            {
                m_ultimateBufferUntil = 0f;
            }

            if (!requestedUltimateThisFrame
                && m_executionBufferUntil > 0f
                && Time.time <= m_executionBufferUntil
                && !IsTraversalActive
                && canUseCombatWhileCurrentSpecial)
            {
                RequestCombat(CombatStateId.Execution);
            }
            else if (m_executionBufferUntil > 0f && Time.time > m_executionBufferUntil)
            {
                m_executionBufferUntil = 0f;
            }

            if (m_ropeBufferUntil > 0f
                && Time.time <= m_ropeBufferUntil
                && !IsSpecialBlockingOtherStates())
            {
                RequestTraversal(TraversalStateId.Rope);
            }
            else if (m_ropeBufferUntil > 0f && Time.time > m_ropeBufferUntil)
            {
                m_ropeBufferUntil = 0f;
            }

            bool wantsMeleeThisFrame = m_meleeAttackBufferUntil > 0f
                && Time.time <= m_meleeAttackBufferUntil
                && !IsTraversalActive
                && canUseCombatWhileCurrentSpecial;

            if (wantsMeleeThisFrame)
            {
                RequestCombat(CombatStateId.MeleeAttack);
            }
            else if (m_meleeAttackBufferUntil > 0f && Time.time > m_meleeAttackBufferUntil)
            {
                m_meleeAttackBufferUntil = 0f;
            }

            if (!wantsMeleeThisFrame
                && m_rangedAttackBufferUntil > 0f
                && Time.time <= m_rangedAttackBufferUntil
                && !IsTraversalActive
                && canUseCombatWhileCurrentSpecial
                && m_ctx.Combat.CanFire())
            {
                RequestCombat(CombatStateId.RangedAttack);
            }
            else if (m_rangedAttackBufferUntil > 0f && Time.time > m_rangedAttackBufferUntil)
            {
                m_rangedAttackBufferUntil = 0f;
            }

            if (!wantsMeleeThisFrame
                && m_playerInputReader.RangedAttackHeld
                && !IsTraversalActive
                && canUseCombatWhileCurrentSpecial
                && m_ctx.Combat.CanFire())
            {
                RequestCombat(CombatStateId.RangedAttack);
            }

            if (!wantsMeleeThisFrame
                && m_reloadBufferUntil > 0f
                && Time.time <= m_reloadBufferUntil
                && !IsTraversalActive
                && canUseCombatWhileCurrentSpecial
                && m_ctx.Combat.CanStartReload())
            {
                RequestCombat(CombatStateId.Reload);
            }
            else if (m_reloadBufferUntil > 0f && Time.time > m_reloadBufferUntil)
            {
                m_reloadBufferUntil = 0f;
            }

            if (m_autoReloadAt > 0f && Time.time >= m_autoReloadAt)
            {
                if (!wantsMeleeThisFrame
                    && !IsTraversalActive
                    && canUseCombatWhileCurrentSpecial
                    && m_ctx.Combat.CanStartReload())
                {
                    RequestCombat(CombatStateId.Reload);
                    m_autoReloadAt = 0f;
                }
                else if (!m_ctx.Combat.CanStartReload())
                {
                    m_autoReloadAt = 0f;
                }
            }
        }

        private void ScheduleAutoReloadIfNeeded()
        {
            if (!m_ctx.DidSuccessfulAttackThisFrame)
            {
                return;
            }

            if (!m_combatSM.IsIn(CombatStateId.RangedAttack))
            {
                return;
            }

            if (!m_ctx.Combat.IsAmmoEmpty)
            {
                return;
            }

            if (!m_ctx.Combat.CanStartReload())
            {
                return;
            }

            m_autoReloadAt = Time.time + m_ctx.Combat.AutoReloadDelay;
        }

        private void ResolveBrokerRequests()
        {
            if (m_requestedSpecialExit)
            {
                m_specialSM.TransitionTo(SpecialStateId.None);
                m_requestedSpecialExit = false;
                RequestLocomotion(ResolveLocomotionState());
            }

            if (m_requestedTraversalExit)
            {
                m_traversalSM.TransitionTo(TraversalStateId.None);
                m_requestedTraversalExit = false;
                RequestLocomotion(ResolveLocomotionState());
            }

            if (m_requestedSpecialState.HasValue && !IsSpecialActive && !IsTraversalActive)
            {
                m_specialSM.TransitionTo(m_requestedSpecialState.Value);
                m_executionBufferUntil = 0f;
                m_ultimateBufferUntil = 0f;
            }

            if (m_requestedTraversalState.HasValue && !IsSpecialBlockingOtherStates())
            {
                if (m_requestedTraversalState.Value == TraversalStateId.Rope
                    && m_traversalSM.IsIn(TraversalStateId.Rope))
                {
                    m_ropeBufferUntil = 0f;
                }
                else
                {
                    m_traversalSM.TransitionTo(m_requestedTraversalState.Value);
                    m_ropeBufferUntil = 0f;
                }
            }

            if (m_requestedCombatState.HasValue
                && !IsTraversalActive
                && !IsSpecialBlockingOtherStates())
            {
                CombatStateId requestedCombatState = m_requestedCombatState.Value;
                m_combatSM.TransitionTo(requestedCombatState);
                if (requestedCombatState == CombatStateId.MeleeAttack)
                {
                    m_meleeAttackBufferUntil = 0f;
                }

                if (requestedCombatState == CombatStateId.Execution)
                {
                    m_executionBufferUntil = 0f;
                }

                if (requestedCombatState == CombatStateId.RangedAttack)
                {
                    m_rangedAttackBufferUntil = 0f;
                }

                if (requestedCombatState == CombatStateId.Reload)
                {
                    m_reloadBufferUntil = 0f;
                    m_autoReloadAt = 0f;
                }
            }

            bool ropeBlocksLocomotion =
                m_ctx.RopeConsumesMovement || m_ctx.RopeLocksLocomotionTransitions;

            bool canUseLocomotionWhileCurrentSpecial = !IsSpecialBlockingOtherStates();
            if (m_requestedLocomotionState.HasValue && canUseLocomotionWhileCurrentSpecial)
            {
                LocomotionStateId locomotionRequest = m_requestedLocomotionState.Value;
                bool allowWhileRopeLocked =
                    ropeBlocksLocomotion && locomotionRequest == LocomotionStateId.Idle;

                if (!ropeBlocksLocomotion || allowWhileRopeLocked)
                {
                    m_locomotionSM.TransitionTo(locomotionRequest);
                }
            }

            m_requestedSpecialState = null;
            m_requestedTraversalState = null;
            m_requestedCombatState = null;
            m_requestedLocomotionState = null;
        }

        private LocomotionStateId ResolveLocomotionState()
        {
            if (m_ctx.MoveInput.sqrMagnitude > m_moveDeadzone * m_moveDeadzone)
            {
                return LocomotionStateId.Walk;
            }

            return LocomotionStateId.Idle;
        }

        private bool TryRequestWallClimbFromGroundJump(PlayerContext ctx)
        {
            if (!ctx.JumpPressed || !ctx.Movement.CanGroundJump)
            {
                return false;
            }

            if (ctx.WallClimbLockedUntilGrounded)
            {
                return false;
            }

            if (ctx.RopeJumpLockedUntilGrounded)
            {
                return false;
            }

            if (!ctx.ForwardHeld || !ctx.JumpHeld)
            {
                return false;
            }

            if (!ctx.Movement.IsNearClimbableWall())
            {
                return false;
            }

            if (IsSpecialBlockingOtherStates() || IsTraversalActive || ctx.ExecutionConsumesMovement)
            {
                return false;
            }

            RequestTraversal(TraversalStateId.Climb);
            return true;
        }

        public void RequestLocomotion(LocomotionStateId stateId)
        {
            m_requestedLocomotionState = stateId;
        }

        public void RequestTraversal(TraversalStateId stateId)
        {
            m_requestedTraversalState = stateId;
        }

        public void RequestCombat(CombatStateId stateId)
        {
            m_requestedCombatState = stateId;
        }

        public void RequestBossHitReact(float durationSeconds)
        {
            if (m_ctx == null)
            {
                return;
            }

            float duration = Mathf.Max(0.01f, durationSeconds);
            m_ctx.HitReactEndTime = Time.time + duration;
            RequestCombat(CombatStateId.HitReact);
        }

        public bool IsInBossHitReact()
        {
            if (m_ctx == null)
            {
                return false;
            }

            return m_combatSM.IsIn(CombatStateId.HitReact) && Time.time < m_ctx.HitReactEndTime;
        }

        public void EnterBossFinaleConstraint(Vector3 position, Quaternion bodyRotation, float cameraPitchDegrees)
        {
            if (m_ctx == null)
            {
                return;
            }

            CharacterController characterController = m_movement.Controller;
            if (characterController != null)
            {
                characterController.enabled = false;
            }

            transform.SetPositionAndRotation(position, bodyRotation);
            if (characterController != null)
            {
                characterController.enabled = true;
            }

            Physics.SyncTransforms();
            m_ctx.BossFinaleConsumesMovement = true;
            if (m_fpsCamera != null)
            {
                m_fpsCamera.SetLookLocked(true);
                m_fpsCamera.ApplyPitchDegrees(cameraPitchDegrees);
            }
        }

        public void ReleaseBossFinaleConstraint()
        {
            if (m_ctx == null)
            {
                return;
            }

            m_ctx.BossFinaleConsumesMovement = false;
            if (m_fpsCamera != null)
            {
                m_fpsCamera.SetLookLocked(false);
            }
        }

        public void RequestSpecial(SpecialStateId stateId)
        {
            m_requestedSpecialState = stateId;
        }

        public void RequestTraversalExit()
        {
            m_requestedTraversalExit = true;
        }

        public void RequestSpecialExit()
        {
            m_requestedSpecialExit = true;
        }

        public void ClearExecutionInputBuffer()
        {
            m_executionBufferUntil = 0f;
        }

        public bool TryRequestWallClimbFromAir(PlayerContext ctx)
        {
            if (ctx.Movement.IsGrounded)
            {
                return false;
            }

            if (ctx.WallClimbLockedUntilGrounded)
            {
                return false;
            }

            if (ctx.RopeJumpLockedUntilGrounded)
            {
                return false;
            }

            if (!ctx.JumpHeld || !ctx.ForwardHeld)
            {
                return false;
            }

            if (!ctx.Movement.IsNearClimbableWall())
            {
                return false;
            }

            if (IsSpecialBlockingOtherStates() || IsTraversalActive || ctx.ExecutionConsumesMovement)
            {
                return false;
            }

            RequestTraversal(TraversalStateId.Climb);
            return true;
        }

        public bool IsTraversalActive => m_traversalSM.CurrentId != (int)TraversalStateId.None;
        public bool IsSpecialActive => m_specialSM.CurrentId != (int)SpecialStateId.None;

        private void ProcessCharmInput()
        {
            if (m_isDead || m_charmController == null || m_charmController.IsSharedUseLocked)
            {
                return;
            }

            int slotIndex = ResolveCharmSlotInput();
            if (slotIndex < 0)
            {
                return;
            }

            m_charmController.TryUse(slotIndex, out _);
        }

        private int ResolveCharmSlotInput()
        {
            int pressedCount = 0;
            int slotIndex = -1;

            if (m_playerInputReader.Slot1Pressed)
            {
                pressedCount++;
                slotIndex = 0;
            }

            if (m_playerInputReader.Slot2Pressed)
            {
                pressedCount++;
                slotIndex = 1;
            }

            if (m_playerInputReader.Slot3Pressed)
            {
                pressedCount++;
                slotIndex = 2;
            }

            if (pressedCount != 1)
            {
                return -1;
            }

            return slotIndex;
        }

        private bool IsSpecialBlockingOtherStates()
        {
            if (!IsSpecialActive)
            {
                return false;
            }

            if (m_specialSM.IsIn(SpecialStateId.DokkaebiUltimate))
            {
                return false;
            }

            return true;
        }
    }
}

