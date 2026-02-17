using Microsoft.Extensions.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DungeonMasterToolkit.Common.Logging
{
    public sealed class FLoggingProvider : ILoggerProvider, ILoggerFactory, ISupportExternalScope
    {
        public static FLoggingProvider Instance { get; private set; }
        ConcurrentDictionary<string, ILogger> loggers = new ConcurrentDictionary<string, ILogger>();
        IExternalScopeProvider fScopeProvider;
        internal IExternalScopeProvider ScopeProvider
        {
            get
            {
                if (fScopeProvider == null)
                    fScopeProvider = new LoggerExternalScopeProvider();
                return fScopeProvider;
            }
        }

        public FLoggingProvider(string eventLogName, LogSettings[] logSettings)
        {
            if (System.Diagnostics.Debugger.IsAttached)
            {
                Log.AddLogger(new DebugOutputLogger());
            }
            Log.AddLogger(new EventLogLogger(eventLogName));

            if (logSettings != null)
            {
                foreach (var setting in logSettings)
                {
                    if (setting is FileLoggerSettings flSetting)
                    {
                        Log.AddLogger(new FileLogger(flSetting));
                    }
                    else if (setting is DbLoggerSettings dlSetting)
                    {
                        Log.AddLogger(new DbLogger(dlSetting));
                    }
                    else if (setting is ConsoleLogSettings clSetting)
                    {
                        Log.AddLogger(new ConsoleLogger(clSetting));
                    }
                }
            }
            Instance = this;
        }


        public void AddProvider(ILoggerProvider provider)
        {
            throw new NotImplementedException();
        }

        public ILogger CreateLogger(string categoryName)
        {
            return loggers.GetOrAdd(categoryName, (category) => { return new FLogWrapper(this, categoryName); });
        }

        public void Dispose()
        {
            Log.Info("Stopping loggers");
            Log.Stop();
        }

        public void SetScopeProvider(IExternalScopeProvider scopeProvider)
        {
            fScopeProvider = scopeProvider;
        }
    }

    public class FLogWrapper : ILogger
    {
        private string CategoryName { get; set; }
        public LogLevel MinLogLevel = LogLevel.Trace;
        private FLoggingProvider Provider;

        public FLogWrapper(FLoggingProvider provider, string categoryName, LogLevel minLogLevel = LogLevel.Trace)
        {
            CategoryName = categoryName;
            MinLogLevel = minLogLevel;
            Provider = provider;
        }

        public void Log<TState>(Microsoft.Extensions.Logging.LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            string ctx = "";
            Provider.ScopeProvider.ForEachScope((value, loggingProps) =>
            {
                if (value is LoggerWrapperContext logCtx)
                {
                    ctx += logCtx.ToString();
                }
            }, state);
            var level = (LogLevel)(int)logLevel;
            var formatted = formatter(state, exception);
            Logging.Log.WriteLog(CategoryName, $"{ctx} {formatted}", level, exception);
        }

        public bool IsEnabled(Microsoft.Extensions.Logging.LogLevel logLevel)
        {
            return true;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            return Provider.ScopeProvider.Push(state);
        }
    }

    public class LoggerWrapperContext
    {
        private static int GlobalSequenceNumber = 0;
        private static object _lock = new object();

        private int SequenceNumber;
        private string Context;
        private System.Diagnostics.Stopwatch Stopwatch { get; }

        public LoggerWrapperContext(string ctx)
        {
            lock (_lock)
            {
                if (GlobalSequenceNumber++ > 999999)
                    GlobalSequenceNumber = 1;
            }
            SequenceNumber = GlobalSequenceNumber;
            Stopwatch = System.Diagnostics.Stopwatch.StartNew();
            Context = ctx;
        }

        public override string ToString()
        {
            return $"CTX[{SequenceNumber.ToString().PadLeft(6,'0')}] E [{Stopwatch.ElapsedMilliseconds}ms] {Context}";
        }
    }
}
