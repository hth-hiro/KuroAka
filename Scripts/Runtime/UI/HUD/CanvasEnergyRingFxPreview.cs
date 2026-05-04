using UnityEngine;
using UnityEngine.UI;

namespace KuroAka
{
    public class CanvasEnergyRingFxPreview : MonoBehaviour
    {
        private static readonly int s_fillAmount = Shader.PropertyToID("_FillAmount");
        private static readonly int s_glowStrength = Shader.PropertyToID("_GlowStrength");
        private static readonly int s_edgeWidth = Shader.PropertyToID("_EdgeWidth");
        private static readonly int s_noiseScale = Shader.PropertyToID("_NoiseScale");
        private static readonly int s_softFadeStrength = Shader.PropertyToID("_SoftFadeStrength");

        [Header("References")]
        [SerializeField] private Image m_auraImage;
        [SerializeField] private Image m_ringImage;
        [SerializeField] private Image m_pulseImage;

        [Header("Animation")]
        [SerializeField] private float m_pulseRotationSpeed = 90f;
        [SerializeField] private float m_breathingScaleAmplitude = 0.04f;
        [SerializeField] private float m_breathingScaleSpeed = 1.35f;
        [SerializeField] private float m_ringGlowMin = 1.15f;
        [SerializeField] private float m_ringGlowMax = 1.85f;
        [SerializeField] private float m_ringGlowSpeed = 2.1f;
        [SerializeField] private float m_auraNoiseMin = 10f;
        [SerializeField] private float m_auraNoiseMax = 14f;
        [SerializeField] private float m_auraNoiseSpeed = 1.6f;

        private Material m_auraRuntimeMaterial;
        private Material m_ringRuntimeMaterial;
        private Material m_pulseRuntimeMaterial;
        private RectTransform m_cachedRectTransform;
        private RectTransform m_pulseRectTransform;
        private Vector3 m_initialScale;

        public Image AuraImage => m_auraImage;
        public Image RingImage => m_ringImage;
        public Image PulseImage => m_pulseImage;

        private void Awake()
        {
            m_cachedRectTransform = (RectTransform)transform;
            m_pulseRectTransform = m_pulseImage.rectTransform;
            m_initialScale = m_cachedRectTransform.localScale;

            m_auraRuntimeMaterial = Instantiate(m_auraImage.material);
            m_ringRuntimeMaterial = Instantiate(m_ringImage.material);
            m_pulseRuntimeMaterial = Instantiate(m_pulseImage.material);

            m_auraImage.material = m_auraRuntimeMaterial;
            m_ringImage.material = m_ringRuntimeMaterial;
            m_pulseImage.material = m_pulseRuntimeMaterial;
        }

        private void Update()
        {
            float time = Time.unscaledTime;
            float breathingT = 0.5f + (Mathf.Sin(time * m_breathingScaleSpeed) * 0.5f);
            float glowT = 0.5f + (Mathf.Sin(time * m_ringGlowSpeed) * 0.5f);
            float auraT = 0.5f + (Mathf.Sin(time * m_auraNoiseSpeed) * 0.5f);

            float scaleOffset = Mathf.Lerp(-m_breathingScaleAmplitude, m_breathingScaleAmplitude, breathingT);
            m_cachedRectTransform.localScale = m_initialScale * (1f + scaleOffset);

            float pulseRotation = -(time * m_pulseRotationSpeed);
            m_pulseRectTransform.localRotation = Quaternion.Euler(0f, 0f, pulseRotation);

            if (m_ringRuntimeMaterial.HasProperty(s_glowStrength))
            {
                float ringGlow = Mathf.Lerp(m_ringGlowMin, m_ringGlowMax, glowT);
                m_ringRuntimeMaterial.SetFloat(s_glowStrength, ringGlow);
            }

            if (m_pulseRuntimeMaterial.HasProperty(s_glowStrength))
            {
                float pulseGlow = Mathf.Lerp(m_ringGlowMax, m_ringGlowMax + 0.65f, glowT);
                m_pulseRuntimeMaterial.SetFloat(s_glowStrength, pulseGlow);
            }

            if (m_pulseRuntimeMaterial.HasProperty(s_edgeWidth))
            {
                float edgeWidth = Mathf.Lerp(0.015f, 0.028f, glowT);
                m_pulseRuntimeMaterial.SetFloat(s_edgeWidth, edgeWidth);
            }

            if (m_pulseRuntimeMaterial.HasProperty(s_fillAmount))
            {
                m_pulseRuntimeMaterial.SetFloat(s_fillAmount, 0.17f);
            }

            if (m_auraRuntimeMaterial.HasProperty(s_noiseScale))
            {
                float noiseScale = Mathf.Lerp(m_auraNoiseMin, m_auraNoiseMax, auraT);
                m_auraRuntimeMaterial.SetFloat(s_noiseScale, noiseScale);
            }

            if (m_auraRuntimeMaterial.HasProperty(s_softFadeStrength))
            {
                float fadeStrength = Mathf.Lerp(0.45f, 0.8f, glowT);
                m_auraRuntimeMaterial.SetFloat(s_softFadeStrength, fadeStrength);
            }
        }

        private void OnDestroy()
        {
            if (m_auraRuntimeMaterial != null)
            {
                Destroy(m_auraRuntimeMaterial);
                m_auraRuntimeMaterial = null;
            }

            if (m_ringRuntimeMaterial != null)
            {
                Destroy(m_ringRuntimeMaterial);
                m_ringRuntimeMaterial = null;
            }

            if (m_pulseRuntimeMaterial != null)
            {
                Destroy(m_pulseRuntimeMaterial);
                m_pulseRuntimeMaterial = null;
            }
        }
    }
}
