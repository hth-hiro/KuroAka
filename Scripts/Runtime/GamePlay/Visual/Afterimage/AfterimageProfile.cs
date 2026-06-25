using System;
using UnityEngine;

namespace KuroAka
{
    [Serializable]
    public sealed class AfterimageProfile
    {
        [SerializeField] private float m_lifetime = 0.35f;
        [SerializeField] private float m_spawnInterval = 0.06f;
        [SerializeField] private float m_initialAlpha = 0.65f;
        [SerializeField] private Color m_tintColor = Color.white;
        [SerializeField] private int m_maxActiveGhosts = 8;
        [SerializeField] private GameplayTimeDomain m_timeDomain = GameplayTimeDomain.Enemy;
        [SerializeField] private Material m_ghostMaterial;

        public float Lifetime => Mathf.Max(0.05f, m_lifetime);
        public float SpawnInterval => Mathf.Max(0.01f, m_spawnInterval);
        public float InitialAlpha => Mathf.Clamp01(m_initialAlpha);
        public Color TintColor => m_tintColor;
        public int MaxActiveGhosts => Mathf.Max(1, m_maxActiveGhosts);
        public GameplayTimeDomain TimeDomain => m_timeDomain;
        public Material GhostMaterial => m_ghostMaterial;
    }
}
