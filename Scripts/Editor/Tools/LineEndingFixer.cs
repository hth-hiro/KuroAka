using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using System.Text;

namespace KuroAka.Editor
{
    public class LineEndingsFixer : EditorWindow
    {
        private const string k_crLf = "\r\n";
        private const string k_lf = "\n";
        private const string k_cr = "\r";

        private static readonly UTF8Encoding s_utf8EncodingWithBom = new UTF8Encoding(true);

        private List<string> m_invalidFiles = new List<string>();
        private Vector2 m_scrollPos;

        [MenuItem("Tools/Line Endings Fixer")]
        public static void ShowWindow()
        {
            GetWindow<LineEndingsFixer>("Line Ending Fixer");
        }

        private void OnGUI()
        {
            GUILayout.Space(10);
            GUILayout.Label("Line Endings Checker (Target: CRLF)", EditorStyles.boldLabel);
            GUILayout.Space(5);

            if (GUILayout.Button("Scan Project (.cs files)", GUILayout.Height(30)))
            {
                ScanFiles();
            }

            GUILayout.Space(10);

            if (m_invalidFiles.Count > 0)
            {
                EditorGUILayout.HelpBox($"{m_invalidFiles.Count}개의 파일에 CRLF가 아닌 줄바꿈이 포함되어 있습니다.", MessageType.Warning);

                if (GUILayout.Button("Fix All to CRLF", GUILayout.Height(25)))
                {
                    FixFiles(m_invalidFiles);
                    ScanFiles();
                }

                GUILayout.Space(5);

                m_scrollPos = EditorGUILayout.BeginScrollView(m_scrollPos);
                for (int i = 0; i < m_invalidFiles.Count; i++)
                {
                    DrawFileRow(m_invalidFiles[i]);
                }
                EditorGUILayout.EndScrollView();
            }
            else
            {
                EditorGUILayout.HelpBox("모든 파일이 CRLF로 설정되어 있습니다.", MessageType.Info);
            }
        }

        private void DrawFileRow(string filePath)
        {
            // 프로젝트 상대 경로 변환
            string relativePath = "Assets" + filePath.Substring(Application.dataPath.Length);
            MonoScript fileObj = AssetDatabase.LoadAssetAtPath<MonoScript>(relativePath);

            if (fileObj == null) return;

            // 현재 선택된 파일인지 확인
            bool isSelected = Selection.activeObject == fileObj;

            // 한 줄 영역 그리기 (기본 박스 스타일 사용)
            Rect rowRect = EditorGUILayout.BeginHorizontal(isSelected ? "SelectionRect" : GUIStyle.none, GUILayout.Height(22));

            // 아이콘과 이름 가져오기
            GUIContent content = EditorGUIUtility.ObjectContent(fileObj, typeof(MonoScript));

            // 실제 내용 출력
            GUILayout.Space(5);
            GUILayout.Label(content, GUILayout.Height(20));

            EditorGUILayout.EndHorizontal();

            // 마우스 이벤트 처리 로직 (더블클릭 포함)
            HandleMouseEvents(rowRect, fileObj);
        }

        private void HandleMouseEvents(Rect rect, Object obj)
        {
            Event e = Event.current;

            // 마우스 클릭 시에만 로직 수행
            if (e.type == EventType.MouseDown && rect.Contains(e.mousePosition))
            {
                // 1. 클릭 시 프로젝트 창에서 강조 및 선택
                Selection.activeObject = obj;
                EditorGUIUtility.PingObject(obj);

                // 2. 더블 클릭 시 파일 열기
                if (e.clickCount == 2)
                {
                    AssetDatabase.OpenAsset(obj);
                }

                e.Use(); // 이벤트 소모하여 다른 UI 간섭 방지
                Repaint(); // 선택 상태 바로 반영을 위해 윈도우 다시 그리기
            }
        }

        private void ScanFiles()
        {
            m_invalidFiles.Clear();
            string[] allFiles = Directory.GetFiles(Application.dataPath, "*.cs", SearchOption.AllDirectories);

            foreach (string file in allFiles)
            {
                string content = File.ReadAllText(file);
                if (HasNonCrLfLineEnding(content))
                {
                    m_invalidFiles.Add(file);
                }
            }
        }

        private void FixFiles(List<string> files)
        {
            foreach (string file in files)
            {
                string content = File.ReadAllText(file);
                string normalizedContent = content.Replace(k_crLf, k_lf).Replace(k_cr, k_lf);
                string newContent = normalizedContent.Replace(k_lf, k_crLf);
                File.WriteAllText(file, newContent, s_utf8EncodingWithBom);
            }

            AssetDatabase.Refresh();
        }

        private bool HasNonCrLfLineEnding(string content)
        {
            for (int i = 0; i < content.Length; i++)
            {
                char character = content[i];
                if (character == '\r')
                {
                    bool hasNextCharacter = i + 1 < content.Length;
                    if (!hasNextCharacter || content[i + 1] != '\n')
                    {
                        return true;
                    }

                    i++;
                    continue;
                }

                if (character == '\n')
                {
                    return true;
                }
            }

            return false;
        }
    }
}