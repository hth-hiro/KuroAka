using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

namespace KuroAka
{
    /// <summary>
    /// 풀링 대상이 구현하면 PoolManager가 생성/대여/반납 시 자동 호출해줌.
    /// 필요한 오브젝트만 선택적으로 구현하면 됨.
    /// </summary>
    public interface IPoolable
    {
        void OnPoolCreate();   // 최초 1회 생성 직후
        void OnPoolGet();      // 풀에서 꺼낼 때마다
        void OnPoolRelease();  // 풀에 반납할 때마다
    }

    public class PoolManager : MonoBehaviour
    {
        private const int k_defaultCapacity = 10;
        private const int k_defaultMaxSize = 200;

        private readonly Dictionary<GameObject, ObjectPool<GameObject>> m_pools = new();
        private readonly HashSet<GameObject> m_globalPrefabs = new();
        private readonly Dictionary<GameObject, PoolData> m_lastConfigByPrefab = new();
        private readonly Dictionary<GameObject, Transform> m_poolRoots = new();

        // GetComponents 재사용 버퍼 (GC 감소용)
        private static readonly List<MonoBehaviour> s_componentBuffer = new(16);

        /// <summary>
        /// pooled instance가 자기 소속 풀을 기억하기 위한 내부 토큰
        /// </summary>
        private sealed class PoolToken : MonoBehaviour
        {
            public PoolManager Owner { get; private set; }
            public GameObject PrefabKey { get; private set; }
            public bool IsGlobal { get; private set; }

            public void Init(PoolManager owner, GameObject prefabKey, bool isGlobal)
            {
                Owner = owner;
                PrefabKey = prefabKey;
                IsGlobal = isGlobal;
            }
        }


        /// <summary>
        /// 씬 전환 시 non-global 풀은 현재 씬 소속으로 보고 정리합니다.
        /// </summary>
        private void OnEnable()
        {
            SceneManager.sceneUnloaded += HandleSceneUnloaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneUnloaded -= HandleSceneUnloaded;
        }

        /// <summary>
        /// 씬의 PoolLoader가 새 씬에서 사용할 풀 설정을 등록할 때 호출하는 메서드
        /// </summary>
        public void SetupScenePools(List<PoolData> newConfigs)
        {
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

        private void HandleSceneUnloaded(Scene unloadedScene)
        {
            ClearNonGlobalPools();
        }

        public GameObject Get(GameObject prefab, Vector3 pos, Quaternion rot)
        {
            var pool = GetOrCreatePool(prefab);
            var obj = pool.Get();
            obj.transform.SetPositionAndRotation(pos, rot);
            NotifyPoolGet(obj);
            return obj;
        }

        /// <summary>
        /// 호출부에서 prefab을 넘기지 않고, 인스턴스만 넘겨서 반환
        /// </summary>
        public void Release(GameObject obj)
        {
            if (obj == null)
            {
                return;
            }

            if (!obj.TryGetComponent<PoolToken>(out var token) || token == null)
            {
                KuLogger.LogWarning($"PoolManager: '{obj.name}'에 PoolToken이 없어 Destroy 합니다.");
                Destroy(obj);
                return;
            }

            if (token.PrefabKey == null)
            {
                KuLogger.LogWarning($"PoolManager: '{obj.name}'의 PrefabKey가 유효하지 않아 Destroy 합니다.");
                Destroy(obj);
                return;
            }

            if (!m_pools.TryGetValue(token.PrefabKey, out var pool) || pool == null)
            {
                KuLogger.LogWarning(
                    $"PoolManager: '{obj.name}'의 풀을 찾을 수 없어 Destroy 합니다. " +
                    $"(PrefabKey={token.PrefabKey.name})"
                );
                Destroy(obj);
                return;
            }

            pool.Release(obj);
        }

        public void ReleaseAllActiveGlobalObjects()
        {
            var tokens = FindObjectsByType<PoolToken>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

            for (int i = 0; i < tokens.Length; i++)
            {
                var token = tokens[i];

                if (token == null || !token.IsGlobal)
                {
                    continue;
                }

                Release(token.gameObject);
            }
        }

        private ObjectPool<GameObject> GetOrCreatePool(GameObject prefab, PoolData config = null)
        {
            if (m_pools.TryGetValue(prefab, out var existingPool))
            {
                if (config != null && config.Prewarm)
                {
                    Prewarm(existingPool, config.DefaultCapacity, prefab);
                }

                if (config != null)
                {
                    WarnIfPoolConfigChanged(prefab, config);
                    m_lastConfigByPrefab[prefab] = config;

                    if (config.IsGlobal)
                    {
                        m_globalPrefabs.Add(prefab);
                    }
                }

                return existingPool;
            }

            int capacity = config != null ? config.DefaultCapacity : k_defaultCapacity;
            int maxSize = config != null ? config.MaxSize : k_defaultMaxSize;
            bool isGlobal = config != null ? config.IsGlobal : m_globalPrefabs.Contains(prefab);

            Transform poolRoot = GetOrCreatePoolRoot(prefab, isGlobal);

            ObjectPool<GameObject> pool = null;
            pool = new ObjectPool<GameObject>(
                createFunc: () =>
                {
                    var obj = Instantiate(prefab, poolRoot);

                    if (!obj.TryGetComponent<PoolToken>(out var token) || token == null)
                    {
                        token = obj.AddComponent<PoolToken>();
                    }

                    token.Init(this, prefab, isGlobal);

                    obj.SetActive(false);
                    NotifyPoolCreate(obj);

                    return obj;
                },
                actionOnGet: (obj) =>
                {
                    if (obj == null)
                    {
                        return;
                    }

                    obj.transform.SetParent(null, false);
                    obj.SetActive(true);
                },
                actionOnRelease: (obj) =>
                {
                    if (obj == null)
                    {
                        return;
                    }

                    NotifyPoolRelease(obj);

                    if (m_poolRoots.TryGetValue(prefab, out var root) && root != null)
                    {
                        obj.transform.SetParent(root, false);
                    }

                    obj.SetActive(false);
                },
                actionOnDestroy: (obj) =>
                {
                    if (obj != null)
                    {
                        Destroy(obj);
                    }
                },
                collectionCheck: Application.isEditor,
                defaultCapacity: capacity,
                maxSize: maxSize
            );

            m_pools[prefab] = pool;

            if (config != null)
            {
                m_lastConfigByPrefab[prefab] = config;

                if (config.IsGlobal)
                {
                    m_globalPrefabs.Add(prefab);
                }

                if (config.Prewarm)
                {
                    Prewarm(pool, capacity, prefab);
                }
            }

            return pool;
        }

        /// <summary>
        /// 총량 기준 Prewarm. CountInactive가 아니라 CountAll 기준으로 맞춤.
        /// </summary>
        private void Prewarm(ObjectPool<GameObject> pool, int targetTotalCount, GameObject prefab)
        {
            if (pool == null)
            {
                return;
            }

            int needed = Mathf.Max(0, targetTotalCount - pool.CountAll);
            if (needed <= 0)
            {
                return;
            }

            Vector3 placePos = transform.position;
            if (m_poolRoots.TryGetValue(prefab, out Transform poolRoot) && poolRoot != null)
            {
                placePos = poolRoot.position;
            }

            var tempList = new List<GameObject>(needed);

            for (int i = 0; i < needed; i++)
            {
                GameObject obj = pool.Get();
                obj.transform.SetPositionAndRotation(placePos, Quaternion.identity);
                NotifyPoolGet(obj);
                tempList.Add(obj);
            }

            for (int i = 0; i < tempList.Count; i++)
            {
                pool.Release(tempList[i]);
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
                var prefab = pair.Key;
                var pool = pair.Value;

                if (m_globalPrefabs.Contains(prefab))
                {
                    continue;
                }

                if (pool.CountActive > 0)
                {
                    KuLogger.LogWarning(
                        $"PoolManager: '{prefab.name}' 풀 제거 시점에 아직 활성 오브젝트가 {pool.CountActive}개 남아 있습니다. " +
                        "이 객체들은 이후 Release 시 Destroy fallback 될 수 있습니다."
                    );
                }

                pool.Clear();
                (toRemove ??= new List<GameObject>()).Add(prefab);
            }

            if (toRemove == null)
            {
                return;
            }

            for (int i = 0; i < toRemove.Count; i++)
            {
                var prefab = toRemove[i];

                if (m_poolRoots.TryGetValue(prefab, out var root) && root != null)
                {
                    Destroy(root.gameObject);
                }

                m_poolRoots.Remove(prefab);
                m_pools.Remove(prefab);
                m_lastConfigByPrefab.Remove(prefab);
            }
        }

        private Transform GetOrCreatePoolRoot(GameObject prefab, bool isGlobal)
        {
            if (m_poolRoots.TryGetValue(prefab, out var existingRoot) && existingRoot != null)
            {
                return existingRoot;
            }

            var rootGO = new GameObject($"[PoolRoot] {prefab.name}");
            var root = rootGO.transform;

            if (isGlobal)
            {
                // PoolManager는 Singleton에서 DontDestroyOnLoad됨
                root.SetParent(transform, false);
            }

            m_poolRoots[prefab] = root;
            return root;
        }

        private void WarnIfPoolConfigChanged(GameObject prefab, PoolData newConfig)
        {
            if (!m_lastConfigByPrefab.TryGetValue(prefab, out var lastConfig) || lastConfig == null || lastConfig == newConfig)
            {
                return;
            }

            if (lastConfig.DefaultCapacity != newConfig.DefaultCapacity ||
                lastConfig.MaxSize != newConfig.MaxSize)
            {
                KuLogger.LogWarning(
                    $"PoolManager: Prefab '{prefab.name}'에 서로 다른 PoolData 설정이 들어왔습니다. " +
                    $"기존(DefaultCapacity={lastConfig.DefaultCapacity}, MaxSize={lastConfig.MaxSize}) / " +
                    $"신규(DefaultCapacity={newConfig.DefaultCapacity}, MaxSize={newConfig.MaxSize}). " +
                    "이미 생성된 풀의 용량 설정은 자동 재구성되지 않습니다."
                );
            }
        }

        private static void NotifyPoolCreate(GameObject obj)
        {
            if (obj == null)
            {
                return;
            }

            obj.GetComponentsInChildren(true, s_componentBuffer);
            for (int i = 0; i < s_componentBuffer.Count; i++)
            {
                if (s_componentBuffer[i] is IPoolable poolable)
                {
                    poolable.OnPoolCreate();
                }
            }
            s_componentBuffer.Clear();
        }

        private static void NotifyPoolGet(GameObject obj)
        {
            if (obj == null)
            {
                return;
            }

            obj.GetComponentsInChildren(true, s_componentBuffer);
            for (int i = 0; i < s_componentBuffer.Count; i++)
            {
                if (s_componentBuffer[i] is IPoolable poolable)
                {
                    poolable.OnPoolGet();
                }
            }
            s_componentBuffer.Clear();
        }

        private static void NotifyPoolRelease(GameObject obj)
        {
            if (obj == null)
            {
                return;
            }

            obj.GetComponentsInChildren(true, s_componentBuffer);
            for (int i = 0; i < s_componentBuffer.Count; i++)
            {
                if (s_componentBuffer[i] is IPoolable poolable)
                {
                    poolable.OnPoolRelease();
                }
            }
            s_componentBuffer.Clear();
        }
    }
}