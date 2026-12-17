namespace TaskManager.Api.Application.Exceptions;

public abstract class AppException(string message, int statusCode, string errorCode) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string ErrorCode { get; } = errorCode;
}

public sealed class BadRequestException(string message, string errorCode = "BAD_REQUEST")
    : AppException(message, StatusCodes.Status400BadRequest, errorCode);

public sealed class UnauthorizedException(string message, string errorCode = "UNAUTHORIZED")
    : AppException(message, StatusCodes.Status401Unauthorized, errorCode);

public sealed class NotFoundException(string message, string errorCode = "NOT_FOUND")
    : AppException(message, StatusCodes.Status404NotFound, errorCode);

public sealed class ConflictException(string message, string errorCode = "CONFLICT")
    : AppException(message, StatusCodes.Status409Conflict, errorCode);
