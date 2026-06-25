#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.InputSystem;

namespace KuroAka
{
    public sealed class CrosshairDebugHotkey : MonoBehaviour
    {
        private const string k_objectName = "[CrosshairDebugHotkey]";

        [SerializeField] private Key m_resetKey = Key.F8;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            GameObject existing = GameObject.Find(k_objectName);
            if (existing != null)
            {
                return;
            }

            GameObject gameObject = new GameObject(k_objectName);
            DontDestroyOnLoad(gameObject);
            gameObject.AddComponent<CrosshairDebugHotkey>();
        }

        private void Update()
        {
            if (Keyboard.current == null)
            {
                return;
            }

            if (!Keyboard.current[m_resetKey].wasPressedThisFrame)
            {
                return;
            }

            if (App.SettingsManager == null)
            {
                return;
            }

            App.SettingsManager.ResetCrosshairSettingsToDefault();
            Debug.Log("Crosshair settings reset to team defaults.", this);
        }
    }
}
#endif