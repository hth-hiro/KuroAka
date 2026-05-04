using UnityEngine;

namespace KuroAka
{
    [RequireComponent(typeof(EnemyController))]
    public sealed class StageMonsterTracker : MonoBehaviour
    {
        [SerializeField] private EnemyController m_enemyController;
        [SerializeField] private bool m_countsForStageClear = true;

        private bool m_isRegistered;
        private bool m_pendingRegistration;

        public EnemyController EnemyController => m_enemyController;
        public bool CountsForStageClear => m_countsForStageClear;

        private void Awake()
        {
            m_enemyController = GetComponent<EnemyController>();
        }

        private void OnEnable()
        {
            if (!m_countsForStageClear)
            {
                return;
            }

            TryRegister();
        }

        private void Start()
        {
            if (m_pendingRegistration)
            {
                TryRegister();
            }
        }

        private void OnDisable()
        {
            if (!m_isRegistered)
            {
                m_pendingRegistration = false;
                return;
            }

            StageStateService.UnregisterMonster(this);
            m_isRegistered = false;
            m_pendingRegistration = false;
        }

        private void TryRegister()
        {
            if (m_isRegistered)
            {
                return;
            }

            if (!StageStateService.HasManager)
            {
                m_pendingRegistration = true;
                return;
            }

            if (StageStateService.RegisterMonster(this))
            {
                m_isRegistered = true;
                m_pendingRegistration = false;
                return;
            }

            m_pendingRegistration = false;
        }
    }
}
