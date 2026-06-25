using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KuroAka
{
    public class ExecutionLockDiamondUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerController m_playerController;
        [SerializeField] private FPSPlayerMovement m_playerMovement;
        [SerializeField] private Camera m_aimCamera;
        [SerializeField] private RectTransform m_diamondRect;
        [SerializeField] private Image m_diamondImage;

        [Header("Visual")]
        [SerializeField] private float m_fixedBoxSize = 96f;
        [SerializeField] private Color m_lockedColor = new Color(1f, 0.2f, 0.2f, 1f);
        [SerializeField] private bool m_hiddenWhenOffscreen = true;
        [SerializeField] private float m_maxDisplayDistance = 10f;
        [SerializeField] private float m_minDisplayScale = 0.6f;
        [SerializeField] private float m_maxDisplayScale = 1f;
        [SerializeField] private AnimationCurve m_distanceScaleCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

        private RectTransform m_canvasRect;
        private Canvas m_canvas;
        private bool m_isResolved;
        private readonly Dictionary<Transform, Transform> m_anchorByTarget = new();

        private void Awake()
        {
            if (m_diamondRect == null)
            {
                m_diamondRect = GetComponent<RectTransform>();
            }

            if (m_diamondImage == null)
            {
                m_diamondImage = GetComponent<Image>();
            }

            ResolveCanvasReferences();
            SetVisible(false);
        }

        private void LateUpdate()
        {
            if (!TryResolveRuntimeReferences())
            {
                SetVisible(false);
                return;
            }

            Ray centerRay = m_aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            bool hasTarget = ExecutionTargetResolver.TryGetBestTarget(
                centerRay,
                m_playerMovement.ExecutionConfig,
                ExecutionLockMode.UI,
                out Damageable target,
                out Collider hitCollider);

            if (!hasTarget)
            {
                SetVisible(false);
                return;
            }

            Vector3 worldAnchor = ResolveWorldAnchor(target, hitCollider);
            float distanceToTarget = Vector3.Distance(m_aimCamera.transform.position, worldAnchor);
            if (distanceToTarget > Mathf.Max(0.01f, m_maxDisplayDistance))
            {
                SetVisible(false);
                return;
            }

            if (!TryConvertToCanvasPoint(worldAnchor, out Vector2 localPoint))
            {
                SetVisible(false);
                return;
            }

            ApplyDiamondVisual(localPoint, distanceToTarget);
        }

        private bool TryResolveRuntimeReferences()
        {
            if (m_playerController == null)
            {
                m_playerController = PlayerController.Instance;
                if (m_playerController == null)
                {
                    return false;
                }
            }

            if (m_playerMovement == null)
            {
                m_playerMovement = m_playerController.GetComponent<FPSPlayerMovement>();
                if (m_playerMovement == null)
                {
                    return false;
                }
            }

            if (m_aimCamera == null)
            {
                m_aimCamera = Camera.main;
                if (m_aimCamera == null)
                {
                    return false;
                }
            }

            if (!m_isResolved)
            {
                ResolveCanvasReferences();
            }

            return m_diamondRect != null && m_canvasRect != null;
        }

        private void ResolveCanvasReferences()
        {
            m_canvas = GetComponentInParent<Canvas>();
            m_canvasRect = m_canvas != null ? m_canvas.transform as RectTransform : null;
            m_isResolved = m_canvasRect != null;
        }

        private bool TryConvertToCanvasPoint(Vector3 worldPosition, out Vector2 localPoint)
        {
            localPoint = Vector2.zero;

            Vector3 viewport = m_aimCamera.WorldToViewportPoint(worldPosition);
            if (viewport.z <= 0f)
            {
                return false;
            }

            if (m_hiddenWhenOffscreen
                && (viewport.x < 0f || viewport.x > 1f || viewport.y < 0f || viewport.y > 1f))
            {
                return false;
            }

            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(m_aimCamera, worldPosition);
            Camera uiCamera = m_canvas != null && m_canvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null
                : m_canvas.worldCamera;

            return RectTransformUtility.ScreenPointToLocalPointInRectangle(
                m_canvasRect,
                screenPoint,
                uiCamera,
                out localPoint);
        }

        private Vector3 ResolveWorldAnchor(Damageable damageable, Collider hitCollider)
        {
            Transform targetRoot = damageable.transform;
            if (m_anchorByTarget.TryGetValue(targetRoot, out Transform cachedAnchor)
                && cachedAnchor != null)
            {
                return cachedAnchor.position;
            }

            ExecutionUiAnchor marker = targetRoot.GetComponentInChildren<ExecutionUiAnchor>(true);
            if (marker != null)
            {
                m_anchorByTarget[targetRoot] = marker.transform;
                return marker.transform.position;
            }

            if (hitCollider != null)
            {
                return hitCollider.bounds.center;
            }

            return targetRoot.position
                + targetRoot.TransformVector(m_playerMovement.ExecutionConfig.AimLockAnchorOffset);
        }

        private void ApplyDiamondVisual(Vector2 localPoint, float distanceToTarget)
        {
            float maxDistance = Mathf.Max(0.01f, m_maxDisplayDistance);
            float distanceRatio = Mathf.Clamp01(distanceToTarget / maxDistance);
            float curveRatio = Mathf.Clamp01(m_distanceScaleCurve.Evaluate(distanceRatio));
            float displayScale = Mathf.Lerp(
                Mathf.Max(0.01f, m_minDisplayScale),
                Mathf.Max(0.01f, m_maxDisplayScale),
                curveRatio);
            float size = Mathf.Max(1f, m_fixedBoxSize * displayScale);

            m_diamondRect.anchoredPosition = localPoint;
            m_diamondRect.sizeDelta = new Vector2(size, size);
            m_diamondRect.localRotation = Quaternion.Euler(0f, 0f, 45f);

            if (m_diamondImage != null)
            {
                m_diamondImage.color = m_lockedColor;
            }

            SetVisible(true);
        }

        private void SetVisible(bool isVisible)
        {
            if (m_diamondImage != null)
            {
                m_diamondImage.enabled = isVisible;
            }
        }
    }
}