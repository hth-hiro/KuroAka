using System;
using TMPro;
using UnityEngine;

namespace KuroAka
{
    public class LobbyRankSummaryView : MonoBehaviour
    {
        private const string k_defaultStageId = "UnknownStage";
        private const string k_emptyScore = "-";
        private const string k_emptyGrade = "-";
        private const string k_emptyCount = "-";
        private const string k_emptyTime = "00:00:00";

        [SerializeField] private string m_stageId;
        [Header("Record")]
        [SerializeField] private TextMeshProUGUI m_recordHeadshotText;
        [SerializeField] private TextMeshProUGUI m_recordSkillText;
        [SerializeField] private TextMeshProUGUI m_recordComboText;
        [SerializeField] private TextMeshProUGUI m_recordAerialText;
        [SerializeField] private TextMeshProUGUI m_recordClearTimeText;
        [Header("Rank")]
        [SerializeField] private TextMeshProUGUI m_rankGradeText;
        [SerializeField] private TextMeshProUGUI m_currentScoreText;
        [SerializeField] private TextMeshProUGUI m_bestScoreText;

        private RankRecordSaveService m_rankSaveService;
        private string m_runtimeStageId;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            EnsureInitialized();
            Refresh();
        }

        public void SetStageId(string stageId)
        {
            EnsureInitialized();
            m_runtimeStageId = string.IsNullOrWhiteSpace(stageId) ? string.Empty : stageId.Trim();
            Refresh();
        }

        public void Refresh()
        {
            EnsureInitialized();

            string stageId = GetStageId();
            bool hasRecentRecord = m_rankSaveService.TryGetRecentRecord(stageId, out RankSavedRecordData recentRecord);
            bool hasBestRecord = m_rankSaveService.TryGetBestRecord(stageId, out RankSavedRecordData bestRecord);

            if (hasBestRecord)
            {
                SetBestRecord(bestRecord);
            }
            else
            {
                ClearBestRecord();
            }

            if (hasRecentRecord)
            {
                SetCurrentScore(recentRecord.TotalScore);
            }
            else
            {
                ClearCurrentScore();
            }

            if (!hasBestRecord)
            {
                ClearBestScore();
                return;
            }

            SetBestScore(bestRecord.TotalScore);
        }

        private void SetBestRecord(RankSavedRecordData record)
        {
            SetCount(m_recordHeadshotText, record.HeadshotKills);
            SetCount(m_recordSkillText, record.SkillKills);
            SetCount(m_recordComboText, record.MaxCombo);
            SetCount(m_recordAerialText, record.AerialKills);
            SetGrade(m_rankGradeText, record.Grade);
            SetTime(m_recordClearTimeText, record.ClearTime);
        }

        private void ClearBestRecord()
        {
            ClearCount(m_recordHeadshotText);
            ClearCount(m_recordSkillText);
            ClearCount(m_recordComboText);
            ClearCount(m_recordAerialText);
            ClearGrade(m_rankGradeText);
            ClearTime(m_recordClearTimeText);
        }

        private void SetCurrentScore(int score)
        {
            if (m_currentScoreText != null)
            {
                m_currentScoreText.text = score.ToString("N0");
            }
        }

        private void ClearCurrentScore()
        {
            if (m_currentScoreText != null)
            {
                m_currentScoreText.text = k_emptyScore;
            }
        }

        private void SetBestScore(int score)
        {
            if (m_bestScoreText != null)
            {
                m_bestScoreText.text = score.ToString("N0");
            }
        }

        private void ClearBestScore()
        {
            if (m_bestScoreText != null)
            {
                m_bestScoreText.text = k_emptyScore;
            }
        }

        private void SetCount(TextMeshProUGUI text, int value)
        {
            if (text != null)
            {
                text.text = value.ToString("N0");
            }
        }

        private void ClearCount(TextMeshProUGUI text)
        {
            if (text != null)
            {
                text.text = k_emptyCount;
            }
        }

        private void SetGrade(TextMeshProUGUI text, string grade)
        {
            if (text != null)
            {
                text.text = string.IsNullOrWhiteSpace(grade) ? k_emptyGrade : grade;
            }
        }

        private void ClearGrade(TextMeshProUGUI text)
        {
            if (text != null)
            {
                text.text = k_emptyGrade;
            }
        }

        private void SetTime(TextMeshProUGUI text, float clearTime)
        {
            if (text != null)
            {
                text.text = FormatClearTime(clearTime);
            }
        }

        private void ClearTime(TextMeshProUGUI text)
        {
            if (text != null)
            {
                text.text = k_emptyTime;
            }
        }

        private string FormatClearTime(float clearTime)
        {
            int totalSeconds = Mathf.Max(0, Mathf.FloorToInt(clearTime));
            int hours = totalSeconds / 3600;
            int minutes = (totalSeconds % 3600) / 60;
            int seconds = totalSeconds % 60;
            return string.Format("{0:00}:{1:00}:{2:00}", hours, minutes, seconds);
        }

        private string GetStageId()
        {
            if (!string.IsNullOrWhiteSpace(m_runtimeStageId))
            {
                return m_runtimeStageId.Trim();
            }

            if (!string.IsNullOrWhiteSpace(m_stageId))
            {
                return m_stageId.Trim();
            }

            return k_defaultStageId;
        }

        private void EnsureInitialized()
        {
            if (m_rankSaveService != null)
            {
                return;
            }

            m_rankSaveService = new RankRecordSaveService();
        }
    }
}