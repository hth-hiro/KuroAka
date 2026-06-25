using System;

using UnityEngine;



namespace KuroAka

{

    public class UltimateGaugeController : MonoBehaviour

    {

        [Header("Gauge")]

        [SerializeField] private int m_maxGauge = 100;

        [SerializeField] private int m_startGauge;

        [SerializeField] private float m_autoGainInterval = 3f;



        [Header("Hit Gain")]

        [Tooltip("일반 타격 1회당 게이지 획득량")]

        [SerializeField] private int m_baseHitGaugeGain = 1;

        [Tooltip("헤드샷 타격 1회당 게이지 획득량")]

        [SerializeField] private int m_headshotHitGaugeGain = 2;

        [Tooltip("처형 스킬 적중 1회당 게이지 획득량")]

        [SerializeField] private int m_executionHitGaugeGain = 5;



        [Header("Damage Taken Gain")]

        [SerializeField] private float m_damageTakenPerPoint = 50f;



        [Header("Enemy Filter (Taken Damage Only)")]

        [SerializeField] private LayerMask m_enemySourceLayerMask;

        [SerializeField] private string m_enemyTag = "Enemy";



        private GameObject m_ownerRoot;

        private int m_currentGauge;

        private bool m_isReady;

        private bool m_isUltimateActive;

        private float m_nextAutoGainTime;

        private float m_damageTakenAccum;



        public event Action<int, int> OnGaugeChanged;

        public event Action<bool> OnReadyChanged;

        public event Action<bool> OnUltimateActiveChanged;



        public int CurrentGauge => m_currentGauge;

        public int MaxGauge => Mathf.Max(1, m_maxGauge);

        public bool IsFull => m_currentGauge >= MaxGauge;

        public bool IsUltimateActive => m_isUltimateActive;



        private void Awake()

        {

            m_ownerRoot = transform.root.gameObject;

            m_currentGauge = Mathf.Clamp(m_startGauge, 0, MaxGauge);

            m_isReady = IsFull;

            m_nextAutoGainTime = Time.time + Mathf.Max(0.01f, m_autoGainInterval);

        }



        private void OnEnable()

        {

            Damageable.OnDamageApplied += OnDamageApplied;

        }



        private void OnDisable()

        {

            Damageable.OnDamageApplied -= OnDamageApplied;

        }



        private void Update()

        {

            if (m_isUltimateActive)

            {

                return;

            }



            float interval = Mathf.Max(0.01f, m_autoGainInterval);

            while (Time.time >= m_nextAutoGainTime)

            {

                AddGauge(1);

                m_nextAutoGainTime += interval;

            }

        }



        public bool TryConsumeForUltimate()

        {

            if (!IsFull || m_isUltimateActive)

            {

                return false;

            }



            SetGauge(0);

            m_damageTakenAccum = 0f;

            SetUltimateActive(true);

            return true;

        }



        public void SetUltimateActive(bool isActive)

        {

            if (m_isUltimateActive == isActive)

            {

                return;

            }



            m_isUltimateActive = isActive;

            m_nextAutoGainTime = Time.time + Mathf.Max(0.01f, m_autoGainInterval);

            OnUltimateActiveChanged?.Invoke(m_isUltimateActive);

        }



        private void OnDamageApplied(Damageable.DamageAppliedInfo info)

        {

            if (m_isUltimateActive || info.Damage <= 0f)

            {

                return;

            }



            if (IsOwnerRoot(info.Attacker))

            {

                int gain = GetDealtHitGaugeGain(info);

                if (gain > 0)

                {

                    AddGauge(gain);

                }

            }



            if (IsOwnerRoot(info.Target) && IsEnemySource(info.Attacker))

            {

                m_damageTakenAccum += info.Damage;

                ConvertAccumToGauge(ref m_damageTakenAccum, Mathf.Max(0.0001f, m_damageTakenPerPoint));

            }

        }



        private int GetDealtHitGaugeGain(Damageable.DamageAppliedInfo info)

        {

            if (info.IsExecution)

            {

                return Mathf.Max(0, m_executionHitGaugeGain);

            }



            if (info.IsHeadshot)

            {

                return Mathf.Max(0, m_headshotHitGaugeGain);

            }



            return Mathf.Max(0, m_baseHitGaugeGain);

        }



        private void ConvertAccumToGauge(ref float accum, float threshold)

        {

            while (accum >= threshold)

            {

                accum -= threshold;

                AddGauge(1);

            }

        }



        private bool IsOwnerRoot(GameObject obj)

        {

            if (obj == null)

            {

                return false;

            }



            return obj.transform.root.gameObject == m_ownerRoot;

        }



        private bool IsEnemySource(GameObject attacker)

        {

            if (attacker == null || IsOwnerRoot(attacker))

            {

                return false;

            }



            bool hasEnemyTag = !string.IsNullOrEmpty(m_enemyTag) && attacker.CompareTag(m_enemyTag);

            bool hasEnemyLayer = (m_enemySourceLayerMask.value & (1 << attacker.layer)) != 0;

            return hasEnemyTag || hasEnemyLayer;

        }



        private void AddGauge(int amount)

        {

            if (amount <= 0)

            {

                return;

            }



            SetGauge(m_currentGauge + amount);

        }



        private void SetGauge(int value)

        {

            int clamped = Mathf.Clamp(value, 0, MaxGauge);

            if (clamped == m_currentGauge)

            {

                return;

            }



            m_currentGauge = clamped;

            OnGaugeChanged?.Invoke(m_currentGauge, MaxGauge);



            bool readyNow = IsFull;

            if (readyNow != m_isReady)

            {

                m_isReady = readyNow;

                OnReadyChanged?.Invoke(m_isReady);

            }

        }

    }

}


