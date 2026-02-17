using System.Xml.Serialization;

namespace DungeonMasterToolkit.Common.Logging;

[XmlInclude(typeof(ConsoleLogSettings))]
[XmlInclude(typeof(FileLoggerSettings))]
[XmlInclude(typeof(DbLoggerSettings))]
public class LogSettings
{
    public LogLevel MinimumLogLevel { get; set; } = LogLevel.Trace;

    public LogFilter[] LogFilters { get; set; } = [
        new(){CategoryName = "Microsoft.EntityFrameworkCore.ChangeTracking", MinimumLogLevel = LogLevel.Warn },
        new(){CategoryName = "Microsoft.EntityFrameworkCore.Database.Connection", MinimumLogLevel = LogLevel.Warn },
        new(){CategoryName = "Microsoft.EntityFrameworkCore.Database.Transaction", MinimumLogLevel = LogLevel.Warn },
        new(){CategoryName = "Microsoft.EntityFrameworkCore.Infrastructure", MinimumLogLevel = LogLevel.Warn },
        new(){CategoryName = "Microsoft.EntityFrameworkCore.Model", MinimumLogLevel = LogLevel.Warn },
        new(){CategoryName = "Microsoft.EntityFrameworkCore.Query", MinimumLogLevel = LogLevel.Warn },
        new(){CategoryName = "Microsoft.EntityFrameworkCore.Update", MinimumLogLevel = LogLevel.Warn },
        new(){CategoryName = "Microsoft.AspNetCore.Authorization.DefaultAuthorizationService", MinimumLogLevel = LogLevel.Warn },
        new(){CategoryName = "RawResponseLogger", MinimumLogLevel = LogLevel.Warn, RegexLogLevelChangers = [new() { NewLogLevel = LogLevel.Trace}]},
        new(){CategoryName = "Microsoft.EntityFrameworkCore.Database.Command", MinimumLogLevel = LogLevel.Warn, RegexLogLevelChangers = [new()
        {
            Regex = @"Executed DbCommand \((\d{4,})ms\)",
            NewLogLevel = LogLevel.Warn
        }]}];
}
