using System;
using UnityEngine;

namespace KuroAka
{
    [CreateAssetMenu(fileName = "AirPathBakeData", menuName = "KuroAka/Dokkaebi Fire/Air Path Bake Data")]
    public sealed class AirPathBakeData : ScriptableObject
    {
        [Serializable]
        public struct Node
        {
            public Vector3 Position;
            public int[] Neighbors;
        }

        [SerializeField] private Bounds m_bounds;
        [SerializeField] private float m_cellSize = 1f;
        [SerializeField] private float m_threadRadius = 0.2f;
        [SerializeField] private LayerMask m_obstacleMask = -1;
        [SerializeField] private AirPathNeighborMode m_neighborMode = AirPathNeighborMode.TwentySixDirections;
        [SerializeField] private Node[] m_nodes = Array.Empty<Node>();

        public Bounds Bounds => m_bounds;
        public float CellSize => m_cellSize;
        public float ThreadRadius => m_threadRadius;
        public LayerMask ObstacleMask => m_obstacleMask;
        public AirPathNeighborMode NeighborMode => m_neighborMode;
        public int NodeCount => m_nodes != null ? m_nodes.Length : 0;

        public Node GetNode(int index)
        {
            return m_nodes[index];
        }

        public Vector3 GetNodePosition(int index)
        {
            return m_nodes[index].Position;
        }

        public int[] GetNeighbors(int index)
        {
            return m_nodes[index].Neighbors;
        }

        public void SetBakeData(
            Bounds bounds,
            float cellSize,
            float threadRadius,
            LayerMask obstacleMask,
            AirPathNeighborMode neighborMode,
            Node[] nodes)
        {
            m_bounds = bounds;
            m_cellSize = Mathf.Max(0.05f, cellSize);
            m_threadRadius = Mathf.Max(0f, threadRadius);
            m_obstacleMask = obstacleMask;
            m_neighborMode = neighborMode;
            m_nodes = nodes ?? Array.Empty<Node>();
        }
    }
}
