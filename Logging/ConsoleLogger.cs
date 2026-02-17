using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace DungeonMasterToolkit.Common.Logging
{
    public class ConsoleLogger : Logger
    {
        public bool Disabled = false;

        private static readonly object consoleLock = new object();
        public ConsoleLogger(LogLevel minLogLevel = LogLevel.Trace) : this(
            new ConsoleLogSettings()
            {
            })
        {
        }

        public ConsoleLogger(ConsoleLogSettings settings) : base(settings)
        {
            Logging.Log.Info("Created new ConsoleLogger");

            try
            {
                if (false == string.IsNullOrWhiteSpace(settings.ConsoleTitle))
                {
                    Console.Title = settings.ConsoleTitle;
                }
            }
            catch (Exception ex)
            {
                Logging.Log.Error("Unable to set console title", ex);
                Disabled = true;
            }
        }

        protected override void Log_Inner(string message, LogLevel level, Exception ex = null)
        {
            if (Disabled)
                return;

            var now = DateTime.Now.ToString("HH:mm:ss.fff");
            lock (consoleLock)
            {
                Console.ForegroundColor = ConsoleColor.White;
                Console.Write(now);
                switch (level)
                {
                    case LogLevel.Trace:
                        Console.ForegroundColor = ConsoleColor.Blue;
                        break;
                    case LogLevel.Debug:
                        Console.ForegroundColor = ConsoleColor.DarkGreen;
                        break;
                    case LogLevel.Info:
                        Console.ForegroundColor = ConsoleColor.Green;
                        break;
                    case LogLevel.Warn:
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        break;
                    case LogLevel.Error:
                        Console.ForegroundColor = ConsoleColor.Red;
                        break;
                    case LogLevel.Critical:
                        Console.ForegroundColor = ConsoleColor.Magenta;
                        break;
                    case LogLevel.None:
                    default:
                        Console.ForegroundColor = ConsoleColor.Gray;
                        break;
                }

                if (level == LogLevel.Error || level == LogLevel.Critical)
                {
                    new Thread(() => Console.Beep(1500, 200)).Start();
                }

                Console.Write($" {level,-6} ");
                Console.ForegroundColor = ConsoleColor.White;
                Console.WriteLine(message);
                if (ex != null)
                    Console.WriteLine(ex.Message);
            }
        }
    }

    public class ConsoleLogSettings : LogSettings
    {
        public string ConsoleTitle { get; set; } = "Console";
    }
}
