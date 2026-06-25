using System;

using UnityEngine;



namespace KuroAka

{

    [Serializable]

    public sealed class PassiveSkillConfig

    {

        [Header("Target Filter")]

        public PassiveTargetTier TargetTiers = PassiveTargetTier.Boss;



        [Header("Stacks")]

        [Tooltip("최대 스택 수")]

        public int MaxStacks = 6;

        [Tooltip("스택 유지 시간(초)")]

        public float StackDurationSeconds = 6f;



        [Header("Passive Trigger")]

        [Tooltip("리로드 데미지 발동 후 스택 누적 차단 시간(초)")]

        public float PassiveCooldownSeconds = 12f;

        [Tooltip("최대 스택 리로드 시 적 행동 정지 시간(초)")]

        public float NeutralizeDurationSeconds = 2f;



        [Header("Reload Damage")]

        [Tooltip("N스택 리로드 시 총 데미지 (인덱스 0 = 1스택)")]

        public float[] ReloadDamageByStackCount = { 50f, 100f, 150f, 200f, 250f, 300f };



        [Header("Visuals")]

        [Tooltip("비우면 런타임에 placeholder UI를 자동 생성합니다. 프리팹을 쓸 경우 루트에 PassiveStackWorldUI가 있으면 비어 있어도 자동 구성됩니다.")]

        public GameObject StackUiPrefab;

        public GameObject FinisherVfxPrefab;

        public float FinisherVfxLifetimeSeconds = 2.5f;

        public Vector3 StackUiLocalOffset = new Vector3(0f, 1.15f, 0f);



        public float GetReloadDamageForStacks(int stacks)

        {

            if (stacks <= 0 || ReloadDamageByStackCount == null || ReloadDamageByStackCount.Length == 0)

            {

                return 0f;

            }



            int index = Mathf.Clamp(stacks - 1, 0, ReloadDamageByStackCount.Length - 1);

            return ReloadDamageByStackCount[index];

        }



        public void SyncReloadDamageArrayLength()

        {

            int maxStacks = Mathf.Max(1, MaxStacks);

            if (ReloadDamageByStackCount == null)

            {

                ReloadDamageByStackCount = new float[maxStacks];

                return;

            }



            if (ReloadDamageByStackCount.Length == maxStacks)

            {

                return;

            }



            float[] resized = new float[maxStacks];

            for (int i = 0; i < maxStacks; i++)

            {

                if (i < ReloadDamageByStackCount.Length)

                {

                    resized[i] = ReloadDamageByStackCount[i];

                }

                else if (ReloadDamageByStackCount.Length > 0)

                {

                    resized[i] = ReloadDamageByStackCount[ReloadDamageByStackCount.Length - 1];

                }

            }



            ReloadDamageByStackCount = resized;

        }

    }

}


