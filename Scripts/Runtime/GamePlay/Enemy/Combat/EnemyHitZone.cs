using UnityEngine;

namespace KuroAka
{
    public enum EnemyHitZoneType
    {
        Body = 0,
        Head = 1,
    }

    public class EnemyHitZone : MonoBehaviour
    {
        [SerializeField] private EnemyHitZoneType m_zoneType = EnemyHitZoneType.Body;

        public EnemyHitZoneType ZoneType => m_zoneType;

        public static bool IsHeadHitOnAncestorChain(Collider hitCollider, GameObject damageableRoot)
        {
            if (hitCollider == null || damageableRoot == null)
            {
                return false;
            }

            bool sawHead = false;
            Transform t = hitCollider.transform;
            Transform stop = damageableRoot.transform;
            while (t != null)
            {
                EnemyHitZone marker = t.GetComponent<EnemyHitZone>();
                if (marker != null && marker.ZoneType == EnemyHitZoneType.Head)
                {
                    sawHead = true;
                }

                if (t == stop)
                {
                    break;
                }

                t = t.parent;
            }

            return sawHead;
        }
    }
}
