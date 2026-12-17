using System.Data;
using System.Text;
using Dapper;
using TaskManager.Api.Application.Interfaces;
using TaskManager.Api.Domain.Entities;

namespace TaskManager.Api.Infrastructure.Persistence;

public sealed class TaskRepository(IDbConnectionFactory connectionFactory) : ITaskRepository
{
    public async Task<IReadOnlyList<TaskItem>> GetAllByUserAsync(
        long userId,
        string? status = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        var sql = new StringBuilder("""
            SELECT
                ID AS Id,
                USER_ID AS UserId,
                TITLE AS Title,
                DESCRIPTION AS Description,
                STATUS AS Status,
                CREATED_AT AS CreatedAt,
                UPDATED_AT AS UpdatedAt
            FROM TASKS
            WHERE USER_ID = :UserId
            """);

        var parameters = new DynamicParameters();
        parameters.Add("UserId", userId, DbType.Int64);

        if (!string.IsNullOrWhiteSpace(status))
        {
            sql.Append(" AND STATUS = :Status");
            parameters.Add("Status", status, DbType.String);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            sql.Append(" AND (LOWER(TITLE) LIKE :Search OR LOWER(NVL(DESCRIPTION, '')) LIKE :Search)");
            parameters.Add("Search", $"%{search.ToLowerInvariant()}%", DbType.String);
        }

        sql.Append(" ORDER BY UPDATED_AT DESC, ID DESC");

        using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<TaskItem>(
            new CommandDefinition(sql.ToString(), parameters, cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<TaskItem?> GetByIdAsync(long id, long userId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                ID AS Id,
                USER_ID AS UserId,
                TITLE AS Title,
                DESCRIPTION AS Description,
                STATUS AS Status,
                CREATED_AT AS CreatedAt,
                UPDATED_AT AS UpdatedAt
            FROM TASKS
            WHERE ID = :Id AND USER_ID = :UserId
            """;

        using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<TaskItem>(
            new CommandDefinition(sql, new { Id = id, UserId = userId }, cancellationToken: cancellationToken));
    }

    public async Task<long> CreateAsync(TaskItem task, TaskHistory initialHistory, CancellationToken cancellationToken = default)
    {
        const string insertTaskSql = """
            INSERT INTO TASKS (USER_ID, TITLE, DESCRIPTION, STATUS, CREATED_AT, UPDATED_AT)
            VALUES (:UserId, :Title, :Description, :Status, SYSTIMESTAMP, SYSTIMESTAMP)
            RETURNING ID INTO :NewId
            """;

        const string insertHistorySql = """
            INSERT INTO TASK_HISTORY (TASK_ID, USER_ID, ACTION, OLD_TITLE, NEW_TITLE, OLD_STATUS, NEW_STATUS, DETAILS, CHANGED_AT)
            VALUES (:TaskId, :UserId, :Action, :OldTitle, :NewTitle, :OldStatus, :NewStatus, :Details, SYSTIMESTAMP)
            """;

        using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        using var transaction = connection.BeginTransaction();

        try
        {
            var taskParams = new DynamicParameters();
            taskParams.Add("UserId", task.UserId, DbType.Int64);
            taskParams.Add("Title", task.Title, DbType.String);
            taskParams.Add("Description", task.Description, DbType.String);
            taskParams.Add("Status", task.Status, DbType.String);
            taskParams.Add("NewId", dbType: DbType.Int64, direction: ParameterDirection.Output);

            await connection.ExecuteAsync(
                new CommandDefinition(insertTaskSql, taskParams, transaction, cancellationToken: cancellationToken));

            var newTaskId = taskParams.Get<long>("NewId");

            await connection.ExecuteAsync(
                new CommandDefinition(
                    insertHistorySql,
                    new
                    {
                        TaskId = newTaskId,
                        initialHistory.UserId,
                        initialHistory.Action,
                        initialHistory.OldTitle,
                        initialHistory.NewTitle,
                        initialHistory.OldStatus,
                        initialHistory.NewStatus,
                        initialHistory.Details
                    },
                    transaction,
                    cancellationToken: cancellationToken));

            transaction.Commit();
            return newTaskId;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> UpdateAsync(TaskItem task, TaskHistory history, CancellationToken cancellationToken = default)
    {
        const string updateTaskSql = """
            UPDATE TASKS
            SET
                TITLE = :Title,
                DESCRIPTION = :Description,
                STATUS = :Status,
                UPDATED_AT = SYSTIMESTAMP
            WHERE ID = :Id AND USER_ID = :UserId
            """;

        const string insertHistorySql = """
            INSERT INTO TASK_HISTORY (TASK_ID, USER_ID, ACTION, OLD_TITLE, NEW_TITLE, OLD_STATUS, NEW_STATUS, DETAILS, CHANGED_AT)
            VALUES (:TaskId, :UserId, :Action, :OldTitle, :NewTitle, :OldStatus, :NewStatus, :Details, SYSTIMESTAMP)
            """;

        using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        using var transaction = connection.BeginTransaction();

        try
        {
            var affected = await connection.ExecuteAsync(
                new CommandDefinition(
                    updateTaskSql,
                    new
                    {
                        task.Id,
                        task.UserId,
                        task.Title,
                        task.Description,
                        task.Status
                    },
                    transaction,
                    cancellationToken: cancellationToken));

            if (affected == 0)
            {
                transaction.Rollback();
                return false;
            }

            await connection.ExecuteAsync(
                new CommandDefinition(
                    insertHistorySql,
                    new
                    {
                        TaskId = task.Id,
                        history.UserId,
                        history.Action,
                        history.OldTitle,
                        history.NewTitle,
                        history.OldStatus,
                        history.NewStatus,
                        history.Details
                    },
                    transaction,
                    cancellationToken: cancellationToken));

            transaction.Commit();
            return true;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> DeleteAsync(long id, long userId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            DELETE FROM TASKS
            WHERE ID = :Id AND USER_ID = :UserId
            """;

        using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var affected = await connection.ExecuteAsync(
            new CommandDefinition(sql, new { Id = id, UserId = userId }, cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task<IReadOnlyList<TaskHistory>> GetHistoryByTaskIdAsync(
        long taskId,
        long userId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                ID AS Id,
                TASK_ID AS TaskId,
                USER_ID AS UserId,
                ACTION AS Action,
                OLD_TITLE AS OldTitle,
                NEW_TITLE AS NewTitle,
                OLD_STATUS AS OldStatus,
                NEW_STATUS AS NewStatus,
                DETAILS AS Details,
                CHANGED_AT AS ChangedAt
            FROM TASK_HISTORY
            WHERE TASK_ID = :TaskId AND USER_ID = :UserId
            ORDER BY CHANGED_AT DESC, ID DESC
            """;

        using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<TaskHistory>(
            new CommandDefinition(sql, new { TaskId = taskId, UserId = userId }, cancellationToken: cancellationToken));

        return rows.ToList();
    }
}
