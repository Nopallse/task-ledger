namespace TaskManager.Api.Domain.Entities;

public sealed class TaskHistory
{
    public long Id { get; set; }
    public long TaskId { get; set; }
    public long UserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? OldTitle { get; set; }
    public string? NewTitle { get; set; }
    public string? OldStatus { get; set; }
    public string? NewStatus { get; set; }
    public string? Details { get; set; }
    public DateTimeOffset ChangedAt { get; set; }
}
