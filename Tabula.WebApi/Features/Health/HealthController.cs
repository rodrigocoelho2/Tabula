using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.Annotations;
using Tabula.WebApi.Extensions.Mvc;
using Tabula.WebApi.Features.Users.Repositories;

namespace Tabula.WebApi.Features.Health;

/// <summary>
/// Whether the engine and its database are up, and what is switched on.
/// </summary>
public sealed class HealthDTO
{
    /// <summary>Gets or sets a value indicating whether the database answers.</summary>
    public bool Ok { get; set; }

    /// <summary>Gets or sets what went wrong, when it isn't ok.</summary>
    public string? Problem { get; set; }

    /// <summary>Gets or sets a value indicating whether the rules assistant (Gemini) is on.</summary>
    public bool AiEnabled { get; set; }

    /// <summary>Gets or sets the Gemini model in use.</summary>
    public string? AiModel { get; set; }

    /// <summary>Gets or sets a value indicating whether BoardGameGeek is on.</summary>
    public bool BggEnabled { get; set; }
}

/// <summary>
/// The engine's health.
/// </summary>
/// <param name="userRepository">Reaches the database.</param>
/// <param name="options">What is switched on.</param>
[Authorize]
[Route("health")]
[ApiController]
internal sealed class HealthController(IUserRepository userRepository, IOptions<TabulaOptions> options) : InternalControllerBase
{
    /// <summary>
    /// Checks the database and says what is switched on.
    /// </summary>
    /// <returns>The health.</returns>
    [HttpGet]
    [ProducesResponseType<HealthDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "HealthGet", OperationId = "HealthGet")]
    public async Task<ActionResult<HealthDTO>> HealthGetAsync()
    {
        var settings = options.Value;
        var health = new HealthDTO { AiEnabled = settings.HasAi, AiModel = settings.HasAi ? settings.Model : null, BggEnabled = settings.HasBgg };
        try
        {
            await userRepository.CountAsync();
            health.Ok = true;
        }
        catch (Exception exception) when (exception is Microsoft.Data.SqlClient.SqlException or InvalidOperationException)
        {
            health.Problem = "A base de dados não responde: " + exception.Message;
        }

        return Ok(health);
    }
}
