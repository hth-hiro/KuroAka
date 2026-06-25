using System;

namespace KuroAka
{
    [Serializable]
    public sealed class StageFlowContext
    {
        private readonly string[] m_sceneSequence;
        private readonly RankRecord m_accumulatedRecord = new RankRecord();

        private int m_currentSceneIndex;

        public string StageId { get; }
        public string LoadingSceneName { get; }
        public int CurrentSceneIndex
        {
            get { return m_currentSceneIndex; }
        }
        public bool HasScenes
        {
            get { return m_sceneSequence.Length > 0; }
        }
        public bool IsFinalScene
        {
            get { return !HasNextScene; }
        }
        public bool HasNextScene
        {
            get { return m_currentSceneIndex >= 0 && m_currentSceneIndex < m_sceneSequence.Length - 1; }
        }
        public string CurrentSceneName
        {
            get { return GetSceneName(m_currentSceneIndex); }
        }
        public string NextSceneName
        {
            get { return GetSceneName(m_currentSceneIndex + 1); }
        }
        public RankRecord AccumulatedRecord
        {
            get { return new RankRecord(m_accumulatedRecord); }
        }

        public StageFlowContext(string stageId, string loadingSceneName, string[] sceneSequence)
        {
            StageId = string.IsNullOrWhiteSpace(stageId) ? string.Empty : stageId.Trim();
            LoadingSceneName = string.IsNullOrWhiteSpace(loadingSceneName) ? string.Empty : loadingSceneName.Trim();
            m_sceneSequence = CopySceneSequence(sceneSequence);
            m_currentSceneIndex = 0;
        }

        public bool ContainsScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                return false;
            }

            for (int i = 0; i < m_sceneSequence.Length; i++)
            {
                if (string.Equals(m_sceneSequence[i], sceneName, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        public bool TrySetCurrentScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                return false;
            }

            for (int i = 0; i < m_sceneSequence.Length; i++)
            {
                if (!string.Equals(m_sceneSequence[i], sceneName, StringComparison.Ordinal))
                {
                    continue;
                }

                m_currentSceneIndex = i;
                return true;
            }

            return false;
        }

        public void SetAccumulatedRecord(RankRecord source)
        {
            if (source == null)
            {
                m_accumulatedRecord.Reset();
                return;
            }

            m_accumulatedRecord.HeadshotKills = source.HeadshotKills;
            m_accumulatedRecord.SkillKills = source.SkillKills;
            m_accumulatedRecord.AerialKills = source.AerialKills;
            m_accumulatedRecord.MaxCombo = source.MaxCombo;
            m_accumulatedRecord.HitCount = source.HitCount;
            m_accumulatedRecord.DeathCount = source.DeathCount;
            m_accumulatedRecord.ClearTime = source.ClearTime;
        }

        public bool TryAdvanceToNextScene()
        {
            if (!HasNextScene)
            {
                return false;
            }

            m_currentSceneIndex++;
            return true;
        }

        private string GetSceneName(int sceneIndex)
        {
            if (sceneIndex < 0 || sceneIndex >= m_sceneSequence.Length)
            {
                return string.Empty;
            }

            return m_sceneSequence[sceneIndex];
        }

        private static string[] CopySceneSequence(string[] source)
        {
            if (source == null || source.Length == 0)
            {
                return Array.Empty<string>();
            }

            int validCount = 0;
            for (int i = 0; i < source.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(source[i]))
                {
                    validCount++;
                }
            }

            if (validCount == 0)
            {
                return Array.Empty<string>();
            }

            string[] copiedScenes = new string[validCount];
            int copiedIndex = 0;
            for (int i = 0; i < source.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(source[i]))
                {
                    continue;
                }

                copiedScenes[copiedIndex] = source[i].Trim();
                copiedIndex++;
            }

            return copiedScenes;
        }
    }
}
