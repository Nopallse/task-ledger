using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Api.Application.Interfaces;

namespace TaskManager.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class HealthController(IDbConnectionFactory connectionFactory) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var dbStatus = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition("SELECT 1 FROM DUAL", cancellationToken: cancellationToken));

        return Ok(new
        {
            status = "Healthy",
            database = dbStatus == 1 ? "Connected (Oracle)" : "Unknown",
            timestamp = DateTimeOffset.UtcNow
        });
    }
}
