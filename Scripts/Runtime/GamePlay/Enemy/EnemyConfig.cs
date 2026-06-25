using System;
using UnityEngine;

namespace KuroAka
{
    [Serializable]
    public class EnemyConfig
    {
        [Header("Identity")]
        public EnemyType Type = EnemyType.Melee;
        [Header("Base Stats")]
        public float MoveSpeed = 3.5f;
        public float PatrolRadius = 6f;
        public float DetectRadius = 12f;
        public float LoseTargetRadius = 18f;
        public float ChaseDuration = 2f;
        public float IdleDuration = 0.7f;
        public float AttackRange = 2f;
        public float AttackCooldown = 2f;
        public float AttackDamage = 20f;
        [Header("Range Shape")]
        [Range(1f, 180f)] public float AttackForwardAngle = 120f;
        public float SameHeightTolerance = 0.8f;
        [Header("Melee Dash")]
        [Tooltip("돌진 발동 XZ 거리 하한(포함).")]
        public float MeleeDashMinDistanceXZ = 2f;
        [Tooltip("돌진 발동 XZ 거리 상한(미포함).")]
        public float MeleeDashMaxDistanceXZ = 5f;
        [Tooltip("돌진 전용 쿨다운(초). 근접 AttackCooldown과 별도.")]
        public float MeleeDashCooldown = 9f;
        public float MeleeDashDistance = 3f;
        public float MeleeDashDuration = 0.35f;
        [Tooltip("비어 있으면 ObstacleMask로 바닥 판정.")]
        public LayerMask GroundMask;
        [Tooltip("발 밑 바닥 검사 레이 길이.")]
        public float GroundProbeDistance = 3f;
        public float PostDashFallGravity = 28f;
        public float PostDashMaxFallRecoverTime = 6f;
        public float PostDashKillHeightY = -80f;
        [Tooltip("돌진 중 벽 스윕 캡슐 반경.")]
        public float DashSweepRadius = 0.38f;
        [Header("Ranged Pattern")]
        [Tooltip("원거리 적이 ATTACK에 들어가기 위한 최대 거리. 근접 AttackRange와 별도.")]
        public float RangedAttackRange = 12f;
        public GameObject ProjectilePrefab;
        public Transform ProjectileSpawnPoint;
        public float ProjectileSpeed = 14f;
        public float ProjectileLifetime = 3f;
        public float AttackDelay = 0.5f;
        [Header("Navigation")]
        [Tooltip("스폰·리셋 시 현재 위치에서 NavMesh 표면을 찾는 최대 거리.")]
        public float NavMeshSnapSearchDistance = 32f;
        public float StoppingDistance = 1.5f;
        public float RotationWhenDamagedPerSecond = 180f;
        public float PatrolSpeedMultiplier = 0.6f;
        public float ChaseSpeedMultiplier = 1.2f;
        public float RandomPointSampleDistance = 2f;
        [Header("Detection")]
        public LayerMask TargetMask = ~0;
        public LayerMask ObstacleMask = ~0;
        public bool RequireLineOfSight = false;
        [Tooltip("수평 시야 각(도). 360이면 전방향(각도 제한 없음).")]
        [Range(1f, 360f)] public float DetectHorizontalAngle = 360f;
        [Tooltip("탐지 거리를 XZ 평면 거리로 계산할지(끄면 3D 거리).")]
        public bool UseHorizontalDistanceForDetect = false;
        [Tooltip("은신 중 유효 탐지 반경 = DetectRadius * 이 값. 0이면 은신 시 거리 탐지 불가.")]
        [Range(0f, 1f)] public float StealthPassiveDetectMultiplier = 0f;
        [Header("Idle Sphere Detect")]
        [Tooltip("IDLE 중 이 적이 플레이어 카메라 화면에 보일 때 구(3D) 반경으로 탐지합니다.")]
        public bool EnableIdleSphereDetectWhenOnScreen = true;
        [Tooltip("뷰포트 가장자리 여유(0~0.45).")]
        [Range(0f, 0.45f)] public float IdleSphereDetectViewportPadding = 0f;
        [Header("Ally Combat Alert")]
        [Tooltip("주변 적이 교전 중일 때 자신도 Chase로 진입합니다.")]
        public bool EnableAllyCombatAlert = true;
        public float AllyAlertRadius = 10f;
        public bool AllyAlertRequiresLineOfSight = false;
        [Header("Ranged Accuracy")]
        [Tooltip("원거리 투사체 조준에 스프레드를 적용합니다.")]
        public bool EnableRangedAccuracy = true;
        [Tooltip("조준 중심 주변 랜덤 오프셋 최대 반경(수평).")]
        public float RangedAimSpreadRadius = 1.2f;
        [Tooltip("이 반경 안이면 유효 조준(miss 스택 리셋).")]
        public float RangedGuaranteedHitRadius = 0.35f;
        [Tooltip("연속 miss 후 다음 공격은 조준 중심으로 발사합니다.")]
        public int RangedGuaranteedHitAfterMisses = 3;
    }
}
