using UnityEngine;

namespace KuroAka
{
    public class RankSystem : MonoBehaviour
    {
        private const int k_requiredHeadshotCount = 10;
        private const int k_allowedHitCount = 3;
        private const string k_headshotConditionFormat = "\uD5E4\uB4DC\uC0F7 {0} \uC774\uC0C1";
        private const string k_hitConditionFormat = "\uD53C\uACA9 {0} \uC774\uD558";
        private const string k_clearConditionFormat = "{0} \uC774\uB0B4 \uD074\uB9AC\uC5B4";

        [SerializeField] private RankScoreSettings m_rankSettings;
        [SerializeField] private StageRankResultUI m_rankResultUI;
        [SerializeField] private bool m_showOnStartForTest;
        [SerializeField] private bool m_useConditionDisplay = true;

        private RankRecord m_currentRecord;
        private float m_stageStartTime;
        private bool m_isTracking;

        public RankRecord CurrentRecord
        {
            get { return m_currentRecord; }
        }

        private void Awake()
        {
            m_currentRecord = new RankRecord();
            ResetRecord();
        }

        private void Start()
        {
            if (m_showOnStartForTest)
            {
                ShowResult(CreateResult());
            }
        }

        public void StartStage()
        {
            ResetRecord();
            m_stageStartTime = Time.time;
            m_isTracking = true;
        }

        public void EndStage()
        {
            if (!m_isTracking)
            {
                return;
            }

            m_currentRecord.ClearTime = Time.time - m_stageStartTime;
            m_isTracking = false;
        }

        public void ResetRecord()
        {
            m_currentRecord.Reset();
            m_stageStartTime = 0f;
            m_isTracking = false;
        }

        public void AddHeadshot()
        {
            if (!m_isTracking)
            {
                return;
            }

            m_currentRecord.HeadshotKills++;
        }

        public void AddSkillKill()
        {
            if (!m_isTracking)
            {
                return;
            }

            m_currentRecord.SkillKills++;
        }

        public void AddAerialKill()
        {
            if (!m_isTracking)
            {
                return;
            }

            m_currentRecord.AerialKills++;
        }

        public void UpdateCombo(int currentCombo)
        {
            if (!m_isTracking)
            {
                return;
            }

            if (currentCombo > m_currentRecord.MaxCombo)
            {
                m_currentRecord.MaxCombo = currentCombo;
            }
        }

        public void AddHit()
        {
            if (!m_isTracking)
            {
                return;
            }

            m_currentRecord.HitCount++;
        }

        public void AddDeath()
        {
            if (!m_isTracking)
            {
                return;
            }

            m_currentRecord.DeathCount++;
        }

        public RankResult CreateResult()
        {
            RankRecord resultRecord = new RankRecord(m_currentRecord);
            int totalScore = CalculateTotalScore(resultRecord);
            RankGrade grade = CalculateGrade(totalScore);
            int rewardCurrency = CalculateReward(grade);
            return new RankResult(totalScore, grade, rewardCurrency, resultRecord);
        }

        public string[] BuildConditionTitles()
        {
            string clearTimeTitle = string.Format(k_clearConditionFormat, FormatConditionTime(m_rankSettings.TargetClearTime));

            return new string[]
            {
                string.Format(k_headshotConditionFormat, k_requiredHeadshotCount),
                string.Format(k_hitConditionFormat, k_allowedHitCount),
                clearTimeTitle
            };
        }

        public bool[] BuildConditionResults(RankRecord record)
        {
            return new bool[]
            {
                record.HeadshotKills >= k_requiredHeadshotCount,
                record.HitCount <= k_allowedHitCount,
                record.ClearTime <= m_rankSettings.TargetClearTime
            };
        }

        public void ShowResult()
        {
            ShowResult(CreateResult());
        }

        public void ShowResult(RankResult result)
        {
            if (m_useConditionDisplay)
            {
                m_rankResultUI.Show(result, BuildConditionTitles(), BuildConditionResults(result.OriginalRecord));
                return;
            }

            m_rankResultUI.Show(result);
        }

        public void HideResult()
        {
            m_rankResultUI.Hide();
        }

        private int CalculateTotalScore(RankRecord record)
        {
            int totalScore = 0;
            totalScore += record.HeadshotKills * m_rankSettings.HeadshotScore;
            totalScore += record.SkillKills * m_rankSettings.SkillKillScore;
            totalScore += record.AerialKills * m_rankSettings.AerialKillScore;
            totalScore += record.MaxCombo * m_rankSettings.ComboMultiplier;
            totalScore += CalculateTimeBonus(record.ClearTime);
            totalScore -= record.HitCount * m_rankSettings.HitPenalty;
            totalScore -= record.DeathCount * m_rankSettings.DeathPenalty;
            return Mathf.Max(0, totalScore);
        }

        private RankGrade CalculateGrade(int totalScore)
        {
            if (totalScore >= m_rankSettings.SGradeThreshold)
            {
                return RankGrade.S;
            }

            if (totalScore >= m_rankSettings.AGradeThreshold)
            {
                return RankGrade.A;
            }

            if (totalScore >= m_rankSettings.BGradeThreshold)
            {
                return RankGrade.B;
            }

            return RankGrade.C;
        }

        private int CalculateReward(RankGrade grade)
        {
            switch (grade)
            {
                case RankGrade.S:
                    return m_rankSettings.SReward;
                case RankGrade.A:
                    return m_rankSettings.AReward;
                case RankGrade.B:
                    return m_rankSettings.BReward;
                default:
                    return m_rankSettings.CReward;
            }
        }

        private int CalculateTimeBonus(float clearTime)
        {
            float remainingTime = m_rankSettings.TargetClearTime - clearTime;
            if (remainingTime <= 0f)
            {
                return 0;
            }

            return Mathf.FloorToInt(remainingTime) * m_rankSettings.TimeBonusPerSecond;
        }

        private string FormatConditionTime(float seconds)
        {
            int totalSeconds = Mathf.Max(0, Mathf.CeilToInt(seconds));
            int minutes = totalSeconds / 60;
            int remainSeconds = totalSeconds % 60;
            return string.Format("{0:00}:{1:00}", minutes, remainSeconds);
        }
    }
}