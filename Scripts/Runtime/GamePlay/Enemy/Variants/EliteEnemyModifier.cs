using UnityEngine;

using UnityEngine.AI;



namespace KuroAka

{

    [RequireComponent(typeof(EnemyController))]

    [RequireComponent(typeof(Health))]

    [RequireComponent(typeof(NavMeshAgent))]

    public sealed class EliteEnemyModifier : MonoBehaviour

    {

        [Header("Combat AI Policy")]

        [SerializeField] private bool m_spawnInChase = true;

        [SerializeField] private bool m_blocksComeback = true;

        [SerializeField] private bool m_skipRangedChaseDuration = true;



        [SerializeField] private EliteProfile m_profile;

        [SerializeField] private EnemyAttackPatternBase m_attackPattern;

        [SerializeField] private EliteTeleportAbility m_teleportAbility;

        [SerializeField] private EliteStealthMoveAbility m_stealthMoveAbility;



        private EnemyController m_controller;

        private Health m_health;

        private NavMeshAgent m_agent;

        private float m_baseMaxHealth;

        private float m_baseMoveSpeed;

        private float m_baseAttackCooldown;

        private bool m_hasCachedBases;



        public EnemyAttackPatternBase AttackPattern => m_attackPattern;



        public bool IsTeleportPhaseActive

        {

            get

            {

                return m_teleportAbility != null && m_teleportAbility.IsTeleportPhaseActive;

            }

        }



        public bool IsStealthSequenceActive

        {

            get

            {

                return m_stealthMoveAbility != null && m_stealthMoveAbility.IsStealthSequenceActive;

            }

        }



        private void Awake()

        {

            m_controller = GetComponent<EnemyController>();

            m_health = GetComponent<Health>();

            m_agent = GetComponent<NavMeshAgent>();

            if (m_teleportAbility == null)

            {

                m_teleportAbility = GetComponent<EliteTeleportAbility>();

            }



            if (m_stealthMoveAbility == null)

            {

                m_stealthMoveAbility = GetComponent<EliteStealthMoveAbility>();

            }



            CacheBasesIfNeeded();

        }



        public EnemyStateId GetSpawnStateId()

        {

            if (m_spawnInChase)

            {

                return EnemyStateId.Chase;

            }



            return EnemyStateId.Idle;

        }



        public bool BlocksComeback()

        {

            return m_blocksComeback;

        }



        public bool ShouldSkipRangedChaseDuration()

        {

            return m_skipRangedChaseDuration;

        }



        public bool ShouldForceEliteChase(EnemyController controller)

        {

            if (!m_blocksComeback)

            {

                return false;

            }



            return controller.HasTarget();

        }



        public bool IsTargetLostForChaseOverride(EnemyController controller)

        {

            if (!m_blocksComeback)

            {

                return false;

            }



            return controller.HasTarget();

        }



        public bool TryPerformAttackOverride(EnemyController controller)

        {

            if (m_attackPattern == null)

            {

                return false;

            }



            return m_attackPattern.TryPerformAttack(controller);

        }



        public void TickTeleportChase(EnemyController controller)

        {

            if (m_teleportAbility == null)

            {

                return;

            }



            m_teleportAbility.TickChase(controller);

        }



        public bool TryBeginTeleport(EnemyController controller)

        {

            if (m_teleportAbility == null)

            {

                return false;

            }



            return m_teleportAbility.TryBeginTeleport(controller);

        }



        public bool TickTeleportMove(EnemyController controller)

        {

            if (m_teleportAbility == null)

            {

                return true;

            }



            return m_teleportAbility.TickTeleportMove(controller);

        }



        public void ForceCleanupTeleport()

        {

            if (m_teleportAbility == null)

            {

                return;

            }



            m_teleportAbility.ForceCleanup();

        }



        public void TickStealthMoveChase(EnemyController controller)

        {

            if (m_stealthMoveAbility == null)

            {

                return;

            }



            m_stealthMoveAbility.TickChase(controller);

        }



        public bool TryBeginStealthMove(EnemyController controller)

        {

            if (m_stealthMoveAbility == null)

            {

                return false;

            }



            return m_stealthMoveAbility.TryBeginSequence(controller);

        }



        public bool TickStealthMove(EnemyController controller)

        {

            if (m_stealthMoveAbility == null)

            {

                return true;

            }



            return m_stealthMoveAbility.TickStealthMove(controller);

        }



        public void ForceCleanupStealthMove()

        {

            if (m_stealthMoveAbility == null)

            {

                return;

            }



            m_stealthMoveAbility.ForceCleanup();

        }



        public void NotifyEliteChargeDashCompleted(EnemyController controller)

        {

            if (m_stealthMoveAbility == null)

            {

                return;

            }



            m_stealthMoveAbility.NotifyEliteChargeDashCompleted(controller);

        }



        public void ResetForSpawn()

        {

            CacheBasesIfNeeded();

            ApplyProfile();

            if (m_teleportAbility != null)

            {

                m_teleportAbility.ResetForSpawn();

            }



            if (m_stealthMoveAbility != null)

            {

                m_stealthMoveAbility.ResetForSpawn();

            }



            if (m_attackPattern != null)

            {

                EnemyVariantContext context = new EnemyVariantContext(EnemyVariantKind.Elite, 0);

                m_attackPattern.OnActivated(context);

            }

        }



        public void NotifyAttackCycleCompleted()

        {

            if (m_attackPattern == null)

            {

                return;

            }



            m_attackPattern.OnAttackCompleted();

        }



        private void CacheBasesIfNeeded()

        {

            if (m_hasCachedBases)

            {

                return;

            }



            m_baseMaxHealth = m_health.MaxHealth;

            m_baseMoveSpeed = m_controller.Config.MoveSpeed;

            m_baseAttackCooldown = m_controller.Config.AttackCooldown;

            m_hasCachedBases = true;

        }



        private void ApplyProfile()

        {

            float healthMult = 1f;

            float moveMult = 1f;

            float cooldownMult = 1f;

            if (m_profile != null)

            {

                healthMult = Mathf.Max(0.01f, m_profile.MaxHealthMultiplier);

                moveMult = Mathf.Max(0.01f, m_profile.MoveSpeedMultiplier);

                cooldownMult = Mathf.Max(0.01f, m_profile.AttackCooldownMultiplier);

            }



            m_controller.Config.MoveSpeed = m_baseMoveSpeed * moveMult;

            m_controller.Config.AttackCooldown = m_baseAttackCooldown * cooldownMult;

            m_health.ConfigureMaxHealth(m_baseMaxHealth * healthMult, refillToFull: true);

            if (m_agent != null)

            {

                m_agent.speed = Mathf.Max(0.01f, m_controller.Config.MoveSpeed);

            }

        }

    }

}


