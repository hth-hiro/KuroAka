using UnityEngine;

namespace KuroAka
{
    [CreateAssetMenu(fileName = "NewPoolData", menuName = "KuroAka/PoolData")]
    public class PoolData : ScriptableObject
    {
        public GameObject Prefab;
        public int DefaultCapacity = 10;
        public int MaxSize = 100;
        public bool Prewarm = true;

        // 씬이 바뀌어도 파괴되지 않고 유지해야 하는 객체라면 체크 (예: 주인공 공격 이펙트)
        public bool IsGlobal = false;
    }
}