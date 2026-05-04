using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KuroAka
{
    public class SkillCooldownUI : MonoBehaviour
    {
        private static readonly int s_fillAmount = Shader.PropertyToID("_FillAmount");

        [Header("References")]
        [SerializeField] private Image m_background;
        [SerializeField] private Image m_cooldownFill;
        [SerializeField] private TextMeshProUGUI m_cooldownText;
        [SerializeField] private GameObject m_readyEffect;

        [Header("Options")]
        [SerializeField] private bool m_showText = true;

        private Material m_runtimeMaterial;

        private void Awake()
        {
            if (m_cooldownFill == null || m_cooldownFill.material == null)
            {
                return;
            }

            m_runtimeMaterial = Instantiate(m_cooldownFill.material);
            m_cooldownFill.material = m_runtimeMaterial;
        }

        private void OnDestroy()
        {
            if (m_runtimeMaterial == null)
            {
                return;
            }

            Destroy(m_runtimeMaterial);
            m_runtimeMaterial = null;
        }

        public void SetCasting()
        {
            if (m_runtimeMaterial != null)
            {
                m_runtimeMaterial.SetFloat(s_fillAmount, 1f);
            }

            if (m_cooldownText != null)
            {
                m_cooldownText.text = string.Empty;
            }

            if (m_background != null)
            {
                m_background.gameObject.SetActive(false);
            }

            SetReady(false);
        }

        public void SetCooldown(float remain, float max)
        {
            remain = Mathf.Max(0f, remain);
            bool isCoolingDown = remain > 0f;
            float progress = 1f;
            if (max > 0f)
            {
                progress = Mathf.Clamp01(1f - (remain / max));
            }

            if (m_runtimeMaterial != null)
            {
                m_runtimeMaterial.SetFloat(s_fillAmount, progress);
            }

            if (m_cooldownText != null && m_showText)
            {
                m_cooldownText.text = isCoolingDown ? Mathf.CeilToInt(remain).ToString() : string.Empty;
            }

            if (m_background != null)
            {
                m_background.gameObject.SetActive(!isCoolingDown);
            }

            SetReady(!isCoolingDown);
        }

        public void SetReady(bool isReady)
        {
            if (m_readyEffect != null)
            {
                m_readyEffect.SetActive(isReady);
            }
        }

        public void Clear()
        {
            if (m_runtimeMaterial != null)
            {
                m_runtimeMaterial.SetFloat(s_fillAmount, 1f);
            }

            if (m_cooldownText != null)
            {
                m_cooldownText.text = string.Empty;
            }

            if (m_background != null)
            {
                m_background.gameObject.SetActive(true);
            }

            if (m_readyEffect != null)
            {
                m_readyEffect.SetActive(false);
            }
        }
    }
}