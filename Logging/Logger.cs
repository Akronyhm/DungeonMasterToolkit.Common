using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DungeonMasterToolkit.Common.Logging;

public enum LogLevel
{
    Trace = 0,
    Debug = 1,
    Info = 2,
    Warn = 3,
    Error = 4,
    Critical = 5,
    None = 6
}
public abstract class Logger
{
    public LogSettings Settings { get; set; }
    private Dictionary<string, LogFilter> LogFilters = new();

    public Logger(LogSettings settings)
    {
        this.Settings = settings;
        if (this.Settings.LogFilters != null)
        {
            foreach (var filter in this.Settings.LogFilters)
            {
                LogFilters[filter.CategoryName] = filter;
            }
        }
    }

    public void Log(string message, LogLevel level, Exception ex = null)
    {
        if (level >= Settings.MinimumLogLevel)
        {
            Log_Inner(message, level, ex);
        }
    }

    public void Log(string category, string message, LogLevel level, Exception ex = null)
    {
        var minLevel = Settings.MinimumLogLevel;
        if (LogFilters.ContainsKey(category))
        {
            minLevel = LogFilters[category].MinimumLogLevel;
            if (LogFilters[category].RegexLogLevelChangers != null)
            {
                foreach (var rgx in LogFilters[category].RegexLogLevelChangers)
                {
                    if (level < rgx.NewLogLevel)
                    {
                        if (string.IsNullOrWhiteSpace(rgx.Regex) || System.Text.RegularExpressions.Regex.IsMatch(message, rgx.Regex))
                        {
                            level = rgx.NewLogLevel;
                        }
                    }
                }
            }
        }
        if (level >= minLevel)
        {
            Log_Inner(message, level, ex);
        }
    }

    protected abstract void Log_Inner(string message, LogLevel level, Exception ex = null);
}
