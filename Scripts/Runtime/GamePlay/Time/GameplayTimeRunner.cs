using UnityEngine;

namespace KuroAka
{
    public sealed class GameplayTimeRunner : MonoBehaviour
    {
        private void OnEnable()
        {
            GameStateManager.StateChanged += HandleGameStateChanged;

            if (App.GameStateManager != null)
            {
                GameplayTime.SetWorldPaused(IsWorldPaused(App.GameStateManager.PreviousState, App.GameStateManager.CurrentState));
            }
        }

        private void OnDisable()
        {
            GameStateManager.StateChanged -= HandleGameStateChanged;
        }

        private void Update()
        {
            GameplayTime.Tick(Time.unscaledDeltaTime);
        }

        private void HandleGameStateChanged(GameState previousState, GameState newState)
        {
            GameplayTime.SetWorldPaused(IsWorldPaused(previousState, newState));
        }

        private bool IsWorldPaused(GameState previousState, GameState currentState)
        {
            switch (currentState)
            {
                case GameState.Clear:
                case GameState.Fail:
                case GameState.Paused:
                case GameState.Result:
                case GameState.Disabled:
                    return true;
                case GameState.MenuOverlay:
                    return previousState == GameState.Gameplay;
                default:
                    return false;
            }
        }
    }
}
