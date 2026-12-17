using TaskManager.Api.Application.DTOs;
using TaskManager.Api.Domain.Entities;

namespace TaskManager.Api.Application.Interfaces;

public interface IJwtTokenService
{
    (string Token, DateTimeOffset ExpiresAt) GenerateToken(User user);
}

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<UserResponse> GetCurrentUserAsync(long userId, CancellationToken cancellationToken = default);
}

public interface ITaskService
{
    Task<IReadOnlyList<TaskResponse>> GetTasksAsync(
        long userId,
        string? status,
        string? search,
        CancellationToken cancellationToken = default);

    Task<TaskResponse> GetTaskByIdAsync(long userId, long taskId, CancellationToken cancellationToken = default);
    Task<TaskResponse> CreateTaskAsync(long userId, CreateTaskRequest request, CancellationToken cancellationToken = default);
    Task<TaskResponse> UpdateTaskAsync(long userId, long taskId, UpdateTaskRequest request, CancellationToken cancellationToken = default);
    Task DeleteTaskAsync(long userId, long taskId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TaskHistoryResponse>> GetTaskHistoryAsync(long userId, long taskId, CancellationToken cancellationToken = default);
}
