using System.ComponentModel.DataAnnotations;

namespace TaskManager.Api.Application.DTOs;

public sealed class CreateTaskRequest
{
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "Title must be between 1 and 200 characters.")]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Description must not exceed 2000 characters.")]
    public string? Description { get; set; }

    public string? Status { get; set; }
}

public sealed class UpdateTaskRequest
{
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "Title must be between 1 and 200 characters.")]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Description must not exceed 2000 characters.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Status is required.")]
    public string Status { get; set; } = string.Empty;
}

public sealed record TaskResponse(
    long Id,
    string Title,
    string? Description,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record TaskHistoryResponse(
    long Id,
    long TaskId,
    string Action,
    string? OldTitle,
    string? NewTitle,
    string? OldStatus,
    string? NewStatus,
    string? Details,
    DateTimeOffset ChangedAt);
