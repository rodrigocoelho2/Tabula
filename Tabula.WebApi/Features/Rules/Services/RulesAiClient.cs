using System.Buffers.Text;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Tabula.WebApi.Features.Rules.Services;

/// <summary>
/// Claude, reading a rulebook PDF: the PDF goes with the question (pages and pictures included), and the answer comes
/// back as JSON with where in the rulebook it was found. It speaks the OpenAI chat API of the claude-cli container, which
/// answers with the owner's own Claude plan.
/// </summary>
/// <param name="httpClientFactory">Makes the HTTP client.</param>
/// <param name="options">The key, model and language.</param>
internal sealed class RulesAiClient(IHttpClientFactory httpClientFactory, IOptions<TabulaOptions> options)
{
    /// <summary>The name of the HTTP client.</summary>
    public const string HttpClientName = "rules-ai";

    /// <summary>Gets a value indicating whether a key is set.</summary>
    public bool Enabled => options.Value.HasAi;

    /// <summary>
    /// Asks a question about a game's rules.
    /// </summary>
    /// <param name="gameName">The game.</param>
    /// <param name="pdf">The rulebook.</param>
    /// <param name="question">The question.</param>
    /// <param name="earlier">The last questions and answers, oldest first (for follow-ups like "and if…").</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The answer.</returns>
    public async Task<RuleAnswer> AskAsync(
        string gameName,
        byte[] pdf,
        string question,
        IReadOnlyList<(string Question, string Answer)> earlier,
        CancellationToken cancellationToken)
    {
        var settings = options.Value;
        using var request = new HttpRequestMessage(HttpMethod.Post, settings.AiBaseUrl.Trim().TrimEnd('/') + "/chat/completions")
        {
            Content = new QuestionContent(settings.Model, SystemPrompt(gameName, settings.AiLanguage), pdf, UserPrompt(question, earlier)),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.AiApiKey.Trim());
        using var response = await httpClientFactory.CreateClient(HttpClientName).SendAsync(request, cancellationToken);
        using var document = await ReadAsync(response, cancellationToken);
        return Parse(document.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString());
    }

    /// <summary>
    /// Reads the model's JSON ({"answer":…,"found":…,"sources":[{"page":…,"section":…}]}); anything else becomes the
    /// answer as it came.
    /// </summary>
    /// <param name="text">What the model wrote.</param>
    /// <returns>The answer.</returns>
    internal static RuleAnswer Parse(string? text)
    {
        var raw = (text ?? string.Empty).Trim();
        if (raw.StartsWith("```", StringComparison.Ordinal))
        {
            raw = raw[(raw.IndexOf('\n') + 1)..];
            raw = raw.EndsWith("```", StringComparison.Ordinal) ? raw[..^3] : raw;
        }

        try
        {
            using var json = JsonDocument.Parse(raw);
            var root = json.RootElement;
            var answer = root.TryGetProperty("answer", out var a) ? a.GetString() ?? string.Empty : string.Empty;
            var found = !root.TryGetProperty("found", out var f) || f.ValueKind != JsonValueKind.False;
            var sources = new List<(int? Page, string? Section)>();
            if (root.TryGetProperty("sources", out var list) && list.ValueKind == JsonValueKind.Array)
            {
                foreach (var source in list.EnumerateArray().Take(4))
                {
                    int? page = source.TryGetProperty("page", out var p) && p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out var n) && n > 0 ? n : null;
                    var section = source.TryGetProperty("section", out var s) && s.ValueKind == JsonValueKind.String ? s.GetString() : null;
                    if (page is not null || !string.IsNullOrWhiteSpace(section))
                    {
                        sources.Add((page, string.IsNullOrWhiteSpace(section) ? null : section.Trim()));
                    }
                }
            }

            return new RuleAnswer(answer.Trim().Length > 0 ? answer.Trim() : raw, found, sources);
        }
        catch (JsonException)
        {
            return new RuleAnswer(raw, true, []);
        }
    }

    private static string SystemPrompt(string gameName, string language) =>
        $"""
        You are the rules referee for the board game "{gameName}" at a game night. The attached PDF is its rulebook.
        Answer ONLY from that rulebook: never from memory of other editions, FAQs or forums. If the rulebook doesn't settle
        the question, say so plainly, set "found" to false and say what the rulebook does say that comes closest.
        Be short and exact: one to four sentences, then at most one short example when it helps. Use the game's own terms
        as the rulebook prints them. No preamble, no "according to the rulebook" filler.
        Give where the answer is: the page number as printed on the page (or the PDF page when none is printed) and the
        section heading.
        Write the answer in {(string.IsNullOrWhiteSpace(language) ? "the same language as the question (European Portuguese when the question is in Portuguese)" : language.Trim())}; keep the game's terms in the rulebook's language when translating them would confuse.
        Reply with JSON only: {"{"}"answer": string, "found": boolean, "sources": [{"{"}"page": number or null, "section": string{"}"}]{"}"}
        """;

    private static string UserPrompt(string question, IReadOnlyList<(string Question, string Answer)> earlier)
    {
        if (earlier.Count == 0)
        {
            return question;
        }

        var text = new StringBuilder("Earlier at this table (for context only; the rulebook still decides):\n");
        foreach (var (q, a) in earlier)
        {
            text.Append("Q: ").Append(q).Append('\n').Append("A: ").Append(a).Append('\n');
        }

        return text.Append("\nNow the question: ").Append(question).ToString();
    }

    private static async Task<JsonDocument> ReadAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var detail = body;
            try
            {
                using var error = JsonDocument.Parse(body);
                if (error.RootElement.TryGetProperty("error", out var e) && e.TryGetProperty("message", out var message))
                {
                    detail = message.GetString() ?? body;
                }
            }
            catch (JsonException)
            {
            }

            throw new HttpRequestException($"{(int)response.StatusCode}: {(detail.Length <= 200 ? detail : detail[..200])}");
        }

        return JsonDocument.Parse(body);
    }
}

/// <summary>
/// An answer from the rulebook.
/// </summary>
/// <param name="Answer">The answer.</param>
/// <param name="Found">False when the rulebook doesn't settle it.</param>
/// <param name="Sources">Where in the rulebook (page, section).</param>
internal sealed record RuleAnswer(string Answer, bool Found, IReadOnlyList<(int? Page, string? Section)> Sources);

/// <summary>
/// The request: the instructions, then the PDF and the question together. The PDF is encoded while it's sent, a piece at
/// a time: a 30 MB rulebook as one JSON string takes more memory than the container has.
/// </summary>
internal sealed class QuestionContent : HttpContent
{
    // A multiple of 3, so that the pieces join into one valid base64 text.
    private const int Piece = 48 * 1024;
    private const string Mark = "@@PDF@@";

    private readonly byte[] _before;
    private readonly byte[] _pdf;
    private readonly byte[] _after;

    /// <summary>Initializes a new instance of the <see cref="QuestionContent"/> class.</summary>
    /// <param name="model">The model.</param>
    /// <param name="system">The instructions.</param>
    /// <param name="pdf">The rulebook.</param>
    /// <param name="question">The question.</param>
    public QuestionContent(string model, string system, byte[] pdf, string question)
    {
        // The PDF goes first in the JSON, so that nothing written by a person comes before the mark.
        var json = JsonSerializer.Serialize(new
        {
            model,
            messages = new object[]
            {
                new
                {
                    role = "user",
                    content = new object[]
                    {
                        new { type = "file", file = new { filename = "rulebook.pdf", file_data = "data:application/pdf;base64," + Mark } },
                        new { type = "text", text = question },
                    },
                },
                new { role = "system", content = system },
            },
        });
        var at = json.IndexOf(Mark, StringComparison.Ordinal);
        _before = Encoding.UTF8.GetBytes(json[..at]);
        _after = Encoding.UTF8.GetBytes(json[(at + Mark.Length)..]);
        _pdf = pdf;
        Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };
    }

    /// <inheritdoc />
    protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context)
    {
        await stream.WriteAsync(_before);
        var text = new byte[Base64.GetMaxEncodedToUtf8Length(Piece)];
        for (var at = 0; at < _pdf.Length; at += Piece)
        {
            Base64.EncodeToUtf8(_pdf.AsSpan(at, Math.Min(Piece, _pdf.Length - at)), text, out _, out var written);
            await stream.WriteAsync(text.AsMemory(0, written));
        }

        await stream.WriteAsync(_after);
    }

    /// <inheritdoc />
    protected override bool TryComputeLength(out long length)
    {
        length = _before.Length + ((_pdf.Length + 2L) / 3 * 4) + _after.Length;
        return true;
    }
}
