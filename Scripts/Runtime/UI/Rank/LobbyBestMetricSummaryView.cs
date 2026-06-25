using System;
using TMPro;
using UnityEngine;

namespace KuroAka
{
    public sealed class LobbyBestMetricSummaryView : MonoBehaviour
    {
        [Serializable]
        private enum MetricCardType
        {
            BestScore = 0,
            HeadshotKill = 1,
            SkillKill = 2,
            ComboKill = 3,
            AirshotKill = 4,
            Time = 5,
        }

        [Serializable]
        private sealed class MetricCardBinding
        {
            [SerializeField] private MetricCardType m_metricType;
            [SerializeField] private Transform m_card;

            private TextMeshProUGUI m_gradeText;
            private TextMeshProUGUI m_valueText;
            private TextMeshProUGUI m_labelText;

            public MetricCardType MetricType
            {
                get { return m_metricType; }
            }

            public TextMeshProUGUI GradeText
            {
                get { return m_gradeText; }
            }

            public TextMeshProUGUI ValueText
            {
                get { return m_valueText; }
            }

            public TextMeshProUGUI LabelText
            {
                get { return m_labelText; }
            }

            public void Cache()
            {
                if (m_card == null)
                {
                    return;
                }

                m_gradeText = m_card.Find("GradeText")?.GetComponent<TextMeshProUGUI>();
                m_valueText = m_card.Find("ValueText")?.GetComponent<TextMeshProUGUI>();
                m_labelText = m_card.Find("LabelText")?.GetComponent<TextMeshProUGUI>();
            }
        }

        private const string k_defaultStageId = "UnknownStage";
        private const string k_emptyValue = "-";
        private const string k_emptyGrade = "-";
        private static readonly Color s_defaultGradeColor = Color.white;

        [SerializeField] private string m_stageId;
        [SerializeField] private RankScoreSettings m_rankScoreSettings;
        [SerializeField] private MetricCardBinding[] m_metricCards;
        [Header("Grade Colors")]
        [SerializeField] private Color m_sGradeColor = new Color(0.28773582f, 0.2893202f, 1f, 1f);
        [SerializeField] private Color m_aGradeColor = new Color(0.9716981f, 0.33459416f, 0.87008053f, 1f);
        [SerializeField] private Color m_bGradeColor = new Color(1f, 0.8260877f, 0f, 1f);
        [SerializeField] private Color m_cGradeColor = new Color(0.5f, 0.5f, 0.5f, 1f);

        private readonly RankRecordSaveService m_rankSaveService = new RankRecordSaveService();
        private string m_runtimeStageId;

        private void Awake()
        {
            CacheRankCards();
        }

        private void CacheRankCards()
        {
            if (m_metricCards == null)
            {
                return;
            }

            for (int i = 0; i < m_metricCards.Length; i++)
            {
                m_metricCards[i].Cache();
            }
        }

        public void SetStageId(string stageId)
        {
            m_runtimeStageId = stageId;
            Refresh();
        }

        public void Refresh()
        {
            string stageId = GetStageId();
            bool hasBestRecord = m_rankSaveService.TryGetBestRecord(stageId, out RankSavedRecordData bestRecord);
            bool hasBestMetrics = m_rankSaveService.TryGetBestMetrics(stageId, out BestMetricSummaryData bestMetrics);
            if (!hasBestMetrics && !hasBestRecord)
            {
                ClearAllCards();
                return;
            }

            RefreshCards(bestRecord, bestMetrics);
        }

        private string GetStageId()
        {
            if (!string.IsNullOrWhiteSpace(m_runtimeStageId))
            {
                return m_runtimeStageId;
            }

            if (!string.IsNullOrWhiteSpace(m_stageId))
            {
                return m_stageId;
            }

            return k_defaultStageId;
        }

        private void RefreshCards(RankSavedRecordData bestRecord, BestMetricSummaryData bestMetrics)
        {
            MetricCardBinding[] metricCards = m_metricCards;
            if (metricCards == null)
            {
                return;
            }

            for (int i = 0; i < metricCards.Length; i++)
            {
                MetricCardBinding metricCard = metricCards[i];
                if (metricCard == null)
                {
                    continue;
                }

                RefreshCard(metricCard, bestRecord, bestMetrics);
            }
        }

        private void RefreshCard(MetricCardBinding metricCard, RankSavedRecordData bestRecord, BestMetricSummaryData bestMetrics)
        {
            SetLabel(metricCard);

            string gradeText;
            string valueText;
            GetMetricDisplay(metricCard.MetricType, bestRecord, bestMetrics, out gradeText, out valueText);

            TextMeshProUGUI gradeTextComponent = metricCard.GradeText;
            if (gradeTextComponent != null)
            {
                gradeTextComponent.text = gradeText;
                gradeTextComponent.color = GetGradeColor(gradeText);
            }

            TextMeshProUGUI valueTextComponent = metricCard.ValueText;
            if (valueTextComponent != null)
            {
                valueTextComponent.text = valueText;
            }
        }

        private void ClearAllCards()
        {
            MetricCardBinding[] metricCards = m_metricCards;
            if (metricCards == null)
            {
                return;
            }

            for (int i = 0; i < metricCards.Length; i++)
            {
                MetricCardBinding metricCard = metricCards[i];
                if (metricCard == null)
                {
                    continue;
                }

                SetLabel(metricCard);

                TextMeshProUGUI gradeTextComponent = metricCard.GradeText;
                if (gradeTextComponent != null)
                {
                    gradeTextComponent.text = k_emptyGrade;
                    gradeTextComponent.color = s_defaultGradeColor;
                }

                TextMeshProUGUI valueTextComponent = metricCard.ValueText;
                if (valueTextComponent != null)
                {
                    valueTextComponent.text = k_emptyValue;
                }
            }
        }

        private void SetLabel(MetricCardBinding metricCard)
        {
            TextMeshProUGUI labelTextComponent = metricCard.LabelText;
            if (labelTextComponent == null)
            {
                return;
            }

            labelTextComponent.text = GetDefaultLabel(metricCard.MetricType);
        }

        private void GetMetricDisplay(MetricCardType metricType, RankSavedRecordData bestRecord, BestMetricSummaryData bestMetrics, out string gradeText, out string valueText)
        {
            switch (metricType)
            {
                case MetricCardType.BestScore:
                    if (bestRecord != null)
                    {
                        valueText = bestRecord.TotalScore.ToString("N0");
                        gradeText = !string.IsNullOrWhiteSpace(bestRecord.Grade) ? bestRecord.Grade : k_emptyGrade;
                        return;
                    }

                    valueText = bestMetrics != null && bestMetrics.BestTotalScore > 0 ? bestMetrics.BestTotalScore.ToString("N0") : k_emptyValue;
                    gradeText = bestMetrics != null && !string.IsNullOrWhiteSpace(bestMetrics.BestTotalGrade) ? bestMetrics.BestTotalGrade : k_emptyGrade;
                    return;
                case MetricCardType.HeadshotKill:
                    valueText = bestMetrics != null && bestMetrics.BestHeadshotKills > 0 ? bestMetrics.BestHeadshotKills.ToString("N0") : k_emptyValue;
                    gradeText = EvaluateMetricGradeText(m_rankScoreSettings != null ? m_rankScoreSettings.HeadshotThresholds : null, bestMetrics != null ? bestMetrics.BestHeadshotKills : 0);
                    return;
                case MetricCardType.SkillKill:
                    valueText = bestMetrics != null && bestMetrics.BestSkillKills > 0 ? bestMetrics.BestSkillKills.ToString("N0") : k_emptyValue;
                    gradeText = EvaluateMetricGradeText(m_rankScoreSettings != null ? m_rankScoreSettings.SkillKillThresholds : null, bestMetrics != null ? bestMetrics.BestSkillKills : 0);
                    return;
                case MetricCardType.ComboKill:
                    valueText = bestMetrics != null && bestMetrics.BestMaxCombo > 0 ? bestMetrics.BestMaxCombo.ToString("N0") : k_emptyValue;
                    gradeText = EvaluateMetricGradeText(m_rankScoreSettings != null ? m_rankScoreSettings.ComboThresholds : null, bestMetrics != null ? bestMetrics.BestMaxCombo : 0);
                    return;
                case MetricCardType.AirshotKill:
                    valueText = bestMetrics != null && bestMetrics.BestAerialKills > 0 ? bestMetrics.BestAerialKills.ToString("N0") : k_emptyValue;
                    gradeText = EvaluateMetricGradeText(m_rankScoreSettings != null ? m_rankScoreSettings.AerialThresholds : null, bestMetrics != null ? bestMetrics.BestAerialKills : 0);
                    return;
                case MetricCardType.Time:
                    valueText = bestMetrics != null && bestMetrics.BestClearTime > 0f ? FormatClearTime(bestMetrics.BestClearTime) : k_emptyValue;
                    gradeText = EvaluateMetricGradeText(m_rankScoreSettings != null ? m_rankScoreSettings.ClearTimeThresholds : null, bestMetrics != null ? bestMetrics.BestClearTime : 0f);
                    return;
                default:
                    gradeText = k_emptyGrade;
                    valueText = k_emptyValue;
                    return;
            }
        }

        private string GetDefaultLabel(MetricCardType metricType)
        {
            switch (metricType)
            {
                case MetricCardType.BestScore:
                    return "Best Score";
                case MetricCardType.HeadshotKill:
                    return "Headshot Kill";
                case MetricCardType.SkillKill:
                    return "Skill Kill";
                case MetricCardType.ComboKill:
                    return "Combo Kill";
                case MetricCardType.AirshotKill:
                    return "Airshot Kill";
                case MetricCardType.Time:
                    return "Time";
                default:
                    return string.Empty;
            }
        }

        private string EvaluateMetricGradeText(MetricGradeThresholds thresholds, int value)
        {
            if (value <= 0 || m_rankScoreSettings == null)
            {
                return k_emptyGrade;
            }

            return m_rankScoreSettings.EvaluateMetricGrade(thresholds, value).ToString();
        }

        private string EvaluateMetricGradeText(MetricGradeThresholds thresholds, float value)
        {
            if (value <= 0f || m_rankScoreSettings == null)
            {
                return k_emptyGrade;
            }

            return m_rankScoreSettings.EvaluateMetricGrade(thresholds, value).ToString();
        }

        private Color GetGradeColor(string gradeText)
        {
            switch (gradeText)
            {
                case "S":
                    return m_sGradeColor;
                case "A":
                    return m_aGradeColor;
                case "B":
                    return m_bGradeColor;
                case "C":
                    return m_cGradeColor;
                default:
                    return s_defaultGradeColor;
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
    }
}
