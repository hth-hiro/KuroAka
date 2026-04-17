using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace KuroAka
{
    public class ControlSettingsApplier : IControlSettingsApplier
    {
        private readonly InputActionAsset m_inputActionAsset;
        private readonly string m_gameplayActionMapName;

        public ControlSettingsApplier(InputActionAsset inputActionAsset, string gameplayActionMapName)
        {
            m_inputActionAsset = inputActionAsset;
            m_gameplayActionMapName = gameplayActionMapName;
        }

        public void Apply(ControlSettingsData settings)
        {
            if (m_inputActionAsset == null)
            {
                return;
            }

            InputActionMap gameplayMap = m_inputActionAsset.FindActionMap(m_gameplayActionMapName, false);
            if (gameplayMap == null)
            {
                return;
            }

            gameplayMap.RemoveAllBindingOverrides();

            if (settings == null || settings.BindingOverrides == null)
            {
                return;
            }

            List<BindingOverrideData> bindingOverrides = settings.BindingOverrides;
            for (int i = 0; i < bindingOverrides.Count; i++)
            {
                BindingOverrideData bindingOverride = bindingOverrides[i];
                if (bindingOverride == null
                    || string.IsNullOrWhiteSpace(bindingOverride.ActionName)
                    || string.IsNullOrWhiteSpace(bindingOverride.OverridePath))
                {
                    continue;
                }

                InputAction action = gameplayMap.FindAction(bindingOverride.ActionName, false);
                if (action == null)
                {
                    continue;
                }

                int bindingIndex = ResolveBindingIndex(action, bindingOverride.BindingId);
                if (bindingIndex < 0)
                {
                    continue;
                }

                action.ApplyBindingOverride(bindingIndex, bindingOverride.OverridePath);
            }
        }

        private int ResolveBindingIndex(InputAction action, string bindingId)
        {
            if (action == null)
            {
                return -1;
            }

            for (int i = 0; i < action.bindings.Count; i++)
            {
                if (string.Equals(action.bindings[i].id.ToString(), bindingId, System.StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
