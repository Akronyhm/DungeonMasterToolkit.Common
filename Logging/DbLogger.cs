using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DungeonMasterToolkit.Common.Logging
{
    public sealed class DbLogger : Logger, IDisposable
    {
        public class LogMessage
        {
            public string ThreadId { get; set; }
            public string Message { get; set; }
            public string Exception { get; set; }
            public string Type { get; set; }
            public DateTime TimeStamp { get; set; }
            public string MachineName { get; set; }
            public string MethodName { get; set; }
        }

        private readonly AutoResetEvent waiter = new AutoResetEvent(false);
        private readonly object _lock = new object();
        private readonly object _fLock = new object();
        private readonly List<LogMessage> logList = [];
        private bool running = true;


        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int EnqueuedLogCount
        {
            get
            {
                lock (_lock)
                {
                    return logList.Count;
                }
            }
        }
        public int MaxAgeDaysInTable
        {
            get { return maxAgeDaysInTable; }
            set
            {
                Logging.Log.Info($"DbLogger.MaxAgeDaysInTable = {value}");
            }
        }
        public int MaxRowsInTable
        {
            get { return maxRowsInTable; }
            set
            {
                Logging.Log.Info($"DbLogger.MaxRowsInTable = {value}");
            }
        }
        public string Command
        {
            get { return command; }
            set
            {
                Logging.Log.Info($"DbLogger.Command = {value}");
            }
        }
        public string LogConnectionString
        {
            get { return logConnectionString; }
            set
            {
                Logging.Log.Info($"DbLogger.LogConnectionString = {value}");
            }
        }

        private int maxAgeDaysInTable = 120;
        private int maxRowsInTable = 10000;
        private string command = "LOG";
        private string logConnectionString = "";

        private readonly Thread workerThread = null;
        public DbLogger(DbLoggerSettings settings) : base(settings)
        {
            this.MaxAgeDaysInTable = settings.MaxAgeDaysInTable;
            this.MaxRowsInTable = settings.MaxRowsInTable;
            this.Command = settings.Command;
            this.LogConnectionString = settings.LogConnectionString;

            lock (_lock)
            {
                if (workerThread == null)
                {
                    workerThread = new Thread(_worker)
                    {
                        IsBackground = false,
                        Name = "DbLogger"
                    };
                    workerThread.Start();
                }
            }

            string msg = $"DbLogger created at connection: [{LogConnectionString}]    Max age [{MaxAgeDaysInTable}]    Max rows [{MaxRowsInTable}]";
            Logging.Log.Info(msg);
            Log_Inner(msg, LogLevel.Info);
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

            var name = new StackFrame(1).GetMethod().Name;
            Enqueue(new LogMessage
            {
                ThreadId = Thread.CurrentThread.ManagedThreadId.ToString(),
                Message = message,
                Exception = ex?.Message ?? "",
                Type = level.ToString(),
                TimeStamp = DateTime.UtcNow,
                MachineName = Environment.MachineName,
                MethodName = name
            });
        }

        private void Enqueue(LogMessage msg)
        {
            lock (_lock)
            {
                workerThread.IsBackground = false;
                logList.Add(msg);
                waiter.Set();
            }
        }

        private void _worker()
        {
            waiter.WaitOne();

            Thread.CurrentThread.IsBackground = false;
            Exception lastLogException = null;
            while (running || logList.Count > 0)
            {
                try
                {
                    List<LogMessage> workList = null;
                    int min = 0;
                    lock (_lock)
                    {
                        min = Math.Min(logList.Count, 100);
                        workList = [.. logList.GetRange(0, min)];
                    }

                    if (workList != null && workList.Count > 0)
                    {
                        lock (_fLock)
                        {
                            using (var conn = new SqlConnection(LogConnectionString))
                            {
                                conn.Open();
                                using (var trans = conn.BeginTransaction())
                                {
                                    using (var copy = new SqlBulkCopy(conn, SqlBulkCopyOptions.Default, trans) { DestinationTableName = "dbo.Core_Log" })
                                    {
                                        try
                                        {
                                            var dataTable = workList.AsDataTable();
                                            dataTable.Columns.Cast<DataColumn>()
                                                .ToList()
                                                .ForEach(x => copy.ColumnMappings.Add(new SqlBulkCopyColumnMapping(x.ColumnName, x.ColumnName)));

                                            copy.WriteToServer(dataTable);
                                        }
                                        catch (Exception)
                                        {
                                            trans.Rollback();
                                            conn.Close();
                                        }
                                    }
                                    trans.Commit();
                                }
                            }
                        }
                    }

                    lock (_lock)
                    {
                        logList.RemoveRange(0, min);
                    }
                    if (lastLogException != null)
                    {
                        Logging.Log.Info($"Critical DbLogger exception resolved. Error was [{lastLogException.Message}]");
                        lastLogException = null;
                    }
                }
                catch (Exception ex)
                {
                    Thread.Sleep(50);
                    if (lastLogException == null || lastLogException.Message != ex.Message)
                    {
                        lastLogException = ex;
                        Logging.Log.WriteLog("DbLogger error", LogLevel.Critical, ex);
                    }
                }

                if (logList.Count == 0)
                {
                    Thread.CurrentThread.IsBackground = true;
                    waiter.WaitOne();

                    Thread.CurrentThread.IsBackground = false;
                }
            }
        }

    }
    public static class IEnumerableExtensions
    {
        public static DataTable AsDataTable<T>(this IEnumerable<T> data)
        {
            PropertyDescriptorCollection props = TypeDescriptor.GetProperties(typeof(T));
            var table = new DataTable();
            foreach (PropertyDescriptor prop in props)
            {
                table.Columns.Add(prop.Name, Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType);
            }
            foreach (T item in data)
            {
                DataRow row = table.NewRow();
                foreach (PropertyDescriptor prop in props)
                {
                    row[prop.Name] = prop.GetValue(item) ?? DBNull.Value;
                }
                table.Rows.Add(row);
            }
            return table;
        }
    }

    public sealed class DbLoggerSettings : LogSettings
    {
        public int MaxAgeDaysInTable { get; set; }
        public int MaxRowsInTable { get; set; }
        public string LogConnectionString { get; set; }
        public string Command { get; set; }
    }
}
