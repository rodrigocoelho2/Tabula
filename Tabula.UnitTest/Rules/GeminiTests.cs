using Tabula.WebApi.Features.Rules.Services;

namespace Tabula.UnitTest.Rules;

/// <summary>
/// Reading what Gemini answers: the JSON asked for, the same in a code fence, and plain text when it ignores the format.
/// Only PDFs are accepted as rulebooks.
/// </summary>
public sealed class GeminiTests
{
    [Fact]
    public void Parse_TheJsonAskedFor()
    {
        var answer = GeminiClient.Parse("""{"answer":"Não. Devolves até ficares com 10.","found":true,"sources":[{"page":7,"section":"End of turn"},{"page":null,"section":""}]}""");
        Assert.Equal("Não. Devolves até ficares com 10.", answer.Answer);
        Assert.True(answer.Found);
        var source = Assert.Single(answer.Sources);
        Assert.Equal((7, "End of turn"), (source.Page, source.Section));
    }

    [Fact]
    public void Parse_InACodeFence()
    {
        var answer = GeminiClient.Parse("```json\n{\"answer\":\"Sim.\",\"found\":false,\"sources\":[]}\n```");
        Assert.Equal("Sim.", answer.Answer);
        Assert.False(answer.Found);
    }

    [Fact]
    public void Parse_PlainText()
    {
        var answer = GeminiClient.Parse("Só um nobre por turno.");
        Assert.Equal("Só um nobre por turno.", answer.Answer);
        Assert.Empty(answer.Sources);
    }

    [Fact]
    public void OnlyPdfs()
    {
        Assert.True(RulesService.IsPdf("%PDF-1.7\n..."u8.ToArray()));
        Assert.False(RulesService.IsPdf("<html>"u8.ToArray()));
        Assert.False(RulesService.IsPdf(null));
    }
}
