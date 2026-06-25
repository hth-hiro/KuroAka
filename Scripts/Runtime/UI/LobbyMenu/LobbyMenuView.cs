using UnityEngine;
using UnityEngine.UI;

namespace KuroAka
{
    public class LobbyMenuView : MonoBehaviour
    {
        [SerializeField] private GameObject m_lobbyContentRoot;
        [SerializeField] private Button m_tradeButton;
        [SerializeField] private Button m_weaponUpgradeButton;
        [SerializeField] private Button m_trainingButton;
        [SerializeField] private Button m_dialogueButton;
        [SerializeField] private Button m_stageSelectButton;
        [SerializeField] private Button m_enemyProfileButton;
        [SerializeField] private GameObject m_tradePanel;
        [SerializeField] private GameObject m_weaponUpgradePanel;
        [SerializeField] private GameObject m_dialoguePanel;
        [SerializeField] private GameObject m_stageSelectPanel;
        [SerializeField] private GameObject m_enemyProfilePanel;
        [SerializeField] private Button m_sharedCloseButton;

        public GameObject LobbyContentRoot
        {
            get { return m_lobbyContentRoot; }
        }

        public Button TradeButton
        {
            get { return m_tradeButton; }
        }

        public Button WeaponUpgradeButton
        {
            get { return m_weaponUpgradeButton; }
        }

        public Button TrainingButton
        {
            get { return m_trainingButton; }
        }

        public Button DialogueButton
        {
            get { return m_dialogueButton; }
        }

        public Button StageSelectButton
        {
            get { return m_stageSelectButton; }
        }

        public Button EnemyProfileButton
        {
            get { return m_enemyProfileButton; }
        }

        public GameObject TradePanel
        {
            get { return m_tradePanel; }
        }

        public GameObject WeaponUpgradePanel
        {
            get { return m_weaponUpgradePanel; }
        }

        public GameObject DialoguePanel
        {
            get { return m_dialoguePanel; }
        }

        public GameObject StageSelectPanel
        {
            get { return m_stageSelectPanel; }
        }

        public GameObject EnemyProfilePanel
        {
            get { return m_enemyProfilePanel; }
        }

        public Button SharedCloseButton
        {
            get { return m_sharedCloseButton; }
        }

        public bool HasRequiredReferences()
        {
            return m_lobbyContentRoot != null
                && m_tradeButton != null
                && m_weaponUpgradeButton != null
                && m_trainingButton != null
                && m_dialogueButton != null
                && m_stageSelectButton != null
                && m_enemyProfileButton != null
                && m_tradePanel != null
                && m_weaponUpgradePanel != null
                && m_dialoguePanel != null
                && m_stageSelectPanel != null
                && m_enemyProfilePanel != null
                && m_sharedCloseButton != null;
        }

        public void LogMissingReferences()
        {
            LogMissingReference(m_lobbyContentRoot, "LobbyContentRoot");
            LogMissingReference(m_tradeButton, "TradeButton");
            LogMissingReference(m_weaponUpgradeButton, "WeaponUpgradeButton");
            LogMissingReference(m_trainingButton, "TrainingButton");
            LogMissingReference(m_dialogueButton, "DialogueButton");
            LogMissingReference(m_stageSelectButton, "StageSelectButton");
            LogMissingReference(m_enemyProfileButton, "EnemyProfileButton");
            LogMissingReference(m_tradePanel, "TradePanel");
            LogMissingReference(m_weaponUpgradePanel, "WeaponUpgradePanel");
            LogMissingReference(m_dialoguePanel, "DialoguePanel");
            LogMissingReference(m_stageSelectPanel, "StageSelectPanel");
            LogMissingReference(m_enemyProfilePanel, "EnemyProfilePanel");
            LogMissingReference(m_sharedCloseButton, "SharedCloseButton");
        }

        private void LogMissingReference(Object targetObject, string referenceName)
        {
            if (targetObject != null)
            {
                return;
            }

            KuLogger.LogWarning(string.Format("LobbyMenuView: {0} is missing.", referenceName));
        }
    }
}
