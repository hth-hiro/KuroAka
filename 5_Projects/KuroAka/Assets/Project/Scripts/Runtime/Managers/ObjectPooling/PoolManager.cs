using UnityEngine;
using UnityEngine.Pool;
using System.Collections.Generic;

namespace KuroAka
{
    public class PoolManager : Singleton<PoolManager>
    {
        private const int k_defaultCapacity = 10;
        private const int k_defaultMaxSize = 200;

        private Dictionary<GameObject, ObjectPool<GameObject>> m_pools = new();
        private readonly HashSet<GameObject> m_globalPrefabs = new();
        private readonly Dictionary<GameObject, PoolData> m_lastConfigByPrefab = new();

        // 씬의 PoolLoader가 호출할 메서드
        public void SetupScenePools(List<PoolData> newConfigs)
        {
            // 1. 기존 풀 정리 (Global이 아닌 풀들만 Clear)
            ClearNonGlobalPools();

            // 2. 새로운 씬 설정으로 풀 생성 및 Prewarm
            if (newConfigs == null)
            {
                return;
            }

            foreach (var config in newConfigs)
            {
                if (config == null || config.Prefab == null)
                {
                    continue;
                }

                if (config.IsGlobal)
                {
                    m_globalPrefabs.Add(config.Prefab);
                }

                GetOrCreatePool(config.Prefab, config);
            }
        }

        public GameObject Get(GameObject prefab, Vector3 pos, Quaternion rot)
        {
            var pool = GetOrCreatePool(prefab);
            var obj = pool.Get();
            obj.transform.SetPositionAndRotation(pos, rot);
            return obj;
        }

        public void Release(GameObject prefab, GameObject obj)
        {
            if (m_pools.TryGetValue(prefab, out var pool))
            {
                pool.Release(obj);
            }
            else
            {
                Destroy(obj);
            }
        }

        private ObjectPool<GameObject> GetOrCreatePool(GameObject prefab, PoolData config = null)
        {
            if (!m_pools.TryGetValue(prefab, out var pool))
            {
                int capacity = (config != null) ? config.DefaultCapacity : k_defaultCapacity;
                int maxSize = (config != null) ? config.MaxSize : k_defaultMaxSize;

                pool = new ObjectPool<GameObject>(
                    createFunc: () => { return Instantiate(prefab); },
                    actionOnGet: (obj) => { obj.SetActive(true); },
                    actionOnRelease: (obj) => { obj.SetActive(false); },
                    actionOnDestroy: (obj) => { Destroy(obj); },
                    collectionCheck: false,
                    defaultCapacity: capacity,
                    maxSize: maxSize
                );

                m_pools[prefab] = pool;
                if (config != null)
                {
                    m_lastConfigByPrefab[prefab] = config;

                    if (config.Prewarm)
                    {
                        Prewarm(pool, capacity);
                    }
                }
            }
            else if (config != null && config.Prewarm)
            {
                // 이미 풀이 존재하더라도 씬 전환 후 부족한 양만큼 다시 Prewarm
                Prewarm(pool, config.DefaultCapacity);
            }

            if (config != null)
            {
                if (m_lastConfigByPrefab.TryGetValue(prefab, out var lastConfig) &&
                    lastConfig != null &&
                    lastConfig != config &&
                    (lastConfig.DefaultCapacity != config.DefaultCapacity || lastConfig.MaxSize != config.MaxSize))
                {
                    KuLogger.LogWarning(
                        $"PoolManager: Prefab '{prefab.name}'에 서로 다른 PoolData 설정이 들어왔습니다. " +
                        $"기존(DefaultCapacity={lastConfig.DefaultCapacity}, MaxSize={lastConfig.MaxSize}) / " +
                        $"신규(DefaultCapacity={config.DefaultCapacity}, MaxSize={config.MaxSize}). " +
                        "이미 생성된 풀의 설정은 자동으로 재구성되지 않습니다."
                    );
                }

                m_lastConfigByPrefab[prefab] = config;
            }

            return pool;
        }

        private void Prewarm(ObjectPool<GameObject> pool, int count)
        {
            if (pool.CountInactive >= count)
            {
                return;
            }

            int needed = count - pool.CountInactive;
            Queue<GameObject> tempQueue = new Queue<GameObject>();

            for (int i = 0; i < needed; i++)
            {
                tempQueue.Enqueue(pool.Get());
            }

            while (tempQueue.Count > 0)
            {
                pool.Release(tempQueue.Dequeue());
            }
        }
        
        private void ClearNonGlobalPools()
        {
            if (m_pools.Count == 0)
            {
                return;
            }

            List<GameObject> toRemove = null;
            foreach (var pair in m_pools)
            {
                // Global 리스트에 포함되지 않은 풀만 내부 객체 파괴 및 정리
                if (!m_globalPrefabs.Contains(pair.Key))
                {
                    pair.Value.Clear();
                    (toRemove ??= new List<GameObject>()).Add(pair.Key);
                }
            }

            if (toRemove == null)
            {
                return;
            }

            for (int i = 0; i < toRemove.Count; i++)
            {
                var prefab = toRemove[i];
                m_pools.Remove(prefab);
                m_lastConfigByPrefab.Remove(prefab);
            }
        }
    }
}