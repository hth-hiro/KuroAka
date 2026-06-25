using UnityEngine;

namespace KuroAka
{
    [RequireComponent(typeof(HUDManager))]
    public class PlayerHUDBinder : MonoBehaviour
    {
        [SerializeField] private HUDManager m_hudManager;
        [SerializeField] private PlayerController m_playerController;

        private Health m_health;
        private FPSPlayerCombat m_combat;
        private FPSPlayerMovement m_movement;
        private bool m_isBound;

        private void Awake()
        {
            m_hudManager = GetComponent<HUDManager>();
        }

        private void OnEnable()
        {
            TryBind();
            RefreshHUD();
        }

        private void OnDisable()
        {
            Unbind();
        }

        private void Update()
        {
            if (!m_isBound)
            {
                TryBind();
                if (!m_isBound)
                {
                    return;
                }

                RefreshHUD();
            }

            RefreshSkillCooldowns();
        }

        private void TryBind()
        {
            if (m_isBound)
            {
                return;
            }

            if (m_playerController == null)
            {
                m_playerController = PlayerController.Instance;
                if (m_playerController == null)
                {
                    return;
                }
            }

            ResolvePlayerReferences();
            m_health.OnHealthChanged += HandleHealthChanged;
            m_combat.OnAmmoChanged += HandleAmmoChanged;
            Damageable.OnDamageApplied += HandleDamageApplied;
            m_isBound = true;
        }

        private void ResolvePlayerReferences()
        {
            m_health = m_playerController.GetComponent<Health>();
            m_combat = m_playerController.GetComponent<FPSPlayerCombat>();
            m_movement = m_playerController.GetComponent<FPSPlayerMovement>();
        }

        private void Unbind()
        {
            if (!m_isBound)
            {
                return;
            }

            m_health.OnHealthChanged -= HandleHealthChanged;
            m_combat.OnAmmoChanged -= HandleAmmoChanged;
            Damageable.OnDamageApplied -= HandleDamageApplied;
            m_isBound = false;
        }

        private void RefreshHUD()
        {
            if (!m_isBound)
            {
                return;
            }

            HandleHealthChanged(m_health.CurrentHealth, m_health.MaxHealth);
            HandleAmmoChanged(m_combat.CurrentAmmo, m_combat.TotalDaggers);
            RefreshSkillCooldowns();
        }

        private void RefreshSkillCooldowns()
        {
            if (m_movement.IsRopeCasting)
            {
                m_hudManager.SetSkill1Casting();
            }
            else
            {
                float ropeCooldownDuration = m_movement.RopeCooldownDuration;
                float ropeCooldownRemaining = RopeState.GetRemainingCooldown();
                m_hudManager.SetSkill1Cooldown(ropeCooldownRemaining, ropeCooldownDuration);
            }

            if (m_movement.IsExecutionCasting)
            {
                m_hudManager.SetSkill2Casting();
            }
            else
            {
                float executionCooldownDuration = m_movement.ExecutionCooldownDuration;
                float executionCooldownRemaining = m_movement.ExecutionCooldownRemaining;
                m_hudManager.SetSkill2Cooldown(executionCooldownRemaining, executionCooldownDuration);
            }
        }

        private void HandleHealthChanged(float currentHealth, float maxHealth)
        {
            m_hudManager.SetHealth(currentHealth, maxHealth);
        }

        private void HandleAmmoChanged(int currentAmmo, int maxAmmo)
        {
            m_hudManager.SetAmmo(currentAmmo, maxAmmo);
        }

        private void HandleDamageApplied(Damageable.DamageAppliedInfo damageAppliedInfo)
        {
            if (damageAppliedInfo.Attacker != m_playerController.gameObject)
            {
                if (damageAppliedInfo.Target != m_playerController.gameObject)
                {
                    return;
                }

                Transform attackerTransform = damageAppliedInfo.Attacker != null
                    ? damageAppliedInfo.Attacker.transform
                    : null;
                Vector3 attackerPosition = attackerTransform != null
                    ? attackerTransform.position
                    : m_playerController.transform.position;
                m_hudManager.PlayDamageIndicator(m_playerController.transform, attackerTransform, attackerPosition);
                return;
            }

            m_hudManager.PlayCrosshairHitFeedback(damageAppliedInfo.IsHeadshot);
            if (damageAppliedInfo.Killed)
            {
                m_hudManager.PlayKillConfirm();
            }
        }
    }
}