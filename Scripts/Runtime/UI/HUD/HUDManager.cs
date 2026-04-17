using UnityEngine;

namespace KuroAka
{
    public class HUDManager : MonoBehaviour
    {
        [SerializeField] private GameObject m_hudRoot;

        [SerializeField] private HealthBarUI m_healthBarUI;
        [SerializeField] private AmmoUI m_ammoUI;
        [SerializeField] private SkillCooldownUI m_skillCooldownUI;
        [SerializeField] private CrosshairUI m_crosshairUI;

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

        public void SetSkillCooldown(float remain, float max)
        {
            if (m_skillCooldownUI == null)
            {
                return;
            }

            m_skillCooldownUI.SetCooldown(remain, max);
        }

        public void SetSkillReady(bool isReady)
        {
            if (m_skillCooldownUI == null)
            {
                return;
            }

            m_skillCooldownUI.SetReady(isReady);
        }

        public void SetCrosshairVisible(bool isVisible)
        {
            if (m_crosshairUI == null)
            {
                return;
            }

            m_crosshairUI.SetVisible(isVisible);
        }

        public void SetCrosshairSpread(float spread)
        {
            if (m_crosshairUI == null)
            {
                return;
            }

            m_crosshairUI.SetSpread(spread);
        }

        public void ApplyCrosshairViewData(CrosshairViewData viewData)
        {
            if (m_crosshairUI == null)
            {
                return;
            }

            m_crosshairUI.ApplyViewData(viewData);
        }

        public void SetCrosshairColor(Color color)
        {
            if (m_crosshairUI == null)
            {
                return;
            }

            m_crosshairUI.SetColor(color);
        }

        public void SetCrosshairType(CrosshairViewData.CrosshairType crosshairType)
        {
            if (m_crosshairUI == null)
            {
                return;
            }

            m_crosshairUI.SetCrosshairType(crosshairType);
        }

        public void SetCrosshairThickness(float thickness)
        {
            if (m_crosshairUI == null)
            {
                return;
            }

            m_crosshairUI.SetThickness(thickness);
        }

        public void SetCrosshairLength(float length)
        {
            if (m_crosshairUI == null)
            {
                return;
            }

            m_crosshairUI.SetLength(length);
        }

        public void SetCrosshairGap(float gap)
        {
            if (m_crosshairUI == null)
            {
                return;
            }

            m_crosshairUI.SetGap(gap);
        }

        public void SetCrosshairOpacity(float opacity)
        {
            if (m_crosshairUI == null)
            {
                return;
            }

            m_crosshairUI.SetOpacity(opacity);
        }

        public void SetCrosshairUseCenterDot(bool useCenterDot)
        {
            if (m_crosshairUI == null)
            {
                return;
            }

            m_crosshairUI.SetUseCenterDot(useCenterDot);
        }

        public void SetCrosshairCenterDotSize(float size)
        {
            if (m_crosshairUI == null)
            {
                return;
            }

            m_crosshairUI.SetCenterDotSize(size);
        }

        public void SetCrosshairCenterDotOpacity(float opacity)
        {
            if (m_crosshairUI == null)
            {
                return;
            }

            m_crosshairUI.SetCenterDotOpacity(opacity);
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
            if (m_skillCooldownUI == null)
            {
                return;
            }

            m_skillCooldownUI.Clear();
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
