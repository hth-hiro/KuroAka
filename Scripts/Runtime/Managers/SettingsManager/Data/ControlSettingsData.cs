using System;
using System.Collections.Generic;
using UnityEngine;

namespace KuroAka
{
    [Serializable]
    public class ControlSettingsData
    {
        [SerializeField] private List<BindingOverrideData> m_bindingOverrides = new List<BindingOverrideData>();

        public List<BindingOverrideData> BindingOverrides
        {
            get
            {
                if (m_bindingOverrides == null)
                {
                    m_bindingOverrides = new List<BindingOverrideData>();
                }
                return m_bindingOverrides;
            }
            set
            {
                m_bindingOverrides = value ?? new List<BindingOverrideData>();
            }
        }
    }

    [Serializable]
    public class BindingOverrideData
    {
        [SerializeField] private string m_actionName;
        [SerializeField] private string m_bindingId;
        [SerializeField] private string m_overridePath;

        public string ActionName
        {
            get => m_actionName ?? string.Empty;
            set => m_actionName = value ?? string.Empty;
        }

        public string BindingId
        {
            get => m_bindingId ?? string.Empty;
            set => m_bindingId = value ?? string.Empty;
        }

        public string OverridePath
        {
            get => m_overridePath ?? string.Empty;
            set => m_overridePath = value ?? string.Empty;
        }
    }
}