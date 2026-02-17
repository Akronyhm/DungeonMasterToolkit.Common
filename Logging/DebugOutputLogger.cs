using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DungeonMasterToolkit.Common.Logging
{
    public sealed class DebugOutputLogger : Logger
    {
        public DebugOutputLogger(LogLevel minLogLevel = LogLevel.Trace) : base(new LogSettings { MinimumLogLevel = minLogLevel })
        {
        }

        protected override void Log_Inner(string message, LogLevel level, Exception ex = null)
        {
            var now = DateTime.Now.ToString("HH:mm:ss.fff");
            System.Diagnostics.Debug.WriteLine($@"{now} {level,-6} {message}");
            if (ex != null)
            {
                System.Diagnostics.Debug.WriteLine(ex);
            }
        }
    }
}
