using System.Collections.Generic;
using UnityEngine;

namespace KuroAka
{
    public sealed class AirPathfinder : MonoBehaviour
    {
        [SerializeField] private AirPathBakeData m_bakeData;
        [SerializeField] private bool m_allowStraightFallback = true;
        [SerializeField] private bool m_shortcutPath = true;
        [SerializeField] private bool m_buildRenderCurve = true;
        [SerializeField] private int m_curveSamplesPerSegment = 4;

        private readonly List<Vector3> m_rawPath = new();
        private readonly List<Vector3> m_shortcutPathBuffer = new();

        private int[] m_cameFrom;
        private float[] m_gScore;
        private float[] m_fScore;
        private bool[] m_closed;
        private readonly List<int> m_open = new();
        private readonly List<int> m_nodePath = new();

        public AirPathBakeData BakeData => m_bakeData;

        public void SetBakeData(AirPathBakeData bakeData)
        {
            m_bakeData = bakeData;
        }

        public bool TryFindPath(Vector3 start, Vector3 end, List<Vector3> result)
        {
            result.Clear();
            if (AirPathSmoother.HasClearSegment(start, end, GetThreadRadius(), GetObstacleMask()))
            {
                result.Add(start);
                result.Add(end);
                return true;
            }

            if (m_bakeData == null || m_bakeData.NodeCount <= 0)
            {
                return TryBuildFallback(start, end, result);
            }

            int startNode = FindNearestNode(start);
            int endNode = FindNearestNode(end);
            if (startNode < 0 || endNode < 0)
            {
                return TryBuildFallback(start, end, result);
            }

            bool found = FindNodePath(startNode, endNode);
            if (!found)
            {
                return TryBuildFallback(start, end, result);
            }

            BuildRawPath(start, end);

            IReadOnlyList<Vector3> pathForRendering = m_rawPath;
            if (m_shortcutPath)
            {
                AirPathSmoother.Shortcut(m_rawPath, GetThreadRadius(), GetObstacleMask(), m_shortcutPathBuffer);
                pathForRendering = m_shortcutPathBuffer;
            }

            if (m_buildRenderCurve)
            {
                AirPathSmoother.BuildCatmullRom(
                    pathForRendering,
                    Mathf.Max(1, m_curveSamplesPerSegment),
                    GetThreadRadius(),
                    GetObstacleMask(),
                    result);
            }
            else
            {
                Copy(pathForRendering, result);
            }

            return true;
        }

        private bool TryBuildFallback(Vector3 start, Vector3 end, List<Vector3> result)
        {
            if (!m_allowStraightFallback)
            {
                return false;
            }

            result.Add(start);
            result.Add(end);
            return true;
        }

        private int FindNearestNode(Vector3 point)
        {
            int bestIndex = -1;
            float bestSqrDistance = float.PositiveInfinity;
            for (int i = 0; i < m_bakeData.NodeCount; i++)
            {
                float sqrDistance = (m_bakeData.GetNodePosition(i) - point).sqrMagnitude;
                if (sqrDistance < bestSqrDistance)
                {
                    bestSqrDistance = sqrDistance;
                    bestIndex = i;
                }
            }

            return bestIndex;
        }

        private bool FindNodePath(int startNode, int endNode)
        {
            EnsureSearchBuffers();
            ResetSearchBuffers();

            m_gScore[startNode] = 0f;
            m_fScore[startNode] = Heuristic(startNode, endNode);
            m_open.Add(startNode);

            while (m_open.Count > 0)
            {
                int current = PopBestOpenNode();
                if (current == endNode)
                {
                    ReconstructNodePath(current);
                    return true;
                }

                m_closed[current] = true;
                int[] neighbors = m_bakeData.GetNeighbors(current);
                if (neighbors == null)
                {
                    continue;
                }

                for (int i = 0; i < neighbors.Length; i++)
                {
                    int neighbor = neighbors[i];
                    if (neighbor < 0 || neighbor >= m_bakeData.NodeCount || m_closed[neighbor])
                    {
                        continue;
                    }

                    float tentative = m_gScore[current] + Distance(current, neighbor);
                    if (!m_open.Contains(neighbor))
                    {
                        m_open.Add(neighbor);
                    }
                    else if (tentative >= m_gScore[neighbor])
                    {
                        continue;
                    }

                    m_cameFrom[neighbor] = current;
                    m_gScore[neighbor] = tentative;
                    m_fScore[neighbor] = tentative + Heuristic(neighbor, endNode);
                }
            }

            return false;
        }

        private void EnsureSearchBuffers()
        {
            int count = m_bakeData.NodeCount;
            if (m_cameFrom != null && m_cameFrom.Length == count)
            {
                return;
            }

            m_cameFrom = new int[count];
            m_gScore = new float[count];
            m_fScore = new float[count];
            m_closed = new bool[count];
        }

        private void ResetSearchBuffers()
        {
            m_open.Clear();
            m_nodePath.Clear();

            for (int i = 0; i < m_cameFrom.Length; i++)
            {
                m_cameFrom[i] = -1;
                m_gScore[i] = float.PositiveInfinity;
                m_fScore[i] = float.PositiveInfinity;
                m_closed[i] = false;
            }
        }

        private int PopBestOpenNode()
        {
            int bestListIndex = 0;
            int bestNode = m_open[0];
            float bestScore = m_fScore[bestNode];

            for (int i = 1; i < m_open.Count; i++)
            {
                int node = m_open[i];
                float score = m_fScore[node];
                if (score < bestScore)
                {
                    bestScore = score;
                    bestNode = node;
                    bestListIndex = i;
                }
            }

            m_open.RemoveAt(bestListIndex);
            return bestNode;
        }

        private void ReconstructNodePath(int endNode)
        {
            m_nodePath.Clear();
            int current = endNode;
            while (current >= 0)
            {
                m_nodePath.Add(current);
                current = m_cameFrom[current];
            }

            m_nodePath.Reverse();
        }

        private void BuildRawPath(Vector3 start, Vector3 end)
        {
            m_rawPath.Clear();
            m_rawPath.Add(start);

            for (int i = 0; i < m_nodePath.Count; i++)
            {
                Vector3 position = m_bakeData.GetNodePosition(m_nodePath[i]);
                if ((position - m_rawPath[m_rawPath.Count - 1]).sqrMagnitude > 0.0001f)
                {
                    m_rawPath.Add(position);
                }
            }

            if ((end - m_rawPath[m_rawPath.Count - 1]).sqrMagnitude > 0.0001f)
            {
                m_rawPath.Add(end);
            }
        }

        private float Heuristic(int from, int to)
        {
            return Distance(from, to);
        }

        private float Distance(int from, int to)
        {
            return Vector3.Distance(m_bakeData.GetNodePosition(from), m_bakeData.GetNodePosition(to));
        }

        private float GetThreadRadius()
        {
            return m_bakeData != null ? m_bakeData.ThreadRadius : 0f;
        }

        private LayerMask GetObstacleMask()
        {
            return m_bakeData != null ? m_bakeData.ObstacleMask : ~0;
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
