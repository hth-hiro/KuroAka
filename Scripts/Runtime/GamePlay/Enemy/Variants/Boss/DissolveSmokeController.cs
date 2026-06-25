using UnityEngine;
using UnityEngine.VFX;

namespace KuroAka
{
    public class DissolveSmokeController : MonoBehaviour
    {
        public Renderer m_renderer1;
        public Renderer m_renderer2;
        public Material m_material1;
        public Material m_material2;
        public VisualEffect m_visualEffect;
        // The progress of the dissolve effect, ranging from 0 to 1
        [Range(0f, 1f)]
        public float m_progress;

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            m_material1 = m_renderer1.material;
            m_material2 = m_renderer2.material;
        }

        // Update is called once per frame
        void Update()
        {
            m_material1.SetFloat("_DissolveAmount", 3 * m_progress);
            m_material2.SetFloat("_DissolveAmount", 3 * m_progress);
            m_visualEffect.SetFloat("KillRadius", 3 * m_progress);
        }
    }
}