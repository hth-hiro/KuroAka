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

        [SerializeField] private float m_stickSurfaceOffset = 0.015f;
        [SerializeField] private float m_sweepExtraDistance = 0.02f;
        [SerializeField] private float m_sweepRadius = 0.05f;
        [SerializeField] private LayerMask m_sweepMask = ~0;

        private Renderer[] m_renderers;

        private FPSPlayerCombat m_ownerCombat;
        private GameObject m_ownerObject;

        private float m_damage;
        private float m_headshotDamageMultiplier = 1f;
        private float m_flightSpeed;
        private float m_stopAfterSecondsWhenMiss;
        private float m_spawnTime;
        private bool m_hasAppliedDamage;

        private Transform m_recallArrivalPoint;
        private float m_recallDuration;
        private float m_recallArrivalDistance;
        private float m_recallStartTime;
        private bool m_hasResolvedImpact;
        private Vector3 m_lastPosition;
        private Vector3 m_lastFlightDirection;

        private DaggerState m_state;
        private GameplayTimeHandle m_timeHandle;
        private const GameplayTimeDomain k_timeDomain = GameplayTimeDomain.PlayerProjectile;

        public DaggerState State => m_state;

        private void OnEnable()
        {
            m_timeHandle = GameplayTime.Subscribe(k_timeDomain);
        }

        private void OnDisable()
        {
            m_timeHandle?.Dispose();
            m_timeHandle = null;
        }

        public void Initialize(FPSPlayerCombat ownerCombat)
        {
            m_ownerCombat = ownerCombat;
            if (m_renderers == null || m_renderers.Length == 0)
            {
                m_renderers = GetComponentsInChildren<Renderer>(true);
            }
        }

        public void SetStashed(Transform stashParent)
        {
            m_state = DaggerState.Stashed;
            m_ownerObject = null;
            m_recallArrivalPoint = null;
            m_hasAppliedDamage = false;
            m_hasResolvedImpact = false;

            if (stashParent != null)
            {
                transform.SetParent(stashParent, false);
            }

            SetVisible(false);
        }

        public void Fire(
            FPSPlayerCombat ownerCombat,
            GameObject ownerObject,
            Vector3 spawnPos,
            Vector3 direction,
            float speed,
            float damage,
            float stopAfterSecondsWhenMiss,
            float headshotDamageMultiplier = 1f)
        {
            m_ownerCombat = ownerCombat;
            m_ownerObject = ownerObject;
            m_damage = damage;
            m_headshotDamageMultiplier = Mathf.Max(1f, headshotDamageMultiplier);
            m_stopAfterSecondsWhenMiss = Mathf.Max(0.05f, stopAfterSecondsWhenMiss);
            m_spawnTime = GetDomainTime();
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
            m_lastPosition = transform.position;
        }

        public void BeginRecall(
            Transform arrivalPoint,
            float duration,
            float arrivalDistance)
        {
            if (m_state == DaggerState.Stashed)
            {
                return;
            }

            m_state = DaggerState.Recalling;
            m_recallArrivalPoint = arrivalPoint;
            m_recallDuration = Mathf.Max(0.05f, duration);
            m_recallArrivalDistance = Mathf.Max(0.001f, arrivalDistance);
            m_recallStartTime = GetDomainTime();
            m_hasResolvedImpact = false;

            transform.SetParent(null, true);

            SetVisible(true);
        }

        private void Update()
        {
            if (m_state == DaggerState.Flying)
            {
                float t = GetDomainTime() - m_spawnTime;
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
            Vector3 from = m_lastPosition;
            Vector3 dir = m_lastFlightDirection.sqrMagnitude > 0.0001f
                ? m_lastFlightDirection.normalized
                : transform.forward;
            float step = m_flightSpeed * GetDomainFixedDeltaTime();
            Vector3 candidate = from + dir * step;
            Vector3 delta = candidate - from;
            float distance = delta.magnitude;
            if (distance <= 0.0001f)
            {
                m_lastPosition = from;
                return;
            }

            Vector3 moveDir = delta / distance;
            if (Physics.SphereCast(
                    from,
                    Mathf.Max(0f, m_sweepRadius),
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
            if (m_recallArrivalPoint == null)
            {
                EnterStashed();
                return;
            }

            float elapsed = GetDomainTime() - m_recallStartTime;
            Vector3 targetPos = m_recallArrivalPoint.position;

            if (elapsed >= m_recallDuration)
            {
                transform.position = targetPos;
                EnterStashed();
                return;
            }

            Vector3 toTarget = targetPos - transform.position;
            float dist = toTarget.magnitude;
            if (dist <= m_recallArrivalDistance)
            {
                EnterStashed();
                return;
            }

            float remainingTime = Mathf.Max(0.0001f, m_recallDuration - elapsed);
            float speed = dist / remainingTime;
            float step = speed * GetDomainDeltaTime();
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

            if (IsOtherProjectile(hitCollider))
            {
                return false;
            }

            m_hasResolvedImpact = true;
            ResolveImpact(hitCollider, hitPoint, hitDirection);
            return true;
        }

        private static bool IsOtherProjectile(Collider hitCollider)
        {
            if (hitCollider.GetComponentInParent<EnemyProjectile>() != null)
            {
                return true;
            }

            ThrownDaggerProjectile otherDagger = hitCollider.GetComponentInParent<ThrownDaggerProjectile>();
            return otherDagger != null;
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
        }

        private void EnterHiddenStopped()
        {
            m_state = DaggerState.HiddenStopped;
            transform.SetParent(null, true);
            SetVisible(false);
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

        private float GetDomainDeltaTime()
        {
            return m_timeHandle != null
                ? m_timeHandle.DeltaTime
                : GameplayTime.GetDeltaTime(k_timeDomain);
        }

        private float GetDomainFixedDeltaTime()
        {
            float scale = m_timeHandle != null
                ? m_timeHandle.Scale
                : GameplayTime.GetScale(k_timeDomain);
            return Time.fixedDeltaTime * scale;
        }

        private float GetDomainTime()
        {
            return m_timeHandle != null
                ? m_timeHandle.Time
                : GameplayTime.GetTime(k_timeDomain);
        }
    }
}
