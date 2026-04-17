using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KuroAka
{
    public enum SceneLoadState
    {
        Begin,
        LoadingScreenEntered,
        TargetLoading,
        Activating,
        Completed,
        Failed,
    }

    public class SceneLoader : MonoBehaviour
    {
        [SerializeField] private string m_defaultLoadingSceneName = string.Empty;
        [SerializeField] private float m_minLoadingDuration = 0.5f;

        private bool m_isLoading;
        private Coroutine m_loadingCoroutine;

        public bool IsLoading
        {
            get { return m_isLoading; }
        }

        public event Action<SceneLoadState> OnStateChanged;
        public event Action<float> OnProgressChanged;

        public void Load(string targetSceneName)
        {
            StartLoad(targetSceneName, m_defaultLoadingSceneName);
        }

        public void Load(string targetSceneName, string loadingSceneName)
        {
            StartLoad(targetSceneName, loadingSceneName);
        }

        private Coroutine StartLoad(string targetSceneName, string loadingSceneName)
        {
            if (m_isLoading)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(targetSceneName))
            {
                KuLogger.LogError("Target scene name is required.");
                return null;
            }

            m_loadingCoroutine = StartCoroutine(LoadRoutine(targetSceneName, loadingSceneName));
            return m_loadingCoroutine;
        }

        private IEnumerator LoadRoutine(string targetSceneName, string loadingSceneName)
        {
            m_isLoading = true;

            bool hasLoadingScene = !string.IsNullOrWhiteSpace(loadingSceneName);
            App.GameStateManager?.TrySetState(
                hasLoadingScene ? GameState.LoadingScreen : GameState.Loading,
                this
            );

            SetState(SceneLoadState.Begin);
            SetProgress(0.0f);

            try
            {
                if (!string.IsNullOrWhiteSpace(loadingSceneName))
                {
                    if (!EnsureSceneIsLoadable(loadingSceneName))
                    {
                        Fail($"Scene '{loadingSceneName}' is not available in Build Settings.");
                        yield break;
                    }

                    AsyncOperation loadingSceneOperation = SceneManager.LoadSceneAsync(loadingSceneName, LoadSceneMode.Single);
                    if (loadingSceneOperation == null)
                    {
                        Fail($"Failed to start loading scene '{loadingSceneName}'.");
                        yield break;
                    }

                    yield return loadingSceneOperation;
                    SetState(SceneLoadState.LoadingScreenEntered);
                }

                if (!EnsureSceneIsLoadable(targetSceneName))
                {
                    Fail($"Scene '{targetSceneName}' is not available in Build Settings.");
                    yield break;
                }

                SetState(SceneLoadState.TargetLoading);

                AsyncOperation loadOperation = SceneManager.LoadSceneAsync(targetSceneName, LoadSceneMode.Single);
                if (loadOperation == null)
                {
                    Fail($"Failed to start loading scene '{targetSceneName}'.");
                    yield break;
                }

                loadOperation.allowSceneActivation = false;

                float minDuration = Mathf.Max(0.0f, m_minLoadingDuration);
                float startTime = Time.unscaledTime;

                while (loadOperation.progress < 0.9f)
                {
                    SetProgress(Mathf.Clamp01(loadOperation.progress / 0.9f));
                    yield return null;
                }

                while (Time.unscaledTime - startTime < minDuration)
                {
                    yield return null;
                }

                SetProgress(1.0f);
                SetState(SceneLoadState.Activating);

                loadOperation.allowSceneActivation = true;
                while (!loadOperation.isDone)
                {
                    yield return null;
                }

                SetState(SceneLoadState.Completed);
            }
            finally
            {
                m_isLoading = false;
                m_loadingCoroutine = null;
            }
        }

        private bool EnsureSceneIsLoadable(string sceneName)
        {
            return Application.CanStreamedLevelBeLoaded(sceneName);
        }

        private void SetState(SceneLoadState state)
        {
            OnStateChanged?.Invoke(state);
        }

        private void SetProgress(float progress)
        {
            OnProgressChanged?.Invoke(progress);
        }

        private void Fail(string message)
        {
            KuLogger.LogError($"Scene load failed: {message}");
            SetState(SceneLoadState.Failed);
        }
    }
}



