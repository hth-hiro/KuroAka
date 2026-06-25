using UnityEngine;

namespace KuroAka
{
    public sealed class AirPathManualNode : MonoBehaviour
    {
        [SerializeField] private bool m_includeInBake = true;
        [SerializeField] private bool m_useVolumeDefaultConnectRadius = true;
        [SerializeField] private float m_connectRadius = 4f;
        [SerializeField] private bool m_bidirectional = true;
        [SerializeField] private bool m_drawGizmo = true;

        public bool IncludeInBake => m_includeInBake;
        public bool Bidirectional => m_bidirectional;
        public Vector3 Position => transform.position;

        public float GetConnectRadius(float volumeDefaultConnectRadius)
        {
            if (m_useVolumeDefaultConnectRadius)
            {
                return Mathf.Max(0f, volumeDefaultConnectRadius);
            }

            return Mathf.Max(0f, m_connectRadius);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (!m_drawGizmo)
            {
                return;
            }

            Color previousColor = Gizmos.color;
            Gizmos.color = new Color(1f, 0.15f, 0.15f, 0.9f);
            Gizmos.DrawSphere(transform.position, 0.12f);

            float radius = m_useVolumeDefaultConnectRadius ? 0f : Mathf.Max(0f, m_connectRadius);
            if (radius > 0f)
            {
                Gizmos.color = new Color(1f, 0.15f, 0.15f, 0.25f);
                Gizmos.DrawWireSphere(transform.position, radius);
            }

            Gizmos.color = previousColor;
        }
#endif
    }
}
