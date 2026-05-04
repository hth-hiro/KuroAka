using UnityEngine;

namespace KuroAka
{
    public class HUDManager : MonoBehaviour
    {
        [SerializeField] private GameObject m_hudRoot;

        [Header("HUD References")]
        [SerializeField] private HealthBarUI m_healthBarUI;
        [SerializeField] private AmmoUI m_ammoUI;
        [SerializeField] private SkillCooldownUI m_skill1CooldownUI;
        [SerializeField] private SkillCooldownUI m_skill2CooldownUI;
        [SerializeField] private CrosshairUI m_crosshairUI;
        //[SerializeField] private QuickSlotUI m_quickSlotUI;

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
            GameObject targetRoot = m_hudRoot != null ? m_hudRoot : gameObject;
            targetRoot.SetActive(isVisible);
        }
    }
}