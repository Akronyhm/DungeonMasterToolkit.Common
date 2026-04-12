using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices.Marshalling;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;

namespace DungeonMasterToolkit.Common.Logging
{
    public sealed class FileLogger : Logger, IDisposable
    {
        private sealed class LogMessage
        {
            public int ThreadId { get; set; }
            public string Message { get; set; }
            public DateTime TimeStamp { get; set; }
            public LogLevel Type { get; set; }
            public Exception Exception { get; set; }
            public override string ToString()
            {
                return $"{TimeStamp,-26:yyyy-MM-dd HH:mm:ss.fff}{Type,-9} {Message} {(Exception == null ? "" : "\\r\\n")}{Exception}";
            }
        }

        private string logFolder;
        private long maxFileSizeKb = 10000;
        private long maxFolderSizeKb = 4000000;
        private Thread workerThread = null;
        private string currentLogfileShort = "";
        private string logPrefix = "Log";
        private int maxNumberOfDays = 365;
        private AutoResetEvent waiter = new AutoResetEvent(false);
        private readonly object _lock = new object();
        private readonly object _fLock = new object();
        private List<LogMessage> LogList = [];
        private bool running = true;

        public string LogFolder
        {
            get
            {
                return logFolder;
            }
            private set
            {
                var dirFolder = new DirectoryInfo(value);
                if (false == dirFolder.Exists)
                {
                    dirFolder.Create();
                }
                logFolder = value;
                Logging.Log.Info("FileLogger.LogDirectory = " + dirFolder.FullName);
            }
        }
        public long MaxFileSizeKb
        {
            get { return maxFileSizeKb; }
            private set
            {
                maxFileSizeKb = value;
                Logging.Log.Info("FileLogger.MaxFileSizeKb = " + value);
            }
        }

        public long MaxFolderSizeKb
        {
            get { return maxFolderSizeKb; }
            private set
            {
                maxFolderSizeKb = value;
                Logging.Log.Info("FileLogger.MaxFolderSizeKb = " + value);
            }
        }

        public int EnqueuedLogCount
        {
            get
            {
                lock (_lock)
                {
                    return LogList.Count;
                }
            }
        }

        public string CurrentLogFile
        {
            get
            {
                return Path.Combine(LogFolder, currentLogfileShort);
            }
        }


        public FileLogger(FileLoggerSettings settings) : base(settings)
        {
            LogFolder = settings.Folder;
            MaxFolderSizeKb = settings.MaxFolderSizeKb;
            MaxFileSizeKb = settings.MaxFileSizeKb;
            logPrefix = settings.FilePrefix;
            maxNumberOfDays = settings.MaxDaysToKeep;

            lock (_lock)
            {
                if (workerThread == null)
                {
                    workerThread = new Thread(_worker)
                    {
                        IsBackground = true,
                        Name = "Logging"
                    };
                    workerThread.Start();
                }
            }
        }

        public void Dispose()
        {
            running = false;
            waiter.Set();
            workerThread.Join(5000);
        }

        protected override void Log_Inner(string message, LogLevel level, Exception ex = null)
        {
            if (level < Settings.MinimumLogLevel)
                return;
            Enqueue(new()
            {
                ThreadId = Thread.CurrentThread.ManagedThreadId,
                Message = message,
                Exception = ex,
                Type = level,
                TimeStamp = DateTime.Now
            });
        }

        private void Enqueue(LogMessage message)
        {
            lock (_lock)
            {
                workerThread.IsBackground = false;
                LogList.Add(message);
                waiter.Set();
            }
        }

        private void _worker()
        {
            waiter.WaitOne();
            Thread.CurrentThread.IsBackground = false;
            var files = Directory.GetFiles(LogFolder, $"{logPrefix}[*].txt", SearchOption.TopDirectoryOnly).OrderBy(f=>f).ToArray();
            if (files.Length > 0)
                currentLogfileShort = Path.GetFileName(files.LastOrDefault());

            Exception lastLogException = null;
            while (running || LogList.Count > 0)
            {
                try
                {
                    RotateLogs();

                    List<LogMessage> tempList = null;
                    int min = 0;
                    lock (_lock)
                    {
                        min = Math.Min(LogList.Count, 100);
                        tempList = LogList.GetRange(0, min);
                    }

                    if (tempList != null && tempList.Count > 0)
                    {
                        var sb = new StringBuilder();
                        foreach (var log in tempList)
                        {
                            sb.AppendLine(log.ToString());
                        }
                        lock (_fLock)
                        {
                            using (var fs = new FileStream(CurrentLogFile,
                                FileMode.Append,
                                FileAccess.Write,
                                FileShare.Read))
                            using (var sw = new StreamWriter(fs, Encoding.UTF8))
                            {
                                sw.Write(sb.ToString());
                            }
                        }
                    }
                    lock (_lock)
                    {
                        LogList.RemoveRange(0, min);
                    }
                    if (lastLogException != null)
                    {
                        Logging.Log.Info($"Critical FileLogger exception resolved. Error was [{lastLogException.Message}]");
                        lastLogException = null;
                    }
                }
                catch (Exception e)
                {
                    Thread.Sleep(50);
                    if (lastLogException == null || lastLogException.Message != e.Message)
                    {
                        lastLogException = e;
                        Logging.Log.WriteLog("FileLogger error", LogLevel.Critical, e);
                    }
                }

                if (LogList.Count == 0)
                {
                    Thread.CurrentThread.IsBackground = true;
                    waiter.WaitOne();
                    Thread.CurrentThread.IsBackground = false;
                }
            }
        }

        private void RotateLogs()
        {
            lock (_fLock)
            {
                if (string.IsNullOrWhiteSpace(currentLogfileShort)
                    || currentLogfileShort.Substring(logPrefix.Length + 1, 6) != DateTime.Now.ToString("yyMMdd")
                    || (File.Exists(CurrentLogFile) && new FileInfo(CurrentLogFile).Length / 1024 >= MaxFileSizeKb))
                {
                    currentLogfileShort = $"{logPrefix}[{DateTime.Now:yyMMdd-HHmmssfff}].txt";
                    System.Diagnostics.Trace.WriteLine($"NEW FILE {currentLogfileShort}");
                }

                var files = Directory.GetFiles(LogFolder, $"{logPrefix}[*].txt", SearchOption.TopDirectoryOnly)
                    .OrderBy(f => f)
                    .Select(o => new FileInfo(o))
                    .ToArray();

                var dirSize = files.Sum(o => o.Length) / 1024;
                if (dirSize > MaxFolderSizeKb)
                {
                    files.First().Delete();
                }

                var deleteOlderThan = DateTime.Today.AddDays(-maxNumberOfDays);
                for (var i = files.Length - 1; i >= 0; i--)
                {
                    if (files[i].CreationTime < deleteOlderThan)
                        files[i].Delete();
                }
            }
        }
    }

    public class FileLoggerSettings : LogSettings
    {
        public string Folder { get; set; } = Path.Combine(Utilities.Utils.GetExecutingDirectory(), "Logs");
        public long MaxFolderSizeKb { get; set; } = 4000000;
        public long MaxFileSizeKb { get; set; } = 10000;
        public string FilePrefix { get; set; } = "Log";
        public int MaxDaysToKeep { get; set; } = 365;
    }


}
