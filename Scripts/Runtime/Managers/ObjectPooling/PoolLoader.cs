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
            App.PoolManager.SetupScenePools(m_scenePoolConfigs);
        }
    }
}