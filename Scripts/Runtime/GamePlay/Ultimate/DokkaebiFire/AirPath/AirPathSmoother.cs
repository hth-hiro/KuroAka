using System.Collections.Generic;
using UnityEngine;

namespace KuroAka
{
    public static class AirPathSmoother
    {
        public static void Shortcut(
            IReadOnlyList<Vector3> source,
            float radius,
            LayerMask obstacleMask,
            List<Vector3> result)
        {
            result.Clear();
            if (source == null || source.Count == 0)
            {
                return;
            }

            int sourceCount = source.Count;
            result.Add(source[0]);

            int current = 0;
            while (current < sourceCount - 1)
            {
                int best = current + 1;
                for (int candidate = sourceCount - 1; candidate > current + 1; candidate--)
                {
                    if (HasClearSegment(source[current], source[candidate], radius, obstacleMask))
                    {
                        best = candidate;
                        break;
                    }
                }

                result.Add(source[best]);
                current = best;
            }
        }

        public static void BuildCatmullRom(
            IReadOnlyList<Vector3> source,
            int samplesPerSegment,
            float radius,
            LayerMask obstacleMask,
            List<Vector3> result)
        {
            result.Clear();
            if (source == null || source.Count == 0)
            {
                return;
            }

            if (source.Count <= 2 || samplesPerSegment <= 1)
            {
                Copy(source, result);
                return;
            }

            result.Add(source[0]);

            for (int i = 0; i < source.Count - 1; i++)
            {
                Vector3 p0 = source[Mathf.Max(i - 1, 0)];
                Vector3 p1 = source[i];
                Vector3 p2 = source[i + 1];
                Vector3 p3 = source[Mathf.Min(i + 2, source.Count - 1)];

                for (int sample = 1; sample <= samplesPerSegment; sample++)
                {
                    float t = (float)sample / samplesPerSegment;
                    Vector3 point = CatmullRom(p0, p1, p2, p3, t);
                    if (Physics.CheckSphere(point, radius, obstacleMask, QueryTriggerInteraction.Ignore))
                    {
                        Copy(source, result);
                        return;
                    }

                    result.Add(point);
                }
            }
        }

        public static bool HasClearSegment(Vector3 from, Vector3 to, float radius, LayerMask obstacleMask)
        {
            Vector3 delta = to - from;
            float distance = delta.magnitude;
            if (distance <= 0.001f)
            {
                return true;
            }

            return !Physics.SphereCast(
                from,
                Mathf.Max(0f, radius),
                delta / distance,
                out _,
                distance,
                obstacleMask,
                QueryTriggerInteraction.Ignore);
        }

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;

            return 0.5f * (
                (2f * p1)
                + (-p0 + p2) * t
                + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
                + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        private static void Copy(IReadOnlyList<Vector3> source, List<Vector3> result)
        {
            result.Clear();
            for (int i = 0; i < source.Count; i++)
            {
                result.Add(source[i]);
            }
        }
    }
}
