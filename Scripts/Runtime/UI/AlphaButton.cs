using UnityEngine;
using UnityEngine.UI;

namespace KuroAka
{
    public class AlphaButton : MonoBehaviour
    {
        [Range(0f, 1f)]
        public float m_alphaThreshold = 0.5f; // 0.5면 알파값이 50% 이상인 곳만 클릭됨

        private void Awake()
        {
            Image image = GetComponent<Image>();
            if (image != null && image.sprite != null)
            {
                try
                {
                    image.alphaHitTestMinimumThreshold = m_alphaThreshold;
                }
                catch (System.InvalidOperationException m_error)
                {
                    KuLogger.LogError($"{gameObject.name}: 스프라이트 설정에서 'Read/Write'를 켜주세요\n{m_error.Message}");
                }
            }
        }
    }
}
