using System;
using UnityEngine;

namespace KuroAka
{
    [Serializable]
    public struct BossPatternTimingData
    {
        [Tooltip("선딜(초)")]
        public float WindupSeconds;

        [Tooltip("타격/지속(초)")]
        public float ActiveSeconds;

        [Tooltip("후딜(초)")]
        public float RecoverySeconds;

        [Tooltip("데미지 배율 (base × multiplier)")]
        public float DamageMultiplier;
    }
}
