using System.Collections.Generic;

using UnityEngine;



namespace KuroAka

{

    public sealed class PlayerPassiveSkillController : MonoBehaviour

    {

        private static PlayerPassiveSkillController s_instance;



        [SerializeField] private PassiveSkillConfig m_config = new PassiveSkillConfig();

        [SerializeField] private UltimateGaugeController m_ultimateGauge;



        private GameObject m_ownerRoot;

        private float m_passiveCooldownUntil;

        private readonly List<PassiveStackReceiver> m_reloadScratch = new List<PassiveStackReceiver>(16);



        public static PlayerPassiveSkillController Instance => s_instance;

        public PassiveSkillConfig Config => m_config;

        public bool CanAccumulateStacks => Time.time >= m_passiveCooldownUntil;



        private void Awake()

        {

            s_instance = this;

            m_ownerRoot = transform.root.gameObject;

            if (m_ultimateGauge == null)

            {

                m_ultimateGauge = GetComponent<UltimateGaugeController>();

            }



            m_config.SyncReloadDamageArrayLength();

        }



        private void OnDestroy()

        {

            if (s_instance == this)

            {

                s_instance = null;

            }

        }



#if UNITY_EDITOR

        private void OnValidate()

        {

            if (m_config != null)

            {

                m_config.SyncReloadDamageArrayLength();

            }

        }

#endif



        private void OnEnable()

        {

            Damageable.OnDamageApplied += HandleDamageApplied;

            BindReceiversConfig();

        }



        private void OnDisable()

        {

            Damageable.OnDamageApplied -= HandleDamageApplied;

        }



        private void BindReceiversConfig()

        {

            IReadOnlyList<PassiveStackReceiver> receivers = PassiveStackReceiver.ActiveReceivers;

            for (int i = 0; i < receivers.Count; i++)

            {

                PassiveStackReceiver receiver = receivers[i];

                if (receiver != null)

                {

                    receiver.BindConfig(m_config);

                }

            }

        }



        public static void NotifyReceiverEnabled(PassiveStackReceiver receiver)

        {

            if (receiver == null || s_instance == null)

            {

                return;

            }



            receiver.BindConfig(s_instance.m_config);

        }



        public void OnReloadTriggered()

        {

            m_reloadScratch.Clear();

            IReadOnlyList<PassiveStackReceiver> receivers = PassiveStackReceiver.ActiveReceivers;

            for (int i = 0; i < receivers.Count; i++)

            {

                PassiveStackReceiver receiver = receivers[i];

                if (receiver != null && receiver.HasStacks)

                {

                    m_reloadScratch.Add(receiver);

                }

            }



            if (m_reloadScratch.Count == 0)

            {

                return;

            }



            int maxStacks = Mathf.Max(1, m_config.MaxStacks);

            bool dealtReloadDamage = false;



            for (int i = 0; i < m_reloadScratch.Count; i++)

            {

                PassiveStackReceiver receiver = m_reloadScratch[i];

                if (receiver == null || !receiver.Damageable.IsAlive)

                {

                    continue;

                }



                int stacks = receiver.StackCount;

                if (stacks <= 0)

                {

                    continue;

                }



                bool isMaxStacks = stacks >= maxStacks;

                float damage = m_config.GetReloadDamageForStacks(stacks);

                if (damage <= 0f)

                {

                    continue;

                }



                receiver.Damageable.TryApplyDamage(damage, m_ownerRoot);

                dealtReloadDamage = true;



                if (isMaxStacks)

                {

                    receiver.ApplyNeutralize(m_config.NeutralizeDurationSeconds);

                    receiver.PlayFinisherBurstAndClear();

                    SpawnFinisherVfx(receiver.transform);

                }

                else

                {

                    receiver.ClearStacks();

                }

            }



            if (dealtReloadDamage)

            {

                m_passiveCooldownUntil = Time.time + Mathf.Max(0.1f, m_config.PassiveCooldownSeconds);

            }

        }



        public void NotifyUltimateTargetMarked(Damageable damageable)

        {

            if (damageable == null || !CanAccumulateStacks)

            {

                return;

            }



            if (m_ultimateGauge == null || !m_ultimateGauge.IsUltimateActive)

            {

                return;

            }



            TryAddStackToTarget(damageable.gameObject);

        }



        private void HandleDamageApplied(Damageable.DamageAppliedInfo info)

        {

            if (!CanAccumulateStacks || !info.IsHeadshot || info.Damage <= 0f)

            {

                return;

            }



            if (m_ultimateGauge != null && m_ultimateGauge.IsUltimateActive)

            {

                return;

            }



            if (!IsPlayerAttacker(info.Attacker) || info.Target == null)

            {

                return;

            }



            TryAddStackToTarget(info.Target);

        }



        private void TryAddStackToTarget(GameObject targetRoot)

        {

            if (!PassiveTargetResolver.IsEligible(targetRoot, m_config.TargetTiers))

            {

                return;

            }



            PassiveStackReceiver receiver = targetRoot.GetComponent<PassiveStackReceiver>();

            if (receiver == null)

            {

                return;

            }



            receiver.BindConfig(m_config);

            receiver.TryAddStack();

        }



        private void SpawnFinisherVfx(Transform target)

        {

            if (m_config.FinisherVfxPrefab == null || target == null)

            {

                return;

            }



            Vector3 position = target.position + Vector3.up * 1f;

            GameObject instance = Instantiate(m_config.FinisherVfxPrefab, position, Quaternion.identity);

            float lifetime = Mathf.Max(0.1f, m_config.FinisherVfxLifetimeSeconds);

            Destroy(instance, lifetime);

        }



        private static bool IsPlayerAttacker(GameObject attacker)

        {

            if (attacker == null)

            {

                return false;

            }



            if (attacker.CompareTag("Player"))

            {

                return true;

            }



            return attacker.transform.root.CompareTag("Player");

        }

    }

}


