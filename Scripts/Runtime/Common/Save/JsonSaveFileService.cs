using System;
using System.IO;
using UnityEngine;

namespace KuroAka
{
    public class JsonSaveFileService<TData>
    {
        private readonly string m_fileName;
        private readonly string m_logPrefix;
        private readonly Func<TData> m_createDefaultData;
        private readonly Action<TData> m_sanitizeData;

        public JsonSaveFileService(string fileName, string logPrefix, Func<TData> createDefaultData, Action<TData> sanitizeData)
        {
            m_fileName = fileName;
            m_logPrefix = logPrefix;
            m_createDefaultData = createDefaultData;
            m_sanitizeData = sanitizeData;
        }

        public void Save(TData data)
        {
            TData targetData = data;
            if (targetData == null)
            {
                targetData = CreateDefaultData();
            }

            Sanitize(targetData);

            try
            {
                string json = JsonUtility.ToJson(targetData, true);
                if (string.IsNullOrWhiteSpace(json))
                {
                    KuLogger.LogWarning(string.Format("{0}: Generated json is empty.", m_logPrefix));
                    return;
                }

                File.WriteAllText(GetFilePath(), json);
            }
            catch (Exception exception)
            {
                KuLogger.LogError(string.Format("{0}: Failed to save data. {1}", m_logPrefix, exception.Message));
            }
        }

        public TData Load()
        {
            if (!Exists())
            {
                return CreateAndSanitizeDefaultData();
            }

            try
            {
                string json = File.ReadAllText(GetFilePath());
                if (string.IsNullOrWhiteSpace(json))
                {
                    return CreateAndSanitizeDefaultData();
                }

                TData data = JsonUtility.FromJson<TData>(json);
                if (data == null)
                {
                    return CreateAndSanitizeDefaultData();
                }

                Sanitize(data);
                return data;
            }
            catch (Exception exception)
            {
                KuLogger.LogWarning(string.Format("{0}: Failed to load data. {1}", m_logPrefix, exception.Message));
                return CreateAndSanitizeDefaultData();
            }
        }

        public bool Exists()
        {
            return File.Exists(GetFilePath());
        }

        public void Delete()
        {
            if (!Exists())
            {
                return;
            }

            try
            {
                File.Delete(GetFilePath());
            }
            catch (Exception exception)
            {
                KuLogger.LogWarning(string.Format("{0}: Failed to delete file. {1}", m_logPrefix, exception.Message));
            }
        }

        private TData CreateAndSanitizeDefaultData()
        {
            TData data = CreateDefaultData();
            Sanitize(data);
            return data;
        }

        private TData CreateDefaultData()
        {
            if (m_createDefaultData != null)
            {
                return m_createDefaultData();
            }

            return default;
        }

        private void Sanitize(TData data)
        {
            if (data == null || m_sanitizeData == null)
            {
                return;
            }

            m_sanitizeData(data);
        }

        private string GetFilePath()
        {
            return Path.Combine(Application.persistentDataPath, m_fileName);
        }
    }
}