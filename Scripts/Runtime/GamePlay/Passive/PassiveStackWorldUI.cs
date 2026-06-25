using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace KuroAka
{
    public sealed class PassiveStackWorldUI : MonoBehaviour
    {
        private const int k_segmentCount = 6;
        private const float k_canvasSize = 120f;
        private const float k_segmentLength = 52f;
        private const float k_segmentThickness = 6f;
        private const float k_emblemSize = 18f;
        private static readonly Color s_inactiveSegmentColor = new Color(1f, 1f, 1f, 0.25f);
        private static readonly Color s_activeSegmentColor = new Color(0.9f, 0.1f, 0.1f, 1f);
        private static readonly Color s_inactiveEmblemColor = new Color(1f, 1f, 1f, 0.25f);
        private static readonly Color s_activeEmblemColor = new Color(0.95f, 0.45f, 0.1f, 1f);

        [SerializeField] private Image[] m_segments = new Image[k_segmentCount];
        [SerializeField] private Image m_emblem;
        [SerializeField] private RectTransform m_root;
        [SerializeField] private float m_worldScale = 0.02f;
        [SerializeField] private float m_burstScaleMultiplier = 1.35f;
        [SerializeField] private float m_burstDurationSeconds = 0.2f;

        private Canvas m_canvas;
        private Coroutine m_burstCoroutine;
        private Vector3 m_defaultLocalScale = Vector3.one;
        private bool m_isHierarchyBuilt;

        private void Awake()
        {
            EnsureHierarchyBuilt();
        }

        public static PassiveStackWorldUI CreateUnderAnchor(Transform anchor, Vector3 localOffset, float worldScale)
        {
            GameObject rootObject = new GameObject("PassiveStackUI");
            rootObject.transform.SetParent(anchor, false);
            rootObject.transform.localPosition = localOffset;
            rootObject.transform.localRotation = Quaternion.identity;

            PassiveStackWorldUI ui = rootObject.AddComponent<PassiveStackWorldUI>();
            ui.m_worldScale = Mathf.Max(0.001f, worldScale);
            rootObject.transform.localScale = Vector3.one * ui.m_worldScale;
            ui.EnsureHierarchyBuilt();
            ui.CacheBurstDefaultScale();
            ui.SetStackCount(0);
            return ui;
        }

        public void EnsureHierarchyBuilt()
        {
            if (m_isHierarchyBuilt)
            {
                return;
            }

            if (HasValidSegmentReferences())
            {
                CacheCanvas();
                CacheBurstDefaultScale();
                m_isHierarchyBuilt = true;
                return;
            }

            BuildPlaceholderHierarchy();
            m_isHierarchyBuilt = true;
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

        public void SetStackCount(int stackCount)
        {
            EnsureHierarchyBuilt();

            int clamped = Mathf.Clamp(stackCount, 0, k_segmentCount);
            bool isVisible = clamped > 0;
            gameObject.SetActive(isVisible);
            if (!isVisible)
            {
                return;
            }

            ResetBurstTargetScale();

            bool isMax = clamped >= k_segmentCount;
            for (int i = 0; i < m_segments.Length; i++)
            {
                Image segment = m_segments[i];
                if (segment == null)
                {
                    continue;
                }

                bool isActive = i < clamped;
                segment.color = isActive ? s_activeSegmentColor : s_inactiveSegmentColor;
            }

            if (m_emblem != null)
            {
                m_emblem.color = isMax ? s_activeEmblemColor : s_inactiveEmblemColor;
            }
        }

        public void PlayBurstAndHide()
        {
            if (m_burstCoroutine != null)
            {
                StopCoroutine(m_burstCoroutine);
            }

            m_burstCoroutine = StartCoroutine(CoBurstAndHide());
        }

        private IEnumerator CoBurstAndHide()
        {
            EnsureHierarchyBuilt();
            Transform burstTarget = m_root != null ? m_root : transform;
            Vector3 startScale = m_defaultLocalScale;
            Vector3 peakScale = startScale * m_burstScaleMultiplier;
            float halfDuration = Mathf.Max(0.01f, m_burstDurationSeconds) * 0.5f;

            float elapsed = 0f;
            while (elapsed < halfDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / halfDuration);
                burstTarget.localScale = Vector3.Lerp(startScale, peakScale, t);
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < halfDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / halfDuration);
                burstTarget.localScale = Vector3.Lerp(peakScale, startScale, t);
                yield return null;
            }

            burstTarget.localScale = startScale;
            SetStackCount(0);
            m_burstCoroutine = null;
        }

        private bool HasValidSegmentReferences()
        {
            if (m_segments == null || m_segments.Length < k_segmentCount)
            {
                return false;
            }

            for (int i = 0; i < k_segmentCount; i++)
            {
                if (m_segments[i] == null)
                {
                    return false;
                }
            }

            return true;
        }

        private void CacheCanvas()
        {
            m_canvas = GetComponent<Canvas>();
        }

        private void BuildPlaceholderHierarchy()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child != null)
                {
                    Destroy(child.gameObject);
                }
            }

            RectTransform canvasRect = GetComponent<RectTransform>();
            if (canvasRect == null)
            {
                canvasRect = gameObject.AddComponent<RectTransform>();
            }

            canvasRect.sizeDelta = new Vector2(k_canvasSize, k_canvasSize);

            m_canvas = GetComponent<Canvas>();
            if (m_canvas == null)
            {
                m_canvas = gameObject.AddComponent<Canvas>();
            }

            m_canvas.renderMode = RenderMode.WorldSpace;
            m_canvas.overrideSorting = true;
            m_canvas.sortingOrder = 200;

            CanvasScaler scaler = GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                scaler = gameObject.AddComponent<CanvasScaler>();
            }

            scaler.dynamicPixelsPerUnit = 100f;
            scaler.referencePixelsPerUnit = 100f;

            GameObject rootObject = new GameObject("Root");
            rootObject.transform.SetParent(transform, false);
            m_root = rootObject.AddComponent<RectTransform>();
            m_root.sizeDelta = new Vector2(k_canvasSize, k_canvasSize);

            m_emblem = CreateRadialImage(m_root, "Emblem", k_emblemSize, 0f);
            m_segments = new Image[k_segmentCount];
            for (int i = 0; i < k_segmentCount; i++)
            {
                float angle = 90f - (60f * i);
                m_segments[i] = CreateRadialImage(m_root, "Segment" + i, k_segmentLength, angle);
            }

            transform.localScale = Vector3.one * Mathf.Max(0.001f, m_worldScale);
            CacheBurstDefaultScale();
        }

        private void CacheBurstDefaultScale()
        {
            Transform burstTarget = m_root != null ? m_root : transform;
            m_defaultLocalScale = burstTarget.localScale;
        }

        private void ResetBurstTargetScale()
        {
            Transform burstTarget = m_root != null ? m_root : transform;
            burstTarget.localScale = m_defaultLocalScale;
        }

        private static Image CreateRadialImage(RectTransform parent, string name, float length, float angleDegrees)
        {
            GameObject segmentObject = new GameObject(name);
            segmentObject.transform.SetParent(parent, false);

            RectTransform rect = segmentObject.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(length, k_segmentThickness);
            rect.anchoredPosition = Vector2.zero;
            rect.localRotation = Quaternion.Euler(0f, 0f, angleDegrees);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);

            Image image = segmentObject.AddComponent<Image>();
            image.sprite = GetWhiteSprite();
            image.raycastTarget = false;
            return image;
        }

        private static Sprite s_whiteSprite;

        private static Sprite GetWhiteSprite()
        {
            if (s_whiteSprite != null)
            {
                return s_whiteSprite;
            }

            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            s_whiteSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 100f);
            return s_whiteSprite;
        }
    }
}
