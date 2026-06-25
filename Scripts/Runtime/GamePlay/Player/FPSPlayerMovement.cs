using UnityEngine;
using UnityEngine.Serialization;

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
        [FormerlySerializedAs("m_moveSpeed")]
        [SerializeField] private float m_forwardMoveSpeed = 5.0f;
        [SerializeField] private float m_backwardMoveSpeed = 5.0f;
        [SerializeField] private float m_airInputControlMin = 0.3f;
        [SerializeField] private float m_airInputControlMax = 1f;
        [SerializeField] private float m_airRefExternalSpeedThreshold = 0.35f;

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
            ClimbDurationSeconds = 0.9f,
            ClimbStickSpeed = 0.75f,
        };

        [Header("Vault Detection")]
        [SerializeField] private VaultConfig m_vaultConfig = new VaultConfig
        {
            RayForwardOffset = 0.4f,
            RayDownDistance = 1.2f,
            LandEpsilon = 0.05f,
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
            PlatformAssistMinDistance = 2.5f,
            PlatformForwardDotMin = 0f,
            PlatformInset = 0.45f,
            PlatformLandingOffset = 0.1f,
            PlatformApproachHeightOffset = 0.4f,
            FloorLandingOffset = 0.08f,
            WallStandOffMargin = 0.08f,
            ArrivalEpsilon = 0.15f,
            SpaceReleaseCarryFactor = 0.65f,
            TravelColliderScale = 0.75f,
            CylinderThickness = 0.06f,
            PunchTrigger = "Rope",
            PunchStateName = "Rope",
            PunchHoldNormalizedTime = 0.22f,
            DebugPlatformSearch = false,
        };

        [Header("Execution Skill")]
        [SerializeField] private ExecutionConfig m_executionConfig = new ExecutionConfig
        {
            Cooldown = 8f,
            DetectRadius = 1f,
            AimLockRadius = 1f,
            AimLockRadiusUi = 1.2f,
            AimLockAnchorOffset = new Vector3(0f, 1f, 0f),
            Damage = 150f,
            BehindLocalOffset = new Vector3(0f, 0f, -1f),
            MaxAimDistance = 30f,
            DashDistance = 10f,
            DashSpeedMultiplier = 3f,
            RequireLineOfSight = true,
            ObstacleMask = ~0,
        };

        [Header("Dokkaebi Ultimate Skill")]
        [SerializeField] private DokkaebiUltimateConfig m_dokkaebiUltimateConfig = new DokkaebiUltimateConfig
        {
            Duration = 10f,
            NonPlayerScale = 0.1f,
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
        private Vector3 m_airbornePlanarVelocitySnapshot;

        private readonly RaycastHit[] m_wallHits = new RaycastHit[8];

        private float m_executionNextReadyTime;
        private bool m_isRopeCasting;
        private bool m_isRopeTravelColliderActive;
        private float m_savedControllerRadius;
        private float m_savedControllerHeight;
        private Vector3 m_savedControllerCenter;
        private bool m_isExecutionCasting;
        private bool m_hasExecutionCooldownResetWhileCasting;
        private float m_charmMoveSpeedMultiplier = 1f;
        private GameObject m_ownerRoot;

        public bool IsGrounded => m_isGrounded;
        public bool CanGroundJump => IsGrounded || (Time.time - m_lastTimeGrounded) <= m_jumpConfig.CoyoteTime;
        public float VerticalVelocity => m_velocity.y;
        public bool IsClimbDurationReached =>
            (Time.time - m_climbStartTime) >= Mathf.Max(0.05f, m_climbConfig.ClimbDurationSeconds);
        public bool HitCeilingThisFrame => m_hitCeilingThisFrame;
        public float MoveSpeed => m_forwardMoveSpeed * m_charmMoveSpeedMultiplier;
        public JumpConfig JumpConfig => m_jumpConfig;
        public ClimbConfig ClimbConfig => m_climbConfig;
        public VaultConfig VaultConfig => m_vaultConfig;
        public RopeConfig RopeConfig => m_ropeConfig;
        public ExecutionConfig ExecutionConfig => m_executionConfig;
        public DokkaebiUltimateConfig DokkaebiUltimateConfig => m_dokkaebiUltimateConfig;
        public CharacterController Controller => m_characterController;
        public Vector3 Velocity => m_velocity;

        public bool IsExecutionReady => !m_isExecutionCasting && Time.time >= m_executionNextReadyTime;
        public bool IsRopeCasting => m_isRopeCasting;
        public bool IsExecutionCasting => m_isExecutionCasting;
        public float RopeCooldownDuration => Mathf.Max(0f, m_ropeConfig.Cooldown);
        public float ExecutionCooldownDuration => Mathf.Max(0f, m_executionConfig.Cooldown);
        public float ExecutionCooldownRemaining => Mathf.Max(0f, m_executionNextReadyTime - Time.time);

        private void Awake()
        {
            m_characterController = GetComponent<CharacterController>();
            m_ownerRoot = transform.root.gameObject;
        }

        private void OnEnable()
        {
            Damageable.OnDamageApplied += HandleDamageApplied;
        }

        private void OnDisable()
        {
            Damageable.OnDamageApplied -= HandleDamageApplied;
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

            if (m_isGrounded)
            {
                m_airbornePlanarVelocitySnapshot = Vector3.zero;
            }

            Vector3 horizontal = Vector3.zero;
            if (m_motionRequest == MotionRequest.Walk || m_motionRequest == MotionRequest.Air)
            {
                Vector3 inputWorld = transform.right * m_inputDirection.x + transform.forward * m_inputDirection.z;
                inputWorld = Vector3.ProjectOnPlane(inputWorld, Vector3.up);
                if (inputWorld.sqrMagnitude > 0.0001f)
                {
                    inputWorld.Normalize();
                    horizontal = inputWorld * (GetDirectionalMoveSpeed() * dt);

                    if (!m_isGrounded)
                    {
                        float airMult = GetAirInputControlMultiplier(inputWorld);
                        horizontal *= airMult;
                    }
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
            Vector3 planarInput = transform.right * m_inputDirection.x + transform.forward * m_inputDirection.z;
            planarInput = Vector3.ProjectOnPlane(planarInput, Vector3.up);
            if (planarInput.sqrMagnitude > 0.0001f)
            {
                planarInput.Normalize();
            }
            else
            {
                planarInput = Vector3.zero;
            }

            m_airbornePlanarVelocitySnapshot = planarInput * GetDirectionalMoveSpeed() + m_externalPlanarVelocity;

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

                    if (!m_isClimbing && hit.distance > m_characterController.skinWidth)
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
            Vector3 capsuleCenter = transform.position + transform.TransformVector(m_characterController.center);
            return TryClimbWallForwardRay(capsuleCenter);
        }

        public bool IsNearClimbableWallUpperBody()
        {
            Vector3 topOrigin = GetCapsuleTopHemisphere(m_characterController.height);
            return TryClimbWallForwardRay(topOrigin);
        }

        private bool TryClimbWallForwardRay(Vector3 origin)
        {
            int hitCount = Physics.RaycastNonAlloc(
                origin,
                transform.forward,
                m_wallHits,
                m_climbConfig.WallCheckDistance,
                m_climbConfig.ClimbableMask,
                QueryTriggerInteraction.Ignore
            );

            float bestFacing = float.NegativeInfinity;
            Vector3 bestNormal = Vector3.zero;
            bool found = false;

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

            Vector3 towardFarSide = (m_lastWallNormal == Vector3.zero) ? transform.forward : -m_lastWallNormal;
            Vector3 horizontalExit = Vector3.ProjectOnPlane(towardFarSide, transform.up);
            if (horizontalExit.sqrMagnitude < 0.0001f)
            {
                horizontalExit = Vector3.ProjectOnPlane(transform.forward, transform.up);
            }

            horizontalExit.Normalize();

            Vector3 rayOrigin = GetCapsuleTopHemisphere(m_characterController.height)
                + horizontalExit * m_vaultConfig.RayForwardOffset;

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

            m_airbornePlanarVelocitySnapshot = m_externalPlanarVelocity;
        }

        private float GetDirectionalMoveSpeed()
        {
            float baseSpeed = m_inputDirection.z < 0f ? m_backwardMoveSpeed : m_forwardMoveSpeed;
            return baseSpeed * m_charmMoveSpeedMultiplier;
        }

        private float GetAirInputControlMultiplier(Vector3 worldInputPlanarNormalized)
        {
            float threshold = Mathf.Max(0f, m_airRefExternalSpeedThreshold);
            float thresholdSqr = threshold * threshold;
            Vector3 refPlanar = m_externalPlanarVelocity.sqrMagnitude >= thresholdSqr
                ? m_externalPlanarVelocity
                : m_airbornePlanarVelocitySnapshot;
            refPlanar = Vector3.ProjectOnPlane(refPlanar, Vector3.up);

            if (refPlanar.sqrMagnitude < 0.0001f)
            {
                return Mathf.Clamp01(m_airInputControlMin);
            }

            refPlanar.Normalize();
            float dot = Vector3.Dot(refPlanar, worldInputPlanarNormalized);
            float t = Mathf.Clamp01(0.5f * (dot + 1f));
            float minV = Mathf.Clamp01(m_airInputControlMin);
            float maxV = Mathf.Max(minV, Mathf.Clamp01(m_airInputControlMax));
            return Mathf.Lerp(minV, maxV, t);
        }

        public bool TryBeginExecutionCast()
        {
            if (!IsExecutionReady)
            {
                return false;
            }

            m_hasExecutionCooldownResetWhileCasting = false;
            m_isExecutionCasting = true;
            return true;
        }

        public void BeginRopeCast()
        {
            m_isRopeCasting = true;
        }

        public void EndRopeCast()
        {
            m_isRopeCasting = false;
        }

        public void BeginRopeTravelCollider()
        {
            if (m_isRopeTravelColliderActive)
            {
                return;
            }

            CharacterController cc = m_characterController;
            m_savedControllerRadius = cc.radius;
            m_savedControllerHeight = cc.height;
            m_savedControllerCenter = cc.center;

            float scale = Mathf.Clamp(m_ropeConfig.TravelColliderScale, 0.1f, 1f);
            float newRadius = m_savedControllerRadius * scale;
            float newHeight = m_savedControllerHeight * scale;
            Vector3 newCenter = m_savedControllerCenter;
            newCenter.y -= (m_savedControllerHeight - newHeight) * 0.5f;

            cc.radius = newRadius;
            cc.height = newHeight;
            cc.center = newCenter;
            m_isRopeTravelColliderActive = true;
        }

        public void EndRopeTravelCollider()
        {
            if (!m_isRopeTravelColliderActive)
            {
                return;
            }

            CharacterController cc = m_characterController;
            cc.radius = m_savedControllerRadius;
            cc.height = m_savedControllerHeight;
            cc.center = m_savedControllerCenter;
            m_isRopeTravelColliderActive = false;
        }

        public void CompleteExecutionCastAndStartCooldown()
        {
            if (m_hasExecutionCooldownResetWhileCasting)
            {
                m_hasExecutionCooldownResetWhileCasting = false;
                m_executionNextReadyTime = Time.time;
                m_isExecutionCasting = false;
                return;
            }

            m_executionNextReadyTime = Time.time + m_executionConfig.Cooldown;
            m_isExecutionCasting = false;
        }

        public void ResetExecutionCooldown()
        {
            m_hasExecutionCooldownResetWhileCasting = false;
            m_executionNextReadyTime = Time.time;
            m_isExecutionCasting = false;
        }

        public void SetCharmMoveSpeedMultiplier(float multiplier)
        {
            m_charmMoveSpeedMultiplier = Mathf.Max(0f, multiplier);
        }

        private void HandleDamageApplied(Damageable.DamageAppliedInfo info)
        {
            if (!info.Killed)
            {
                return;
            }

            if (!IsOwnerRoot(info.Attacker) || !IsEnemyTarget(info.Target))
            {
                return;
            }

            ResetExecutionCooldownForKill();
        }

        private void ResetExecutionCooldownForKill()
        {
            if (m_isExecutionCasting)
            {
                m_hasExecutionCooldownResetWhileCasting = true;
                m_executionNextReadyTime = Time.time;
                return;
            }

            ResetExecutionCooldown();
        }

        private bool IsOwnerRoot(GameObject obj)
        {
            if (obj == null)
            {
                return false;
            }

            return obj.transform.root.gameObject == m_ownerRoot;
        }

        private static bool IsEnemyTarget(GameObject target)
        {
            if (target == null)
            {
                return false;
            }

            return target.GetComponentInParent<EnemyController>() != null;
        }
    }
}
