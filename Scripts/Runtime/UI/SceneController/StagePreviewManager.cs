using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KuroAka
{
    public enum StagePreviewBackResult
    {
        None,
        ReturnedToSelect,
        ClosedStageSelect,
    }

    public class StagePreviewManager : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject m_stageSelectRoot;
        [SerializeField] private GameObject m_stagePreviewRoot;
        [SerializeField] private Button[] m_stageButtons;
        [SerializeField] private Button m_closeButton;
        [SerializeField] private Button m_startButton;
        [SerializeField] private TextMeshProUGUI m_stageTitleText;
        [SerializeField] private TextMeshProUGUI m_stageDescriptionText;
        [SerializeField] private Image m_stagePreviewImage;

        [Header("Navigation Buttons")]
        [SerializeField] private Button m_prevButton;
        [SerializeField] private Button m_nextButton;

        [Header("Stage Data")]
        [SerializeField] private string[] m_stageTitles;
        [SerializeField] private string[] m_stageDescriptions;
        [SerializeField] private Sprite[] m_stagePreviewSprites;
        [SerializeField] private string[] m_inGameSceneNames;
        [SerializeField] private string m_loadingSceneName;

        private int m_selectedStageIndex = 0;

        public int SelectedStageIndex
        {
            get { return m_selectedStageIndex; }
        }

        public event Action OnBackRequested;
        public event Action<string> OnSelectedStageChanged;

        private void OnEnable()
        {
            GameStateManager.StateChanged += HandleStateChanged;
        }

        private void OnDisable()
        {
            GameStateManager.StateChanged -= HandleStateChanged;
        }

        private void Start()
        {
            BindButtons();
            ClosePreview();

            if (App.GameStateManager.IsState(GameState.StageSelect))
            {
                OpenPreview();
            }
        }

        public void OpenPreview()
        {
            ResetSelectedStage();
            ShowStageSelectOnly();
            RefreshCurrentStageView();
        }

        public void ClosePreview()
        {
            HideAllStagePreviewUi();
            ResetSelectedStage();
            RefreshCurrentStageView();
        }

        public void OnStageButtonClicked(int stageIndex)
        {
            if (!IsValidStageIndex(stageIndex))
            {
                return;
            }

            m_selectedStageIndex = stageIndex;
            ShowStagePreviewOnly();
            RefreshCurrentStageView();
        }

        public void OnClickStartStage()
        {
            string selectedSceneName = GetSelectedSceneName();
            if (string.IsNullOrWhiteSpace(selectedSceneName))
            {
                return;
            }

            ClosePreview();

            if (App.SceneLoader == null)
            {
                return;
            }

            App.SceneLoader.Load(selectedSceneName, m_loadingSceneName);
        }

        public StagePreviewBackResult HandleBackNavigation()
        {
            if (m_stagePreviewRoot != null && m_stagePreviewRoot.activeSelf)
            {
                ShowStageSelectOnly();
                return StagePreviewBackResult.ReturnedToSelect;
            }

            if (m_stageSelectRoot != null && m_stageSelectRoot.activeSelf)
            {
                HideAllStagePreviewUi();
                return StagePreviewBackResult.ClosedStageSelect;
            }

            return StagePreviewBackResult.None;
        }

        public void OnClickPrevStage()
        {
            if (m_inGameSceneNames == null || m_inGameSceneNames.Length == 0)
            {
                return;
            }

            if (m_selectedStageIndex < 0)
            {
                m_selectedStageIndex = m_inGameSceneNames.Length - 1;
            }
            else
            {
                m_selectedStageIndex--;

                if (m_selectedStageIndex < 0)
                {
                    m_selectedStageIndex = m_inGameSceneNames.Length - 1;
                }
            }

            RefreshCurrentStageView();
        }

        public void OnClickNextStage()
        {
            if (m_inGameSceneNames == null || m_inGameSceneNames.Length == 0)
            {
                return;
            }

            if (m_selectedStageIndex < 0)
            {
                m_selectedStageIndex = 0;
            }
            else
            {
                m_selectedStageIndex++;

                if (m_selectedStageIndex >= m_inGameSceneNames.Length)
                {
                    m_selectedStageIndex = 0;
                }
            }

            RefreshCurrentStageView();
        }

        public string GetSelectedStageId()
        {
            return GetSelectedSceneName();
        }

        private void BindButtons()
        {
            if (m_stageButtons != null)
            {
                for (int i = 0; i < m_stageButtons.Length; i++)
                {
                    if (m_stageButtons[i] == null)
                    {
                        continue;
                    }

                    int stageIndex = i;
                    m_stageButtons[i].onClick.RemoveAllListeners();
                    m_stageButtons[i].onClick.AddListener(() => OnStageButtonClicked(stageIndex));
                }
            }

            if (m_closeButton != null)
            {
                m_closeButton.onClick.RemoveAllListeners();
                m_closeButton.onClick.AddListener(NotifyBackRequested);
            }

            if (m_startButton != null)
            {
                m_startButton.onClick.RemoveAllListeners();
                m_startButton.onClick.AddListener(OnClickStartStage);
            }

            if (m_prevButton != null)
            {
                m_prevButton.onClick.RemoveAllListeners();
                m_prevButton.onClick.AddListener(OnClickPrevStage);
            }

            if (m_nextButton != null)
            {
                m_nextButton.onClick.RemoveAllListeners();
                m_nextButton.onClick.AddListener(OnClickNextStage);
            }
        }

        private void HandleStateChanged(GameState prev, GameState next)
        {
            if (next == GameState.StageSelect)
            {
                OpenPreview();
                return;
            }

            if (next == GameState.Interaction || next == GameState.Lobby)
            {
                ClosePreview();
            }
        }

        private void NotifyBackRequested()
        {
            OnBackRequested?.Invoke();
        }

        private void NotifySelectedStageChanged()
        {
            OnSelectedStageChanged?.Invoke(GetSelectedStageId());
        }

        private void ResetSelectedStage()
        {
            m_selectedStageIndex = 0;
        }

        private void RefreshCurrentStageView()
        {
            if (m_stageTitleText != null)
            {
                m_stageTitleText.text = GetStageTitle(m_selectedStageIndex);
            }

            if (m_stageDescriptionText != null)
            {
                m_stageDescriptionText.text = GetStageDescription(m_selectedStageIndex);
            }

            if (m_stagePreviewImage != null)
            {
                m_stagePreviewImage.sprite = GetStagePreviewSprite(m_selectedStageIndex);
                m_stagePreviewImage.enabled = m_stagePreviewImage.sprite != null;
            }

            if (m_startButton != null)
            {
                m_startButton.interactable = IsValidStageIndex(m_selectedStageIndex);
            }

            NotifySelectedStageChanged();
        }

        private void ShowStageSelectOnly()
        {
            if (m_stageSelectRoot != null)
            {
                m_stageSelectRoot.SetActive(true);
            }

            if (m_stagePreviewRoot != null)
            {
                m_stagePreviewRoot.SetActive(false);
            }
        }

        private void ShowStagePreviewOnly()
        {
            if (m_stageSelectRoot != null)
            {
                m_stageSelectRoot.SetActive(false);
            }

            if (m_stagePreviewRoot != null)
            {
                m_stagePreviewRoot.SetActive(true);
            }
        }

        private void HideAllStagePreviewUi()
        {
            if (m_stageSelectRoot != null)
            {
                m_stageSelectRoot.SetActive(false);
            }

            if (m_stagePreviewRoot != null)
            {
                m_stagePreviewRoot.SetActive(false);
            }
        }

        private string GetStageTitle(int stageIndex)
        {
            if (m_stageTitles == null || stageIndex < 0 || stageIndex >= m_stageTitles.Length)
            {
                return string.Empty;
            }

            return m_stageTitles[stageIndex];
        }

        private string GetStageDescription(int stageIndex)
        {
            if (m_stageDescriptions == null || stageIndex < 0 || stageIndex >= m_stageDescriptions.Length)
            {
                return string.Empty;
            }

            return m_stageDescriptions[stageIndex];
        }

        private Sprite GetStagePreviewSprite(int stageIndex)
        {
            if (m_stagePreviewSprites == null || stageIndex < 0 || stageIndex >= m_stagePreviewSprites.Length)
            {
                return null;
            }

            return m_stagePreviewSprites[stageIndex];
        }

        private string GetSelectedSceneName()
        {
            if (!IsValidStageIndex(m_selectedStageIndex))
            {
                return string.Empty;
            }

            return m_inGameSceneNames[m_selectedStageIndex];
        }

        private bool IsValidStageIndex(int stageIndex)
        {
            if (m_inGameSceneNames == null)
            {
                return false;
            }

            if (stageIndex < 0 || stageIndex >= m_inGameSceneNames.Length)
            {
                return false;
            }

            return !string.IsNullOrWhiteSpace(m_inGameSceneNames[stageIndex]);
        }
    }
}