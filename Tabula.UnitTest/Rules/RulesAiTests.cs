using Tabula.WebApi.Features.Rules.Services;

namespace Tabula.UnitTest.Rules;

/// <summary>
/// Reading what Claude answers: the JSON asked for, the same in a code fence, and plain text when it ignores the format.
/// Only PDFs are accepted as rulebooks.
/// </summary>
public sealed class RulesAiTests
{
    [Fact]
    public void Parse_TheJsonAskedFor()
    {
        var answer = RulesAiClient.Parse("""{"answer":"Não. Devolves até ficares com 10.","found":true,"sources":[{"page":7,"section":"End of turn"},{"page":null,"section":""}]}""");
        Assert.Equal("Não. Devolves até ficares com 10.", answer.Answer);
        Assert.True(answer.Found);
        var source = Assert.Single(answer.Sources);
        Assert.Equal((7, "End of turn"), (source.Page, source.Section));
    }

    [Fact]
    public void Parse_InACodeFence()
    {
        var answer = RulesAiClient.Parse("```json\n{\"answer\":\"Sim.\",\"found\":false,\"sources\":[]}\n```");
        Assert.Equal("Sim.", answer.Answer);
        Assert.False(answer.Found);
    }

    [Fact]
    public void Parse_PlainText()
    {
        var answer = RulesAiClient.Parse("Só um nobre por turno.");
        Assert.Equal("Só um nobre por turno.", answer.Answer);
        Assert.Empty(answer.Sources);
    }

    [Fact]
    public void Body_HasThePdfBeforeTheQuestion()
    {
        using var body = System.Text.Json.JsonDocument.Parse(RulesAiClient.Body("sonnet", "És o árbitro.", "%PDF-1.7"u8.ToArray(), "Quantas moedas?"));
        var messages = body.RootElement.GetProperty("messages");
        Assert.Equal("És o árbitro.", messages[0].GetProperty("content").GetString());
        var parts = messages[1].GetProperty("content");
        Assert.Equal("data:application/pdf;base64,JVBERi0xLjc=", parts[0].GetProperty("file").GetProperty("file_data").GetString());
        Assert.Equal("Quantas moedas?", parts[1].GetProperty("text").GetString());
    }

    [Fact]
    public void OnlyTheAccountsNamed()
    {
        Assert.False(new Tabula.WebApi.Features.TabulaOptions().AiAllows("rodas"));
        Assert.True(new Tabula.WebApi.Features.TabulaOptions { AiOnlyFor = "ana, Rodas" }.AiAllows("rodas"));
        Assert.False(new Tabula.WebApi.Features.TabulaOptions { AiOnlyFor = "Rodas" }.AiAllows(null));
    }

    [Fact]
    public void OnlyPdfs()
    {
        Assert.True(RulesService.IsPdf("%PDF-1.7\n..."u8.ToArray()));
        Assert.False(RulesService.IsPdf("<html>"u8.ToArray()));
        Assert.False(RulesService.IsPdf(null));
    }
}
