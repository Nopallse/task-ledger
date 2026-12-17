using System.Data;
using Oracle.ManagedDataAccess.Client;
using TaskManager.Api.Application.Interfaces;

namespace TaskManager.Api.Infrastructure.Persistence;

public sealed class OracleConnectionFactory(IConfiguration configuration) : IDbConnectionFactory
{
    private readonly string _connectionString = configuration.GetConnectionString("OracleDb")
        ?? throw new InvalidOperationException("Connection string 'OracleDb' is not configured.");

    public async Task<IDbConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default)
    {
        var connection = new OracleConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}
