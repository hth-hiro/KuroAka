using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace KuroAka
{
    public enum SoulCoreDisplayMode
    {
        Off,
        Idle,
        Attacked,
    }

    public sealed class DokkaebiSoulAnchor : MonoBehaviour
    {
        [Header("Core Visuals")]
        [Tooltip("공격 전 노란 코어. 궁극기 중 Idle 상태에서 표시.")]
        [SerializeField] private GameObject m_coreIdleVisual;
        [Tooltip("공격 후 빨간 코어. Attacked 상태에서 표시. 비우면 Idle만 사용.")]
        [SerializeField] private GameObject m_coreHitVisual;

        [Header("Draw On Top")]
        [Tooltip("코어 렌더러에 큐/정렬을 적용해 적 몸보다 늦게, 위에 그리기.")]
        [SerializeField] private bool m_applyDrawOnTopSettings = true;
        [SerializeField] private int m_renderQueue = 3100;
        [SerializeField] private int m_sortingOrder = 100;
        [Tooltip("몸 메시에 가려져도 보이게. 커스텀 셰이더/Shader Graph에서 ZTest 노출 필요.")]
        [SerializeField] private bool m_ignoreDepthTest;

        private static readonly int s_zTestId = Shader.PropertyToID("_ZTest");

        private readonly List<Renderer> m_coreRenderers = new();
        private SoulCoreDisplayMode m_displayMode = SoulCoreDisplayMode.Off;

        public Vector3 Position => transform.position;
        public SoulCoreDisplayMode DisplayMode => m_displayMode;

        private void Awake()
        {
            CacheCoreRenderers();
            ApplyDrawOnTopSettings();
            SetCoreDisplay(SoulCoreDisplayMode.Off);
        }

        private void OnEnable()
        {
            DokkaebiSoulAnchorRegistry.Register(this);
            DokkaebiUltimateController.NotifyAnchorRegistered(this);
        }

        private void OnDisable()
        {
            DokkaebiSoulAnchorRegistry.Unregister(this);
            SetCoreDisplay(SoulCoreDisplayMode.Off);
        }

        public void SetCoreDisplay(SoulCoreDisplayMode mode)
        {
            m_displayMode = mode;

            bool showIdle = mode == SoulCoreDisplayMode.Idle;
            bool showHit = mode == SoulCoreDisplayMode.Attacked;

            if (m_coreIdleVisual != null)
            {
                m_coreIdleVisual.SetActive(showIdle);
            }

            if (m_coreHitVisual != null)
            {
                m_coreHitVisual.SetActive(showHit);
            }
            else if (showHit && m_coreIdleVisual != null)
            {
                m_coreIdleVisual.SetActive(true);
            }
        }

        private void CacheCoreRenderers()
        {
            m_coreRenderers.Clear();

            CollectRenderers(m_coreIdleVisual);
            CollectRenderers(m_coreHitVisual);
        }

        private void CollectRenderers(GameObject root)
        {
            if (root == null)
            {
                return;
            }

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer != null && !m_coreRenderers.Contains(renderer))
                {
                    m_coreRenderers.Add(renderer);
                }
            }
        }

        private void ApplyDrawOnTopSettings()
        {
            if (!m_applyDrawOnTopSettings)
            {
                return;
            }

            for (int i = 0; i < m_coreRenderers.Count; i++)
            {
                Renderer renderer = m_coreRenderers[i];
                if (renderer == null)
                {
                    continue;
                }

                renderer.sortingOrder = m_sortingOrder;

                Material[] materials = renderer.materials;
                for (int m = 0; m < materials.Length; m++)
                {
                    Material material = materials[m];
                    if (material == null)
                    {
                        continue;
                    }

                    material.renderQueue = m_renderQueue;

                    if (m_ignoreDepthTest && material.HasProperty(s_zTestId))
                    {
                        material.SetInt(s_zTestId, (int)CompareFunction.Always);
                    }
                }
            }
        }
    }
}
