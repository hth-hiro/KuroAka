using UnityEngine;

namespace KuroAka
{
    public class CenterSpreadLayout : MonoBehaviour
    {
        [SerializeField] private RectTransform[] items;
        [SerializeField] private float spacing = 100f;

        private void Start()
        {
            ApplyLayout();
        }

        private void OnValidate()
        {
            ApplyLayout();
        }

        private void ApplyLayout()
        {
            if (items == null || items.Length != 4)
                return;

            for (int i = 0; i < items.Length; i++)
            {
                float x = (i - 1.5f) * spacing;
                items[i].anchoredPosition = new Vector2(x, items[i].anchoredPosition.y);
            }
        }
    }
}
