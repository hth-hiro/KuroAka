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
            if (SettingsManager.Instance == null)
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
            if (SettingsManager.Instance == null || SettingsManager.Instance.Audio == null)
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
            if (SettingsManager.Instance == null || SettingsManager.Instance.Audio == null || m_masterVolumeItem == null)
            {
                return;
            }

            m_masterVolumeItem.RefreshValue(SettingsManager.Instance.Audio.MasterVolume);
        }

        public void RefreshBgmVolume()
        {
            if (SettingsManager.Instance == null || SettingsManager.Instance.Audio == null || m_bgmVolumeItem == null)
            {
                return;
            }

            m_bgmVolumeItem.RefreshValue(SettingsManager.Instance.Audio.BgmVolume);
        }

        public void RefreshSfxVolume()
        {
            if (SettingsManager.Instance == null || SettingsManager.Instance.Audio == null || m_sfxVolumeItem == null)
            {
                return;
            }

            m_sfxVolumeItem.RefreshValue(SettingsManager.Instance.Audio.SfxVolume);
        }

        public void RefreshVoiceVolume()
        {
            if (SettingsManager.Instance == null || SettingsManager.Instance.Audio == null || m_voiceVolumeItem == null)
            {
                return;
            }

            m_voiceVolumeItem.RefreshValue(SettingsManager.Instance.Audio.VoiceVolume);
        }

        public void RefreshUiVolume()
        {
            if (SettingsManager.Instance == null || SettingsManager.Instance.Audio == null || m_uiVolumeItem == null)
            {
                return;
            }

            m_uiVolumeItem.RefreshValue(SettingsManager.Instance.Audio.UiVolume);
        }

        private void BindVolumeItems()
        {
            if (SettingsManager.Instance == null || SettingsManager.Instance.Audio == null)
            {
                return;
            }

            AudioSettingsData audio = SettingsManager.Instance.Audio;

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
            if (SettingsManager.Instance == null)
            {
                return;
            }

            SettingsManager.Instance.SetMasterVolume(value);
            SettingsManager.Instance.ApplyAudio();
            SettingsManager.Instance.Save();
        }

        private void OnBgmVolumeCommitted(float value)
        {
            if (SettingsManager.Instance == null)
            {
                return;
            }

            SettingsManager.Instance.SetBgmVolume(value);
            SettingsManager.Instance.ApplyAudio();
            SettingsManager.Instance.Save();
        }

        private void OnSfxVolumeCommitted(float value)
        {
            if (SettingsManager.Instance == null)
            {
                return;
            }

            SettingsManager.Instance.SetSfxVolume(value);
            SettingsManager.Instance.ApplyAudio();
            SettingsManager.Instance.Save();
        }

        private void OnVoiceVolumeCommitted(float value)
        {
            if (SettingsManager.Instance == null)
            {
                return;
            }

            SettingsManager.Instance.SetVoiceVolume(value);
            SettingsManager.Instance.ApplyAudio();
            SettingsManager.Instance.Save();
        }

        private void OnUiVolumeCommitted(float value)
        {
            if (SettingsManager.Instance == null)
            {
                return;
            }

            SettingsManager.Instance.SetUiVolume(value);
            SettingsManager.Instance.ApplyAudio();
            SettingsManager.Instance.Save();
        }
    }
}
