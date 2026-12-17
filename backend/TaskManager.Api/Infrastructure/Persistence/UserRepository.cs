using System.Data;
using Dapper;
using TaskManager.Api.Application.Interfaces;
using TaskManager.Api.Domain.Entities;

namespace TaskManager.Api.Infrastructure.Persistence;

public sealed class UserRepository(IDbConnectionFactory connectionFactory) : IUserRepository
{
    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                ID AS Id,
                NAME AS Name,
                EMAIL AS Email,
                PASSWORD_HASH AS PasswordHash,
                CREATED_AT AS CreatedAt,
                UPDATED_AT AS UpdatedAt
            FROM USERS
            WHERE LOWER(EMAIL) = LOWER(:Email)
            """;

        using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<User>(
            new CommandDefinition(sql, new { Email = email }, cancellationToken: cancellationToken));
    }

    public async Task<User?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                ID AS Id,
                NAME AS Name,
                EMAIL AS Email,
                PASSWORD_HASH AS PasswordHash,
                CREATED_AT AS CreatedAt,
                UPDATED_AT AS UpdatedAt
            FROM USERS
            WHERE ID = :Id
            """;

        using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<User>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
    }

    public async Task<long> CreateAsync(User user, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO USERS (NAME, EMAIL, PASSWORD_HASH, CREATED_AT, UPDATED_AT)
            VALUES (:Name, :Email, :PasswordHash, SYSTIMESTAMP, SYSTIMESTAMP)
            RETURNING ID INTO :NewId
            """;

        var parameters = new DynamicParameters();
        parameters.Add("Name", user.Name, DbType.String);
        parameters.Add("Email", user.Email, DbType.String);
        parameters.Add("PasswordHash", user.PasswordHash, DbType.String);
        parameters.Add("NewId", dbType: DbType.Int64, direction: ParameterDirection.Output);

        using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

        return parameters.Get<long>("NewId");
    }
}
