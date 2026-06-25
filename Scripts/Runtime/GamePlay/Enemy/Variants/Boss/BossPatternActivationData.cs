using System;
using UnityEngine;

namespace KuroAka
{
    [Serializable]
    public struct BossPatternActivationData
    {
        [Tooltip("패턴 ID (0002=2, 1002=1002 등)")]
        public int PatternId;

        [Tooltip("발동_조건.csv 0~3순위")]
        public int PriorityTier;

        [Tooltip("발동_세부.csv 우선순위 1~13 (tie-break)")]
        public int TieBreakOrder;

        [Tooltip("패턴 쿨타임(초)")]
        public float CooldownSeconds;

        [Tooltip("규칙 B: 이동기 그룹 쿨 공유 대상")]
        public bool IsMoveGroup;

        [Tooltip("bit0=Phase0(≥50% HP), bit1=Phase1(<50% HP)")]
        public int AllowedPhaseMask;

        [Tooltip("거리 하한(m). -1이면 무관")]
        public float MinDistance;

        [Tooltip("거리 상한(m). -1이면 무관")]
        public float MaxDistance;

        [Tooltip("플레이어 Y가 보스보다 높아야 함")]
        public bool RequirePlayerAbove;

        [Tooltip("플레이어 Y가 보스보다 낮아야 함")]
        public bool RequirePlayerBelow;

        [Tooltip("1층(최하층) 동일 지면 필요")]
        public bool RequireSameFloor;

        [Tooltip("1층 판정 Y차 허용(m)")]
        public float FloorHeightTolerance;

        [Tooltip("이동기 패턴이 전부 쿨 중일 때만 (1002)")]
        public bool RequireAllMovePatternsOnCooldown;

        [Tooltip("맵 내 소환 몹 0마리일 때만 (0001)")]
        public bool RequireNoSummonedAdds;

        [Tooltip("1009: 상층 발판 OR (동층 + 최근 지면 기동기 + MinDistance)")]
        public bool RequirePlayerAboveOrMinDistance;
    }
}
