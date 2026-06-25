using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KuroAka
{
    public sealed class DokkaebiUltimateController : MonoBehaviour, Damageable.IDamageInterceptor
    {
        private sealed class SoulMarkInfo
        {
            public Damageable Damageable;
            public DokkaebiSoulAnchor Anchor;
            public int Order;
        }

        private sealed class ThreadEdge
        {
            public SoulMarkInfo From;
            public SoulMarkInfo To;
            public DokkaebiThreadView View;

            public readonly List<Vector3> RawPath = new();
            public readonly List<Vector3> DisplayPath = new();
            public readonly List<Vector3> MorphSourcePath = new();
            public readonly List<Vector3> MorphTargetPath = new();

            public Vector3 LastFromPos;
            public Vector3 LastToPos;
            public float NextRepathTime;

            public bool IsBuilding;
            public float BuildElapsed;

            public bool IsMorphing;
            public float MorphElapsed;
        }

        [SerializeField] private AirPathfinder m_airPathfinder;
        [SerializeField] private DokkaebiThreadViewPool m_threadViewPool;
        [SerializeField] private float m_endDamage = 300f;
        [SerializeField] private float m_endDamageInterval = 0.2f;
        [SerializeField] private bool m_enableDebugLogs;

        [Header("Thread Path - Sampling")]
        [SerializeField] private int m_pathSampleCount = 32;

        [Header("Thread Path - Repath Policy")]
        [SerializeField] private float m_repathAnchorMoveThreshold = 0.25f;
        [SerializeField] private float m_repathMinInterval = 0.1f;

        [Header("Thread Path - Pick / Blend")]
        [SerializeField] private float m_minSampleDeltaToUpdate = 0.01f;
        [SerializeField] private float m_maxSampleDeltaToAccept = 6f;
        [SerializeField] private float m_morphDuration = 0.25f;
        [SerializeField] private float m_endpointMorphSpeedMultiplier = 3f;

        [Header("Thread Path - Reveal")]
        [SerializeField] private float m_threadBuildDuration = 1.0f;

        private const GameplayTimeDomain k_threadTimeDomain = GameplayTimeDomain.Ultimate;

        private readonly Dictionary<int, SoulMarkInfo> m_markedById = new();
        private readonly List<SoulMarkInfo> m_markedByOrder = new();
        private readonly List<ThreadEdge> m_edges = new();
        private readonly List<SoulMarkInfo> m_currentQueue = new();
        private readonly List<Vector3> m_pathBuffer = new();
        private readonly List<Vector3> m_resampleBuffer = new();

        private Coroutine m_endSequenceCoroutine;
        private bool m_isActive;
        private bool m_isYondooHeld;

        private static DokkaebiUltimateController s_instance;

        public float Duration { get; private set; }
        public float SlowScale { get; private set; }

        private void Awake()
        {
            s_instance = this;
        }

        private void OnDestroy()
        {
            if (s_instance == this)
            {
                s_instance = null;
            }
        }

        internal static void NotifyAnchorRegistered(DokkaebiSoulAnchor anchor)
        {
            if (s_instance == null || !s_instance.m_isActive || anchor == null)
            {
                return;
            }

            anchor.SetCoreDisplay(SoulCoreDisplayMode.Idle);
        }

        public void BeginUltimate(float duration, float slowScale)
        {
            EndUltimate(forceCleanupOnly: true);

            Duration = Mathf.Max(0.1f, duration);
            SlowScale = Mathf.Clamp01(slowScale);
            m_isActive = true;
            m_isYondooHeld = false;

            Damageable.RegisterInterceptor(this);
            Damageable.SetGlobalDamageBlocked(true);
            GameplayTime.SetLayerScale(GameplayTimeDomain.Enemy, SlowScale);
            GameplayTime.SetLayerScale(GameplayTimeDomain.Projectile, SlowScale);
            GameplayTime.SetLayerScale(GameplayTimeDomain.WorldVfx, SlowScale);
            GameplayTime.SetLayerScale(GameplayTimeDomain.UltimateVfx, SlowScale);

            SetAllSoulCoresDisplay(SoulCoreDisplayMode.Idle);
        }

        public void SetYondooHeld(bool isHeld)
        {
            if (!m_isActive)
            {
                return;
            }

            if (m_isYondooHeld && !isHeld)
            {
                m_currentQueue.Clear();
            }

            m_isYondooHeld = isHeld;
        }

        public void EndUltimate(bool forceCleanupOnly = false)
        {
            if (m_endSequenceCoroutine != null)
            {
                StopCoroutine(m_endSequenceCoroutine);
                m_endSequenceCoroutine = null;
            }

            Damageable.UnregisterInterceptor(this);
            Damageable.SetGlobalDamageBlocked(false);
            GameplayTime.SetLayerScale(GameplayTimeDomain.Enemy, 1f);
            GameplayTime.SetLayerScale(GameplayTimeDomain.Projectile, 1f);
            GameplayTime.SetLayerScale(GameplayTimeDomain.WorldVfx, 1f);
            GameplayTime.SetLayerScale(GameplayTimeDomain.UltimateVfx, 1f);

            m_isActive = false;
            m_isYondooHeld = false;
            m_currentQueue.Clear();

            if (!forceCleanupOnly && m_markedByOrder.Count > 0)
            {
                m_endSequenceCoroutine = StartCoroutine(CoApplyEndDamageSequence());
                return;
            }

            ClearMarksAndThreads();
        }

        public bool TryIntercept(Damageable.DamageAttemptInfo info)
        {
            if (!m_isActive || info.Attacker == null || info.Target == null)
            {
                return false;
            }

            if (!info.Attacker.CompareTag("Player"))
            {
                return false;
            }

            Damageable target = info.Target.GetComponent<Damageable>();
            if (target == null || !target.IsAlive || target.gameObject == gameObject || !target.CompareTag("Enemy"))
            {
                return false;
            }

            DokkaebiSoulAnchor anchor = ResolveAnchor(target.transform);
            bool wasAlreadyAttacked = anchor != null && anchor.DisplayMode == SoulCoreDisplayMode.Attacked;

            if (anchor != null)
            {
                anchor.SetCoreDisplay(SoulCoreDisplayMode.Attacked);
            }

            bool wasNewMark = !m_markedById.ContainsKey(target.GetInstanceID());
            SoulMarkInfo mark = GetOrCreateMark(target, anchor);
            if (wasNewMark)
            {
                PlayerPassiveSkillController passiveController = PlayerPassiveSkillController.Instance;
                if (passiveController != null)
                {
                    passiveController.NotifyUltimateTargetMarked(target);
                }
            }

            if (m_isYondooHeld && !wasAlreadyAttacked)
            {
                AppendQueue(mark);
            }

            return true;
        }

        private void Update()
        {
            if (!m_isActive)
            {
                return;
            }

            for (int i = 0; i < m_edges.Count; i++)
            {
                RefreshEdgePath(m_edges[i]);
            }
        }

        private void OnDisable()
        {
            EndUltimate(forceCleanupOnly: true);
        }

        private SoulMarkInfo GetOrCreateMark(Damageable damageable, DokkaebiSoulAnchor anchor)
        {
            int id = damageable.GetInstanceID();
            if (m_markedById.TryGetValue(id, out SoulMarkInfo existing))
            {
                return existing;
            }

            SoulMarkInfo info = new SoulMarkInfo
            {
                Damageable = damageable,
                Anchor = anchor,
                Order = m_markedByOrder.Count,
            };
            m_markedById.Add(id, info);
            m_markedByOrder.Add(info);
            return info;
        }

        private void AppendQueue(SoulMarkInfo newMark)
        {
            if (newMark == null)
            {
                return;
            }

            if (m_currentQueue.Count > 0 && m_currentQueue[m_currentQueue.Count - 1] == newMark)
            {
                return;
            }

            if (m_currentQueue.Count > 0)
            {
                SoulMarkInfo previous = m_currentQueue[m_currentQueue.Count - 1];
                if (previous != null && previous != newMark && !HasEdgeBetween(previous, newMark))
                {
                    ThreadEdge edge = CreateEdge(previous, newMark);
                    if (edge != null)
                    {
                        m_edges.Add(edge);
                    }
                }
            }

            m_currentQueue.Add(newMark);
        }

        private bool HasEdgeBetween(SoulMarkInfo a, SoulMarkInfo b)
        {
            if (a == null || b == null)
            {
                return false;
            }

            for (int i = 0; i < m_edges.Count; i++)
            {
                ThreadEdge edge = m_edges[i];
                if (edge == null)
                {
                    continue;
                }

                if ((edge.From == a && edge.To == b) || (edge.From == b && edge.To == a))
                {
                    return true;
                }
            }

            return false;
        }

        private ThreadEdge CreateEdge(SoulMarkInfo from, SoulMarkInfo to)
        {
            if (m_threadViewPool == null || from == null || to == null)
            {
                return null;
            }

            if (from.Anchor == null || to.Anchor == null)
            {
                return null;
            }

            ThreadEdge edge = new ThreadEdge
            {
                From = from,
                To = to,
            };

            if (!TryBuildRawPathIntoBuffer(from, to, edge.RawPath))
            {
                return null;
            }

            ResamplePathUniform(edge.RawPath, m_pathSampleCount, edge.DisplayPath);

            edge.LastFromPos = from.Anchor.Position;
            edge.LastToPos = to.Anchor.Position;
            edge.NextRepathTime = GameplayTime.GetTime(k_threadTimeDomain) + m_repathMinInterval;

            edge.IsBuilding = m_threadBuildDuration > 0f;
            edge.BuildElapsed = 0f;
            edge.IsMorphing = false;
            edge.MorphElapsed = 0f;

            edge.View = m_threadViewPool.Get();
            edge.View.SetSampledPath(edge.DisplayPath);
            edge.View.SetBuildProgress(edge.IsBuilding ? 0f : 1f);
            return edge;
        }

        private void RefreshEdgePath(ThreadEdge edge)
        {
            if (edge == null || edge.View == null)
            {
                return;
            }

            if (edge.From?.Anchor == null || edge.To?.Anchor == null)
            {
                return;
            }

            float dt = GameplayTime.GetDeltaTime(k_threadTimeDomain);

            if (edge.IsBuilding)
            {
                edge.BuildElapsed += dt;
                float progress = m_threadBuildDuration <= 0f
                    ? 1f
                    : Mathf.Clamp01(edge.BuildElapsed / m_threadBuildDuration);
                edge.View.SetBuildProgress(progress);
                if (progress >= 1f)
                {
                    edge.IsBuilding = false;
                }
            }

            if (edge.IsMorphing)
            {
                edge.MorphElapsed += dt;
                float t = m_morphDuration <= 0f
                    ? 1f
                    : Mathf.Clamp01(edge.MorphElapsed / m_morphDuration);
                BlendPaths(edge.MorphSourcePath, edge.MorphTargetPath, t, edge.DisplayPath);
                if (t >= 1f)
                {
                    edge.IsMorphing = false;
                }
            }

            if (!edge.IsBuilding)
            {
                float now = GameplayTime.GetTime(k_threadTimeDomain);
                if (now >= edge.NextRepathTime)
                {
                    Vector3 fromPosRepath = edge.From.Anchor.Position;
                    Vector3 toPosRepath = edge.To.Anchor.Position;
                    float threshSqr = m_repathAnchorMoveThreshold * m_repathAnchorMoveThreshold;
                    bool moved = (fromPosRepath - edge.LastFromPos).sqrMagnitude >= threshSqr
                        || (toPosRepath - edge.LastToPos).sqrMagnitude >= threshSqr;

                    if (moved)
                    {
                        edge.NextRepathTime = now + m_repathMinInterval;
                        edge.LastFromPos = fromPosRepath;
                        edge.LastToPos = toPosRepath;

                        if (TryBuildRawPathIntoBuffer(edge.From, edge.To, m_pathBuffer))
                        {
                            ResamplePathUniform(m_pathBuffer, m_pathSampleCount, m_resampleBuffer);
                            float delta = ComputeAverageSampleDelta(edge.DisplayPath, m_resampleBuffer);
                            if (delta >= m_minSampleDeltaToUpdate)
                            {
                                if (delta > m_maxSampleDeltaToAccept)
                                {
                                    if (m_enableDebugLogs)
                                    {
                                        Debug.Log($"[DokkaebiUltimate] Reject path candidate (delta={delta:F2})", this);
                                    }
                                }
                                else
                                {
                                    CopyList(m_resampleBuffer, edge.RawPath);
                                    if (m_morphDuration <= 0f)
                                    {
                                        CopyList(m_resampleBuffer, edge.DisplayPath);
                                        edge.IsMorphing = false;
                                    }
                                    else
                                    {
                                        CopyList(edge.DisplayPath, edge.MorphSourcePath);
                                        CopyList(m_resampleBuffer, edge.MorphTargetPath);
                                        edge.MorphElapsed = 0f;
                                        edge.IsMorphing = true;
                                    }
                                }
                            }
                        }
                    }
                }
            }

            int count = edge.DisplayPath.Count;
            if (count > 0)
            {
                edge.DisplayPath[0] = edge.From.Anchor.Position;
                if (count > 1)
                {
                    edge.DisplayPath[count - 1] = edge.To.Anchor.Position;
                }

                edge.View.SetSampledPath(edge.DisplayPath);
            }
        }

        private bool TryBuildRawPathIntoBuffer(SoulMarkInfo from, SoulMarkInfo to, List<Vector3> dst)
        {
            dst.Clear();
            if (from?.Anchor == null || to?.Anchor == null)
            {
                return false;
            }

            Vector3 a = from.Anchor.Position;
            Vector3 b = to.Anchor.Position;
            if (m_airPathfinder != null)
            {
                m_airPathfinder.TryFindPath(a, b, dst);
            }

            if (dst.Count <= 0)
            {
                dst.Add(a);
                dst.Add(b);
            }

            return true;
        }

        private static void ResamplePathUniform(IReadOnlyList<Vector3> src, int sampleCount, List<Vector3> dst)
        {
            dst.Clear();
            if (src == null || src.Count <= 0)
            {
                return;
            }

            int targetCount = Mathf.Max(2, sampleCount);
            if (src.Count == 1)
            {
                for (int i = 0; i < targetCount; i++)
                {
                    dst.Add(src[0]);
                }

                return;
            }

            float total = 0f;
            for (int i = 0; i < src.Count - 1; i++)
            {
                total += Vector3.Distance(src[i], src[i + 1]);
            }

            if (total <= 0.0001f)
            {
                for (int i = 0; i < targetCount; i++)
                {
                    dst.Add(src[0]);
                }

                return;
            }

            float step = total / (targetCount - 1);
            dst.Add(src[0]);

            int seg = 0;
            Vector3 segStart = src[0];
            Vector3 segEnd = src[1];
            float segLen = Vector3.Distance(segStart, segEnd);
            float consumed = 0f;

            for (int i = 1; i < targetCount - 1; i++)
            {
                float target = step * i;
                while (seg < src.Count - 1 && (consumed + segLen) < target)
                {
                    consumed += segLen;
                    seg++;
                    if (seg < src.Count - 1)
                    {
                        segStart = src[seg];
                        segEnd = src[seg + 1];
                        segLen = Vector3.Distance(segStart, segEnd);
                    }
                }

                if (seg >= src.Count - 1)
                {
                    dst.Add(src[src.Count - 1]);
                    continue;
                }

                float local = target - consumed;
                float t = segLen > 0.0001f ? Mathf.Clamp01(local / segLen) : 0f;
                dst.Add(Vector3.Lerp(segStart, segEnd, t));
            }

            dst.Add(src[src.Count - 1]);
        }

        private static float ComputeAverageSampleDelta(IReadOnlyList<Vector3> a, IReadOnlyList<Vector3> b)
        {
            if (a == null || b == null)
            {
                return float.PositiveInfinity;
            }

            int n = Mathf.Min(a.Count, b.Count);
            if (n <= 0)
            {
                return float.PositiveInfinity;
            }

            float sum = 0f;
            for (int i = 0; i < n; i++)
            {
                sum += Vector3.Distance(a[i], b[i]);
            }

            return sum / n;
        }

        private void BlendPaths(IReadOnlyList<Vector3> src, IReadOnlyList<Vector3> dstTarget, float globalT, List<Vector3> result)
        {
            result.Clear();
            if (src == null || dstTarget == null)
            {
                return;
            }

            int n = Mathf.Min(src.Count, dstTarget.Count);
            if (n <= 0)
            {
                return;
            }

            float endpointSpeed = Mathf.Max(1f, m_endpointMorphSpeedMultiplier);
            float halfMax = Mathf.Max(1f, (n - 1) * 0.5f);

            for (int i = 0; i < n; i++)
            {
                float prox01 = Mathf.Min(i, n - 1 - i) / halfMax;
                float speed = Mathf.Lerp(endpointSpeed, 1f, prox01);
                float localT = Mathf.Clamp01(globalT * speed);
                result.Add(Vector3.Lerp(src[i], dstTarget[i], localT));
            }
        }

        private static void CopyList(IReadOnlyList<Vector3> src, List<Vector3> dst)
        {
            dst.Clear();
            if (src == null)
            {
                return;
            }

            for (int i = 0; i < src.Count; i++)
            {
                dst.Add(src[i]);
            }
        }

        private IEnumerator CoApplyEndDamageSequence()
        {
            float wait = Mathf.Max(0f, m_endDamageInterval);
            for (int i = 0; i < m_markedByOrder.Count; i++)
            {
                SoulMarkInfo mark = m_markedByOrder[i];
                if (mark?.Damageable != null && mark.Damageable.IsAlive)
                {
                    mark.Damageable.TryApplyDamage(m_endDamage, null);
                }

                if (wait > 0f && i < m_markedByOrder.Count - 1)
                {
                    yield return new WaitForSeconds(wait);
                }
            }

            m_endSequenceCoroutine = null;
            ClearMarksAndThreads();
        }

        private void ClearMarksAndThreads()
        {
            for (int i = 0; i < m_edges.Count; i++)
            {
                ThreadEdge edge = m_edges[i];
                if (edge?.View != null && m_threadViewPool != null)
                {
                    m_threadViewPool.Release(edge.View);
                }
            }

            m_edges.Clear();
            SetAllSoulCoresDisplay(SoulCoreDisplayMode.Off);
            m_markedById.Clear();
            m_markedByOrder.Clear();
            m_currentQueue.Clear();
        }

        private static void SetAllSoulCoresDisplay(SoulCoreDisplayMode mode)
        {
            DokkaebiSoulAnchorRegistry.ForEach(anchor =>
            {
                anchor.SetCoreDisplay(mode);
            });
        }

        private static DokkaebiSoulAnchor ResolveAnchor(Transform root)
        {
            DokkaebiSoulAnchor anchor = root.GetComponentInChildren<DokkaebiSoulAnchor>(true);
            if (anchor != null)
            {
                return anchor;
            }

            GameObject fallback = new GameObject("DokkaebiSoulAnchor_Auto");
            fallback.transform.SetParent(root, false);
            fallback.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            return fallback.AddComponent<DokkaebiSoulAnchor>();
        }
    }
}
