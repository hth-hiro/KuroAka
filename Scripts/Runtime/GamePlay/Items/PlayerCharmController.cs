using System;
using UnityEngine;

namespace KuroAka
{
    [RequireComponent(typeof(Health))]
    [RequireComponent(typeof(FPSPlayerMovement))]
    [RequireComponent(typeof(FPSPlayerCombat))]
    public sealed class PlayerCharmController : MonoBehaviour, IPlayerCharmReadModel
    {
        public const int SlotCount = 3;

        private static PlayerCharmController s_instance;

        [SerializeField] private float m_sharedCooldownSeconds = 0.5f;
        [SerializeField] private CharmConfig[] m_slotConfigs = new CharmConfig[SlotCount];

        private Health m_health;
        private FPSPlayerMovement m_movement;
        private FPSPlayerCombat m_combat;
        private ICharmInventory m_inventory;

        private bool m_isSharedUseLocked;
        private float m_sharedUseReadyTime;
        private float m_sharedUseDuration;
        private bool m_isSwiftBuffActive;
        private float m_swiftBuffEndTime;
        private bool m_isRapidAttackBuffActive;
        private float m_rapidAttackBuffEndTime;
        private int m_lastUsedSlotIndex = -1;

        public static PlayerCharmController Instance
        {
            get { return s_instance; }
        }

        public event Action OnCharmStateChanged;

        int IPlayerCharmReadModel.SlotCount
        {
            get { return SlotCount; }
        }

        public int LastUsedSlotIndex
        {
            get { return m_lastUsedSlotIndex; }
        }

        public bool IsSharedUseLocked
        {
            get { return m_isSharedUseLocked; }
        }

        public float SharedUseRemainingSeconds
        {
            get
            {
                if (!m_isSharedUseLocked)
                {
                    return 0f;
                }

                return Mathf.Max(0f, m_sharedUseReadyTime - Time.time);
            }
        }

        public float SharedUseDurationSeconds
        {
            get { return m_sharedUseDuration; }
        }

        private void Awake()
        {
            m_health = GetComponent<Health>();
            m_movement = GetComponent<FPSPlayerMovement>();
            m_combat = GetComponent<FPSPlayerCombat>();
            m_inventory = new StubCharmInventory();
            EnsureDefaultSlotConfigs();
            s_instance = this;
            TryBindSavedShopInventory();
        }

        private void OnDestroy()
        {
            if (s_instance == this)
            {
                s_instance = null;
            }
        }

        private void OnEnable()
        {
            TryBindSavedShopInventory();
            PlayerController playerController = GetComponent<PlayerController>();
            if (playerController != null)
            {
                playerController.OnDied += HandlePlayerDied;
            }
        }

        private void OnDisable()
        {
            PlayerController playerController = GetComponent<PlayerController>();
            if (playerController != null)
            {
                playerController.OnDied -= HandlePlayerDied;
            }

            ResetRuntimeState();
        }

        private void Update()
        {
            bool isStateChanged = false;

            if (m_isSharedUseLocked && Time.time >= m_sharedUseReadyTime)
            {
                m_isSharedUseLocked = false;
                isStateChanged = true;
            }

            if (m_isSwiftBuffActive && Time.time >= m_swiftBuffEndTime)
            {
                m_isSwiftBuffActive = false;
                m_movement.SetCharmMoveSpeedMultiplier(1f);
                isStateChanged = true;
            }

            if (m_isRapidAttackBuffActive && Time.time >= m_rapidAttackBuffEndTime)
            {
                m_isRapidAttackBuffActive = false;
                m_combat.SetCharmAttackSpeedMultiplier(1f);
                isStateChanged = true;
            }

            if (isStateChanged)
            {
                NotifyStateChanged();
            }
        }

        public void SetInventory(ICharmInventory inventory)
        {
            m_inventory = inventory ?? new StubCharmInventory();
            NotifyStateChanged();
        }

        public CharmId GetSlotCharmId(int slotIndex)
        {
            ShopItem equippedShopItem = GetEquippedShopItem(slotIndex);
            if (equippedShopItem != null && equippedShopItem.EffectType != ShopItemEffectType.None)
            {
                return MapShopItemEffectToCharmId(equippedShopItem.EffectType);
            }

            CharmConfig config = GetSlotConfig(slotIndex);
            if (config == null)
            {
                return CharmId.Heal;
            }

            return config.Id;
        }

        public int GetSlotCount(int slotIndex)
        {
            if (m_inventory == null)
            {
                return 0;
            }

            return m_inventory.GetSlotCount(slotIndex);
        }

        public bool TryGetSlotShopItem(int slotIndex, out ShopItem shopItem)
        {
            shopItem = null;
            if (slotIndex < 0 || slotIndex >= SlotCount)
            {
                return false;
            }

            shopItem = GetEquippedShopItem(slotIndex);
            return shopItem != null;
        }

        public bool IsBuffActive(CharmId charmId)
        {
            if (charmId == CharmId.Swift)
            {
                return m_isSwiftBuffActive;
            }

            if (charmId == CharmId.RapidAttack)
            {
                return m_isRapidAttackBuffActive;
            }

            return false;
        }

        public float GetBuffRemainingSeconds(CharmId charmId)
        {
            if (charmId == CharmId.Swift && m_isSwiftBuffActive)
            {
                return Mathf.Max(0f, m_swiftBuffEndTime - Time.time);
            }

            if (charmId == CharmId.RapidAttack && m_isRapidAttackBuffActive)
            {
                return Mathf.Max(0f, m_rapidAttackBuffEndTime - Time.time);
            }

            return 0f;
        }

        public bool TryUse(int slotIndex, out CharmId charmId)
        {
            charmId = CharmId.Heal;
            if (slotIndex < 0 || slotIndex >= SlotCount || m_isSharedUseLocked || !m_health.IsAlive)
            {
                return false;
            }

            ShopItem equippedShopItem = GetEquippedShopItem(slotIndex);
            CharmConfig config = equippedShopItem == null ? GetSlotConfig(slotIndex) : null;
            if (equippedShopItem == null && config == null)
            {
                return false;
            }

            if (m_inventory == null || !m_inventory.TryConsume(slotIndex))
            {
                return false;
            }

            if (equippedShopItem != null && equippedShopItem.EffectType != ShopItemEffectType.None)
            {
                charmId = MapShopItemEffectToCharmId(equippedShopItem.EffectType);
                ApplyEffect(equippedShopItem);
                BeginSharedUseLock(m_sharedCooldownSeconds);
                m_lastUsedSlotIndex = slotIndex;
                NotifyStateChanged();
                return true;
            }

            charmId = config.Id;
            ApplyEffect(config);
            BeginSharedUseLock(m_sharedCooldownSeconds);
            m_lastUsedSlotIndex = slotIndex;
            NotifyStateChanged();
            return true;
        }

        private ShopItem GetEquippedShopItem(int slotIndex)
        {
            ICharmSlotItemProvider slotItemProvider = m_inventory as ICharmSlotItemProvider;
            if (slotItemProvider == null)
            {
                return null;
            }

            ShopItem shopItem;
            return slotItemProvider.TryGetSlotItem(slotIndex, out shopItem) ? shopItem : null;
        }

        private CharmId MapShopItemEffectToCharmId(ShopItemEffectType effectType)
        {
            switch (effectType)
            {
                case ShopItemEffectType.MoveSpeedMultiplier:
                    return CharmId.Swift;

                case ShopItemEffectType.AttackSpeedMultiplier:
                    return CharmId.RapidAttack;

                case ShopItemEffectType.Heal:
                default:
                    return CharmId.Heal;
            }
        }

        private void ApplyEffect(ShopItem shopItem)
        {
            switch (shopItem.EffectType)
            {
                case ShopItemEffectType.Heal:
                    m_health.ApplyHeal(shopItem.EffectValue);
                    break;

                case ShopItemEffectType.MoveSpeedMultiplier:
                    m_isSwiftBuffActive = true;
                    m_swiftBuffEndTime = Time.time + Mathf.Max(0f, shopItem.EffectDuration);
                    m_movement.SetCharmMoveSpeedMultiplier(Mathf.Max(1f, shopItem.EffectValue));
                    break;

                case ShopItemEffectType.AttackSpeedMultiplier:
                    m_isRapidAttackBuffActive = true;
                    m_rapidAttackBuffEndTime = Time.time + Mathf.Max(0f, shopItem.EffectDuration);
                    m_combat.SetCharmAttackSpeedMultiplier(Mathf.Max(1f, shopItem.EffectValue));
                    break;
            }
        }

        private void ApplyEffect(CharmConfig config)
        {
            switch (config.Id)
            {
                case CharmId.Heal:
                    m_health.ApplyHeal(config.HealAmount);
                    break;

                case CharmId.Swift:
                    m_isSwiftBuffActive = true;
                    m_swiftBuffEndTime = Time.time + Mathf.Max(0f, config.BuffDuration);
                    m_movement.SetCharmMoveSpeedMultiplier(config.MoveSpeedMultiplier);
                    break;

                case CharmId.RapidAttack:
                    m_isRapidAttackBuffActive = true;
                    m_rapidAttackBuffEndTime = Time.time + Mathf.Max(0f, config.BuffDuration);
                    m_combat.SetCharmAttackSpeedMultiplier(config.AttackSpeedMultiplier);
                    break;
            }
        }

        private void BeginSharedUseLock(float cooldownSeconds)
        {
            m_sharedUseDuration = Mathf.Max(0.01f, cooldownSeconds);
            m_sharedUseReadyTime = Time.time + m_sharedUseDuration;
            m_isSharedUseLocked = true;
        }

        private void HandlePlayerDied()
        {
            ResetRuntimeState();
        }

        private void ResetRuntimeState()
        {
            m_isSharedUseLocked = false;
            m_sharedUseReadyTime = 0f;
            m_sharedUseDuration = 0f;
            m_isSwiftBuffActive = false;
            m_swiftBuffEndTime = 0f;
            m_isRapidAttackBuffActive = false;
            m_rapidAttackBuffEndTime = 0f;
            m_lastUsedSlotIndex = -1;
            m_movement.SetCharmMoveSpeedMultiplier(1f);
            m_combat.SetCharmAttackSpeedMultiplier(1f);
        }

        private CharmConfig GetSlotConfig(int slotIndex)
        {
            if (m_slotConfigs == null || slotIndex < 0 || slotIndex >= m_slotConfigs.Length)
            {
                return null;
            }

            return m_slotConfigs[slotIndex];
        }

        private void EnsureDefaultSlotConfigs()
        {
            if (m_slotConfigs == null || m_slotConfigs.Length != SlotCount)
            {
                m_slotConfigs = new CharmConfig[SlotCount];
            }

            EnsureSlotDefault(0, CharmId.Heal);
            EnsureSlotDefault(1, CharmId.Swift);
            EnsureSlotDefault(2, CharmId.RapidAttack);
        }

        private void EnsureSlotDefault(int slotIndex, CharmId charmId)
        {
            if (m_slotConfigs[slotIndex] != null)
            {
                return;
            }

            m_slotConfigs[slotIndex] = new CharmConfig
            {
                Id = charmId,
            };
        }

        private void TryBindSavedShopInventory()
        {
            ShopGameplayInventoryProvider.TryBindPlayerCharmController(this);
        }

        private void NotifyStateChanged()
        {
            OnCharmStateChanged?.Invoke();
        }
    }
}
