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

        [Header("Melee Pattern")]
        public float MeleeDashThresholdDistance = 5f;
        public float MeleeDashDistance = 3f;
        public float MeleeDashDuration = 0.35f;
        public float MeleeDashDamage = 10f;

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
    }
}
