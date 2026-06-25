using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KuroAka
{
    public class HealthBarUI : MonoBehaviour
    {
        private static readonly int s_fillAmountPropertyId = Shader.PropertyToID("_FillAmount");
        private static readonly int s_maxValuePropertyId = Shader.PropertyToID("_MaxValue");
        private static readonly int s_targetValuePropertyId = Shader.PropertyToID("_TargetValue");
        private static readonly int s_spreadProgressPropertyId = Shader.PropertyToID("_SpreadProgress");
        private const float k_defaultSpreadDuration = 0.15f;

        [Header("References")]
        [SerializeField] private Image m_fillImage;
        [SerializeField] private TextMeshProUGUI m_valueText;
        [SerializeField] private Image m_healthEffectImage;

        [Header("Settings")]
        [SerializeField] private float m_effectThreshold = 20f;
        [SerializeField] private float m_effectSpreadDuration = k_defaultSpreadDuration;

        private Material m_runtimeMaterial;
        private Material m_effectRuntimeMaterial;
        private float m_currentValue;
        private float m_maxValue;
        private float m_spreadProgress;
        private bool m_isThresholdActive;
        private bool m_isSpreadAnimating;

        private void Awake()
        {
            if (m_fillImage != null)
            {
                m_runtimeMaterial = Instantiate(m_fillImage.material);
                m_fillImage.material = m_runtimeMaterial;
            }

            if (m_healthEffectImage != null)
            {
                m_effectRuntimeMaterial = Instantiate(m_healthEffectImage.material);
                m_healthEffectImage.material = m_effectRuntimeMaterial;
                ApplySpreadProgress(0f);
            }
        }

        private void Update()
        {
            if (!m_isSpreadAnimating)
            {
                return;
            }

            float duration = Mathf.Max(0.0001f, m_effectSpreadDuration);
            float delta = Time.unscaledDeltaTime / duration;
            float nextProgress = Mathf.Clamp01(m_spreadProgress + delta);
            ApplySpreadProgress(nextProgress);

            if (nextProgress >= 1f)
            {
                m_isSpreadAnimating = false;
            }
        }

        private void OnDestroy()
        {
            if (m_runtimeMaterial != null)
            {
                Destroy(m_runtimeMaterial);
                m_runtimeMaterial = null;
            }

            if (m_effectRuntimeMaterial != null)
            {
                Destroy(m_effectRuntimeMaterial);
                m_effectRuntimeMaterial = null;
            }
        }

        public void SetValue(float current, float max)
        {
            float fill = max <= 0f ? 0f : current / max;
            fill = Mathf.Clamp01(fill);

            m_currentValue = current;
            m_maxValue = max;

            if (m_runtimeMaterial != null)
            {
                m_runtimeMaterial.SetFloat(s_fillAmountPropertyId, fill);
            }

            if (m_valueText != null)
            {
                m_valueText.text = $"{Mathf.CeilToInt(current)} <size=80%>| {Mathf.CeilToInt(max)}</size>";
            }

            if (m_effectRuntimeMaterial != null)
            {
                m_effectRuntimeMaterial.SetFloat(s_fillAmountPropertyId, fill);
                m_effectRuntimeMaterial.SetFloat(s_maxValuePropertyId, max);
                m_effectRuntimeMaterial.SetFloat(s_targetValuePropertyId, m_effectThreshold);
                m_healthEffectImage.SetMaterialDirty();
            }

            UpdateSpreadState(current <= m_effectThreshold);
        }

        public void Clear()
        {
            if (m_runtimeMaterial != null)
            {
                m_runtimeMaterial.SetFloat(s_fillAmountPropertyId, 0f);
            }

            if (m_valueText != null)
            {
                m_valueText.text = string.Empty;
            }

            if (m_effectRuntimeMaterial != null)
            {
                m_effectRuntimeMaterial.SetFloat(s_fillAmountPropertyId, 0f);
                m_effectRuntimeMaterial.SetFloat(s_maxValuePropertyId, 0f);
                m_effectRuntimeMaterial.SetFloat(s_targetValuePropertyId, m_effectThreshold);
                m_healthEffectImage.SetMaterialDirty();
            }

            m_currentValue = 0f;
            m_maxValue = 0f;
            m_isThresholdActive = false;
            m_isSpreadAnimating = false;
            ApplySpreadProgress(0f);
        }

        private void UpdateSpreadState(bool isThresholdActive)
        {
            if (isThresholdActive)
            {
                if (!m_isThresholdActive)
                {
                    m_isThresholdActive = true;
                    m_isSpreadAnimating = true;
                    ApplySpreadProgress(0f);
                    return;
                }

                if (!m_isSpreadAnimating && m_spreadProgress < 1f)
                {
                    ApplySpreadProgress(1f);
                }

                return;
            }

            m_isThresholdActive = false;
            m_isSpreadAnimating = false;

            if (m_spreadProgress > 0f)
            {
                ApplySpreadProgress(0f);
            }
        }

        private void ApplySpreadProgress(float spreadProgress)
        {
            m_spreadProgress = Mathf.Clamp01(spreadProgress);

            if (m_effectRuntimeMaterial != null)
            {
                m_effectRuntimeMaterial.SetFloat(s_spreadProgressPropertyId, m_spreadProgress);
                m_healthEffectImage.SetMaterialDirty();
            }
        }
    }
}
