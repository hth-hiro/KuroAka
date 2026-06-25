using System;
using UnityEngine;

namespace KuroAka
{
    [Serializable]
    public class CharmConfig
    {
        public CharmId Id = CharmId.Heal;
        public float HealAmount = 100f;
        public float MoveSpeedMultiplier = 1.2f;
        public float AttackSpeedMultiplier = 1.1f;
        public float BuffDuration = 5f;
    }
}
