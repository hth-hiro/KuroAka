using System;
using UnityEngine;

namespace KuroAka
{
    [Serializable]
    public struct BossGlobalRuleData
    {
        [Tooltip("발동_조건 규칙 B: 이동기 그룹 공유 쿨(초)")]
        public float MoveGroupCooldownSeconds;

        [Tooltip("1011 분신 강제 진입 HP 비율")]
        [Range(0f, 1f)]
        public float FinaleHealthThreshold01;

        [Tooltip("규칙 C: 플레이어 CC 중 1006/1009 가중치 배율")]
        public float RuleCWeightMultiplier;

        [Tooltip("규칙 C: 플레이어 CC 중 0001/0002 TieBreakOrder 감소량 (낮을수록 우선)")]
        public int RuleCBoostTieBreakOffset;

        [Tooltip("FSM Chase: 이 간격(초)마다 Combat Idle로 돌아가 패턴 재판정")]
        public float ChaseCombatIdleIntervalSeconds;
    }
}
