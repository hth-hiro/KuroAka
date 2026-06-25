using UnityEngine;

namespace KuroAka
{
    public sealed class EliteTeleportMarker : MonoBehaviour
    {
        private EliteTeleportAbility m_ownerAbility;
        private int m_hitCount;
        private int m_requiredHits;

        public void Initialize(EliteTeleportAbility ownerAbility, int requiredHits)
        {
            m_ownerAbility = ownerAbility;
            m_requiredHits = Mathf.Max(1, requiredHits);
            m_hitCount = 0;
        }

        public void NotifyMeleeHit(GameObject attacker)
        {
            if (m_ownerAbility == null || attacker == null)
            {
                return;
            }

            if (!attacker.CompareTag("Player"))
            {
                return;
            }

            m_hitCount++;
            if (m_hitCount >= m_requiredHits)
            {
                m_ownerAbility.CancelTeleportFromMarker();
            }
        }
    }
}

