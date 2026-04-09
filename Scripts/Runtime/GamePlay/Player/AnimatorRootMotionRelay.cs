using UnityEngine;

namespace KuroAka
{
    [RequireComponent(typeof(Animator))]
    public class AnimatorRootMotionRelay : MonoBehaviour
    {
        [SerializeField] private PlayerController m_playerController;

        private Animator m_animator;

        private void Awake()
        {
            m_animator = GetComponent<Animator>();
        }

        public void Bind(PlayerController controller)
        {
            m_playerController = controller;
        }

        private void OnAnimatorMove()
        {
            m_playerController.HandleAnimatorMove(m_animator);
        }
    }
}