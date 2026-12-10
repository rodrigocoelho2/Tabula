// Contract and row classes: the property names say what they hold (summaries where they don't).
#pragma warning disable CS1591

namespace Tabula.WebApi.Features.Rules.Models.Entities;

/// <summary>A row of RulebookGet.</summary>
public sealed class RulebookRow
{
    public long GameID { get; set; }

    public string FileName { get; set; } = string.Empty;

    public byte[] Content { get; set; } = [];

    public int SizeBytes { get; set; }

    public DateTime UploadedAt { get; set; }
}

/// <summary>A row of RuleQuestionList.</summary>
public sealed class RuleQuestionRow
{
    public long RuleQuestionID { get; set; }

    public long GameID { get; set; }

    public string Question { get; set; } = string.Empty;

    public string Answer { get; set; } = string.Empty;

    public string? Sources { get; set; }

    public DateTime AskedAt { get; set; }
}
