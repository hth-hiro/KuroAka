using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace KuroAka
{
    [RequireComponent(typeof(Health))]
    public class FullscreenLowHealthController : MonoBehaviour
    {
        private static readonly int s_radius = Shader.PropertyToID("_Radius");
        private static readonly int s_softness = Shader.PropertyToID("_Softness");
        private static readonly int s_darkness = Shader.PropertyToID("_Darkness");
        private static readonly int s_tint = Shader.PropertyToID("_Tint");

        [SerializeField] private ScriptableRendererFeature m_fullScreenPassFeature;
        [SerializeField] private float m_lowHealthThreshold = 0.2f;
        [SerializeField] private float m_lowHealthRadius = 0.1f;
        [SerializeField] private float m_weakRadius = 1f;
        [SerializeField] private float m_lowHealthFadeDuration = 1f;
        [SerializeField] private bool m_resetOnDisable = true;

        private Health m_health;
        private FullScreenPassRendererFeature m_fullScreenRendererFeature;
        private Material m_originalMaterial;
        private Material m_internalMaterial;
        private float m_originalSoftness;
        private Color m_originalTint;
        private float m_lowHealthFadeElapsed;
        private bool m_isLowHealthActive;
        private bool m_isLowHealthFading;

        private void Awake()
        {
            m_health = GetComponent<Health>();
            m_fullScreenRendererFeature = m_fullScreenPassFeature as FullScreenPassRendererFeature;
            if (m_fullScreenRendererFeature == null)
            {
                throw new MissingReferenceException($"{nameof(FullscreenLowHealthController)} requires a FullScreenPassRendererFeature reference.");
            }
        }

        private void OnEnable()
        {
            EnsureRuntimeMaterial();
            m_health.OnHealthChanged += HandleHealthChanged;
            ResetImmediately();
            HandleHealthChanged(m_health.CurrentHealth, m_health.MaxHealth);
        }

        private void Update()
        {
            if (!m_isLowHealthFading)
            {
                return;
            }

            UpdateLowHealthFade();
        }

        private void OnDisable()
        {
            m_health.OnHealthChanged -= HandleHealthChanged;
            if (m_resetOnDisable)
            {
                ResetImmediately();
            }

            RestoreOriginalMaterial();
            SetEnabled(false);
        }

        private void OnDestroy()
        {
            RestoreOriginalMaterial();
            SetEnabled(false);
        }

        public void SetEnabled(bool isEnabled)
        {
            m_fullScreenRendererFeature.SetActive(isEnabled);
        }

        public void ResetImmediately()
        {
            m_isLowHealthActive = false;
            m_isLowHealthFading = false;
            m_lowHealthFadeElapsed = 0f;
            if (m_internalMaterial == null)
            {
                SetEnabled(false);
                return;
            }

            ApplyIdleEffect();
            SetEnabled(false);
        }

        private void HandleHealthChanged(float currentHealth, float maxHealth)
        {
            float health01 = maxHealth > 0f ? currentHealth / maxHealth : 0f;
            bool isLowHealth = health01 <= m_lowHealthThreshold;
            if (isLowHealth)
            {
                m_isLowHealthActive = true;
                m_isLowHealthFading = false;
                m_lowHealthFadeElapsed = 0f;
                ApplyEffect(m_lowHealthRadius);
                SetEnabled(true);
                return;
            }

            if (!m_isLowHealthActive && !m_isLowHealthFading)
            {
                return;
            }

            m_isLowHealthActive = false;
            m_isLowHealthFading = true;
            m_lowHealthFadeElapsed = 0f;
            ApplyEffect(m_lowHealthRadius);
            SetEnabled(true);
        }

        private void UpdateLowHealthFade()
        {
            m_lowHealthFadeElapsed += Time.deltaTime;
            float duration = Mathf.Max(0.0001f, m_lowHealthFadeDuration);
            float t = Mathf.Clamp01(m_lowHealthFadeElapsed / duration);
            float radius = Mathf.Lerp(m_lowHealthRadius, m_weakRadius, t);
            ApplyEffect(radius);
            if (t >= 1f)
            {
                ResetImmediately();
            }
        }

        private void EnsureRuntimeMaterial()
        {
            if (m_internalMaterial != null)
            {
                return;
            }

            if (m_fullScreenRendererFeature.passMaterial == null)
            {
                throw new MissingReferenceException($"{nameof(FullscreenLowHealthController)} requires passMaterial on the FullScreenPassRendererFeature.");
            }

            m_originalMaterial = m_fullScreenRendererFeature.passMaterial;
            m_internalMaterial = new Material(m_originalMaterial);
            m_originalSoftness = m_internalMaterial.GetFloat(s_softness);
            m_originalTint = m_internalMaterial.GetColor(s_tint);
            m_fullScreenRendererFeature.passMaterial = m_internalMaterial;
        }

        private void ApplyEffect(float radius)
        {
            m_internalMaterial.SetFloat(s_radius, radius);
            m_internalMaterial.SetFloat(s_softness, m_originalSoftness);
            m_internalMaterial.SetFloat(s_darkness, 0f);
            m_internalMaterial.SetColor(s_tint, m_originalTint);
        }

        private void ApplyIdleEffect()
        {
            ApplyEffect(m_weakRadius);
        }

        private void RestoreOriginalMaterial()
        {
            if (m_fullScreenRendererFeature != null && m_originalMaterial != null)
            {
                m_fullScreenRendererFeature.passMaterial = m_originalMaterial;
            }

            if (m_internalMaterial != null)
            {
                Destroy(m_internalMaterial);
                m_internalMaterial = null;
            }
        }
    }
}