using UnityEngine;
using UnityEngine.UI;

namespace KuroAka
{
    public class LobbyMenuView : MonoBehaviour
    {
        [SerializeField] private Button m_stageSelectButton;
        [SerializeField] private LobbyRankSummaryView[] m_rankSummaryViews;

        public Button StageSelectButton
        {
            get { return m_stageSelectButton; }
        }

        public LobbyRankSummaryView[] RankSummaryViews
        {
            get { return m_rankSummaryViews; }
        }

        public void RefreshRankSummaries()
        {
            if (m_rankSummaryViews == null)
            {
                return;
            }

            for (int i = 0; i < m_rankSummaryViews.Length; i++)
            {
                if (m_rankSummaryViews[i] == null)
                {
                    continue;
                }

                m_rankSummaryViews[i].Refresh();
            }
        }

        public void RefreshRankSummaries(string stageId)
        {
            if (m_rankSummaryViews == null)
            {
                return;
            }

            for (int i = 0; i < m_rankSummaryViews.Length; i++)
            {
                if (m_rankSummaryViews[i] == null)
                {
                    continue;
                }

                m_rankSummaryViews[i].SetStageId(stageId);
            }
        }
    }
}
