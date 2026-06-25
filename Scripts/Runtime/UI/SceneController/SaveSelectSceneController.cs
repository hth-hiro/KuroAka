using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KuroAka
{
    public class SaveSelectSceneController : MonoBehaviour
    {
        private const int k_totalBossCount = 4;
        private const string k_emptyProgressText = "0%";
        private const string k_emptyTotalPlayTimeText = "00:00:00";
        private const string k_defaultProfileName = "Unnamed";
        private const string k_mainSceneName = "MainScene";
        private const int k_expectedSlotCount = SaveSlotSaveService.SlotCount;

        [SerializeField] private SaveSelectSlotView[] m_slotViews;
        [SerializeField] private StageDatabase m_stageDatabase;
        [SerializeField] private string m_lobbySceneName = "Prototype2Lobby";
        [SerializeField] private string m_loadingSceneName = "TempLoadingScene";
        [SerializeField] private bool m_useLoading = true;
        [SerializeField] private bool m_enterLobbyImmediatelyAfterProfileCreated = true;

        private SaveSlotSaveService m_saveSlotSaveService;
        private RankRecordSaveService m_rankRecordSaveService;
        private int m_selectedSlotIndex = -1;
        private int m_hoveredSlotIndex = -1;
        private int m_pendingDeleteSlotIndex = -1;

        private void Awake()
        {
            ValidateSlotViews();
            m_saveSlotSaveService = new SaveSlotSaveService();
            m_rankRecordSaveService = new RankRecordSaveService();
            BindSlotViews();
        }

        private void Start()
        {
            RefreshAllSlots();
            App.GameStateManager?.TrySetState(GameState.StageSelect, this);
        }

        private void Update()
        {
            if (!IsBackInputPressedThisFrame())
            {
                return;
            }

            HandleBackAction();
        }

        public void HandleEmptySlotSelected(SaveSelectSlotView slotView)
        {
            if (HasPendingDeleteRequest())
            {
                return;
            }

            CloseOtherNameInputs(slotView);
            slotView.ShowNameInput();
        }

        public void HandleSavedSlotSelected(SaveSelectSlotView slotView)
        {
            if (HasPendingDeleteRequest())
            {
                return;
            }

            m_selectedSlotIndex = slotView != null ? slotView.SlotIndex : -1;
            if (slotView != null)
            {
                SaveSlotSelectionState.SetActiveSlotIndex(slotView.SlotIndex);
                App.SaveDataManager?.Load();
            }

            RefreshAllSlots();
            TryEnterLobby();
        }

        public void HandleProfileNameSubmitted(SaveSelectSlotView slotView, string profileName)
        {
            if (HasPendingDeleteRequest())
            {
                return;
            }

            string normalizedProfileName = string.IsNullOrWhiteSpace(profileName) ? string.Empty : profileName.Trim();
            if (string.IsNullOrEmpty(normalizedProfileName))
            {
                slotView.ShowNameInput();
                return;
            }

            SaveData saveData = new SaveData();
            saveData.ProfileName = normalizedProfileName;
            saveData.CreatedAtTicksUtc = DateTime.UtcNow.Ticks;
            saveData.TotalPlayTimeSeconds = 0;
            m_saveSlotSaveService.Save(slotView.SlotIndex, saveData);
            SaveSlotSelectionState.SetActiveSlotIndex(slotView.SlotIndex);
            App.SaveDataManager?.Load();
            m_selectedSlotIndex = slotView.SlotIndex;
            RefreshAllSlots();

            if (m_enterLobbyImmediatelyAfterProfileCreated)
            {
                TryEnterLobby();
            }
        }

        public void HandleSlotPointerEntered(SaveSelectSlotView slotView)
        {
            if (HasPendingDeleteRequest())
            {
                return;
            }

            m_hoveredSlotIndex = slotView != null ? slotView.SlotIndex : -1;
            ApplySlotInteractionState();
        }

        public void HandleSlotPointerExited(SaveSelectSlotView slotView)
        {
            if (HasPendingDeleteRequest())
            {
                return;
            }

            if (slotView != null && m_hoveredSlotIndex == slotView.SlotIndex)
            {
                m_hoveredSlotIndex = -1;
            }

            ApplySlotInteractionState();
        }

        public void HandleDeleteButtonClicked(SaveSelectSlotView slotView)
        {
            if (slotView == null || !slotView.HasSaveData)
            {
                return;
            }

            m_pendingDeleteSlotIndex = slotView.SlotIndex;
            ApplySlotInteractionState();
        }

        public void HandleDeleteConfirmed(SaveSelectSlotView slotView)
        {
            if (slotView == null || m_pendingDeleteSlotIndex != slotView.SlotIndex)
            {
                return;
            }

            m_saveSlotSaveService.Delete(slotView.SlotIndex);
            m_rankRecordSaveService.Delete(slotView.SlotIndex);
            if (m_selectedSlotIndex == slotView.SlotIndex)
            {
                m_selectedSlotIndex = -1;
            }

            if (SaveSlotSelectionState.ActiveSlotIndex == slotView.SlotIndex)
            {
                SaveSlotSelectionState.ClearActiveSlot();
                App.SaveDataManager?.Load();
            }

            m_hoveredSlotIndex = -1;
            m_pendingDeleteSlotIndex = -1;
            RefreshAllSlots();
        }

        public void HandleDeleteCancelled(SaveSelectSlotView slotView)
        {
            if (slotView == null || m_pendingDeleteSlotIndex != slotView.SlotIndex)
            {
                return;
            }

            m_pendingDeleteSlotIndex = -1;
            ApplySlotInteractionState();
        }

        public void HandleBackAction()
        {
            if (TryCancelPendingDelete())
            {
                return;
            }

            if (TryCloseOpenNameInput())
            {
                return;
            }

            ReturnToMainScene();
        }

        private void ValidateSlotViews()
        {
            if (m_slotViews == null || m_slotViews.Length != k_expectedSlotCount)
            {
                throw new InvalidOperationException(string.Format("SaveSelectSceneController: m_slotViews must contain exactly {0} entries.", k_expectedSlotCount));
            }

            for (int i = 0; i < m_slotViews.Length; i++)
            {
                if (m_slotViews[i] == null)
                {
                    throw new InvalidOperationException(string.Format("SaveSelectSceneController: m_slotViews[{0}] is not assigned.", i));
                }
            }
        }

        private void BindSlotViews()
        {
            for (int i = 0; i < m_slotViews.Length; i++)
            {
                m_slotViews[i].Initialize(this, i + 1);
            }
        }

        private void RefreshAllSlots()
        {
            CloseOtherNameInputs(null);

            for (int i = 0; i < m_slotViews.Length; i++)
            {
                int slotIndex = i + 1;
                bool hasSaveData = m_saveSlotSaveService.Exists(slotIndex);
                bool isSelected = hasSaveData && slotIndex == m_selectedSlotIndex;
                string profileName = k_defaultProfileName;
                string progressText = k_emptyProgressText;
                string totalPlayTimeText = k_emptyTotalPlayTimeText;
                string createdDateText = string.Empty;

                if (hasSaveData)
                {
                    SaveData saveData = m_saveSlotSaveService.Load(slotIndex);
                    profileName = GetDisplayProfileName(saveData.ProfileName);
                    progressText = GetProgressText(saveData);
                    totalPlayTimeText = GetTotalPlayTimeText(saveData.TotalPlayTimeSeconds);
                    createdDateText = GetCreatedDateText(saveData.CreatedAtTicksUtc);
                }

                m_slotViews[i].Refresh(hasSaveData, isSelected, profileName, progressText, totalPlayTimeText, createdDateText);
            }

            ApplySlotInteractionState();
        }

        private void CloseOtherNameInputs(SaveSelectSlotView exceptSlotView)
        {
            for (int i = 0; i < m_slotViews.Length; i++)
            {
                SaveSelectSlotView slotView = m_slotViews[i];
                if (slotView == exceptSlotView || !slotView.IsNameInputOpen())
                {
                    continue;
                }

                slotView.HideNameInput();
            }
        }

        private void ApplySlotInteractionState()
        {
            bool isDeleteConfirmationVisible = HasPendingDeleteRequest();

            for (int i = 0; i < m_slotViews.Length; i++)
            {
                SaveSelectSlotView slotView = m_slotViews[i];
                int slotIndex = slotView.SlotIndex;
                bool isDeletePending = isDeleteConfirmationVisible && slotIndex == m_pendingDeleteSlotIndex;
                bool shouldShowDeleteButton = !isDeleteConfirmationVisible && slotView.HasSaveData && slotIndex == m_hoveredSlotIndex;

                slotView.SetDeleteConfirmationState(isDeletePending);
                slotView.SetDeleteButtonVisible(shouldShowDeleteButton);
            }
        }

        private bool HasPendingDeleteRequest()
        {
            return m_pendingDeleteSlotIndex > 0;
        }

        private bool TryCancelPendingDelete()
        {
            if (!HasPendingDeleteRequest())
            {
                return false;
            }

            for (int i = 0; i < m_slotViews.Length; i++)
            {
                SaveSelectSlotView slotView = m_slotViews[i];
                if (slotView == null || slotView.SlotIndex != m_pendingDeleteSlotIndex || !slotView.IsDeleteConfirmationOpen)
                {
                    continue;
                }

                HandleDeleteCancelled(slotView);
                return true;
            }

            m_pendingDeleteSlotIndex = -1;
            ApplySlotInteractionState();
            return true;
        }

        private bool TryCloseOpenNameInput()
        {
            for (int i = 0; i < m_slotViews.Length; i++)
            {
                SaveSelectSlotView slotView = m_slotViews[i];
                if (slotView == null || !slotView.IsNameInputOpen())
                {
                    continue;
                }

                slotView.HideNameInput();
                return true;
            }

            return false;
        }

        private void ReturnToMainScene()
        {
            if (App.SceneLoader == null)
            {
                KuLogger.LogError("SaveSelectSceneController: SceneLoader is missing.");
                return;
            }

            App.SceneLoader.Load(k_mainSceneName, string.Empty);
            App.GameStateManager?.TrySetState(GameState.Loading, this);
        }

        private void TryEnterLobby()
        {
            if (string.IsNullOrWhiteSpace(m_lobbySceneName))
            {
                KuLogger.LogError("SaveSelectSceneController: Lobby scene name is empty.");
                return;
            }

            if (App.SceneLoader == null)
            {
                KuLogger.LogError("SaveSelectSceneController: SceneLoader is missing.");
                return;
            }

            if (m_useLoading)
            {
                App.SceneLoader.Load(m_lobbySceneName, m_loadingSceneName);
                return;
            }

            App.SceneLoader.Load(m_lobbySceneName, string.Empty);
            App.GameStateManager?.TrySetState(GameState.Loading, this);
        }

        private bool IsBackInputPressedThisFrame()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return false;
            }

            return keyboard.escapeKey.wasPressedThisFrame;
        }

        private string GetDisplayProfileName(string profileName)
        {
            return string.IsNullOrWhiteSpace(profileName) ? k_defaultProfileName : profileName.Trim();
        }

        private string GetProgressText(SaveData saveData)
        {
            if (saveData == null)
            {
                return k_emptyProgressText;
            }

            int defeatedBossCount = GetDefeatedBossCount(saveData.PlayRecord);
            int progressPercent = Mathf.Clamp(Mathf.RoundToInt((float)defeatedBossCount / k_totalBossCount * 100.0f), 0, 100);
            return string.Format("{0}%", progressPercent);
        }

        private int GetDefeatedBossCount(PlayRecordSaveData playRecord)
        {
            if (playRecord == null || playRecord.DefeatedBossIds == null)
            {
                return 0;
            }

            HashSet<string> defeatedBossIds = new HashSet<string>(StringComparer.Ordinal);
            List<string> recordedBossIds = playRecord.DefeatedBossIds;
            for (int i = 0; i < recordedBossIds.Count; i++)
            {
                string bossId = recordedBossIds[i];
                if (string.IsNullOrWhiteSpace(bossId))
                {
                    continue;
                }

                defeatedBossIds.Add(bossId.Trim());
            }

            return Mathf.Clamp(defeatedBossIds.Count, 0, k_totalBossCount);
        }

        private string GetTotalPlayTimeText(int totalPlayTimeSeconds)
        {
            TimeSpan totalPlayTime = TimeSpan.FromSeconds(Mathf.Max(0, totalPlayTimeSeconds));
            int totalHours = Mathf.Max(0, (int)totalPlayTime.TotalHours);
            return string.Format("{0:00}:{1:00}:{2:00}", totalHours, totalPlayTime.Minutes, totalPlayTime.Seconds);
        }

        private string GetCreatedDateText(long createdAtTicksUtc)
        {
            if (createdAtTicksUtc <= 0L)
            {
                return string.Empty;
            }

            DateTime createdAtLocalTime = new DateTime(createdAtTicksUtc, DateTimeKind.Utc).ToLocalTime();
            return createdAtLocalTime.ToString("yyyy.MM.dd");
        }
    }
}
