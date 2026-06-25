using System;
using UnityEngine;

namespace KuroAka
{
    [Serializable]
    public class StageDefinition
    {
        [SerializeField] private string m_stageId;
        [SerializeField] private string m_title;
        [SerializeField] private string m_description;
        [SerializeField] private Sprite m_previewSprite;
        [SerializeField] private bool m_isUnlockedByDefault = true;
        [SerializeField] private string m_loadingSceneName;
        [SerializeField] private string[] m_sceneSequence;

        public virtual string StageId
        {
            get { return m_stageId; }
        }

        public virtual string Title
        {
            get { return m_title; }
        }

        public virtual string Description
        {
            get { return m_description; }
        }

        public virtual Sprite PreviewSprite
        {
            get { return m_previewSprite; }
        }

        public virtual bool IsUnlockedByDefault
        {
            get { return m_isUnlockedByDefault; }
        }

        public virtual string LoadingSceneName
        {
            get { return m_loadingSceneName; }
        }

        public virtual string[] SceneSequence
        {
            get { return m_sceneSequence; }
        }

        public virtual bool HasValidSceneSequence()
        {
            if (m_sceneSequence == null || m_sceneSequence.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < m_sceneSequence.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(m_sceneSequence[i]))
                {
                    return true;
                }
            }

            return false;
        }

        public virtual string GetFirstSceneName()
        {
            if (m_sceneSequence == null)
            {
                return string.Empty;
            }

            for (int i = 0; i < m_sceneSequence.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(m_sceneSequence[i]))
                {
                    return m_sceneSequence[i].Trim();
                }
            }

            return string.Empty;
        }

        public virtual string GetResolvedStageId()
        {
            if (!string.IsNullOrWhiteSpace(m_stageId))
            {
                return m_stageId.Trim();
            }

            return GetFirstSceneName();
        }

        public virtual bool MatchesStageId(string stageId)
        {
            if (string.IsNullOrWhiteSpace(stageId))
            {
                return false;
            }

            return string.Equals(GetResolvedStageId(), stageId.Trim(), StringComparison.Ordinal);
        }
    }
}
