using System.Net;
using System.Net.Mime;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Tabula.Library.Validation;
using Tabula.WebApi.Extensions.Mvc;
using Tabula.WebApi.Extensions.Services;
using Tabula.WebApi.Features.Games.Models.DTOs;
using Tabula.WebApi.Features.Games.Services;

namespace Tabula.WebApi.Features.Games.Controllers;

/// <summary>
/// The shelf, a game, its cards, the sleeves and BoardGameGeek.
/// </summary>
/// <param name="gameService">The shelf.</param>
[Authorize]
[Route("game")]
[ApiController]
[Consumes(MediaTypeNames.Application.Json)]
[Produces(MediaTypeNames.Application.Json)]
[ProducesErrorResponseType(typeof(ApiValidationProblemDetails))]
[ProducesResponseType((int)HttpStatusCode.BadRequest)]
[ProducesResponseType((int)HttpStatusCode.NotFound)]
internal sealed class GameController(IGameService gameService) : InternalControllerBase
{
    /// <summary>Every game of an account.</summary>
    /// <param name="identifier">The account.</param>
    /// <returns>The shelf.</returns>
    [HttpGet("shelf")]
    [ProducesResponseType<ShelfDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "GameShelf", OperationId = "GameShelf")]
    public async Task<ActionResult<ShelfDTO>> GameShelfAsync(string identifier) => (await gameService.ShelfAsync(identifier)).ToActionResult();

    /// <summary>One game.</summary>
    /// <param name="identifier">The account.</param>
    /// <param name="id">The game.</param>
    /// <returns>The game.</returns>
    [HttpGet]
    [ProducesResponseType<GameDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "GameGet", OperationId = "GameGet")]
    public async Task<ActionResult<GameDTO>> GameGetAsync(string identifier, long id) => (await gameService.GetAsync(identifier, id)).ToActionResult();

    /// <summary>Adds or changes a game.</summary>
    /// <param name="item">The game.</param>
    /// <returns>The game as saved.</returns>
    [HttpPost]
    [ProducesResponseType<GameDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "GameSave", OperationId = "GameSave")]
    public async Task<ActionResult<GameDTO>> GameSaveAsync(GameSaveRequest item) => (await gameService.SaveAsync(item)).ToActionResult();

    /// <summary>Adds starter games.</summary>
    /// <param name="item">Which ones.</param>
    /// <returns>How many were added.</returns>
    [HttpPost("starter")]
    [ProducesResponseType<GameStarterDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "GameStarter", OperationId = "GameStarter")]
    public async Task<ActionResult<GameStarterDTO>> GameStarterAsync(GameStarterRequest item) => (await gameService.AddStarterAsync(item)).ToActionResult();

    /// <summary>Deletes a game with its plays.</summary>
    /// <param name="item">The game.</param>
    /// <returns>True.</returns>
    [HttpPost("delete")]
    [ProducesResponseType<bool>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "GameDelete", OperationId = "GameDelete")]
    public async Task<ActionResult<bool>> GameDeleteAsync(GameDeleteRequest item) => (await gameService.DeleteAsync(item)).ToActionResult();

    /// <summary>Replaces the cards of a game.</summary>
    /// <param name="item">The cards.</param>
    /// <returns>The game.</returns>
    [HttpPost("cards")]
    [ProducesResponseType<GameDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "GameCards", OperationId = "GameCards")]
    public async Task<ActionResult<GameDTO>> GameCardsAsync(CardGroupsSaveRequest item) => (await gameService.SaveCardsAsync(item)).ToActionResult();

    /// <summary>The sleeves: per size and per game, and what to buy.</summary>
    /// <param name="identifier">The account.</param>
    /// <returns>The sleeves.</returns>
    [HttpGet("sleeves")]
    [ProducesResponseType<SleevesDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "GameSleeves", OperationId = "GameSleeves")]
    public async Task<ActionResult<SleevesDTO>> GameSleevesAsync(string identifier) => (await gameService.SleevesAsync(identifier)).ToActionResult();

    /// <summary>Sets the loose sleeves of one size.</summary>
    /// <param name="item">The size, how many and the pack size.</param>
    /// <returns>The sleeves.</returns>
    [HttpPost("sleeves/stock")]
    [ProducesResponseType<SleevesDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "GameSleeveStock", OperationId = "GameSleeveStock")]
    public async Task<ActionResult<SleevesDTO>> GameSleeveStockAsync(SleeveStockRequest item) => (await gameService.SaveStockAsync(item)).ToActionResult();

    /// <summary>Searches BoardGameGeek.</summary>
    /// <param name="q">The words.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The games found.</returns>
    [HttpGet("bgg/search")]
    [ProducesResponseType<BggSearchDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "GameBggSearch", OperationId = "GameBggSearch")]
    public async Task<ActionResult<BggSearchDTO>> GameBggSearchAsync(string? q, CancellationToken cancellationToken) =>
        (await gameService.BggSearchAsync(q, cancellationToken)).ToActionResult();

    /// <summary>Reads one BoardGameGeek game into the fields of a new game.</summary>
    /// <param name="id">The BGG id.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The fields.</returns>
    [HttpGet("bgg/thing")]
    [ProducesResponseType<GameSaveRequest>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "GameBggThing", OperationId = "GameBggThing")]
    public async Task<ActionResult<GameSaveRequest>> GameBggThingAsync(int id, CancellationToken cancellationToken) =>
        (await gameService.BggThingAsync(id, cancellationToken)).ToActionResult();
}
