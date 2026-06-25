using UnityEngine;
using UnityEngine.UI;
namespace KuroAka
{
    public class DamageIndicatorUI : MonoBehaviour
    {
        private const string k_runtimeIndicatorName = "DamageIndicator";
        private sealed class IndicatorSlot
        {
            public RectTransform RectTransform;
            public Image Image;
            public Transform TargetTransform;
            public Transform AttackerTransform;
            public Vector3 LastKnownWorldPosition;
            public Color BaseColor;
            public float RemainingTime;
            public bool IsActive;
        }
        [Header("References")]
        [SerializeField] private Image m_indicatorItemPrefab;
        [SerializeField] private RectTransform m_indicatorParent;
        [Header("Settings")]
        [SerializeField] private int m_maxIndicatorCount = 4;
        [SerializeField] private float m_indicatorDistance = 220f;
        [SerializeField] private Vector2 m_indicatorSize = new Vector2(96f, 96f);
        [SerializeField] private float m_duration = 0.45f;
        [SerializeField] private float m_maxAlpha = 0.9f;
        [SerializeField] private bool m_useUnscaledTime = true;
        [SerializeField] private bool m_hideWhenInactive = true;
        private IndicatorSlot[] m_indicatorSlots;
        private bool m_isVisible = true;
        private void Awake()
        {
            EnsureIndicatorSetup();
            ClearIndicatorsImmediate();
        }
        private void OnDisable()
        {
            ClearIndicatorsImmediate();
        }
        private void Update()
        {
            if (!m_isVisible || m_indicatorSlots == null)
            {
                return;
            }
            float deltaTime = m_useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            for (int i = 0; i < m_indicatorSlots.Length; i++)
            {
                IndicatorSlot indicatorSlot = m_indicatorSlots[i];
                if (!indicatorSlot.IsActive)
                {
                    continue;
                }
                indicatorSlot.RemainingTime = Mathf.Max(0f, indicatorSlot.RemainingTime - deltaTime);
                if (indicatorSlot.RemainingTime <= 0f || indicatorSlot.TargetTransform == null)
                {
                    DeactivateSlot(indicatorSlot);
                    continue;
                }
                if (indicatorSlot.AttackerTransform != null)
                {
                    indicatorSlot.LastKnownWorldPosition = indicatorSlot.AttackerTransform.position;
                }
                UpdateSlotTransform(indicatorSlot);
                UpdateSlotVisual(indicatorSlot);
            }
        }
        public void SetVisible(bool isVisible)
        {
            m_isVisible = isVisible;
            if (!m_isVisible)
            {
                ClearIndicatorsImmediate();
            }
        }
        public void PlayIndicator(Transform targetTransform, Transform attackerTransform, Vector3 attackerPosition)
        {
            if (!m_isVisible || targetTransform == null)
            {
                return;
            }
            EnsureIndicatorSetup();
            IndicatorSlot indicatorSlot = GetReusableSlot();
            if (indicatorSlot == null)
            {
                return;
            }
            indicatorSlot.TargetTransform = targetTransform;
            indicatorSlot.AttackerTransform = attackerTransform;
            indicatorSlot.LastKnownWorldPosition = attackerTransform != null ? attackerTransform.position : attackerPosition;
            indicatorSlot.RemainingTime = Mathf.Max(0.01f, m_duration);
            indicatorSlot.IsActive = true;
            UpdateSlotTransform(indicatorSlot);
            UpdateSlotVisual(indicatorSlot);
        }
        private void EnsureIndicatorSetup()
        {
            if (m_indicatorParent == null || m_indicatorItemPrefab == null)
            {
                return;
            }
            int slotCount = Mathf.Max(1, m_maxIndicatorCount);
            if (m_indicatorSlots != null && m_indicatorSlots.Length == slotCount)
            {
                return;
            }
            CreateIndicatorSlots(slotCount);
        }
        private void CreateIndicatorSlots(int slotCount)
        {
            ClearIndicatorsImmediate();
            m_indicatorSlots = new IndicatorSlot[slotCount];
            for (int i = 0; i < slotCount; i++)
            {
                Image indicatorImage = Instantiate(m_indicatorItemPrefab, m_indicatorParent);
                indicatorImage.name = $"{k_runtimeIndicatorName}_{i}";
                indicatorImage.raycastTarget = false;
                RectTransform rectTransform = indicatorImage.rectTransform;
                rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                rectTransform.pivot = new Vector2(0.5f, 0.5f);
                rectTransform.anchoredPosition = Vector2.zero;
                rectTransform.sizeDelta = m_indicatorSize;
                rectTransform.localRotation = Quaternion.identity;
                rectTransform.localScale = Vector3.one;
                m_indicatorSlots[i] = new IndicatorSlot
                {
                    RectTransform = rectTransform,
                    Image = indicatorImage,
                    BaseColor = indicatorImage.color,
                    RemainingTime = 0f,
                    IsActive = false,
                };
                if (m_hideWhenInactive)
                {
                    indicatorImage.gameObject.SetActive(false);
                }
            }
        }
        private IndicatorSlot GetReusableSlot()
        {
            if (m_indicatorSlots == null || m_indicatorSlots.Length == 0)
            {
                return null;
            }
            IndicatorSlot candidate = m_indicatorSlots[0];
            for (int i = 0; i < m_indicatorSlots.Length; i++)
            {
                IndicatorSlot indicatorSlot = m_indicatorSlots[i];
                if (!indicatorSlot.IsActive)
                {
                    return indicatorSlot;
                }
                if (indicatorSlot.RemainingTime < candidate.RemainingTime)
                {
                    candidate = indicatorSlot;
                }
            }
            return candidate;
        }
        private void UpdateSlotTransform(IndicatorSlot indicatorSlot)
        {
            Vector3 direction = indicatorSlot.LastKnownWorldPosition - indicatorSlot.TargetTransform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.0001f)
            {
                DeactivateSlot(indicatorSlot);
                return;
            }
            Vector3 localDirection = indicatorSlot.TargetTransform.InverseTransformDirection(direction.normalized);
            float angle = Mathf.Atan2(localDirection.x, localDirection.z) * Mathf.Rad2Deg;
            float radians = angle * Mathf.Deg2Rad;
            indicatorSlot.RectTransform.anchoredPosition = new Vector2(Mathf.Sin(radians), Mathf.Cos(radians)) * m_indicatorDistance;
            indicatorSlot.RectTransform.localRotation = Quaternion.Euler(0f, 0f, -angle);
            indicatorSlot.RectTransform.sizeDelta = m_indicatorSize;
        }
        private void UpdateSlotVisual(IndicatorSlot indicatorSlot)
        {
            float duration = Mathf.Max(0.01f, m_duration);
            float normalized = Mathf.Clamp01(indicatorSlot.RemainingTime / duration);
            Color color = indicatorSlot.BaseColor;
            color.a = normalized * Mathf.Clamp01(m_maxAlpha);
            indicatorSlot.Image.color = color;
            if (m_hideWhenInactive)
            {
                indicatorSlot.Image.gameObject.SetActive(true);
            }
        }
        private void ClearIndicatorsImmediate()
        {
            if (m_indicatorSlots == null)
            {
                return;
            }
            for (int i = 0; i < m_indicatorSlots.Length; i++)
            {
                DeactivateSlot(m_indicatorSlots[i]);
            }
        }
        private void DeactivateSlot(IndicatorSlot indicatorSlot)
        {
            if (indicatorSlot == null)
            {
                return;
            }
            indicatorSlot.TargetTransform = null;
            indicatorSlot.AttackerTransform = null;
            indicatorSlot.LastKnownWorldPosition = Vector3.zero;
            indicatorSlot.RemainingTime = 0f;
            indicatorSlot.IsActive = false;
            if (indicatorSlot.Image == null)
            {
                return;
            }
            Color color = indicatorSlot.BaseColor;
            color.a = 0f;
            indicatorSlot.Image.color = color;
            if (m_hideWhenInactive)
            {
                indicatorSlot.Image.gameObject.SetActive(false);
            }
        }
    }
}