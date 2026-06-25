using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace KuroAka
{
    [RequireComponent(typeof(FPSPlayerMovement))]
    public class FPSPlayerCombat : MonoBehaviour
    {
        private const int k_meleeOverlapMax = 24;

        [Header("Dagger Prefab")]
        [SerializeField] private ThrownDaggerProjectile m_daggerPrefab;

        [Header("Ammo")]
        [SerializeField] private int m_totalDaggers = 6;
        [SerializeField] private int m_startAmmo = 6;
        [SerializeField] private float m_autoReloadDelay = 0.2f;

        [Header("Fire")]
        [SerializeField] private float m_fireCooldown = 0.15f;
        [SerializeField] private float m_damage = 30f;
        [SerializeField] private float m_daggerHeadshotDamageMultiplier = 2f;
        [SerializeField] private float m_projectileSpeed = 22f;
        [SerializeField] private float m_stopAfterSecondsWhenMiss = 2.5f;

        [Header("Spawn (camera based)")]
        [SerializeField] private float m_spawnForwardOffset = 0.6f;
        [SerializeField] private float m_spawnDownOffset = 0.18f;

        [Header("Recall")]
        [Tooltip("재장전 시 단검이 돌아올 위치. 플레이어 자식 Transform을 할당하세요.")]
        [SerializeField] private Transform m_recallArrivalPoint;
        [FormerlySerializedAs("m_recallMaxDuration")]
        [Tooltip("재장전 시간(초). 모든 단검이 이 시간 동안 선형 이동 후 동시 도착합니다.")]
        [SerializeField] private float m_recallDuration = 1.2f;
        [SerializeField] private float m_recallArrivalDistance = 0.25f;

        [Header("Melee")]
        [SerializeField] private float m_meleeDamage = 40f;
        [SerializeField] private float m_meleeCastTime = 0.2f;
        [SerializeField] private float m_meleeCooldown = 0.35f;
        [SerializeField] private LayerMask m_meleeEnemyMask;
        [SerializeField] private LayerMask m_meleeObstructionMask;
        [SerializeField] private Vector3 m_meleeRayOriginLocal = new Vector3(0f, 1.2f, 0f);
        [SerializeField] private Vector3 m_meleeBoxCenterLocal = new Vector3(0f, 0.9f, 0.85f);
        [SerializeField] private Vector3 m_meleeBoxHalfExtents = new Vector3(0.45f, 0.35f, 0.55f);
        [SerializeField] private bool m_drawMeleeHitGizmo;

        private FPSPlayerMovement m_movement;

        private readonly List<ThrownDaggerProjectile> m_daggers = new();
        private readonly Stack<ThrownDaggerProjectile> m_stashed = new();
        private readonly List<ThrownDaggerProjectile> m_active = new();

        private readonly HashSet<int> m_meleeSwingHitDamageableIds = new();
        private readonly Collider[] m_meleeOverlapBuffer = new Collider[k_meleeOverlapMax];
        private readonly RaycastHit[] m_meleeObstructionHits = new RaycastHit[1];

        private Collider[] m_ownerColliders;
        private float m_nextFireTime;
        private float m_nextMeleeTime;
        private float m_charmAttackSpeedMultiplier = 1f;

        public event Action<int, int> OnAmmoChanged;

        public int TotalDaggers => m_totalDaggers;
        public int CurrentAmmo => m_stashed.Count;
        public bool IsAmmoEmpty => m_stashed.Count <= 0;
        public float AutoReloadDelay => Mathf.Max(0f, m_autoReloadDelay);
        public float Damage => m_damage;
        public float AttackRate => 1f / Mathf.Max(0.001f, EffectiveFireCooldown);

        public void SetCharmAttackSpeedMultiplier(float multiplier)
        {
            m_charmAttackSpeedMultiplier = Mathf.Max(0.01f, multiplier);
        }

        private float EffectiveFireCooldown => m_fireCooldown / m_charmAttackSpeedMultiplier;

        private void Awake()
        {
            m_movement = GetComponent<FPSPlayerMovement>();
            m_ownerColliders = GetComponentsInChildren<Collider>(true);
        }

        private void Start()
        {
            EnsureDaggers(m_totalDaggers);
            SetAmmo(Mathf.Clamp(m_startAmmo, 0, m_totalDaggers));
        }

        public bool TryFire(Camera aimCamera)
        {
            if (!CanFire())
            {
                return false;
            }

            Vector3 forward = aimCamera.transform.forward;
            if (forward.sqrMagnitude < 0.0001f)
            {
                forward = transform.forward;
            }

            Vector3 spawnPos = aimCamera.transform.position +
                               (aimCamera.transform.forward * Mathf.Max(0f, m_spawnForwardOffset)) +
                               (aimCamera.transform.up * -Mathf.Max(0f, m_spawnDownOffset));

            ThrownDaggerProjectile dagger = m_stashed.Pop();
            if (!m_active.Contains(dagger))
            {
                m_active.Add(dagger);
            }

            dagger.Fire(
                ownerCombat: this,
                ownerObject: gameObject,
                spawnPos: spawnPos,
                direction: forward.normalized,
                speed: m_projectileSpeed,
                damage: m_damage,
                stopAfterSecondsWhenMiss: m_stopAfterSecondsWhenMiss,
                headshotDamageMultiplier: m_daggerHeadshotDamageMultiplier
            );

            m_nextFireTime = Time.time + Mathf.Max(0.001f, EffectiveFireCooldown);
            NotifyAmmoChanged();
            BossPlayerThreatSignals.NotifyThreat();
            return true;
        }

        public bool CanMeleeAttack()
        {
            return Time.time >= m_nextMeleeTime;
        }

        public bool TryMeleeAttack(Camera aimCamera)
        {
            if (Time.time < m_nextMeleeTime)
            {
                return false;
            }

            ComputeMeleeBoxPose(aimCamera, out Vector3 boxCenter, out Quaternion boxRotation, out Vector3 halfExtents);

            int overlapCount = Physics.OverlapBoxNonAlloc(
                boxCenter,
                halfExtents,
                m_meleeOverlapBuffer,
                boxRotation,
                m_meleeEnemyMask,
                QueryTriggerInteraction.Collide);

            Vector3 rayOrigin = transform.position + boxRotation * m_meleeRayOriginLocal;

            m_meleeSwingHitDamageableIds.Clear();

            for (int i = 0; i < overlapCount; i++)
            {
                Collider hitCollider = m_meleeOverlapBuffer[i];
                if (hitCollider == null)
                {
                    continue;
                }

                if (IsOwnerCollider(hitCollider))
                {
                    continue;
                }

                EliteTeleportMarker teleportMarker = hitCollider.GetComponent<EliteTeleportMarker>();
                if (teleportMarker != null)
                {
                    teleportMarker.NotifyMeleeHit(gameObject);
                    continue;
                }

                Damageable damageable = hitCollider.GetComponentInParent<Damageable>();
                if (damageable == null || !damageable.IsAlive)
                {
                    continue;
                }

                int damageableId = damageable.GetInstanceID();
                if (!m_meleeSwingHitDamageableIds.Add(damageableId))
                {
                    continue;
                }

                Vector3 targetPoint = hitCollider.ClosestPoint(rayOrigin);
                if (!HasClearMeleeLine(rayOrigin, targetPoint))
                {
                    continue;
                }

                damageable.TryApplyDamage(m_meleeDamage, gameObject, hitCollider);
            }

            float meleeCastTime = Mathf.Max(0f, m_meleeCastTime);
            float meleeCooldown = Mathf.Max(0.001f, m_meleeCooldown);
            float scaledMeleeDelay = (meleeCastTime + meleeCooldown) / m_charmAttackSpeedMultiplier;
            m_nextMeleeTime = Time.time + scaledMeleeDelay;
            return true;
        }

        public bool CanFire()
        {
            if (Time.time < m_nextFireTime)
            {
                return false;
            }

            return m_stashed.Count > 0;
        }

        public bool TryStartReload()
        {
            if (!CanStartReload())
            {
                return false;
            }

            float duration = Mathf.Max(0.05f, m_recallDuration);
            Transform arrivalPoint = ResolveRecallArrivalPoint();

            for (int i = 0; i < m_active.Count; i++)
            {
                ThrownDaggerProjectile dagger = m_active[i];
                if (dagger == null)
                {
                    continue;
                }

                dagger.BeginRecall(
                    arrivalPoint: arrivalPoint,
                    duration: duration,
                    arrivalDistance: m_recallArrivalDistance
                );
            }

            return true;
        }

        public bool CanStartReload()
        {
            return m_active.Count > 0;
        }

        internal void NotifyReturned(ThrownDaggerProjectile dagger)
        {
            if (dagger == null)
            {
                return;
            }

            m_active.Remove(dagger);
            if (!m_stashed.Contains(dagger))
            {
                m_stashed.Push(dagger);
                NotifyAmmoChanged();
            }
        }

        private void EnsureDaggers(int desiredTotal)
        {
            desiredTotal = Mathf.Max(0, desiredTotal);

            while (m_daggers.Count < desiredTotal)
            {
                if (m_daggerPrefab == null)
                {
                    KuLogger.LogWarning("[FPSPlayerCombat] Dagger prefab is missing.");
                    break;
                }

                ThrownDaggerProjectile dagger = Instantiate(m_daggerPrefab, transform);
                dagger.name = $"{m_daggerPrefab.name}_{m_daggers.Count:00}";
                dagger.Initialize(ownerCombat: this);
                m_daggers.Add(dagger);
            }

            for (int i = 0; i < m_daggers.Count; i++)
            {
                if (m_daggers[i] != null)
                {
                    m_daggers[i].SetStashed(transform);
                }
            }
        }

        private void SetAmmo(int ammo)
        {
            m_stashed.Clear();
            m_active.Clear();

            int clamped = Mathf.Clamp(ammo, 0, m_daggers.Count);
            for (int i = 0; i < m_daggers.Count; i++)
            {
                ThrownDaggerProjectile dagger = m_daggers[i];
                if (dagger == null)
                {
                    continue;
                }

                dagger.SetStashed(transform);

                if (i < clamped)
                {
                    m_stashed.Push(dagger);
                }
                else
                {
                    // Keep extra daggers disabled/stashed; they can be enabled later if TotalDaggers increases.
                    dagger.gameObject.SetActive(false);
                }
            }

            NotifyAmmoChanged();
        }

        private void NotifyAmmoChanged()
        {
            OnAmmoChanged?.Invoke(CurrentAmmo, TotalDaggers);
        }

        private Transform ResolveRecallArrivalPoint()
        {
            return m_recallArrivalPoint != null ? m_recallArrivalPoint : transform;
        }

        private void ComputeMeleeBoxPose(Camera aimCamera, out Vector3 center, out Quaternion rotation, out Vector3 halfExtents)
        {
            Vector3 forward;
            if (aimCamera != null)
            {
                forward = aimCamera.transform.forward;
            }
            else
            {
                forward = transform.forward;
            }

            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f)
            {
                forward = transform.forward;
                forward.y = 0f;
            }

            forward.Normalize();
            rotation = Quaternion.LookRotation(forward, Vector3.up);
            center = transform.position + rotation * m_meleeBoxCenterLocal;
            halfExtents = m_meleeBoxHalfExtents;
        }

        private bool HasClearMeleeLine(Vector3 rayOrigin, Vector3 targetPoint)
        {
            Vector3 toTarget = targetPoint - rayOrigin;
            float dist = toTarget.magnitude;
            if (dist < 0.0001f)
            {
                return true;
            }

            Vector3 dir = toTarget / dist;
            Vector3 origin = rayOrigin;
            float remaining = dist;
            const int k_maxOwnerSkips = 8;
            for (int skip = 0; skip < k_maxOwnerSkips && remaining > 0.0001f; skip++)
            {
                int hitCount = Physics.RaycastNonAlloc(
                    origin,
                    dir,
                    m_meleeObstructionHits,
                    remaining,
                    m_meleeObstructionMask,
                    QueryTriggerInteraction.Collide);

                if (hitCount <= 0)
                {
                    return true;
                }

                Collider blocker = m_meleeObstructionHits[0].collider;
                if (blocker == null)
                {
                    return true;
                }

                if (!IsOwnerCollider(blocker))
                {
                    return false;
                }

                float advance = Mathf.Max(m_meleeObstructionHits[0].distance, 0.0001f) + 0.02f;
                if (advance >= remaining)
                {
                    return true;
                }

                origin += dir * advance;
                remaining -= advance;
            }

            return true;
        }

        private bool IsOwnerCollider(Collider collider)
        {
            for (int i = 0; i < m_ownerColliders.Length; i++)
            {
                if (m_ownerColliders[i] == collider)
                {
                    return true;
                }
            }

            return false;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (!m_drawMeleeHitGizmo)
            {
                return;
            }

            Camera cam = Camera.main;
            ComputeMeleeBoxPose(cam, out Vector3 boxCenter, out Quaternion boxRotation, out Vector3 halfExtents);

            Color previousColor = Gizmos.color;
            Gizmos.color = new Color(1f, 0.45f, 0.1f, 0.9f);

            Matrix4x4 previousMatrix = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(boxCenter, boxRotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, halfExtents * 2f);
            Gizmos.matrix = previousMatrix;

            Vector3 rayOrigin = transform.position + boxRotation * m_meleeRayOriginLocal;
            Gizmos.DrawSphere(rayOrigin, 0.06f);

            Gizmos.color = previousColor;
        }
#endif
    }
}