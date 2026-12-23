using System.Net;
using System.Net.Mime;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Tabula.WebApi.Extensions.Mvc;
using Tabula.WebApi.Features.Games.Models.DTOs;
using Tabula.WebApi.Features.Games.Services;

namespace Tabula.WebApi.Features.Games.Controllers;

/// <summary>
/// The games' pictures, kept on the server (downloaded once from their address).
/// </summary>
/// <param name="coverService">The pictures.</param>
[Authorize]
[Route("game/cover")]
[ApiController]
internal sealed class CoverController(ICoverService coverService) : InternalControllerBase
{
    /// <summary>The header that says whether the picture sent is the size asked for (exact) or the original.</summary>
    public const string SizeHeader = "X-Tabula-Cover";

    /// <summary>A game's picture, in a size: thumb (shelf and tiles), banner (the game's page) or original.</summary>
    /// <param name="identifier">The account (must have a game with that picture).</param>
    /// <param name="url">The picture's address, as the game has it.</param>
    /// <param name="size">thumb, banner or original.</param>
    /// <param name="cancellationToken">Cancels the download.</param>
    /// <returns>The picture.</returns>
    [HttpGet]
    [ProducesResponseType((int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.NotFound)]
    [SwaggerOperation(Summary = "GameCover", OperationId = "GameCover")]
    public async Task<IActionResult> GameCoverAsync(string identifier, string url, string? size, CancellationToken cancellationToken)
    {
        if (await coverService.GetAsync(identifier, url, size, cancellationToken) is not { } cover)
        {
            return NotFound();
        }

        Response.Headers[SizeHeader] = cover.Exact ? "exact" : "original";
        return File(cover.Content, cover.ContentType);
    }

    /// <summary>Keeps the two smaller copies of a picture (made by the app from the original).</summary>
    /// <param name="item">The copies.</param>
    /// <returns>No content when kept.</returns>
    [HttpPost("sizes")]
    [Consumes(MediaTypeNames.Application.Json)]
    [RequestSizeLimit(8_000_000)]
    [ProducesResponseType((int)HttpStatusCode.NoContent)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    [SwaggerOperation(Summary = "GameCoverSizes", OperationId = "GameCoverSizes")]
    public async Task<IActionResult> GameCoverSizesAsync(CoverSizesRequest item) =>
        await coverService.SaveSizesAsync(item) ? NoContent() : BadRequest();
}
