using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KuroAka
{
    public class HUDManager : MonoBehaviour
    {
        private const float k_minBindingBackgroundWidth = 50f;
        private const float k_bindingBackgroundHorizontalPadding = 32f;
        private const float k_minKillEffectDuration = 0.01f;
        private const float k_defaultKillEffectScale = 1f;
        private static Sprite s_whiteSprite;

        [Serializable]
        private class BindingDisplayItem
        {
            [SerializeField] private string m_actionName;
            [SerializeField] private string m_bindingId;
            [SerializeField] private int m_bindingIndex;
            [SerializeField] private TextMeshProUGUI m_bindingValueLabel;
            [SerializeField] private RectTransform m_backgroundRect;

            public string ActionName => m_actionName;
            public string BindingId => m_bindingId;
            public int BindingIndex => m_bindingIndex;
            public TextMeshProUGUI BindingValueLabel => m_bindingValueLabel;
            public RectTransform BackgroundRect => m_backgroundRect;
        }

        [SerializeField] private GameObject m_hudRoot;
        [Header("HUD References")]
        [SerializeField] private HealthBarUI m_healthBarUI;
        [SerializeField] private AmmoUI m_ammoUI;
        [SerializeField] private SkillCooldownUI m_skill1CooldownUI;
        [SerializeField] private SkillCooldownUI m_skill2CooldownUI;
        [SerializeField] private CrosshairUI m_crosshairUI;
        [SerializeField] private BindingDisplayItem[] m_bindingDisplayItems;

        [Header("Kill Confirm")]
        [SerializeField] private RectTransform m_killConfirmRect;
        [SerializeField] private Image m_killConfirmImage;
        [SerializeField] private Sprite m_killConfirmSprite;
        [SerializeField] private Vector2 m_killConfirmSize = new Vector2(48f, 48f);
        [SerializeField] private Color m_killConfirmColor = new Color(1f, 1f, 1f, 0.95f);
        [SerializeField] private float m_killConfirmDuration = 0.18f;
        [SerializeField] private float m_killConfirmStartScale = 0.75f;
        [SerializeField] private float m_killConfirmEndScale = 1.1f;

        private DamageIndicatorUI m_damageIndicatorUI;
        private float m_killConfirmHideTime;
        private bool m_isKillConfirmPlaying;

        private void Awake()
        {
            m_damageIndicatorUI = GetComponent<DamageIndicatorUI>();
            if (m_damageIndicatorUI == null)
            {
                m_damageIndicatorUI = GetComponentInChildren<DamageIndicatorUI>(true);
            }

            EnsureKillConfirmUi();
            SetKillConfirmVisible(false);
        }

        private void OnEnable()
        {
            if (App.SettingsManager != null)
            {
                App.SettingsManager.OnSettingChanged += RefreshBindingLabels;
            }

            RefreshBindingLabels();
        }

        private void OnDisable()
        {
            if (App.SettingsManager != null)
            {
                App.SettingsManager.OnSettingChanged -= RefreshBindingLabels;
            }

            m_isKillConfirmPlaying = false;
            SetKillConfirmVisible(false);
        }

        private void Update()
        {
            if (!m_isKillConfirmPlaying)
            {
                return;
            }

            float duration = Mathf.Max(k_minKillEffectDuration, m_killConfirmDuration);
            float normalizedTime = 1f - Mathf.Clamp01((m_killConfirmHideTime - Time.unscaledTime) / duration);
            ApplyKillConfirmVisual(normalizedTime);
            if (Time.unscaledTime < m_killConfirmHideTime)
            {
                return;
            }

            m_isKillConfirmPlaying = false;
            SetKillConfirmVisible(false);
        }

        public void SetHealth(float current, float max)
        {
            if (m_healthBarUI == null)
            {
                return;
            }

            m_healthBarUI.SetValue(current, max);
        }

        public void SetAmmo(int current, int max)
        {
            if (m_ammoUI == null)
            {
                return;
            }

            m_ammoUI.SetValue(current, max);
        }

        public void SetSkill1Casting()
        {
            if (m_skill1CooldownUI == null)
            {
                return;
            }

            m_skill1CooldownUI.SetCasting();
        }

        public void SetSkill2Casting()
        {
            if (m_skill2CooldownUI == null)
            {
                return;
            }

            m_skill2CooldownUI.SetCasting();
        }

        public void SetSkill1Cooldown(float remain, float max)
        {
            if (m_skill1CooldownUI == null)
            {
                return;
            }

            m_skill1CooldownUI.SetCooldown(remain, max);
        }

        public void SetSkill2Cooldown(float remain, float max)
        {
            if (m_skill2CooldownUI == null)
            {
                return;
            }

            m_skill2CooldownUI.SetCooldown(remain, max);
        }

        public void ClearSkillCooldowns()
        {
            if (m_skill1CooldownUI != null)
            {
                m_skill1CooldownUI.Clear();
            }

            if (m_skill2CooldownUI != null)
            {
                m_skill2CooldownUI.Clear();
            }
        }

        public void SetCrosshairVisible(bool isVisible)
        {
            if (m_crosshairUI == null)
            {
                return;
            }

            m_crosshairUI.SetVisible(isVisible);
        }

        public void ApplyCrosshairViewData(CrosshairViewData viewData)
        {
            if (m_crosshairUI == null)
            {
                return;
            }

            m_crosshairUI.ApplyViewData(viewData);
        }

        public void PlayCrosshairHitFeedback(bool isHeadshot)
        {
            if (m_crosshairUI == null)
            {
                return;
            }

            m_crosshairUI.PlayHitFeedback(isHeadshot);
        }

        public void PlayDamageIndicator(Transform targetTransform, Transform attackerTransform, Vector3 attackerPosition)
        {
            if (m_damageIndicatorUI == null)
            {
                return;
            }

            m_damageIndicatorUI.PlayIndicator(targetTransform, attackerTransform, attackerPosition);
        }

        public void PlayKillConfirm()
        {
            EnsureKillConfirmUi();
            m_isKillConfirmPlaying = true;
            m_killConfirmHideTime = Time.unscaledTime + Mathf.Max(k_minKillEffectDuration, m_killConfirmDuration);
            ApplyKillConfirmVisual(0f);
            SetKillConfirmVisible(true);
        }

        public void ClearHealth()
        {
            if (m_healthBarUI == null)
            {
                return;
            }

            m_healthBarUI.Clear();
        }

        public void ClearAmmo()
        {
            if (m_ammoUI == null)
            {
                return;
            }

            m_ammoUI.Clear();
        }

        public void ClearSkillCooldown()
        {
            if (m_skill1CooldownUI == null)
            {
                return;
            }

            m_skill1CooldownUI.Clear();
        }

        public void ClearCrosshair()
        {
            if (m_crosshairUI == null)
            {
                return;
            }

            m_crosshairUI.Clear();
        }

        public void ClearAll()
        {
            ClearHealth();
            ClearAmmo();
            ClearSkillCooldown();
            ClearCrosshair();
            m_isKillConfirmPlaying = false;
            SetKillConfirmVisible(false);
        }

        public void Show()
        {
            SetVisible(true);
        }

        public void Hide()
        {
            SetVisible(false);
        }

        public void SetVisible(bool isVisible)
        {
            if (m_damageIndicatorUI != null)
            {
                m_damageIndicatorUI.SetVisible(isVisible);
            }

            if (!isVisible)
            {
                SetKillConfirmVisible(false);
            }

            GameObject targetRoot = m_hudRoot != null ? m_hudRoot : gameObject;
            targetRoot.SetActive(isVisible);
        }

        public void RefreshBindingLabels()
        {
            if (m_bindingDisplayItems == null)
            {
                return;
            }

            for (int i = 0; i < m_bindingDisplayItems.Length; i++)
            {
                BindingDisplayItem bindingDisplayItem = m_bindingDisplayItems[i];
                if (bindingDisplayItem == null || bindingDisplayItem.BindingValueLabel == null)
                {
                    continue;
                }

                string bindingDisplayString = GetBindingDisplayString(
                    bindingDisplayItem.ActionName,
                    bindingDisplayItem.BindingId,
                    bindingDisplayItem.BindingIndex);
                bindingDisplayItem.BindingValueLabel.text = bindingDisplayString;
                ResizeBindingBackground(bindingDisplayItem, bindingDisplayString);
            }
        }

        private void EnsureKillConfirmUi()
        {
            if (m_killConfirmRect == null)
            {
                GameObject targetRoot = m_hudRoot != null ? m_hudRoot : gameObject;
                GameObject killConfirmObject = new GameObject("KillConfirm");
                killConfirmObject.transform.SetParent(targetRoot.transform, false);
                m_killConfirmRect = killConfirmObject.AddComponent<RectTransform>();
                m_killConfirmRect.anchorMin = new Vector2(0.5f, 0.5f);
                m_killConfirmRect.anchorMax = new Vector2(0.5f, 0.5f);
                m_killConfirmRect.pivot = new Vector2(0.5f, 0.5f);
                m_killConfirmRect.anchoredPosition = Vector2.zero;
                m_killConfirmRect.sizeDelta = m_killConfirmSize;
                killConfirmObject.AddComponent<CanvasRenderer>();
                m_killConfirmImage = killConfirmObject.AddComponent<Image>();
            }
            else if (m_killConfirmImage == null)
            {
                m_killConfirmImage = m_killConfirmRect.GetComponent<Image>();
                if (m_killConfirmImage == null)
                {
                    m_killConfirmImage = m_killConfirmRect.gameObject.AddComponent<Image>();
                }
            }

            m_killConfirmRect.sizeDelta = m_killConfirmSize;
            m_killConfirmImage.raycastTarget = false;
            m_killConfirmImage.sprite = m_killConfirmSprite != null ? m_killConfirmSprite : GetWhiteSprite();
            m_killConfirmImage.color = m_killConfirmColor;
            m_killConfirmImage.preserveAspect = true;
        }

        private void ApplyKillConfirmVisual(float normalizedTime)
        {
            float clampedTime = Mathf.Clamp01(normalizedTime);
            float scale = Mathf.Lerp(m_killConfirmStartScale, m_killConfirmEndScale, clampedTime);
            float alpha = Mathf.Lerp(m_killConfirmColor.a, 0f, clampedTime);
            Color color = m_killConfirmColor;
            color.a = alpha;
            m_killConfirmRect.sizeDelta = m_killConfirmSize;
            m_killConfirmRect.localScale = Vector3.one * Mathf.Max(0.01f, scale);
            m_killConfirmImage.color = color;
        }

        private void SetKillConfirmVisible(bool isVisible)
        {
            if (m_killConfirmImage == null)
            {
                return;
            }

            m_killConfirmImage.enabled = isVisible;
        }

        private string GetBindingDisplayString(string actionName, string bindingId, int bindingIndex)
        {
            if (string.IsNullOrWhiteSpace(actionName))
            {
                return string.Empty;
            }

            if (App.SettingsManager == null)
            {
                return string.Empty;
            }

            return App.SettingsManager.GetBindingDisplayString(actionName, bindingId, bindingIndex);
        }

        private void ResizeBindingBackground(BindingDisplayItem bindingDisplayItem, string bindingDisplayString)
        {
            if (bindingDisplayItem.BackgroundRect == null)
            {
                return;
            }

            float backgroundWidth = k_minBindingBackgroundWidth;
            if (!string.IsNullOrEmpty(bindingDisplayString))
            {
                bindingDisplayItem.BindingValueLabel.ForceMeshUpdate();
                backgroundWidth = Mathf.Max(
                    k_minBindingBackgroundWidth,
                    bindingDisplayItem.BindingValueLabel.preferredWidth + k_bindingBackgroundHorizontalPadding);
            }

            Vector2 backgroundSize = bindingDisplayItem.BackgroundRect.sizeDelta;
            backgroundSize.x = backgroundWidth;
            bindingDisplayItem.BackgroundRect.sizeDelta = backgroundSize;
        }

        private static Sprite GetWhiteSprite()
        {
            if (s_whiteSprite != null)
            {
                return s_whiteSprite;
            }

            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            texture.hideFlags = HideFlags.HideAndDontSave;
            s_whiteSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            s_whiteSprite.hideFlags = HideFlags.HideAndDontSave;
            return s_whiteSprite;
        }
    }
}