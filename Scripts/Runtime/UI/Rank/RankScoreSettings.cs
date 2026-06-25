using UnityEngine;

namespace KuroAka
{
    [System.Serializable]
    public sealed class MetricGradeThresholds
    {
        [SerializeField] private int m_sThreshold = 100;
        [SerializeField] private int m_aThreshold = 50;
        [SerializeField] private int m_bThreshold = 10;
        [SerializeField] private bool m_lowerIsBetter;

        public MetricGradeThresholds()
        {
        }

        public MetricGradeThresholds(int sThreshold, int aThreshold, int bThreshold, bool lowerIsBetter)
        {
            m_sThreshold = sThreshold;
            m_aThreshold = aThreshold;
            m_bThreshold = bThreshold;
            m_lowerIsBetter = lowerIsBetter;
        }

        public int SThreshold
        {
            get { return m_sThreshold; }
        }

        public int AThreshold
        {
            get { return m_aThreshold; }
        }

        public int BThreshold
        {
            get { return m_bThreshold; }
        }

        public bool LowerIsBetter
        {
            get { return m_lowerIsBetter; }
        }
    }

    [CreateAssetMenu(fileName = "RankScoreSettings", menuName = "KuroAka/Rank Score Settings")]
    public class RankScoreSettings : ScriptableObject
    {
        [Header("Score Bonus")]
        [SerializeField] private int m_headshotScore = 150;
        [SerializeField] private int m_skillKillScore = 100;
        [SerializeField] private int m_aerialKillScore = 200;
        [SerializeField] private int m_comboMultiplier = 10;

        [Header("Penalty")]
        [SerializeField] private int m_hitPenalty = 50;
        [SerializeField] private int m_deathPenalty = 500;

        [Header("Time")]
        [SerializeField] private float m_targetClearTime = 120f;
        [SerializeField] private int m_timeBonusPerSecond = 10;

        [Header("Grade Threshold")]
        [SerializeField] private int m_sGradeThreshold = 5000;
        [SerializeField] private int m_aGradeThreshold = 3000;
        [SerializeField] private int m_bGradeThreshold = 1000;

        [Header("Metric Grade Thresholds")]
        [SerializeField] private MetricGradeThresholds m_totalScoreThresholds = new MetricGradeThresholds();
        [SerializeField] private MetricGradeThresholds m_headshotThresholds = new MetricGradeThresholds();
        [SerializeField] private MetricGradeThresholds m_skillKillThresholds = new MetricGradeThresholds();
        [SerializeField] private MetricGradeThresholds m_comboThresholds = new MetricGradeThresholds();
        [SerializeField] private MetricGradeThresholds m_aerialThresholds = new MetricGradeThresholds();
        [SerializeField] private MetricGradeThresholds m_clearTimeThresholds = new MetricGradeThresholds(60, 120, 180, true);

        [Header("Reward")]
        [SerializeField] private CurrencyType m_rewardCurrencyType = CurrencyType.WeaponUpgradeCurrency;
        [SerializeField] private int m_sReward = 1000;
        [SerializeField] private int m_aReward = 500;
        [SerializeField] private int m_bReward = 200;
        [SerializeField] private int m_cReward = 50;

        public int HeadshotScore
        {
            get { return m_headshotScore; }
        }

        public int SkillKillScore
        {
            get { return m_skillKillScore; }
        }

        public int AerialKillScore
        {
            get { return m_aerialKillScore; }
        }

        public int ComboMultiplier
        {
            get { return m_comboMultiplier; }
        }

        public int HitPenalty
        {
            get { return m_hitPenalty; }
        }

        public int DeathPenalty
        {
            get { return m_deathPenalty; }
        }

        public float TargetClearTime
        {
            get { return m_targetClearTime; }
        }

        public int TimeBonusPerSecond
        {
            get { return m_timeBonusPerSecond; }
        }

        public int SGradeThreshold
        {
            get { return m_sGradeThreshold; }
        }

        public int AGradeThreshold
        {
            get { return m_aGradeThreshold; }
        }

        public int BGradeThreshold
        {
            get { return m_bGradeThreshold; }
        }

        public CurrencyType RewardCurrencyType
        {
            get { return m_rewardCurrencyType; }
        }

        public MetricGradeThresholds TotalScoreThresholds
        {
            get { return m_totalScoreThresholds; }
        }

        public MetricGradeThresholds HeadshotThresholds
        {
            get { return m_headshotThresholds; }
        }

        public MetricGradeThresholds SkillKillThresholds
        {
            get { return m_skillKillThresholds; }
        }

        public MetricGradeThresholds ComboThresholds
        {
            get { return m_comboThresholds; }
        }

        public MetricGradeThresholds AerialThresholds
        {
            get { return m_aerialThresholds; }
        }

        public MetricGradeThresholds ClearTimeThresholds
        {
            get { return m_clearTimeThresholds; }
        }

        public int SReward
        {
            get { return m_sReward; }
        }

        public int AReward
        {
            get { return m_aReward; }
        }

        public int BReward
        {
            get { return m_bReward; }
        }

        public int CReward
        {
            get { return m_cReward; }
        }

        public RankGrade EvaluateMetricGrade(MetricGradeThresholds thresholds, int value)
        {
            if (thresholds == null)
            {
                return RankGrade.C;
            }

            if (thresholds.LowerIsBetter)
            {
                if (value <= 0)
                {
                    return RankGrade.C;
                }

                if (value <= thresholds.SThreshold)
                {
                    return RankGrade.S;
                }

                if (value <= thresholds.AThreshold)
                {
                    return RankGrade.A;
                }

                if (value <= thresholds.BThreshold)
                {
                    return RankGrade.B;
                }

                return RankGrade.C;
            }

            if (value >= thresholds.SThreshold)
            {
                return RankGrade.S;
            }

            if (value >= thresholds.AThreshold)
            {
                return RankGrade.A;
            }

            if (value >= thresholds.BThreshold)
            {
                return RankGrade.B;
            }

            return RankGrade.C;
        }

        public RankGrade EvaluateMetricGrade(MetricGradeThresholds thresholds, float value)
        {
            int roundedValue = Mathf.RoundToInt(value);
            return EvaluateMetricGrade(thresholds, roundedValue);
        }
    }
}
