namespace TaskManager.Api.Domain.Constants;

public static class TaskStatuses
{
    public const string Pending = "PENDING";
    public const string InProgress = "IN_PROGRESS";
    public const string Done = "DONE";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        Pending,
        InProgress,
        Done
    };

    public static bool IsValid(string? status) =>
        !string.IsNullOrWhiteSpace(status) && All.Contains(status.Trim());

    public static string Normalize(string status) => status.Trim().ToUpperInvariant();
}

public static class TaskHistoryActions
{
    public const string Created = "CREATED";
    public const string Updated = "UPDATED";
    public const string StatusChanged = "STATUS_CHANGED";
    public const string Deleted = "DELETED";
}
