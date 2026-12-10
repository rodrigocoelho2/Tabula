using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Tabula.WebApi.Features.Rules.Services;

/// <summary>
/// Gemini, reading a rulebook PDF: the PDF goes with the question (Gemini reads PDFs natively, pages and pictures
/// included), and the answer comes back as JSON with where in the rulebook it was found. Rulebooks over 15 MB are
/// uploaded once through Gemini's Files API and reused for 47 hours (Gemini keeps them 48).
/// </summary>
/// <param name="httpClientFactory">Makes the HTTP client.</param>
/// <param name="options">The key, model and language.</param>
/// <param name="timeProvider">The clock (for the uploaded files' expiry).</param>
internal sealed class GeminiClient(IHttpClientFactory httpClientFactory, IOptions<TabulaOptions> options, TimeProvider timeProvider)
{
    /// <summary>The name of the HTTP client.</summary>
    public const string HttpClientName = "gemini";

    /// <summary>PDFs up to this size go inline with each question.</summary>
    internal const int InlineLimit = 15 * 1024 * 1024;

    private static readonly ConcurrentDictionary<string, (string Uri, DateTimeOffset Expires)> Uploaded = new(StringComparer.Ordinal);

    /// <summary>Gets a value indicating whether a key is set.</summary>
    public bool Enabled => options.Value.HasAi;

    /// <summary>
    /// Asks a question about a game's rules.
    /// </summary>
    /// <param name="gameName">The game.</param>
    /// <param name="pdf">The rulebook.</param>
    /// <param name="pdfKey">A key that changes when the rulebook changes (for the uploaded copy).</param>
    /// <param name="question">The question.</param>
    /// <param name="earlier">The last questions and answers, oldest first (for follow-ups like "and if…").</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The answer.</returns>
    public async Task<RuleAnswer> AskAsync(
        string gameName,
        byte[] pdf,
        string pdfKey,
        string question,
        IReadOnlyList<(string Question, string Answer)> earlier,
        CancellationToken cancellationToken)
    {
        object pdfPart = pdf.Length <= InlineLimit
            ? new { inlineData = new { mimeType = "application/pdf", data = Convert.ToBase64String(pdf) } }
            : new { fileData = new { mimeType = "application/pdf", fileUri = await UploadAsync(pdf, pdfKey, gameName, cancellationToken) } };

        var body = new
        {
            systemInstruction = new { parts = new[] { new { text = SystemPrompt(gameName, options.Value.AiLanguage) } } },
            contents = new[]
            {
                new { role = "user", parts = new[] { pdfPart, new { text = UserPrompt(question, earlier) } } },
            },
            generationConfig = new { temperature = 0.2, responseMimeType = "application/json" },
        };

        var settings = options.Value;
        using var request = new HttpRequestMessage(HttpMethod.Post, Base() + "v1beta/models/" + Uri.EscapeDataString(settings.Model) + ":generateContent")
        {
            Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json"),
        };
        request.Headers.TryAddWithoutValidation("x-goog-api-key", settings.AiApiKey.Trim());
        using var response = await Client().SendAsync(request, cancellationToken);
        using var document = await ReadAsync(response, cancellationToken);

        var text = string.Concat(document.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts").EnumerateArray()
            .Where(static part => !(part.TryGetProperty("thought", out var thought) && thought.ValueKind == JsonValueKind.True))
            .Select(static part => part.TryGetProperty("text", out var t) ? t.GetString() : null));
        return Parse(text);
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

    private async Task<string> UploadAsync(byte[] pdf, string key, string gameName, CancellationToken cancellationToken)
    {
        if (Uploaded.TryGetValue(key, out var cached) && cached.Expires > timeProvider.GetUtcNow())
        {
            return cached.Uri;
        }

        var apiKey = options.Value.AiApiKey.Trim();
        using var start = new HttpRequestMessage(HttpMethod.Post, Base() + "upload/v1beta/files")
        {
            Content = new StringContent(JsonSerializer.Serialize(new { file = new { display_name = gameName + " rulebook" } }), Encoding.UTF8, "application/json"),
        };
        start.Headers.TryAddWithoutValidation("x-goog-api-key", apiKey);
        start.Headers.TryAddWithoutValidation("X-Goog-Upload-Protocol", "resumable");
        start.Headers.TryAddWithoutValidation("X-Goog-Upload-Command", "start");
        start.Headers.TryAddWithoutValidation("X-Goog-Upload-Header-Content-Length", pdf.Length.ToString(System.Globalization.CultureInfo.InvariantCulture));
        start.Headers.TryAddWithoutValidation("X-Goog-Upload-Header-Content-Type", "application/pdf");
        using var started = await Client().SendAsync(start, cancellationToken);
        if (!started.IsSuccessStatusCode || !started.Headers.TryGetValues("x-goog-upload-url", out var urls))
        {
            throw new HttpRequestException($"o envio do PDF falhou ({(int)started.StatusCode})");
        }

        using var upload = new HttpRequestMessage(HttpMethod.Post, urls.First()) { Content = new ByteArrayContent(pdf) };
        upload.Content.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        upload.Headers.TryAddWithoutValidation("X-Goog-Upload-Offset", "0");
        upload.Headers.TryAddWithoutValidation("X-Goog-Upload-Command", "upload, finalize");
        using var uploaded = await Client().SendAsync(upload, cancellationToken);
        using var file = await ReadAsync(uploaded, cancellationToken);
        var info = file.RootElement.GetProperty("file");
        var uri = info.GetProperty("uri").GetString() ?? throw new HttpRequestException("o Gemini não devolveu o ficheiro");
        var name = info.GetProperty("name").GetString();

        // A PDF is processed for a few seconds before it can be used.
        for (var i = 0; i < 30 && info.TryGetProperty("state", out var state) && state.GetString() == "PROCESSING" && name is not null; i++)
        {
            await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
            using var poll = new HttpRequestMessage(HttpMethod.Get, Base() + "v1beta/" + name);
            poll.Headers.TryAddWithoutValidation("x-goog-api-key", apiKey);
            using var polled = await Client().SendAsync(poll, cancellationToken);
            using var again = await ReadAsync(polled, cancellationToken);
            info = again.RootElement.Clone();
        }

        Uploaded[key] = (uri, timeProvider.GetUtcNow().AddHours(47));
        return uri;
    }

    private HttpClient Client() => httpClientFactory.CreateClient(HttpClientName);

    private string Base() => options.Value.AiBaseUrl.TrimEnd('/') + "/";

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
