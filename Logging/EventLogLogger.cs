using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;

namespace DungeonMasterToolkit.Common.Logging
{
    public sealed class EventLogLogger : Logger, IDisposable
    {
        private class LogMessage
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

        private AutoResetEvent waiter = new AutoResetEvent(false);
        private readonly object _lock = new object();
        private List<LogMessage> LogList = [];
        private bool running = true;

        private Thread workerThread = null;
        private EventLog eventLog = null;
        public EventLogLogger(EventLog existingEventLog, LogLevel minLogLevel = LogLevel.Critical) : base(new LogSettings { MinimumLogLevel = minLogLevel })
        {
            eventLog = existingEventLog;
            Init();
        }

        public EventLogLogger(string logName, LogLevel minLogLevel = LogLevel.Critical) : base(new LogSettings { MinimumLogLevel = minLogLevel })
        {
            eventLog = new EventLog("Application", Environment.MachineName, logName);
            Init();
        }

        public void Init()
        {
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
            Logging.Log.Info($"EventLogLogger {eventLog?.Log ?? "ERR-NOLOG"} created");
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
            {
                return;
            }

            Enqueue(new LogMessage
            {
                ThreadId = Thread.CurrentThread.ManagedThreadId,
                Message = message,
                Exception = ex,
                TimeStamp = DateTime.UtcNow,
                Type = level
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

            Exception lastLogException = null;
            while (running || LogList.Count > 0)
            {
                try
                {
                    int min = Math.Min(LogList.Count, 100);
                    List<LogMessage> workList = null;
                    lock (_lock)
                    {
                        workList = [.. LogList.GetRange(0, min)];
                    }
                    if (workList != null && workList.Count > 0)
                    {
                        foreach (var log in workList)
                        {
                            eventLog.WriteEntry(log.ToString(), LevelToEntryType(log.Type));
                        }
                    }
                    lock (_lock)
                    {
                        LogList.RemoveRange(0, min);
                    }
                    if (lastLogException != null)
                    {
                        Logging.Log.Info($"Critical EventLogger exception resolved. Last error was [{lastLogException.Message}]");
                        lastLogException = null;
                    }
                }
                catch (Exception ex)
                {
                    Thread.Sleep(50);
                    if (lastLogException == null || lastLogException.Message != ex.Message)
                    {
                        lastLogException = ex;
                        Logging.Log.WriteLog("EventLogger error", LogLevel.Critical, ex);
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

        private EventLogEntryType LevelToEntryType(LogLevel type) => type switch
        {
            LogLevel.Warn => EventLogEntryType.Warning,
            LogLevel.Error or LogLevel.Critical => EventLogEntryType.Error,
            _ => EventLogEntryType.Information,
        };
    }
}
