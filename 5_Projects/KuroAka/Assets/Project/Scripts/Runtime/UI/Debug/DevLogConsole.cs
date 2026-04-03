#if DEVELOPMENT_BUILD && !UNITY_EDITOR && KUROAKA_DEV_CONSOLE
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KuroAka
{
    public sealed class DevLogConsole : MonoBehaviour
    {
        private const int k_maxBufferedLogs = 500;
        private const int k_maxDrainPerFrame = 200;

        private readonly List<FileLogSink.LogEntry> m_buffer = new List<FileLogSink.LogEntry>(k_maxBufferedLogs);
        private Vector2 m_scrollPosition;
        private bool m_isVisible;
        private bool m_showLog = true;
        private bool m_showWarning = true;
        private bool m_showError = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            const string objectName = "[DevLogConsole]";
            GameObject existing = GameObject.Find(objectName);
            if (existing != null)
            {
                return;
            }

            var go = new GameObject(objectName);
            DontDestroyOnLoad(go);
            go.AddComponent<DevLogConsole>();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.backquoteKey.wasPressedThisFrame)
            {
                m_isVisible = !m_isVisible;
            }

            int drained = 0;
            while (drained < k_maxDrainPerFrame && FileLogSink.TryDequeueUi(out FileLogSink.LogEntry entry))
            {
                m_buffer.Add(entry);
                if (m_buffer.Count > k_maxBufferedLogs)
                {
                    m_buffer.RemoveAt(0);
                }

                drained++;
            }
        }

        private void OnGUI()
        {
            if (!m_isVisible)
            {
                return;
            }

            float width = Screen.width * 0.9f;
            float height = Screen.height * 0.55f;
            float x = (Screen.width - width) * 0.5f;
            float y = Screen.height - height - 20f;

            GUI.Box(new Rect(x, y, width, height), "Dev Log Console");

            GUILayout.BeginArea(new Rect(x + 10f, y + 30f, width - 20f, height - 40f));

            GUILayout.BeginHorizontal();
            m_showLog = GUILayout.Toggle(m_showLog, "Log");
            m_showWarning = GUILayout.Toggle(m_showWarning, "Warning");
            m_showError = GUILayout.Toggle(m_showError, "Error/Exception/Assert");
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Clear", GUILayout.Width(70f)))
            {
                m_buffer.Clear();
            }

            GUILayout.EndHorizontal();

            m_scrollPosition = GUILayout.BeginScrollView(m_scrollPosition);
            foreach (FileLogSink.LogEntry entry in m_buffer)
            {
                if (!ShouldRender(entry.Type))
                {
                    continue;
                }

                GUI.contentColor = GetColor(entry.Type);
                GUILayout.Label(BuildLine(entry));
            }

            GUI.contentColor = Color.white;
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private bool ShouldRender(LogType type)
        {
            if (type == LogType.Warning)
            {
                return m_showWarning;
            }

            if (type == LogType.Log)
            {
                return m_showLog;
            }

            return m_showError;
        }

        private static Color GetColor(LogType type)
        {
            if (type == LogType.Warning)
            {
                return Color.yellow;
            }

            if (type == LogType.Log)
            {
                return Color.white;
            }

            return Color.red;
        }

        private static string BuildLine(FileLogSink.LogEntry entry)
        {
            var sb = new StringBuilder(256);
            sb.Append('[').Append(entry.Timestamp.ToString("HH:mm:ss.fff")).Append("] ");
            sb.Append('[').Append(entry.Type).Append("] ");
            sb.Append(entry.Condition);

            if ((entry.Type == LogType.Exception || entry.Type == LogType.Error || entry.Type == LogType.Assert) &&
                !string.IsNullOrEmpty(entry.StackTrace))
            {
                sb.Append('\n').Append(entry.StackTrace);
            }

            return sb.ToString();
        }
    }
}
#endif
