using UnityEngine;

namespace KuroAka
{
    public class SaveDataManager : MonoBehaviour
    {
        private const string k_fallbackBossSkillIdPrefix = "boss-skill-";

        [Header("Definitions")]
        [SerializeField] private WeaponUpgradeDefinitionDatabase m_definitionDatabase;

        [Header("Shop")]
        [SerializeField] private int m_shopItemMaxStackCount = 99;

        [Header("Demo")]
        [SerializeField] private bool m_applyDemoCurrencies = true;
        [SerializeField] private int m_demoWeaponUpgradeCurrencyAmount = 99999;
        [SerializeField] private int m_demoShopCurrencyAmount = 99999;

        private SaveData m_currentData;
        private SaveDataSaveService m_saveDataSaveService;
        private SaveSlotSaveService m_saveSlotSaveService;
        private CurrencyManager m_currencyManager;
        private WeaponUpgradeManager m_weaponUpgradeManager;
        private ShopInventoryManager m_shopInventoryManager;
        private bool m_isInitialized;
        private float m_lastPlayTimeCommitRealtime;

        public SaveData CurrentData
        {
            get
            {
                InitializeIfNeeded();

                if (m_currentData == null)
                {
                    m_currentData = new SaveData();
                }

                return m_currentData;
            }
        }

        public WeaponUpgradeDefinitionDatabase DefinitionDatabase
        {
            get { return m_definitionDatabase; }
        }

        public CurrencyManager CurrencyManager
        {
            get
            {
                InitializeIfNeeded();
                return m_currencyManager;
            }
        }

        public WeaponUpgradeManager WeaponUpgradeManager
        {
            get
            {
                InitializeIfNeeded();
                return m_weaponUpgradeManager;
            }
        }

        public ShopInventoryManager ShopInventoryManager
        {
            get
            {
                InitializeIfNeeded();
                return m_shopInventoryManager;
            }
        }

        private void Awake()
        {
            InitializeIfNeeded();
            Load();
        }

        private void OnEnable()
        {
            Damageable.OnDamageApplied += HandleDamageApplied;
            GameStateManager.StateChanged += HandleGameStateChanged;
        }

        private void OnDisable()
        {
            Damageable.OnDamageApplied -= HandleDamageApplied;
            GameStateManager.StateChanged -= HandleGameStateChanged;
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused)
            {
                Save();
            }
        }

        private void OnApplicationQuit()
        {
            Save();
        }

        public void Load()
        {
            InitializeIfNeeded();
            m_currentData = LoadSaveData(GetTargetSlotIndex());
            EnsureDataIntegrity();
            if (ApplyDemoCurrencies())
            {
                SaveCurrentData();
            }

            ResetPlayTimeTracking();
        }

        public void Save()
        {
            InitializeIfNeeded();
            CommitPendingPlayTime();
            EnsureDataIntegrity();
            SaveCurrentData();
        }

        public void ResetToDefault()
        {
            InitializeIfNeeded();
            m_currentData = new SaveData();
            EnsureDataIntegrity();
            SaveCurrentData();
            ResetPlayTimeTracking();
        }

        public void ApplyRewards(CurrencyRewardData[] rewards)
        {
            if (rewards == null || rewards.Length == 0)
            {
                return;
            }

            for (int i = 0; i < rewards.Length; i++)
            {
                CurrencyRewardData reward = rewards[i];
                if (reward == null || reward.Amount <= 0)
                {
                    continue;
                }

                CurrencyManager.Add(reward.CurrencyType, reward.Amount);
            }

            Save();
        }

        public bool RecordBossRewardSkill(string skillId)
        {
            InitializeIfNeeded();

            if (!CurrentData.PlayRecord.AddUnlockedBossSkill(skillId))
            {
                return false;
            }

            Save();
            return true;
        }

        private void InitializeIfNeeded()
        {
            if (m_isInitialized)
            {
                return;
            }

            m_saveDataSaveService = new SaveDataSaveService();
            m_saveSlotSaveService = new SaveSlotSaveService();
            m_currencyManager = new CurrencyManager(this);
            m_weaponUpgradeManager = new WeaponUpgradeManager(this, m_currencyManager);
            m_shopInventoryManager = new ShopInventoryManager(this, m_currencyManager, m_shopItemMaxStackCount);
            m_lastPlayTimeCommitRealtime = Time.realtimeSinceStartup;
            m_isInitialized = true;
        }

        private void EnsureDataIntegrity()
        {
            SaveData currentData = CurrentData;
            currentData.Version = currentData.Version;
            currentData.ProfileName = currentData.ProfileName;
            currentData.CreatedAtTicksUtc = currentData.CreatedAtTicksUtc;
            currentData.TotalPlayTimeSeconds = currentData.TotalPlayTimeSeconds;
            currentData.PlayRecord = currentData.PlayRecord;
            currentData.PlayRecord.TotalPlayTimeSeconds = currentData.PlayRecord.TotalPlayTimeSeconds;
            currentData.Wallet = currentData.Wallet;
            currentData.WeaponUpgrade = currentData.WeaponUpgrade;
            currentData.StageProgress = currentData.StageProgress;
            currentData.ShopInventory = currentData.ShopInventory;
            currentData.Wallet.CurrencyA = currentData.Wallet.CurrencyA;
            currentData.Wallet.CurrencyB = currentData.Wallet.CurrencyB;
            currentData.StageProgress.CurrentStageId = currentData.StageProgress.CurrentStageId;
            m_weaponUpgradeManager.EnsureAllEntries();
            m_shopInventoryManager.EnsureDataIntegrity();
        }

        private bool ApplyDemoCurrencies()
        {
            if (!m_applyDemoCurrencies)
            {
                return false;
            }

            int normalizedWeaponUpgradeCurrencyAmount = Mathf.Max(0, m_demoWeaponUpgradeCurrencyAmount);
            int normalizedShopCurrencyAmount = Mathf.Max(0, m_demoShopCurrencyAmount);
            bool hasChanged = false;

            if (m_currencyManager.GetAmount(CurrencyType.WeaponUpgradeCurrency) != normalizedWeaponUpgradeCurrencyAmount)
            {
                m_currencyManager.SetAmount(CurrencyType.WeaponUpgradeCurrency, normalizedWeaponUpgradeCurrencyAmount);
                hasChanged = true;
            }

            if (m_currencyManager.GetAmount(CurrencyType.ShopCurrency) != normalizedShopCurrencyAmount)
            {
                m_currencyManager.SetAmount(CurrencyType.ShopCurrency, normalizedShopCurrencyAmount);
                hasChanged = true;
            }

            return hasChanged;
        }

        private void HandleDamageApplied(Damageable.DamageAppliedInfo info)
        {
            if (!info.Killed || info.Target == null)
            {
                return;
            }

            EnemyController enemyController = info.Target.GetComponentInParent<EnemyController>();
            if (enemyController == null || !enemyController.IsBossMode())
            {
                return;
            }

            string bossId = ResolveBossId(enemyController);
            if (string.IsNullOrEmpty(bossId))
            {
                return;
            }

            if (!CurrentData.PlayRecord.AddDefeatedBoss(bossId))
            {
                return;
            }

            CurrentData.PlayRecord.AddUnlockedBossSkill(GetFallbackBossSkillId(bossId));
            Save();
        }

        private void HandleGameStateChanged(GameState previousState, GameState currentState)
        {
            if (currentState == GameState.Clear || currentState == GameState.Result)
            {
                Save();
            }
        }

        private SaveData LoadSaveData(int slotIndex)
        {
            if (slotIndex > 0)
            {
                return m_saveSlotSaveService.Load(slotIndex);
            }

            return m_saveDataSaveService.Load();
        }

        private void SaveCurrentData()
        {
            int targetSlotIndex = GetTargetSlotIndex();
            if (targetSlotIndex > 0)
            {
                m_saveSlotSaveService.Save(targetSlotIndex, CurrentData);
                return;
            }

            m_saveDataSaveService.Save(CurrentData);
        }

        private int GetTargetSlotIndex()
        {
            return SaveSlotSelectionState.HasActiveSlot ? SaveSlotSelectionState.ActiveSlotIndex : 0;
        }

        private void CommitPendingPlayTime()
        {
            float currentRealtime = Time.realtimeSinceStartup;
            float elapsedSeconds = Mathf.Max(0f, currentRealtime - m_lastPlayTimeCommitRealtime);
            int elapsedWholeSeconds = Mathf.FloorToInt(elapsedSeconds);
            if (elapsedWholeSeconds <= 0)
            {
                return;
            }

            CurrentData.TotalPlayTimeSeconds += elapsedWholeSeconds;
            m_lastPlayTimeCommitRealtime = currentRealtime;
        }

        private void ResetPlayTimeTracking()
        {
            m_lastPlayTimeCommitRealtime = Time.realtimeSinceStartup;
        }

        private string ResolveBossId(EnemyController enemyController)
        {
            if (enemyController == null)
            {
                return string.Empty;
            }

            string currentStageId = App.StageTransitionManager != null ? App.StageTransitionManager.CurrentStageId : string.Empty;
            if (!string.IsNullOrWhiteSpace(currentStageId))
            {
                return currentStageId.Trim();
            }

            string bossName = enemyController.gameObject.name;
            return string.IsNullOrWhiteSpace(bossName) ? string.Empty : bossName.Trim();
        }

        private string GetFallbackBossSkillId(string bossId)
        {
            return string.IsNullOrWhiteSpace(bossId) ? string.Empty : k_fallbackBossSkillIdPrefix + bossId.Trim();
        }
    }
}
