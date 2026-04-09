using System.Collections.Generic;
using UnityEngine;

namespace KuroAka
{
    [RequireComponent(typeof(FPSPlayerMovement))]
    public class FPSPlayerCombat : MonoBehaviour
    {
        [Header("Dagger Prefab")]
        [SerializeField] private ThrownDaggerProjectile m_daggerPrefab;

        [Header("Ammo")]
        [SerializeField] private int m_totalDaggers = 6;
        [SerializeField] private int m_startAmmo = 6;

        [Header("Fire")]
        [SerializeField] private float m_fireCooldown = 0.15f;
        [SerializeField] private float m_damage = 30f;
        [SerializeField] private float m_projectileSpeed = 22f;
        [SerializeField] private float m_stopAfterSecondsWhenMiss = 2.5f;

        [Header("Spawn (camera based)")]
        [SerializeField] private float m_spawnForwardOffset = 0.6f;
        [SerializeField] private float m_spawnDownOffset = 0.18f;

        [Header("Recall")]
        [SerializeField] private float m_recallMinSpeed = 8f;
        [SerializeField] private float m_recallMaxSpeed = 30f;
        [SerializeField] private float m_recallMaxDuration = 1.2f;
        [SerializeField] private float m_recallArrivalDistance = 0.25f;

        private FPSPlayerMovement m_movement;

        private readonly List<ThrownDaggerProjectile> m_daggers = new();
        private readonly Stack<ThrownDaggerProjectile> m_stashed = new();
        private readonly List<ThrownDaggerProjectile> m_active = new();

        private Collider[] m_ownerColliders;
        private float m_nextFireTime;

        public int TotalDaggers => m_totalDaggers;
        public int CurrentAmmo => m_stashed.Count;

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
            if (aimCamera == null)
            {
                return false;
            }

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
                ownerColliders: m_ownerColliders,
                spawnPos: spawnPos,
                direction: forward.normalized,
                speed: m_projectileSpeed,
                damage: m_damage,
                stopAfterSecondsWhenMiss: m_stopAfterSecondsWhenMiss
            );

            m_nextFireTime = Time.time + Mathf.Max(0.001f, m_fireCooldown);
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

            float maxDuration = Mathf.Max(0.05f, m_recallMaxDuration);

            for (int i = 0; i < m_active.Count; i++)
            {
                var dagger = m_active[i];
                if (dagger == null)
                {
                    continue;
                }

                dagger.BeginRecall(
                    target: transform,
                    minSpeed: m_recallMinSpeed,
                    maxSpeed: m_recallMaxSpeed,
                    maxDuration: maxDuration,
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
        }
    }
}

