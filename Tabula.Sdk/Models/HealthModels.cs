namespace Tabula.Sdk.Models;

/// <summary>Whether the engine and its database are up, and what is switched on.</summary>
public sealed class HealthDTO
{
    public bool Ok { get; set; }

    public string? Problem { get; set; }

    public bool AiEnabled { get; set; }

    public string? AiModel { get; set; }

    public bool BggEnabled { get; set; }
}
