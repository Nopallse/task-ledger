using TaskManager.Api.Application.DTOs;
using TaskManager.Api.Application.Exceptions;
using TaskManager.Api.Application.Interfaces;
using TaskManager.Api.Domain.Entities;

namespace TaskManager.Api.Application.Services;

public sealed class AuthService(
    IUserRepository userRepository,
    IJwtTokenService jwtTokenService,
    ILogger<AuthService> logger) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var existingUser = await userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);
        if (existingUser is not null)
        {
            throw new ConflictException("An account with this email already exists.", "EMAIL_ALREADY_EXISTS");
        }

        var now = DateTimeOffset.UtcNow;
        var newUser = new User
        {
            Name = request.Name.Trim(),
            Email = normalizedEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            CreatedAt = now,
            UpdatedAt = now
        };

        newUser.Id = await userRepository.CreateAsync(newUser, cancellationToken);
        logger.LogInformation("Registered new user {UserId} ({Email})", newUser.Id, newUser.Email);

        var (token, expiresAt) = jwtTokenService.GenerateToken(newUser);
        return new AuthResponse(
            token,
            expiresAt,
            new UserResponse(newUser.Id, newUser.Name, newUser.Email, newUser.CreatedAt));
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);

        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            logger.LogWarning("Failed login attempt for {Email}", normalizedEmail);
            throw new UnauthorizedException("Invalid email or password.", "INVALID_CREDENTIALS");
        }

        var (token, expiresAt) = jwtTokenService.GenerateToken(user);
        logger.LogInformation("User {UserId} logged in successfully", user.Id);

        return new AuthResponse(
            token,
            expiresAt,
            new UserResponse(user.Id, user.Name, user.Email, user.CreatedAt));
    }

    public async Task<UserResponse> GetCurrentUserAsync(long userId, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User account not found.", "USER_NOT_FOUND");

        return new UserResponse(user.Id, user.Name, user.Email, user.CreatedAt);
    }
}
