using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace KuroAka
{
    public class FullscreenSmokeController : MonoBehaviour
    {
        private enum TransitionType
        {
            None,
            In,
            Out,
        }

        private static readonly int s_smokeAmount = Shader.PropertyToID("_SmokeAmount");
        private static readonly int s_smokeInProgress = Shader.PropertyToID("_SmokeInProgress");
        private static readonly int s_smokeOutProgress = Shader.PropertyToID("_SmokeOutProgress");

        [SerializeField] private ScriptableRendererFeature m_fullScreenPassFeature;
        [SerializeField] private ScriptableRendererFeature m_enemyVisibleRenderFeature;
        [SerializeField] private ScriptableRendererFeature m_enemyHiddenRenderFeature;
        [SerializeField] private float m_smokeInDuration = 0.35f;
        [SerializeField] private float m_smokeOutDuration = 0.35f;
        [SerializeField] private bool m_resetSmokeOnDisable = true;

        private FullScreenPassRendererFeature m_fullScreenRendererFeature;
        private Material m_originalMaterial;
        private Material m_internalMaterial;
        private TransitionType m_transitionType;
        private float m_transitionElapsed;
        private float m_transitionDuration;

        private void Awake()
        {
            m_fullScreenRendererFeature = m_fullScreenPassFeature as FullScreenPassRendererFeature;
            if (m_fullScreenRendererFeature == null)
            {
                throw new MissingReferenceException($"{nameof(FullscreenSmokeController)} requires a FullScreenPassRendererFeature reference.");
            }

            if (m_fullScreenRendererFeature.passMaterial == null)
            {
                throw new MissingReferenceException($"{nameof(FullscreenSmokeController)} requires passMaterial on the FullScreenPassRendererFeature.");
            }

            m_originalMaterial = m_fullScreenRendererFeature.passMaterial;
            m_internalMaterial = new Material(m_originalMaterial);
            m_fullScreenRendererFeature.passMaterial = m_internalMaterial;

            SetEnemySilhouetteFeaturesEnabled(false);
        }

        private void Start()
        {
            SetEnabled(true);
            ResetSmokeImmediately();
        }

        private void Update()
        {
            if (m_transitionType == TransitionType.None)
            {
                return;
            }

            m_transitionElapsed += Time.deltaTime;
            float t = m_transitionDuration <= 0f ? 1f : Mathf.Clamp01(m_transitionElapsed / m_transitionDuration);

            if (m_transitionType == TransitionType.In)
            {
                m_internalMaterial.SetFloat(s_smokeInProgress, t);
                if (t >= 1f)
                {
                    m_transitionType = TransitionType.None;
                }

                return;
            }

            m_internalMaterial.SetFloat(s_smokeOutProgress, t);
            if (t >= 1f)
            {
                m_transitionType = TransitionType.None;
                ResetSmokeShaderToInitialState();
            }
        }

        private void OnDisable()
        {
            if (m_resetSmokeOnDisable)
            {
                ResetSmokeImmediately();
            }

            RestoreOriginalMaterial();
            SetEnabled(false);
            SetEnemySilhouetteFeaturesEnabled(false);
        }

        private void OnDestroy()
        {
            RestoreOriginalMaterial();
            SetEnabled(false);
            SetEnemySilhouetteFeaturesEnabled(false);
        }

        public void SetEnabled(bool isEnabled)
        {
            m_fullScreenRendererFeature.SetActive(isEnabled);
        }

        public void PlaySmokeIn()
        {
            m_internalMaterial.SetFloat(s_smokeAmount, 0f);
            m_internalMaterial.SetFloat(s_smokeInProgress, 0f);
            m_internalMaterial.SetFloat(s_smokeOutProgress, 0f);
            m_internalMaterial.SetFloat(s_smokeAmount, 1f);

            m_transitionType = TransitionType.In;
            m_transitionElapsed = 0f;
            m_transitionDuration = Mathf.Max(0f, m_smokeInDuration);

            SetEnemySilhouetteFeaturesEnabled(true);
        }

        public void PlaySmokeOut()
        {
            m_internalMaterial.SetFloat(s_smokeAmount, 1f);
            m_internalMaterial.SetFloat(s_smokeInProgress, 1f);
            m_internalMaterial.SetFloat(s_smokeOutProgress, 0f);

            m_transitionType = TransitionType.Out;
            m_transitionElapsed = 0f;
            m_transitionDuration = Mathf.Max(0f, m_smokeOutDuration);

            SetEnemySilhouetteFeaturesEnabled(false);
        }

        public void ResetSmokeImmediately()
        {
            m_transitionType = TransitionType.None;
            m_transitionElapsed = 0f;
            m_transitionDuration = 0f;

            ResetSmokeShaderToInitialState();
            SetEnemySilhouetteFeaturesEnabled(false);
        }

        private void ResetSmokeShaderToInitialState()
        {
            m_internalMaterial.SetFloat(s_smokeAmount, 0f);
            m_internalMaterial.SetFloat(s_smokeInProgress, 0f);
            m_internalMaterial.SetFloat(s_smokeOutProgress, 0f);
            m_internalMaterial.SetFloat(s_smokeAmount, 1f);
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

        private void SetEnemySilhouetteFeaturesEnabled(bool isEnabled)
        {
            if (m_enemyVisibleRenderFeature != null)
            {
                m_enemyVisibleRenderFeature.SetActive(isEnabled);
            }

            if (m_enemyHiddenRenderFeature != null)
            {
                m_enemyHiddenRenderFeature.SetActive(isEnabled);
            }
        }
    }
}
