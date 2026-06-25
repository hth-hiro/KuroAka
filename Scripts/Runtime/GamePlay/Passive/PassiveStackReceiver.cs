using System.Collections.Generic;
using UnityEngine;

namespace KuroAka
{
    [RequireComponent(typeof(Damageable))]
    public sealed class PassiveStackReceiver : MonoBehaviour
    {
        private const GameplayTimeDomain k_timeDomain = GameplayTimeDomain.Enemy;

        private static readonly List<PassiveStackReceiver> s_activeReceivers = new List<PassiveStackReceiver>(32);

        [SerializeField] private Transform m_uiAnchorOverride;
        [SerializeField] private Vector3 m_uiAnchorOffset = new Vector3(0f, 1.15f, 0f);

        private Damageable m_damageable;
        private PassiveStackWorldUI m_worldUi;
        private PassiveSkillConfig m_config;
        private int m_stackCount;
        private float m_stackExpiryTime;
        private float m_neutralizeUntil;

        public Damageable Damageable => m_damageable;
        public int StackCount => m_stackCount;
        public bool HasStacks => m_stackCount > 0;

        public bool IsNeutralized
        {
            get
            {
                return m_neutralizeUntil > GameplayTime.GetTime(k_timeDomain);
            }
        }

        public static IReadOnlyList<PassiveStackReceiver> ActiveReceivers => s_activeReceivers;

        private void Awake()
        {
            m_damageable = GetComponent<Damageable>();
        }

        private void OnEnable()
        {
            if (!s_activeReceivers.Contains(this))
            {
                s_activeReceivers.Add(this);
            }

            PlayerPassiveSkillController.NotifyReceiverEnabled(this);
        }

        private void OnDisable()
        {
            s_activeReceivers.Remove(this);
            ClearStacksInternal(hideUi: true);
        }

        private void Update()
        {
            if (m_stackCount <= 0)
            {
                return;
            }

            if (GameplayTime.GetTime(k_timeDomain) >= m_stackExpiryTime)
            {
                ClearStacksInternal(hideUi: true);
            }
        }

        public void BindConfig(PassiveSkillConfig config)
        {
            m_config = config;
        }

        public void ResetForSpawn()
        {
            m_neutralizeUntil = 0f;
            ClearStacksInternal(hideUi: true);
        }

        public bool TryAddStack()
        {
            PassiveSkillConfig config = ResolveConfig();
            if (config == null || !m_damageable.IsAlive)
            {
                return false;
            }

            m_config = config;
            int maxStacks = Mathf.Max(1, m_config.MaxStacks);
            m_stackCount = Mathf.Min(maxStacks, m_stackCount + 1);
            m_stackExpiryTime = GameplayTime.GetTime(k_timeDomain) + Mathf.Max(0.1f, m_config.StackDurationSeconds);
            EnsureWorldUi();
            m_worldUi.SetStackCount(m_stackCount);
            return true;
        }

        public void ApplyNeutralize(float durationSeconds)
        {
            float duration = Mathf.Max(0.05f, durationSeconds);
            m_neutralizeUntil = GameplayTime.GetTime(k_timeDomain) + duration;
        }

        public void ClearStacks()
        {
            ClearStacksInternal(hideUi: true);
        }

        public void PlayFinisherBurstAndClear()
        {
            if (m_worldUi != null)
            {
                m_worldUi.PlayBurstAndHide();
            }
            else
            {
                ClearStacksInternal(hideUi: true);
            }

            m_stackCount = 0;
            m_stackExpiryTime = 0f;
        }

        private void ClearStacksInternal(bool hideUi)
        {
            m_stackCount = 0;
            m_stackExpiryTime = 0f;
            if (m_worldUi != null && hideUi)
            {
                m_worldUi.SetStackCount(0);
            }
        }

        private void EnsureWorldUi()
        {
            if (m_worldUi != null)
            {
                m_worldUi.EnsureHierarchyBuilt();
                return;
            }

            PassiveSkillConfig config = ResolveConfig();
            Transform anchor = ResolveUiAnchor();
            Vector3 offset = config != null ? config.StackUiLocalOffset : m_uiAnchorOffset;
            float worldScale = 0.02f;
            if (config != null && config.StackUiPrefab != null)
            {
                GameObject instance = Instantiate(config.StackUiPrefab, anchor);
                instance.transform.localPosition = offset;
                instance.transform.localRotation = Quaternion.identity;
                m_worldUi = instance.GetComponent<PassiveStackWorldUI>();
                if (m_worldUi == null)
                {
                    m_worldUi = instance.AddComponent<PassiveStackWorldUI>();
                }

                m_worldUi.EnsureHierarchyBuilt();
            }
            else
            {
                m_worldUi = PassiveStackWorldUI.CreateUnderAnchor(anchor, offset, worldScale);
            }
        }

        private PassiveSkillConfig ResolveConfig()
        {
            if (m_config != null)
            {
                return m_config;
            }

            if (PlayerPassiveSkillController.Instance != null)
            {
                return PlayerPassiveSkillController.Instance.Config;
            }

            return null;
        }

        private Transform ResolveUiAnchor()
        {
            if (m_uiAnchorOverride != null)
            {
                return m_uiAnchorOverride;
            }

            PassiveStackUiAnchor anchor = GetComponentInChildren<PassiveStackUiAnchor>(true);
            if (anchor != null)
            {
                return anchor.transform;
            }

            ExecutionUiAnchor executionAnchor = GetComponentInChildren<ExecutionUiAnchor>(true);
            if (executionAnchor != null)
            {
                return executionAnchor.transform;
            }

            return transform;
        }
    }
}
