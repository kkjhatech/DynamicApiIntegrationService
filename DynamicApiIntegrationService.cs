using System;
using System.Configuration;
using System.Data.SqlClient;
using System.ServiceProcess;
using System.Threading;
using DynamicApiIntegrationService.Business;
using DynamicApiIntegrationService.Logging;

namespace DynamicApiIntegrationService
{
    public partial class DynamicApiIntegrationService : ServiceBase
    {
        private readonly Logger _logger;
        private readonly ApiProcessor _apiProcessor;
        private Thread _processingThread;
        private volatile bool _isRunning;
        private readonly int _pollingIntervalSec;
        private readonly string _connectionString;

        public DynamicApiIntegrationService()
        {
            InitializeComponent();
            _logger = Logger.Instance;
            _apiProcessor = new ApiProcessor();
            _isRunning = false;

            _connectionString = ConfigurationManager.ConnectionStrings["DefaultConnection"]?.ConnectionString;
            _pollingIntervalSec = int.TryParse(
                ConfigurationManager.AppSettings["PollingIntervalSeconds"],
                out var interval) ? interval : 60;

            ServiceName = "DynamicApiIntegrationService";
            CanStop = true;
            CanPauseAndContinue = false;
            AutoLog = true;
        }

        public void StartService(string[] args)
        {
            OnStart(args);
        }

        public void StopService()
        {
            OnStop();
        }

        protected override void OnStart(string[] args)
        {
            try
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                _logger.LogInfo("Dynamic API Integration Service is starting...");
                Console.Out.Flush();

                TestDatabaseConnection();

                _isRunning = true;
                _processingThread = new Thread(ProcessLoop)
                {
                    IsBackground = true,
                    Name = "ApiProcessingThread"
                };
                _processingThread.Start();

                sw.Stop();
                _logger.LogInfo($"Service started successfully in {sw.ElapsedMilliseconds}ms.");
                Console.Out.Flush();
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed to start service", ex);
                Console.Out.Flush();
                throw;
            }
        }

        private void TestDatabaseConnection()
        {
            if (string.IsNullOrWhiteSpace(_connectionString))
            {
                _logger.LogError("Connection string 'DefaultConnection' is missing from App.config.");
                _logger.LogInfo("  Update <connectionStrings> in App.config with your SQL Server details.");
                Console.Out.Flush();
                return;
            }

            var builder = new SqlConnectionStringBuilder(_connectionString);
            _logger.LogInfo($"Testing connection to SQL Server: {builder.DataSource}, Database: {builder.InitialCatalog}");
            Console.Out.Flush();

            try
            {
                var testConnString = new SqlConnectionStringBuilder(_connectionString)
                {
                    ConnectTimeout = 5
                }.ConnectionString;

                using (var conn = new SqlConnection(testConnString))
                using (var cmd = new SqlCommand("SELECT 1", conn))
                {
                    cmd.CommandTimeout = 5;
                    conn.Open();
                    cmd.ExecuteScalar();
                    _logger.LogInfo("Database connection successful.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Database connection failed: {ex.Message}");
                _logger.LogInfo("Troubleshooting:");
                _logger.LogInfo("  1. Ensure SQL Server is running (Services > SQL Server)");
                _logger.LogInfo("  2. Check the connection string in App.config");
                var displayConn = string.IsNullOrEmpty(builder.Password)
                    ? _connectionString
                    : _connectionString.Replace(builder.Password, "****");
                _logger.LogInfo($"     Current: {displayConn}");
                _logger.LogInfo("  3. Run Database/01_Schema.sql and 02_StoredProcedures.sql against your DB");
                Console.Out.Flush();
            }
        }

        protected override void OnStop()
        {
            try
            {
                _logger.LogInfo("Service is stopping...");

                _isRunning = false;

                if (_processingThread != null && _processingThread.IsAlive)
                {
                    _processingThread.Join(TimeSpan.FromSeconds(30));
                }

                _logger.LogInfo("Service stopped gracefully.");
            }
            catch (Exception ex)
            {
                _logger.LogError("Error during service stop", ex);
            }
            finally
            {
                _apiProcessor?.Dispose();
            }
        }

        private void ProcessLoop()
        {
            while (_isRunning)
            {
                try
                {
                    _apiProcessor.ProcessAllApis();
                }
                catch (Exception ex)
                {
                    _logger.LogError("Unhandled exception in processing loop", ex);
                }

                if (_isRunning)
                {
                    Thread.Sleep(TimeSpan.FromSeconds(_pollingIntervalSec));
                }
            }
        }
    }
}
