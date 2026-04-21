using UnityEngine;

namespace KuroAka
{
    public class App : MonoBehaviour
    {
        private static bool m_isInitialized = false;

        public static SettingsManager SettingsManager { get; private set; }
        public static SceneLoader SceneLoader { get; private set; }
        public static InputBindingManager InputBindingManager { get; private set; }
        public static GameStateManager GameStateManager { get; private set; }
        public static PoolManager PoolManager { get; private set; }
        public static bool IsInitialized
        {
            get { return m_isInitialized; }
        }

        private void Awake()
        {
            if (m_isInitialized)
            {
                Destroy(gameObject);
                return;
            }

            m_isInitialized = true;

            SettingsManager = gameObject.GetComponent<SettingsManager>();
            SceneLoader = gameObject.GetComponent<SceneLoader>();
            InputBindingManager = gameObject.GetComponent<InputBindingManager>();
            GameStateManager = gameObject.GetComponent<GameStateManager>();
            PoolManager = gameObject.GetComponent<PoolManager>();
        }

        private void OnDestroy()
        {
            if (SceneLoader != null && SceneLoader.gameObject == gameObject)
            {
                SceneLoader = null;
            }

            if (SettingsManager != null && SettingsManager.gameObject == gameObject)
            {
                SettingsManager = null;
            }

            if (InputBindingManager != null && InputBindingManager.gameObject == gameObject)
            {
                InputBindingManager = null;
            }

            if (GameStateManager != null && GameStateManager.gameObject == gameObject)
            {
                GameStateManager = null;
            }

            if (PoolManager != null && PoolManager.gameObject == gameObject)
            {
                PoolManager = null;
            }

            m_isInitialized = false;
        }
    }
}
