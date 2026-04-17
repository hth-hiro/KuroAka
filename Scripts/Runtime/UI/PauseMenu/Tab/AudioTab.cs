using UnityEngine;

namespace KuroAka
{
    public class AudioTab : MonoBehaviour
    {
        [Header("Volume Items")]
        [SerializeField] private NumericSettingItemUI m_masterVolumeItem;
        [SerializeField] private NumericSettingItemUI m_bgmVolumeItem;
        [SerializeField] private NumericSettingItemUI m_sfxVolumeItem;
        [SerializeField] private NumericSettingItemUI m_voiceVolumeItem;
        [SerializeField] private NumericSettingItemUI m_uiVolumeItem;

        private bool m_isInitialized;

        private void OnEnable()
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            if (!m_isInitialized)
            {
                BindVolumeItems();
                m_isInitialized = true;
            }

            Refresh();
        }

        public void Refresh()
        {
            if (App.SettingsManager == null || App.SettingsManager.Audio == null)
            {
                return;
            }

            RefreshMasterVolume();
            RefreshBgmVolume();
            RefreshSfxVolume();
            RefreshVoiceVolume();
            RefreshUiVolume();
        }

        public void RefreshMasterVolume()
        {
            if (App.SettingsManager == null || App.SettingsManager.Audio == null || m_masterVolumeItem == null)
            {
                return;
            }

            m_masterVolumeItem.RefreshValue(App.SettingsManager.Audio.MasterVolume);
        }

        public void RefreshBgmVolume()
        {
            if (App.SettingsManager == null || App.SettingsManager.Audio == null || m_bgmVolumeItem == null)
            {
                return;
            }

            m_bgmVolumeItem.RefreshValue(App.SettingsManager.Audio.BgmVolume);
        }

        public void RefreshSfxVolume()
        {
            if (App.SettingsManager == null || App.SettingsManager.Audio == null || m_sfxVolumeItem == null)
            {
                return;
            }

            m_sfxVolumeItem.RefreshValue(App.SettingsManager.Audio.SfxVolume);
        }

        public void RefreshVoiceVolume()
        {
            if (App.SettingsManager == null || App.SettingsManager.Audio == null || m_voiceVolumeItem == null)
            {
                return;
            }

            m_voiceVolumeItem.RefreshValue(App.SettingsManager.Audio.VoiceVolume);
        }

        public void RefreshUiVolume()
        {
            if (App.SettingsManager == null || App.SettingsManager.Audio == null || m_uiVolumeItem == null)
            {
                return;
            }

            m_uiVolumeItem.RefreshValue(App.SettingsManager.Audio.UiVolume);
        }

        private void BindVolumeItems()
        {
            if (App.SettingsManager == null || App.SettingsManager.Audio == null)
            {
                return;
            }

            AudioSettingsData audio = App.SettingsManager.Audio;

            if (m_masterVolumeItem != null)
            {
                m_masterVolumeItem.Initialize(audio.MasterVolume, OnMasterVolumeCommitted);
            }

            if (m_bgmVolumeItem != null)
            {
                m_bgmVolumeItem.Initialize(audio.BgmVolume, OnBgmVolumeCommitted);
            }

            if (m_sfxVolumeItem != null)
            {
                m_sfxVolumeItem.Initialize(audio.SfxVolume, OnSfxVolumeCommitted);
            }

            if (m_voiceVolumeItem != null)
            {
                m_voiceVolumeItem.Initialize(audio.VoiceVolume, OnVoiceVolumeCommitted);
            }

            if (m_uiVolumeItem != null)
            {
                m_uiVolumeItem.Initialize(audio.UiVolume, OnUiVolumeCommitted);
            }
        }

        private void OnMasterVolumeCommitted(float value)
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            App.SettingsManager.SetMasterVolume(value);
            App.SettingsManager.ApplyAudio();
            App.SettingsManager.Save();
        }

        private void OnBgmVolumeCommitted(float value)
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            App.SettingsManager.SetBgmVolume(value);
            App.SettingsManager.ApplyAudio();
            App.SettingsManager.Save();
        }

        private void OnSfxVolumeCommitted(float value)
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            App.SettingsManager.SetSfxVolume(value);
            App.SettingsManager.ApplyAudio();
            App.SettingsManager.Save();
        }

        private void OnVoiceVolumeCommitted(float value)
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            App.SettingsManager.SetVoiceVolume(value);
            App.SettingsManager.ApplyAudio();
            App.SettingsManager.Save();
        }

        private void OnUiVolumeCommitted(float value)
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            App.SettingsManager.SetUiVolume(value);
            App.SettingsManager.ApplyAudio();
            App.SettingsManager.Save();
        }
    }
}
