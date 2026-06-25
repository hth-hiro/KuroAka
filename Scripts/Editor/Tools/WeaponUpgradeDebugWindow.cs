using UnityEditor;
using UnityEngine;

namespace KuroAka.Editor
{
    public class WeaponUpgradeDebugWindow : EditorWindow
    {
        private SaveDataManager m_saveDataManager;

        [MenuItem("Tools/Weapon Upgrade Debug")]
        public static void ShowWindow()
        {
            GetWindow<WeaponUpgradeDebugWindow>("Weapon Upgrade Debug");
        }

        private void OnEnable()
        {
            FindSaveDataManager();
        }

        private void OnGUI()
        {
            DrawToolbar();
            EditorGUILayout.Space();

            if (m_saveDataManager == null)
            {
                EditorGUILayout.HelpBox("Loaded scene에서 SaveDataManager를 찾지 못했습니다.", MessageType.Warning);
                return;
            }

            DrawCurrencySection();
            EditorGUILayout.Space();
            DrawWeaponUpgradeSection();
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Target", EditorStyles.boldLabel);

            if (GUILayout.Button("Refresh Target", GUILayout.Width(120.0f)))
            {
                FindSaveDataManager();
            }

            EditorGUILayout.EndHorizontal();
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.ObjectField("SaveDataManager", m_saveDataManager, typeof(SaveDataManager), true);
            }
        }

        private void DrawCurrencySection()
        {
            CurrencyManager currencyManager = m_saveDataManager.CurrencyManager;

            EditorGUILayout.LabelField("Currencies", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.IntField("WeaponUpgradeCurrency", currencyManager.GetAmount(CurrencyType.WeaponUpgradeCurrency));
                EditorGUILayout.IntField("ShopCurrency", currencyManager.GetAmount(CurrencyType.ShopCurrency));
            }
        }

        private void DrawWeaponUpgradeSection()
        {
            EditorGUILayout.LabelField("Weapon Upgrades", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Reset은 강화 레벨과 적용 색 슬롯만 초기화합니다. 재화와 상점 인벤토리는 유지됩니다.", MessageType.Info);

            if (GUILayout.Button("Reset All Weapon Upgrades"))
            {
                if (!EditorUtility.DisplayDialog("Reset Weapon Upgrades", "모든 강화 레벨과 색 슬롯을 초기화합니다. 계속할까요?", "Reset", "Cancel"))
                {
                    return;
                }

                m_saveDataManager.WeaponUpgradeManager.ResetAllUpgrades();
                Debug.Log("WeaponUpgradeDebugWindow: Weapon upgrade states have been reset.");
                Repaint();
            }
        }

        private void FindSaveDataManager()
        {
            SaveDataManager[] saveDataManagers = Resources.FindObjectsOfTypeAll<SaveDataManager>();
            for (int i = 0; i < saveDataManagers.Length; i++)
            {
                SaveDataManager saveDataManager = saveDataManagers[i];
                if (saveDataManager == null)
                {
                    continue;
                }

                if (EditorUtility.IsPersistent(saveDataManager) || !saveDataManager.gameObject.scene.IsValid() || !saveDataManager.gameObject.scene.isLoaded)
                {
                    continue;
                }

                m_saveDataManager = saveDataManager;
                return;
            }

            m_saveDataManager = null;
        }
    }
}