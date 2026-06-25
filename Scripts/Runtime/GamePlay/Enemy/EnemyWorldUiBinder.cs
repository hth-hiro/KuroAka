using UnityEngine;

namespace KuroAka
{
    [RequireComponent(typeof(Damageable))]
    [RequireComponent(typeof(Health))]
    [RequireComponent(typeof(EnemyController))]
    public sealed class EnemyWorldUiBinder : MonoBehaviour
    {
        private const GameplayTimeDomain k_gameplayTimeDomain = GameplayTimeDomain.Enemy;

        private static float s_nextVisibilityCheckTime;
        private static Damageable s_currentLookTarget;

        [SerializeField] private Health m_health;
        [SerializeField] private Damageable m_damageable;
        [SerializeField] private EnemyController m_enemyController;
        [SerializeField] private EnemyUiAnchor m_uiAnchor;
        [SerializeField] private EnemyWorldHealthBarUI m_healthBarUi;
        [SerializeField] private bool m_useLookAtVisibility = true;
        [SerializeField] private bool m_showOnDamage = true;
        [SerializeField] private bool m_showWhileLookedAt = true;
        [SerializeField] private bool m_hideWhenFullHealth = true;
        [SerializeField] private float m_showWhenDamagedDurationSeconds = 2f;
        [SerializeField] private float m_visibilityCheckIntervalSeconds = 0.05f;
        [SerializeField] private PlayerController m_playerController;
        [SerializeField] private FPSPlayerMovement m_playerMovement;
        [SerializeField] private Camera m_aimCamera;
        [SerializeField] private float m_worldScale = 0.01f;

        private float m_hideAtTime;
        private bool m_isVisibleRequested;
        private bool m_isLookedAt;

        public float VisibleDurationSeconds
        {
            get
            {
                return m_showWhenDamagedDurationSeconds;
            }
        }

        private void Awake()
        {
            m_health = GetComponent<Health>();
            m_damageable = GetComponent<Damageable>();
            m_enemyController = GetComponent<EnemyController>();
            ResolveAnchor();
            EnsureWorldUi();
        }

        private void OnEnable()
        {
            ResetPresentation();
            m_health.OnHealthChanged += HandleHealthChanged;
            Damageable.OnDamageApplied += HandleDamageApplied;
            HandleHealthChanged(m_health.CurrentHealth, m_health.MaxHealth);
        }

        private void OnDisable()
        {
            Damageable.OnDamageApplied -= HandleDamageApplied;
            m_health.OnHealthChanged -= HandleHealthChanged;
            ResetPresentation();
        }

        private void Update()
        {
            UpdateLookAtVisibility();
            if (m_isVisibleRequested)
            {
                float currentTime = GameplayTime.GetTime(k_gameplayTimeDomain);
                if (currentTime > m_hideAtTime)
                {
                    m_isVisibleRequested = false;
                }
            }

            RefreshVisibility();
        }

        private void HandleHealthChanged(float currentHealth, float maxHealth)
        {
            EnsureWorldUi();
            m_healthBarUi.SetHealth(currentHealth, maxHealth);

            if (currentHealth <= 0f)
            {
                m_isVisibleRequested = false;
            }

            RefreshVisibility();
        }

        private void HandleDamageApplied(Damageable.DamageAppliedInfo damageAppliedInfo)
        {
            if (damageAppliedInfo.Target != gameObject)
            {
                return;
            }

            if (!m_health.IsAlive)
            {
                m_isVisibleRequested = false;
                RefreshVisibility();
                return;
            }

            if (!m_showOnDamage)
            {
                RefreshVisibility();
                return;
            }

            m_isVisibleRequested = true;
            m_hideAtTime = GameplayTime.GetTime(k_gameplayTimeDomain) + Mathf.Max(0.05f, m_showWhenDamagedDurationSeconds);
            RefreshVisibility();
        }

        private void ResetPresentation()
        {
            m_isVisibleRequested = false;
            m_hideAtTime = 0f;
            m_isLookedAt = false;

            if (m_healthBarUi != null)
            {
                m_healthBarUi.ResetView();
            }
        }

        private void RefreshVisibility()
        {
            if (m_healthBarUi == null)
            {
                return;
            }

            bool hasDamageVisibility = m_showOnDamage
                && m_isVisibleRequested
                && GameplayTime.GetTime(k_gameplayTimeDomain) <= m_hideAtTime;
            bool hasLookVisibility = m_showWhileLookedAt && m_isLookedAt;
            bool isVisible = m_health.IsAlive && (hasDamageVisibility || hasLookVisibility);
            if (isVisible
                && m_hideWhenFullHealth
                && !hasDamageVisibility
                && !hasLookVisibility
                && Mathf.Approximately(m_health.CurrentHealth, m_health.MaxHealth))
            {
                isVisible = false;
            }

            m_healthBarUi.SetVisible(isVisible);
        }

        private void ResolveAnchor()
        {
            if (m_uiAnchor != null)
            {
                return;
            }

            m_uiAnchor = GetComponentInChildren<EnemyUiAnchor>(true);
            if (m_uiAnchor != null)
            {
                return;
            }

            ExecutionUiAnchor executionUiAnchor = GetComponentInChildren<ExecutionUiAnchor>(true);
            if (executionUiAnchor != null)
            {
                m_uiAnchor = executionUiAnchor.gameObject.AddComponent<EnemyUiAnchor>();
                return;
            }

            GameObject anchorObject = new GameObject("EnemyUiAnchor");
            anchorObject.transform.SetParent(transform, false);
            anchorObject.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            anchorObject.transform.localRotation = Quaternion.identity;
            m_uiAnchor = anchorObject.AddComponent<EnemyUiAnchor>();
        }

        private void EnsureWorldUi()
        {
            if (m_healthBarUi == null)
            {
                m_healthBarUi = EnemyWorldHealthBarUI.CreateUnderAnchor(m_uiAnchor.transform, Vector3.zero, m_worldScale);
            }

            m_healthBarUi.ApplyLayout();
        }

        private void UpdateLookAtVisibility()
        {
            if (!m_useLookAtVisibility || !m_showWhileLookedAt)
            {
                m_isLookedAt = false;
                return;
            }

            if (!TryResolveLookAtReferences())
            {
                m_isLookedAt = false;
                return;
            }

            if (Time.time >= s_nextVisibilityCheckTime)
            {
                s_nextVisibilityCheckTime = Time.time + Mathf.Max(0.01f, m_visibilityCheckIntervalSeconds);
                Ray centerRay = m_aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                bool hasTarget = ExecutionTargetResolver.TryGetBestTarget(
                    centerRay,
                    m_playerMovement.ExecutionConfig,
                    ExecutionLockMode.UI,
                    out Damageable target,
                    out Collider _);
                s_currentLookTarget = hasTarget ? target : null;
            }

            m_isLookedAt = s_currentLookTarget == m_damageable;
        }

        private bool TryResolveLookAtReferences()
        {
            if (m_playerController == null)
            {
                m_playerController = PlayerController.Instance;
                if (m_playerController == null)
                {
                    return false;
                }
            }

            if (m_playerMovement == null)
            {
                m_playerMovement = m_playerController.GetComponent<FPSPlayerMovement>();
                if (m_playerMovement == null)
                {
                    return false;
                }
            }

            if (m_aimCamera == null)
            {
                m_aimCamera = Camera.main;
                if (m_aimCamera == null)
                {
                    return false;
                }
            }

            return true;
        }
    }
}