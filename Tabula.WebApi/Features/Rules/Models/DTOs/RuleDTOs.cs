// Contract and row classes: the property names say what they hold (summaries where they don't).
#pragma warning disable CS1591

namespace Tabula.WebApi.Features.Rules.Models.DTOs;

/// <summary>A game's rules thread: its rulebook and the questions asked.</summary>
public sealed class RulesThreadDTO
{
    public long GameId { get; set; }

    public string GameName { get; set; } = string.Empty;

    public string GameColor { get; set; } = string.Empty;

    public bool HasRulebook { get; set; }

    public string? RulebookName { get; set; }

    public int RulebookBytes { get; set; }

    public DateTime? RulebookUploadedAt { get; set; }

    /// <summary>Gets or sets a value indicating whether the assistant is on (a Gemini key is set).</summary>
    public bool AiEnabled { get; set; }

    public List<RuleQuestionDTO> Questions { get; set; } = [];
}

/// <summary>A question and its answer.</summary>
public sealed class RuleQuestionDTO
{
    public long Id { get; set; }

    public string Question { get; set; } = string.Empty;

    public string Answer { get; set; } = string.Empty;

    public List<RuleSourceDTO> Sources { get; set; } = [];

    public DateTime AskedAt { get; set; }
}

/// <summary>Where in the rulebook an answer comes from.</summary>
public sealed class RuleSourceDTO
{
    public int? Page { get; set; }

    public string? Section { get; set; }
}

/// <summary>Asks a question about a game's rules.</summary>
public sealed class RuleAskRequest
{
    public string? UserId { get; set; }

    public long GameId { get; set; }

    public string? Question { get; set; }
}

/// <summary>Puts a rulebook PDF on a game.</summary>
public sealed class RulebookUploadRequest
{
    public string? UserId { get; set; }

    public long GameId { get; set; }

    public string? FileName { get; set; }

    /// <summary>Gets or sets the PDF (base64 in JSON).</summary>
    public byte[] Content { get; set; } = [];
}

/// <summary>Takes the rulebook off a game.</summary>
public sealed class RulebookDeleteRequest
{
    public string? UserId { get; set; }

    public long GameId { get; set; }
}
