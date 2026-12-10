using System.Net;
using System.Net.Mime;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Tabula.Library.Validation;
using Tabula.WebApi.Extensions.Mvc;
using Tabula.WebApi.Extensions.Services;
using Tabula.WebApi.Features.Plays.Models.DTOs;
using Tabula.WebApi.Features.Plays.Services;

namespace Tabula.WebApi.Features.Plays.Controllers;

/// <summary>
/// Plays, players, the stats and tonight's pick.
/// </summary>
/// <param name="playService">The plays.</param>
[Authorize]
[Route("play")]
[ApiController]
[Consumes(MediaTypeNames.Application.Json)]
[Produces(MediaTypeNames.Application.Json)]
[ProducesErrorResponseType(typeof(ApiValidationProblemDetails))]
[ProducesResponseType((int)HttpStatusCode.BadRequest)]
[ProducesResponseType((int)HttpStatusCode.NotFound)]
internal sealed class PlayController(IPlayService playService) : InternalControllerBase
{
    /// <summary>Every play and player of an account.</summary>
    /// <param name="identifier">The account.</param>
    /// <returns>The history.</returns>
    [HttpGet("history")]
    [ProducesResponseType<HistoryDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "PlayHistory", OperationId = "PlayHistory")]
    public async Task<ActionResult<HistoryDTO>> PlayHistoryAsync(string identifier) => (await playService.HistoryAsync(identifier)).ToActionResult();

    /// <summary>Adds or replaces a play.</summary>
    /// <param name="item">The play.</param>
    /// <returns>The play as saved.</returns>
    [HttpPost]
    [ProducesResponseType<PlayDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "PlaySave", OperationId = "PlaySave")]
    public async Task<ActionResult<PlayDTO>> PlaySaveAsync(PlaySaveRequest item) => (await playService.SaveAsync(item)).ToActionResult();

    /// <summary>Deletes a play.</summary>
    /// <param name="item">The play.</param>
    /// <returns>True.</returns>
    [HttpPost("delete")]
    [ProducesResponseType<bool>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "PlayDelete", OperationId = "PlayDelete")]
    public async Task<ActionResult<bool>> PlayDeleteAsync(PlayDeleteRequest item) => (await playService.DeleteAsync(item)).ToActionResult();

    /// <summary>Adds or changes a player.</summary>
    /// <param name="item">The player.</param>
    /// <returns>The player.</returns>
    [HttpPost("player")]
    [ProducesResponseType<PlayerDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "PlayerSave", OperationId = "PlayerSave")]
    public async Task<ActionResult<PlayerDTO>> PlayerSaveAsync(PlayerSaveRequest item) => (await playService.SavePlayerAsync(item)).ToActionResult();

    /// <summary>Deletes a player with no plays.</summary>
    /// <param name="item">The player.</param>
    /// <returns>True.</returns>
    [HttpPost("player/delete")]
    [ProducesResponseType<bool>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "PlayerDelete", OperationId = "PlayerDelete")]
    public async Task<ActionResult<bool>> PlayerDeleteAsync(PlayerDeleteRequest item) => (await playService.DeletePlayerAsync(item)).ToActionResult();

    /// <summary>The stats of a year (or all time).</summary>
    /// <param name="identifier">The account.</param>
    /// <param name="year">The year (none: all time).</param>
    /// <returns>The stats.</returns>
    [HttpGet("stats")]
    [ProducesResponseType<StatsDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "PlayStats", OperationId = "PlayStats")]
    public async Task<ActionResult<StatsDTO>> PlayStatsAsync(string identifier, int? year) => (await playService.StatsAsync(identifier, year)).ToActionResult();

    /// <summary>What to play tonight.</summary>
    /// <param name="item">How many, how long, what mood.</param>
    /// <returns>The picks.</returns>
    [HttpPost("picker")]
    [ProducesResponseType<PickerDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "PlayPicker", OperationId = "PlayPicker")]
    public async Task<ActionResult<PickerDTO>> PlayPickerAsync(PickerRequest item) => (await playService.PickAsync(item)).ToActionResult();
}
