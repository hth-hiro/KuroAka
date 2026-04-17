using UnityEngine;
using UnityEngine.InputSystem;

namespace KuroAka
{
    public enum InputContextType
    {
        None,
        Gameplay,
        UI,
    }

    public class InputBindingManager : MonoBehaviour
    {
        [SerializeField] private InputActionAsset m_actionAsset;
        [SerializeField] private string m_gameplayMapName = "InGamePlayer";
        [SerializeField] private string m_uiMapName = "InGamePauseUI";

        private InputActionMap m_gameplayMap;
        private InputActionMap m_uiMap;

        private void Awake()
        {
            m_gameplayMap = m_actionAsset.FindActionMap(m_gameplayMapName, true);
            m_uiMap = m_actionAsset.FindActionMap(m_uiMapName, false);
        }

        public void SetContext(InputContextType contextType)
        {
            m_gameplayMap.Disable();
            if (m_uiMap != null)
            {
                m_uiMap.Disable();
            }

            switch (contextType)
            {
                case InputContextType.Gameplay:
                    m_gameplayMap.Enable();
                    break;
                case InputContextType.UI:
                    if (m_uiMap != null)
                    {
                        m_uiMap.Enable();
                    }
                    break;
            }
        }

        public InputAction GetGameplayAction(string actionName)
        {
            return m_gameplayMap.FindAction(actionName, true);
        }
    }
}
