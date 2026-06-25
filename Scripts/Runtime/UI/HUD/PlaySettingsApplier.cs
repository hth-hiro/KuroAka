using UnityEngine;

namespace KuroAka
{
    public class PlaySettingsApplier : MonoBehaviour, IPlaySettingsApplier
    {
        [SerializeField] private HUDManager m_hudManager;
        [SerializeField] private PauseMenuView m_pauseMenuView;
        [SerializeField] private CrosshairUI m_previewCrosshairUI;
        [SerializeField] private bool m_applyOnStart = true;

        private void Awake()
        {
            BindReferences();
        }

        private void Start()
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            App.SettingsManager.SetPlaySettingsApplier(this);

            if (!m_applyOnStart)
            {
                return;
            }

            Apply(App.SettingsManager.Play);
        }

        public void Apply(PlaySettingsData settings)
        {
            if (settings == null)
            {
                return;
            }

            CrosshairViewData viewData = CrosshairViewData.FromPlaySettingsData(settings);
            HUDManager hudManager = GetHUDManager();
            CrosshairUI previewCrosshairUI = GetPreviewCrosshairUI();

            if (hudManager != null)
            {
                hudManager.ApplyCrosshairViewData(viewData);
            }

            if (previewCrosshairUI != null)
            {
                previewCrosshairUI.ApplyViewData(viewData);
            }
        }

        private void BindReferences()
        {
            ResolveHUDManager();
            ResolvePreviewCrosshairUI();
        }

        private HUDManager GetHUDManager()
        {
            ResolveHUDManager();
            return m_hudManager;
        }

        private CrosshairUI GetPreviewCrosshairUI()
        {
            ResolvePreviewCrosshairUI();
            return m_previewCrosshairUI;
        }

        private void ResolveHUDManager()
        {
            if (m_hudManager != null)
            {
                return;
            }

            HUDManager[] hudManagers = Object.FindObjectsByType<HUDManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (hudManagers.Length == 0)
            {
                return;
            }

            m_hudManager = hudManagers[0];
        }

        private void ResolvePreviewCrosshairUI()
        {
            CrosshairUI pauseMenuPreviewCrosshairUI = ResolvePreviewCrosshairFromPauseMenuView(m_pauseMenuView);
            if (pauseMenuPreviewCrosshairUI != null)
            {
                m_previewCrosshairUI = pauseMenuPreviewCrosshairUI;
                return;
            }

            if (IsUsablePreviewCrosshair(m_previewCrosshairUI))
            {
                PauseMenuView previewOwner = ResolveOwningPauseMenuView(m_previewCrosshairUI);
                if (previewOwner != null)
                {
                    m_pauseMenuView = previewOwner;
                }

                return;
            }

            PauseMenuView[] pauseMenuViews = Object.FindObjectsByType<PauseMenuView>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            PauseMenuView resolvedPauseMenuView = null;
            CrosshairUI resolvedPreviewCrosshairUI = ResolvePreviewCrosshairFromScene(pauseMenuViews, ref resolvedPauseMenuView);
            m_pauseMenuView = resolvedPauseMenuView;
            m_previewCrosshairUI = resolvedPreviewCrosshairUI;
        }

        private CrosshairUI ResolvePreviewCrosshairFromPauseMenuView(PauseMenuView pauseMenuView)
        {
            if (pauseMenuView == null)
            {
                return null;
            }

            CrosshairUI previewCrosshairUI = pauseMenuView.PreviewCrosshairUI;
            if (!IsUsablePreviewCrosshair(previewCrosshairUI))
            {
                return null;
            }

            return previewCrosshairUI;
        }

        private CrosshairUI ResolvePreviewCrosshairFromScene(PauseMenuView[] pauseMenuViews, ref PauseMenuView resolvedPauseMenuView)
        {
            CrosshairUI fallbackCandidate = null;
            PauseMenuView fallbackCandidateOwner = null;

            for (int i = 0; i < pauseMenuViews.Length; i++)
            {
                PauseMenuView pauseMenuView = pauseMenuViews[i];
                CrosshairUI previewCrosshairUI = ResolvePreviewCrosshairFromPauseMenuView(pauseMenuView);
                if (previewCrosshairUI == null)
                {
                    continue;
                }

                if (fallbackCandidate == null)
                {
                    fallbackCandidate = previewCrosshairUI;
                    fallbackCandidateOwner = pauseMenuView;
                }

                if (!previewCrosshairUI.gameObject.activeInHierarchy)
                {
                    continue;
                }

                resolvedPauseMenuView = pauseMenuView;
                return previewCrosshairUI;
            }

            resolvedPauseMenuView = fallbackCandidateOwner;
            return fallbackCandidate;
        }

        private PauseMenuView ResolveOwningPauseMenuView(CrosshairUI previewCrosshairUI)
        {
            if (previewCrosshairUI == null)
            {
                return null;
            }

            Transform current = previewCrosshairUI.transform;
            while (current != null)
            {
                PauseMenuView pauseMenuView = current.GetComponent<PauseMenuView>();
                if (pauseMenuView != null)
                {
                    return pauseMenuView;
                }

                current = current.parent;
            }

            return null;
        }

        private bool IsUsablePreviewCrosshair(CrosshairUI previewCrosshairUI)
        {
            return previewCrosshairUI != null && previewCrosshairUI.HasPreviewShaderMaterials;
        }
    }
}