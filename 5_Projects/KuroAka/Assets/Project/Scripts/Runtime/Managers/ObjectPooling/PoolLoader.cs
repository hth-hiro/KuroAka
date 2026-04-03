using UnityEngine;
using System.Collections.Generic;

namespace KuroAka
{
    public class PoolLoader : MonoBehaviour
    {
        [Header("현재 씬에서 사용할 풀 목록")]
        [SerializeField] private List<PoolData> m_scenePoolConfigs = new();

        private void Awake()
        {
            // 씬 시작 초기에 풀 구성을 적용해서, 다른 Start 로직보다 먼저 준비되게 함.
            // 싱글톤이 아직 초기화되지 않았으면 씬에 존재하는 PoolManager를 한번 찾아봄.
            var manager = PoolManager.IsInitialized ? PoolManager.Instance : FindFirstObjectByType<PoolManager>();

            if (manager == null)
            {
                KuLogger.LogWarning("PoolManager가 씬에 존재하지 않습니다.");
                return;
            }

            manager.SetupScenePools(m_scenePoolConfigs);
        }
    }
}