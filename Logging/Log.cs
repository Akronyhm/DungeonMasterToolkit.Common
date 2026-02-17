using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DungeonMasterToolkit.Common.Logging;

public static class Log
{
    private static List<Logger> logHandlers = [];

    private static void CurrentDomain_UnhandeledException(object sender, UnhandledExceptionEventArgs e)
    {
    }

    private static UnhandledExceptionEventHandler unhandledEventHandler = null;

    public static void AddLogger(Logger logger)
    {
        if (unhandledEventHandler == null)
        {
            unhandledEventHandler = new UnhandledExceptionEventHandler(CurrentDomain_UnhandeledException);
            AppDomain.CurrentDomain.UnhandledException += unhandledEventHandler;
        }
        logHandlers.Add(logger);
    }

    public static void Stop()
    {
        foreach (var logger in logHandlers)
        {
            if (logger is IDisposable dispLogger)
            {
                dispLogger.Dispose();
            }
        }
        logHandlers.Clear();
    }

    public static void Info(string message, Exception ex = null)
    {
        WriteLog(message, LogLevel.Info, ex);
    }

    public static void Warn(string message, Exception ex = null)
    {
        WriteLog(message, LogLevel.Warn, ex);
    }

    public static void Debug(string message, Exception ex = null)
    {
        WriteLog(message, LogLevel.Debug, ex);
    }

    public static void Trace(string message, Exception ex = null)
    {
        WriteLog(message, LogLevel.Trace, ex);
    }

    public static void Error(string message, Exception ex = null)
    {
        WriteLog(message, LogLevel.Error, ex);
    }

    public static void WriteLog(string message, LogLevel level, Exception ex = null)
    {
        var tId = Thread.CurrentThread.ManagedThreadId;
        var msg = $"[{tId.ToString().PadLeft(4, '0')}] {message} ";

        foreach (var log in logHandlers)
        {
            log.Log(msg, level, ex);
        }
    }

    public static void WriteLog(string category, string message, LogLevel level, Exception ex = null)
    {
        var tId = Thread.CurrentThread.ManagedThreadId;
        var msg = $"[{tId.ToString().PadLeft(4, '0')}] {message} ";

        foreach (var log in logHandlers)
        {
            log.Log(category, msg, level, ex);
        }
    }
}
