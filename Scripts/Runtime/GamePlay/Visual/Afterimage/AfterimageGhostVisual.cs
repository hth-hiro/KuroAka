using System;

using UnityEngine;



namespace KuroAka

{

    public sealed class AfterimageGhostVisual : MonoBehaviour, IPoolable

    {

        [Serializable]

        private sealed class MeshSlot

        {

            [SerializeField] private MeshFilter m_meshFilter;

            [SerializeField] private MeshRenderer m_meshRenderer;



            public MeshFilter MeshFilter => m_meshFilter;

            public MeshRenderer MeshRenderer => m_meshRenderer;



            public void SetActive(bool isActive)

            {

                if (m_meshFilter != null)

                {

                    m_meshFilter.gameObject.SetActive(isActive);

                }

            }

        }



        private static readonly int s_baseColorId = Shader.PropertyToID("_BaseColor");



        [SerializeField] private MeshSlot[] m_meshSlots = Array.Empty<MeshSlot>();



        private MaterialPropertyBlock m_propertyBlock;

        private Mesh[] m_bakedMeshes;

        private float m_remainingLifetime;

        private float m_totalLifetime;

        private float m_initialAlpha;

        private Color m_tintColor;

        private GameplayTimeDomain m_timeDomain;

        private bool m_isActive;



        public void OnPoolCreate()

        {

            EnsureBakedMeshes();

        }



        public void OnPoolGet()

        {

            m_isActive = false;

            gameObject.SetActive(true);

        }



        public void OnPoolRelease()

        {

            m_isActive = false;

            ClearBakedMeshes();

            gameObject.SetActive(false);

        }



        public void Initialize(

            SkinnedMeshRenderer[] sources,

            AfterimageProfile profile,

            Vector3 position,

            Quaternion rotation)

        {

            if (profile == null || sources == null || sources.Length == 0)

            {

                ReleaseToPool();

                return;

            }



            EnsureBakedMeshes();

            transform.SetPositionAndRotation(position, rotation);



            m_totalLifetime = profile.Lifetime;

            m_remainingLifetime = m_totalLifetime;

            m_initialAlpha = profile.InitialAlpha;

            m_tintColor = profile.TintColor;

            m_timeDomain = profile.TimeDomain;



            int slotCount = m_meshSlots.Length;

            int bakeCount = Mathf.Min(slotCount, sources.Length);

            bool hasVisibleSlot = false;



            for (int i = 0; i < slotCount; i++)

            {

                bool useSlot = i < bakeCount && sources[i] != null;

                m_meshSlots[i].SetActive(useSlot);

                if (!useSlot)

                {

                    continue;

                }



                SkinnedMeshRenderer source = sources[i];

                Mesh bakedMesh = m_bakedMeshes[i];

                source.BakeMesh(bakedMesh);



                MeshFilter meshFilter = m_meshSlots[i].MeshFilter;

                MeshRenderer meshRenderer = m_meshSlots[i].MeshRenderer;

                meshFilter.sharedMesh = bakedMesh;



                Transform sourceTransform = source.transform;

                meshFilter.transform.SetPositionAndRotation(

                    sourceTransform.position,

                    sourceTransform.rotation);



                if (profile.GhostMaterial != null)

                {

                    meshRenderer.sharedMaterial = profile.GhostMaterial;

                }



                ApplyAlpha(meshRenderer);

                hasVisibleSlot = true;

            }



            m_isActive = hasVisibleSlot;

            if (!m_isActive)

            {

                ReleaseToPool();

            }

        }



        private void Update()

        {

            if (!m_isActive)

            {

                return;

            }



            float deltaTime = GameplayTime.GetDeltaTime(m_timeDomain);

            m_remainingLifetime -= deltaTime;

            if (m_remainingLifetime <= 0f)

            {

                ReleaseToPool();

                return;

            }



            int slotCount = m_meshSlots.Length;

            for (int i = 0; i < slotCount; i++)

            {

                MeshRenderer meshRenderer = m_meshSlots[i].MeshRenderer;

                if (meshRenderer == null || !meshRenderer.gameObject.activeInHierarchy)

                {

                    continue;

                }



                ApplyAlpha(meshRenderer);

            }

        }



        private void ApplyAlpha(MeshRenderer meshRenderer)

        {

            float fadeT = m_remainingLifetime / m_totalLifetime;

            Color baseColor = m_tintColor;

            baseColor.a = m_initialAlpha * fadeT;

            MaterialPropertyBlock propertyBlock = GetPropertyBlock();

            meshRenderer.GetPropertyBlock(propertyBlock);

            propertyBlock.SetColor(s_baseColorId, baseColor);

            meshRenderer.SetPropertyBlock(propertyBlock);

        }



        private MaterialPropertyBlock GetPropertyBlock()

        {

            if (m_propertyBlock == null)

            {

                m_propertyBlock = new MaterialPropertyBlock();

            }

            return m_propertyBlock;

        }



        private void EnsureBakedMeshes()

        {

            int slotCount = m_meshSlots.Length;

            if (slotCount <= 0)

            {

                return;

            }



            if (m_bakedMeshes == null || m_bakedMeshes.Length != slotCount)

            {

                m_bakedMeshes = new Mesh[slotCount];

            }



            for (int i = 0; i < slotCount; i++)

            {

                if (m_bakedMeshes[i] == null)

                {

                    m_bakedMeshes[i] = new Mesh();

                    m_bakedMeshes[i].MarkDynamic();

                }

            }

        }



        private void ClearBakedMeshes()

        {

            if (m_bakedMeshes == null)

            {

                return;

            }



            for (int i = 0; i < m_bakedMeshes.Length; i++)

            {

                if (m_bakedMeshes[i] != null)

                {

                    m_bakedMeshes[i].Clear();

                }

            }



            int slotCount = m_meshSlots.Length;

            for (int i = 0; i < slotCount; i++)

            {

                m_meshSlots[i].SetActive(false);

            }

        }



        private void ReleaseToPool()

        {

            m_isActive = false;

            App.PoolManager.Release(gameObject);

        }

    }

}


