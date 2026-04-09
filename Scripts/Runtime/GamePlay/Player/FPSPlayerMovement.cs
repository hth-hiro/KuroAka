using UnityEngine;

namespace KuroAka
{
    [RequireComponent(typeof(CharacterController))]
    public class FPSPlayerMovement : MonoBehaviour
    {
        private const float k_jumpGroundingPreventionTime = 0.2f;
        private const float k_groundCheckDistanceInAir = 0.07f;

        private enum MotionRequest
        {
            None,
            Walk,
            Air,
            Climb,
        }

        [Header("Movement")]
        [SerializeField] private float m_moveSpeed = 5.0f;

        [Header("General")]
        [SerializeField] private float m_gravity = -9.81f;
        [SerializeField] private float m_groundStickForce = -2.0f;
        [SerializeField] private LayerMask m_groundCheckLayers = -1;
        [SerializeField] private float m_groundCheckDistance = 0.05f;
        [SerializeField] private float m_externalPlanarDamping = 10f;

        [Header("Jump")]
        [SerializeField] private JumpConfig m_jumpConfig = new JumpConfig
        {
            JumpHeight = 1.5f,
            CoyoteTime = 0.1f,
        };

        [Header("Wall Climb")]
        [SerializeField] private ClimbConfig m_climbConfig = new ClimbConfig
        {
            WallCheckDistance = 0.3f,
            WallMinFacingDot = 0.2f,
            ClimbUpSpeed = 4.5f,
            ClimbDuration = 0.9f,
            ClimbStickSpeed = 0.75f,
        };

        [Header("Vault Detection")]
        [SerializeField] private VaultConfig m_vaultConfig = new VaultConfig
        {
            RayHeightOffset = 0.5f,
            RayForwardOffset = 0.4f,
            RayDownDistance = 1.2f,
            LandEpsilon = 0.05f,
            ClipDuration = 1.1f,
        };

        [Header("Rope Skill")]
        [SerializeField] private RopeConfig m_ropeConfig = new RopeConfig
        {
            Cooldown = 10f,
            MinDistance = 2f,
            MaxDistance = 20f,
            FireSpeedMultiplier = 5f,
            MoveSpeedMultiplier = 2f,
            AimAssistRadius = 2.2f,
            AimPointSearchDepth = 20f,
            PlatformForwardDotMin = 0f,
            PlatformInset = 0.45f,
            PlatformLandingOffset = 0.1f,
            FloorLandingOffset = 0.08f,
            WallStandOffMargin = 0.08f,
            ArrivalEpsilon = 0.15f,
            CancelDistanceThreshold = 5f,
            CancelCarryFactor = 0.65f,
            CylinderThickness = 0.06f,
            PunchTrigger = "Rope",
            PunchStateName = "Rope",
            PunchHoldNormalizedTime = 0.22f,
        };

        [Header("Execution Skill")]
        [SerializeField] private ExecutionConfig m_executionConfig = new ExecutionConfig
        {
            Cooldown = 8f,
            DetectRadius = 1f,
            Damage = 150f,
            BehindLocalOffset = new Vector3(0f, 0f, -1f),
            MaxAimDistance = 30f,
            DashDistance = 10f,
            DashSpeedMultiplier = 3f,
        };

        private CharacterController m_characterController;
        private Vector3 m_inputDirection;
        private Vector3 m_velocity;
        private Vector3 m_groundNormal = Vector3.up;
        private float m_lastTimeJumped = float.NegativeInfinity;
        private float m_lastTimeGrounded = float.NegativeInfinity;
        private bool m_isGrounded;

        private MotionRequest m_motionRequest;
        private bool m_isClimbing;
        private float m_climbStartTime;
        private Vector3 m_lastWallNormal;
        private bool m_hitCeilingThisFrame;
        private Vector3 m_externalPlanarVelocity;

        private readonly RaycastHit[] m_wallHits = new RaycastHit[8];

        private float m_executionNextReadyTime;

        public bool IsGrounded => m_isGrounded;
        public bool CanGroundJump => IsGrounded || (Time.time - m_lastTimeGrounded) <= m_jumpConfig.CoyoteTime;
        public float VerticalVelocity => m_velocity.y;
        public bool IsClimbTimeOver => (Time.time - m_climbStartTime) >= m_climbConfig.ClimbDuration;
        public bool HitCeilingThisFrame => m_hitCeilingThisFrame;
        public float MoveSpeed => m_moveSpeed;
        public JumpConfig JumpConfig => m_jumpConfig;
        public ClimbConfig ClimbConfig => m_climbConfig;
        public VaultConfig VaultConfig => m_vaultConfig;
        public RopeConfig RopeConfig => m_ropeConfig;
        public ExecutionConfig ExecutionConfig => m_executionConfig;
        public CharacterController Controller => m_characterController;
        public Vector3 Velocity => m_velocity;

        public bool IsExecutionReady => Time.time >= m_executionNextReadyTime;

        private void Awake()
        {
            m_characterController = GetComponent<CharacterController>();
        }

        public void BeginFrame()
        {
            m_motionRequest = MotionRequest.None;
            m_hitCeilingThisFrame = false;
        }

        public void ApplyMovement()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            GroundCheck();

            if (m_motionRequest == MotionRequest.Climb && m_isClimbing)
            {
                Vector3 climbMove = transform.up * (m_climbConfig.ClimbUpSpeed * dt);

                if (m_lastWallNormal != Vector3.zero)
                {
                    // Keep slight contact with wall while moving mostly upward.
                    climbMove += -m_lastWallNormal * (m_climbConfig.ClimbStickSpeed * dt);
                }

                CollisionFlags flags = m_characterController.Move(climbMove);
                m_hitCeilingThisFrame = (flags & CollisionFlags.Above) != 0;
                return;
            }

            if (IsGrounded && m_velocity.y < 0f)
            {
                m_velocity.y = m_groundStickForce;
            }

            m_velocity.y += m_gravity * dt;

            Vector3 horizontal = Vector3.zero;
            if (m_motionRequest == MotionRequest.Walk || m_motionRequest == MotionRequest.Air)
            {
                horizontal = transform.right * m_inputDirection.x + transform.forward * m_inputDirection.z;
                if (horizontal.sqrMagnitude > 0.0001f)
                {
                    horizontal.Normalize();

                    //horizontal = GetSlopeMoveDirection(horizontal);

                    horizontal *= m_moveSpeed * dt;
                }
                else
                {
                    horizontal = Vector3.zero;
                }
            }

            Vector3 displacement = horizontal + new Vector3(0f, m_velocity.y * dt, 0f);
            displacement += m_externalPlanarVelocity * dt;
            m_characterController.Move(displacement);

            m_externalPlanarVelocity = Vector3.MoveTowards(
                m_externalPlanarVelocity,
                Vector3.zero,
                Mathf.Max(0f, m_externalPlanarDamping) * dt
            );
        }

        public void SetMoveInput(Vector2 input)
        {
            m_inputDirection = new Vector3(input.x, 0.0f, input.y);
        }

        public void RequestWalkMove()
        {
            m_motionRequest = MotionRequest.Walk;
        }

        public void RequestAirMove()
        {
            m_motionRequest = MotionRequest.Air;
        }

        public void BeginJump()
        {
            m_lastTimeJumped = Time.time;
            m_velocity.y = Mathf.Sqrt(2f * m_jumpConfig.JumpHeight * -m_gravity);
        }

        private void GroundCheck()
        {
            // While airborne, use a very short cast to avoid snapping back to ground.
            float chosenGroundCheckDistance = IsGrounded
                ? (m_characterController.skinWidth + m_groundCheckDistance)
                : k_groundCheckDistanceInAir;

            m_isGrounded = false;
            m_groundNormal = Vector3.up;

            // Ignore ground checks right after jump so we don't instantly re-ground.
            if (Time.time < m_lastTimeJumped + k_jumpGroundingPreventionTime)
            {
                return;
            }

            if (Physics.CapsuleCast(
                    GetCapsuleBottomHemisphere(),
                    GetCapsuleTopHemisphere(m_characterController.height),
                    m_characterController.radius,
                    Vector3.down,
                    out RaycastHit hit,
                    chosenGroundCheckDistance,
                    m_groundCheckLayers,
                    QueryTriggerInteraction.Ignore))
            {
                m_groundNormal = hit.normal;

                if (Vector3.Dot(hit.normal, transform.up) > 0f && IsNormalUnderSlopeLimit(m_groundNormal))
                {
                    m_isGrounded = true;
                    m_lastTimeGrounded = Time.time;

                    if (hit.distance > m_characterController.skinWidth)
                    {
                        m_characterController.Move(Vector3.down * hit.distance);
                    }
                }
            }
        }

        private Vector3 GetCapsuleBottomHemisphere()
        {
            return transform.position + transform.TransformVector(m_characterController.center)
                - transform.up * ((m_characterController.height * 0.5f) - m_characterController.radius);
        }

        private Vector3 GetCapsuleTopHemisphere(float atHeight)
        {
            return transform.position + transform.TransformVector(m_characterController.center)
                + transform.up * ((atHeight * 0.5f) - m_characterController.radius);
        }

        private bool IsNormalUnderSlopeLimit(Vector3 normal)
        {
            return Vector3.Angle(transform.up, normal) <= m_characterController.slopeLimit;
        }

        public void BeginClimb()
        {
            m_isClimbing = true;
            m_climbStartTime = Time.time;
            m_velocity.y = 0f;
        }

        public void EndClimb()
        {
            m_isClimbing = false;
            m_velocity.y = 0f;
        }

        public void RequestClimbMove()
        {
            m_motionRequest = MotionRequest.Climb;
        }

        public bool IsNearClimbableWall()
        {
            Vector3 baseOrigin = transform.position + m_characterController.center;
            float halfHeight = Mathf.Max(0.1f, m_characterController.height * 0.5f);
            Vector3[] origins =
            {
                baseOrigin,
                baseOrigin + Vector3.up * (halfHeight * 0.35f),
            };

            float bestFacing = float.NegativeInfinity;
            Vector3 bestNormal = Vector3.zero;
            bool found = false;

            for (int i = 0; i < origins.Length; i++)
            {
                int hitCount = Physics.RaycastNonAlloc(
                    origins[i],
                    transform.forward,
                    m_wallHits,
                    m_climbConfig.WallCheckDistance,
                    m_climbConfig.ClimbableMask,
                    QueryTriggerInteraction.Ignore
                );

                for (int h = 0; h < hitCount; h++)
                {
                    RaycastHit hit = m_wallHits[h];
                    float facing = Vector3.Dot(transform.forward, -hit.normal);

                    if (facing < m_climbConfig.WallMinFacingDot || facing <= bestFacing)
                    {
                        continue;
                    }

                    bestFacing = facing;
                    bestNormal = hit.normal;
                    found = true;
                }
            }

            if (found)
            {
                m_lastWallNormal = bestNormal;
            }
            else
            {
                m_lastWallNormal = Vector3.zero;
            }

            return found;
        }

        public bool IsNearClimbableWallUpperBody()
        {
            Vector3 baseOrigin = transform.position;
            float halfHeight = Mathf.Max(0.1f, m_characterController.height * 0.5f);
            Vector3[] origins =
            {
                baseOrigin + Vector3.up * halfHeight * 1.6f,
            };

            float bestFacing = float.NegativeInfinity;
            Vector3 bestNormal = Vector3.zero;
            bool found = false;

            for (int i = 0; i < origins.Length; i++)
            {
                int hitCount = Physics.RaycastNonAlloc(
                    origins[i],
                    transform.forward,
                    m_wallHits,
                    m_climbConfig.WallCheckDistance,
                    m_climbConfig.ClimbableMask,
                    QueryTriggerInteraction.Ignore
                );

                for (int h = 0; h < hitCount; h++)
                {
                    RaycastHit hit = m_wallHits[h];
                    float facing = Vector3.Dot(transform.forward, -hit.normal);
                    if (facing < m_climbConfig.WallMinFacingDot || facing <= bestFacing)
                    {
                        continue;
                    }

                    bestFacing = facing;
                    bestNormal = hit.normal;
                    found = true;
                }
            }

            if (found)
            {
                m_lastWallNormal = bestNormal;
            }
            else
            {
                m_lastWallNormal = Vector3.zero;
            }

            return found;
        }

        public bool TryGetVaultLandPoint(out Vector3 landPoint)
        {
            landPoint = Vector3.zero;

            Vector3 wallDir = (m_lastWallNormal == Vector3.zero) ? transform.forward : -m_lastWallNormal;
            float halfHeight = m_characterController.height * 0.5f;
            Vector3 rayOrigin = transform.position
                + Vector3.up * (halfHeight + m_vaultConfig.RayHeightOffset)
                + wallDir * m_vaultConfig.RayForwardOffset;

            if (Physics.Raycast(
                    rayOrigin,
                    Vector3.down,
                    out RaycastHit hit,
                    m_vaultConfig.RayDownDistance,
                    ~0,
                    QueryTriggerInteraction.Ignore))
            {
                landPoint = hit.point + Vector3.up * m_vaultConfig.LandEpsilon;
                return true;
            }

            return false;
        }

        public void ApplyRootMotionDelta(Vector3 delta)
        {
            if (!m_characterController.enabled)
            {
                return;
            }

            m_characterController.Move(delta);
        }

        public CollisionFlags MoveCharacter(Vector3 displacement)
        {
            if (!m_characterController.enabled)
            {
                return CollisionFlags.None;
            }

            return m_characterController.Move(displacement);
        }

        public void AddImpulse(Vector3 impulse)
        {
            m_velocity += impulse;
        }

        public void AddCarryVelocity(Vector3 worldVelocity)
        {
            Vector3 planar = Vector3.ProjectOnPlane(worldVelocity, Vector3.up);
            m_externalPlanarVelocity += planar;

            if (worldVelocity.y > m_velocity.y)
            {
                m_velocity.y = worldVelocity.y;
            }
        }

        public bool TryBeginExecutionCooldown()
        {
            if (!IsExecutionReady)
            {
                return false;
            }

            m_executionNextReadyTime = Time.time + m_executionConfig.Cooldown;
            return true;
        }

        public void ResetExecutionCooldown()
        {
            m_executionNextReadyTime = Time.time;
        }
    }
}
