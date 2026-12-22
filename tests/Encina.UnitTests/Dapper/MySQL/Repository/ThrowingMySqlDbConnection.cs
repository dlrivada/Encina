using System.Data;
using System.Data.Common;
using MySqlConnector;

namespace Encina.UnitTests.Dapper.MySQL.Repository;

/// <summary>
/// A <see cref="DbConnection"/> that is always open and whose commands fail with a configured exception when
/// executed. It lets the Dapper repositories run their real insert path, including Dapper itself, without a server.
/// </summary>
internal sealed class ThrowingMySqlDbConnection(Exception failure) : DbConnection
{
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string ConnectionString { get; set; } = string.Empty;

    public override string Database => string.Empty;

    public override string DataSource => string.Empty;

    public override string ServerVersion => string.Empty;

    public override ConnectionState State => ConnectionState.Open;

    public override void ChangeDatabase(string databaseName)
    {
    }

    public override void Close()
    {
    }

    public override void Open()
    {
    }

    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) => throw new NotSupportedException();

    protected override DbCommand CreateDbCommand() => new ThrowingCommand(this, failure);

    private sealed class ThrowingCommand(DbConnection connection, Exception failure) : DbCommand
    {
        private readonly MySqlParameterCollection _parameters = new MySqlCommand().Parameters;

        [System.Diagnostics.CodeAnalysis.AllowNull]
        public override string CommandText { get; set; } = string.Empty;

        public override int CommandTimeout { get; set; }

        public override CommandType CommandType { get; set; } = CommandType.Text;

        public override bool DesignTimeVisible { get; set; }

        public override UpdateRowSource UpdatedRowSource { get; set; }

        protected override DbConnection? DbConnection { get; set; } = connection;

        protected override DbParameterCollection DbParameterCollection => _parameters;

        protected override DbTransaction? DbTransaction { get; set; }

        public override void Cancel()
        {
        }

        public override int ExecuteNonQuery() => throw failure;

        public override object? ExecuteScalar() => throw failure;

        public override void Prepare()
        {
        }

        public override Task<int> ExecuteNonQueryAsync(CancellationToken cancellationToken) => Task.FromException<int>(failure);

        public override Task<object?> ExecuteScalarAsync(CancellationToken cancellationToken) => Task.FromException<object?>(failure);

        protected override DbParameter CreateDbParameter() => new MySqlParameter();

        protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) => throw failure;
    }
}
