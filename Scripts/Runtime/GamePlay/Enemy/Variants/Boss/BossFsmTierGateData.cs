using System;
using UnityEngine;

namespace KuroAka
{
    [Flags]
    public enum BossFsmTierGateCheck
    {
        None = 0,
        PlayerThreat = 1 << 0,
        MinDistance = 1 << 1,
        PhaseAtLeast = 1 << 2,
        HealthAtMost = 1 << 3,
        InCastRange = 1 << 4,
    }

    [Serializable]
    public struct BossFsmTierGateData
    {
        [Tooltip("FSM tier 0~3. 낮은 번호부터 순차 검사")]
        public int Tier;

        [Tooltip("활성화된 검사를 모두 통과해야 이 tier gate가 열림. None이면 항상 통과")]
        public BossFsmTierGateCheck RequiredChecks;

        [Tooltip("PlayerThreat: 위협 신호 유효 시간(초)")]
        public float ThreatMaxAgeSeconds;

        [Tooltip("MinDistance: 보스-플레이어 수평 거리 하한(m)")]
        public float MinDistance;

        [Tooltip("PhaseAtLeast: 최소 페이즈 인덱스 (1=2페이즈)")]
        public int MinPhaseIndex;

        [Tooltip("HealthAtMost: 보스 HP 비율 상한 (이하일 때 통과)")]
        [Range(0f, 1f)]
        public float MaxHealthRatio01;

        [Tooltip("InCastRange: 해당 tier 패턴 중 하나라도 시전 사거리 조건을 만족할 때 통과")]
        public float CastRangePadding;
    }
}
