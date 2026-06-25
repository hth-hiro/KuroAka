using UnityEngine;

namespace KuroAka
{
    public sealed class AirPathBakeVolume : MonoBehaviour
    {
        [Header("Bake Volume")]
        [SerializeField] private Vector3 m_center;
        [SerializeField] private Vector3 m_size = new Vector3(50f, 10f, 50f);

        [Header("Bake Settings")]
        [SerializeField] private float m_cellSize = 1f;
        [SerializeField] private float m_threadRadius = 0.2f;
        [SerializeField] private LayerMask m_obstacleMask = -1;
        [SerializeField] private AirPathNeighborMode m_neighborMode = AirPathNeighborMode.TwentySixDirections;
        [SerializeField] private bool m_includeManualNodes = true;
        [SerializeField] private float m_defaultManualConnectRadius = 4f;
        [SerializeField] private AirPathBakeData m_bakeData;

        [Header("Debug")]
        [SerializeField] private bool m_drawVolumeGizmo = true;
        [SerializeField] private bool m_drawBakedBoundsGizmo = true;
        [SerializeField] private bool m_drawNodeGizmos;
        [SerializeField] private bool m_drawConnectionGizmos;
        [SerializeField] private bool m_onlyDrawNodesInsideCurrentVolume = true;
        [SerializeField] private int m_maxDrawNodes = 500;
        [SerializeField] private int m_maxDrawConnections = 1000;

        public Vector3 Center => m_center;
        public Vector3 Size => m_size;
        public float CellSize => Mathf.Max(0.05f, m_cellSize);
        public float ThreadRadius => Mathf.Max(0f, m_threadRadius);
        public LayerMask ObstacleMask => m_obstacleMask;
        public AirPathNeighborMode NeighborMode => m_neighborMode;
        public bool IncludeManualNodes => m_includeManualNodes;
        public float DefaultManualConnectRadius => Mathf.Max(0f, m_defaultManualConnectRadius);
        public AirPathBakeData BakeData => m_bakeData;
        public Bounds WorldBounds => new Bounds(transform.position + m_center, Abs(m_size));

        public void SetBakeData(AirPathBakeData bakeData)
        {
            m_bakeData = bakeData;
        }

        private static Vector3 Abs(Vector3 value)
        {
            return new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Bounds bounds = WorldBounds;
            Color previousColor = Gizmos.color;

            if (m_drawVolumeGizmo)
            {
                Gizmos.color = new Color(1f, 0.1f, 0.1f, 0.35f);
                Gizmos.DrawWireCube(bounds.center, bounds.size);
            }

            if (m_drawBakedBoundsGizmo && m_bakeData != null)
            {
                Gizmos.color = new Color(1f, 0.85f, 0.1f, 0.45f);
                Gizmos.DrawWireCube(m_bakeData.Bounds.center, m_bakeData.Bounds.size);
            }

            if (m_drawNodeGizmos && m_bakeData != null)
            {
                Gizmos.color = new Color(1f, 0.05f, 0.05f, 0.75f);
                int maxDrawCount = Mathf.Max(0, m_maxDrawNodes);
                int drawnCount = 0;
                float radius = Mathf.Max(0.03f, m_bakeData.ThreadRadius * 0.25f);
                for (int i = 0; i < m_bakeData.NodeCount && drawnCount < maxDrawCount; i++)
                {
                    Vector3 position = m_bakeData.GetNodePosition(i);
                    if (m_onlyDrawNodesInsideCurrentVolume && !bounds.Contains(position))
                    {
                        continue;
                    }

                    Gizmos.DrawSphere(position, radius);
                    drawnCount++;
                }
            }

            if (m_drawConnectionGizmos && m_bakeData != null)
            {
                Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.35f);
                int maxDrawCount = Mathf.Max(0, m_maxDrawConnections);
                int drawnCount = 0;
                for (int i = 0; i < m_bakeData.NodeCount && drawnCount < maxDrawCount; i++)
                {
                    Vector3 from = m_bakeData.GetNodePosition(i);
                    if (m_onlyDrawNodesInsideCurrentVolume && !bounds.Contains(from))
                    {
                        continue;
                    }

                    int[] neighbors = m_bakeData.GetNeighbors(i);
                    if (neighbors == null)
                    {
                        continue;
                    }

                    for (int j = 0; j < neighbors.Length && drawnCount < maxDrawCount; j++)
                    {
                        int neighborIndex = neighbors[j];
                        if (neighborIndex <= i || neighborIndex >= m_bakeData.NodeCount)
                        {
                            continue;
                        }

                        Vector3 to = m_bakeData.GetNodePosition(neighborIndex);
                        if (m_onlyDrawNodesInsideCurrentVolume && !bounds.Contains(to))
                        {
                            continue;
                        }

                        Gizmos.DrawLine(from, to);
                        drawnCount++;
                    }
                }
            }

            Gizmos.color = previousColor;
        }
#endif
    }
}
