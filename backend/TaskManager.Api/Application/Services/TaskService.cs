using TaskManager.Api.Application.DTOs;
using TaskManager.Api.Application.Exceptions;
using TaskManager.Api.Application.Interfaces;
using TaskManager.Api.Domain.Constants;
using TaskManager.Api.Domain.Entities;

namespace TaskManager.Api.Application.Services;

public sealed class TaskService(
    ITaskRepository taskRepository,
    ILogger<TaskService> logger) : ITaskService
{
    public async Task<IReadOnlyList<TaskResponse>> GetTasksAsync(
        long userId,
        string? status,
        string? search,
        CancellationToken cancellationToken = default)
    {
        string? normalizedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!TaskStatuses.IsValid(status))
            {
                throw new BadRequestException(
                    "Status filter must be one of: PENDING, IN_PROGRESS, DONE.",
                    "INVALID_STATUS");
            }

            normalizedStatus = TaskStatuses.Normalize(status);
        }

        var normalizedSearch = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        var tasks = await taskRepository.GetAllByUserAsync(userId, normalizedStatus, normalizedSearch, cancellationToken);

        return tasks.Select(MapToResponse).ToList();
    }

    public async Task<TaskResponse> GetTaskByIdAsync(long userId, long taskId, CancellationToken cancellationToken = default)
    {
        var task = await taskRepository.GetByIdAsync(taskId, userId, cancellationToken)
            ?? throw new NotFoundException($"Task #{taskId} was not found.", "TASK_NOT_FOUND");

        return MapToResponse(task);
    }

    public async Task<TaskResponse> CreateTaskAsync(
        long userId,
        CreateTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        var status = string.IsNullOrWhiteSpace(request.Status)
            ? TaskStatuses.Pending
            : TaskStatuses.Normalize(request.Status);

        if (!TaskStatuses.IsValid(status))
        {
            throw new BadRequestException(
                "Status must be one of: PENDING, IN_PROGRESS, DONE.",
                "INVALID_STATUS");
        }

        var now = DateTimeOffset.UtcNow;
        var task = new TaskItem
        {
            UserId = userId,
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Status = status,
            CreatedAt = now,
            UpdatedAt = now
        };

        var history = new TaskHistory
        {
            UserId = userId,
            Action = TaskHistoryActions.Created,
            NewTitle = task.Title,
            NewStatus = task.Status,
            Details = "Task created.",
            ChangedAt = now
        };

        task.Id = await taskRepository.CreateAsync(task, history, cancellationToken);
        logger.LogInformation("Created task {TaskId} for user {UserId}", task.Id, userId);

        return MapToResponse(task);
    }

    public async Task<TaskResponse> UpdateTaskAsync(
        long userId,
        long taskId,
        UpdateTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TaskStatuses.IsValid(request.Status))
        {
            throw new BadRequestException(
                "Status must be one of: PENDING, IN_PROGRESS, DONE.",
                "INVALID_STATUS");
        }

        var existing = await taskRepository.GetByIdAsync(taskId, userId, cancellationToken)
            ?? throw new NotFoundException($"Task #{taskId} was not found.", "TASK_NOT_FOUND");

        var newTitle = request.Title.Trim();
        var newDescription = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        var newStatus = TaskStatuses.Normalize(request.Status);
        var now = DateTimeOffset.UtcNow;

        var statusChanged = !string.Equals(existing.Status, newStatus, StringComparison.OrdinalIgnoreCase);
        var titleChanged = !string.Equals(existing.Title, newTitle, StringComparison.Ordinal);
        var descriptionChanged = !string.Equals(existing.Description, newDescription, StringComparison.Ordinal);

        var action = statusChanged && !titleChanged && !descriptionChanged
            ? TaskHistoryActions.StatusChanged
            : TaskHistoryActions.Updated;

        var changes = new List<string>();
        if (titleChanged) changes.Add("title");
        if (descriptionChanged) changes.Add("description");
        if (statusChanged) changes.Add($"status ({existing.Status} -> {newStatus})");

        var history = new TaskHistory
        {
            TaskId = existing.Id,
            UserId = userId,
            Action = action,
            OldTitle = existing.Title,
            NewTitle = newTitle,
            OldStatus = existing.Status,
            NewStatus = newStatus,
            Details = changes.Count > 0 ? $"Updated {string.Join(", ", changes)}." : "Saved without changes.",
            ChangedAt = now
        };

        existing.Title = newTitle;
        existing.Description = newDescription;
        existing.Status = newStatus;
        existing.UpdatedAt = now;

        var updated = await taskRepository.UpdateAsync(existing, history, cancellationToken);
        if (!updated)
        {
            throw new NotFoundException($"Task #{taskId} was not found.", "TASK_NOT_FOUND");
        }

        logger.LogInformation("Updated task {TaskId} for user {UserId} ({Action})", taskId, userId, action);
        return MapToResponse(existing);
    }

    public async Task DeleteTaskAsync(long userId, long taskId, CancellationToken cancellationToken = default)
    {
        var deleted = await taskRepository.DeleteAsync(taskId, userId, cancellationToken);
        if (!deleted)
        {
            throw new NotFoundException($"Task #{taskId} was not found.", "TASK_NOT_FOUND");
        }

        logger.LogInformation("Deleted task {TaskId} for user {UserId}", taskId, userId);
    }

    public async Task<IReadOnlyList<TaskHistoryResponse>> GetTaskHistoryAsync(
        long userId,
        long taskId,
        CancellationToken cancellationToken = default)
    {
        var existing = await taskRepository.GetByIdAsync(taskId, userId, cancellationToken)
            ?? throw new NotFoundException($"Task #{taskId} was not found.", "TASK_NOT_FOUND");

        var entries = await taskRepository.GetHistoryByTaskIdAsync(existing.Id, userId, cancellationToken);
        return entries
            .Select(h => new TaskHistoryResponse(
                h.Id,
                h.TaskId,
                h.Action,
                h.OldTitle,
                h.NewTitle,
                h.OldStatus,
                h.NewStatus,
                h.Details,
                h.ChangedAt))
            .ToList();
    }

    private static TaskResponse MapToResponse(TaskItem task) =>
        new(task.Id, task.Title, task.Description, task.Status, task.CreatedAt, task.UpdatedAt);
}
