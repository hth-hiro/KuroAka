using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KuroAka.Editor
{
    public class FontManagerEditor : EditorWindow
    {
        [Serializable]
        private class FontMappingEntry
        {
            public TMP_FontAsset OldFont;
            public TMP_FontAsset NewFont;
        }

        private readonly List<FontMappingEntry> m_fontMappings = new List<FontMappingEntry>();

        private TMP_FontAsset m_missingFontTarget;
        private bool m_useTagFilter;
        private string m_targetTag = "Untagged";
        private Vector2 m_scrollPosition;

        [MenuItem("Tools/Font Manager")]
        public static void ShowWindow()
        {
            GetWindow<FontManagerEditor>("Font Manager");
        }

        private void OnEnable()
        {
            if (m_fontMappings.Count == 0)
            {
                m_fontMappings.Add(new FontMappingEntry());
            }
        }

        private void OnGUI()
        {
            DrawFilterSection();
            EditorGUILayout.Space();
            DrawMappingSection();
            EditorGUILayout.Space();
            DrawMissingFontSection();
        }

        private void DrawFilterSection()
        {
            EditorGUILayout.LabelField("Filter", EditorStyles.boldLabel);

            m_useTagFilter = EditorGUILayout.Toggle("Use Tag Filter", m_useTagFilter);
            using (new EditorGUI.DisabledScope(!m_useTagFilter))
            {
                m_targetTag = EditorGUILayout.TagField("Target Tag", m_targetTag);
            }
        }

        private void DrawMappingSection()
        {
            EditorGUILayout.LabelField("Font Mapping", EditorStyles.boldLabel);

            m_scrollPosition = EditorGUILayout.BeginScrollView(m_scrollPosition, GUILayout.MinHeight(180.0f));
            for (int i = 0; i < m_fontMappings.Count; i++)
            {
                DrawMappingEntry(i);
            }

            EditorGUILayout.EndScrollView();

            if (GUILayout.Button("Add Mapping"))
            {
                m_fontMappings.Add(new FontMappingEntry());
            }

            using (new EditorGUI.DisabledScope(m_fontMappings.Count == 0))
            {
                if (GUILayout.Button("Replace by Mapping"))
                {
                    ReplaceFontsByMapping();
                }
            }
        }

        private void DrawMappingEntry(int index)
        {
            FontMappingEntry mappingEntry = m_fontMappings[index];
            if (mappingEntry == null)
            {
                return;
            }

            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"Mapping {index + 1}", EditorStyles.boldLabel);

            if (GUILayout.Button("Remove", GUILayout.Width(70.0f)))
            {
                m_fontMappings.RemoveAt(index);
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
                return;
            }

            EditorGUILayout.EndHorizontal();

            mappingEntry.OldFont = (TMP_FontAsset)EditorGUILayout.ObjectField("Old Font", mappingEntry.OldFont, typeof(TMP_FontAsset), false);
            mappingEntry.NewFont = (TMP_FontAsset)EditorGUILayout.ObjectField("New Font", mappingEntry.NewFont, typeof(TMP_FontAsset), false);
            EditorGUILayout.EndVertical();
        }

        private void DrawMissingFontSection()
        {
            EditorGUILayout.LabelField("Missing Font Recovery", EditorStyles.boldLabel);
            m_missingFontTarget = (TMP_FontAsset)EditorGUILayout.ObjectField("Target Font", m_missingFontTarget, typeof(TMP_FontAsset), false);

            using (new EditorGUI.DisabledScope(m_missingFontTarget == null))
            {
                if (GUILayout.Button("Recover Missing Fonts"))
                {
                    RecoverMissingFonts();
                }
            }
        }

        private void ReplaceFontsByMapping()
        {
            TMP_Text[] texts = Resources.FindObjectsOfTypeAll<TMP_Text>();
            int changedCount = 0;

            for (int i = 0; i < texts.Length; i++)
            {
                TMP_Text text = texts[i];
                if (!CanModifyText(text))
                {
                    continue;
                }

                TMP_FontAsset replacementFont = GetReplacementFont(text.font);
                if (replacementFont == null || replacementFont == text.font)
                {
                    continue;
                }

                Undo.RecordObject(text, "Replace TMP Font");
                text.font = replacementFont;
                EditorUtility.SetDirty(text);
                MarkSceneDirty(text);
                changedCount++;
            }

            Debug.Log($"FontManagerEditor: Replaced fonts on {changedCount} TMP_Text object(s).");
        }

        private void RecoverMissingFonts()
        {
            TMP_Text[] texts = Resources.FindObjectsOfTypeAll<TMP_Text>();
            int changedCount = 0;

            for (int i = 0; i < texts.Length; i++)
            {
                TMP_Text text = texts[i];
                if (!CanModifyText(text))
                {
                    continue;
                }

                if (text.font != null)
                {
                    continue;
                }

                Undo.RecordObject(text, "Recover Missing TMP Font");
                text.font = m_missingFontTarget;
                EditorUtility.SetDirty(text);
                MarkSceneDirty(text);
                changedCount++;
            }

            Debug.Log($"FontManagerEditor: Recovered missing fonts on {changedCount} TMP_Text object(s).");
        }

        private TMP_FontAsset GetReplacementFont(TMP_FontAsset currentFont)
        {
            for (int i = 0; i < m_fontMappings.Count; i++)
            {
                FontMappingEntry mappingEntry = m_fontMappings[i];
                if (mappingEntry == null || mappingEntry.OldFont == null || mappingEntry.NewFont == null)
                {
                    continue;
                }

                if (mappingEntry.OldFont == currentFont)
                {
                    return mappingEntry.NewFont;
                }
            }

            return null;
        }

        private bool CanModifyText(TMP_Text text)
        {
            if (text == null)
            {
                return false;
            }

            if (EditorUtility.IsPersistent(text) || EditorUtility.IsPersistent(text.gameObject))
            {
                return false;
            }

            if (!text.gameObject.scene.IsValid() || !text.gameObject.scene.isLoaded)
            {
                return false;
            }

            if (m_useTagFilter && !text.CompareTag(m_targetTag))
            {
                return false;
            }

            return true;
        }

        private void MarkSceneDirty(TMP_Text text)
        {
            Scene scene = text.gameObject.scene;
            if (!scene.IsValid())
            {
                return;
            }

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        }
    }
}
