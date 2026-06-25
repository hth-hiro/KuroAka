using System;
using UnityEngine;
using UnityEngine.Events;

namespace KuroAka
{
    [Serializable]
    public sealed class BossPatternPresentationSlot
    {
        [SerializeField] private UnityEvent m_onPlay;
        [SerializeField] private GameObject m_vfxPrefab;
        [SerializeField] private Transform m_vfxSpawnPoint;
        [SerializeField] private AudioClip m_sfx;
        [Range(0f, 1f)]
        [SerializeField] private float m_sfxVolume = 1f;

        public void Play(Component owner)
        {
            if (owner == null)
            {
                return;
            }

            m_onPlay?.Invoke();

            Transform anchor = m_vfxSpawnPoint != null ? m_vfxSpawnPoint : owner.transform;
            if (m_vfxPrefab != null)
            {
                App.PoolManager.Get(m_vfxPrefab, anchor.position, anchor.rotation);
            }

            if (m_sfx != null)
            {
                AudioSource.PlayClipAtPoint(m_sfx, anchor.position, Mathf.Clamp01(m_sfxVolume));
            }
        }
    }
}

