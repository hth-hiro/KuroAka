using System;
using System.Collections.Concurrent;
using System.IO;
using System.Text;
using System.Threading;
using UnityEngine;

namespace KuroAka
{
    public static class FileLogSink
    {
        public readonly struct LogEntry
        {
            public readonly DateTime Timestamp;
            public readonly LogType Type;
            public readonly string Condition;
            public readonly string StackTrace;

            public LogEntry(DateTime timestamp, LogType type, string condition, string stackTrace)
            {
                Timestamp = timestamp;
                Type = type;
                Condition = condition;
                StackTrace = stackTrace;
            }
        }

        private static readonly ConcurrentQueue<LogEntry> s_fileQueue = new ConcurrentQueue<LogEntry>();
#if DEVELOPMENT_BUILD && !UNITY_EDITOR && KUROAKA_DEV_CONSOLE
        private static readonly ConcurrentQueue<LogEntry> s_uiQueue = new ConcurrentQueue<LogEntry>();
#endif
        private static readonly AutoResetEvent s_queueSignal = new AutoResetEvent(false);
        private static readonly object s_initLock = new object();

        private static Thread s_workerThread;
        private static volatile bool s_isRunning;
        private static int s_initialized;
        private static string s_logsDirectoryPath;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            if (Interlocked.Exchange(ref s_initialized, 1) == 1)
            {
                return;
            }

            lock (s_initLock)
            {
                // Unity API must be accessed on the main thread.
                s_logsDirectoryPath = Path.Combine(Application.persistentDataPath, "Logs");

                s_isRunning = true;
                s_workerThread = new Thread(ProcessFileQueue)
                {
                    IsBackground = true,
                    Name = "KuroAka.FileLogSink"
                };
                s_workerThread.Start();

                Application.logMessageReceivedThreaded += OnLogMessageReceivedThreaded;
                Application.quitting += Shutdown;
            }
        }

        private static void OnLogMessageReceivedThreaded(string condition, string stackTrace, LogType type)
        {
            try
            {
                var entry = new LogEntry(DateTime.Now, type, condition, stackTrace);

                if (ShouldWriteToFile(type))
                {
                    s_fileQueue.Enqueue(entry);
                    s_queueSignal.Set();
                }

#if DEVELOPMENT_BUILD && !UNITY_EDITOR && KUROAKA_DEV_CONSOLE
                s_uiQueue.Enqueue(entry);
#endif
            }
            catch
            {
                // Prevent recursive logging failures from the logging callback.
            }
        }

        private static bool ShouldWriteToFile(LogType type)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return type == LogType.Warning
                || type == LogType.Error
                || type == LogType.Exception
                || type == LogType.Assert;
#else
            return type == LogType.Error
                || type == LogType.Exception
                || type == LogType.Assert;
#endif
        }

        private static void ProcessFileQueue()
        {
            string logsDirectoryPath = s_logsDirectoryPath;
            if (string.IsNullOrEmpty(logsDirectoryPath))
            {
                return;
            }

            Directory.CreateDirectory(logsDirectoryPath);

            string logFilePath = Path.Combine(logsDirectoryPath, $"kuroaka_{DateTime.Now:yyyyMMdd}.log");

            using (var writer = new StreamWriter(logFilePath, true, new UTF8Encoding(false)))
            {
                while (s_isRunning || !s_fileQueue.IsEmpty)
                {
                    if (s_fileQueue.TryDequeue(out LogEntry entry))
                    {
                        writer.WriteLine(FormatEntry(entry));
                        writer.Flush();
                        continue;
                    }

                    s_queueSignal.WaitOne(50);
                }
            }
        }

#if DEVELOPMENT_BUILD && !UNITY_EDITOR && KUROAKA_DEV_CONSOLE
        public static bool TryDequeueUi(out LogEntry entry)
        {
            return s_uiQueue.TryDequeue(out entry);
        }
#endif

        private static string FormatEntry(LogEntry entry)
        {
            if (entry.Type == LogType.Exception || entry.Type == LogType.Error || entry.Type == LogType.Assert)
            {
                return $"[{entry.Timestamp:yyyy-MM-dd HH:mm:ss.fff}] [{entry.Type}] {entry.Condition}\n{entry.StackTrace}";
            }

            return $"[{entry.Timestamp:yyyy-MM-dd HH:mm:ss.fff}] [{entry.Type}] {entry.Condition}";
        }

        private static void Shutdown()
        {
            if (Interlocked.Exchange(ref s_initialized, 0) == 0)
            {
                return;
            }

            Application.logMessageReceivedThreaded -= OnLogMessageReceivedThreaded;
            Application.quitting -= Shutdown;

            s_isRunning = false;
            s_queueSignal.Set();

            if (s_workerThread != null && s_workerThread.IsAlive)
            {
                s_workerThread.Join(1000);
            }
        }
    }
}
