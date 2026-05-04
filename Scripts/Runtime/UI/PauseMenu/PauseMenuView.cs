using UnityEngine;
namespace KuroAka
{
    public class PauseMenuView : MonoBehaviour
    {
        [SerializeField] private CrosshairUI m_previewCrosshairUI;
        public CrosshairUI PreviewCrosshairUI => m_previewCrosshairUI;
    }
}