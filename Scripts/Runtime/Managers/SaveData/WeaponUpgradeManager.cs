using System;
using System.Collections.Generic;
using UnityEngine;

namespace KuroAka
{
    public enum UpgradeFailureReason
    {
        None,
        MissingDefinition,
        MaxLevelReached,
        InvalidCost,
        InsufficientCurrency,
    }

    public class UpgradeAttemptResult
    {
        public bool Success { get; private set; }
        public UpgradeFailureReason FailureReason { get; private set; }
        public WeaponUpgradeType UpgradeType { get; private set; }
        public CurrencyType CurrencyType { get; private set; }
        public int CostAmount { get; private set; }
        public int NewLevel { get; private set; }

        public static UpgradeAttemptResult CreateSuccess(WeaponUpgradeType upgradeType, CurrencyType currencyType, int costAmount, int newLevel)
        {
            return new UpgradeAttemptResult
            {
                Success = true,
                FailureReason = UpgradeFailureReason.None,
                UpgradeType = upgradeType,
                CurrencyType = currencyType,
                CostAmount = Mathf.Max(0, costAmount),
                NewLevel = Mathf.Max(0, newLevel),
            };
        }

        public static UpgradeAttemptResult CreateFailure(WeaponUpgradeType upgradeType, UpgradeFailureReason failureReason)
        {
            return new UpgradeAttemptResult
            {
                Success = false,
                FailureReason = failureReason,
                UpgradeType = upgradeType,
            };
        }
    }

    public class WeaponUpgradeStateData
    {
        public WeaponUpgradeType UpgradeType { get; private set; }
        public int CurrentLevel { get; private set; }
        public int MaxLevel { get; private set; }
        public int AppliedColorSlotIndex { get; private set; }

        public WeaponUpgradeStateData(WeaponUpgradeType upgradeType, int currentLevel, int maxLevel, int appliedColorSlotIndex)
        {
            UpgradeType = upgradeType;
            CurrentLevel = Mathf.Max(0, currentLevel);
            MaxLevel = Mathf.Max(1, maxLevel);
            AppliedColorSlotIndex = Mathf.Max(0, appliedColorSlotIndex);
        }
    }

    public class WeaponUpgradeManager
    {
        private static readonly WeaponUpgradeType[] s_defaultUpgradeOrder =
        {
            WeaponUpgradeType.Attack,
            WeaponUpgradeType.LifeSteal,
            WeaponUpgradeType.ReloadSpeed,
        };

        private readonly SaveDataManager m_saveDataManager;
        private readonly CurrencyManager m_currencyManager;
        private readonly Dictionary<WeaponUpgradeType, RuntimeWeaponUpgradeDefinition> m_fallbackDefinitions;

        public WeaponUpgradeManager(SaveDataManager saveDataManager, CurrencyManager currencyManager)
        {
            m_saveDataManager = saveDataManager;
            m_currencyManager = currencyManager;
            m_fallbackDefinitions = CreateFallbackDefinitions();
        }

        public WeaponUpgradeStateData GetState(WeaponUpgradeType upgradeType)
        {
            WeaponUpgradeEntryData entryData = GetOrCreateEntry(upgradeType);
            RuntimeWeaponUpgradeDefinition definition = GetRuntimeDefinition(upgradeType);
            return new WeaponUpgradeStateData(upgradeType, entryData.CurrentLevel, definition.MaxLevel, entryData.AppliedColorSlotIndex);
        }

        public bool CanUpgrade(WeaponUpgradeType upgradeType)
        {
            WeaponUpgradeEntryData entryData = GetOrCreateEntry(upgradeType);
            RuntimeWeaponUpgradeDefinition definition = GetRuntimeDefinition(upgradeType);
            if (entryData.CurrentLevel >= definition.MaxLevel)
            {
                return false;
            }

            WeaponUpgradeCostData nextCost = GetNextCost(upgradeType);
            if (nextCost == null)
            {
                return false;
            }

            return m_currencyManager.CanSpend(nextCost.CurrencyType, nextCost.Amount);
        }

        public UpgradeAttemptResult TryUpgrade(WeaponUpgradeType upgradeType)
        {
            RuntimeWeaponUpgradeDefinition definition = GetRuntimeDefinition(upgradeType);
            if (definition == null)
            {
                return UpgradeAttemptResult.CreateFailure(upgradeType, UpgradeFailureReason.MissingDefinition);
            }

            WeaponUpgradeEntryData entryData = GetOrCreateEntry(upgradeType);
            if (entryData.CurrentLevel >= definition.MaxLevel)
            {
                return UpgradeAttemptResult.CreateFailure(upgradeType, UpgradeFailureReason.MaxLevelReached);
            }

            WeaponUpgradeCostData nextCost = GetNextCost(upgradeType);
            if (nextCost == null)
            {
                return UpgradeAttemptResult.CreateFailure(upgradeType, UpgradeFailureReason.InvalidCost);
            }

            if (!m_currencyManager.TrySpend(nextCost.CurrencyType, nextCost.Amount))
            {
                return UpgradeAttemptResult.CreateFailure(upgradeType, UpgradeFailureReason.InsufficientCurrency);
            }

            entryData.CurrentLevel += 1;
            m_saveDataManager.Save();
            return UpgradeAttemptResult.CreateSuccess(upgradeType, nextCost.CurrencyType, nextCost.Amount, entryData.CurrentLevel);
        }

        public UpgradeAttemptResult TryUpgrade(WeaponUpgradeType upgradeType, WeaponUpgradeCostData upgradeCostData)
        {
            RuntimeWeaponUpgradeDefinition definition = GetRuntimeDefinition(upgradeType);
            if (definition == null)
            {
                return UpgradeAttemptResult.CreateFailure(upgradeType, UpgradeFailureReason.MissingDefinition);
            }

            WeaponUpgradeEntryData entryData = GetOrCreateEntry(upgradeType);
            if (entryData.CurrentLevel >= definition.MaxLevel)
            {
                return UpgradeAttemptResult.CreateFailure(upgradeType, UpgradeFailureReason.MaxLevelReached);
            }

            if (upgradeCostData == null || upgradeCostData.Amount < 0)
            {
                return UpgradeAttemptResult.CreateFailure(upgradeType, UpgradeFailureReason.InvalidCost);
            }

            if (!m_currencyManager.TrySpend(upgradeCostData.CurrencyType, upgradeCostData.Amount))
            {
                return UpgradeAttemptResult.CreateFailure(upgradeType, UpgradeFailureReason.InsufficientCurrency);
            }

            entryData.CurrentLevel += 1;
            m_saveDataManager.Save();
            return UpgradeAttemptResult.CreateSuccess(upgradeType, upgradeCostData.CurrencyType, upgradeCostData.Amount, entryData.CurrentLevel);
        }

        public void SetAppliedColorSlot(WeaponUpgradeType upgradeType, int colorSlotIndex)
        {
            WeaponUpgradeEntryData entryData = GetOrCreateEntry(upgradeType);
            entryData.AppliedColorSlotIndex = Mathf.Max(0, colorSlotIndex);
            m_saveDataManager.Save();
        }

        public WeaponUpgradeCostData GetNextCost(WeaponUpgradeType upgradeType)
        {
            RuntimeWeaponUpgradeDefinition definition = GetRuntimeDefinition(upgradeType);
            if (definition == null)
            {
                return null;
            }

            WeaponUpgradeEntryData entryData = GetOrCreateEntry(upgradeType);
            if (entryData.CurrentLevel < 0 || entryData.CurrentLevel >= definition.LevelCosts.Length)
            {
                return null;
            }

            return definition.LevelCosts[entryData.CurrentLevel];
        }

        public float[] GetLevelIncreaseValues(WeaponUpgradeType upgradeType)
        {
            RuntimeWeaponUpgradeDefinition definition = GetRuntimeDefinition(upgradeType);
            return definition != null ? definition.LevelIncreaseValues : Array.Empty<float>();
        }

        public void EnsureAllEntries()
        {
            for (int i = 0; i < s_defaultUpgradeOrder.Length; i++)
            {
                GetOrCreateEntry(s_defaultUpgradeOrder[i]);
            }
        }

        public void ResetAllUpgrades()
        {
            EnsureAllEntries();

            List<WeaponUpgradeEntryData> upgrades = m_saveDataManager.CurrentData.WeaponUpgrade.Upgrades;
            for (int i = 0; i < upgrades.Count; i++)
            {
                WeaponUpgradeEntryData entryData = upgrades[i];
                if (entryData == null)
                {
                    continue;
                }

                entryData.CurrentLevel = 0;
                entryData.AppliedColorSlotIndex = 0;
            }

            m_saveDataManager.Save();
        }

        private WeaponUpgradeEntryData GetOrCreateEntry(WeaponUpgradeType upgradeType)
        {
            List<WeaponUpgradeEntryData> upgrades = m_saveDataManager.CurrentData.WeaponUpgrade.Upgrades;
            string upgradeId = upgradeType.ToString();

            for (int i = 0; i < upgrades.Count; i++)
            {
                WeaponUpgradeEntryData entryData = upgrades[i];
                if (entryData != null && string.Equals(entryData.UpgradeId, upgradeId, StringComparison.Ordinal))
                {
                    RuntimeWeaponUpgradeDefinition definition = GetRuntimeDefinition(upgradeType);
                    entryData.CurrentLevel = Mathf.Clamp(entryData.CurrentLevel, 0, definition.MaxLevel);
                    entryData.AppliedColorSlotIndex = Mathf.Max(0, entryData.AppliedColorSlotIndex);
                    return entryData;
                }
            }

            WeaponUpgradeEntryData createdEntryData = new WeaponUpgradeEntryData
            {
                UpgradeId = upgradeId,
                CurrentLevel = 0,
                AppliedColorSlotIndex = 0,
            };
            upgrades.Add(createdEntryData);
            return createdEntryData;
        }

        private RuntimeWeaponUpgradeDefinition GetRuntimeDefinition(WeaponUpgradeType upgradeType)
        {
            WeaponUpgradeDefinitionDatabase definitionDatabase = m_saveDataManager.DefinitionDatabase;
            if (definitionDatabase != null)
            {
                WeaponUpgradeDefinition definition = definitionDatabase.GetDefinition(upgradeType);
                if (definition != null)
                {
                    return RuntimeWeaponUpgradeDefinition.Create(definition);
                }
            }

            RuntimeWeaponUpgradeDefinition fallbackDefinition;
            if (m_fallbackDefinitions.TryGetValue(upgradeType, out fallbackDefinition))
            {
                return fallbackDefinition;
            }

            return null;
        }

        private Dictionary<WeaponUpgradeType, RuntimeWeaponUpgradeDefinition> CreateFallbackDefinitions()
        {
            return new Dictionary<WeaponUpgradeType, RuntimeWeaponUpgradeDefinition>
            {
                {
                    WeaponUpgradeType.Attack,
                    new RuntimeWeaponUpgradeDefinition(
                        3,
                        new[]
                        {
                            new WeaponUpgradeCostData(CurrencyType.WeaponUpgradeCurrency, 100),
                            new WeaponUpgradeCostData(CurrencyType.WeaponUpgradeCurrency, 150),
                            new WeaponUpgradeCostData(CurrencyType.WeaponUpgradeCurrency, 200),
                        },
                        new[] { 2.0f, 2.0f, 2.0f })
                },
                {
                    WeaponUpgradeType.LifeSteal,
                    new RuntimeWeaponUpgradeDefinition(
                        3,
                        new[]
                        {
                            new WeaponUpgradeCostData(CurrencyType.WeaponUpgradeCurrency, 60),
                            new WeaponUpgradeCostData(CurrencyType.WeaponUpgradeCurrency, 90),
                            new WeaponUpgradeCostData(CurrencyType.WeaponUpgradeCurrency, 120),
                        },
                        new[] { 1.0f, 1.0f, 1.0f })
                },
                {
                    WeaponUpgradeType.ReloadSpeed,
                    new RuntimeWeaponUpgradeDefinition(
                        3,
                        new[]
                        {
                            new WeaponUpgradeCostData(CurrencyType.WeaponUpgradeCurrency, 80),
                            new WeaponUpgradeCostData(CurrencyType.WeaponUpgradeCurrency, 120),
                            new WeaponUpgradeCostData(CurrencyType.WeaponUpgradeCurrency, 160),
                        },
                        new[] { 0.15f, 0.15f, 0.15f })
                },
            };
        }

        private sealed class RuntimeWeaponUpgradeDefinition
        {
            public int MaxLevel { get; private set; }
            public WeaponUpgradeCostData[] LevelCosts { get; private set; }
            public float[] LevelIncreaseValues { get; private set; }

            public RuntimeWeaponUpgradeDefinition(int maxLevel, WeaponUpgradeCostData[] levelCosts, float[] levelIncreaseValues)
            {
                MaxLevel = Mathf.Max(1, maxLevel);
                LevelCosts = levelCosts ?? Array.Empty<WeaponUpgradeCostData>();
                LevelIncreaseValues = levelIncreaseValues ?? Array.Empty<float>();
            }

            public static RuntimeWeaponUpgradeDefinition Create(WeaponUpgradeDefinition definition)
            {
                return new RuntimeWeaponUpgradeDefinition(
                    definition.MaxLevel,
                    definition.LevelCosts,
                    definition.LevelIncreaseValues);
            }
        }
    }
}