using TMPro;
using UnityEngine;

namespace KuroAka
{
    public class TempLoadingProgressText : MonoBehaviour
    {
        [SerializeField] private TMP_Text m_progressText;
        [SerializeField] private string m_loadingFormat = "Loading... {0:0}%";
        [SerializeField] private string m_failedText = "Loading failed";

        private void OnEnable()
        {
            SetProgressText(0.0f);

            if (App.SceneLoader == null)
            {
                KuLogger.LogWarning("SceneLoader is not initialized.");
                return;
            }

            App.SceneLoader.OnProgressChanged += HandleProgressChanged;
            App.SceneLoader.OnStateChanged += HandleStateChanged;

            App.GameStateManager.TrySetState(GameState.LoadingScreen);
        }

        private void OnDisable()
        {
            if (App.SceneLoader == null)
            {
                return;
            }

            App.SceneLoader.OnProgressChanged -= HandleProgressChanged;
            App.SceneLoader.OnStateChanged -= HandleStateChanged;
        }

        private void HandleProgressChanged(float progress)
        {
            SetProgressText(progress);
        }

        private void HandleStateChanged(SceneLoadState state)
        {
            if (state == SceneLoadState.Failed)
            {
                if (m_progressText != null)
                {
                    m_progressText.text = m_failedText;
                }
            }
        }

        private void SetProgressText(float progress)
        {
            if (m_progressText == null)
            {
                return;
            }

            float progressPercent = Mathf.Clamp01(progress) * 100.0f;
            m_progressText.text = string.Format(m_loadingFormat, progressPercent);
        }
    }
}
