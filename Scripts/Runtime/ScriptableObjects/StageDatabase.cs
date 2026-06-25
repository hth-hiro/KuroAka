using System;
using System.Collections.Generic;
using UnityEngine;

namespace KuroAka
{
    [CreateAssetMenu(fileName = "StageDatabase", menuName = "KuroAka/Stage Database")]
    public class StageDatabase : ScriptableObject
    {
        [SerializeField] private StageDefinition[] m_stageDefinitions;

        private Dictionary<string, StageDefinition> m_stageDefinitionById;

        public StageDefinition[] StageDefinitions
        {
            get { return m_stageDefinitions; }
        }

        public int StageCount
        {
            get
            {
                if (m_stageDefinitions == null)
                {
                    return 0;
                }

                return m_stageDefinitions.Length;
            }
        }

        private void OnEnable()
        {
            RebuildLookup();
        }

        private void OnValidate()
        {
            RebuildLookup();
        }

        public StageDefinition GetStageDefinition(int stageIndex)
        {
            if (m_stageDefinitions == null || stageIndex < 0 || stageIndex >= m_stageDefinitions.Length)
            {
                return null;
            }

            return m_stageDefinitions[stageIndex];
        }

        public bool TryGetStageDefinition(string stageId, out StageDefinition stageDefinition)
        {
            stageDefinition = null;
            if (string.IsNullOrWhiteSpace(stageId))
            {
                return false;
            }

            EnsureLookup();
            return m_stageDefinitionById.TryGetValue(stageId.Trim(), out stageDefinition);
        }

        private void EnsureLookup()
        {
            if (m_stageDefinitionById != null)
            {
                return;
            }

            RebuildLookup();
        }

        private void RebuildLookup()
        {
            m_stageDefinitionById = new Dictionary<string, StageDefinition>(StringComparer.Ordinal);
            if (m_stageDefinitions == null)
            {
                return;
            }

            for (int i = 0; i < m_stageDefinitions.Length; i++)
            {
                StageDefinition stageDefinition = m_stageDefinitions[i];
                if (stageDefinition == null)
                {
                    continue;
                }

                string stageId = stageDefinition.GetResolvedStageId();
                if (string.IsNullOrWhiteSpace(stageId))
                {
                    continue;
                }

                m_stageDefinitionById[stageId] = stageDefinition;
            }
        }
    }
}
