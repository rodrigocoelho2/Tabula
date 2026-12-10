using System.Net;
using System.Net.Mime;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Tabula.Library.Validation;
using Tabula.WebApi.Extensions.Mvc;
using Tabula.WebApi.Extensions.Services;
using Tabula.WebApi.Features.Rules.Models.DTOs;
using Tabula.WebApi.Features.Rules.Services;

namespace Tabula.WebApi.Features.Rules.Controllers;

/// <summary>
/// The rules assistant: a game's rulebook and the questions asked about it.
/// </summary>
/// <param name="rulesService">The rules assistant.</param>
[Authorize]
[Route("rules")]
[ApiController]
[Produces(MediaTypeNames.Application.Json)]
[ProducesErrorResponseType(typeof(ApiValidationProblemDetails))]
[ProducesResponseType((int)HttpStatusCode.BadRequest)]
[ProducesResponseType((int)HttpStatusCode.NotFound)]
internal sealed class RulesController(IRulesService rulesService) : InternalControllerBase
{
    /// <summary>A game's rulebook and its questions.</summary>
    /// <param name="identifier">The account.</param>
    /// <param name="gameId">The game.</param>
    /// <returns>The thread.</returns>
    [HttpGet]
    [ProducesResponseType<RulesThreadDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "RulesThread", OperationId = "RulesThread")]
    public async Task<ActionResult<RulesThreadDTO>> RulesThreadAsync(string identifier, long gameId) =>
        (await rulesService.ThreadAsync(identifier, gameId)).ToActionResult();

    /// <summary>Asks a question; the answer comes from the rulebook.</summary>
    /// <param name="item">The question.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The answer.</returns>
    [HttpPost("ask")]
    [Consumes(MediaTypeNames.Application.Json)]
    [ProducesResponseType<RuleQuestionDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "RulesAsk", OperationId = "RulesAsk")]
    public async Task<ActionResult<RuleQuestionDTO>> RulesAskAsync(RuleAskRequest item, CancellationToken cancellationToken) =>
        (await rulesService.AskAsync(item, cancellationToken)).ToActionResult();

    /// <summary>Puts a rulebook PDF on a game (base64 in the JSON).</summary>
    /// <param name="item">The PDF.</param>
    /// <returns>The thread.</returns>
    [HttpPost("rulebook")]
    [Consumes(MediaTypeNames.Application.Json)]
    [RequestSizeLimit(300_000_000)]
    [ProducesResponseType<RulesThreadDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "RulesUpload", OperationId = "RulesUpload")]
    public async Task<ActionResult<RulesThreadDTO>> RulesUploadAsync(RulebookUploadRequest item) =>
        (await rulesService.UploadAsync(item)).ToActionResult();

    /// <summary>Takes the rulebook off a game.</summary>
    /// <param name="item">The game.</param>
    /// <returns>The thread.</returns>
    [HttpPost("rulebook/delete")]
    [Consumes(MediaTypeNames.Application.Json)]
    [ProducesResponseType<RulesThreadDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "RulesDelete", OperationId = "RulesDelete")]
    public async Task<ActionResult<RulesThreadDTO>> RulesDeleteAsync(RulebookDeleteRequest item) =>
        (await rulesService.DeleteAsync(item)).ToActionResult();

    /// <summary>The rulebook PDF itself.</summary>
    /// <param name="identifier">The account.</param>
    /// <param name="gameId">The game.</param>
    /// <returns>The PDF.</returns>
    [HttpGet("rulebook")]
    [Produces(MediaTypeNames.Application.Pdf)]
    [SwaggerOperation(Summary = "RulesRulebook", OperationId = "RulesRulebook")]
    public async Task<IActionResult> RulesRulebookAsync(string identifier, long gameId) =>
        await rulesService.RulebookAsync(identifier, gameId) is { } rulebook
            ? File(rulebook.Content, MediaTypeNames.Application.Pdf, rulebook.FileName)
            : NotFound();
}
