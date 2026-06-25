using System;
using UnityEngine;
using UnityEngine.UI;

namespace KuroAka
{
    [Serializable]
    public class LobbyPanelEntry
    {
        [SerializeField] private Button m_openButton;
        [SerializeField] private GameObject m_panelRoot;

        public Button OpenButton
        {
            get { return m_openButton; }
        }

        public GameObject PanelRoot
        {
            get { return m_panelRoot; }
        }
    }

    public class LegacyLobbyMenuView : MonoBehaviour
    {
        [SerializeField] private GameObject m_lobbyContentRoot;
        [SerializeField] private Button m_escButton;
        [SerializeField] private Button m_stageSelectButton;
        [SerializeField] private LobbyPanelEntry[] m_panelEntries;

        private static readonly LobbyRankSummaryView[] s_emptyRankSummaryViews = Array.Empty<LobbyRankSummaryView>();
        private LobbyRankSummaryView[] m_rankSummaryViews;
        private StagePreviewManager m_stagePreviewManager;

        public GameObject LobbyContentRoot
        {
            get { return m_lobbyContentRoot; }
        }

        public Button EscButton
        {
            get { return m_escButton; }
        }

        public Button StageSelectButton
        {
            get { return m_stageSelectButton; }
        }

        public LobbyPanelEntry[] PanelEntries
        {
            get { return m_panelEntries; }
        }

        public LobbyRankSummaryView[] RankSummaryViews
        {
            get { return ResolveRankSummaryViews(); }
        }

        public GameObject StagePreviewRoot
        {
            get { return ResolveStagePreviewRoot(); }
        }

        public bool HasRequiredReferences()
        {
            return m_lobbyContentRoot != null
                && m_escButton != null
                && m_stageSelectButton != null;
        }

        public void LogMissingReferences()
        {
            if (m_lobbyContentRoot == null)
            {
                KuLogger.LogError("LegacyLobbyMenuView: LobbyContentRoot is missing.");
            }

            if (m_escButton == null)
            {
                KuLogger.LogError("LegacyLobbyMenuView: EscButton is missing.");
            }

            if (m_stageSelectButton == null)
            {
                KuLogger.LogError("LegacyLobbyMenuView: StageSelectButton is missing.");
            }

            if (m_panelEntries == null || m_panelEntries.Length == 0)
            {
                KuLogger.LogWarning("LegacyLobbyMenuView: PanelEntries is empty.");
                return;
            }

            for (int i = 0; i < m_panelEntries.Length; i++)
            {
                LobbyPanelEntry panelEntry = m_panelEntries[i];
                if (panelEntry == null)
                {
                    KuLogger.LogWarning(string.Format("LegacyLobbyMenuView: Panel entry at index {0} is missing.", i));
                    continue;
                }

                if (panelEntry.OpenButton == null)
                {
                    KuLogger.LogWarning(string.Format("LegacyLobbyMenuView: Panel entry at index {0} is missing OpenButton.", i));
                }

                if (panelEntry.PanelRoot == null)
                {
                    KuLogger.LogWarning(string.Format("LegacyLobbyMenuView: Panel entry at index {0} is missing PanelRoot.", i));
                }
            }
        }

        private StagePreviewManager ResolveStagePreviewManager()
        {
            if (m_stagePreviewManager != null)
            {
                return m_stagePreviewManager;
            }

            m_stagePreviewManager = UnityEngine.Object.FindFirstObjectByType<StagePreviewManager>(FindObjectsInactive.Include);
            return m_stagePreviewManager;
        }

        private GameObject ResolveStagePreviewRoot()
        {
            StagePreviewManager stagePreviewManager = ResolveStagePreviewManager();
            if (stagePreviewManager == null)
            {
                return null;
            }

            return stagePreviewManager.StagePreviewRoot;
        }

        private LobbyRankSummaryView[] ResolveRankSummaryViews()
        {
            if (HasValidRankSummaryViews())
            {
                return m_rankSummaryViews;
            }

            LobbyRankSummaryView[] rankSummaryViews = UnityEngine.Object.FindObjectsByType<LobbyRankSummaryView>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (rankSummaryViews == null || rankSummaryViews.Length == 0)
            {
                m_rankSummaryViews = s_emptyRankSummaryViews;
                return m_rankSummaryViews;
            }

            m_rankSummaryViews = rankSummaryViews;
            return m_rankSummaryViews;
        }

        private bool HasValidRankSummaryViews()
        {
            if (m_rankSummaryViews == null || m_rankSummaryViews.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < m_rankSummaryViews.Length; i++)
            {
                if (m_rankSummaryViews[i] != null)
                {
                    return true;
                }
            }

            return false;
        }
    }
}