using UnityEngine;
using UnityEngine.InputSystem;

namespace KuroAka
{
    public class SceneChangeTest : MonoBehaviour
    {
        [SerializeField] private string m_targetSceneName = "CombatTest";
        [SerializeField] private string m_loadingSceneName = "TempLoadingScene";
        [SerializeField] private Key m_triggerKey = Key.F5;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard[m_triggerKey].wasPressedThisFrame)
            {
                return;
            }

            StartSceneChange();
        }

        public void StartSceneChange()
        {
            if (App.SceneLoader.IsLoading)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(m_targetSceneName))
            {
                KuLogger.LogError("Target scene name is required.");
                return;
            }

            App.SceneLoader.Load(m_targetSceneName, m_loadingSceneName);
        }
    }
}
