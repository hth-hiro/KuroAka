using UnityEngine;
using UnityEngine.InputSystem;

namespace KuroAka
{
    public class StageRankDebugController : MonoBehaviour
    {
        [SerializeField] private StageRankGameplayBinder m_rankBinder;

        private void Awake()
        {
            if (m_rankBinder == null)
            {
                m_rankBinder = GetComponent<StageRankGameplayBinder>();
            }
        }

        private void Update()
        {
            if (m_rankBinder == null)
            {
                return;
            }

            if (Keyboard.current.f8Key.wasPressedThisFrame)
            {
                m_rankBinder.CompleteStage();
                return;
            }

            if (Keyboard.current.f9Key.wasPressedThisFrame)
            {
                m_rankBinder.FailStage();
            }
        }
    }
}