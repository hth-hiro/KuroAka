using UnityEngine;

/// <summary>
/// Saves and loads game settings data as a JSON file.
/// </summary>

namespace KuroAka
{
    public class SettingsSaveService
    {
        private readonly JsonSaveFileService<GameSettingsData> m_saveFileService;

        public SettingsSaveService()
        {
            m_saveFileService = new JsonSaveFileService<GameSettingsData>(
                "settings.json",
                "SettingsSaveService",
                CreateDefaultData,
                Sanitize);
        }

        public void Save(GameSettingsData settingsData)
        {
            m_saveFileService.Save(settingsData);
        }

        public GameSettingsData Load()
        {
            return m_saveFileService.Load();
        }

        public bool Exists()
        {
            return m_saveFileService.Exists();
        }

        public void Delete()
        {
            m_saveFileService.Delete();
        }

        private GameSettingsData CreateDefaultData()
        {
            return new GameSettingsData();
        }

        private void Sanitize(GameSettingsData settingsData)
        {
            if (settingsData == null)
            {
                return;
            }

            settingsData.Graphics = settingsData.Graphics;
            settingsData.Audio = settingsData.Audio;
            settingsData.Play = settingsData.Play;
            settingsData.Control = settingsData.Control;
        }
    }
}