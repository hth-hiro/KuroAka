using UnityEngine;

namespace KuroAka
{
    public sealed class AirPathGraph
    {
        private readonly AirPathBakeData m_data;

        public AirPathGraph(AirPathBakeData data)
        {
            m_data = data;
        }

        public bool IsValid => m_data != null && m_data.NodeCount > 0;
        public int NodeCount => m_data != null ? m_data.NodeCount : 0;
        public float ThreadRadius => m_data != null ? m_data.ThreadRadius : 0f;
        public LayerMask ObstacleMask => m_data != null ? m_data.ObstacleMask : ~0;

        public Vector3 GetPosition(int index)
        {
            return m_data.GetNodePosition(index);
        }

        public int[] GetNeighbors(int index)
        {
            return m_data.GetNeighbors(index);
        }

        public int FindNearestNode(Vector3 point)
        {
            if (!IsValid)
            {
                return -1;
            }

            int bestIndex = -1;
            float bestSqrDistance = float.PositiveInfinity;
            for (int i = 0; i < m_data.NodeCount; i++)
            {
                float sqrDistance = (m_data.GetNodePosition(i) - point).sqrMagnitude;
                if (sqrDistance < bestSqrDistance)
                {
                    bestSqrDistance = sqrDistance;
                    bestIndex = i;
                }
            }

            return bestIndex;
        }
    }
}
