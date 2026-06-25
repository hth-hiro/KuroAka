using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

namespace KuroAka
{
    public class LobbyRankSummaryView : MonoBehaviour
    {
        [Serializable]
        private class RecentRecordRowReferences
        {
            [SerializeField] private GameObject m_root;
            [SerializeField] private TextMeshProUGUI m_playedAtText;
            [SerializeField] private TextMeshProUGUI m_scoreText;
            [SerializeField] private TextMeshProUGUI m_gradeText;
            [SerializeField] private TextMeshProUGUI m_clearTimeText;

            public GameObject Root
            {
                get { return m_root; }
            }

            public TextMeshProUGUI PlayedAtText
            {
                get { return m_playedAtText; }
            }

            public TextMeshProUGUI ScoreText
            {
                get { return m_scoreText; }
            }

            public TextMeshProUGUI GradeText
            {
                get { return m_gradeText; }
            }

            public TextMeshProUGUI ClearTimeText
            {
                get { return m_clearTimeText; }
            }
        }

        private const string k_defaultStageId = "UnknownStage";
        private const string k_emptyScore = "-";
        private const string k_emptyGrade = "-";
        private const string k_emptyCount = "-";
        private const string k_emptyTime = "00:00:00";
        private const string k_emptyPlayedAt = "-";
        private const string k_playedAtFormat = "yyyy-MM-dd HH:mm";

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
        [Header("Recent Records")]
        [SerializeField] private int m_visibleRecentRecordCount = 5;
        [SerializeField] private RecentRecordRowReferences[] m_recentRecordRows;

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
            bool hasRecentRecord = m_rankSaveService.TryGetRecentRecords(stageId, out List<RankSavedRecordData> recentRecords, m_visibleRecentRecordCount);
            bool hasBestRecord = m_rankSaveService.TryGetBestRecord(stageId, out RankSavedRecordData bestRecord);

            if (hasBestRecord)
            {
                SetBestRecord(bestRecord);
                SetBestScore(bestRecord.TotalScore);
            }
            else
            {
                ClearBestRecord();
                ClearBestScore();
            }

            if (hasRecentRecord && recentRecords.Count > 0)
            {
                SetCurrentScore(recentRecords[0].TotalScore);
                RefreshRecentRecords(recentRecords);
                return;
            }

            ClearCurrentScore();
            ClearRecentRecords();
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

        private void RefreshRecentRecords(List<RankSavedRecordData> recentRecords)
        {
            if (m_recentRecordRows == null || m_recentRecordRows.Length == 0)
            {
                return;
            }

            int visibleCount = Mathf.Clamp(m_visibleRecentRecordCount, 0, m_recentRecordRows.Length);
            for (int i = 0; i < m_recentRecordRows.Length; i++)
            {
                RecentRecordRowReferences rowReferences = m_recentRecordRows[i];
                if (rowReferences == null)
                {
                    continue;
                }

                bool isVisible = i < visibleCount;
                if (rowReferences.Root != null)
                {
                    rowReferences.Root.SetActive(isVisible);
                }

                if (!isVisible)
                {
                    continue;
                }

                if (i < recentRecords.Count)
                {
                    SetRecentRecordRow(rowReferences, recentRecords[i]);
                    continue;
                }

                ClearRecentRecordRow(rowReferences);
            }
        }

        private void ClearRecentRecords()
        {
            if (m_recentRecordRows == null)
            {
                return;
            }

            int visibleCount = Mathf.Clamp(m_visibleRecentRecordCount, 0, m_recentRecordRows.Length);
            for (int i = 0; i < m_recentRecordRows.Length; i++)
            {
                RecentRecordRowReferences rowReferences = m_recentRecordRows[i];
                if (rowReferences == null)
                {
                    continue;
                }

                bool isVisible = i < visibleCount;
                if (rowReferences.Root != null)
                {
                    rowReferences.Root.SetActive(isVisible);
                }

                if (!isVisible)
                {
                    continue;
                }

                ClearRecentRecordRow(rowReferences);
            }
        }

        private void SetRecentRecordRow(RecentRecordRowReferences rowReferences, RankSavedRecordData record)
        {
            SetPlayedAt(rowReferences.PlayedAtText, record.PlayedAtUtc);
            SetScore(rowReferences.ScoreText, record.TotalScore);
            SetGrade(rowReferences.GradeText, record.Grade);
            SetTime(rowReferences.ClearTimeText, record.ClearTime);
        }

        private void ClearRecentRecordRow(RecentRecordRowReferences rowReferences)
        {
            SetPlayedAt(rowReferences.PlayedAtText, string.Empty);
            ClearScore(rowReferences.ScoreText);
            ClearGrade(rowReferences.GradeText);
            ClearTime(rowReferences.ClearTimeText);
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

        private void SetScore(TextMeshProUGUI text, int score)
        {
            if (text != null)
            {
                text.text = score.ToString("N0");
            }
        }

        private void ClearScore(TextMeshProUGUI text)
        {
            if (text != null)
            {
                text.text = k_emptyScore;
            }
        }

        private void SetPlayedAt(TextMeshProUGUI text, string playedAtUtc)
        {
            if (text == null)
            {
                return;
            }

            text.text = FormatPlayedAt(playedAtUtc);
        }

        private string FormatClearTime(float clearTime)
        {
            int totalSeconds = Mathf.Max(0, Mathf.FloorToInt(clearTime));
            int hours = totalSeconds / 3600;
            int minutes = (totalSeconds % 3600) / 60;
            int seconds = totalSeconds % 60;
            return string.Format("{0:00}:{1:00}:{2:00}", hours, minutes, seconds);
        }

        private string FormatPlayedAt(string playedAtUtc)
        {
            if (string.IsNullOrWhiteSpace(playedAtUtc))
            {
                return k_emptyPlayedAt;
            }

            if (!DateTime.TryParse(playedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime parsedDateTime))
            {
                return k_emptyPlayedAt;
            }

            return parsedDateTime.ToLocalTime().ToString(k_playedAtFormat, CultureInfo.InvariantCulture);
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
