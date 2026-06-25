using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KuroAka
{
    public sealed class EnemyWorldHealthBarUI : MonoBehaviour
    {
        private const float k_framePadding = 2f;
        private const float k_defaultBarWidth = 96f;
        private const float k_defaultBarHeight = 18f;
        private const float k_defaultTickHeightRatio = 0.65f;
        private static Sprite s_whiteSprite;

        [SerializeField] private RectTransform m_root;
        [SerializeField] private RectTransform m_fillRect;
        [SerializeField] private Image m_fillImage;
        [SerializeField] private Image m_backgroundImage;
        [SerializeField] private Image m_frameImage;
        [SerializeField] private RectTransform m_majorTicksRoot;
        [SerializeField] private RectTransform m_minorTicksRoot;
        [SerializeField] private float m_worldScale = 0.01f;
        [SerializeField] private Vector3 m_localOffset = new Vector3(0, 1, 0);
        [SerializeField] private float m_barWidth = k_defaultBarWidth;
        [SerializeField] private float m_barHeight = k_defaultBarHeight;
        [SerializeField] private Color m_fillColor = new Color(0.95f, 0.16f, 0.16f, 0.95f);
        [SerializeField] private Color m_backgroundColor = new Color(0f, 0f, 0f, 0.65f);
        [SerializeField] private Color m_frameColor = new Color(1f, 1f, 1f, 0.9f);
        [SerializeField] private Color m_minorTickColor = new Color(1f, 1f, 1f, 0.55f);
        [SerializeField] private Color m_majorTickColor = new Color(1f, 1f, 1f, 0.95f);
        [SerializeField] private float m_minorTickValueStep = 10f;
        [SerializeField] private float m_majorTickValueStep = 100f;
        [SerializeField] private float m_minorTickWidth = 1f;
        [SerializeField] private float m_majorTickWidth = 2f;
        [SerializeField] private float m_tickHeight = 10f;
        [SerializeField] private float m_tickInset = 2f;
        [SerializeField] private bool m_rebuildTicksOnHealthMaxChanged = true;

        private Canvas m_canvas;
        private bool m_isHierarchyBuilt;
        private float m_lastMaxHealth = -1f;
        private readonly List<Image> m_majorTickImages = new List<Image>(16);
        private readonly List<Image> m_minorTickImages = new List<Image>(64);

        public float WorldScale
        {
            get
            {
                return m_worldScale;
            }
        }

        private void Awake()
        {
            EnsureHierarchyBuilt();
            ApplyLayout();
        }

        private void LateUpdate()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                return;
            }

            if (m_canvas != null)
            {
                m_canvas.worldCamera = camera;
            }

            Vector3 forward = camera.transform.rotation * Vector3.forward;
            transform.rotation = Quaternion.LookRotation(forward, camera.transform.up);
        }

        public static EnemyWorldHealthBarUI CreateUnderAnchor(Transform anchor, Vector3 localOffset, float worldScale)
        {
            GameObject rootObject = new GameObject("EnemyWorldHealthBarUI");
            rootObject.transform.SetParent(anchor, false);
            rootObject.transform.localPosition = localOffset;
            rootObject.transform.localRotation = Quaternion.identity;

            EnemyWorldHealthBarUI ui = rootObject.AddComponent<EnemyWorldHealthBarUI>();
            ui.m_worldScale = Mathf.Max(0.001f, worldScale);
            ui.m_localOffset = localOffset;
            ui.EnsureHierarchyBuilt();
            ui.ApplyLayout();
            ui.ResetView();
            return ui;
        }

        public void SetHealth(float currentHealth, float maxHealth)
        {
            EnsureHierarchyBuilt();
            ApplyLayout();

            float fillAmount = maxHealth <= 0f ? 0f : Mathf.Clamp01(currentHealth / maxHealth);
            float contentWidth = Mathf.Max(0f, m_barWidth - (k_framePadding * 2f));
            float contentHeight = Mathf.Max(0f, m_barHeight - (k_framePadding * 2f));
            Vector2 size = m_fillRect.sizeDelta;
            size.x = contentWidth * fillAmount;
            size.y = contentHeight;
            m_fillRect.sizeDelta = size;

            if (m_rebuildTicksOnHealthMaxChanged && !Mathf.Approximately(m_lastMaxHealth, maxHealth))
            {
                RebuildTicks(maxHealth);
            }
        }

        public void SetVisible(bool isVisible)
        {
            gameObject.SetActive(isVisible);
        }

        public void ResetView()
        {
            EnsureHierarchyBuilt();
            ApplyLayout();
            RebuildTicks(0f);
            SetHealth(0f, 1f);
            SetVisible(false);
        }

        public void ApplyLayout()
        {
            EnsureHierarchyBuilt();

            transform.localPosition = m_localOffset;
            transform.localScale = Vector3.one * Mathf.Max(0.001f, m_worldScale);

            m_root.sizeDelta = new Vector2(Mathf.Max(1f, m_barWidth), Mathf.Max(1f, m_barHeight));
            ApplyRootChildRect(m_backgroundImage.rectTransform);
            ApplyRootChildRect(m_frameImage.rectTransform);
            ApplyRootChildRect(m_majorTicksRoot);
            ApplyRootChildRect(m_minorTicksRoot);

            m_backgroundImage.color = m_backgroundColor;
            m_fillImage.color = m_fillColor;
            Outline outline = EnsureOutline(m_frameImage.gameObject);
            outline.effectColor = m_frameColor;

            float contentWidth = Mathf.Max(0f, m_barWidth - (k_framePadding * 2f));
            float contentHeight = Mathf.Max(0f, m_barHeight - (k_framePadding * 2f));
            m_fillRect.anchorMin = new Vector2(0f, 0.5f);
            m_fillRect.anchorMax = new Vector2(0f, 0.5f);
            m_fillRect.pivot = new Vector2(0f, 0.5f);
            m_fillRect.anchoredPosition = new Vector2(k_framePadding, 0f);
            m_fillRect.sizeDelta = new Vector2(contentWidth, contentHeight);
        }

        public void RebuildTicks(float maxHealth)
        {
            EnsureHierarchyBuilt();
            ApplyLayout();
            m_lastMaxHealth = maxHealth;
            ConfigureTicks(
                m_minorTicksRoot,
                m_minorTickImages,
                Mathf.Max(0f, m_minorTickValueStep),
                Mathf.Max(0.5f, m_minorTickWidth),
                Mathf.Max(1f, m_tickHeight * k_defaultTickHeightRatio),
                m_minorTickColor,
                maxHealth,
                true);
            ConfigureTicks(
                m_majorTicksRoot,
                m_majorTickImages,
                Mathf.Max(0f, m_majorTickValueStep),
                Mathf.Max(0.5f, m_majorTickWidth),
                Mathf.Max(1f, m_tickHeight),
                m_majorTickColor,
                maxHealth,
                false);
        }

        private void EnsureHierarchyBuilt()
        {
            if (m_isHierarchyBuilt)
            {
                return;
            }

            if (HasValidReferences())
            {
                CacheCanvas();
                m_isHierarchyBuilt = true;
                return;
            }

            BuildHierarchy();
            m_isHierarchyBuilt = true;
        }

        private bool HasValidReferences()
        {
            return m_root != null
                && m_fillRect != null
                && m_fillImage != null
                && m_backgroundImage != null
                && m_frameImage != null
                && m_majorTicksRoot != null
                && m_minorTicksRoot != null;
        }

        private void CacheCanvas()
        {
            m_canvas = GetComponent<Canvas>();
        }

        private void BuildHierarchy()
        {
            RectTransform canvasRect = GetComponent<RectTransform>();
            if (canvasRect == null)
            {
                canvasRect = gameObject.AddComponent<RectTransform>();
            }

            canvasRect.sizeDelta = new Vector2(m_barWidth, m_barHeight);

            m_canvas = GetComponent<Canvas>();
            if (m_canvas == null)
            {
                m_canvas = gameObject.AddComponent<Canvas>();
            }

            m_canvas.renderMode = RenderMode.WorldSpace;
            m_canvas.overrideSorting = true;
            m_canvas.sortingOrder = 220;

            CanvasScaler scaler = GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                scaler = gameObject.AddComponent<CanvasScaler>();
            }

            scaler.dynamicPixelsPerUnit = 100f;
            scaler.referencePixelsPerUnit = 100f;

            GraphicRaycaster graphicRaycaster = GetComponent<GraphicRaycaster>();
            if (graphicRaycaster == null)
            {
                graphicRaycaster = gameObject.AddComponent<GraphicRaycaster>();
            }

            graphicRaycaster.enabled = false;

            GameObject rootObject = new GameObject("Root");
            rootObject.transform.SetParent(transform, false);
            m_root = rootObject.AddComponent<RectTransform>();
            m_root.sizeDelta = new Vector2(m_barWidth, m_barHeight);
            m_root.anchorMin = new Vector2(0.5f, 0.5f);
            m_root.anchorMax = new Vector2(0.5f, 0.5f);
            m_root.pivot = new Vector2(0.5f, 0.5f);

            m_backgroundImage = CreateImage("Background", m_root, m_backgroundColor);
            ApplyRootChildRect(m_backgroundImage.rectTransform);

            m_minorTicksRoot = CreateRect("MinorTicksRoot", m_root);
            ApplyRootChildRect(m_minorTicksRoot);

            m_majorTicksRoot = CreateRect("MajorTicksRoot", m_root);
            ApplyRootChildRect(m_majorTicksRoot);

            m_fillImage = CreateImage("Fill", m_root, m_fillColor);
            m_fillRect = m_fillImage.rectTransform;
            m_fillRect.anchorMin = new Vector2(0f, 0.5f);
            m_fillRect.anchorMax = new Vector2(0f, 0.5f);
            m_fillRect.pivot = new Vector2(0f, 0.5f);
            m_fillRect.anchoredPosition = new Vector2(k_framePadding, 0f);
            m_fillRect.sizeDelta = new Vector2(Mathf.Max(0f, m_barWidth - (k_framePadding * 2f)), Mathf.Max(0f, m_barHeight - (k_framePadding * 2f)));

            m_frameImage = CreateImage("Frame", m_root, new Color(1f, 1f, 1f, 0f));
            ApplyRootChildRect(m_frameImage.rectTransform);
            Outline outline = EnsureOutline(m_frameImage.gameObject);
            outline.effectColor = m_frameColor;
        }

        private void ConfigureTicks(RectTransform tickRoot, List<Image> tickImages, float step, float tickWidth, float tickHeight, Color tickColor, float maxHealth, bool isMinor)
        {
            int activeCount = 0;
            float contentWidth = Mathf.Max(0f, m_barWidth - (k_framePadding * 2f));
            float clampedMaxHealth = Mathf.Max(0f, maxHealth);
            if (step <= 0f || clampedMaxHealth <= 0.0001f)
            {
                SetTickImageCountVisible(tickImages, 0);
                return;
            }

            int tickCount = Mathf.FloorToInt((clampedMaxHealth - 0.0001f) / step);
            for (int i = 1; i <= tickCount; i++)
            {
                float value = step * i;
                if (isMinor
                    && m_majorTickValueStep > 0f
                    && Mathf.Abs(value - (m_majorTickValueStep * Mathf.Round(value / m_majorTickValueStep))) <= 0.001f)
                {
                    continue;
                }

                Image tickImage = GetOrCreateTickImage(tickRoot, tickImages, activeCount, isMinor ? "MinorTick" : "MajorTick");
                RectTransform tickRect = tickImage.rectTransform;
                float normalized = value / clampedMaxHealth;
                tickRect.anchorMin = new Vector2(0f, 0.5f);
                tickRect.anchorMax = new Vector2(0f, 0.5f);
                tickRect.pivot = new Vector2(0.5f, 0.5f);
                tickRect.anchoredPosition = new Vector2(k_framePadding + (contentWidth * normalized), 0f);
                tickRect.sizeDelta = new Vector2(tickWidth, Mathf.Max(1f, tickHeight - (m_tickInset * 2f)));
                tickImage.color = tickColor;
                tickImage.gameObject.SetActive(true);
                activeCount++;
            }

            SetTickImageCountVisible(tickImages, activeCount);
        }

        private static RectTransform CreateRect(string objectName, RectTransform parent)
        {
            GameObject childObject = new GameObject(objectName);
            childObject.transform.SetParent(parent, false);
            RectTransform rectTransform = childObject.AddComponent<RectTransform>();
            rectTransform.localScale = Vector3.one;
            return rectTransform;
        }

        private static Image CreateImage(string objectName, RectTransform parent, Color color)
        {
            GameObject imageObject = new GameObject(objectName);
            imageObject.transform.SetParent(parent, false);

            RectTransform rectTransform = imageObject.AddComponent<RectTransform>();
            rectTransform.localScale = Vector3.one;

            Image image = imageObject.AddComponent<Image>();
            image.sprite = GetWhiteSprite();
            image.type = Image.Type.Simple;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void ApplyRootChildRect(RectTransform rectTransform)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            rectTransform.localScale = Vector3.one;
        }

        private static Outline EnsureOutline(GameObject target)
        {
            Outline outline = target.GetComponent<Outline>();
            if (outline == null)
            {
                outline = target.AddComponent<Outline>();
            }

            outline.effectDistance = new Vector2(1f, -1f);
            return outline;
        }

        private static void SetTickImageCountVisible(List<Image> tickImages, int visibleCount)
        {
            for (int i = visibleCount; i < tickImages.Count; i++)
            {
                if (tickImages[i] != null)
                {
                    tickImages[i].gameObject.SetActive(false);
                }
            }
        }

        private static Image GetOrCreateTickImage(RectTransform parent, List<Image> tickImages, int index, string baseName)
        {
            if (index < tickImages.Count && tickImages[index] != null)
            {
                return tickImages[index];
            }

            Image image = CreateImage(baseName + index, parent, Color.white);
            if (index < tickImages.Count)
            {
                tickImages[index] = image;
            }
            else
            {
                tickImages.Add(image);
            }

            return image;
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