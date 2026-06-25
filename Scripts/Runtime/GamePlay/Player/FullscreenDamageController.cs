using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace KuroAka
{
    public class FullscreenDamageController : MonoBehaviour
    {
        private static readonly int s_radius = Shader.PropertyToID("_Radius");
        private static readonly int s_softness = Shader.PropertyToID("_Softness");
        private static readonly int s_darkness = Shader.PropertyToID("_Darkness");
        private static readonly int s_tint = Shader.PropertyToID("_Tint");

        [SerializeField] private ScriptableRendererFeature m_fullScreenPassFeature;
        [SerializeField] private float m_duration = 0.5f;
        [SerializeField] private float m_maxDamageForEffect = 20f;
        [SerializeField] private float m_weakRadius = 1f;
        [SerializeField] private float m_strongRadius = 0f;
        [SerializeField] private bool m_resetOnDisable = true;

        private FullScreenPassRendererFeature m_fullScreenRendererFeature;
        private Material m_originalMaterial;
        private Material m_internalMaterial;
        private float m_originalSoftness;
        private Color m_originalTint;
        private float m_damageElapsed;
        private float m_damageStartRadius;
        private bool m_isDamagePlaying;

        private void Awake()
        {
            m_fullScreenRendererFeature = m_fullScreenPassFeature as FullScreenPassRendererFeature;
            if (m_fullScreenRendererFeature == null)
            {
                throw new MissingReferenceException($"{nameof(FullscreenDamageController)} requires a FullScreenPassRendererFeature reference.");
            }
        }

        private void OnEnable()
        {
            EnsureRuntimeMaterial();
            Damageable.OnDamageApplied += HandleDamageApplied;
            ResetDamageImmediately();
        }

        private void Update()
        {
            if (!m_isDamagePlaying)
            {
                return;
            }

            UpdateDamageEffect();
        }

        private void OnDisable()
        {
            Damageable.OnDamageApplied -= HandleDamageApplied;
            if (m_resetOnDisable)
            {
                ResetDamageImmediately();
            }

            RestoreOriginalMaterial();
            SetEnabled(false);
        }

        private void OnDestroy()
        {
            RestoreOriginalMaterial();
            SetEnabled(false);
        }

        public void PlayDamage(float normalizedIntensity)
        {
            EnsureRuntimeMaterial();
            float clampedIntensity = Mathf.Clamp01(normalizedIntensity);
            m_damageStartRadius = Mathf.Lerp(m_weakRadius, m_strongRadius, clampedIntensity);
            m_damageElapsed = 0f;
            m_isDamagePlaying = true;
            ApplyEffect(m_damageStartRadius);
            SetEnabled(true);
        }

        public void SetEnabled(bool isEnabled)
        {
            m_fullScreenRendererFeature.SetActive(isEnabled);
        }

        public void ResetDamageImmediately()
        {
            m_isDamagePlaying = false;
            m_damageElapsed = 0f;
            if (m_internalMaterial == null)
            {
                SetEnabled(false);
                return;
            }

            ApplyIdleEffect();
            SetEnabled(false);
        }

        private void HandleDamageApplied(Damageable.DamageAppliedInfo info)
        {
            if (!IsTargetSelf(info.Target))
            {
                return;
            }

            float maxDamageForEffect = Mathf.Max(0.0001f, m_maxDamageForEffect);
            float normalizedIntensity = Mathf.Clamp01(info.Damage / maxDamageForEffect);
            PlayDamage(normalizedIntensity);
        }

        private void UpdateDamageEffect()
        {
            m_damageElapsed += Time.deltaTime;
            float duration = Mathf.Max(0.0001f, m_duration);
            float t = Mathf.Clamp01(m_damageElapsed / duration);
            float radius = Mathf.Lerp(m_damageStartRadius, m_weakRadius, t);
            ApplyEffect(radius);
            if (t >= 1f)
            {
                ResetDamageImmediately();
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
                throw new MissingReferenceException($"{nameof(FullscreenDamageController)} requires passMaterial on the FullScreenPassRendererFeature.");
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

        private bool IsTargetSelf(GameObject target)
        {
            if (target == null)
            {
                return false;
            }

            return target.transform.root == transform.root;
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