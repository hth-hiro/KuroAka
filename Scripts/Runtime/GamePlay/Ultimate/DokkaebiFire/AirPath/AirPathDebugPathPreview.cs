using System.Collections.Generic;
using UnityEngine;

namespace KuroAka
{
    [ExecuteAlways]
    public sealed class AirPathDebugPathPreview : MonoBehaviour
    {
        [SerializeField] private AirPathfinder m_pathfinder;
        [SerializeField] private Transform[] m_points;
        [SerializeField] private bool m_refreshEveryFrame;
        [SerializeField] private bool m_preserveCorePathOnPointMove = true;
        [SerializeField] private float m_endpointMinMoveDistance = 0.5f;
        [SerializeField] private int m_maxEndpointTrailPoints = 4;
        [SerializeField] private bool m_allowSafeCorePathReplacement;
        [SerializeField] private float m_repathCheckInterval = 0.5f;
        [SerializeField] private int m_pathCompareSampleCount = 16;
        [SerializeField] private float m_maxSampleDelta = 5f;
        [SerializeField] private float m_averageSampleDelta = 2f;
        [SerializeField] private bool m_requireClearMorphSegments = true;
        [SerializeField] private bool m_stopReplacementAfterFirstFailure = true;
        [SerializeField] private bool m_enableEndpointTrailPruning = true;
        [SerializeField] private float m_endpointTrailPruneDistance = 0.75f;
        [SerializeField] [Range(-1f, 1f)] private float m_endpointTrailPruneDirectionDot = 0.25f;
        [SerializeField] private bool m_unlockReplacementWhenTrailCollapsed = true;
        [SerializeField] private float m_replacementUnlockDistance = 1f;
        [SerializeField] private bool m_enableCorePathMorph = true;
        [SerializeField] private float m_corePathMorphDuration = 0.35f;
        [SerializeField] private int m_corePathMorphSampleCount = 32;
        [SerializeField] private bool m_pinCoreMorphEndpoints = true;
        [SerializeField] private bool m_drawRawGizmos = true;
        [SerializeField] private Color m_rawGizmoColor = Color.yellow;
        [SerializeField] private bool m_drawDisplayGizmos = true;
        [SerializeField] private Color m_displayGizmoColor = Color.red;

        private sealed class SegmentState
        {
            public Transform Start;
            public Transform End;
            public readonly List<Vector3> CorePath = new();
            public readonly List<Vector3> DisplayCorePath = new();
            public readonly List<Vector3> MorphFromCorePath = new();
            public readonly List<Vector3> MorphToCorePath = new();
            public readonly List<Vector3> StartTrail = new();
            public readonly List<Vector3> EndTrail = new();
            public Vector3 LastStartPosition;
            public Vector3 LastEndPosition;
            public float NextRepathCheckTime;
            public float CoreMorphStartTime;
            public bool ReplacementFailed;
            public bool IsCoreMorphing;
        }

        private readonly List<Vector3> m_segmentPath = new();
        private readonly List<Vector3> m_combinedPath = new();
        private readonly List<SegmentState> m_segments = new();
        private readonly List<Vector3> m_oldSamples = new();
        private readonly List<Vector3> m_newSamples = new();
        private readonly List<Vector3> m_displayPath = new();

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            RefreshPath();
        }

        private void Update()
        {
            if (m_refreshEveryFrame)
            {
                if (m_preserveCorePathOnPointMove)
                {
                    UpdateTrackedPath();
                }
                else
                {
                    RefreshPath();
                }
            }

            TickCorePathMorph();
        }

        private void OnValidate()
        {
            ResolveReferences();
            RefreshPath();
        }

        public void RefreshPath()
        {
            ResolveReferences();
            m_combinedPath.Clear();
            m_segments.Clear();

            if (m_pathfinder == null || m_points == null || m_points.Length < 2)
            {
                m_displayPath.Clear();
                return;
            }

            for (int i = 0; i < m_points.Length - 1; i++)
            {
                Transform start = m_points[i];
                Transform end = m_points[i + 1];
                if (start == null || end == null)
                {
                    continue;
                }

                m_segmentPath.Clear();
                if (!m_pathfinder.TryFindPath(start.position, end.position, m_segmentPath))
                {
                    continue;
                }

                SegmentState segment = new SegmentState
                {
                    Start = start,
                    End = end,
                    LastStartPosition = start.position,
                    LastEndPosition = end.position,
                    NextRepathCheckTime = GetNow() + Mathf.Max(0f, m_repathCheckInterval),
                };
                StoreSegmentCorePath(m_segmentPath, segment.CorePath);
                CopyPath(segment.CorePath, segment.DisplayCorePath);
                m_segments.Add(segment);
                AppendSegmentRawPath(segment);
            }

            RebuildDisplayPathOnly();
        }

        public void ClearEndpointTrails()
        {
            for (int i = 0; i < m_segments.Count; i++)
            {
                SegmentState segment = m_segments[i];
                segment.StartTrail.Clear();
                segment.EndTrail.Clear();
                CancelCorePathMorph(segment);
                if (segment.Start != null)
                {
                    segment.LastStartPosition = segment.Start.position;
                }

                if (segment.End != null)
                {
                    segment.LastEndPosition = segment.End.position;
                }
            }

            RebuildCombinedPathFromSegments();
        }

        private void UpdateTrackedPath()
        {
            ResolveReferences();
            if (!CanUseExistingSegments())
            {
                RefreshPath();
                return;
            }

            for (int i = 0; i < m_segments.Count; i++)
            {
                SegmentState segment = m_segments[i];
                UpdateEndpointTrail(segment);
                PruneEndpointTrails(segment);
                TryUnlockReplacement(segment);
                TryReplaceCorePath(segment);
            }

            RebuildCombinedPathFromSegments();
        }

        private bool CanUseExistingSegments()
        {
            if (m_points == null || m_points.Length < 2)
            {
                return false;
            }

            if (m_segments.Count != m_points.Length - 1)
            {
                return false;
            }

            for (int i = 0; i < m_segments.Count; i++)
            {
                if (m_segments[i].Start != m_points[i] || m_segments[i].End != m_points[i + 1])
                {
                    return false;
                }
            }

            return true;
        }

        private void UpdateEndpointTrail(SegmentState segment)
        {
            if (segment.Start != null)
            {
                Vector3 currentStart = segment.Start.position;
                if ((currentStart - segment.LastStartPosition).sqrMagnitude >= GetEndpointMinMoveDistanceSqr())
                {
                    segment.StartTrail.Insert(0, segment.LastStartPosition);
                    TrimTrail(segment.StartTrail, removeFromEnd: true);
                    segment.LastStartPosition = currentStart;
                }
            }

            if (segment.End != null)
            {
                Vector3 currentEnd = segment.End.position;
                if ((currentEnd - segment.LastEndPosition).sqrMagnitude >= GetEndpointMinMoveDistanceSqr())
                {
                    segment.EndTrail.Add(segment.LastEndPosition);
                    TrimTrail(segment.EndTrail, removeFromEnd: false);
                    segment.LastEndPosition = currentEnd;
                }
            }
        }

        private void PruneEndpointTrails(SegmentState segment)
        {
            if (!m_enableEndpointTrailPruning)
            {
                return;
            }

            PruneStartTrail(segment);
            PruneEndTrail(segment);
        }

        private void PruneStartTrail(SegmentState segment)
        {
            if (segment.Start == null)
            {
                return;
            }

            Vector3 current = segment.Start.position;
            while (segment.StartTrail.Count > 0)
            {
                Vector3 targetTrailPoint = segment.StartTrail[0];
                if (!ShouldPruneEndpointTrailPoint(current, segment.LastStartPosition, targetTrailPoint))
                {
                    return;
                }

                Vector3 nextPoint = segment.StartTrail.Count > 1
                    ? segment.StartTrail[1]
                    : GetCoreStart(segment);

                if (!HasClearThreadSegment(current, nextPoint))
                {
                    return;
                }

                segment.StartTrail.RemoveAt(0);
                segment.LastStartPosition = current;
            }
        }

        private void PruneEndTrail(SegmentState segment)
        {
            if (segment.End == null)
            {
                return;
            }

            Vector3 current = segment.End.position;
            while (segment.EndTrail.Count > 0)
            {
                int lastIndex = segment.EndTrail.Count - 1;
                Vector3 targetTrailPoint = segment.EndTrail[lastIndex];
                if (!ShouldPruneEndpointTrailPoint(current, segment.LastEndPosition, targetTrailPoint))
                {
                    return;
                }

                Vector3 nextPoint = lastIndex > 0
                    ? segment.EndTrail[lastIndex - 1]
                    : GetCoreEnd(segment);

                if (!HasClearThreadSegment(nextPoint, current))
                {
                    return;
                }

                segment.EndTrail.RemoveAt(lastIndex);
                segment.LastEndPosition = current;
            }
        }

        private bool ShouldPruneEndpointTrailPoint(Vector3 current, Vector3 previous, Vector3 target)
        {
            float pruneDistance = Mathf.Max(0f, m_endpointTrailPruneDistance);
            if ((target - current).sqrMagnitude > pruneDistance * pruneDistance)
            {
                return false;
            }

            Vector3 move = current - previous;
            if (move.sqrMagnitude <= 0.0001f)
            {
                return true;
            }

            Vector3 toTarget = target - current;
            if (toTarget.sqrMagnitude <= 0.0001f)
            {
                return true;
            }

            float dot = Vector3.Dot(move.normalized, toTarget.normalized);
            return dot >= m_endpointTrailPruneDirectionDot;
        }

        private void TryUnlockReplacement(SegmentState segment)
        {
            if (!m_unlockReplacementWhenTrailCollapsed || !segment.ReplacementFailed)
            {
                return;
            }

            bool isStartCollapsed = segment.Start == null
                || (segment.StartTrail.Count == 0
                    && (segment.Start.position - GetCoreStart(segment)).sqrMagnitude <= GetReplacementUnlockDistanceSqr());
            bool isEndCollapsed = segment.End == null
                || (segment.EndTrail.Count == 0
                    && (segment.End.position - GetCoreEnd(segment)).sqrMagnitude <= GetReplacementUnlockDistanceSqr());

            if (isStartCollapsed && isEndCollapsed)
            {
                segment.ReplacementFailed = false;
                segment.NextRepathCheckTime = GetNow() + Mathf.Max(0f, m_repathCheckInterval);
            }
        }

        private bool HasClearThreadSegment(Vector3 from, Vector3 to)
        {
            AirPathBakeData bakeData = m_pathfinder != null ? m_pathfinder.BakeData : null;
            if (bakeData == null)
            {
                return true;
            }

            return AirPathSmoother.HasClearSegment(from, to, bakeData.ThreadRadius, bakeData.ObstacleMask);
        }

        private void TryReplaceCorePath(SegmentState segment)
        {
            if (!m_allowSafeCorePathReplacement || m_pathfinder == null || segment.ReplacementFailed)
            {
                return;
            }

            float now = GetNow();
            if (now < segment.NextRepathCheckTime)
            {
                return;
            }

            segment.NextRepathCheckTime = now + Mathf.Max(0.01f, m_repathCheckInterval);
            if (segment.Start == null || segment.End == null)
            {
                return;
            }

            m_segmentPath.Clear();
            if (!m_pathfinder.TryFindPath(segment.Start.position, segment.End.position, m_segmentPath))
            {
                MarkReplacementFailed(segment);
                return;
            }

            if (!CanReplaceCorePath(segment.CorePath, m_segmentPath))
            {
                MarkReplacementFailed(segment);
                return;
            }

            BeginCorePathMorph(segment, m_segmentPath);
            StoreSegmentCorePath(m_segmentPath, segment.CorePath);
            segment.StartTrail.Clear();
            segment.EndTrail.Clear();
            segment.LastStartPosition = segment.Start.position;
            segment.LastEndPosition = segment.End.position;
            segment.ReplacementFailed = false;
        }

        private void MarkReplacementFailed(SegmentState segment)
        {
            if (m_stopReplacementAfterFirstFailure)
            {
                segment.ReplacementFailed = true;
            }
        }

        private bool CanReplaceCorePath(IReadOnlyList<Vector3> oldPath, IReadOnlyList<Vector3> newPath)
        {
            int sampleCount = Mathf.Max(2, m_pathCompareSampleCount);
            ResamplePath(oldPath, sampleCount, m_oldSamples);
            ResamplePath(newPath, sampleCount, m_newSamples);

            float totalDelta = 0f;
            float maxAllowed = Mathf.Max(0f, m_maxSampleDelta);
            float averageAllowed = Mathf.Max(0f, m_averageSampleDelta);

            for (int i = 0; i < sampleCount; i++)
            {
                float delta = Vector3.Distance(m_oldSamples[i], m_newSamples[i]);
                totalDelta += delta;

                if (delta > maxAllowed)
                {
                    return false;
                }

                if (m_requireClearMorphSegments && IsMorphSegmentBlocked(m_oldSamples[i], m_newSamples[i]))
                {
                    return false;
                }
            }

            float average = totalDelta / sampleCount;
            return average <= averageAllowed;
        }

        private bool IsMorphSegmentBlocked(Vector3 from, Vector3 to)
        {
            AirPathBakeData bakeData = m_pathfinder != null ? m_pathfinder.BakeData : null;
            if (bakeData == null)
            {
                return false;
            }

            return !AirPathSmoother.HasClearSegment(from, to, bakeData.ThreadRadius, bakeData.ObstacleMask);
        }

        private void RebuildCombinedPathFromSegments()
        {
            RebuildCombinedPathOnly();
            RebuildDisplayPathOnly();
        }

        private void RebuildCombinedPathOnly()
        {
            m_combinedPath.Clear();
            for (int i = 0; i < m_segments.Count; i++)
            {
                AppendSegmentRawPath(m_segments[i]);
            }
        }

        private void RebuildDisplayPathOnly()
        {
            m_displayPath.Clear();
            for (int i = 0; i < m_segments.Count; i++)
            {
                AppendSegmentDisplayPath(m_segments[i]);
            }
        }

        private void BeginCorePathMorph(SegmentState segment, IReadOnlyList<Vector3> newCorePath)
        {
            if (!m_enableCorePathMorph)
            {
                CopyPath(newCorePath, segment.DisplayCorePath);
                segment.IsCoreMorphing = false;
                return;
            }

            int sampleCount = Mathf.Max(2, m_corePathMorphSampleCount);
            IReadOnlyList<Vector3> fromPath = segment.DisplayCorePath.Count > 0
                ? segment.DisplayCorePath
                : segment.CorePath;
            ResamplePath(fromPath, sampleCount, segment.MorphFromCorePath);
            ResamplePath(newCorePath, sampleCount, segment.MorphToCorePath);
            segment.IsCoreMorphing = true;
            segment.CoreMorphStartTime = GetNow();
        }

        private void TickCorePathMorph()
        {
            bool hasChanged = false;
            float now = GetNow();
            for (int segmentIndex = 0; segmentIndex < m_segments.Count; segmentIndex++)
            {
                SegmentState segment = m_segments[segmentIndex];
                if (!segment.IsCoreMorphing)
                {
                    continue;
                }

                float duration = Mathf.Max(0.001f, m_corePathMorphDuration);
                float t = Mathf.Clamp01((now - segment.CoreMorphStartTime) / duration);
                int count = Mathf.Min(segment.MorphFromCorePath.Count, segment.MorphToCorePath.Count);
                segment.DisplayCorePath.Clear();
                for (int i = 0; i < count; i++)
                {
                    segment.DisplayCorePath.Add(Vector3.Lerp(segment.MorphFromCorePath[i], segment.MorphToCorePath[i], t));
                }

                PinCoreMorphEndpoints(segment);
                hasChanged = true;
                if (t >= 1f)
                {
                    CancelCorePathMorph(segment);
                }
            }

            if (hasChanged)
            {
                RebuildDisplayPathOnly();
            }
        }

        private static void CancelCorePathMorph(SegmentState segment)
        {
            segment.IsCoreMorphing = false;
            segment.MorphFromCorePath.Clear();
            segment.MorphToCorePath.Clear();
            CopyPath(segment.CorePath, segment.DisplayCorePath);
        }

        private void PinCoreMorphEndpoints(SegmentState segment)
        {
            if (!m_pinCoreMorphEndpoints || segment.DisplayCorePath.Count <= 1 || segment.CorePath.Count <= 1)
            {
                return;
            }

            segment.DisplayCorePath[0] = segment.CorePath[0];
            segment.DisplayCorePath[segment.DisplayCorePath.Count - 1] = segment.CorePath[segment.CorePath.Count - 1];
        }

        private void AppendSegmentRawPath(SegmentState segment)
        {
            AppendSegmentPath(segment, segment.CorePath, m_combinedPath);
        }

        private void AppendSegmentDisplayPath(SegmentState segment)
        {
            IReadOnlyList<Vector3> corePath = segment.DisplayCorePath.Count > 0
                ? segment.DisplayCorePath
                : segment.CorePath;
            AppendSegmentPath(segment, corePath, m_displayPath);
        }

        private static void AppendSegmentPath(SegmentState segment, IReadOnlyList<Vector3> corePath, List<Vector3> target)
        {
            if (segment == null || corePath == null || corePath.Count == 0)
            {
                return;
            }

            if (segment.Start != null)
            {
                AppendPoint(target, segment.Start.position);
            }

            for (int i = 0; i < segment.StartTrail.Count; i++)
            {
                AppendPoint(target, segment.StartTrail[i]);
            }

            for (int i = 0; i < corePath.Count; i++)
            {
                AppendPoint(target, corePath[i]);
            }

            for (int i = 0; i < segment.EndTrail.Count; i++)
            {
                AppendPoint(target, segment.EndTrail[i]);
            }

            if (segment.End != null)
            {
                AppendPoint(target, segment.End.position);
            }
        }

        private static void AppendPoint(List<Vector3> target, Vector3 point)
        {
            if (target.Count > 0
                && (target[target.Count - 1] - point).sqrMagnitude <= 0.0001f)
            {
                return;
            }

            target.Add(point);
        }

        private void TrimTrail(List<Vector3> trail, bool removeFromEnd)
        {
            int maxCount = Mathf.Max(0, m_maxEndpointTrailPoints);
            while (trail.Count > maxCount)
            {
                if (removeFromEnd)
                {
                    trail.RemoveAt(trail.Count - 1);
                }
                else
                {
                    trail.RemoveAt(0);
                }
            }
        }

        private float GetEndpointMinMoveDistanceSqr()
        {
            float distance = Mathf.Max(0f, m_endpointMinMoveDistance);
            return distance * distance;
        }

        private float GetReplacementUnlockDistanceSqr()
        {
            float distance = Mathf.Max(0f, m_replacementUnlockDistance);
            return distance * distance;
        }

        private static Vector3 GetCoreStart(SegmentState segment)
        {
            return segment.CorePath.Count > 0 ? segment.CorePath[0] : Vector3.zero;
        }

        private static Vector3 GetCoreEnd(SegmentState segment)
        {
            return segment.CorePath.Count > 0 ? segment.CorePath[segment.CorePath.Count - 1] : Vector3.zero;
        }

        // CorePath를 모핑 샘플 수와 동일한 균일 간격으로 저장하여
        // raw 경로(m_combinedPath)와 보간 경로(m_displayPath)의 포인트 수를 항상 일치시킨다.
        private void StoreSegmentCorePath(IReadOnlyList<Vector3> source, List<Vector3> target)
        {
            int sampleCount = Mathf.Max(2, m_corePathMorphSampleCount);
            ResamplePath(source, sampleCount, target);
        }

        private static void CopyPath(IReadOnlyList<Vector3> source, List<Vector3> target)
        {
            target.Clear();
            if (source == null)
            {
                return;
            }

            for (int i = 0; i < source.Count; i++)
            {
                target.Add(source[i]);
            }
        }

        private static void ResamplePath(IReadOnlyList<Vector3> source, int sampleCount, List<Vector3> result)
        {
            result.Clear();
            if (source == null || source.Count == 0)
            {
                for (int i = 0; i < sampleCount; i++)
                {
                    result.Add(Vector3.zero);
                }

                return;
            }

            if (source.Count == 1)
            {
                for (int i = 0; i < sampleCount; i++)
                {
                    result.Add(source[0]);
                }

                return;
            }

            float totalLength = CalculateLength(source);
            if (totalLength <= 0.0001f)
            {
                for (int i = 0; i < sampleCount; i++)
                {
                    result.Add(source[0]);
                }

                return;
            }

            int segmentIndex = 0;
            float walkedLength = 0f;
            for (int sampleIndex = 0; sampleIndex < sampleCount; sampleIndex++)
            {
                float t = sampleCount <= 1 ? 0f : (float)sampleIndex / (sampleCount - 1);
                float targetLength = totalLength * t;

                while (segmentIndex < source.Count - 2)
                {
                    float segmentLength = Vector3.Distance(source[segmentIndex], source[segmentIndex + 1]);
                    if (walkedLength + segmentLength >= targetLength)
                    {
                        break;
                    }

                    walkedLength += segmentLength;
                    segmentIndex++;
                }

                Vector3 a = source[segmentIndex];
                Vector3 b = source[Mathf.Min(segmentIndex + 1, source.Count - 1)];
                float currentSegmentLength = Vector3.Distance(a, b);
                float localT = currentSegmentLength <= 0.0001f
                    ? 0f
                    : Mathf.Clamp01((targetLength - walkedLength) / currentSegmentLength);
                result.Add(Vector3.Lerp(a, b, localT));
            }
        }

        private static float CalculateLength(IReadOnlyList<Vector3> source)
        {
            float length = 0f;
            for (int i = 1; i < source.Count; i++)
            {
                length += Vector3.Distance(source[i - 1], source[i]);
            }

            return length;
        }

        private static float GetNow()
        {
            return Application.isPlaying ? Time.time : Time.realtimeSinceStartup;
        }

        private void ResolveReferences()
        {
            if (m_pathfinder == null)
            {
                m_pathfinder = GetComponent<AirPathfinder>();
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (m_combinedPath.Count <= 0)
            {
                return;
            }

            Color previousColor = Gizmos.color;

            if (m_drawRawGizmos)
            {
                DrawPathGizmos(m_combinedPath, m_rawGizmoColor, 0.08f);
            }

            if (m_drawDisplayGizmos)
            {
                DrawPathGizmos(m_displayPath, m_displayGizmoColor, 0.045f);
            }

            Gizmos.color = previousColor;
        }

        private static void DrawPathGizmos(IReadOnlyList<Vector3> path, Color color, float pointRadius)
        {
            if (path == null || path.Count <= 0)
            {
                return;
            }

            Gizmos.color = color;
            for (int i = 0; i < path.Count; i++)
            {
                Gizmos.DrawSphere(path[i], pointRadius);
                if (i > 0)
                {
                    Gizmos.DrawLine(path[i - 1], path[i]);
                }
            }
        }
#endif
    }
}
