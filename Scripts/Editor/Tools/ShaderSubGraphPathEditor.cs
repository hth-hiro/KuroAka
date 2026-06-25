using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace KuroAka.Editor
{
    public class ShaderSubGraphPathEditor : EditorWindow
    {
        private const string k_windowTitle = "SubGraph Path Editor";
        private const string k_toolsMenuPath = "Tools/SubGraph Path Editor";
        private const string k_assetsQuickMenuPath = "Assets/KuroAka/ShaderGraph/Set Selected SubGraph Path...";

        private readonly List<SubGraphEntry> m_entries = new List<SubGraphEntry>();

        private string m_nameFilter = string.Empty;
        private string m_pathFilter = string.Empty;
        private Vector2 m_scrollPosition;

        private sealed class SubGraphEntry
        {
            public string AssetPath;
            public string AssetName;
            public string CurrentPath;
            public string EditedPath;
        }

        [MenuItem(k_toolsMenuPath)]
        public static void ShowWindow()
        {
            ShaderSubGraphPathEditor window = GetWindow<ShaderSubGraphPathEditor>(k_windowTitle);
            window.minSize = new Vector2(820.0f, 420.0f);
            window.RefreshEntries();
        }

        [MenuItem(k_assetsQuickMenuPath)]
        private static void OpenSelectedPathPopup()
        {
            ShaderSubGraphQuickPathPopup.ShowWindow(GetSelectedSubGraphPaths());
        }

        [MenuItem(k_assetsQuickMenuPath, true)]
        private static bool ValidateSelectedPathPopup()
        {
            return GetSelectedSubGraphPaths().Count > 0;
        }

        private void OnEnable()
        {
            RefreshEntries();
        }

        private void OnGUI()
        {
            DrawToolbar();
            EditorGUILayout.Space();
            DrawFilterSection();
            EditorGUILayout.Space();
            DrawEntryList();
        }

        public void RefreshEntries()
        {
            m_entries.Clear();

            string[] assetPaths = ShaderSubGraphPathEditorUtility.FindAllSubGraphAssetPaths();
            for (int i = 0; i < assetPaths.Length; i++)
            {
                string assetPath = assetPaths[i];
                string currentPath;
                bool hasPath = ShaderSubGraphPathEditorUtility.TryReadPath(assetPath, out currentPath);
                if (!hasPath)
                {
                    currentPath = string.Empty;
                }

                SubGraphEntry entry = new SubGraphEntry();
                entry.AssetPath = assetPath;
                entry.AssetName = Path.GetFileNameWithoutExtension(assetPath);
                entry.CurrentPath = currentPath;
                entry.EditedPath = currentPath;
                m_entries.Add(entry);
            }

            Repaint();
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            if (GUILayout.Button("Refresh", EditorStyles.toolbarButton, GUILayout.Width(80.0f)))
            {
                RefreshEntries();
            }

            GUILayout.FlexibleSpace();
            EditorGUILayout.LabelField($"SubGraphs: {m_entries.Count}", GUILayout.Width(100.0f));
            EditorGUILayout.EndHorizontal();
        }

        private void DrawFilterSection()
        {
            EditorGUILayout.LabelField("Filters", EditorStyles.boldLabel);
            m_nameFilter = EditorGUILayout.TextField("Name", m_nameFilter);
            m_pathFilter = EditorGUILayout.TextField("Current Path", m_pathFilter);
            EditorGUILayout.HelpBox("Search by SubGraph name or current saved path. Edit each asset from its row below.", MessageType.Info);
        }

        private void DrawEntryList()
        {
            EditorGUILayout.LabelField("SubGraph Assets", EditorStyles.boldLabel);
            m_scrollPosition = EditorGUILayout.BeginScrollView(m_scrollPosition);

            for (int i = 0; i < m_entries.Count; i++)
            {
                SubGraphEntry entry = m_entries[i];
                if (!MatchesFilter(entry))
                {
                    continue;
                }

                DrawEntryRow(entry);
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawEntryRow(SubGraphEntry entry)
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(entry.AssetName, EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Ping", GUILayout.Width(60.0f)))
            {
                PingAsset(entry.AssetPath);
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.LabelField("Asset", entry.AssetPath);
            EditorGUILayout.LabelField("Current", string.IsNullOrEmpty(entry.CurrentPath) ? "(Default)" : entry.CurrentPath);
            entry.EditedPath = EditorGUILayout.TextField("Path", entry.EditedPath);

            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Apply", GUILayout.Width(90.0f)))
            {
                ApplyPathToEntry(entry);
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        private void ApplyPathToEntry(SubGraphEntry entry)
        {
            string normalizedPath = ShaderSubGraphPathEditorUtility.NormalizePath(entry.EditedPath);
            List<string> assetPaths = new List<string>(1);
            assetPaths.Add(entry.AssetPath);

            ShaderSubGraphPathEditorUtility.ApplyResult applyResult = ShaderSubGraphPathEditorUtility.ApplyPathToAssets(
                assetPaths,
                normalizedPath,
                $"Apply SubGraph Path To {entry.AssetName}");

            if (applyResult.ChangedCount > 0)
            {
                RefreshEntries();
            }
            else
            {
                Repaint();
            }

            Debug.Log(ShaderSubGraphPathEditorUtility.BuildSummaryLog(normalizedPath, applyResult));
        }

        private bool MatchesFilter(SubGraphEntry entry)
        {
            if (!string.IsNullOrEmpty(m_nameFilter) && entry.AssetName.IndexOf(m_nameFilter, StringComparison.OrdinalIgnoreCase) < 0)
            {
                return false;
            }

            string currentPath = string.IsNullOrEmpty(entry.CurrentPath) ? string.Empty : entry.CurrentPath;
            if (!string.IsNullOrEmpty(m_pathFilter) && currentPath.IndexOf(m_pathFilter, StringComparison.OrdinalIgnoreCase) < 0)
            {
                return false;
            }

            return true;
        }

        private static List<string> GetSelectedSubGraphPaths()
        {
            List<string> assetPaths = new List<string>();
            UnityEngine.Object[] selectedObjects = Selection.objects;

            for (int i = 0; i < selectedObjects.Length; i++)
            {
                string assetPath = AssetDatabase.GetAssetPath(selectedObjects[i]);
                if (!ShaderSubGraphPathEditorUtility.IsSubGraphAssetPath(assetPath))
                {
                    continue;
                }

                assetPaths.Add(assetPath);
            }

            return assetPaths;
        }

        private static void PingAsset(string assetPath)
        {
            UnityEngine.Object assetObject = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath);
            EditorGUIUtility.PingObject(assetObject);
            Selection.activeObject = assetObject;
        }

        private sealed class ShaderSubGraphQuickPathPopup : EditorWindow
        {
            private readonly List<string> m_targetAssetPaths = new List<string>();

            private string m_path = string.Empty;

            public static void ShowWindow(List<string> targetAssetPaths)
            {
                ShaderSubGraphQuickPathPopup window = CreateInstance<ShaderSubGraphQuickPathPopup>();
                window.titleContent = new GUIContent("Set SubGraph Path");
                window.minSize = new Vector2(420.0f, 110.0f);
                window.maxSize = new Vector2(720.0f, 110.0f);
                window.Initialize(targetAssetPaths);
                window.ShowUtility();
            }

            private void OnGUI()
            {
                EditorGUILayout.LabelField($"Selected SubGraphs: {m_targetAssetPaths.Count}", EditorStyles.boldLabel);
                m_path = EditorGUILayout.TextField("Path", m_path);
                EditorGUILayout.HelpBox("Use '/' for categories. Leave empty to restore the default ShaderGraph category.", MessageType.Info);

                EditorGUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();

                if (GUILayout.Button("Cancel", GUILayout.Width(90.0f)))
                {
                    Close();
                }

                using (new EditorGUI.DisabledScope(m_targetAssetPaths.Count == 0))
                {
                    if (GUILayout.Button("Apply", GUILayout.Width(90.0f)))
                    {
                        string normalizedPath = ShaderSubGraphPathEditorUtility.NormalizePath(m_path);
                        ShaderSubGraphPathEditorUtility.ApplyResult applyResult = ShaderSubGraphPathEditorUtility.ApplyPathToAssets(m_targetAssetPaths, normalizedPath, "Apply SubGraph Path To Selected");
                        Debug.Log(ShaderSubGraphPathEditorUtility.BuildSummaryLog(normalizedPath, applyResult));
                        Close();
                    }
                }

                EditorGUILayout.EndHorizontal();
            }

            private void Initialize(List<string> targetAssetPaths)
            {
                m_targetAssetPaths.Clear();

                for (int i = 0; i < targetAssetPaths.Count; i++)
                {
                    m_targetAssetPaths.Add(targetAssetPaths[i]);
                }

                if (m_targetAssetPaths.Count == 1)
                {
                    string currentPath;
                    bool hasPath = ShaderSubGraphPathEditorUtility.TryReadPath(m_targetAssetPaths[0], out currentPath);
                    if (hasPath)
                    {
                        m_path = currentPath;
                    }
                }
            }
        }
    }

    internal static class ShaderSubGraphPathEditorUtility
    {
        private const string k_crLf = "\r\n";
        private const string k_lf = "\n";
        private const string k_cr = "\r";
        private const string k_rootPathPropertyName = "\"m_Path\"";

        private static readonly UTF8Encoding s_utf8EncodingWithBom = new UTF8Encoding(true);
        private static readonly Regex s_rootPathRegex = new Regex("\"m_Path\"\\s*:\\s*\"(?<Value>(?:\\\\.|[^\"])*)\"", RegexOptions.Compiled);
        private static readonly Regex s_multiSlashRegex = new Regex("/+", RegexOptions.Compiled);

        internal struct ApplyResult
        {
            public int ChangedCount;
            public int UnchangedCount;
            public int FailedCount;
            public int SkippedCount;
            public List<string> Messages;
        }

        public static string[] FindAllSubGraphAssetPaths()
        {
            string[] absolutePaths = Directory.GetFiles(Application.dataPath, "*.shadersubgraph", SearchOption.AllDirectories);
            string[] assetPaths = new string[absolutePaths.Length];

            for (int i = 0; i < absolutePaths.Length; i++)
            {
                assetPaths[i] = ToAssetPath(absolutePaths[i]);
            }

            Array.Sort(assetPaths, StringComparer.OrdinalIgnoreCase);
            return assetPaths;
        }

        public static bool IsSubGraphAssetPath(string assetPath)
        {
            return !string.IsNullOrEmpty(assetPath) && assetPath.EndsWith(".shadersubgraph", StringComparison.OrdinalIgnoreCase);
        }

        public static string NormalizePath(string rawPath)
        {
            if (string.IsNullOrWhiteSpace(rawPath))
            {
                return string.Empty;
            }

            string normalizedPath = rawPath.Trim().Replace('\\', '/');
            normalizedPath = s_multiSlashRegex.Replace(normalizedPath, "/");
            normalizedPath = normalizedPath.Trim('/');
            return normalizedPath;
        }

        public static bool TryReadPath(string assetPath, out string currentPath)
        {
            currentPath = string.Empty;

            if (!IsSubGraphAssetPath(assetPath))
            {
                return false;
            }

            string absolutePath = ToAbsolutePath(assetPath);
            string fileContent = File.ReadAllText(absolutePath);
            Match pathMatch = s_rootPathRegex.Match(fileContent);
            if (!pathMatch.Success)
            {
                return false;
            }

            currentPath = UnescapeJsonString(pathMatch.Groups["Value"].Value);
            return true;
        }

        public static ApplyResult ApplyPathToAssets(List<string> assetPaths, string normalizedPath, string undoLabel)
        {
            ApplyResult applyResult = new ApplyResult();
            applyResult.Messages = new List<string>();

            if (assetPaths == null || assetPaths.Count == 0)
            {
                applyResult.Messages.Add("No SubGraph assets were selected.");
                return applyResult;
            }

            HashSet<string> processedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < assetPaths.Count; i++)
            {
                string assetPath = assetPaths[i];
                if (!processedPaths.Add(assetPath))
                {
                    continue;
                }

                ProcessSingleAsset(assetPath, normalizedPath, undoLabel, ref applyResult);
            }

            if (applyResult.ChangedCount > 0)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            return applyResult;
        }

        public static string BuildSummaryLog(string normalizedPath, ApplyResult applyResult)
        {
            StringBuilder builder = new StringBuilder(256);
            builder.Append("ShaderSubGraphPathEditor: Applied path '");
            builder.Append(string.IsNullOrEmpty(normalizedPath) ? "(Default)" : normalizedPath);
            builder.Append("' - Changed: ");
            builder.Append(applyResult.ChangedCount);
            builder.Append(", Unchanged: ");
            builder.Append(applyResult.UnchangedCount);
            builder.Append(", Failed: ");
            builder.Append(applyResult.FailedCount);
            builder.Append(", Skipped: ");
            builder.Append(applyResult.SkippedCount);
            builder.Append('.');

            for (int i = 0; i < applyResult.Messages.Count; i++)
            {
                builder.Append(k_crLf);
                builder.Append("- ");
                builder.Append(applyResult.Messages[i]);
            }

            return builder.ToString();
        }

        private static void ProcessSingleAsset(string assetPath, string normalizedPath, string undoLabel, ref ApplyResult applyResult)
        {
            if (!IsSubGraphAssetPath(assetPath))
            {
                applyResult.SkippedCount++;
                applyResult.Messages.Add($"Skipped non-SubGraph asset: {assetPath}");
                return;
            }

            string currentPath;
            if (!TryReadPath(assetPath, out currentPath))
            {
                applyResult.FailedCount++;
                applyResult.Messages.Add($"Missing {k_rootPathPropertyName} in asset: {assetPath}");
                Debug.LogWarning($"ShaderSubGraphPathEditor: Missing {k_rootPathPropertyName} in asset: {assetPath}");
                return;
            }

            if (string.Equals(currentPath, normalizedPath, StringComparison.Ordinal))
            {
                applyResult.UnchangedCount++;
                return;
            }

            UnityEngine.Object assetObject = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath);
            if (assetObject != null)
            {
                Undo.RecordObject(assetObject, undoLabel);
            }

            bool isUpdated = TryWritePath(assetPath, normalizedPath);
            if (!isUpdated)
            {
                applyResult.FailedCount++;
                applyResult.Messages.Add($"Failed to update asset: {assetPath}");
                return;
            }

            applyResult.ChangedCount++;
            applyResult.Messages.Add($"Updated {assetPath}");
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        }

        private static bool TryWritePath(string assetPath, string normalizedPath)
        {
            string absolutePath = ToAbsolutePath(assetPath);
            string fileContent = File.ReadAllText(absolutePath);
            Match pathMatch = s_rootPathRegex.Match(fileContent);
            if (!pathMatch.Success)
            {
                return false;
            }

            string escapedPath = EscapeJsonString(normalizedPath);
            string replacementValue = $"\"m_Path\": \"{escapedPath}\"";
            string updatedContent =
                fileContent.Substring(0, pathMatch.Index) +
                replacementValue +
                fileContent.Substring(pathMatch.Index + pathMatch.Length);

            string normalizedContent = updatedContent.Replace(k_crLf, k_lf).Replace(k_cr, k_lf);
            string crlfContent = normalizedContent.Replace(k_lf, k_crLf);
            File.WriteAllText(absolutePath, crlfContent, s_utf8EncodingWithBom);
            return true;
        }

        private static string ToAssetPath(string absolutePath)
        {
            string normalizedDataPath = Application.dataPath.Replace('\\', '/');
            string normalizedAbsolutePath = absolutePath.Replace('\\', '/');
            return "Assets" + normalizedAbsolutePath.Substring(normalizedDataPath.Length);
        }

        private static string ToAbsolutePath(string assetPath)
        {
            string projectRootPath = Directory.GetParent(Application.dataPath).FullName;
            return Path.Combine(projectRootPath, assetPath);
        }

        private static string EscapeJsonString(string value)
        {
            StringBuilder builder = new StringBuilder(value.Length);

            for (int i = 0; i < value.Length; i++)
            {
                char character = value[i];
                switch (character)
                {
                    case '\\':
                        builder.Append("\\\\");
                        break;
                    case '"':
                        builder.Append("\\\"");
                        break;
                    default:
                        builder.Append(character);
                        break;
                }
            }

            return builder.ToString();
        }

        private static string UnescapeJsonString(string value)
        {
            StringBuilder builder = new StringBuilder(value.Length);
            bool isEscaped = false;

            for (int i = 0; i < value.Length; i++)
            {
                char character = value[i];
                if (isEscaped)
                {
                    switch (character)
                    {
                        case '\\':
                            builder.Append('\\');
                            break;
                        case '/':
                            builder.Append('/');
                            break;
                        case '"':
                            builder.Append('"');
                            break;
                        case 'n':
                            builder.Append('\n');
                            break;
                        case 'r':
                            builder.Append('\r');
                            break;
                        case 't':
                            builder.Append('\t');
                            break;
                        default:
                            builder.Append(character);
                            break;
                    }

                    isEscaped = false;
                    continue;
                }

                if (character == '\\')
                {
                    isEscaped = true;
                    continue;
                }

                builder.Append(character);
            }

            if (isEscaped)
            {
                builder.Append('\\');
            }

            return builder.ToString();
        }
    }
    [InitializeOnLoad]
    public static class ShaderSubGraphPathInspectorExtension
    {
        private const string k_sessionKeyPrefix = "KuroAka.ShaderSubGraphPathInspector.";

        static ShaderSubGraphPathInspectorExtension()
        {
            UnityEditor.Editor.finishedDefaultHeaderGUI += OnFinishedDefaultHeaderGUI;
        }

        private static void OnFinishedDefaultHeaderGUI(UnityEditor.Editor editor)
        {
            if (editor == null || editor.targets == null || editor.targets.Length != 1)
            {
                return;
            }

            UnityEngine.Object targetObject = editor.target;
            string assetPath = AssetDatabase.GetAssetPath(targetObject);
            if (!ShaderSubGraphPathEditorUtility.IsSubGraphAssetPath(assetPath))
            {
                return;
            }

            DrawInspectorExtension(assetPath);
        }

        private static void DrawInspectorExtension(string assetPath)
        {
            string currentPath;
            bool hasPath = ShaderSubGraphPathEditorUtility.TryReadPath(assetPath, out currentPath);
            if (!hasPath)
            {
                EditorGUILayout.HelpBox("Failed to read SubGraph path data from this asset.", MessageType.Warning);
                return;
            }

            string sessionKey = k_sessionKeyPrefix + assetPath;
            string editedPath = SessionState.GetString(sessionKey, currentPath);

            EditorGUILayout.Space();
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("SubGraph Path", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Current", string.IsNullOrEmpty(currentPath) ? "(Default)" : currentPath);

            string nextEditedPath = EditorGUILayout.TextField("Path", editedPath);
            if (!string.Equals(nextEditedPath, editedPath, StringComparison.Ordinal))
            {
                SessionState.SetString(sessionKey, nextEditedPath);
                editedPath = nextEditedPath;
            }

            EditorGUILayout.HelpBox("Use '/' for categories. Leave empty to restore the default ShaderGraph category.", MessageType.Info);

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Revert", GUILayout.Width(90.0f)))
            {
                SessionState.SetString(sessionKey, currentPath);
                GUIUtility.ExitGUI();
            }

            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Apply", GUILayout.Width(90.0f)))
            {
                ApplyPath(assetPath, editedPath, sessionKey);
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        private static void ApplyPath(string assetPath, string rawPath, string sessionKey)
        {
            string normalizedPath = ShaderSubGraphPathEditorUtility.NormalizePath(rawPath);
            List<string> assetPaths = new List<string>(1);
            assetPaths.Add(assetPath);

            ShaderSubGraphPathEditorUtility.ApplyResult applyResult = ShaderSubGraphPathEditorUtility.ApplyPathToAssets(
                assetPaths,
                normalizedPath,
                "Apply SubGraph Path From Inspector");

            SessionState.SetString(sessionKey, normalizedPath);
            Debug.Log(ShaderSubGraphPathEditorUtility.BuildSummaryLog(normalizedPath, applyResult));
            GUIUtility.ExitGUI();
        }
    }
}
