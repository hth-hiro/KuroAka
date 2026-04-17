using UnityEngine;

namespace KuroAka
{
    public class SceneStateEntryPoint : MonoBehaviour
    {
        [SerializeField] private GameState m_targetState = GameState.Gameplay;
        [SerializeField] private bool m_applyOnStart = true;

        private void Start()
        {
            if (!m_applyOnStart)
            {
                return;
            }

            App.GameStateManager?.TrySetState(m_targetState, this);
        }
    }
}
