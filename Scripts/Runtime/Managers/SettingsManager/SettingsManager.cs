using KuroAka;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KuroAka
{
    public enum RebindResultType
    {
        Success,
        DuplicateBinding
    }

    public interface IAudioSettingsApplier
    {
        void Apply(AudioSettingsData settings);
    }

    public interface IPlaySettingsApplier
    {
        void Apply(PlaySettingsData settings);
    }

    public interface IControlSettingsApplier
    {
        void Apply(ControlSettingsData settings);
    }

    /// <summary>
    /// Central manager for loading, storing, changing, applying, and saving game settings.
    /// </summary>
    public class SettingsManager : MonoBehaviour
    {
        [Header("Input Binding")]
        [SerializeField] private InputActionAsset m_inputActionAsset;
        [SerializeField] private string m_gameplayActionMapName = "InGamePlayer";

        private GameSettingsData m_currentSettings;
        private SettingsSaveService m_settingsSaveService;
        private IAudioSettingsApplier m_audioSettingsApplier;
        private IPlaySettingsApplier m_playSettingsApplier;
        private IControlSettingsApplier m_controlSettingsApplier;
        private InputActionRebindingExtensions.RebindingOperation m_rebindingOperation;

        public event Action OnSettingChanged;

        public GameSettingsData CurrentSettings
        {
            get
            {
                if (m_currentSettings == null)
                {
                    m_currentSettings = new GameSettingsData();
                }

                return m_currentSettings;
            }
        }

        public GraphicsSettingsData Graphics
        {
            get { return CurrentSettings.Graphics; }
        }

        public AudioSettingsData Audio
        {
            get { return CurrentSettings.Audio; }
        }

        public PlaySettingsData Play
        {
            get { return CurrentSettings.Play; }
        }

        public ControlSettingsData Control
        {
            get { return CurrentSettings.Control; }
        }

        public bool IsRebinding
        {
            get { return m_rebindingOperation != null; }
        }

        protected void Awake()
        {
            Initialize();
            Load();
        }

        protected void OnDestroy()
        {
            CancelInteractiveRebind();
        }

        public void SetAudioSettingsApplier(IAudioSettingsApplier applier)
        {
            m_audioSettingsApplier = applier;
        }

        public void SetPlaySettingsApplier(IPlaySettingsApplier applier)
        {
            m_playSettingsApplier = applier;
            if (m_playSettingsApplier == null || Play == null)
            {
                return;
            }

            m_playSettingsApplier.Apply(Play);
        }

        public void SetControlSettingsApplier(IControlSettingsApplier applier)
        {
            m_controlSettingsApplier = applier;
        }

        public void Load()
        {
            if (m_settingsSaveService == null)
            {
                m_settingsSaveService = new SettingsSaveService();
            }

            m_currentSettings = m_settingsSaveService.Load();
            if (m_currentSettings == null)
            {
                m_currentSettings = new GameSettingsData();
            }

            ApplyAll();
        }

        public void Save()
        {
            if (m_settingsSaveService == null)
            {
                m_settingsSaveService = new SettingsSaveService();
            }

            Control.BindingOverrides.Clear();

            foreach (var map in m_inputActionAsset.actionMaps)
            {
                foreach (var action in map.actions)
                {
                    for (int i = 0; i < action.bindings.Count; i++)
                    {
                        if (!string.IsNullOrEmpty(action.bindings[i].overridePath))
                        {
                            Control.BindingOverrides.Add(new BindingOverrideData
                            {
                                ActionName = action.name,
                                BindingId = action.bindings[i].id.ToString(),
                                OverridePath = action.bindings[i].overridePath
                            });
                        }
                    }
                }
            }

            m_settingsSaveService.Save(CurrentSettings);

            OnSettingChanged?.Invoke();
        }

        public void ApplyGraphics()
        {
            GraphicsSettingsData graphics = Graphics;
            if (graphics == null)
            {
                return;
            }

            Vector2Int appliedResolution = GetAppliedResolution(graphics);
            Screen.SetResolution(appliedResolution.x, appliedResolution.y, graphics.FullscreenMode);
            QualitySettings.SetQualityLevel(graphics.QualityLevel, true);

            if (graphics.VSyncEnabled)
            {
                QualitySettings.vSyncCount = 1;
                Application.targetFrameRate = -1;
            }
            else
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = graphics.TargetFrameRate;
            }
        }

        public void ApplyAudio()
        {
            AudioSettingsData audio = Audio;
            if (audio == null || m_audioSettingsApplier == null)
            {
                return;
            }

            m_audioSettingsApplier.Apply(audio);
        }

        public void ApplyPlay()
        {
            PlaySettingsData play = Play;
            if (play == null || m_playSettingsApplier == null)
            {
                return;
            }

            m_playSettingsApplier.Apply(play);
        }

        public void ApplyControls()
        {
            ControlSettingsData control = Control;
            if (control == null)
            {
                return;
            }

            IControlSettingsApplier controlSettingsApplier = GetOrCreateControlSettingsApplier();
            if (controlSettingsApplier == null)
            {
                return;
            }

            controlSettingsApplier.Apply(control);
        }

        public void ApplyAll()
        {
            ApplyGraphics();
            ApplyAudio();
            ApplyPlay();
            ApplyControls();
        }

        public void ResetToDefault()
        {
            CancelInteractiveRebind();
            m_currentSettings = new GameSettingsData();
            ApplyAll();
            Save();
        }

        public void ResetCrosshairSettingsToDefault()
        {
            CrosshairDefaults.ApplyTo(Play);
            ApplyPlay();
            Save();
        }

        public string GetBindingDisplayString(string actionName, int bindingIndex)
        {
            return GetBindingDisplayString(actionName, string.Empty, bindingIndex);
        }

        public string GetBindingDisplayString(string actionName, string bindingId, int fallbackBindingIndex)
        {
            InputAction action = GetGameplayAction(actionName);
            if (action == null)
            {
                return string.Empty;
            }

            int bindingIndex = ResolveBindingIndex(action, bindingId, fallbackBindingIndex);
            if (!IsValidBindingIndex(action, bindingIndex))
            {
                return string.Empty;
            }

            return action.GetBindingDisplayString(bindingIndex);
        }

        public string GetBindingPath(string actionName, int bindingIndex)
        {
            return GetBindingPath(actionName, string.Empty, bindingIndex);
        }

        public string GetBindingPath(string actionName, string bindingId, int fallbackBindingIndex)
        {
            InputAction action = GetGameplayAction(actionName);
            if (action == null)
            {
                return string.Empty;
            }

            int bindingIndex = ResolveBindingIndex(action, bindingId, fallbackBindingIndex);
            if (!IsValidBindingIndex(action, bindingIndex))
            {
                return string.Empty;
            }

            InputBinding binding = action.bindings[bindingIndex];
            return string.IsNullOrWhiteSpace(binding.overridePath) ? binding.path : binding.overridePath;
        }

        public bool SetBindingOverride(string actionName, int bindingIndex, string overridePath)
        {
            return SetBindingOverride(actionName, string.Empty, bindingIndex, overridePath);
        }

        public bool SetBindingOverride(string actionName, string bindingId, int fallbackBindingIndex, string overridePath)
        {
            InputAction action = GetGameplayAction(actionName);
            if (action == null)
            {
                return false;
            }

            int bindingIndex = ResolveBindingIndex(action, bindingId, fallbackBindingIndex);
            if (!IsValidBindingIndex(action, bindingIndex))
            {
                return false;
            }

            action.ApplyBindingOverride(bindingIndex, overridePath);
            UpdateBindingOverrideData(action, bindingIndex);
            Save();
            return true;
        }

        public bool StartInteractiveRebind(string actionName, int bindingIndex, Action onCanceled, Action<RebindResultType> onCompleted)
        {
            return StartInteractiveRebind(actionName, string.Empty, bindingIndex, onCanceled, onCompleted);
        }

        public bool StartInteractiveRebind(string actionName, string bindingId, int fallbackBindingIndex, Action onCanceled, Action<RebindResultType> onCompleted)
        {
            if (m_rebindingOperation != null)
            {
                return false;
            }

            InputAction action = GetGameplayAction(actionName);
            if (action == null)
            {
                return false;
            }

            int bindingIndex = ResolveBindingIndex(action, bindingId, fallbackBindingIndex);
            if (!IsValidBindingIndex(action, bindingIndex))
            {
                return false;
            }

            InputBinding binding = action.bindings[bindingIndex];
            if (binding.isComposite)
            {
                return false;
            }

            string previousOverridePath = binding.overridePath;

            action.Disable();

            var rebind = action.PerformInteractiveRebinding(bindingIndex)
                .WithCancelingThrough("<Keyboard>/escape")
                .WithControlsExcluding("<Mouse>/position")
                .WithControlsExcluding("<Mouse>/delta")
                .OnCancel(operation =>
                {
                    action.Enable();
                    operation.Dispose();
                    m_rebindingOperation = null;
                    onCanceled?.Invoke();
                })
                .OnComplete(operation =>
                {
                    RebindResultType resultType = RebindResultType.Success;
                    if (HasDuplicateBinding(action, bindingIndex))
                    {
                        RestoreBindingOverride(action, bindingIndex, previousOverridePath);
                        resultType = RebindResultType.DuplicateBinding;
                    }
                    else
                    {
                        UpdateBindingOverrideData(action, bindingIndex);
                        Save();
                    }

                    action.Enable();
                    operation.Dispose();
                    m_rebindingOperation = null;
                    onCompleted?.Invoke(resultType);
                });

            rebind.WithMagnitudeHavingToBeGreaterThan(0.2f);

            m_rebindingOperation = rebind;
            m_rebindingOperation.Start();

            return true;
        }

        public void CancelInteractiveRebind()
        {
            if (m_rebindingOperation == null)
            {
                return;
            }

            m_rebindingOperation.Cancel();
        }

        public void ResetBindingToDefault(string actionName, int bindingIndex)
        {
            ResetBindingToDefault(actionName, string.Empty, bindingIndex);
        }

        public void ResetBindingToDefault(string actionName, string bindingId, int fallbackBindingIndex)
        {
            InputAction action = GetGameplayAction(actionName);
            if (action == null)
            {
                return;
            }

            int bindingIndex = ResolveBindingIndex(action, bindingId, fallbackBindingIndex);
            if (!IsValidBindingIndex(action, bindingIndex))
            {
                return;
            }

            action.RemoveBindingOverride(bindingIndex);
            RemoveBindingOverrideData(actionName, action.bindings[bindingIndex].id.ToString());
            Save();
        }

        public void ResetAllBindingsToDefault()
        {
            CancelInteractiveRebind();
            Control.BindingOverrides.Clear();
            ApplyControls();
            Save();
        }

        public void SetResolution(int width, int height)
        {
            Graphics.ResolutionWidth = width;
            Graphics.ResolutionHeight = height;
        }

        public void SetFullscreenMode(FullScreenMode fullscreenMode)
        {
            Graphics.FullscreenMode = fullscreenMode;
        }

        public void SetQualityLevel(int qualityLevel)
        {
            Graphics.QualityLevel = qualityLevel;
        }

        public void SetVSyncEnabled(bool enabled)
        {
            Graphics.VSyncEnabled = enabled;
        }

        public void SetTargetFrameRate(int targetFrameRate)
        {
            Graphics.TargetFrameRate = targetFrameRate;
        }

        public Vector2Int GetPrimaryDisplayNativeResolution()
        {
            Resolution[] resolutions = Screen.resolutions;
            if (resolutions != null && resolutions.Length > 0)
            {
                Resolution bestResolution = resolutions[0];
                for (int i = 1; i < resolutions.Length; i++)
                {
                    Resolution candidateResolution = resolutions[i];
                    if (candidateResolution.width > bestResolution.width
                        || (candidateResolution.width == bestResolution.width && candidateResolution.height > bestResolution.height))
                    {
                        bestResolution = candidateResolution;
                    }
                }

                return new Vector2Int(bestResolution.width, bestResolution.height);
            }

            Resolution currentResolution = Screen.currentResolution;
            if (currentResolution.width > 0 && currentResolution.height > 0)
            {
                return new Vector2Int(currentResolution.width, currentResolution.height);
            }

            return new Vector2Int(Graphics.ResolutionWidth, Graphics.ResolutionHeight);
        }

        public void SetMasterVolume(float value)
        {
            Audio.MasterVolume = Mathf.Clamp01(value);
        }

        public void SetSfxVolume(float value)
        {
            Audio.SfxVolume = Mathf.Clamp01(value);
        }

        public void SetBgmVolume(float value)
        {
            Audio.BgmVolume = Mathf.Clamp01(value);
        }

        public void SetVoiceVolume(float value)
        {
            Audio.VoiceVolume = Mathf.Clamp01(value);
        }

        public void SetUiVolume(float value)
        {
            Audio.UiVolume = Mathf.Clamp01(value);
        }

        public void SetMouseSensitivity(float value)
        {
            Play.MouseSensitivity = Mathf.Max(0.0f, value);
        }

        public void SetCrosshairType(PlaySettingsData.CrosshairTypeOption value)
        {
            Play.CrosshairType = value;
        }

        public void SetCrosshairColor(Color value)
        {
            Play.CrosshairColor = value;
        }

        public void SetCrosshairThickness(float value)
        {
            Play.CrosshairThickness = Mathf.Max(0.0f, value);
        }

        public void SetCrosshairLength(float value)
        {
            Play.CrosshairLength = Mathf.Max(0.0f, value);
        }

        public void SetCrosshairOpacity(float value)
        {
            Play.CrosshairOpacity = Mathf.Clamp01(value);
        }

        public void SetCrosshairGap(float value)
        {
            Play.CrosshairGap = Mathf.Max(0.0f, value);
        }

        public void SetUseCenterDot(bool value)
        {
            Play.UseCenterDot = value;
        }

        public void SetCenterDotShape(PlaySettingsData.CenterDotShapeOption value)
        {
            Play.CenterDotShape = value;
        }

        public void SetCenterDotSize(float value)
        {
            Play.CenterDotSize = Mathf.Max(0.0f, value);
        }

        public void SetCenterDotOpacity(float value)
        {
            Play.CenterDotOpacity = Mathf.Clamp01(value);
        }

        private Vector2Int GetAppliedResolution(GraphicsSettingsData graphics)
        {
            if (!UsesDisplayResolution(graphics.FullscreenMode))
            {
                return new Vector2Int(graphics.ResolutionWidth, graphics.ResolutionHeight);
            }

            return GetPrimaryDisplayNativeResolution();
        }

        private bool UsesDisplayResolution(FullScreenMode fullscreenMode)
        {
            return fullscreenMode == FullScreenMode.FullScreenWindow
                || fullscreenMode == FullScreenMode.MaximizedWindow;
        }

        private void Initialize()
        {
            if (m_settingsSaveService == null)
            {
                m_settingsSaveService = new SettingsSaveService();
            }

            if (m_currentSettings == null)
            {
                m_currentSettings = new GameSettingsData();
            }

            if (m_controlSettingsApplier == null && m_inputActionAsset != null)
            {
                m_controlSettingsApplier = new ControlSettingsApplier(m_inputActionAsset, m_gameplayActionMapName);
            }
        }

        private IControlSettingsApplier GetOrCreateControlSettingsApplier()
        {
            if (m_controlSettingsApplier == null && m_inputActionAsset != null)
            {
                m_controlSettingsApplier = new ControlSettingsApplier(m_inputActionAsset, m_gameplayActionMapName);
            }

            return m_controlSettingsApplier;
        }

        private InputActionMap GetGameplayActionMap()
        {
            if (m_inputActionAsset == null)
            {
                return null;
            }

            return m_inputActionAsset.FindActionMap(m_gameplayActionMapName, false);
        }

        private InputAction GetGameplayAction(string actionName)
        {
            if (string.IsNullOrWhiteSpace(actionName))
            {
                return null;
            }

            InputActionMap gameplayMap = GetGameplayActionMap();
            if (gameplayMap == null)
            {
                return null;
            }

            return gameplayMap.FindAction(actionName, false);
        }

        private int ResolveBindingIndex(InputAction action, string bindingId, int fallbackBindingIndex)
        {
            if (action == null)
            {
                return -1;
            }

            if (!string.IsNullOrWhiteSpace(bindingId))
            {
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    if (string.Equals(action.bindings[i].id.ToString(), bindingId, StringComparison.OrdinalIgnoreCase))
                    {
                        return i;
                    }
                }
            }

            if (IsValidBindingIndex(action, fallbackBindingIndex))
            {
                return fallbackBindingIndex;
            }

            for (int i = 0; i < action.bindings.Count; i++)
            {
                if (!action.bindings[i].isComposite)
                {
                    return i;
                }
            }

            return -1;
        }

        private bool IsValidBindingIndex(InputAction action, int bindingIndex)
        {
            return action != null && bindingIndex >= 0 && bindingIndex < action.bindings.Count;
        }

        private bool HasDuplicateBinding(InputAction targetAction, int targetBindingIndex)
        {
            if (!IsValidBindingIndex(targetAction, targetBindingIndex))
            {
                return false;
            }

            string targetBindingPath = GetEffectiveBindingPath(targetAction.bindings[targetBindingIndex]);
            if (string.IsNullOrWhiteSpace(targetBindingPath))
            {
                return false;
            }

            InputActionMap gameplayMap = GetGameplayActionMap();
            if (gameplayMap == null)
            {
                return false;
            }

            foreach (InputAction action in gameplayMap.actions)
            {
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    if (action == targetAction && i == targetBindingIndex)
                    {
                        continue;
                    }

                    InputBinding binding = action.bindings[i];
                    if (binding.isComposite)
                    {
                        continue;
                    }

                    string candidateBindingPath = GetEffectiveBindingPath(binding);
                    if (string.IsNullOrWhiteSpace(candidateBindingPath))
                    {
                        continue;
                    }

                    if (string.Equals(targetBindingPath, candidateBindingPath, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private string GetEffectiveBindingPath(InputBinding binding)
        {
            if (!string.IsNullOrWhiteSpace(binding.overridePath))
            {
                return binding.overridePath;
            }

            return binding.path;
        }

        private void RestoreBindingOverride(InputAction action, int bindingIndex, string previousOverridePath)
        {
            if (!IsValidBindingIndex(action, bindingIndex))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(previousOverridePath))
            {
                action.RemoveBindingOverride(bindingIndex);
                return;
            }

            action.ApplyBindingOverride(bindingIndex, previousOverridePath);
        }

        private void UpdateBindingOverrideData(InputAction action, int bindingIndex)
        {
            if (!IsValidBindingIndex(action, bindingIndex))
            {
                return;
            }

            InputBinding binding = action.bindings[bindingIndex];
            string bindingId = binding.id.ToString();
            string overridePath = binding.overridePath;

            if (string.IsNullOrWhiteSpace(overridePath))
            {
                RemoveBindingOverrideData(action.name, bindingId);
                return;
            }

            BindingOverrideData targetData = FindBindingOverrideData(action.name, bindingId);
            if (targetData == null)
            {
                targetData = new BindingOverrideData();
                Control.BindingOverrides.Add(targetData);
            }

            targetData.ActionName = action.name;
            targetData.BindingId = bindingId;
            targetData.OverridePath = overridePath;
        }

        private BindingOverrideData FindBindingOverrideData(string actionName, string bindingId)
        {
            List<BindingOverrideData> bindingOverrides = Control.BindingOverrides;
            for (int i = 0; i < bindingOverrides.Count; i++)
            {
                BindingOverrideData bindingOverride = bindingOverrides[i];
                if (bindingOverride == null)
                {
                    continue;
                }

                if (string.Equals(bindingOverride.ActionName, actionName, StringComparison.Ordinal)
                    && string.Equals(bindingOverride.BindingId, bindingId, StringComparison.OrdinalIgnoreCase))
                {
                    return bindingOverride;
                }
            }

            return null;
        }

        private void RemoveBindingOverrideData(string actionName, string bindingId)
        {
            List<BindingOverrideData> bindingOverrides = Control.BindingOverrides;
            for (int i = bindingOverrides.Count - 1; i >= 0; i--)
            {
                BindingOverrideData bindingOverride = bindingOverrides[i];
                if (bindingOverride == null)
                {
                    bindingOverrides.RemoveAt(i);
                    continue;
                }

                if (string.Equals(bindingOverride.ActionName, actionName, StringComparison.Ordinal)
                    && string.Equals(bindingOverride.BindingId, bindingId, StringComparison.OrdinalIgnoreCase))
                {
                    bindingOverrides.RemoveAt(i);
                }
            }
        }
    }
}