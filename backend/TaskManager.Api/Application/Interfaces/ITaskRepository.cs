using TaskManager.Api.Domain.Entities;

namespace TaskManager.Api.Application.Interfaces;

public interface ITaskRepository
{
    Task<IReadOnlyList<TaskItem>> GetAllByUserAsync(
        long userId,
        string? status = null,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task<TaskItem?> GetByIdAsync(long id, long userId, CancellationToken cancellationToken = default);

    Task<long> CreateAsync(TaskItem task, TaskHistory initialHistory, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(TaskItem task, TaskHistory history, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(long id, long userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TaskHistory>> GetHistoryByTaskIdAsync(
        long taskId,
        long userId,
        CancellationToken cancellationToken = default);
}
