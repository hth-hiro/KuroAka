using UnityEngine;

namespace KuroAka
{
    public class ThrownDaggerProjectile : MonoBehaviour
    {
        public enum DaggerState
        {
            Stashed,
            Flying,
            StuckWorld,
            HiddenStopped,
            Recalling,
        }

        [SerializeField] private Rigidbody m_rigidbody;
        [SerializeField] private Collider m_collider;
        [SerializeField] private float m_stickSurfaceOffset = 0.015f;
        [SerializeField] private float m_sweepExtraDistance = 0.02f;
        [SerializeField] private LayerMask m_sweepMask = ~0;

        private Renderer[] m_renderers;

        private FPSPlayerCombat m_ownerCombat;
        private GameObject m_ownerObject;
        private Collider[] m_ownerColliders;

        private float m_damage;
        private float m_headshotDamageMultiplier = 1f;
        private float m_flightSpeed;
        private float m_stopAfterSecondsWhenMiss;
        private float m_spawnTime;
        private bool m_hasAppliedDamage;

        private Transform m_recallTarget;
        private float m_recallMinSpeed;
        private float m_recallMaxSpeed;
        private float m_recallMaxDuration;
        private float m_recallArrivalDistance;
        private float m_recallStartTime;
        private bool m_hasResolvedImpact;
        private Vector3 m_lastPosition;
        private Vector3 m_lastFlightDirection;

        private DaggerState m_state;

        public DaggerState State => m_state;

        public void Initialize(FPSPlayerCombat ownerCombat)
        {
            m_ownerCombat = ownerCombat;
            if (m_renderers == null || m_renderers.Length == 0)
            {
                m_renderers = GetComponentsInChildren<Renderer>(true);
            }

            if (m_rigidbody == null)
            {
                TryGetComponent(out m_rigidbody);
            }

            if (m_collider == null)
            {
                TryGetComponent(out m_collider);
            }
        }

        public void SetStashed(Transform stashParent)
        {
            m_state = DaggerState.Stashed;
            m_ownerObject = null;
            m_ownerColliders = null;
            m_recallTarget = null;
            m_hasAppliedDamage = false;
            m_hasResolvedImpact = false;

            if (stashParent != null)
            {
                transform.SetParent(stashParent, false);
            }

            SetVisible(false);
            SetColliderEnabled(false, asTrigger: true);
            SetPhysicsEnabled(false);
        }

        public void Fire(
            FPSPlayerCombat ownerCombat,
            GameObject ownerObject,
            Collider[] ownerColliders,
            Vector3 spawnPos,
            Vector3 direction,
            float speed,
            float damage,
            float stopAfterSecondsWhenMiss,
            float headshotDamageMultiplier = 1f)
        {
            m_ownerCombat = ownerCombat;
            m_ownerObject = ownerObject;
            m_ownerColliders = ownerColliders;
            m_damage = damage;
            m_headshotDamageMultiplier = Mathf.Max(1f, headshotDamageMultiplier);
            m_stopAfterSecondsWhenMiss = Mathf.Max(0.05f, stopAfterSecondsWhenMiss);
            m_spawnTime = Time.time;
            m_hasAppliedDamage = false;
            m_hasResolvedImpact = false;

            m_state = DaggerState.Flying;

            transform.SetParent(null, true);
            transform.position = spawnPos;
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = transform.forward;
            }

            transform.rotation = Quaternion.LookRotation(direction.normalized);
            m_lastFlightDirection = direction.normalized;
            m_flightSpeed = Mathf.Max(0.001f, speed);

            SetVisible(true);
            SetColliderEnabled(true, asTrigger: true);
            SetPhysicsEnabled(false);

            IgnoreOwnerCollisions(true);
            m_lastPosition = transform.position;
        }

        public void BeginRecall(
            Transform target,
            float minSpeed,
            float maxSpeed,
            float maxDuration,
            float arrivalDistance)
        {
            if (m_state == DaggerState.Stashed)
            {
                return;
            }

            m_state = DaggerState.Recalling;
            m_recallTarget = target;
            m_recallMinSpeed = Mathf.Max(0.001f, minSpeed);
            m_recallMaxSpeed = Mathf.Max(m_recallMinSpeed, maxSpeed);
            m_recallMaxDuration = Mathf.Max(0.05f, maxDuration);
            m_recallArrivalDistance = Mathf.Max(0.001f, arrivalDistance);
            m_recallStartTime = Time.time;
            m_hasResolvedImpact = false;

            transform.SetParent(null, true);

            SetVisible(true);
            SetColliderEnabled(true, asTrigger: true);
            SetPhysicsEnabled(false);

            IgnoreOwnerCollisions(true);
        }

        private void Update()
        {
            if (m_state == DaggerState.Flying)
            {
                float t = Time.time - m_spawnTime;
                if (t >= m_stopAfterSecondsWhenMiss)
                {
                    EnterHiddenStopped();
                }
            }
            else if (m_state == DaggerState.Recalling)
            {
                TickRecall();
            }
        }

        private void FixedUpdate()
        {
            if (m_state == DaggerState.Flying && !m_hasResolvedImpact)
            {
                AdvanceFlying();
            }
            else
            {
                m_lastPosition = transform.position;
            }
        }

        private void AdvanceFlying()
        {
            Vector3 from = transform.position;
            Vector3 dir = m_lastFlightDirection.sqrMagnitude > 0.0001f
                ? m_lastFlightDirection.normalized
                : transform.forward;
            float step = m_flightSpeed * Time.fixedDeltaTime;
            Vector3 candidate = from + dir * step;
            Vector3 delta = candidate - from;
            float distance = delta.magnitude;
            if (distance <= 0.0001f)
            {
                m_lastPosition = from;
                return;
            }

            Vector3 moveDir = delta / distance;
            if (Physics.Raycast(
                    from,
                    moveDir,
                    out RaycastHit hit,
                    distance + Mathf.Max(0f, m_sweepExtraDistance),
                    m_sweepMask,
                    QueryTriggerInteraction.Collide))
            {
                TryResolveImpact(hit.collider, hit.point, moveDir);
            }
            else
            {
                transform.position = candidate;
            }

            m_lastPosition = transform.position;
        }

        private void TickRecall()
        {
            if (m_recallTarget == null)
            {
                return;
            }

            Vector3 targetPos = m_recallTarget.position;
            Vector3 toTarget = targetPos - transform.position;
            float dist = toTarget.magnitude;

            if (dist <= m_recallArrivalDistance)
            {
                EnterStashed();
                return;
            }

            float elapsed = Time.time - m_recallStartTime;
            float remainingTime = Mathf.Max(0.02f, m_recallMaxDuration - elapsed);
            float neededSpeed = dist / remainingTime;
            float speed = Mathf.Clamp(neededSpeed, m_recallMinSpeed, m_recallMaxSpeed);

            float step = speed * Time.deltaTime;
            if (step <= 0f)
            {
                return;
            }

            Vector3 nextPos = Vector3.MoveTowards(transform.position, targetPos, step);
            Vector3 moveDir = nextPos - transform.position;
            if (moveDir.sqrMagnitude > 0.000001f)
            {
                transform.rotation = Quaternion.LookRotation(moveDir.normalized);
            }

            transform.position = nextPos;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null)
            {
                return;
            }

            if (m_state == DaggerState.Flying)
            {
                Vector3 hitPoint = other.ClosestPoint(transform.position);
                Vector3 direction = m_lastFlightDirection;
                if (direction.sqrMagnitude <= 0.000001f)
                {
                    direction = (transform.position - hitPoint);
                }

                if (direction.sqrMagnitude <= 0.000001f)
                {
                    direction = transform.forward;
                }

                TryResolveImpact(other, hitPoint, direction.normalized);
            }
            else if (m_state == DaggerState.Recalling)
            {
                // Reserved for future "recall attack" feature.
            }
        }

        private bool TryResolveImpact(Collider hitCollider, Vector3 hitPoint, Vector3 hitDirection)
        {
            if (m_state != DaggerState.Flying || m_hasResolvedImpact)
            {
                return false;
            }

            if (hitCollider == null)
            {
                return false;
            }

            if (m_ownerObject != null && hitCollider.transform.IsChildOf(m_ownerObject.transform))
            {
                return false;
            }

            m_hasResolvedImpact = true;
            ResolveImpact(hitCollider, hitPoint, hitDirection);
            return true;
        }

        private void ResolveImpact(Collider hitCollider, Vector3 hitPoint, Vector3 hitDirection)
        {
            Damageable damageable = hitCollider.GetComponentInParent<Damageable>();
            if (damageable != null)
            {
                if (!m_hasAppliedDamage)
                {
                    GameObject damageableObject = damageable.gameObject;
                    bool isHead = EnemyHitZone.IsHeadHitOnAncestorChain(hitCollider, damageableObject);
                    float dealt = m_damage;
                    if (isHead)
                    {
                        dealt *= m_headshotDamageMultiplier;
                    }

                    damageable.TryApplyDamage(dealt, m_ownerObject, hitCollider, isHead);
                    m_hasAppliedDamage = true;
                }

                // Enemy hit policy: don't stick; just hide-in-place and remember this transform position.
                transform.position = hitPoint;
                EnterHiddenStopped();
                return;
            }

            // Environment/other: stick.
            EnterStuckWorld(hitPoint, hitDirection);
        }

        private void EnterStuckWorld(Vector3 hitPoint, Vector3 hitDirection)
        {
            m_state = DaggerState.StuckWorld;
            Vector3 safeDirection = hitDirection.sqrMagnitude > 0.000001f ? hitDirection.normalized : transform.forward;
            float offset = Mathf.Max(0f, m_stickSurfaceOffset);
            transform.position = hitPoint - (safeDirection * offset);

            SetVisible(true);
            SetColliderEnabled(false, asTrigger: true);
            SetPhysicsEnabled(false);
        }

        private void EnterHiddenStopped()
        {
            m_state = DaggerState.HiddenStopped;
            transform.SetParent(null, true);
            SetVisible(false);
            SetColliderEnabled(false, asTrigger: true);
            SetPhysicsEnabled(false);
        }

        private void EnterStashed()
        {
            SetStashed(m_ownerCombat != null ? m_ownerCombat.transform : null);
            if (m_ownerCombat != null)
            {
                m_ownerCombat.NotifyReturned(this);
            }
        }

        private void SetVisible(bool isVisible)
        {
            if (m_renderers == null)
            {
                return;
            }

            for (int i = 0; i < m_renderers.Length; i++)
            {
                if (m_renderers[i] != null)
                {
                    m_renderers[i].enabled = isVisible;
                }
            }
        }

        private void SetPhysicsEnabled(bool enabled)
        {
            if (m_rigidbody == null)
            {
                return;
            }

            if (!enabled)
            {
                if (!m_rigidbody.isKinematic)
                {
                    m_rigidbody.linearVelocity = Vector3.zero;
                    m_rigidbody.angularVelocity = Vector3.zero;
                }
            }

            m_rigidbody.isKinematic = !enabled;
        }

        private void SetColliderEnabled(bool enabled, bool asTrigger)
        {
            if (m_collider == null)
            {
                return;
            }

            m_collider.enabled = enabled;
            m_collider.isTrigger = asTrigger;
        }

        private void IgnoreOwnerCollisions(bool ignore)
        {
            if (m_collider == null || m_ownerColliders == null)
            {
                return;
            }

            for (int i = 0; i < m_ownerColliders.Length; i++)
            {
                Collider ownerCol = m_ownerColliders[i];
                if (ownerCol == null)
                {
                    continue;
                }

                Physics.IgnoreCollision(m_collider, ownerCol, ignore);
            }
        }
    }
}

