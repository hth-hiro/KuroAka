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
                KuLogger.LogWarning("PlaySettingsApplier could not register because App.SettingsManager is null.");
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

            if (GetHUDManager() != null)
            {
                m_hudManager.ApplyCrosshairViewData(viewData);
            }

            CrosshairUI previewCrosshairUI = GetPreviewCrosshairUI();
            if (previewCrosshairUI != null)
            {
                previewCrosshairUI.ApplyViewData(viewData);
            }
        }

        private void BindReferences()
        {
            CacheHUDManager();
            CachePauseMenuView();
            CachePreviewCrosshairUI();
        }

        private HUDManager GetHUDManager()
        {
            CacheHUDManager();
            return m_hudManager;
        }

        private void CacheHUDManager()
        {
            if (m_hudManager != null)
            {
                return;
            }

            m_hudManager = Object.FindFirstObjectByType<HUDManager>(FindObjectsInactive.Include);
        }

        private void CachePauseMenuView()
        {
            if (m_pauseMenuView != null)
            {
                return;
            }

            m_pauseMenuView = Object.FindFirstObjectByType<PauseMenuView>(FindObjectsInactive.Include);
        }

        private void CachePreviewCrosshairUI()
        {
            if (m_previewCrosshairUI != null)
            {
                return;
            }

            CachePauseMenuView();
            if (m_pauseMenuView == null)
            {
                return;
            }

            m_previewCrosshairUI = m_pauseMenuView.PreviewCrosshairUI;
        }

        private CrosshairUI GetPreviewCrosshairUI()
        {
            CachePreviewCrosshairUI();
            return m_previewCrosshairUI;
        }
    }
}