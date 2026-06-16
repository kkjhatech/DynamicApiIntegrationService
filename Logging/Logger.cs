using System;
using System.Configuration;
using System.Diagnostics;
using System.IO;

namespace DynamicApiIntegrationService.Logging
{
    public sealed class Logger
    {
        private static readonly Lazy<Logger> _instance = new Lazy<Logger>(() => new Logger());
        public static Logger Instance => _instance.Value;

        private readonly string _logFilePath;
        private readonly string _logLevel;
        private readonly object _lockObj = new object();

        private Logger()
        {
            _logFilePath = ConfigurationManager.AppSettings["LogFilePath"]
                ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");

            _logLevel = ConfigurationManager.AppSettings["LogLevel"] ?? "INFO";

            if (!Directory.Exists(_logFilePath))
            {
                Directory.CreateDirectory(_logFilePath);
            }
        }

        public void LogInfo(string message)
        {
            WriteLog("INFO", message);
        }

        public void LogWarning(string message)
        {
            WriteLog("WARN", message);
        }

        public void LogError(string message, Exception ex = null)
        {
            if (ex != null)
            {
                WriteLog("ERROR", $"{message} | Exception: {ex.Message} | StackTrace: {ex.StackTrace}");
            }
            else
            {
                WriteLog("ERROR", message);
            }
        }

        public void LogDebug(string message)
        {
            WriteLog("DEBUG", message);
        }

        private void WriteLog(string level, string message)
        {
            if (!ShouldLog(level)) return;

            var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            var logEntry = $"{timestamp} [{level}] {message}";
            var logFileName = $"ServiceLog_{DateTime.Now:yyyyMMdd}.log";
            var fullPath = Path.Combine(_logFilePath, logFileName);

            lock (_lockObj)
            {
                try
                {
                    File.AppendAllText(fullPath, logEntry + Environment.NewLine);
                }
                catch
                {

                }
            }

            try
            {
                Console.WriteLine(logEntry);
                Console.Out.Flush();
            }
            catch
            {
            }

            Debug.WriteLine(logEntry);
        }

        private bool ShouldLog(string level)
        {
            var levels = new[] { "DEBUG", "INFO", "WARN", "ERROR" };
            var configIndex = Array.IndexOf(levels, _logLevel.ToUpperInvariant());
            var messageIndex = Array.IndexOf(levels, level);

            if (configIndex < 0) configIndex = 1;
            return messageIndex >= configIndex;
        }
    }
}
