using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KuroAka
{
    public class StageRankResultUI : MonoBehaviour
    {
        private enum ReturnMode
        {
            Button,
            AnyKey,
            Auto,
        }

        [System.Serializable]
        private class RecordRowReferences
        {
            [SerializeField] private TextMeshProUGUI m_labelText;
            [SerializeField] private TextMeshProUGUI m_valueText;
            [SerializeField] private TextMeshProUGUI m_scoreText;

            public TextMeshProUGUI LabelText
            {
                get { return m_labelText; }
            }

            public TextMeshProUGUI ValueText
            {
                get { return m_valueText; }
            }

            public TextMeshProUGUI ScoreText
            {
                get { return m_scoreText; }
            }
        }

        [System.Serializable]
        private class SummaryReferences
        {
            /*[SerializeField]*/ private GameObject m_panelRoot;
            [SerializeField] private TextMeshProUGUI m_gradeText;
            [SerializeField] private TextMeshProUGUI m_totalScoreText;
            /*[SerializeField]*/ private Image m_gradeBackground;

            public GameObject PanelRoot
            {
                get { return m_panelRoot; }
            }

            public TextMeshProUGUI GradeText
            {
                get { return m_gradeText; }
            }

            public TextMeshProUGUI TotalScoreText
            {
                get { return m_totalScoreText; }
            }

            public Image GradeBackground
            {
                get { return m_gradeBackground; }
            }
        }

        [System.Serializable]
        private class ConditionRowReferences
        {
            /*[SerializeField]*/ private GameObject m_rowRoot;
            /*[SerializeField]*/ private Image m_iconImage;
            /*[SerializeField]*/ private TextMeshProUGUI m_titleText;
            /*[SerializeField]*/ private TextMeshProUGUI m_statusText;
            /*[SerializeField]*/ private Image m_backgroundImage;

            public GameObject RowRoot
            {
                get { return m_rowRoot; }
            }

            public Image IconImage
            {
                get { return m_iconImage; }
            }

            public TextMeshProUGUI TitleText
            {
                get { return m_titleText; }
            }

            public TextMeshProUGUI StatusText
            {
                get { return m_statusText; }
            }

            public Image BackgroundImage
            {
                get { return m_backgroundImage; }
            }
        }

        [System.Serializable]
        private class ConditionReferences
        {
            /*[SerializeField] */private ConditionRowReferences[] m_conditionRows;
            /*[SerializeField] */private Sprite m_successSprite;
            /*[SerializeField] */private Sprite m_failSprite;

            public ConditionRowReferences[] ConditionRows
            {
                get { return m_conditionRows; }
            }

            public Sprite SuccessSprite
            {
                get { return m_successSprite; }
            }

            public Sprite FailSprite
            {
                get { return m_failSprite; }
            }
        }

        [System.Serializable]
        private class StyleReferences
        {
            [SerializeField] private Color m_sColor = new Color(0.28773582f, 0.2893202f, 1f, 1f);
            [SerializeField] private Color m_aColor = new Color(0.9716981f, 0.33459416f, 0.87008053f, 1f);
            [SerializeField] private Color m_bColor = new Color(1f, 0.8260877f, 0f, 1f);
            [SerializeField] private Color m_cColor = new Color(0.5f, 0.5f, 0.5f, 1f);
            [SerializeField] private Color m_defaultGradeColor = Color.white;
            [SerializeField] private Color m_successColor = Color.white;
            [SerializeField] private Color m_failColor = Color.gray;
            [SerializeField] private Color m_defaultConditionColor = Color.white;

            public Color SColor
            {
                get { return m_sColor; }
            }

            public Color AColor
            {
                get { return m_aColor; }
            }

            public Color BColor
            {
                get { return m_bColor; }
            }

            public Color CColor
            {
                get { return m_cColor; }
            }

            public Color DefaultGradeColor
            {
                get { return m_defaultGradeColor; }
            }

            public Color SuccessColor
            {
                get { return m_successColor; }
            }

            public Color FailColor
            {
                get { return m_failColor; }
            }

            public Color DefaultConditionColor
            {
                get { return m_defaultConditionColor; }
            }
        }

        private const string k_headshotLabel = "\uD5E4\uB4DC\uC0F7";
        private const string k_skillKillLabel = "\uC2A4\uD0AC \uD0AC";
        private const string k_comboLabel = "\uC5F0\uC18D \uCC98\uCE58";
        private const string k_aerialLabel = "\uACF5\uC911 \uCC98\uCE58";
        private const string k_clearTimeLabel = "\uC18C\uC694 \uC2DC\uAC04";
        private const string k_defaultLobbySceneName = "TestLobby";
        private const string k_defaultLoadingScene = "TempLoadingScene";

        [Header("HeadShot")]
        [SerializeField] private RecordRowReferences m_headShot;
        [Header("Skill")]
        [SerializeField] private RecordRowReferences m_skill;
        [Header("Combo")]
        [SerializeField] private RecordRowReferences m_combo;
        [Header("Aerial")]
        [SerializeField] private RecordRowReferences m_aerial;
        [Header("ClearTime")]
        [SerializeField] private RecordRowReferences m_clearTime;
        [Header("Summary")]
        [SerializeField] private SummaryReferences m_summary;
        //[Header("Conditions")]
        /*[SerializeField] */private ConditionReferences m_conditions;
        [Header("Return")]
        [SerializeField] private Button m_returnToLobbyButton;
        [SerializeField] private string m_lobbySceneName = k_defaultLobbySceneName;
        [SerializeField] private string m_loadingSceneName = k_defaultLoadingScene;
        [SerializeField] private ReturnMode m_returnMode = ReturnMode.Button;
        [SerializeField] private float m_autoReturnDelay = 3f;
        [Header("Style")]
        [SerializeField] private StyleReferences m_style;

        private bool m_isShowing;
        private bool m_isReturningToLobby;
        private float m_showTime;
        private int m_showFrameCount;

        private void Awake()
        {
            BindReturnButton();
        }

        private void OnEnable()
        {
            BindReturnButton();
        }

        private void OnDisable()
        {
            UnbindReturnButton();
        }

        private void Update()
        {
            if (!m_isShowing || m_isReturningToLobby)
            {
                return;
            }

            if (m_returnMode == ReturnMode.AnyKey)
            {
                // Keep this mode available for quick switching in the Inspector.
                if (Time.frameCount > m_showFrameCount && Input.anyKeyDown)
                {
                    ReturnToLobby();
                }

                return;
            }

            if (m_returnMode != ReturnMode.Auto)
            {
                return;
            }

            // Keep this mode available for quick switching in the Inspector.
            if (Time.unscaledTime - m_showTime >= Mathf.Max(0f, m_autoReturnDelay))
            {
                ReturnToLobby();
            }
        }

        public void Show(RankResult result)
        {
            Show(result, null, null);
        }

        public void Show(RankResult result, string[] conditionTitles, bool[] conditionResults)
        {
            Clear();

            if (result != null)
            {
                SetRecordArea(result.OriginalRecord);
                SetSummaryArea(result);
            }

            SetConditionArea(conditionTitles, conditionResults);
            ShowPanelRoot();
            BeginReturnFlow();
        }

        public void Hide()
        {
            m_isShowing = false;
            m_isReturningToLobby = false;

            if (m_summary != null && m_summary.PanelRoot != null)
            {
                m_summary.PanelRoot.SetActive(false);
                return;
            }

            gameObject.SetActive(false);
        }

        public void Clear()
        {
            SetRecordRow(m_headShot, string.Empty, string.Empty, string.Empty);
            SetRecordRow(m_skill, string.Empty, string.Empty, string.Empty);
            SetRecordRow(m_combo, string.Empty, string.Empty, string.Empty);
            SetRecordRow(m_aerial, string.Empty, string.Empty, string.Empty);
            SetRecordRow(m_clearTime, string.Empty, string.Empty, string.Empty);

            if (m_summary != null)
            {
                if (m_summary.GradeText != null)
                {
                    m_summary.GradeText.text = string.Empty;
                }

                if (m_summary.TotalScoreText != null)
                {
                    m_summary.TotalScoreText.text = string.Empty;
                }
            }

            ClearConditionRows();
        }

        public void OnClickReturnToLobby()
        {
            if (m_returnMode != ReturnMode.Button)
            {
                return;
            }

            ReturnToLobby();
        }

        private void SetRecordArea(RankRecord record)
        {
            if (record == null)
            {
                return;
            }

            SetRecordRow(m_headShot, k_headshotLabel, string.Format("{0} Kill", record.HeadshotKills), string.Empty);
            SetRecordRow(m_skill, k_skillKillLabel, string.Format("{0} Kill", record.SkillKills), string.Empty);
            SetRecordRow(m_combo, k_comboLabel, string.Format("{0} Combo", record.MaxCombo), string.Empty);
            SetRecordRow(m_aerial, k_aerialLabel, string.Format("{0} Kill", record.AerialKills), string.Empty);
            SetRecordRow(m_clearTime, k_clearTimeLabel, FormatTime(record.ClearTime), string.Empty);
        }

        private void SetSummaryArea(RankResult result)
        {
            if (m_summary == null)
            {
                return;
            }

            if (m_summary.GradeText != null)
            {
                m_summary.GradeText.text = result.Grade.ToString();
            }

            if (m_summary.TotalScoreText != null)
            {
                m_summary.TotalScoreText.text = result.TotalScore.ToString("N0");
            }

            if (m_summary.GradeBackground != null)
            {
                m_summary.GradeBackground.color = GetGradeColor(result.Grade);
            }
        }

        private void SetConditionArea(string[] conditionTitles, bool[] conditionResults)
        {
            if (!HasConditionReferences())
            {
                return;
            }

            if (conditionTitles == null || conditionResults == null)
            {
                ClearConditionRows();
                return;
            }

            int displayCount = Mathf.Min(m_conditions.ConditionRows.Length, conditionTitles.Length, conditionResults.Length);

            for (int i = 0; i < displayCount; i++)
            {
                SetConditionRow(m_conditions.ConditionRows[i], conditionTitles[i], conditionResults[i]);
            }

            for (int i = displayCount; i < m_conditions.ConditionRows.Length; i++)
            {
                ClearConditionRow(m_conditions.ConditionRows[i]);
            }
        }

        private void SetRecordRow(RecordRowReferences recordRow, string label, string value, string score)
        {
            if (recordRow == null)
            {
                return;
            }

            if (recordRow.LabelText != null)
            {
                recordRow.LabelText.text = label;
            }

            if (recordRow.ValueText != null)
            {
                recordRow.ValueText.text = value;
            }

            if (recordRow.ScoreText != null)
            {
                recordRow.ScoreText.text = score;
            }
        }

        private void SetConditionRow(ConditionRowReferences conditionRow, string title, bool isSuccess)
        {
            if (conditionRow == null)
            {
                return;
            }

            if (conditionRow.RowRoot != null)
            {
                conditionRow.RowRoot.SetActive(true);
            }

            if (conditionRow.TitleText != null)
            {
                conditionRow.TitleText.text = title;
            }

            if (conditionRow.StatusText != null)
            {
                conditionRow.StatusText.text = isSuccess ? "SUCCESS" : "FAIL";
            }

            if (conditionRow.IconImage != null)
            {
                conditionRow.IconImage.sprite = isSuccess ? m_conditions.SuccessSprite : m_conditions.FailSprite;
                conditionRow.IconImage.color = isSuccess ? m_style.SuccessColor : m_style.FailColor;
            }

            if (conditionRow.BackgroundImage != null)
            {
                conditionRow.BackgroundImage.color = isSuccess ? m_style.SuccessColor : m_style.FailColor;
            }
        }

        private void ClearConditionRows()
        {
            if (!HasConditionReferences())
            {
                return;
            }

            for (int i = 0; i < m_conditions.ConditionRows.Length; i++)
            {
                ClearConditionRow(m_conditions.ConditionRows[i]);
            }
        }

        private void ClearConditionRow(ConditionRowReferences conditionRow)
        {
            if (conditionRow == null)
            {
                return;
            }

            if (conditionRow.RowRoot != null)
            {
                conditionRow.RowRoot.SetActive(false);
            }

            if (conditionRow.TitleText != null)
            {
                conditionRow.TitleText.text = string.Empty;
            }

            if (conditionRow.StatusText != null)
            {
                conditionRow.StatusText.text = string.Empty;
            }

            if (conditionRow.IconImage != null)
            {
                conditionRow.IconImage.sprite = null;
                conditionRow.IconImage.color = m_style.DefaultConditionColor;
            }

            if (conditionRow.BackgroundImage != null)
            {
                conditionRow.BackgroundImage.color = m_style.DefaultConditionColor;
            }
        }

        private void BindReturnButton()
        {
            if (m_returnToLobbyButton == null)
            {
                return;
            }

            m_returnToLobbyButton.onClick.RemoveListener(OnClickReturnToLobby);
            m_returnToLobbyButton.onClick.AddListener(OnClickReturnToLobby);
        }

        private void UnbindReturnButton()
        {
            if (m_returnToLobbyButton == null)
            {
                return;
            }

            m_returnToLobbyButton.onClick.RemoveListener(OnClickReturnToLobby);
        }

        private void BeginReturnFlow()
        {
            m_isShowing = true;
            m_isReturningToLobby = false;
            m_showTime = Time.unscaledTime;
            m_showFrameCount = Time.frameCount;

            if (m_returnToLobbyButton == null)
            {
                return;
            }

            bool isButtonMode = m_returnMode == ReturnMode.Button;
            m_returnToLobbyButton.gameObject.SetActive(isButtonMode);
            m_returnToLobbyButton.interactable = isButtonMode;
        }

        private void ReturnToLobby()
        {
            if (m_isReturningToLobby)
            {
                return;
            }

            m_isReturningToLobby = true;
            Hide();

            string lobbySceneName = GetLobbySceneName();
            App.SceneLoader?.Load(lobbySceneName, m_loadingSceneName);
        }

        private string GetLobbySceneName()
        {
            if (string.IsNullOrWhiteSpace(m_lobbySceneName))
            {
                return k_defaultLobbySceneName;
            }

            return m_lobbySceneName.Trim();
        }

        private string FormatTime(float seconds)
        {
            int totalSeconds = Mathf.Max(0, Mathf.FloorToInt(seconds));
            int hours = totalSeconds / 3600;
            int minutes = (totalSeconds % 3600) / 60;
            int remainSeconds = totalSeconds % 60;
            return string.Format("{0:00}:{1:00}:{2:00}", hours, minutes, remainSeconds);
        }

        private Color GetGradeColor(RankGrade grade)
        {
            switch (grade)
            {
                case RankGrade.S:
                    return m_style.SColor;
                case RankGrade.A:
                    return m_style.AColor;
                case RankGrade.B:
                    return m_style.BColor;
                default:
                    return m_style.CColor;
            }
        }

        private void ShowPanelRoot()
        {
            if (m_summary != null && m_summary.PanelRoot != null)
            {
                m_summary.PanelRoot.SetActive(true);
                return;
            }

            gameObject.SetActive(true);
        }

        private bool HasConditionReferences()
        {
            if (m_conditions == null)
            {
                return false;
            }

            if (m_conditions.ConditionRows == null || m_conditions.ConditionRows.Length == 0)
            {
                return false;
            }

            return true;
        }
    }
}