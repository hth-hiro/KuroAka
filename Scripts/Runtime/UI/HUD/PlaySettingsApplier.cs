using UnityEngine;

namespace KuroAka
{
    public class PlaySettingsApplier : MonoBehaviour, IPlaySettingsApplier
    {
        [SerializeField] private HUDManager m_hudManager;
        [SerializeField] private CrosshairUI m_previewCrosshairUI;
        [SerializeField] private bool m_applyOnStart = true;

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

            if (m_hudManager != null)
            {
                m_hudManager.ApplyCrosshairViewData(viewData);
            }

            if (m_previewCrosshairUI != null)
            {
                m_previewCrosshairUI.ApplyViewData(viewData);
            }
        }
    }
}
