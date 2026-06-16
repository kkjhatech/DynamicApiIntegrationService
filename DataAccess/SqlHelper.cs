using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace DynamicApiIntegrationService.DataAccess
{
    public sealed class SqlHelper : IDisposable
    {
        private readonly string _connectionString;
        private SqlConnection _connection;
        private SqlTransaction _transaction;
        private bool _disposed;

        public SqlHelper()
        {
            _connectionString = ConfigurationManager.ConnectionStrings["DefaultConnection"]?.ConnectionString
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found in App.config.");
        }

        public SqlHelper(string connectionString)
        {
            _connectionString = connectionString
                ?? throw new ArgumentNullException(nameof(connectionString));
        }

        private SqlConnection GetConnection()
        {
            if (_connection == null)
            {
                _connection = new SqlConnection(_connectionString);
            }
            if (_connection.State == ConnectionState.Closed || _connection.State == ConnectionState.Broken)
            {
                _connection.Open();
            }
            return _connection;
        }

        public void BeginTransaction()
        {
            if (_transaction != null)
                throw new InvalidOperationException("Transaction already in progress.");
            _transaction = GetConnection().BeginTransaction();
        }

        public void CommitTransaction()
        {
            if (_transaction == null)
                throw new InvalidOperationException("No transaction in progress.");
            _transaction.Commit();
            _transaction.Dispose();
            _transaction = null;
        }

        public void RollbackTransaction()
        {
            if (_transaction == null)
                throw new InvalidOperationException("No transaction in progress.");
            _transaction.Rollback();
            _transaction.Dispose();
            _transaction = null;
        }

        public SqlCommand CreateCommand(string commandText, CommandType commandType = CommandType.Text)
        {
            var cmd = new SqlCommand(commandText, GetConnection())
            {
                CommandType = commandType,
                CommandTimeout = 60
            };
            if (_transaction != null)
            {
                cmd.Transaction = _transaction;
            }
            return cmd;
        }

        public void AddParameter(SqlCommand cmd, string parameterName, object value)
        {
            cmd.Parameters.AddWithValue(parameterName, value ?? DBNull.Value);
        }

        public int ExecuteNonQuery(string commandText, CommandType commandType = CommandType.Text,
            Action<SqlCommand> parameterSetup = null)
        {
            using (var cmd = CreateCommand(commandText, commandType))
            {
                parameterSetup?.Invoke(cmd);
                return cmd.ExecuteNonQuery();
            }
        }

        public object ExecuteScalar(string commandText, CommandType commandType = CommandType.Text,
            Action<SqlCommand> parameterSetup = null)
        {
            using (var cmd = CreateCommand(commandText, commandType))
            {
                parameterSetup?.Invoke(cmd);
                return cmd.ExecuteScalar();
            }
        }

        public DataTable ExecuteDataTable(string commandText, CommandType commandType = CommandType.Text,
            Action<SqlCommand> parameterSetup = null)
        {
            using (var cmd = CreateCommand(commandText, commandType))
            {
                parameterSetup?.Invoke(cmd);
                using (var reader = cmd.ExecuteReader())
                {
                    var dt = new DataTable();
                    dt.Load(reader);
                    return dt;
                }
            }
        }

        public void ExecuteReader(string commandText, CommandType commandType,
            Action<SqlCommand> parameterSetup, Action<SqlDataReader> readCallback)
        {
            using (var cmd = CreateCommand(commandText, commandType))
            {
                parameterSetup?.Invoke(cmd);
                using (var reader = cmd.ExecuteReader())
                {
                    readCallback(reader);
                }
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _transaction?.Dispose();
            _connection?.Dispose();
            _disposed = true;
        }
    }
}
