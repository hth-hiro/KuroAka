namespace KuroAka
{
    public enum RankGrade
    {
        S,
        A,
        B,
        C
    }

    public class RankResult
    {
        private CurrencyRewardData[] m_rewards;

        public int TotalScore { get; private set; }
        public RankGrade Grade { get; private set; }
        public RankRecord OriginalRecord { get; private set; }
        public int RewardCurrency
        {
            get
            {
                int totalRewardAmount = 0;

                if (m_rewards == null)
                {
                    return totalRewardAmount;
                }

                for (int i = 0; i < m_rewards.Length; i++)
                {
                    CurrencyRewardData reward = m_rewards[i];
                    if (reward == null)
                    {
                        continue;
                    }

                    totalRewardAmount += reward.Amount;
                }

                return totalRewardAmount;
            }
        }

        public CurrencyRewardData[] Rewards
        {
            get { return m_rewards; }
            private set { m_rewards = value; }
        }

        public RankResult(int totalScore, RankGrade grade, int rewardCurrency, RankRecord originalRecord)
            : this(totalScore, grade, new[] { new CurrencyRewardData(CurrencyType.WeaponUpgradeCurrency, rewardCurrency) }, originalRecord)
        {
        }

        public RankResult(int totalScore, RankGrade grade, CurrencyRewardData[] rewards, RankRecord originalRecord)
        {
            TotalScore = totalScore;
            Grade = grade;
            Rewards = rewards;
            OriginalRecord = originalRecord;
        }
    }
}