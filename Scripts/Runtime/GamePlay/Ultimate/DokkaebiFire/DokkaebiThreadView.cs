using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;

namespace KuroAka
{
    // 명줄 뷰: 컨트롤러가 채워준 샘플 월드 좌표와 0~1 buildProgress 만 보관/노출.
    // 선의 곡선 변형/웨이브 같은 C# 로직은 두지 않는다. 실제 비주얼은 VFX Graph 측에서 처리.
    // LineRenderer 미사용. 디버그 표시는 OnDrawGizmos + 토글로만.
    public sealed class DokkaebiThreadView : MonoBehaviour
    {
        [Header("VFX Bridge (optional)")]
        [SerializeField] private VisualEffect m_visualEffect;
        [SerializeField] private string m_vfxPositionsBufferProperty = "_PointBuffer";
        [SerializeField] private string m_vfxPointCountProperty = "_PointCount";
        [SerializeField] private string m_vfxBuildProgressProperty = "_Progress";
        [SerializeField] private int m_vfxBufferCapacity = 64;

        [Header("Debug")]
        [SerializeField] private bool m_drawDebugGizmos = true;
        [SerializeField] private Color m_debugGizmoColor = new Color(1f, 0.55f, 0.1f, 1f);
        [SerializeField] private Color m_debugRevealColor = new Color(1f, 1f, 0.25f, 1f);
        [SerializeField] private float m_debugGizmoPointSize = 0.05f;

        private readonly List<Vector3> m_sampledPoints = new();
        private float m_buildProgress;

        private GraphicsBuffer m_positionsBuffer;
        private Vector3[] m_positionsScratch;
        private int m_positionsBufferId;
        private int m_pointCountId;
        private int m_buildProgressId;
        private bool m_hasPositionsBufferProp;
        private bool m_hasPointCountProp;
        private bool m_hasBuildProgressProp;

        public IReadOnlyList<Vector3> SampledPoints => m_sampledPoints;
        public float BuildProgress => m_buildProgress;

        private void Awake()
        {
            int capacity = Mathf.Max(2, m_vfxBufferCapacity);
            m_vfxBufferCapacity = capacity;
            m_positionsScratch = new Vector3[capacity];
            m_positionsBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, capacity, sizeof(float) * 3);

            CacheVfxPropertyIds();
            BindPositionsBuffer();
        }

        private void OnDestroy()
        {
            if (m_positionsBuffer != null)
            {
                m_positionsBuffer.Release();
                m_positionsBuffer = null;
            }
        }

        public void SetSampledPath(IReadOnlyList<Vector3> sampledWorldPoints)
        {
            m_sampledPoints.Clear();
            if (sampledWorldPoints != null)
            {
                for (int i = 0; i < sampledWorldPoints.Count; i++)
                {
                    m_sampledPoints.Add(sampledWorldPoints[i]);
                }
            }

            WritePositionsToGpu();
            ApplyPointCountToVfx();
        }

        public void SetBuildProgress(float progress)
        {
            m_buildProgress = Mathf.Clamp01(progress);
            ApplyBuildProgressToVfx();
        }

        public void Clear()
        {
            m_sampledPoints.Clear();
            m_buildProgress = 0f;
            WritePositionsToGpu();
            ApplyPointCountToVfx();
            ApplyBuildProgressToVfx();
        }

        private void CacheVfxPropertyIds()
        {
            m_hasPositionsBufferProp = !string.IsNullOrEmpty(m_vfxPositionsBufferProperty);
            m_hasPointCountProp = !string.IsNullOrEmpty(m_vfxPointCountProperty);
            m_hasBuildProgressProp = !string.IsNullOrEmpty(m_vfxBuildProgressProperty);

            m_positionsBufferId = m_hasPositionsBufferProp ? Shader.PropertyToID(m_vfxPositionsBufferProperty) : 0;
            m_pointCountId = m_hasPointCountProp ? Shader.PropertyToID(m_vfxPointCountProperty) : 0;
            m_buildProgressId = m_hasBuildProgressProp ? Shader.PropertyToID(m_vfxBuildProgressProperty) : 0;
        }

        private void BindPositionsBuffer()
        {
            if (m_visualEffect == null || !m_hasPositionsBufferProp || m_positionsBuffer == null)
            {
                return;
            }

            if (m_visualEffect.HasGraphicsBuffer(m_positionsBufferId))
            {
                m_visualEffect.SetGraphicsBuffer(m_positionsBufferId, m_positionsBuffer);
            }
        }

        private void WritePositionsToGpu()
        {
            if (m_positionsBuffer == null || m_positionsScratch == null)
            {
                return;
            }

            int capacity = m_positionsScratch.Length;
            int count = Mathf.Min(m_sampledPoints.Count, capacity);

            for (int i = 0; i < count; i++)
            {
                m_positionsScratch[i] = m_sampledPoints[i];
            }

            Vector3 tail = count > 0 ? m_positionsScratch[count - 1] : Vector3.zero;
            for (int i = count; i < capacity; i++)
            {
                m_positionsScratch[i] = tail;
            }

            m_positionsBuffer.SetData(m_positionsScratch, 0, 0, capacity);
        }

        private void ApplyPointCountToVfx()
        {
            if (m_visualEffect == null || !m_hasPointCountProp)
            {
                return;
            }

            if (m_visualEffect.HasInt(m_pointCountId))
            {
                m_visualEffect.SetInt(m_pointCountId, Mathf.Min(m_sampledPoints.Count, m_vfxBufferCapacity));
            }
        }

        private void ApplyBuildProgressToVfx()
        {
            if (m_visualEffect == null || !m_hasBuildProgressProp)
            {
                return;
            }

            if (m_visualEffect.HasFloat(m_buildProgressId))
            {
                m_visualEffect.SetFloat(m_buildProgressId, m_buildProgress);
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (!m_drawDebugGizmos || m_sampledPoints.Count <= 0)
            {
                return;
            }

            int total = m_sampledPoints.Count;
            float radius = Mathf.Max(0.0001f, m_debugGizmoPointSize);

            Gizmos.color = m_debugGizmoColor;
            for (int i = 0; i < total - 1; i++)
            {
                Gizmos.DrawLine(m_sampledPoints[i], m_sampledPoints[i + 1]);
            }

            for (int i = 0; i < total; i++)
            {
                Gizmos.DrawSphere(m_sampledPoints[i], radius);
            }

            if (m_buildProgress < 1f)
            {
                int reveal = Mathf.Clamp(Mathf.CeilToInt(total * m_buildProgress), 0, total);
                Gizmos.color = m_debugRevealColor;
                float revealRadius = radius * 1.6f;
                for (int i = 0; i < reveal; i++)
                {
                    Gizmos.DrawSphere(m_sampledPoints[i], revealRadius);
                }
            }
        }
#endif
    }
}
