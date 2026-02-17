namespace DungeonMasterToolkit.Common.Logging;

public class LogFilter
{
    public string CategoryName { get; set; }
    public List<RegexLogLevelChanger> RegexLogLevelChangers { get; set; } = null;

    public LogLevel MinimumLogLevel { get; set; }
}
