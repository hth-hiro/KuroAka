using System.Collections.Generic;

using UnityEngine;



namespace KuroAka

{

    public sealed class AfterimageEmitter : MonoBehaviour

    {

        [SerializeField] private Transform m_visualRoot;

        [SerializeField] private GameObject m_ghostPrefab;

        [SerializeField] private AfterimageProfile m_profile;



        private readonly List<AfterimageGhostVisual> m_activeGhosts = new List<AfterimageGhostVisual>(8);

        private SkinnedMeshRenderer[] m_skinnedMeshRenderers;

        private AfterimageProfile m_sessionProfile;

        private float m_lastSpawnTime;

        private bool m_isSessionActive;



        private void Awake()

        {

            CacheVisualRenderers();

        }



        public void BeginSession()

        {

            BeginSession(m_profile);

        }



        public void BeginSession(AfterimageProfile profile)

        {

            if (profile == null || m_ghostPrefab == null || !HasBakeSources())

            {

                m_isSessionActive = false;

                return;

            }



            m_sessionProfile = profile;

            m_isSessionActive = true;

            m_lastSpawnTime = -profile.SpawnInterval;

        }



        public void EndSession()

        {

            m_isSessionActive = false;

            m_sessionProfile = null;

        }



        public void TryEmit(Vector3 position, Quaternion rotation)

        {

            if (!m_isSessionActive || m_sessionProfile == null)

            {

                return;

            }



            float now = GameplayTime.GetTime(m_sessionProfile.TimeDomain);

            if (now - m_lastSpawnTime < m_sessionProfile.SpawnInterval)

            {

                return;

            }



            if (!SpawnSnapshot(m_sessionProfile, position, rotation))

            {

                return;

            }



            m_lastSpawnTime = now;

        }



        public bool SpawnSnapshot(Vector3 position, Quaternion rotation)

        {

            if (m_sessionProfile == null)

            {

                return false;

            }



            return SpawnSnapshot(m_sessionProfile, position, rotation);

        }



        public bool SpawnSnapshot(AfterimageProfile profile, Vector3 position, Quaternion rotation)

        {

            if (profile == null || m_ghostPrefab == null || !HasBakeSources())

            {

                return false;

            }



            PruneReleasedGhosts();

            if (m_activeGhosts.Count >= profile.MaxActiveGhosts)

            {

                return false;

            }



            GameObject ghostObject = App.PoolManager.Get(m_ghostPrefab, position, rotation);

            AfterimageGhostVisual ghostVisual = ghostObject.GetComponent<AfterimageGhostVisual>();

            if (ghostVisual == null)

            {

                App.PoolManager.Release(ghostObject);

                return false;

            }



            ghostVisual.Initialize(m_skinnedMeshRenderers, profile, position, rotation);

            m_activeGhosts.Add(ghostVisual);

            return true;

        }



        private void CacheVisualRenderers()

        {

            if (m_visualRoot == null)

            {

                m_skinnedMeshRenderers = System.Array.Empty<SkinnedMeshRenderer>();

                return;

            }



            m_skinnedMeshRenderers = m_visualRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);

        }



        private bool HasBakeSources()

        {

            return m_skinnedMeshRenderers.Length > 0;

        }



        private void PruneReleasedGhosts()

        {

            for (int i = m_activeGhosts.Count - 1; i >= 0; i--)

            {

                AfterimageGhostVisual ghost = m_activeGhosts[i];

                if (ghost == null || !ghost.gameObject.activeInHierarchy)

                {

                    m_activeGhosts.RemoveAt(i);

                }

            }

        }

    }

}


