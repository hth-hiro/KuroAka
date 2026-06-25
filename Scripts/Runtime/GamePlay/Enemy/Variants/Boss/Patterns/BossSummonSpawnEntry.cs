using System;
using UnityEngine;

namespace KuroAka
{
    [Serializable]
    public struct BossSummonSpawnEntry
    {
        public GameObject Prefab;

        [Min(0)]
        public int Weight;
    }
}
