using System;
using UnityEngine;

namespace KuroAka
{
    public enum GameState
    {
        Loading,
        LoadingScreen,
        MainMenu,
        Credit,
        Lobby,
        Gameplay,
        Clear,
        Fail,
        Paused,
        MenuOverlay,
        Interaction,
        StageSelect,
        Result,
        Cutscene,
        Disabled,
        None,
    }

    public class GameStateManager : MonoBehaviour
    {
        public static event Action<GameState, GameState> StateChanged;

        [SerializeField] private GameState m_defaultState = GameState.None;
        [SerializeField] private bool m_applyDefaultStateOnStart = true;
        [SerializeField] private GameObject m_globalUiBlocker;

        public GameState CurrentState { get; private set; }
        public GameState PreviousState { get; private set; }
        public bool IsPaused => CurrentState == GameState.Paused;
        public bool IsInputLocked { get; private set; }

        private void Awake()
        {
            CurrentState = GameState.None;
            PreviousState = GameState.None;
        }

        private void Start()
        {
            ApplyState(CurrentState, false);

            if (m_applyDefaultStateOnStart)
            {
                ApplyState(m_defaultState, false);
            }
        }

        public bool TrySetState(GameState newState)
        {
            return TrySetState(newState, null);
        }

        public bool TrySetState(GameState newState, object requester)
        {
            _ = requester;

            GameState currentState = CurrentState;
            if (currentState == newState)
            {
                return false;
            }

            if (!CanTransition(currentState, newState))
            {
                return false;
            }

            ApplyState(newState, true);
            return true;
        }

        public bool TryEnterPause()
        {
            return TrySetState(GameState.Paused);
        }

        public bool TryResumeGameplay()
        {
            if (CurrentState != GameState.Paused)
            {
                return false;
            }

            return TrySetState(GameState.Gameplay);
        }

        public bool TryEnterMenuOverlay()
        {
            return TrySetState(GameState.MenuOverlay);
        }

        public bool TryCloseMenuOverlay()
        {
            if (CurrentState != GameState.MenuOverlay)
            {
                return false;
            }

            GameState returnState = GetMenuOverlayReturnState();
            if (!CanTransition(CurrentState, returnState))
            {
                return false;
            }

            return TrySetState(returnState);
        }

        public void SetInputLock(bool isLocked)
        {
            IsInputLocked = isLocked;
        }

        public void HandleEscapeInput()
        {
            if (IsInputLocked)
            {
                return;
            }

            switch (CurrentState)
            {
                case GameState.Credit:
                    TrySetState(GameState.MainMenu);
                    break;

                case GameState.MenuOverlay:
                    TryCloseMenuOverlay();
                    break;

                case GameState.Gameplay:
                case GameState.None:
                    TryEnterMenuOverlay();
                    break;

                case GameState.Clear:
                case GameState.Fail:
                case GameState.Interaction:
                case GameState.StageSelect:
                case GameState.MainMenu:
                case GameState.Lobby:
                default:
                    break;
            }
        }

        public bool TogglePause()
        {
            if (CurrentState == GameState.Gameplay)
            {
                return TryEnterPause();
            }

            if (CurrentState == GameState.Paused)
            {
                return TryResumeGameplay();
            }

            return false;
        }

        public bool CanEnterPause()
        {
            return CanTransition(CurrentState, GameState.Paused);
        }

        public bool CanTransitionTo(GameState newState)
        {
            return CanTransition(CurrentState, newState);
        }

        public InputContextType GetCurrentInputContext()
        {
            return GetInputContext(CurrentState);
        }

        public bool IsState(GameState state)
        {
            return CurrentState == state;
        }

        public bool IsGameplayLikeState(GameState state)
        {
            return state == GameState.Gameplay || state == GameState.None;
        }

        private bool CanTransition(GameState fromState, GameState toState)
        {
            if (fromState == toState) return false;

            if (fromState == GameState.None) return true;

            switch (fromState)
            {
                case GameState.Loading:
                    return toState == GameState.MainMenu
                        || toState == GameState.Lobby
                        || toState == GameState.Gameplay;
                case GameState.MainMenu:
                    return toState == GameState.Credit
                        || toState == GameState.LoadingScreen
                        || toState == GameState.Loading
                        || toState == GameState.MenuOverlay;
                case GameState.Credit:
                    return toState == GameState.MainMenu;
                case GameState.LoadingScreen:
                    return toState == GameState.MainMenu
                        || toState == GameState.Lobby
                        || toState == GameState.Gameplay
                        || toState == GameState.StageSelect;
                case GameState.Lobby:
                    return toState == GameState.Interaction
                        || toState == GameState.StageSelect
                        || toState == GameState.LoadingScreen
                        || toState == GameState.MainMenu
                        || toState == GameState.MenuOverlay;
                case GameState.Interaction:
                    return toState == GameState.StageSelect
                        || toState == GameState.Lobby
                        || toState == GameState.LoadingScreen
                        || toState == GameState.MenuOverlay;
                case GameState.StageSelect:
                    return toState == GameState.LoadingScreen
                        || toState == GameState.Interaction
                        || toState == GameState.MenuOverlay;
                case GameState.Gameplay:
                    return toState == GameState.Clear
                        || toState == GameState.Fail
                        || toState == GameState.Paused
                        || toState == GameState.MenuOverlay
                        || toState == GameState.Result
                        || toState == GameState.LoadingScreen
                        || toState == GameState.Cutscene
                        || toState == GameState.Interaction;
                case GameState.Clear:
                case GameState.Fail:
                    return toState == GameState.Result
                        || toState == GameState.MenuOverlay
                        || toState == GameState.LoadingScreen
                        || toState == GameState.MainMenu
                        || toState == GameState.Lobby;
                case GameState.Paused:
                    return toState == GameState.Gameplay
                        || toState == GameState.MainMenu
                        || toState == GameState.Lobby;
                case GameState.MenuOverlay:
                    return toState == GameState.MainMenu
                        || toState == GameState.Lobby
                        || toState == GameState.Interaction
                        || toState == GameState.StageSelect
                        || toState == GameState.Gameplay;
                case GameState.Result:
                    return toState == GameState.Lobby
                        || toState == GameState.MainMenu
                        || toState == GameState.Gameplay;
                case GameState.Cutscene:
                    return toState == GameState.Gameplay
                        || toState == GameState.Result
                        || toState == GameState.LoadingScreen;
                case GameState.Disabled:
                default:
                    return false;
            }
        }

        private void ApplyState(GameState newState, bool notify)
        {
            GameState previousState = CurrentState;
            PreviousState = previousState;
            CurrentState = newState;

            Time.timeScale = GetTimeScale(newState, previousState);
            Cursor.visible = GetCursorVisible(newState);
            Cursor.lockState = GetCursorLockState(newState);
            App.InputBindingManager?.SetContext(GetInputContext(newState));
            SetGlobalUiBlocker(ShouldBlockGlobalUi(newState));

            if (!notify)
            {
                return;
            }

            KuLogger.Log(newState.ToString() + "로 변경");

            StateChanged?.Invoke(previousState, newState);
        }

        private void SetGlobalUiBlocker(bool isActive)
        {
            if (m_globalUiBlocker == null)
            {
                return;
            }

            if (m_globalUiBlocker.activeSelf == isActive)
            {
                return;
            }

            m_globalUiBlocker.SetActive(isActive);
        }

        private GameState GetMenuOverlayReturnState()
        {
            switch (PreviousState)
            {
                case GameState.MainMenu:
                case GameState.Lobby:
                case GameState.Interaction:
                case GameState.StageSelect:
                case GameState.Gameplay:
                    return PreviousState;
                case GameState.None:
                    return GameState.Gameplay;
                default:
                    return GameState.Disabled;
            }
        }

        private InputContextType GetInputContext(GameState state)
        {
            switch (state)
            {
                case GameState.Loading:
                case GameState.MainMenu:
                case GameState.Credit:
                case GameState.Lobby:
                case GameState.Clear:
                case GameState.Fail:
                case GameState.Paused:
                case GameState.MenuOverlay:
                case GameState.Result:
                case GameState.Interaction:
                case GameState.StageSelect:
                    return InputContextType.UI;
                case GameState.Gameplay:
                case GameState.Cutscene:
                case GameState.None:
                    return InputContextType.Gameplay;
                case GameState.LoadingScreen:
                case GameState.Disabled:
                default:
                    return InputContextType.None;
            }
        }

        private float GetTimeScale(GameState state, GameState previousState)
        {
            switch (state)
            {
                case GameState.Clear:
                case GameState.Fail:
                case GameState.Paused:
                case GameState.Result:
                case GameState.Disabled:
                    return 0.0f;
                case GameState.MenuOverlay:
                    return previousState == GameState.Gameplay ? 0.0f : 1.0f;
                case GameState.Loading:
                case GameState.MainMenu:
                case GameState.Credit:
                case GameState.Lobby:
                case GameState.Gameplay:
                case GameState.LoadingScreen:
                case GameState.Interaction:
                case GameState.Cutscene:
                case GameState.StageSelect:
                case GameState.None:
                default:
                    return 1.0f;
            }
        }

        private bool GetCursorVisible(GameState state)
        {
            switch (state)
            {
                case GameState.Loading:
                case GameState.MainMenu:
                case GameState.Credit:
                case GameState.Lobby:
                case GameState.Clear:
                case GameState.Fail:
                case GameState.Paused:
                case GameState.MenuOverlay:
                case GameState.Interaction:
                case GameState.Result:
                case GameState.StageSelect:
                case GameState.Disabled:
                    return true;
                case GameState.LoadingScreen:
                case GameState.Gameplay:
                case GameState.Cutscene:
                case GameState.None:
                default:
                    return false;
            }
        }

        private CursorLockMode GetCursorLockState(GameState state)
        {
            switch (state)
            {
                case GameState.Loading:
                case GameState.MainMenu:
                case GameState.Credit:
                case GameState.Lobby:
                case GameState.Clear:
                case GameState.Fail:
                case GameState.Paused:
                case GameState.MenuOverlay:
                case GameState.Interaction:
                case GameState.Result:
                case GameState.StageSelect:
                case GameState.Disabled:
                    return CursorLockMode.None;

                case GameState.LoadingScreen:
                case GameState.Gameplay:
                case GameState.Cutscene:
                case GameState.None:
                    return CursorLockMode.Locked;

                default:
                    return CursorLockMode.Locked;
            }
        }

        private bool ShouldBlockGlobalUi(GameState state)
        {
            switch (state)
            {
                case GameState.Loading:
                case GameState.LoadingScreen:
                case GameState.Disabled:
                    return true;
                case GameState.MainMenu:
                case GameState.Credit:
                case GameState.Lobby:
                case GameState.Gameplay:
                case GameState.Clear:
                case GameState.Fail:
                case GameState.Paused:
                case GameState.MenuOverlay:
                case GameState.Interaction:
                case GameState.Result:
                case GameState.Cutscene:
                case GameState.StageSelect:
                case GameState.None:
                default:
                    return false;
            }
        }
    }
}
