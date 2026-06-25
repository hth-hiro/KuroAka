using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KuroAka
{
    public class SaveSelectSlotView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const string k_emptyProfileLabel = "Empty Slot";
        private const string k_emptyProgressLabel = "0%";
        private const string k_emptyPlayTimeLabel = "00:00:00";
        private const string k_dateTextName = "DateText";
        private const string k_titleTextName = "TitleText";
        private const string k_nameTextName = "NameText";
        private const string k_progressTextName = "ProgressText";
        private const string k_totalTimeTextName = "TotalTimeText";
        private const string k_deleteButtonName = "DeleteButton";
        private const string k_slotDataName = "SlotData";
        private const string k_confirmRootName = "Confirm";
        private const string k_confirmButtonName = "ConfirmButton";
        private const string k_cancelButtonName = "CancelButton";
        private const float k_dateTextVerticalOffset = -44.0f;

        private static readonly Color k_selectedSlotColor = new Color(1.0f, 0.9f, 0.5f, 1.0f);
        private static readonly Color k_unselectedSlotColor = Color.white;

        [SerializeField] private Button m_slotButton;
        [SerializeField] private Button m_deleteButton;
        [SerializeField] private Button m_confirmDeleteButton;
        [SerializeField] private Button m_cancelDeleteButton;
        [SerializeField] private TMP_InputField m_nameInputField;
        [SerializeField] private TMP_Text m_profileNameText;
        [SerializeField] private TMP_Text m_progressText;
        [SerializeField] private TMP_Text m_totalTimeText;
        [SerializeField] private TMP_Text m_dateText;
        [SerializeField] private Image m_slotBackgroundImage;
        [SerializeField] private GameObject m_slotData;
        [SerializeField] private GameObject m_deleteConfirmRoot;
        [SerializeField] private string m_deleteConfirmMessage = "\uC815\uB9D0 \uC0AD\uC81C\uD558\uC2DC\uACA0\uC2B5\uB2C8\uAE4C?";

        private SaveSelectSceneController m_sceneController;
        private EventTrigger m_deleteButtonEventTrigger;
        private bool m_hasSaveData;
        private bool m_isSelected;
        private bool m_isDeletePending;
        private int m_slotIndex;
        private string m_currentProfileLabel = k_emptyProfileLabel;

        public bool HasSaveData
        {
            get { return m_hasSaveData; }
        }

        public int SlotIndex
        {
            get { return m_slotIndex; }
        }

        public bool IsDeleteConfirmationOpen
        {
            get { return m_isDeletePending; }
        }

        private void Awake()
        {
            CacheReferences();
            ConfigureDeleteButtonVisualState(m_deleteButton);
            ConfigureDeleteButtonVisualState(m_confirmDeleteButton);
            ConfigureDeleteButtonVisualState(m_cancelDeleteButton);
            RegisterDeleteButtonPointerEvents();
            HideNameInput();
            SetDeleteButtonVisible(false);
            SetDeleteConfirmationVisible(false);
            SetSlotDataVisible(true);
            ApplySelectionVisual();
        }

        private void OnEnable()
        {
            m_slotButton.onClick.AddListener(HandleSlotButtonClicked);
            m_deleteButton.onClick.AddListener(HandleDeleteButtonClicked);
            m_confirmDeleteButton.onClick.AddListener(HandleConfirmDeleteButtonClicked);
            m_cancelDeleteButton.onClick.AddListener(HandleCancelDeleteButtonClicked);
            m_nameInputField.onSubmit.AddListener(HandleNameSubmitted);
        }

        private void OnDisable()
        {
            m_slotButton.onClick.RemoveListener(HandleSlotButtonClicked);
            m_deleteButton.onClick.RemoveListener(HandleDeleteButtonClicked);
            m_confirmDeleteButton.onClick.RemoveListener(HandleConfirmDeleteButtonClicked);
            m_cancelDeleteButton.onClick.RemoveListener(HandleCancelDeleteButtonClicked);
            m_nameInputField.onSubmit.RemoveListener(HandleNameSubmitted);
        }

        public void Initialize(SaveSelectSceneController sceneController, int slotIndex)
        {
            m_sceneController = sceneController;
            m_slotIndex = slotIndex;
        }

        public void Refresh(bool hasSaveData, bool isSelected, string profileName, string progressText, string totalPlayTimeText, string createdDateText)
        {
            m_hasSaveData = hasSaveData;
            m_isSelected = isSelected;
            m_currentProfileLabel = hasSaveData ? profileName : k_emptyProfileLabel;
            m_profileNameText.text = m_currentProfileLabel;
            m_progressText.text = hasSaveData ? progressText : k_emptyProgressLabel;
            m_totalTimeText.text = hasSaveData ? totalPlayTimeText : k_emptyPlayTimeLabel;
            m_dateText.text = hasSaveData ? createdDateText : string.Empty;
            SetSlotDataVisible(m_hasSaveData && !m_isDeletePending);
            ApplySelectionVisual();
            HideNameInput();
        }

        public void ShowNameInput()
        {
            m_nameInputField.gameObject.SetActive(true);
            m_nameInputField.text = string.Empty;
            m_nameInputField.ActivateInputField();
            m_nameInputField.Select();
        }

        public void HideNameInput()
        {
            m_nameInputField.gameObject.SetActive(false);
        }

        public bool IsNameInputOpen()
        {
            return m_nameInputField.gameObject.activeSelf;
        }

        public void CancelDeleteConfirmation()
        {
            SetDeleteConfirmationState(false);
        }

        public void SetDeleteButtonVisible(bool isVisible)
        {
            bool canShowDeleteButton = isVisible && m_hasSaveData && !m_isDeletePending;
            m_deleteButton.gameObject.SetActive(canShowDeleteButton);
        }

        public void SetDeleteConfirmationState(bool isPending)
        {
            m_isDeletePending = isPending;
            SetDeleteButtonVisible(false);
            SetDeleteConfirmationVisible(isPending);
            SetSlotDataVisible(m_hasSaveData && !isPending);
            m_profileNameText.text = isPending ? m_deleteConfirmMessage : m_currentProfileLabel;

            if (isPending)
            {
                HideNameInput();
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            m_sceneController.HandleSlotPointerEntered(this);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (IsDeleteButtonPointerTarget(eventData))
            {
                return;
            }

            m_sceneController.HandleSlotPointerExited(this);
        }

        private void HandleSlotButtonClicked()
        {
            if (m_hasSaveData)
            {
                m_sceneController.HandleSavedSlotSelected(this);
                return;
            }

            m_sceneController.HandleEmptySlotSelected(this);
        }

        private void HandleDeleteButtonClicked()
        {
            ClearSelectedUiObject();
            m_sceneController.HandleDeleteButtonClicked(this);
        }

        private void HandleConfirmDeleteButtonClicked()
        {
            ClearSelectedUiObject();
            m_sceneController.HandleDeleteConfirmed(this);
        }

        private void HandleCancelDeleteButtonClicked()
        {
            ClearSelectedUiObject();
            m_sceneController.HandleDeleteCancelled(this);
        }

        private void HandleNameSubmitted(string profileName)
        {
            m_sceneController.HandleProfileNameSubmitted(this, profileName);
        }

        private void CacheReferences()
        {
            if (m_slotButton == null)
            {
                m_slotButton = GetComponent<Button>();
            }

            if (m_deleteButton == null)
            {
                Transform deleteButtonTransform = transform.Find(k_deleteButtonName);
                if (deleteButtonTransform != null)
                {
                    m_deleteButton = deleteButtonTransform.GetComponent<Button>();
                }
            }

            if (m_slotBackgroundImage == null)
            {
                m_slotBackgroundImage = m_slotButton != null ? m_slotButton.targetGraphic as Image : GetComponent<Image>();
            }

            if (m_nameInputField == null)
            {
                m_nameInputField = GetComponentInChildren<TMP_InputField>(true);
            }

            TMP_Text[] textComponents = GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < textComponents.Length; i++)
            {
                TMP_Text textComponent = textComponents[i];
                if (textComponent == null)
                {
                    continue;
                }

                if (m_profileNameText == null && (textComponent.gameObject.name == k_nameTextName || textComponent.gameObject.name == k_titleTextName))
                {
                    m_profileNameText = textComponent;
                    continue;
                }

                if (m_progressText == null && textComponent.gameObject.name == k_progressTextName)
                {
                    m_progressText = textComponent;
                    continue;
                }

                if (m_totalTimeText == null && textComponent.gameObject.name == k_totalTimeTextName)
                {
                    m_totalTimeText = textComponent;
                    continue;
                }

                if (m_dateText == null && textComponent.gameObject.name == k_dateTextName)
                {
                    m_dateText = textComponent;
                }
            }

            if (m_slotData == null)
            {
                Transform slotDataTransform = transform.Find(k_slotDataName);
                if (slotDataTransform != null)
                {
                    m_slotData = slotDataTransform.gameObject;
                }
            }

            if (m_deleteConfirmRoot == null)
            {
                Transform deleteConfirmRootTransform = transform.Find(k_confirmRootName);
                if (deleteConfirmRootTransform != null)
                {
                    m_deleteConfirmRoot = deleteConfirmRootTransform.gameObject;
                }
            }

            if (m_confirmDeleteButton == null && m_deleteConfirmRoot != null)
            {
                Transform confirmDeleteButtonTransform = m_deleteConfirmRoot.transform.Find(k_confirmButtonName);
                if (confirmDeleteButtonTransform != null)
                {
                    m_confirmDeleteButton = confirmDeleteButtonTransform.GetComponent<Button>();
                }
            }

            if (m_cancelDeleteButton == null && m_deleteConfirmRoot != null)
            {
                Transform cancelDeleteButtonTransform = m_deleteConfirmRoot.transform.Find(k_cancelButtonName);
                if (cancelDeleteButtonTransform != null)
                {
                    m_cancelDeleteButton = cancelDeleteButtonTransform.GetComponent<Button>();
                }
            }

            EnsureDateText();
        }

        private void ConfigureDeleteButtonVisualState(Button button)
        {
            ColorBlock colors = button.colors;
            colors.highlightedColor = colors.normalColor;
            colors.pressedColor = colors.normalColor;
            colors.selectedColor = colors.normalColor;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
        }

        private void RegisterDeleteButtonPointerEvents()
        {
            m_deleteButtonEventTrigger = m_deleteButton.GetComponent<EventTrigger>();
            if (m_deleteButtonEventTrigger == null)
            {
                m_deleteButtonEventTrigger = m_deleteButton.gameObject.AddComponent<EventTrigger>();
            }

            AddDeleteButtonEventTrigger(EventTriggerType.PointerEnter, HandleDeleteButtonPointerEntered);
            AddDeleteButtonEventTrigger(EventTriggerType.PointerExit, HandleDeleteButtonPointerExited);
        }

        private void AddDeleteButtonEventTrigger(EventTriggerType eventTriggerType, UnityEngine.Events.UnityAction<BaseEventData> callback)
        {
            EventTrigger.Entry entry = new EventTrigger.Entry();
            entry.eventID = eventTriggerType;
            entry.callback.AddListener(callback);
            m_deleteButtonEventTrigger.triggers.Add(entry);
        }

        private void HandleDeleteButtonPointerEntered(BaseEventData eventData)
        {
            m_sceneController.HandleSlotPointerEntered(this);
        }

        private void HandleDeleteButtonPointerExited(BaseEventData eventData)
        {
            PointerEventData pointerEventData = eventData as PointerEventData;
            if (IsSlotPointerTarget(pointerEventData))
            {
                return;
            }

            m_sceneController.HandleSlotPointerExited(this);
        }

        private bool IsDeleteButtonPointerTarget(PointerEventData eventData)
        {
            if (eventData == null || eventData.pointerEnter == null)
            {
                return false;
            }

            Transform pointerTargetTransform = eventData.pointerEnter.transform;
            return pointerTargetTransform == m_deleteButton.transform || pointerTargetTransform.IsChildOf(m_deleteButton.transform);
        }

        private bool IsSlotPointerTarget(PointerEventData eventData)
        {
            if (eventData == null || eventData.pointerEnter == null)
            {
                return false;
            }

            Transform pointerTargetTransform = eventData.pointerEnter.transform;
            return pointerTargetTransform == transform || pointerTargetTransform.IsChildOf(transform);
        }

        private void ClearSelectedUiObject()
        {
            if (EventSystem.current == null)
            {
                return;
            }

            EventSystem.current.SetSelectedGameObject(null);
        }

        private void SetDeleteConfirmationVisible(bool isVisible)
        {
            m_deleteConfirmRoot.SetActive(isVisible);
        }

        private void SetSlotDataVisible(bool isVisible)
        {
            m_slotData.SetActive(isVisible);
        }

        private void EnsureDateText()
        {
            if (m_dateText != null || m_totalTimeText == null)
            {
                return;
            }

            GameObject dateTextObject = Object.Instantiate(m_totalTimeText.gameObject, m_totalTimeText.transform.parent);
            dateTextObject.name = k_dateTextName;

            RectTransform totalTimeRectTransform = m_totalTimeText.rectTransform;
            RectTransform dateTextRectTransform = dateTextObject.GetComponent<RectTransform>();
            dateTextRectTransform.anchorMin = totalTimeRectTransform.anchorMin;
            dateTextRectTransform.anchorMax = totalTimeRectTransform.anchorMax;
            dateTextRectTransform.pivot = totalTimeRectTransform.pivot;
            dateTextRectTransform.sizeDelta = totalTimeRectTransform.sizeDelta;
            dateTextRectTransform.anchoredPosition = totalTimeRectTransform.anchoredPosition + new Vector2(0.0f, k_dateTextVerticalOffset);

            m_dateText = dateTextObject.GetComponent<TMP_Text>();
            m_dateText.text = string.Empty;
        }

        private void ApplySelectionVisual()
        {
            if (m_slotBackgroundImage == null)
            {
                return;
            }

            bool shouldHighlightSelection = m_isSelected && !m_hasSaveData;
            m_slotBackgroundImage.color = shouldHighlightSelection ? k_selectedSlotColor : k_unselectedSlotColor;
        }
    }
}
